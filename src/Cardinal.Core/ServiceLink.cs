using System.IO.Pipes;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Nodes;

namespace Cardinal.Core;

/// <summary>The service said no. The message is meant for the person.</summary>
public class ServiceError(string message) : Exception(message)
{
    /// <summary>The recovery words would let the same request through (`needs_words`).</summary>
    public bool NeedsWords { get; init; }

    /// <summary>An `accept` of a new device's recovery invitation needs whom it is for (`needs_for`).</summary>
    public bool NeedsFor { get; init; }
}

/// <summary>
/// Cardinal's channel on this computer was made by another account, so
/// nothing is sent over it.
/// </summary>
public sealed class ChannelTaken(string says) : ServiceError(says)
{
    public ChannelTaken() : this(Words.ChannelTaken)
    {
    }
}

/// <summary>
/// The Cardinal service, as this client reaches it: one JSON request per line
/// (apps.md#the-local-interface). A named pipe on Windows, a socket elsewhere,
/// so that everything above this can be tested on any machine.
/// </summary>
public sealed class ServiceLink(Func<CancellationToken, Task<Stream>> open)
{
    /// <summary>The interface this client was written for.</summary>
    public const int Api = 1;

    public static ServiceLink At(string path) => new(ct => OpenAsync(path, ct));

    public static async Task<Stream> OpenAsync(string path, CancellationToken ct)
    {
        if (path.StartsWith(@"\\.\pipe\", StringComparison.Ordinal))
        {
            var name = path[@"\\.\pipe\".Length..];
            var pipe = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous);
            try
            {
                await pipe.ConnectAsync(2000, ct);
            }
            catch (UnauthorizedAccessException)
            {
                // A service started as administrator, or another account's
                // pipe, lets this window in no more than it could be trusted.
                pipe.Dispose();
                throw new ChannelTaken(Words.ChannelShut);
            }
            if (OperatingSystem.IsWindows())
            {
                Ours(pipe);
            }
            return pipe;
        }
        var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        await socket.ConnectAsync(new UnixDomainSocketEndPoint(path), ct);
        return new NetworkStream(socket, ownsSocket: true);
    }

    public Task<Stream> OpenRawAsync(CancellationToken ct = default) => open(ct);

    /// <summary>
    /// The pipe is this person's service's, not one another account made by
    /// its name while none ran: what goes over it, the words of messages
    /// among them, is for nobody else. A service is owned by the account
    /// that started it, or by Administrators where it was started elevated.
    /// </summary>
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static void Ours(NamedPipeClientStream pipe)
    {
        var owner = pipe.GetAccessControl().GetOwner(typeof(System.Security.Principal.SecurityIdentifier))
            as System.Security.Principal.SecurityIdentifier;
        using var me = System.Security.Principal.WindowsIdentity.GetCurrent();
        var admin = new System.Security.Principal.SecurityIdentifier(
            System.Security.Principal.WellKnownSidType.BuiltinAdministratorsSid, null);
        var ours = owner != null
            && (owner == me.User || (owner == admin && (me.Groups?.Contains(admin) ?? false)));
        if (!ours)
        {
            pipe.Dispose();
            throw new ChannelTaken();
        }
    }

    public static async Task WriteLineAsync(Stream to, string line, CancellationToken ct = default)
    {
        await to.WriteAsync(Encoding.UTF8.GetBytes(line + "\n"), ct);
        await to.FlushAsync(ct);
    }

    /// <summary>Asks the service something. Throws <see cref="ServiceError"/> if it says no.</summary>
    public async Task<JsonObject> AskAsync(JsonObject request, CancellationToken ct = default)
    {
        await using var stream = await open(ct);
        await WriteLineAsync(stream, request.ToJsonString(), ct);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        var line = await reader.ReadLineAsync(ct) ?? throw new ServiceError("no answer");
        var reply = JsonNode.Parse(line)?.AsObject() ?? throw new ServiceError("no answer");
        if (reply["ok"]?.GetValue<bool>() != true)
        {
            throw new ServiceError(reply["error"]?.GetValue<string>() ?? "no answer")
            {
                NeedsWords = reply["needs_words"] is JsonValue w && w.TryGetValue<bool>(out var words) && words,
                NeedsFor = reply["needs_for"] is JsonValue f && f.TryGetValue<bool>(out var whom) && whom,
            };
        }
        return reply;
    }

    /// <summary>Why, when last tried, the channel could not be used; null if it could.</summary>
    public string? Taken { get; private set; }

    /// <summary>Yields true each time something changed, and false when the service goes.</summary>
    public async IAsyncEnumerable<bool> NewsAsync([EnumeratorCancellation] CancellationToken ct = default)
    {
        while (!ct.IsCancellationRequested)
        {
            Stream? stream = null;
            try
            {
                stream = await open(ct);
                Taken = null;
                await WriteLineAsync(stream, "{\"cmd\":\"watch\"}", ct);
            }
            catch (ChannelTaken e)
            {
                Taken = e.Message;
                stream = null;
            }
            // A pipe that is not this person's service's is as good as none.
            catch (Exception e) when (e is IOException or SocketException or TimeoutException or ServiceError)
            {
                // Not taken: gone, or not there yet, and to be started.
                Taken = null;
                stream = null;
            }
            if (stream != null)
            {
                using var reader = new StreamReader(stream, Encoding.UTF8);
                while (true)
                {
                    string? line;
                    try
                    {
                        line = await reader.ReadLineAsync(ct);
                    }
                    catch (IOException)
                    {
                        line = null;
                    }
                    if (line == null)
                    {
                        break;
                    }
                    yield return true;
                }
                await stream.DisposeAsync();
            }
            yield return false;
            await Task.Delay(1000, ct);
        }
    }
}

/// <summary>
/// Tells the service a window is open, for as long as it is: a watch that
/// says `window` (`{"cmd":"watch","window":true}`), held while the window is
/// on the desktop. Bluetooth set to "while Cardinal is open" is on while one
/// is. The news on it is not read for anything: the connection is what
/// counts. A service that does not know the field takes it as a watch.
/// </summary>
public sealed class WindowOpen(ServiceLink service)
{
    public const string Watch = "{\"cmd\":\"watch\",\"window\":true}";

    private CancellationTokenSource? open;

    /// <summary>Whether the service is being told a window is open.</summary>
    public bool IsOpen => open != null;

    /// <summary>The window is shown: from now until <see cref="Closed"/>, the service is told so.</summary>
    public void Opened()
    {
        if (open != null)
        {
            return;
        }
        open = new CancellationTokenSource();
        _ = HoldAsync(open.Token);
    }

    /// <summary>The window is gone from the desktop, though Cardinal goes on.</summary>
    public void Closed()
    {
        open?.Cancel();
        open = null;
    }

    private async Task HoldAsync(CancellationToken ct)
    {
        var buffer = new byte[512];
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await using var stream = await service.OpenRawAsync(ct);
                await ServiceLink.WriteLineAsync(stream, Watch, ct);
                while (await stream.ReadAsync(buffer, ct) > 0)
                {
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception e) when (e is IOException or SocketException or TimeoutException or ServiceError)
            {
                // Gone, or not there yet: tried again.
            }
            try
            {
                await Task.Delay(1000, ct);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }
}

/// <summary>Builds a request.</summary>
public static class Request
{
    public static JsonObject Make(string cmd, params (string Key, JsonNode? Value)[] fields)
    {
        var json = new JsonObject { ["cmd"] = cmd };
        foreach (var (key, value) in fields)
        {
            json[key] = value;
        }
        return json;
    }
}
