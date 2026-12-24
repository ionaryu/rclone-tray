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
        if (duration <= TimeSpan.Zero)
            return "0초";

        var seconds = (long)Math.Ceiling(duration.TotalSeconds);
        if (seconds < 60)
            return $"{seconds}초";

        var span = TimeSpan.FromSeconds(seconds);
        if (span.TotalHours >= 24)
            return $"{(int)span.TotalDays}일 {span.Hours}시간";
        if (span.TotalHours >= 1)
            return $"{(int)span.TotalHours}시간 {span.Minutes}분";
        return $"{span.Minutes}분 {span.Seconds}초";
    }

    public static string BuildTrayTooltip(ServiceStatus status)
    {
        string text;
        if (status.Phase == MountPhase.Mounted && status.Sync is { } sync)
        {
            text = sync.Phase switch
            {
                SyncPhase.Uploading => sync.Percent is int uploadingPercent
                    ? sync.BytesPerSecond > 0
                        ? $"RcloneTray · 동기화 중 {uploadingPercent}% · {FormatRate(sync.BytesPerSecond)}"
                        : $"RcloneTray · 동기화 중 {uploadingPercent}% · {sync.ActiveFiles}개 전송"
                    : $"RcloneTray · 동기화 중 · {sync.ActiveFiles}개 전송",
                SyncPhase.Waiting => sync.Percent is int waitingPercent
                    ? $"RcloneTray · 동기화 대기 {waitingPercent}% · {sync.PendingFiles}개"
                    : $"RcloneTray · 동기화 대기 · {sync.PendingFiles}개",
                _ => "RcloneTray · 마운트됨 · 업로드 없음"
            };
        }
        else
        {
            text = status.Phase switch
            {
                MountPhase.Mounted => "RcloneTray · 마운트됨 · 업로드 없음",
                MountPhase.Degraded => "RcloneTray · 마운트 확인 필요",
                _ => $"RcloneTray · {status.Summary}"
            };
        }

        return LimitLength(text, TooltipMaxLength);
    }

    public static string BuildMenuStatus(ServiceStatus status)
    {
        if (status.Phase == MountPhase.Mounted && status.Sync is { } sync)
        {
            return sync.Phase switch
            {
                SyncPhase.Uploading when sync.Percent is int percent => $"상태: 마운트됨 · 동기화 중 {percent}%",
                SyncPhase.Uploading => "상태: 마운트됨 · 동기화 중",
                SyncPhase.Waiting => "상태: 마운트됨 · 동기화 대기",
                _ => "상태: 마운트됨 · 업로드 없음"
            };
        }

        return $"상태: {status.Summary}";
    }

    public static string BuildProgressDetail(SyncProgressInfo sync)
    {
        if (sync.Phase == SyncPhase.Idle)
        {
            return sync.LastCompletedAt is { } completedAt
                ? $"마지막 업로드 완료 {completedAt.LocalDateTime:HH:mm:ss}"
                : "업로드 중이거나 대기 중인 파일이 없습니다.";
        }

        var parts = new List<string>();
        if (sync.TotalBytes > 0)
            parts.Add($"{FormatBytes(sync.BytesDone)} / {FormatBytes(sync.TotalBytes)}");
        if (sync.BytesPerSecond > 0)
            parts.Add(FormatRate(sync.BytesPerSecond));
        if (sync.Phase == SyncPhase.Uploading)
        {
            if (sync.Eta is { } eta)
                parts.Add($"남은 시간 약 {FormatDuration(eta)}");
            else if (sync.BytesPerSecond <= 0 && sync.TotalBytes > 0)
                parts.Add("속도 측정 중");
            parts.Add($"{sync.ActiveFiles}/{sync.PendingFiles}개 전송");
        }
        else
        {
            parts.Add($"{sync.PendingFiles}개 업로드 대기");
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
