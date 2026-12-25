using System.Diagnostics.CodeAnalysis;
using static Tl.KindStore;
using static Tl.PlaybackFlags;
using static Tl.SparseRows;
using static Tl.View;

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
            AlignedFree(Items);
            Items = null;
            Capacity = 0;
        }
        Used = 0;
    }

    public void Reserve(int bytes)
    {
        if (Used + bytes <= Capacity) return;
        Capacity = Math.Max(1024, 2 * Capacity + bytes);
        var items = (byte*)AlignedAlloc((nuint)Capacity, 64);
        Buffer.MemoryCopy(Items, items, Capacity, Used);
        AlignedFree(Items);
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
    readonly TimelineWorld _world;
    readonly int _slots;
    readonly RequestQueue* _requests;
    readonly Frame* _frames;
    readonly int _depth;
    Plan<TRow> _plan;
    SparseRows<Side> _side;
    Tape _tape;
    Agenda _due;
    View _view;
    OnDemandTable<TRow>? _spare;
    int _kept, _spills;
    long _spilled;

    public OnDemandTable(TimelineWorld world, int entityCapacity, int slotsPerEntity = 4, int rewindTicks = 0, bool keepHandovers = false)
    {
        if (world is null) throw new ArgumentNullException(nameof(world));
        if (entityCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(entityCapacity));
        if (slotsPerEntity <= 0 || slotsPerEntity > PlaybackTable.MaxSlots) throw new ArgumentOutOfRangeException(nameof(slotsPerEntity));
        if (rewindTicks < 0) throw new ArgumentOutOfRangeException(nameof(rewindTicks));
        _world = world;
        _slots = slotsPerEntity;
        _depth = rewindTicks;
        _plan = new(world, keepHandovers);
        _view.Entities = entityCapacity;
        _view.Stride = sizeof(Head) + slotsPerEntity * Playback.Bytes + (sizeof(TRow) + 7 & ~7);
        _view.Records = (byte*)Zeroed((nuint)entityCapacity * (nuint)_view.Stride);
        _requests = RequestQueue.Create();
        Remember();
        _frames = Zeroed<Frame>(rewindTicks + 1);
    }

    internal Plan<TRow> Plan => _plan;
    public int Now { get => _view.Now; private set => _view.Now = value; }
    public int EntityCapacity => _view.Entities;
    public int SlotsPerEntity => _slots;
    public int RewindTicks => _depth;
    public bool KeepHandovers => _plan.Rules.Handovers;
    public long DroppedStarts { get; private set; }

    public long NativeBytes
    {
        get
        {
            Checked(0);
            var bytes = (long)_view.Entities * (_view.Stride + _view.MemoBytes) + _plan.Bytes + _spilled + (long)_due.Capacity * sizeof(ulong) + (long)_side.Capacity * sizeof(SparseRows<Side>.Record) + (_depth + 1L) * sizeof(Frame) + RequestQueue.CapacityOf(_requests) * 2L * sizeof(RequestRecord);
            for (var i = 0; i <= _depth; i++) bytes += _frames[i].Capacity;
            return bytes;
        }
    }

    public Requests this[int entity] => new(_requests, Checked(entity), -1);

    int Checked(int entity)
    {
        if ((uint)entity >= (uint)_view.Entities) Outside(entity);
        return entity;
    }

    [DoesNotReturn]
    void Outside(int entity) => throw (_view.Entities == 0
        ? (Exception)new ObjectDisposedException(nameof(OnDemandTable<TRow>))
        : new ArgumentOutOfRangeException(nameof(entity), $"Entity {entity} is outside the table, which holds {_view.Entities}."));

    Head* At(int entity) => _view.At(entity);

    static Playback* Inline(Head* head) => (Playback*)(head + 1);

    public OnDemandReader<TRow, T> Reader<T>() where T : unmanaged
    {
        Checked(0);
        return new(in _view, Columns<T>(out var offset), offset);
    }

    public T Read<T>(int entity) where T : unmanaged => ReadAt<T>(Checked(entity), Now, true);

    public T Read<T>(int entity, int ahead) where T : unmanaged
    {
        Checked(entity);
        if (ahead < 0 || ahead > int.MaxValue - Now) throw new ArgumentOutOfRangeException(nameof(ahead));
        if (ahead == 0) return Read<T>(entity);
        if (_plan.Epoch != _world.PlaybackEpoch) throw new InvalidOperationException("The library was reloaded; call Tick before reading ahead.");
        var head = At(entity);
        var due = DueOf(entity, head);
        return due == 0 || due > Now - head->Anchor + ahead ? ReadAt<T>(entity, Now + ahead, false) : Foresee<T>(entity, Now + ahead);
    }

    public void Read<T>(ReadOnlySpan<int> entities, Span<T> values) where T : unmanaged
    {
        if (values.Length < entities.Length) throw new ArgumentException("The values are shorter than the entities.", nameof(values));
        for (var i = 0; i < entities.Length; i++)
        {
#if NET
            if (i + 8 < entities.Length && Sse.IsSupported)
            {
                var next = (byte*)At(entities[i + 8]);
                for (var line = 0; line < _view.Stride; line += 64) Sse.Prefetch0(next + line);
                Sse.Prefetch0(next + _view.Stride - 1);
            }
#endif
            values[i] = Read<T>(entities[i]);
        }
    }

    [MethodImpl(AggressiveInlining)]
    T ReadAt<T>(int entity, int until, bool keep) where T : unmanaged => _view.Read<TRow, T>(entity, until, Columns<T>(out var offset), offset, keep);

    [MethodImpl(AggressiveInlining)]
    static ulong Columns<T>(out int offset) where T : unmanaged
    {
        var columns = default(TRow).Column<T>(out offset);
        return columns != 0 ? columns : throw new ArgumentException($"{typeof(TRow).Name} holds no {typeof(T).Name}.");
    }

    public void Write<T>(int entity, in T value) where T : unmanaged
    {
        Columns<T>(out var offset);
        var head = At(Checked(entity));
        if (_depth != 0 && !(head->Written && head->Anchor == Now)) Save(entity, head);
        Settle(entity, head, Now);
        head->Written = true;
        *(T*)((byte*)_view.RowOf<TRow>(head) + offset) = value;
        Forget(entity);
    }

    public int CountOf(int entity) => Slots(entity, default);

    public int Slots(int entity, Span<Playback> into)
    {
        var head = At(Checked(entity));
        var found = 0;
        for (var i = 0; i < head->Count; i++)
        {
            if (!Playing(entity, head, i, out var slot)) continue;
            if (found < into.Length) into[found] = slot;
            found++;
        }
        return found;
    }

    public bool IsPlaying(int entity, ushort timeline)
    {
        var head = At(Checked(entity));
        for (var i = 0; i < head->Count; i++) if (Playing(entity, head, i, out var slot) && slot.Timeline == timeline) return true;
        return false;
    }

    bool Playing(int entity, Head* head, int i, out Playback slot)
    {
        slot = SlotsOf(head)[i];
        var history = HistoryOf(ref _side, entity, i);
        if (Now != head->Anchor) _plan.Motion.Settle(ref slot, Now - head->Anchor, KeepHandovers ? &history : null);
        return PlaybackRules.IsLive(in slot);
    }

    static MotionHistory HistoryOf(ref SparseRows<Side> side, int entity, int slot) => side.Get(Key(entity, slot)).History;

    void Settle(int entity, Head* head, int until)
    {
        var ticks = until - head->Anchor;
        if (ticks == 0) return;
        var slots = SlotsOf(head);
        *_view.RowOf<TRow>(head) = _view.Read<TRow, TRow>(entity, until, ulong.MaxValue, 0, false);
        for (var i = 0; i < head->Count; i++)
        {
            var side = (slots[i].Flags & HasSideState) != 0 || KeepHandovers && slots[i].Timeline != 0 && _plan.Motion.Facts[slots[i].Timeline - 1].Next != 0;
            var history = side ? HistoryOf(ref _side, entity, i) : default;
            _plan.Motion.Settle(ref slots[i], ticks, KeepHandovers ? &history : null);
            if (side) SetHistory(entity, i, ref slots[i], in history);
        }
        head->Anchor = until;
        Trim(head);
    }

    void Remember()
    {
        AlignedFree(_view.Memos);
        _view = _plan.View with { Records = _view.Records, Stride = _view.Stride, Entities = _view.Entities, Now = Now };
        if (_view.MemoBytes != 0) _view.Memos = (byte*)Zeroed((nuint)_view.Entities * (nuint)_view.MemoBytes);
    }

    void Forget(int entity)
    {
        if (_view.Memos != null) new Span<byte>(_view.MemoOf(entity), _view.MemoBytes).Clear();
    }

    void SetHistory(int entity, int slot, ref Playback playback, in MotionHistory history)
    {
        var key = Key(entity, slot);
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
        AlignedFree(spill);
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
        Checked(0);
        if (Now == int.MaxValue) throw new InvalidOperationException("This table has done 2,147,483,647 ticks, the most it can count. Make a new one and Write each entity's values to it.");
        Sync();
        Validate();
        var sent = _requests->Count;
        if (sent != 0 || _due.Ready(Now)) Change();
        RequestQueue.Trim(_requests, sent);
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
        RequestQueue.Clear(_requests);
    }

    void Validate()
    {
        for (var i = 0; i < _requests->Count; i++)
        {
            var record = _requests->Item(i);
            if ((uint)record.Entity >= (uint)_view.Entities)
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
        Step(head, ref sink, _view.RowOf<TRow>(head));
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
                var wait = DueOf((int)(uint)item, other);
                if (wait == 0 || other->Anchor + wait - 1 != (int)(item >> 32)) continue;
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
        var bytes = _view.Stride + spill + sides * ((sizeof(Side) + 7) & ~7);
        frame.Reserve(bytes + sizeof(Saved));
        var at = frame.Items + frame.Used;
        Copy((byte*)head, at, _view.Stride);
        at += _view.Stride;
        Copy((byte*)slots, at, spill);
        at += spill;
        for (var i = 0; sides != 0 && i < head->Count; i++)
        {
            if ((slots[i].Flags & HasSideState) == 0) continue;
            *(Side*)at = _side.Get(Key(entity, i));
            at += (sizeof(Side) + 7) & ~7;
        }
        *(Saved*)at = new() { Entity = entity, Bytes = bytes };
        frame.Used += bytes + sizeof(Saved);
    }

    public void Rewind(int tick)
    {
        Checked(0);
        if (_depth == 0 || tick > Now || tick < Now - _kept) throw new ArgumentOutOfRangeException(nameof(tick), $"Tick {tick} can't be reached from tick {Now}: this table can go back {Math.Max(_kept, 0)} ticks now and keeps up to {_depth}. Pass a larger rewindTicks to keep more.");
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
            if ((slots[i].Flags & HasSideState) != 0) _side.Remove(Key(entity, i));
        if (head->Spill != 0) Release(slots, head->Spill);
        Copy(from, (byte*)head, _view.Stride);
        from += _view.Stride;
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
            _side.Set(Key(entity, i), *(Side*)from);
            from += (sizeof(Side) + 7) & ~7;
        }
        Expect(entity, head);
    }

    void Sync()
    {
        if (_plan.Epoch == _world.PlaybackEpoch) return;
        var plan = new Plan<TRow>(_world, KeepHandovers);
        Span<Playback> playing = stackalloc Playback[PlaybackTable.MaxSlots];
        for (var entity = 0; entity < _view.Entities; entity++)
            for (var i = Slots(entity, playing) - 1; i >= 0; i--)
            {
                if (playing[i].Timeline <= plan.Motion.Timelines) continue;
                plan.Dispose();
                throw new ArgumentException($"Entity {entity} plays timeline {playing[i].Timeline}, which the reloaded library doesn't hold. Stop it before the reload.");
            }
        _kept = -1;
        for (var i = 0; i <= _depth; i++) _frames[i].Used = 0;
        try
        {
            for (var entity = 0; entity < _view.Entities; entity++)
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
        for (var entity = 0; entity < _view.Entities; entity++)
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
        for (var entity = 0; entity < _view.Entities; entity++) Expect(entity, At(entity));
    }

    [MethodImpl(NoInlining)]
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
            return sandbox.ReadAt<T>(0, until, false);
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
        _slots = from._slots;
        _view.Records = (byte*)Zeroed((nuint)from._view.Stride);
    }

    void Adopt(OnDemandTable<TRow> from, int entity)
    {
        var source = from.At(entity);
        var head = At(0);
        for (var i = 0; i < head->Count; i++) _side.Remove(Key(0, i));
        if (head->Spill != 0) Release(SlotsOf(head), head->Spill);
        _due.Renew(0);
        _plan = from._plan;
        _view = from._view with { Records = _view.Records, Memos = null, Entities = 1 };
        Copy((byte*)source, (byte*)head, _view.Stride);
        if (head->Spill != 0)
        {
            var spill = Spill(head->Spill);
            Copy(SlotsOf(source), spill, head->Count);
            *(Playback**)(head + 1) = spill;
        }
        for (var i = 0; i < head->Count; i++)
            if ((SlotsOf(head)[i].Flags & HasSideState) != 0) _side.Set(Key(0, i), from._side.Get(Key(entity, i)));
    }

    void Free()
    {
        _spare?.Free();
        for (var entity = 0; _spills != 0 && entity < _view.Entities; entity++)
            if (At(entity)->Spill != 0) Release(SlotsOf(At(entity)), At(entity)->Spill);
        AlignedFree(_view.Records);
        AlignedFree(_view.Memos);
        _side.Dispose();
        _tape.Free();
        _due.Free();
    }

    public void Dispose()
    {
        if (_view.Entities == 0) return;
        Free();
        _view.Entities = 0;
        RequestQueue.Free(_requests);
        for (var i = 0; i <= _depth; i++) AlignedFree(_frames[i].Items);
        AlignedFree(_frames);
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

        public readonly uint InstanceKeyOf(int slot) => Table._side.Get(Key(Entity, slot)).Key;

        public readonly void SetInstanceKey(int slot, uint key)
        {
            var at = Key(Entity, slot);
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
        public readonly void ClearSlot(int row, int slot) => Table._side.Remove(Key(Entity, slot));
    }
}
