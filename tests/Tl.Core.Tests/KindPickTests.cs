using System.Runtime.InteropServices;
using Xunit;

namespace Tl.Core.Tests;

public sealed unsafe class KindPickTests
{
    [Fact]
    public void ByteMatchesTheScalarRule() => Check<byte>(static r => (byte)r.Next(256), static v => v, true);

    [Fact]
    public void SByteMatchesTheScalarRule() => Check<sbyte>(static r => (sbyte)r.Next(-128, 128), static v => v, false);

    [Fact]
    public void ShortMatchesTheScalarRule() => Check<short>(static r => (short)r.Next(-32768, 32768), static v => v, false);

    [Fact]
    public void UShortMatchesTheScalarRule() => Check<ushort>(static r => (ushort)r.Next(65536), static v => v, true);

    [Fact]
    public void IntMatchesTheScalarRule() => Check<int>(static r => r.Next(3) == 0 ? int.MinValue + r.Next(3) : r.Next(3) == 0 ? int.MaxValue - r.Next(3) : r.Next(), static v => v, false);

    [Fact]
    public void UIntMatchesTheScalarRule() => Check<uint>(static r => r.Next(3) == 0 ? uint.MaxValue - (uint)r.Next(3) : (uint)r.Next(3), static v => v, true);

    static void Check<T>(Func<Random, T> make, Func<T, long> wide, bool unsigned) where T : unmanaged
    {
        var random = new Random(sizeof(T) * 7919 + (unsigned ? 1 : 0));
        foreach (var (stride, rows) in new[] { (16, 65536), (24, 65536), (40000, 64) })
        {
            var bytes = (nuint)stride * (nuint)rows;
            var data = (byte*)NativeMemory.AllocZeroed(bytes);
            var origins = (ushort*)NativeMemory.AllocZeroed(64 * sizeof(ushort));
            try
            {
                var offset = stride - sizeof(T);
                for (var round = 0; round < 400; round++)
                {
                    var narrow = round % 2 == 0;
                    var clk = rows == 65536 ? (ushort)random.Next(65536) : (ushort)0;
                    var n = random.Next(0, 41);
                    var bit = random.Next(0, 31);
                    for (var i = 0; i < n; i++)
                    {
                        origins[i] = rows == 65536 ? (ushort)random.Next(65536) : (ushort)random.Next(rows);
                        var at = data + (nuint)(ushort)(origins[i] + clk) * (nuint)stride;
                        *(uint*)at = (uint)random.Next() << 1 | (uint)random.Next(2);
                        var value = narrow ? make(new Random(random.Next(4))) : make(random);
                        *(T*)(at + offset) = value;
                    }
                    var found = KindStore.Pick(origins, n, clk, data, (nuint)stride, bit, data + offset + sizeof(T) - 4, 32 - 8 * sizeof(T), unsigned ? int.MinValue : 0, out var any, out var picked);
                    var expectedAny = 0u;
                    var best = -1L << 40;
                    var expectedAt = (nuint)0;
                    var expectedFound = false;
                    for (var i = 0; i < n; i++)
                    {
                        var o = (nuint)(ushort)(origins[i] + clk) * (nuint)stride;
                        var head = *(uint*)(data + o);
                        expectedAny |= head;
                        var priority = wide(*(T*)(data + offset + o));
                        if ((head >> bit & 1) == 0 || priority < best) continue;
                        (best, expectedAt, expectedFound) = (priority, o, true);
                    }
                    Assert.Equal(expectedFound, found);
                    Assert.Equal(expectedAny, any);
                    if (found) Assert.Equal(expectedAt, picked);
                }
            }
            finally
            {
                NativeMemory.Free(data);
                NativeMemory.Free(origins);
            }
        }
    }
}
