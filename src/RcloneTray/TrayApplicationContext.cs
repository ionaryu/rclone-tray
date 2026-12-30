using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace RcloneTray;

internal sealed class TrayApplicationContext : ApplicationContext
{
    private static UiStrings T => Ui.Strings;

    private const int TooltipMaxLength = 63;
    private const int BalloonTitleMaxLength = 63;
    private const int BalloonTextMaxLength = 255;
    private const int BalloonTimeoutMs = 5000;

    private TrayOptions _options;
    private TrayLog _log;
    private RcloneMountService _service;
    private readonly Control _dispatcher;
    private readonly ContextMenuStrip _menu;
    private readonly NotifyIcon _notifyIcon;
    private readonly System.Windows.Forms.Timer _autoStartTimer;
    private StatusForm? _statusForm;
    private Icon? _ownedTrayIcon;
    private string? _trayIconKey;

    private readonly ToolStripMenuItem _statusItem;
    private readonly ToolStripMenuItem _versionItem;
    private readonly ToolStripMenuItem _startItem;
    private readonly ToolStripMenuItem _stopItem;
    private readonly ToolStripMenuItem _restartItem;
    private readonly ToolStripMenuItem _showStatusItem;
    private readonly ToolStripMenuItem _openDriveItem;
    private readonly ToolStripMenuItem _openCacheItem;
    private readonly ToolStripMenuItem _viewLogsItem;
    private readonly ToolStripMenuItem _openRcloneLogItem;
    private readonly ToolStripMenuItem _openTrayLogItem;
    private readonly ToolStripMenuItem _languageItem;
    private readonly ToolStripMenuItem _englishItem;
    private readonly ToolStripMenuItem _koreanItem;
    private readonly ToolStripMenuItem _optionsItem;
    private readonly ToolStripMenuItem _startupItem;
    private readonly ToolStripMenuItem _exitItem;

    private ServiceStatus _lastStatus;
    private bool _uiBusy;
    private volatile bool _exiting;
    private volatile bool _disposed;

    public TrayApplicationContext(TrayOptions options, TrayLog log)
    {
        var text = Ui.Strings;
        _options = options;
        _log = log;
        _lastStatus = new ServiceStatus(MountPhase.Stopped, text.InitialStatusSummary, text.InitialStatusDetail);
        _log.Info(text.LogTrayInitialized);

        _service = new RcloneMountService(options, log);

        // A hidden control provides the UI thread's message queue for
        // BeginInvoke calls coming from the service's background monitor.
        _dispatcher = new Control();
        _ = _dispatcher.Handle;

        _statusItem = new ToolStripMenuItem(StatusPresentation.BuildMenuStatus(_lastStatus)) { Enabled = false };
        _versionItem = new ToolStripMenuItem("RcloneTray " + AppVersion.Display) { Enabled = false };
        _startItem = new ToolStripMenuItem(text.MenuStartMount);
        _stopItem = new ToolStripMenuItem(text.MenuStopMount);
        _restartItem = new ToolStripMenuItem(text.MenuRestartMount);
        _showStatusItem = new ToolStripMenuItem(text.MenuShowStatus);
        _openDriveItem = new ToolStripMenuItem(text.MenuOpenDrive(_options.MountPoint));
        _openCacheItem = new ToolStripMenuItem(text.MenuOpenCacheFolder);
        _viewLogsItem = new ToolStripMenuItem(text.MenuViewLogs);
        _openRcloneLogItem = new ToolStripMenuItem(text.MenuOpenRcloneLog);
        _openTrayLogItem = new ToolStripMenuItem(text.MenuOpenTrayLog);
        _languageItem = new ToolStripMenuItem(text.MenuLanguage);
        _englishItem = new ToolStripMenuItem(text.MenuLanguageEnglish);
        _koreanItem = new ToolStripMenuItem(text.MenuLanguageKorean);
        _optionsItem = new ToolStripMenuItem(text.MenuOptions);
        _startupItem = new ToolStripMenuItem(text.MenuStartWithWindows)
        {
            CheckOnClick = true,
            Checked = StartupRegistration.IsEnabled()
        };
        _exitItem = new ToolStripMenuItem(text.MenuExit);

        _startItem.Click += async (_, _) => await RunActionAsync(_service.StartAsync);
        _stopItem.Click += async (_, _) => await RunActionAsync(_service.StopAsync);
        _restartItem.Click += async (_, _) => await RunActionAsync(_service.RestartAsync);
        _showStatusItem.Click += (_, _) => ShowStatusDetails();
        _openDriveItem.Click += (_, _) => OpenDrive();
        _openCacheItem.Click += (_, _) => OpenPath(_options.CacheDir, isDirectory: true, T.LabelCacheFolder);
        _openRcloneLogItem.Click += (_, _) => OpenPath(_options.LogFile, isDirectory: false, T.LabelRcloneLog);
        _openTrayLogItem.Click += (_, _) => OpenPath(_options.AppLogFile, isDirectory: false, T.LabelTrayLog);
        _englishItem.Click += async (_, _) => await ChangeLanguageAsync(UiLanguage.English);
        _koreanItem.Click += async (_, _) => await ChangeLanguageAsync(UiLanguage.Korean);
        _optionsItem.Click += async (_, _) => await ShowOptionsAsync();
        _startupItem.Click += OnStartupItemClick;
        _exitItem.Click += async (_, _) => await ExitAsync();

        _viewLogsItem.DropDownItems.Add(_openRcloneLogItem);
        _viewLogsItem.DropDownItems.Add(_openTrayLogItem);
        _languageItem.DropDownItems.Add(_englishItem);
        _languageItem.DropDownItems.Add(_koreanItem);

        _menu = new ContextMenuStrip();
        _menu.Items.AddRange(new ToolStripItem[]
        {
            _statusItem,
            _versionItem,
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
            _languageItem,
            _optionsItem,
            _startupItem,
            new ToolStripSeparator(),
            _exitItem
        });
        _menu.Opening += (_, _) => UpdateMenuState();

        _notifyIcon = new NotifyIcon
        {
            Icon = SystemIcons.Information,
            Text = LimitLength(text.TrayInitializingTooltip, TooltipMaxLength),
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
            _log.Error(T.LogTrayOperationError, ex);
            ShowBalloon(T.ErrorBalloonTitle, ex.Message, ToolTipIcon.Error);
        }
        finally
        {
            _uiBusy = false;
            if (!_exiting && !_disposed)
                ApplyStatus(_service.CurrentStatus);
        }
    }

    private async Task ChangeLanguageAsync(UiLanguage language)
    {
        if (_exiting || _disposed || _uiBusy || Ui.Language == language)
        {
            UpdateMenuState();
            return;
        }

        _uiBusy = true;
        UpdateMenuState();
        try
        {
            Ui.SetLanguage(language);
            try
            {
                Ui.SaveLanguage(language);
            }
            catch (Exception ex)
            {
                _log.Warn(T.LogLanguageSaveFailed(ex.Message));
            }

            _log.Info(T.LogLanguageChanged(language == UiLanguage.Korean ? T.MenuLanguageKorean : T.MenuLanguageEnglish));
            await _service.RefreshLocalizedStatusAsync();

            _uiBusy = false;
            ApplyStatus(_service.CurrentStatus);

            // The status window builds its labels and fonts at construction, so
            // rebuild it in place under the new language if it is still open.
            if (_statusForm is { IsDisposed: false, Visible: true } form)
                ReopenStatusForm(form.Bounds, form.WindowState);
        }
        catch (Exception ex)
        {
            _log.Error(T.LogLanguageSwitchError, ex);
            ShowBalloon(T.ErrorBalloonTitle, ex.Message, ToolTipIcon.Error);
        }
        finally
        {
            _uiBusy = false;
            if (!_exiting && !_disposed)
                UpdateMenuState();
        }
    }

    private async Task ExitAsync()
    {
        if (_exiting)
            return;

        _exiting = true;
        _autoStartTimer.Stop();
        _log.Info(T.LogTrayExitSelected);

        if (!_disposed)
        {
            _notifyIcon.Text = LimitLength(T.TrayShuttingDownTooltip, TooltipMaxLength);
            UpdateMenuState();
        }

        try
        {
            await _service.ShutdownAsync();
        }
        catch (Exception ex)
        {
            _log.Error(T.LogTrayExitError, ex);
        }

        CloseStatusForm();
        if (_disposed)
            return;

        _notifyIcon.Visible = false;
        ExitThread();
    }

    private async Task ShowOptionsAsync()
    {
        if (_exiting || _disposed || _uiBusy)
            return;

        _uiBusy = true;
        UpdateMenuState();
        try
        {
            using var dialog = new OptionsForm(_options);
            if (dialog.ShowDialog() == DialogResult.OK && dialog.ResultOptions is { } newOptions)
                await ApplyOptionsAsync(newOptions);
        }
        catch (Exception ex)
        {
            _log.Error(T.LogTrayOperationError, ex);
            ShowBalloon(T.ErrorBalloonTitle, ex.Message, ToolTipIcon.Error);
        }
        finally
        {
            _uiBusy = false;
            if (!_exiting && !_disposed)
                UpdateMenuState();
        }
    }

    private async Task ApplyOptionsAsync(TrayOptions newOptions)
    {
        var wasRunning = _lastStatus.Phase is not MountPhase.Stopped;
        Rectangle? statusBounds = null;
        FormWindowState? statusState = null;
        if (_statusForm is { IsDisposed: false, Visible: true } openStatus)
        {
            statusBounds = openStatus.Bounds;
            statusState = openStatus.WindowState;
        }

        _service.StatusChanged -= OnServiceStatusChanged;
        _service.Notice -= OnServiceNotice;
        await _service.ShutdownAsync();

        _options = newOptions;
        _log = new TrayLog(newOptions.AppLogFile, newOptions.LoggingEnabled);
        _service = new RcloneMountService(newOptions, _log);
        _service.StatusChanged += OnServiceStatusChanged;
        _service.Notice += OnServiceNotice;
        _log.Info(T.LogOptionsChanged);

        CloseStatusForm();
        if (statusBounds is { } bounds && statusState is { } windowState)
            ReopenStatusForm(bounds, windowState);

        ApplyStatus(_service.CurrentStatus);
        if (wasRunning)
        {
            await _service.StartAsync();
            if (!_exiting && !_disposed)
                ApplyStatus(_service.CurrentStatus);
        }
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
            _log.Warn(T.LogTrayIconUpdateFailed(ex.Message));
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
        _versionItem.Text = "RcloneTray " + AppVersion.Display;
        _startItem.Text = phase == MountPhase.Faulted ? T.MenuStartNow : T.MenuStartMount;
        _startItem.Enabled = !busy && phase is (MountPhase.Stopped or MountPhase.Faulted);
        _stopItem.Enabled = !busy && phase is (MountPhase.Starting or MountPhase.Mounted or MountPhase.Degraded or MountPhase.Faulted);
        _restartItem.Enabled = !busy && phase is (MountPhase.Starting or MountPhase.Mounted or MountPhase.Degraded or MountPhase.Faulted);
        _showStatusItem.Enabled = !_exiting;
        _openDriveItem.Enabled = !busy && phase is (MountPhase.Mounted or MountPhase.Degraded);
        _openCacheItem.Enabled = !_exiting && Directory.Exists(_options.CacheDir);
        _openDriveItem.Text = T.MenuOpenDrive(_options.MountPoint);
        _openRcloneLogItem.Enabled = !_exiting && _options.LoggingEnabled && File.Exists(_options.LogFile);
        _openTrayLogItem.Enabled = !_exiting && _options.LoggingEnabled && File.Exists(_options.AppLogFile);
        _viewLogsItem.Enabled = !_exiting && _options.LoggingEnabled &&
                                (_openRcloneLogItem.Enabled || _openTrayLogItem.Enabled);
        _optionsItem.Text = T.MenuOptions;
        _optionsItem.Enabled = !busy;
        _languageItem.Text = T.MenuLanguage;
        _englishItem.Text = T.MenuLanguageEnglish;
        _koreanItem.Text = T.MenuLanguageKorean;
        _englishItem.Checked = Ui.Language == UiLanguage.English;
        _koreanItem.Checked = Ui.Language == UiLanguage.Korean;
        _languageItem.Enabled = !busy;
        _englishItem.Enabled = !busy;
        _koreanItem.Enabled = !busy;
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
                ? T.LogStartWithWindowsOn
                : T.LogStartWithWindowsOff);
        }
        catch (Exception ex)
        {
            _startupItem.Checked = !_startupItem.Checked;
            _log.Error(T.LogAutostartSettingFailed, ex);
            ShowBalloon(T.StartupSettingFailedTitle, ex.Message, ToolTipIcon.Error);
        }
    }

    private void OnIconActivated()
    {
        if (_exiting || _disposed)
            return;

        ShowStatusDetails();
    }

    private void OpenDrive() =>
        OpenPath(_options.MountPoint + Path.DirectorySeparatorChar, isDirectory: true, T.LabelDrive);

    private void OpenPath(string path, bool isDirectory, string label)
    {
        if (_exiting || _disposed)
            return;

        var exists = isDirectory ? Directory.Exists(path) : File.Exists(path);
        if (!exists)
        {
            UpdateMenuState();
            ShowBalloon("RcloneTray", T.PathNotFound(label, path), ToolTipIcon.Warning);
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
            _log.Error(T.LogOpenFailed(label, path), ex);
            ShowBalloon(T.OpenFailedTitle, ex.Message, ToolTipIcon.Error);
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

        var form = CreateStatusForm();
        form.Show();
        form.Activate();
    }

    private StatusForm CreateStatusForm()
    {
        var form = new StatusForm(_options, _lastStatus, OpenDrive, OpenCacheFromForm, OpenLogsFromForm);
        _statusForm = form;
        form.FormClosed += (_, _) =>
        {
            if (ReferenceEquals(_statusForm, form))
                _statusForm = null;
        };
        return form;
    }

    private void ReopenStatusForm(Rectangle bounds, FormWindowState windowState)
    {
        CloseStatusForm();
        var form = CreateStatusForm();
        form.StartPosition = FormStartPosition.Manual;
        form.Bounds = bounds;
        form.Show();
        if (windowState == FormWindowState.Maximized)
            form.WindowState = FormWindowState.Maximized;
        else if (windowState == FormWindowState.Minimized)
            form.WindowState = FormWindowState.Minimized;
    }

    private void OpenCacheFromForm() => OpenPath(_options.CacheDir, isDirectory: true, T.LabelCacheFolder);

    private void OpenLogsFromForm()
    {
        if (_exiting || _disposed || !_options.LoggingEnabled)
            return;
        if (File.Exists(_options.LogFile))
            OpenPath(_options.LogFile, isDirectory: false, T.LabelRcloneLog);
        if (!_exiting && !_disposed && File.Exists(_options.AppLogFile))
            OpenPath(_options.AppLogFile, isDirectory: false, T.LabelTrayLog);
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
            _log.Warn(T.LogBalloonFailed(ex.Message));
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
            _log.Warn(T.LogAutoStartTimerCleanupFailed(ex.Message));
        }

        try
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
        }
        catch (Exception ex)
        {
            _log.Warn(T.LogTrayIconCleanupFailed(ex.Message));
        }

        if (_ownedTrayIcon is not null)
        {
            try
            {
                _ownedTrayIcon.Dispose();
            }
            catch (Exception ex)
            {
                _log.Warn(T.LogTrayIconResourceCleanupFailed(ex.Message));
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
            _log.Warn(T.LogStatusFormCleanupFailed(ex.Message));
        }
    }
}
