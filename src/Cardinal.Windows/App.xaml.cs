using System.IO;
using System.Windows;
using Cardinal.Core;

namespace Cardinal.Windows;

/// <summary>
/// Knows the Cardinal service's program, which the window starts if it is not
/// running. It goes on running when the window closes, so that messages still
/// arrive.
/// </summary>
public partial class App : Application
{
    public static string PipePath { get; } = $@"\\.\pipe\cardinal-{Environment.UserName}";

    /// <summary>
    /// The service's program beside this one. The window asks it what data it
    /// would start on before starting it, since there is no `cardinal`
    /// command here to say why it would not start.
    /// </summary>
    public static ServiceProgram Program { get; } = new(
        Path.Combine(AppContext.BaseDirectory, "cardinald.exe"),
        [],
        new Dictionary<string, string>
        {
            ["CARDINAL_SOCKET"] = PipePath,
            // Nothing here collects what a service says: it keeps it (0.1.18 and later).
            ["CARDINAL_LOG_FILE"] = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Cardinal window", "service.log"),
        });
}
