using System.Text.Json.Nodes;
using Cardinal.Core;
using Xunit;

namespace Cardinal.Core.Tests;

/// <summary>What is told of, decided as the Android app and the GTK window decide it.</summary>
public class NotifyTest
{
    private static readonly Telling Sam = new("who:s", "Sam", false, 0, "");
    private static readonly HashSet<string> None = [];

    private static Said Theirs(string id, string text, long time = 10) => new(id, false, text, time, null);

    [Fact]
    public void ANewMessageIsToldOfWithASoundAndOnce()
    {
        var talk = Sam with { Unread = 1 };
        var said = new List<Said> { new("a", true, "hi", 5, null), Theirs("b", "hello") };
        var d = Notify.Decide(talk, said, None, 0, false, false, null);
        Assert.Equal(NoticeKind.Show, d.Notice.Kind);
        Assert.True(d.Notice.Alert);
        Assert.Equal(("Sam", "hello"), (d.Notice.Shown!.Title, d.Notice.Shown.Body));
        Assert.Equal(["b"], d.Told);
        // Told of already: left alone.
        var again = Notify.Decide(talk, said, d.Told, 0, false, false, d.Notice.Shown.Key);
        Assert.Equal(NoticeKind.Leave, again.Notice.Kind);
    }

    [Fact]
    public void NothingIsToldOfOnesOwnInTheConversationOpenOrFromBefore()
    {
        var mine = Notify.Decide(Sam with { Unread = 0 }, [new("a", true, "hi", 5, null)], None, 0, false, false, null);
        Assert.Equal(NoticeKind.Withdraw, mine.Notice.Kind);
        var talk = Sam with { Unread = 1 };
        var open = Notify.Decide(talk, [Theirs("b", "hello")], None, 0, true, false, null);
        Assert.Equal(NoticeKind.Withdraw, open.Notice.Kind);
        Assert.Equal(["b"], open.Told);
        var priming = Notify.Decide(talk, [Theirs("b", "hello")], None, 0, false, true, null);
        Assert.Equal(NoticeKind.Leave, priming.Notice.Kind);
        // Written before telling began, arriving as a device catches up.
        var old = Notify.Decide(talk, [Theirs("b", "hello", time: 5)], None, 100, false, false, null);
        Assert.Equal(NoticeKind.Leave, old.Notice.Kind);
    }

    [Fact]
    public void SeveralAreCountedAGroupSaysWhoAndReadElsewhereFollowsQuietly()
    {
        var two = Notify.Decide(Sam with { Unread = 2 }, [Theirs("a", "one"), Theirs("b", "two")], None, 0, false, false, null);
        Assert.Equal("two\n2 new messages", two.Notice.Shown!.Body);
        var walk = new Telling("group:w", "Walk", true, 1, "");
        var g = Notify.Decide(walk, [new Said("c", false, "hi", 10, "Lea")], None, 0, false, false, null);
        Assert.Equal("Lea in Walk", g.Notice.Shown!.Title);
        // One of the two read on another device: what shows follows, without a sound.
        var one = Notify.Decide(Sam with { Unread = 1 }, [Theirs("a", "one"), Theirs("b", "two")], two.Told, 0, false, false,
            two.Notice.Shown.Key);
        Assert.Equal(NoticeKind.Show, one.Notice.Kind);
        Assert.False(one.Notice.Alert);
        Assert.Equal("two", one.Notice.Shown!.Body);
    }

    [Fact]
    public void AMessageWithNoWordsSaysWhatCameWithIt()
    {
        var picture = SaidByName.Of(JsonNode.Parse("""
            {"id": "a", "mine": false, "text": "", "attachments": [{"name": "p.jpg", "type": "image/jpeg"}, {"name": "b"}]}
            """)!);
        Assert.Equal("Sent a picture and 1 more", picture.Text);
    }

    private static (Ring, string)? Call(string id, string state) =>
        RingByName.Of(JsonNode.Parse($$"""{"id": "{{id}}", "who": "abc", "name": "Sam", "state": "{{state}}", "group": null}"""));

    [Fact]
    public void ACallUnansweredHereIsMissedUnlessTakenElsewhereOrDeclinedHere()
    {
        var (rang, _) = NotifyByName.MissedOrNot(null, Call("c1", "ringing"), null, null);
        Assert.Equal("who:abc", rang!.Conversation);
        Assert.Equal("Sam", NotifyByName.MissedOrNot(rang, null, null, null).Missed!.Name);
        Assert.Equal((null, null), NotifyByName.MissedOrNot(rang, Call("c1", "live"), null, null));
        Assert.Equal((null, null), NotifyByName.MissedOrNot(rang, null, "c1", null));
        foreach (var how in new[] { "answered_elsewhere", "declined_elsewhere" })
        {
            var ended = JsonNode.Parse($$"""{"id": "c1", "how": "{{how}}"}""");
            Assert.Equal((null, null), NotifyByName.MissedOrNot(rang, null, null, ended));
        }
        Assert.NotNull(NotifyByName.MissedOrNot(rang, null, null, JsonNode.Parse("""{"id": "c1", "how": "missed"}""")).Missed);
        // How another call ended says nothing of this one.
        Assert.NotNull(NotifyByName.MissedOrNot(rang, null, null, JsonNode.Parse("""{"id": "c0", "how": "answered_elsewhere"}""")).Missed);
    }

    [Fact]
    public void ACopyFromAnotherDeviceIsToldOfOnceByWhereAndItsStart()
    {
        var clip = JsonNode.Parse("""{"text": "first line\nsecond", "from": "Saint Joseph", "here": false}""");
        var news = NotifyByName.ClipIsNews(clip, null);
        Assert.Equal(("Saint Joseph", "first line\nsecond"), news);
        Assert.Equal(("Copied on Saint Joseph", "first line…"), Notify.ClipTold(news!.Value.From, news.Value.Text));
        Assert.Null(NotifyByName.ClipIsNews(clip, news));
        Assert.Null(NotifyByName.ClipIsNews(JsonNode.Parse("""{"text": "x", "from": "desk", "here": true}"""), null));
        Assert.Null(NotifyByName.ClipIsNews(JsonNode.Parse("""{"text": null}"""), null));
        Assert.Equal(81, Notify.ClipTold("a", new string('x', 100)).Body.Length);
    }

    [Fact]
    public void WhatWasToldOfIsKept()
    {
        var t = new Told();
        t.Primed["me"] = 5;
        t.Of[Told.Key("me", "who:s")] = ["a", "b"];
        var back = Told.Read(t.Write());
        Assert.Equal(5, back.Primed["me"]);
        Assert.Equal(new HashSet<string> { "a", "b" }, back.Of["me:who:s"]);
        Assert.Empty(Told.Read("not json").Primed);
    }
}

/// <summary>Notifications as a test sees them.</summary>
public sealed class ToastsSeen : IToasts
{
    public readonly Dictionary<string, (Shown Shown, bool Alert)> Up = [];
    public readonly List<string> Said = [];
    public Ring? Ring;
    public readonly List<Ring> Missed = [];

    public void Show(string conversation, Shown shown, bool alert)
    {
        Up[conversation] = (shown, alert);
        Said.Add($"{shown.Title}: {shown.Body}{(alert ? " (sound)" : "")}");
    }

    public void Withdraw(string conversation) => Up.Remove(conversation);

    public void Ringing(Ring ring) => Ring = ring;

    public void StopRinging() => Ring = null;

    void IToasts.Missed(Ring ring) => Missed.Add(ring);

    public readonly List<string> Copies = [];

    public void Copied(string title, string body) => Copies.Add($"{title}: {body}");

    public int Cleared;

    public void Clear()
    {
        Up.Clear();
        Cleared++;
    }
}
