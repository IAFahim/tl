using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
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

public struct Edge<TSum> where TSum : unmanaged
{
    public TSum Lift;
    public float Speed;
    public int Damage, Stat;
    public sbyte Lifts;
    public byte Priority, Parts;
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
    public const byte Lifts = 1, LiftCounts = 2, Picks = 4, Hurts = 8, Stats = 16;

    public PureColumns Columns;
    public bool Wide;
    public long Refolds;
    readonly bool _refold;
    readonly Edge<TSum>* _edges;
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
        _edges = Native.Copy(tables.Edges);
        _segments = Native.Copy(tables.Segments);
        _segmentAt = Native.Copy(tables.SegmentAt);
        _segmentBase = Native.Copy(tables.SegmentBase);
        _lift = Native.Zeroed<TSum>(entities);
        _speed = Native.Zeroed<float>(entities);
        _winner = Native.Zeroed<int>(entities);
        _lifts = Native.Zeroed<ushort>(entities);
        var words = (entities + 63) >> 6;
        _lifting = Native.Zeroed<ulong>(words);
        _walking = Native.Zeroed<ulong>(words);
        _dirty = Native.Zeroed<ulong>(words);
        _top = tables.TopPriority;
        SharedBytes = tables.Edges.LongLength * sizeof(Edge<TSum>) + tables.Segments.LongLength * sizeof(Segment<TSum>) + tables.SegmentAt.LongLength + tables.SegmentBase.LongLength * 4;
        EntityBytes = entities * (sizeof(TSum) + 10L) + words * 24L;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    readonly Segment<TSum>* At(int row) => _segments + _segmentBase[row >> 6] + _segmentAt[row];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static void Set(ulong* bits, int at) => bits[at >> 6] |= 1ul << at;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static void Clear(ulong* bits, int at) => bits[at >> 6] &= ~(1ul << at);

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public readonly void Cross(int index, uint* members, int count)
    {
        var edge = _edges[index];
        var end = members + count;
        if ((edge.Parts & Lifts) != 0)
        {
            var lift = _lift;
            var delta = edge.Lift;
            if (_refold) for (var m = members; m < end; m++) Set(_dirty, (int)(*m >> 8));
            else for (var m = members; m < end; m++) lift[*m >> 8] += delta;
        }
        if ((edge.Parts & LiftCounts) != 0)
            for (var m = members; m < end; m++) Count((int)(*m >> 8), edge.Lifts);
        if ((edge.Parts & Picks) != 0)
        {
            var winner = _winner;
            var priority = edge.Priority << 8;
            for (var m = members; m < end; m++) Pick(winner, *m, priority, edge.Speed);
        }
        if ((edge.Parts & Hurts) != 0)
            for (var m = members; m < end; m++) Damage.Apply(in edge.Damage, ref Columns.Health[*m >> 8]);
        if ((edge.Parts & Stats) != 0)
            for (var m = members; m < end; m++) StatChange.Apply(in edge.Stat, ref Columns.Stamina[*m >> 8]);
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
        for (var w = first >> 6; w << 6 < end; w++)
        {
            for (var bits = _dirty[w]; bits != 0; bits &= bits - 1) Refold(slots, (w << 6) + BitOperations.TrailingZeroCount(bits));
            _dirty[w] = 0;
        }
        for (var w = first >> 6; w << 6 < end; w++)
        {
            var both = _lifting[w] & _walking[w];
            if (Wide && both == ulong.MaxValue && Vector256.IsHardwareAccelerated) { ApplyWide(w << 6); continue; }
            for (var bits = _lifting[w] | _walking[w]; bits != 0; bits &= bits - 1)
            {
                var bit = BitOperations.TrailingZeroCount(bits);
                var e = (w << 6) + bit;
                if ((_walking[w] >> bit & 1) != 0) Locomotion.Apply(new Speed { Value = _speed[e] }, in Columns.WalkStat[e], ref Columns.Motion[e]);
                if ((_lifting[w] >> bit & 1) != 0) Lift.Apply(float.CreateTruncating(_lift[e]), in Columns.JumpPower[e], ref Columns.Motion[e]);
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    readonly void ApplyWide(int first)
    {
        for (var e = first; e < first + 64; e += 8)
        {
            var x = Vector256.Load(_speed + e) * Vector256.Load((float*)Columns.WalkStat + e);
            var lift = typeof(TSum) == typeof(double)
                ? Vector256.Narrow(Vector256.Load((double*)_lift + e), Vector256.Load((double*)_lift + e + 4))
                : Vector256.Load((float*)_lift + e);
            var y = lift * Vector256.Load((float*)Columns.JumpPower + e);
            var motion = (float*)(Columns.Motion + e);
            if (System.Runtime.Intrinsics.X86.Avx.IsSupported)
            {
                var low = System.Runtime.Intrinsics.X86.Avx.UnpackLow(x, y);
                var high = System.Runtime.Intrinsics.X86.Avx.UnpackHigh(x, y);
                (Vector256.Load(motion) + System.Runtime.Intrinsics.X86.Avx.Permute2x128(low, high, 0x20)).Store(motion);
                (Vector256.Load(motion + 8) + System.Runtime.Intrinsics.X86.Avx.Permute2x128(low, high, 0x31)).Store(motion + 8);
                continue;
            }
            for (var i = 0; i < 8; i++)
            {
                motion[i * 2] += x[i];
                motion[i * 2 + 1] += y[i];
            }
        }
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
        NativeMemory.Free(_edges);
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
