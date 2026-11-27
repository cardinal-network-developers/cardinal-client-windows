// Writes the typed records, src/Cardinal.Core/Wire/Records.cs and Asks.cs,
// from the node's export (interface/interface.bin; the node's
// crates/interface/src/export.rs says what it holds), read with this
// client's own reader of the base encoding (Base.cs).
//
//   dotnet run --project generator -- write .    writes them
//   dotnet run --project generator -- check .    fails where they are not what it gives
//
// Every build of Cardinal.Core runs the check first (CheckGenerated in
// Cardinal.Core.csproj). To move to a newer node: copy its
// crates/interface/interface.bin and interface.txt into interface/, say its
// commit in interface/FROM, write, build.
//
// Each record comes out as a sealed class of its readonly fields, one
// constructor (a request's with every argument named and optional), and
// WireValues, which lays its values out in the order of its fields; its
// list of fields is one string (all of them in one UTF-8 literal),
// its layout, read once when first used (Desc in Wire.cs), and how it is
// made from values read is one case of a maker's switch. Everything else
// (measuring, writing, reading, checking, comparing, showing, paging) is
// Wire.cs's, written once, so that a record costs its fields and no more.
//
// As C# sees them: text string; bytes byte[] (of one length where the
// export says, checked both ways); uint and int long; bool bool; ref Ref
// (Ref.Text typed, Ref.Id an id's bytes); kind Kind; int or text Scalar; a
// list IReadOnlyList (an array underneath); a record its class. A field a
// message may leave out is nullable (long?, bool?, string?, ...); one always
// sent is not, and a message without it is NotAsDeclared. A request's
// arguments are all optional: each named where the request is made, null
// where left out (new Asks.Files(path: p)). A number no
// longer used has no field: never sent, passed over when read, as a number
// not declared is; the class says it in a comment. A field named as its
// class ends in `_` (C# allows no member so named).
//
// The export is read by its numbers; a key it gains is passed over, so a
// newer export with more in it still generates. One whose numbers moved, or
// whose types are not what is read here, stops the generator, saying where.

using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Cardinal.Core;

namespace Cardinal.Generate;

internal sealed record TypeOf(string Is, TypeOf? Item, string? Record, long? Size);

internal sealed record FieldOf(bool Gone, long N, string Name, bool Optional, TypeOf Type, string? Form = null);

internal sealed record ListOf(string? Id, string Name);

internal sealed record RequestOf(
    IReadOnlyList<FieldOf> Args, bool Gone, IReadOnlyList<ListOf> Lists, long N, string Name, bool Own,
    string Page, IReadOnlyList<FieldOf> Reply, bool Stream, bool Tooling, IReadOnlyList<string> OnePage);

internal sealed record StatusOf(long N, string Name);

internal sealed record MessageOf(IReadOnlyList<FieldOf> Fields, long N, string Name);

internal sealed record RecordOf(IReadOnlyList<FieldOf> Fields, string Name);

/// <summary>The export, read by its numbers (export.rs): what is not read is passed over.</summary>
internal sealed class Export
{
    public readonly IReadOnlyList<FieldOf> Error;
    public readonly IReadOnlyList<MessageOf> Events;
    public readonly IReadOnlyList<MessageOf> Frames;
    public readonly IReadOnlyList<RequestOf> Program;
    public readonly IReadOnlyList<RecordOf> Records;
    public readonly IReadOnlyList<RequestOf> Requests;
    public readonly long Version;
    public readonly long MaxMessage;
    public readonly IReadOnlyList<StatusOf> Statuses;
    public readonly string MinService;
    public readonly string UnnamedStatus;
    public readonly FieldOf Why;

    /// <summary>The export's own schema this generator reads (export.rs `SCHEMA`): another stops it.</summary>
    public const long Schema = 1;

    public Export(byte[] bin)
    {
        var top = Value.Decode(bin) as Value.Record ?? throw new InvalidDataException("the export is not one record");
        Error = Recs(top, 1, "interface.error").Select(FieldOf).ToList();
        Events = Recs(top, 2, "interface.events").Select(MessageOf).ToList();
        Frames = Recs(top, 3, "interface.frames").Select(MessageOf).ToList();
        Program = Recs(top, 4, "interface.program").Select(RequestOf).ToList();
        Records = Recs(top, 5, "interface.records").Select(r => new RecordOf(
            Recs(r, 1, "record.fields").Select(FieldOf).ToList(), Text(r, 2, "record.name"))).ToList();
        Requests = Recs(top, 6, "interface.requests").Select(RequestOf).ToList();
        Version = Uint(top, 7, "interface.version");
        var schema = Uint(top, 11, "interface.schema");
        if (schema != Schema)
        {
            throw new InvalidDataException($"the export's schema is {schema}, and this generator reads {Schema}: " +
                "change the generator as export.rs says");
        }
        // The layout of a message, which Wire.cs reads as these numbers.
        var layout = top[8] as Value.Record ?? throw Wrong("interface.layout", "a record");
        foreach (var (k, name, want) in new (ulong, string, long)[]
        {
            (1, "arguments_from", 1), (2, "fields_from", 2), (3, "kind", 0), (4, "number", 0), (5, "status", 0),
            (6, "stream_fields_from", 1), (7, "why", 1),
        })
        {
            var got = Uint(layout, k, $"layout.{name}");
            if (got != want)
            {
                throw new InvalidDataException($"the export's layout gives {name} {got}, and Wire.cs reads it as {want}");
            }
        }
        MaxMessage = Uint(top, 9, "interface.max_message");
        Statuses = Recs(top, 10, "interface.statuses").Select(r => new StatusOf(Uint(r, 1, "status.n"), Text(r, 2, "status.name"))).ToList();
        MinService = Text(top, 12, "interface.min_service");
        UnnamedStatus = Text(top, 13, "interface.unnamed_status");
        Why = top[14] is Value.Record w ? FieldOf(w) : throw Wrong("interface.why", "a record");
        if (Why.Gone || Why.N != 1 || Why.Optional || Why.Type.Is != "text")
        {
            throw new InvalidDataException("the export's why is not key 1, text, always there: Wire.cs reads it so");
        }
    }

    private static Exception Wrong(string at, string what) =>
        new InvalidDataException($"the export's {at} is not {what}: did its numbers move? (export.rs)");

    private static string Text(Value.Record r, ulong k, string at) =>
        r[k] is Value.Text t ? t.S : throw Wrong(at, "text");

    private static string? OptText(Value.Record r, ulong k, string at) =>
        r[k] switch { null => null, Value.Text t => t.S, _ => throw Wrong(at, "text") };

    private static long Uint(Value.Record r, ulong k, string at) =>
        r[k] is Value.Int { N: >= 0 } i ? i.N : throw Wrong(at, "a uint");

    private static long? OptUint(Value.Record r, ulong k, string at) =>
        r[k] switch { null => null, Value.Int { N: >= 0 } i => i.N, _ => throw Wrong(at, "a uint") };

    private static bool Bool(Value.Record r, ulong k, string at) =>
        r[k] is Value.Int { N: 0 or 1 } i ? i.N == 1 : throw Wrong(at, "a bool");

    private static IReadOnlyList<string> OptTexts(Value.Record r, ulong k, string at) =>
        r[k] switch
        {
            null => [],
            Value.List l => l.Items.Select(x => x is Value.Text t ? t.S : throw Wrong(at, "a list of text")).ToList(),
            _ => throw Wrong(at, "a list"),
        };

    private static IEnumerable<Value.Record> Recs(Value.Record r, ulong k, string at) =>
        r[k] is Value.List l
            ? l.Items.Select(x => x as Value.Record ?? throw Wrong(at, "a list of records"))
            : throw Wrong(at, "a list");

    private static TypeOf TypeOf(Value.Record r, string at) => new(
        Text(r, 1, $"{at}.is"),
        r[2] switch { null => null, Value.Record i => TypeOf(i, $"{at}.item"), _ => throw Wrong($"{at}.item", "a record") },
        OptText(r, 3, $"{at}.record"),
        OptUint(r, 4, $"{at}.size"));

    private static FieldOf FieldOf(Value.Record r)
    {
        var name = Text(r, 3, "field.name");
        return new(Bool(r, 1, $"{name}.gone"), Uint(r, 2, $"{name}.n"), name, Bool(r, 4, $"{name}.optional"),
            r[5] is Value.Record t ? TypeOf(t, $"{name}.type") : throw Wrong($"{name}.type", "a record"),
            OptText(r, 7, $"{name}.form"));
    }

    private static RequestOf RequestOf(Value.Record r)
    {
        var name = Text(r, 5, "request.name");
        return new(
            Recs(r, 1, $"{name}.args").Select(FieldOf).ToList(),
            Bool(r, 2, $"{name}.gone"),
            Recs(r, 3, $"{name}.lists").Select(l => new ListOf(OptText(l, 1, "list.id"), Text(l, 2, "list.name"))).ToList(),
            Uint(r, 4, $"{name}.n"),
            name,
            Bool(r, 6, $"{name}.own"),
            Text(r, 7, $"{name}.page"),
            Recs(r, 8, $"{name}.reply").Select(FieldOf).ToList(),
            Bool(r, 9, $"{name}.stream"),
            r[13] != null && Bool(r, 13, $"{name}.tooling"),
            OptTexts(r, 12, $"{name}.one_page"));
    }

    private static MessageOf MessageOf(Value.Record r)
    {
        var name = Text(r, 3, "message.name");
        return new(Recs(r, 1, $"{name}.fields").Select(FieldOf).ToList(), Uint(r, 2, $"{name}.n"), name);
    }
}

/// <summary>The C# the export gives: Records.cs and Asks.cs.</summary>
internal sealed class Generator(byte[] bin, string from)
{
    private readonly Export export = new(bin);

    // ---- names ----

    /// <summary>Names Wire.cs and C# hold, which no generated class may take.</summary>
    private static readonly HashSet<string> Taken =
    [
        "Wire", "WireRecord", "Args", "Desc", "MessageDesc", "RequestDesc", "FieldDesc", "FieldType", "Slot", "Maker",
        "Ref", "Kind", "Scalar", "Done", "Page", "NotAsDeclared", "Records", "Asks", "Descs", "CallMedia",
        "Watch", "Program", "Object", "String", "Array", "Type", "Exception", "WireValues", "Statuses",
    ];

    /// <summary>A record's, a request's or a message's name as a class: `call ended` CallEnded, `call-start` CallStart.</summary>
    private static string ClassName(string name)
    {
        var c = string.Concat(name.Split(' ', '-', '_').Where(w => w.Length > 0)
            .Select(w => char.ToUpperInvariant(w[0]) + w[1..].Replace("'", "")));
        if (c.Length == 0 || !char.IsLetter(c[0]) || !c.All(char.IsLetterOrDigit))
        {
            throw new InvalidDataException($"no class name for {name}");
        }
        return c;
    }

    /// <summary>A field's name as a member: `reply_to` ReplyTo; one named as its class ends in `_`.</summary>
    private static string Member(string name, string cls)
    {
        if (!name.All(c => char.IsAsciiLetterOrDigit(c) || c == '_') || name.Length == 0 || !char.IsAsciiLetter(name[0]))
        {
            throw new InvalidDataException($"a field's name: {name}");
        }
        var m = string.Concat(name.Split('_').Where(w => w.Length > 0).Select(w => char.ToUpperInvariant(w[0]) + w[1..]));
        return m == cls || m is "WireDesc" or "WireName" or "WireValues" or "Values" or "Equals" or "GetHashCode"
            or "ToString" or "GetType" or "Request" or "RequestName" or "MemberwiseClone" or "Finalize"
            ? m + "_"
            : m;
    }

    /// <summary>A constructor's parameter: the member's name, lower first, `@` where C# keeps the word.</summary>
    private static string Param(string member)
    {
        // A member named as its class ends in `_`; its parameter need not.
        member = member.TrimEnd('_');
        var p = char.ToLowerInvariant(member[0]) + member[1..];
        return Keywords.Contains(p) ? "@" + p : p;
    }

    private static readonly HashSet<string> Keywords =
    [
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class", "const",
        "continue", "decimal", "default", "delegate", "do", "double", "else", "enum", "event", "explicit", "extern",
        "false", "finally", "fixed", "float", "for", "foreach", "goto", "if", "implicit", "in", "int", "interface",
        "internal", "is", "lock", "long", "namespace", "new", "null", "object", "operator", "out", "override",
        "params", "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed", "short",
        "sizeof", "stackalloc", "static", "string", "struct", "switch", "this", "throw", "true", "try", "typeof",
        "uint", "ulong", "unchecked", "unsafe", "ushort", "using", "virtual", "void", "volatile", "while",
    ];

    private Dictionary<string, string>? recordClass;

    private Dictionary<string, string> RecordClass => recordClass ??= MakeRecordClasses();

    /// <summary>
    /// The requests a window asks: every one answered but the node's tooling
    /// (inspection and measuring, export.rs `tooling`), which no window asks,
    /// left out with what only it holds.
    /// </summary>
    private IEnumerable<RequestOf> Asked => export.Requests.Where(q => !q.Gone && !q.Tooling);

    private List<RecordOf>? held;

    /// <summary>The records what is generated holds: of the requests asked, the frames, the events, the program and an error.</summary>
    private List<RecordOf> Held => held ??= MakeHeld();

    private List<RecordOf> MakeHeld()
    {
        var byName = export.Records.ToDictionary(r => r.Name);
        var seen = new HashSet<string>();
        void Walk(TypeOf t)
        {
            if (t.Item != null)
            {
                Walk(t.Item);
            }
            if (t.Record is { } name && seen.Add(name))
            {
                foreach (var f in (byName.GetValueOrDefault(name) ?? throw new InvalidDataException($"no record {name}")).Fields)
                {
                    Walk(f.Type);
                }
            }
        }
        var fields = Asked.SelectMany(q => q.Args.Concat(q.Reply))
            .Concat(export.Program.SelectMany(p => p.Reply))
            .Concat(export.Events.Concat(export.Frames).SelectMany(m => m.Fields))
            .Concat(export.Error);
        foreach (var f in fields)
        {
            Walk(f.Type);
        }
        return export.Records.Where(r => seen.Contains(r.Name)).ToList();
    }

    private Dictionary<string, string> MakeRecordClasses()
    {
        var m = Held.ToDictionary(r => r.Name, r => ClassName(r.Name));
        var clash = m.Values.GroupBy(v => v).Where(g => g.Count() > 1).Select(g => g.Key)
            .Concat(m.Values.Where(Taken.Contains)).ToList();
        if (clash.Count > 0)
        {
            throw new InvalidDataException($"records named alike in C#: {string.Join(", ", clash)}");
        }
        return m;
    }

    private string RecordRef(string name) =>
        "Records." + (RecordClass.GetValueOrDefault(name) ?? throw new InvalidDataException($"no record {name}"));

    // ---- types ----

    private string CsType(TypeOf t, bool optional) => t.Is switch
    {
        "text" => "string",
        "bytes" => "byte[]",
        "uint" or "int" => "long",
        "bool" => "bool",
        "ref" => "Ref",
        "kind" => "Kind",
        "int or text" => "Scalar",
        "list" => $"IReadOnlyList<{CsType(t.Item ?? throw new InvalidDataException("a list of nothing"), false)}>",
        "record" => RecordRef(t.Record ?? throw new InvalidDataException("a record of no name")),
        _ => throw new InvalidDataException($"the export has no type {t.Is}"),
    } + (optional ? "?" : "");

    private static bool IsValue(TypeOf t) => t.Is is "uint" or "int" or "bool";

    /// <summary>A type in a record's layout, as Wire.cs reads it.</summary>
    private string Layout(TypeOf t) => t.Is switch
    {
        "text" => "T",
        "bytes" => t.Size is { } n ? $"B{n}" : "B",
        "uint" => "U",
        "int" => "I",
        "bool" => "O",
        "ref" => "R",
        "kind" => "K",
        "int or text" => "S",
        "list" => "L" + Layout(t.Item!),
        "record" => "@" + Named(t.Record!),
        _ => throw new InvalidDataException($"the export has no type {t.Is}"),
    };

    private string Named(string record)
    {
        RecordRef(record);
        if (record.Contains(':') || record.Contains('|'))
        {
            throw new InvalidDataException($"a record's name holds : or |: {record}");
        }
        return record;
    }

    private string Layout(IReadOnlyList<FieldOf> live) =>
        string.Join("|", live.Select(f => $"{f.N}:{f.Name}:{(f.Optional ? "?" : "")}{Layout(f.Type)}"));

    private static string Shown(TypeOf t) => t.Is switch
    {
        "list" => $"[{Shown(t.Item!)}]",
        "record" => $"*{t.Record}*",
        "bytes" when t.Size is { } n => $"bytes ({n})",
        _ => t.Is,
    };

    private static string Doc(FieldOf f) => Xml($"{f.N} `{f.Name}` {Shown(f.Type)}{(f.Optional ? ", optional" : "")}");

    private static string Xml(string s) => s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    private static string Quoted(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

    /// <summary>How a value read is taken from its slot: `v[3].Text`, `v[1].OptN`, `(Records.Call?)v[2].O`.</summary>
    private string Unpack(FieldOf f, int i)
    {
        var t = f.Type;
        return (t.Is, f.Optional) switch
        {
            ("uint" or "int", false) => $"v[{i}].N",
            ("uint" or "int", true) => $"v[{i}].OptN",
            ("bool", false) => $"v[{i}].Bool",
            ("bool", true) => $"v[{i}].OptBool",
            (_, false) => $"({CsType(t, false)})v[{i}].O!",
            (_, true) => $"({CsType(t, true)})v[{i}].O",
        };
    }

    // ---- what is written ----

    private readonly StringBuilder records = new();
    private readonly StringBuilder asks = new();
    private readonly StringBuilder descs = new();
    private readonly Dictionary<string, List<string>> makers = new()
    {
        ["RecordMaker"] = [], ["ReplyMaker"] = [], ["ArgsMaker"] = [], ["MessageMaker"] = [],
    };

    /// <summary>
    /// Every layout, once each, in one UTF-8 string (Descs.Layouts): a
    /// record's is where it starts there and how long it is, packed in one
    /// number, which Desc reads when first used. One string of bytes, where
    /// a string each was twice the bytes, in .NET's UTF-16, and a literal of
    /// bytes each a field and a type of its own.
    /// </summary>
    private readonly StringBuilder layouts = new();
    private readonly Dictionary<string, int> layoutAt = new();

    private string Packed(string layout)
    {
        if (layout.Length == 0)
        {
            return "0";
        }
        if (!layout.All(c => c is >= ' ' and < (char)127 && c != '"' && c != '\\'))
        {
            throw new InvalidDataException($"a layout holds what a layout may not: {layout}");
        }
        if (layout.Length >= 1 << 16)
        {
            throw new InvalidDataException($"a layout is too long: {layout[..60]}…");
        }
        if (!layoutAt.TryGetValue(layout, out var at))
        {
            at = layouts.Length;
            layoutAt[layout] = at;
            layouts.Append(layout);
        }
        return $"{((long)at << 16) | (long)layout.Length}";
    }

    private static IReadOnlyList<FieldOf> Live(IReadOnlyList<FieldOf> fields, string name)
    {
        var l = fields.Where(f => !f.Gone).OrderBy(f => f.N).ToList();
        if (l.Select(f => f.N).Distinct().Count() != l.Count)
        {
            throw new InvalidDataException($"{name} numbers a field twice");
        }
        if (l.Select(f => f.Name).Distinct().Count() != l.Count)
        {
            throw new InvalidDataException($"{name} names a field twice");
        }
        return l;
    }

    private static IEnumerable<string> GoneLines(IReadOnlyList<FieldOf> fields) =>
        fields.Where(f => f.Gone).OrderBy(f => f.N)
            .Select(f => $"{f.N} `{f.Name}` {Shown(f.Type)}: no longer used, never sent, passed over when read");

    private static string DescName(string s) =>
        Regex.Replace(s.ToUpperInvariant(), "[^A-Z0-9]+", "_").Trim('_');

    /// <summary>
    /// A class of fields that is read (a record, a reply, a message): its
    /// readonly fields, its constructor (public, for tests and for what this
    /// window writes), Put, its layout among the Descs, and its maker's case.
    /// </summary>
    private void Class(StringBuilder o, string indent, string doc, string cls, string path, IReadOnlyList<FieldOf> fields,
        string maker, string desc, string descDecl)
    {
        var live = Live(fields, cls);
        var members = live.Select(f => Member(f.Name, cls)).ToList();
        o.Append($"{indent}/// <summary>{Xml(doc)}</summary>\n");
        o.Append($"{indent}public sealed class {cls} : WireRecord\n{indent}{{\n");
        foreach (var g in GoneLines(fields))
        {
            o.Append($"{indent}    // {g}\n");
        }
        for (var i = 0; i < live.Count; i++)
        {
            o.Append($"{indent}    /// <summary>{Doc(live[i])}</summary>\n");
            o.Append($"{indent}    public readonly {CsType(live[i].Type, live[i].Optional)} {members[i]};\n");
        }
        if (live.Count > 0)
        {
            o.Append('\n');
        }
        var ps = string.Join(", ", live.Select((f, i) => $"{CsType(f.Type, f.Optional)} {Param(members[i])}"));
        o.Append($"{indent}    public {cls}({ps}) : base(Descs.{desc})\n{indent}    {{\n");
        for (var i = 0; i < live.Count; i++)
        {
            o.Append($"{indent}        {members[i]} = {Param(members[i])};\n");
        }
        o.Append($"{indent}    }}\n\n");
        WireValues(o, indent, live, members);
        o.Append($"{indent}}}\n");
        var id = makers[maker].Count;
        makers[maker].Add($"{id} => new {path}({string.Join(", ", live.Select(Unpack))}),");
        descs.Append("    ").Append(descDecl.Replace("$LAYOUT", Packed(Layout(live))).Replace("$ID", $"{id}")).Append('\n');
    }

    private static void WireValues(StringBuilder o, string indent, IReadOnlyList<FieldOf> live, IReadOnlyList<string> members)
    {
        o.Append($"{indent}    internal override void WireValues(Slot[] v)\n{indent}    {{\n");
        for (var i = 0; i < live.Count; i++)
        {
            o.Append($"{indent}        v[{i}] = Slot.Of({members[i]});\n");
        }
        o.Append($"{indent}    }}\n");
    }

    /// <summary>
    /// A request's arguments: every one may be left out, and each is given by
    /// name where the request is made (`new Asks.Files(path: p)`), null where
    /// left out. A request is made whole and never changed after: its fields
    /// are readonly, so nothing sets one later, and nothing given to one
    /// request can go with another. An argument given by its place alone,
    /// where two of one type could swap places, fails
    /// TypedTest.EveryRequestIsMadeWithItsArgumentsNamed.
    /// </summary>
    private void ArgsClass(RequestOf q, string cls, string reply, string desc)
    {
        var live = Live(q.Args, q.Name);
        if (live.Any(f => !f.Optional))
        {
            throw new InvalidDataException($"{q.Name} has an argument always sent: a constructor would take it");
        }
        var members = live.Select(f => Member(f.Name, cls)).ToList();
        var about = string.Join("; ", new[]
        {
            $"`{q.Name}` ({q.N})",
            q.Own ? "the node's own" : null,
            q.Stream ? "a stream follows" : null,
            q.Page != "whole" ? $"pages {q.Page} through {string.Join(", ", q.Lists.Select(l => l.Name))}" : null,
        }.OfType<string>());
        var o = asks;
        o.Append($"\n    /// <summary>{Xml(about)}</summary>\n");
        o.Append($"    public sealed class {cls} : Args<{reply}>\n    {{\n");
        foreach (var g in GoneLines(q.Args))
        {
            o.Append($"        // {g}\n");
        }
        for (var i = 0; i < live.Count; i++)
        {
            o.Append($"        /// <summary>{Doc(live[i])}</summary>\n");
            o.Append($"        public readonly {CsType(live[i].Type, true)} {members[i]};\n");
        }
        if (live.Count > 0)
        {
            o.Append('\n');
        }
        var ps = string.Join(", ", live.Select((f, i) => $"{CsType(f.Type, true)} {Param(members[i])} = null"));
        o.Append($"        public {cls}({ps}) : base(Descs.{desc})\n        {{\n");
        for (var i = 0; i < live.Count; i++)
        {
            o.Append($"            {members[i]} = {Param(members[i])};\n");
        }
        o.Append("        }\n\n");
        WireValues(o, "    ", live, members);
        o.Append("    }\n");
        // Made from values only to ask the next page (Wire.From): a request
        // that does not page is made by the window alone, and has no case.
        var id = -1;
        if (q.Page != "whole")
        {
            id = makers["ArgsMaker"].Count;
            var sets = string.Join(", ", live.Select((f, i) => $"{Param(members[i])}: {Unpack(f with { Optional = true }, i)}"));
            makers["ArgsMaker"].Add($"{id} => new Asks.{cls}({sets}),");
        }
        var page = "Page." + char.ToUpperInvariant(q.Page[0]) + q.Page[1..];
        var lists = string.Join(",", q.Lists.Select(l => l.Name));
        foreach (var a in q.OnePage)
        {
            if (!live.Any(f => f.Name == a))
            {
                throw new InvalidDataException($"{q.Name} asks one page by {a}, which it has no argument of");
            }
        }
        if (q.Page == "before" && live.FirstOrDefault(f => f.Name == "before") is not { Type.Is: "ref", Form: "id" })
        {
            throw new InvalidDataException($"{q.Name} pages back from the newest without `before` an id: Wire.cs pages so");
        }
        var replyDesc = reply == "Done" ? "Desc.Done" : $"{desc}_REPLY";
        descs.Append($"    internal static readonly RequestDesc<{reply}> {desc} = new({q.N}, {Quoted(q.Name)}, {page}, " +
            $"{Quoted(lists)}, {Quoted(string.Join(",", q.OnePage))}, {replyDesc}, {(q.Stream ? "true" : "false")}, " +
            $"{(q.Own ? "true" : "false")}, {Packed(Layout(live))}, ArgsMaker.One, {id});\n");
    }

    private void Streams(string name, string doc, IReadOnlyList<MessageOf> messages, string prefix)
    {
        records.Append($"\n    /// <summary>{Xml(doc)}</summary>\n");
        records.Append($"    public static class {name}\n    {{\n");
        var ds = new List<string>();
        foreach (var m in messages.OrderBy(m => m.N))
        {
            var cls = ClassName(m.Name);
            var d = prefix + DescName(m.Name);
            ds.Add($"Descs.{d}");
            Class(records, "        ", $"`{m.Name}` ({m.N})", cls, $"Records.{name}.{cls}", m.Fields, "MessageMaker", d,
                $"internal static readonly MessageDesc<Records.{name}.{cls}> {d} = new({m.N}, {Quoted(m.Name)}, $LAYOUT, MessageMaker.One, $ID);");
            records.Append('\n');
        }
        records.Append("        /// <summary>Every kind, to read one by.</summary>\n");
        records.Append($"        internal static readonly MessageDesc[] Kinds = [{string.Join(", ", ds)}];\n");
        records.Append("    }\n");
    }

    private IEnumerable<string> Header(string sha) =>
    [
        $"// Generated from interface/interface.bin ({from}; sha-256 {sha})",
        "// by generator/ (dotnet run --project generator -- write .). Do not change it by hand:",
        "// every build of Cardinal.Core checks it is what interface.bin gives (CheckGenerated).",
        "// Its strings are the interface's own names, never shown to a person:",
        "// glossary:technical-begin",
        "",
        "#nullable enable",
        "",
        "namespace Cardinal.Core.Typed;",
    ];

    /// <summary>The two files, by name.</summary>
    public IReadOnlyDictionary<string, string> Files()
    {
        var sha = Convert.ToHexStringLower(SHA256.HashData(bin));
        foreach (var l in Header(sha))
        {
            records.Append(l).Append('\n');
            asks.Append(l).Append('\n');
        }
        records.Append("""

            /// <summary>The records the replies, events and frames hold, by the tables' names, each its fields.</summary>
            public static class Records
            {
            """);
        foreach (var r in Held)
        {
            records.Append('\n');
            var cls = RecordClass[r.Name];
            var d = "R_" + DescName(r.Name);
            Class(records, "    ", $"*{r.Name}*", cls, $"Records.{cls}", r.Fields, "RecordMaker", d,
                $"internal static readonly Desc<Records.{cls}> {d} = new({Quoted(r.Name)}, $LAYOUT, RecordMaker.One, $ID);");
        }
        asks.Append("""

            /// <summary>
            /// Every request answered (`apps.md`, and the node's own), by number: each its
            /// arguments, any of them left out (null) until set.
            /// </summary>
            public static class Asks
            {
            """);
        asks.Append('\n');
        var names = new HashSet<string>();
        foreach (var q in export.Requests.OrderBy(q => q.N))
        {
            if (q.Gone)
            {
                asks.Append($"\n    // {q.N} `{q.Name}`: no longer answered\n");
                continue;
            }
            if (q.Tooling)
            {
                asks.Append($"\n    // {q.N} `{q.Name}`: the node's tooling, which no window asks\n");
                continue;
            }
            var cls = ClassName(q.Name);
            if (!names.Add(cls) || Taken.Contains(cls) && cls is not ("CallMedia" or "Watch"))
            {
                throw new InvalidDataException($"requests named alike: {cls}");
            }
            if (q.Page is not ("whole" or "after" or "before"))
            {
                throw new InvalidDataException($"{q.Name} pages {q.Page}");
            }
            var d = "Q_" + DescName(q.Name);
            var hasReply = q.Reply.Any(f => !f.Gone);
            if (hasReply)
            {
                // A reply is named for its request, as the node names it
                // (`HelloReply`): its fields are often named as the request is.
                var reply = cls + "Reply";
                if (RecordClass.ContainsValue(reply))
                {
                    throw new InvalidDataException($"a record is named as {q.Name}'s reply: {reply}");
                }
                records.Append('\n');
                Class(records, "    ", $"What `{q.Name}` answers, from key 2.", reply, $"Records.{reply}", q.Reply, "ReplyMaker",
                    d + "_REPLY",
                    $"internal static readonly Desc<Records.{reply}> {d}_REPLY = new({Quoted(q.Name + " reply")}, $LAYOUT, ReplyMaker.One, $ID);");
            }
            ArgsClass(q, cls, hasReply ? $"Records.{cls}Reply" : "Done", d);
        }
        asks.Append("}\n");
        Streams("CallMedia", "`call-media`'s frames, by what key 0 says.", export.Frames, "F_");
        Streams("Watch", "`watch`'s events, by what key 0 says.", export.Events, "E_");
        records.Append("\n    /// <summary>What the service's program writes when asked with an option, numbered as a reply is.</summary>\n");
        records.Append("    public static class Program\n    {\n");
        var p0 = true;
        foreach (var p in export.Program)
        {
            if (!p0)
            {
                records.Append('\n');
            }
            p0 = false;
            var cls = ClassName(p.Name);
            var d = "P_" + DescName(p.Name);
            Class(records, "        ", $"`{p.Name}`", cls, $"Records.Program.{cls}", p.Reply, "ReplyMaker", d,
                $"internal static readonly Desc<Records.Program.{cls}> {d} = new({Quoted(p.Name)}, $LAYOUT, ReplyMaker.One, $ID);");
        }
        records.Append("    }\n}\n");
        // What an error says: why (key 1), and what the export says it says
        // besides its status and why, from key 2.
        var error = Live(export.Error, "error");
        if (error.Any(f => f.N < 2))
        {
            throw new InvalidDataException("an error's fields are numbered from 2, after its status and why");
        }
        // Key 1, why: always there, and text (the export's `why`).
        var errorLayout = string.Join("|", new[] { Layout([export.Why]), Layout(error) }.Where(s => s.Length > 0));
        descs.Append($"    internal static readonly Desc<Done> ERROR = new(\"error\", {Packed(errorLayout)}, DoneMaker.One, 0);\n");
        records.Append("""

            /// <summary>Every record's list of fields, as Desc reads it: `number:name:type`, `?` before a type a message may leave out.</summary>
            internal static class Descs
            {
                /// <summary>The interface these records are of, as `hello` answers it.</summary>

            """);
        records.Append($"    internal const long Version = {export.Version};\n\n");
        records.Append("    /// <summary>The most a message may be, either way, in bytes.</summary>\n");
        records.Append($"    internal const int MaxMessage = {export.MaxMessage};\n\n");
        records.Append("    /// <summary>The oldest service whose replies these records read, as `hello`'s `version` says it.</summary>\n");
        records.Append($"    internal const string MinService = {Quoted(export.MinService)};\n\n");
        records.Append("    /// <summary>What a refusal with no why is said as, where its status has no name.</summary>\n");
        records.Append($"    internal const string UnnamedStatus = {Quoted(export.UnnamedStatus)};\n\n");
        records.Append("    /// <summary>A status's name, as a tool shows it; null for one with none.</summary>\n");
        records.Append("    internal static string? StatusName(long n) => n switch\n    {\n");
        foreach (var st in export.Statuses)
        {
            records.Append($"        {st.N} => {Quoted(st.Name)},\n");
        }
        records.Append("        _ => null,\n    };\n\n");
        records.Append(descs);
        records.Append("\n    /// <summary>Every record's layout, once each, as Desc reads them: where each starts and how long, packed.</summary>\n");
        records.Append($"    internal static ReadOnlySpan<byte> Layouts => \"{layouts}\"u8;\n");
        records.Append("\n    private static readonly Dictionary<string, Desc> ByName = new()\n    {\n");
        foreach (var r in Held)
        {
            records.Append($"        [{Quoted(r.Name)}] = R_{DescName(r.Name)},\n");
        }
        records.Append("""
                };

                /// <summary>The record of this name in the tables, for the fields that hold one.</summary>
                internal static Desc Named(string name) =>
                    ByName.GetValueOrDefault(name) ?? throw new InvalidOperationException($"no record {name}");

                /// <summary>Every request answered, by number.</summary>
                internal static readonly IReadOnlyList<RequestDesc> Requests =
                [

            """);
        foreach (var q in Asked.OrderBy(q => q.N))
        {
            records.Append($"        Q_{DescName(q.Name)},\n");
        }
        records.Append("    ];\n}\n");
        // The statuses by name, for the window: what a reply's key 0 says.
        records.Append("\n/// <summary>Every status a reply's key 0 may be, by its name (`apps.md`, Errors).</summary>\n");
        records.Append("public static class Statuses\n{\n");
        foreach (var st in export.Statuses)
        {
            records.Append($"    public const long {ClassName(st.Name)} = {st.N};\n");
        }
        records.Append("}\n");
        foreach (var (name, cases) in makers)
        {
            records.Append($"\ninternal sealed class {name} : Maker\n{{\n");
            records.Append($"    internal static readonly {name} One = new();\n\n");
            records.Append("    internal override WireRecord Make(int id, Slot[] v) => id switch\n    {\n");
            foreach (var c in cases)
            {
                records.Append("        ").Append(c).Append('\n');
            }
            records.Append("        _ => throw new InvalidOperationException($\"no record {id}\"),\n    };\n}\n");
        }
        const string end = "\n// glossary:technical-end\n";
        return new Dictionary<string, string> { ["Records.cs"] = records + end, ["Asks.cs"] = asks + end };
    }
}

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length != 2 || args[0] is not ("write" or "check"))
        {
            Console.Error.WriteLine("generate write|check ROOT");
            return 2;
        }
        var root = args[1];
        var from = File.ReadAllLines(Path.Combine(root, "interface", "FROM")).FirstOrDefault()?.Trim() ?? "";
        if (!Regex.IsMatch(from, @"^node [0-9a-f]{7,40}\b"))
        {
            Console.Error.WriteLine($"interface/FROM names the node's commit the export is of, not: {from}");
            return 2;
        }
        var bin = File.ReadAllBytes(Path.Combine(root, "interface", "interface.bin"));
        IReadOnlyDictionary<string, string> files;
        try
        {
            files = new Generator(bin, from).Files();
        }
        catch (Exception e) when (e is InvalidDataException or Malformed)
        {
            Console.Error.WriteLine($"interface/interface.bin: {e.Message}");
            return 1;
        }
        var dir = Path.Combine(root, "src", "Cardinal.Core", "Wire");
        var stale = false;
        foreach (var (name, code) in files)
        {
            var path = Path.Combine(dir, name);
            if (args[0] == "write")
            {
                File.WriteAllText(path, code);
                Console.WriteLine($"wrote {path}");
            }
            else if (!File.Exists(path) || File.ReadAllText(path).Replace("\r\n", "\n") != code)
            {
                Console.Error.WriteLine($"{path} is not what interface/interface.bin gives: " +
                    "dotnet run --project generator -- write .");
                stale = true;
            }
        }
        return stale ? 1 : 0;
    }
}
