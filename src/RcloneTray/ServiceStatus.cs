namespace RcloneTray;

internal enum MountPhase
{
    Stopped,
    Starting,
    Mounted,
    Degraded,
    Stopping,
    Faulted
}

internal sealed record VfsCacheInfo(
    long BytesUsed,
    int Files,
    int UploadsInProgress,
    int UploadsQueued,
    int ErroredFiles,
    bool OutOfSpace);

internal enum SyncPhase
{
    Idle,
    Waiting,
    Uploading
}

internal sealed record ActiveUploadInfo(
    string Name,
    long BytesDone,
    long Size,
    double Percentage,
    double BytesPerSecond);

internal sealed record SyncProgressInfo(
    SyncPhase Phase,
    int PendingFiles,
    int ActiveFiles,
    long BytesDone,
    long TotalBytes,
    int? Percent,
    double BytesPerSecond,
    TimeSpan? Eta,
    int ErrorCount,
    bool RetryError,
    string? LastError,
    DateTimeOffset? SessionStartedAt,
    DateTimeOffset? LastCompletedAt,
    IReadOnlyList<ActiveUploadInfo> ActiveUploads)
{
    public int QueuedFiles => Math.Max(0, PendingFiles - ActiveFiles);
    public bool IsSyncing => Phase is SyncPhase.Waiting or SyncPhase.Uploading;

    public static SyncProgressInfo Idle(DateTimeOffset? lastCompletedAt = null) =>
        new(
            SyncPhase.Idle,
            0,
            0,
            0,
            0,
            null,
            0,
            null,
            0,
            false,
            null,
            null,
            lastCompletedAt,
            Array.Empty<ActiveUploadInfo>());
}

internal sealed record ServiceStatus(
    MountPhase Phase,
    string Summary,
    string Detail,
    int? ProcessId = null,
    VfsCacheInfo? Cache = null,
    DateTimeOffset? MountedSince = null,
    DateTimeOffset? NextRetryAt = null,
    SyncProgressInfo? Sync = null);

internal sealed record ServiceNotice(string Title, string Message, bool IsError = false);
