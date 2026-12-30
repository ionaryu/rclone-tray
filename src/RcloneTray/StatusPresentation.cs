namespace RcloneTray;

internal static class StatusPresentation
{
    public const int TooltipMaxLength = 63;

    public static string FormatBytes(long bytes)
    {
        if (bytes <= 0)
            return "0 B";

        string[] units = ["B", "KiB", "MiB", "GiB", "TiB"];
        var value = (double)bytes;
        var unit = 0;
        while (value >= 1024d && unit < units.Length - 1)
        {
            value /= 1024d;
            unit++;
        }

        return unit == 0
            ? $"{value:0} {units[unit]}"
            : $"{value:0.0} {units[unit]}";
    }

    public static string FormatRate(double bytesPerSecond)
    {
        if (!double.IsFinite(bytesPerSecond) || bytesPerSecond <= 0)
            return "0 B/s";
        return FormatBytes((long)Math.Round(bytesPerSecond)) + "/s";
    }

    public static string FormatDuration(TimeSpan duration)
    {
        var text = Ui.Strings;
        if (duration <= TimeSpan.Zero)
            return text.DurationZero;

        var seconds = (long)Math.Ceiling(duration.TotalSeconds);
        if (seconds < 60)
            return text.DurationSeconds((int)seconds);

        var span = TimeSpan.FromSeconds(seconds);
        if (span.TotalHours >= 24)
            return text.DurationDays((int)span.TotalDays, span.Hours);
        if (span.TotalHours >= 1)
            return text.DurationHours((int)span.TotalHours, span.Minutes);
        return text.DurationMinutes(span.Minutes, span.Seconds);
    }

    public static string BuildTrayTooltip(ServiceStatus status)
    {
        var ui = Ui.Strings;
        string text;
        if (status.Phase == MountPhase.Mounted && status.Sync is { } sync)
        {
            text = sync.Phase switch
            {
                SyncPhase.Uploading => sync.Percent is int uploadingPercent
                    ? sync.BytesPerSecond > 0
                        ? ui.TooltipUploadingRate(uploadingPercent, FormatRate(sync.BytesPerSecond))
                        : ui.TooltipUploadingFiles(uploadingPercent, sync.ActiveFiles)
                    : ui.TooltipUploadingUnknown(sync.ActiveFiles),
                SyncPhase.Waiting => sync.Percent is int waitingPercent
                    ? ui.TooltipWaitingPercent(waitingPercent, sync.PendingFiles)
                    : ui.TooltipWaitingUnknown(sync.PendingFiles),
                _ => ui.TooltipIdle
            };
        }
        else
        {
            text = status.Phase switch
            {
                MountPhase.Mounted => ui.TooltipIdle,
                MountPhase.Degraded => ui.TooltipDegraded,
                _ => ui.TooltipStatus(status.Summary)
            };
        }

        return LimitLength(text, TooltipMaxLength);
    }

    public static string BuildMenuStatus(ServiceStatus status)
    {
        var ui = Ui.Strings;
        if (status.Phase == MountPhase.Mounted && status.Sync is { } sync)
        {
            return sync.Phase switch
            {
                SyncPhase.Uploading => ui.MenuStatusUploading(sync.Percent),
                SyncPhase.Waiting => ui.MenuStatusWaiting,
                _ => ui.MenuStatusIdle
            };
        }

        return ui.MenuStatusOther(status.Summary);
    }

    public static string BuildProgressDetail(SyncProgressInfo sync)
    {
        var ui = Ui.Strings;
        if (sync.Phase == SyncPhase.Idle)
        {
            return sync.LastCompletedAt is { } completedAt
                ? ui.ProgressIdleLastCompleted($"{completedAt.LocalDateTime:HH:mm:ss}")
                : ui.ProgressIdleNoFiles;
        }

        var parts = new List<string>();
        if (sync.TotalBytes > 0)
            parts.Add($"{FormatBytes(sync.BytesDone)} / {FormatBytes(sync.TotalBytes)}");
        if (sync.BytesPerSecond > 0)
            parts.Add(FormatRate(sync.BytesPerSecond));
        if (sync.Phase == SyncPhase.Uploading)
        {
            if (sync.Eta is { } eta)
                parts.Add(ui.ProgressEta(FormatDuration(eta)));
            else if (sync.BytesPerSecond <= 0 && sync.TotalBytes > 0)
                parts.Add(ui.ProgressMeasuringSpeed);
            parts.Add(ui.ProgressActiveFiles(sync.ActiveFiles, sync.PendingFiles));
        }
        else
        {
            parts.Add(ui.ProgressWaitingFiles(sync.PendingFiles));
        }

        return string.Join(" · ", parts);
    }

    public static string LimitLength(string value, int maxLength)
    {
        if (value.Length <= maxLength)
            return value;
        return value[..(maxLength - 1)] + "…";
    }
}
