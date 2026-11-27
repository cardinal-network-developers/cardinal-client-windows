using System.Text.Json.Nodes;
using Cardinal.Core;
using Cardinal.Core.Typed;
using Xunit;
using Xunit.Abstractions;
using W = Cardinal.Core.Typed.Wire;

namespace Cardinal.Core.Tests;

/// <summary>
/// Every request the window makes typed (Asked) is the bytes main made by
/// name (ByName, its constructions kept whole), for every way the window
/// makes it, from the same model (ids its bytes, which by name went as their
/// hex); and one the way by name refused before it went (a member's name
/// marked as an id, with no hex after the mark), the typed way refuses in the
/// same words.
/// </summary>
public class TypedWritesTest(ITestOutputHelper output)
{
    private static readonly string Ana = "0102030405060708", Choir = new('c', 64), Msg = new('d', 32), Move = new('e', 64);

    private static readonly Talk[] Talks =
    [
        new Person("Ana", I(Ana), true, true, 0, ""), new Group("Choir", I(Choir), 3, false, false, 0, ""),
        new Person("Nobody", I(""), true, true, 0, ""),
    ];

    private static readonly string[] Texts = ["", "hi", "Two lines\nand é, 😀", "a\0b", "a\uD800b", " spaced "];

    private static readonly string[] Paths = ["", "People/Ana", "Ünï cødé/😀 x.pdf", "C:\\Users\\cardinal\\b c.txt"];

    /// <summary>
    /// Ids as the window holds them, by their hex: the window holds an id's
    /// bytes, so one that is not the hex of bytes (which by name was refused
    /// before it went) can no longer be held, and is not asked.
    /// </summary>
    private static readonly string[] Ids = [Msg, "", "00ff"];

    /// <summary>Member names as the service finds them: a name, one that is an id marked as one, and a mark before no hex.</summary>
    private static readonly string[] Members = ["Bo", "", "\0" + Ana, "\0zz", "élan"];

    private readonly List<string> asked = [];

    /// <summary>Ids by their hex, as the window holds them.</summary>
    private static List<Id> Each(IEnumerable<string> hex) => hex.Select(I).ToList();
    private int refusedAlike;

    private void Same(Func<JsonObject> byName, Func<WireRecord> typed)
    {
        byte[]? old = null, now = null;
        ServiceError? oldNo = null, nowNo = null;
        try
        {
            old = Interface.Encode(byName());
        }
        catch (ServiceError e)
        {
            oldNo = e;
        }
        try
        {
            now = EncodeAny(typed());
        }
        catch (ServiceError e)
        {
            nowNo = e;
        }
        if (oldNo != null || nowNo != null)
        {
            Assert.Equal(oldNo?.Message, nowNo?.Message);
            refusedAlike++;
            return;
        }
        Assert.True(old!.AsSpan().SequenceEqual(now!),
            $"{byName().ToJsonString()}:\n by name {Value.Decode(old!).Render()}\n typed   {Value.Decode(now!).Render()}");
        asked.Add(Value.Decode(now!).Render());
    }

    /// <summary>A request as a message, whatever its reply.</summary>
    private static byte[] EncodeAny(WireRecord args)
    {
        try
        {
            return W.EncodeRequest(args);
        }
        catch (ArgumentException e)
        {
            // As Connection.AskAsync says the window's own mistake.
            throw new ServiceError($"{e.Message}.");
        }
    }

    [Fact]
    public void EveryWriteIsTheBytesItWasByName()
    {
        foreach (var talk in Talks)
        {
            foreach (var id in Ids)
            {
                foreach (var text in Texts)
                {
                    Same(() => ByName.EditMessage(talk, id, text), () => Asked.EditMessage(talk, I(id), text));
                    Same(() => ByName.React(talk, id, text), () => Asked.React(talk, I(id), text));
                }
                Same(() => ByName.DeleteMessage(talk, id), () => Asked.DeleteMessage(talk, I(id)));
                foreach (var (index, to) in new[] { (0L, "C:\\Users\\cardinal\\a.png"), (3L, ""), (127L, "x/ü 😀.pdf"), (128L, "y") })
                {
                    Same(() => ByName.SaveAttachment(talk, id, index, to), () => Asked.SaveAttachment(talk, I(id), index, to));
                }
            }
        }
        foreach (var path in Paths)
        {
            foreach (var to in Paths)
            {
                Same(() => ByName.Save(path, to), () => Asked.Save(path, to));
                Same(() => ByName.Save(path, to, 1), () => Asked.Save(path, to, 1));
                Same(() => ByName.Save(path, to, 1_764_000_000_000), () => Asked.Save(path, to, 1_764_000_000_000));
                Same(() => ByName.Move(path, to), () => Asked.Move(path, to));
                Same(() => ByName.Put(path, to), () => Asked.Put(path, to));
            }
            Same(() => ByName.CopyToMine(path), () => Asked.CopyToMine(path));
            Same(() => ByName.Remove(path), () => Asked.Remove(path));
            Same(() => ByName.Mkdir(path), () => Asked.Mkdir(path));
            Same(() => ByName.Restore(path, 0), () => Asked.Restore(path, 0));
            Same(() => ByName.Restore(path, 300), () => Asked.Restore(path, 300));
            foreach (var id in Ids.Append(null))
            {
                Same(() => ByName.Undelete(path, id), () => Asked.Undelete(path, id == null ? null : I(id)));
            }
            foreach (var who in Ids)
            {
                foreach (var text in Texts)
                {
                    Same(() => ByName.Share(who, path, text), () => Asked.Share(I(who), path, text));
                }
                Same(() => ByName.ContactPicture(who, path), () => Asked.ContactPicture(I(who), path));
            }
        }
        foreach (var who in Ids.Append(Ana))
        {
            foreach (var text in Texts)
            {
                Same(() => ByName.ContactName(who, text), () => Asked.ContactName(I(who), text));
                Same(() => ByName.DeviceRename(who, text), () => Asked.DeviceRename(I(who), text));
            }
            foreach (var setting in new[] { "trust", "relay-only", "refuse", "introductions-on", "introductions-off" })
            {
                Same(() => ByName.ContactSetting(who, setting), () => Asked.ContactSetting(I(who), setting));
            }
            foreach (var to in Ids.Append(Ana))
            {
                foreach (var note in new[] { null, "You two should meet", "é😀" })
                {
                    Same(() => ByName.Introduce(who, to, note), () => Asked.Introduce(I(who), I(to), note));
                }
            }
        }
        foreach (var text in Texts)
        {
            Same(() => ByName.MyName(text), () => Asked.MyName(text));
            Same(() => ByName.SetupFinish(text, "apple", text), () => Asked.SetupFinish(text, "apple", text));
        }
        foreach (var b in new[] { true, false })
        {
            Same(() => ByName.Network(b), () => Asked.Network(b));
            Same(() => ByName.ReadMarkers(b), () => Asked.ReadMarkers(b));
        }
        Same(() => ByName.ReadMarkers(null), () => new Asks.ReadMarkers());
        IReadOnlyList<string>[] people = [[], [Ana], [Ana, "1112131415161718"], ["", Ana]];
        foreach (var group in Ids.Append(Choir))
        {
            foreach (var them in people)
            {
                Same(() => ByName.GroupAdd(group, them), () => Asked.GroupAdd(I(group), Each(them)));
                foreach (var name in Texts)
                {
                    Same(() => ByName.GroupCreate(name, them), () => Asked.GroupCreate(name, Each(them)));
                }
            }
            foreach (var who in Members)
            {
                Same(() => ByName.GroupRemove(group, who), () => Asked.GroupRemove(I(group), who));
                Same(() => ByName.GroupConnect(group, who), () => Asked.GroupConnect(I(group), who));
                foreach (var role in new[] { "admin", "member", "reader" })
                {
                    Same(() => ByName.GroupRole(group, who, role), () => Asked.GroupRole(I(group), who, role));
                }
            }
            foreach (var name in Texts)
            {
                Same(() => ByName.KeepForGood(group, name), () => Asked.KeepForGood(I(group), name));
            }
            Same(() => ByName.PostAgain(group), () => Asked.PostAgain(I(group)));
            Same(() => ByName.MovedSeen(group), () => Asked.MovedSeen(I(group)));
            IReadOnlyList<string>[] moves = [[], [Move], [Move, Choir]];
            foreach (var m in moves)
            {
                foreach (var to in moves)
                {
                    Same(() => ByName.ConfirmMove(group, m, to), () => Asked.ConfirmMove(I(group), Each(m), Each(to)));
                }
            }
        }
        // Status and this device's own.
        foreach (var b in new[] { true, false })
        {
            Same(() => ByName.Conditions(b), () => Asked.Conditions(b));
            Same(() => ByName.Router(b, true), () => Asked.Router(b, true));
            Same(() => ByName.Router(b, false), () => Asked.Router(b, false));
            foreach (var code in new[] { "", "ABCD-EFGH", " 1234 " })
            {
                foreach (var at in new[] { "", " ", "10.0.2.2:17171", " 127.0.0.1:47600 " })
                {
                    Same(() => ByName.PairType(code, at, b), () => Asked.PairType(code.Trim(), at.Trim(), b));
                }
            }
        }
        foreach (var text in Texts.Append("two\r\nlines\r\n").Append("\r\r\n\n"))
        {
            Same(() => ByName.ClipCopy(text), () => Asked.ClipCopy(text));
            Same(() => ByName.PairShow(text), () => Asked.PairShow(text.Trim()));
        }
        foreach (var (cmd, typed) in new (string, WireRecord)[]
        {
            ("status", new Asks.Status()), ("me", new Asks.Me()), ("recovery-sheet", new Asks.RecoverySheet()), ("clip", new Asks.Clip()),
            ("setup-begin", new Asks.SetupBegin()), ("watch", new Asks.Watch()), ("read-markers", new Asks.ReadMarkers()),
        })
        {
            Same(() => Request.Make(cmd), () => typed);
        }
        Same(() => Request.Make("watch", ("window", true)), () => WindowOpen.Watch);
        // The lists, and what writes and answers with them.
        foreach (var id in Ids.Append(Ana).Append(Choir))
        {
            Same(() => ByName.GroupMembers(id), () => Asked.GroupMembers(I(id)));
            Same(() => ByName.ContactStatus(id), () => Asked.ContactStatus(I(id)));
            Same(() => ByName.GroupLeaving(id), () => Asked.GroupLeaving(I(id)));
            Same(() => ByName.GroupRejoin(id), () => Asked.GroupRejoin(I(id)));
            Same(() => ByName.HostAccept(id), () => Asked.HostAccept(I(id)));
            Same(() => ByName.HostEnd(id), () => Asked.HostEnd(I(id)));
            foreach (var b in new[] { true, false })
            {
                Same(() => ByName.GroupReach(id, b), () => Asked.GroupReach(I(id), b));
                foreach (var chosen in new IReadOnlyList<string>?[] { null, [Ana], [Ana, "1112131415161718"] })
                {
                    Same(() => ByName.GroupLeave(id, chosen, b), () => Asked.GroupLeave(I(id), chosen == null ? null : Each(chosen), b));
                }
            }
            foreach (var device in new[] { "Den", "", "Saint Joseph's 😀" })
            {
                Same(() => ByName.ContactHostOut(id, device), () => Asked.ContactHostOut(I(id), device));
            }
            foreach (var devices in new IReadOnlyList<string>[] { [], ["Den"], ["Den", "Saint Joseph"] })
            {
                Same(() => ByName.HostOffer(id, devices, 256, 50), () => Asked.HostOffer(I(id), devices, 256, 50));
                Same(() => ByName.HostOffer(id, devices, 1, 1_000_000), () => Asked.HostOffer(I(id), devices, 1, 1_000_000));
            }
            foreach (var keep in new[] { "30d", "forever", "1d" })
            {
                Same(() => ByName.KeepOld(keep, id), () => Asked.KeepOld(keep, I(id)));
            }
            Same(() => ByName.HistoryEmpty(id), () => Asked.HistoryEmpty(I(id)));
        }
        Same(() => ByName.KeepOld("30d", null), () => Asked.KeepOld("30d", null));
        Same(() => ByName.HistoryEmpty(null), () => Asked.HistoryEmpty(null));
        foreach (var them in people)
        {
            foreach (var name in Texts)
            {
                Same(() => ByName.GroupForCall(name, them), () => Asked.GroupForCall(name, Each(them)));
            }
        }
        foreach (var b in new[] { true, false })
        {
            foreach (var address in new[] { "", "  ", "127.0.0.1:47600", " 10.0.2.2:17171 " })
            {
                Same(() => ByName.Invite(b, address), () => Asked.Invite(b, address));
            }
        }
        foreach (var code in new[] { "", "cardinal:abc", "é😀" })
        {
            foreach (var via in new[] { "pasted", "QR code", "link" })
            {
                Same(() => ByName.Accept(code, via), () => Asked.Accept(code, via));
            }
        }
        foreach (var path in Paths)
        {
            Same(() => ByName.History(path), () => Asked.History(path));
            Same(() => ByName.Deleted(path), () => Asked.Deleted(path));
        }
        foreach (var (cmd, typed) in new (string, WireRecord)[]
        {
            ("introductions", new Asks.Introductions()), ("hosting", new Asks.Hosting()), ("conflicts", new Asks.Conflicts()),
            ("space-usage", new Asks.SpaceUsage()),
        })
        {
            Same(() => Request.Make(cmd), () => typed);
        }
        // Guardians and recovery.
        foreach (var who in Members.Append("Sam"))
        {
            Same(() => ByName.GuardiansAsk(who), () => Asked.GuardiansAsk(who));
            Same(() => ByName.GuardingAccept(who), () => Asked.GuardingAccept(who));
            Same(() => ByName.GuardingInvite(who), () => Asked.GuardingInvite(who));
            Same(() => ByName.GuardingCaution(who), () => Asked.GuardingCaution(who));
            foreach (var print in new[] { "apple brick cloud delta eagle", "", " five  words " })
            {
                Same(() => ByName.GuardingNever(who, print), () => Asked.GuardingNever(who, print));
                Same(() => ByName.GuardiansObject(print), () => Asked.GuardiansObject(print));
                foreach (var act in new[] { Heed.Endorse, Heed.Confirm, Heed.Change })
                {
                    foreach (var understood in new[] { true, false })
                    {
                        foreach (var change in new[] { null, "fp1", "" })
                        {
                            Same(() => GuardiansByName.Heeded(act, who, understood, print, change), () => Asked.Heeded(act, who, understood, print, change));
                        }
                    }
                }
            }
            foreach (var code in new[] { "cardinal:abc", " x ", "" })
            {
                Same(() => ByName.AcceptFor(code, who), () => Asked.AcceptFor(code, who));
            }
        }
        foreach (var chosen in new IReadOnlyList<string>[] { [], ["Sam"], ["Sam", "Tess", "\0" + Ana], ["\0zz"] })
        {
            foreach (var (threshold, days) in new[] { (1, 1), (2, 3), (3, 30) })
            {
                foreach (var words in new[] { null, "one two three", "  spaced words  " })
                {
                    Same(() => GuardiansByName.Set(chosen, threshold, days, words), () => Asked.GuardiansSet(chosen, threshold, days, words));
                }
            }
        }
        foreach (var code in new[] { null, "cardinal:abc", "" })
        {
            Same(() => ByName.RecoverStart(code), () => Asked.RecoverStart(code));
        }
        foreach (var lostAt in new long?[] { null, 0, 1_764_000_000_000 })
        {
            foreach (var without in new[] { true, false })
            {
                Same(() => RecoveryByName.Finish(lostAt, without), () => Asked.RecoverFinish(lostAt, without));
            }
        }
        foreach (var to in new[] { Choir, Move })
        {
            var k = new KeptChange("Choir", I(to), "Undo", true, null, null);
            Same(() => RecoveryByName.UndoKept(k), () => Asked.RecoverUndo(k.To));
            Same(() => RecoveryByName.KeptSeen([k, k with { To = I(Choir) }]), () => Asked.RecoverKeptSeen([k.To, I(Choir)]));
        }
        Same(() => RecoveryByName.KeptSeen([]), () => Asked.RecoverKeptSeen([]));
        foreach (var (cmd, typed) in new (string, WireRecord)[]
        {
            ("guardians", new Asks.Guardians()), ("guarding", new Asks.Guarding()), ("recover", new Asks.Recover()),
            ("recover-invite", new Asks.RecoverInvite()),
        })
        {
            Same(() => Request.Make(cmd), () => typed);
        }
        output.WriteLine($"{asked.Count} requests the same bytes both ways, of {asked.Select(a => a.Split(',')[0]).Distinct().Count()} kinds; " +
            $"{refusedAlike} refused before they went, in the same words");
        Assert.True(asked.Count > 500);
        Assert.True(refusedAlike > 50);
    }

    private void SameAnswers(List<ByName.OldAnswer> byName, IReadOnlyList<Answer> typed)
    {
        Assert.Equal(byName.Count, typed.Count);
        for (var i = 0; i < byName.Count; i++)
        {
            Assert.Equal((byName[i].Words, byName[i].Suggested), (typed[i].Words, typed[i].Suggested));
            Assert.Equal(byName[i].Requests.Count, typed[i].Requests.Count);
            for (var j = 0; j < byName[i].Requests.Count; j++)
            {
                var (old, now) = (byName[i].Requests[j], typed[i].Requests[j]);
                Same(() => old, () => now);
            }
            // What the window reads of an answer: what it asks for.
            Assert.Equal(byName[i].Requests.FirstOrDefault()?["cmd"]?.GetValue<string>() ?? "", typed[i].Cmd);
        }
    }

    /// <summary>
    /// Every answer to what waits (a group offered, someone added who can see
    /// the address, someone refused who still sees it, an introduction) holds
    /// the requests main held as JSON text, now typed: the same bytes, in order.
    /// </summary>
    [Fact]
    public void EveryAnswerIsTheBytesItWasByName()
    {
        foreach (var id in new[] { Choir, Ana, "ab12", "" })
        {
            foreach (var ask in new[] { true, false })
            {
                var offer = AskingByName.Offer(new JsonObject
                {
                    ["group"] = id, ["name"] = "Club", ["from"] = "Ana", ["public"] = true, ["members"] = 3,
                    ["reach"] = new JsonObject
                    {
                        ["shared"] = false, ["ask"] = ask, ["who"] = new JsonArray("Bo"), ["what"] = new JsonArray("203.0.113.9:7171"),
                        ["added"] = new JsonArray(),
                    },
                });
                SameAnswers(ByName.OfferAnswers(id, ask), offer.Answers);
            }
            var g = new Group("Choir", I(id), 3, false, false, 0, "", Told: new Reach(true, false, [], ["203.0.113.9:7171"], ["Cy"]));
            SameAnswers(ByName.AddedAnswers(id), Asking.Added(g).Answers);
            foreach (var kind in new[] { "introduced", "meet" })
            {
                var intro = AskingByName.Introduction(new JsonObject { ["id"] = id, ["from"] = "Ana", ["name"] = "Bo", ["kind"] = kind, ["note"] = "hi" });
                SameAnswers(ByName.IntroductionAnswers(id, kind == "introduced"), intro.Answers);
            }
        }
        foreach (var groups in new[] { new[] { Choir }, [Choir, new string('f', 64)], ["cd34", "ef56"] })
        {
            var reply = new JsonObject { ["reach"] = new JsonArray(groups.Select(gr => (JsonNode?)new JsonObject { ["group"] = gr, ["name"] = "G" }).ToArray()) };
            SameAnswers(ByName.StillSeesAnswers(groups), AskingByName.StillSees("Cy", I("1"), reply)!.Answers);
        }
        output.WriteLine($"{asked.Count} requests of answers the same bytes both ways");
        Assert.True(asked.Count >= 40);
    }
}
