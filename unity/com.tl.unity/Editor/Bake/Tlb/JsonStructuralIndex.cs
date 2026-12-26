#if NET
using System.Runtime.Intrinsics;
#endif

namespace Tl.Gen.Tlb;

internal sealed class JsonStructuralIndex
{
    private const int BlockBytes = 64;

    internal readonly byte[] Utf8;
    internal readonly ulong[] Structural;
    internal readonly ulong[] Quotes;
    internal readonly int Blocks;

    private JsonStructuralIndex(byte[] utf8, ulong[] structural, ulong[] quotes, int blocks)
    {
        Utf8 = utf8;
        Structural = structural;
        Quotes = quotes;
        Blocks = blocks;
    }

    internal static bool TryScan(byte[] utf8, BakeWorkspace? workspace, out JsonStructuralIndex index)
    {
        index = null!;
#if NET
        if (utf8.Length == 0)
            return false;
        var blocks = (utf8.Length + BlockBytes - 1) / BlockBytes;
        ulong[] structural;
        ulong[] quotes;
        if (workspace?.RentMasks(blocks) is { } rented)
        {
            structural = rented.Structural;
            quotes = rented.Quotes;
        }
        else
        {
            structural = new ulong[blocks];
            quotes = new ulong[blocks];
        }
        unsafe
        {
            fixed (byte* source = utf8)
            fixed (ulong* structuralTarget = structural)
            fixed (ulong* quotesTarget = quotes)
            {
                if (!Scan(source, utf8.Length, blocks, structuralTarget, quotesTarget))
                {
                    workspace?.ReturnMasks(structural, quotes);
                    return false;
                }
            }
        }
        index = new JsonStructuralIndex(utf8, structural, quotes, blocks);
        return true;
#else
        return false;
#endif
    }

#if NET
    private static unsafe bool Scan(byte* source, int length, int blocks, ulong* structural, ulong* quotes)
    {
        var last = stackalloc byte[BlockBytes];
        new Span<byte>(last, BlockBytes).Clear();
        new Span<byte>(source + (blocks - 1) * BlockBytes, length - (blocks - 1) * BlockBytes).CopyTo(new Span<byte>(last, BlockBytes));
        var carry = 0UL;
        for (var at = 0; at < blocks; at++)
        {
            var block = at == blocks - 1 ? last : source + at * BlockBytes;
            Vector256<byte> low = Vector256.Load(block), high = Vector256.Load(block + 32);
            Vector256<byte> lowCase = low | Vector256.Create((byte)0x20), highCase = high | Vector256.Create((byte)0x20);
            if (Equal(low, high, '\\') != 0)
                return false;
            var quote = Equal(low, high, '"');
            var inside = PrefixXor(quote) ^ carry;
            var content = inside ^ quote;
            if ((content & Bits(Vector256.LessThan(low, Vector256.Create((byte)0x20)), Vector256.LessThan(high, Vector256.Create((byte)0x20)))) != 0)
                return false;
            var marks = Equal(low, high, ',') | Equal(low, high, ':') | Equal(lowCase, highCase, '{') | Equal(lowCase, highCase, '}');
            structural[at] = (marks | quote & inside) & ~content;
            quotes[at] = quote;
            carry = 0 - (inside >> 63);
        }
        return carry == 0;
    }

    private static ulong Equal(Vector256<byte> low, Vector256<byte> high, char value) =>
        Bits(Vector256.Equals(low, Vector256.Create((byte)value)), Vector256.Equals(high, Vector256.Create((byte)value)));

    private static ulong Bits(Vector256<byte> low, Vector256<byte> high) =>
        low.ExtractMostSignificantBits() | (ulong)high.ExtractMostSignificantBits() << 32;
#endif

    private static ulong PrefixXor(ulong value)
    {
        value ^= value << 1;
        value ^= value << 2;
        value ^= value << 4;
        value ^= value << 8;
        value ^= value << 16;
        value ^= value << 32;
        return value;
    }
}
