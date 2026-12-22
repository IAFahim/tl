using System.Diagnostics.CodeAnalysis;
using static Tl.KindStore;
using static Tl.PlaybackFlags;

namespace Tl;

[StructLayout(LayoutKind.Sequential, Size = 8)]
internal struct Head
{
    public int Anchor;
    ushort _count;
    public ushort Spill;

    public int Count
    {
        readonly get => _count & 0x7fff;
        set => _count = (ushort)(_count & 0x8000 | value);
    }

    public bool Written
    {
        readonly get => _count >> 15 != 0;
        set => _count = (ushort)(_count & 0x7fff | (value ? 0x8000 : 0));
    }
}

internal unsafe struct Frame
{
    public byte* Items;
    public long Used, Capacity;
    public long Dropped;

    public void Restart(long dropped)
    {
        Dropped = dropped;
        if (Capacity > 1 << 16 && Used < Capacity / 4)
        {
            NativeMemory.AlignedFree(Items);
            Items = null;
            Capacity = 0;
        }
        Used = 0;
    }

    public void Reserve(int bytes)
    {
        if (Used + bytes <= Capacity) return;
        Capacity = Math.Max(1024, 2 * Capacity + bytes);
        var items = (byte*)NativeMemory.AlignedAlloc((nuint)Capacity, 64);
        Buffer.MemoryCopy(Items, items, Capacity, Used);
        NativeMemory.AlignedFree(Items);
        Items = items;
    }
}

[StructLayout(LayoutKind.Sequential, Size = 8)]
internal struct Saved
{
    public int Entity, Bytes;
}

internal struct Side
{
    public MotionHistory History;
    public uint Key;
}

public sealed unsafe class OnDemandTable<TRow> : IDisposable where TRow : unmanaged, IOnDemandRow
{
    const int Rooms = 64;
    static readonly int RowBytes = (sizeof(TRow) + 7) & ~7;

    readonly TimelineWorld _world;
    readonly int _entities, _slots, _stride;
    readonly byte* _records;
    readonly RequestQueue* _requests;
    readonly Frame* _frames;
    readonly int _depth;
    Plan<TRow> _plan;
    SparseRows<Side> _side;
    Tape _tape;
    Agenda _due;
    byte* _memos;
    OnDemandTable<TRow>? _spare;
    int _kept, _spills;
    long _spilled;
    bool _disposed;

    public OnDemandTable(TimelineWorld world, int entityCapacity, int slotsPerEntity = 4, int rewindTicks = 0)
    {
        if (world is null) throw new ArgumentNullException(nameof(world));
        if (entityCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(entityCapacity));
        if (slotsPerEntity <= 0 || slotsPerEntity > PlaybackTable.MaxSlots) throw new ArgumentOutOfRangeException(nameof(slotsPerEntity));
        if (rewindTicks < 0) throw new ArgumentOutOfRangeException(nameof(rewindTicks));
        _world = world;
        _entities = entityCapacity;
        _slots = slotsPerEntity;
        _depth = rewindTicks;
        _stride = sizeof(Head) + slotsPerEntity * Playback.Bytes + RowBytes;
        _plan = new(world);
        _records = (byte*)Zeroed((nuint)entityCapacity * (nuint)_stride);
        _requests = RequestQueue.Create();
        Remember();
        _frames = Zeroed<Frame>(rewindTicks + 1);
    }

    internal Plan<TRow> Plan => _plan;
    public int Now { get; private set; }
    public int EntityCapacity => _entities;
    public int SlotsPerEntity => _slots;
    public int RewindTicks => _depth;
    public long DroppedStarts { get; private set; }

    public long NativeBytes
    {
        get
        {
            var bytes = (long)_entities * (_stride + _plan.MemoBytes) + _plan.Bytes + _spilled + (long)_due.Capacity * sizeof(ulong) + (long)_side.Capacity * sizeof(SparseRows<Side>.Record) + (_depth + 1L) * sizeof(Frame);
            for (var i = 0; i <= _depth; i++) bytes += _frames[i].Capacity;
            return bytes;
        }
    }

    public Requests this[int entity] => new(_requests, Checked(entity), -1);

    int Checked(int entity)
    {
        if ((uint)entity >= (uint)_entities) Outside(entity);
        return entity;
    }

    [DoesNotReturn]
    void Outside(int entity) => throw new ArgumentOutOfRangeException(nameof(entity), $"Entity {entity} is outside the table, which holds {_entities}.");

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    Head* At(int entity) => (Head*)(_records + (nuint)(uint)entity * (nuint)_stride);

    static Playback* Inline(Head* head) => (Playback*)(head + 1);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static Playback* SlotsOf(Head* head) => head->Spill == 0 ? Inline(head) : *(Playback**)(head + 1);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    TRow* RowOf(Head* head) => (TRow*)((byte*)head + _stride - RowBytes);

    public T Read<T>(int entity) where T : unmanaged
    {
        if ((uint)entity >= (uint)_entities) Outside(entity);
        return ReadAt<T>(At(entity), Now, entity, true);
    }

    public T Read<T>(int entity, int ahead) where T : unmanaged
    {
        if ((uint)entity >= (uint)_entities) Outside(entity);
        if (ahead < 0 || ahead > int.MaxValue - Now) throw new ArgumentOutOfRangeException(nameof(ahead));
        if (ahead == 0) return Read<T>(entity);
        if (_plan.Epoch != _world.PlaybackEpoch) throw new InvalidOperationException("The library was reloaded; call Tick before reading ahead.");
        var head = At(entity);
        var due = DueOf(entity, head);
        return due == 0 || due > Now - head->Anchor + ahead ? ReadAt<T>(head, Now + ahead, entity, false) : Foresee<T>(entity, Now + ahead);
    }

    public void Read<T>(ReadOnlySpan<int> entities, Span<T> values) where T : unmanaged
    {
        if (values.Length < entities.Length) throw new ArgumentException("The values are shorter than the entities.", nameof(values));
        for (var i = 0; i < entities.Length; i++)
        {
#if NET
            if (i + 8 < entities.Length && System.Runtime.Intrinsics.X86.Sse.IsSupported)
            {
                var next = (byte*)At(entities[i + 8]);
                for (var line = 0; line < _stride; line += 64) System.Runtime.Intrinsics.X86.Sse.Prefetch0(next + line);
                System.Runtime.Intrinsics.X86.Sse.Prefetch0(next + _stride - 1);
            }
#endif
            values[i] = Read<T>(entities[i]);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    T ReadAt<T>(Head* head, int until, int entity, bool keep) where T : unmanaged
    {
        var mask = default(TRow).Column<T>(out var offset);
        if (mask == 0) Missing<T>();
        var ticks = until - head->Anchor;
        if (ticks == 0 || head->Count == 0 && !_plan.Idles) return *(T*)((byte*)RowOf(head) + offset);
        var row = *RowOf(head);
        Evaluate(_plan, SlotsOf(head), head->Count, ticks, mask, &row, MemoOf(entity), keep);
        return *(T*)((byte*)&row + offset);
    }

    [DoesNotReturn]
    static void Missing<T>() => throw new ArgumentException($"{typeof(TRow).Name} holds no {typeof(T).Name}.");

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static void Evaluate(Plan<TRow> plan, Playback* slots, int count, int ticks, ulong columns, TRow* row, byte* memos, bool keep)
    {
        var items = stackalloc Piece[Rooms];
        var history = new Elapsed { Plans = plan.Kinds, Motion = plan.Motion, Slots = slots, Count = count, Ticks = ticks, Memos = memos, Keep = keep };
        history.Open(items, Rooms);
        if (history.Pieces.Count > Rooms) Crowded(plan, &history, columns, row);
        else Evaluate(plan, &history, columns, row);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static void Evaluate(Plan<TRow> plan, Elapsed* history, ulong columns, TRow* row)
    {
        if (plan.Tangled) new Woven { History = history, Row = row }.Run<TRow>(plan.KindCount);
        else
        {
            var straight = new Straight { History = history, Columns = columns, Row = row };
            default(TRow).Kinds(ref straight);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Crowded(Plan<TRow> plan, Elapsed* history, ulong columns, TRow* row)
    {
        var room = history->Pieces.Count;
        var items = Zeroed<Piece>(room);
        history->Open(items, room);
        try { Evaluate(plan, history, columns, row); }
        finally { NativeMemory.AlignedFree(items); }
    }

    public void Write<T>(int entity, in T value) where T : unmanaged
    {
        if (default(TRow).Column<T>(out var offset) == 0) Missing<T>();
        var head = At(Checked(entity));
        if (_depth != 0 && !(head->Written && head->Anchor == Now)) Save(entity, head);
        Settle(entity, head, Now);
        head->Written = true;
        *(T*)((byte*)RowOf(head) + offset) = value;
        Forget(entity);
    }

    public int CountOf(int entity) => Slots(entity, default);

    public int Slots(int entity, Span<Playback> into)
    {
        var head = At(Checked(entity));
        var found = 0;
        for (var i = 0; i < head->Count; i++)
        {
            var slot = SlotsOf(head)[i];
            var history = HistoryOf(ref _side, entity, i);
            if (Now != head->Anchor) _plan.Motion.Settle(ref slot, Now - head->Anchor, ref history);
            if (!PlaybackRules.IsLive(in slot)) continue;
            if (found < into.Length) into[found] = slot;
            found++;
        }
        return found;
    }

    public bool IsPlaying(int entity, ushort timeline)
    {
        var head = At(Checked(entity));
        for (var i = 0; i < head->Count; i++)
        {
            var slot = SlotsOf(head)[i];
            var history = HistoryOf(ref _side, entity, i);
            if (Now != head->Anchor) _plan.Motion.Settle(ref slot, Now - head->Anchor, ref history);
            if (slot.Timeline == timeline && PlaybackRules.IsLive(in slot)) return true;
        }
        return false;
    }

    static MotionHistory HistoryOf(ref SparseRows<Side> side, int entity, int slot) => side.Get(SparseRows.Key(entity, slot)).History;

    void Settle(int entity, Head* head, int until)
    {
        var ticks = until - head->Anchor;
        if (ticks == 0) return;
        var slots = SlotsOf(head);
        if (head->Count != 0 || _plan.Idles)
        {
            var row = *RowOf(head);
            Evaluate(_plan, slots, head->Count, ticks, ulong.MaxValue, &row, MemoOf(entity), false);
            *RowOf(head) = row;
        }
        for (var i = 0; i < head->Count; i++)
        {
            var side = (slots[i].Flags & HasSideState) != 0 || slots[i].Timeline != 0 && _plan.Motion.Facts[slots[i].Timeline - 1].Next != 0;
            var history = side ? HistoryOf(ref _side, entity, i) : default;
            _plan.Motion.Settle(ref slots[i], ticks, ref history);
            if (side) SetHistory(entity, i, ref slots[i], in history);
        }
        head->Anchor = until;
        Trim(head);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    byte* MemoOf(int entity) => _memos == null ? null : _memos + (nuint)(uint)entity * (nuint)_plan.MemoBytes;

    void Remember()
    {
        NativeMemory.AlignedFree(_memos);
        _memos = _plan.MemoBytes == 0 ? null : (byte*)Zeroed((nuint)_entities * (nuint)_plan.MemoBytes);
    }

    void Forget(int entity)
    {
        if (_memos != null) new Span<byte>(MemoOf(entity), _plan.MemoBytes).Clear();
    }

    void SetHistory(int entity, int slot, ref Playback playback, in MotionHistory history)
    {
        var key = SparseRows.Key(entity, slot);
        if (playback.Timeline == 0)
        {
            _side.Remove(key);
            return;
        }
        var side = _side.Get(key);
        if (history.Empty && side.Key == 0)
        {
            _side.Remove(key);
            playback.Flags &= ~HasSideState;
            return;
        }
        side.History = history;
        _side.Set(key, side);
        playback.Flags |= HasSideState;
    }

    void Trim(Head* head)
    {
        var slots = SlotsOf(head);
        var count = head->Count;
        while (count > 0 && slots[count - 1].Timeline == 0) count--;
        head->Count = count;
        if (head->Spill == 0 || count > _slots) return;
        var capacity = head->Spill;
        head->Spill = 0;
        new Span<Playback>(Inline(head), _slots).Clear();
        Copy(slots, Inline(head), count);
        Release(slots, capacity);
    }

    void Release(Playback* spill, int capacity)
    {
        NativeMemory.AlignedFree(spill);
        _spilled -= (long)capacity * Playback.Bytes;
        _spills--;
    }

    Playback* Spill(int capacity)
    {
        _spilled += (long)capacity * Playback.Bytes;
        _spills++;
        return Zeroed<Playback>(capacity);
    }

    void Grow(Head* head)
    {
        var slots = SlotsOf(head);
        var capacity = Math.Min(PlaybackTable.MaxSlots, Math.Max(4, head->Count * 2));
        var spill = Spill(capacity);
        Copy(slots, spill, head->Count);
        if (head->Spill != 0) Release(slots, head->Spill);
        *(Playback**)(head + 1) = spill;
        head->Spill = (ushort)capacity;
    }

    public void Tick()
    {
        if (Now == int.MaxValue) throw new InvalidOperationException("This table has done 2,147,483,647 ticks, the most it can count. Make a new one and Write each entity's values to it.");
        Sync();
        Validate();
        if (_requests->Count != 0 || _due.Ready(Now)) Change();
        Now++;
        _kept = Math.Min(_kept + 1, _depth);
        _frames[Now % (_depth + 1)].Restart(DroppedStarts);
    }

    void Change()
    {
        ref var frame = ref _frames[Now % (_depth + 1)];
        var used = frame.Used;
        var dropped = DroppedStarts;
        try
        {
            RequestQueue.SortStable(_requests);
            for (int i = 0, next; i < _requests->Count; i = next)
            {
                var entity = _requests->Item(i).Entity;
                for (next = i + 1; next < _requests->Count && _requests->Item(next).Entity == entity;) next++;
                Live(entity, i, next);
            }
            while (_due.TryPop(Now, out var entity))
                if (At(entity)->Anchor <= Now && DueOf(entity, At(entity)) is not 0 and var due && At(entity)->Anchor + due - 1 <= Now) Live(entity, 0, 0);
        }
        catch
        {
            Undo(ref frame, used);
            DroppedStarts = dropped;
            RequestQueue.Clear(_requests);
            throw;
        }
        var drained = _requests->Count;
        RequestQueue.Clear(_requests);
        RequestQueue.Trim(_requests, drained);
    }

    void Validate()
    {
        for (var i = 0; i < _requests->Count; i++)
        {
            var record = _requests->Item(i);
            if ((uint)record.Entity >= (uint)_entities)
            {
                RequestQueue.Clear(_requests);
                Outside(record.Entity);
            }
            if (record.Op != RequestOp.Start || record.Timeline <= _plan.Motion.Timelines) continue;
            RequestQueue.Clear(_requests);
            throw new ArgumentException($"Request starts timeline {record.Timeline}; the loaded library holds {_plan.Motion.Timelines}.");
        }
    }

    void Live(int entity, int from, int to)
    {
        var head = At(entity);
        if (_frames != null) Save(entity, head);
        Settle(entity, head, Now);
        _tape.Count = _tape.Samples = 0;
        var sink = new Sink { Table = this, Entity = entity, Head = head };
        for (var i = from; i < to; i++)
        {
            var record = _requests->Item(i);
            if (record.Op == RequestOp.Start && record.Timeline == 0) continue;
            PlaybackRules.Apply(ref sink, _plan.Rules.Timelines, _plan.Motion.Timelines, record.Op, record.Timeline, record.At, record.InstanceKey, out var full);
            if (full) DroppedStarts++;
        }
        Step(head, ref sink, RowOf(head));
        head->Anchor = Now + 1;
        head->Written = false;
        Trim(head);
        Expect(entity, head);
    }

    void Step(Head* head, ref Sink sink, TRow* row)
    {
        var slots = SlotsOf(head);
        if (_plan.Motion.Timelines != 0) KindRules.TickEntity(in _plan.Rules, slots, head->Count, ref sink, sink.Entity, 1);
        fixed (Tape* tape = &_tape)
        {
            var live = new Live<TRow> { Plan = _plan, Tape = tape, Slots = slots, Count = head->Count, Row = row };
            default(TRow).Kinds(ref live);
        }
    }

    int DueOf(int entity, Head* head)
    {
        var due = 0;
        var slots = SlotsOf(head);
        for (var i = 0; i < head->Count; i++)
        {
            if ((slots[i].Flags & (StartPending | ReenterPending | HasSideState)) == 0) continue;
            var at = Motion.Due(in slots[i], (slots[i].Flags & HasSideState) != 0 && !HistoryOf(ref _side, entity, i).Empty);
            if (at != 0 && (due == 0 || at < due)) due = at;
        }
        return due;
    }

    void Expect(int entity, Head* head)
    {
        Forget(entity);
        var due = DueOf(entity, head);
        if (due == 0 || due > int.MaxValue - head->Anchor) return;
        if (_due.Full)
        {
            var kept = 0;
            for (var i = 0; i < _due.Count; i++)
            {
                var item = _due.Items[i];
                var other = At((int)(uint)item);
                if (other->Anchor < 0 || DueOf((int)(uint)item, other) is var wait && (wait == 0 || other->Anchor + wait - 1 != (int)(item >> 32))) continue;
                other->Anchor = ~other->Anchor;
                _due.Items[kept++] = item;
            }
            for (var i = 0; i < kept; i++) At((int)(uint)_due.Items[i])->Anchor ^= -1;
            _due.Renew(kept);
        }
        _due.Push(head->Anchor + due - 1, entity);
    }

    void Save(int entity, Head* head)
    {
        ref var frame = ref _frames[Now % (_depth + 1)];
        var slots = SlotsOf(head);
        var sides = 0;
        for (var i = 0; i < head->Count; i++) if ((slots[i].Flags & HasSideState) != 0) sides++;
        var spill = head->Spill == 0 ? 0 : head->Count * Playback.Bytes;
        var bytes = _stride + spill + sides * ((sizeof(Side) + 7) & ~7);
        frame.Reserve(bytes + sizeof(Saved));
        var at = frame.Items + frame.Used;
        Copy((byte*)head, at, _stride);
        at += _stride;
        Copy((byte*)slots, at, spill);
        at += spill;
        for (var i = 0; sides != 0 && i < head->Count; i++)
        {
            if ((slots[i].Flags & HasSideState) == 0) continue;
            *(Side*)at = _side.Get(SparseRows.Key(entity, i));
            at += (sizeof(Side) + 7) & ~7;
        }
        *(Saved*)at = new() { Entity = entity, Bytes = bytes };
        frame.Used += bytes + sizeof(Saved);
    }

    public void Rewind(int tick)
    {
        if (_depth == 0 || tick > Now || tick < Now - _kept) throw new ArgumentOutOfRangeException(nameof(tick), $"Tick {tick} can't be reached from tick {Now}: this table can go back {_kept} ticks now and keeps up to {_depth}. Pass a larger rewindTicks to keep more.");
        RequestQueue.Clear(_requests);
        for (var at = Now; at >= tick; at--)
        {
            ref var frame = ref _frames[at % (_depth + 1)];
            Undo(ref frame, 0);
            DroppedStarts = frame.Dropped;
        }
        _kept -= Now - tick;
        Now = tick;
    }

    void Undo(ref Frame frame, long used)
    {
        while (frame.Used > used)
        {
            var saved = ((Saved*)(frame.Items + frame.Used))[-1];
            frame.Used -= sizeof(Saved) + saved.Bytes;
            Undo(saved.Entity, frame.Items + frame.Used);
        }
    }

    void Undo(int entity, byte* from)
    {
        var head = At(entity);
        var slots = SlotsOf(head);
        for (var i = 0; i < head->Count; i++)
            if ((slots[i].Flags & HasSideState) != 0) _side.Remove(SparseRows.Key(entity, i));
        if (head->Spill != 0) Release(slots, head->Spill);
        Copy(from, (byte*)head, _stride);
        from += _stride;
        if (head->Spill != 0)
        {
            slots = Spill(head->Spill);
            *(Playback**)(head + 1) = slots;
            Copy((Playback*)from, slots, head->Count);
            from += head->Count * Playback.Bytes;
        }
        else slots = Inline(head);
        for (var i = 0; i < head->Count; i++)
        {
            if ((slots[i].Flags & HasSideState) == 0) continue;
            _side.Set(SparseRows.Key(entity, i), *(Side*)from);
            from += (sizeof(Side) + 7) & ~7;
        }
        Expect(entity, head);
    }

    void Sync()
    {
        if (_plan.Epoch == _world.PlaybackEpoch) return;
        var plan = new Plan<TRow>(_world);
        Span<Playback> playing = stackalloc Playback[PlaybackTable.MaxSlots];
        for (var entity = 0; entity < _entities; entity++)
            for (var i = Slots(entity, playing) - 1; i >= 0; i--)
            {
                if (playing[i].Timeline <= plan.Motion.Timelines) continue;
                plan.Dispose();
                throw new ArgumentException($"Entity {entity} plays timeline {playing[i].Timeline}, which the reloaded library doesn't hold. Stop it before the reload.");
            }
        _kept = 0;
        for (var i = 0; i <= _depth; i++) _frames[i].Used = 0;
        try
        {
            for (var entity = 0; entity < _entities; entity++)
            {
                At(entity)->Written = false;
                Settle(entity, At(entity), Now);
            }
        }
        catch
        {
            plan.Dispose();
            throw;
        }
        for (var entity = 0; entity < _entities; entity++)
        {
            var head = At(entity);
            var slots = SlotsOf(head);
            for (var i = 0; i < head->Count; i++)
            {
                PlaybackRules.Rebind(ref slots[i], plan.Rules.Timelines, plan.Motion.Timelines);
                SetHistory(entity, i, ref slots[i], default);
            }
            Trim(head);
        }
        _plan.Dispose();
        _plan = plan;
        Remember();
        _due.Renew(0);
        for (var entity = 0; entity < _entities; entity++) Expect(entity, At(entity));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    T Foresee<T>(int entity, int until) where T : unmanaged
    {
        var sandbox = Interlocked.Exchange(ref _spare, null) ?? new(this);
        try
        {
            sandbox.Adopt(this, entity);
            while (true)
            {
                var head = sandbox.At(0);
                var due = sandbox.DueOf(0, head);
                if (due == 0 || due > until - head->Anchor) break;
                sandbox.Now = head->Anchor + due - 1;
                sandbox.Live(0, 0, 0);
            }
            return sandbox.ReadAt<T>(sandbox.At(0), until, 0, false);
        }
        finally
        {
            if (Interlocked.CompareExchange(ref _spare, sandbox, null) != null) sandbox.Free();
        }
    }

    OnDemandTable(OnDemandTable<TRow> from)
    {
        _world = from._world;
        _plan = from._plan;
        _entities = 1;
        _slots = from._slots;
        _stride = from._stride;
        _records = (byte*)Zeroed((nuint)_stride);
    }

    void Adopt(OnDemandTable<TRow> from, int entity)
    {
        var source = from.At(entity);
        var head = At(0);
        for (var i = 0; i < head->Count; i++) _side.Remove(SparseRows.Key(0, i));
        if (head->Spill != 0) Release(SlotsOf(head), head->Spill);
        _due.Renew(0);
        _plan = from._plan;
        Copy((byte*)source, (byte*)head, _stride);
        if (head->Spill != 0)
        {
            var spill = Spill(head->Spill);
            Copy(SlotsOf(source), spill, head->Count);
            *(Playback**)(head + 1) = spill;
        }
        for (var i = 0; i < head->Count; i++)
            if ((SlotsOf(head)[i].Flags & HasSideState) != 0) _side.Set(SparseRows.Key(0, i), from._side.Get(SparseRows.Key(entity, i)));
    }

    void Free()
    {
        _spare?.Free();
        for (var entity = 0; _spills != 0 && entity < _entities; entity++)
            if (At(entity)->Spill != 0) Release(SlotsOf(At(entity)), At(entity)->Spill);
        NativeMemory.AlignedFree(_records);
        NativeMemory.AlignedFree(_memos);
        _side.Dispose();
        _tape.Free();
        _due.Free();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Free();
        RequestQueue.Free(_requests);
        for (var i = 0; i <= _depth; i++) NativeMemory.AlignedFree(_frames[i].Items);
        NativeMemory.AlignedFree(_frames);
        _plan.Dispose();
    }

    struct Sink : IPlaybackSlots, IKindRows
    {
        public OnDemandTable<TRow> Table;
        public Head* Head;
        public int Entity;

        public readonly int Length => Head->Count;
        public readonly ref Playback this[int index] => ref SlotsOf(Head)[index];
        public readonly bool StartsPending => true;

        public readonly bool TryAdd(in Playback playback)
        {
            if (Head->Count == PlaybackTable.MaxSlots) return false;
            if (Head->Count == (Head->Spill == 0 ? Table._slots : Head->Spill)) Table.Grow(Head);
            SlotsOf(Head)[Head->Count++] = playback;
            return true;
        }

        public readonly bool Admit(ushort timeline) => true;
        public readonly void Close(int index)
        {
            var rows = this;
            KindRules.Close(in Table._plan.Rules, ref rows, Entity, ref this[index], index);
        }

        public readonly void Purge(int index)
        {
            ref var tape = ref Table._tape;
            var kept = 0;
            for (var i = 0; i < tape.Count; i++)
                if (tape.Entries[i].Head.Slot != index) tape.Entries[kept++] = tape.Entries[i];
            tape.Count = kept;
        }

        public readonly MotionHistory HistoryOf(int slot) => OnDemandTable<TRow>.HistoryOf(ref Table._side, Entity, slot);
        public readonly void SetHistory(int slot, in MotionHistory history)
        {
            if (!history.Empty || (this[slot].Flags & HasSideState) != 0) Table.SetHistory(Entity, slot, ref this[slot], in history);
        }

        public readonly uint InstanceKeyOf(int slot) => Table._side.Get(SparseRows.Key(Entity, slot)).Key;

        public readonly void SetInstanceKey(int slot, uint key)
        {
            var at = SparseRows.Key(Entity, slot);
            if (key != 0) Table._side.GetOrAdd(at).Key = key;
            else if ((this[slot].Flags & HasSideState) != 0) Table._side.Remove(at);
        }

        public readonly KindEntry* Append(int row, LibraryFeeder* feeder, KindProvenance provenance)
        {
            var route = Table._plan.Routes[feeder - Table._plan.Rules.Sec.Feeders];
            if (route < 0) return null;
            ref var tape = ref Table._tape;
            KindStore.Reserve(ref tape.Entries, ref tape.Capacity, tape.Count + 1, tape.Count, 16);
            var entry = tape.Entries + tape.Count++;
            *entry = new() { From = provenance, Route = route };
            return &entry->Head;
        }

        public readonly void Purge(int row, byte slot) => Purge(slot);
        public readonly MotionHistory HistoryOf(int row, int slot) => HistoryOf(slot);
        public readonly void SetHistory(int row, int slot, in MotionHistory history) => SetHistory(slot, in history);

        public readonly KindCrossing* ReserveCrossings(int row, ushort length)
        {
            KindStore.Reserve(ref Table._tape.Crossings, ref Table._tape.CrossingRoom, length, 0, 16);
            return Table._tape.Crossings;
        }

        public readonly void Sampled(int row, ushort samples) => Table._tape.Samples = samples;
        public readonly void ClearSlot(int row, int slot) => Table._side.Remove(SparseRows.Key(Entity, slot));
    }
}
