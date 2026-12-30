using System.Diagnostics;

namespace RcloneTray;

/// <summary>
/// Owns the rclone child process and its Windows job object, polls the local RC
/// API for mount health, and schedules automatic recovery with bounded backoff.
/// All field access is serialized through <see cref="_gate"/>.
/// </summary>
internal sealed class RcloneMountService
{
    private static UiStrings T => Ui.Strings;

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
    private int _lastRetryDelaySeconds;
    private Func<UiStrings, string>? _lastRetryReason;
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

            _log.Info(T.LogStartingMountRequest);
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
                _log.Info(T.LogStoppingForUser);
                PublishStatus(CreateStatus(MountPhase.Stopping, T.StatusStoppingSummary, T.StatusStoppingDetail));
                await StopOwnedProcessCoreAsync().ConfigureAwait(false);
            }

            ResetMountRuntimeState();
            PublishStatus(CreateStoppedStatus());
            _log.Info(T.LogMountStopped);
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
                _log.Info(T.LogRestartingForUser);
                PublishStatus(CreateStatus(MountPhase.Stopping, T.StatusRestartingSummary, T.StatusRestartingDetail));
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

    /// <summary>
    /// Rebuilds the current status text after the UI language changes, without
    /// touching the tracked process or mount. The next poll would otherwise
    /// leave the localized summary stale until the state itself changes.
    /// </summary>
    public async Task RefreshLocalizedStatusAsync()
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_shuttingDown)
                return;

            switch (_status.Phase)
            {
                case MountPhase.Stopped:
                    PublishStatus(CreateStoppedStatus());
                    break;

                case MountPhase.Starting:
                    if (_process is not null)
                    {
                        PublishStatus(CreateStatus(
                            MountPhase.Starting,
                            T.StatusStartingSummary,
                            T.StatusStartingDetail));
                    }
                    break;

                case MountPhase.Mounted:
                    if (_mountObserved)
                        PublishStatus(CreateMountedStatus());
                    break;

                case MountPhase.Degraded:
                    if (_consecutiveMountMisses > 0)
                    {
                        PublishStatus(CreateStatus(
                            MountPhase.Degraded,
                            T.StatusDegradedMountSummary,
                            T.StatusDegradedMountDetail(_options.MountPoint)));
                    }
                    else
                    {
                        PublishStatus(CreateStatus(
                            MountPhase.Degraded,
                            T.StatusDegradedRcSummary,
                            T.StatusDegradedRcDetail));
                    }
                    break;

                case MountPhase.Faulted:
                    if (_lastRetryReason is { } retryReason && _nextRestartAt is { } retryAt)
                    {
                        var delaySeconds = _lastRetryDelaySeconds;
                        PublishStatus(new ServiceStatus(
                            MountPhase.Faulted,
                            T.StatusRetrySummary(delaySeconds),
                            T.StatusRetryDetail(retryReason(T), delaySeconds),
                            NextRetryAt: retryAt));
                    }
                    break;
            }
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
                _log.Info(T.LogShutdownStarting);
                PublishStatus(CreateStatus(
                    MountPhase.Stopping,
                    T.StatusShuttingDownSummary,
                    T.StatusShuttingDownDetail));
                await StopOwnedProcessCoreAsync().ConfigureAwait(false);
            }

            ResetMountRuntimeState();
            _log.Info(T.LogRcloneCleanupFinished);
        }
        catch (Exception ex)
        {
            _log.Error(T.LogShutdownError, ex);
        }
        finally
        {
            try
            {
                CloseOwnedProcess(terminate: true);
            }
            catch (Exception ex)
            {
                _log.Error(T.LogFinalCleanupError, ex);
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
            _log.Error(T.LogMonitorShutdownError, ex);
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
                    _log.Error(T.LogMonitorUnexpectedError, ex);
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
                _log.Info(T.LogScheduledRetryStart(_restartAttempt));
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
            _log.Warn(T.LogProcessStateCheckFailed(ex.Message));
            AbortAndScheduleRestartCore(strings => strings.ReasonProcessStatusUnknown);
            return;
        }

        if (hasExited)
        {
            var exitCode = TryGetExitCode(_process);
            _log.Warn(T.LogProcessExited(exitCode));
            CloseOwnedProcess(terminate: false);
            ResetMountRuntimeState();
            ScheduleRestartCore(strings => strings.ReasonProcessExited(exitCode));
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
                throw new RcloneRcException(T.ErrorVfsStatsResponseEmpty);

            _consecutiveRcFailures = 0;

            if (!Directory.Exists(GetMountRoot()))
            {
                HandleMountMissing(now);
                return;
            }

            _consecutiveMountMisses = 0;
            var firstObservation = !_mountObserved;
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

            // Degraded → Mounted is deliberately silent. Both warning causes
            // (one missed drive check or a few slow RC replies) are transient
            // by design, so a recovery balloon would appear out of nowhere
            // long after the user noticed nothing wrong.
            PublishStatus(CreateMountedStatus());
            if (firstObservation)
                PublishNotice("RcloneTray", T.NoticeMountReady(_options.MountPoint));

            if (_restartAttempt != 0 &&
                _mountedStableSince is { } stableSince &&
                now - stableSince >= StableResetDelay)
            {
                _restartAttempt = 0;
                _log.Info(T.LogRetryCounterReset);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _consecutiveRcFailures++;
            _log.Warn(T.LogRcCheckFailed(_consecutiveRcFailures, ex.Message));

            if (!_mountObserved)
            {
                if (now - _processStartedAt >= StartupTimeout)
                    AbortAndScheduleRestartCore(strings => strings.ReasonMountStartupTimeout);
                return;
            }

            if (_consecutiveRcFailures >= FatalRcFailures)
            {
                AbortAndScheduleRestartCore(strings => strings.ReasonRcUnresponsive);
            }
            else if (_consecutiveRcFailures >= DegradedRcFailures && _status.Phase != MountPhase.Degraded)
            {
                PublishStatus(CreateStatus(
                    MountPhase.Degraded,
                    T.StatusDegradedRcSummary,
                    T.StatusDegradedRcDetail));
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
                throw new RcloneRcException(T.ErrorVfsQueueResponseEmpty);

            queueItems = queue.Queue ?? new List<VfsQueueItem>();
            if (_vfsQueueWarningActive)
            {
                _vfsQueueWarningActive = false;
                _log.Info(T.LogQueueStatsRecovered);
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
                _log.Warn(T.LogQueueStatsFailed(ex.Message));
            }
        }

        try
        {
            coreStats = await _rc.GetCoreStatsAsync(cancellationToken).ConfigureAwait(false);
            if (coreStats is null)
                throw new RcloneRcException(T.ErrorTransferStatsResponseEmpty);

            if (_coreStatsWarningActive)
            {
                _coreStatsWarningActive = false;
                _log.Info(T.LogTransferStatsRecovered);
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
                _log.Warn(T.LogTransferStatsFailed(ex.Message));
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
                AbortAndScheduleRestartCore(strings => strings.ReasonDriveStartupTimeout);
            return;
        }

        if (_consecutiveMountMisses >= MountMissTolerance)
        {
            AbortAndScheduleRestartCore(strings => strings.ReasonMountInaccessible);
            return;
        }

        PublishStatus(CreateStatus(
            MountPhase.Degraded,
            T.StatusDegradedMountSummary,
            T.StatusDegradedMountDetail(_options.MountPoint)));
    }

    private void TryLaunchOrScheduleRestartCore()
    {
        try
        {
            LaunchProcessCore();
        }
        catch (Exception ex)
        {
            _log.Error(T.LogLaunchFailed, ex);
            try
            {
                CloseOwnedProcess(terminate: true);
            }
            catch (Exception cleanupException)
            {
                _log.Warn(T.LogCleanupAfterLaunchFailed(cleanupException.Message));
            }

            ResetMountRuntimeState();
            var launchError = CompactMessage(ex.Message);
            ScheduleRestartCore(strings => strings.ReasonLaunchFailed(launchError));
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
                T.ErrorRcloneConfigNotFound(_options.ConfigFile),
                _options.ConfigFile);
        }

        Directory.CreateDirectory(_options.CacheDir);
        var cacheRoot = Path.GetFullPath(_options.CacheDir)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var workingDirectory = Path.GetDirectoryName(cacheRoot);
        if (string.IsNullOrWhiteSpace(workingDirectory))
            workingDirectory = _options.CacheDir;
        if (_options.LoggingEnabled)
        {
            var logDirectory = Path.GetDirectoryName(Path.GetFullPath(_options.LogFile))
                ?? throw new InvalidOperationException(T.ErrorRcloneLogDirectory(_options.LogFile));
            Directory.CreateDirectory(logDirectory);
        }
        var childTempDirectory = Path.Combine(_options.CacheDir, "temp");
        Directory.CreateDirectory(childTempDirectory);

        var arguments = RcloneCommandBuilder.BuildArguments(_options);
        var startInfo = new ProcessStartInfo
        {
            FileName = rclonePath,
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden,
            ErrorDialog = false
        };
        // Keep any temp files created through Go's os.TempDir inside the cache folder.
        startInfo.Environment["TEMP"] = childTempDirectory;
        startInfo.Environment["TMP"] = childTempDirectory;
        foreach (var argument in arguments)
            startInfo.ArgumentList.Add(argument);

        // No stdout/stderr/stdin redirection: rclone writes --log-file itself,
        // so there are no pipes that could fill or extra buffers to hold.
        _log.Info(T.LogRcloneExecutable(rclonePath));
        _log.Info(T.LogRcloneCommand(RcloneCommandBuilder.FormatForLog(arguments)));

        Process? process = null;
        SafeJobHandle? job = null;
        try
        {
            job = NativeMethods.CreateKillOnCloseJob();
            process = new Process { StartInfo = startInfo };
            if (!process.Start())
                throw new InvalidOperationException(T.ErrorRcloneProcessStart);

            NativeMethods.AssignProcessToKillOnCloseJob(job, process);

            _process = process;
            _job = job;
            process = null;
            job = null;

            _processStartedAt = DateTimeOffset.Now;
            _log.Info(T.LogRcloneStarted(_process.Id));
            PublishStatus(CreateStatus(
                MountPhase.Starting,
                T.StatusStartingSummary,
                T.StatusStartingDetail));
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

    private void AbortAndScheduleRestartCore(Func<UiStrings, string> reason)
    {
        _log.Warn(T.LogRestartingMount(reason(T)));
        CloseOwnedProcess(terminate: true);
        ResetMountRuntimeState();
        ScheduleRestartCore(reason);
    }

    private void ScheduleRestartCore(Func<UiStrings, string> reasonFactory)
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
        var reason = reasonFactory(T);
        _lastRetryDelaySeconds = delaySeconds;
        _lastRetryReason = reasonFactory;
        _nextRestartAt = retryAt;
        PublishStatus(new ServiceStatus(
            MountPhase.Faulted,
            T.StatusRetrySummary(delaySeconds),
            T.StatusRetryDetail(reason, delaySeconds),
            NextRetryAt: retryAt));
        _log.Warn(T.LogRetryScheduled(delaySeconds, _restartAttempt, reason));

        if (now < _nextFailureNoticeAt)
            return;

        _nextFailureNoticeAt = now.Add(FailureNoticeCooldown);
        PublishNotice(
            "RcloneTray",
            T.NoticeRetry(CompactMessage(reason, 170), delaySeconds),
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
                _log.Info(T.LogQuitRequested);
                await _rc.QuitAsync(CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _log.Warn(T.LogQuitFailed(ex.Message));
            }

            var exited = await WaitForExitAsync(process, QuitExitTimeout).ConfigureAwait(false);
            if (!exited)
                _log.Warn(T.LogQuitTimedOut);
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
                        _log.Warn(T.LogJobTerminateFailed(errorCode));
                }
                catch (Exception ex)
                {
                    _log.Warn(T.LogJobTerminateError(ex.Message));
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
                    _log.Warn(T.LogKillProcessError(ex.Message));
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
                    _log.Warn(T.LogWaitForExitError(ex.Message));
                }

                try
                {
                    process.Dispose();
                }
                catch (Exception ex)
                {
                    _log.Warn(T.LogDisposeProcessError(ex.Message));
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
                _log.Warn(T.LogDisposeJobError(ex.Message));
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
            T.StatusMountedSummary,
            T.StatusMountedDetail(_options.MountPoint),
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
        new(MountPhase.Stopped, T.StatusStoppedSummary, T.StatusStoppedDetail);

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
            _log.Error(T.LogStatusHandlerError, ex);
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
            _log.Error(T.LogNoticeHandlerError, ex);
        }
    }
}
