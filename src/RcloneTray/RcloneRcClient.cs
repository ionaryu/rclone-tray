using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace RcloneTray;

internal sealed class RcloneRcException : Exception
{
    public RcloneRcException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}

/// <summary>
/// Minimal client for the loopback rclone RC server started with --rc.
/// All rclone RC calls are HTTP POST requests with an optional JSON body.
/// </summary>
internal sealed class RcloneRcClient : IDisposable
{
    private readonly HttpClient _http;

    public RcloneRcClient(Uri baseAddress, TimeSpan requestTimeout)
    {
        var handler = new SocketsHttpHandler
        {
            UseProxy = false,
            AllowAutoRedirect = false,
            ConnectTimeout = TimeSpan.FromSeconds(1),
            PooledConnectionLifetime = TimeSpan.FromMinutes(10)
        };

        _http = new HttpClient(handler, disposeHandler: true)
        {
            BaseAddress = baseAddress,
            Timeout = requestTimeout
        };
    }

    public async Task<VfsStatsResponse?> GetVfsStatsAsync(string fs, CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Serialize(
            new VfsStatsRequest { Fs = fs },
            RcJsonContext.Default.VfsStatsRequest);
        var json = await PostAsync("vfs/stats", payload, cancellationToken).ConfigureAwait(false);
        try
        {
            return JsonSerializer.Deserialize(json, RcJsonContext.Default.VfsStatsResponse);
        }
        catch (JsonException ex)
        {
            throw new RcloneRcException("rclone 제어 API의 VFS 통계 응답을 읽지 못했습니다.", ex);
        }
    }

    public async Task<VfsQueueResponse?> GetVfsQueueAsync(string fs, CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Serialize(
            new VfsQueueRequest { Fs = fs },
            RcJsonContext.Default.VfsQueueRequest);
        var json = await PostAsync("vfs/queue", payload, cancellationToken).ConfigureAwait(false);
        try
        {
            return JsonSerializer.Deserialize(json, RcJsonContext.Default.VfsQueueResponse);
        }
        catch (JsonException ex)
        {
            throw new RcloneRcException("rclone 제어 API의 VFS 업로드 큐 응답을 읽지 못했습니다.", ex);
        }
    }

    public async Task<CoreStatsResponse?> GetCoreStatsAsync(CancellationToken cancellationToken)
    {
        var json = await PostAsync("core/stats", "{}", cancellationToken).ConfigureAwait(false);
        try
        {
            return JsonSerializer.Deserialize(json, RcJsonContext.Default.CoreStatsResponse);
        }
        catch (JsonException ex)
        {
            throw new RcloneRcException("rclone 제어 API의 전송 통계 응답을 읽지 못했습니다.", ex);
        }
    }

    public async Task QuitAsync(CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Serialize(
            new QuitRequest { ExitCode = 0 },
            RcJsonContext.Default.QuitRequest);
        _ = await PostAsync("core/quit", payload, cancellationToken).ConfigureAwait(false);
    }

    private async Task<string> PostAsync(string endpoint, string jsonBody, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(jsonBody, Encoding.UTF8, "application/json")
        };

        HttpResponseMessage response;
        try
        {
            response = await _http
                .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new RcloneRcException($"rclone 제어 API({endpoint}) 응답 시간이 초과되었습니다.");
        }
        catch (HttpRequestException ex)
        {
            throw new RcloneRcException($"rclone 제어 API({endpoint})에 연결할 수 없습니다: {ex.Message}", ex);
        }

        using (response)
        {
            string body;
            try
            {
                body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new RcloneRcException($"rclone 제어 API({endpoint}) 응답을 읽는 시간이 초과되었습니다.");
            }
            catch (HttpRequestException ex)
            {
                throw new RcloneRcException($"rclone 제어 API({endpoint}) 응답을 읽지 못했습니다: {ex.Message}", ex);
            }

            if (!response.IsSuccessStatusCode)
            {
                var detail = TryReadError(body) ?? Compact(body, 200);
                throw new RcloneRcException(
                    $"rclone 제어 API({endpoint}) 오류({(int)response.StatusCode}): {detail}");
            }

            return body;
        }
    }

    private static string? TryReadError(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return null;

        try
        {
            using var document = JsonDocument.Parse(body);
            return document.RootElement.ValueKind == JsonValueKind.Object &&
                   document.RootElement.TryGetProperty("error", out var error) &&
                   error.ValueKind == JsonValueKind.String
                ? error.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string Compact(string body, int maxLength)
    {
        var singleLine = body.Replace('\r', ' ').Replace('\n', ' ').Trim();
        if (singleLine.Length == 0)
            return "응답 본문 없음";
        return singleLine.Length <= maxLength ? singleLine : singleLine[..(maxLength - 1)] + "…";
    }

    public void Dispose() => _http.Dispose();
}
