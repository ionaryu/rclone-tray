using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace RcloneTray;

internal sealed class TrayApplicationContext : ApplicationContext
{
    private const int TooltipMaxLength = 63;
    private const int BalloonTitleMaxLength = 63;
    private const int BalloonTextMaxLength = 255;
    private const int BalloonTimeoutMs = 5000;

    private readonly TrayOptions _options;
    private readonly TrayLog _log;
    private readonly RcloneMountService _service;
    private readonly Control _dispatcher;
    private readonly ContextMenuStrip _menu;
    private readonly NotifyIcon _notifyIcon;
    private readonly System.Windows.Forms.Timer _autoStartTimer;
    private StatusForm? _statusForm;
    private Icon? _ownedTrayIcon;
    private string? _trayIconKey;

    private readonly ToolStripMenuItem _statusItem;
    private readonly ToolStripMenuItem _startItem;
    private readonly ToolStripMenuItem _stopItem;
    private readonly ToolStripMenuItem _restartItem;
    private readonly ToolStripMenuItem _showStatusItem;
    private readonly ToolStripMenuItem _openDriveItem;
    private readonly ToolStripMenuItem _openCacheItem;
    private readonly ToolStripMenuItem _viewLogsItem;
    private readonly ToolStripMenuItem _openRcloneLogItem;
    private readonly ToolStripMenuItem _openTrayLogItem;
    private readonly ToolStripMenuItem _startupItem;
    private readonly ToolStripMenuItem _exitItem;

    private ServiceStatus _lastStatus;
    private bool _uiBusy;
    private volatile bool _exiting;
    private volatile bool _disposed;

    public TrayApplicationContext(TrayOptions options, TrayLog log)
    {
        _options = options;
        _log = log;
        _lastStatus = new ServiceStatus(MountPhase.Stopped, "중지됨", "마운트가 중지되어 있습니다.");
        _log.Info("RcloneTray 트레이 앱을 초기화합니다.");

        _service = new RcloneMountService(options, log);

        // A hidden control provides the UI thread's message queue for
        // BeginInvoke calls coming from the service's background monitor.
        _dispatcher = new Control();
        _ = _dispatcher.Handle;

        _statusItem = new ToolStripMenuItem("상태: 중지됨") { Enabled = false };
        _startItem = new ToolStripMenuItem("마운트 시작");
        _stopItem = new ToolStripMenuItem("마운트 중지");
        _restartItem = new ToolStripMenuItem("다시 시작");
        _showStatusItem = new ToolStripMenuItem("상태 보기");
        _openDriveItem = new ToolStripMenuItem($"{_options.MountPoint} 드라이브 열기");
        _openCacheItem = new ToolStripMenuItem("캐시 폴더 열기");
        _viewLogsItem = new ToolStripMenuItem("로그 보기");
        _openRcloneLogItem = new ToolStripMenuItem("rclone 로그 열기");
        _openTrayLogItem = new ToolStripMenuItem("트레이 로그 열기");
        _startupItem = new ToolStripMenuItem("Windows 시작 시 자동 실행")
        {
            CheckOnClick = true,
            Checked = StartupRegistration.IsEnabled()
        };
        _exitItem = new ToolStripMenuItem("종료");

        _startItem.Click += async (_, _) => await RunActionAsync(_service.StartAsync);
        _stopItem.Click += async (_, _) => await RunActionAsync(_service.StopAsync);
        _restartItem.Click += async (_, _) => await RunActionAsync(_service.RestartAsync);
        _showStatusItem.Click += (_, _) => ShowStatusDetails();
        _openDriveItem.Click += (_, _) => OpenDrive();
        _openCacheItem.Click += (_, _) => OpenPath(_options.CacheDir, isDirectory: true, "캐시 폴더");
        _openRcloneLogItem.Click += (_, _) => OpenPath(_options.LogFile, isDirectory: false, "rclone 로그");
        _openTrayLogItem.Click += (_, _) => OpenPath(_options.AppLogFile, isDirectory: false, "트레이 로그");
        _startupItem.Click += OnStartupItemClick;
        _exitItem.Click += async (_, _) => await ExitAsync();

        _viewLogsItem.DropDownItems.Add(_openRcloneLogItem);
        _viewLogsItem.DropDownItems.Add(_openTrayLogItem);

        _menu = new ContextMenuStrip();
        _menu.Items.AddRange(new ToolStripItem[]
        {
            _statusItem,
            new ToolStripSeparator(),
            _startItem,
            _stopItem,
            _restartItem,
            new ToolStripSeparator(),
            _showStatusItem,
            _openDriveItem,
            _openCacheItem,
            _viewLogsItem,
            new ToolStripSeparator(),
            _startupItem,
            new ToolStripSeparator(),
            _exitItem
        });
        _menu.Opening += (_, _) => UpdateMenuState();

        _notifyIcon = new NotifyIcon
        {
            Icon = SystemIcons.Information,
            Text = LimitLength("RcloneTray · 시작 준비 중", TooltipMaxLength),
            Visible = false,
            ContextMenuStrip = _menu
        };
        _notifyIcon.DoubleClick += (_, _) => OnIconActivated();
        _notifyIcon.BalloonTipClicked += (_, _) => OnIconActivated();

        _service.StatusChanged += OnServiceStatusChanged;
        _service.Notice += OnServiceNotice;

        ApplyStatus(_service.CurrentStatus);
        _notifyIcon.Visible = true;

        _autoStartTimer = new System.Windows.Forms.Timer { Interval = 750 };
        _autoStartTimer.Tick += OnAutoStartTimerTick;
        _autoStartTimer.Start();
    }

    private async void OnAutoStartTimerTick(object? sender, EventArgs e)
    {
        _autoStartTimer.Stop();
        if (_exiting || _disposed)
            return;

        await RunActionAsync(_service.StartAsync);
    }

    private async Task RunActionAsync(Func<Task> action)
    {
        if (_exiting || _disposed || _uiBusy)
            return;

        _uiBusy = true;
        UpdateMenuState();
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            _log.Error("트레이 메뉴 작업 중 오류가 발생했습니다.", ex);
            ShowBalloon("RcloneTray 오류", ex.Message, ToolTipIcon.Error);
        }
        finally
        {
            _uiBusy = false;
            if (!_exiting && !_disposed)
                ApplyStatus(_service.CurrentStatus);
        }
    }

    private async Task ExitAsync()
    {
        if (_exiting)
            return;

        _exiting = true;
        _autoStartTimer.Stop();
        _log.Info("사용자가 트레이 앱 종료를 선택했습니다.");

        if (!_disposed)
        {
            _notifyIcon.Text = LimitLength("RcloneTray · 종료하는 중", TooltipMaxLength);
            UpdateMenuState();
        }

        try
        {
            await _service.ShutdownAsync();
        }
        catch (Exception ex)
        {
            _log.Error("트레이 앱 종료 처리 중 오류가 발생했습니다.", ex);
        }

        CloseStatusForm();
        if (_disposed)
            return;

        _notifyIcon.Visible = false;
        ExitThread();
    }

    private void OnServiceStatusChanged(ServiceStatus status)
    {
        if (_disposed || _exiting)
            return;

        PostToUi(() =>
        {
            if (!_disposed && !_exiting)
                ApplyStatus(status);
        });
    }

    private void OnServiceNotice(ServiceNotice notice)
    {
        if (_disposed || _exiting)
            return;

        PostToUi(() =>
        {
            if (!_disposed && !_exiting)
            {
                ShowBalloon(
                    notice.Title,
                    notice.Message,
                    notice.IsError ? ToolTipIcon.Error : ToolTipIcon.Info);
            }
        });
    }

    private void PostToUi(Action action)
    {
        if (_disposed || _exiting)
            return;

        try
        {
            if (_dispatcher.IsDisposed)
                return;
            _dispatcher.BeginInvoke(action);
        }
        catch (Exception ex) when (ex is InvalidOperationException or ObjectDisposedException or ArgumentException)
        {
            // The tray is shutting down or the message loop is already gone.
        }
    }

    private void ApplyStatus(ServiceStatus status)
    {
        _lastStatus = status;
        if (_exiting || _disposed)
            return;

        ApplyTrayVisual(status);
        if (_statusForm is { IsDisposed: false })
            _statusForm.UpdateStatus(status);
        UpdateMenuState();
    }

    private void ApplyTrayVisual(ServiceStatus status)
    {
        var tooltip = StatusPresentation.BuildTrayTooltip(status);
        if (!string.Equals(_notifyIcon.Text, tooltip, StringComparison.Ordinal))
            _notifyIcon.Text = tooltip;

        var key = BuildTrayIconKey(status);
        if (string.Equals(_trayIconKey, key, StringComparison.Ordinal) && _ownedTrayIcon is not null)
            return;

        try
        {
            var next = TrayIconRenderer.CreateIcon(status);
            var previous = _ownedTrayIcon;
            _notifyIcon.Icon = next;
            _ownedTrayIcon = next;
            _trayIconKey = key;
            previous?.Dispose();
        }
        catch (Exception ex)
        {
            _log.Warn("트레이 아이콘을 갱신하지 못했습니다: " + ex.Message);
        }
    }

    private static string BuildTrayIconKey(ServiceStatus status)
    {
        if (status.Phase != MountPhase.Mounted)
            return $"phase:{status.Phase}";
        if (status.Sync is not { } sync)
            return "mounted:pending";

        static int Bucket(int? percent) =>
            percent is int value ? Math.Clamp(value / 5, 0, 19) : -1;

        return sync.Phase switch
        {
            SyncPhase.Uploading => $"uploading:{Bucket(sync.Percent)}",
            SyncPhase.Waiting => $"waiting:{Bucket(sync.Percent)}",
            _ => "idle"
        };
    }

    private void UpdateMenuState()
    {
        if (_disposed)
            return;

        var phase = _lastStatus.Phase;
        var busy = _uiBusy || _exiting;
        _statusItem.Text = StatusPresentation.BuildMenuStatus(_lastStatus);
        _startItem.Text = phase == MountPhase.Faulted ? "지금 시작" : "마운트 시작";
        _startItem.Enabled = !busy && phase is (MountPhase.Stopped or MountPhase.Faulted);
        _stopItem.Enabled = !busy && phase is (MountPhase.Starting or MountPhase.Mounted or MountPhase.Degraded or MountPhase.Faulted);
        _restartItem.Enabled = !busy && phase is (MountPhase.Starting or MountPhase.Mounted or MountPhase.Degraded or MountPhase.Faulted);
        _showStatusItem.Enabled = !_exiting;
        _openDriveItem.Enabled = !busy && phase is (MountPhase.Mounted or MountPhase.Degraded);
        _openCacheItem.Enabled = !_exiting && Directory.Exists(_options.CacheDir);
        _openRcloneLogItem.Enabled = !_exiting && File.Exists(_options.LogFile);
        _openTrayLogItem.Enabled = !_exiting && File.Exists(_options.AppLogFile);
        _viewLogsItem.Enabled = !_exiting && (_openRcloneLogItem.Enabled || _openTrayLogItem.Enabled);
        _startupItem.Enabled = !_exiting;
        _exitItem.Enabled = !_exiting;
    }

    private void OnStartupItemClick(object? sender, EventArgs e)
    {
        if (_exiting)
            return;

        try
        {
            StartupRegistration.SetEnabled(_startupItem.Checked);
            _log.Info(_startupItem.Checked
                ? "Windows 시작 시 자동 실행을 켰습니다."
                : "Windows 시작 시 자동 실행을 껐습니다.");
        }
        catch (Exception ex)
        {
            _startupItem.Checked = !_startupItem.Checked;
            _log.Error("Windows 시작 시 자동 실행 설정에 실패했습니다.", ex);
            ShowBalloon("자동 실행 설정 실패", ex.Message, ToolTipIcon.Error);
        }
    }

    private void OnIconActivated()
    {
        if (_exiting || _disposed)
            return;

        ShowStatusDetails();
    }

    private void OpenDrive() =>
        OpenPath(_options.MountPoint + Path.DirectorySeparatorChar, isDirectory: true, "드라이브");

    private void OpenPath(string path, bool isDirectory, string label)
    {
        if (_exiting || _disposed)
            return;

        var exists = isDirectory ? Directory.Exists(path) : File.Exists(path);
        if (!exists)
        {
            UpdateMenuState();
            ShowBalloon("RcloneTray", $"{label}을(를) 찾을 수 없습니다.{Environment.NewLine}{path}", ToolTipIcon.Warning);
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true
            })?.Dispose();
        }
        catch (Exception ex)
        {
            _log.Error($"{label} 열기 실패: {path}", ex);
            ShowBalloon("열기 실패", ex.Message, ToolTipIcon.Error);
        }
    }

    private void ShowStatusDetails()
    {
        if (_exiting || _disposed)
            return;

        if (_statusForm is { IsDisposed: false } existing)
        {
            existing.UpdateStatus(_lastStatus);
            if (existing.WindowState == FormWindowState.Minimized)
                existing.WindowState = FormWindowState.Normal;
            existing.Show();
            existing.Activate();
            return;
        }

        var form = new StatusForm(_options, _lastStatus, OpenDrive, OpenCacheFromForm, OpenLogsFromForm);
        _statusForm = form;
        form.FormClosed += (_, _) =>
        {
            if (ReferenceEquals(_statusForm, form))
                _statusForm = null;
        };
        form.Show();
        form.Activate();
    }

    private void OpenCacheFromForm() => OpenPath(_options.CacheDir, isDirectory: true, "캐시 폴더");

    private void OpenLogsFromForm()
    {
        if (_exiting || _disposed)
            return;
        if (File.Exists(_options.LogFile))
            OpenPath(_options.LogFile, isDirectory: false, "rclone 로그");
        if (!_exiting && !_disposed && File.Exists(_options.AppLogFile))
            OpenPath(_options.AppLogFile, isDirectory: false, "트레이 로그");
    }

    private void ShowBalloon(string title, string text, ToolTipIcon icon = ToolTipIcon.Info)
    {
        if (_exiting || _disposed)
            return;

        try
        {
            _notifyIcon.BalloonTipTitle = LimitLength(title, BalloonTitleMaxLength);
            _notifyIcon.BalloonTipText = LimitLength(text, BalloonTextMaxLength);
            _notifyIcon.BalloonTipIcon = icon;
            _notifyIcon.ShowBalloonTip(BalloonTimeoutMs);
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            _log.Warn("풍선 알림을 표시하지 못했습니다: " + ex.Message);
        }
    }

    private static string LimitLength(string value, int maxLength)
    {
        if (value.Length <= maxLength)
            return value;
        return value[..(maxLength - 1)] + "…";
    }

    protected override void ExitThreadCore()
    {
        CleanupUiResources();
        base.ExitThreadCore();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            CleanupUiResources();
        base.Dispose(disposing);
    }

    private void CleanupUiResources()
    {
        if (_disposed)
            return;

        _disposed = true;
        _exiting = true;
        _service.StatusChanged -= OnServiceStatusChanged;
        _service.Notice -= OnServiceNotice;
        CloseStatusForm();

        try
        {
            _autoStartTimer.Stop();
            _autoStartTimer.Tick -= OnAutoStartTimerTick;
            _autoStartTimer.Dispose();
        }
        catch (Exception ex)
        {
            _log.Warn("자동 시작 타이머를 정리하지 못했습니다: " + ex.Message);
        }

        try
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
        }
        catch (Exception ex)
        {
            _log.Warn("트레이 아이콘을 정리하지 못했습니다: " + ex.Message);
        }

        if (_ownedTrayIcon is not null)
        {
            try
            {
                _ownedTrayIcon.Dispose();
            }
            catch (Exception ex)
            {
                _log.Warn("트레이 아이콘 리소스를 정리하지 못했습니다: " + ex.Message);
            }
            _ownedTrayIcon = null;
            _trayIconKey = null;
        }

        _menu.Dispose();
        _dispatcher.Dispose();
    }

    private void CloseStatusForm()
    {
        var form = _statusForm;
        _statusForm = null;
        if (form is null)
            return;

        try
        {
            if (!form.IsDisposed)
                form.Close();
            form.Dispose();
        }
        catch (Exception ex)
        {
            _log.Warn("상태 창을 정리하지 못했습니다: " + ex.Message);
        }
    }
}
