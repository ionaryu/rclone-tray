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
        Ui.Initialize();
        var text = Ui.Strings;

        if (IsProcessElevated())
        {
            MessageBox.Show(
                text.ElevatedNotice,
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
                text.InvalidSettingsHeading + ex.Message,
                "RcloneTray",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        using var mutex = new Mutex(initiallyOwned: true, MutexName, out var createdNew);
        if (!createdNew)
        {
            MessageBox.Show(
                text.AlreadyRunningNotice,
                "RcloneTray",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        var log = new TrayLog(options.AppLogFile, options.LoggingEnabled);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
        {
            log.Error(text.LogUnhandledUiException, e.Exception);
            MessageBox.Show(
                text.UnexpectedErrorHeading + e.Exception.Message,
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
            log.Error(text.LogFatalStartup, ex);
            MessageBox.Show(
                text.StartupFailedHeading + ex.Message,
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
