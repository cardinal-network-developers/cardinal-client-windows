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
        var hostsOnly = new Person("Ben", I("1"), false, true, 0, "");
        Assert.Equal("Through always-on devices only", hostsOnly.Standing);
        foreach (var word in new[] { "host", "key", "session", "token", "identity" })
        {
            Assert.DoesNotContain(word, hostsOnly.Standing, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(word, Words.CallsOff("Ben"), StringComparison.OrdinalIgnoreCase);
            var group = new[]
            {
                Words.People(3), Words.OnTheCall(3), Words.CallButton(true), Words.EndButton(true), Words.NoThanks,
                Words.Offered("Ana", "Garden"), Words.WouldLikeYouToMeet("Ana", "Ben"),
                Words.IntroducedWhoSaidYes("Ana", "Ben"),
            };
            foreach (var said in new[] { Words.NoMicrophone, Words.NoSpeakers, Words.QuietMicrophone }.Concat(group))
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
        Assert.Equal(("Ana", "Shared with Ana: you both see what is here"), new Place("shared", I("1"), "Ana").Heading("People/Ana"));
        Assert.Equal(("Groups", "A folder for each group you're in"), new Place("category").Heading("Groups"));
        var family = new Place("shared", Name: "Family", Group: I("ab12"));
        Assert.Equal(("Family", "Shared with everyone in Family"), family.Heading("Groups/Family"));
        Assert.Equal(("Trip", "Shared with everyone in Family"), family.Heading("Groups/Family/Trip"));
        Assert.Equal("everyone in Family", family.With);
        Assert.Equal("Ana", new Place("shared", I("1"), "Ana").With);
        Assert.Null(new Place("mine").With);
        var folder = new FileEntry("Family", true, "", Group: I("ab12"));
        Assert.False(folder.Handled);
        Assert.Equal("Family, group's folder", folder.ToString());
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
        Assert.Equal("Up to date", WordsByName.Sync(new JsonObject()));
        Assert.Equal("Saving your changes", WordsByName.Sync(new JsonObject { ["pending_changes"] = true }));
        var fetching = new JsonObject { ["progress"] = new JsonObject { ["files_pending"] = 3L } };
        Assert.Equal("Fetching 3 files", WordsByName.Sync(fetching));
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
        var off = new Person("Ben", I("1"), true, true, 0, "");
        Assert.Equal("Not connected right now", off.Connection);
        Assert.Equal("Connected directly", (off with { Connected = true }).Connection);
        Assert.Equal("Connected through an always-on device", (off with { Connected = true, Relayed = true }).Connection);
        Assert.Equal("Not connected", off.Header);
        Assert.Equal("Online", (off with { Connected = true }).Header);
    }

    [Fact]
    public void AGroupSaysHowManyAreInIt()
    {
        var g = GroupByName.From(JsonNode.Parse("""
            {"group": "ab", "name": "Garden", "members": 3, "admin": false, "introductions": true, "unread": 2,
             "last": {"mine": false, "from": "Ana", "text": "hello", "time": 5}}
            """)!);
        Assert.Equal("3 people", g.Header);
        Assert.Equal("3 people", g.InIt);
        Assert.Equal("", new Person("Ben", I("1"), true, true, 0, "").InIt);
        Assert.Equal("Ana: hello", g.Preview);
        Assert.Equal("group", g.Key);
        Assert.Equal("1 person", Words.People(1));
        var mine = GroupByName.From(JsonNode.Parse("""{"group": "ab", "name": "G", "members": 2, "last": {"mine": true, "text": "hi"}}""")!);
        Assert.Equal("You: hi", mine.Preview);
        var none = GroupByName.From(JsonNode.Parse("""{"group": "ab", "name": "G", "members": 2, "last": null}""")!);
        Assert.Equal("No messages yet", none.Preview);
    }

    [Fact]
    public void FilesWithTwoVersionsAreSaidOnce()
    {
        Assert.Equal("", Words.TwoVersions(0));
        Assert.StartsWith("One file has two versions.", Words.TwoVersions(1));
        Assert.StartsWith("3 files have two versions.", Words.TwoVersions(3));
    }

    [Fact]
    public void WhatThisPersonCallsSomeoneAndTheNameTheyGaveThemselves()
    {
        Person Of(string json) => PersonByName.From(JsonNode.Parse(json)!);
        var given = Of("""{"name": "Samuel", "id": "1", "own": true, "suggested": "Sam", "picture": "C:\\p\\s.jpg"}""");
        Assert.Equal("Their name: Sam", given.TheirNameLine);
        Assert.True(given.CanClearName);
        Assert.Equal("C:\\p\\s.jpg", given.PictureFile);
        var same = Of("""{"name": "Sam", "id": "1", "own": true, "suggested": "Sam"}""");
        Assert.Null(same.TheirNameLine);
        Assert.Null(same.PictureFile);
        var theirs = Of("""{"name": "Sam", "id": "1", "own": false, "suggested": "Sam"}""");
        Assert.Equal("This is the name they gave themselves.", theirs.TheirNameLine);
        Assert.False(theirs.CanClearName);
        // A service from before D71 says neither: the name is taken as given here.
        var old = Of("""{"name": "Sam", "id": "1"}""");
        Assert.Null(old.TheirNameLine);
        var d = DeviceByName.From(JsonNode.Parse("""{"name": "Desk", "key": "ab12", "this": true}""")!);
        Assert.Equal((I("ab12"), true), (d.Key, d.This));
        Assert.Equal("", d.Unreadable);
    }

    [Fact]
    public void ADeviceThisOneCannotReadIsSaidAsTheServiceSaysIt()
    {
        const string says = "alpha speaks a Cardinal this one (0.1.19) cannot read: it runs another release. " +
            "Update the older of the two to sync.";
        var d = DeviceByName.From(JsonNode.Parse($$"""
            {"name": "alpha", "key": "ab12", "unreadable": {"says": "{{says}}", "theirs": true, "retry_in_s": 30} }
            """)!);
        Assert.Equal(says, d.Unreadable);
        Assert.Equal(says, WordsByName.Unreadable(JsonNode.Parse($$"""{"unreadable": "{{says}}"}""")!["unreadable"]));
        // Cleared once they sync, or a service before 0.1.19: nothing said.
        Assert.Equal("", WordsByName.Unreadable(null));
        Assert.Equal("", WordsByName.Unreadable(JsonNode.Parse("""{"unreadable": {}}""")!["unreadable"]));
    }

    [Fact]
    public void ALongMessageIsPreviewedOnOneLineAndReadAsWhoSaidWhat()
    {
        var p = PersonByName.From(JsonNode.Parse("""
            {"name": "Sam", "id": "1", "trusted": true, "unread": 1,
             "last": {"mine": false, "text": "one\ntwo\r\n\nthree", "time": 5}}
            """)!);
        Assert.Equal("one two three", p.Preview);
        Assert.Equal("Sam, 1 unread: one two three", p.ToString());
        Assert.Equal("1 unread", p.UnreadName);
        var m = new Message(I("m"), true, "hi", null, "read", "Read");
        Assert.Equal("You: hi. Read.", m.ToString());
        Assert.Equal("Sam: hi.", (m with { Mine = false, Sender = "Sam" }).ToString());
        var at = new DateTimeOffset(2026, 11, 24, 10, 42, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();
        var clock = Words.Clock(at);
        Assert.Equal($"Sam, {clock}: hi.", new Message(I("m"), false, "hi", at, null, "") { Sender = "Sam" }.ToString());
    }

    [Fact]
    public void PeopleAndGroupsAreListedMostRecentFirst()
    {
        var people = new Talk[] { new Person("Ana", I("1"), true, true, 0, "", Time: 30), new Person("Ben", I("2"), true, true, 0, "") };
        var groups = new Talk[] { new Group("Garden", I("g"), 3, false, true, 0, "", 40), new Group("Choir", I("h"), 3, false, true, 0, "", 20) };
        Assert.Equal(["Garden", "Ana", "Choir", "Ben"], Talk.Merged(people, groups, 100).Select(t => t.Name));
        // A clock ahead counts as now, as the service counts it: the earlier of two at now stays first.
        var ahead = new Talk[] { new Group("Garden", I("g"), 3, false, true, 0, "", 900) };
        Assert.Equal(["Ana", "Garden", "Ben"], Talk.Merged(people, ahead, 30).Select(t => t.Name));
    }

    [Fact]
    public void WhatWaitsForAnAnswerSaysWhat()
    {
        var offer = AskingByName.Offer(JsonNode.Parse("""{"group": "ab", "name": "Garden", "from": "Carol", "members": 3}""")!);
        Assert.Equal("Carol added you to Garden.", offer.Text);
        Assert.Equal("Join", offer.Yes);
        Assert.Equal("No thanks", Words.NoThanks);
        // More info on it: who, how many, what joining shows; an introduction has none.
        Assert.Equal("The invitation to Garden", offer.MoreTitle);
        Assert.Equal(["Carol added you to Garden.", "3 people are in it.",
            "If you join, the people in it can see your name and what you send to the group. You can leave whenever you like."],
            offer.MoreInfo);
        var meet = AskingByName.Introduction(JsonNode.Parse("""{"id": "1", "from": "Carol", "name": "Ana", "note": "you both garden", "group": null, "kind": "meet"}""")!);
        Assert.Equal("Carol would like you to meet Ana.", meet.Text);
        Assert.Equal("Meet", meet.Yes);
        Assert.Equal("you both garden", meet.Note);
        Assert.False(meet.HasMoreInfo);
        var met = AskingByName.Introduction(JsonNode.Parse("""{"id": "2", "from": "Carol", "name": "Ben", "note": null, "group": null, "kind": "introduced"}""")!);
        Assert.Equal("Carol introduced you to Ben, who said yes.", met.Text);
        Assert.Equal("Connect", met.Yes);
    }

    [Fact]
    public void AGroupAsksBeforeItIsShownWhereTheAlwaysOnDeviceIs()
    {
        var asks = AskingByName.Offer(JsonNode.Parse("""
            {"group": "ab12", "name": "Club", "from": "Ana", "members": 3, "public": true,
             "reach": {"shared": false, "ask": true, "who": ["Bo", "Dee"], "what": ["203.0.113.9:7171"], "added": []}}
            """)!);
        Assert.Equal("Ana added you to Club.", asks.Text);
        Assert.Equal("Anyone can read what is written in Club, not only the people in it.", asks.Public);
        Assert.Equal(
            "You have not connected with Bo, Dee. If you share your always-on device with this group, "
            + "they and anyone added later can see its address, 203.0.113.9:7171.",
            asks.Question);
        Assert.Equal(["Join and share it", "Join without sharing it", "No thanks"], asks.Answers.Select(a => a.Words));
        Assert.Equal(["group-join", "group-join", "group-decline"], asks.Answers.Select(a => a.Cmd));
        Assert.True(((Cardinal.Core.Typed.Asks.GroupJoin)asks.Answers[0].Requests[0]).Reach);
        Assert.False(((Cardinal.Core.Typed.Asks.GroupJoin)asks.Answers[1].Requests[0]).Reach);
        Assert.True(asks.Answers[0].Suggested);

        // Where the service does not say to ask, nothing is asked, and joining says nothing of it.
        var plain = AskingByName.Offer(JsonNode.Parse("""
            {"group": "ab12", "name": "Club", "from": "Ana", "public": false,
             "reach": {"shared": false, "ask": false, "who": ["Bo"], "what": [], "added": []}}
            """)!);
        Assert.Equal("", plain.Question);
        Assert.Equal("", plain.Public);
        Assert.Equal(["Join", "No thanks"], plain.Answers.Select(a => a.Words));
        Assert.Null(((Cardinal.Core.Typed.Asks.GroupJoin)plain.Answers[0].Requests[0]).Reach);
        // An older service says nothing of any of it.
        var old = AskingByName.Offer(JsonNode.Parse("""{"group": "ab12", "name": "Club", "from": "Ana"}""")!);
        Assert.Equal(plain, old);

        var choir = GroupByName.From(JsonNode.Parse("""
            {"group": "cd34", "name": "Choir", "members": 3, "public": true,
             "reach": {"shared": true, "ask": false, "who": ["Cy"], "what": ["203.0.113.9:7171"], "added": ["Cy"]}}
            """)!);
        Assert.True(choir.Reach.Shared);
        Assert.Equal("Anyone can read what is written in Choir, not only the people in it.", choir.PublicLine);
        var told = Asking.Added(choir);
        Assert.Equal("added", told.Kind);
        Assert.Equal(
            "Cy was added to Choir, and you are not connected with them. They can see your always-on device's address.",
            told.Text);
        // Each one is said, and one answer covers them.
        var two = Asking.Added(choir with { Told = choir.Reach with { Added = ["Cy", "Dee"] } });
        Assert.Equal(
            "Cy was added to Choir, and you are not connected with them. They can see your always-on device's address.\n"
            + "Dee was added to Choir, and you are not connected with them. They can see your always-on device's address.",
            two.Text);
        Assert.Equal(2, two.Answers.Count);
        // The choice in About the group is there only with an always-on device to share.
        Assert.True(choir.CanShare);
        Assert.False((choir with { Told = choir.Reach with { What = [] } }).CanShare);
        Assert.False(GroupByName.From(JsonNode.Parse("""{"group": "cd34", "name": "Choir", "members": 3}""")!).CanShare);
        Assert.Equal("Left the group: Ben, Cy", Words.LeftTheGroup(["Ben", "Cy"]));
        Assert.Equal(["Keep sharing it", "Stop sharing it"], told.Answers.Select(a => a.Words));
        Assert.True(((Cardinal.Core.Typed.Asks.GroupReach)told.Answers[0].Requests[0]).Share);
        Assert.False(((Cardinal.Core.Typed.Asks.GroupReach)told.Answers[1].Requests[0]).Share);
        Assert.Equal("Share my always-on device with this group", Words.ShareHere);
        // What the service said again is the same, so that nothing is drawn again for it.
        Assert.Equal(choir, GroupByName.From(JsonNode.Parse("""
            {"group": "cd34", "name": "Choir", "members": 3, "public": true,
             "reach": {"shared": true, "ask": false, "who": ["Cy"], "what": ["203.0.113.9:7171"], "added": ["Cy"]}}
            """)!));
        Assert.Equal("", new Person("Ben", I("1"), true, true, 0, "").PublicLine);

        // A group anyone can read asks where everyone in it is known, too: nobody is named.
        Assert.Equal(
            "If you share your always-on device with this group, the people in it and anyone added later can "
            + "see its address, 203.0.113.9:7171.",
            Words.NotConnected([], ["203.0.113.9:7171"]));
        // A yes that waits for the always-on device says so, and is still a yes.
        var waits = GroupByName.From(JsonNode.Parse("""
            {"group": "cd34", "name": "Choir", "members": 3,
             "reach": {"shared": false, "ask": false, "who": [], "what": [], "added": [], "waiting": true}}
            """)!);
        Assert.Equal(
            "Your always-on device cannot be reached right now. It will be shared with Choir when it can.",
            waits.WaitingLine);
        Assert.True(waits.SaidYes && waits.ShowsSharing && !waits.CanShare);
        Assert.Equal("", choir.WaitingLine);
        Assert.True(choir.SaidYes && choir.ShowsSharing);
        Assert.NotEqual(waits.Reach, waits.Reach with { Waiting = false });

        // Refusing someone answers with the groups where they still see it: asked once, then.
        var still = AskingByName.StillSees("Cy", I("1"), JsonNode.Parse("""
            {"ok": true, "reach": [{"group": "cd34", "name": "Choir", "what": ["203.0.113.9:7171"]},
                                   {"group": "ef56", "name": "Club", "what": ["203.0.113.9:7171"]}]}
            """)!)!;
        Assert.Equal("refused", still.Kind);
        Assert.Equal("Cy is in Choir, Club and can still see your always-on device's address there.", still.Text);
        Assert.Equal(["Stop sharing it there", "Keep sharing it"], still.Answers.Select(a => a.Words));
        var stops = still.Answers[0].Requests.Cast<Cardinal.Core.Typed.Asks.GroupReach>().ToList();
        // The groups go as the ids the service gave, and nothing else.
        Assert.Equal(["cd34", "ef56"], stops.Select(r => Interface.Hex(((Cardinal.Core.Typed.Ref.Id)r.Group!).Bytes)));
        Assert.All(still.Answers[0].Requests, r => Assert.IsType<Value.Bytes>(((Value.Record)Value.Decode(
            Cardinal.Core.Typed.Wire.EncodeRequest(r)))[Interface.Request("group-reach")!.Arg("group")!.N]));
        Assert.All(stops, r => Assert.False(r.Share));
        Assert.All(still.Answers[0].Requests, r => Assert.Equal("group-reach", r.WireName));
        // Keep sharing it sends nothing.
        Assert.Empty(still.Answers[1].Requests);
        Assert.Equal("", still.Answers[1].Cmd);
        Assert.Null(AskingByName.StillSees("Cy", I("1"), JsonNode.Parse("""{"ok": true}""")!));
        Assert.Null(AskingByName.StillSees("Cy", I("1"), JsonNode.Parse("""{"ok": true, "reach": []}""")!));

        // An always-on device that is new is asked about once.
        var now = NewDeviceByName.Listed(JsonNode.Parse("""{"hosts": [{"name": "nuc", "addresses": [], "key": "k1"}]}""")!);
        Assert.Equal([("nuc", I("k1"))], now);
        Assert.Empty(NewDevice.New(null, now));
        Assert.Equal(now, NewDevice.New(new HashSet<string>(), now));
        Assert.Empty(NewDevice.New(new HashSet<string> { I("k1").Hex }, now));
        Assert.Empty(NewDeviceByName.Listed(JsonNode.Parse("{}")!));
        Assert.Equal("Share nuc with your groups?", new NewDevice("nuc", I("k1"), []).Asks);

        // Deletions and choices between two versions are undone, and said apart.
        Assert.Equal(
            "1 change in your Cardinal folder could not be saved. It is still on this device. 2 deletions or "
            + "choices between two versions could not be saved, and are undone: those files are as they were.",
            WordsByName.NotSaved(JsonNode.Parse("""{"not_saved": 3, "not_saved_undone": 2}""")!));
        Assert.Equal(
            "1 deletion or choice between two versions could not be saved, and is undone: that file is as it was.",
            WordsByName.NotSaved(JsonNode.Parse("""{"not_saved": 1, "not_saved_undone": 1}""")!));
        // What each device that does not count as a copy is doing, under how many count.
        var copies = JsonNode.Parse("""
            {"copies": {"count": 1, "holders": [
              {"name": "laptop", "state": "passed"}, {"name": "nuc", "state": "copying"},
              {"name": "phone", "state": "missing"}, {"name": "old", "state": "unconfirmed", "missed": 3},
              {"name": "quiet", "state": "unconfirmed"}, {"name": "napping", "state": "passed", "missed": 2},
              {"name": "away", "state": "stale"}, {"name": "new", "state": "unchecked"}]}}
            """)!;
        Assert.Equal(
            ["nuc: still copying", "phone: missing pieces",
             "old: did not answer its last 3 checks, so it is not counted for now",
             "quiet: has not answered lately, so it is not counted for now"],
            WordsByName.Holders(copies));
        Assert.Equal(
            "Your files older than an hour are on one device\nnuc: still copying\nphone: missing pieces\n"
            + "old: did not answer its last 3 checks, so it is not counted for now\n"
            + "quiet: has not answered lately, so it is not counted for now",
            WordsByName.Copies(copies));
        Assert.Equal("No copies of your files have been checked yet", WordsByName.Copies(JsonNode.Parse("{}")!));

        // The power a device being added joins at, said on it before it signs.
        Assert.Equal("This device will be able to manage your other devices: add and remove them.",
            WordsByName.JoinsAs(JsonNode.Parse("\"admin\"")));
        Assert.Equal("This device will join as one of your devices. It will not manage your others.",
            WordsByName.JoinsAs(JsonNode.Parse("\"device\"")));
        Assert.Equal("", WordsByName.JoinsAs(null));

        // Changes that could not be saved.
        Assert.Equal("", WordsByName.NotSaved(JsonNode.Parse("{}")!));
        Assert.Equal("", WordsByName.NotSaved(JsonNode.Parse("""{"not_saved": 0}""")!));
        Assert.Equal(
            "3 changes in your Cardinal folder could not be saved. They are still on this device.",
            WordsByName.NotSaved(JsonNode.Parse("""{"not_saved": 3}""")!));
        Assert.Equal(
            "1 change in your Cardinal folder could not be saved. It is still on this device.",
            WordsByName.NotSaved(JsonNode.Parse("""{"not_saved": 1}""")!));

        var said = new[]
        {
            asks.Question, asks.Public, told.Text, Words.JoinSharing, Words.JoinNotSharing, Words.KeepSharing,
            Words.StopSharing, Words.ShareHere, Words.OldData, Words.LaterData, Words.OtherData, Words.StartAgain,
            Words.StartAgainYes, Words.LeftTheGroup(["Ben"]), waits.WaitingLine, still.Text, Words.StopSharingThere,
            Words.ShareWithYourGroups("nuc"), Words.NewDeviceSeen, Words.Share, Words.NotNow, Words.UnreadableData,
            Words.AlreadyRunning, WordsByName.NotSaved(JsonNode.Parse("""{"not_saved": 3}""")!),
            Words.StartAgainAsks(new Store("other", "earlier", "", true, 3, 2_400_000, 2)),
        };
        foreach (var word in new[] { "host", "key", "session", "token", "identity", "space", "object" })
        {
            Assert.All(said, s => Assert.DoesNotContain(word, s, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void DataFromAnotherVersionIsRefusedInWords()
    {
        var earlier = StoreByName.From(JsonNode.Parse("""
            {"store": "other", "written_by": "earlier", "refusal": "The Cardinal data in /x was written by an earlier version of Cardinal, and this version cannot read it.",
             "holds": {"identity": true, "spaces": 3, "objects": 12, "bytes": 2400000, "unsaved": 1, "unsaved_bytes": 0,
                       "local": 0, "local_bytes": 0, "other": true}}
            """)!);
        Assert.True(earlier.Refused);
        Assert.Equal(
            "Cardinal's data on this device was written by an earlier version, and this version cannot read it. "
            + "Nothing was changed. Keep using the earlier version, or copy out the files you want with it and "
            + "then start again here.",
            Words.Refused(earlier));
        Assert.Equal("Start again on this device", Words.StartAgain);
        Assert.True(earlier.Earlier);
        Assert.Equal(
            "Start again on this device? This removes Cardinal's data from this device: who you are on it, "
            + "the people you know and your conversations, and the files Cardinal keeps here (2.4 MB). "
            + "It cannot be undone.",
            Words.StartAgainAsks(earlier));
        Assert.EndsWith(" 2 files kept only on this device stay.", Words.StartAgainAsks(earlier with { Local = 2 }));
        Assert.EndsWith(" 1 file kept only on this device stays.", Words.StartAgainAsks(earlier with { Local = 1 }));
        // What is not there is not said.
        Assert.Equal(
            "Start again on this device? This removes Cardinal's data from this device: who you are on it, "
            + "and the people you know and your conversations. It cannot be undone.",
            Words.StartAgainAsks(earlier with { Bytes = 0 }));
        Assert.Equal(
            "Start again on this device? This removes Cardinal's data from this device. It cannot be undone.",
            Words.StartAgainAsks(new Store("other", "earlier")));
        // A later version's data, and data it cannot tell the version of, have their own
        // words, and starting again is not offered. The service's sentence is never shown.
        var later = earlier with { WrittenBy = "later", Refusal = "The Cardinal data in /x was written by a later version." };
        Assert.Equal(
            "Cardinal's data on this device was written by a later version, and this version cannot read it. "
            + "Nothing was changed. Update Cardinal on this device to use it.",
            Words.Refused(later));
        Assert.Equal(
            "Cardinal's data on this device was written by another version, and this version cannot read it. "
            + "Nothing was changed.",
            Words.Refused(later with { WrittenBy = "another" }));
        Assert.False(later.Earlier);
        Assert.False((later with { WrittenBy = "another" }).Earlier);
        // A marker that is there and cannot be read: refused in its own words, and never cleared from here.
        var unreadable = StoreByName.From(JsonNode.Parse(
            """{"store": "unreadable", "refusal": "Cardinal cannot tell which version …", "holds": {"identity": true}}""")!);
        Assert.True(unreadable.Refused);
        Assert.False(unreadable.Earlier);
        Assert.False((unreadable with { WrittenBy = "earlier" }).Earlier);
        Assert.Equal(
            "Cardinal cannot tell what its data on this device is, so it has not started. Nothing was changed.",
            Words.Refused(unreadable));
        // A service that already holds the data: said by one that stops for it, and on clearing under it.
        Assert.True(Words.SaysAlreadyRunning("Error: Cardinal is already running on C:\\x. Nothing was changed."));
        Assert.True(Words.SaysAlreadyRunning("Cardinal is running on this data. Stop it first. Nothing was changed."));
        Assert.False(Words.SaysAlreadyRunning(""));
        Assert.Equal("Cardinal is already running.", Words.AlreadyRunning);
        Assert.False(StoreByName.From(JsonNode.Parse("""{"store": "current", "written_by": "earlier"}""")!).Earlier);
        Assert.False(StoreByName.From(JsonNode.Parse("""{"store": "current", "holds": {"identity": true}}""")!).Refused);
        Assert.False(StoreByName.From(JsonNode.Parse("""{"store": "empty", "holds": {}}""")!).Refused);
    }

    [Fact]
    public void HowTwoPeopleMet()
    {
        Assert.Equal("You used their invitation", WordsByName.Met(JsonNode.Parse("""{"how": "their invitation", "via": "QR code"}""")));
        Assert.Equal("They used your invitation", WordsByName.Met(JsonNode.Parse("""{"how": "your invitation"}""")));
        Assert.Equal("Carol introduced you", WordsByName.Met(JsonNode.Parse("""{"how": "introduced", "by": "Carol", "group": null}""")));
        Assert.Equal("Carol introduced you in Garden", WordsByName.Met(JsonNode.Parse("""{"how": "introduced", "by": "Carol", "group": "Garden"}""")));
        Assert.Equal("", WordsByName.Met(null));
    }

    [Fact]
    public void AGroupCallSaysHowManyAreOnIt()
    {
        Assert.Equal("Call everyone", Words.CallButton(true));
        Assert.Equal("Call", Words.CallButton(false));
        Assert.Equal("Leave call", Words.EndButton(true));
        Assert.Equal("End call", Words.EndButton(false));
        Assert.Equal("3 on the call", Words.OnTheCall(3));
    }

    [Fact]
    public void AMessageInAGroupSaysWhoWroteIt()
    {
        var now = DateTime.Now;
        var theirs = MessageByName.From(JsonNode.Parse("""{"id": "1", "mine": false, "from": "Ana", "text": "hello", "attachments": [{"name": "a.txt", "size": 3}]}""")!, "Garden", now, group: true);
        Assert.Equal("Ana", theirs.Writer);
        Assert.True(theirs.Files.Single().Savable);
        var mine = MessageByName.From(JsonNode.Parse("""{"id": "2", "mine": true, "from": "You", "text": "hi", "state": "read", "read_by": 2}""")!, "Garden", now, group: true);
        Assert.Null(mine.Writer);
        Assert.Equal("Read", mine.Line);
        Assert.Equal("Replying to Ana: hello", Words.ReplyingTo(theirs, "Garden"));
        // Between two people nobody is named: the conversation is with them.
        var two = MessageByName.From(JsonNode.Parse("""{"id": "3", "mine": false, "text": "hey"}""")!, "Ben", now);
        Assert.Null(two.Writer);
        Assert.Equal("Replying to Ben: hey", Words.ReplyingTo(two, "Ben"));
    }
}

public class ChannelTakenTest
{
    [Fact]
    public async Task AChannelAnotherAccountMadeIsSaidSo()
    {
        var link = new ServiceLink(_ => throw new ChannelTaken());
        var app = new AppModel(link);
        using var stop = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));
        try
        {
            await app.RunAsync(stop.Token);
        }
        catch (OperationCanceledException)
        {
        }
        Assert.Equal(Words.ChannelTaken, link.Taken);
        Assert.Equal(Page.Away, app.Page);
        Assert.Equal(Words.ChannelTaken, app.Away);
    }

    [Fact]
    public async Task AChannelThatShutsThisWindowOutIsSaidSoAndTriedAgain()
    {
        var tries = 0;
        var link = new ServiceLink(_ => { tries++; throw new ChannelTaken(Words.ChannelShut); });
        var app = new AppModel(link);
        Assert.True(await app.AnswersAsync(), "nothing to start beside it");
        using var stop = new CancellationTokenSource(TimeSpan.FromMilliseconds(1500));
        try
        {
            await app.RunAsync(stop.Token);
        }
        catch (OperationCanceledException)
        {
        }
        Assert.Equal(Words.ChannelShut, app.Away);
        Assert.True(tries >= 2, $"tried {tries} times");
    }

    [Fact]
    public async Task OnceTheChannelIsFreeItIsNoLongerSaidTaken()
    {
        var tries = 0;
        var link = new ServiceLink(_ =>
        {
            tries++;
            if (tries == 1)
            {
                throw new ChannelTaken(Words.ChannelShut);
            }
            throw new IOException("no pipe");
        });
        var app = new AppModel(link);
        using var stop = new CancellationTokenSource(TimeSpan.FromMilliseconds(1500));
        try
        {
            await app.RunAsync(stop.Token);
        }
        catch (OperationCanceledException)
        {
        }
        Assert.Null(link.Taken);
        Assert.Equal("Starting Cardinal…", app.Away);
    }
}
