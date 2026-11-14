using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json.Nodes;

namespace Cardinal.Core;

/// <summary>
/// The service's own program, where the window starts it. On such a machine
/// there is no `cardinal` command to say why the service will not start on
/// data another version wrote, or to clear it, so the program says and does
/// that itself: `--store` and `--clear` each answer in one line of JSON and
/// start nothing.
/// </summary>
public sealed class ServiceProgram(
    string path,
    IReadOnlyList<string>? arguments = null,
    IReadOnlyDictionary<string, string>? environment = null)
{
    private Process? running;

    public bool Exists => File.Exists(path);

    /// <summary>Whether the service this window started still runs.</summary>
    public bool Running => running is { HasExited: false };

    private ProcessStartInfo Info(IEnumerable<string> args)
    {
        var info = new ProcessStartInfo(path) { CreateNoWindow = true, UseShellExecute = false };
        foreach (var a in args)
        {
            info.ArgumentList.Add(a);
        }
        foreach (var (key, value) in environment ?? new Dictionary<string, string>())
        {
            info.Environment[key] = value;
        }
        return info;
    }

    /// <summary>The program's one line of JSON for an option, or nothing if it gave none.</summary>
    private async Task<JsonObject?> SaysAsync(string option, CancellationToken ct)
    {
        var info = Info([option]);
        info.RedirectStandardOutput = true;
        try
        {
            using var asked = Process.Start(info);
            if (asked == null)
            {
                return null;
            }
            var said = await asked.StandardOutput.ReadToEndAsync(ct);
            await asked.WaitForExitAsync(ct);
            return JsonNode.Parse(said.Trim())?.AsObject();
        }
        catch (Exception e) when (e is Win32Exception or IOException or System.Text.Json.JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>
    /// What data the service would start on. If the program cannot say, it is
    /// taken as nothing to refuse: the service says for itself when started.
    /// </summary>
    public async Task<Store> StoreAsync(CancellationToken ct = default) =>
        await SaysAsync("--store", ct) is { } said ? Store.From(said) : new Store("");

    /// <summary>
    /// Removes what the service wrote, so that this device can be set up
    /// again. Returns nothing when done, or why it was not, in the program's
    /// words.
    /// </summary>
    public async Task<string?> ClearAsync(CancellationToken ct = default)
    {
        var said = await SaysAsync("--clear", ct);
        return said?["ok"]?.GetValue<bool>() == true
            ? null
            : said?["error"]?.GetValue<string>() ?? "Cardinal's data could not be removed.";
    }

    /// <summary>Starts the service, unless this window started it and it still runs.</summary>
    public void Start()
    {
        if (Running || !Exists)
        {
            return;
        }
        try
        {
            running = Process.Start(Info(arguments ?? []));
        }
        catch (Win32Exception)
        {
            running = null;
        }
    }

    /// <summary>
    /// Stops the service this started. A window never does: the service goes
    /// on when the window closes, so that messages still arrive.
    /// </summary>
    public void Stop()
    {
        if (running is { HasExited: false } started)
        {
            started.Kill();
            started.WaitForExit();
        }
        running = null;
    }
}
