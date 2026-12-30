namespace RcloneTray;

/// <summary>
/// Every user-facing string in the app (including diagnostic log sentences and
/// exception text). Keeping both languages in one typed contract makes a
/// missing translation a compile-time error.
/// </summary>
internal abstract class UiStrings
{
    public abstract string UiFontFamily { get; }

    // Dialogs and fatal errors.
    public abstract string ElevatedNotice { get; }
    public abstract string InvalidSettingsHeading { get; }
    public abstract string AlreadyRunningNotice { get; }
    public abstract string UnexpectedErrorHeading { get; }
    public abstract string StartupFailedHeading { get; }
    public abstract string LogUnhandledUiException { get; }
    public abstract string LogFatalStartup { get; }

    // Startup registration, Win32 job objects, and option validation.
    public abstract string ErrorStartupRegistryOpen { get; }
    public abstract string ErrorLanguageRegistryOpen { get; }
    public abstract string ErrorSettingsRegistryOpen { get; }
    public abstract string ErrorStartupExecutableUnknown { get; }
    public abstract string ErrorJobCreate { get; }
    public abstract string ErrorJobConfigureKillOnClose { get; }
    public abstract string ErrorJobAssign { get; }
    public abstract string ErrorOptionEmpty(string name);
    public abstract string ErrorRemoteFormat { get; }
    public abstract string ErrorMountPointFormat { get; }
    public abstract string ErrorConfigFullPath { get; }
    public abstract string ErrorStorageFullPath(string name);
    public abstract string ErrorStoragePathIsFile(string name, string path);
    public abstract string ErrorStorageMustBeFile(string name, string path);
    public abstract string ErrorStoragePathIsDirectory(string name, string path);
    public abstract string ErrorStoragePathsOverlap(string name, string path);
    public abstract string ErrorRcAddressFormat(string address);
    public abstract string ErrorRcAddressLoopback { get; }

    // Tray icon, menu, and balloons.
    public abstract string InitialStatusSummary { get; }
    public abstract string InitialStatusDetail { get; }
    public abstract string TrayInitializingTooltip { get; }
    public abstract string TrayShuttingDownTooltip { get; }
    public abstract string MenuStartMount { get; }
    public abstract string MenuStartNow { get; }
    public abstract string MenuStopMount { get; }
    public abstract string MenuRestartMount { get; }
    public abstract string MenuShowStatus { get; }
    public abstract string MenuOpenDrive(string mountPoint);
    public abstract string MenuOpenCacheFolder { get; }
    public abstract string MenuViewLogs { get; }
    public abstract string MenuOpenRcloneLog { get; }
    public abstract string MenuOpenTrayLog { get; }
    public abstract string MenuStartWithWindows { get; }
    public abstract string MenuLanguage { get; }
    public abstract string MenuLanguageEnglish { get; }
    public abstract string MenuLanguageKorean { get; }
    public abstract string MenuOptions { get; }
    public abstract string MenuExit { get; }
    public abstract string ErrorBalloonTitle { get; }
    public abstract string StartupSettingFailedTitle { get; }
    public abstract string LabelDrive { get; }
    public abstract string LabelCacheFolder { get; }
    public abstract string LabelRcloneLog { get; }
    public abstract string LabelTrayLog { get; }
    public abstract string PathNotFound(string label, string path);
    public abstract string OpenFailedTitle { get; }
    public abstract string LogTrayInitialized { get; }
    public abstract string LogTrayOperationError { get; }
    public abstract string LogTrayExitSelected { get; }
    public abstract string LogTrayExitError { get; }
    public abstract string LogLanguageChanged(string language);
    public abstract string LogLanguageSaveFailed(string detail);
    public abstract string LogLanguageSwitchError { get; }
    public abstract string LogTrayIconUpdateFailed(string detail);
    public abstract string LogStartWithWindowsOn { get; }
    public abstract string LogStartWithWindowsOff { get; }
    public abstract string LogAutostartSettingFailed { get; }
    public abstract string LogOpenFailed(string label, string path);
    public abstract string LogBalloonFailed(string detail);
    public abstract string LogAutoStartTimerCleanupFailed(string detail);
    public abstract string LogTrayIconCleanupFailed(string detail);
    public abstract string LogTrayIconResourceCleanupFailed(string detail);
    public abstract string LogStatusFormCleanupFailed(string detail);

    // Options window.
    public abstract string OptionsWindowTitle { get; }
    public abstract string OptionsMountPointLabel { get; }
    public abstract string OptionsMountPointHint { get; }
    public abstract string OptionsCacheFolderLabel { get; }
    public abstract string OptionsBrowseButton { get; }
    public abstract string OptionsFolderDialogDescription { get; }
    public abstract string OptionsLoggingLabel { get; }
    public abstract string OptionsLoggingLocation(string path);
    public abstract string OptionsSaveButton { get; }
    public abstract string OptionsCancelButton { get; }
    public abstract string OptionsInvalidTitle { get; }
    public abstract string LogOptionsChanged { get; }

    // Status presentation: durations, hover text, menu status, progress details.
    public abstract string DurationZero { get; }
    public abstract string DurationSeconds(int seconds);
    public abstract string DurationMinutes(int minutes, int seconds);
    public abstract string DurationHours(int hours, int minutes);
    public abstract string DurationDays(int days, int hours);
    public abstract string TooltipUploadingRate(int percent, string rate);
    public abstract string TooltipUploadingFiles(int percent, int activeFiles);
    public abstract string TooltipUploadingUnknown(int activeFiles);
    public abstract string TooltipWaitingPercent(int percent, int pendingFiles);
    public abstract string TooltipWaitingUnknown(int pendingFiles);
    public abstract string TooltipIdle { get; }
    public abstract string TooltipDegraded { get; }
    public abstract string TooltipStatus(string summary);
    public abstract string MenuStatusUploading(int? percent);
    public abstract string MenuStatusWaiting { get; }
    public abstract string MenuStatusIdle { get; }
    public abstract string MenuStatusOther(string summary);
    public abstract string ProgressIdleLastCompleted(string timestamp);
    public abstract string ProgressIdleNoFiles { get; }
    public abstract string ProgressEta(string duration);
    public abstract string ProgressMeasuringSpeed { get; }
    public abstract string ProgressActiveFiles(int active, int pending);
    public abstract string ProgressWaitingFiles(int pending);

    // Live status window.
    public abstract string StatusWindowTitle { get; }
    public abstract string AccessibleActiveUploads { get; }
    public abstract string AccessibleSyncProgress { get; }
    public abstract string ColumnFile { get; }
    public abstract string ColumnProgress { get; }
    public abstract string ColumnTransferred { get; }
    public abstract string ColumnSpeed { get; }
    public abstract string SectionActiveUploads { get; }
    public abstract string NoActiveUploads { get; }
    public abstract string InitialSyncHeadline { get; }
    public abstract string PreparingSyncInfo { get; }
    public abstract string PhaseDegradedHeadline { get; }
    public abstract string PhaseFaultedHeadline { get; }
    public abstract string PhaseStoppedHeadline { get; }
    public abstract string PhaseStartingHeadline { get; }
    public abstract string PhaseStoppingHeadline { get; }
    public abstract string RetryCountdown(int seconds);
    public abstract string ProcessNotRunning { get; }
    public abstract string NoneValue { get; }
    public abstract string Calculating { get; }
    public abstract string CacheFilesSummary(int files, int errors, bool outOfSpace);
    public abstract string SyncUploadingHeadline { get; }
    public abstract string SyncUploadingMode { get; }
    public abstract string SyncWaitingHeadline { get; }
    public abstract string SyncWaitingMode { get; }
    public abstract string SyncWaitingPercentFallback { get; }
    public abstract string SyncNoUploadsHeadline { get; }
    public abstract string SyncNothingWaiting { get; }
    public abstract string UploadQueueSummary(int active, int queued);
    public abstract string InfoStatus { get; }
    public abstract string InfoProgress { get; }
    public abstract string InfoTransferred { get; }
    public abstract string InfoSpeed { get; }
    public abstract string InfoRemaining { get; }
    public abstract string InfoUploadFiles { get; }
    public abstract string InfoLastCompleted { get; }
    public abstract string HeadingSync { get; }
    public abstract string InfoMount { get; }
    public abstract string InfoMountedSince { get; }
    public abstract string InfoVfsCache { get; }
    public abstract string InfoCacheFiles { get; }
    public abstract string InfoControlApi { get; }
    public abstract string InfoNextRetry { get; }
    public abstract string HeadingMountCache { get; }
    public abstract string InfoVfsCachePath { get; }
    public abstract string InfoRcloneLogPath { get; }
    public abstract string InfoTrayLogPath { get; }
    public abstract string InfoLoggingOff { get; }
    public abstract string InfoVersion { get; }
    public abstract string ButtonClose { get; }
    public abstract string ButtonViewLogs { get; }
    public abstract string ButtonOpenCacheFolder { get; }
    public abstract string ButtonOpenDrive { get; }
    public abstract string ProblemRcloneRetrying { get; }
    public abstract string ProblemRcloneErrors(int count);
    public abstract string ProblemCacheOutOfSpace { get; }
    public abstract string ProblemCacheErroredFiles(int count);
    public abstract string NoTransfersWaitingToStart { get; }
    public abstract string NoTransfersPreparing { get; }
    public abstract string NoTransfersMountedOnly { get; }

    // Mount service state, notices, recovery reasons, exceptions, and logs.
    public abstract string StatusStoppedSummary { get; }
    public abstract string StatusStoppedDetail { get; }
    public abstract string StatusStoppingSummary { get; }
    public abstract string StatusStoppingDetail { get; }
    public abstract string StatusRestartingSummary { get; }
    public abstract string StatusRestartingDetail { get; }
    public abstract string StatusShuttingDownSummary { get; }
    public abstract string StatusShuttingDownDetail { get; }
    public abstract string StatusDegradedRcSummary { get; }
    public abstract string StatusDegradedRcDetail { get; }
    public abstract string StatusDegradedMountSummary { get; }
    public abstract string StatusDegradedMountDetail(string mountPoint);
    public abstract string StatusStartingSummary { get; }
    public abstract string StatusStartingDetail { get; }
    public abstract string StatusMountedSummary { get; }
    public abstract string StatusMountedDetail(string mountPoint);
    public abstract string StatusRetrySummary(int seconds);
    public abstract string StatusRetryDetail(string reason, int seconds);
    public abstract string NoticeMountReady(string mountPoint);
    public abstract string NoticeRetry(string reason, int seconds);
    public abstract string ReasonProcessStatusUnknown { get; }
    public abstract string ReasonProcessExited(int exitCode);
    public abstract string ReasonMountStartupTimeout { get; }
    public abstract string ReasonRcUnresponsive { get; }
    public abstract string ReasonDriveStartupTimeout { get; }
    public abstract string ReasonMountInaccessible { get; }
    public abstract string ReasonLaunchFailed(string detail);
    public abstract string ErrorVfsStatsResponseEmpty { get; }
    public abstract string ErrorVfsQueueResponseEmpty { get; }
    public abstract string ErrorTransferStatsResponseEmpty { get; }
    public abstract string ErrorRcloneConfigNotFound(string path);
    public abstract string ErrorRcloneLogDirectory(string path);
    public abstract string ErrorRcloneProcessStart { get; }
    public abstract string LogStartingMountRequest { get; }
    public abstract string LogStoppingForUser { get; }
    public abstract string LogMountStopped { get; }
    public abstract string LogRestartingForUser { get; }
    public abstract string LogShutdownStarting { get; }
    public abstract string LogRcloneCleanupFinished { get; }
    public abstract string LogShutdownError { get; }
    public abstract string LogFinalCleanupError { get; }
    public abstract string LogMonitorShutdownError { get; }
    public abstract string LogMonitorUnexpectedError { get; }
    public abstract string LogScheduledRetryStart(int attempt);
    public abstract string LogRetryCounterReset { get; }
    public abstract string LogProcessStateCheckFailed(string detail);
    public abstract string LogProcessExited(int exitCode);
    public abstract string LogRcCheckFailed(int count, string detail);
    public abstract string LogQueueStatsRecovered { get; }
    public abstract string LogQueueStatsFailed(string detail);
    public abstract string LogTransferStatsRecovered { get; }
    public abstract string LogTransferStatsFailed(string detail);
    public abstract string LogLaunchFailed { get; }
    public abstract string LogCleanupAfterLaunchFailed(string detail);
    public abstract string LogRcloneExecutable(string path);
    public abstract string LogRcloneCommand(string arguments);
    public abstract string LogRcloneStarted(int processId);
    public abstract string LogRestartingMount(string reason);
    public abstract string LogRetryScheduled(int seconds, int attempt, string reason);
    public abstract string LogQuitRequested { get; }
    public abstract string LogQuitFailed(string detail);
    public abstract string LogQuitTimedOut { get; }
    public abstract string LogJobTerminateFailed(int errorCode);
    public abstract string LogJobTerminateError(string detail);
    public abstract string LogKillProcessError(string detail);
    public abstract string LogWaitForExitError(string detail);
    public abstract string LogDisposeProcessError(string detail);
    public abstract string LogDisposeJobError(string detail);
    public abstract string LogStatusHandlerError { get; }
    public abstract string LogNoticeHandlerError { get; }

    // rclone RC client exceptions.
    public abstract string ErrorVfsStatsParse { get; }
    public abstract string ErrorVfsQueueParse { get; }
    public abstract string ErrorTransferStatsParse { get; }
    public abstract string ErrorRcTimeout(string endpoint);
    public abstract string ErrorRcConnect(string endpoint, string detail);
    public abstract string ErrorRcReadTimeout(string endpoint);
    public abstract string ErrorRcRead(string endpoint, string detail);
    public abstract string ErrorRcStatus(string endpoint, int statusCode, string detail);
    public abstract string EmptyResponseBody { get; }

    // rclone executable lookup.
    public abstract string ErrorRclonePathEmpty { get; }
    public abstract string ErrorRcloneFileNotFound(string path);
    public abstract string ErrorRcloneNotFoundHelp(string requested);
}
