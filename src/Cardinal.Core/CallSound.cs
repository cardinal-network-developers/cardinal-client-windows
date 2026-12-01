using Concentus;
using Concentus.Enums;
using Concentus.Structs;
using Cardinal.Core.Typed;

namespace Cardinal.Core;

/// <summary>Puts frames back in order, and says which are lost.</summary>
/// <param name="spurts">
/// A voice in a group call sends nothing while its person is silent: a gap
/// longer than a loss is a silence, and it goes on from the frame after it
/// rather than playing what it skipped as lost.
/// </param>
/// <remarks>
/// Any voice may come numbered from anywhere, if their window started its
/// sound again: a frame far ahead of the one awaited begins afresh there,
/// and in a group one far behind. Between two people one far behind is
/// late, unless more follow it one after another. So what one frame says
/// its number is costs no more than <see cref="Far"/> frames of loss.
/// </remarks>
public sealed class Jitter(bool spurts = false)
{
    private const int WaitForLost = 3;
    /// <summary>A second of frames: further than any reordering goes.</summary>
    private const uint Far = 50;
    private readonly SortedDictionary<uint, byte[]> held = new();
    private uint? next;
    /// <summary>The last frame from long ago, and how many came one after another up to it.</summary>
    private (uint Last, int Run) behind;

    /// <summary>Takes a frame, and gives what can now be played: null for a lost one.</summary>
    public List<byte[]?> Push(uint seq, byte[] frame)
    {
        var play = new List<byte[]?>();
        if (next is { } awaited && Math.Max(seq, awaited) - Math.Min(seq, awaited) > Far)
        {
            // Between two people one frame from long ago is only late; a run
            // of them, one after another, is their sound started again.
            if (!spurts && seq < awaited)
            {
                behind = behind.Run > 0 && seq == behind.Last + 1 ? (seq, behind.Run + 1) : (seq, 1);
                if (behind.Run <= WaitForLost)
                {
                    return play;
                }
            }
            held.Clear();
            next = null;
        }
        behind = default;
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
                var first = held.Keys.First();
                if (spurts && first - at > WaitForLost)
                {
                    at = first;
                    continue;
                }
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

/// <summary>One voice of a call: its own decoder, and its own order.</summary>
public sealed class Voice(bool spurts)
{
    private readonly IOpusDecoder decoder = OpusCodecFactory.CreateDecoder(CallLine.Rate, 1);
    private readonly Jitter jitter = new(spurts);

    public int Frames { get; private set; }
    public int Lost { get; private set; }

    /// <summary>
    /// Takes a frame as it came, and gives the sound now due, 20 ms at a time.
    /// What another device sends as sound may be none: a packet that cannot
    /// be decoded is let go, and the call goes on.
    /// </summary>
    public List<short[]> Take(uint seq, byte[] packet)
    {
        var due = new List<short[]>();
        foreach (var f in jitter.Push(seq, packet))
        {
            var pcm = new short[CallLine.FrameSamples];
            int got;
            try
            {
                got = decoder.Decode(f ?? ReadOnlySpan<byte>.Empty, pcm, CallLine.FrameSamples);
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                continue;
            }
            if (got <= 0)
            {
                continue;
            }
            if (f == null)
            {
                Lost += 1;
            }
            Frames += 1;
            due.Add(pcm[..got]);
        }
        return due;
    }
}

/// <summary>
/// Whether the person is speaking. A group call sends nothing while they are
/// silent, so that a large group stays light (clients.md). The ends of words
/// are soft, so frames go on for a while after the last loud one; and so are
/// their starts, so the few frames before it go too.
/// </summary>
public sealed class Speaking
{
    /// <summary>
    /// The loudness of a frame, as the root of its mean square, past which it
    /// is speech: well above a quiet room, well below a voice.
    /// </summary>
    public const double Threshold = 200;
    /// <summary>How many frames go on after the last loud one: 300 ms.</summary>
    public const int Hangover = 15;
    /// <summary>How many frames before the first loud one go with it: 40 ms.</summary>
    public const int Before = 2;
    private readonly Queue<short[]> held = new();
    private int left;

    /// <summary>The frames to send now, given the next 20 ms from the microphone.</summary>
    public List<short[]> Take(short[] frame)
    {
        if (Loud(frame))
        {
            left = Hangover;
            var go = held.ToList();
            held.Clear();
            go.Add(frame);
            return go;
        }
        if (left > 0)
        {
            left -= 1;
            return [frame];
        }
        held.Enqueue(frame);
        if (held.Count > Before)
        {
            held.Dequeue();
        }
        return [];
    }

    public static bool Loud(short[] frame)
    {
        if (frame.Length == 0)
        {
            return false;
        }
        var sum = 0.0;
        foreach (var s in frame)
        {
            sum += (double)s * s;
        }
        return Math.Sqrt(sum / frame.Length) > Threshold;
    }
}

/// <summary>
/// The voices of a call made one sound for the speakers: one voice in a call
/// between two people. Each voice is held apart until it is played, and what
/// is due of each is added together, kept within what a sample holds.
///
/// It keeps the delay short. After a stall the frames held up come all at
/// once, and without this they would be played that late for the rest of the
/// call. Over each second of playing, the least a voice held is cushion that
/// was never needed: past <see cref="Ready"/> and a frame more, it goes.
/// </summary>
public sealed class Mixer
{
    /// <summary>
    /// How much of a voice is held before it plays, when it starts or comes
    /// back: frames come unevenly, and the speakers take more than one at a time.
    /// </summary>
    public const int Ready = 4 * CallLine.FrameSamples;
    /// <summary>The most of a voice held: past this its oldest goes, so it is not heard ever later.</summary>
    public const int MostHeld = 15 * CallLine.FrameSamples;
    /// <summary>How much playing a delay is watched over before any of it goes.</summary>
    private const int Watch = CallLine.Rate;

    private sealed class Held
    {
        public readonly Queue<short[]> Frames = new();
        public int Offset;
        public int Count;
        public bool Playing;
        /// <summary>Something came since the speakers last took sound.</summary>
        public bool Added;
        /// <summary>The least held as the speakers took sound, since <see cref="Taken"/> began.</summary>
        public int Least = int.MaxValue;
        public int Taken;

        /// <summary>Lets the oldest <paramref name="n"/> samples go.</summary>
        public void Drop(int n)
        {
            while (n > 0 && Frames.TryPeek(out var head))
            {
                var m = Math.Min(head.Length - Offset, n);
                Offset += m;
                Count -= m;
                n -= m;
                if (Offset == head.Length)
                {
                    Frames.Dequeue();
                    Offset = 0;
                }
            }
        }
    }

    /// <summary>What one voice has waiting to be played.</summary>
    public int Waiting(Id voice)
    {
        lock (guard)
        {
            return voices.TryGetValue(voice, out var v) ? v.Count : 0;
        }
    }

    private readonly Dictionary<Id, Held> voices = [];
    private readonly object guard = new();

    /// <summary>The voices heard so far.</summary>
    public int Voices
    {
        get
        {
            lock (guard)
            {
                return voices.Count;
            }
        }
    }

    /// <summary>Takes sound heard from one voice.</summary>
    public void Add(Id voice, short[] pcm)
    {
        if (pcm.Length == 0)
        {
            return;
        }
        lock (guard)
        {
            if (!voices.TryGetValue(voice, out var v))
            {
                v = new Held();
                voices[voice] = v;
            }
            v.Frames.Enqueue(pcm);
            v.Count += pcm.Length;
            v.Added = true;
            while (v.Count > MostHeld)
            {
                var old = v.Frames.Dequeue();
                v.Count -= old.Length - v.Offset;
                v.Offset = 0;
            }
        }
    }

    /// <summary>Fills <paramref name="into"/> with what is due of every voice, and silence where none is.</summary>
    public void Read(Span<short> into)
    {
        var sum = new int[into.Length];
        lock (guard)
        {
            foreach (var v in voices.Values)
            {
                // A voice that ran dry waits until enough is here to play
                // evenly, or until nothing more comes: the end of what it said.
                if (!v.Playing && v.Count < Ready && (v.Count == 0 || v.Added))
                {
                    v.Added = false;
                    continue;
                }
                v.Playing = true;
                v.Added = false;
                var at = 0;
                while (at < sum.Length && v.Frames.TryPeek(out var head))
                {
                    var n = Math.Min(head.Length - v.Offset, sum.Length - at);
                    for (var i = 0; i < n; i++)
                    {
                        sum[at + i] += head[v.Offset + i];
                    }
                    at += n;
                    v.Offset += n;
                    v.Count -= n;
                    if (v.Offset == head.Length)
                    {
                        v.Frames.Dequeue();
                        v.Offset = 0;
                    }
                }
                v.Least = Math.Min(v.Least, v.Count);
                v.Taken += sum.Length;
                if (v.Taken >= Watch)
                {
                    if (v.Least > Ready + CallLine.FrameSamples)
                    {
                        v.Drop(v.Least - Ready);
                    }
                    v.Least = int.MaxValue;
                    v.Taken = 0;
                }
                if (v.Count == 0)
                {
                    v.Playing = false;
                    v.Least = int.MaxValue;
                    v.Taken = 0;
                }
            }
        }
        for (var i = 0; i < into.Length; i++)
        {
            into[i] = (short)Math.Clamp(sum[i], short.MinValue, short.MaxValue);
        }
    }
}

/// <summary>What a window is handed of a call's connection (<see cref="CallLine.ListenAsync(MediaHeard, CancellationToken)"/>).</summary>
public sealed class MediaHeard
{
    /// <summary>20 ms of sound, with whose voice it is: none between two people.</summary>
    public Action<Id, short[]>? Sound { get; init; }
    /// <summary>An RTP packet of the video format, with whose and its size: 0 between two people, else 1 small or 2 large.</summary>
    public Action<Id, int, byte[]>? Video { get; init; }
    /// <summary>A receiver's viewport, with whose it is.</summary>
    public Action<Id, long, long>? Viewport { get; init; }
    /// <summary>In a group, whether small and large of this window's pictures are asked for.</summary>
    public Action<bool, bool>? Asked { get; init; }
    /// <summary>In a group, a key picture of that size is wanted of this window's pictures.</summary>
    public Action<int>? Key { get; init; }
}

/// <summary>
/// A call's sound on the wire, the same as every client: a four-byte sequence
/// number and an Opus packet of 20 ms at 48 kHz, mono. Sound devices are left
/// to the platform, which hands in and takes out samples.
///
/// In a group call each frame heard says whose voice it is, and each voice is
/// decoded apart; and nothing is sent while the person is silent.
/// </summary>
public sealed class CallLine : IAsyncDisposable
{
    public const int Rate = 48000;
    public const int FrameSamples = 960;

    private readonly Connection stream;
    private readonly bool group;
    private readonly IOpusEncoder encoder;
    private readonly Dictionary<Id, Voice> voices = [];
    private readonly Speaking speaking = new();
    /// <summary>Sound and video write on one connection, a whole frame at a time.</summary>
    private readonly SemaphoreSlim writing = new(1, 1);
    private uint seq;

    private CallLine(Connection stream, bool group)
    {
        this.stream = stream;
        this.group = group;
        encoder = OpusCodecFactory.CreateEncoder(Rate, 1, OpusApplication.OPUS_APPLICATION_VOIP);
        encoder.Bitrate = 32000;
    }

    public int Frames => voices.Values.Sum(v => v.Frames);
    public int Lost => voices.Values.Sum(v => v.Lost);

    /// <summary>The voices heard so far: one in a call between two people.</summary>
    public int Voices => voices.Count;

    /// <summary>The call's media, once the service says a call is under way; throws <see cref="ServiceError"/> if none is.</summary>
    public static async Task<CallLine> OpenAsync(ServiceLink service, bool group = false, CancellationToken ct = default) =>
        new(await service.StreamAsync(new Asks.CallMedia(), ct), group);

    /// <summary>Sends 20 ms of sound; in a group call, only while the person is speaking.</summary>
    public async Task SendAsync(short[] samples, CancellationToken ct = default)
    {
        if (!group)
        {
            await SendFrameAsync(samples, ct);
            return;
        }
        foreach (var frame in speaking.Take(samples))
        {
            await SendFrameAsync(frame, ct);
        }
    }

    /// <summary>
    /// Numbered only as frames go, so that a voice back from silence follows
    /// on from where it stopped, and nothing seems lost.
    /// </summary>
    private async Task SendFrameAsync(short[] samples, CancellationToken ct)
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
        await WriteAsync(new Records.CallMedia.Audio(audio: frame, from: null), ct);
    }

    /// <summary>Sends one RTP packet of video, as a frame of the video format.</summary>
    public Task SendVideoAsync(byte[] packet, CancellationToken ct = default) =>
        WriteAsync(new Records.CallMedia.Frame(frame: packet, format: Formats.VideoName, from: null, size: null), ct);

    /// <summary>In a group, one RTP packet of a picture of this <paramref name="size"/> (1 small, 2 large).</summary>
    public Task SendPictureAsync(byte[] packet, int size, CancellationToken ct = default) =>
        WriteAsync(new Records.CallMedia.Frame(frame: packet, format: Formats.VideoName, from: null, size: size), ct);

    /// <summary>In a group, the level asked of a sender, by its voice: 0 none, 1 small, 2 large.</summary>
    public Task SendLevelAsync(Id voice, int level, CancellationToken ct = default) =>
        WriteAsync(new Records.CallMedia.Level(level: level, from: voice.Bytes), ct);

    /// <summary>In a group, a key picture of that size asked of a sender.</summary>
    public Task SendKeyAsync(Id voice, int size, CancellationToken ct = default) =>
        WriteAsync(new Records.CallMedia.Key(from: voice.Bytes, size: size), ct);

    /// <summary>The same, typed: what is sent.</summary>
    public static Records.CallMedia.Camera Camera(bool on) => new(on);

    /// <summary>Says whether this person's camera is on, as the call's connection opens and as it changes.</summary>
    public Task SendCameraAsync(bool on, CancellationToken ct = default) => WriteAsync(Camera(on), ct);

    /// <summary>Says the shape of the area the window shows their video in, as width and height.</summary>
    public Task SendViewportAsync(int width, int height, CancellationToken ct = default) =>
        WriteAsync(new Records.CallMedia.Viewport(width: width, height: height, from: null), ct);

    private async Task WriteAsync(WireRecord frame, CancellationToken ct)
    {
        var message = Wire.EncodeMessage(frame);
        await writing.WaitAsync(ct);
        try
        {
            await stream.SendAsync(message, ct);
        }
        finally
        {
            writing.Release();
        }
    }

    /// <summary>Hands each 20 ms of sound heard to <paramref name="play"/>, until the call goes.</summary>
    public Task ListenAsync(Action<short[]> play, CancellationToken ct = default) =>
        ListenAsync((_, pcm) => play(pcm), ct);

    /// <summary>
    /// Hands each 20 ms of sound heard to <paramref name="heard"/>, and each
    /// packet of video (the video format's, and no other) to <paramref name="video"/>,
    /// and each receiver's viewport, with whose it is, to <paramref name="viewport"/>.
    /// </summary>
    public Task ListenAsync(Action<short[]> play, Action<byte[]>? video, CancellationToken ct = default,
        Action<Id, long, long>? viewport = null) =>
        ListenAsync((_, pcm) => play(pcm), ct, video, viewport);

    /// <summary>
    /// Hands each 20 ms of sound heard to <paramref name="heard"/> with whose
    /// voice it is, until the call goes: in a call between two people there is
    /// one voice, and it is none.
    /// </summary>
    public Task ListenAsync(Action<Id, short[]> heard, CancellationToken ct = default, Action<byte[]>? video = null,
        Action<Id, long, long>? viewport = null) =>
        ListenAsync(new MediaHeard
        {
            Sound = heard,
            Video = video == null ? null : (_, _, packet) => video(packet),
            Viewport = viewport,
        }, ct);

    /// <summary>
    /// Hands what comes on the call's connection to <paramref name="to"/>, until
    /// the call goes: sound with whose voice it is, pictures with whose and their
    /// size (0 between two people), viewports, and in a group the sizes asked of
    /// this window and key pictures asked of it.
    /// </summary>
    public async Task ListenAsync(MediaHeard to, CancellationToken ct = default)
    {
        var heard = to.Sound ?? ((_, _) => { });
        var video = to.Video;
        var viewport = to.Viewport;
        while (await stream.ReceiveAsync(ct) is { } message)
        {
            WireRecord? said;
            try
            {
                said = Wire.Read(message, Records.CallMedia.Kinds);
            }
            catch (Exception e) when (e is Malformed or NotAsDeclared)
            {
                // Broken, or not as the interface declares it: let go, as a broken one always was.
                continue;
            }
            switch (said)
            {
                case Records.CallMedia.Viewport v:
                    // A receiver's viewport: in a group, whose.
                    viewport?.Invoke(VoiceOf(v.From), v.Width, v.Height);
                    continue;
                case Records.CallMedia.Frame f:
                    if (video != null && f.Format.AsSpan().SequenceEqual(Formats.VideoName))
                    {
                        video(VoiceOf(f.From), f.Size is >= 0 and <= 2 ? (int)f.Size : 0, f.Frame_);
                    }
                    continue;
                case Records.CallMedia.Asked a:
                    to.Asked?.Invoke(a.Small, a.Large);
                    continue;
                case Records.CallMedia.Key k:
                    // Without `from`, a key picture asked of this window's own.
                    if (k.From == null && k.Size is 1 or 2)
                    {
                        to.Key?.Invoke((int)k.Size);
                    }
                    continue;
                case Records.CallMedia.Audio:
                    break;
                default:
                    // A frame of a kind a later service sends is not sound.
                    continue;
            }
            var audio = (Records.CallMedia.Audio)said;
            var frame = audio.Audio_;
            if (frame.Length < 4)
            {
                continue;
            }
            var from = VoiceOf(audio.From);
            if (!voices.TryGetValue(from, out var voice))
            {
                // Only a voice in a group comes and goes; one alone is as it always was.
                voice = new Voice(spurts: from.Length > 0);
                voices[from] = voice;
            }
            var at = ((uint)frame[0] << 24) | ((uint)frame[1] << 16) | ((uint)frame[2] << 8) | frame[3];
            foreach (var pcm in voice.Take(at, frame[4..]))
            {
                heard(from, pcm);
            }
        }
    }

    /// <summary>A frame's `from` as the window names the voice, its bytes: none between two people.</summary>
    private static Id VoiceOf(byte[]? from) => from == null ? Id.None : new Id(from);

    public ValueTask DisposeAsync() => stream.DisposeAsync();
}
