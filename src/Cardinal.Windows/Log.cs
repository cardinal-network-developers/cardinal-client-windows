using System.IO;

namespace Cardinal.Windows;

/// <summary>
/// What went wrong where nobody saw it, kept beside the window's other state:
/// %LOCALAPPDATA%\Cardinal window\window.log, the last 256 KiB.
/// </summary>
public static class Log
{
    private static readonly string At = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Cardinal window", "window.log");

    public static void Write(string what)
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(At)!);
            if (File.Exists(At) && new FileInfo(At).Length > 256 * 1024)
            {
                File.Move(At, At + ".old", true);
            }
            File.AppendAllText(At, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {what}{Environment.NewLine}");
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
