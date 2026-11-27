using System.Diagnostics;
using System.Text.Json.Nodes;
using Cardinal.Core;
using Xunit;

namespace Cardinal.Core.Tests;

/// <summary>The faces of a group call (basics/video.md, "Groups"): who is shown, where, and what is asked of each.</summary>
public class FacesTest
{
    private static Id V(int n) => I(new string(Convert.ToChar('0' + n), 16));

    private static readonly TimeSpan Start = TimeSpan.FromSeconds(100);

    private static TimeSpan Ms(int ms) => Start + TimeSpan.FromMilliseconds(ms);

    private static List<(Id, int)> Levels(FacesLayout l) => l.Levels().OrderBy(x => x.Voice).ToList();

    [Fact]
    public void With_nobody_speaking_most_the_faces_are_a_grid()
    {
        var f = new Faces();
        for (var n = 1; n <= 3; n++)
        {
            f.Spoke(V(n), 1, Start);
        }
        var l = f.Layout(1200, 700, Faces.Desktop, Faces.Large, Start);
        Assert.Equal(FacesMode.Grid, l.Mode);
        Assert.Equal(3, l.Tiles.Count);
        // Three in a window this shape: two above, one below, centred.
        var r = l.Tiles.Select(t => t.Box).ToList();
        Assert.Equal(r[0].Y, r[1].Y);
        Assert.True(r[2].Y > r[0].Y);
        Assert.True(Math.Abs(r[2].X + r[2].W / 2 - 600) < 1e-6);
        // Each wider than small is, so each asked for large.
        Assert.True(r[0].W >= Faces.LargeFrom);
        Assert.Equal([(V(1), 2), (V(2), 2), (V(3), 2)], Levels(l));
        // Six in a smaller room are smaller: small, each.
        for (var n = 4; n <= 6; n++)
        {
            f.Spoke(V(n), 1, Start);
        }
        l = f.Layout(900, 600, Faces.Desktop, Faces.Large, Start);
        Assert.Equal(6, l.Tiles.Count);
        Assert.All(l.Tiles, t => Assert.True(t.Box.W < Faces.LargeFrom));
        Assert.All(l.Tiles, t => Assert.Equal(Faces.Small, t.Level));
    }

    [Fact]
    public void The_one_speaking_most_is_large_and_the_others_small()
    {
        var f = new Faces();
        f.Heard(V(1), Start);
        f.Spoke(V(2), 0.2, Start);
        f.Spoke(V(3), 0.1, Ms(100));
        for (var i = 0; i < 100; i++)
        {
            f.Spoke(V(4), 0.02, Ms(200 + 20 * i));
        }
        var l = f.Layout(1200, 700, Faces.Desktop, Faces.Large, Ms(2200));
        Assert.Equal(FacesMode.Speaker, l.Mode);
        // The large one, then the latest to speak, then the one who never did.
        Assert.Equal([V(4), V(3), V(2), V(1)], l.Tiles.Select(t => t.Voice));
        Assert.Equal(Faces.Large, l.Tiles[0].Level);
        Assert.All(l.Tiles.Skip(1), t => Assert.Equal(Faces.Small, t.Level));
        var big = l.Tiles[0].Box;
        Assert.Equal((0.0, 0.0, 1200.0), (big.X, big.Y, big.W));
        Assert.All(l.Tiles.Skip(1), t => Assert.True(t.Box.Y >= big.Bottom));
        Assert.All(l.Tiles.Skip(1), t => Assert.True(t.Box.W < big.W / 3));
        Assert.Equal(V(4), l.Largest()!.Voice);
        Assert.Equal(V(4), l.Corner()!.Voice);
    }

    [Fact]
    public void The_floor_is_given_up_when_others_speak_as_much()
    {
        var f = new Faces();
        f.Spoke(V(1), 2, Start);
        f.Heard(V(2), Start);
        f.Heard(V(3), Start);
        Assert.Equal(FacesMode.Speaker, f.Layout(1200, 700, 6, Faces.Large, Start).Mode);
        var later = Start + TimeSpan.FromSeconds(12);
        for (var n = 1; n <= 3; n++)
        {
            f.Spoke(V(n), 0.5, later);
        }
        var grid = f.Layout(1200, 700, 6, Faces.Large, later);
        Assert.Equal(FacesMode.Grid, grid.Mode);
        // In a grid, the self-view's face is the lowest, furthest right.
        Assert.Equal(grid.Tiles.MaxBy(t => (t.Box.Bottom, t.Box.Right))!.Voice, grid.Corner()!.Voice);
    }

    [Fact]
    public void A_face_pinned_is_large_whoever_speaks()
    {
        var f = new Faces();
        f.Spoke(V(1), 3, Start);
        f.Heard(V(2), Start);
        f.Heard(V(3), Start);
        f.Pin(V(3));
        var l = f.Layout(1200, 700, 6, Faces.Large, Start);
        Assert.Equal(FacesMode.Speaker, l.Mode);
        Assert.Equal(V(3), l.Tiles[0].Voice);
        Assert.True(l.Tiles[0].Pinned && l.Tiles[0].Level == Faces.Large);
        Assert.Equal([(V(1), 1), (V(2), 1), (V(3), 2)], Levels(l));
        f.Pin(V(3));
        l = f.Layout(1200, 700, 6, Faces.Large, Start);
        Assert.Equal(V(1), l.Tiles[0].Voice);
        Assert.DoesNotContain(l.Tiles, t => t.Pinned);
    }

    [Fact]
    public void Past_the_most_shown_the_rest_are_asked_for_nothing()
    {
        var f = new Faces();
        for (var n = 1; n <= 8; n++)
        {
            f.Spoke(V(n), 0.3, Ms(n * 10));
        }
        var l = f.Layout(1200, 700, Faces.Desktop, Faces.Large, Ms(100));
        Assert.Equal(6, l.Tiles.Count);
        Assert.Equal([V(1), V(2)], l.Hidden.Order());
        Assert.Equal(8, l.Levels().Count);
        // A window that shows none asks nothing of anyone.
        var none = f.Layout(1200, 700, 0, Faces.Large, Ms(100));
        Assert.Empty(none.Tiles);
        Assert.All(none.Levels(), x => Assert.Equal(Faces.None, x.Level));
        // On a metered link, small at most.
        var metered = f.Layout(1200, 700, 2, Faces.Small, Ms(100));
        Assert.All(metered.Levels(), x => Assert.True(x.Level <= Faces.Small));
        Assert.Contains(metered.Levels(), x => x.Level == Faces.Small);
    }

    [Fact]
    public void One_not_heard_from_is_forgotten()
    {
        var f = new Faces();
        f.Heard(V(1), Start);
        f.Heard(V(2), Start);
        f.Pin(V(2));
        var later = Start + TimeSpan.FromSeconds(10);
        f.Heard(V(1), later);
        Assert.Equal(2, f.Present(later).Count);
        Assert.Equal([V(1)], f.Present(Start + Faces.GoneAfter));
        Assert.Null(f.Pinned);
    }

    [Fact]
    public void Levels_are_said_as_they_change()
    {
        var said = new Dictionary<Id, int>();
        List<(Id, int)> first = [(V(1), 2), (V(2), 1), (V(3), 0)];
        // None is where a sender starts: it is not said.
        Assert.Equal([(V(1), 2), (V(2), 1)], Faces.ToSay(said, first).Order());
        Assert.Empty(Faces.ToSay(said, first));
        List<(Id, int)> next = [(V(1), 1), (V(2), 1), (V(3), 2)];
        Assert.Equal([(V(1), 1), (V(3), 2)], Faces.ToSay(said, next).Order());
        // Two left the call, each asked for something: each is told none.
        Assert.Equal([(V(2), 0), (V(3), 0)], Faces.ToSay(said, [(V(1), 1)]).Order());
        Assert.Equal([(V(1), 0)], Faces.ToSay(said, [(V(1), 0)]));
        Assert.Empty(said);
    }

    [Fact]
    public void Pictures_are_encoded_at_two_sizes()
    {
        Assert.Equal((320, 180), Faces.EncodedSize(Faces.Small, 960, 540));
        Assert.Equal((960, 540), Faces.EncodedSize(Faces.Large, 960, 540));
        // Cut to a phone's shape: the same pixels, taller, within the crop.
        var (w, h) = Faces.EncodedSize(Faces.Small, 304, 540);
        Assert.True(w % 2 == 0 && h % 2 == 0 && w < h);
        Assert.True(Math.Abs(w * h - 320.0 * 180) < 320 * 180 * 0.05);
        (w, h) = Faces.EncodedSize(Faces.Large, 304, 540);
        Assert.True(w <= 304 && h <= 540);
        Assert.Equal((2, 2), Faces.EncodedSize(Faces.Large, 3, 3));
    }

    [Fact]
    public void A_grid_fills_its_room()
    {
        Assert.Equal([new Box(0, 0, 800, 450)], Faces.GridBoxes(800, 450, 1));
        var r = Faces.GridBoxes(1200, 700, 4);
        Assert.Equal(r[0].Y, r[1].Y);
        Assert.Equal(r[2].Y, r[3].Y);
        Assert.True(Math.Abs(r[0].W - (1200 - Faces.Gap) / 2) < 1e-9);
        // Two in a wide room side by side; in a tall one, one above another.
        r = Faces.GridBoxes(1200, 500, 2);
        Assert.Equal(r[0].Y, r[1].Y);
        r = Faces.GridBoxes(500, 1000, 2);
        Assert.Equal(r[0].X, r[1].X);
        for (var n = 1; n <= 6; n++)
        {
            Assert.All(Faces.GridBoxes(1000, 600, n), b =>
                Assert.True(b.X >= 0 && b.Y >= 0 && b.Right <= 1000 + 1e-6 && b.Bottom <= 600 + 1e-6));
        }
    }

    [Fact]
    public void A_packet_lost_is_seen_by_its_number()
    {
        Assert.False(Faces.LostBetween(7, 8));
        Assert.True(Faces.LostBetween(7, 9));
        Assert.False(Faces.LostBetween(9, 7));
        Assert.False(Faces.LostBetween(65535, 0));
        Assert.True(Faces.LostBetween(65534, 1));
        Assert.False(Faces.LostBetween(5, 5));
    }

    /// <summary>
    /// The self-view sits on the lower right corner of the picture as drawn,
    /// a little in from its edges: the room it fills, or, shown whole, the
    /// picture inside its bars.
    /// </summary>
    [Fact]
    public void The_self_view_sits_on_the_picture_s_corner_also_when_it_is_shown_whole()
    {
        var room = new Box(0, 0, 900, 400);
        Assert.Equal((900 - 160 - 14.0, 400 - 90 - 14.0), Faces.SelfViewAt(room, 160, 90));
        // A 16:9 picture whole in a wider room: bars left and right, its corner inside them.
        var whole = Faces.Contained(16, 9, 900, 400);
        Assert.Equal(400, whole.H, 6);
        Assert.Equal((900 - whole.W) / 2, whole.X, 6);
        var (x, y) = Faces.SelfViewAt(whole, 160, 90);
        Assert.Equal(whole.Right - 160 - 14, x, 6);
        Assert.True(x + 160 < 900 - whole.X);
        // A tall picture whole: bars either side, the self-view within it.
        var tall = Faces.Contained(9, 16, 900, 400);
        (x, y) = Faces.SelfViewAt(tall, 60, 34);
        Assert.True(x >= tall.X && x + 60 <= tall.Right && y + 34 <= tall.Bottom);
    }

    [Fact]
    public void Each_voice_is_named_as_the_service_names_it()
    {
        var voices = CallVoiceByName.Of(JsonNode.Parse("""
            [{"voice": "0101010101010101", "name": "Ana", "contact": true, "picture": "C:\\p\\ana.png", "identity": "aa"},
             {"voice": "0202020202020202", "name": "Me", "you": true},
             {"voice": "", "name": "nobody"}]
            """));
        Assert.Equal(2, voices.Count);
        Assert.Equal("Ana", CallVoice.NameOf(voices, I("0101010101010101")));
        Assert.Equal("C:\\p\\ana.png", voices[I("0101010101010101")].Picture);
        Assert.True(voices[I("0101010101010101")].Contact);
        Assert.Equal("You, on another device", CallVoice.NameOf(voices, I("0202020202020202")));
        // One not named: its device was not found in a member's log, or not yet.
        Assert.Equal(CallVoice.Unnamed, CallVoice.NameOf(voices, I("0303030303030303")));
        Assert.Empty(CallVoiceByName.Of(null));
    }

    /// <summary>
    /// Two windows on a group's call, as the service joins them: each size
    /// asked of the sender is its own stream at its own size, a key picture
    /// asked for is made, the receiver decodes each size apart and asks a key
    /// picture as a size starts, and says the levels its layout asks.
    /// </summary>
    [SkippableFact]
    public async Task A_group_s_pictures_go_at_the_sizes_asked_and_come_back_each_apart()
    {
        Skip.IfNot(Vpx.Available, "no cardinal_vpx here (CARDINAL_VPX)");
        Id ana = I("0101010101010101"), bo = I("0202020202020202");
        CallVideo? other = null;
        var sizes = new List<(int Size, int Width)>();
        var keysAskedOf = new List<(Id, int)>();
        var levelsSaid = new List<(Id, int)>();
        await using var mine = new CallVideo((_, _) => Task.CompletedTask, () => new TestCamera(960, 540),
            group: new GroupSend((p, size, _) =>
            {
                lock (sizes)
                {
                    sizes.Add((size, p.Length));
                }
                other!.Heard(ana, size, p);
                return Task.CompletedTask;
            }, (_, _, _) => Task.CompletedTask, (_, _, _) => Task.CompletedTask));
        other = new CallVideo((_, _) => Task.CompletedTask, () => throw new InvalidOperationException("none"),
            group: new GroupSend((_, _, _) => Task.CompletedTask,
                (v, l, _) =>
                {
                    lock (levelsSaid)
                    {
                        levelsSaid.Add((v, l));
                    }
                    return Task.CompletedTask;
                },
                (v, s, _) =>
                {
                    lock (keysAskedOf)
                    {
                        keysAskedOf.Add((v, s));
                    }
                    return Task.CompletedTask;
                }));
        Assert.True(mine.Group);
        // The person said yes to seeing video.
        other.Showing = true;
        mine.Camera = true;
        // Nothing asked of it: nothing encoded.
        await Task.Delay(400);
        Assert.Equal(0, mine.Sent);
        mine.HeardAsked(true, false);
        var clock = Stopwatch.StartNew();
        while (other.ShownOf(ana).Small < 10 && clock.Elapsed < TimeSpan.FromSeconds(10))
        {
            await Task.Delay(50);
        }
        Assert.True(other.ShownOf(ana).Small >= 10, $"small shown {other.ShownOf(ana)}");
        Assert.Equal(0, mine.SentLarge);
        var small = other.TakePictures()[ana];
        Assert.Equal((320, 180), (small.Width, small.Height));
        // Large too, and a key picture of it asked for.
        mine.HeardAsked(true, true);
        clock.Restart();
        while (other.ShownOf(ana).Large < 10 && clock.Elapsed < TimeSpan.FromSeconds(10))
        {
            await Task.Delay(50);
        }
        Assert.True(other.ShownOf(ana).Large >= 10, $"large shown {other.ShownOf(ana)}");
        await Task.Delay(200);
        var large = other.TakePictures()[ana];
        Assert.Equal((960, 540), (large.Width, large.Height));
        mine.HeardKey(Faces.Large);
        clock.Restart();
        while (mine.KeysMade == 0 && clock.Elapsed < TimeSpan.FromSeconds(5))
        {
            await Task.Delay(50);
        }
        Assert.Equal(1, mine.KeysMade);
        // Each size that started was asked for a key picture.
        await Task.Delay(200);
        lock (keysAskedOf)
        {
            Assert.Contains((ana, Faces.Small), keysAskedOf);
            Assert.Contains((ana, Faces.Large), keysAskedOf);
        }
        // Told a receiver keeps a phone's shape, it still sends the whole
        // picture: the receiver cuts it to fill, or shows all of it.
        mine.HeardViewport(bo, 9, 16);
        clock.Restart();
        var seen = new List<(int, int)>();
        while (clock.Elapsed < TimeSpan.FromSeconds(3))
        {
            await Task.Delay(100);
            if (other.TakePictures().GetValueOrDefault(ana) is { } p)
            {
                seen.Add((p.Width, p.Height));
            }
        }
        Assert.NotEmpty(seen);
        Assert.All(seen, s => Assert.Equal((960, 540), s));
        // Its own corner shows what that receiver keeps: taller than wide.
        await Task.Delay(200);
        var own = mine.TakeMine();
        Assert.True(own is { } o && o.Width < o.Height, $"{own?.Width}x{own?.Height}");
        // The receiver's layout: Ana alone, large; said once, and none when she goes.
        var layout = other.Lay(1000, 600, Faces.Desktop, metered: false);
        Assert.Equal([(ana, Faces.Large)], layout.Levels());
        clock.Restart();
        while (clock.Elapsed < TimeSpan.FromSeconds(3))
        {
            lock (levelsSaid)
            {
                if (levelsSaid.Count > 0)
                {
                    break;
                }
            }
            await Task.Delay(50);
        }
        lock (levelsSaid)
        {
            Assert.Equal([(ana, Faces.Large)], levelsSaid);
        }
        Assert.Equal([(ana, Faces.Small)], other.Lay(1000, 600, Faces.Desktop, metered: true).Levels());
        mine.Camera = false;
        await other.DisposeAsync();
    }
}
