using System.Diagnostics;
using System.IO;
using System.Windows;
using Cardinal.Core;

namespace Cardinal.Windows;

/// <summary>
/// Starts the Cardinal service if it is not running. It goes on running when
/// the window closes, so that messages still arrive.
/// </summary>
public partial class App : Application
{
    public static string PipePath { get; } = $@"\\.\pipe\cardinal-{Environment.UserName}";

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        StartService();
    }

    private static void StartService()
    {
        var program = Path.Combine(AppContext.BaseDirectory, "cardinald.exe");
        if (!File.Exists(program) || IsRunning())
        {
            return;
        }
        var start = new ProcessStartInfo(program) { CreateNoWindow = true, UseShellExecute = false };
        start.Environment["CARDINAL_SOCKET"] = PipePath;
        Process.Start(start);
    }

    private static bool IsRunning()
    {
        try
        {
            ServiceLink.At(PipePath).AskAsync(Request.Make("hello")).GetAwaiter().GetResult();
            return true;
        }
        catch (Exception e) when (e is IOException or TimeoutException or ServiceError)
        {
            return false;
        }
    }
}
