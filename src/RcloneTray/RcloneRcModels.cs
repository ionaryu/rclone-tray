using System.Text.Json.Serialization;

namespace RcloneTray;

internal sealed class VfsStatsRequest
{
    [JsonPropertyName("fs")]
    public string Fs { get; set; } = string.Empty;
}

internal sealed class VfsStatsResponse
{
    [JsonPropertyName("diskCache")]
    public DiskCacheStats? DiskCache { get; set; }
}

internal sealed class VfsQueueRequest
{
    [JsonPropertyName("fs")]
    public string Fs { get; set; } = string.Empty;
}

internal sealed class VfsQueueResponse
{
    [JsonPropertyName("queue")]
    public List<VfsQueueItem>? Queue { get; set; }
}

internal sealed class VfsQueueItem
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("size")]
    public long Size { get; set; }

    [JsonPropertyName("uploading")]
    public bool Uploading { get; set; }
}

internal sealed class CoreStatsResponse
{
    [JsonPropertyName("errors")]
    public int Errors { get; set; }

    [JsonPropertyName("retryError")]
    public bool RetryError { get; set; }

    [JsonPropertyName("lastError")]
    public string? LastError { get; set; }

    [JsonPropertyName("transferring")]
    public List<CoreTransferInfo>? Transferring { get; set; }
}

internal sealed class CoreTransferInfo
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("size")]
    public long Size { get; set; }

    [JsonPropertyName("bytes")]
    public long Bytes { get; set; }

    [JsonPropertyName("percentage")]
    public double Percentage { get; set; }

    [JsonPropertyName("speed")]
    public double Speed { get; set; }

    [JsonPropertyName("speedAvg")]
    public double SpeedAverage { get; set; }
}

internal sealed class DiskCacheStats
{
    [JsonPropertyName("bytesUsed")]
    public long BytesUsed { get; set; }

    [JsonPropertyName("files")]
    public int Files { get; set; }

    [JsonPropertyName("erroredFiles")]
    public int ErroredFiles { get; set; }

    [JsonPropertyName("outOfSpace")]
    public bool OutOfSpace { get; set; }

    [JsonPropertyName("uploadsInProgress")]
    public int UploadsInProgress { get; set; }

    [JsonPropertyName("uploadsQueued")]
    public int UploadsQueued { get; set; }
}

internal sealed class QuitRequest
{
    [JsonPropertyName("exitCode")]
    public int ExitCode { get; set; }
}

[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(VfsStatsResponse))]
[JsonSerializable(typeof(VfsStatsRequest))]
[JsonSerializable(typeof(VfsQueueRequest))]
[JsonSerializable(typeof(VfsQueueResponse))]
[JsonSerializable(typeof(CoreStatsResponse))]
[JsonSerializable(typeof(QuitRequest))]
internal sealed partial class RcJsonContext : JsonSerializerContext
{
}
