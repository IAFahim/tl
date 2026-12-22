using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;

namespace EventDriven;

public struct Lane
{
    public int Rows, Backs, Duration, Clock, Members;
    public ushort Mirror, Next;
    public byte Loops, Holds, Channel, Mirrored;
}

public struct Due
{
    public int Row, Edge;
}

public unsafe struct EdgeSet
{
    public ushort* Ticks;
    public int* First;
    public Due* Hits;
    public int Count;
}

public struct Members
{
    public int At;
    public int Size;
    public readonly int Count => Size >> 8;
    public readonly int Class => (byte)Size;
}

public unsafe interface IHeld
{
    static abstract int Kinds { get; }
    void Cross(int kind, Due* hits, int count, Members* lists, uint* arena);
    void Enter(uint member, int row, bool begins);
    void Leave(uint member, int row);
    void Settle(EdgeSlots slots, int first, int end);
    void Rebuild(EdgeSlots slots, int entity);
}

public readonly unsafe struct EdgeSlots(Lane* lanes, uint* slots, ushort* tops, int stride, bool forward)
{
    public const uint Empty = uint.MaxValue, Aside = 0x8000_0000;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int TopOf(int entity) => tops[entity];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Prefetch(int entity) => Sse.Prefetch0(slots + (nint)entity * stride);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int RowOf(int entity, int slot)
    {
        var word = slots[(nint)entity * stride + slot];
        if ((int)word < 0) return -1;
        var lane = lanes + (word >> 16);
        var tick = (int)(ushort)word + lane->Clock;
        if (tick >= lane->Duration) tick -= lane->Duration;
        return forward ? lane->Rows + tick : lane->Backs - tick;
    }
}

public sealed unsafe class EdgeSchedule<THeld> : IDisposable where THeld : struct, IHeld
{
    enum Wait : byte { Free, Starting, Seeking, Stopping, Freeing, Paused, Ended, Parked }

    struct Side
    {
        public int Entity;
        public ushort Lane, Tick;
        public byte Slot;
        public Wait Wait;
        public bool Paused;
    }

    const int Classes = 96;

    struct Tile
    {
        public Members* Lists;
        public uint* Arena;
        public int Used, Capacity, Live;
        public fixed int Free[Classes];
    }

    readonly int _entities, _stride, _shift, _tileCount, _timelines, _rows;
    readonly Lane* _lanes;
    readonly EdgeSet* _edges;
    readonly Tile* _tiles;
    readonly uint* _slots;
    readonly ushort* _tops;
    bool _mirrors, _unpark, _forward = true;
    int _sideCount, _sideCapacity, _sideFree = -1, _pendingCount, _pendingCapacity;
    Side* _sides;
    int* _pending;
    public THeld Held;
    public long Visits, Crossed;

    public EdgeSchedule(int entities, int slotsPerEntity, int tileShift, Lane[] lanes, (ushort[] Ticks, int[] First)[] edges, THeld held)
    {
        _entities = entities;
        _stride = slotsPerEntity;
        _shift = tileShift;
        _tileCount = ((entities - 1) >> tileShift) + 1;
        _timelines = lanes.Length / 2;
        _rows = lanes[_timelines].Rows;
        Held = held;
        _lanes = Native.Copy(lanes);
        _edges = Native.Zeroed<EdgeSet>(edges.Length);
        for (var k = 0; k < edges.Length; k++)
            _edges[k] = new EdgeSet { Ticks = Native.Copy(edges[k].Ticks), First = Native.Copy(edges[k].First), Hits = Native.Zeroed<Due>(edges[k].Ticks.Length) };
        _tiles = Native.Zeroed<Tile>(_tileCount);
        for (var t = 0; t < _tileCount; t++)
        {
            _tiles[t].Lists = Native.Zeroed<Members>(_rows);
            for (var c = 0; c < Classes; c++) _tiles[t].Free[c] = -1;
        }
        _slots = Native.Zeroed<uint>((long)entities * slotsPerEntity);
        new Span<byte>(_slots, checked(entities * slotsPerEntity * 4)).Fill(255);
        _tops = Native.Zeroed<ushort>(entities);
    }

    public EdgeSlots Slots => new(_lanes, _slots, _tops, _stride, _forward);
    public int TileCount => _tileCount;

    public long NativeBytes
    {
        get
        {
            var bytes = (long)_entities * (_stride * 4L + 2) + _sideCapacity * (long)sizeof(Side) + _pendingCapacity * 4L;
            for (var t = 0; t < _tileCount; t++) bytes += _rows * (_mirrors ? 2L : 1L) * sizeof(Members) + _tiles[t].Used * 4L;
            return bytes;
        }
    }

    public bool Start(int entity, ushort timeline, int at = 0)
    {
        var lane = _lanes + (timeline - 1);
        var tick = lane->Loops != 0 ? at % lane->Duration : Math.Min(at, lane->Duration - 1);
        var free = -1;
        var slots = _slots + (nint)entity * _stride;
        for (var i = 0; i < _stride; i++)
        {
            if (slots[i] == EdgeSlots.Empty) { if (free < 0) free = i; if (i >= _tops[entity]) break; continue; }
            if (lane->Channel == 0 || !Live(slots[i], out var other) || _lanes[other].Channel != lane->Channel) continue;
            Remove(entity, i);
            Put(entity, i, other, 0, Wait.Stopping);
        }
        if (free < 0) return false;
        Put(entity, free, (ushort)(timeline - 1), tick, Wait.Starting);
        if (free >= _tops[entity]) _tops[entity] = (ushort)(free + 1);
        return true;
    }

    public bool HasRoom(int entity) => new Span<uint>(_slots + (nint)entity * _stride, _stride).Contains(EdgeSlots.Empty);

    public void Stop(int entity, ushort timeline) => Each(entity, timeline, Wait.Stopping, 0);
    public void Pause(int entity, ushort timeline) => Each(entity, timeline, Wait.Paused, 0);
    public void Seek(int entity, ushort timeline, int tick) => Each(entity, timeline, Wait.Seeking, tick);

    public void Resume(int entity, ushort timeline)
    {
        for (var i = 0; i < _tops[entity]; i++)
        {
            var side = SideAt(entity, i, timeline);
            if (side == null || !side->Paused) continue;
            side->Paused = false;
            _unpark = true;
            if (side->Wait == Wait.Paused) { var s = Take(entity, i); Insert(entity, i, s.Lane, s.Tick, false); }
        }
    }

    public void Reverse(int entity, ushort timeline, bool reverse)
    {
        if (reverse) EnsureMirrors();
        for (var i = 0; i < _tops[entity]; i++)
        {
            if (!Live(_slots[(nint)entity * _stride + i], out var lane) || lane % _timelines != timeline - 1) continue;
            var turns = _lanes[lane].Mirrored != 0 != reverse;
            var mirror = _lanes[lane].Mirror;
            var last = _lanes[lane].Duration - 1;
            var side = SideAt(entity, i, timeline);
            if (side == null)
            {
                if (turns) Insert(entity, i, mirror, last - Remove(entity, i), false);
                continue;
            }
            if (turns)
            {
                side->Lane = mirror;
                side->Tick = (ushort)(last - side->Tick);
            }
            _unpark = true;
            if (side->Tick != 0 || side->Wait != Wait.Ended) continue;
            side->Wait = Wait.Starting;
            Queue(Index(side));
        }
    }

    public int TickOf(int entity, int slot, out ushort timeline)
    {
        var word = _slots[(nint)entity * _stride + slot];
        timeline = 0;
        if (word == EdgeSlots.Empty) return -1;
        var lane = (int)(word >> 16);
        var tick = 0;
        if ((int)word < 0)
        {
            ref var side = ref _sides[word & 0x7FFF_FFFF];
            if (side.Wait is Wait.Stopping or Wait.Freeing) return -1;
            lane = side.Lane;
            tick = side.Tick;
        }
        else tick = TickAt(word);
        timeline = (ushort)(lane % _timelines + 1);
        return _lanes[lane].Mirrored == 0 ? tick : _lanes[lane].Duration - 1 - tick;
    }

    public void Step(Tl.TlWorkers? workers = null, bool forward = true)
    {
        if (forward != _forward) Turn(forward);
        if (_unpark) Unpark();
        Schedule();
        if (_pendingCount == 0) { Tiles(workers, 3); return; }
        Tiles(workers, 1);
        Admit();
        Tiles(workers, 2);
    }

    void Turn(bool forward)
    {
        _forward = forward;
        for (var e = 0; e < _entities; e++) if (_tops[e] != 0) Held.Rebuild(Slots, e);
        _unpark = true;
    }

    void Unpark()
    {
        _unpark = false;
        for (var i = 0; i < _sideCount; i++)
        {
            if (_sides[i].Wait != Wait.Parked || _sides[i].Paused || _lanes[_sides[i].Lane].Mirrored != 0 == _forward) continue;
            _sides[i].Wait = Wait.Starting;
            Queue(i);
        }
    }

    int RowAt(Lane* lane, int tick) => _forward ? lane->Rows + tick : lane->Backs - tick;

    int TickAt(uint word)
    {
        var lane = _lanes + (word >> 16);
        var tick = (int)(ushort)word + lane->Clock;
        return tick >= lane->Duration ? tick - lane->Duration : tick;
    }

    void Schedule()
    {
        var lanes = _mirrors ? _timelines * 2 : _timelines;
        for (var k = 0; k < THeld.Kinds; k++) _edges[k].Count = 0;
        for (var l = 0; l < lanes; l++)
        {
            var lane = _lanes + l;
            var clock = _forward ? lane->Clock + 1 : lane->Clock - 1;
            if (clock == lane->Duration) clock = 0;
            if (clock < 0) clock = lane->Duration - 1;
            lane->Clock = clock;
            var source = _forward ? l : lane->Mirror;
            if (lane->Members == 0) continue;
            for (var k = 0; k < THeld.Kinds; k++)
            {
                var set = _edges + k;
                var hit = set->Hits + set->Count;
                var ticks = set->Ticks;
                var last = set->First[source + 1];
                for (var e = set->First[source]; e < last; e++, hit++)
                {
                    var phase = (_forward ? ticks[e] : lane->Duration - 1 - ticks[e]) - clock;
                    hit->Row = lane->Rows + phase + (phase >> 31 & lane->Duration);
                    hit->Edge = e;
                }
                set->Count = (int)(hit - set->Hits);
            }
            if (lane->Loops == 0) Finish((ushort)l, _forward ? clock == 0 ? 0 : lane->Duration - clock : lane->Duration - 1 - clock);
        }
    }

    void Finish(ushort l, int phase)
    {
        var lane = _lanes + l;
        var last = _forward ? lane->Duration - 1 : 0;
        var rises = lane->Mirrored != 0 != _forward;
        for (var t = 0; t < _tileCount; t++)
        {
            var list = _tiles[t].Lists + lane->Rows + phase;
            if (list->Count == 0) continue;
            var members = _tiles[t].Arena + list->At;
            lane->Members -= list->Count;
            for (var i = 0; i < list->Count; i++)
            {
                var entity = (int)(members[i] >> 8);
                var slot = (int)(byte)members[i];
                Held.Leave(members[i], RowAt(lane, last));
                if (!rises && _forward) Put(entity, slot, l, last, Wait.Parked);
                else if (rises && lane->Next != 0) Put(entity, slot, (ushort)(lane->Next - 1), _forward ? 0 : _lanes[lane->Next - 1].Duration - 1, Wait.Starting);
                else if (lane->Holds != 0) Put(entity, slot, l, last, Wait.Ended);
                else _slots[(nint)entity * _stride + slot] = EdgeSlots.Empty;
            }
            _tiles[t].Live -= list->Count;
            Release(_tiles + t, list->At, list->Class);
            *list = default;
        }
    }

    void Admit()
    {
        if (_pendingCount > 4096 && _pendingCount > Playing() / 8) Widen();
        var kept = 0;
        for (var i = 0; i < _pendingCount; i++)
        {
            var at = _pending[i];
            ref var side = ref _sides[at];
            switch (side.Wait)
            {
                case Wait.Stopping:
                    side.Wait = Wait.Freeing;
                    _pending[kept++] = at;
                    break;
                case Wait.Freeing:
                    _slots[(nint)side.Entity * _stride + side.Slot] = EdgeSlots.Empty;
                    Drop(at);
                    break;
                case Wait.Starting or Wait.Seeking:
                    var s = side;
                    if (s.Paused)
                    {
                        if (s.Wait == Wait.Starting) { Held.Enter(Member(s.Entity, s.Slot), RowAt(_lanes + s.Lane, s.Tick), true); Held.Leave(Member(s.Entity, s.Slot), RowAt(_lanes + s.Lane, s.Tick)); }
                        side.Wait = Wait.Paused;
                        break;
                    }
                    Drop(at);
                    Insert(s.Entity, s.Slot, s.Lane, s.Tick, s.Wait == Wait.Starting);
                    break;
            }
        }
        _pendingCount = kept;
        if (kept == 0 && _pendingCapacity > 4096)
        {
            NativeMemory.Free(_pending);
            _pending = null;
            _pendingCapacity = 0;
        }
        if (_sideCapacity > 4096)
        {
            for (var i = 0; i < _sideCount; i++) if (_sides[i].Wait != Wait.Free) return;
            NativeMemory.Free(_sides);
            _sides = null;
            _sideCount = _sideCapacity = 0;
            _sideFree = -1;
        }
    }

    void Tiles(Tl.TlWorkers? workers, int phases)
    {
        if (workers == null || _tileCount == 1)
        {
            for (var t = 0; t < _tileCount; t++) Tiled(t, phases);
            return;
        }
        var ends = stackalloc int[_tileCount];
        for (var t = 0; t < _tileCount; t++) ends[t] = t + 1;
        var handle = GCHandle.Alloc(this);
        var state = stackalloc nint[] { GCHandle.ToIntPtr(handle), phases };
        try { workers.Run(&Work, state, ends, _tileCount); }
        finally { handle.Free(); }
    }

    static void Work(void* state, int first, int end, int chunk)
    {
        var self = (EdgeSchedule<THeld>)GCHandle.FromIntPtr(*(nint*)state).Target!;
        for (var t = first; t < end; t++) self.Tiled(t, (int)((nint*)state)[1]);
    }

    void Tiled(int t, int phases)
    {
        if ((phases & 1) != 0) CrossTile(_tiles + t);
        if ((phases & 2) != 0) Held.Settle(Slots, t << _shift, Math.Min(_entities, (t + 1) << _shift));
    }

    void CrossTile(Tile* tile)
    {
        for (var k = 0; k < THeld.Kinds; k++)
            if (_edges[k].Count != 0) Held.Cross(k, _edges[k].Hits, _edges[k].Count, tile->Lists, tile->Arena);
    }

    public void Measure()
    {
        for (var k = 0; k < THeld.Kinds; k++)
        {
            for (var i = 0; i < _edges[k].Count; i++)
                for (var t = 0; t < _tileCount; t++) Visits += _tiles[t].Lists[_edges[k].Hits[i].Row].Count;
            Crossed += _edges[k].Count;
        }
    }

    long Playing()
    {
        var playing = 0L;
        for (var t = 0; t < _tileCount; t++) playing += _tiles[t].Live;
        return playing;
    }

    void Widen()
    {
        var rows = _mirrors ? _rows * 2 : _rows;
        var extra = Native.Zeroed<int>((long)rows * _tileCount);
        for (var i = 0; i < _pendingCount; i++)
        {
            ref var side = ref _sides[_pending[i]];
            if (side.Wait is not (Wait.Starting or Wait.Seeking) || side.Paused) continue;
            var phase = side.Tick - _lanes[side.Lane].Clock;
            extra[(long)rows * (side.Entity >> _shift) + _lanes[side.Lane].Rows + phase + (phase >> 31 & _lanes[side.Lane].Duration)]++;
        }
        for (var t = 0; t < _tileCount; t++) Relay(_tiles + t, rows, extra + (long)rows * t);
        NativeMemory.Free(extra);
    }

    static void Relay(Tile* tile, int rows, int* extra)
    {
        long total = 0;
        for (var r = 0; r < rows; r++) total += SizeOf(ClassOf(tile->Lists[r].Count + extra[r]));
        var capacity = checked((int)(total + total / 16));
        var arena = Native.Zeroed<uint>(capacity);
        var used = 0;
        for (var r = 0; r < rows; r++)
        {
            var list = tile->Lists + r;
            var count = list->Count;
            if (count + extra[r] == 0) { *list = default; continue; }
            var size = ClassOf(count + extra[r]);
            NativeMemory.Copy(tile->Arena + list->At, arena + used, (nuint)count * 4);
            *list = new Members { At = used, Size = count << 8 | size };
            used += SizeOf(size);
        }
        NativeMemory.Free(tile->Arena);
        tile->Arena = arena;
        tile->Used = used;
        tile->Capacity = capacity;
        for (var c = 0; c < Classes; c++) tile->Free[c] = -1;
    }

    static uint Member(int entity, int slot) => (uint)entity << 8 | (uint)slot;

    bool Live(uint word, out ushort lane)
    {
        lane = (ushort)(word >> 16);
        if (word == EdgeSlots.Empty) return false;
        if ((int)word >= 0) return true;
        ref var side = ref _sides[word & 0x7FFF_FFFF];
        lane = side.Lane;
        return side.Wait is not (Wait.Stopping or Wait.Freeing);
    }

    Side* SideAt(int entity, int slot, ushort timeline)
    {
        var word = _slots[(nint)entity * _stride + slot];
        if (word == EdgeSlots.Empty || (int)word >= 0) return null;
        var side = _sides + (word & 0x7FFF_FFFF);
        return side->Lane % _timelines == timeline - 1 && side->Wait is not (Wait.Stopping or Wait.Freeing) ? side : null;
    }

    int Index(Side* side) => (int)(side - _sides);

    void Each(int entity, ushort timeline, Wait wait, int at)
    {
        for (var i = 0; i < _tops[entity]; i++)
        {
            if (!Live(_slots[(nint)entity * _stride + i], out var lane) || lane % _timelines != timeline - 1) continue;
            var side = SideAt(entity, i, timeline);
            var paused = wait == Wait.Paused || side != null && side->Paused;
            if (wait == Wait.Paused && side != null) { side->Paused = true; continue; }
            var next = side != null && wait == Wait.Seeking && (side->Wait == Wait.Starting || side->Wait == Wait.Parked) ? Wait.Starting : wait;
            var tick = Remove(entity, i);
            if (wait == Wait.Seeking)
            {
                var duration = _lanes[lane].Duration;
                tick = _lanes[lane].Loops != 0 ? at % duration : Math.Min(at, duration - 1);
                if (_lanes[lane].Mirrored != 0) tick = duration - 1 - tick;
            }
            Put(entity, i, lane, tick, next, paused);
        }
    }

    int Remove(int entity, int slot)
    {
        ref var word = ref _slots[(nint)entity * _stride + slot];
        if ((int)word < 0) return Take(entity, slot).Tick;
        var lane = _lanes + (word >> 16);
        var tick = TickAt(word);
        var list = _tiles[entity >> _shift].Lists + lane->Rows + (ushort)word;
        Held.Leave(Member(entity, slot), RowAt(lane, tick));
        Unlink(_tiles + (entity >> _shift), list, Member(entity, slot));
        lane->Members--;
        word = EdgeSlots.Empty;
        return tick;
    }

    void Insert(int entity, int slot, ushort l, int tick, bool begins)
    {
        var lane = _lanes + l;
        var phase = tick - lane->Clock;
        phase += phase >> 31 & lane->Duration;
        _slots[(nint)entity * _stride + slot] = (uint)l << 16 | (uint)phase;
        lane->Members++;
        Link(_tiles + (entity >> _shift), _tiles[entity >> _shift].Lists + lane->Rows + phase, Member(entity, slot));
        Held.Enter(Member(entity, slot), RowAt(lane, tick), begins);
    }

    void Put(int entity, int slot, ushort lane, int tick, Wait wait, bool paused = false)
    {
        var at = _sideFree;
        if (at >= 0) _sideFree = _sides[at].Entity;
        else
        {
            if (_sideCount == _sideCapacity) _sides = Native.Grow(_sides, ref _sideCapacity, _sideCount);
            at = _sideCount++;
        }
        _sides[at] = new Side { Entity = entity, Slot = (byte)slot, Lane = lane, Tick = (ushort)tick, Wait = wait, Paused = paused };
        _slots[(nint)entity * _stride + slot] = EdgeSlots.Aside | (uint)at;
        if (wait is Wait.Starting or Wait.Seeking or Wait.Stopping) Queue(at);
    }

    void Queue(int side)
    {
        if (_pendingCount == _pendingCapacity) _pending = Native.Grow(_pending, ref _pendingCapacity, _pendingCount);
        _pending[_pendingCount++] = side;
    }

    Side Take(int entity, int slot)
    {
        ref var word = ref _slots[(nint)entity * _stride + slot];
        var at = (int)(word & 0x7FFF_FFFF);
        var side = _sides[at];
        for (var i = 0; side.Wait is Wait.Starting or Wait.Seeking && i < _pendingCount; i++)
            if (_pending[i] == at) { _pending[i] = _pending[--_pendingCount]; break; }
        Drop(at);
        word = EdgeSlots.Empty;
        return side;
    }

    void Drop(int at)
    {
        _sides[at] = new Side { Entity = _sideFree };
        _sideFree = at;
    }

    void EnsureMirrors()
    {
        if (_mirrors) return;
        _mirrors = true;
        for (var t = 0; t < _tileCount; t++)
        {
            var lists = Native.Zeroed<Members>(_rows * 2L);
            NativeMemory.Copy(_tiles[t].Lists, lists, (nuint)_rows * (nuint)sizeof(Members));
            NativeMemory.Free(_tiles[t].Lists);
            _tiles[t].Lists = lists;
        }
    }

    static int SizeOf(int size) => size == 0 ? 0 : 4 + (size & 3) << (size >> 2) >> 2;

    static int ClassOf(int count)
    {
        if (count == 0) return 0;
        var size = Math.Max(1, (BitOperations.Log2((uint)count) << 2) - 1);
        while (SizeOf(size) < count) size++;
        return size;
    }

    static void Link(Tile* tile, Members* list, uint member)
    {
        var count = list->Count;
        if (count == SizeOf(list->Class)) Move(tile, list, ClassOf(count + 1));
        tile->Arena[list->At + count] = member;
        list->Size += 256;
        tile->Live++;
    }

    static void Unlink(Tile* tile, Members* list, uint member)
    {
        var count = list->Count - 1;
        var members = new Span<uint>(tile->Arena + list->At, count + 1);
        members[members.IndexOf(member)] = members[count];
        list->Size -= 256;
        tile->Live--;
        if (count == 0) { Release(tile, list->At, list->Class); *list = default; }
        else if (count * 2 < SizeOf(list->Class)) Move(tile, list, ClassOf(count + 1));
    }

    static void Move(Tile* tile, Members* list, int size)
    {
        var from = *list;
        var length = SizeOf(size);
        var at = tile->Free[size];
        if (at >= 0) tile->Free[size] = (int)tile->Arena[at];
        else
        {
            at = tile->Used;
            while (tile->Capacity < at + length) tile->Arena = Native.Grow(tile->Arena, ref tile->Capacity, at);
            tile->Used += length;
        }
        NativeMemory.Copy(tile->Arena + from.At, tile->Arena + at, (nuint)from.Count * 4);
        if (from.Class != 0) Release(tile, from.At, from.Class);
        *list = new Members { At = at, Size = from.Count << 8 | size };
    }

    static void Release(Tile* tile, int at, int size)
    {
        tile->Arena[at] = (uint)tile->Free[size];
        tile->Free[size] = at;
    }

    public void Dispose()
    {
        for (var t = 0; t < _tileCount; t++)
        {
            NativeMemory.Free(_tiles[t].Lists);
            NativeMemory.Free(_tiles[t].Arena);
        }
        NativeMemory.Free(_lanes);
        for (var k = 0; k < THeld.Kinds; k++)
        {
            NativeMemory.Free(_edges[k].Ticks);
            NativeMemory.Free(_edges[k].First);
            NativeMemory.Free(_edges[k].Hits);
        }
        NativeMemory.Free(_edges);
        NativeMemory.Free(_tiles);
        NativeMemory.Free(_slots);
        NativeMemory.Free(_tops);
        NativeMemory.Free(_sides);
        NativeMemory.Free(_pending);
    }
}

public static unsafe class Native
{
    public static T* Zeroed<T>(long count) where T : unmanaged => (T*)NativeMemory.AllocZeroed((nuint)Math.Max(1, count), (nuint)sizeof(T));

    public static T* Copy<T>(T[] items) where T : unmanaged
    {
        var copy = Zeroed<T>(items.Length);
        items.CopyTo(new Span<T>(copy, items.Length));
        return copy;
    }

    public static T* Grow<T>(T* items, ref int capacity, int used) where T : unmanaged
    {
        capacity = Math.Max(256, checked(capacity * 2));
        return (T*)NativeMemory.Realloc(items, (nuint)capacity * (nuint)sizeof(T));
    }
}
