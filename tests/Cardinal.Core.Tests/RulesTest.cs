using System.Text.RegularExpressions;
using Cardinal.Core;
using Cardinal.Core.Typed;
using Xunit;
using W = Cardinal.Core.Typed.Wire;

namespace Cardinal.Core.Tests;

/// <summary>
/// The rules the typed records keep whatever is asked: requests made with
/// their arguments named, the export's settled rules (its numbers, the most
/// a message may be), and a reader that allocates no more than its input holds.
/// </summary>
public class RulesTest
{
    private static string Root()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
        {
            if (Directory.Exists(Path.Combine(d.FullName, "src", "Cardinal.Core")) && Directory.Exists(Path.Combine(d.FullName, "interface")))
            {
                return d.FullName;
            }
        }
        throw new InvalidOperationException($"the sources are not above {AppContext.BaseDirectory}");
    }

    /// <summary>Each argument of a call written at <paramref name="at"/> (just past its opening parenthesis), to the one that closes it.</summary>
    private static List<string> Arguments(string text, int at)
    {
        var parts = new List<string> { "" };
        var depth = 1;
        char? quoted = null;
        for (var i = at; i < text.Length && depth > 0; i++)
        {
            var c = text[i];
            if (quoted != null)
            {
                if (c == '\\')
                {
                    parts[^1] += c;
                    i++;
                    c = text[i];
                }
                else if (c == quoted)
                {
                    quoted = null;
                }
            }
            else if (c is '"' or '\'')
            {
                quoted = c;
            }
            else if (c is '(' or '[' or '{')
            {
                depth++;
            }
            else if (c is ')' or ']' or '}')
            {
                depth--;
            }
            else if (c == ',' && depth == 1)
            {
                parts.Add("");
                continue;
            }
            if (depth > 0)
            {
                parts[^1] += c;
            }
        }
        return parts.Select(p => p.Trim()).Where(p => p.Length > 0).ToList();
    }

    /// <summary>
    /// Every request the window and its tests make names each argument it
    /// gives (`new Asks.Files(path: p)`), and so does every record the
    /// window writes (`call-media`'s frames): one given by its place could
    /// swap with another of its type, and compile.
    /// </summary>
    [Fact]
    public void EveryRequestIsMadeWithItsArgumentsNamed()
    {
        var root = Root();
        var made = new Regex(@"\bnew\s+(Asks|Records(?:\.\w+)?)\.(\w+)\s*\(");
        var named = new Regex(@"^@?[a-z][A-Za-z0-9_]*\s*:(?!:)");
        var asks = 0;
        var unnamed = new List<string>();
        var files = Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Select(f => (f, Tests: false))
            .Concat(Directory.GetFiles(Path.Combine(root, "tests"), "*.cs", SearchOption.AllDirectories).Select(f => (f, Tests: true)))
            .Where(f => !f.f.Contains($"{Path.DirectorySeparatorChar}Wire{Path.DirectorySeparatorChar}")
                && !f.f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"));
        foreach (var (file, tests) in files)
        {
            var text = File.ReadAllText(file);
            foreach (Match m in made.Matches(text))
            {
                // A test's services write records as replies by their places, which
                // nothing the window sends depends on; requests are named everywhere.
                if (tests && m.Groups[1].Value != "Asks")
                {
                    continue;
                }
                asks++;
                foreach (var a in Arguments(text, m.Index + m.Length))
                {
                    if (!named.IsMatch(a))
                    {
                        unnamed.Add($"{Path.GetFileName(file)}: new {m.Groups[1].Value}.{m.Groups[2].Value}(… {a} …)");
                    }
                }
            }
        }
        Assert.True(asks > 40, $"asks were found: {asks}");
        Assert.Equal([], unnamed);
    }

    [Fact]
    public void TheSettledRulesAreTheExports()
    {
        Assert.Equal(262_144, W.MaxMessage);
        Assert.Equal(Interface.MaxMessage, W.MaxMessage);
        Assert.Equal((0L, 1L, 2L, 3L, 4L, 5L, 6L), (Statuses.Ok, Statuses.Failed, Statuses.Malformed, Statuses.UnknownRequest,
            Statuses.TooLarge, Statuses.NeedsWords, Statuses.NeedsFor));
        Assert.Equal((Interface.TooLarge, Interface.NeedsWords, Interface.NeedsFor), (Statuses.TooLarge, Statuses.NeedsWords, Statuses.NeedsFor));
        // What asks for one page, by the export: the cursor and limit.
        Assert.Equal(["after", "limit"], Descs.Q_FILES.OnePage.Select(i => Descs.Q_FILES.Fields[i].Name));
        Assert.Equal(["before", "limit"], Descs.Q_MESSAGES.OnePage.Select(i => Descs.Q_MESSAGES.Fields[i].Name));
        // The node's tooling is not generated: no window asks it.
        Assert.DoesNotContain(Descs.Requests, q => q.Name.StartsWith("inspect", StringComparison.Ordinal) || q.Name is "debug-tree" or "speedtest");
        Assert.Contains(Descs.Requests, q => q.Name == "status");
    }

    /// <summary>
    /// A list's header makes room for at most 256 items before they are read
    /// (encoding.md, Limits: no header can make a decoder allocate more than
    /// the input holds). One malformed reply of 256 KiB once took 31.5 MB.
    /// </summary>
    [Fact]
    public void AListsHeaderReservesNoMoreThanTheInputHolds()
    {
        // `files`: a list claiming as many items as there are bytes left, and
        // each item a record claiming as many fields, nested as deep as allowed.
        var body = new List<byte>();
        static void Varint(List<byte> o, ulong v)
        {
            while (v >= 0x80)
            {
                o.Add((byte)(v | 0x80));
                v >>= 7;
            }
            o.Add((byte)v);
        }
        const int size = 250_000;
        // {0: 0, 2: [ …size items… ]} with the first item a uint, where a record is declared.
        var msg = new List<byte>();
        Varint(msg, (2UL << 3) | 5);
        msg.Add(0);
        Varint(msg, 0);
        Varint(msg, 2);
        Varint(msg, ((ulong)size << 3) | 4);
        msg.AddRange(new byte[size]);
        var bytes = msg.ToArray();
        var before = GC.GetAllocatedBytesForCurrentThread();
        var e = Assert.Throws<ServiceError>(() => Connection.Read(new Asks.Files(), bytes));
        var took = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Contains("should be a record", e.Message);
        Assert.True(took < 64 * 1024, $"{took} bytes allocated reading {bytes.Length}");
        // Of numbers too: a list of uints claimed whole, cut short.
        var nums = new List<byte>();
        Varint(nums, (2UL << 3) | 5);
        nums.Add(0);
        Varint(nums, 0);
        Varint(nums, 2);
        Varint(nums, (200_000UL << 3) | 4);
        nums.AddRange(Enumerable.Repeat((byte)1, 1000));
        before = GC.GetAllocatedBytesForCurrentThread();
        Assert.Throws<ServiceError>(() => Connection.Read(new Asks.SetupBegin(), nums.ToArray()));
        took = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.True(took < 64 * 1024, $"{took} bytes allocated reading {nums.Count}");
        // And a list read whole is exactly as long as it says.
        var ok = W.Reply(new Asks.SetupBegin(), W.EncodeReply(new Records.SetupBeginReply(
            ask: Enumerable.Range(0, 1000).Select(i => (long)i).ToArray(), words: Enumerable.Range(0, 300).Select(i => $"w{i}").ToArray())));
        Assert.Equal(1000, ok.Ask.Count);
        Assert.Equal(999, ok.Ask[^1]);
        Assert.Equal(300, ok.Words.Count);
        Assert.Equal(1000, ((long[])ok.Ask).Length);
    }

    /// <summary>A stream's message of a kind this window does not know is read to its end, as strictly as any, and passed over.</summary>
    [Fact]
    public void AStreamsMessageOfAnUnknownKindIsReadWholeBeforeItIsPassedOver()
    {
        Assert.Null(W.Read(new Value.Record().With(0, 99).With(1, "later").With(5, new byte[3]).Encode(), Records.CallMedia.Kinds));
        var bad = new Value.Record().With(0, 99).With(1, "é").Encode();
        bad[^1] = 0xff;
        Assert.Equal("invalid_utf8", Assert.Throws<Malformed>(() => W.Read(bad, Records.CallMedia.Kinds)).Rule);
        Assert.Throws<Malformed>(() => W.Read([.. new Value.Record().With(0, 99).Encode(), 0], Records.CallMedia.Kinds));
        // Keys out of order, in a kind not known, too.
        Assert.Throws<Malformed>(() => W.Read([0x1d, 0x00, 0x98, 0x06, 0x02, 0x00, 0x01, 0x00], Records.CallMedia.Kinds));
    }
}
