using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using KindPure;
using System.Numerics;
using static SharedPlaybacks.Row;

namespace SharedPlaybacks;

public readonly unsafe struct PureColumns(Motion* motion, WalkStat* walk, JumpPower* jump, Stamina* stamina, Health* health)
{
    public readonly Motion* Motion = motion;
    public readonly WalkStat* Walk = walk;
    public readonly JumpPower* Jump = jump;
    public readonly Stamina* Stamina = stamina;
    public readonly Health* Health = health;

    public void Apply(int entity, float lift, float speed, uint pulses)
    {
        if (BitConverter.SingleToUInt32Bits(lift) != PureKernel.None) Motion[entity].Y += lift * Jump[entity].Value;
        if (BitConverter.SingleToUInt32Bits(speed) != PureKernel.None) Motion[entity].X += speed * Walk[entity].Value;
        Pulse(entity, (int)(pulses & 0xFFFF), (int)(pulses >> 16));
    }

    public void Pulse(int entity, int damage, int stamina)
    {
        Health[entity].Value -= damage;
        Stamina[entity].Value += stamina;
    }
}

static unsafe class PureKernel
{
    public const uint None = 0x80000000;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static void Sum<T>(Moments<T> moments, T* ids, int slots, int clock, out Vector512<float> lift, out Vector512<uint> best, out Vector512<uint> pulses, out Vector512<uint> seen) where T : unmanaged, IBinaryInteger<T>
    {
        var origin = moments.Origin;
        var lifts = moments.Lift;
        var mixes = moments.Mix;
        var priority = Vector512.Create(Priority);
        var fields = Vector512.Create(Pulses);
        lift = Vector512.Create(-0f);
        best = pulses = seen = default;
        var top = Vector512<uint>.Zero;
        for (nint s = 0; s < slots; s++)
        {
            var row = (nint)Memory.Wide(T.CreateTruncating(Memory.Wide(origin[Memory.Wide(ids[s])]) + (uint)clock));
            lift += Vector512.Load(lifts + row);
            var mix = Vector512.Load(mixes + row);
            pulses += mix & fields;
            var rank = mix & priority;
            best = Vector512.ConditionalSelect(Vector512.GreaterThanOrEqual(rank, top), mix, best);
            top = Vector512.Max(rank, top);
            seen |= mix;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public static void EvaluateBlock<T>(Moments<T> moments, T* ids, int slots, int clock, float* totals) where T : unmanaged, IBinaryInteger<T>
    {
        var lift = stackalloc Vector512<float>[16];
        var speed = stackalloc Vector512<float>[16];
        var pulse = stackalloc Vector512<float>[16];
        for (var r = 0; r < 16; r++, ids += slots)
        {
            Sum(moments, ids, slots, clock, out lift[r], out var best, out var pulses, out var seen);
            speed[r] = SpeedOf(moments.Speeds, best);
            pulse[r] = pulses.AsSingle();
            if ((seen.ToScalar() & Ended) == 0) continue;
            for (var s = 0; s < slots; s++)
                if (moments.IsFree(ids[s])) ids[s] = T.Zero;
        }
        Transpose(lift, totals);
        Transpose(speed, totals + 16);
        Transpose(pulse, totals + 32);
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public static void EvaluateRow<T>(Moments<T> moments, T* ids, int slots, int clock, float* totals) where T : unmanaged, IBinaryInteger<T>
    {
        Sum(moments, ids, slots, clock, out var lift, out var best, out var pulses, out _);
        var speed = SpeedOf(moments.Speeds, best);
        for (var j = 0; j < 16; j++, totals += 48)
        {
            totals[0] = lift.GetElement(j);
            totals[16] = speed.GetElement(j);
            ((uint*)totals)[32] = pulses.GetElement(j);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static Vector512<float> SpeedOf(float* speeds, Vector512<uint> best)
    {
        var index = (best >> 24).AsInt32();
        return Vector512.Create(Avx2.GatherVector256(speeds, index.GetLower(), 4), Avx2.GatherVector256(speeds, index.GetUpper(), 4));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static void Transpose(Vector512<float>* m, float* to)
    {
        if (!Avx512F.IsSupported)
        {
            for (var r = 0; r < 16; r += 8)
                for (var c = 0; c < 16; c += 8) Transpose8((float*)(m + r) + c, to + 48 * c + r);
            return;
        }
        for (var i = 0; i < 16; i += 4)
        {
            var a = Avx512F.UnpackLow(m[i], m[i + 1]);
            var b = Avx512F.UnpackHigh(m[i], m[i + 1]);
            var c = Avx512F.UnpackLow(m[i + 2], m[i + 3]);
            var d = Avx512F.UnpackHigh(m[i + 2], m[i + 3]);
            m[i] = Avx512F.UnpackLow(a.AsDouble(), c.AsDouble()).AsSingle();
            m[i + 1] = Avx512F.UnpackHigh(a.AsDouble(), c.AsDouble()).AsSingle();
            m[i + 2] = Avx512F.UnpackLow(b.AsDouble(), d.AsDouble()).AsSingle();
            m[i + 3] = Avx512F.UnpackHigh(b.AsDouble(), d.AsDouble()).AsSingle();
        }
        for (var i = 0; i < 4; i++)
        {
            var a = Avx512F.Shuffle4x128(m[i], m[i + 4], 0x88);
            var b = Avx512F.Shuffle4x128(m[i], m[i + 4], 0xDD);
            var c = Avx512F.Shuffle4x128(m[i + 8], m[i + 12], 0x88);
            var d = Avx512F.Shuffle4x128(m[i + 8], m[i + 12], 0xDD);
            Avx512F.Shuffle4x128(a, c, 0x88).Store(to + 48 * i);
            Avx512F.Shuffle4x128(b, d, 0x88).Store(to + 48 * (i + 4));
            Avx512F.Shuffle4x128(a, c, 0xDD).Store(to + 48 * (i + 8));
            Avx512F.Shuffle4x128(b, d, 0xDD).Store(to + 48 * (i + 12));
        }
    }

    static void Transpose8(float* from, float* to)
    {
        var t = stackalloc Vector256<float>[8];
        for (var i = 0; i < 8; i += 4)
        {
            var a = Avx.UnpackLow(Vector256.Load(from + 16 * i), Vector256.Load(from + 16 * (i + 1)));
            var b = Avx.UnpackHigh(Vector256.Load(from + 16 * i), Vector256.Load(from + 16 * (i + 1)));
            var c = Avx.UnpackLow(Vector256.Load(from + 16 * (i + 2)), Vector256.Load(from + 16 * (i + 3)));
            var d = Avx.UnpackHigh(Vector256.Load(from + 16 * (i + 2)), Vector256.Load(from + 16 * (i + 3)));
            t[i] = Avx.UnpackLow(a.AsDouble(), c.AsDouble()).AsSingle();
            t[i + 1] = Avx.UnpackHigh(a.AsDouble(), c.AsDouble()).AsSingle();
            t[i + 2] = Avx.UnpackLow(b.AsDouble(), d.AsDouble()).AsSingle();
            t[i + 3] = Avx.UnpackHigh(b.AsDouble(), d.AsDouble()).AsSingle();
        }
        for (var i = 0; i < 4; i++)
        {
            Avx.Permute2x128(t[i], t[i + 4], 0x20).Store(to + 48 * i);
            Avx.Permute2x128(t[i], t[i + 4], 0x31).Store(to + 48 * (i + 4));
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static void Split(Vector512<long> a, Vector512<long> b, out Vector512<float> even, out Vector512<uint> odd)
    {
        if (Avx512F.IsSupported)
        {
            var pick = Vector512.Create(0, 2, 4, 6, 8, 10, 12, 14, 16, 18, 20, 22, 24, 26, 28, 30);
            even = Avx512F.PermuteVar16x32x2(a.AsSingle(), pick, b.AsSingle());
            odd = Avx512F.PermuteVar16x32x2(a.AsUInt32(), (pick + Vector512<int>.One).AsUInt32(), b.AsUInt32());
            return;
        }
        Split8(a.GetLower().AsSingle(), a.GetUpper().AsSingle(), out var e0, out var o0);
        Split8(b.GetLower().AsSingle(), b.GetUpper().AsSingle(), out var e1, out var o1);
        even = Vector512.Create(e0, e1);
        odd = Vector512.Create(o0, o1).AsUInt32();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static void Split8(Vector256<float> a, Vector256<float> b, out Vector256<float> even, out Vector256<float> odd)
    {
        even = Avx2.Permute4x64(Avx.Shuffle(a, b, 0x88).AsDouble(), 0xD8).AsSingle();
        odd = Avx2.Permute4x64(Avx.Shuffle(a, b, 0xDD).AsDouble(), 0xD8).AsSingle();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static (Vector512<float>, Vector512<float>) Weave(Vector512<float> x, Vector512<float> y)
    {
        if (Avx512F.IsSupported)
        {
            var low = Vector512.Create(0, 16, 1, 17, 2, 18, 3, 19, 4, 20, 5, 21, 6, 22, 7, 23);
            return (Avx512F.PermuteVar16x32x2(x, low, y), Avx512F.PermuteVar16x32x2(x, low + Vector512.Create(8), y));
        }
        return (Weave8(x.GetLower(), y.GetLower()), Weave8(x.GetUpper(), y.GetUpper()));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static Vector512<float> Weave8(Vector256<float> x, Vector256<float> y)
    {
        var a = Avx.UnpackLow(x, y);
        var b = Avx.UnpackHigh(x, y);
        return Vector512.Create(Avx.Permute2x128(a, b, 0x20), Avx.Permute2x128(a, b, 0x31));
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public static void Gather<T>(Moments<T> moments, ulong* now, T* ids, int slots, float* lanes) where T : unmanaged, IBinaryInteger<T>
    {
        var priority = Vector512.Create(Priority);
        var fields = Vector512.Create(Pulses);
        var lift = Vector512.Create(-0f);
        Vector512<uint> best = default, pulses = default, top = default, seen = default;
        var index = stackalloc int[16];
        for (var s = 0; s < slots; s++)
        {
            Vector512<long> a, b;
            if (sizeof(T) == 4)
            {
                for (var i = 0; i < 16; i++) index[i] = (int)Memory.Wide(ids[i * slots + s]);
                (a, b) = Pair(Vector256.Load(index), Vector256.Load(index + 8), now);
            }
            else if (slots == 1) (a, b) = Pair(Avx2.ConvertToVector256Int32(Vector256.Load((ushort*)ids).GetLower()), Avx2.ConvertToVector256Int32(Vector256.Load((ushort*)ids).GetUpper()), now);
            else if (slots == 2)
            {
                var pairs = Vector512.Load((uint*)ids);
                var picked = (s == 0 ? pairs & Vector512.Create(0xFFFFu) : pairs >> 16).AsInt32();
                (a, b) = Pair(picked.GetLower(), picked.GetUpper(), now);
            }
            else
            {
                var quads = (ulong*)ids;
                a = Quads(Vector512.Load(quads), s, now);
                b = Quads(Vector512.Load(quads + 8), s, now);
            }
            Split(a, b, out var next, out var mix);
            lift += next;
            pulses += mix & fields;
            var rank = mix & priority;
            best = Vector512.ConditionalSelect(Vector512.GreaterThanOrEqual(rank, top), mix, best);
            top = Vector512.Max(rank, top);
            seen |= mix;
        }
        lift.Store(lanes);
        SpeedOf(moments.Speeds, best).Store(lanes + 16);
        pulses.Store((uint*)lanes + 32);
        if ((seen & Vector512.Create(Ended)) == Vector512<uint>.Zero) return;
        for (var i = 0; i < 16 * slots; i++)
            if (moments.IsFree(ids[i])) ids[i] = T.Zero;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static (Vector512<long>, Vector512<long>) Pair(Vector256<int> first, Vector256<int> second, ulong* now)
        => (Vector512.Create(Avx2.GatherVector256((long*)now, first.GetLower(), 8), Avx2.GatherVector256((long*)now, first.GetUpper(), 8)),
            Vector512.Create(Avx2.GatherVector256((long*)now, second.GetLower(), 8), Avx2.GatherVector256((long*)now, second.GetUpper(), 8)));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static Vector512<long> Quads(Vector512<ulong> quads, int slot, ulong* now)
    {
        var index = ((quads >> (slot * 16)) & Vector512.Create(0xFFFFul)).AsInt64();
        return Vector512.Create(Avx2.GatherVector256((long*)now, index.GetLower(), 8), Avx2.GatherVector256((long*)now, index.GetUpper(), 8));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Spread(float* current, int stride, int* rows, float* lanes)
    {
        var low = Vector256.Load(rows);
        var high = Vector256.Load(rows + 8);
        for (var part = 0; part < 3; part++, current += stride, lanes += 16)
            Vector512.Create(Avx2.GatherVector256(current, low, 4), Avx2.GatherVector256(current, high, 4)).Store(lanes);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Apply(in PureColumns columns, int first, float* totals)
    {
        var none = Vector512.Create(None);
        var lift = Vector512.Load(totals);
        var speed = Vector512.Load(totals + 16);
        var y = lift * Vector512.Load((float*)columns.Jump + first);
        var x = speed * Vector512.Load((float*)columns.Walk + first);
        y = Vector512.ConditionalSelect(Vector512.Equals(lift.AsUInt32(), none).AsSingle(), Vector512.Create(-0f), y);
        x = Vector512.ConditionalSelect(Vector512.Equals(speed.AsUInt32(), none).AsSingle(), Vector512.Create(-0f), x);
        var motion = (float*)(columns.Motion + first);
        var (low, high) = Weave(x, y);
        (Vector512.Load(motion) + low).Store(motion);
        (Vector512.Load(motion + 16) + high).Store(motion + 16);
        var pulses = Vector512.Load((uint*)totals + 32);
        if (pulses == Vector512<uint>.Zero) return;
        var health = (int*)columns.Health + first;
        var stamina = (int*)columns.Stamina + first;
        (Vector512.Load(health) - (pulses & Vector512.Create(0xFFFFu)).AsInt32()).Store(health);
        (Vector512.Load(stamina) + (pulses >> 16).AsInt32()).Store(stamina);
    }
}
