using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using KindPure;

namespace EventDriven;

public enum SumMode { Float, Double, Refold }

public struct Segment<TSum> where TSum : unmanaged
{
    public TSum Lift;
    public float Speed;
    public byte Priority, Lifts;
    public int Damage, Stat;
}

public unsafe struct PureColumns
{
    public Motion* Motion;
    public WalkStat* WalkStat;
    public JumpPower* JumpPower;
    public Stamina* Stamina;
    public Health* Health;
}

public unsafe struct PureHeld<TSum> : IHeld, IDisposable where TSum : unmanaged, INumber<TSum>
{
    public static int Kinds => 5;

    public PureColumns Columns;
    public bool Wide;
    readonly bool _refold;
    readonly TSum* _lifted;
    readonly sbyte* _counted;
    readonly Speed* _picked;
    readonly int* _hurt, _changed;
    readonly Segment<TSum>* _segments;
    readonly int* _segmentBase;
    readonly byte* _segmentAt;
    readonly TSum* _lift;
    readonly float* _speed;
    readonly int* _winner;
    readonly ushort* _lifts;
    readonly ulong* _lifting, _walking, _dirty;
    readonly byte _top;
    public readonly long SharedBytes, EntityBytes;

    public PureHeld(int entities, PureTables<TSum> tables, PureColumns columns)
    {
        Columns = columns;
        Wide = true;
        _refold = tables.Mode == SumMode.Refold;
        _lifted = Native.Copy(tables.Lifts);
        _counted = Native.Copy(tables.LiftCounts);
        _picked = Native.Copy(tables.Picks);
        _hurt = Native.Copy(tables.Hurts);
        _changed = Native.Copy(tables.Stats);
        _segments = Native.Copy(tables.Segments);
        _segmentAt = Native.Copy(tables.SegmentAt);
        _segmentBase = Native.Copy(tables.SegmentBase);
        _lift = Native.Zeroed<TSum>(entities + 63);
        _speed = Native.Zeroed<float>(entities + 63);
        _winner = Native.Zeroed<int>(entities);
        _lifts = Native.Zeroed<ushort>(entities);
        var words = (entities + 63) >> 6;
        _lifting = Native.Zeroed<ulong>(words);
        _walking = Native.Zeroed<ulong>(words);
        _dirty = Native.Zeroed<ulong>(words);
        _top = tables.TopPriority;
        SharedBytes = tables.Lifts.LongLength * sizeof(TSum) + tables.LiftCounts.LongLength + tables.Picks.LongLength * sizeof(Speed) + (tables.Hurts.LongLength + tables.Stats.LongLength) * 4 + tables.EdgeSets.Sum(static e => e.Ticks.LongLength * 10 + e.First.LongLength * 4) + tables.Segments.LongLength * sizeof(Segment<TSum>) + tables.SegmentAt.LongLength + tables.SegmentBase.LongLength * 4;
        EntityBytes = entities * (sizeof(TSum) + 10L) + words * 24L;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    readonly Segment<TSum>* At(int row) => _segments + _segmentBase[row >> 6] + _segmentAt[row];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static void Set(ulong* bits, int at) => bits[at >> 6] |= 1ul << at;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static void Clear(ulong* bits, int at) => bits[at >> 6] &= ~(1ul << at);

    public readonly void Cross(int kind, Due* hits, int count, Members* lists, uint* arena)
    {
        switch (kind)
        {
            case 0 when _refold: CrossRefold(hits, count, lists, arena); return;
            case 0: CrossLift(hits, count, lists, arena); return;
            case 1: CrossCount(hits, count, lists, arena); return;
            case 2: CrossPick(hits, count, lists, arena); return;
            case 3: CrossHurt(hits, count, lists, arena); return;
            default: CrossStat(hits, count, lists, arena); return;
        }
    }

    const int Ahead = 6;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static void Fetch(Due* hits, int left, Members* lists, uint* arena)
    {
        if (left <= Ahead * 2) return;
        Sse.Prefetch0(lists + hits[Ahead * 2].Row);
        Sse.Prefetch0(arena + lists[hits[Ahead].Row].At);
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    readonly void CrossLift(Due* hits, int count, Members* lists, uint* arena)
    {
        var lift = _lift;
        for (; count > 0; count--, hits++)
        {
            Fetch(hits, count, lists, arena);
            var list = lists[hits->Row];
            var delta = _lifted[hits->Edge];
            for (uint* m = arena + list.At, end = m + list.Count; m < end; m++) lift[*m >> 8] += delta;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    readonly void CrossRefold(Due* hits, int count, Members* lists, uint* arena)
    {
        for (; count > 0; count--, hits++)
        {
            Fetch(hits, count, lists, arena);
            var list = lists[hits->Row];
            for (uint* m = arena + list.At, end = m + list.Count; m < end; m++) Set(_dirty, (int)(*m >> 8));
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    readonly void CrossCount(Due* hits, int count, Members* lists, uint* arena)
    {
        for (; count > 0; count--, hits++)
        {
            Fetch(hits, count, lists, arena);
            var list = lists[hits->Row];
            int delta = _counted[hits->Edge];
            for (uint* m = arena + list.At, end = m + list.Count; m < end; m++) Count((int)(*m >> 8), delta);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    readonly void CrossPick(Due* hits, int count, Members* lists, uint* arena)
    {
        var winner = _winner;
        for (; count > 0; count--, hits++)
        {
            Fetch(hits, count, lists, arena);
            var list = lists[hits->Row];
            var next = _picked[hits->Edge];
            for (uint* m = arena + list.At, end = m + list.Count; m < end; m++) Pick(winner, *m, next.Priority << 8, next.Value);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    readonly void CrossHurt(Due* hits, int count, Members* lists, uint* arena)
    {
        var health = Columns.Health;
        for (; count > 0; count--, hits++)
        {
            Fetch(hits, count, lists, arena);
            var list = lists[hits->Row];
            var total = _hurt[hits->Edge];
            for (uint* m = arena + list.At, end = m + list.Count; m < end; m++) Damage.Apply(in total, ref health[*m >> 8]);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    readonly void CrossStat(Due* hits, int count, Members* lists, uint* arena)
    {
        var stamina = Columns.Stamina;
        for (; count > 0; count--, hits++)
        {
            Fetch(hits, count, lists, arena);
            var list = lists[hits->Row];
            var delta = _changed[hits->Edge];
            for (uint* m = arena + list.At, end = m + list.Count; m < end; m++) StatChange.Apply(in delta, ref stamina[*m >> 8]);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    readonly void Count(int entity, int delta)
    {
        var next = (ushort)(_lifts[entity] + delta);
        _lifts[entity] = next;
        if (next == 0) Clear(_lifting, entity);
        else Set(_lifting, entity);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    readonly void Pick(int* winner, uint member, int priority, float speed)
    {
        var entity = (int)(member >> 8);
        var held = winner[entity];
        var next = priority == 0 ? 0 : priority | (int)(member & 255);
        if (next >= held)
        {
            if (next == 0) return;
            winner[entity] = next;
            _speed[entity] = speed;
            if (held == 0) Set(_walking, entity);
        }
        else if ((held & 255) == (int)(member & 255)) Set(_dirty, entity);
    }

    public readonly void CrossOne(int* edges, uint member)
    {
        var entity = (int)(member >> 8);
        if (edges[0] >= 0) { if (_refold) Set(_dirty, entity); else _lift[entity] += _lifted[edges[0]]; }
        if (edges[1] >= 0) Count(entity, _counted[edges[1]]);
        if (edges[2] >= 0) Pick(_winner, member, _picked[edges[2]].Priority << 8, _picked[edges[2]].Value);
        if (edges[3] >= 0) Damage.Apply(in _hurt[edges[3]], ref Columns.Health[entity]);
        if (edges[4] >= 0) StatChange.Apply(in _changed[edges[4]], ref Columns.Stamina[entity]);
    }

    public readonly void Enter(uint member, int row, bool begins)
    {
        var at = At(row);
        var entity = (int)(member >> 8);
        if (at->Lifts != 0)
        {
            if (_refold) Set(_dirty, entity);
            else _lift[entity] += at->Lift;
            Count(entity, 1);
        }
        if (at->Priority != 0) Pick(_winner, member, at->Priority << 8, at->Speed);
        if (!begins) return;
        if (at->Damage != 0) Damage.Apply(in at->Damage, ref Columns.Health[entity]);
        if (at->Stat != 0) StatChange.Apply(in at->Stat, ref Columns.Stamina[entity]);
    }

    public readonly void Leave(uint member, int row)
    {
        var at = At(row);
        var entity = (int)(member >> 8);
        if (at->Lifts != 0)
        {
            if (_refold) Set(_dirty, entity);
            else _lift[entity] -= at->Lift;
            Count(entity, -1);
        }
        if (at->Priority != 0) Pick(_winner, member, 0, 0f);
    }

    public void Settle(EdgeSlots slots, int first, int end)
    {
        const int Batch = 32;
        var found = stackalloc int[Batch + 64];
        var count = 0;
        var words = (end + 63) >> 6;
        for (var w = first >> 6; w < words; w++)
        {
            if (_dirty[w] == 0) continue;
            for (var bits = _dirty[w]; bits != 0; bits &= bits - 1)
            {
                var e = (w << 6) + BitOperations.TrailingZeroCount(bits);
                slots.Prefetch(e);
                found[count++] = e;
            }
            _dirty[w] = 0;
            if (count < Batch) continue;
            for (var i = 0; i < count; i++) Refold(slots, found[i]);
            count = 0;
        }
        for (var i = 0; i < count; i++) Refold(slots, found[i]);
        for (var w = first >> 6; w < words; w++)
        {
            var (lifting, walking) = (_lifting[w], _walking[w]);
            if ((lifting | walking) == 0) continue;
            if (Wide && Avx2.IsSupported) { ApplyWide(w << 6, lifting, walking); continue; }
            for (var bits = lifting | walking; bits != 0; bits &= bits - 1)
            {
                var bit = BitOperations.TrailingZeroCount(bits);
                var e = (w << 6) + bit;
                if ((walking >> bit & 1) != 0) Locomotion.Apply(new Speed { Value = _speed[e] }, in Columns.WalkStat[e], ref Columns.Motion[e]);
                if ((lifting >> bit & 1) != 0) Lift.Apply(float.CreateTruncating(_lift[e]), in Columns.JumpPower[e], ref Columns.Motion[e]);
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    readonly void ApplyWide(int first, ulong lifting, ulong walking)
    {
        var lanes = Vector256.Create(1, 2, 4, 8, 16, 32, 64, 128);
        for (var e = first; e < first + 64; e += 8, lifting >>= 8, walking >>= 8)
        {
            var x = Vector256.Load(_speed + e) * Vector256.Load((float*)Columns.WalkStat + e);
            var lift = typeof(TSum) == typeof(double)
                ? Vector256.Narrow(Vector256.Load((double*)_lift + e), Vector256.Load((double*)_lift + e + 4))
                : Vector256.Load((float*)_lift + e);
            var y = lift * Vector256.Load((float*)Columns.JumpPower + e);
            var walks = Vector256.Equals(Vector256.Create((int)walking) & lanes, lanes).AsSingle();
            var lifts = Vector256.Equals(Vector256.Create((int)lifting) & lanes, lanes).AsSingle();
            var (low, high) = (Avx.UnpackLow(x, y), Avx.UnpackHigh(x, y));
            var (lowMask, highMask) = (Avx.UnpackLow(walks, lifts), Avx.UnpackHigh(walks, lifts));
            var motion = (float*)(Columns.Motion + e);
            var (a, b) = (Vector256.Load(motion), Vector256.Load(motion + 8));
            Avx.BlendVariable(a, a + Avx.Permute2x128(low, high, 0x20), Avx.Permute2x128(lowMask, highMask, 0x20)).Store(motion);
            Avx.BlendVariable(b, b + Avx.Permute2x128(low, high, 0x31), Avx.Permute2x128(lowMask, highMask, 0x31)).Store(motion + 8);
        }
    }

    public void Rebuild(EdgeSlots slots, int entity)
    {
        var lift = -TSum.Zero;
        var lifts = 0;
        for (var i = 0; i < slots.TopOf(entity); i++)
        {
            var row = slots.RowOf(entity, i);
            if (row < 0 || At(row)->Lifts == 0) continue;
            lift += At(row)->Lift;
            lifts++;
        }
        _lift[entity] = lift;
        Count(entity, lifts - _lifts[entity]);
        Refold(slots, entity);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    void Refold(EdgeSlots slots, int entity)
    {
        var top = slots.TopOf(entity);
        var winner = 0;
        var speed = 0f;
        for (var i = top - 1; i >= 0; i--)
        {
            var row = slots.RowOf(entity, i);
            if (row < 0) continue;
            var at = At(row);
            if (at->Priority <= winner >> 8) continue;
            winner = at->Priority << 8 | i;
            speed = at->Speed;
            if (at->Priority == _top) break;
        }
        _winner[entity] = winner;
        _speed[entity] = speed;
        if (winner == 0) Clear(_walking, entity);
        else Set(_walking, entity);
        if (!_refold) return;
        var lift = -TSum.Zero;
        for (var i = 0; i < top; i++)
        {
            var row = slots.RowOf(entity, i);
            if (row >= 0 && At(row)->Lifts != 0) lift += At(row)->Lift;
        }
        _lift[entity] = lift;
    }

    public readonly TSum LiftOf(int entity) => _lift[entity];

    public void Dispose()
    {
        NativeMemory.Free(_lifted);
        NativeMemory.Free(_counted);
        NativeMemory.Free(_picked);
        NativeMemory.Free(_hurt);
        NativeMemory.Free(_changed);
        NativeMemory.Free(_segments);
        NativeMemory.Free(_segmentAt);
        NativeMemory.Free(_segmentBase);
        NativeMemory.Free(_lift);
        NativeMemory.Free(_speed);
        NativeMemory.Free(_winner);
        NativeMemory.Free(_lifts);
        NativeMemory.Free(_lifting);
        NativeMemory.Free(_walking);
        NativeMemory.Free(_dirty);
    }
}
