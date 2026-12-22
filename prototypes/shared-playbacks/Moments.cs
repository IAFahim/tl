using System.Numerics;
using System.Runtime.CompilerServices;
using static SharedPlaybacks.Memory;
using static SharedPlaybacks.Row;

namespace SharedPlaybacks;

public readonly struct BakedTick(float lift, bool speeds, float speed, byte priority, int damage, int stamina)
{
    public readonly float Lift = lift;
    public readonly bool Speeds = speeds;
    public readonly float Speed = speed;
    public readonly byte Priority = priority;
    public readonly int Damage = damage;
    public readonly int Stamina = stamina;
}

public readonly struct BakedTimeline(BakedTick[] ticks, BakedTick[] entries, bool loops)
{
    public readonly BakedTick[] Ticks = ticks;
    public readonly BakedTick[] Entries = entries;
    public readonly bool Loops = loops;
}

public static class Row
{
    public const int Ahead = 16;
    public const uint Pulses = 0x00FF00FF, Priority = 0x7F00, Ended = 0x8000;

    public static bool FitsShort(ReadOnlySpan<BakedTimeline> library)
    {
        var rows = 4L * Ahead;
        foreach (ref readonly var timeline in library) rows += timeline.Ticks.Length + 2 * Ahead + 1;
        return rows <= ushort.MaxValue;
    }
}

public sealed unsafe class Moments<T> : IDisposable where T : unmanaged, IBinaryInteger<T>
{

    readonly int _timelines;
    readonly int* _first;
    readonly int* _row;
    readonly int* _length;
    readonly int* _ring;
    readonly int* _turn;
    readonly long* _entry;
    readonly ulong* _both;

    public readonly int Ids, Rows, Mortal;
    public readonly T* Origin;
    public readonly float* Lift;
    public readonly uint* Mix;
    public readonly float* Speeds;
    public int Clock;

    public Moments(ReadOnlySpan<BakedTimeline> library)
    {
        _timelines = library.Length + 1;
        _first = Zeroed<int>(_timelines + 2);
        _row = Zeroed<int>(_timelines + 1);
        _length = Zeroed<int>(_timelines + 1);
        _ring = Zeroed<int>(_timelines + 1);
        _turn = Zeroed<int>(_timelines + 1);
        var rows = 2 * Ahead;
        for (var t = 1; t <= _timelines; t++)
        {
            var source = t < _timelines ? library[t - 1] : new BakedTimeline([new BakedTick(-0f, false, 0f, 0, 0, 0)], [default], false);
            _length[t] = source.Ticks.Length;
            _ring[t] = source.Loops ? _length[t] : _length[t] + Ahead + 1;
            _row[t] = rows;
            rows += _ring[t] + Ahead;
        }
        Ids = 1;
        for (var pass = 0; pass < 2; pass++)
        {
            if (pass == 1) Mortal = Ids;
            for (var t = 1; t <= _timelines; t++)
            {
                if (_ring[t] == _length[t] != (pass == 0)) continue;
                _first[t] = Ids;
                Ids += _ring[t];
            }
        }
        if (sizeof(T) == 2 && rows > ushort.MaxValue) throw new InvalidOperationException($"{rows} baked rows do not fit a 2-byte id.");
        Rows = rows;
        Origin = Zeroed<T>(Ids);
        Origin[0] = T.CreateTruncating(Ahead);
        Lift = Zeroed<float>(rows);
        Mix = Zeroed<uint>(rows);
        Speeds = Zeroed<float>(256);
        _entry = Zeroed<long>(rows);
        _both = Zeroed<ulong>(rows);
        Speeds[0] = -0f;
        var speeds = 1;
        for (var r = 0; r < rows; r++) Lift[r] = -0f;
        for (var t = 1; t <= _timelines; t++)
        {
            var source = t < _timelines ? library[t - 1] : new BakedTimeline([new BakedTick(-0f, false, 0f, 0, 0, 0)], [default], false);
            for (var r = 0; r < _ring[t] + Ahead; r++)
            {
                var at = _row[t] + r;
                if (!source.Loops && r >= _length[t])
                {
                    if (r < _length[t] + Ahead) Mix[at] = Ended;
                    continue;
                }
                var tick = r % _length[t];
                var value = source.Ticks[tick];
                Lift[at] = value.Lift;
                Mix[at] = Pack(in value, ref speeds);
                if (t < _timelines) _entry[at] = (uint)(source.Entries[tick].Damage - value.Damage) | (long)(source.Entries[tick].Stamina - value.Stamina) << 32;
            }
            for (var p = 0; p < _ring[t]; p++) Origin[_first[t] + p] = T.CreateTruncating(_row[t] + p);
        }
        for (var r = 0; r < rows; r++) _both[r] = ((uint*)Lift)[r] | (ulong)Mix[r] << 32;
    }

    uint Pack(in BakedTick value, ref int speeds)
    {
        if ((uint)value.Damage > 255 || (uint)value.Stamina > 255 || value.Priority > 126) throw new InvalidOperationException("A baked value needs the wide row.");
        if (!value.Speeds) return (uint)value.Damage | (uint)value.Stamina << 16;
        var index = 1;
        while (index < speeds && BitConverter.SingleToInt32Bits(Speeds[index]) != BitConverter.SingleToInt32Bits(value.Speed)) index++;
        if (index == 256) throw new InvalidOperationException("A baked kind holds more than 255 distinct values.");
        if (index == speeds) Speeds[speeds++] = value.Speed;
        return (uint)value.Damage | (uint)value.Stamina << 16 | (value.Priority + 1u) << 8 | (uint)index << 24;
    }

    public long Bytes => (long)Ids * sizeof(T) + (long)Rows * 24 + 1024 + (long)_timelines * 20;

    public void Turn()
    {
        Clock++;
        Origin[0] = T.CreateTruncating(Ahead - Clock);
        for (var t = 1; t <= _timelines; t++)
        {
            var p = _turn[t] == 0 ? _ring[t] - 1 : _turn[t] - 1;
            _turn[t] = p;
            Origin[_first[t] + p] = T.CreateTruncating(_row[t] - Clock);
        }
    }

    public void CopyNow(ulong* now)
    {
        now[0] = _both[Ahead];
        for (var t = 1; t <= _timelines; t++)
        {
            var to = now + _first[t];
            var from = _both + _row[t];
            var turn = _turn[t];
            var rest = _ring[t] - turn;
            new Span<ulong>(from, rest).CopyTo(new Span<ulong>(to + turn, rest));
            new Span<ulong>(from + rest, turn).CopyTo(new Span<ulong>(to, turn));
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public nint RowOf(T id) => (nint)Memory.Wide(T.CreateTruncating(Memory.Wide(Origin[Memory.Wide(id)]) + (uint)Clock));

    public T At(int timeline, int tick, int clock)
    {
        var ring = _ring[timeline];
        var p = (tick - clock) % ring;
        return T.CreateTruncating(_first[timeline] + (p < 0 ? p + ring : p));
    }

    public bool IsFree(T id) => T.IsZero(id) || (Mix[RowOf(id)] & Ended) != 0;

    public T Closing => At(_timelines, 0, Clock + 1);

    public (int First, int Count) RangeOf(int timeline) => (_first[timeline], _ring[timeline]);

    public string Describe(T id)
    {
        if (IsFree(id)) return "-";
        for (var t = 1; ; t++)
            if (Memory.Wide(id) - (uint)_first[t] < (uint)_ring[t]) return $"{t}@{RowOf(id) - _row[t]}";
    }

    public long EntryDelta(int timeline, int tick) => _entry[_row[timeline] + tick];

    public int Clamp(int timeline, int tick) => _ring[timeline] == _length[timeline] ? tick % _length[timeline] : Math.Min(tick, _length[timeline] - 1);

    public void Dispose()
    {
        foreach (var at in new nint[] { (nint)_first, (nint)_row, (nint)_length, (nint)_ring, (nint)_turn, (nint)_entry, (nint)_both, (nint)Origin, (nint)Lift, (nint)Mix, (nint)Speeds }) Free((void*)at);
    }
}
