using System.Security.Principal;
using System.Windows.Forms;

namespace RcloneTray;

internal static class Program
{
    private const string MutexName = @"Local\RcloneTray.SingleInstance";

    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        if (IsProcessElevated())
        {
            MessageBox.Show(
                "관리자 권한으로 실행되고 있습니다.\n\n" +
                "--network-mode로 마운트한 드라이브가 일반 Windows 탐색기에 보이도록 " +
                "RcloneTray를 일반 사용자 권한으로 다시 실행해 주세요.",
                "RcloneTray",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        TrayOptions options;
        try
        {
            options = TrayOptions.CreateDefault();
            options.Validate();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "RcloneTray 설정이 올바르지 않습니다.\n\n" + ex.Message,
                "RcloneTray",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        using var mutex = new Mutex(initiallyOwned: true, MutexName, out var createdNew);
        if (!createdNew)
        {
            MessageBox.Show(
                "RcloneTray가 이미 실행 중입니다. 알림 영역의 아이콘을 확인해 주세요.",
                "RcloneTray",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        var log = new TrayLog(options.AppLogFile);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
        {
            log.Error("처리되지 않은 UI 스레드 예외가 발생했습니다.", e.Exception);
            MessageBox.Show(
                "예상하지 못한 오류가 발생했습니다.\n\n" + e.Exception.Message,
                "RcloneTray",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        };

        try
        {
            using var context = new TrayApplicationContext(options, log);
            Application.Run(context);
            GC.KeepAlive(mutex);
        }
        catch (Exception ex)
        {
            log.Error("RcloneTray를 실행하는 중 치명적인 오류가 발생했습니다.", ex);
            MessageBox.Show(
                "RcloneTray를 시작하지 못했습니다.\n\n" + ex.Message,
                "RcloneTray",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private static bool IsProcessElevated()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }
}
