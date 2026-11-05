using System.Text.Json.Nodes;
using Cardinal.Core;
using Xunit;

namespace Cardinal.Core.Tests;

/// <summary>The same words as every other client.</summary>
public class WordsTest
{
    [Fact]
    public void AMessageSaysWhatIsKnownOfIt()
    {
        Assert.Equal("Waiting for Ben", Words.State("waiting", "Ben"));
        Assert.Equal("Sent", Words.State("sent", "Ben"));
        Assert.Equal("Read", Words.State("read", "Ben"));
    }

    [Fact]
    public void NobodyIsToldATechnicalWord()
    {
        var hostsOnly = new Person("Ben", "1", false, true, 0, "");
        Assert.Equal("Through always-on devices only", hostsOnly.Standing);
        foreach (var word in new[] { "host", "key", "session", "token", "identity" })
        {
            Assert.DoesNotContain(word, hostsOnly.Standing, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(word, Words.CallsOff("Ben"), StringComparison.OrdinalIgnoreCase);
            foreach (var said in new[] { Words.NoMicrophone, Words.NoSpeakers, Words.QuietMicrophone })
            {
                Assert.DoesNotContain(word, said, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Fact]
    public void AFolderSaysWhatItIs()
    {
        Assert.Equal(("Files", "Your Cardinal folder, the same on every device you own"), new Place("mine").Heading(""));
        Assert.Equal(("People", "A folder for each person you know, shared with them"), new Place("category").Heading("People"));
        Assert.Equal(("Ana", "Shared with Ana: you both see what is here"), new Place("shared", "1", "Ana").Heading("People/Ana"));
        Assert.Equal(("trip", "Work/trip"), new Place("mine").Heading("Work/trip"));
    }

    [Fact]
    public void AQrCodeWaitsToBeAskedFor()
    {
        Assert.Equal("Show QR code", Words.QrButton(false));
        Assert.Equal("Hide QR code", Words.QrButton(true));
    }

    [Fact]
    public void Sizes()
    {
        Assert.Equal("12 bytes", Words.Size(12));
        Assert.Equal("2.4 MB", Words.Size(2_400_000));
        Assert.Equal("6.2 GB", Words.Size(6_203_355_136));
    }

    [Fact]
    public void ACallSaysWhereItStands()
    {
        Assert.Equal("Ringing", Words.CallLine("calling", 0));
        Assert.Equal("Is calling you", Words.CallLine("ringing", 0));
        Assert.Equal("1:15", Words.CallLine("live", 75));
    }

    [Fact]
    public void SyncSaysWhatIsGoingOn()
    {
        Assert.Equal("Up to date", Words.Sync(new JsonObject()));
        Assert.Equal("Saving your changes", Words.Sync(new JsonObject { ["pending_changes"] = true }));
        var fetching = new JsonObject { ["progress"] = new JsonObject { ["files_pending"] = 3L } };
        Assert.Equal("Fetching 3 files", Words.Sync(fetching));
    }

    [Fact]
    public void JitterPutsFramesInOrderAndGivesUpOnLostOnes()
    {
        var j = new Jitter();
        Assert.Single(j.Push(0, [0]));
        Assert.Empty(j.Push(2, [2]));
        Assert.Equal(2, j.Push(1, [1]).Count);
        Assert.Empty(j.Push(0, [0]));
        Assert.Empty(j.Push(4, [4]));
        Assert.Empty(j.Push(5, [5]));
        Assert.Empty(j.Push(6, [6]));
        var out7 = j.Push(7, [7]);
        Assert.Null(out7[0]);
        Assert.Equal(5, out7.Count);
    }

    [Fact]
    public void APersonSaysHowTheyAreReached()
    {
        var off = new Person("Ben", "1", true, true, 0, "");
        Assert.Equal("Not connected right now", off.Connection);
        Assert.Equal("Connected directly", (off with { Connected = true }).Connection);
        Assert.Equal("Connected through an always-on device", (off with { Connected = true, Relayed = true }).Connection);
        Assert.Equal("Trusted · Not connected right now", off.Header);
    }
}
