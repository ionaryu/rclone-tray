using Microsoft.Win32;

namespace RcloneTray;

internal sealed record SavedAppSettings(string? CacheDir, string? MountPoint, bool? LoggingEnabled);

/// <summary>
/// Per-user settings shared by the installer and the tray app. Values are
/// stored under HKCU\Software\RcloneTray so no administrator rights are needed.
/// </summary>
internal static class AppSettings
{
    internal const string RegistryKeyPath = @"Software\RcloneTray";

    private const string CacheDirValueName = "CacheDir";
    private const string MountPointValueName = "MountPoint";
    private const string LoggingEnabledValueName = "LoggingEnabled";

    public static SavedAppSettings Load()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RegistryKeyPath, writable: false);
            if (key is null)
                return new SavedAppSettings(null, null, null);

            var cacheDir = NormalizeString(key.GetValue(CacheDirValueName) as string);
            var mountPoint = NormalizeString(key.GetValue(MountPointValueName) as string);
            bool? loggingEnabled = key.GetValue(LoggingEnabledValueName) switch
            {
                int value => value != 0,
                long value => value != 0,
                string value when int.TryParse(value, out var parsed) => parsed != 0,
                _ => null
            };
            return new SavedAppSettings(cacheDir, mountPoint, loggingEnabled);
        }
        catch
        {
            return new SavedAppSettings(null, null, null);
        }
    }

    public static void Save(string cacheDir, string mountPoint, bool loggingEnabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RegistryKeyPath, writable: true)
            ?? throw new InvalidOperationException(Ui.Strings.ErrorSettingsRegistryOpen);
        key.SetValue(CacheDirValueName, cacheDir, RegistryValueKind.String);
        key.SetValue(MountPointValueName, mountPoint, RegistryValueKind.String);
        key.SetValue(LoggingEnabledValueName, loggingEnabled ? 1 : 0, RegistryValueKind.DWord);
    }

    private static string? NormalizeString(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
