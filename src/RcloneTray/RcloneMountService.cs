using System.Diagnostics;

namespace RcloneTray;

/// <summary>
/// Owns the rclone child process and its Windows job object, polls the local RC
/// API for mount health, and schedules automatic recovery with bounded backoff.
/// All field access is serialized through <see cref="_gate"/>.
/// </summary>
internal sealed class RcloneMountService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan RcRequestTimeout = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan StartupGrace = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan StartupTimeout = TimeSpan.FromSeconds(45);
    private static readonly TimeSpan StableResetDelay = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan FailureNoticeCooldown = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan QuitExitTimeout = TimeSpan.FromSeconds(5);
    private const int DegradedRcFailures = 2;
    private const int FatalRcFailures = 5;
    private const int MountMissTolerance = 2;

    private readonly TrayOptions _options;
    private readonly TrayLog _log;
    private readonly RcloneRcClient _rc;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly CancellationTokenSource _monitorCts = new();
    private readonly PeriodicTimer _pollTimer = new(PollInterval);
    private readonly Task _monitorTask;

    private volatile ServiceStatus _status = CreateStoppedStatus();
    private Process? _process;
    private SafeJobHandle? _job;
    private bool _desiredRunning;
    private bool _shuttingDown;
    private bool _mountObserved;
    private DateTimeOffset _processStartedAt;
    private DateTimeOffset? _mountedSince;
    private DateTimeOffset? _mountedStableSince;
    private DateTimeOffset? _nextRestartAt;
    private DateTimeOffset _nextFailureNoticeAt;
    private int _restartAttempt;
    private int _consecutiveRcFailures;
    private int _consecutiveMountMisses;
    private VfsCacheInfo? _cache;
    private SyncProgressInfo? _syncProgress;
    private readonly SyncProgressTracker _syncTracker = new();
    private bool _vfsQueueWarningActive;
    private bool _coreStatsWarningActive;

    public RcloneMountService(TrayOptions options, TrayLog log)
    {
        _options = options;
        _log = log;
        _rc = new RcloneRcClient(options.RcBaseUri, RcRequestTimeout);
        _monitorTask = Task.Run(() => MonitorLoopAsync(_monitorCts.Token));
    }

    public event Action<ServiceStatus>? StatusChanged;
    public event Action<ServiceNotice>? Notice;
    public ServiceStatus CurrentStatus => _status;

    public async Task StartAsync()
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_shuttingDown)
                return;

            _desiredRunning = true;
            _nextRestartAt = null;
            _restartAttempt = 0;
            if (_process is not null)
                return;

            _log.Info("마운트 시작 요청을 처리합니다.");
            TryLaunchOrScheduleRestartCore();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task StopAsync()
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_shuttingDown)
                return;

            _desiredRunning = false;
            _nextRestartAt = null;
            _restartAttempt = 0;

            if (_process is not null)
            {
                _log.Info("사용자 요청으로 마운트를 중지합니다.");
                PublishStatus(CreateStatus(MountPhase.Stopping, "중지하는 중", "마운트를 안전하게 해제하는 중입니다."));
                await StopOwnedProcessCoreAsync().ConfigureAwait(false);
            }

            ResetMountRuntimeState();
            PublishStatus(CreateStoppedStatus());
            _log.Info("마운트가 중지되었습니다.");
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task RestartAsync()
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_shuttingDown)
                return;

            _desiredRunning = true;
            _nextRestartAt = null;
            _restartAttempt = 0;

            if (_process is not null)
            {
                _log.Info("사용자 요청으로 마운트를 다시 시작합니다.");
                PublishStatus(CreateStatus(MountPhase.Stopping, "다시 시작하는 중", "기존 마운트를 해제하고 있습니다."));
                await StopOwnedProcessCoreAsync().ConfigureAwait(false);
            }

            ResetMountRuntimeState();
            TryLaunchOrScheduleRestartCore();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task ShutdownAsync()
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        if (_shuttingDown)
        {
            _gate.Release();
            return;
        }

        _shuttingDown = true;
        _desiredRunning = false;
        _nextRestartAt = null;
        try
        {
            if (_process is not null)
            {
                _log.Info("트레이 앱 종료를 시작합니다. 마운트를 안전하게 해제합니다.");
                PublishStatus(CreateStatus(MountPhase.Stopping, "종료하는 중", "마운트를 안전하게 해제하고 있습니다."));
                await StopOwnedProcessCoreAsync().ConfigureAwait(false);
            }

            ResetMountRuntimeState();
            _log.Info("rclone 정리를 마쳤습니다.");
        }
        catch (Exception ex)
        {
            _log.Error("rclone 종료 처리 중 오류가 발생했습니다.", ex);
        }
        finally
        {
            try
            {
                CloseOwnedProcess(terminate: true);
            }
            catch (Exception ex)
            {
                _log.Error("rclone 최종 정리 중 오류가 발생했습니다.", ex);
            }

            _gate.Release();
        }

        await _monitorCts.CancelAsync().ConfigureAwait(false);
        try
        {
            await _monitorTask.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            _log.Error("모니터링 작업을 종료하는 중 오류가 발생했습니다.", ex);
        }

        // The monitor loop owns and disposes the PeriodicTimer in its finally
        // block. _gate is intentionally not disposed: a UI action that was
        // already queued behind the gate may still acquire it and release it
        // after seeing _shuttingDown. SemaphoreSlim owns no unmanaged handles.
        _rc.Dispose();
        _monitorCts.Dispose();
    }

    private async Task MonitorLoopAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (await _pollTimer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
            {
                try
                {
                    await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
                    try
                    {
                        await MonitorOnceCoreAsync(cancellationToken).ConfigureAwait(false);
                    }
                    finally
                    {
                        _gate.Release();
                    }
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _log.Error("rclone 상태를 확인하는 중 처리되지 않은 오류가 발생했습니다.", ex);
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        finally
        {
            _pollTimer.Dispose();
        }
    }

    private async Task MonitorOnceCoreAsync(CancellationToken cancellationToken)
    {
        if (_shuttingDown || !_desiredRunning)
            return;

        var now = DateTimeOffset.Now;
        if (_process is null)
        {
            if (_nextRestartAt is { } retryAt && now >= retryAt)
            {
                _nextRestartAt = null;
                _log.Info($"예약된 자동 재시도를 시작합니다 ({_restartAttempt}번째).");
                TryLaunchOrScheduleRestartCore();
            }
            return;
        }

        bool hasExited;
        try
        {
            hasExited = _process.HasExited;
        }
        catch (Exception ex)
        {
            _log.Warn($"rclone 프로세스 상태를 확인하지 못했습니다: {ex.Message}");
            AbortAndScheduleRestartCore("rclone 프로세스 상태를 확인하지 못했습니다.");
            return;
        }

        if (hasExited)
        {
            var exitCode = TryGetExitCode(_process);
            _log.Warn($"rclone 프로세스가 종료되었습니다. 종료 코드={exitCode}");
            CloseOwnedProcess(terminate: false);
            ResetMountRuntimeState();
            ScheduleRestartCore($"rclone이 예기치 않게 종료되었습니다 (종료 코드 {exitCode}).");
            return;
        }

        if (now - _processStartedAt < StartupGrace)
            return;

        try
        {
            // rclone started from the CLI with --rc is not listed by
            // mount/listmounts (only RC-started mounts are). Its active VFS is
            // reported by vfs/stats, which also returns the cache counters.
            var stats = await _rc.GetVfsStatsAsync(_options.Remote, cancellationToken).ConfigureAwait(false);
            if (stats is null)
                throw new RcloneRcException("rclone 제어 API의 VFS 통계 응답이 비어 있습니다.");

            _consecutiveRcFailures = 0;

            if (!Directory.Exists(GetMountRoot()))
            {
                HandleMountMissing(now);
                return;
            }

            _consecutiveMountMisses = 0;
            var firstObservation = !_mountObserved;
            var wasDegraded = _status.Phase == MountPhase.Degraded;
            _mountObserved = true;
            _mountedSince ??= now;
            _mountedStableSince ??= now;

            var cache = stats.DiskCache is { } diskCache
                ? new VfsCacheInfo(
                    diskCache.BytesUsed,
                    diskCache.Files,
                    diskCache.UploadsInProgress,
                    diskCache.UploadsQueued,
                    diskCache.ErroredFiles,
                    diskCache.OutOfSpace)
                : null;
            _cache = cache;
            _syncProgress = await PollSyncProgressAsync(cache, now, cancellationToken).ConfigureAwait(false);

            if (firstObservation)
            {
                PublishStatus(CreateMountedStatus());
                PublishNotice("RcloneTray", $"{_options.MountPoint} 드라이브가 준비되었습니다.");
            }
            else if (wasDegraded)
            {
                PublishStatus(CreateMountedStatus());
                PublishNotice("RcloneTray", "마운트가 다시 정상 상태가 되었습니다.");
            }
            else
            {
                PublishStatus(CreateMountedStatus());
            }

            if (_restartAttempt != 0 &&
                _mountedStableSince is { } stableSince &&
                now - stableSince >= StableResetDelay)
            {
                _restartAttempt = 0;
                _log.Info("마운트가 안정 상태에 도달해 자동 재시도 횟수를 초기화했습니다.");
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _consecutiveRcFailures++;
            _log.Warn($"rclone 제어 API 상태 확인 실패 ({_consecutiveRcFailures}회 연속): {ex.Message}");

            if (!_mountObserved)
            {
                if (now - _processStartedAt >= StartupTimeout)
                    AbortAndScheduleRestartCore("제한 시간 안에 rclone 마운트가 준비되지 않았습니다.");
                return;
            }

            if (_consecutiveRcFailures >= FatalRcFailures)
            {
                AbortAndScheduleRestartCore("rclone 제어 API에 계속 응답하지 않습니다.");
            }
            else if (_consecutiveRcFailures >= DegradedRcFailures && _status.Phase != MountPhase.Degraded)
            {
                PublishStatus(CreateStatus(
                    MountPhase.Degraded,
                    "제어 API 응답 없음",
                    "rclone 제어 API에 연결할 수 없습니다. 자동으로 복구를 확인하는 중입니다."));
            }
        }
    }

    private async Task<SyncProgressInfo> PollSyncProgressAsync(
        VfsCacheInfo? cache,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<VfsQueueItem>? queueItems = null;
        CoreStatsResponse? coreStats = null;

        try
        {
            var queue = await _rc.GetVfsQueueAsync(_options.Remote, cancellationToken).ConfigureAwait(false);
            if (queue is null)
                throw new RcloneRcException("rclone 제어 API의 VFS 업로드 큐 응답이 비어 있습니다.");

            queueItems = queue.Queue ?? new List<VfsQueueItem>();
            if (_vfsQueueWarningActive)
            {
                _vfsQueueWarningActive = false;
                _log.Info("VFS 업로드 큐 통계를 다시 받고 있습니다.");
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            if (!_vfsQueueWarningActive)
            {
                _vfsQueueWarningActive = true;
                _log.Warn("VFS 업로드 큐 통계를 가져오지 못했습니다. 개수만 표시합니다: " + ex.Message);
            }
        }

        try
        {
            coreStats = await _rc.GetCoreStatsAsync(cancellationToken).ConfigureAwait(false);
            if (coreStats is null)
                throw new RcloneRcException("rclone 제어 API의 전송 통계 응답이 비어 있습니다.");

            if (_coreStatsWarningActive)
            {
                _coreStatsWarningActive = false;
                _log.Info("전송 통계를 다시 받고 있습니다.");
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            if (!_coreStatsWarningActive)
            {
                _coreStatsWarningActive = true;
                _log.Warn("전송 통계를 가져오지 못했습니다. 진행률 계산을 잠시 멈춥니다: " + ex.Message);
            }
        }

        return _syncTracker.Update(
            queueItems,
            coreStats,
            cache ?? new VfsCacheInfo(0, 0, 0, 0, 0, false),
            now);
    }

    private void HandleMountMissing(DateTimeOffset now)
    {
        _consecutiveMountMisses++;
        if (!_mountObserved)
        {
            if (now - _processStartedAt >= StartupTimeout)
                AbortAndScheduleRestartCore("제한 시간 안에 rclone 마운트 드라이브가 준비되지 않았습니다.");
            return;
        }

        if (_consecutiveMountMisses >= MountMissTolerance)
        {
            AbortAndScheduleRestartCore("마운트 드라이브에 접근할 수 없게 되었습니다.");
            return;
        }

        PublishStatus(CreateStatus(
            MountPhase.Degraded,
            "마운트 확인 중",
            $"{_options.MountPoint} 드라이브에 접근할 수 없습니다. 잠시 후 다시 확인합니다."));
    }

    private void TryLaunchOrScheduleRestartCore()
    {
        try
        {
            LaunchProcessCore();
        }
        catch (Exception ex)
        {
            _log.Error("rclone 마운트를 시작하지 못했습니다.", ex);
            try
            {
                CloseOwnedProcess(terminate: true);
            }
            catch (Exception cleanupException)
            {
                _log.Warn("시작 실패 후 rclone 정리 중 오류: " + cleanupException.Message);
            }

            ResetMountRuntimeState();
            ScheduleRestartCore("rclone을 시작하지 못했습니다: " + CompactMessage(ex.Message));
        }
    }

    private void LaunchProcessCore()
    {
        CloseOwnedProcess(terminate: true);
        ResetMountRuntimeState();
        _nextRestartAt = null;

        var rclonePath = RcloneLocator.Resolve(_options.RcloneExecutable);
        if (!File.Exists(_options.ConfigFile))
        {
            throw new FileNotFoundException(
                $"rclone 설정 파일을 찾을 수 없습니다: {_options.ConfigFile}",
                _options.ConfigFile);
        }

        Directory.CreateDirectory(_options.CacheDir);
        var logDirectory = Path.GetDirectoryName(Path.GetFullPath(_options.LogFile))
            ?? throw new InvalidOperationException($"rclone 로그 폴더를 확인할 수 없습니다: {_options.LogFile}");
        Directory.CreateDirectory(logDirectory);
        var childTempDirectory = Path.Combine(_options.CacheDir, "temp");
        Directory.CreateDirectory(childTempDirectory);

        var arguments = RcloneCommandBuilder.BuildArguments(_options);
        var startInfo = new ProcessStartInfo
        {
            FileName = rclonePath,
            WorkingDirectory = logDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden,
            ErrorDialog = false
        };
        // Keep any temp files created through Go's os.TempDir on F: as well.
        startInfo.Environment["TEMP"] = childTempDirectory;
        startInfo.Environment["TMP"] = childTempDirectory;
        foreach (var argument in arguments)
            startInfo.ArgumentList.Add(argument);

        // No stdout/stderr/stdin redirection: rclone writes --log-file itself,
        // so there are no pipes that could fill or extra buffers to hold.
        _log.Info("rclone 실행 파일: " + rclonePath);
        _log.Info("rclone 실행: " + RcloneCommandBuilder.FormatForLog(arguments));

        Process? process = null;
        SafeJobHandle? job = null;
        try
        {
            job = NativeMethods.CreateKillOnCloseJob();
            process = new Process { StartInfo = startInfo };
            if (!process.Start())
                throw new InvalidOperationException("rclone 프로세스를 시작하지 못했습니다.");

            NativeMethods.AssignProcessToKillOnCloseJob(job, process);

            _process = process;
            _job = job;
            process = null;
            job = null;

            _processStartedAt = DateTimeOffset.Now;
            _log.Info($"rclone 프로세스를 시작했습니다. PID={_process.Id}");
            PublishStatus(CreateStatus(MountPhase.Starting, "시작 중", "rclone 마운트를 준비하는 중입니다."));
        }
        catch
        {
            AbortUnassignedProcess(process);
            try
            {
                job?.Dispose();
            }
            catch
            {
            }

            throw;
        }
    }

    private void AbortAndScheduleRestartCore(string reason)
    {
        _log.Warn("rclone 마운트를 다시 시작합니다: " + reason);
        CloseOwnedProcess(terminate: true);
        ResetMountRuntimeState();
        ScheduleRestartCore(reason);
    }

    private void ScheduleRestartCore(string reason)
    {
        if (_shuttingDown)
            return;

        var delaySeconds = _restartAttempt switch
        {
            0 => 2,
            1 => 5,
            2 => 15,
            3 => 30,
            _ => 60
        };
        _restartAttempt++;

        var now = DateTimeOffset.Now;
        var retryAt = now.AddSeconds(delaySeconds);
        _nextRestartAt = retryAt;
        PublishStatus(new ServiceStatus(
            MountPhase.Faulted,
            $"{delaySeconds}초 후 재시도",
            $"{reason} {delaySeconds}초 후 자동으로 다시 시도합니다.",
            NextRetryAt: retryAt));
        _log.Warn($"자동 재시도를 예약했습니다: {delaySeconds}초 후 ({_restartAttempt}번째). 이유: {reason}");

        if (now < _nextFailureNoticeAt)
            return;

        _nextFailureNoticeAt = now.Add(FailureNoticeCooldown);
        PublishNotice(
            "RcloneTray",
            $"{CompactMessage(reason, 170)}\n{delaySeconds}초 후 자동으로 다시 시도합니다.",
            isError: true);
    }

    private async Task StopOwnedProcessCoreAsync()
    {
        var process = _process;
        if (process is null)
        {
            CloseOwnedProcess(terminate: false);
            return;
        }

        if (!process.HasExited)
        {
            try
            {
                // The mount is owned by this app and was started from the CLI.
                // Such mounts are absent from mount/listmounts, so
                // mount/unmount returns "mount not found". core/quit shuts the
                // RC server down and exits rclone, which releases the drive.
                _log.Info("rclone에 종료를 요청합니다. (core/quit)");
                await _rc.QuitAsync(CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _log.Warn("rclone 종료 요청에 실패했습니다: " + ex.Message);
            }

            var exited = await WaitForExitAsync(process, QuitExitTimeout).ConfigureAwait(false);
            if (!exited)
                _log.Warn("rclone이 제한 시간 안에 종료되지 않아 작업 개체를 종료합니다.");
        }

        CloseOwnedProcess(terminate: true);
    }

    private static async Task<bool> WaitForExitAsync(Process process, TimeSpan timeout)
    {
        if (process.HasExited)
            return true;

        using var timeoutCts = new CancellationTokenSource(timeout);
        try
        {
            await process.WaitForExitAsync(timeoutCts.Token).ConfigureAwait(false);
            return true;
        }
        catch (OperationCanceledException)
        {
            return process.HasExited;
        }
    }

    private void CloseOwnedProcess(bool terminate)
    {
        var process = _process;
        var job = _job;
        _process = null;
        _job = null;

        try
        {
            var terminated = false;
            if (terminate && job is not null && !job.IsInvalid && !job.IsClosed)
            {
                try
                {
                    terminated = NativeMethods.TryTerminateJob(job, out var errorCode);
                    if (!terminated)
                        _log.Warn($"rclone 작업 개체를 종료하지 못했습니다. Win32 오류={errorCode}");
                }
                catch (Exception ex)
                {
                    _log.Warn("rclone 작업 개체를 종료하는 중 오류: " + ex.Message);
                }
            }

            if (terminate && !terminated && process is not null)
            {
                try
                {
                    if (!process.HasExited)
                        process.Kill(entireProcessTree: true);
                }
                catch (Exception ex)
                {
                    _log.Warn("rclone 프로세스를 강제 종료하는 중 오류: " + ex.Message);
                }
            }

            if (process is not null)
            {
                try
                {
                    process.WaitForExit(3000);
                }
                catch (Exception ex)
                {
                    _log.Warn("rclone 종료를 기다리는 중 오류: " + ex.Message);
                }

                try
                {
                    process.Dispose();
                }
                catch (Exception ex)
                {
                    _log.Warn("rclone 프로세스 개체를 정리하는 중 오류: " + ex.Message);
                }
            }
        }
        finally
        {
            try
            {
                job?.Dispose();
            }
            catch (Exception ex)
            {
                _log.Warn("작업 개체를 정리하는 중 오류: " + ex.Message);
            }
        }
    }

    private static void AbortUnassignedProcess(Process? process)
    {
        if (process is null)
            return;

        try
        {
            if (!process.HasExited)
                process.Kill(entireProcessTree: true);
        }
        catch
        {
        }

        try
        {
            process.WaitForExit(2000);
        }
        catch
        {
        }

        try
        {
            process.Dispose();
        }
        catch
        {
        }
    }

    private void ResetMountRuntimeState()
    {
        _mountObserved = false;
        _mountedSince = null;
        _mountedStableSince = null;
        _cache = null;
        _syncProgress = null;
        _syncTracker.Reset();
        _vfsQueueWarningActive = false;
        _coreStatsWarningActive = false;
        _consecutiveRcFailures = 0;
        _consecutiveMountMisses = 0;
    }

    private ServiceStatus CreateMountedStatus() =>
        CreateStatus(
            MountPhase.Mounted,
            "마운트됨",
            $"{_options.MountPoint} 드라이브를 사용할 수 있습니다.",
            sync: _syncProgress);

    private ServiceStatus CreateStatus(
        MountPhase phase,
        string summary,
        string detail,
        DateTimeOffset? nextRetryAt = null,
        SyncProgressInfo? sync = null) =>
        new(
            phase,
            summary,
            detail,
            _process?.Id,
            _cache,
            _mountedSince,
            nextRetryAt,
            sync);

    private static ServiceStatus CreateStoppedStatus() =>
        new(MountPhase.Stopped, "중지됨", "마운트가 중지되어 있습니다.");

    private string GetMountRoot() => _options.MountPoint.TrimEnd('\\', '/') + Path.DirectorySeparatorChar;

    private static int TryGetExitCode(Process process)
    {
        try
        {
            return process.ExitCode;
        }
        catch
        {
            return -1;
        }
    }

    private static string CompactMessage(string message, int maxLength = 180)
    {
        var singleLine = message.Replace('\r', ' ').Replace('\n', ' ').Trim();
        if (singleLine.Length <= maxLength)
            return singleLine;
        return singleLine[..(maxLength - 1)] + "…";
    }

    private void PublishStatus(ServiceStatus status)
    {
        if (_status == status)
            return;

        _status = status;
        var handlers = StatusChanged;
        if (handlers is null)
            return;

        try
        {
            handlers(status);
        }
        catch (Exception ex)
        {
            _log.Error("상태 변경 알림을 처리하는 중 오류가 발생했습니다.", ex);
        }
    }

    private void PublishNotice(string title, string message, bool isError = false)
    {
        var handlers = Notice;
        if (handlers is null)
            return;

        try
        {
            handlers(new ServiceNotice(title, message, isError));
        }
        catch (Exception ex)
        {
            _log.Error("알림을 처리하는 중 오류가 발생했습니다.", ex);
        }
    }
}
