using System.Diagnostics;
using System.IO;
using Cardinal.Core;
using Xunit;

namespace Cardinal.Core.Tests;

/// <summary>
/// Receiving video is the person's choice, each call: nothing of theirs is
/// decoded or shown until yes. Between two, answering takes voice alone, and
/// the window answers again to take video (Show video) or not (Hide video),
/// so nothing of theirs is sent until yes; this person's camera goes out
/// only while the other side takes video. A group's senders are each asked
/// for none, and what comes meanwhile says only who is sharing.
/// </summary>
public class ConsentTest
{
    private static AppModel App() =>
        new(new ServiceLink(_ => throw new IOException("no service"))) { VideoHere = true };

    [Fact]
    public void Answering_takes_voice_only()
    {
        var r = App().WithFormats(Request.Make("call-answer"), group: false, video: false);
        Assert.Equal("""["voice 1"]""", r["format_names"]!.ToJsonString());
        Assert.Null(App().WithFormats(Request.Make("call-answer"), group: true, video: false)["format_names"]);
    }

    [Fact]
    public void A_ring_offering_video_says_only_who_is_calling()
    {
        // Every ring from a window that can do video offers it; that is not asking.
        Assert.Equal("Is calling you", Words.CallLine("ringing", 0));
    }

    [Fact]
    public void The_quiet_line_says_what_is_hidden()
    {
        // Between two nothing comes until yes, so nothing says whether their camera is on.
        Assert.Equal("Video from Sam is hidden. Show?", Words.VideoHidden("Sam"));
        // In a group, who is sharing.
        Assert.Equal("", Words.SharingVideo([]));
        Assert.Equal("Sam is sharing video. Show?", Words.SharingVideo(["Sam"]));
        Assert.Equal("Ana and Bo are sharing video. Show?", Words.SharingVideo(["Ana", "Bo"]));
        Assert.Equal("Ana, Bo and 1 other are sharing video. Show?", Words.SharingVideo(["Ana", "Bo", "Cy"]));
        Assert.Equal("Ana, Bo and 2 others are sharing video. Show?", Words.SharingVideo(["Ana", "Bo", "Cy", "Di"]));
    }

    private static async Task Until(Func<bool> done, double secs = 10)
    {
        var clock = Stopwatch.StartNew();
        while (!done() && clock.Elapsed < TimeSpan.FromSeconds(secs))
        {
            await Task.Delay(50);
        }
    }

    [SkippableFact]
    public async Task Between_two_the_camera_goes_only_to_a_side_that_takes_video()
    {
        Skip.IfNot(Vpx.Available, "no cardinal_vpx here (CARDINAL_VPX)");
        CallVideo? other = null;
        await using var mine = new CallVideo((p, _) =>
        {
            other!.Heard(p);
            return Task.CompletedTask;
        }, () => new TestCamera());
        other = new CallVideo((_, _) => Task.CompletedTask, () => throw new InvalidOperationException("none"));
        other.Showing = true;
        // The camera on, the other taking voice alone: shown here, never encoded nor sent.
        mine.Camera = true;
        await Until(() => mine.TakeMine() != null);
        await Task.Delay(700);
        Assert.Equal(0, mine.Encoded);
        Assert.Equal(0, mine.Sent);
        Assert.Equal(0, other.Shown);
        // They take video: it goes, from a key picture, so it shows at once.
        mine.TheyTake = true;
        await Until(() => other.Shown >= 10);
        Assert.True(other.Shown >= 10, $"shown {other.Shown}");
        var theirs = other.TakeTheirs();
        Assert.Equal((640, 360), (theirs!.Width, theirs.Height));
        // They stop taking it: nothing more goes.
        mine.TheyTake = false;
        await Task.Delay(300);
        var sent = mine.Sent;
        await Task.Delay(700);
        Assert.Equal(sent, mine.Sent);
        // And again: a new stream, its key picture first, shown again.
        var shown = other.Shown;
        mine.TheyTake = true;
        await Until(() => other.Shown >= shown + 5);
        Assert.True(other.Shown >= shown + 5, $"shown {other.Shown - shown} more");
        await other.DisposeAsync();
    }

    [SkippableFact]
    public async Task Between_two_nothing_of_theirs_is_decoded_until_yes()
    {
        Skip.IfNot(Vpx.Available, "no cardinal_vpx here (CARDINAL_VPX)");
        CallVideo? other = null;
        await using var mine = new CallVideo((p, _) =>
        {
            other!.Heard(p);
            return Task.CompletedTask;
        }, () => new TestCamera()) { TheyTake = true };
        other = new CallVideo((_, _) => Task.CompletedTask, () => throw new InvalidOperationException("none"));
        Assert.False(other.Showing);
        // Were anything to come while not shown (the service sends none), it is
        // counted, neither decoded nor shown, and says nobody is sharing.
        mine.Camera = true;
        await Until(() => other.CameHidden > 5);
        Assert.True(other.CameHidden > 5);
        Assert.Equal(0, other.Shown);
        Assert.Null(other.TakeTheirs());
        Assert.Empty(other.SharingUnseen());
        other.Showing = true;
        await Until(() => other.Shown >= 10);
        // From the next key picture on, whole.
        Assert.True(other.Shown >= 10, $"shown {other.Shown}");
        // Hidden again: nothing more is shown.
        other.Showing = false;
        await Task.Delay(200);
        var shown = other.Shown;
        await Task.Delay(500);
        Assert.Equal(shown, other.Shown);
        mine.Camera = false;
        await other.DisposeAsync();
    }

    [Fact]
    public async Task In_a_group_nobody_is_asked_for_video_until_yes()
    {
        const string ana = "0101010101010101";
        var said = new List<(string, int)>();
        await using var video = new CallVideo((_, _) => Task.CompletedTask, () => throw new InvalidOperationException("none"),
            group: new GroupSend((_, _, _) => Task.CompletedTask, (v, l, _) =>
            {
                lock (said)
                {
                    said.Add((v, l));
                }
                return Task.CompletedTask;
            }, (_, _, _) => Task.CompletedTask));
        video.Spoke(ana);
        // Her face is laid out, but nothing is asked of her.
        var layout = video.Lay(1000, 600, Faces.Desktop, metered: false);
        Assert.Equal([(ana, Faces.Large)], layout.Levels());
        await Task.Delay(400);
        lock (said)
        {
            Assert.Empty(said);
        }
        // A picture of hers that comes all the same is not shown, but says she shares.
        video.Heard(ana, Faces.Small, [0x80, 96, 0, 1, 0, 0, 0, 0, 0, 0, 0, 1, 0x10, 0]);
        Assert.Equal([ana], video.SharingUnseen());
        Assert.Empty(video.TakePictures());
        video.Showing = true;
        video.Lay(1000, 600, Faces.Desktop, metered: false);
        await Until(() => said.Count == 1);
        // Hidden again: none asked of her.
        video.Showing = false;
        video.Lay(1000, 600, Faces.Desktop, metered: false);
        await Until(() => said.Count == 2);
        lock (said)
        {
            Assert.Equal([(ana, Faces.Large), (ana, Faces.None)], said);
        }
        async Task Until(Func<bool> done)
        {
            var clock = Stopwatch.StartNew();
            while (clock.Elapsed < TimeSpan.FromSeconds(3))
            {
                lock (said)
                {
                    if (done())
                    {
                        return;
                    }
                }
                await Task.Delay(30);
            }
        }
    }
}

/// <summary>
/// A picture keeps its shape: a sender that cuts its camera to what its
/// receivers keep (a phone's 208x360) is decoded at that size and drawn cut
/// to the room's shape, so a circle in it stays round in a wide room and a
/// tall one alike, filled or shown whole.
/// </summary>
public class AspectTest
{
    /// <summary>A dark picture with a white circle in the middle.</summary>
    private static Picture Circle(int w, int h, int r)
    {
        var bgra = new byte[w * h * 4];
        for (var y = 0; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                double dx = x - w / 2.0 + 0.5, dy = y - h / 2.0 + 0.5;
                var white = dx * dx + dy * dy <= (double)r * r;
                var o = (y * w + x) * 4;
                bgra[o] = white ? (byte)255 : (byte)60;
                bgra[o + 1] = bgra[o + 2] = white ? (byte)255 : (byte)20;
                bgra[o + 3] = 255;
            }
        }
        return new Picture(w, h, bgra);
    }

    /// <summary>The width over the height of what is white in a picture.</summary>
    private static double Ratio(Picture p)
    {
        int x0 = int.MaxValue, x1 = -1, y0 = int.MaxValue, y1 = -1;
        for (var y = 0; y < p.Height; y++)
        {
            for (var x = 0; x < p.Width; x++)
            {
                var o = (y * p.Width + x) * 4;
                if (p.Bgra[o] > 200 && p.Bgra[o + 1] > 200 && p.Bgra[o + 2] > 200)
                {
                    (x0, x1, y0, y1) = (Math.Min(x0, x), Math.Max(x1, x), Math.Min(y0, y), Math.Max(y1, y));
                }
            }
        }
        return (x1 - x0 + 1.0) / (y1 - y0 + 1.0);
    }

    [Theory]
    // A wide window, a tall one, and a phone's shape.
    [InlineData(900, 506)]
    [InlineData(324, 600)]
    [InlineData(360, 640)]
    public void A_cropped_sender_s_circle_stays_round_filled(int roomW, int roomH)
    {
        var sent = Circle(208, 360, 40);
        // Filled: the middle kept at the room's shape, then drawn at the room's size.
        var cut = Pictures.Cut(sent, Crop.For(sent.Width, sent.Height, roomW, roomH).In(sent.Width, sent.Height));
        var drawn = Pictures.Scaled(cut, (0, 0, cut.Width, cut.Height), roomW, roomH);
        Assert.InRange(Ratio(drawn), 0.96, 1.04);
        // Shown whole: at its own shape inside the room.
        var whole = Faces.Contained(sent.Width, sent.Height, roomW, roomH);
        var shownWhole = Pictures.Scaled(sent, (0, 0, sent.Width, sent.Height), (int)Math.Round(whole.W), (int)Math.Round(whole.H));
        Assert.InRange(Ratio(shownWhole), 0.96, 1.04);
    }

    [SkippableFact]
    public void A_cropped_size_is_decoded_at_its_own_size()
    {
        Skip.IfNot(Vpx.Available, "no cardinal_vpx here (CARDINAL_VPX)");
        var sent = Circle(208, 360, 40);
        using var encoder = new Vp8Encoder(208, 360, 15, 500, 30);
        using var decoder = new Vp8Decoder();
        var reassembler = new Vp8Reassembler();
        var packetizer = new Vp8Packetizer(5);
        Picture? got = null;
        for (var i = 0; i < 5; i++)
        {
            var made = encoder.Encode(Pictures.ToI420(sent))!.Value;
            foreach (var p in packetizer.Packets(made.Frame, (uint)(6000 * i)))
            {
                foreach (var f in reassembler.Push(p))
                {
                    got = decoder.Decode(f.Data) ?? got;
                }
            }
        }
        Assert.Equal((208, 360), (got!.Width, got.Height));
        Assert.InRange(Ratio(got), 0.96, 1.04);
    }

    [Fact]
    public void The_test_camera_s_circle_is_round()
    {
        // Its circle, alone of what it shows, is orange.
        var p = new TestCamera().At(1.0);
        int x0 = int.MaxValue, x1 = -1, y0 = int.MaxValue, y1 = -1;
        for (var y = 0; y < p.Height; y++)
        {
            for (var x = 0; x < p.Width; x++)
            {
                var o = (y * p.Width + x) * 4;
                if (TestCamera.IsCircle(p.Bgra[o + 2], p.Bgra[o + 1], p.Bgra[o]))
                {
                    (x0, x1, y0, y1) = (Math.Min(x0, x), Math.Max(x1, x), Math.Min(y0, y), Math.Max(y1, y));
                }
            }
        }
        Assert.True(x1 > x0, "no circle");
        Assert.InRange((x1 - x0 + 1.0) / (y1 - y0 + 1.0), 0.97, 1.03);
    }
}

public class CallControlsTest
{
    [Fact]
    public void The_row_is_centred_unless_it_would_cover_the_self_view()
    {
        Assert.Equal(300, CallControls.RowX(1000, 400, null));
        // A self-view on the lower right, clear of the centred row: centred.
        Assert.Equal(300, CallControls.RowX(1000, 400, new Box(720, 600, 260, 146)));
        // In its way: left of it.
        Assert.Equal(212, CallControls.RowX(1000, 400, new Box(620, 600, 360, 200)));
        // No room left of it: centred over it after all.
        Assert.Equal(50, CallControls.RowX(500, 400, new Box(300, 300, 180, 100)));
    }

    [Fact]
    public void A_name_tag_is_lifted_just_clear_of_the_row()
    {
        var row = new Box(300, 552, 400, 40);
        // A face along the bottom, its tag under the row: lifted to just above it.
        var face = new Box(280, 400, 300, 200);
        var lift = CallControls.TagLift(face, 80, 24, 8, row);
        Assert.Equal(592 - 552 + 4, lift);
        // A face whose tag the row misses, and one above it: not lifted.
        Assert.Equal(0, CallControls.TagLift(new Box(0, 400, 280, 200), 80, 24, 8, row));
        Assert.Equal(0, CallControls.TagLift(new Box(300, 0, 300, 300), 80, 24, 8, row));
        // The row faded: not lifted.
        Assert.Equal(0, CallControls.TagLift(face, 80, 24, 8, null));
    }

    [Fact]
    public void A_tall_window_is_portrait()
    {
        Assert.True(CallControls.Portrait(720, 790));
        Assert.False(CallControls.Portrait(1120, 720));
    }
}
