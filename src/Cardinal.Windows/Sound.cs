using System.Diagnostics;
using System.IO;
using System.Threading.Channels;
using Cardinal.Core;
using NAudio;
using NAudio.Wave;

namespace Cardinal.Windows;

/// <summary>A call's microphone and speakers.</summary>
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
    private readonly BufferedWaveProvider heard;
    private readonly Channel<short[]> frames = Channel.CreateBounded<short[]>(
        new BoundedChannelOptions(8) { FullMode = BoundedChannelFullMode.DropOldest });
    private readonly List<short> gathered = [];
    private readonly Task sending;
    private readonly Task listening;

    public bool Muted { get; set; }

    private Sound(CallLine line)
    {
        this.line = line;
        heard = new BufferedWaveProvider(Format)
        {
            BufferDuration = TimeSpan.FromSeconds(1),
            DiscardOnBufferOverflow = true,
        };
        // Either can fail without the other: a call with no speakers can
        // still be heard.
        try
        {
            speakers = new WaveOutEvent { DesiredLatency = 100 };
            speakers.Init(heard);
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

    public static async Task<Sound> StartAsync(ServiceLink service)
    {
        return new Sound(await CallLine.OpenAsync(service));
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
            await line.ListenAsync(
                pcm =>
                {
                    var bytes = new byte[pcm.Length * 2];
                    Buffer.BlockCopy(pcm, 0, bytes, 0, bytes.Length);
                    heard.AddSamples(bytes, 0, bytes.Length);
                },
                stop.Token);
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
        await Task.WhenAll(sending, listening);
        await line.DisposeAsync();
    }
}
