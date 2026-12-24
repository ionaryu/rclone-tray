using System.Text;

namespace RcloneTray;

/// <summary>
/// Small append-only diagnostic log. Logging must never prevent the tray from
/// running, so every I/O failure is swallowed after the constructor returns.
/// </summary>
internal sealed class TrayLog
{
    private const long MaxBytes = 2 * 1024 * 1024;
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private readonly object _sync = new();
    private readonly string _path;
    private readonly string? _directory;

    public TrayLog(string path)
    {
        _path = path;
        try
        {
            _directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (string.IsNullOrWhiteSpace(_directory))
                return;

            Directory.CreateDirectory(_directory);
            var info = new FileInfo(_path);
            if (info.Exists && info.Length > MaxBytes)
                File.Move(_path, _path + ".old", overwrite: true);
        }
        catch
        {
            // A missing F: drive is reported through StatusChanged and balloon
            // notifications by the service. Diagnostics must not crash startup.
        }
    }

    public void Info(string message) => Write("INFO", message);
    public void Warn(string message) => Write("WARN", message);
    public void Error(string message, Exception? exception = null) =>
        Write("ERROR", exception is null ? message : $"{message}{Environment.NewLine}{exception}");

    private void Write(string level, string message)
    {
        if (string.IsNullOrWhiteSpace(_directory))
            return;

        try
        {
            lock (_sync)
            {
                Directory.CreateDirectory(_directory);
                var line = $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz} [{level}] {message}{Environment.NewLine}";
                File.AppendAllText(_path, line, Utf8NoBom);
            }
        }
        catch
        {
            // Deliberately silent: a diagnostic log failure must not stop the mount.
        }
    }
}
