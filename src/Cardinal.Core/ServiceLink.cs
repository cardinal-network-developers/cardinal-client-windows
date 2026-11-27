using System.IO.Pipes;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Cardinal.Core.Typed;

namespace Cardinal.Core;

/// <summary>The service said no. The message is meant for the person.</summary>
public class ServiceError(string message) : Exception(message)
{
    /// <summary>The reply's key 0, the error's number (apps.md), where the service gave one.</summary>
    public long Status { get; init; } = Interface.Failed;

    /// <summary>The recovery words would let the same request through (error 5, needs words).</summary>
    public bool NeedsWords { get; init; }

    /// <summary>An `accept` of a new device's recovery invitation needs whom it is for (error 6, needs for).</summary>
    public bool NeedsFor { get; init; }

    /// <summary>Of error 4 to a page: the item too large for a message on its own, by its place as `after` counts.</summary>
    public long? At { get; init; }

    /// <summary>Of error 4 to a page: that item's id, in hex, where its records have one.</summary>
    public string? Item { get => item ?? (ItemId is { } id ? Convert.ToHexStringLower(id) : null); init => item = value; }

    private readonly string? item;

    /// <summary>Of error 4 to a page, read typed: that item's id, as its bytes.</summary>
    public byte[]? ItemId { get; init; }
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
/// A connection to the service: messages, each one record in the base
/// encoding, whose ends the channel marks (apps.md#the-local-interface). On
/// Windows a named pipe in message mode, elsewhere a Unix socket of type
/// SOCK_SEQPACKET, so that everything above this can be tested on any machine.
/// </summary>
public abstract class Connection : IAsyncDisposable
{
    /// <summary>Sends one message, whole.</summary>
    public abstract Task SendAsync(byte[] message, CancellationToken ct = default);

    /// <summary>The next message, whole; null once the service closed the connection.</summary>
    public abstract Task<byte[]?> ReceiveAsync(CancellationToken ct = default);

    public abstract ValueTask DisposeAsync();

    public static Connection Of(PipeStream pipe) => new Pipe(pipe);

    public static Connection Of(Socket socket) => new Seqpacket(socket);

    /// <summary>Sends a request, by name, and reads its reply. Throws <see cref="ServiceError"/> if it says no.</summary>
    public async Task<JsonObject> AskAsync(JsonObject request, CancellationToken ct = default)
    {
        var spec = Interface.Of(request);
        var message = Interface.Encode(request);
        if (message.Length > Wire.MaxMessage)
        {
            throw new ServiceError("That is too much to send at once.");
        }
        await SendAsync(message, ct);
        var reply = await ReceiveAsync(ct) ?? throw new ServiceError("no answer");
        return Interface.Decode(spec, reply);
    }

    /// <summary>
    /// Sends a request, typed, and reads its reply straight from the bytes.
    /// Throws <see cref="ServiceError"/> if it says no, or where its reply is
    /// not what the interface declares.
    /// </summary>
    public async Task<R> AskAsync<R>(Args<R> args, CancellationToken ct = default) where R : WireRecord
    {
        byte[] message;
        try
        {
            message = Wire.Encode(args);
        }
        catch (ArgumentException e)
        {
            // This window's mistake, said as the way by name said one.
            throw new ServiceError($"{e.Message}.");
        }
        if (message.Length > Wire.MaxMessage)
        {
            throw new ServiceError("That is too much to send at once.");
        }
        await SendAsync(message, ct);
        var reply = await ReceiveAsync(ct) ?? throw new ServiceError("no answer");
        return Read(args, reply);
    }

    /// <summary>
    /// Sends a request held as any (an answer's), typed, and reads its reply
    /// as its declaration says: for a request whose answer comes whole.
    /// </summary>
    public async Task<WireRecord> AskAnyAsync(WireRecord args, CancellationToken ct = default)
    {
        byte[] message;
        try
        {
            message = Wire.EncodeRequest(args);
        }
        catch (ArgumentException e)
        {
            throw new ServiceError($"{e.Message}.");
        }
        if (message.Length > Wire.MaxMessage)
        {
            throw new ServiceError("That is too much to send at once.");
        }
        await SendAsync(message, ct);
        var reply = await ReceiveAsync(ct) ?? throw new ServiceError("no answer");
        return ReadAny(args, reply);
    }

    /// <summary>A reply to a request held as any, typed. Throws <see cref="ServiceError"/> where it says no or cannot be read.</summary>
    internal static WireRecord ReadAny(WireRecord args, byte[] reply)
    {
        try
        {
            return Wire.ReplyOf(args, reply);
        }
        catch (Malformed e)
        {
            throw new ServiceError($"The answer to {args.WireName} was not one record ({e.Rule}).");
        }
        catch (NotAsDeclared e)
        {
            throw new ServiceError($"The answer to {args.WireName} could not be read: {e.Message}.");
        }
    }

    /// <summary>A reply, typed. Throws <see cref="ServiceError"/> where it says no or cannot be read.</summary>
    internal static R Read<R>(Args<R> args, byte[] reply) where R : WireRecord
    {
        try
        {
            return Wire.Reply(args, reply);
        }
        catch (Malformed e)
        {
            throw new ServiceError($"The answer to {args.RequestName} was not one record ({e.Rule}).");
        }
        catch (NotAsDeclared e)
        {
            // Not that the service is away: it said something this window cannot read.
            throw new ServiceError($"The answer to {args.RequestName} could not be read: {e.Message}.");
        }
    }

    private static IOException TooLong() => new("The service sent a message larger than a message may be.");

    private sealed class Pipe(PipeStream pipe) : Connection
    {
        private readonly byte[] buffer = new byte[64 * 1024];

        public override async Task SendAsync(byte[] message, CancellationToken ct = default)
        {
            // In message mode one write is one message.
            await pipe.WriteAsync(message, ct);
            await pipe.FlushAsync(ct);
        }

        public override async Task<byte[]?> ReceiveAsync(CancellationToken ct = default)
        {
            using var all = new MemoryStream();
            do
            {
                var n = await pipe.ReadAsync(buffer, ct);
                if (n == 0)
                {
                    return null;
                }
                all.Write(buffer, 0, n);
                if (all.Length > Wire.MaxMessage)
                {
                    throw TooLong();
                }
            }
            while (!pipe.IsMessageComplete);
            return all.ToArray();
        }

        public override ValueTask DisposeAsync() => pipe.DisposeAsync();
    }

    private sealed class Seqpacket(Socket socket) : Connection
    {
        // One more than a message may be, so that a longer one is seen, not cut.
        private readonly byte[] buffer = new byte[Wire.MaxMessage + 1];

        public override async Task SendAsync(byte[] message, CancellationToken ct = default) =>
            await socket.SendAsync(message, SocketFlags.None, ct);

        public override async Task<byte[]?> ReceiveAsync(CancellationToken ct = default)
        {
            var got = await socket.ReceiveAsync(buffer, SocketFlags.None, ct);
            if (got == 0)
            {
                return null;
            }
            return got > Wire.MaxMessage ? throw TooLong() : buffer[..got];
        }

        public override ValueTask DisposeAsync()
        {
            socket.Dispose();
            return ValueTask.CompletedTask;
        }
    }
}

/// <summary>
/// The Cardinal service, as this client reaches it: one request, one reply
/// (apps.md#the-local-interface).
/// </summary>
public sealed class ServiceLink(Func<CancellationToken, Task<Connection>> open)
{
    /// <summary>The interface this client was written for, as `hello` says it.</summary>
    public const int Api = 2;

    /// <summary>The most pages one request is followed through, so that a list that keeps growing ends.</summary>
    public const int MostPages = 10_000;

    /// <summary>
    /// Whether a service of this version (`hello`'s `version`) is one this
    /// window can read: the export's `min_service` (0.1.27) or later, read
    /// strictly, as the crate's `new_enough` reads it (<see cref="Wire.NewEnough"/>).
    /// </summary>
    public static bool NewEnough(string version) => Wire.NewEnough(version);

    public static ServiceLink At(string path) => new(ct => OpenAsync(path, ct));

    public static async Task<Connection> OpenAsync(string path, CancellationToken ct)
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
                pipe.ReadMode = PipeTransmissionMode.Message;
            }
            return Connection.Of(pipe);
        }
        var socket = new Socket(AddressFamily.Unix, SocketType.Seqpacket, ProtocolType.Unspecified);
        try
        {
            // Linux refuses to send a message larger than the socket's buffer.
            socket.SendBufferSize = Wire.MaxMessage + 4096;
            await socket.ConnectAsync(new UnixDomainSocketEndPoint(path), ct);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
        return Connection.Of(socket);
    }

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

    /// <summary>
    /// Asks the service something. Throws <see cref="ServiceError"/> if it
    /// says no. An answer that comes in pages comes whole, every page asked
    /// for in turn on one connection, unless the request asks for one page
    /// itself (with a cursor or `limit`). An item too large for a message on
    /// its own (error 4, which says which) is left out, and the rest asked
    /// for past it; <see cref="LeftOut"/> counts it.
    /// </summary>
    public async Task<JsonObject> AskAsync(JsonObject request, CancellationToken ct = default)
    {
        var spec = Interface.Of(request);
        await using var channel = await open(ct);
        if (spec.Paging == Paging.Whole || request.ContainsKey("after") || request.ContainsKey("before")
            || request.ContainsKey("limit"))
        {
            return await channel.AskAsync(request, ct);
        }
        // `messages` pages its one list back from the newest; the others,
        // every list in turn.
        var before = spec.Paging == Paging.Before;
        var cursor = spec.Arg(before ? "before" : "after")!;
        var lists = before ? spec.Lists.Take(1).ToList() : spec.Lists.ToList();
        JsonObject? reply = null;
        JsonNode? next = null;
        for (var pages = 0; pages < MostPages; pages++)
        {
            var again = (JsonObject)request.DeepClone();
            again[cursor.Name] = next?.DeepClone();
            JsonObject page;
            try
            {
                page = await channel.AskAsync(again, ct);
            }
            catch (ServiceError e) when (Past(e, before, cursor) is { } past)
            {
                LeftOut++;
                next = past;
                continue;
            }
            var grew = false;
            if (reply == null)
            {
                reply = page;
                grew = true;
            }
            else
            {
                foreach (var list in lists)
                {
                    if (page[list.Name] is not JsonArray more)
                    {
                        continue;
                    }
                    grew |= more.Count > 0;
                    var had = reply[list.Name] as JsonArray ?? [];
                    var items = before ? more.Concat(had) : had.Concat(more);
                    reply[list.Name] = new JsonArray(items.Select(x => x?.DeepClone()).ToArray());
                }
            }
            if (!True(page["more"]) || page["next"] is not { } n || !grew)
            {
                break;
            }
            // A cursor that is an id goes back as that id.
            next = cursor.Ty.Is == Ty.Of.Ref && n.GetValueKind() == JsonValueKind.String
                ? Interface.Id(n.GetValue<string>())
                : n.DeepClone();
        }
        reply ??= new JsonObject();
        reply.Remove("more");
        reply.Remove("next");
        return reply;
    }

    /// <summary>
    /// Asks the service something, typed, as <see cref="AskAsync(JsonObject, CancellationToken)"/>
    /// asks by name: an answer that comes in pages comes whole, every page
    /// asked for in turn on one connection, unless the arguments ask for one
    /// page themselves (a cursor or `limit`); an item too large for a message
    /// on its own (error 4) is left out, counted in <see cref="LeftOut"/>, and
    /// the rest asked for past it. Pages are put together by the request's
    /// declaration (its `page` and `lists`), one way for every request.
    /// </summary>
    public async Task<R> AskAsync<R>(Args<R> args, CancellationToken ct = default) where R : WireRecord
    {
        await using var channel = await open(ct);
        if (!Wire.Paged(args))
        {
            return await channel.AskAsync(args, ct);
        }
        R? reply = null;
        var asked = args;
        ServiceError? tooLarge = null;
        for (var pages = 0; pages < MostPages; pages++)
        {
            R page;
            try
            {
                page = await channel.AskAsync(asked, ct);
            }
            catch (ServiceError e) when (Wire.Past(asked, e) is { } past)
            {
                // Past it, from where the page that named it was asked.
                LeftOut++;
                tooLarge = e;
                asked = Wire.From(args, past);
                continue;
            }
            bool grew;
            if (reply == null)
            {
                reply = page;
                grew = true;
            }
            else
            {
                reply = Wire.Joined(args, reply, page, out grew);
            }
            if (Wire.NextOf(args, page) is not { } n || !grew)
            {
                break;
            }
            asked = Wire.From(args, n);
        }
        // A listing whose every item is too large is answered empty by the
        // page past the last of them, as any page past the last is.
        return reply == null
            ? throw tooLarge ?? new ServiceError($"{args.RequestName}: no answer")
            : Wire.Whole(args, reply);
    }

    /// <summary>A request held as any (an answer's), whose answer comes whole, on a connection of its own.</summary>
    public async Task<WireRecord> AskAnyAsync(WireRecord args, CancellationToken ct = default)
    {
        await using var channel = await open(ct);
        return await channel.AskAnyAsync(args, ct);
    }

    /// <summary>
    /// Where to ask from to go on past the item an error 4 names: the place
    /// after it, or, back from the newest, the item itself, by its id.
    /// Nothing for any other error, or one that does not say which item.
    /// </summary>
    private static JsonNode? Past(ServiceError e, bool before, FieldSpec cursor) =>
        e.Status != Interface.TooLarge || e.At is not { } at ? null
        : !before ? JsonValue.Create(at + 1)
        : e.Item is { Length: > 0 } id && cursor.Ty.Is == Ty.Of.Ref ? JsonValue.Create(Interface.Id(id))
        : null;

    /// <summary>How many items, each too large for a message on its own, answers in pages have left out.</summary>
    public int LeftOut { get; private set; }

    private static bool True(JsonNode? n) => n is JsonValue v && v.TryGetValue<bool>(out var b) && b;

    /// <summary>Why, when last tried, the channel could not be used; null if it could.</summary>
    public string? Taken { get; private set; }

    /// <summary>
    /// Starts a stream: the request, and its reply, which says whether it
    /// started. Then the connection carries the stream alone.
    /// </summary>
    public async Task<Connection> StreamAsync(JsonObject request, CancellationToken ct = default)
    {
        var channel = await open(ct);
        try
        {
            await channel.AskAsync(request, ct);
        }
        catch
        {
            await channel.DisposeAsync();
            throw;
        }
        return channel;
    }

    /// <summary>A stream, typed: the request, and its reply, which says whether it started.</summary>
    public async Task<Connection> StreamAsync<R>(Args<R> args, CancellationToken ct = default) where R : WireRecord
    {
        var channel = await open(ct);
        try
        {
            await channel.AskAsync(args, ct);
        }
        catch
        {
            await channel.DisposeAsync();
            throw;
        }
        return channel;
    }

    /// <summary>Yields true each time something changed, and false when the service goes.</summary>
    public async IAsyncEnumerable<bool> NewsAsync([EnumeratorCancellation] CancellationToken ct = default)
    {
        while (!ct.IsCancellationRequested)
        {
            Connection? channel = null;
            try
            {
                channel = await StreamAsync(new Asks.Watch(), ct);
                Taken = null;
            }
            catch (ChannelTaken e)
            {
                Taken = e.Message;
                channel = null;
            }
            // A pipe that is not this person's service's is as good as none.
            catch (Exception e) when (e is IOException or SocketException or TimeoutException or ServiceError)
            {
                // Not taken: gone, or not there yet, and to be started.
                Taken = null;
                channel = null;
            }
            if (channel != null)
            {
                while (true)
                {
                    byte[]? news;
                    try
                    {
                        news = await channel.ReceiveAsync(ct);
                    }
                    catch (Exception e) when (e is IOException or SocketException)
                    {
                        news = null;
                    }
                    if (news == null)
                    {
                        break;
                    }
                    // `changed` is the one event; another a later service
                    // sends says no more than that something did.
                    yield return true;
                }
                await channel.DisposeAsync();
            }
            yield return false;
            await Task.Delay(1000, ct);
        }
    }
}

/// <summary>
/// Tells the service a window is open, for as long as it is: a watch that
/// says `window`, held while the window is on the desktop. Bluetooth set to
/// "while Cardinal is open" is on while one is. The events on it are not read
/// for anything: the connection is what counts.
/// </summary>
public sealed class WindowOpen(ServiceLink service)
{
    public static Asks.Watch Watch => new(window: true);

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
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await using var channel = await service.StreamAsync(Watch, ct);
                while (await channel.ReceiveAsync(ct) != null)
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
