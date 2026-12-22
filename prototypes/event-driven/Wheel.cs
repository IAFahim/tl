using System.Numerics;
using System.Runtime.InteropServices;
using Tl;

namespace EventDriven;

public sealed unsafe class WheelArm<TSum> : IArm where TSum : unmanaged, INumber<TSum>
{
    const int Buckets = 4096;

    struct Turn
    {
        public fixed int Edges[5];
        public int Wait;
    }

    struct Bucket
    {
        public ulong* Items;
        public int Count, Capacity;
    }

    readonly Columns _columns;
    readonly Lane* _lanes;
    readonly Turn* _turns;
    readonly uint* _slots;
    readonly ushort* _tops;
    readonly Bucket* _buckets;
    readonly int _entities, _stride, _timelines;
    readonly List<(int Entity, ushort Timeline, int At)> _starts = [];
    PureHeld<TSum> _held;
    int _now;

    public WheelArm(PureTables<TSum> tables, int entities, int slots)
    {
        (_entities, _stride, _timelines) = (entities, slots, tables.Lanes.Length / 2);
        _columns = new Columns(entities, false);
        _held = new PureHeld<TSum>(entities, tables, _columns.View);
        _lanes = Native.Copy(tables.Lanes);
        _slots = Native.Zeroed<uint>((long)entities * slots);
        new Span<uint>(_slots, entities * slots).Fill(EdgeSlots.Empty);
        _tops = Native.Zeroed<ushort>(entities);
        _buckets = Native.Zeroed<Bucket>(Buckets);
        _turns = Native.Zeroed<Turn>(tables.Rows);
        for (var l = 0; l < _timelines; l++)
        {
            var lane = _lanes + l;
            var row = _turns + lane->Rows;
            for (var t = 0; t < lane->Duration; t++) for (var k = 0; k < 5; k++) row[t].Edges[k] = -1;
            for (var k = 0; k < 5; k++)
                for (var e = tables.EdgeSets[k].First[l]; e < tables.EdgeSets[k].First[l + 1]; e++) row[tables.EdgeSets[k].Ticks[e]].Edges[k] = e;
            var wait = 1;
            for (var n = lane->Duration * 2 - 1; n >= 0; n--)
            {
                var t = n % lane->Duration;
                row[t].Wait = wait;
                var turn = row + t;
                wait = turn->Edges[0] >= 0 || turn->Edges[1] >= 0 || turn->Edges[2] >= 0 || turn->Edges[3] >= 0 || turn->Edges[4] >= 0 ? 1 : Math.Min(wait + 1, Buckets - 1);
            }
        }
    }

    public PureColumns Columns => _columns.View;
    public long NativeBytes
    {
        get
        {
            var bytes = (long)_entities * (_stride * 4L + 2);
            for (var b = 0; b < Buckets; b++) bytes += _buckets[b].Capacity * 8L;
            return bytes;
        }
    }

    public void Start(int entity, ushort timeline, int at) => _starts.Add((entity, timeline, at));
    public void Stop(int entity, ushort timeline) => throw new NotSupportedException();
    public void Pause(int entity, ushort timeline) => throw new NotSupportedException();
    public void Resume(int entity, ushort timeline) => throw new NotSupportedException();
    public void Seek(int entity, ushort timeline, int tick) => throw new NotSupportedException();
    public void Reverse(int entity, ushort timeline, bool reverse) => throw new NotSupportedException();
    public bool HasRoom(int entity) => _tops[entity] < _stride;
    public int TickOf(int entity, int slot, out ushort timeline) => throw new NotSupportedException();

    public void Step(TlWorkers? workers, bool forward = true)
    {
        _now++;
        for (var l = 0; l < _timelines; l++) if (++_lanes[l].Clock == _lanes[l].Duration) _lanes[l].Clock = 0;
        var bucket = _buckets[_now & Buckets - 1];
        _buckets[_now & Buckets - 1].Count = 0;
        for (var i = 0; i < bucket.Count; i++)
        {
            var item = bucket.Items[i];
            var member = (uint)item;
            var lane = _lanes + (item >> 48);
            var tick = (int)(ushort)(item >> 32) + lane->Clock;
            if (tick >= lane->Duration) tick -= lane->Duration;
            var turn = _turns + lane->Rows + tick;
            _held.CrossOne(turn->Edges, member);
            Push(item, turn->Wait);
        }
        foreach (var (entity, timeline, at) in _starts)
        {
            var lane = _lanes + (timeline - 1);
            var tick = at % lane->Duration;
            var phase = tick - lane->Clock;
            if (phase < 0) phase += lane->Duration;
            var slot = _tops[entity]++;
            var word = (uint)(timeline - 1) << 16 | (uint)phase;
            _slots[(nint)entity * _stride + slot] = word;
            var member = (uint)entity << 8 | slot;
            _held.Enter(member, lane->Rows + tick, true);
            Push((ulong)word << 32 | member, _turns[lane->Rows + tick].Wait);
        }
        _starts.Clear();
        _held.Settle(new EdgeSlots(_lanes, _slots, _tops, _stride, true), 0, _entities);
    }

    void Push(ulong item, int wait)
    {
        var bucket = _buckets + (_now + wait & Buckets - 1);
        if (bucket->Count == bucket->Capacity) bucket->Items = Native.Grow(bucket->Items, ref bucket->Capacity, bucket->Count);
        bucket->Items[bucket->Count++] = item;
    }

    public void Dispose()
    {
        for (var b = 0; b < Buckets; b++) NativeMemory.Free(_buckets[b].Items);
        NativeMemory.Free(_buckets);
        NativeMemory.Free(_turns);
        NativeMemory.Free(_lanes);
        NativeMemory.Free(_slots);
        NativeMemory.Free(_tops);
        _held.Dispose();
        _columns.Dispose();
    }
}
