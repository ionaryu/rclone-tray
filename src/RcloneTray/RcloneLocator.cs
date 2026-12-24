namespace RcloneTray;

internal static class RcloneLocator
{
    public static string Resolve(string configured)
    {
        var requested = Environment.ExpandEnvironmentVariables(configured.Trim().Trim('"'));
        if (string.IsNullOrWhiteSpace(requested))
            throw new InvalidOperationException("rclone 실행 파일 경로가 비어 있습니다.");
        if (Path.GetExtension(requested).Length == 0)
            requested += ".exe";

        if (Path.IsPathFullyQualified(requested))
            return Probe(requested) ??
                   throw new FileNotFoundException($"rclone 실행 파일을 찾을 수 없습니다: {requested}", requested);

        if (requested.Contains(Path.DirectorySeparatorChar) || requested.Contains(Path.AltDirectorySeparatorChar))
        {
            var relative = Path.Combine(AppContext.BaseDirectory, requested);
            return Probe(relative) ??
                   throw new FileNotFoundException(
                       $"rclone 실행 파일을 찾을 수 없습니다: {relative}",
                       requested);
        }

        var besideApplication = Path.Combine(AppContext.BaseDirectory, requested);
        var found = Probe(besideApplication);
        if (found is not null)
            return found;

        var path = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        foreach (var rawDirectory in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var directory = rawDirectory.Trim('"');
            if (directory.Length == 0)
                continue;

            string candidate;
            try
            {
                candidate = Path.Combine(directory, requested);
            }
            catch (ArgumentException)
            {
                continue;
            }

            found = Probe(candidate);
            if (found is not null)
                return found;
        }

        // winget installs rclone.exe into this per-user links folder.
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (!string.IsNullOrWhiteSpace(localAppData))
        {
            var wingetCandidate = Path.Combine(localAppData, "Microsoft", "WinGet", "Links", requested);
            found = Probe(wingetCandidate);
            if (found is not null)
                return found;
        }

        throw new FileNotFoundException(
            $"'{requested}'을(를) 찾을 수 없습니다. rclone을 설치하거나 TrayOptions.RcloneExecutable에 rclone.exe 전체 경로를 지정하세요.",
            requested);
    }

    private static string? Probe(string candidate)
    {
        try
        {
            if (!File.Exists(candidate))
                return null;

            var fullPath = Path.GetFullPath(candidate);
            return ResolveLaunchPath(fullPath);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    /// <summary>
    /// WinGet installs rclone under Packages and exposes a symlink in Links.
    /// Starting the symlink from an installer-hosted process can fail with
    /// ERROR_UNTRUSTED_MOUNT_POINT (448), even though the linked package file
    /// starts normally. Prefer the real executable path. If Windows also
    /// blocks link resolution in that process, locate the package executable
    /// directly under the per-user WinGet package directory.
    /// </summary>
    private static string ResolveLaunchPath(string executablePath)
    {
        var isReparsePoint = true;
        try
        {
            isReparsePoint = (File.GetAttributes(executablePath) & FileAttributes.ReparsePoint) != 0;
        }
        catch (Exception ex) when (IsPathResolutionException(ex))
        {
            // Fall through to the WinGet package lookup below.
        }

        if (!isReparsePoint)
            return executablePath;

        try
        {
            var info = new FileInfo(executablePath);
            if (info.ResolveLinkTarget(returnFinalTarget: true) is FileInfo target &&
                File.Exists(target.FullName))
            {
                return target.FullName;
            }
        }
        catch (Exception ex) when (IsPathResolutionException(ex))
        {
            // Some host processes cannot traverse the WinGet Links symlink.
        }

        return TryFindInWinGetPackage(executablePath, out var packageExecutable)
            ? packageExecutable
            : executablePath;
    }

    private static bool TryFindInWinGetPackage(string executablePath, out string resolved)
    {
        resolved = string.Empty;
        try
        {
            if (!string.Equals(Path.GetFileName(executablePath), "rclone.exe", StringComparison.OrdinalIgnoreCase))
                return false;

            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(localAppData))
                localAppData = Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? string.Empty;
            if (string.IsNullOrWhiteSpace(localAppData))
                return false;

            var packagesRoot = Path.Combine(localAppData, "Microsoft", "WinGet", "Packages");
            if (!Directory.Exists(packagesRoot))
                return false;

            string? best = null;
            var bestWriteTime = DateTime.MinValue;
            foreach (var packageDirectory in Directory.EnumerateDirectories(packagesRoot, "Rclone.Rclone_*"))
            {
                try
                {
                    foreach (var candidate in Directory.EnumerateFiles(
                                 packageDirectory,
                                 "rclone.exe",
                                 SearchOption.AllDirectories))
                    {
                        var writeTime = File.GetLastWriteTimeUtc(candidate);
                        if (best is not null &&
                            (writeTime < bestWriteTime ||
                             (writeTime == bestWriteTime && string.CompareOrdinal(candidate, best) <= 0)))
                        {
                            continue;
                        }

                        best = candidate;
                        bestWriteTime = writeTime;
                    }
                }
                catch (Exception ex) when (IsPathResolutionException(ex))
                {
                    // Keep looking in other package folders/versions.
                }
            }

            if (best is null)
                return false;

            resolved = Path.GetFullPath(best);
            return true;
        }
        catch (Exception ex) when (IsPathResolutionException(ex))
        {
            return false;
        }
    }

    private static bool IsPathResolutionException(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or NotSupportedException or System.Security.SecurityException;
}
