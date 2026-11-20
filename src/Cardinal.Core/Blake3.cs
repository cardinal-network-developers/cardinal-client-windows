namespace Cardinal.Core;

/// <summary>
/// BLAKE3 of a short input: one chunk, at most 1024 bytes, 32 bytes out. This
/// client hashes only names (a draft format's), and .NET has no BLAKE3.
/// </summary>
public static class Blake3
{
    private static readonly uint[] Iv =
    [
        0x6A09E667, 0xBB67AE85, 0x3C6EF372, 0xA54FF53A, 0x510E527F, 0x9B05688C, 0x1F83D9AB, 0x5BE0CD19,
    ];
    private static readonly int[] Permutation = [2, 6, 3, 10, 7, 0, 4, 13, 1, 11, 12, 5, 9, 14, 15, 8];
    private const uint ChunkStart = 1, ChunkEnd = 2, Root = 8;

    public static byte[] Hash(ReadOnlySpan<byte> input)
    {
        if (input.Length > 1024)
        {
            throw new ArgumentException("only one chunk (1024 bytes) is hashed here", nameof(input));
        }
        var cv = (uint[])Iv.Clone();
        var blocks = Math.Max(1, (input.Length + 63) / 64);
        var state = new uint[16];
        for (var b = 0; b < blocks; b++)
        {
            var block = new byte[64];
            var piece = input.Slice(b * 64, Math.Min(64, input.Length - b * 64));
            piece.CopyTo(block);
            var m = new uint[16];
            for (var i = 0; i < 16; i++)
            {
                m[i] = BitConverter.ToUInt32(block, 4 * i);
            }
            var flags = (b == 0 ? ChunkStart : 0) | (b == blocks - 1 ? ChunkEnd | Root : 0);
            Compress(cv, m, (uint)piece.Length, flags, state);
            Array.Copy(state, cv, 8);
        }
        var output = new byte[32];
        for (var i = 0; i < 8; i++)
        {
            BitConverter.TryWriteBytes(output.AsSpan(4 * i), state[i]);
        }
        return output;
    }

    private static void Compress(uint[] cv, uint[] m, uint length, uint flags, uint[] s)
    {
        Array.Copy(cv, s, 8);
        Array.Copy(Iv, 0, s, 8, 4);
        s[12] = 0;
        s[13] = 0;
        s[14] = length;
        s[15] = flags;
        var msg = (uint[])m.Clone();
        for (var round = 0; round < 7; round++)
        {
            G(s, 0, 4, 8, 12, msg[0], msg[1]);
            G(s, 1, 5, 9, 13, msg[2], msg[3]);
            G(s, 2, 6, 10, 14, msg[4], msg[5]);
            G(s, 3, 7, 11, 15, msg[6], msg[7]);
            G(s, 0, 5, 10, 15, msg[8], msg[9]);
            G(s, 1, 6, 11, 12, msg[10], msg[11]);
            G(s, 2, 7, 8, 13, msg[12], msg[13]);
            G(s, 3, 4, 9, 14, msg[14], msg[15]);
            var next = new uint[16];
            for (var i = 0; i < 16; i++)
            {
                next[i] = msg[Permutation[i]];
            }
            msg = next;
        }
        for (var i = 0; i < 8; i++)
        {
            s[i] ^= s[i + 8];
            s[i + 8] ^= cv[i];
        }
    }

    private static void G(uint[] s, int a, int b, int c, int d, uint x, uint y)
    {
        s[a] += s[b] + x;
        s[d] = uint.RotateRight(s[d] ^ s[a], 16);
        s[c] += s[d];
        s[b] = uint.RotateRight(s[b] ^ s[c], 12);
        s[a] += s[b] + y;
        s[d] = uint.RotateRight(s[d] ^ s[a], 8);
        s[c] += s[d];
        s[b] = uint.RotateRight(s[b] ^ s[c], 7);
    }
}
