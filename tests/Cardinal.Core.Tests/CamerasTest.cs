using System.Diagnostics;
using System.Text.Json.Nodes;
using Cardinal.Core;
using Xunit;

namespace Cardinal.Core.Tests;

/// <summary>
/// Whose camera is on (basics/video.md, "Cameras"): nobody is asked until
/// someone's camera comes on, nobody whose own camera is on is asked, and a
/// camera going off ends the question. A service that does not say asks as
/// before.
/// </summary>
public class CamerasTest
{
    private static Dictionary<Id, CallVoice> Voices(string json) => CallVoiceByName.Of(JsonNode.Parse(json));

    [Fact]
    public void The_call_and_each_voice_say_whose_camera_is_on()
    {
        Assert.True(CamerasByName.Of(JsonNode.Parse("""{"camera": true}""")!["camera"]));
        Assert.False(CamerasByName.Of(JsonNode.Parse("""{"camera": false}""")!["camera"]));
        Assert.Null(CamerasByName.Of(JsonNode.Parse("{}")!["camera"]));
        var v = Voices("""[{"voice": "aa", "name": "Ana", "camera": true}, {"voice": "bb", "name": "Bo"}]""");
        Assert.True(v[I("aa")].Camera);
        Assert.Null(v[I("bb")].Camera);
    }

    [Fact]
    public void Between_two_nobody_is_asked_until_their_camera_comes_on()
    {
        var none = new Dictionary<Id, CallVoice>();
        // At the start of a call, cameras off: nothing asks.
        Assert.Equal("", Cameras.Line(false, false, false, "Ana", false, none, []));
        // Her camera comes on: asked.
        Assert.Equal("Ana is sharing video. Show?", Cameras.Line(false, false, false, "Ana", true, none, []));
        // His own camera on: not asked, and shown by itself.
        Assert.Equal("", Cameras.Line(false, false, true, "Ana", true, none, []));
        Assert.True(Cameras.ShowsItself(true, true, false, false));
        // Shown, or hidden by hand since his camera came on: neither asks nor shows.
        Assert.Equal("", Cameras.Line(false, true, false, "Ana", true, none, []));
        Assert.False(Cameras.ShowsItself(true, true, false, true));
        Assert.False(Cameras.ShowsItself(true, false, false, false));
        // Her camera off again: the question ends, and her picture goes.
        Assert.Equal("", Cameras.Line(false, false, false, "Ana", false, none, []));
        Assert.True(Cameras.Off(false));
        Assert.False(Cameras.Off(null));
        Assert.False(Cameras.Off(true));
    }

    [Fact]
    public void A_service_that_does_not_say_asks_as_before()
    {
        var none = new Dictionary<Id, CallVoice>();
        Assert.False(Cameras.Known(false, null, none));
        Assert.Equal("Video from Ana is hidden. Show?", Cameras.Line(false, false, false, "Ana", null, none, []));
        Assert.Equal("Video from Ana is hidden. Show?", Cameras.Line(false, false, true, "Ana", null, none, []));
        Assert.False(Cameras.ShowsItself(false, true, false, false));
        var old = Voices("""[{"voice": "aa", "name": "Ana"}]""");
        Assert.False(Cameras.Known(true, null, old));
        Assert.Equal(Words.GroupVideoNotShown, Cameras.Line(true, false, false, "Family", null, old, []));
        Assert.Equal("Ana is sharing video. Show?", Cameras.Line(true, false, false, "Family", null, old, ["Ana"]));
    }

    [Fact]
    public void In_a_group_each_voice_says_its_camera()
    {
        var off = Voices("""[{"voice": "aa", "name": "Ana", "camera": false}, {"voice": "bb", "name": "Bo", "camera": false}]""");
        Assert.True(Cameras.Known(true, null, off));
        Assert.Equal("", Cameras.Line(true, false, false, "Family", null, off, []));
        // With nobody heard yet, nothing asks either.
        Assert.Equal("", Cameras.Line(true, false, false, "Family", null, new Dictionary<Id, CallVoice>(), []));
        var on = Voices("""[{"voice": "aa", "name": "Ana", "camera": true}, {"voice": "bb", "name": "Bo", "camera": false}, {"voice": "cc", "name": "Me", "you": true, "camera": true}]""");
        Assert.Equal(["Ana"], Cameras.On(true, "Family", null, on));
        Assert.Equal("Ana is sharing video. Show?", Cameras.Line(true, false, false, "Family", null, on, []));
        Assert.Equal("", Cameras.Line(true, false, true, "Family", null, on, []));
    }

    [Fact]
    public void The_camera_word_is_frame_7()
    {
        Assert.Equal("{0: 7, 1: 1}", Value.Decode(CallLineByName.CameraFrame(true).Encode()).Render());
        Assert.Equal("{0: 7, 1: 0}", Value.Decode(CallLineByName.CameraFrame(false).Encode()).Render());
    }

    [Fact]
    public async Task The_window_says_its_camera_as_it_opens_and_as_it_changes()
    {
        var said = new List<bool>();
        await using var video = new CallVideo((_, _) => Task.CompletedTask, () => new TestCamera(),
            sayCamera: (on, _) =>
            {
                lock (said)
                {
                    said.Add(on);
                }
                return Task.CompletedTask;
            });
        async Task Until(int n)
        {
            var clock = Stopwatch.StartNew();
            while (video.CameraWords < n && clock.Elapsed < TimeSpan.FromSeconds(5))
            {
                await Task.Delay(20);
            }
        }
        await Until(1);
        video.Camera = true;
        await Until(2);
        video.Camera = false;
        await Until(3);
        await Task.Delay(300);
        lock (said)
        {
            Assert.Equal([false, true, false], said);
        }
    }

    [Fact]
    public async Task A_camera_that_cannot_open_is_said_off_again()
    {
        var said = new List<bool>();
        await using var video = new CallVideo((_, _) => Task.CompletedTask, () => throw new InvalidOperationException("none"),
            sayCamera: (on, _) =>
            {
                lock (said)
                {
                    said.Add(on);
                }
                return Task.CompletedTask;
            });
        var clock = Stopwatch.StartNew();
        while (video.CameraWords < 1 && clock.Elapsed < TimeSpan.FromSeconds(5))
        {
            await Task.Delay(20);
        }
        video.Camera = true;
        while (video.CameraWords < 3 && clock.Elapsed < TimeSpan.FromSeconds(5))
        {
            await Task.Delay(20);
        }
        lock (said)
        {
            Assert.Equal([false, true, false], said);
        }
        Assert.False(video.Camera);
    }
}
