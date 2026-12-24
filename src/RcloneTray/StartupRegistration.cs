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
            ?? throw new InvalidOperationException("Windows 시작 프로그램 레지스트리 키를 열지 못했습니다.");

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
            throw new InvalidOperationException("현재 실행 파일 경로를 확인하지 못해 자동 실행을 등록할 수 없습니다.");
        }

        key.SetValue(ValueName, $"\"{executable}\"", RegistryValueKind.String);
    }
}
