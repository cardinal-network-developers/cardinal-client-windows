using System.Text;
using System.Text.Json.Nodes;
using Concentus;
using Concentus.Enums;
using Concentus.Structs;

namespace Cardinal.Core;

/// <summary>Puts frames back in order, and says which are lost.</summary>
public sealed class Jitter
{
    private const int WaitForLost = 3;
    private readonly SortedDictionary<uint, byte[]> held = new();
    private uint? next;

    /// <summary>Takes a frame, and gives what can now be played: null for a lost one.</summary>
    public List<byte[]?> Push(uint seq, byte[] frame)
    {
        var play = new List<byte[]?>();
        var at = next ?? seq;
        if (seq < at)
        {
            return play;
        }
        held[seq] = frame;
        while (true)
        {
            if (held.Remove(at, out var f))
            {
                play.Add(f);
                at += 1;
            }
            else if (held.Count > WaitForLost)
            {
                play.Add(null);
                at += 1;
            }
            else
            {
                break;
            }
        }
        next = at;
        return play;
    }
}

/// <summary>
/// A call's sound on the wire, the same as every client: a four-byte sequence
/// number and an Opus packet of 20 ms at 48 kHz, mono. Sound devices are left
/// to the platform, which hands in and takes out samples.
/// </summary>
public sealed class CallLine : IAsyncDisposable
{
    public const int Rate = 48000;
    public const int FrameSamples = 960;

    private readonly Stream stream;
    private readonly IOpusEncoder encoder;
    private readonly IOpusDecoder decoder;
    private readonly Jitter jitter = new();
    private uint seq;

    private CallLine(Stream stream)
    {
        this.stream = stream;
        encoder = OpusCodecFactory.CreateEncoder(Rate, 1, OpusApplication.OPUS_APPLICATION_VOIP);
        encoder.Bitrate = 32000;
        decoder = OpusCodecFactory.CreateDecoder(Rate, 1);
    }

    public int Frames { get; private set; }
    public int Lost { get; private set; }

    public static async Task<CallLine> OpenAsync(ServiceLink service, CancellationToken ct = default)
    {
        var stream = await service.OpenRawAsync(ct);
        await ServiceLink.WriteLineAsync(stream, "{\"cmd\":\"call-media\"}", ct);
        return new CallLine(stream);
    }

    /// <summary>Sends 20 ms of sound.</summary>
    public async Task SendAsync(short[] samples, CancellationToken ct = default)
    {
        var packet = new byte[400];
        var n = encoder.Encode(samples, FrameSamples, packet, packet.Length);
        var frame = new byte[n + 4];
        frame[0] = (byte)(seq >> 24);
        frame[1] = (byte)(seq >> 16);
        frame[2] = (byte)(seq >> 8);
        frame[3] = (byte)seq;
        Array.Copy(packet, 0, frame, 4, n);
        seq += 1;
        var line = new JsonObject { ["audio"] = Convert.ToHexStringLower(frame) };
        await ServiceLink.WriteLineAsync(stream, line.ToJsonString(), ct);
    }

    /// <summary>Hands each 20 ms of sound heard to <paramref name="play"/>, until the call goes.</summary>
    public async Task ListenAsync(Action<short[]> play, CancellationToken ct = default)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
        while (await reader.ReadLineAsync(ct) is { } line)
        {
            var hex = JsonNode.Parse(line)?["audio"]?.GetValue<string>();
            if (hex == null)
            {
                continue;
            }
            var frame = Convert.FromHexString(hex);
            if (frame.Length < 4)
            {
                continue;
            }
            var at = ((uint)frame[0] << 24) | ((uint)frame[1] << 16) | ((uint)frame[2] << 8) | frame[3];
            foreach (var f in jitter.Push(at, frame[4..]))
            {
                var pcm = new short[FrameSamples];
                var got = decoder.Decode(f ?? ReadOnlySpan<byte>.Empty, pcm, FrameSamples);
                if (f == null)
                {
                    Lost += 1;
                }
                Frames += 1;
                play(pcm[..got]);
            }
        }
    }

    public ValueTask DisposeAsync() => stream.DisposeAsync();
}
