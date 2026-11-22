using System.Globalization;
using System.Text;

namespace Cardinal.Core;

/// <summary>Input that is not one value in the base encoding: which rule it breaks.</summary>
public sealed class Malformed(string rule) : Exception(rule)
{
    /// <summary>The rule broken, as the vectors name it: `trailing_bytes`, `too_deep`, ….</summary>
    public string Rule => Message;
}

/// <summary>
/// One value of the base encoding (encoding.md): an integer, bytes, text, a
/// list or a record. Every value has one encoding, and a decoder takes
/// nothing else.
/// </summary>
public abstract class Value
{
    /// <summary>The deepest lists and records may be nested.</summary>
    public const int MaxDepth = 32;

    /// <summary>Integers lie from -2^60 to 2^60 - 1.</summary>
    public const long Min = -(1L << 60), Max = (1L << 60) - 1;

    public sealed class Int : Value
    {
        public Int(long n)
        {
            if (n < Min || n > Max)
            {
                throw new ArgumentOutOfRangeException(nameof(n), "an integer lies from -2^60 to 2^60 - 1");
            }
            N = n;
        }

        public long N { get; }
    }

    public sealed class Bytes(byte[] b) : Value
    {
        public byte[] B => b;
    }

    public sealed class Text(string s) : Value
    {
        public string S => s;
    }

    public sealed class List(IReadOnlyList<Value> items) : Value
    {
        public IReadOnlyList<Value> Items => items;
    }

    /// <summary>A record: its fields by key, always in the order of their keys.</summary>
    public sealed class Record : Value
    {
        private readonly SortedDictionary<ulong, Value> fields = [];

        public IEnumerable<KeyValuePair<ulong, Value>> Fields => fields;

        public int Count => fields.Count;

        public Value? this[ulong key]
        {
            get => fields.GetValueOrDefault(key);
            set
            {
                if (value == null)
                {
                    fields.Remove(key);
                }
                else
                {
                    fields[key] = value;
                }
            }
        }

        public Record With(ulong key, Value value)
        {
            fields[key] = value;
            return this;
        }

        public Record With(ulong key, long n) => With(key, new Int(n));

        public Record With(ulong key, byte[] b) => With(key, new Bytes(b));

        public Record With(ulong key, string s) => With(key, new Text(s));

        /// <summary>The unsigned integer at a key, if that is what it holds.</summary>
        public long? Uint(ulong key) => this[key] is Int { N: >= 0 } i ? i.N : null;
    }

    public static Value Of(long n) => new Int(n);

    public static Value Of(bool b) => new Int(b ? 1 : 0);

    public static Value Of(string s) => new Text(s);

    public static Value Of(byte[] b) => new Bytes(b);

    // ---- Encoding ----

    public byte[] Encode()
    {
        var to = new MemoryStream();
        Write(to);
        return to.ToArray();
    }

    private static void Varint(Stream to, ulong v)
    {
        while (v >= 0x80)
        {
            to.WriteByte((byte)(v | 0x80));
            v >>= 7;
        }
        to.WriteByte((byte)v);
    }

    private static void Header(Stream to, ulong n, uint type) => Varint(to, (n << 3) | type);

    private void Write(Stream to)
    {
        switch (this)
        {
            case Int { N: >= 0 } i:
                Header(to, (ulong)i.N, 0);
                break;
            case Int i:
                Header(to, (ulong)(-1 - i.N), 1);
                break;
            case Bytes b:
                Header(to, (ulong)b.B.Length, 2);
                to.Write(b.B);
                break;
            case Text t:
                var utf8 = Encoding.UTF8.GetBytes(t.S);
                Header(to, (ulong)utf8.Length, 3);
                to.Write(utf8);
                break;
            case List l:
                Header(to, (ulong)l.Items.Count, 4);
                foreach (var item in l.Items)
                {
                    item.Write(to);
                }
                break;
            case Record r:
                Header(to, (ulong)r.Count, 5);
                foreach (var (key, value) in r.Fields)
                {
                    Varint(to, key);
                    value.Write(to);
                }
                break;
        }
    }

    // ---- Decoding ----

    private static readonly UTF8Encoding Strict = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>The one value the input holds, with nothing after it. Throws <see cref="Malformed"/>.</summary>
    public static Value Decode(ReadOnlySpan<byte> input)
    {
        var at = 0;
        var v = Read(input, ref at, 0);
        if (at != input.Length)
        {
            throw new Malformed("trailing_bytes");
        }
        return v;
    }

    private static ulong ReadVarint(ReadOnlySpan<byte> s, ref int at)
    {
        ulong v = 0;
        for (var i = 0; i < 9; i++)
        {
            if (at >= s.Length)
            {
                throw new Malformed("unexpected_end");
            }
            var b = s[at++];
            v |= (ulong)(b & 0x7f) << (7 * i);
            if ((b & 0x80) == 0)
            {
                if (b == 0 && i > 0)
                {
                    throw new Malformed("non_minimal_varint");
                }
                return v;
            }
        }
        throw new Malformed("varint_too_long");
    }

    private static Value Read(ReadOnlySpan<byte> s, ref int at, int depth)
    {
        var h = ReadVarint(s, ref at);
        var n = h >> 3;
        // Every byte, item and field takes a byte at least: a length or a
        // count past the end is refused before anything is made for it.
        var left = (ulong)(s.Length - at);
        switch ((int)(h & 7))
        {
            case 0:
                return new Int((long)n);
            case 1:
                return new Int(-1 - (long)n);
            case 2:
            case 3:
                if (n > left)
                {
                    throw new Malformed("length_exceeds_input");
                }
                var raw = s.Slice(at, (int)n);
                at += (int)n;
                if ((h & 7) == 2)
                {
                    return new Bytes(raw.ToArray());
                }
                try
                {
                    return new Text(Strict.GetString(raw));
                }
                catch (DecoderFallbackException)
                {
                    throw new Malformed("invalid_utf8");
                }
            case 4:
            {
                if (depth >= MaxDepth)
                {
                    throw new Malformed("too_deep");
                }
                if (n > left)
                {
                    throw new Malformed("length_exceeds_input");
                }
                var items = new System.Collections.Generic.List<Value>((int)n);
                for (ulong i = 0; i < n; i++)
                {
                    items.Add(Read(s, ref at, depth + 1));
                }
                return new List(items);
            }
            case 5:
            {
                if (depth >= MaxDepth)
                {
                    throw new Malformed("too_deep");
                }
                if (n > left)
                {
                    throw new Malformed("length_exceeds_input");
                }
                var r = new Record();
                ulong? last = null;
                for (ulong i = 0; i < n; i++)
                {
                    var key = ReadVarint(s, ref at);
                    if (last is { } before && key <= before)
                    {
                        throw new Malformed(key == before ? "duplicate_key" : "unsorted_keys");
                    }
                    last = key;
                    r[key] = Read(s, ref at, depth + 1);
                }
                return r;
            }
            default:
                throw new Malformed("reserved_type");
        }
    }

    // ---- The text rendering ----

    /// <summary>The canonical text rendering (encoding.md#text-rendering), for tests and tools.</summary>
    public string Render() => this switch
    {
        Int i => i.N.ToString(CultureInfo.InvariantCulture),
        Bytes b => $"h'{Convert.ToHexStringLower(b.B)}'",
        Text t => Quote(t.S),
        List l => "[" + string.Join(", ", l.Items.Select(x => x.Render())) + "]",
        Record r => "{" + string.Join(", ", r.Fields.Select(f => $"{f.Key}: {f.Value.Render()}")) + "}",
        _ => "",
    };

    private static string Quote(string s)
    {
        var o = new StringBuilder("\"");
        foreach (var rune in s.EnumerateRunes())
        {
            var c = rune.Value;
            if (c == '"')
            {
                o.Append("\\\"");
            }
            else if (c == '\\')
            {
                o.Append("\\\\");
            }
            else if (c == '\n')
            {
                o.Append("\\n");
            }
            else if (c <= 0x1f || (c >= 0x7f && c <= 0x9f))
            {
                o.Append("\\u{").Append(c.ToString("x", CultureInfo.InvariantCulture)).Append('}');
            }
            else
            {
                o.Append(rune.ToString());
            }
        }
        return o.Append('"').ToString();
    }
}
