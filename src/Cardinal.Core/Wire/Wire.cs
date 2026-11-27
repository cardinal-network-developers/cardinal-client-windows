using System.Collections;
using System.Globalization;
using System.Text;

namespace Cardinal.Core.Typed;

// The typed records' shared routines: what every record generated in
// Records.cs and Asks.cs (from interface/interface.bin, by generator/) is
// written and read by. A generated record is only its fields, a
// constructor, Put (its values in the order of its fields) and its list of
// fields (Desc); measuring, writing, reading, checking, comparing, showing
// and paging are written once here, so that a record costs its fields and
// no more code. Bytes stay bytes from the pipe to the record: no tree by
// name, no hex.

/// <summary>How a request's answer comes (`apps.md`, Pages).</summary>
public enum Page { Whole, After, Before }

internal enum Code : byte { Text, Bytes, Uint, Int, Bool, Ref, Kind, Scalar, List, Record }

/// <summary>
/// What a field holds, as `interface.bin` says: text, bytes (of one length
/// where <see cref="Size"/> says), uint, int, bool, ref, kind, int or text, a
/// list of <see cref="Item"/>, or the record named <see cref="Record"/>.
/// </summary>
internal sealed class FieldType
{
    internal readonly Code Code;
    internal readonly int Size;
    internal readonly FieldType? Item;
    internal readonly string? Record;
    private Desc? desc;
    private Type? clr;

    private FieldType(Code code, int size = -1, FieldType? item = null, string? record = null) =>
        (Code, Size, Item, Record) = (code, size, item, record);

    private static readonly FieldType TextT = new(Code.Text), BytesT = new(Code.Bytes), UintT = new(Code.Uint),
        IntT = new(Code.Int), BoolT = new(Code.Bool), RefT = new(Code.Ref), KindT = new(Code.Kind), ScalarT = new(Code.Scalar);

    /// <summary>The record's list of fields, found by name once: a record may hold itself.</summary>
    internal Desc Desc => desc ??= Descs.Named(Record!);

    /// <summary>
    /// A type as a layout writes it: `T` text, `B` bytes (`B32` of 32), `U`
    /// uint, `I` int, `O` bool, `R` ref, `K` kind, `S` int or text, `L` a
    /// list of what follows, `@` the record named by the rest.
    /// </summary>
    internal static FieldType Of(string s, int at) => s[at] switch
    {
        'T' => TextT,
        'B' => at + 1 < s.Length ? new FieldType(Code.Bytes, int.Parse(s.AsSpan(at + 1), CultureInfo.InvariantCulture)) : BytesT,
        'U' => UintT,
        'I' => IntT,
        'O' => BoolT,
        'R' => RefT,
        'K' => KindT,
        'S' => ScalarT,
        'L' => new FieldType(Code.List, item: Of(s, at + 1)),
        '@' => new FieldType(Code.Record, record: s[(at + 1)..]),
        _ => throw new InvalidOperationException($"no type {s}"),
    };

    /// <summary>What a value of this type is in C#: a list's array is of its items'.</summary>
    internal Type Clr => clr ??= Code switch
    {
        Code.Text => typeof(string),
        Code.Bytes => typeof(byte[]),
        Code.Uint or Code.Int => typeof(long),
        Code.Bool => typeof(bool),
        Code.Ref => typeof(Ref),
        Code.Kind => typeof(Kind),
        Code.Scalar => typeof(Scalar),
        Code.List => typeof(IReadOnlyList<>).MakeGenericType(Item!.Clr),
        _ => Desc.RecordType,
    };

    /// <summary>An array of <paramref name="n"/> of this type, for a list of them.</summary>
    internal Array NewArray(int n) => Code switch
    {
        Code.Text => new string[n],
        Code.Bytes => new byte[n][],
        Code.Uint or Code.Int => new long[n],
        Code.Bool => new bool[n],
        Code.Ref => new Ref[n],
        Code.Kind => new Kind[n],
        Code.Scalar => new Scalar[n],
        Code.Record => Desc.NewArray(n),
        _ => Array.CreateInstance(Clr, n),
    };

    /// <summary>How the tables write it: `uint`, `[text]`, `*call*`.</summary>
    public override string ToString() => Code switch
    {
        Code.List => $"[{Item}]",
        Code.Record => $"*{Record}*",
        Code.Scalar => "int or text",
        Code.Bytes when Size >= 0 => $"bytes ({Size})",
        _ => Code.ToString().ToLowerInvariant(),
    };
}

/// <summary>A field: its number, its name in the tables, what it holds, and whether a message may leave it out.</summary>
internal sealed record FieldDesc(int N, string Name, FieldType Type, bool Optional);

/// <summary>
/// One field's value, as a record lays out its values: a number (uint, int,
/// bool) in <see cref="N"/>, anything else in <see cref="O"/>; a field left
/// out is the default, with nothing in <see cref="O"/>.
/// </summary>
internal readonly struct Slot
{
    private static readonly object Number = new();

    internal readonly long N;
    internal readonly object? O;

    private Slot(long n, object? o) => (N, O) = (n, o);

    internal bool Has => O != null;

    internal long? OptN => O == null ? null : N;

    internal bool Bool => N != 0;

    internal bool? OptBool => O == null ? null : N != 0;

    internal static Slot Of(long n) => new(n, Number);

    internal static Slot Of(long? n) => n is { } x ? new(x, Number) : default;

    internal static Slot Of(bool b) => new(b ? 1 : 0, Number);

    internal static Slot Of(bool? b) => b is { } x ? Of(x) : default;

    internal static Slot Of(object? o) => o == null ? default : new(0, o);
}

/// <summary>What makes each record of a kind from its values: one switch for all of them, by its place in Descs.</summary>
internal abstract class Maker
{
    internal abstract WireRecord Make(int id, Slot[] v);
}

internal sealed class DoneMaker : Maker
{
    internal static readonly DoneMaker One = new();

    internal override WireRecord Make(int id, Slot[] v) => Done.One;
}

/// <summary>
/// A record's list of fields, by number: its layout, `number:name:type`
/// apart by `|`, `?` before a type a message may leave out (types as
/// <see cref="FieldType.Of"/> reads them), read once when first used; and
/// how one is made.
/// </summary>
internal abstract class Desc(string name, long layout, Maker maker, int id)
{
    internal readonly string Name = name;
    private FieldDesc[]? fields;
    private int[]? places;

    /// <summary>The reply of every request that answers only that it was done.</summary>
    internal static readonly Desc<Done> Done = new("done", 0, DoneMaker.One, 0);

    internal FieldDesc[] Fields => fields ??= Parse(layout);

    /// <summary>Its layout, from where it is in Descs.Layouts: the high bits where it starts, the low 16 its length.</summary>
    private static FieldDesc[] Parse(long packed) => (packed & 0xffff) == 0
        ? []
        : Encoding.UTF8.GetString(Descs.Layouts.Slice((int)(packed >> 16), (int)(packed & 0xffff))).Split('|').Select(f =>
        {
            var a = f.IndexOf(':');
            var b = f.IndexOf(':', a + 1);
            var optional = f[b + 1] == '?';
            return new FieldDesc(int.Parse(f.AsSpan(0, a), CultureInfo.InvariantCulture), f[(a + 1)..b],
                FieldType.Of(f, optional ? b + 2 : b + 1), optional);
        }).ToArray();

    /// <summary>The place in <see cref="Fields"/> of each number, plus one; 0 for a number not declared.</summary>
    private int[] Places => places ??= MakePlaces();

    private int[] MakePlaces()
    {
        var p = new int[(Fields.Length == 0 ? 0 : Fields.Max(f => f.N)) + 1];
        for (var i = 0; i < Fields.Length; i++)
        {
            p[Fields[i].N] = i + 1;
        }
        return p;
    }

    /// <summary>The place of the field of this number; -1 where there is none.</summary>
    internal int Place(ulong key) => key < (ulong)Places.Length ? Places[key] - 1 : -1;

    /// <summary>The place of the field of this name; -1 where there is none.</summary>
    internal int IndexOf(string field) => Array.FindIndex(Fields, f => f.Name == field);

    internal WireRecord Make(Slot[] v) => maker.Make(id, v);

    internal abstract Array NewArray(int count);

    internal abstract Type RecordType { get; }
}

internal sealed class Desc<R>(string name, long layout, Maker maker, int id) : Desc(name, layout, maker, id)
    where R : WireRecord
{
    internal override Array NewArray(int count) => new R[count];

    internal override Type RecordType => typeof(R);
}

/// <summary>A message of a stream (`watch`'s events, `call-media`'s frames): its number is key 0.</summary>
internal abstract class MessageDesc(long n, string name, long layout, Maker maker, int id) : Desc(name, layout, maker, id)
{
    internal readonly long N = n;
}

internal sealed class MessageDesc<R>(long n, string name, long layout, Maker maker, int id)
    : MessageDesc(n, name, layout, maker, id)
    where R : WireRecord
{
    internal override Array NewArray(int count) => new R[count];

    internal override Type RecordType => typeof(R);
}

/// <summary>
/// A request: its number and name, how its answer pages and through which
/// of the reply's lists (apart by commas), its reply's fields, whether a
/// stream follows it, and its arguments' fields (this list).
/// </summary>
internal abstract class RequestDesc(long n, string name, Page page, string lists, string onePage, bool stream, bool own,
    long layout, Maker maker, int id) : Desc(name, layout, maker, id)
{
    internal readonly long N = n;
    internal readonly Page Page = page;
    internal readonly bool Stream = stream;
    internal readonly bool Own = own;
    private int[]? listsAt;
    private int[]? onePageAt;

    /// <summary>
    /// The arguments that ask for one page when any is given (the export's
    /// `one_page`: its cursor and `limit`), by place; otherwise the asker
    /// asks page after page.
    /// </summary>
    internal int[] OnePage => onePageAt ??= onePage.Split(',', StringSplitOptions.RemoveEmptyEntries)
        .Select(a => IndexOf(a) is >= 0 and var i ? i : throw new InvalidOperationException($"{Name} has no {a}"))
        .ToArray();

    internal abstract Desc ReplyDesc { get; }

    /// <summary>The arguments' cursors and limit, and the reply's `more` and `next`, by place; -1 where there is none.</summary>
    internal int After => IndexOf("after");

    internal int Before => IndexOf("before");

    internal int Limit => IndexOf("limit");

    internal int More => ReplyDesc.IndexOf("more");

    internal int Next => ReplyDesc.IndexOf("next");

    /// <summary>The reply's lists a page holds some of, by place, in the order the export gives them.</summary>
    internal int[] Lists => listsAt ??= lists.Split(',', StringSplitOptions.RemoveEmptyEntries)
        .Select(l => ReplyDesc.IndexOf(l) is >= 0 and var i ? i : throw new InvalidOperationException($"{Name} pages {l}"))
        .ToArray();

    internal override Array NewArray(int count) => throw new InvalidOperationException("a request is not in a list");

    internal override Type RecordType => typeof(WireRecord);
}

internal sealed class RequestDesc<R>(long n, string name, Page page, string lists, string onePage, Desc<R> reply, bool stream,
    bool own, long layout, Maker maker, int id) : RequestDesc(n, name, page, lists, onePage, stream, own, layout, maker, id)
    where R : WireRecord
{
    internal readonly Desc<R> Reply = reply;

    internal override Desc ReplyDesc => Reply;
}

/// <summary>
/// A record of the interface: its fields, and their values laid out in the
/// order of its <see cref="Desc"/>'s fields. Two are equal where their
/// values are, bytes and lists by what is in them; its text is the text
/// rendering with the tables' names.
/// </summary>
public abstract class WireRecord
{
    internal readonly Desc WireDesc;

    private protected WireRecord(Desc desc) => WireDesc = desc;

    /// <summary>Its values into <paramref name="v"/>, in the order of its fields.</summary>
    internal abstract void WireValues(Slot[] v);

    internal Slot[] Values()
    {
        var v = new Slot[WireDesc.Fields.Length];
        WireValues(v);
        return v;
    }

    /// <summary>The tables' name of what it is: `file`, `files reply`, `audio`.</summary>
    public string WireName => WireDesc.Name;

    public sealed override bool Equals(object? obj) =>
        obj is WireRecord o && ReferenceEquals(o.WireDesc, WireDesc) && Show.Same(WireDesc, Values(), o.Values());

    public sealed override int GetHashCode() => HashCode.Combine(WireDesc.Name, WireDesc.Fields.Length);

    /// <summary>The text rendering (`encoding.md#text-rendering`) with the tables' names, for tools and tests.</summary>
    public sealed override string ToString() => Show.Record(this);
}

/// <summary>A request's arguments, and so the request: which, its declaration says.</summary>
public abstract class Args<R> : WireRecord where R : WireRecord
{
    private protected Args(RequestDesc<R> request) : base(request)
    {
    }

    internal RequestDesc<R> Request => (RequestDesc<R>)WireDesc;

    /// <summary>The request's name, as the tables give it.</summary>
    public string RequestName => WireDesc.Name;
}

/// <summary>A reply with nothing in it but that it was done.</summary>
public sealed class Done : WireRecord
{
    internal static readonly Done One = new();

    private Done() : base(Desc.Done)
    {
    }

    internal override void WireValues(Slot[] v)
    {
    }
}

/// <summary>A ref (`apps.md`, Numbers): text a person typed, or an id's bytes, which name that id alone.</summary>
public abstract class Ref
{
    private Ref()
    {
    }

    /// <summary>A name, or the start of an id in hex, as a person types them.</summary>
    public sealed class Typed(string text) : Ref
    {
        public string Text { get; } = text;

        public override bool Equals(object? obj) => obj is Typed t && t.Text == Text;

        public override int GetHashCode() => Text.GetHashCode(StringComparison.Ordinal);

        public override string ToString() => Show.Text(Text);
    }

    /// <summary>The bytes of an id, which name that id and nothing else.</summary>
    public sealed class Id(byte[] bytes) : Ref
    {
        public byte[] Bytes { get; } = bytes;

        public override bool Equals(object? obj) => obj is Id i && i.Bytes.AsSpan().SequenceEqual(Bytes);

        public override int GetHashCode() => Bytes.Length;

        public override string ToString() => $"h'{Convert.ToHexStringLower(Bytes)}'";
    }

    /// <summary>
    /// An id the window holds that is not the hex of bytes: never sent, and
    /// refused when it would be, in the words the way by name refused it
    /// (<paramref name="at"/>, the request and field, `say.who`), at the
    /// time it refused it: when the request is sent, not when it is made.
    /// </summary>
    public sealed class NotHex(string held, string at) : Ref
    {
        public string Held { get; } = held;

        public string At { get; } = at;

        public override bool Equals(object? obj) => obj is NotHex n && n.Held == Held && n.At == At;

        public override int GetHashCode() => Held.GetHashCode(StringComparison.Ordinal);

        public override string ToString() => Show.Text(Held);
    }

    public static Ref Of(string typed) => new Typed(typed);

    public static Ref Of(byte[] id) => new Id(id);
}

/// <summary>A kind: a small number, or the bytes that name one.</summary>
public abstract class Kind
{
    private Kind()
    {
    }

    public sealed class Number(long n) : Kind
    {
        public long N { get; } = n;

        public override bool Equals(object? obj) => obj is Number k && k.N == N;

        public override int GetHashCode() => N.GetHashCode();

        public override string ToString() => N.ToString(CultureInfo.InvariantCulture);
    }

    public sealed class Named(byte[] bytes) : Kind
    {
        public byte[] Bytes { get; } = bytes;

        public override bool Equals(object? obj) => obj is Named k && k.Bytes.AsSpan().SequenceEqual(Bytes);

        public override int GetHashCode() => Bytes.Length;

        public override string ToString() => $"h'{Convert.ToHexStringLower(Bytes)}'";
    }
}

/// <summary>An int or text.</summary>
public abstract class Scalar
{
    private Scalar()
    {
    }

    public sealed class Int(long n) : Scalar
    {
        public long N { get; } = n;

        public override bool Equals(object? obj) => obj is Int k && k.N == N;

        public override int GetHashCode() => N.GetHashCode();

        public override string ToString() => N.ToString(CultureInfo.InvariantCulture);
    }

    public sealed class Text(string text) : Scalar
    {
        public string S { get; } = text;

        public override bool Equals(object? obj) => obj is Text t && t.S == S;

        public override int GetHashCode() => S.GetHashCode(StringComparison.Ordinal);

        public override string ToString() => Show.Text(S);
    }
}

/// <summary>
/// A message that is the base encoding but not what the interface declares:
/// a field of another type than its table says, one always sent that is not
/// there, bytes of the wrong length. It names the record and field.
/// </summary>
public sealed class NotAsDeclared(string why) : Exception(why);

/// <summary>Writing and reading the interface's messages.</summary>
public static class Wire
{
    /// <summary>The most a message may be, either way (the export's `max_message`).</summary>
    public const int MaxMessage = Descs.MaxMessage;

    /// <summary>The interface the records are of, as `hello` answers it.</summary>
    public const long InterfaceVersion = Descs.Version;

    private const long MaxInt = (1L << 60) - 1, MinInt = -(1L << 60);

    /// <summary>A request as a message: key 0 its number, then its arguments.</summary>
    public static byte[] Encode<R>(Args<R> args) where R : WireRecord =>
        Write(args.WireDesc, args.Values(), args.Request.N);

    /// <summary>A request as a message, whatever its reply: for a request held as any of them (an answer's).</summary>
    public static byte[] EncodeRequest(WireRecord args) => args.WireDesc is RequestDesc q
        ? Write(q, args.Values(), q.N)
        : throw new ArgumentException($"{args.WireName} is not a request's arguments");

    /// <summary>A message of a stream: key 0 what it is, then its fields.</summary>
    public static byte[] EncodeMessage(WireRecord message) =>
        message.WireDesc is MessageDesc d
            ? Write(d, message.Values(), d.N)
            : throw new ArgumentException($"{message.WireName} is not a message of a stream");

    /// <summary>A reply as the service sends one: key 0 its status (done), then its fields. For tests' services.</summary>
    public static byte[] EncodeReply(WireRecord reply) => Write(reply.WireDesc, reply.Values(), 0);

    /// <summary>
    /// The reply to <paramref name="args"/> off the wire. One that says it
    /// was not done throws <see cref="ServiceError"/>, with why in the
    /// service's words; one not in the base encoding <see cref="Malformed"/>;
    /// one not as declared <see cref="NotAsDeclared"/>.
    /// </summary>
    public static R Reply<R>(Args<R> args, ReadOnlySpan<byte> message) where R : WireRecord =>
        (R)Reply(args.Request.Reply, message);

    /// <summary>The reply to a request read off the wire (<see cref="Request"/>), for tests and tools that hold no type for it.</summary>
    public static WireRecord ReplyOf(WireRecord request, ReadOnlySpan<byte> message) =>
        request.WireDesc is RequestDesc q
            ? Reply(q.ReplyDesc, message)
            : throw new ArgumentException($"{request.WireName} is not a request's arguments");

    /// <summary>
    /// What the service's program wrote when asked with an option
    /// (`--store`, `--clear`): one record, numbered as a reply is, read as
    /// strictly. One that says it was not done throws <see cref="ServiceError"/>.
    /// </summary>
    internal static R Said<R>(Desc<R> option, ReadOnlySpan<byte> said) where R : WireRecord => (R)Reply(option, said);

    internal static WireRecord Reply(Desc desc, ReadOnlySpan<byte> message)
    {
        var r = new In(message);
        var count = r.RecordHeader();
        if (count == 0 || r.Varint() != 0)
        {
            throw new NotAsDeclared($"{desc.Name}: a reply's key 0 is its status");
        }
        var h = r.Varint();
        if ((h & 7) != 0)
        {
            throw new NotAsDeclared($"{desc.Name}: a reply's key 0 is its status");
        }
        var status = (long)(h >> 3);
        if (status != 0)
        {
            var error = Descs.ERROR;
            var e = r.Fields(error, count - 1, 0, 0, 1);
            r.End();
            var why = (string)Named(e, error, "why").O!;
            throw new ServiceError(Words(status, why))
            {
                Status = status,
                NeedsWords = status == Statuses.NeedsWords,
                NeedsFor = status == Statuses.NeedsFor,
                At = Named(e, error, "at").OptN,
                ItemId = Named(e, error, "id").O as byte[],
            };
        }
        var v = r.Fields(desc, count - 1, 0, 0, 2);
        r.End();
        return desc.Make(v);
    }

    /// <summary>
    /// What a refusal says: its why, or where that is empty, its status's
    /// name, or for a status with none the export's word for it (as the
    /// crate's `Failed::words`).
    /// </summary>
    internal static string Words(long status, string why) =>
        why.Length > 0 ? why : Descs.StatusName(status) ?? Descs.UnnamedStatus;

    /// <summary>
    /// Whether a service of this version (`hello`'s `version`) is one these
    /// records read: the export's `min_service` or later, read as the crate's
    /// `new_enough` reads it: three decimal numbers apart by dots, with no
    /// leading zeros and nothing before them, then nothing or a pre-release
    /// (`-` and dot-separated parts of letters, digits and `-`), which comes
    /// before the release of the same numbers. Anything else is not new enough.
    /// </summary>
    public static bool NewEnough(string version)
    {
        static long[]? Three(string v)
        {
            var parts = v.Split('.');
            if (parts.Length != 3)
            {
                return null;
            }
            var out_ = new long[3];
            for (var i = 0; i < 3; i++)
            {
                var p = parts[i];
                if (p.Length == 0 || p.Length > 18 || !p.All(char.IsAsciiDigit) || (p.Length > 1 && p[0] == '0'))
                {
                    return null;
                }
                out_[i] = long.Parse(p, CultureInfo.InvariantCulture);
            }
            return out_;
        }
        var dash = version.IndexOf('-');
        var (numbers, pre) = dash < 0 ? (version, null) : (version[..dash], version[(dash + 1)..]);
        var okPre = pre == null || pre.Split('.').All(part => part.Length > 0 && part.All(c => char.IsAsciiLetterOrDigit(c) || c == '-'));
        if (Three(numbers) is not { } have || Three(Descs.MinService) is not { } least || !okPre)
        {
            return false;
        }
        for (var i = 0; i < 3; i++)
        {
            if (have[i] != least[i])
            {
                return have[i] > least[i];
            }
        }
        return pre == null;
    }

    private static Slot Named(Slot[] v, Desc d, string name) => d.IndexOf(name) is >= 0 and var i ? v[i] : default;

    /// <summary>A message of a stream off the wire; null for one of a kind this window does not know.</summary>
    internal static WireRecord? Read(ReadOnlySpan<byte> message, MessageDesc[] kinds)
    {
        var r = new In(message);
        var count = r.RecordHeader();
        if (count == 0 || r.Varint() != 0)
        {
            throw new NotAsDeclared("a stream's message is named by key 0");
        }
        var h = r.Varint();
        if ((h & 7) != 0)
        {
            throw new NotAsDeclared("a stream's message is named by key 0");
        }
        var kind = Array.Find(kinds, k => (ulong)k.N == h >> 3);
        if (kind == null)
        {
            // Of a kind this window does not know: read to its end as
            // strictly as any (as the reference reads it), and passed over.
            r.Fields(Desc.Done, count - 1, 0, 0, 1);
            r.End();
            return null;
        }
        var v = r.Fields(kind, count - 1, 0, 0, 1);
        r.End();
        return kind.Make(v);
    }

    /// <summary>Which request a message is, by its number, its arguments read strictly; null for one not answered. For tests and tools.</summary>
    internal static RequestDesc? RequestOf(ReadOnlySpan<byte> message)
    {
        var r = new In(message);
        var count = r.RecordHeader();
        if (count == 0 || r.Varint() != 0)
        {
            throw new NotAsDeclared("a request is named by key 0");
        }
        var h = r.Varint();
        var q = (h & 7) == 0 ? Descs.Requests.FirstOrDefault(x => (ulong)x.N == h >> 3) : null;
        if (q == null)
        {
            return null;
        }
        r.Fields(q, count - 1, 0, 0, 1);
        r.End();
        return q;
    }

    /// <summary>The reply to a request known by its declaration alone, for tests and tools.</summary>
    internal static WireRecord ReplyTo(RequestDesc q, ReadOnlySpan<byte> message) => Reply(q.ReplyDesc, message);

    // ---- paging ----

    /// <summary>Whether <paramref name="args"/> come in pages that the asker follows: not where they ask for a page themselves.</summary>
    internal static bool Paged<R>(Args<R> args) where R : WireRecord
    {
        var q = args.Request;
        if (q.Page == Page.Whole)
        {
            return false;
        }
        var v = args.Values();
        return !q.OnePage.Any(i => v[i].Has);
    }

    /// <summary>
    /// Where to ask from to go on past the item an error 4 names, as the
    /// crate's `past_after` and `past_before` say: the place after it, where
    /// that place is no earlier than where the page asked began (`after`);
    /// or, back from the newest, before the item itself, by its id, where
    /// that is not the id the page was asked before. Nothing for any other
    /// error, nor one that does not say which item, nor one that would not
    /// move the asking on: that error is then the answer.
    /// </summary>
    internal static object? Past<R>(Args<R> args, ServiceError e) where R : WireRecord
    {
        var q = args.Request;
        if (e.Status != Statuses.TooLarge)
        {
            return null;
        }
        var v = args.Values();
        if (q.Page != Page.Before)
        {
            var after = q.After >= 0 && v[q.After].Has ? v[q.After].N : 0;
            return e.At is { } at && at >= after && at < long.MaxValue ? at + 1 : null;
        }
        if (e.ItemId is not { } id)
        {
            return null;
        }
        return v[q.Before].O is Ref.Id before && before.Bytes.AsSpan().SequenceEqual(id) ? null : new Ref.Id(id);
    }

    /// <summary>The same arguments, asking from <paramref name="cursor"/> (a place, or an id back from the newest).</summary>
    internal static Args<R> From<R>(Args<R> args, object cursor) where R : WireRecord
    {
        var q = args.Request;
        var v = args.Values();
        var at = q.Page == Page.Before ? q.Before : q.After;
        v[at] = cursor is long n ? Slot.Of(n) : Slot.Of(cursor);
        return (Args<R>)q.Make(v);
    }

    /// <summary>
    /// Whether a page says more come, and where to ask from next: a place,
    /// or, where the cursor is a ref, the id the page gives; null where it
    /// says none.
    /// </summary>
    internal static object? NextOf<R>(Args<R> args, R page) where R : WireRecord
    {
        var q = args.Request;
        var v = page.Values();
        if (q.More < 0 || !v[q.More].Bool || q.Next < 0 || !v[q.Next].Has)
        {
            return null;
        }
        var cursor = q.Fields[q.Page == Page.Before ? q.Before : q.After].Type;
        return q.ReplyDesc.Fields[q.Next].Type.Code switch
        {
            Code.Uint or Code.Int => v[q.Next].N,
            Code.Bytes when cursor.Code == Code.Ref => new Ref.Id((byte[])v[q.Next].O!),
            _ => v[q.Next].O,
        };
    }

    /// <summary>
    /// Pages put together: the first page's fields, each list of every page
    /// in turn (oldest first, back from the newest), and no `more` or `next`.
    /// Whether the last page added anything is said in <paramref name="grew"/>.
    /// </summary>
    internal static R Joined<R>(Args<R> args, R had, R page, out bool grew) where R : WireRecord
    {
        var q = args.Request;
        var v = had.Values();
        var p = page.Values();
        grew = false;
        var lists = q.Page == Page.Before ? q.Lists.Take(1) : q.Lists;
        foreach (var l in lists)
        {
            if (p[l].O is not Array more)
            {
                continue;
            }
            grew |= more.Length > 0;
            var before = v[l].O as Array;
            var all = Array.CreateInstance(more.GetType().GetElementType()!, (before?.Length ?? 0) + more.Length);
            var (first, second) = q.Page == Page.Before ? (more, before) : (before, more);
            first?.CopyTo(all, 0);
            second?.CopyTo(all, first?.Length ?? 0);
            v[l] = Slot.Of(all);
        }
        return (R)q.ReplyDesc.Make(v);
    }

    /// <summary>A reply as it is given once its pages are put together: with no `more` and no `next`.</summary>
    internal static R Whole<R>(Args<R> args, R reply) where R : WireRecord
    {
        var q = args.Request;
        var v = reply.Values();
        if (q.More >= 0)
        {
            v[q.More] = q.ReplyDesc.Fields[q.More].Optional ? default : Slot.Of(false);
        }
        if (q.Next >= 0)
        {
            v[q.Next] = default;
        }
        return (R)q.ReplyDesc.Make(v);
    }

    // ---- writing: measured first, then written into one array of exactly that size ----

    private static int VarintSize(ulong v)
    {
        var n = 1;
        while (v >= 0x80)
        {
            v >>= 7;
            n++;
        }
        return n;
    }

    private static int HeadSize(ulong n) => VarintSize(n << 3);

    private static readonly UTF8Encoding Utf8 = new(false, false);

    private static byte[] Write(Desc desc, Slot[] values, long kind)
    {
        var size = MeasureFields(desc, values, kind);
        var o = new Out(new byte[size]);
        WriteFields(ref o, desc, values, kind);
        if (o.At != size)
        {
            throw new InvalidOperationException($"{desc.Name} was measured at {size} bytes and written in {o.At}");
        }
        return o.B;
    }

    private static ArgumentException Unencodable(Desc desc, FieldDesc f, string why) => new($"{desc.Name}.{f.Name} {why}");

    private static int MeasureFields(Desc desc, Slot[] values, long kind)
    {
        ulong count = 0;
        var size = 0;
        if (kind >= 0)
        {
            count++;
            size += 1 + HeadSize((ulong)kind);
        }
        var fields = desc.Fields;
        for (var i = 0; i < fields.Length; i++)
        {
            if (!values[i].Has)
            {
                if (!fields[i].Optional)
                {
                    throw Unencodable(desc, fields[i], "is always sent");
                }
                continue;
            }
            count++;
            size += VarintSize((ulong)fields[i].N) + Measure(desc, fields[i], fields[i].Type, values[i].N, values[i].O!);
        }
        return HeadSize(count) + size;
    }

    private static int Measure(Desc desc, FieldDesc f, FieldType ty, long n, object o)
    {
        switch (ty.Code)
        {
            case Code.Text:
                var t = Utf8.GetByteCount((string)o);
                return HeadSize((ulong)t) + t;
            case Code.Bytes:
                var b = (byte[])o;
                if (ty.Size >= 0 && b.Length != ty.Size)
                {
                    throw Unencodable(desc, f, $"should be {ty.Size} bytes, not {b.Length}");
                }
                return HeadSize((ulong)b.Length) + b.Length;
            case Code.Uint:
                if (n is < 0 or > MaxInt)
                {
                    throw Unencodable(desc, f, $"should be below 2^60, not {n}");
                }
                return HeadSize((ulong)n);
            case Code.Int:
                return IntSize(desc, f, n);
            case Code.Bool:
                return 1;
            case Code.Ref:
                return o switch
                {
                    Ref.Typed r => Measure(desc, f, TextType, 0, r.Text),
                    Ref.Id r => Measure(desc, f, BytesType, 0, r.Bytes),
                    Ref.NotHex r => throw new ArgumentException($"{r.At} should be the hex of bytes"),
                    _ => throw Unencodable(desc, f, "should be a ref"),
                };
            case Code.Kind:
                return o switch
                {
                    Kind.Number k => Measure(desc, f, UintType, k.N, k),
                    Kind.Named k => Measure(desc, f, BytesType, 0, k.Bytes),
                    _ => throw Unencodable(desc, f, "should be a kind"),
                };
            case Code.Scalar:
                return o switch
                {
                    Scalar.Int s => IntSize(desc, f, s.N),
                    Scalar.Text s => Measure(desc, f, TextType, 0, s.S),
                    _ => throw Unencodable(desc, f, "should be an int or text"),
                };
            case Code.List:
                var count = 0;
                var size = 0;
                foreach (var x in (IEnumerable)o)
                {
                    count++;
                    size += ty.Item!.Code switch
                    {
                        Code.Uint or Code.Int => Measure(desc, f, ty.Item, (long)x!, x!),
                        Code.Bool => 1,
                        _ => Measure(desc, f, ty.Item, 0, x ?? throw Unencodable(desc, f, "holds nothing")),
                    };
                }
                return HeadSize((ulong)count) + size;
            default:
                var r2 = (WireRecord)o;
                return MeasureFields(r2.WireDesc, r2.Values(), -1);
        }
    }

    private static readonly FieldType TextType = FieldType.Of("T", 0), BytesType = FieldType.Of("B", 0),
        UintType = FieldType.Of("U", 0);

    private static int IntSize(Desc desc, FieldDesc f, long n)
    {
        if (n is < MinInt or > MaxInt)
        {
            throw Unencodable(desc, f, $"should be within ±2^60, not {n}");
        }
        return n >= 0 ? HeadSize((ulong)n) : HeadSize((ulong)(-1 - n));
    }

    private ref struct Out(byte[] b)
    {
        public readonly byte[] B = b;
        public int At;

        public void Varint(ulong v)
        {
            while (v >= 0x80)
            {
                B[At++] = (byte)(v | 0x80);
                v >>= 7;
            }
            B[At++] = (byte)v;
        }

        public void Head(uint type, ulong n) => Varint((n << 3) | type);

        public void Bytes(ReadOnlySpan<byte> x)
        {
            Head(2, (ulong)x.Length);
            x.CopyTo(B.AsSpan(At));
            At += x.Length;
        }

        public void Text(string s)
        {
            var n = Utf8.GetByteCount(s);
            Head(3, (ulong)n);
            At += Utf8.GetBytes(s, B.AsSpan(At));
        }

        public void Int(long n)
        {
            if (n >= 0)
            {
                Head(0, (ulong)n);
            }
            else
            {
                Head(1, (ulong)(-1 - n));
            }
        }
    }

    private static void WriteFields(ref Out o, Desc desc, Slot[] values, long kind)
    {
        ulong count = kind >= 0 ? 1UL : 0;
        foreach (var v in values)
        {
            if (v.Has)
            {
                count++;
            }
        }
        o.Head(5, count);
        if (kind >= 0)
        {
            o.Varint(0);
            o.Head(0, (ulong)kind);
        }
        var fields = desc.Fields;
        for (var i = 0; i < fields.Length; i++)
        {
            if (!values[i].Has)
            {
                continue;
            }
            o.Varint((ulong)fields[i].N);
            Put(ref o, fields[i].Type, values[i].N, values[i].O!);
        }
    }

    private static void Put(ref Out o, FieldType ty, long n, object v)
    {
        switch (ty.Code)
        {
            case Code.Text:
                o.Text((string)v);
                break;
            case Code.Bytes:
                o.Bytes((byte[])v);
                break;
            case Code.Uint:
                o.Head(0, (ulong)n);
                break;
            case Code.Int:
                o.Int(n);
                break;
            case Code.Bool:
                o.Head(0, n != 0 ? 1UL : 0);
                break;
            case Code.Ref:
                if (v is Ref.Typed t)
                {
                    o.Text(t.Text);
                }
                else
                {
                    o.Bytes(((Ref.Id)v).Bytes);
                }
                break;
            case Code.Kind:
                if (v is Kind.Number k)
                {
                    o.Head(0, (ulong)k.N);
                }
                else
                {
                    o.Bytes(((Kind.Named)v).Bytes);
                }
                break;
            case Code.Scalar:
                if (v is Scalar.Int s)
                {
                    o.Int(s.N);
                }
                else
                {
                    o.Text(((Scalar.Text)v).S);
                }
                break;
            case Code.List:
                var count = 0;
                foreach (var _ in (IEnumerable)v)
                {
                    count++;
                }
                o.Head(4, (ulong)count);
                foreach (var x in (IEnumerable)v)
                {
                    switch (ty.Item!.Code)
                    {
                        case Code.Uint or Code.Int:
                            Put(ref o, ty.Item, (long)x!, x!);
                            break;
                        case Code.Bool:
                            Put(ref o, ty.Item, (bool)x! ? 1 : 0, x!);
                            break;
                        default:
                            Put(ref o, ty.Item, 0, x!);
                            break;
                    }
                }
                break;
            default:
                var r = (WireRecord)v;
                WriteFields(ref o, r.WireDesc, r.Values(), -1);
                break;
        }
    }

    // ---- reading: straight from the message's bytes into each record's
    // values, as strictly as the base encoding reads (encoding.md), and then
    // as the tables declare ----

    private static readonly UTF8Encoding Strict = new(false, true);

    private ref struct In(ReadOnlySpan<byte> b)
    {
        private readonly ReadOnlySpan<byte> b = b;
        private int at;

        /// <summary>A record's values at each depth, used again for the next record there once one is made.</summary>
        private Slot[][]? buffers;

        private readonly int Left => b.Length - at;

        public ulong Varint()
        {
            ulong v = 0;
            for (var i = 0; i < 9; i++)
            {
                if (at >= b.Length)
                {
                    throw new Malformed("unexpected_end");
                }
                var c = b[at++];
                v |= (ulong)(c & 0x7f) << (7 * i);
                if ((c & 0x80) == 0)
                {
                    if (c == 0 && i > 0)
                    {
                        throw new Malformed("non_minimal_varint");
                    }
                    return v;
                }
            }
            throw new Malformed("varint_too_long");
        }

        public readonly void End()
        {
            if (at != b.Length)
            {
                throw new Malformed("trailing_bytes");
            }
        }

        public ulong RecordHeader()
        {
            var h = Varint();
            if ((h & 7) != 5)
            {
                throw new Malformed("not a record");
            }
            var n = h >> 3;
            return n > (ulong)Left ? throw new Malformed("length_exceeds_input") : n;
        }

        private ReadOnlySpan<byte> Take(ulong n)
        {
            if (n > (ulong)Left)
            {
                throw new Malformed("length_exceeds_input");
            }
            var s = b.Slice(at, (int)n);
            at += (int)n;
            return s;
        }

        private string Text(ulong n)
        {
            var raw = Take(n);
            try
            {
                return Strict.GetString(raw);
            }
            catch (DecoderFallbackException)
            {
                throw new Malformed("invalid_utf8");
            }
        }

        /// <summary>A value of no field this window knows: read as strictly, and passed over.</summary>
        private void Skip(int depth)
        {
            var h = Varint();
            var n = h >> 3;
            switch ((int)(h & 7))
            {
                case 0 or 1:
                    break;
                case 2:
                    Take(n);
                    break;
                case 3:
                    Text(n);
                    break;
                case 4:
                    if (depth >= Value.MaxDepth)
                    {
                        throw new Malformed("too_deep");
                    }
                    if (n > (ulong)Left)
                    {
                        throw new Malformed("length_exceeds_input");
                    }
                    for (ulong i = 0; i < n; i++)
                    {
                        Skip(depth + 1);
                    }
                    break;
                case 5:
                    if (depth >= Value.MaxDepth)
                    {
                        throw new Malformed("too_deep");
                    }
                    if (n > (ulong)Left)
                    {
                        throw new Malformed("length_exceeds_input");
                    }
                    ulong? last = null;
                    for (ulong i = 0; i < n; i++)
                    {
                        var k = Varint();
                        if (last is { } before && k <= before)
                        {
                            throw new Malformed(k == before ? "duplicate_key" : "unsorted_keys");
                        }
                        last = k;
                        Skip(depth + 1);
                    }
                    break;
                default:
                    throw new Malformed("reserved_type");
            }
        }

        private Slot[] Buffer(int depth, int size)
        {
            buffers ??= new Slot[4][];
            if (depth >= buffers.Length)
            {
                Array.Resize(ref buffers, Math.Max(depth + 1, buffers.Length * 2));
            }
            var v = buffers[depth];
            if (v == null || v.Length < size)
            {
                v = buffers[depth] = new Slot[Math.Max(size, 8)];
            }
            else
            {
                Array.Clear(v, 0, size);
            }
            return v;
        }

        /// <summary>
        /// <paramref name="count"/> more fields of a record at <paramref name="depth"/>
        /// whose last key read was <paramref name="last"/>, into <paramref name="desc"/>'s
        /// values: those numbered below <paramref name="first"/> (status and why)
        /// and those not declared passed over, every field always sent there.
        /// </summary>
        public Slot[] Fields(Desc desc, ulong count, int depth, ulong? last, ulong first)
        {
            var fs = desc.Fields;
            var v = Buffer(depth, fs.Length);
            for (ulong i = 0; i < count; i++)
            {
                var k = Varint();
                if (last is { } before && k <= before)
                {
                    throw new Malformed(k == before ? "duplicate_key" : "unsorted_keys");
                }
                last = k;
                var p = k >= first ? desc.Place(k) : -1;
                if (p < 0)
                {
                    Skip(depth + 1);
                }
                else
                {
                    v[p] = Read(desc, fs[p], fs[p].Type, depth + 1);
                }
            }
            for (var j = 0; j < fs.Length; j++)
            {
                if (!v[j].Has && !fs[j].Optional)
                {
                    throw new NotAsDeclared($"{desc.Name}: {fs[j].Name} is always sent, and is not there");
                }
            }
            return v;
        }

        /// <summary>The most items of a list room is made for before they are read (the reference's `MOST_RESERVED`).</summary>
        private const int MostReserved = 256;

        private static Array Grown(FieldType item, Array had, int size)
        {
            var more = item.NewArray(size);
            Array.Copy(had, more, had.Length);
            return more;
        }

        private static NotAsDeclared Wrong(Desc desc, FieldDesc f, string what) => new($"{desc.Name}: {f.Name} should be {what}");

        private Slot Read(Desc desc, FieldDesc f, FieldType ty, int depth)
        {
            var h = Varint();
            var type = (int)(h & 7);
            var n = h >> 3;
            switch (ty.Code)
            {
                case Code.Text:
                    return type == 3 ? Slot.Of(Text(n)) : throw Wrong(desc, f, "text");
                case Code.Bytes:
                    if (type != 2)
                    {
                        throw Wrong(desc, f, "bytes");
                    }
                    if (ty.Size >= 0 && n != (ulong)ty.Size)
                    {
                        throw Wrong(desc, f, $"{ty.Size} bytes, not {n}");
                    }
                    return Slot.Of(Take(n).ToArray());
                case Code.Uint:
                    return type == 0 ? Slot.Of((long)n) : throw Wrong(desc, f, "a uint");
                case Code.Int:
                    return type switch
                    {
                        0 => Slot.Of((long)n),
                        1 => Slot.Of(-1 - (long)n),
                        _ => throw Wrong(desc, f, "an int"),
                    };
                case Code.Bool:
                    return type == 0 && n <= 1 ? Slot.Of(n == 1) : throw Wrong(desc, f, "0 or 1");
                case Code.Ref:
                    return type switch
                    {
                        3 => Slot.Of(new Ref.Typed(Text(n))),
                        2 => Slot.Of(new Ref.Id(Take(n).ToArray())),
                        _ => throw Wrong(desc, f, "text or bytes"),
                    };
                case Code.Kind:
                    return type switch
                    {
                        0 => Slot.Of(new Kind.Number((long)n)),
                        2 => Slot.Of(new Kind.Named(Take(n).ToArray())),
                        _ => throw Wrong(desc, f, "a uint or bytes"),
                    };
                case Code.Scalar:
                    return type switch
                    {
                        0 => Slot.Of(new Scalar.Int((long)n)),
                        1 => Slot.Of(new Scalar.Int(-1 - (long)n)),
                        3 => Slot.Of(new Scalar.Text(Text(n))),
                        _ => throw Wrong(desc, f, "an int or text"),
                    };
                case Code.List:
                {
                    if (type != 4)
                    {
                        throw Wrong(desc, f, "a list");
                    }
                    if (depth >= Value.MaxDepth)
                    {
                        throw new Malformed("too_deep");
                    }
                    // Every item takes a byte at least.
                    if (n > (ulong)Left)
                    {
                        throw new Malformed("length_exceeds_input");
                    }
                    var item = ty.Item!;
                    // Room for at most MostReserved before they are read, as
                    // the reference reserves: a header can make this reader
                    // allocate no more than the input holds (encoding.md,
                    // Limits). Grown as items come; exactly as many at the end.
                    var count = (int)n;
                    var items = item.NewArray(Math.Min(count, MostReserved));
                    for (var i = 0; i < count; i++)
                    {
                        if (i == items.Length)
                        {
                            items = Grown(item, items, Math.Min(count, items.Length * 2));
                        }
                        switch (items)
                        {
                            case long[] longs:
                                longs[i] = Read(desc, f, item, depth + 1).N;
                                break;
                            case bool[] bools:
                                bools[i] = Read(desc, f, item, depth + 1).Bool;
                                break;
                            case object[] objects:
                                objects[i] = Read(desc, f, item, depth + 1).O!;
                                break;
                        }
                    }
                    return Slot.Of(items);
                }
                default:
                {
                    if (type != 5)
                    {
                        throw Wrong(desc, f, "a record");
                    }
                    if (depth >= Value.MaxDepth)
                    {
                        throw new Malformed("too_deep");
                    }
                    if (n > (ulong)Left)
                    {
                        throw new Malformed("length_exceeds_input");
                    }
                    var d = ty.Desc;
                    return Slot.Of(d.Make(Fields(d, n, depth, null, 0)));
                }
            }
        }
    }
}

/// <summary>The text rendering (`encoding.md#text-rendering`) with the tables' names, and sameness by value.</summary>
internal static class Show
{
    internal static string Record(WireRecord r)
    {
        var d = r.WireDesc;
        var v = r.Values();
        var o = new StringBuilder("{");
        var first = true;
        for (var i = 0; i < d.Fields.Length; i++)
        {
            if (!v[i].Has)
            {
                continue;
            }
            o.Append(first ? "" : ", ").Append(d.Fields[i].Name).Append(": ");
            Value(o, d.Fields[i].Type, v[i].N, v[i].O!);
            first = false;
        }
        return o.Append('}').ToString();
    }

    private static void Value(StringBuilder o, FieldType ty, long n, object v)
    {
        switch (ty.Code)
        {
            case Code.Uint or Code.Int:
                o.Append(n.ToString(CultureInfo.InvariantCulture));
                break;
            case Code.Bool:
                o.Append(n != 0 ? '1' : '0');
                break;
            case Code.Text:
                o.Append(Text((string)v));
                break;
            case Code.Bytes:
                o.Append("h'").Append(Convert.ToHexStringLower((byte[])v)).Append('\'');
                break;
            case Code.List:
                o.Append('[');
                var i = 0;
                foreach (var x in (IEnumerable)v)
                {
                    o.Append(i++ == 0 ? "" : ", ");
                    switch (ty.Item!.Code)
                    {
                        case Code.Uint or Code.Int:
                            Value(o, ty.Item, (long)x!, x!);
                            break;
                        case Code.Bool:
                            Value(o, ty.Item, (bool)x! ? 1 : 0, x!);
                            break;
                        default:
                            Value(o, ty.Item, 0, x!);
                            break;
                    }
                }
                o.Append(']');
                break;
            default:
                o.Append(v);
                break;
        }
    }

    internal static string Text(string s) => Cardinal.Core.Value.Of(s).Render();

    /// <summary>Two records' values the same, field by field.</summary>
    internal static bool Same(Desc d, Slot[] a, Slot[] b)
    {
        for (var i = 0; i < d.Fields.Length; i++)
        {
            if (a[i].Has != b[i].Has || a[i].Has && !Same(d.Fields[i].Type, a[i].N, a[i].O!, b[i].N, b[i].O!))
            {
                return false;
            }
        }
        return true;
    }

    private static bool Same(FieldType ty, long an, object a, long bn, object b)
    {
        switch (ty.Code)
        {
            case Code.Uint or Code.Int or Code.Bool:
                return an == bn;
            case Code.Bytes:
                return ((byte[])a).AsSpan().SequenceEqual((byte[])b);
            case Code.List:
                var x = ((IEnumerable)a).Cast<object>().ToList();
                var y = ((IEnumerable)b).Cast<object>().ToList();
                if (x.Count != y.Count)
                {
                    return false;
                }
                for (var i = 0; i < x.Count; i++)
                {
                    var (xn, yn) = ty.Item!.Code switch
                    {
                        Code.Uint or Code.Int => ((long)x[i], (long)y[i]),
                        Code.Bool => ((bool)x[i] ? 1L : 0, (bool)y[i] ? 1L : 0),
                        _ => (0L, 0L),
                    };
                    if (!Same(ty.Item, xn, x[i], yn, y[i]))
                    {
                        return false;
                    }
                }
                return true;
            default:
                return a.Equals(b);
        }
    }
}
