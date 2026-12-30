namespace RcloneTray;

internal sealed class EnglishUiStrings : UiStrings
{
    private static readonly string NL = Environment.NewLine;
    public override string UiFontFamily => "Segoe UI";

    public override string ElevatedNotice =>
        "RcloneTray is running with administrator privileges." + NL + NL +
        "To make a drive mounted with --network-mode visible in normal Windows Explorer, " +
        "start RcloneTray again without administrator privileges.";
    public override string InvalidSettingsHeading => "RcloneTray's settings are invalid." + NL + NL;
    public override string AlreadyRunningNotice =>
        "RcloneTray is already running. Check for its icon in the notification area.";
    public override string UnexpectedErrorHeading => "An unexpected error occurred." + NL + NL;
    public override string StartupFailedHeading => "RcloneTray could not start." + NL + NL;
    public override string LogUnhandledUiException => "An unhandled UI thread exception occurred.";
    public override string LogFatalStartup => "A fatal error occurred while running RcloneTray.";

    public override string ErrorStartupRegistryOpen => "Could not open the Windows startup registry key.";
    public override string ErrorLanguageRegistryOpen =>
        "Could not open the registry key for the language setting.";
    public override string ErrorSettingsRegistryOpen =>
        "Could not open the registry key for the settings.";
    public override string ErrorStartupExecutableUnknown =>
        "The current executable path could not be determined, so startup registration could not be saved.";
    public override string ErrorJobCreate => "Could not create the Windows job object.";
    public override string ErrorJobConfigureKillOnClose =>
        "Could not configure the job object to terminate its processes when it closes.";
    public override string ErrorJobAssign => "Could not assign the rclone process to the job object.";
    public override string ErrorOptionEmpty(string name) => $"{name} must not be empty.";
    public override string ErrorRemoteFormat => "Remote must end with a colon, such as 'gcrypt:'.";
    public override string ErrorMountPointFormat => "MountPoint must be a drive letter in the form 'X:'.";
    public override string ErrorConfigFullPath => "ConfigFile must be a full path.";
    public override string ErrorStorageFullPath(string name) => $"{name} must be a full path.";
    public override string ErrorStoragePathIsFile(string name, string path) =>
        $"{name} points to a file: {path}";
    public override string ErrorStorageMustBeFile(string name, string path) =>
        $"{name} must be a file path: {path}";
    public override string ErrorStoragePathIsDirectory(string name, string path) =>
        $"{name} points to a folder: {path}";
    public override string ErrorStoragePathsOverlap(string name, string path) =>
        $"{name} overlaps another storage path: {path}";
    public override string ErrorRcAddressFormat(string address) =>
        $"The control API address format is invalid: {address}";
    public override string ErrorRcAddressLoopback =>
        "RcAddress must be a loopback address such as 127.0.0.1:5572. " +
        "Do not expose an unauthenticated RC server externally.";

    public override string InitialStatusSummary => "Stopped";
    public override string InitialStatusDetail => "The mount is stopped.";
    public override string TrayInitializingTooltip => "RcloneTray · Starting up";
    public override string TrayShuttingDownTooltip => "RcloneTray · Shutting down";
    public override string MenuStartMount => "Start mount";
    public override string MenuStartNow => "Start now";
    public override string MenuStopMount => "Stop mount";
    public override string MenuRestartMount => "Restart";
    public override string MenuShowStatus => "Show status";
    public override string MenuOpenDrive(string mountPoint) => $"Open {mountPoint} drive";
    public override string MenuOpenCacheFolder => "Open cache folder";
    public override string MenuViewLogs => "View logs";
    public override string MenuOpenRcloneLog => "Open rclone log";
    public override string MenuOpenTrayLog => "Open tray log";
    public override string MenuStartWithWindows => "Run at Windows startup";
    public override string MenuLanguage => "Language";
    public override string MenuLanguageEnglish => "English";
    public override string MenuLanguageKorean => "Korean";
    public override string MenuOptions => "Options...";
    public override string MenuExit => "Exit";
    public override string ErrorBalloonTitle => "RcloneTray error";
    public override string StartupSettingFailedTitle => "Startup setting failed";
    public override string LabelDrive => "drive";
    public override string LabelCacheFolder => "cache folder";
    public override string LabelRcloneLog => "rclone log";
    public override string LabelTrayLog => "tray log";
    public override string PathNotFound(string label, string path) =>
        $"The {label} could not be found.{NL}{path}";
    public override string OpenFailedTitle => "Open failed";
    public override string LogTrayInitialized => "Initializing the RcloneTray tray app.";
    public override string LogTrayOperationError => "An error occurred while running a tray menu action.";
    public override string LogTrayExitSelected => "The user chose to exit the tray app.";
    public override string LogTrayExitError => "An error occurred while shutting down the tray app.";
    public override string LogLanguageChanged(string language) => $"Switched the UI language to {language}.";
    public override string LogLanguageSaveFailed(string detail) =>
        "Could not save the language preference: " + detail;
    public override string LogLanguageSwitchError => "An error occurred while changing the UI language.";
    public override string LogTrayIconUpdateFailed(string detail) => "Could not update the tray icon: " + detail;
    public override string LogStartWithWindowsOn => "Enabled startup at Windows sign-in.";
    public override string LogStartWithWindowsOff => "Disabled startup at Windows sign-in.";
    public override string LogAutostartSettingFailed => "Could not update the startup-at-Windows-sign-in setting.";
    public override string LogOpenFailed(string label, string path) => $"Failed to open {label}: {path}";
    public override string LogBalloonFailed(string detail) => "Could not show the notification: " + detail;
    public override string LogAutoStartTimerCleanupFailed(string detail) =>
        "Could not clean up the auto-start timer: " + detail;
    public override string LogTrayIconCleanupFailed(string detail) =>
        "Could not clean up the tray icon: " + detail;
    public override string LogTrayIconResourceCleanupFailed(string detail) =>
        "Could not clean up tray icon resources: " + detail;
    public override string LogStatusFormCleanupFailed(string detail) =>
        "Could not clean up the status window: " + detail;

    public override string OptionsWindowTitle => "RcloneTray Options";
    public override string OptionsMountPointLabel => "Mount drive:";
    public override string OptionsMountPointHint => "Drive letter such as X:";
    public override string OptionsCacheFolderLabel => "Cache folder:";
    public override string OptionsBrowseButton => "Browse...";
    public override string OptionsFolderDialogDescription =>
        "Choose the folder where rclone stores its cache.";
    public override string OptionsLoggingLabel => "Write log files";
    public override string OptionsLoggingLocation(string path) =>
        "When enabled, logs are written to: " + path;
    public override string OptionsSaveButton => "Save";
    public override string OptionsCancelButton => "Cancel";
    public override string OptionsInvalidTitle => "Invalid settings";
    public override string LogOptionsChanged => "Applied the updated RcloneTray options.";

    public override string DurationZero => "0s";
    public override string DurationSeconds(int seconds) => $"{seconds}s";
    public override string DurationMinutes(int minutes, int seconds) => $"{minutes}m {seconds}s";
    public override string DurationHours(int hours, int minutes) => $"{hours}h {minutes}m";
    public override string DurationDays(int days, int hours) => $"{days}d {hours}h";
    public override string TooltipUploadingRate(int percent, string rate) =>
        $"RcloneTray · Syncing {percent}% · {rate}";
    public override string TooltipUploadingFiles(int percent, int activeFiles) =>
        $"RcloneTray · Syncing {percent}% · {activeFiles} uploading";
    public override string TooltipUploadingUnknown(int activeFiles) =>
        $"RcloneTray · Syncing · {activeFiles} uploading";
    public override string TooltipWaitingPercent(int percent, int pendingFiles) =>
        $"RcloneTray · Waiting to sync {percent}% · {pendingFiles}";
    public override string TooltipWaitingUnknown(int pendingFiles) =>
        $"RcloneTray · Waiting to sync · {pendingFiles}";
    public override string TooltipIdle => "RcloneTray · Mounted · No uploads";
    public override string TooltipDegraded => "RcloneTray · Mount needs attention";
    public override string TooltipStatus(string summary) => $"RcloneTray · {summary}";
    public override string MenuStatusUploading(int? percent) =>
        percent is int value
            ? $"Status: Mounted · Syncing {value}%"
            : "Status: Mounted · Syncing";
    public override string MenuStatusWaiting => "Status: Mounted · Waiting to sync";
    public override string MenuStatusIdle => "Status: Mounted · No uploads";
    public override string MenuStatusOther(string summary) => $"Status: {summary}";
    public override string ProgressIdleLastCompleted(string timestamp) =>
        $"Last upload completed {timestamp}";
    public override string ProgressIdleNoFiles => "No files are uploading or waiting.";
    public override string ProgressEta(string duration) => $"About {duration} remaining";
    public override string ProgressMeasuringSpeed => "Measuring speed";
    public override string ProgressActiveFiles(int active, int pending) =>
        $"{active}/{pending} uploading";
    public override string ProgressWaitingFiles(int pending) => $"{pending} waiting to upload";

    public override string StatusWindowTitle => "RcloneTray Status";
    public override string AccessibleActiveUploads => "Active uploads";
    public override string AccessibleSyncProgress => "Sync progress";
    public override string ColumnFile => "File";
    public override string ColumnProgress => "Progress";
    public override string ColumnTransferred => "Transferred";
    public override string ColumnSpeed => "Speed";
    public override string SectionActiveUploads => "Active uploads";
    public override string NoActiveUploads => "No active uploads.";
    public override string InitialSyncHeadline => "Preparing mount";
    public override string PreparingSyncInfo => "Preparing sync details.";
    public override string PhaseDegradedHeadline => "Mount needs attention";
    public override string PhaseFaultedHeadline => "Automatic retry pending";
    public override string PhaseStoppedHeadline => "Mount stopped";
    public override string PhaseStartingHeadline => "Starting mount";
    public override string PhaseStoppingHeadline => "Stopping mount";
    public override string RetryCountdown(int seconds) => $"in {seconds}s";
    public override string ProcessNotRunning => "Not running";
    public override string NoneValue => "None";
    public override string Calculating => "Calculating";
    public override string CacheFilesSummary(int files, int errors, bool outOfSpace) =>
        $"{(files == 1 ? "1 file" : $"{files} files")} · " +
        $"{(errors == 1 ? "1 error" : $"{errors} errors")}" +
        (outOfSpace ? " · out of space" : string.Empty);
    public override string SyncUploadingHeadline => "Syncing";
    public override string SyncUploadingMode => "Syncing (uploading)";
    public override string SyncWaitingHeadline => "Waiting to sync";
    public override string SyncWaitingMode => "Waiting to sync";
    public override string SyncWaitingPercentFallback => "Waiting";
    public override string SyncNoUploadsHeadline => "No uploads";
    public override string SyncNothingWaiting => "Nothing waiting";
    public override string UploadQueueSummary(int active, int queued) =>
        $"{active} uploading · {queued} queued";
    public override string InfoStatus => "Status";
    public override string InfoProgress => "Progress";
    public override string InfoTransferred => "Transferred";
    public override string InfoSpeed => "Speed";
    public override string InfoRemaining => "Time left";
    public override string InfoUploadFiles => "Upload files";
    public override string InfoLastCompleted => "Last completed";
    public override string HeadingSync => "Sync";
    public override string InfoMount => "Mount";
    public override string InfoMountedSince => "Mounted since";
    public override string InfoVfsCache => "VFS cache";
    public override string InfoCacheFiles => "Cache files";
    public override string InfoControlApi => "Control API";
    public override string InfoNextRetry => "Next retry";
    public override string HeadingMountCache => "Mount & cache";
    public override string InfoVfsCachePath => "VFS cache: ";
    public override string InfoRcloneLogPath => "rclone log: ";
    public override string InfoTrayLogPath => "tray log: ";
    public override string InfoLoggingOff => "Logging is disabled.";
    public override string InfoVersion => "Version";
    public override string ButtonClose => "Close";
    public override string ButtonViewLogs => "View logs";
    public override string ButtonOpenCacheFolder => "Open cache folder";
    public override string ButtonOpenDrive => "Open drive";
    public override string ProblemRcloneRetrying => "rclone is retrying.";
    public override string ProblemRcloneErrors(int count) => $"rclone errors so far: {count}";
    public override string ProblemCacheOutOfSpace => "The VFS cache is out of space.";
    public override string ProblemCacheErroredFiles(int count) => $"Errored cache files: {count}";
    public override string NoTransfersWaitingToStart =>
        "Files are queued for upload, but none has started transferring yet.";
    public override string NoTransfersPreparing => "Preparing uploads.";
    public override string NoTransfersMountedOnly => "Shown while the mount is running.";

    public override string StatusStoppedSummary => "Stopped";
    public override string StatusStoppedDetail => "The mount is stopped.";
    public override string StatusStoppingSummary => "Stopping";
    public override string StatusStoppingDetail => "Safely unmounting.";
    public override string StatusRestartingSummary => "Restarting";
    public override string StatusRestartingDetail => "Unmounting the existing mount.";
    public override string StatusShuttingDownSummary => "Shutting down";
    public override string StatusShuttingDownDetail => "Safely unmounting.";
    public override string StatusDegradedRcSummary => "Control API not responding";
    public override string StatusDegradedRcDetail =>
        "Could not reach the rclone control API. Checking for automatic recovery.";
    public override string StatusDegradedMountSummary => "Checking mount";
    public override string StatusDegradedMountDetail(string mountPoint) =>
        $"The {mountPoint} drive cannot be accessed. Checking again shortly.";
    public override string StatusStartingSummary => "Starting";
    public override string StatusStartingDetail => "Preparing the rclone mount.";
    public override string StatusMountedSummary => "Mounted";
    public override string StatusMountedDetail(string mountPoint) => $"The {mountPoint} drive is available.";
    public override string StatusRetrySummary(int seconds) => $"Retrying in {seconds}s";
    public override string StatusRetryDetail(string reason, int seconds) =>
        $"{reason} Retrying automatically in {seconds}s.";
    public override string NoticeMountReady(string mountPoint) => $"The {mountPoint} drive is ready.";
    public override string NoticeRetry(string reason, int seconds) =>
        $"{reason}{NL}Retrying automatically in {seconds}s.";
    public override string ReasonProcessStatusUnknown => "Could not check the rclone process state.";
    public override string ReasonProcessExited(int exitCode) =>
        $"rclone exited unexpectedly (exit code {exitCode}).";
    public override string ReasonMountStartupTimeout =>
        "rclone did not prepare its mount within the time limit.";
    public override string ReasonRcUnresponsive => "rclone's control API is not responding.";
    public override string ReasonDriveStartupTimeout =>
        "rclone did not prepare its mount drive within the time limit.";
    public override string ReasonMountInaccessible => "The mount drive is no longer accessible.";
    public override string ReasonLaunchFailed(string detail) => "Could not start rclone: " + detail;
    public override string ErrorVfsStatsResponseEmpty =>
        "The rclone control API returned an empty VFS stats response.";
    public override string ErrorVfsQueueResponseEmpty =>
        "The rclone control API returned an empty VFS upload queue response.";
    public override string ErrorTransferStatsResponseEmpty =>
        "The rclone control API returned an empty transfer stats response.";
    public override string ErrorRcloneConfigNotFound(string path) =>
        $"The rclone configuration file was not found: {path}";
    public override string ErrorRcloneLogDirectory(string path) =>
        $"Could not resolve the rclone log directory: {path}";
    public override string ErrorRcloneProcessStart => "Could not start the rclone process.";
    public override string LogStartingMountRequest => "Processing a mount start request.";
    public override string LogStoppingForUser => "Stopping the mount at the user's request.";
    public override string LogMountStopped => "The mount has been stopped.";
    public override string LogRestartingForUser => "Restarting the mount at the user's request.";
    public override string LogShutdownStarting =>
        "Starting tray app shutdown. Safely unmounting the drive.";
    public override string LogRcloneCleanupFinished => "Finished cleaning up rclone.";
    public override string LogShutdownError => "An error occurred while shutting down rclone.";
    public override string LogFinalCleanupError => "An error occurred during final rclone cleanup.";
    public override string LogMonitorShutdownError => "An error occurred while stopping the monitor task.";
    public override string LogMonitorUnexpectedError =>
        "An unhandled error occurred while checking rclone status.";
    public override string LogScheduledRetryStart(int attempt) =>
        $"Starting a scheduled automatic retry (attempt {attempt}).";
    public override string LogRetryCounterReset =>
        "The mount reached a stable state; resetting the automatic retry count.";
    public override string LogProcessStateCheckFailed(string detail) =>
        "Could not check the rclone process state: " + detail;
    public override string LogProcessExited(int exitCode) =>
        $"The rclone process exited. Exit code={exitCode}";
    public override string LogRcCheckFailed(int count, string detail) =>
        $"rclone control API health check failed ({count} consecutive failures): {detail}";
    public override string LogQueueStatsRecovered => "Receiving VFS upload queue statistics again.";
    public override string LogQueueStatsFailed(string detail) =>
        "Could not get VFS upload queue statistics. Showing file counts only: " + detail;
    public override string LogTransferStatsRecovered => "Receiving transfer statistics again.";
    public override string LogTransferStatsFailed(string detail) =>
        "Could not get transfer statistics. Pausing progress calculation: " + detail;
    public override string LogLaunchFailed => "Could not start the rclone mount.";
    public override string LogCleanupAfterLaunchFailed(string detail) =>
        "Error cleaning up rclone after a launch failure: " + detail;
    public override string LogRcloneExecutable(string path) => "rclone executable: " + path;
    public override string LogRcloneCommand(string arguments) => "rclone command: " + arguments;
    public override string LogRcloneStarted(int processId) =>
        $"Started the rclone process. PID={processId}";
    public override string LogRestartingMount(string reason) => "Restarting the rclone mount: " + reason;
    public override string LogRetryScheduled(int seconds, int attempt, string reason) =>
        $"Scheduled an automatic retry in {seconds}s (attempt {attempt}). Reason: {reason}";
    public override string LogQuitRequested => "Requesting rclone to exit (core/quit).";
    public override string LogQuitFailed(string detail) => "The rclone quit request failed: " + detail;
    public override string LogQuitTimedOut =>
        "rclone did not exit within the time limit; terminating the job object.";
    public override string LogJobTerminateFailed(int errorCode) =>
        $"Could not terminate the rclone job object. Win32 error={errorCode}";
    public override string LogJobTerminateError(string detail) =>
        "Error terminating the rclone job object: " + detail;
    public override string LogKillProcessError(string detail) =>
        "Error forcibly ending the rclone process: " + detail;
    public override string LogWaitForExitError(string detail) =>
        "Error while waiting for rclone to exit: " + detail;
    public override string LogDisposeProcessError(string detail) =>
        "Error disposing the rclone process object: " + detail;
    public override string LogDisposeJobError(string detail) =>
        "Error disposing the job object: " + detail;
    public override string LogStatusHandlerError =>
        "An error occurred while handling a status change notification.";
    public override string LogNoticeHandlerError =>
        "An error occurred while handling a notification.";

    public override string ErrorVfsStatsParse =>
        "Could not read the rclone control API's VFS stats response.";
    public override string ErrorVfsQueueParse =>
        "Could not read the rclone control API's VFS upload queue response.";
    public override string ErrorTransferStatsParse =>
        "Could not read the rclone control API's transfer stats response.";
    public override string ErrorRcTimeout(string endpoint) =>
        $"The rclone control API ({endpoint}) timed out.";
    public override string ErrorRcConnect(string endpoint, string detail) =>
        $"Could not connect to the rclone control API ({endpoint}): {detail}";
    public override string ErrorRcReadTimeout(string endpoint) =>
        $"Timed out reading the rclone control API ({endpoint}) response.";
    public override string ErrorRcRead(string endpoint, string detail) =>
        $"Could not read the rclone control API ({endpoint}) response: {detail}";
    public override string ErrorRcStatus(string endpoint, int statusCode, string detail) =>
        $"The rclone control API ({endpoint}) returned error {statusCode}: {detail}";
    public override string EmptyResponseBody => "No response body";

    public override string ErrorRclonePathEmpty => "The rclone executable path is empty.";
    public override string ErrorRcloneFileNotFound(string path) =>
        $"The rclone executable was not found: {path}";
    public override string ErrorRcloneNotFoundHelp(string requested) =>
        $"'{requested}' was not found. Install rclone, or set TrayOptions.RcloneExecutable " +
        "to the full path of rclone.exe.";
}
