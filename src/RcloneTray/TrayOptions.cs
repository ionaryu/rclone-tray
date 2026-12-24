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
                throw new InvalidOperationException(Ui.Strings.ErrorRcAddressFormat(RcAddress));

            var host = endpoint.AddressFamily == AddressFamily.InterNetworkV6
                ? $"[{endpoint.Address}]"
                : endpoint.Address.ToString();
            return new Uri($"http://{host}:{endpoint.Port}/", UriKind.Absolute);
        }
    }

    public void Validate()
    {
        var text = Ui.Strings;
        if (string.IsNullOrWhiteSpace(RcloneExecutable))
            throw new ArgumentException(text.ErrorOptionEmpty(nameof(RcloneExecutable)), nameof(RcloneExecutable));
        if (string.IsNullOrWhiteSpace(Remote) || !Remote.EndsWith(':'))
            throw new ArgumentException(text.ErrorRemoteFormat, nameof(Remote));
        if (MountPoint.Length != 2 || !char.IsAsciiLetter(MountPoint[0]) || MountPoint[1] != ':')
            throw new ArgumentException(text.ErrorMountPointFormat, nameof(MountPoint));
        if (!Path.IsPathFullyQualified(ConfigFile))
            throw new ArgumentException(text.ErrorConfigFullPath, nameof(ConfigFile));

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
            throw new ArgumentException(text.ErrorRcAddressLoopback, nameof(RcAddress));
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
            throw new ArgumentException(Ui.Strings.ErrorOptionEmpty(name), name);
    }

    private static void EnsureStoragePath(string path, string name, bool isDirectory)
    {
        var text = Ui.Strings;
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path))
            throw new ArgumentException(text.ErrorStorageFullPath(name), name);
        if (IsOnCDrive(path))
            throw new ArgumentException(text.ErrorStorageOnCDrive(name), name);

        if (isDirectory)
        {
            if (File.Exists(path))
                throw new ArgumentException(text.ErrorStoragePathIsFile(name, path), name);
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
            throw new ArgumentException(text.ErrorStorageMustBeFile(name, path), name);
        }

        if (Directory.Exists(path))
            throw new ArgumentException(text.ErrorStoragePathIsDirectory(name, path), name);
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
            throw new ArgumentException(Ui.Strings.ErrorStoragePathsOverlap(secondName, second), secondName);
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
