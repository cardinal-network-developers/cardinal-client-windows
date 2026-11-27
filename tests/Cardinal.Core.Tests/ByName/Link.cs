using System.Text.Json;
using System.Text.Json.Nodes;
using Cardinal.Core.Typed;

namespace Cardinal.Core;

// The way by name main had of asking the service (b5c5280; in the window
// until the typed rollout), out of the window: a request as a tree by name
// (Request.Make), sent and read through the converter (Interface), and
// followed through its pages. The tests ask with it where they set a
// service up, and hold the typed way to it.

/// <summary>Asking by name, on a connection and on the service.</summary>
public static class ByNameLink
{
    /// <summary>Of error 4 to a page: the item's id in hex, as the way by name held it.</summary>
    public static string? ItemHex(this ServiceError e) => e.ItemId is { } id ? Convert.ToHexStringLower(id) : null;

    /// <summary>Sends a request, by name, and reads its reply. Throws <see cref="ServiceError"/> if it says no.</summary>
    public static async Task<JsonObject> AskAsync(this Connection channel, JsonObject request, CancellationToken ct = default)
    {
        var spec = Interface.Of(request);
        var message = Interface.Encode(request);
        if (message.Length > Wire.MaxMessage)
        {
            throw new ServiceError("That is too much to send at once.");
        }
        await channel.SendAsync(message, ct);
        var reply = await channel.ReceiveAsync(ct) ?? throw new ServiceError("no answer");
        return Interface.Decode(spec, reply);
    }

    /// <summary>
    /// Asks the service something. Throws <see cref="ServiceError"/> if it
    /// says no. An answer that comes in pages comes whole, every page asked
    /// for in turn on one connection, unless the request asks for one page
    /// itself (with a cursor or `limit`). An item too large for a message on
    /// its own (error 4, which says which) is left out, and the rest asked
    /// for past it; <see cref="ServiceLink.LeftOut"/> counts it.
    /// </summary>
    public static async Task<JsonObject> AskAsync(this ServiceLink service, JsonObject request, CancellationToken ct = default)
    {
        var spec = Interface.Of(request);
        await using var channel = await service.Channel(ct);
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
        for (var pages = 0; pages < ServiceLink.MostPages; pages++)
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
                service.LeftOut++;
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
    /// Where to ask from to go on past the item an error 4 names: the place
    /// after it, or, back from the newest, the item itself, by its id.
    /// Nothing for any other error, or one that does not say which item.
    /// </summary>
    private static JsonNode? Past(ServiceError e, bool before, FieldSpec cursor) =>
        e.Status != Interface.TooLarge || e.At is not { } at ? null
        : !before ? JsonValue.Create(at + 1)
        : e.ItemHex() is { Length: > 0 } id && cursor.Ty.Is == Ty.Of.Ref ? JsonValue.Create(Interface.Id(id))
        : null;

    private static bool True(JsonNode? n) => n is JsonValue v && v.TryGetValue<bool>(out var b) && b;

    /// <summary>
    /// Starts a stream: the request, and its reply, which says whether it
    /// started. Then the connection carries the stream alone.
    /// </summary>
    public static async Task<Connection> StreamAsync(this ServiceLink service, JsonObject request, CancellationToken ct = default)
    {
        var channel = await service.Channel(ct);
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

    /// <summary>
    /// A call started or answered offers or takes voice and video where this
    /// computer can do video, or voice alone when <paramref name="video"/> is
    /// false; a group's call, and one from a computer that cannot, says
    /// nothing of formats, and is voice as calls always were.
    /// </summary>
    public static JsonObject WithFormats(this AppModel app, JsonObject request, bool group, bool video = true)
    {
        if (app.VideoHere && !group)
        {
            request["format_names"] = video ? new JsonArray(Formats.Voice, Formats.Video) : new JsonArray(Formats.Voice);
        }
        return request;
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
