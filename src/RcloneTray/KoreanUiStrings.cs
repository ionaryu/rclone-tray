namespace RcloneTray;

internal sealed class KoreanUiStrings : UiStrings
{
    private static readonly string NL = Environment.NewLine;
    public override string UiFontFamily => "Malgun Gothic";

    public override string ElevatedNotice =>
        "관리자 권한으로 실행되고 있습니다." + NL + NL +
        "--network-mode로 마운트한 드라이브가 일반 Windows 탐색기에 보이도록 " +
        "RcloneTray를 일반 사용자 권한으로 다시 실행해 주세요.";
    public override string InvalidSettingsHeading => "RcloneTray 설정이 올바르지 않습니다." + NL + NL;
    public override string AlreadyRunningNotice =>
        "RcloneTray가 이미 실행 중입니다. 알림 영역의 아이콘을 확인해 주세요.";
    public override string UnexpectedErrorHeading => "예상하지 못한 오류가 발생했습니다." + NL + NL;
    public override string StartupFailedHeading => "RcloneTray를 시작하지 못했습니다." + NL + NL;
    public override string LogUnhandledUiException => "처리되지 않은 UI 스레드 예외가 발생했습니다.";
    public override string LogFatalStartup => "RcloneTray를 실행하는 중 치명적인 오류가 발생했습니다.";

    public override string ErrorStartupRegistryOpen => "Windows 시작 프로그램 레지스트리 키를 열지 못했습니다.";
    public override string ErrorLanguageRegistryOpen => "언어 설정 레지스트리 키를 열지 못했습니다.";
    public override string ErrorSettingsRegistryOpen => "설정 레지스트리 키를 열지 못했습니다.";
    public override string ErrorStartupExecutableUnknown =>
        "현재 실행 파일 경로를 확인하지 못해 자동 실행을 등록할 수 없습니다.";
    public override string ErrorJobCreate => "Windows 작업 개체를 만들지 못했습니다.";
    public override string ErrorJobConfigureKillOnClose =>
        "작업 개체에 종료 시 함께 종료 옵션을 설정하지 못했습니다.";
    public override string ErrorJobAssign => "rclone 프로세스를 작업 개체에 연결하지 못했습니다.";
    public override string ErrorOptionEmpty(string name) => $"{name} 값이 비어 있습니다.";
    public override string ErrorRemoteFormat => "Remote는 'gcrypt:'처럼 콜론으로 끝나야 합니다.";
    public override string ErrorMountPointFormat => "MountPoint는 'X:' 형식의 드라이브 문자여야 합니다.";
    public override string ErrorConfigFullPath => "ConfigFile은 전체 경로여야 합니다.";
    public override string ErrorStorageFullPath(string name) => $"{name}은(는) 전체 경로여야 합니다.";
    public override string ErrorStoragePathIsFile(string name, string path) =>
        $"{name} 경로에 파일이 있습니다: {path}";
    public override string ErrorStorageMustBeFile(string name, string path) =>
        $"{name}은(는) 파일 경로여야 합니다: {path}";
    public override string ErrorStoragePathIsDirectory(string name, string path) =>
        $"{name} 경로가 폴더로 존재합니다: {path}";
    public override string ErrorStoragePathsOverlap(string name, string path) =>
        $"{name} 경로가 다른 저장 경로와 겹칩니다: {path}";
    public override string ErrorRcAddressFormat(string address) =>
        $"제어 API 주소 형식이 올바르지 않습니다: {address}";
    public override string ErrorRcAddressLoopback =>
        "RcAddress는 127.0.0.1:5572 같은 로컬 루프백 주소여야 합니다. " +
        "인증 없는 RC를 외부에 열지 마세요.";

    public override string InitialStatusSummary => "중지됨";
    public override string InitialStatusDetail => "마운트가 중지되어 있습니다.";
    public override string TrayInitializingTooltip => "RcloneTray · 시작 준비 중";
    public override string TrayShuttingDownTooltip => "RcloneTray · 종료하는 중";
    public override string MenuStartMount => "마운트 시작";
    public override string MenuStartNow => "지금 시작";
    public override string MenuStopMount => "마운트 중지";
    public override string MenuRestartMount => "다시 시작";
    public override string MenuShowStatus => "상태 보기";
    public override string MenuOpenDrive(string mountPoint) => $"{mountPoint} 드라이브 열기";
    public override string MenuOpenCacheFolder => "캐시 폴더 열기";
    public override string MenuViewLogs => "로그 보기";
    public override string MenuOpenRcloneLog => "rclone 로그 열기";
    public override string MenuOpenTrayLog => "트레이 로그 열기";
    public override string MenuStartWithWindows => "Windows 시작 시 자동 실행";
    public override string MenuLanguage => "언어";
    public override string MenuLanguageEnglish => "영어";
    public override string MenuLanguageKorean => "한국어";
    public override string MenuOptions => "옵션...";
    public override string MenuExit => "종료";
    public override string ErrorBalloonTitle => "RcloneTray 오류";
    public override string StartupSettingFailedTitle => "자동 실행 설정 실패";
    public override string LabelDrive => "드라이브";
    public override string LabelCacheFolder => "캐시 폴더";
    public override string LabelRcloneLog => "rclone 로그";
    public override string LabelTrayLog => "트레이 로그";
    public override string PathNotFound(string label, string path) =>
        $"{label}을(를) 찾을 수 없습니다.{NL}{path}";
    public override string OpenFailedTitle => "열기 실패";
    public override string LogTrayInitialized => "RcloneTray 트레이 앱을 초기화합니다.";
    public override string LogTrayOperationError => "트레이 메뉴 작업 중 오류가 발생했습니다.";
    public override string LogTrayExitSelected => "사용자가 트레이 앱 종료를 선택했습니다.";
    public override string LogTrayExitError => "트레이 앱 종료 처리 중 오류가 발생했습니다.";
    public override string LogLanguageChanged(string language) => "UI 언어를 바꿨습니다: " + language;
    public override string LogLanguageSaveFailed(string detail) =>
        "언어 설정을 저장하지 못했습니다: " + detail;
    public override string LogLanguageSwitchError => "UI 언어를 바꾸는 중 오류가 발생했습니다.";
    public override string LogTrayIconUpdateFailed(string detail) => "트레이 아이콘을 갱신하지 못했습니다: " + detail;
    public override string LogStartWithWindowsOn => "Windows 시작 시 자동 실행을 켰습니다.";
    public override string LogStartWithWindowsOff => "Windows 시작 시 자동 실행을 껐습니다.";
    public override string LogAutostartSettingFailed => "Windows 시작 시 자동 실행 설정에 실패했습니다.";
    public override string LogOpenFailed(string label, string path) => $"{label} 열기 실패: {path}";
    public override string LogBalloonFailed(string detail) => "풍선 알림을 표시하지 못했습니다: " + detail;
    public override string LogAutoStartTimerCleanupFailed(string detail) =>
        "자동 시작 타이머를 정리하지 못했습니다: " + detail;
    public override string LogTrayIconCleanupFailed(string detail) =>
        "트레이 아이콘을 정리하지 못했습니다: " + detail;
    public override string LogTrayIconResourceCleanupFailed(string detail) =>
        "트레이 아이콘 리소스를 정리하지 못했습니다: " + detail;
    public override string LogStatusFormCleanupFailed(string detail) =>
        "상태 창을 정리하지 못했습니다: " + detail;

    public override string OptionsWindowTitle => "RcloneTray 옵션";
    public override string OptionsMountPointLabel => "마운트 드라이브:";
    public override string OptionsMountPointHint => "X: 형식의 드라이브 문자";
    public override string OptionsCacheFolderLabel => "캐시 폴더:";
    public override string OptionsBrowseButton => "찾아보기...";
    public override string OptionsFolderDialogDescription => "rclone 캐시를 저장할 폴더를 선택하세요.";
    public override string OptionsLoggingLabel => "로그 파일 쓰기";
    public override string OptionsLoggingLocation(string path) =>
        "켜면 다음 폴더에 로그를 씁니다: " + path;
    public override string OptionsSaveButton => "저장";
    public override string OptionsCancelButton => "취소";
    public override string OptionsInvalidTitle => "잘못된 설정";
    public override string LogOptionsChanged => "바뀐 RcloneTray 옵션을 적용했습니다.";

    public override string DurationZero => "0초";
    public override string DurationSeconds(int seconds) => $"{seconds}초";
    public override string DurationMinutes(int minutes, int seconds) => $"{minutes}분 {seconds}초";
    public override string DurationHours(int hours, int minutes) => $"{hours}시간 {minutes}분";
    public override string DurationDays(int days, int hours) => $"{days}일 {hours}시간";
    public override string TooltipUploadingRate(int percent, string rate) =>
        $"RcloneTray · 동기화 중 {percent}% · {rate}";
    public override string TooltipUploadingFiles(int percent, int activeFiles) =>
        $"RcloneTray · 동기화 중 {percent}% · {activeFiles}개 전송";
    public override string TooltipUploadingUnknown(int activeFiles) =>
        $"RcloneTray · 동기화 중 · {activeFiles}개 전송";
    public override string TooltipWaitingPercent(int percent, int pendingFiles) =>
        $"RcloneTray · 동기화 대기 {percent}% · {pendingFiles}개";
    public override string TooltipWaitingUnknown(int pendingFiles) =>
        $"RcloneTray · 동기화 대기 · {pendingFiles}개";
    public override string TooltipIdle => "RcloneTray · 마운트됨 · 업로드 없음";
    public override string TooltipDegraded => "RcloneTray · 마운트 확인 필요";
    public override string TooltipStatus(string summary) => $"RcloneTray · {summary}";
    public override string MenuStatusUploading(int? percent) =>
        percent is int value
            ? $"상태: 마운트됨 · 동기화 중 {value}%"
            : "상태: 마운트됨 · 동기화 중";
    public override string MenuStatusWaiting => "상태: 마운트됨 · 동기화 대기";
    public override string MenuStatusIdle => "상태: 마운트됨 · 업로드 없음";
    public override string MenuStatusOther(string summary) => $"상태: {summary}";
    public override string ProgressIdleLastCompleted(string timestamp) =>
        $"마지막 업로드 완료 {timestamp}";
    public override string ProgressIdleNoFiles => "업로드 중이거나 대기 중인 파일이 없습니다.";
    public override string ProgressEta(string duration) => $"남은 시간 약 {duration}";
    public override string ProgressMeasuringSpeed => "속도 측정 중";
    public override string ProgressActiveFiles(int active, int pending) => $"{active}/{pending}개 전송";
    public override string ProgressWaitingFiles(int pending) => $"{pending}개 업로드 대기";

    public override string StatusWindowTitle => "RcloneTray 상태";
    public override string AccessibleActiveUploads => "활성 업로드 목록";
    public override string AccessibleSyncProgress => "동기화 진행률";
    public override string ColumnFile => "파일";
    public override string ColumnProgress => "진행률";
    public override string ColumnTransferred => "전송량";
    public override string ColumnSpeed => "속도";
    public override string SectionActiveUploads => "활성 업로드";
    public override string NoActiveUploads => "활성 업로드가 없습니다.";
    public override string InitialSyncHeadline => "마운트 준비 중";
    public override string PreparingSyncInfo => "동기화 정보를 준비하는 중입니다.";
    public override string PhaseDegradedHeadline => "마운트 확인 필요";
    public override string PhaseFaultedHeadline => "자동 재시도 대기";
    public override string PhaseStoppedHeadline => "마운트 중지됨";
    public override string PhaseStartingHeadline => "마운트 시작 중";
    public override string PhaseStoppingHeadline => "마운트 중지 중";
    public override string RetryCountdown(int seconds) => $"{seconds}초 후";
    public override string ProcessNotRunning => "실행 중 아님";
    public override string NoneValue => "없음";
    public override string Calculating => "계산 중";
    public override string CacheFilesSummary(int files, int errors, bool outOfSpace) =>
        $"{files}개 · 오류 {errors}개" + (outOfSpace ? " · 공간 부족" : string.Empty);
    public override string SyncUploadingHeadline => "동기화 중";
    public override string SyncUploadingMode => "동기화 중 (업로드 중)";
    public override string SyncWaitingHeadline => "동기화 대기 중";
    public override string SyncWaitingMode => "동기화 대기 중";
    public override string SyncWaitingPercentFallback => "대기 중";
    public override string SyncNoUploadsHeadline => "업로드 없음";
    public override string SyncNothingWaiting => "대기 없음";
    public override string UploadQueueSummary(int active, int queued) =>
        $"{active}개 전송 중 · {queued}개 대기";
    public override string InfoStatus => "상태";
    public override string InfoProgress => "진행률";
    public override string InfoTransferred => "전송량";
    public override string InfoSpeed => "속도";
    public override string InfoRemaining => "남은 시간";
    public override string InfoUploadFiles => "업로드 파일";
    public override string InfoLastCompleted => "최근 완료";
    public override string HeadingSync => "동기화";
    public override string InfoMount => "마운트";
    public override string InfoMountedSince => "마운트 시각";
    public override string InfoVfsCache => "VFS 캐시";
    public override string InfoCacheFiles => "캐시 파일";
    public override string InfoControlApi => "제어 API";
    public override string InfoNextRetry => "다음 재시도";
    public override string HeadingMountCache => "마운트 · 캐시";
    public override string InfoVfsCachePath => "VFS 캐시: ";
    public override string InfoRcloneLogPath => "rclone 로그: ";
    public override string InfoTrayLogPath => "트레이 로그: ";
    public override string InfoLoggingOff => "로그가 꺼져 있습니다.";
    public override string InfoVersion => "버전";
    public override string ButtonClose => "닫기";
    public override string ButtonViewLogs => "로그 보기";
    public override string ButtonOpenCacheFolder => "캐시 폴더 열기";
    public override string ButtonOpenDrive => "드라이브 열기";
    public override string ProblemRcloneRetrying => "rclone가 재시도 중입니다.";
    public override string ProblemRcloneErrors(int count) => $"rclone 누적 오류 {count}건";
    public override string ProblemCacheOutOfSpace => "VFS 캐시 공간이 부족합니다.";
    public override string ProblemCacheErroredFiles(int count) => $"캐시 오류 파일 {count}개";
    public override string NoTransfersWaitingToStart =>
        "업로드 대기 중인 파일이 아직 전송을 시작하지 않았습니다.";
    public override string NoTransfersPreparing => "업로드 준비 중입니다.";
    public override string NoTransfersMountedOnly => "마운트가 실행 중일 때 표시됩니다.";

    public override string StatusStoppedSummary => "중지됨";
    public override string StatusStoppedDetail => "마운트가 중지되어 있습니다.";
    public override string StatusStoppingSummary => "중지하는 중";
    public override string StatusStoppingDetail => "마운트를 안전하게 해제하는 중입니다.";
    public override string StatusRestartingSummary => "다시 시작하는 중";
    public override string StatusRestartingDetail => "기존 마운트를 해제하고 있습니다.";
    public override string StatusShuttingDownSummary => "종료하는 중";
    public override string StatusShuttingDownDetail => "마운트를 안전하게 해제하고 있습니다.";
    public override string StatusDegradedRcSummary => "제어 API 응답 없음";
    public override string StatusDegradedRcDetail =>
        "rclone 제어 API에 연결할 수 없습니다. 자동으로 복구를 확인하는 중입니다.";
    public override string StatusDegradedMountSummary => "마운트 확인 중";
    public override string StatusDegradedMountDetail(string mountPoint) =>
        $"{mountPoint} 드라이브에 접근할 수 없습니다. 잠시 후 다시 확인합니다.";
    public override string StatusStartingSummary => "시작 중";
    public override string StatusStartingDetail => "rclone 마운트를 준비하는 중입니다.";
    public override string StatusMountedSummary => "마운트됨";
    public override string StatusMountedDetail(string mountPoint) =>
        $"{mountPoint} 드라이브를 사용할 수 있습니다.";
    public override string StatusRetrySummary(int seconds) => $"{seconds}초 후 재시도";
    public override string StatusRetryDetail(string reason, int seconds) =>
        $"{reason} {seconds}초 후 자동으로 다시 시도합니다.";
    public override string NoticeMountReady(string mountPoint) =>
        $"{mountPoint} 드라이브가 준비되었습니다.";
    public override string NoticeRetry(string reason, int seconds) =>
        $"{reason}{NL}{seconds}초 후 자동으로 다시 시도합니다.";
    public override string ReasonProcessStatusUnknown => "rclone 프로세스 상태를 확인하지 못했습니다.";
    public override string ReasonProcessExited(int exitCode) =>
        $"rclone이 예기치 않게 종료되었습니다 (종료 코드 {exitCode}).";
    public override string ReasonMountStartupTimeout => "제한 시간 안에 rclone 마운트가 준비되지 않았습니다.";
    public override string ReasonRcUnresponsive => "rclone 제어 API에 계속 응답하지 않습니다.";
    public override string ReasonDriveStartupTimeout =>
        "제한 시간 안에 rclone 마운트 드라이브가 준비되지 않았습니다.";
    public override string ReasonMountInaccessible => "마운트 드라이브에 접근할 수 없게 되었습니다.";
    public override string ReasonLaunchFailed(string detail) => "rclone을 시작하지 못했습니다: " + detail;
    public override string ErrorVfsStatsResponseEmpty =>
        "rclone 제어 API의 VFS 통계 응답이 비어 있습니다.";
    public override string ErrorVfsQueueResponseEmpty =>
        "rclone 제어 API의 VFS 업로드 큐 응답이 비어 있습니다.";
    public override string ErrorTransferStatsResponseEmpty =>
        "rclone 제어 API의 전송 통계 응답이 비어 있습니다.";
    public override string ErrorRcloneConfigNotFound(string path) =>
        $"rclone 설정 파일을 찾을 수 없습니다: {path}";
    public override string ErrorRcloneLogDirectory(string path) =>
        $"rclone 로그 폴더를 확인할 수 없습니다: {path}";
    public override string ErrorRcloneProcessStart => "rclone 프로세스를 시작하지 못했습니다.";
    public override string LogStartingMountRequest => "마운트 시작 요청을 처리합니다.";
    public override string LogStoppingForUser => "사용자 요청으로 마운트를 중지합니다.";
    public override string LogMountStopped => "마운트가 중지되었습니다.";
    public override string LogRestartingForUser => "사용자 요청으로 마운트를 다시 시작합니다.";
    public override string LogShutdownStarting =>
        "트레이 앱 종료를 시작합니다. 마운트를 안전하게 해제합니다.";
    public override string LogRcloneCleanupFinished => "rclone 정리를 마쳤습니다.";
    public override string LogShutdownError => "rclone 종료 처리 중 오류가 발생했습니다.";
    public override string LogFinalCleanupError => "rclone 최종 정리 중 오류가 발생했습니다.";
    public override string LogMonitorShutdownError => "모니터링 작업을 종료하는 중 오류가 발생했습니다.";
    public override string LogMonitorUnexpectedError =>
        "rclone 상태를 확인하는 중 처리되지 않은 오류가 발생했습니다.";
    public override string LogScheduledRetryStart(int attempt) =>
        $"예약된 자동 재시도를 시작합니다 ({attempt}번째).";
    public override string LogRetryCounterReset =>
        "마운트가 안정 상태에 도달해 자동 재시도 횟수를 초기화했습니다.";
    public override string LogProcessStateCheckFailed(string detail) =>
        "rclone 프로세스 상태를 확인하지 못했습니다: " + detail;
    public override string LogProcessExited(int exitCode) =>
        $"rclone 프로세스가 종료되었습니다. 종료 코드={exitCode}";
    public override string LogRcCheckFailed(int count, string detail) =>
        $"rclone 제어 API 상태 확인 실패 ({count}회 연속): {detail}";
    public override string LogQueueStatsRecovered => "VFS 업로드 큐 통계를 다시 받고 있습니다.";
    public override string LogQueueStatsFailed(string detail) =>
        "VFS 업로드 큐 통계를 가져오지 못했습니다. 개수만 표시합니다: " + detail;
    public override string LogTransferStatsRecovered => "전송 통계를 다시 받고 있습니다.";
    public override string LogTransferStatsFailed(string detail) =>
        "전송 통계를 가져오지 못했습니다. 진행률 계산을 잠시 멈춥니다: " + detail;
    public override string LogLaunchFailed => "rclone 마운트를 시작하지 못했습니다.";
    public override string LogCleanupAfterLaunchFailed(string detail) =>
        "시작 실패 후 rclone 정리 중 오류: " + detail;
    public override string LogRcloneExecutable(string path) => "rclone 실행 파일: " + path;
    public override string LogRcloneCommand(string arguments) => "rclone 실행: " + arguments;
    public override string LogRcloneStarted(int processId) =>
        $"rclone 프로세스를 시작했습니다. PID={processId}";
    public override string LogRestartingMount(string reason) => "rclone 마운트를 다시 시작합니다: " + reason;
    public override string LogRetryScheduled(int seconds, int attempt, string reason) =>
        $"자동 재시도를 예약했습니다: {seconds}초 후 ({attempt}번째). 이유: {reason}";
    public override string LogQuitRequested => "rclone에 종료를 요청합니다. (core/quit)";
    public override string LogQuitFailed(string detail) => "rclone 종료 요청에 실패했습니다: " + detail;
    public override string LogQuitTimedOut =>
        "rclone이 제한 시간 안에 종료되지 않아 작업 개체를 종료합니다.";
    public override string LogJobTerminateFailed(int errorCode) =>
        $"rclone 작업 개체를 종료하지 못했습니다. Win32 오류={errorCode}";
    public override string LogJobTerminateError(string detail) =>
        "rclone 작업 개체를 종료하는 중 오류: " + detail;
    public override string LogKillProcessError(string detail) =>
        "rclone 프로세스를 강제 종료하는 중 오류: " + detail;
    public override string LogWaitForExitError(string detail) =>
        "rclone 종료를 기다리는 중 오류: " + detail;
    public override string LogDisposeProcessError(string detail) =>
        "rclone 프로세스 개체를 정리하는 중 오류: " + detail;
    public override string LogDisposeJobError(string detail) =>
        "작업 개체를 정리하는 중 오류: " + detail;
    public override string LogStatusHandlerError =>
        "상태 변경 알림을 처리하는 중 오류가 발생했습니다.";
    public override string LogNoticeHandlerError => "알림을 처리하는 중 오류가 발생했습니다.";

    public override string ErrorVfsStatsParse =>
        "rclone 제어 API의 VFS 통계 응답을 읽지 못했습니다.";
    public override string ErrorVfsQueueParse =>
        "rclone 제어 API의 VFS 업로드 큐 응답을 읽지 못했습니다.";
    public override string ErrorTransferStatsParse =>
        "rclone 제어 API의 전송 통계 응답을 읽지 못했습니다.";
    public override string ErrorRcTimeout(string endpoint) =>
        $"rclone 제어 API({endpoint}) 응답 시간이 초과되었습니다.";
    public override string ErrorRcConnect(string endpoint, string detail) =>
        $"rclone 제어 API({endpoint})에 연결할 수 없습니다: {detail}";
    public override string ErrorRcReadTimeout(string endpoint) =>
        $"rclone 제어 API({endpoint}) 응답을 읽는 시간이 초과되었습니다.";
    public override string ErrorRcRead(string endpoint, string detail) =>
        $"rclone 제어 API({endpoint}) 응답을 읽지 못했습니다: {detail}";
    public override string ErrorRcStatus(string endpoint, int statusCode, string detail) =>
        $"rclone 제어 API({endpoint}) 오류({statusCode}): {detail}";
    public override string EmptyResponseBody => "응답 본문 없음";

    public override string ErrorRclonePathEmpty => "rclone 실행 파일 경로가 비어 있습니다.";
    public override string ErrorRcloneFileNotFound(string path) =>
        $"rclone 실행 파일을 찾을 수 없습니다: {path}";
    public override string ErrorRcloneNotFoundHelp(string requested) =>
        $"'{requested}'을(를) 찾을 수 없습니다. rclone을 설치하거나 " +
        "TrayOptions.RcloneExecutable에 rclone.exe 전체 경로를 지정하세요.";
}
