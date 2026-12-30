namespace RcloneTray;

internal static class RcloneCommandBuilder
{
    public static string[] BuildArguments(TrayOptions options)
    {
        var arguments = new List<string>
        {
            "mount",
            options.Remote,
            options.MountPoint,
            "--rc",
            "--rc-no-auth",
            "--rc-addr",
            options.RcAddress,
            "--cache-dir",
            options.CacheDir,
            "--vfs-cache-mode",
            options.VfsCacheMode,
            "--vfs-cache-max-size",
            options.VfsCacheMaxSize,
            "--vfs-cache-max-age",
            options.VfsCacheMaxAge,
            "--dir-cache-time",
            options.DirCacheTime,
            "--network-mode",
            "--links",
            "--config",
            options.ConfigFile
        };

        if (options.LoggingEnabled)
        {
            arguments.Add("--log-file");
            arguments.Add(options.LogFile);
            arguments.Add("--log-level");
            arguments.Add(options.LogLevel);
        }

        return arguments.ToArray();
    }

    public static string FormatForLog(IEnumerable<string> arguments) =>
        string.Join(' ', arguments.Select(QuoteForDisplay));

    private static string QuoteForDisplay(string argument)
    {
        if (argument.Length == 0)
            return "\"\"";

        var needsQuotes = argument.Any(c => char.IsWhiteSpace(c) || c == '"');
        return needsQuotes ? "\"" + argument.Replace("\"", "\\\"") + "\"" : argument;
    }
}
