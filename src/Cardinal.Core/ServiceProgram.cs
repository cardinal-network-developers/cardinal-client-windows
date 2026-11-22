using System.ComponentModel;
using System.Diagnostics;

namespace Cardinal.Core;

/// <summary>
/// The service's own program, where the window starts it. On such a machine
/// there is no `cardinal` command to say why the service will not start on
/// data another version wrote, or to clear it, so the program says and does
/// that itself: `--store` and `--clear` each answer with one record in the
/// base encoding, numbered as a reply is (apps.md, What the program says),
/// and start nothing.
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

    /// <summary>What the program wrote for an option, as it is, or nothing if it could not be asked.</summary>
    private async Task<byte[]?> SaysAsync(string option, CancellationToken ct)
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
            using var said = new MemoryStream();
            await asked.StandardOutput.BaseStream.CopyToAsync(said, ct);
            await asked.WaitForExitAsync(ct);
            return said.ToArray();
        }
        catch (Exception e) when (e is Win32Exception or IOException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>
    /// What data the service would start on. If the program cannot say, it is
    /// taken as nothing to refuse: the service says for itself when started.
    /// </summary>
    public async Task<Store> StoreAsync(CancellationToken ct = default) =>
        await SaysAsync("--store", ct) is { } said ? Store.Said(said) : new Store("");

    /// <summary>
    /// Removes what the service wrote, so that this device can be set up
    /// again. Returns nothing when done, or why it was not, in the program's
    /// words.
    /// </summary>
    public async Task<string?> ClearAsync(CancellationToken ct = default) =>
        Cleared(await SaysAsync("--clear", ct));

    /// <summary>What `--clear` wrote, read: nothing when done, or why it was not.</summary>
    public static string? Cleared(byte[]? said)
    {
        const string notRemoved = "Cardinal's data could not be removed.";
        try
        {
            // What is not one record says nothing of why.
            Interface.Record(said ?? [], "--clear");
        }
        catch (ServiceError)
        {
            return notRemoved;
        }
        try
        {
            Interface.DecodeProgram("--clear", said!);
            return null;
        }
        catch (ServiceError e)
        {
            return e.Message;
        }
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
