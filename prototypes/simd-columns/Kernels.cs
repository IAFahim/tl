using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using KindPure;

[module: SkipLocalsInit]

namespace SimdColumns;

[StructLayout(LayoutKind.Sequential)]
public unsafe struct Totals
{
    public fixed ushort Lift[64];
    public fixed ushort Damage[64];
    public fixed ushort Stat[64];
    public fixed ushort Key[64];
}

public unsafe struct Bodies
{
    public Motion* Motion;
    public WalkStat* WalkStat;
    public JumpPower* JumpPower;
    public Stamina* Stamina;
    public Health* Health;
}

public static unsafe class Kernels
{
    const MethodImplOptions Hot = MethodImplOptions.AggressiveOptimization;

    public static bool Wide = Avx512Vbmi.IsSupported;
    public static bool Simd = Avx2.IsSupported;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Copy(ushort* from, ushort* to, int count)
    {
        for (var i = 0; i < count; i += 16) Vector256.Store(Vector256.Load(from + i), to + i);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Copy(float* from, float* to, int count)
    {
        for (var i = 0; i < count; i += 8) Vector256.Store(Vector256.Load(from + i), to + i);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Ramp(int* to, int ring, int at, int last, int span, bool backward)
    {
        var tick = Vector256<int>.Indices + Vector256.Create(at);
        var wrap = Vector256.Create(ring);
        var end = Vector256.Create(last);
        var from = Vector256.Create(backward ? span + last : span);
        for (var i = 0; i < ring; i += 8, tick += Vector256.Create(8))
        {
            var x = tick - (Vector256.GreaterThanOrEqual(tick, wrap) & wrap);
            var y = backward ? from - x : from + x;
            Vector256.ConditionalSelect(Vector256.GreaterThan(x, end), Vector256.Create(Tables.Ahead), y).Store(to + i);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Fetch(void* at, int bytes)
    {
        if (Sse.IsSupported)
            for (var i = 0; i < bytes; i += 64) Sse.Prefetch0((byte*)at + i);
    }

    [MethodImpl(Hot)]
    static void Split512(Tables t, ushort* words, float* lifts, int ring, byte* planes)
    {
        var keep = Vector512.LessThan(Vector512<byte>.Indices, Vector512.Create((byte)ring));
        var a = Vector512.Load(words);
        var b = Vector512.Load(words + 32);
        Store(a, b, t.Lift.Mask, t.Lift.At, keep, planes);
        Store(a, b, t.Damage.Mask, t.Damage.At, keep, planes + 64);
        Store(a, b, t.Stat.Mask, t.Stat.At, keep, planes + 128);
        Store(a, b, 0xFFFF, t.Key, keep, planes + 192);
        if (lifts == null) return;
        var low = Vector512.Create(255u);
        for (var p = 0; p < 4; p++)
        {
            var x = Vector512.Narrow(Vector512.Load((uint*)lifts) >> 8 * p & low, Vector512.Load((uint*)lifts + 16) >> 8 * p & low);
            var y = Vector512.Narrow(Vector512.Load((uint*)lifts + 32) >> 8 * p & low, Vector512.Load((uint*)lifts + 48) >> 8 * p & low);
            var rest = p == 3 ? Vector512.Create((byte)0x80) : default;
            Vector512.ConditionalSelect(keep, Vector512.Narrow(x, y), rest).Store(planes + 256 + 64 * p);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static void Store(Vector512<ushort> a, Vector512<ushort> b, int mask, int shift, Vector512<byte> keep, byte* to)
    {
        var m = Vector512.Create((ushort)mask);
        (Vector512.Narrow((a & m) >> shift, (b & m) >> shift) & keep).Store(to);
    }

    static readonly byte[] Window = [.. Enumerable.Repeat((byte)255, 64), .. new byte[64]];

    [MethodImpl(Hot)]
    public static void Split(Tables t, ushort* words, float* lifts, int ring, byte* planes)
    {
        if (Wide)
        {
            Split512(t, words, lifts, ring, planes);
            return;
        }
        fixed (byte* window = Window)
            for (var i = 0; i < 64; i += 32)
            {
                var keep = Vector256.Load(window + 64 - ring + i);
                var a = Vector256.Load(words + i);
                var b = Vector256.Load(words + i + 16);
                Store(a, b, t.Lift.Mask, t.Lift.At, keep, planes + i);
                Store(a, b, t.Damage.Mask, t.Damage.At, keep, planes + 64 + i);
                Store(a, b, t.Stat.Mask, t.Stat.At, keep, planes + 128 + i);
                Store(a, b, 0xFFFF, t.Key, keep, planes + 192 + i);
                if (lifts == null) continue;
                var idle = Vector256.Create(0x80000000u);
                for (var p = 0; p < 4; p++)
                {
                    var low = Vector256.Create(255u);
                    var x = Vector256.Narrow(Vector256.Load((uint*)lifts + i) >> 8 * p & low, Vector256.Load((uint*)lifts + i + 8) >> 8 * p & low);
                    var y = Vector256.Narrow(Vector256.Load((uint*)lifts + i + 16) >> 8 * p & low, Vector256.Load((uint*)lifts + i + 24) >> 8 * p & low);
                    var rest = p == 3 ? Vector256.Create((byte)0x80) : default;
                    Vector256.ConditionalSelect(keep, Vector256.Narrow(x, y), rest).Store(planes + 256 + 64 * p + i);
                }
            }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static void Store(Vector256<ushort> a, Vector256<ushort> b, int mask, int shift, Vector256<byte> keep, byte* to)
    {
        var m = Vector256.Create((ushort)mask);
        (Vector256.Narrow((a & m) >> shift, (b & m) >> shift) & keep).Store(to);
    }

    [MethodImpl(Hot)]
    public static void Mixed(ushort* cells, int columns, Tables t, Totals* o)
    {
        if (!Simd) { MixedScalar(cells, columns, t, o); return; }
        var frame = (int*)t.Frame;
        var before = (int*)(t.Frame - 1);
        var even = Vector256.Create(0xFFFF);
        var sums = Vector256.Create((ushort)(t.Lift.Mask | t.Damage.Mask | t.Stat.Mask));
        var ud = Vector256.Create(t.Damage.Up);
        var us = Vector256.Create(t.Stat.Up);
        var key = Vector128.CreateScalar((ushort)t.Key);
        var td = Vector256.Create((ushort)(1 << t.Damage.At));
        var ts = Vector256.Create((ushort)(1 << (t.Stat.At - t.Damage.At)));
        for (var half = 0; half < 64; half += 32)
        {
            Vector256<ushort> l0 = default, l1 = default, d0 = default, d1 = default, s0 = default, s1 = default, k0 = default, k1 = default;
            var p = cells + half;
            for (var k = 0; k < columns; k++, p += 64)
            {
                var c0 = Vector256.Load((int*)p);
                var c1 = Vector256.Load((int*)(p + 16));
                var w0 = Avx2.Blend(Avx2.GatherVector256(frame, c0 & even, 2).AsUInt16(), Avx2.GatherVector256(before, c0 >>> 16, 2).AsUInt16(), 0xAA);
                var w1 = Avx2.Blend(Avx2.GatherVector256(frame, c1 & even, 2).AsUInt16(), Avx2.GatherVector256(before, c1 >>> 16, 2).AsUInt16(), 0xAA);
                k0 = Avx2.Max(k0, w0);
                k1 = Avx2.Max(k1, w1);
                w0 &= sums;
                w1 &= sums;
                l0 += w0;
                l1 += w1;
                d0 += Avx2.MultiplyHigh(w0, ud);
                d1 += Avx2.MultiplyHigh(w1, ud);
                s0 += Avx2.MultiplyHigh(w0, us);
                s1 += Avx2.MultiplyHigh(w1, us);
            }
            Add(o->Lift + half, l0 - d0 * td, l1 - d1 * td);
            Add(o->Damage + half, d0 - s0 * ts, d1 - s1 * ts);
            Add(o->Stat + half, s0, s1);
            Most(o->Key + half, Avx2.ShiftRightLogical(k0, key), Avx2.ShiftRightLogical(k1, key));
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static void Add(ushort* to, Vector256<ushort> a, Vector256<ushort> b)
    {
        (Vector256.Load(to) + a).Store(to);
        (Vector256.Load(to + 16) + b).Store(to + 16);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static void Most(ushort* to, Vector256<ushort> a, Vector256<ushort> b)
    {
        Avx2.Max(Vector256.Load(to), a).Store(to);
        Avx2.Max(Vector256.Load(to + 16), b).Store(to + 16);
    }

    static void MixedScalar(ushort* cells, int columns, Tables t, Totals* o)
    {
        for (var k = 0; k < columns; k++, cells += 64)
            for (var e = 0; e < 64; e++)
            {
                int w = t.Frame[cells[e]];
                o->Lift[e] += (ushort)t.Lift.Of(w);
                o->Damage[e] += (ushort)t.Damage.Of(w);
                o->Stat[e] += (ushort)t.Stat.Of(w);
                o->Key[e] = Math.Max(o->Key[e], (ushort)(w >> t.Key));
            }
    }

    [MethodImpl(Hot)]
    public static void Look(ushort* cells, int columns, Tables t, ushort* o, float* sums)
    {
        var spans = t.Spans;
        var lifts = t.LiftSpans;
        var where = t.Where;
        var starts = stackalloc int[columns];
        for (var k = 0; k < columns; k++) starts[k] = where[cells[k * 64]];
        if (Vector512.IsHardwareAccelerated && Wide) Look512(starts, columns, t, spans, lifts, o, sums);
        else Look256(starts, columns, t, spans, lifts, o, sums);
    }

    [MethodImpl(Hot)]
    static void Look512(int* starts, int columns, Tables t, ushort* spans, float* lifts, ushort* o, float* sums)
    {
        var fields = Vector512.Create((ushort)(t.Lift.Mask | t.Damage.Mask | t.Stat.Mask));
        var damage = t.Damage.At;
        var stat = t.Stat.At;
        var toDamage = Vector512.Create((ushort)damage);
        var toStat = Vector512.Create((ushort)stat);
        Vector512<ushort> l0 = default, l1 = default, d0 = default, d1 = default, s0 = default, s1 = default, k0 = default, k1 = default;
        for (var k = 0; k < columns; k++)
        {
            var at = spans + starts[k];
            var w0 = Vector512.Load(at);
            var w1 = Vector512.Load(at + 32);
            k0 = Vector512.Max(k0, w0);
            k1 = Vector512.Max(k1, w1);
            w0 &= fields;
            w1 &= fields;
            l0 += w0;
            l1 += w1;
            d0 += Avx512BW.ShiftRightLogicalVariable(w0, toDamage);
            d1 += Avx512BW.ShiftRightLogicalVariable(w1, toDamage);
            s0 += Avx512BW.ShiftRightLogicalVariable(w0, toStat);
            s1 += Avx512BW.ShiftRightLogicalVariable(w1, toStat);
        }
        (l0 - (d0 << damage)).Store(o);
        (l1 - (d1 << damage)).Store(o + 32);
        (d0 - (s0 << stat - damage)).Store(o + 64);
        (d1 - (s1 << stat - damage)).Store(o + 96);
        s0.Store(o + 128);
        s1.Store(o + 160);
        (k0 >> t.Key).Store(o + 192);
        (k1 >> t.Key).Store(o + 224);
        if (lifts == null) return;
        var a = Vector512.Create(-0f);
        var b = a;
        var c = a;
        var d = a;
        for (var k = 0; k < columns; k++)
        {
            var at = lifts + starts[k];
            a += Vector512.Load(at);
            b += Vector512.Load(at + 16);
            c += Vector512.Load(at + 32);
            d += Vector512.Load(at + 48);
        }
        a.Store(sums);
        b.Store(sums + 16);
        c.Store(sums + 32);
        d.Store(sums + 48);
    }

    [MethodImpl(Hot)]
    static void Look256(int* starts, int columns, Tables t, ushort* spans, float* lifts, ushort* o, float* sums)
    {
        var fields = Vector256.Create((ushort)(t.Lift.Mask | t.Damage.Mask | t.Stat.Mask));
        var damage = t.Damage.At;
        var stat = t.Stat.At;
        for (var i = 0; i < 64; i += 16)
        {
            Vector256<ushort> l = default, d = default, s = default, m = default;
            for (var k = 0; k < columns; k++)
            {
                var w = Vector256.Load(spans + starts[k] + i);
                m = Vector256.Max(m, w);
                w &= fields;
                l += w;
                d += w >> damage;
                s += w >> stat;
            }
            (l - (d << damage)).Store(o + i);
            (d - (s << stat - damage)).Store(o + 64 + i);
            s.Store(o + 128 + i);
            (m >> t.Key).Store(o + 192 + i);
        }
        for (var i = 0; lifts != null && i < 64; i += 8)
        {
            var a = Vector256.Create(-0f);
            for (var k = 0; k < columns; k++) a += Vector256.Load(lifts + starts[k] + i);
            a.Store(sums + i);
        }
    }

    [MethodImpl(Hot)]
    public static void Transpose(ushort* rows, float* sums, Totals* window, float* sumWindow, int count)
    {
        if (!Simd)
        {
            for (var e = 0; e < 64; e++)
                for (var field = 0; field < 4; field++)
                    for (var j = 0; j < count; j++) ((ushort*)(window + j))[field * 64 + e] = rows[e * 256 + field * 64 + j];
            count = sums == null ? 0 : count;
        }
        else
        for (var field = 0; field < 4; field++)
            for (var j = 0; j < count; j += 8)
            {
                var to = (ushort*)(window + j) + field * 64;
                for (var e = 0; e < 64; e += 8)
                    Transpose(rows + e * 256 + field * 64 + j, to + e);
            }
        for (var j = 0; sums != null && j < count; j++)
            for (var e = 0; e < 64; e++) sumWindow[j * 64 + e] = sums[e * 64 + j];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static void Transpose(ushort* from, ushort* to)
    {
        const int Lane = 256, Tick = 256;
        var a = Vector256.Create(Vector128.Load(from), Vector128.Load(from + 4 * Lane));
        var b = Vector256.Create(Vector128.Load(from + Lane), Vector128.Load(from + 5 * Lane));
        var c = Vector256.Create(Vector128.Load(from + 2 * Lane), Vector128.Load(from + 6 * Lane));
        var d = Vector256.Create(Vector128.Load(from + 3 * Lane), Vector128.Load(from + 7 * Lane));
        var ab = Avx2.UnpackLow(a, b).AsUInt32();
        var ba = Avx2.UnpackHigh(a, b).AsUInt32();
        var cd = Avx2.UnpackLow(c, d).AsUInt32();
        var dc = Avx2.UnpackHigh(c, d).AsUInt32();
        Pair(Avx2.UnpackLow(ab, cd), to);
        Pair(Avx2.UnpackHigh(ab, cd), to + 2 * Tick);
        Pair(Avx2.UnpackLow(ba, dc), to + 4 * Tick);
        Pair(Avx2.UnpackHigh(ba, dc), to + 6 * Tick);

        static void Pair(Vector256<uint> x, ushort* to)
        {
            var y = Avx2.Permute4x64(x.AsUInt64(), 0xD8).AsUInt16();
            y.GetLower().Store(to);
            y.GetUpper().Store(to + Tick);
        }
    }

    [MethodImpl(Hot)]
    public static void MixedLift(ushort* cells, int columns, float* lifts, float* sum)
    {
        if (!Simd)
        {
            for (var k = 0; k < columns; k++, cells += 64)
                for (var e = 0; e < 64; e++) sum[e] += lifts[cells[e]];
            return;
        }
        for (var half = 0; half < 64; half += 32)
        {
            var to = sum + half;
            var a = Vector256.Load(to);
            var b = Vector256.Load(to + 8);
            var c = Vector256.Load(to + 16);
            var d = Vector256.Load(to + 24);
            var p = cells + half;
            for (var k = 0; k < columns; k++, p += 64)
            {
                a += Avx2.GatherVector256(lifts, Avx2.ConvertToVector256Int32(p), 4);
                b += Avx2.GatherVector256(lifts, Avx2.ConvertToVector256Int32(p + 8), 4);
                c += Avx2.GatherVector256(lifts, Avx2.ConvertToVector256Int32(p + 16), 4);
                d += Avx2.GatherVector256(lifts, Avx2.ConvertToVector256Int32(p + 24), 4);
            }
            a.Store(to);
            b.Store(to + 8);
            c.Store(to + 16);
            d.Store(to + 24);
        }
    }

    public static void Packed(byte* phases, ushort* tags, int columns, Tables t, Totals* o)
    {
        if (Wide) Packed512(phases, tags, columns, t, o);
        else if (Simd) Packed256(phases, tags, columns, t, o);
        else PackedScalar(phases, tags, columns, t, o);
    }

    [MethodImpl(Hot)]
    static void Packed512(byte* p, ushort* tags, int columns, Tables t, Totals* o)
    {
        var planes = t.Planes - t.PlaneBytes;
        var stride = (nuint)t.PlaneBytes;
        var flush = t.Flush;
        Vector512<ushort> ll = default, lh = default, dl = default, dh = default, sl = default, sh = default;
        var key = Vector512<byte>.Zero;
        for (var k = 0; k < columns;)
        {
            var end = Math.Min(columns, k + flush);
            Vector512<byte> l = default, d = default, s = default;
            for (; k < end; k++, p += 64)
            {
                var x = Vector512.Load(p);
                var q = planes + tags[k] * stride;
                l += Avx512Vbmi.PermuteVar64x8(Vector512.Load(q), x);
                d += Avx512Vbmi.PermuteVar64x8(Vector512.Load(q + 64), x);
                s += Avx512Vbmi.PermuteVar64x8(Vector512.Load(q + 128), x);
                key = Avx512BW.Max(key, Avx512Vbmi.PermuteVar64x8(Vector512.Load(q + 192), x));
            }
            ll += Avx512BW.UnpackLow(l, default).AsUInt16();
            lh += Avx512BW.UnpackHigh(l, default).AsUInt16();
            dl += Avx512BW.UnpackLow(d, default).AsUInt16();
            dh += Avx512BW.UnpackHigh(d, default).AsUInt16();
            sl += Avx512BW.UnpackLow(s, default).AsUInt16();
            sh += Avx512BW.UnpackHigh(s, default).AsUInt16();
        }
        Spread(o->Lift, ll, lh, false);
        Spread(o->Damage, dl, dh, false);
        Spread(o->Stat, sl, sh, false);
        Spread(o->Key, Avx512BW.UnpackLow(key, default).AsUInt16(), Avx512BW.UnpackHigh(key, default).AsUInt16(), true);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static void Spread(ushort* to, Vector512<ushort> low, Vector512<ushort> high, bool most)
    {
        var a = Avx512F.PermuteVar8x64x2(low.AsUInt64(), Vector512.Create(0ul, 1, 8, 9, 2, 3, 10, 11), high.AsUInt64()).AsUInt16();
        var b = Avx512F.PermuteVar8x64x2(low.AsUInt64(), Vector512.Create(4ul, 5, 12, 13, 6, 7, 14, 15), high.AsUInt64()).AsUInt16();
        var x = Vector512.Load(to);
        var y = Vector512.Load(to + 32);
        (most ? Avx512BW.Max(x, a) : x + a).Store(to);
        (most ? Avx512BW.Max(y, b) : y + b).Store(to + 32);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static Vector256<byte> Look(byte* q, Vector256<byte> x, Vector256<byte> by16, Vector256<byte> by32)
        => Avx2.BlendVariable(
            Avx2.BlendVariable(Avx2.Shuffle(Avx2.BroadcastVector128ToVector256(q), x), Avx2.Shuffle(Avx2.BroadcastVector128ToVector256(q + 16), x), by16),
            Avx2.BlendVariable(Avx2.Shuffle(Avx2.BroadcastVector128ToVector256(q + 32), x), Avx2.Shuffle(Avx2.BroadcastVector128ToVector256(q + 48), x), by16), by32);

    [MethodImpl(Hot)]
    static void Packed256(byte* phases, ushort* tags, int columns, Tables t, Totals* o)
    {
        var planes = t.Planes - t.PlaneBytes;
        var stride = (nuint)t.PlaneBytes;
        var flush = t.Flush;
        for (var half = 0; half < 64; half += 32)
        {
            Vector256<ushort> ll = default, lh = default, dl = default, dh = default, sl = default, sh = default;
            var key = Vector256<byte>.Zero;
            var p = phases + half;
            for (var k = 0; k < columns;)
            {
                var end = Math.Min(columns, k + flush);
                Vector256<byte> l = default, d = default, s = default;
                for (; k < end; k++, p += 64)
                {
                    var x = Vector256.Load(p);
                    var by16 = (x.AsUInt16() << 3).AsByte();
                    var by32 = (x.AsUInt16() << 2).AsByte();
                    var q = planes + tags[k] * stride;
                    l += Look(q, x, by16, by32);
                    d += Look(q + 64, x, by16, by32);
                    s += Look(q + 128, x, by16, by32);
                    key = Avx2.Max(key, Look(q + 192, x, by16, by32));
                }
                var (la, lb) = Vector256.Widen(l);
                var (da, db) = Vector256.Widen(d);
                var (sa, sb) = Vector256.Widen(s);
                ll += la;
                lh += lb;
                dl += da;
                dh += db;
                sl += sa;
                sh += sb;
            }
            var (ka, kb) = Vector256.Widen(key);
            Add(o->Lift + half, ll, lh);
            Add(o->Damage + half, dl, dh);
            Add(o->Stat + half, sl, sh);
            Most(o->Key + half, ka, kb);
        }
    }

    static void PackedScalar(byte* p, ushort* tags, int columns, Tables t, Totals* o)
    {
        for (var k = 0; k < columns; k++, p += 64)
        {
            var q = t.Planes + (long)(tags[k] - 1) * t.PlaneBytes;
            for (var e = 0; e < 64; e++)
            {
                o->Lift[e] += q[p[e]];
                o->Damage[e] += q[64 + p[e]];
                o->Stat[e] += q[128 + p[e]];
                o->Key[e] = Math.Max(o->Key[e], q[192 + p[e]]);
            }
        }
    }

    [MethodImpl(Hot)]
    public static void PackedLift(byte* p, ushort* tags, int columns, Tables t, float* sum)
    {
        var planes = t.Planes - t.PlaneBytes + 256;
        var stride = (nuint)t.PlaneBytes;
        if (!Wide)
        {
            for (var k = 0; k < columns; k++, p += 64)
            {
                var q = planes + tags[k] * stride;
                for (var e = 0; e < 64; e++)
                {
                    var i = p[e];
                    sum[e] += BitConverter.Int32BitsToSingle(q[i] | q[64 + i] << 8 | q[128 + i] << 16 | q[192 + i] << 24);
                }
            }
            return;
        }
        var a = Lanes(sum, 0);
        var b = Lanes(sum, 4);
        var c = Lanes(sum, 8);
        var d = Lanes(sum, 12);
        for (var k = 0; k < columns; k++, p += 64)
        {
            var x = Vector512.Load(p);
            var q = planes + tags[k] * stride;
            var b0 = Avx512Vbmi.PermuteVar64x8(Vector512.Load(q), x);
            var b1 = Avx512Vbmi.PermuteVar64x8(Vector512.Load(q + 64), x);
            var b2 = Avx512Vbmi.PermuteVar64x8(Vector512.Load(q + 128), x);
            var b3 = Avx512Vbmi.PermuteVar64x8(Vector512.Load(q + 192), x);
            var l0 = Avx512BW.UnpackLow(b0, b1).AsUInt16();
            var h0 = Avx512BW.UnpackHigh(b0, b1).AsUInt16();
            var l1 = Avx512BW.UnpackLow(b2, b3).AsUInt16();
            var h1 = Avx512BW.UnpackHigh(b2, b3).AsUInt16();
            a += Avx512BW.UnpackLow(l0, l1).AsSingle();
            b += Avx512BW.UnpackHigh(l0, l1).AsSingle();
            c += Avx512BW.UnpackLow(h0, h1).AsSingle();
            d += Avx512BW.UnpackHigh(h0, h1).AsSingle();
        }
        Lanes(a, sum, 0);
        Lanes(b, sum, 4);
        Lanes(c, sum, 8);
        Lanes(d, sum, 12);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static Vector512<float> Lanes(float* from, int at)
        => Vector512.Create(Vector256.Create(Vector128.Load(from + at), Vector128.Load(from + at + 16)), Vector256.Create(Vector128.Load(from + at + 32), Vector128.Load(from + at + 48)));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static void Lanes(Vector512<float> value, float* to, int at)
    {
        value.GetLower().GetLower().Store(to + at);
        value.GetLower().GetUpper().Store(to + at + 16);
        value.GetUpper().GetLower().Store(to + at + 32);
        value.GetUpper().GetUpper().Store(to + at + 48);
    }

    [MethodImpl(Hot)]
    public static void Apply(Totals* o, float* sum, int row, Tables t, in Bodies b)
    {
        var idle = Vector256.Create(-0f);
        var scale = Vector256.Create(t.SignedLift);
        var speeds = Vector256.Load(t.SpeedsNow);
        var hurt = Vector256.Create(-t.DamageSign);
        var change = Vector256.Create(t.StatSign);
        var motion = (float*)(b.Motion + row);
        var walk = (float*)(b.WalkStat + row);
        var power = (float*)(b.JumpPower + row);
        var stamina = (int*)(b.Stamina + row);
        var health = (int*)(b.Health + row);
        for (var i = 0; i < 64; i += 8)
        {
            var has = Avx2.ConvertToVector256Int32(o->Lift + i);
            var lift = t.Floats ? Vector256.Load(sum + i) : Avx.ConvertToVector256Single(has) * scale;
            var dy = Vector256.ConditionalSelect(Vector256.Equals(has, default).AsSingle(), idle, lift * Vector256.Load(power + i));
            var rank = Avx2.ConvertToVector256Int32(o->Key + i);
            var dx = Vector256.ConditionalSelect(Vector256.Equals(rank, default).AsSingle(), idle, Avx2.PermuteVar8x32(speeds, rank) * Vector256.Load(walk + i));
            var low = Avx.UnpackLow(dx, dy);
            var high = Avx.UnpackHigh(dx, dy);
            (Vector256.Load(motion + 2 * i) + Avx.Permute2x128(low, high, 0x20)).Store(motion + 2 * i);
            (Vector256.Load(motion + 2 * i + 8) + Avx.Permute2x128(low, high, 0x31)).Store(motion + 2 * i + 8);
            (Vector256.Load(health + i) + Avx2.Sign(Avx2.ConvertToVector256Int32(o->Damage + i), hurt)).Store(health + i);
            (Vector256.Load(stamina + i) + Avx2.Sign(Avx2.ConvertToVector256Int32(o->Stat + i), change)).Store(stamina + i);
        }
    }

    [MethodImpl(Hot)]
    public static void ApplyUser(Totals* o, float* sum, int row, int count, Tables t, in Bodies b)
    {
        for (var i = 0; i < count; i++)
        {
            var e = row + i;
            if (o->Lift[i] != 0)
            {
                var lift = t.Floats ? sum[i] : o->Lift[i] * t.SignedLift;
                KindPure.Lift.Apply(in lift, in b.JumpPower[e], ref b.Motion[e]);
            }
            if (o->Key[i] != 0)
            {
                var speed = new Speed { Value = t.SpeedsNow[o->Key[i]] };
                Locomotion.Apply(in speed, in b.WalkStat[e], ref b.Motion[e]);
            }
            if (o->Damage[i] != 0) KindPure.Damage.Apply(o->Damage[i] * t.DamageSign, ref b.Health[e]);
            if (o->Stat[i] != 0) StatChange.Apply(o->Stat[i] * t.StatSign, ref b.Stamina[e]);
        }
    }
}
