using System.Diagnostics;
using Cardinal.Core;
using Xunit;

namespace Cardinal.Core.Tests;

public class Blake3Test
{
    [Theory]
    // BLAKE3's own test vectors (input: bytes counting 0..250, repeated).
    [InlineData(0, "af1349b9f5f9a1a6a0404dea36dcc9499bcb25c9adc112b7cc9a93cae41f3262")]
    [InlineData(65, "de1e5fa0be70df6d2be8fffd0e99ceaa8eb6e8c93a63f2d8d1c30ecb6b263dee")]
    [InlineData(1024, "42214739f095a406f3fc83deb889744ac00df831c10daa55189b5d121c855af7")]
    public void Matches_the_reference(int length, string hex)
    {
        var input = Enumerable.Range(0, length).Select(i => (byte)(i % 251)).ToArray();
        Assert.Equal(hex, Convert.ToHexStringLower(Blake3.Hash(input)));
    }

    [Fact]
    public void Draft_formats_are_named_as_the_other_clients_name_them()
    {
        // As the node and the GTK client compute them (Rust's blake3).
        Assert.Equal("b3e966f6aa7edff73816f82022426be1f9c77dee4822cb654674bf6c17177c94", Formats.Draft(Formats.Voice));
        Assert.Equal("5f9a87a001479485126e0c7c2b6dd8f2efbd5ffafb72960cdd48f021f9142df4", Formats.VideoHex);
    }
}

public class RtpTest
{
    private static byte[] Frame(int length, bool key, int seed)
    {
        var r = new Random(seed);
        var f = new byte[length];
        r.NextBytes(f);
        f[0] = (byte)(key ? f[0] & ~1 : f[0] | 1);
        return f;
    }

    [Fact]
    public void Packets_are_RTP_VP8_of_at_most_1000_bytes()
    {
        var p = new Vp8Packetizer(0x01020304);
        var packets = p.Packets(Frame(5000, true, 1), 90000);
        Assert.Equal(6, packets.Count);
        Assert.All(packets, x => Assert.True(x.Length <= Vp8Packetizer.MostBytes));
        Assert.All(packets, x => Assert.Equal(0x80, x[0]));
        Assert.All(packets, x => Assert.Equal(96, x[1] & 0x7f));
        // Only the last is marked; only the first starts the picture.
        Assert.Equal([false, false, false, false, false, true], packets.Select(x => (x[1] & 0x80) != 0));
        Assert.Equal([true, false, false, false, false, false], packets.Select(x => (x[12] & 0x10) != 0));
        // Numbered one after another, one timestamp, one SSRC.
        for (var i = 1; i < packets.Count; i++)
        {
            Assert.Equal((ushort)(((packets[i - 1][2] << 8) | packets[i - 1][3]) + 1), (ushort)((packets[i][2] << 8) | packets[i][3]));
        }
        Assert.All(packets, x => Assert.Equal([0, 1, 0x5f, 0x90], x[4..8]));
        Assert.All(packets, x => Assert.Equal([1, 2, 3, 4], x[8..12]));
    }

    [Fact]
    public void A_small_picture_is_one_packet()
    {
        var packets = new Vp8Packetizer(7).Packets(Frame(10, false, 2), 0);
        Assert.Single(packets);
        Assert.Equal(12 + 4 + 10, packets[0].Length);
    }

    [Fact]
    public void Pictures_come_back_whole_and_in_order()
    {
        var p = new Vp8Packetizer(9);
        var r = new Vp8Reassembler();
        var sent = new List<byte[]>();
        var got = new List<Vp8Frame>();
        for (var i = 0; i < 40; i++)
        {
            var f = Frame(300 + 97 * i, i % 30 == 0, i);
            sent.Add(f);
            foreach (var packet in p.Packets(f, (uint)(6000 * i)))
            {
                got.AddRange(r.Push(packet));
            }
        }
        Assert.Equal(sent.Count, got.Count);
        for (var i = 0; i < sent.Count; i++)
        {
            Assert.Equal(sent[i], got[i].Data);
            Assert.Equal((uint)(6000 * i), got[i].Timestamp);
            Assert.Equal(i % 30 == 0, got[i].Key);
        }
        Assert.Equal(0, r.Lost);
    }

    [Fact]
    public void Packets_out_of_order_are_put_back()
    {
        var p = new Vp8Packetizer(9);
        var all = new List<byte[]>();
        var sent = new List<byte[]>();
        for (var i = 0; i < 10; i++)
        {
            var f = Frame(2500, i == 0, i);
            sent.Add(f);
            all.AddRange(p.Packets(f, (uint)(6000 * i)));
        }
        // Each pair swapped, and the first picture's last packet after the second picture.
        for (var i = 0; i + 1 < all.Count; i += 2)
        {
            (all[i], all[i + 1]) = (all[i + 1], all[i]);
        }
        var late = all[1];
        all.RemoveAt(1);
        all.Insert(6, late);
        var r = new Vp8Reassembler();
        var got = all.SelectMany(x => r.Push(x)).ToList();
        Assert.Equal(sent, got.Select(f => f.Data));
        Assert.Equal(0, r.Lost);
    }

    [Fact]
    public void After_a_loss_nothing_comes_until_a_key_picture()
    {
        var p = new Vp8Packetizer(5);
        var r = new Vp8Reassembler();
        var got = new List<Vp8Frame>();
        for (var i = 0; i < 70; i++)
        {
            var packets = p.Packets(Frame(1500, i % 30 == 0, i), (uint)(6000 * i));
            if (i == 10)
            {
                packets.RemoveAt(1);
            }
            foreach (var packet in packets)
            {
                got.AddRange(r.Push(packet));
            }
        }
        var stamps = got.Select(f => (int)(f.Timestamp / 6000)).ToList();
        Assert.Equal(Enumerable.Range(0, 10).Concat(Enumerable.Range(30, 40)), stamps);
        Assert.Equal(1, r.Lost);
    }

    [Fact]
    public void A_late_joiner_starts_at_the_first_key_picture()
    {
        var p = new Vp8Packetizer(5);
        var r = new Vp8Reassembler();
        var got = new List<Vp8Frame>();
        for (var i = 0; i < 40; i++)
        {
            foreach (var packet in p.Packets(Frame(800, i % 30 == 0, i), (uint)(6000 * i)))
            {
                if (i >= 5)
                {
                    got.AddRange(r.Push(packet));
                }
            }
        }
        Assert.Equal(30u * 6000, got[0].Timestamp);
        Assert.Equal(10, got.Count);
    }

    [Fact]
    public void Sequence_numbers_wrap()
    {
        var p = new Vp8Packetizer(5);
        var r = new Vp8Reassembler();
        var count = 0;
        // 70000 packets: past 65535 whatever the first number was.
        for (var i = 0; i < 7000; i++)
        {
            foreach (var packet in p.Packets(Frame(9000, i == 0, i), (uint)(6000 * i)))
            {
                count += r.Push(packet).Count;
            }
        }
        Assert.Equal(7000, count);
    }

    /// <summary>
    /// The shortest descriptor, as GStreamer's rtpvp8pay sends by default (no
    /// picture ID), and the longest (all of I, L, T, K), with padding and an
    /// extension header.
    /// </summary>
    [Fact]
    public void Any_descriptor_is_read()
    {
        static byte[] Rtp(ushort seq, bool marker, byte[] descriptor, byte[] data, bool extension = false, int pad = 0)
        {
            var header = new List<byte>
            {
                (byte)(0x80 | (extension ? 0x10 : 0) | (pad > 0 ? 0x20 : 0)),
                (byte)((marker ? 0x80 : 0) | 96),
                (byte)(seq >> 8), (byte)seq, 0, 0, 0x10, 0, 0, 0, 0, 1,
            };
            if (extension)
            {
                header.AddRange([0xbe, 0xde, 0, 1, 1, 2, 3, 4]);
            }
            header.AddRange(descriptor);
            header.AddRange(data);
            for (var i = 0; i < pad; i++)
            {
                header.Add(i == pad - 1 ? (byte)pad : (byte)0);
            }
            return header.ToArray();
        }
        var key = Frame(30, true, 3);
        var r = new Vp8Reassembler();
        Assert.Empty(r.Push(Rtp(100, false, [0x10], key[..10])));
        Assert.Empty(r.Push(Rtp(101, false, [0x00], key[10..20], extension: true)));
        var got = r.Push(Rtp(102, true, [0x00], key[20..], pad: 3));
        Assert.Equal(key, Assert.Single(got).Data);
        var delta = Frame(12, false, 4);
        // X; I with a 7-bit ID; L; T and K.
        got = r.Push(Rtp(103, true, [0x90, 0xf0, 0x05, 0x01, 0x40], delta));
        Assert.Equal(delta, Assert.Single(got).Data);
        // Not VP8's payload type (RTCP, say): nothing.
        var other = Rtp(104, true, [0x10], delta);
        other[1] = 200;
        Assert.Empty(r.Push(other));
        Assert.Empty(r.Push([1, 2, 3]));
    }
}

/// <summary>
/// VP8 itself, through cardinal_vpx: only where it is (CARDINAL_VPX names
/// the folder holding libcardinal_vpx.so, built by native/vpx/build.sh).
/// </summary>
public class Vp8Test
{
    [SkippableFact]
    public void The_test_camera_goes_through_and_comes_back()
    {
        Skip.IfNot(Vpx.Available, "no cardinal_vpx here (CARDINAL_VPX)");
        var camera = new TestCamera();
        using var encoder = new Vp8Encoder(CallVideo.Width, CallVideo.Height, CallVideo.Fps, CallVideo.Kbps, CallVideo.KeyEvery);
        using var decoder = new Vp8Decoder();
        var packetizer = new Vp8Packetizer(11);
        var reassembler = new Vp8Reassembler();
        var keys = new List<int>();
        var bytes = 0L;
        var shown = 0;
        Picture? last = null, lastSent = null;
        for (var i = 0; i < 90; i++)
        {
            lastSent = camera.At(i / 15.0);
            var made = encoder.Encode(Pictures.ToI420(lastSent));
            Assert.NotNull(made);
            if (made.Value.Key)
            {
                keys.Add(i);
            }
            bytes += made.Value.Frame.Length;
            foreach (var packet in packetizer.Packets(made.Value.Frame, (uint)(6000 * i)))
            {
                Assert.True(packet.Length <= 1000);
                foreach (var f in reassembler.Push(packet))
                {
                    last = decoder.Decode(f.Data);
                    Assert.NotNull(last);
                    shown += 1;
                }
            }
        }
        Assert.Equal(90, shown);
        Assert.Equal([0, 30, 60], keys);
        // At most about 500 kbit/s over the six seconds, give or take what a
        // start costs; a simple picture takes less.
        var kbps = bytes * 8 / 6.0 / 1000;
        Assert.InRange(kbps, 50, 900);
        Assert.Equal(640, last!.Width);
        Assert.Equal(360, last.Height);
        // The picture is the one sent: each pixel near it, on average.
        var diff = 0L;
        for (var i = 0; i < last.Bgra.Length; i += 4)
        {
            for (var c = 0; c < 3; c++)
            {
                diff += Math.Abs(last.Bgra[i + c] - lastSent!.Bgra[i + c]);
            }
        }
        Assert.InRange(diff / (640.0 * 360 * 3), 0, 12);
    }

    private static byte[] KeyOf(int w, int h) =>
        [0x10, 0, 0, 0x9d, 1, 0x2a, (byte)w, (byte)(w >> 8), (byte)h, (byte)(h >> 8), 0, 0];

    /// <summary>A key picture says its size before anything is decoded: one larger than a call's is refused, either way up, or cut short.</summary>
    [Fact]
    public void A_picture_larger_than_a_call_s_is_refused_by_what_it_says()
    {
        foreach (var (w, h) in new[] { (640, 360), (1280, 720), (720, 1280), (208, 360), (960, 960), (2, 2) })
        {
            Assert.True(Vp8Decoder.Fits(KeyOf(w, h)), $"{w} by {h}");
            // The two high bits of each are its scale, not its size.
            Assert.True(Vp8Decoder.Fits(KeyOf(w | 0x4000, h | 0xc000)));
        }
        foreach (var (w, h) in new[] { (16383, 16383), (1281, 16), (16, 1281), (1280, 722), (1280, 1280), (16383, 1) })
        {
            Assert.False(Vp8Decoder.Fits(KeyOf(w, h)), $"{w} by {h}");
        }
        Assert.False(Vp8Decoder.Fits(KeyOf(640, 360)[..9]));
        Assert.False(Vp8Decoder.Fits([]));
        // No key picture: no larger than the one it builds on.
        Assert.True(Vp8Decoder.Fits([0x11]));
    }

    /// <summary>Real pictures: one too large makes none, nor what builds on it, and the next that fits is shown.</summary>
    [SkippableFact]
    public void A_picture_too_large_is_not_decoded_and_the_next_that_fits_is()
    {
        Skip.IfNot(Vpx.Available, "no cardinal_vpx here (CARDINAL_VPX)");
        using var decoder = new Vp8Decoder();
        Picture? Through(Vp8Encoder e, bool key) =>
            decoder.Decode(e.Encode(new byte[e.Width * e.Height * 3 / 2], key)!.Value.Frame);
        using var fits = new Vp8Encoder(1280, 720, 15, 500, 30);
        using var large = new Vp8Encoder(1920, 1080, 15, 500, 30);
        Assert.Equal((1280, 720), Through(fits, true) is { } p ? (p.Width, p.Height) : default);
        Assert.Null(Through(large, true));
        Assert.Null(Through(large, false));
        Assert.NotNull(Through(fits, true));
        Assert.NotNull(Through(fits, false));
    }

    [SkippableFact]
    public async Task A_call_s_video_sends_the_camera_and_shows_what_comes()
    {
        Skip.IfNot(Vpx.Available, "no cardinal_vpx here (CARDINAL_VPX)");
        CallVideo? other = null;
        var packets = 0;
        await using var mine = new CallVideo((p, _) =>
        {
            Interlocked.Increment(ref packets);
            other!.Heard(p);
            return Task.CompletedTask;
        }, () => new TestCamera()) { TheyTake = true };
        other = new CallVideo((_, _) => Task.CompletedTask, () => throw new InvalidOperationException("none"))
        {
            // The person said yes to seeing it.
            Showing = true,
        };
        await Task.Delay(300);
        Assert.Equal(0, packets);
        mine.Camera = true;
        var clock = Stopwatch.StartNew();
        while (other.Shown < 20 && clock.Elapsed < TimeSpan.FromSeconds(10))
        {
            await Task.Delay(50);
        }
        Assert.True(other.Shown >= 20, $"shown {other.Shown}");
        var theirs = other.TakeTheirs();
        Assert.Equal((640, 360), (theirs!.Width, theirs.Height));
        var small = mine.TakeMine();
        Assert.Equal((160, 90), (small!.Width, small.Height));
        mine.Camera = false;
        await Task.Delay(300);
        var stopped = packets;
        await Task.Delay(300);
        Assert.Equal(stopped, packets);
        // A camera that will not open says so, and turns itself off.
        other.Camera = true;
        clock.Restart();
        string? trouble = null;
        while (trouble == null && clock.Elapsed < TimeSpan.FromSeconds(5))
        {
            await Task.Delay(50);
            trouble = other.TakeTrouble();
        }
        Assert.Equal(Words.NoCamera, trouble);
        Assert.False(other.Camera);
        await other.DisposeAsync();
    }
}

/// <summary>
/// The packets against GStreamer's, as the GTK client makes and takes them
/// (rtpvp8pay mtu=1000 pt=96; rtpvp8depay ! vp8dec), in RFC 4571's framing
/// (rtpstreampay). Only where gst-launch-1.0 and cardinal_vpx both are.
/// </summary>
public class GStreamerTest
{
    private static string? Gst() =>
        (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator)
            .Select(d => Path.Combine(d, "gst-launch-1.0")).FirstOrDefault(File.Exists);

    private static async Task<(int Code, byte[] Out, string Err)> Run(string gst, string pipeline, int seconds = 60)
    {
        var start = new ProcessStartInfo(gst)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.ArgumentList.Add("-q");
        foreach (var a in pipeline.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            start.ArgumentList.Add(a);
        }
        using var p = Process.Start(start)!;
        using var o = new MemoryStream();
        var reading = p.StandardOutput.BaseStream.CopyToAsync(o);
        var err = p.StandardError.ReadToEndAsync();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(seconds));
        await p.WaitForExitAsync(cts.Token);
        await reading;
        return (p.ExitCode, o.ToArray(), await err);
    }

    [SkippableFact]
    public async Task GStreamer_s_pictures_are_put_together_and_shown()
    {
        var gst = Gst();
        Skip.If(gst == null || !Vpx.Available, "needs gst-launch-1.0 and cardinal_vpx");
        var (code, stream, err) = await Run(gst!,
            "videotestsrc num-buffers=60 ! video/x-raw,width=640,height=360,framerate=15/1 ! " +
            "vp8enc deadline=1 keyframe-max-dist=30 target-bitrate=500000 ! rtpvp8pay mtu=1000 pt=96 ! " +
            "rtpstreampay ! fdsink fd=1");
        Assert.True(code == 0, err);
        var reassembler = new Vp8Reassembler();
        using var decoder = new Vp8Decoder();
        var shown = 0;
        for (var at = 0; at + 2 <= stream.Length;)
        {
            var n = (stream[at] << 8) | stream[at + 1];
            var packet = stream[(at + 2)..(at + 2 + n)];
            Assert.True(n <= 1000);
            at += 2 + n;
            foreach (var f in reassembler.Push(packet))
            {
                var p = decoder.Decode(f.Data);
                Assert.Equal((640, 360), (p!.Width, p.Height));
                shown += 1;
            }
        }
        Assert.Equal(60, shown);
    }

    [SkippableFact]
    public async Task Our_pictures_are_shown_by_GStreamer()
    {
        var gst = Gst();
        Skip.If(gst == null || !Vpx.Available, "needs gst-launch-1.0 and cardinal_vpx");
        var camera = new TestCamera();
        using var encoder = new Vp8Encoder(640, 360, 15, 500, 30);
        var packetizer = new Vp8Packetizer(1234);
        var file = Path.Combine(Path.GetTempPath(), $"cardinal-vp8-{Environment.ProcessId}.rtp");
        await using (var o = File.Create(file))
        {
            for (var i = 0; i < 45; i++)
            {
                var made = encoder.Encode(Pictures.ToI420(camera.At(i / 15.0)))!.Value;
                foreach (var packet in packetizer.Packets(made.Frame, (uint)(6000 * i)))
                {
                    o.Write([(byte)(packet.Length >> 8), (byte)packet.Length]);
                    o.Write(packet);
                }
            }
        }
        try
        {
            var (code, raw, err) = await Run(gst!,
                $"filesrc location={file} ! " +
                "application/x-rtp-stream,media=video,clock-rate=90000,encoding-name=VP8,payload=96 ! " +
                "rtpstreamdepay ! rtpvp8depay ! vp8dec ! video/x-raw,format=I420,width=640,height=360 ! fdsink fd=1");
            Assert.True(code == 0, err);
            Assert.Equal(45, raw.Length / (640 * 360 * 3 / 2));
            // The last picture is the one sent (its brightness, near enough).
            var last = raw[^(640 * 360 * 3 / 2)..];
            var sent = Pictures.ToI420(camera.At(44 / 15.0));
            var diff = 0L;
            for (var i = 0; i < 640 * 360; i++)
            {
                diff += Math.Abs(last[i] - sent[i]);
            }
            Assert.InRange(diff / (640.0 * 360), 0, 12);
        }
        finally
        {
            File.Delete(file);
        }
    }
}

public class FormatsAskedTest
{
    private static AppModel App(bool video) =>
        new(new ServiceLink(_ => throw new IOException("no service"))) { VideoHere = video };

    [Fact]
    public void A_call_started_with_video_here_offers_voice_and_video()
    {
        // Answered, it takes voice alone (ConsentTest), until Show video.
        var r = App(true).WithFormats(Request.Make("call-start"), group: false);
        Assert.Equal("""["voice 1","video vp8 1"]""", r["format_names"]!.ToJsonString());
    }

    [Fact]
    public void Without_video_here_or_in_a_group_nothing_is_named()
    {
        Assert.Null(App(false).WithFormats(Request.Make("call-answer"), group: false)["format_names"]);
        Assert.Null(App(true).WithFormats(Request.Make("call-start"), group: true)["format_names"]);
    }
}
