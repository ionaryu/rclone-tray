namespace RcloneTray;

/// <summary>
/// Builds upload progress for the current VFS writeback session. rclone's
/// core/stats counters are cumulative for the whole mount process, so this
/// tracker follows the stable VFS queue item IDs instead. Active files
/// contribute their live byte count from core/stats; completed files contribute
/// their full size until the queue is empty again.
/// </summary>
internal sealed class SyncProgressTracker
{
    private sealed class TrackedUpload
    {
        public string Name = string.Empty;
        public long Size;
        public bool Uploading;
        public long ObservedBytes;
    }

    private readonly Dictionary<long, TrackedUpload> _tracked = new();
    private long _completedBytes;
    private DateTimeOffset? _sessionStartedAt;
    private DateTimeOffset? _lastCompletedAt;

    public void Reset()
    {
        _tracked.Clear();
        _completedBytes = 0;
        _sessionStartedAt = null;
        _lastCompletedAt = null;
    }

    public SyncProgressInfo Update(
        IReadOnlyList<VfsQueueItem>? queue,
        CoreStatsResponse? coreStats,
        VfsCacheInfo cache,
        DateTimeOffset now)
    {
        if (queue is null)
            return UpdateFromCountsOnly(coreStats, cache, now);

        var activeByName = new Dictionary<string, CoreTransferInfo>(StringComparer.Ordinal);
        if (coreStats?.Transferring is { } transfers)
        {
            foreach (var transfer in transfers)
            {
                var key = NormalizeName(transfer.Name);
                if (key.Length > 0)
                    activeByName.TryAdd(key, transfer);
            }
        }

        var matchedTransfers = new HashSet<string>(StringComparer.Ordinal);
        var presentIds = new HashSet<long>();
        var activeUploads = new List<ActiveUploadInfo>();
        double bytesPerSecond = 0;

        foreach (var item in queue)
        {
            if (string.IsNullOrWhiteSpace(item.Name) || !presentIds.Add(item.Id))
                continue;

            var size = Math.Max(0, item.Size);
            if (!_tracked.TryGetValue(item.Id, out var tracked))
            {
                tracked = new TrackedUpload { Name = item.Name, Size = size };
                _tracked.Add(item.Id, tracked);
            }
            else if (tracked.Size != size)
            {
                tracked.Size = size;
                tracked.ObservedBytes = 0;
            }

            tracked.Name = item.Name;
            var key = NormalizeName(item.Name);
            CoreTransferInfo? active = null;
            if (key.Length > 0 && activeByName.TryGetValue(key, out var candidate))
            {
                if (matchedTransfers.Add(key))
                    active = candidate;
            }

            if (active is not null)
            {
                tracked.Uploading = true;
                tracked.ObservedBytes = Math.Clamp(active.Bytes, 0, size);

                var speed = active.SpeedAverage > 0 ? active.SpeedAverage : active.Speed;
                if (!double.IsFinite(speed) || speed < 0)
                    speed = 0;
                bytesPerSecond += speed;

                var percentage = size > 0
                    ? Math.Clamp(tracked.ObservedBytes * 100d / size, 0, 100)
                    : 0;
                activeUploads.Add(new ActiveUploadInfo(
                    item.Name,
                    tracked.ObservedBytes,
                    size,
                    percentage,
                    speed));
                continue;
            }

            // Before a transfer acquires its accounting reader (and if the
            // optional core/stats probe failed), keep the last live bytes for
            // an item rclone still marks as uploading. Once rclone requeues it
            // or a new upload replaces it, drop the stale partial count.
            tracked.Uploading = item.Uploading;
            if (!item.Uploading)
                tracked.ObservedBytes = 0;
            else
                tracked.ObservedBytes = Math.Clamp(tracked.ObservedBytes, 0, size);
        }

        // Queue items disappear when an upload succeeds, is cancelled, or is
        // removed/renamed away. A file that was actively uploading is treated
        // as completed; a queued file that vanished before transferring is
        // removed from the session total instead of being counted as done.
        if (_tracked.Count > presentIds.Count)
        {
            List<long>? removedIds = null;
            foreach (var id in _tracked.Keys)
            {
                if (!presentIds.Contains(id))
                    (removedIds ??= new List<long>()).Add(id);
            }

            if (removedIds is not null)
            {
                foreach (var id in removedIds)
                {
                    var removed = _tracked[id];
                    if (removed.Uploading)
                        _completedBytes += removed.Size;
                    _tracked.Remove(id);
                }
            }
        }

        var errors = coreStats?.Errors ?? 0;
        var retryError = coreStats?.RetryError ?? false;
        var lastError = coreStats?.LastError;

        if (_tracked.Count == 0)
        {
            if (_sessionStartedAt is not null || _completedBytes > 0)
                _lastCompletedAt = now;
            _completedBytes = 0;
            _sessionStartedAt = null;
            return new SyncProgressInfo(
                SyncPhase.Idle,
                0,
                0,
                0,
                0,
                null,
                0,
                null,
                errors,
                retryError,
                lastError,
                null,
                _lastCompletedAt,
                Array.Empty<ActiveUploadInfo>());
        }

        _sessionStartedAt ??= now;
        long totalBytes = _completedBytes;
        long doneBytes = _completedBytes;
        var activeFiles = 0;
        foreach (var tracked in _tracked.Values)
        {
            totalBytes += tracked.Size;
            doneBytes += Math.Clamp(tracked.ObservedBytes, 0, tracked.Size);
            if (tracked.Uploading)
                activeFiles++;
        }

        // Keep active progress below 100% while queue items remain. The next
        // poll after they disappear reports the upload session as finished.
        int? percent = totalBytes > 0
            ? Math.Clamp((int)Math.Floor(doneBytes * 100d / totalBytes), 0, 99)
            : 0;

        TimeSpan? eta = null;
        var remainingBytes = Math.Max(0, totalBytes - doneBytes);
        if (bytesPerSecond > 0 && remainingBytes > 0)
        {
            var etaSeconds = remainingBytes / bytesPerSecond;
            if (double.IsFinite(etaSeconds) && etaSeconds < TimeSpan.MaxValue.TotalSeconds)
                eta = TimeSpan.FromSeconds(etaSeconds);
        }

        return new SyncProgressInfo(
            activeFiles > 0 ? SyncPhase.Uploading : SyncPhase.Waiting,
            _tracked.Count,
            activeFiles,
            doneBytes,
            totalBytes,
            percent,
            bytesPerSecond,
            eta,
            errors,
            retryError,
            lastError,
            _sessionStartedAt,
            _lastCompletedAt,
            activeUploads);
    }

    private SyncProgressInfo UpdateFromCountsOnly(
        CoreStatsResponse? coreStats,
        VfsCacheInfo cache,
        DateTimeOffset now)
    {
        var activeFiles = Math.Max(0, cache.UploadsInProgress);
        var pendingFiles = activeFiles + Math.Max(0, cache.UploadsQueued);
        var errors = coreStats?.Errors ?? 0;
        var retryError = coreStats?.RetryError ?? false;
        var lastError = coreStats?.LastError;

        if (pendingFiles == 0)
        {
            if (_sessionStartedAt is not null || _completedBytes > 0)
                _lastCompletedAt = now;
            _tracked.Clear();
            _completedBytes = 0;
            _sessionStartedAt = null;
            return new SyncProgressInfo(
                SyncPhase.Idle,
                0,
                0,
                0,
                0,
                null,
                0,
                null,
                errors,
                retryError,
                lastError,
                null,
                _lastCompletedAt,
                Array.Empty<ActiveUploadInfo>());
        }

        _sessionStartedAt ??= now;
        return new SyncProgressInfo(
            activeFiles > 0 ? SyncPhase.Uploading : SyncPhase.Waiting,
            pendingFiles,
            activeFiles,
            0,
            0,
            null,
            0,
            null,
            errors,
            retryError,
            lastError,
            _sessionStartedAt,
            _lastCompletedAt,
            Array.Empty<ActiveUploadInfo>());
    }

    private static string NormalizeName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return string.Empty;

        var normalized = name.Trim().Replace('\\', '/').TrimStart('/');
        while (normalized.StartsWith("./", StringComparison.Ordinal))
            normalized = normalized[2..];
        return normalized;
    }
}
