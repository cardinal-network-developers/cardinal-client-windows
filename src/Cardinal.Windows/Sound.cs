using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Channels;
using Cardinal.Core;
using NAudio;
using NAudio.Wave;

namespace Cardinal.Windows;

/// <summary>
/// A call's microphone and speakers. The speakers play the voices mixed: one
/// in a call between two people. A call with video has its camera and their
/// pictures here too, on the same connection.
/// </summary>
public sealed class Sound : IAsyncDisposable
{
    private static readonly WaveFormat Format = new(CallLine.Rate, 16, 1);
    /// <summary>How often the microphone is checked for sound.</summary>
    private static readonly TimeSpan ListenEvery = TimeSpan.FromSeconds(2);
    /// <summary>Quieter than any real room: a microphone this quiet is off or muted.</summary>
    private const int Silent = 4;
    private readonly CancellationTokenSource stop = new();
    private readonly CallLine line;
    private readonly WaveInEvent? microphone;
    private readonly WaveOutEvent? speakers;
    private readonly Stopwatch listened = Stopwatch.StartNew();
    private int loudest;
    private bool quiet;
    private readonly Mixer mixer = new();
    private readonly Channel<short[]> frames = Channel.CreateBounded<short[]>(
        new BoundedChannelOptions(8) { FullMode = BoundedChannelFullMode.DropOldest });
    private readonly List<short> gathered = [];
    private readonly Task sending;
    private readonly Task listening;

    public bool Muted { get; set; }

    /// <summary>The call's video, where it has some.</summary>
    public CallVideo? Video { get; }

    private Sound(CallLine line, bool group, bool video)
    {
        this.line = line;
        if (video)
        {
            Video = new CallVideo(line.SendVideoAsync, Camera.Open, line.SendViewportAsync);
        }
        // Either can fail without the other: a call with no speakers can
        // still be heard.
        try
        {
            speakers = new WaveOutEvent { DesiredLatency = 100 };
            speakers.Init(new Mixed(mixer));
            speakers.Play();
        }
        catch (Exception e) when (e is MmException or InvalidOperationException)
        {
            speakers?.Dispose();
            speakers = null;
        }
        try
        {
            microphone = new WaveInEvent { WaveFormat = Format, BufferMilliseconds = 20 };
            microphone.DataAvailable += OnMicrophone;
            microphone.StartRecording();
        }
        catch (Exception e) when (e is MmException or InvalidOperationException)
        {
            microphone?.Dispose();
            microphone = null;
        }
        sending = Task.Run(SendAsync);
        listening = Task.Run(ListenAsync);
    }

    public static async Task<Sound> StartAsync(ServiceLink service, bool group, bool video = false)
    {
        return new Sound(await CallLine.OpenAsync(service, group), group, video);
    }

    /// <summary>What the person should know about this computer's sound, if anything.</summary>
    public string? Trouble
    {
        get
        {
            if (microphone == null)
            {
                return Words.NoMicrophone;
            }
            if (speakers == null)
            {
                return Words.NoSpeakers;
            }
            if (listened.Elapsed >= ListenEvery)
            {
                listened.Restart();
                quiet = Interlocked.Exchange(ref loudest, 0) < Silent;
            }
            return quiet ? Words.QuietMicrophone : null;
        }
    }

    private void OnMicrophone(object? sender, WaveInEventArgs e)
    {
        var peak = 0;
        for (var i = 0; i + 1 < e.BytesRecorded; i += 2)
        {
            var sample = BitConverter.ToInt16(e.Buffer, i);
            peak = Math.Max(peak, Math.Abs((int)sample));
            gathered.Add(Muted ? (short)0 : sample);
            if (gathered.Count == CallLine.FrameSamples)
            {
                frames.Writer.TryWrite(gathered.ToArray());
                gathered.Clear();
            }
        }
        if (peak > Volatile.Read(ref loudest))
        {
            Interlocked.Exchange(ref loudest, peak);
        }
    }

    private async Task SendAsync()
    {
        try
        {
            await foreach (var frame in frames.Reader.ReadAllAsync(stop.Token))
            {
                await line.SendAsync(frame, stop.Token);
            }
        }
        catch (Exception e) when (e is OperationCanceledException or IOException)
        {
        }
    }

    private async Task ListenAsync()
    {
        try
        {
            await line.ListenAsync(mixer.Add, stop.Token, Video == null ? null : Video.Heard,
                Video == null ? null : Video.HeardViewport);
        }
        catch (Exception e) when (e is OperationCanceledException or IOException)
        {
        }
    }

    public async ValueTask DisposeAsync()
    {
        await stop.CancelAsync();
        microphone?.StopRecording();
        microphone?.Dispose();
        speakers?.Stop();
        speakers?.Dispose();
        if (Video != null)
        {
            await Video.DisposeAsync();
        }
        await Task.WhenAll(sending, listening);
        await line.DisposeAsync();
    }
}

/// <summary>The mixed voices of a group call, as the speakers take sound.</summary>
internal sealed class Mixed(Mixer mixer) : IWaveProvider
{
    public WaveFormat WaveFormat { get; } = new(CallLine.Rate, 16, 1);

    public int Read(byte[] buffer, int offset, int count)
    {
        var whole = count & ~1;
        mixer.Read(MemoryMarshal.Cast<byte, short>(buffer.AsSpan(offset, whole)));
        return whole;
    }
}
