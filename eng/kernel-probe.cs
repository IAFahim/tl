using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;

[BurstCompile(CompileSynchronously = true)]
public unsafe struct KernelProbe : IJob
{
    public const int Cases = 15;
    public static readonly string[] Names = { "marks-plain", "marks-avx2", "sum-plain", "sum-avx2", "gather16-plain", "gather32-avx2", "gather16-avx2", "copy-plain", "copy-vector", "copy-memcpy", "ahead-plain", "ahead-avx2", "look-rows", "look-eight", "shift-only" };
    [NativeDisableUnsafePtrRestriction] public ushort* A;
    [NativeDisableUnsafePtrRestriction] public ushort* B;
    public int Case, Turns;

    public void Execute()
    {
        var total = 0ul;
        for (var n = 0; n < Turns; n++)
        {
            var a = A + (n & 7) * 64;
            switch (Case)
            {
                case 0: total += MarksPlain(a, 0x21); break;
                case 1: total += MarksAvx(a, 0x21); break;
                case 2: SumPlain(a, B, 2, 3); break;
                case 3: SumAvx(a, B, 2, 3); break;
                case 4: Gather16(A + 4096, A, B, 4); break;
                case 5: Gather32(A + 4096, A, B, 4); break;
                case 6: Gather16Avx(A + 4096, A, B, 4); break;
                case 7: CopyPlain(a, B, 37 + (n & 15)); break;
                case 8: CopyVector(a, B, 37 + (n & 15)); break;
                case 9: UnsafeUtility.MemCpy(B, a, 2 * (37 + (n & 15))); break;
                case 10: AheadPlain(A + 4096, 100, A, B); break;
                case 11: AheadAvx(A + 4096, 100, A, B); break;
                case 12: LookRows(A + 4096, (byte*)A, 8, ~0ul, (byte*)B, 8); break;
                case 13: LookEight(A + 4096, (byte*)A, ~0ul, (byte*)B); break;
                case 14: B[0] = (ushort)(Vector256.Load(a) >> (n & 7)).GetElement(3); break;
            }
        }
        B[8000] = (ushort)total;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static ulong MarksPlain(ushort* lane, ushort mark)
    {
        var has = 0ul;
        var bits = Vector256.Create(mark);
        for (var i = 0; i < 64; i += 16) has |= (ulong)Vector256.Equals(Vector256.Load(lane + i) & bits, default).ExtractMostSignificantBits() << i;
        return ~has;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static ulong MarksAvx(ushort* lane, ushort mark)
    {
        var has = 0ul;
        if (Avx2.IsSupported)
        {
            var bits = Vector256.Create(mark);
            for (var i = 0; i < 64; i += 32)
            {
                var x = Avx2.CompareEqual(Avx2.And(Avx.LoadVector256(lane + i), bits), default).AsInt16();
                var y = Avx2.CompareEqual(Avx2.And(Avx.LoadVector256(lane + i + 16), bits), default).AsInt16();
                has |= (ulong)(uint)Avx2.MoveMask(Avx2.Permute4x64(Avx2.PackSignedSaturate(x, y).AsInt64(), 0xD8).AsByte()) << i;
            }
        }
        return ~has;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void SumPlain(ushort* words, ushort* to, int up, int count)
    {
        for (var i = 0; i < 64; i += 8)
        {
            var sum = Vector256.WidenLower(Vector128.Load(words + i).ToVector256Unsafe()).AsInt32();
            for (var r = 1; r < count; r++) sum += Vector256.WidenLower(Vector128.Load(words + 64 * r + i).ToVector256Unsafe()).AsInt32() << up * r;
            sum.Store((int*)to + i);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void SumAvx(ushort* words, ushort* to, int up, int count)
    {
        if (!Avx2.IsSupported) return;
        for (var i = 0; i < 64; i += 8)
        {
            var sum = Avx2.ConvertToVector256Int32(Sse2.LoadVector128(words + i));
            for (var r = 1; r < count; r++) sum = Avx2.Add(sum, Avx2.ShiftLeftLogical(Avx2.ConvertToVector256Int32(Sse2.LoadVector128(words + 64 * r + i)), Vector128.CreateScalarUnsafe(up * r)));
            Avx.Store((int*)to + i, sum);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static ulong Four(ushort* cells, ushort* frame)
    {
        var at = *(ulong*)cells;
        return frame[(ushort)at] | (ulong)frame[(ushort)(at >> 16)] << 16 | (ulong)frame[(ushort)(at >> 32)] << 32 | (ulong)frame[at >> 48] << 48;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static Vector256<ushort> Words(ushort* p, ushort* frame) => Vector256.Create(Four(p, frame), Four(p + 4, frame), Four(p + 8, frame), Four(p + 12, frame)).AsUInt16();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static Vector256<ushort> Top(Vector256<ushort> best, Vector256<ushort> next, Vector256<ushort> rank)
        => Vector256.ConditionalSelect(Vector256.Equals(Vector256.Max(next & rank, best & rank), next & rank), next, best);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static Vector256<ushort> TopAvx(Vector256<ushort> best, Vector256<ushort> next, Vector256<ushort> rank)
    {
        var key = Avx2.And(next, rank);
        return Avx2.BlendVariable(best.AsByte(), next.AsByte(), Avx2.CompareEqual(Avx2.Max(key, Avx2.And(best, rank)), key).AsByte()).AsUInt16();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static void Close(Vector256<ushort> a, Vector256<ushort> b, Vector256<ushort> c, Vector256<ushort> best, int second, int third, int key, ushort* to, int run)
    {
        (a - (b << second)).Store(to);
        (b - (c << third - second)).Store(to + run);
        c.Store(to + 2 * run);
        (best >> key).Store(to + 3 * run);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Gather16(ushort* cells, ushort* frame, ushort* record, int columns)
    {
        int second = 4, third = 9, key = 12;
        Vector256<ushort> sums = Vector256.Create((ushort)0xFFF), rank = Vector256.Create((ushort)0xF000);
        for (var i = 0; i < 64; i += 16)
        {
            Vector256<ushort> a = default, b = default, c = default, best = default;
            var p = cells + i;
            for (var k = 0; k < columns; k++, p += 64)
            {
                var x = Words(p, frame);
                best = Top(best, x, rank);
                x &= sums;
                a += x;
                b += x >> second;
                c += x >> third;
            }
            Close(a, b, c, best, second, third, key, record + i, 64);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Gather16Avx(ushort* cells, ushort* frame, ushort* record, int columns)
    {
        if (!Avx2.IsSupported) return;
        int second = 4, third = 9, key = 12;
        Vector256<ushort> sums = Vector256.Create((ushort)0xFFF), rank = Vector256.Create((ushort)0xF000), two = Vector256.Create((ushort)(65536 >> second)), three = Vector256.Create((ushort)(65536 >> third));
        for (var i = 0; i < 64; i += 16)
        {
            Vector256<ushort> a = default, b = default, c = default, best = default;
            var p = cells + i;
            for (var k = 0; k < columns; k++, p += 64)
            {
                var x = Words(p, frame);
                best = TopAvx(best, x, rank);
                x &= sums;
                a += x;
                b += Avx2.MultiplyHigh(x, two);
                c += Avx2.MultiplyHigh(x, three);
            }
            Close(a, b, c, best, second, third, key, record + i, 64);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Gather32(ushort* cells, ushort* frame, ushort* record, int columns)
    {
        if (!Avx2.IsSupported) return;
        int second = 4, third = 9, key = 12;
        Vector256<ushort> sums = Vector256.Create((ushort)0xFFF), rank = Vector256.Create((ushort)0xF000), two = Vector256.Create((ushort)(65536 >> second)), three = Vector256.Create((ushort)(65536 >> third));
        for (var i = 0; i < 64; i += 32)
        {
            Vector256<ushort> a = default, b = default, c = default, best = default, d = default, e = default, f = default, rest = default;
            var p = cells + i;
            for (var k = 0; k < columns; k++, p += 64)
            {
                Vector256<ushort> x = Words(p, frame), y = Words(p + 16, frame);
                best = TopAvx(best, x, rank);
                rest = TopAvx(rest, y, rank);
                x &= sums;
                y &= sums;
                a += x;
                d += y;
                b += Avx2.MultiplyHigh(x, two);
                e += Avx2.MultiplyHigh(y, two);
                c += Avx2.MultiplyHigh(x, three);
                f += Avx2.MultiplyHigh(y, three);
            }
            Close(a, b, c, best, second, third, key, record + i, 64);
            Close(d, e, f, rest, second, third, key, record + i + 16, 64);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void CopyPlain(ushort* source, ushort* target, int count)
    {
        for (var i = 0; target <= source && i < count; i++) target[i] = source[i];
        for (var i = count - 1; target > source && i >= 0; i--) target[i] = source[i];
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void CopyVector(ushort* from, ushort* to, int count)
    {
        for (var i = 0; i < count - 16; i += 16) Vector256.Load(from + i).Store(to + i);
        Vector256.Load(from + count - 16).Store(to + count - 16);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void AheadPlain(ushort* starts, int count, ushort* spans, ushort* row)
    {
        int second = 4, third = 9, key = 12;
        Vector256<ushort> sums = Vector256.Create((ushort)0xFFF), rank = Vector256.Create((ushort)0xF000);
        Vector256<ushort> a = default, b = default, c = default, best = default, d = default, e = default, f = default, rest = default;
        for (var k = 0; k < count; k++)
        {
            var at = spans + starts[k];
            Vector256<ushort> x = Vector256.Load(at), y = Vector256.Load(at + 16);
            best = Top(best, x, rank);
            rest = Top(rest, y, rank);
            x &= sums;
            y &= sums;
            a += x;
            d += y;
            b += x >> second;
            e += y >> second;
            c += x >> third;
            f += y >> third;
        }
        Close(a, b, c, best, second, third, key, row, 32);
        Close(d, e, f, rest, second, third, key, row + 16, 32);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void AheadAvx(ushort* starts, int count, ushort* spans, ushort* row)
    {
        if (!Avx2.IsSupported) return;
        int second = 4, third = 9, key = 12;
        Vector256<ushort> sums = Vector256.Create((ushort)0xFFF), rank = Vector256.Create((ushort)0xF000), two = Vector256.Create((ushort)(65536 >> second)), three = Vector256.Create((ushort)(65536 >> third));
        Vector256<ushort> a = default, b = default, c = default, best = default, d = default, e = default, f = default, rest = default;
        for (var k = 0; k < count; k++)
        {
            var at = spans + starts[k];
            Vector256<ushort> x = Vector256.Load(at), y = Vector256.Load(at + 16);
            best = TopAvx(best, x, rank);
            rest = TopAvx(rest, y, rank);
            x &= sums;
            y &= sums;
            a += x;
            d += y;
            b += Avx2.MultiplyHigh(x, two);
            e += Avx2.MultiplyHigh(y, two);
            c += Avx2.MultiplyHigh(x, three);
            f += Avx2.MultiplyHigh(y, three);
        }
        Close(a, b, c, best, second, third, key, row, 32);
        Close(d, e, f, rest, second, third, key, row + 16, 32);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void LookRows(ushort* lane, byte* table, int size, ulong rows, byte* to, int stride)
    {
        for (; rows != 0; rows &= rows - 1)
        {
            var i = Unity.Mathematics.math.tzcnt(rows);
            var from = table + (nint)lane[i] * size;
            var at = to + (nint)i * stride;
            if (size == 8) *(long*)at = *(long*)from;
            else if (size == 4) *(int*)at = *(int*)from;
            else UnsafeUtility.MemCpy(at, from, size);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void LookEight(ushort* lane, byte* table, ulong rows, byte* to)
    {
        var bits = Vector128.Create((ushort)1, 2, 4, 8, 16, 32, 64, 128);
        for (var i = 0; i < 64; i += 8)
        {
            var at = (Vector128.Load(lane + i) & Vector128.Equals(Vector128.Create((ushort)(rows >> i)) & bits, bits)).AsUInt64();
            ulong x = at.GetElement(0), y = at.GetElement(1);
            var wide = (long*)table;
            var into = (long*)to + i;
            into[0] = wide[(ushort)x];
            into[1] = wide[(ushort)(x >> 16)];
            into[2] = wide[(ushort)(x >> 32)];
            into[3] = wide[x >> 48];
            into[4] = wide[(ushort)y];
            into[5] = wide[(ushort)(y >> 16)];
            into[6] = wide[(ushort)(y >> 32)];
            into[7] = wide[y >> 48];
        }
    }

    public static void Run()
    {
        ushort* a = (ushort*)UnsafeUtility.Malloc(1 << 16, 64, Allocator.TempJob), b = (ushort*)UnsafeUtility.Malloc(1 << 16, 64, Allocator.TempJob);
        for (var i = 0; i < 1 << 15; i++) (a[i], b[i]) = ((ushort)(i * 7919 & 1023), 0);
        var text = "TlKernels:";
        for (var k = 0; k < Cases; k++)
        {
            var best = double.MaxValue;
            new KernelProbe { A = a, B = b, Case = k, Turns = 100 }.Run();
            for (var n = 0; n < 5; n++)
            {
                var from = Stopwatch.GetTimestamp();
                new KernelProbe { A = a, B = b, Case = k, Turns = 100000 }.Run();
                best = Math.Min(best, (Stopwatch.GetTimestamp() - from) * 1e9 / Stopwatch.Frequency / 100000);
            }
            text += $" {Names[k]}={best:F1}";
        }
        UnsafeUtility.Free(a, Allocator.TempJob);
        UnsafeUtility.Free(b, Allocator.TempJob);
        UnityEngine.Debug.Log(text);
    }
}
