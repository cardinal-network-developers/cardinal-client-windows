using System.Text.Json.Nodes;
using Cardinal.Core;
using Xunit;

namespace Cardinal.Core.Tests;

/// <summary>Versions… and Recently deleted, in the GTK window's words.</summary>
public class FileHistoryTest
{
    [Fact]
    public void VersionsAreOfferedForFilesNotPeople()
    {
        var file = new FileEntry("a.txt", false, "");
        var folder = new FileEntry("trip", true, "");
        Assert.True(FileHistory.OffersVersions(file, new Place()));
        Assert.False(FileHistory.OffersVersions(folder, new Place()));
        Assert.True(FileHistory.OffersVersions(file, new Place("shared", Who: I("ab"), Name: "Bo")));
        Assert.False(FileHistory.OffersVersions(file, new Place("category")));
        Assert.True(FileHistory.OffersDeleted(new Place("shared")));
        Assert.False(FileHistory.OffersDeleted(new Place("category")));
    }

    [Fact]
    public void VersionsBySomeoneElseNameThem()
    {
        var v = new FileVersion(2, Device: "9f3c2a1b", By: "Bo", Size: 10);
        Assert.Equal("By Bo · 10 bytes", FileHistory.VersionLine(v));
        Assert.Equal("By someone else · 10 bytes", FileHistory.VersionLine(v with { By = "9f3c2a1b" }));
        Assert.Equal("From Laptop", FileHistory.VersionLine(new FileVersion(1, Device: "Laptop")));
        Assert.Equal("From one of your devices", FileHistory.VersionLine(new FileVersion(1, Device: "0123abcd")));
        var read = FileVersionByName.From(JsonNode.Parse("""{"version": 1, "device": "Laptop", "by": "Bo", "current": true}""")!);
        Assert.Equal("Bo", read.By);
        Assert.True(read.Current);
    }

    [Fact]
    public void VersionsAreTitledByWhenAndNow()
    {
        var now = DateTime.Now;
        var t = DateTimeOffset.Now.ToUnixTimeMilliseconds();
        Assert.Equal("Now", FileHistory.VersionTitle(new FileVersion(3, Current: true), now));
        Assert.Equal("Version 2", FileHistory.VersionTitle(new FileVersion(2), now));
        Assert.EndsWith(" · Now", FileHistory.VersionTitle(new FileVersion(3, Current: true, Time: t), now));
        Assert.Equal(Words.When(t, now), FileHistory.VersionTitle(new FileVersion(2, Time: t), now));
        var shown = FileHistory.Shown([new FileVersion(1), new FileVersion(3), new FileVersion(2)]);
        Assert.Equal([3L, 2L, 1L], shown.Select(v => v.Version));
    }

    [Fact]
    public void AnEarlierVersionOpensUnderItsOwnName()
    {
        var a = FileHistory.VersionFile("/c", "plan.txt", 1, "plan.txt");
        Assert.Equal("plan.txt", Path.GetFileName(a));
        Assert.StartsWith("/c", a);
        // another version, or another file of that name, is another file
        Assert.NotEqual(a, FileHistory.VersionFile("/c", "plan.txt", 2, "plan.txt"));
        Assert.NotEqual(a, FileHistory.VersionFile("/c", "trip/plan.txt", 1, "plan.txt"));
        Assert.Equal("x", Path.GetFileName(FileHistory.VersionFile("/c", "x", 1, "../../x")));
    }

    [Fact]
    public void RecentlyDeletedSaysWhenByWhomAndHowLarge()
    {
        var now = DateTime.Now;
        var mine = new DeletedFile(I("ab"), "a.txt", By: "Laptop", Mine: true, Size: 2048);
        Assert.Equal($"Deleted by you, on Laptop · {Words.Size(2048)}", FileHistory.DeletedLine(mine, now));
        var theirs = mine with { By = "Bo", Mine = false, Folder = true, Size = null };
        Assert.Equal("Deleted by Bo · Folder", FileHistory.DeletedLine(theirs, now));
        Assert.Equal("Deleted by someone else · Folder", FileHistory.DeletedLine(theirs with { By = "0123abcd" }, now));
        Assert.Equal("Deleted by you", FileHistory.DeletedLine(new DeletedFile(I("ab"), "a.txt", Mine: true, By: "0123abcd"), now));
        var t = DateTimeOffset.Now.ToUnixTimeMilliseconds();
        var timed = FileHistory.DeletedLine(theirs with { Time = t }, now);
        Assert.StartsWith($"Deleted {Words.When(t, now)} by Bo", timed);
        var read = DeletedFileByName.From(JsonNode.Parse("""{"id": "aa01", "name": "a.txt", "mine": true, "by": "Laptop", "size": 3, "time": 1}""")!);
        Assert.Equal(new DeletedFile(I("aa01"), "a.txt", false, 1, "Laptop", true, 3), read);
    }

    [Fact]
    public void TwoDeletedOfOneNameNeedAnId()
    {
        var one = new DeletedFile(I("aa"), "a.txt");
        var other = new DeletedFile(I("bb"), "b.txt");
        Assert.False(FileHistory.NeedsId([one, other], "a.txt"));
        Assert.True(FileHistory.NeedsId([one, other, one with { Id = I("cc") }], "a.txt"));
    }

    [Fact]
    public void ARestoreBesideAnotherOfItsNameSaysWhere()
    {
        Assert.Equal("Restored a.txt", FileHistory.UndeletedNote("a.txt", "trip/a.txt"));
        Assert.Equal("Restored as a (2).txt", FileHistory.UndeletedNote("a.txt", "a (2).txt"));
        Assert.Equal("Restored as a (2).txt", FileHistory.UndeletedNote("a.txt", "People/Bo/a (2).txt"));
        Assert.Equal("Restored a.txt", FileHistory.UndeletedNote("a.txt", null));
        Assert.Equal("What was deleted from your files", FileHistory.DeletedFrom(""));
        Assert.Equal("What was deleted from Bo", FileHistory.DeletedFrom("People/Bo"));
    }
}
