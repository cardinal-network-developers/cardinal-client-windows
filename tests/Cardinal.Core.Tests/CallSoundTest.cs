using Cardinal.Core;
using Concentus;
using Concentus.Enums;
using Xunit;

namespace Cardinal.Core.Tests;

/// <summary>A media connection in memory: what the service would say, and what was sent to it.</summary>
internal sealed class Wire(IEnumerable<Value.Record> heard) : Connection
{
    private readonly Queue<byte[]> incoming = new(heard.Select(f => f.Encode()));
    private readonly List<byte[]> sent = [];
    private bool answered;

    public Wire() : this([])
    {
    }

    public ServiceLink Link => new(_ => Task.FromResult<Connection>(this));

    /// <summary>The frames sent, each as its sequence number.</summary>
    public List<uint> Sent()
    {
        lock (sent)
        {
            return sent.Select(m => Value.Decode(m) as Value.Record)
                .Where(r => r?.Uint(0) == Interface.Audio)
                .Select(r => ((Value.Bytes)r![Interface.FrameData]!).B)
                .Select(f => ((uint)f[0] << 24) | ((uint)f[1] << 16) | ((uint)f[2] << 8) | f[3])
                .ToList();
        }
    }

    public override Task SendAsync(byte[] message, CancellationToken ct = default)
    {
        lock (sent)
        {
            sent.Add(message);
        }
        return Task.CompletedTask;
    }

    /// <summary>First the reply to `call-media`, then each frame, then the call is over.</summary>
    public override Task<byte[]?> ReceiveAsync(CancellationToken ct = default)
    {
        if (!answered)
        {
            answered = true;
            return Task.FromResult<byte[]?>(new Value.Record().With(0, Interface.Ok).Encode());
        }
        return Task.FromResult(incoming.TryDequeue(out var m) ? m : null);
    }

    public override ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

/// <summary>A group call's sound: voices apart, mixed, and nothing sent in silence.</summary>
public class CallSoundTest
{
    private static short[] Tone(double hz, int frame, int loudness = 9000)
    {
        var pcm = new short[CallLine.FrameSamples];
        for (var i = 0; i < pcm.Length; i++)
        {
            var t = (frame * pcm.Length + i) / (double)CallLine.Rate;
            pcm[i] = (short)(loudness * Math.Sin(2 * Math.PI * hz * t));
        }
        return pcm;
    }

    /// <summary>A frame as a window sends it: its number, then the Opus packet.</summary>
    private static byte[] Frame(Concentus.IOpusEncoder encoder, uint seq, short[] pcm)
    {
        var packet = new byte[400];
        var n = encoder.Encode(pcm, CallLine.FrameSamples, packet, packet.Length);
        var frame = new byte[n + 4];
        frame[0] = (byte)(seq >> 24);
        frame[1] = (byte)(seq >> 16);
        frame[2] = (byte)(seq >> 8);
        frame[3] = (byte)seq;
        Array.Copy(packet, 0, frame, 4, n);
        return frame;
    }

    [Fact]
    public async Task EachVoiceIsDecodedApartAndThenMixed()
    {
        var (ana, ben) = ("aaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbb");
        var toAna = OpusCodecFactory.CreateEncoder(CallLine.Rate, 1, OpusApplication.OPUS_APPLICATION_VOIP);
        var toBen = OpusCodecFactory.CreateEncoder(CallLine.Rate, 1, OpusApplication.OPUS_APPLICATION_VOIP);
        var said = new List<Value.Record>();
        for (var f = 0; f < 60; f++)
        {
            // Their frames come interleaved, as a group call's do.
            said.Add(new Value.Record().With(0, Interface.Audio).With(Interface.FrameData, Frame(toAna, (uint)f, Tone(440, f)))
                .With(Interface.FrameFrom, Convert.FromHexString(ana)));
            said.Add(new Value.Record().With(0, Interface.Audio).With(Interface.FrameData, Frame(toBen, (uint)f + 1000, Tone(660, f)))
                .With(Interface.FrameFrom, Convert.FromHexString(ben)));
        }
        var wire = new Wire(said);
        await using var line = await CallLine.OpenAsync(wire.Link, group: true);
        var heard = new Dictionary<string, List<short[]>>();
        await line.ListenAsync((voice, pcm) =>
        {
            if (!heard.TryGetValue(voice, out var frames))
            {
                heard[voice] = frames = [];
            }
            frames.Add(pcm);
        });
        Assert.Equal(2, line.Voices);
        Assert.Equal(0, line.Lost);
        var anas = heard[ana].SelectMany(p => p).ToList();
        var bens = heard[ben].SelectMany(p => p).ToList();
        Assert.True(Strength(anas, 440) > 10 * Strength(anas, 660), "Ana's voice is hers alone");
        Assert.True(Strength(bens, 660) > 10 * Strength(bens, 440), "Ben's voice is his alone");

        // Mixed, both are heard at once, as the speakers take sound.
        var mixer = new Mixer();
        var mixed = new List<short>();
        var buffer = new short[CallLine.FrameSamples];
        for (var f = 0; f < heard[ana].Count; f++)
        {
            mixer.Add(ana, heard[ana][f]);
            mixer.Add(ben, heard[ben][f]);
            mixer.Read(buffer);
            mixed.AddRange(buffer);
        }
        for (var i = 0; i < 10; i++)
        {
            mixer.Read(buffer);
            mixed.AddRange(buffer);
        }
        Assert.Equal(2, mixer.Voices);
        Assert.True(Strength(mixed, 440) > 10 * Strength(mixed, 880));
        Assert.True(Strength(mixed, 660) > 10 * Strength(mixed, 880));
        // All of each was played, after the little held at the start.
        Assert.True(Strength(mixed, 440) > 0.8 * Strength(anas, 440) * anas.Count / mixed.Count);
    }

    /// <summary>
    /// Plays five seconds, the speakers taking 50 ms at a time, with
    /// <paramref name="came"/> giving how many frames arrive before each take.
    /// Gives what the voice holds at the end, and what it would hold had none gone.
    /// </summary>
    private static (int Held, int Untrimmed) Play(int first, Func<int, int> came)
    {
        var mixer = new Mixer();
        var frame = new short[CallLine.FrameSamples];
        var into = new short[CallLine.FrameSamples * 5 / 2];
        var untrimmed = 0;
        var playing = false;
        void Add(int frames)
        {
            for (var f = 0; f < frames; f++)
            {
                mixer.Add("", frame);
            }
            untrimmed += frames * frame.Length;
        }
        Add(first);
        for (var n = 0; n < 100; n++)
        {
            Add(came(n));
            playing |= untrimmed >= Mixer.Ready;
            mixer.Read(into);
            if (playing)
            {
                untrimmed = Math.Max(0, untrimmed - into.Length);
            }
        }
        return (mixer.Waiting(""), untrimmed);
    }

    [Fact]
    public void AStandingDelayGoesWithinASecond()
    {
        // A stall left a second waiting, and it stays: all but the cushion goes.
        var (held, _) = Play(50, n => n % 2 == 0 ? 3 : 2);
        Assert.InRange(held, Mixer.Ready, Mixer.Ready + 3 * CallLine.FrameSamples);
    }

    [Fact]
    public void UnevenArrivalKeepsItsCushion()
    {
        // Nothing for a while, down to a frame, then a burst catches up: none goes.
        var (held, untrimmed) = Play(6, n => (n % 4) switch { 2 => 7, 3 => 3, _ => 0 });
        Assert.True(held > 0);
        Assert.Equal(untrimmed, held);
    }

    [Fact]
    public void MixedVoicesStayWithinWhatASampleHolds()
    {
        var mixer = new Mixer();
        var loud = Enumerable.Repeat((short)30000, CallLine.FrameSamples).ToArray();
        for (var f = 0; f < 4; f++)
        {
            mixer.Add("a", loud);
            mixer.Add("b", loud);
        }
        var into = new short[CallLine.FrameSamples];
        mixer.Read(into);
        Assert.All(into, s => Assert.Equal(short.MaxValue, s));
    }

    [Fact]
    public void AVoiceWaitsALittleBeforeItPlays()
    {
        var mixer = new Mixer();
        var into = new short[CallLine.FrameSamples];
        mixer.Add("a", Tone(440, 0));
        mixer.Read(into);
        Assert.All(into, s => Assert.Equal(0, s));
        // Nothing more came: that was all it said, and it plays.
        mixer.Read(into);
        Assert.Contains(into, s => s != 0);
    }

    [Fact]
    public void AVoiceBackFromSilenceGoesOnWithNothingLost()
    {
        var j = new Jitter(spurts: true);
        Assert.Equal(3, j.Push(0, [0]).Count + j.Push(1, [1]).Count + j.Push(2, [2]).Count);
        // Their window sent nothing for a while, counting on: a silence, not a loss.
        Assert.Empty(j.Push(40, [40]));
        Assert.Empty(j.Push(41, [41]));
        Assert.Empty(j.Push(42, [42]));
        var back = j.Push(43, [43]);
        Assert.Equal([40, 41, 42, 43], back.Select(f => (int)f![0]));
        // Far ahead, and then far behind, as when their window started its sound again.
        Assert.Single(j.Push(5000, [50]));
        Assert.Equal([3], j.Push(3, [3]).Select(f => (int)f![0]));
        Assert.Equal([4], j.Push(4, [4]).Select(f => (int)f![0]));
        // Between two people a frame from long ago is only late.
        var two = new Jitter();
        Assert.Single(two.Push(5000, [50]));
        Assert.Empty(two.Push(3, [3]));
    }

    [Fact]
    public async Task NothingIsSentInAGroupCallWhileThePersonIsSilent()
    {
        var wire = new Wire();
        await using var line = await CallLine.OpenAsync(wire.Link, group: true);
        var hush = new Random(1);
        for (var f = 0; f < 20; f++)
        {
            // A quiet room.
            await line.SendAsync(Enumerable.Range(0, CallLine.FrameSamples).Select(_ => (short)hush.Next(-40, 40)).ToArray());
        }
        Assert.Empty(wire.Sent());
        for (var f = 0; f < 10; f++)
        {
            await line.SendAsync(Tone(440, f));
        }
        // The start of a word is soft: the frames just before it go too.
        Assert.Equal(Speaking.Before + 10, wire.Sent().Count);
        for (var f = 0; f < 40; f++)
        {
            await line.SendAsync(new short[CallLine.FrameSamples]);
        }
        // And so is its end.
        var sent = wire.Sent();
        Assert.Equal(Speaking.Before + 10 + Speaking.Hangover, sent.Count);
        // Numbered as they went, so that nothing seems lost.
        Assert.Equal(Enumerable.Range(0, sent.Count).Select(n => (uint)n), sent);
    }

    [Fact]
    public async Task ACallBetweenTwoSendsEverything()
    {
        var wire = new Wire();
        await using var line = await CallLine.OpenAsync(wire.Link);
        for (var f = 0; f < 20; f++)
        {
            await line.SendAsync(new short[CallLine.FrameSamples]);
        }
        Assert.Equal(20, wire.Sent().Count);
    }

    internal static double Strength(IReadOnlyList<short> pcm, double hz)
    {
        var w = 2 * Math.PI * hz / CallLine.Rate;
        var (re, im) = (0.0, 0.0);
        for (var n = 0; n < pcm.Count; n++)
        {
            re += pcm[n] * Math.Cos(w * n);
            im += pcm[n] * Math.Sin(w * n);
        }
        return Math.Sqrt(re * re + im * im) / Math.Max(1, pcm.Count);
    }
}
