using Microsoft.Win32;

namespace RcloneTray;

/// <summary>
/// Per-user "run at logon" registration. HKCU\...\Run launches the app with a
/// standard (non-elevated) token, which is required for --network-mode drives.
/// Nothing is written until the user toggles the tray menu item.
/// </summary>
internal static class StartupRegistration
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "RcloneTray";

    public static bool IsEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
            return key?.GetValue(ValueName) is string command && !string.IsNullOrWhiteSpace(command);
        }
        catch
        {
            return false;
        }
    }

    public static void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true)
            ?? throw new InvalidOperationException(Ui.Strings.ErrorStartupRegistryOpen);

        if (!enabled)
        {
            key.DeleteValue(ValueName, throwOnMissingValue: false);
            return;
        }

        var executable = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(executable) ||
            !File.Exists(executable) ||
            !string.Equals(Path.GetExtension(executable), ".exe", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(Ui.Strings.ErrorStartupExecutableUnknown);
        }

        key.SetValue(ValueName, $"\"{executable}\"", RegistryValueKind.String);
    }
}
