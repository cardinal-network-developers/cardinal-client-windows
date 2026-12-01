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
    /// <summary>One Cardinal for each person: started again, it shows the one running.</summary>
    private static readonly string Shown = $@"Local\Cardinal-show-{Environment.UserName}";
    private EventWaitHandle? show;
    private Tray? tray;
    private MainWindow? window;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // What stopped the window is kept, for whoever looks at its log. A
        // service that went while it was asked something, or said no, stops
        // nothing: it is said.
        DispatcherUnhandledException += (_, x) =>
        {
            if (x.Exception is IOException or ServiceError && window != null)
            {
                Log.Write($"asking the service: {x.Exception}");
                window.Say(x.Exception is ServiceError e ? e.Message : "Cardinal is not running");
                x.Handled = true;
                return;
            }
            Log.Write($"window stopped: {x.Exception}");
        };
        // Files given (from Send to) are to be shared.
        var files = e.Args.Where(a => !a.StartsWith("--", StringComparison.Ordinal))
            .Where(a => File.Exists(a) || Directory.Exists(a))
            .Select(Path.GetFullPath).ToList();
        show = new EventWaitHandle(false, EventResetMode.AutoReset, Shown, out var first);
        if (!first)
        {
            // Another runs: it shows its window, and is handed the files;
            // this one goes.
            if (files.Count > 0)
            {
                Inbox.Leave(files);
            }
            show.Set();
            Shutdown();
            return;
        }
        window = new MainWindow();
        tray = new Tray(Open, () => _ = window.CopyToDevicesAsync(), Quit);
        var watcher = new Thread(() =>
        {
            while (show.WaitOne())
            {
                Dispatcher.BeginInvoke(() =>
                {
                    Open();
                    ShareLeft();
                });
            }
        }) { IsBackground = true };
        watcher.Start();
        // At login it starts with no window, and tells of what comes.
        if (e.Args.Contains("--background"))
        {
            window.Begin();
        }
        else
        {
            window.Show();
            if (files.Count > 0)
            {
                Inbox.Leave(files);
            }
            ShareLeft();
        }
    }

    /// <summary>Asks who to share what was handed over with, one handing at a time.</summary>
    private void ShareLeft()
    {
        foreach (var files in Inbox.Take(TimeSpan.FromMinutes(1)))
        {
            window?.ShareFromDisk(files);
        }
    }

    /// <summary>Shows the window, in front.</summary>
    private void Open()
    {
        if (window == null)
        {
            return;
        }
        window.Show();
        if (window.WindowState == WindowState.Minimized)
        {
            window.WindowState = WindowState.Normal;
        }
        window.Activate();
    }

    /// <summary>Ends the window, its icon and its notifications; the service goes on.</summary>
    private void Quit()
    {
        tray?.Dispose();
        tray = null;
        window?.Quit();
        Shutdown();
    }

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
