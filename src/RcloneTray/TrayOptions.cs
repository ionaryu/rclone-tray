using System.Net;
using System.Net.Sockets;

namespace RcloneTray;

/// <summary>
/// All user-specific defaults live here. The options dialog persists the cache
/// folder, mount drive letter, and logging switch for the current user.
/// </summary>
internal sealed record TrayOptions
{
    public bool LoggingEnabled { get; init; }
    public string RcloneExecutable { get; init; } = "rclone.exe";
    public string Remote { get; init; } = "gcrypt:";
    public string MountPoint { get; init; } = "X:";
    public string RcAddress { get; init; } = "127.0.0.1:5572";
    public string ConfigFile { get; init; } = GetDefaultConfigPath();
    public string CacheDir { get; init; } = Path.Combine(GetDefaultDataRoot(), "cache");
    public string LogFile { get; init; } = Path.Combine(GetDefaultDataRoot(), "logs", "rclone-mount.log");
    public string AppLogFile { get; init; } = Path.Combine(GetDefaultDataRoot(), "logs", "rclone-tray.log");
    public string VfsCacheMode { get; init; } = "full";
    public string VfsCacheMaxSize { get; init; } = "10G";
    public string VfsCacheMaxAge { get; init; } = "5m";
    public string DirCacheTime { get; init; } = "12h";
    public string LogLevel { get; init; } = "INFO";

    public static TrayOptions CreateDefault()
    {
        var defaults = new TrayOptions();
        var saved = AppSettings.Load();
        var mountPoint = NormalizeMountPoint(saved.MountPoint);
        return defaults with
        {
            CacheDir = saved.CacheDir ?? defaults.CacheDir,
            MountPoint = mountPoint.Length > 0 ? mountPoint : defaults.MountPoint,
            LoggingEnabled = saved.LoggingEnabled ?? defaults.LoggingEnabled
        };
    }

    public static string NormalizeMountPoint(string? value)
    {
        var text = (value ?? string.Empty).Trim().ToUpperInvariant();
        return text.Length == 1 && char.IsAsciiLetter(text[0]) ? text + ":" : text;
    }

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
        if (LoggingEnabled)
        {
            EnsureStoragePath(LogFile, nameof(LogFile), isDirectory: false);
            EnsureStoragePath(AppLogFile, nameof(AppLogFile), isDirectory: false);
            EnsureDistinctPaths(CacheDir, LogFile, nameof(LogFile));
            EnsureDistinctPaths(CacheDir, AppLogFile, nameof(AppLogFile));
            EnsureDistinctPaths(LogFile, AppLogFile, nameof(AppLogFile));
        }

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

    private static void EnsureDistinctPaths(string first, string second, string secondName)
    {
        var a = Path.GetFullPath(first).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var b = Path.GetFullPath(second).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException(Ui.Strings.ErrorStoragePathsOverlap(secondName, second), secondName);
    }

    private static string GetDefaultDataRoot()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(localAppData))
            localAppData = Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? string.Empty;
        if (string.IsNullOrWhiteSpace(localAppData))
        {
            var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!string.IsNullOrWhiteSpace(profile))
                localAppData = Path.Combine(profile, "AppData", "Local");
        }
        if (string.IsNullOrWhiteSpace(localAppData))
            localAppData = Path.GetTempPath();

        return Path.Combine(localAppData, "RcloneTray");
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
