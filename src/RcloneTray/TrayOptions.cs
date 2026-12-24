using System.Net;
using System.Net.Sockets;

namespace RcloneTray;

/// <summary>
/// All user-specific values live here. Change the initializers if the remote,
/// drive letter, port, or F: paths differ from the defaults.
/// </summary>
internal sealed class TrayOptions
{
    public string RcloneExecutable { get; init; } = "rclone.exe";
    public string Remote { get; init; } = "gcrypt:";
    public string MountPoint { get; init; } = "X:";
    public string RcAddress { get; init; } = "127.0.0.1:5572";
    public string ConfigFile { get; init; } = GetDefaultConfigPath();
    public string CacheDir { get; init; } = @"F:\gdrive\cache";
    public string LogFile { get; init; } = @"F:\gdrive\rclone-mount.log";
    public string AppLogFile { get; init; } = @"F:\gdrive\rclone-tray.log";
    public string VfsCacheMode { get; init; } = "full";
    public string VfsCacheMaxSize { get; init; } = "10G";
    public string VfsCacheMaxAge { get; init; } = "5m";
    public string DirCacheTime { get; init; } = "12h";
    public string LogLevel { get; init; } = "INFO";

    public static TrayOptions CreateDefault() => new();

    public Uri RcBaseUri
    {
        get
        {
            if (!IPEndPoint.TryParse(RcAddress, out var endpoint))
                throw new InvalidOperationException($"제어 API 주소 형식이 올바르지 않습니다: {RcAddress}");

            var host = endpoint.AddressFamily == AddressFamily.InterNetworkV6
                ? $"[{endpoint.Address}]"
                : endpoint.Address.ToString();
            return new Uri($"http://{host}:{endpoint.Port}/", UriKind.Absolute);
        }
    }

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(RcloneExecutable))
            throw new ArgumentException("RcloneExecutable 값이 비어 있습니다.", nameof(RcloneExecutable));
        if (string.IsNullOrWhiteSpace(Remote) || !Remote.EndsWith(':'))
            throw new ArgumentException("Remote는 'gcrypt:'처럼 콜론으로 끝나야 합니다.", nameof(Remote));
        if (MountPoint.Length != 2 || !char.IsAsciiLetter(MountPoint[0]) || MountPoint[1] != ':')
            throw new ArgumentException("MountPoint는 'X:' 형식의 드라이브 문자여야 합니다.", nameof(MountPoint));
        if (!Path.IsPathFullyQualified(ConfigFile))
            throw new ArgumentException("ConfigFile은 전체 경로여야 합니다.", nameof(ConfigFile));

        EnsureStoragePath(CacheDir, nameof(CacheDir), isDirectory: true);
        EnsureStoragePath(LogFile, nameof(LogFile), isDirectory: false);
        EnsureStoragePath(AppLogFile, nameof(AppLogFile), isDirectory: false);
        EnsureDistinctPaths(CacheDir, LogFile, nameof(LogFile));
        EnsureDistinctPaths(CacheDir, AppLogFile, nameof(AppLogFile));
        EnsureDistinctPaths(LogFile, AppLogFile, nameof(AppLogFile));

        if (!IPEndPoint.TryParse(RcAddress, out var endpoint) ||
            endpoint.Port is <= 0 or > 65535 ||
            !IPAddress.IsLoopback(endpoint.Address))
        {
            throw new ArgumentException(
                "RcAddress는 127.0.0.1:5572 같은 로컬 루프백 주소여야 합니다. 인증 없는 RC를 외부에 열지 마세요.",
                nameof(RcAddress));
        }

        RequireText(VfsCacheMode, nameof(VfsCacheMode));
        RequireText(VfsCacheMaxSize, nameof(VfsCacheMaxSize));
        RequireText(VfsCacheMaxAge, nameof(VfsCacheMaxAge));
        RequireText(DirCacheTime, nameof(DirCacheTime));
        RequireText(LogLevel, nameof(LogLevel));
    }

    private static void RequireText(string value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"{name} 값이 비어 있습니다.", name);
    }

    private static void EnsureStoragePath(string path, string name, bool isDirectory)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path))
            throw new ArgumentException($"{name}은(는) 전체 경로여야 합니다.", name);
        if (IsOnCDrive(path))
            throw new ArgumentException($"{name}은(는) C: 드라이브를 사용할 수 없습니다. F: 드라이브 경로를 지정하세요.", name);

        if (isDirectory)
        {
            if (File.Exists(path))
                throw new ArgumentException($"{name} 경로에 파일이 있습니다: {path}", name);
            return;
        }

        var fullPath = Path.GetFullPath(path);
        var root = Path.GetPathRoot(fullPath);
        var fileName = Path.GetFileName(fullPath);
        if (string.IsNullOrEmpty(fileName) ||
            string.Equals(
                fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                root?.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException($"{name}은(는) 파일 경로여야 합니다: {path}", name);
        }

        if (Directory.Exists(path))
            throw new ArgumentException($"{name} 경로가 폴더로 존재합니다: {path}", name);
    }

    private static bool IsOnCDrive(string path)
    {
        var root = Path.GetPathRoot(Path.GetFullPath(path));
        return root is { Length: >= 2 } &&
               char.ToUpperInvariant(root[0]) == 'C' &&
               root[1] == ':';
    }

    private static void EnsureDistinctPaths(string first, string second, string secondName)
    {
        var a = Path.GetFullPath(first).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var b = Path.GetFullPath(second).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException($"{secondName} 경로가 다른 저장 경로와 겹칩니다: {second}", secondName);
    }

    private static string GetDefaultConfigPath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if (string.IsNullOrWhiteSpace(appData))
            appData = Environment.GetEnvironmentVariable("APPDATA") ?? string.Empty;

        return string.IsNullOrWhiteSpace(appData)
            ? @"rclone\rclone.conf"
            : Path.Combine(appData, "rclone", "rclone.conf");
    }
}
