using System.IO.Pipes;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Nodes;

namespace Cardinal.Core;

/// <summary>The service said no. The message is meant for the person.</summary>
public sealed class ServiceError(string message) : Exception(message);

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
            await pipe.ConnectAsync(2000, ct);
            return pipe;
        }
        var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        await socket.ConnectAsync(new UnixDomainSocketEndPoint(path), ct);
        return new NetworkStream(socket, ownsSocket: true);
    }

    public Task<Stream> OpenRawAsync(CancellationToken ct = default) => open(ct);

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
            throw new ServiceError(reply["error"]?.GetValue<string>() ?? "no answer");
        }
        return reply;
    }

    /// <summary>Yields true each time something changed, and false when the service goes.</summary>
    public async IAsyncEnumerable<bool> NewsAsync([EnumeratorCancellation] CancellationToken ct = default)
    {
        while (!ct.IsCancellationRequested)
        {
            Stream? stream = null;
            try
            {
                stream = await open(ct);
                await WriteLineAsync(stream, "{\"cmd\":\"watch\"}", ct);
            }
            catch (Exception e) when (e is IOException or SocketException or TimeoutException)
            {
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
