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
/// makes it; and one the way by name refused before it went, the typed way
/// refuses in the same words.
/// </summary>
public class TypedWritesTest(ITestOutputHelper output)
{
    private static readonly string Ana = "0102030405060708", Choir = new('c', 64), Msg = new('d', 32), Move = new('e', 64);

    private static readonly Talk[] Talks =
    [
        new Person("Ana", Ana, true, true, 0, ""), new Group("Choir", Choir, 3, false, false, 0, ""),
        new Person("Nobody", "", true, true, 0, ""),
    ];

    private static readonly string[] Texts = ["", "hi", "Two lines\nand é, 😀", "a\0b", "a\uD800b", " spaced "];

    private static readonly string[] Paths = ["", "People/Ana", "Ünï cødé/😀 x.pdf", "C:\\Users\\cardinal\\b c.txt"];

    private static readonly string[] Ids = [Msg, "", "zz", "0"];

    /// <summary>Member names as the service finds them: a name, one that is an id marked as one, and a mark before no hex.</summary>
    private static readonly string[] Members = ["Bo", "", "\0" + Ana, "\0zz", "élan"];

    private readonly List<string> asked = [];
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
                    Same(() => ByName.EditMessage(talk, id, text), () => Asked.EditMessage(talk, id, text));
                    Same(() => ByName.React(talk, id, text), () => Asked.React(talk, id, text));
                }
                Same(() => ByName.DeleteMessage(talk, id), () => Asked.DeleteMessage(talk, id));
                foreach (var (index, to) in new[] { (0L, "C:\\Users\\cardinal\\a.png"), (3L, ""), (127L, "x/ü 😀.pdf"), (128L, "y") })
                {
                    Same(() => ByName.SaveAttachment(talk, id, index, to), () => Asked.SaveAttachment(talk, id, index, to));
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
                Same(() => ByName.Undelete(path, id), () => Asked.Undelete(path, id));
            }
            foreach (var who in Ids)
            {
                foreach (var text in Texts)
                {
                    Same(() => ByName.Share(who, path, text), () => Asked.Share(who, path, text));
                }
                Same(() => ByName.ContactPicture(who, path), () => Asked.ContactPicture(who, path));
            }
        }
        foreach (var who in Ids.Append(Ana))
        {
            foreach (var text in Texts)
            {
                Same(() => ByName.ContactName(who, text), () => Asked.ContactName(who, text));
                Same(() => ByName.DeviceRename(who, text), () => Asked.DeviceRename(who, text));
            }
            foreach (var setting in new[] { "trust", "relay-only", "refuse", "introductions-on", "introductions-off" })
            {
                Same(() => ByName.ContactSetting(who, setting), () => Asked.ContactSetting(who, setting));
            }
            foreach (var to in Ids.Append(Ana))
            {
                foreach (var note in new[] { null, "You two should meet", "é😀" })
                {
                    Same(() => ByName.Introduce(who, to, note), () => Asked.Introduce(who, to, note));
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
        IReadOnlyList<string>[] people = [[], [Ana], [Ana, "1112131415161718"], ["", "zz"], [Ana, "zz"]];
        foreach (var group in Ids.Append(Choir))
        {
            foreach (var them in people)
            {
                Same(() => ByName.GroupAdd(group, them), () => Asked.GroupAdd(group, them));
                foreach (var name in Texts)
                {
                    Same(() => ByName.GroupCreate(name, them), () => Asked.GroupCreate(name, them));
                }
            }
            foreach (var who in Members)
            {
                Same(() => ByName.GroupRemove(group, who), () => Asked.GroupRemove(group, who));
                Same(() => ByName.GroupConnect(group, who), () => Asked.GroupConnect(group, who));
                foreach (var role in new[] { "admin", "member", "reader" })
                {
                    Same(() => ByName.GroupRole(group, who, role), () => Asked.GroupRole(group, who, role));
                }
            }
            foreach (var name in Texts)
            {
                Same(() => ByName.KeepForGood(group, name), () => Asked.KeepForGood(group, name));
            }
            Same(() => ByName.PostAgain(group), () => Asked.PostAgain(group));
            Same(() => ByName.MovedSeen(group), () => Asked.MovedSeen(group));
            IReadOnlyList<string>[] moves = [[], [Move], [Move, Choir], ["zz"]];
            foreach (var m in moves)
            {
                foreach (var to in moves)
                {
                    Same(() => ByName.ConfirmMove(group, m, to), () => Asked.ConfirmMove(group, m, to));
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
        output.WriteLine($"{asked.Count} requests the same bytes both ways, of {asked.Select(a => a.Split(',')[0]).Distinct().Count()} kinds; " +
            $"{refusedAlike} refused before they went, in the same words");
        Assert.True(asked.Count > 500);
        Assert.True(refusedAlike > 100);
    }
}
