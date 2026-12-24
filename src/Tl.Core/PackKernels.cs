#if NET
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
#endif
using static Tl.KindStore;

namespace Tl;

internal static unsafe class PackKernels
{
    const int Lanes = 64, Ticks = KindPack.Ahead;

    [MethodImpl(Inline)]
    static void Slide<T>(T* from, T* to, int count) where T : unmanaged
    {
#if TL_SIMD
        var run = 32 / sizeof(T);
        if (Vector128.IsHardwareAccelerated && count >= run)
        {
            for (var i = 0; i < count - run; i += run) Vector256.Load(from + i).Store(to + i);
            Vector256.Load(from + count - run).Store(to + count - run);
            return;
        }
#endif
        for (var i = 0; i < count; i++) to[i] = from[i];
    }

    [MethodImpl(Optimized)]
    internal static void Rotate<T>(T* from, T* to, int duration, int now, bool backward) where T : unmanaged
    {
        if (!backward)
        {
            Slide(from + now, to, duration - now);
            Slide(from, to + duration - now, now);
            return;
        }
        var x = duration - 1 - now;
        for (var i = 0; i < duration; i++)
        {
            to[i] = from[x];
            x = x == 0 ? duration - 1 : x - 1;
        }
    }

    [MethodImpl(Inline)]
    internal static int Used(ulong rows) => rows >> 32 != 0 ? rows >> 48 != 0 ? 64 : 48 : rows >> 16 != 0 ? 32 : 16;

    [MethodImpl(Optimized)]
    internal static int Starts(Playback* slots, int count, PackLap* laps, int timelines, bool back, int* to)
    {
        int n = 0, i = 0;
#if TL_SIMD
        if (Avx2.IsSupported)
        {
            var ids = stackalloc int[8];
            var hides = Vector256.Create(0xFF0000 | (int)(PlaybackFlags.Paused | PlaybackFlags.StartPending | PlaybackFlags.Ended | PlaybackFlags.Stopping) << 8);
            var enters = Vector256.Create((int)PlaybackFlags.ReenterPending << 8);
            var again = Vector256.Create((int)(PlaybackFlags.ReenterPending | PlaybackFlags.Began) << 8);
            var flip = Vector256.Create(back ? -1 : 0);
            for (; i + 8 <= count; i += 8)
            {
                Vector256<float> x = Vector256.Load((float*)(slots + i)), y = Vector256.Load((float*)(slots + i + 4));
                Vector256<int> at = Avx.Shuffle(x, y, 0x88).AsInt32(), flags = Avx.Shuffle(x, y, 0xDD).AsInt32();
                var id = at & Vector256.Create(0xFFFF);
                var hidden = Vector256.Equals(id, default) | ~Vector256.Equals(flags & hides, default) | Vector256.Equals(flags & again, enters);
                id += flags << 23 >> 31 & Vector256.Create(timelines);
                Avx2.AndNot(hidden, id).Store(ids);
                Vector256<int> a = Two(laps, ids), b = Two(laps, ids + 1), c = Two(laps, ids + 2), d = Two(laps, ids + 3);
                Vector256<long> ab = Avx2.UnpackLow(a, b).AsInt64(), cd = Avx2.UnpackLow(c, d).AsInt64(), ba = Avx2.UnpackHigh(a, b).AsInt64(), dc = Avx2.UnpackHigh(c, d).AsInt64();
                at = Vector256.ShiftRightLogical(at, 16) + Avx2.UnpackHigh(ba, dc).AsInt32();
                at = Vector256.Min(at.AsUInt32(), (at - Avx2.UnpackHigh(ab, cd).AsInt32()).AsUInt32()).AsInt32() ^ flip;
                Avx2.Permute4x64((at + Avx2.UnpackLow(ba, dc).AsInt32()).AsInt64(), 0xD8).AsInt32().Store(to + n);
                if (hidden == default)
                {
                    n += 8;
                    continue;
                }
                var shown = Avx2.Permute4x64((~hidden).AsInt64(), 0xD8).AsInt32().ExtractMostSignificantBits();
                for (var from = to + n; shown != 0; shown &= shown - 1) to[n++] = from[Tz((ulong)shown)];
            }
        }
#endif
        for (; i < count; i++)
        {
            var s = slots + i;
            if (!KindBlocks.Shows(s)) continue;
            var lap = laps + s->Timeline + ((s->Flags & PlaybackFlags.Reverse) != 0 ? timelines : 0);
            var x = s->Tick + lap->Now;
            if (x >= lap->Length) x -= lap->Length;
            to[n++] = lap->From + (back ? ~x : x);
        }
        return n;
    }

#if TL_SIMD
    [MethodImpl(Inline)]
    static Vector256<int> Two(PackLap* laps, int* ids) => Vector256.Create(Vector128.Load((int*)(laps + ids[0])), Vector128.Load((int*)(laps + ids[4])));
#endif

    internal static void Ahead(int* starts, int count, in PackWord word, ushort* spans, ushort* row)
    {
        if (word.Top == PackTop.Most) Ahead<byte>(starts, count, in word, spans, row);
        else if (word.Top == PackTop.Any) Ahead<int>(starts, count, in word, spans, row);
        else Ahead<long>(starts, count, in word, spans, row);
    }

#if TL_JIT
    [MethodImpl(Inline)]
    static Vector512<ushort> Top<T>(Vector512<ushort> best, Vector512<ushort> next, Vector512<ushort> rank) where T : unmanaged
    {
        if (sizeof(T) == 1) return Vector512.Max(best, next);
        if (sizeof(T) == 4) return best | next;
        return Vector512.ConditionalSelect(Vector512.GreaterThanOrEqual(next & rank, best & rank), next, best);
    }
#endif

#if TL_SIMD
    [MethodImpl(Inline)]
    static Vector256<ushort> Top<T>(Vector256<ushort> best, Vector256<ushort> next, Vector256<ushort> rank) where T : unmanaged
    {
        if (sizeof(T) == 1) return Vector256.Max(best, next);
        if (sizeof(T) == 4) return best | next;
        return Vector256.ConditionalSelect(Vector256.Equals(Vector256.Max(next & rank, best & rank), next & rank), next, best);
    }

    [MethodImpl(Inline)]
    static void Close(Vector256<ushort> a, Vector256<ushort> b, Vector256<ushort> c, Vector256<ushort> best, int second, int third, int key, ushort* to, int run)
    {
        (a - (b << second)).Store(to);
        (b - (c << third - second)).Store(to + run);
        c.Store(to + 2 * run);
        (best >> key).Store(to + 3 * run);
    }
#endif

    [MethodImpl(Inline)]
    static ushort Top<T>(ushort best, ushort next, ushort rank) where T : unmanaged
    {
        if (sizeof(T) == 1) return Math.Max(best, next);
        if (sizeof(T) == 4) return (ushort)(best | next);
        return (next & rank) >= (best & rank) ? next : best;
    }

    [MethodImpl(Optimized)]
    static void Ahead<T>(int* starts, int count, in PackWord word, ushort* spans, ushort* row) where T : unmanaged
    {
        int second = word.Second, third = word.Third, key = word.Key;
#if TL_JIT
        if (Avx512BW.IsSupported)
        {
            var sums = Vector512.Create(word.Sums);
            var rank = Vector512.Create(word.Rank);
            for (var i = 0; i < Ticks; i += 32)
            {
                Vector512<ushort> a = default, b = default, c = default, best = default;
                for (var k = 0; k < count; k++)
                {
                    var x = Vector512.Load(spans + starts[k] + i);
                    best = Top<T>(best, x, rank);
                    x &= sums;
                    a += x;
                    b += x >> second;
                    c += x >> third;
                }
                (a - (b << second)).Store(row + i);
                (b - (c << third - second)).Store(row + Ticks + i);
                c.Store(row + 2 * Ticks + i);
                (best >> key).Store(row + 3 * Ticks + i);
            }
            return;
        }
#endif
#if TL_SIMD
        if (Vector128.IsHardwareAccelerated)
        {
            var sums = Vector256.Create(word.Sums);
            var rank = Vector256.Create(word.Rank);
            for (var i = 0; i < Ticks; i += 32)
            {
                Vector256<ushort> a = default, b = default, c = default, best = default, d = default, e = default, f = default, rest = default;
                for (var k = 0; k < count; k++)
                {
                    var at = spans + starts[k] + i;
                    Vector256<ushort> x = Vector256.Load(at), y = Vector256.Load(at + 16);
                    best = Top<T>(best, x, rank);
                    rest = Top<T>(rest, y, rank);
                    x &= sums;
                    y &= sums;
                    a += x;
                    d += y;
                    b += x >> second;
                    e += y >> second;
                    c += x >> third;
                    f += y >> third;
                }
                Close(a, b, c, best, second, third, key, row + i, Ticks);
                Close(d, e, f, rest, second, third, key, row + i + 16, Ticks);
            }
            return;
        }
#endif
        for (var i = 0; i < Ticks; i++)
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
            row[Ticks + i] = (ushort)(b - (c << third - second));
            row[2 * Ticks + i] = (ushort)c;
            row[3 * Ticks + i] = (ushort)(best >> key);
        }
    }

    [MethodImpl(Optimized)]
    internal static void Ahead(int* starts, int count, float* spans, float* row)
    {
#if TL_SIMD
        if (Vector128.IsHardwareAccelerated)
        {
            for (var i = 0; i < Ticks; i += 16)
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
        for (var i = 0; i < Ticks; i++)
        {
            var a = -0f;
            for (var k = 0; k < count; k++) a += spans[starts[k] + i];
            row[i] = a;
        }
    }

    [MethodImpl(Optimized)]
    internal static void Turn(ushort* from, byte* to, int record, int count, int mask)
    {
#if TL_SIMD
        if (Avx2.IsSupported && mask == 255)
        {
            for (var j = 0; j < count; j += 8) Block(from + j, to + (nint)j * record, record, Math.Min(8, count - j));
            return;
        }
#endif
        for (; mask != 0; mask &= mask - 1)
        {
            var e = Tz((ulong)mask);
            for (var j = 0; j < count; j++) *(ushort*)(to + (nint)j * record + 2 * e) = from[e * 4 * Ticks + j];
        }
    }

#if TL_SIMD
    [MethodImpl(Inline)]
    static void Block(ushort* from, byte* to, nint stride, int count)
    {
        const int Lane = 4 * Ticks;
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

    [MethodImpl(Inline)]
    internal static void Gather<TCell>(TCell* cells, int columns, int stride, in PackWord word, ushort* frame, ushort* record, int lanes) where TCell : unmanaged
    {
        if (word.Top == PackTop.Most) Gather<byte, TCell>(cells, columns, stride, in word, frame, record, lanes);
        else if (word.Top == PackTop.Any) Gather<int, TCell>(cells, columns, stride, in word, frame, record, lanes);
        else Gather<long, TCell>(cells, columns, stride, in word, frame, record, lanes);
    }

    [MethodImpl(Optimized)]
    static void Gather<T, TCell>(TCell* cells, int columns, int stride, in PackWord word, ushort* frame, ushort* record, int lanes) where T : unmanaged where TCell : unmanaged
    {
        int second = word.Second, third = word.Third, key = word.Key;
#if TL_SIMD
        if (Vector128.IsHardwareAccelerated)
        {
            var sums = Vector256.Create(word.Sums);
            var rank = Vector256.Create(word.Rank);
            for (var i = 0; i < lanes; i += 16)
            {
                Vector256<ushort> a = default, b = default, c = default, best = default;
                var p = cells + i;
                for (var k = 0; k < columns; k++, p += stride)
                {
                    var x = Vector256.Create(Four(p, frame), Four(p + 4, frame), Four(p + 8, frame), Four(p + 12, frame)).AsUInt16();
                    best = Top<T>(best, x, rank);
                    x &= sums;
                    a += x;
                    b += x >> second;
                    c += x >> third;
                }
                Close(a, b, c, best, second, third, key, record + i, 64);
            }
            return;
        }
#endif
        for (var i = 0; i < lanes; i++) One<T, TCell>(cells + i, columns, stride, in word, frame, record + i);
    }

    internal static void One<TCell>(TCell* cells, int columns, int stride, in PackWord word, ushort* frame, ushort* record) where TCell : unmanaged
    {
        if (word.Top == PackTop.Most) One<byte, TCell>(cells, columns, stride, in word, frame, record);
        else if (word.Top == PackTop.Any) One<int, TCell>(cells, columns, stride, in word, frame, record);
        else One<long, TCell>(cells, columns, stride, in word, frame, record);
    }

    [MethodImpl(Optimized)]
    static void One<T, TCell>(TCell* cells, int columns, int stride, in PackWord word, ushort* frame, ushort* record) where T : unmanaged where TCell : unmanaged
    {
        int a = 0, b = 0, c = 0;
        ushort best = 0;
        for (var k = 0; k < columns; k++)
        {
            var x = frame[At(cells + k * stride)];
            best = Top<T>(best, x, word.Rank);
            var sum = x & word.Sums;
            a += sum;
            b += sum >> word.Second;
            c += sum >> word.Third;
        }
        record[0] = (ushort)(a - (b << word.Second));
        record[64] = (ushort)(b - (c << word.Third - word.Second));
        record[128] = (ushort)c;
        record[192] = (ushort)(best >> word.Key);
    }

    [MethodImpl(Inline)]
    static ulong Four<TCell>(TCell* cells, ushort* frame) where TCell : unmanaged
    {
        if (sizeof(TCell) == 2)
        {
            var at = *(ulong*)cells;
            return frame[(ushort)at] | (ulong)frame[(ushort)(at >> 16)] << 16 | (ulong)frame[(ushort)(at >> 32)] << 32 | (ulong)frame[at >> 48] << 48;
        }
        var wide = (int*)cells;
        return frame[wide[0]] | (ulong)frame[wide[1]] << 16 | (ulong)frame[wide[2]] << 32 | (ulong)frame[wide[3]] << 48;
    }

    [MethodImpl(Inline)]
    static int At<TCell>(TCell* cell) where TCell : unmanaged => sizeof(TCell) == 2 ? *(ushort*)cell : *(int*)cell;

    [MethodImpl(Optimized)]
    internal static void Gather<TCell>(TCell* cells, int columns, int stride, float* rise, float* record, int lanes) where TCell : unmanaged
    {
        for (var i = 0; i < lanes; i++) One(cells + i, columns, stride, rise, record + i);
    }

    [MethodImpl(Inline)]
    internal static void One<TCell>(TCell* cells, int columns, int stride, float* rise, float* record) where TCell : unmanaged
    {
        var a = -0f;
        for (var k = 0; k < columns; k++) a += rise[At(cells + k * stride)];
        *record = a;
    }

    [MethodImpl(Inline)]
    internal static void Line(ulong* from, ulong* to)
    {
#if TL_SIMD
        if (Vector128.IsHardwareAccelerated)
        {
            for (var i = 0; i < 16; i += 4) Vector256.Load(from + i).Store(to + i);
            return;
        }
#endif
        for (var i = 0; i < 16; i++) to[i] = from[i];
    }

    [MethodImpl(Inline)]
    internal static ulong Marks(byte* record, uint mark, int lanes)
    {
        var lane = (ushort*)record + (ushort)mark;
        var has = 0ul;
#if TL_SIMD
        if (Vector128.IsHardwareAccelerated)
        {
            var bits = Vector256.Create((ushort)(mark >> 16));
            for (var i = 0; i < lanes; i += 16) has |= (ulong)Vector256.Equals(Vector256.Load(lane + i) & bits, default).ExtractMostSignificantBits() << i;
            return ~has;
        }
#endif
        for (var i = 0; i < lanes; i++) has |= (lane[i] & mark >> 16) != 0 ? 1ul << i : 0;
        return has;
    }

    [MethodImpl(Inline)]
    internal static ulong Equal(ushort* lane, ushort value)
    {
        var mask = 0ul;
#if TL_SIMD
        if (Vector128.IsHardwareAccelerated)
        {
            for (var i = 0; i < Lanes; i += 16) mask |= (ulong)Vector256.Equals(Vector256.Load(lane + i), Vector256.Create(value)).ExtractMostSignificantBits() << i;
            return mask;
        }
#endif
        for (var i = 0; i < Lanes; i++) mask |= lane[i] == value ? 1ul << i : 0;
        return mask;
    }

    [MethodImpl(Inline)]
    internal static void Sum(ushort* words, PackField* f, uint minus, ulong rows, int* to)
    {
        var scale = f->Scale;
        var mask = f->Mask;
#if TL_SIMD
        if (Vector256.IsHardwareAccelerated && Pop(rows) > 7)
        {
            var first = words + f->Ref[0];
            var lanes = Used(rows);
            int up = f->Up[0], count = f->Count;
            var low = Vector256.Create((int)mask);
            var sign = Vector256.Create(-(int)(minus & 1));
            for (var i = 0; i < lanes; i += 8)
            {
                var sum = ((Vector256.WidenLower(Vector128.Load(first + i).ToVector256Unsafe()).AsInt32() & low) << up ^ sign) - sign;
                for (var r = 1; r < count; r++)
                {
                    var x = Vector256.WidenLower(Vector128.Load(words + f->Ref[r] + i).ToVector256Unsafe()).AsInt32() << f->Up[r];
                    sum = (minus >> r & 1) == 0 ? sum + x : sum - x;
                }
                if (scale != 0) sum = (Vector256.ConvertToSingle(sum) * scale).AsInt32();
                sum.Store(to + i);
            }
            return;
        }
#endif
        for (; rows != 0; rows &= rows - 1)
        {
            int i = Tz(rows), sum = 0;
            for (var r = 0; r < f->Count; r++)
            {
                var x = (int)(words[f->Ref[r] + i] & mask) << f->Up[r];
                sum = (minus >> r & 1) == 0 ? sum + x : sum - x;
            }
            if (scale != 0) *(float*)(to + i) = sum * scale;
            else to[i] = sum;
        }
    }

    [MethodImpl(Optimized)]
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

    [MethodImpl(Inline)]
    static ulong Two(ushort* lane, byte* table, int size) => *(uint*)(table + (nint)lane[0] * size) | (ulong)*(uint*)(table + (nint)lane[1] * size) << 32;

    [MethodImpl(Optimized)]
    internal static void Look(ushort* lane, byte* table, int size, int* to)
    {
#if TL_SIMD
        if (Vector128.IsHardwareAccelerated)
        {
            for (var i = 0; i < Lanes; i += 8)
                Vector256.Create(Two(lane + i, table, size), Two(lane + i + 2, table, size), Two(lane + i + 4, table, size), Two(lane + i + 6, table, size)).AsInt32().Store(to + i);
            return;
        }
#endif
        for (var i = 0; i < Lanes; i++) to[i] = *(int*)(table + (nint)lane[i] * size);
    }

    [MethodImpl(Inline)]
    static void Four(ulong at, byte* table, int size, byte* to)
    {
        if (size == 4)
        {
            var from = (int*)table;
            ((int*)to)[0] = from[(ushort)at];
            ((int*)to)[1] = from[(ushort)(at >> 16)];
            ((int*)to)[2] = from[(ushort)(at >> 32)];
            ((int*)to)[3] = from[at >> 48];
            return;
        }
        var wide = (long*)table;
        ((long*)to)[0] = wide[(ushort)at];
        ((long*)to)[1] = wide[(ushort)(at >> 16)];
        ((long*)to)[2] = wide[(ushort)(at >> 32)];
        ((long*)to)[3] = wide[at >> 48];
    }

    [MethodImpl(Optimized)]
    internal static void Look(ushort* lane, byte* table, int size, ulong rows, byte* to, int stride)
    {
#if TL_SIMD
        if (Vector128.IsHardwareAccelerated && stride == size && size is 4 or 8 && Pop(rows) > 15)
        {
            var bits = Vector128.Create((ushort)1, 2, 4, 8, 16, 32, 64, 128);
            for (var i = 0; i < Lanes; i += 8)
            {
                var at = (Vector128.Load(lane + i) & Vector128.Equals(Vector128.Create((ushort)(rows >> i)) & bits, bits)).AsUInt64();
                Four(at.GetElement(0), table, size, to + i * size);
                Four(at.GetElement(1), table, size, to + (i + 4) * size);
            }
            return;
        }
#endif
        for (; rows != 0; rows &= rows - 1)
        {
            var i = Tz(rows);
            var from = table + (nint)lane[i] * size;
            var at = to + (nint)i * stride;
            if (size == 8) *(long*)at = *(long*)from;
            else if (size == 4) *(int*)at = *(int*)from;
            else CopyValue(at, from, size);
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
    public static Vector256<T> Load<T>(void* rows, int at, int stride) where T : unmanaged
    {
        var p = (float*)rows;
        if (stride == 4) return Vector256.Load((T*)p);
        if (stride == 8 && Avx2.IsSupported)
        {
            Vector256<float> low = Vector256.Load(p), high = Vector256.Load(p + 8);
            return Avx2.Permute4x64((at == 0 ? Avx.Shuffle(low, high, 0x88) : Avx.Shuffle(low, high, 0xDD)).AsUInt64(), 0xD8).As<ulong, T>();
        }
        p += at / 4;
        var s = stride / 4;
        return Vector256.Create(p[0], p[s], p[2 * s], p[3 * s], p[4 * s], p[5 * s], p[6 * s], p[7 * s]).As<float, T>();
    }

    [MethodImpl(Inline)]
    public static void Store<T>(void* rows, int at, int stride, Vector256<T> value) where T : unmanaged
    {
        var p = (float*)rows;
        if (stride == 4)
        {
            value.Store((T*)p);
            return;
        }
        if (stride == 8 && Avx2.IsSupported)
        {
            var x = Avx2.Permute4x64(value.AsUInt64(), 0xD8).AsSingle();
            Vector256<float> low = Vector256.Load(p), high = Vector256.Load(p + 8);
            (at == 0 ? Avx.Blend(low, Avx.UnpackLow(x, x), 0x55) : Avx.Blend(low, Avx.UnpackLow(x, x), 0xAA)).Store(p);
            (at == 0 ? Avx.Blend(high, Avx.UnpackHigh(x, x), 0x55) : Avx.Blend(high, Avx.UnpackHigh(x, x), 0xAA)).Store(p + 8);
            return;
        }
        for (var i = 0; i < 8; i++) p[i * (stride / 4) + at / 4] = value.As<T, float>()[i];
    }
}
#endif
