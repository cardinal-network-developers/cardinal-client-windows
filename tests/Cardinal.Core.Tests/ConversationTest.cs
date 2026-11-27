using Xunit;

namespace Cardinal.Core.Tests;

/// <summary>How a conversation is laid out: days, runs, and what is heard of each message.</summary>
public class ConversationTest
{
    private static long At(int day, int hour, int minute) =>
        new DateTimeOffset(new DateTime(2026, 11, day, hour, minute, 0, DateTimeKind.Local)).ToUnixTimeMilliseconds();

    private static Message M(string id, bool mine, long at, string? state = null) =>
        new Message(I(id), mine, id, at, state, state == null ? "" : Words.State(state, "Sam")) { Sender = mine ? "You" : "Sam" };

    [Fact]
    public void RunsAndDaysAreLaidOut()
    {
        var now = new DateTime(2026, 11, 24, 12, 0, 0, DateTimeKind.Local);
        var laid = Message.Laid(
        [
            M("a", false, At(23, 10, 0)),
            M("b", false, At(23, 10, 3)),
            M("c", false, At(23, 10, 9)),
            M("d", true, At(23, 10, 10), "read"),
            M("e", true, At(24, 9, 0), "sent"),
        ], now);
        Assert.Equal(["Yesterday", "", "", "", "Today"], laid.Select(m => m.DayBefore));
        // Within five minutes of each other, from one sender: a run, with its time at its end.
        Assert.Equal([true, false, true, true, true], laid.Select(m => m.StartsRun));
        Assert.Equal([false, true, true, true, true], laid.Select(m => m.EndsRun));
    }

    [Fact]
    public void ACardBreaksARun()
    {
        var now = new DateTime(2026, 11, 24, 12, 0, 0, DateTimeKind.Local);
        var card = HostCard.AsMessage(new HostCard("aa", "Sam", false, At(24, 10, 1), CardState.Declined, true), now);
        var laid = Message.Laid([M("a", false, At(24, 10, 0)), card, M("b", false, At(24, 10, 2))], now);
        Assert.Equal([true, true, true], laid.Select(m => m.EndsRun));
    }

    [Fact]
    public void StatusIsAnIconWithANameAndWaitingIsInWords()
    {
        var read = M("x", true, At(24, 10, 0), "read");
        Assert.Equal("Read", read.StatusName);
        Assert.Equal("", read.StatusWords);
        Assert.NotEqual("", read.StatusGlyph);
        var waiting = M("y", true, At(24, 10, 0), "waiting");
        Assert.Equal("Waiting for Sam", waiting.StatusName);
        Assert.Equal("Waiting for Sam", waiting.StatusWords);
        Assert.EndsWith(": y. Waiting for Sam.", waiting.ToString());
        Assert.Equal("", M("z", false, At(24, 10, 0)).StatusGlyph);
    }

    [Fact]
    public void TimesAreShort()
    {
        var now = new DateTime(2026, 11, 24, 12, 0, 0, DateTimeKind.Local);
        Assert.Equal("Yesterday", Words.Short(At(23, 10, 0), now));
        Assert.Equal(Words.Clock(At(24, 10, 0)), Words.Short(At(24, 10, 0), now));
        Assert.DoesNotContain(":", Words.Short(At(20, 10, 0), now));
        Assert.Equal("Today", Words.Day(At(24, 1, 0), now));
    }

    [Fact]
    public void AvatarColoursComeFromTheIdAlone()
    {
        // The first four bytes, big-endian, mod 8: 0x00000003 is the fourth colour, 0xffffffff the eighth.
        Assert.Equal(3, Words.HueOf("00000003aa"));
        Assert.Equal(7, Words.HueOf("ffffffff"));
        Assert.Equal(Words.HueOf("abcdef0123"), Words.HueOf("ABCDEF0123"));
        Assert.InRange(Words.HueOf("Sam"), 0, 7);
        Assert.Equal(8, Words.Palette.Length);
    }

    [Fact]
    public void ErrorsAreSentences()
    {
        Assert.Equal("That does not match; check what you wrote down.", Words.AsSentence("that does not match; check what you wrote down"));
        Assert.Equal("This isn't a Cardinal invitation. Ask them to send it again.", Words.InvitationTrouble("that is not an invitation"));
    }
}
