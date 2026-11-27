using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Cardinal.Core;

/// <summary>What a field of the local interface holds (apps.md, Types).</summary>
public sealed record Ty(Ty.Of Is, Ty? Item = null, string? Record = null, bool Gone = false)
{
    public enum Of
    {
        Text,
        Bytes,
        Uint,
        Int,
        Bool,
        /// <summary>
        /// A name or the start of an id in hex, as text; or the bytes of an
        /// id, which name that id and nothing else.
        /// </summary>
        Ref,
        /// <summary>A small uint, or the 32 bytes that name a kind.</summary>
        Kind,
        /// <summary>An int or text (`int or text`).</summary>
        Scalar,
        List,
        Record,
    }

    public bool IsList => Is == Of.List;

    /// <summary>A type as the tables write it: `uint`, `[text]`, `*device*`, `[*device*] (no longer used)`.</summary>
    public static Ty Parse(string s)
    {
        s = s.Trim();
        const string gone = "(no longer used)";
        if (s.EndsWith(gone, StringComparison.Ordinal))
        {
            return Parse(s[..^gone.Length]) with { Gone = true };
        }
        if (s.StartsWith('[') && s.EndsWith(']'))
        {
            return new Ty(Of.List, Parse(s[1..^1]));
        }
        if (s.Length > 2 && s.StartsWith('*') && s.EndsWith('*'))
        {
            return new Ty(Of.Record, Record: s[1..^1]);
        }
        return new Ty(s switch
        {
            "text" => Of.Text,
            "bytes" => Of.Bytes,
            "uint" => Of.Uint,
            "int" => Of.Int,
            "bool" => Of.Bool,
            "ref" => Of.Ref,
            "kind" => Of.Kind,
            "int or text" => Of.Scalar,
            _ => throw new FormatException($"no type {s}"),
        });
    }
}

/// <summary>A numbered field: of a request, a reply, a record, an event or a frame.</summary>
public sealed record FieldSpec(ulong N, string Name, Ty Ty);

/// <summary>How a request's answer comes in pages (apps.md, Pages).</summary>
public enum Paging
{
    /// <summary>Whole, in one reply.</summary>
    Whole,
    /// <summary>`after`, how many items came before the page, through the reply's lists in turn.</summary>
    After,
    /// <summary>`before`, back from the newest of the one list, oldest first in each page.</summary>
    Before,
}

/// <summary>A request: its number, name, arguments and reply's fields, and how it pages.</summary>
public sealed record RequestSpec(ulong N, string Name, IReadOnlyList<FieldSpec> Args, IReadOnlyList<FieldSpec> Reply, bool Gone)
{
    public Paging Paging => Args.Any(a => a.Name == "before") ? Paging.Before
        : Args.Any(a => a.Name == "after") ? Paging.After
        : Paging.Whole;

    /// <summary>The reply's lists, in the order of their numbers: what a page holds some of.</summary>
    public IEnumerable<FieldSpec> Lists => Reply.Where(f => f.Ty.IsList && !f.Ty.Gone).OrderBy(f => f.N);

    /// <summary>The argument in use of that name: one no longer used may have had the name before it.</summary>
    public FieldSpec? Arg(string name) => Interface.InUse(Args, name);
}

/// <summary>
/// The local interface (apps.md#the-local-interface): each message one
/// record in the base encoding, with numbered fields. Inside the window, as
/// inside the service, a request and its reply are trees with the tables'
/// names (`cmd` names the request), and a key, an id or a hash is held as
/// its hex; this turns one form into the other at the edge, from the
/// spec's own tables (LocalInterface.txt).
/// </summary>
public static class Interface
{
    /// <summary>A reply's key 0, when the request was done.</summary>
    public const long Ok = 0;

    /// <summary>The errors a reply's key 0 may be (apps.md), by number.</summary>
    public const long Failed = 1, MalformedRequest = 2, UnknownRequest = 3, TooLarge = 4, NeedsWords = 5, NeedsFor = 6;

    /// <summary>A message is at most this long.</summary>
    public const int MaxMessage = 262_144;

    /// <summary>The frames of `call-media`, both ways: key 0, and their fields.</summary>
    public const long Audio = 1, Frame = 2, Viewport = 3, Level = 4, Asked = 5, Key = 6, Camera = 7;

    /// <summary>A frame's fields; in a group a picture says its size (1 small, 2 large), as a key picture asked for does.</summary>
    public const ulong FrameData = 1, FrameFormat = 2, FrameFrom = 3, FrameSize = 4;

    /// <summary>A viewport's width and height (basics/video.md); its `from` is <see cref="FrameFrom"/>.</summary>
    public const ulong ViewportWidth = 1, ViewportHeight = 2;

    /// <summary>
    /// In a group (basics/video.md, "Groups"): the level a window asks of the
    /// sender `from` (0 none, 1 small, 2 large), and which sizes of its own
    /// pictures are asked for.
    /// </summary>
    public const ulong LevelLevel = 1, AskedSmall = 1, AskedLarge = 2;

    /// <summary>From the window: whether this person's camera is on (basics/video.md, "Cameras").</summary>
    public const ulong CameraOn = 1;

    /// <summary>The event of `watch`: something changed.</summary>
    public const long Changed = 1;

    /// <summary>
    /// How a `ref` that is an id the window was given goes in a request
    /// while the window holds it: this mark, then the id's hex. It goes as
    /// the id's bytes, which name that id and nothing else; any other text
    /// goes as text, a name or the start of an id as a person types them,
    /// however much it looks like hex. The service marks one the same way.
    /// </summary>
    public const char Exact = '\0';

    private sealed record Tables(
        IReadOnlyDictionary<string, RequestSpec> ByName,
        IReadOnlyDictionary<string, IReadOnlyList<FieldSpec>> Records,
        IReadOnlyList<(string Stream, long N, string Name, IReadOnlyList<FieldSpec> Fields)> Streams,
        IReadOnlyDictionary<string, IReadOnlyList<FieldSpec>> Program,
        IReadOnlyList<FieldSpec> ErrorFields);

    private static readonly Lazy<Tables> Loaded = new(() => Read(Text()));

    /// <summary>The tables as the spec writes them, carried in this assembly.</summary>
    public static string Text()
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("LocalInterface.txt")
            ?? throw new InvalidOperationException("LocalInterface.txt is not in the assembly");
        return new StreamReader(s).ReadToEnd();
    }

    private static readonly Regex FieldRe = new(@"(\d+) `([^`]+)` ([^,]+?)\s*(?:,|$)", RegexOptions.Compiled);

    public static IReadOnlyList<FieldSpec> Fields(string cell) =>
        FieldRe.Matches(cell.Trim()).Select(m => new FieldSpec(
            ulong.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), m.Groups[2].Value, Ty.Parse(m.Groups[3].Value)))
        .ToList();

    private static Tables Read(string text)
    {
        var requests = new Dictionary<string, RequestSpec>();
        var records = new Dictionary<string, IReadOnlyList<FieldSpec>>();
        var streams = new List<(string, long, string, IReadOnlyList<FieldSpec>)>();
        var program = new Dictionary<string, IReadOnlyList<FieldSpec>>();
        foreach (var line in text.Split('\n').Select(l => l.Trim()).Where(l => l.StartsWith('|')))
        {
            var cells = line.Trim('|').Split('|').Select(c => c.Trim()).ToArray();
            if (cells.Length == 4 && long.TryParse(cells[0], out var n))
            {
                var name = Regex.Match(cells[1], "`([^`]+)`").Groups[1].Value;
                requests[name] = new RequestSpec((ulong)n, name, Fields(cells[2]), Fields(cells[3]),
                    cells[1].Contains("(no longer answered)", StringComparison.Ordinal));
            }
            else if (cells.Length == 2 && cells[0].StartsWith('*'))
            {
                records[cells[0].Trim('*')] = Fields(cells[1]);
            }
            else if (cells.Length == 4 && cells[0].StartsWith('`') && long.TryParse(cells[1], out var k))
            {
                streams.Add((cells[0].Trim('`'), k, cells[2], Fields(cells[3])));
            }
            else if (cells.Length == 2 && cells[0].StartsWith("`--", StringComparison.Ordinal))
            {
                program[cells[0].Trim('`')] = Fields(cells[1]);
            }
        }
        return new Tables(requests, records, streams, program, ErrorFieldsIn(text));
    }

    /// <summary>
    /// The fields an error may carry after key 1, as "What an error says"
    /// lists them: in the sentence after its colon.
    /// </summary>
    private static IReadOnlyList<FieldSpec> ErrorFieldsIn(string text)
    {
        var at = text.IndexOf("##### What an error says", StringComparison.Ordinal);
        if (at < 0)
        {
            return [];
        }
        var section = text[at..].Split("\n\n").Skip(1).FirstOrDefault() ?? "";
        var said = string.Join(' ', section.Split('\n').Select(l => l.Trim()));
        var colon = said.IndexOf(": ", StringComparison.Ordinal);
        var end = colon < 0 ? -1 : said.IndexOf(". ", colon, StringComparison.Ordinal);
        return colon < 0 ? [] : Fields(end < 0 ? said[(colon + 2)..].TrimEnd('.') : said[(colon + 2)..end]);
    }

    /// <summary>The request of that name, answered or no longer answered; null if there is none.</summary>
    public static RequestSpec? Request(string name) => Loaded.Value.ByName.GetValueOrDefault(name);

    public static IEnumerable<RequestSpec> Requests => Loaded.Value.ByName.Values;

    /// <summary>A record's fields, by the name the tables give it.</summary>
    public static IReadOnlyList<FieldSpec>? Record(string name) => Loaded.Value.Records.GetValueOrDefault(name);

    public static IEnumerable<string> RecordNames => Loaded.Value.Records.Keys;

    /// <summary>What the service's program writes when asked with an option (`--store`, `--clear`); null if it says nothing of it.</summary>
    public static IReadOnlyList<FieldSpec>? Program(string option) => Loaded.Value.Program.GetValueOrDefault(option);

    /// <summary>The fields an error's reply may carry after key 1 (`at`, `id`).</summary>
    public static IReadOnlyList<FieldSpec> ErrorFields => Loaded.Value.ErrorFields;

    /// <summary>The field in use of that name, of a request, a reply or a record.</summary>
    public static FieldSpec? InUse(IReadOnlyList<FieldSpec> fields, string name) =>
        fields.FirstOrDefault(f => f.Name == name && !f.Ty.Gone);

    /// <summary>An id the window was given, as a `ref` it sends: that id and nothing else. Nothing given is no id.</summary>
    public static string Id(string hex) => hex.Length == 0 || hex[0] == Exact ? hex : Exact + hex;

    /// <summary>A `ref` as the window shows or compares it: an id without its mark, text as it is.</summary>
    public static string Unmarked(string? r) => r is { Length: > 0 } && r[0] == Exact ? r[1..] : r ?? "";

    /// <summary>
    /// An id as the way by name held it, read into the model's bytes: the
    /// bytes of its hex, or, for an id a test made up that is not hex ("g1"),
    /// the bytes of its text; nothing is none. The readers by name read ids
    /// with it, and nothing in the window reads one by name.
    /// </summary>
    public static Cardinal.Core.Id IdIn(string held) => Cardinal.Core.Id.TryHex(held, out var id)
        ? id : new Cardinal.Core.Id(System.Text.Encoding.UTF8.GetBytes(held));

    /// <summary>
    /// An id's bytes as the window's model holds them while it keys by hex:
    /// the hex a person is shown, or the model compares. The typed records
    /// hold the bytes themselves.
    /// </summary>
    public static string Hex(byte[] id) => Convert.ToHexStringLower(id);

    /// <summary>
    /// A `ref` as a typed request sends it, from one the window holds as
    /// the way by name held it: an id it was given, marked (<see cref="Id"/>),
    /// goes as that id's bytes; any other text as text.
    /// </summary>
    public static Typed.Ref AsRef(string held, string? at = null)
    {
        if (held.Length == 0 || held[0] != Exact)
        {
            return new Typed.Ref.Typed(held);
        }
        try
        {
            return new Typed.Ref.Id(Convert.FromHexString(held.AsSpan(1)));
        }
        catch (FormatException)
        {
            // Refused when sent, in the words the way by name refused it then,
            // where the request and field are given.
            return new Typed.Ref.NotHex(held, at ?? "An id");
        }
    }

    /// <summary>An id the window was given, in hex, as a typed request names it: that id and nothing else.</summary>
    public static Typed.Ref IdOf(string hex) => AsRef(Id(hex));

    /// <summary>The same, naming the request and field (`say.who`) in the words a bad one is refused in, as by name.</summary>
    public static Typed.Ref IdOf(string hex, string at) => AsRef(Id(hex), at);

    /// <summary>
    /// The bytes of an id the window holds in hex, for a field of bytes:
    /// refused, where it is not hex, in the words the way by name refused it.
    /// </summary>
    public static byte[] BytesOf(string hex, string at) => Hex(hex, at);

    /// <summary>Whether an id's bytes are the id the window holds in hex (lower case, as it is given): nothing is made to tell.</summary>
    public static bool Same(byte[] id, string? hex)
    {
        if (hex == null || hex.Length != id.Length * 2)
        {
            return false;
        }
        for (var i = 0; i < id.Length; i++)
        {
            if (Nibble(hex[2 * i]) != id[i] >> 4 || Nibble(hex[2 * i + 1]) != (id[i] & 15))
            {
                return false;
            }
        }
        return true;
    }

    private static int Nibble(char c) => c is >= '0' and <= '9' ? c - '0' : c is >= 'a' and <= 'f' ? c - 'a' + 10 : -1;

    /// <summary>The events or frames of a stream: key 0, name and fields.</summary>
    public static IEnumerable<(long N, string Name, IReadOnlyList<FieldSpec> Fields)> Stream(string stream) =>
        Loaded.Value.Streams.Where(s => s.Stream == stream).Select(s => (s.N, s.Name, s.Fields));

    /// <summary>The request a tree names in `cmd`. Throws if this interface has none such that is answered.</summary>
    public static RequestSpec Of(JsonObject request)
    {
        var name = request["cmd"]?.GetValue<string>() ?? "";
        var spec = Request(name);
        if (spec == null || spec.Gone)
        {
            throw new ServiceError($"Cardinal has no request “{name}”.");
        }
        return spec;
    }

    /// <summary>A request as a message: `cmd` and its arguments by name.</summary>
    public static byte[] Encode(JsonObject request)
    {
        var spec = Of(request);
        var r = new Value.Record().With(0, (long)spec.N);
        foreach (var (key, v) in request)
        {
            if (key == "cmd" || v == null)
            {
                continue;
            }
            var f = spec.Arg(key) ?? throw new ServiceError($"{spec.Name} has no argument “{key}”.");
            r[f.N] = ToWire(f.Ty, v, $"{spec.Name}.{key}");
        }
        return r.Encode();
    }

    /// <summary>
    /// A reply off the wire, by name, from key 2 on. A reply that was not
    /// done throws <see cref="ServiceError"/> with why, in the service's words.
    /// </summary>
    public static JsonObject Decode(RequestSpec spec, byte[] message) =>
        Said(spec.Reply, message, spec.Name);

    /// <summary>
    /// What the service's program wrote when asked with `option`: one
    /// record, numbered as a reply is, by name. One that says it was not
    /// done throws <see cref="ServiceError"/> with why, as a reply does.
    /// </summary>
    public static JsonObject DecodeProgram(string option, byte[] said) =>
        Said(Program(option) ?? throw new ServiceError($"Cardinal's program has no option {option}."), said, option);

    private static JsonObject Said(IReadOnlyList<FieldSpec> fields, byte[] message, string what)
    {
        var r = Record(message, what);
        var status = r.Uint(0) ?? throw new ServiceError($"The answer to {what} had no status.");
        if (status != Ok)
        {
            var why = (r[1] as Value.Text)?.S is { Length: > 0 } said ? said : StatusName(status);
            // Which item, of error 4 to a page: by its place and its id.
            var item = Named(ErrorFields, r, 2, what);
            throw new ServiceError(why)
            {
                Status = status,
                NeedsWords = status == NeedsWords,
                NeedsFor = status == NeedsFor,
                At = item["at"] is JsonValue a && a.TryGetValue<long>(out var n) ? n : null,
                ItemId = item["id"]?.GetValue<string>() is { } id ? Convert.FromHexString(id) : null,
            };
        }
        return Named(fields, r, 2, what);
    }

    /// <summary>What a tool says of a status with no words of its own.</summary>
    public static string StatusName(long status) => status switch
    {
        Ok => "ok",
        Failed => "failed",
        MalformedRequest => "malformed",
        UnknownRequest => "unknown request",
        TooLarge => "too large",
        NeedsWords => "needs words",
        NeedsFor => "needs for",
        _ => $"error {status}",
    };

    /// <summary>One message as a record. Throws <see cref="ServiceError"/> if it is not one.</summary>
    public static Value.Record Record(byte[] message, string what)
    {
        try
        {
            return Value.Decode(message) as Value.Record
                ?? throw new ServiceError($"The answer to {what} was not a record.");
        }
        catch (Malformed e)
        {
            throw new ServiceError($"The answer to {what} was not one record ({e.Rule}).");
        }
    }

    /// <summary>A record's fields that the tables name, from key `first` on; others, and those no longer used, are left out.</summary>
    public static JsonObject Named(IReadOnlyList<FieldSpec> fields, Value.Record r, ulong first, string at)
    {
        var o = new JsonObject();
        foreach (var (key, v) in r.Fields)
        {
            if (key < first)
            {
                continue;
            }
            var f = fields.FirstOrDefault(x => x.N == key);
            if (f == null || f.Ty.Gone)
            {
                continue;
            }
            o[f.Name] = FromWire(f.Ty, v, $"{at}.{f.Name}");
        }
        return o;
    }

    private static ServiceError Wrong(string at, string what) => new($"{at} should be {what}.");

    private static long Number(JsonNode v, string at)
    {
        if (v is JsonValue x)
        {
            if (x.TryGetValue<long>(out var l))
            {
                return l;
            }
            if (x.TryGetValue<int>(out var i))
            {
                return i;
            }
            if (x.TryGetValue<uint>(out var u))
            {
                return u;
            }
            if (x.TryGetValue<ulong>(out var ul) && ul <= long.MaxValue)
            {
                return (long)ul;
            }
            if (x.TryGetValue<JsonElement>(out var e) && e.TryGetInt64(out var el))
            {
                return el;
            }
        }
        throw Wrong(at, "a whole number");
    }

    private static string String(JsonNode v, string at) =>
        v.GetValueKind() == JsonValueKind.String ? v.GetValue<string>() : throw Wrong(at, "text");

    private static byte[] Hex(JsonNode v, string at) => Hex(String(v, at), at);

    private static byte[] Hex(string s, string at)
    {
        try
        {
            return Convert.FromHexString(s);
        }
        catch (FormatException)
        {
            throw Wrong(at, "the hex of bytes");
        }
    }

    /// <summary>A value held by name, in its form on the wire.</summary>
    public static Value ToWire(Ty ty, JsonNode v, string at)
    {
        if (ty.Gone)
        {
            throw new ServiceError($"{at} is no longer used.");
        }
        var kind = v.GetValueKind();
        switch (ty.Is)
        {
            case Ty.Of.Text:
                return new Value.Text(String(v, at));
            case Ty.Of.Bytes:
                return new Value.Bytes(Hex(v, at));
            case Ty.Of.Uint:
                var n = Number(v, at);
                return n >= 0 ? new Value.Int(n) : throw Wrong(at, "an unsigned integer");
            case Ty.Of.Int:
                return new Value.Int(Number(v, at));
            case Ty.Of.Bool:
                return kind switch
                {
                    JsonValueKind.True => Value.Of(true),
                    JsonValueKind.False => Value.Of(false),
                    _ => throw Wrong(at, "true or false"),
                };
            case Ty.Of.Ref:
                var s = String(v, at);
                return s.Length > 0 && s[0] == Exact ? new Value.Bytes(Hex(s[1..], at)) : new Value.Text(s);
            case Ty.Of.Kind:
                return kind == JsonValueKind.Number ? new Value.Int(Number(v, at)) : new Value.Bytes(Hex(v, at));
            case Ty.Of.Scalar:
                return kind == JsonValueKind.Number ? new Value.Int(Number(v, at)) : new Value.Text(String(v, at));
            case Ty.Of.List:
                if (v is not JsonArray items)
                {
                    throw Wrong(at, "a list");
                }
                return new Value.List(items.Select((x, i) =>
                    ToWire(ty.Item!, x ?? throw Wrong($"{at}[{i}]", "a value"), $"{at}[{i}]")).ToList());
            case Ty.Of.Record:
                if (v is not JsonObject o)
                {
                    throw Wrong(at, "a record");
                }
                var fields = Record(ty.Record!) ?? throw new ServiceError($"There is no record {ty.Record}.");
                var r = new Value.Record();
                foreach (var (key, x) in o)
                {
                    if (x == null)
                    {
                        continue;
                    }
                    var f = InUse(fields, key) ?? throw new ServiceError($"{at} has no field “{key}”.");
                    r[f.N] = ToWire(f.Ty, x, $"{at}.{key}");
                }
                return r;
        }
        throw Wrong(at, ty.Is.ToString());
    }

    /// <summary>
    /// A number as the window has always read one: from any of .NET's
    /// integer types, as a number read from text would be.
    /// </summary>
    private static JsonNode Num(long n) => JsonValue.Create(JsonSerializer.SerializeToElement(n))!;

    /// <summary>A value off the wire, in the form held by name. Throws where it is not of its type.</summary>
    public static JsonNode FromWire(Ty ty, Value v, string at)
    {
        switch (ty.Is, v)
        {
            case (Ty.Of.Text, Value.Text t):
                return JsonValue.Create(t.S);
            case (Ty.Of.Bytes, Value.Bytes b):
                return JsonValue.Create(Convert.ToHexStringLower(b.B));
            case (Ty.Of.Uint, Value.Int { N: >= 0 } u):
                return Num(u.N);
            case (Ty.Of.Int, Value.Int i):
                return Num(i.N);
            case (Ty.Of.Bool, Value.Int { N: 0 or 1 } i):
                return JsonValue.Create(i.N == 1);
            case (Ty.Of.Ref or Ty.Of.Kind, Value.Bytes b):
                return JsonValue.Create(Convert.ToHexStringLower(b.B));
            case (Ty.Of.Ref or Ty.Of.Scalar, Value.Text t):
                return JsonValue.Create(t.S);
            case (Ty.Of.Kind or Ty.Of.Scalar, Value.Int i):
                return Num(i.N);
            case (Ty.Of.List, Value.List l):
                return new JsonArray(l.Items.Select((x, n) => (JsonNode?)FromWire(ty.Item!, x, $"{at}[{n}]")).ToArray());
            case (Ty.Of.Record, Value.Record r):
                var fields = Record(ty.Record!) ?? [];
                return Named(fields, r, 1, at);
        }
        throw new ServiceError($"In the service's answer, {at} should be {ty.Is.ToString().ToLowerInvariant()}.");
    }
}
