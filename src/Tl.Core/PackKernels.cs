#if NET
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
#endif
using static Tl.KindStore;

namespace Tl;

internal static unsafe class PackKernels
{
    const int Lanes = 64;

    [MethodImpl(Optimized)]
    internal static void Ramp(int* to, int duration, int now, int from, bool backward)
    {
        var i = 0;
#if NET
        if (Vector256.IsHardwareAccelerated)
        {
            var at = Vector256<int>.Indices + Vector256.Create(now);
            var wrap = Vector256.Create(duration);
            var start = Vector256.Create(backward ? from + duration - 1 : from);
            for (; i < duration; i += 8, at += Vector256.Create(8))
            {
                var x = at - (Vector256.GreaterThanOrEqual(at, wrap) & wrap);
                (backward ? start - x : start + x).Store(to + i);
            }
        }
#endif
        for (; i < duration; i++)
        {
            var x = i + now;
            if (x >= duration) x -= duration;
            to[i] = backward ? from + duration - 1 - x : from + x;
        }
    }

    internal static void Rotate<T>(T* from, T* to, int duration, int now, bool backward) where T : unmanaged
    {
        if (!backward)
        {
            Copy(from + now, to, duration - now);
            Copy(from, to + duration - now, now);
            return;
        }
        var x = duration - 1 - now;
        for (var i = 0; i < duration; i++)
        {
            to[i] = from[x];
            x = x == 0 ? duration - 1 : x - 1;
        }
    }

    internal static void Ahead(int* starts, int count, in PackWord word, ushort* spans, ushort* row)
    {
        if (word.Top == PackTop.Most) Ahead<byte>(starts, count, in word, spans, row);
        else if (word.Top == PackTop.Any) Ahead<int>(starts, count, in word, spans, row);
        else Ahead<long>(starts, count, in word, spans, row);
    }

#if NET
    [MethodImpl(Inline)]
    static Vector512<ushort> Top<T>(Vector512<ushort> best, Vector512<ushort> next, Vector512<ushort> rank)
    {
        if (typeof(T) == typeof(byte)) return Vector512.Max(best, next);
        if (typeof(T) == typeof(int)) return best | next;
        return Vector512.ConditionalSelect(Vector512.GreaterThanOrEqual(next & rank, best & rank), next, best);
    }

    [MethodImpl(Inline)]
    static Vector256<ushort> Top<T>(Vector256<ushort> best, Vector256<ushort> next, Vector256<ushort> rank)
    {
        if (typeof(T) == typeof(byte)) return Vector256.Max(best, next);
        if (typeof(T) == typeof(int)) return best | next;
        return Vector256.ConditionalSelect(Vector256.Equals(Vector256.Max(next & rank, best & rank), next & rank), next, best);
    }
#endif

    [MethodImpl(Inline)]
    static ushort Top<T>(ushort best, ushort next, ushort rank)
    {
        if (typeof(T) == typeof(byte)) return Math.Max(best, next);
        if (typeof(T) == typeof(int)) return (ushort)(best | next);
        return (next & rank) >= (best & rank) ? next : best;
    }

    [MethodImpl(Optimized)]
    static void Ahead<T>(int* starts, int count, in PackWord word, ushort* spans, ushort* row)
    {
        int second = word.Second, third = word.Third, key = word.Key;
#if NET
        if (Avx512BW.IsSupported)
        {
            var sums = Vector512.Create(word.Sums);
            var rank = Vector512.Create(word.Rank);
            var b = Vector512.Create((ushort)second);
            var c = Vector512.Create((ushort)third);
            Vector512<ushort> a0 = default, a1 = default, b0 = default, b1 = default, c0 = default, c1 = default, k0 = default, k1 = default;
            for (var k = 0; k < count; k++)
            {
                var at = spans + starts[k];
                var x = Vector512.Load(at);
                var y = Vector512.Load(at + 32);
                k0 = Top<T>(k0, x, rank);
                k1 = Top<T>(k1, y, rank);
                x &= sums;
                y &= sums;
                a0 += x;
                a1 += y;
                b0 += Avx512BW.ShiftRightLogicalVariable(x, b);
                b1 += Avx512BW.ShiftRightLogicalVariable(y, b);
                c0 += Avx512BW.ShiftRightLogicalVariable(x, c);
                c1 += Avx512BW.ShiftRightLogicalVariable(y, c);
            }
            (a0 - (b0 << second)).Store(row);
            (a1 - (b1 << second)).Store(row + 32);
            (b0 - (c0 << third - second)).Store(row + 64);
            (b1 - (c1 << third - second)).Store(row + 96);
            c0.Store(row + 128);
            c1.Store(row + 160);
            (k0 >> key).Store(row + 192);
            (k1 >> key).Store(row + 224);
            return;
        }
        if (Vector128.IsHardwareAccelerated)
        {
            var sums = Vector256.Create(word.Sums);
            var rank = Vector256.Create(word.Rank);
            for (var i = 0; i < 64; i += 16)
            {
                Vector256<ushort> a = default, b = default, c = default, best = default;
                for (var k = 0; k < count; k++)
                {
                    var x = Vector256.Load(spans + starts[k] + i);
                    best = Top<T>(best, x, rank);
                    x &= sums;
                    a += x;
                    b += x >> second;
                    c += x >> third;
                }
                (a - (b << second)).Store(row + i);
                (b - (c << third - second)).Store(row + 64 + i);
                c.Store(row + 128 + i);
                (best >> key).Store(row + 192 + i);
            }
            return;
        }
#endif
        for (var i = 0; i < 64; i++)
        {
            int a = 0, b = 0, c = 0;
            ushort best = 0;
            for (var k = 0; k < count; k++)
            {
                var x = spans[starts[k] + i];
                best = Top<T>(best, x, word.Rank);
                var sum = x & word.Sums;
                a += sum;
                b += sum >> second;
                c += sum >> third;
            }
            row[i] = (ushort)(a - (b << second));
            row[64 + i] = (ushort)(b - (c << third - second));
            row[128 + i] = (ushort)c;
            row[192 + i] = (ushort)(best >> key);
        }
    }

    [MethodImpl(Optimized)]
    internal static void Ahead(int* starts, int count, float* spans, float* row)
    {
#if NET
        if (Vector512.IsHardwareAccelerated)
        {
            Vector512<float> a = Vector512.Create(-0f), b = a, c = a, d = a;
            for (var k = 0; k < count; k++)
            {
                var at = spans + starts[k];
                a += Vector512.Load(at);
                b += Vector512.Load(at + 16);
                c += Vector512.Load(at + 32);
                d += Vector512.Load(at + 48);
            }
            a.Store(row);
            b.Store(row + 16);
            c.Store(row + 32);
            d.Store(row + 48);
            return;
        }
        if (Vector128.IsHardwareAccelerated)
        {
            for (var i = 0; i < 64; i += 16)
            {
                Vector256<float> a = Vector256.Create(-0f), b = a;
                for (var k = 0; k < count; k++)
                {
                    var at = spans + starts[k] + i;
                    a += Vector256.Load(at);
                    b += Vector256.Load(at + 8);
                }
                a.Store(row + i);
                b.Store(row + i + 8);
            }
            return;
        }
#endif
        for (var i = 0; i < 64; i++)
        {
            var a = -0f;
            for (var k = 0; k < count; k++) a += spans[starts[k] + i];
            row[i] = a;
        }
    }

    [MethodImpl(Optimized)]
    internal static void TurnAll(ushort* rows, byte* window, int stride, int count)
    {
#if NET
        if (Avx2.IsSupported)
        {
            for (var field = 0; field < 4; field++)
                for (var j = 0; j < count; j += 8)
                    for (var e = 0; e < 64; e += 8)
                        Block(rows + e * 256 + field * 64 + j, window + (nint)j * stride + field * 128 + e * 2, stride, Math.Min(8, count - j));
            return;
        }
#endif
        for (var e = 0; e < 64; e++) Turn(rows + e * 256, window + e * 2, stride, count);
    }

    internal static void Turn(ushort* row, byte* lane, int stride, int count)
    {
        for (var j = 0; j < count; j++, lane += stride)
            for (var field = 0; field < 4; field++) *(ushort*)(lane + field * 128) = row[field * 64 + j];
    }

#if NET
    [MethodImpl(Inline)]
    static void Block(ushort* from, byte* to, nint stride, int count)
    {
        const int Lane = 256;
        var a = Vector256.Create(Vector128.Load(from), Vector128.Load(from + 4 * Lane));
        var b = Vector256.Create(Vector128.Load(from + Lane), Vector128.Load(from + 5 * Lane));
        var c = Vector256.Create(Vector128.Load(from + 2 * Lane), Vector128.Load(from + 6 * Lane));
        var d = Vector256.Create(Vector128.Load(from + 3 * Lane), Vector128.Load(from + 7 * Lane));
        var ab = Avx2.UnpackLow(a, b).AsUInt32();
        var ba = Avx2.UnpackHigh(a, b).AsUInt32();
        var cd = Avx2.UnpackLow(c, d).AsUInt32();
        var dc = Avx2.UnpackHigh(c, d).AsUInt32();
        Pair(Avx2.UnpackLow(ab, cd), to, stride, count);
        Pair(Avx2.UnpackHigh(ab, cd), to + 2 * stride, stride, count - 2);
        Pair(Avx2.UnpackLow(ba, dc), to + 4 * stride, stride, count - 4);
        Pair(Avx2.UnpackHigh(ba, dc), to + 6 * stride, stride, count - 6);
    }

    [MethodImpl(Inline)]
    static void Pair(Vector256<uint> x, byte* to, nint stride, int count)
    {
        var y = Avx2.Permute4x64(x.AsUInt64(), 0xD8).AsUInt16();
        if (count > 0) y.GetLower().Store((ushort*)to);
        if (count > 1) y.GetUpper().Store((ushort*)(to + stride));
    }
#endif

    internal static void Gather<TCell>(TCell* cells, int columns, in PackWord word, ushort* frame, ushort* record) where TCell : unmanaged
    {
        if (word.Top == PackTop.Most) Gather<byte, TCell>(cells, columns, in word, frame, record);
        else if (word.Top == PackTop.Any) Gather<int, TCell>(cells, columns, in word, frame, record);
        else Gather<long, TCell>(cells, columns, in word, frame, record);
    }

    [MethodImpl(Optimized)]
    static void Gather<T, TCell>(TCell* cells, int columns, in PackWord word, ushort* frame, ushort* record) where TCell : unmanaged
    {
        int second = word.Second, third = word.Third, key = word.Key;
#if NET
        if (Avx2.IsSupported)
        {
            var sums = Vector256.Create(word.Sums);
            var rank = Vector256.Create(word.Rank);
            for (var i = 0; i < Lanes; i += 16)
            {
                Vector256<ushort> a = default, b = default, c = default, best = default;
                var p = cells + i;
                for (var k = 0; k < columns; k++, p += Lanes)
                {
                    Vector256<ushort> x;
                    if (typeof(TCell) == typeof(ushort))
                    {
                        var at = Vector256.Load((int*)p);
                        x = Avx2.Blend(Avx2.GatherVector256((int*)frame, at & Vector256.Create(0xFFFF), 2).AsUInt16(), Avx2.GatherVector256((int*)(frame - 1), at >>> 16, 2).AsUInt16(), 0xAA);
                    }
                    else
                    {
                        var low = Avx2.GatherVector256((int*)frame, Vector256.Load((int*)p), 2) & Vector256.Create(0xFFFF);
                        var high = Avx2.GatherVector256((int*)frame, Vector256.Load((int*)p + 8), 2) & Vector256.Create(0xFFFF);
                        x = Avx2.Permute4x64(Avx2.PackUnsignedSaturate(low, high).AsUInt64(), 0xD8).AsUInt16();
                    }
                    best = Top<T>(best, x, rank);
                    x &= sums;
                    a += x;
                    b += x >> second;
                    c += x >> third;
                }
                (a - (b << second)).Store(record + i);
                (b - (c << third - second)).Store(record + 64 + i);
                c.Store(record + 128 + i);
                (best >> key).Store(record + 192 + i);
            }
            return;
        }
#endif
        for (var i = 0; i < Lanes; i++)
        {
            int a = 0, b = 0, c = 0;
            ushort best = 0;
            for (var k = 0; k < columns; k++)
            {
                var x = frame[At(cells + k * Lanes + i)];
                best = Top<T>(best, x, word.Rank);
                var sum = x & word.Sums;
                a += sum;
                b += sum >> second;
                c += sum >> third;
            }
            record[i] = (ushort)(a - (b << second));
            record[64 + i] = (ushort)(b - (c << third - second));
            record[128 + i] = (ushort)c;
            record[192 + i] = (ushort)(best >> key);
        }
    }

    [MethodImpl(Inline)]
    static int At<TCell>(TCell* cell) where TCell : unmanaged => typeof(TCell) == typeof(ushort) ? *(ushort*)cell : *(int*)cell;

    [MethodImpl(Optimized)]
    internal static void Gather<TCell>(TCell* cells, int columns, float* rise, float* record) where TCell : unmanaged
    {
#if NET
        if (Avx2.IsSupported)
        {
            for (var i = 0; i < Lanes; i += 8)
            {
                var a = Vector256.Create(-0f);
                var p = cells + i;
                for (var k = 0; k < columns; k++, p += Lanes)
                    a += Avx2.GatherVector256(rise, typeof(TCell) == typeof(ushort) ? Avx2.ConvertToVector256Int32((ushort*)p) : Vector256.Load((int*)p), 4);
                a.Store(record + i);
            }
            return;
        }
#endif
        for (var i = 0; i < Lanes; i++)
        {
            var a = -0f;
            for (var k = 0; k < columns; k++) a += rise[At(cells + k * Lanes + i)];
            record[i] = a;
        }
    }

    [MethodImpl(Inline)]
    internal static void Line(ulong* from, ulong* to)
    {
#if NET
        if (Vector128.IsHardwareAccelerated)
        {
            for (var i = 0; i < 16; i += 4) Vector256.Load(from + i).Store(to + i);
            return;
        }
#endif
        for (var i = 0; i < 16; i++) to[i] = from[i];
    }

    [MethodImpl(Optimized)]
    internal static ulong Marks(ushort* lane)
    {
#if NET
        if (Avx512BW.IsSupported)
            return ~(Vector512.Equals(Vector512.Load(lane), default).ExtractMostSignificantBits() | Vector512.Equals(Vector512.Load(lane + 32), default).ExtractMostSignificantBits() << 32);
#endif
        return ~Equal(lane, 0);
    }

    [MethodImpl(Optimized)]
    internal static ulong Equal(ushort* lane, ushort value)
    {
        var mask = 0ul;
#if NET
        if (Vector128.IsHardwareAccelerated)
        {
            for (var i = 0; i < Lanes; i += 16) mask |= (ulong)Vector256.Equals(Vector256.Load(lane + i), Vector256.Create(value)).ExtractMostSignificantBits() << i;
            return mask;
        }
#endif
        for (var i = 0; i < Lanes; i++) mask |= lane[i] == value ? 1ul << i : 0;
        return mask;
    }

    [MethodImpl(Optimized)]
    internal static void Sum(ushort* words, PackField* f, uint minus, int* to)
    {
        var scaled = f->Op == PackOp.Scaled;
#if NET
        if (Vector256.IsHardwareAccelerated)
        {
            for (var i = 0; i < Lanes; i += 8)
            {
                Vector256<int> sum = default;
                for (var r = 0; r < f->Count; r++)
                {
                    var x = Vector256.WidenLower(Vector128.Load(words + f->Ref[r] + i).ToVector256Unsafe()).AsInt32() << f->Up[r];
                    sum = (minus >> r & 1) == 0 ? sum + x : sum - x;
                }
                if (scaled) sum = (Vector256.ConvertToSingle(sum) * f->Scale).AsInt32();
                sum.Store(to + i);
            }
            return;
        }
#endif
        for (var i = 0; i < Lanes; i++)
        {
            var sum = 0;
            for (var r = 0; r < f->Count; r++)
            {
                var x = words[f->Ref[r] + i] << f->Up[r];
                sum = (minus >> r & 1) == 0 ? sum + x : sum - x;
            }
            if (scaled) *(float*)(to + i) = sum * f->Scale;
            else to[i] = sum;
        }
    }

    internal static void Put(byte* from, int size, ulong rows, byte* to, int stride)
    {
        if (stride == 4 && size == 4)
        {
            Copy((int*)from, (int*)to, Lanes);
            return;
        }
        for (; rows != 0; rows &= rows - 1)
        {
            var i = Tz(rows);
            var at = to + (nint)i * stride;
            if (size == 4) *(int*)at = ((int*)from)[i];
            else if (size == 2) *(short*)at = (short)((int*)from)[i];
            else *at = (byte)((int*)from)[i];
        }
    }

    [MethodImpl(Optimized)]
    internal static void Look(ushort* lane, byte* table, int size, int* to)
    {
#if NET
        if (Avx2.IsSupported)
        {
            var scale = Vector256.Create(size);
            for (var i = 0; i < Lanes; i += 8) Avx2.GatherVector256((int*)table, Avx2.ConvertToVector256Int32(lane + i) * scale, 1).Store(to + i);
            return;
        }
#endif
        for (var i = 0; i < Lanes; i++) to[i] = *(int*)(table + (nint)lane[i] * size);
    }

    internal static void Look(ushort* lane, byte* table, int size, ulong rows, byte* to, int stride)
    {
        for (; rows != 0; rows &= rows - 1)
        {
            var i = Tz(rows);
            var from = table + (nint)lane[i] * size;
            var at = to + (nint)i * stride;
            if (size == 8) *(long*)at = *(long*)from;
            else if (size == 4) *(int*)at = *(int*)from;
            else Buffer.MemoryCopy(from, at, size, size);
        }
    }
}

#if NET
[System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
public static unsafe class KindSimd
{
    [MethodImpl(Inline)]
    public static Vector256<T> Mask<T>(ulong rows, int from)
    {
        var bits = Vector256.Create(1, 2, 4, 8, 16, 32, 64, 128);
        return Vector256.Equals(Vector256.Create((int)(rows >> from)) & bits, bits).As<int, T>();
    }

    [MethodImpl(Inline)]
    public static Vector256<T> Load<T>(T* at, int stride) where T : unmanaged
    {
        var p = (float*)at;
        if (stride == 4) return Vector256.Load(at);
        if (stride == 8 && Avx2.IsSupported)
            return Avx2.Permute4x64(Avx.Shuffle(Vector256.Load(p), Vector256.Load(p + 7), 0xD8).AsUInt64(), 0xD8).As<ulong, T>();
        var s = stride / 4;
        return Vector256.Create(p[0], p[s], p[2 * s], p[3 * s], p[4 * s], p[5 * s], p[6 * s], p[7 * s]).As<float, T>();
    }

    [MethodImpl(Inline)]
    public static void Store<T>(T* at, int stride, Vector256<T> value) where T : unmanaged
    {
        if (stride == 4)
        {
            value.Store(at);
            return;
        }
        var p = (float*)at;
        if (stride == 8 && Avx2.IsSupported)
        {
            var x = Avx2.Permute4x64(value.AsUInt64(), 0xD8).AsSingle();
            var low = Avx.Blend(Vector256.Load(p), Avx.UnpackLow(x, x), 0x55);
            var high = Avx.Blend(Vector256.Load(p + 7), Avx.UnpackHigh(x, x), 0xAA);
            low.Store(p);
            high.Store(p + 7);
            return;
        }
        for (var i = 0; i < 8; i++) p[i * (stride / 4)] = value.As<T, float>()[i];
    }
}
#endif
