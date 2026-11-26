using System.Text.Json.Nodes;
using Cardinal.Core;

namespace Cardinal.Core.Tests;

/// <summary>
/// The way by name, as main (b5c5280) had it where the typed way replaced
/// it, kept whole to compare with: what the window worked out of a `call`
/// reply, wrote as `call-media` frames and made of each frame it read, and
/// how it listed contacts to share with and to choose as guardians. The
/// rest of the way by name is still the client's own (Interface, the
/// converters `From(JsonNode)`), and is compared where it stands.
/// </summary>
internal static class ByName
{
    /// <summary>AppModel.LoadCallAsync's sums, by name.</summary>
    public static CallNow CallNow(JsonNode call)
    {
        var state = call["state"]!.GetValue<string>();
        static bool Names(JsonNode? list) => list is JsonArray l && l.Any(f => f?.GetValue<string>() == Formats.VideoHex);
        var inGroup = call["group"] != null;
        var people = call["people"]?.GetValue<int>() ?? call["linked"]?.GetValue<int>() + 1;
        return new CallNow(
            inGroup,
            Names(call["offered"]),
            state == "live" && !inGroup && Names(call["they_take"] ?? call["taken"]),
            state == "live" && !inGroup ? Cameras.Of(call["camera"]) : null,
            state == "ringing" && inGroup ? "" : Words.CallLine(state, call["seconds"]?.GetValue<long>() ?? 0),
            state == "live" && people is { } n ? Words.OnTheCall(n) : "");
    }

    /// <summary>AppModel.SharableAsync, by name.</summary>
    public static List<(string Name, string Id, string Category)> Sharable(JsonObject reply) =>
        reply["contacts"]!.AsArray()
            .Where(c => !(c!["refused"]?.GetValue<bool>() ?? false))
            .Select(c => (c!["name"]!.GetValue<string>(), c["identity"]!.GetValue<string>(), c["category"]?.GetValue<string>() ?? "People"))
            .OrderBy(c => c.Item3).ThenBy(c => c.Item1, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

    /// <summary>AppModel.TrustedAsync, by name.</summary>
    public static List<string> Trusted(JsonObject v) =>
        Guardians.Each(v["contacts"])
            .Where(c => Guardians.True(c?["trusted"]) && !Guardians.True(c?["refused"]))
            .Select(c => Guardians.Str(c?["name"]))
            .Where(n => n.Length > 0)
            .ToList();

    // ---- call-media, as CallLine wrote and read it ----

    public static Value.Record Audio(byte[] frame) => new Value.Record().With(0, Interface.Audio).With(Interface.FrameData, frame);

    public static Value.Record Video(byte[] packet) =>
        new Value.Record().With(0, Interface.Frame).With(Interface.FrameData, packet).With(Interface.FrameFormat, Formats.VideoName);

    public static Value.Record Picture(byte[] packet, int size) =>
        new Value.Record().With(0, Interface.Frame).With(Interface.FrameData, packet)
            .With(Interface.FrameFormat, Formats.VideoName).With(Interface.FrameSize, size);

    public static Value.Record Level(string voice, int level) =>
        new Value.Record().With(0, Interface.Level).With(Interface.LevelLevel, level).With(Interface.FrameFrom, Convert.FromHexString(voice));

    public static Value.Record Key(string voice, int size) =>
        new Value.Record().With(0, Interface.Key).With(Interface.FrameFrom, Convert.FromHexString(voice)).With(Interface.FrameSize, size);

    public static Value.Record Viewport(int width, int height) =>
        new Value.Record().With(0, Interface.Viewport).With(Interface.ViewportWidth, width).With(Interface.ViewportHeight, height);

    /// <summary>
    /// What CallLine.ListenAsync handed on of one message, by name, as a
    /// line: the call it made, or nothing. Sound is said as the voice and
    /// the frame's bytes, before they are decoded.
    /// </summary>
    public static string? Heard(byte[] message)
    {
        Value.Record said;
        try
        {
            said = Value.Decode(message) as Value.Record ?? new Value.Record();
        }
        catch (Malformed)
        {
            return null;
        }
        var kind = said.Uint(0);
        if (kind == Interface.Viewport)
        {
            return said[Interface.ViewportWidth] is Value.Int w && said[Interface.ViewportHeight] is Value.Int h
                ? $"viewport {(said[Interface.FrameFrom] is Value.Bytes v ? Convert.ToHexStringLower(v.B) : "")} {w.N} {h.N}"
                : null;
        }
        if (kind == Interface.Frame)
        {
            if (said[Interface.FrameData] is Value.Bytes packet
                && said[Interface.FrameFormat] is Value.Bytes format && format.B.AsSpan().SequenceEqual(Formats.VideoName))
            {
                var size = said[Interface.FrameSize] is Value.Int { N: >= 0 and <= 2 } z ? (int)z.N : 0;
                return $"video {(said[Interface.FrameFrom] is Value.Bytes v ? Convert.ToHexStringLower(v.B) : "")} {size} "
                    + Convert.ToHexStringLower(packet.B);
            }
            return null;
        }
        if (kind == Interface.Asked)
        {
            return $"asked {said[Interface.AskedSmall] is Value.Int { N: 1 }} {said[Interface.AskedLarge] is Value.Int { N: 1 }}";
        }
        if (kind == Interface.Key)
        {
            return said[Interface.FrameFrom] == null && said[Interface.FrameSize] is Value.Int { N: 1 or 2 } k ? $"key {k.N}" : null;
        }
        if (kind != Interface.Audio || said[Interface.FrameData] is not Value.Bytes audio || audio.B.Length < 4)
        {
            return null;
        }
        var from = said[Interface.FrameFrom] is Value.Bytes whose ? Convert.ToHexStringLower(whose.B) : "";
        return $"sound {from} {Convert.ToHexStringLower(audio.B)}";
    }
}
