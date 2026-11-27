using Cardinal.Core;
using Xunit;

namespace Cardinal.Core.Tests;

/// <summary>basics/video.md, "Viewports": what a receiver keeps, and what the sender's self-view shows.</summary>
public class ViewportTest
{
    private const double Sixteen9 = 16.0 / 9;

    private static void Near(double want, double got) => Assert.InRange(got, want - 1e-9, want + 1e-9);

    [Fact]
    public void A_receiver_keeps_the_centre_at_its_viewport_s_shape()
    {
        // The spec's example: a 16:9 camera to a phone held upright, and to a 16:10 laptop.
        var phone = Crop.For(Sixteen9, 9.0 / 16);
        Near(81.0 / 256, phone.Width);
        Near(1, phone.Height);
        var laptop = Crop.For(Sixteen9, 8.0 / 5);
        Near(9.0 / 10, laptop.Width);
        Near(1, laptop.Height);
        // One of the two is always 1; the same shape keeps it all.
        Assert.Equal(Crop.Whole, Crop.For(Sixteen9, Sixteen9));
        var wide = Crop.For(9.0 / 16, Sixteen9);
        Near(1, wide.Width);
        Near(81.0 / 256, wide.Height);
        Assert.Equal(Crop.For(Sixteen9, 9.0 / 16), Crop.For(640, 360, 9, 16));
        // Nothing to go by: the whole picture.
        Assert.Equal(Crop.Whole, Crop.For(640, 360, 0, 0));
        Assert.Equal(Crop.Whole, Crop.For(double.NaN, 1));
    }

    [Fact]
    public void The_crop_is_whole_pixels_centred()
    {
        Assert.Equal((0, 0, 640, 360), Crop.Whole.In(640, 360));
        var (x, y, w, h) = Crop.For(640, 360, 9, 16).In(640, 360);
        Assert.Equal(360, h);
        Assert.Equal(0, y);
        Assert.InRange(w, 202, 203);
        Assert.Equal((640 - w) / 2, x);
        // A 4:3 viewport on 16:9 loses the sides only.
        Assert.Equal((80, 0, 480, 360), Crop.For(640, 360, 4, 3).In(640, 360));
        // Never nothing.
        Assert.Equal((0, 0, 1, 1), new Crop(1e-9, 1e-9).In(1, 1));
        var cut = Pictures.Cut(new TestCamera().At(0), Crop.For(640, 360, 4, 3).In(640, 360));
        Assert.Equal((480, 360), (cut.Width, cut.Height));
    }

    [Fact]
    public void The_union_is_all_anyone_sees_and_the_intersection_what_everyone_sees()
    {
        var phone = Crop.For(Sixteen9, 9.0 / 16);
        var laptop = Crop.For(Sixteen9, 8.0 / 5);
        var square = Crop.For(Sixteen9, 1);
        var union = Crop.Union([phone, laptop, square]);
        Near(9.0 / 10, union.Width);
        Near(1, union.Height);
        var both = Crop.Intersection([phone, laptop, square]);
        Near(81.0 / 256, both.Width);
        Near(1, both.Height);
        // Across both ways: a 4:3 picture to a wide viewport and to a tall one.
        var wide = Crop.For(4.0 / 3, Sixteen9);
        var upright = Crop.For(4.0 / 3, 9.0 / 16);
        Near(1, wide.Width);
        Near(3.0 / 4, wide.Height);
        Near(27.0 / 64, upright.Width);
        Assert.Equal(Crop.Whole, Crop.Union([wide, upright]));
        var i = Crop.Intersection([wide, upright]);
        Near(27.0 / 64, i.Width);
        Near(3.0 / 4, i.Height);
        // No one has said: all of it is sent and shown.
        Assert.Equal(Crop.Whole, Crop.Union([]));
        Assert.Equal(Crop.Whole, Crop.Intersection([]));
        // The reticle in the self-view: w_min / w_max by h_min / h_max.
        var reticle = both.Within(union);
        Near(81.0 / 256 / (9.0 / 10), reticle.Width);
        Near(1, reticle.Height);
    }

    [Fact]
    public void Viewports_heard_are_forgotten_after_twelve_seconds()
    {
        var now = TimeSpan.Zero;
        var v = new Viewports(() => now);
        Assert.Equal(Crop.Whole, v.Union(640, 360));
        Assert.Null(v.Reticle(640, 360));
        v.Heard(I(""), 9, 16);
        Near(81.0 / 256, v.Union(640, 360).Width);
        // With one receiver the union is the intersection: no reticle.
        Assert.Null(v.Reticle(640, 360));
        now = TimeSpan.FromSeconds(5);
        v.Heard(I("ben"), 16, 10);
        var r = v.Reticle(640, 360);
        Assert.NotNull(r);
        Near(81.0 / 256 / (9.0 / 10), r!.Value.Width);
        Near(9.0 / 10, v.Union(640, 360).Width);
        Near(81.0 / 256, v.Intersection(640, 360).Width);
        // Said again, it is kept; not said for twelve seconds, it is gone.
        now = TimeSpan.FromSeconds(11);
        v.Heard(I("ben"), 16, 10);
        now = TimeSpan.FromSeconds(12.5);
        Assert.Single(v.Current());
        Assert.Null(v.Reticle(640, 360));
        Near(9.0 / 10, v.Union(640, 360).Width);
        now = TimeSpan.FromSeconds(30);
        Assert.Empty(v.Current());
        Assert.Equal(Crop.Whole, v.Union(640, 360));
        // A newer one from the same voice replaces it; nonsense is not taken.
        v.Heard(I("ben"), 4, 3);
        v.Heard(I("ben"), 16, 9);
        v.Heard(I("cy"), 0, 9);
        v.Heard(I("cy"), 70000, 9);
        Assert.Equal([(16, 9)], v.Current());
    }

    [Fact]
    public void A_window_says_its_shape_in_lowest_terms()
    {
        Assert.Equal((16, 9), Viewports.Shape(560, 315));
        Assert.Equal((9, 19), Viewports.Shape(1080, 2280));
        Assert.Equal((1057, 593), Viewports.Shape(1057, 593));
        Assert.Equal((16, 9), Viewports.Shape(1280.2, 720.1));
        Assert.Null(Viewports.Shape(0, 315));
        Assert.Null(Viewports.Shape(double.NaN, 315));
        var (w, h) = Viewports.Shape(200000, 3)!.Value;
        Assert.InRange(w, 1, 65535);
        Assert.InRange(h, 1, 65535);
    }

    [Fact]
    public void The_self_view_shows_the_union_small()
    {
        // At 1.3 s the middle is well inside a bar, and the square is elsewhere.
        var sent = new TestCamera().At(1.3);
        var v = new Viewports();
        Assert.Equal((160, 90), (CallVideo.Mine(sent, v).Width, CallVideo.Mine(sent, v).Height));
        v.Heard(I(""), 9, 16);
        var mine = CallVideo.Mine(sent, v);
        Assert.Equal(160, mine.Height);
        Assert.InRange(mine.Width, 89, 91);
        // Its middle is the sent picture's middle.
        var (mx, my) = (mine.Width / 2, mine.Height / 2);
        var (sx, sy) = (sent.Width / 2, sent.Height / 2);
        Assert.Equal(sent.Bgra.AsSpan((sy * sent.Width + sx) * 4, 4).ToArray(), mine.Bgra.AsSpan((my * mine.Width + mx) * 4, 4).ToArray());
    }

    [Fact]
    public void A_viewport_is_a_frame_of_kind_3()
    {
        var media = Interface.Stream("call-media").ToDictionary(f => f.Name);
        Assert.Equal(Interface.Viewport, media["viewport"].N);
        Assert.Equal(Interface.ViewportWidth, media["viewport"].Fields.Single(f => f.Name == "width").N);
        Assert.Equal(Interface.ViewportHeight, media["viewport"].Fields.Single(f => f.Name == "height").N);
        Assert.Equal(Interface.FrameFrom, media["viewport"].Fields.Single(f => f.Name == "from").N);
    }
}
