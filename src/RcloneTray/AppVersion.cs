namespace RcloneTray;

internal static class AppVersion
{
    public static string Display { get; } = ReadDisplayVersion();

    private static string ReadDisplayVersion()
    {
        var version = typeof(AppVersion).Assembly.GetName().Version;
        if (version is null)
            return "0.0.0";
        return version.Revision > 0 ? version.ToString(4) : version.ToString(3);
    }
}
