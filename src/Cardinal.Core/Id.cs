using System.Buffers.Binary;

namespace Cardinal.Core;

/// <summary>
/// An id the service gave the window (a person's identity, a group, a
/// message, a device's key, a voice in a call): its bytes, held as they came
/// off the wire, compared and hashed by what they are. Its text is the hex
/// (lower case), made only where a person is shown one or types one, or
/// where an id names a file on disk or is kept in one of the window's own
/// files: <see cref="ToString"/> is that hex, so an id put into words or a
/// file name reads as it always did. Nothing given (no bytes) is
/// <see cref="None"/>, whose text is empty.
/// </summary>
public readonly struct Id : IEquatable<Id>, IComparable<Id>
{
    private readonly byte[]? bytes;

    /// <summary>An id of these bytes, which are not copied: the window never changes an id's bytes once it holds them.</summary>
    public Id(byte[] bytes) => this.bytes = bytes;

    /// <summary>No id: nothing given.</summary>
    public static readonly Id None = default;

    /// <summary>The bytes, as a request sends them.</summary>
    public byte[] Bytes => bytes ?? [];

    public ReadOnlySpan<byte> Span => bytes;

    public int Length => bytes?.Length ?? 0;

    /// <summary>Nothing given.</summary>
    public bool IsNone => Length == 0;

    /// <summary>The hex, as a person is shown it or a file names it.</summary>
    public string Hex => bytes is { Length: > 0 } b ? Convert.ToHexStringLower(b) : "";

    public override string ToString() => Hex;

    /// <summary>
    /// The id whose hex this is (either case), as a file or a person gives
    /// one; empty text is <see cref="None"/>. Throws <see cref="FormatException"/>
    /// where it is not the hex of bytes.
    /// </summary>
    public static Id FromHex(string hex) => hex.Length == 0 ? None : new Id(Convert.FromHexString(hex));

    /// <summary>The same, where what is given may not be hex: false, and <see cref="None"/>, then.</summary>
    public static bool TryHex(string? hex, out Id id)
    {
        id = None;
        if (hex == null || hex.Length % 2 != 0)
        {
            return false;
        }
        try
        {
            id = FromHex(hex);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    /// <summary>The id of these bytes, or nothing where none were given.</summary>
    public static Id? Of(byte[]? bytes) => bytes == null ? null : new Id(bytes);

    /// <summary>
    /// The first four bytes, big-endian, as the colour of a picture where
    /// there is none takes them; zeros where there are fewer.
    /// </summary>
    public uint First4
    {
        get
        {
            Span<byte> four = stackalloc byte[4];
            Span[..Math.Min(4, Length)].CopyTo(four);
            return BinaryPrimitives.ReadUInt32BigEndian(four);
        }
    }

    /// <summary>Whether <paramref name="other"/> is these bytes.</summary>
    public bool Is(ReadOnlySpan<byte> other) => Span.SequenceEqual(other);

    public bool Equals(Id other) => Span.SequenceEqual(other.Span);

    public override bool Equals(object? obj) => obj is Id other && Equals(other);

    public override int GetHashCode()
    {
        var h = new HashCode();
        h.AddBytes(Span);
        return h.ToHashCode();
    }

    /// <summary>Byte by byte, a shorter one first where one is the start of the other: the order of their hex.</summary>
    public int CompareTo(Id other) => Span.SequenceCompareTo(other.Span);

    public static bool operator ==(Id a, Id b) => a.Equals(b);

    public static bool operator !=(Id a, Id b) => !a.Equals(b);

    /// <summary>
    /// The id as a `ref` names it: these bytes, that id and nothing else.
    /// Nothing given goes as empty text, as it always went.
    /// </summary>
    public Typed.Ref Ref => bytes is { Length: > 0 } b ? new Typed.Ref.Id(b) : new Typed.Ref.Typed("");
}
