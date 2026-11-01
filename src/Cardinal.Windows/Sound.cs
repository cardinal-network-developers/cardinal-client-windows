using System.IO;
using System.Threading.Channels;
using Cardinal.Core;
using NAudio.Wave;

namespace Cardinal.Windows;

/// <summary>A call's microphone and speakers.</summary>
public sealed class Sound : IAsyncDisposable
{
    private static readonly WaveFormat Format = new(CallLine.Rate, 16, 1);
    private readonly CancellationTokenSource stop = new();
    private readonly CallLine line;
    private readonly WaveInEvent microphone;
    private readonly WaveOutEvent speakers;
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
        speakers = new WaveOutEvent { DesiredLatency = 100 };
        speakers.Init(heard);
        speakers.Play();
        microphone = new WaveInEvent { WaveFormat = Format, BufferMilliseconds = 20 };
        microphone.DataAvailable += OnMicrophone;
        microphone.StartRecording();
        sending = Task.Run(SendAsync);
        listening = Task.Run(ListenAsync);
    }

    public static async Task<Sound> StartAsync(ServiceLink service)
    {
        return new Sound(await CallLine.OpenAsync(service));
    }

    private void OnMicrophone(object? sender, WaveInEventArgs e)
    {
        for (var i = 0; i + 1 < e.BytesRecorded; i += 2)
        {
            gathered.Add(Muted ? (short)0 : BitConverter.ToInt16(e.Buffer, i));
            if (gathered.Count == CallLine.FrameSamples)
            {
                frames.Writer.TryWrite(gathered.ToArray());
                gathered.Clear();
            }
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
        microphone.StopRecording();
        microphone.Dispose();
        speakers.Stop();
        speakers.Dispose();
        await Task.WhenAll(sending, listening);
        await line.DisposeAsync();
    }
}
