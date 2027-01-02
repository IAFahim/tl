#if NET
using System.Runtime.Intrinsics;
#endif
using Op = Tl.RequestOp;
using static Tl.PlaybackFlags;

using static Tl.KindStore;

namespace Tl;

[Flags]
public enum PlaybackFlags : byte
{
    None = 0,
    Reverse = 1 << 0,
    Paused = 1 << 1,
    StartPending = 1 << 2,
    Ended = 1 << 3,
    Stopping = 1 << 4,
    HasSideState = 1 << 5,
    Began = 1 << 6,
    ReenterPending = 1 << 7,
}

[StructLayout(LayoutKind.Sequential, Size = Bytes)]
public struct Playback
{
    public ushort Timeline, Tick;
    public byte Channel;
    public PlaybackFlags Flags;
    public byte Rate, Phase;
    internal const int Bytes = 8;
}

public readonly struct EntityRef(int index, int version)
{
    public readonly int Index = index;
    public readonly int Version = version;
}

public readonly unsafe struct PlaybackView
{
    internal PlaybackView(Playback* slots, int* counts, ulong* spilled, Playback* blocks, int entities, int slotsPerEntity, ulong* dense = null, ushort clock = 0, ushort lag = 0, bool lagForward = true)
    {
        Slots = slots;
        Counts = counts;
        Spilled = spilled;
        Blocks = blocks;
        EntityCount = entities;
        SlotsPerEntity = slotsPerEntity;
        Dense = dense;
        Origins = BlockOrigins = null;
        Clock = clock;
        _lag = lag;
        _reverse = SlotWord.WorldReverse(lagForward);
    }

    public readonly Playback* Slots;
    public readonly int* Counts;
    public readonly ulong* Spilled;
    public readonly Playback* Blocks;
    public readonly int EntityCount, SlotsPerEntity;
    public readonly ulong* Dense;
    public readonly ushort* Origins, BlockOrigins;
    public readonly ushort Clock;
    readonly int _lag;
    readonly ulong _reverse;

    public int SlotCountOf(int entity) => Counts[entity];

    [MethodImpl(Inline)]
    public bool IsDense(int entity) => Dense != null && (Dense[entity >> 6] >> (entity & 63) & 1) != 0;

    [MethodImpl(Inline)]
    public Playback* RunOf(int entity)
        => (Spilled[entity >> 6] & (1ul << (entity & 63))) == 0
            ? Slots + (nuint)entity * (nuint)SlotsPerEntity
            : Blocks + *(int*)(Slots + (nuint)entity * (nuint)SlotsPerEntity);

    [MethodImpl(Inline)]
    public Playback* SlotOf(int entity, int slot) => RunOf(entity) + slot;

    [MethodImpl(Inline)]
    public ushort TickOf(Playback* slot)
    {
        var word = *(ulong*)slot;
        return (ushort)(slot->Tick + ((uint)(SlotWord.MovesForward(word, _reverse) ? _lag : -_lag) & (uint)SlotWord.PlainMask(word)));
    }
}

public sealed unsafe class PlaybackTable : IDisposable
{
    Playback* _slots;
    readonly int* _counts;
    readonly int _entities, _slotsPerEntity;
    readonly ulong* _spilled;
    readonly int _spilledWords;
    Playback* _blocks;
    int _blocksCapacity, _blocksUsed;
    readonly int[] _freeHeads;
    readonly ulong* _playing;
    readonly int _playingWords;
    KindStore? _kinds;
    readonly RequestQueue* _requests;
    readonly ClosingList* _closing;
    bool _disposed, _handovers;
    internal ulong LibraryEpoch;
    public ParamRows Params;
    internal readonly ushort* Next;
    readonly ushort* _due;
    ushort* _blockDue;
    int _limit;
    internal TimelineWorld? Library;
    SparseRows<MotionHistory> _history;
    SparseRows<uint> _keys;
    internal ushort Clock;
    internal bool Forward = true, Frozen, Back;
    ulong* _dense;
    internal ushort DenseClock;
    internal int Time, Steps;
    internal ulong* Stirred;
    internal bool Settled, Viewed;
    int _wait = -1, _back = 32, _seen, _total;
    internal int Landed;
    internal bool Resting => _wait >= 0;

    public PlaybackTable(int entityCapacity, int slotsPerEntity = 4) : this(entityCapacity, slotsPerEntity, 0)
    {
    }

    public PlaybackTable(int entityCapacity, int slotsPerEntity, int horizonLimit)
    {
        if (entityCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(entityCapacity));
        if (slotsPerEntity <= 0 || slotsPerEntity > MaxSlots) throw new ArgumentOutOfRangeException(nameof(slotsPerEntity));
        if ((uint)horizonLimit > Horizon.Max) throw new ArgumentOutOfRangeException(nameof(horizonLimit));
        if (horizonLimit != 0 && !BitConverter.IsLittleEndian) throw new PlatformNotSupportedException("Glide requires little-endian playback storage.");
        _entities = entityCapacity;
        _slotsPerEntity = slotsPerEntity;
        _slots = (Playback*)Zeroed((nuint)entityCapacity * (nuint)slotsPerEntity * (nuint)Playback.Bytes);
        _counts = Zeroed<int>(entityCapacity);
        _spilledWords = (entityCapacity + 63) >> 6;
        _spilled = Zeroed<ulong>(_spilledWords);
        _freeHeads = new int[9];
        for (var i = 0; i < _freeHeads.Length; i++) _freeHeads[i] = -1;
        _playingWords = (entityCapacity + 63) >> 6;
        _playing = Zeroed<ulong>(_playingWords);
        _requests = RequestQueue.Create();
        _closing = ClosingList.Create();
        if (horizonLimit != 0)
        {
            try
            {
                Next = (ushort*)Zeroed((nuint)entityCapacity * (nuint)(slotsPerEntity + 1) * 2u);
                _due = Next + entityCapacity;
                _limit = horizonLimit;
            }
            catch { Dispose(); throw; }
        }
    }

    public const int MaxSlots = 256;

    public int EntityCapacity => _entities;
    public KindStore? Kinds => _kinds;
    public long DroppedStarts { get; private set; }
    internal void DropStart() => DroppedStarts++;
    public ulong* Playing { get { Escape(); return _playing; } }
    internal ulong* PlayingBits => _playing;
    public int PlayingWords => _playingWords;

    internal void SetPlaying(int entity, bool value) => SetBit(_playing, entity, value);

    internal void AttachKinds(KindStore? kinds)
    {
        if (kinds != null && _kinds != null) throw new InvalidOperationException("A KindStore is already attached to this PlaybackTable.");
        Thaw();
        for (var e = 0; kinds == null && e < _entities; e++) Count(e);
        _kinds = kinds;
    }

    public int SlotsPerEntity => _slotsPerEntity;
    public PlaybackView View
    {
        get
        {
            Alive.Escape();
            _kinds?.Pay();
            SettleAll();
            Viewed = true;
            return RawView;
        }
    }
    public PlaybackView SystemView => RawView;
    public ulong* SystemPlaying { get { SettleAll(); return _playing; } }
    internal PlaybackView RawView => new(_slots, _counts, _spilled, _blocks, _entities, _slotsPerEntity, _dense, DenseClock, Frozen ? Clock : (ushort)0, Forward);
    internal bool IsDense(int entity) => _dense != null && (_dense[entity >> 6] >> (entity & 63) & 1) != 0;

    internal ulong* EnsureDense() => _dense == null ? _dense = Zeroed<ulong>(_playingWords) : _dense;

    public void Settle(int entity)
    {
        if (IsDense(entity)) _kinds!.Settle(entity);
    }

    internal void SettleAll()
    {
        if (_dense == null || Settled || _kinds == null) return;
        for (var w = 0; w < _playingWords; w++)
            for (var bits = _dense[w]; bits != 0; bits &= bits - 1) _kinds.Settle((w << 6) + Tz(bits));
        Settled = true;
    }
    public int HorizonLimit => _limit;

    public bool KeepHandovers
    {
        get => _handovers;
        set
        {
            for (var e = 0; _handovers && !value && e < _entities; e++)
                for (var i = 0; i < _counts[e]; i++)
                    if ((SlotsOf(e)[i].Flags & HasSideState) != 0) SetHistory(e, i, default);
            _handovers = value;
        }
    }

    ushort* InlineDue(int entity) => _due + (nuint)entity * (nuint)_slotsPerEntity;
    internal ushort* DueOf(int entity) => IsSpilled(entity) ? _blockDue + *(int*)InlineRun(entity) : InlineDue(entity);

    void Escape() { Thaw(); _limit = 0; }

    ulong Occupied(int first)
    {
        var n = Math.Min(64, _entities - first);
#if NET
        if (Vector256.IsHardwareAccelerated && n == 64)
        {
            var counts = _counts + first;
            uint Bits(int at) => Vector256.GreaterThan(Vector256.Load(counts + at), Vector256<int>.Zero).ExtractMostSignificantBits();
            var low = Bits(0) | Bits(8) << 8 | Bits(16) << 16 | Bits(24) << 24;
            var high = Bits(32) | Bits(40) << 8 | Bits(48) << 16 | Bits(56) << 24;
            return low | (ulong)high << 32;
        }
#endif
        ulong rows = 0;
        for (var i = 0; i < n; i++) if (_counts[first + i] != 0) rows |= 1ul << i;
        return rows;
    }

    internal void Unview(bool forward)
    {
        if (!Viewed) return;
        for (var w = 0; w < _playingWords; w++)
        {
            var sleeping = ~_playing[w];
            if (sleeping == 0) continue;
            var first = w << 6;
            for (var rows = sleeping & Occupied(first); rows != 0; rows &= rows - 1)
            {
                var entity = first + Tz(rows);
                var slots = SlotsOf(entity);
                for (var i = 0; i < _counts[entity]; i++)
                    if (slots[i].Timeline != 0 && PlaybackRules.Moves(slots[i].Flags, forward))
                    {
                        SetPlaying(entity, true);
                        break;
                    }
            }
        }
        if (Stirred != null) Flood(Stirred, ulong.MaxValue, PlayingWords);
        Viewed = false;
    }

    internal void Edit(int entity)
    {
        if (Stirred != null) Stirred[entity >> 6] |= 1ul << entity;
        _kinds?.Touch(entity);
        if (Frozen) LazyTicks.Shift(SlotsOf(entity), _counts[entity], Clock, Forward);
    }

    internal void Seal(int entity)
    {
        if (!Frozen) return;
        var view = Library!._view;
        var slots = SlotsOf(entity);
        var due = DueOf(entity);
        for (var i = 0; i < _counts[entity]; i++) due[i] = LazyTicks.Settle(slots + i, view.Timelines, view.TimelineCount, Clock, Forward);
        Next[entity] = (ushort)(Clock + 1);
    }

    internal void Thaw(int entity = -1, int slot = 0)
    {
        if (!Frozen) return;
        Frozen = false;
        for (var e = 0; e < _entities; e++)
        {
            var slots = SlotsOf(e);
            var count = _counts[e];
            if (e != entity) LazyTicks.Shift(slots, count, e < entity ? Clock + 1 : Clock, Forward);
            else
            {
                LazyTicks.Shift(slots, slot, Clock + 1, Forward);
                LazyTicks.Shift(slots + slot + 1, count - slot - 1, Clock, Forward);
            }
        }
    }

    internal bool Lazy(bool allowed, bool forward)
    {
        if (_limit == 0 || !allowed || _wait >= 0 && _wait-- > 0) { Thaw(); return false; }
        if (Forward != forward) Thaw();
        Forward = forward;
        if (Frozen) return true;
        Frozen = true;
        Landed = _total = 0;
        _seen = -8;
        for (var e = 0; e < _entities; e++) { Seal(e); _total += _counts[e]; }
        return true;
    }

    internal void Judge()
    {
        if (++_seen <= 0) Landed = 0;
        if (_seen < 16) return;
        if (Landed > _total && _total >= 64) { Thaw(); _wait = _back; _back = Math.Min(_back * 2, 4096); }
        else _back = 32;
        _seen = Landed = 0;
    }

    public RequestQueue* Pending => _requests;
    public RequestQueue* Consumer => _requests;
    public ClosingList* Closing => _closing;

    internal PlaybackTable Alive => _disposed ? throw new ObjectDisposedException(nameof(PlaybackTable)) : this;

    public int CountOf(int entity)
    {
        var slots = new Slots(Alive, entity);
        return PlaybackRules.CountOf(ref slots);
    }

    public int SlotCountOf(int entity) => Alive._counts[entity];

    public uint InstanceKeyOf(int entity, int slot) => _disposed ? DisposedKey() : KeyOf(entity, slot);

    static uint DisposedKey() => throw new ObjectDisposedException(nameof(PlaybackTable));

    internal uint KeyOf(int entity, int slot) => (uint)entity < (uint)_entities && (uint)slot < MaxSlots ? _keys.Get(SparseRows.Key(entity, slot)) : 0;

    internal void SetKey(int entity, int slot, uint key)
    {
        var at = SparseRows.Key(entity, slot);
        if (key == 0) _keys.Remove(at);
        else _keys.Set(at, key);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void ClearSlot(int entity, int slot)
    {
        var at = SparseRows.Key(entity, slot);
        _keys.Remove(at);
        _history.Remove(at);
    }

    internal MotionHistory HistoryOf(int entity, int slot)
    {
        var history = _history.Get(SparseRows.Key(entity, slot));
        if (!history.Empty && history.Generation != HistoryGeneration) return default;
        return history.Runs ? history.At(Time) : history;
    }

    internal bool Runs(int entity, int slot, int by)
    {
        var key = SparseRows.Key(entity, slot);
        var at = SlotsOf(entity)[slot];
        if (((byte)(at.Flags & ~(PlaybackFlags.Reverse | HasSideState)) | at.Rate) != 0) return false;
        var history = _history.Seek(key);
        if (history == null || history->Empty || history->Generation != HistoryGeneration) return false;
        var duration = (int)Library!._view.Timelines[at.Timeline - 1].Duration;
        return (at.Flags & PlaybackFlags.Reverse) != 0 ? history->Run(Time + by + at.Tick, -duration, Time) : history->Run(Time + by - at.Tick, duration, Time);
    }

    internal void Count(int entity)
    {
        for (var i = 0; i < _counts[entity]; i++)
            if ((SlotsOf(entity)[i].Flags & HasSideState) != 0 && Running(entity, i)) SetHistory(entity, i, HistoryOf(entity, i));
    }

    internal bool Running(int entity, int slot)
    {
        var history = _history.Seek(SparseRows.Key(entity, slot));
        return history != null && history->Runs;
    }

    uint HistoryGeneration => (uint)LibraryEpoch;

    internal void SetHistory(int entity, int slot, MotionHistory history)
    {
        var key = SparseRows.Key(entity, slot);
        ref var flags = ref SlotsOf(entity)[slot].Flags;
        if (!history.Empty)
        {
            history.Generation = HistoryGeneration;
            _history.Set(key, history);
            flags |= HasSideState;
        }
        else
        {
            _history.Remove(key);
            if (_keys.Get(key) == 0) flags &= ~HasSideState;
        }
    }

    internal bool IsSpilled(int entity) => (_spilled[entity >> 6] & (1ul << (entity & 63))) != 0;

    internal int RunCapacity(int entity)
    {
        var inline = InlineRun(entity);
        return IsSpilled(entity) ? *(int*)((byte*)inline + 4) : _slotsPerEntity;
    }

    internal long NativeBytes =>
        (long)_entities * _slotsPerEntity * Playback.Bytes
        + (long)_entities * 4
        + (long)_spilledWords * 8
        + (long)_blocksCapacity * Playback.Bytes
        + (Next == null ? 0 : ((long)_entities * (_slotsPerEntity + 1) + _blocksCapacity) * 2);
    public bool IsPlaying(int entity, ushort timeline)
    {
        var slots = new Slots(Alive, entity);
        return PlaybackRules.IsPlaying(ref slots, timeline);
    }

    Playback* InlineRun(int entity) => _slots + (nuint)entity * (nuint)_slotsPerEntity;

    static int NextPow2(int needed)
    {
        var size = 2;
        while (size < needed) size <<= 1;
        return size;
    }

    static int SizeIndex(int size)
    {
        var index = 0;
        for (; size > 1; size >>= 1) index++;
        return index;
    }

    int AllocBlock(int size)
    {
        var index = SizeIndex(size);
        var head = _freeHeads[index];
        if (head >= 0)
        {
            _freeHeads[index] = *(int*)(_blocks + (nuint)head);
            NativeMemory.Clear(_blocks + (nuint)head, (nuint)size * Playback.Bytes);
            return head;
        }
        Reserve(_blocksUsed + size);
        var offset = _blocksUsed;
        _blocksUsed += size;
        NativeMemory.Clear(_blocks + (nuint)offset, (nuint)size * Playback.Bytes);
        return offset;
    }

    void Reserve(int needed)
    {
        if (needed <= _blocksCapacity) return;
        var capacity = Math.Max(Math.Max(256, _blocksCapacity * 2), needed);
        var blocks = Zeroed<Playback>(capacity);
        ushort* due = null;
        try
        {
            if (Next != null) due = Zeroed<ushort>(capacity);
        }
        catch
        {
            NativeMemory.AlignedFree(blocks);
            throw;
        }
        Copy(_blocks, blocks, _blocksUsed);
        if (due != null) Copy(_blockDue, due, _blocksUsed);
        Free4(_blocks, _blockDue);
        _blocks = blocks;
        _blockDue = due;
        _blocksCapacity = capacity;
    }

    void FreeBlock(int offset, int capacity)
    {
        var index = SizeIndex(capacity);
        *(int*)(_blocks + (nuint)offset) = _freeHeads[index];
        _freeHeads[index] = offset;
    }

    void Unspill(int entity, Playback* inline, int count = -1)
    {
        var offset = *(int*)inline;
        var capacity = *(int*)((byte*)inline + 4);
        if (count < 0) count = _counts[entity];
        Copy(_blocks + (nuint)offset, inline, count);
        if (_blockDue != null) Copy(_blockDue + (nuint)offset, InlineDue(entity), count);
        SetBit(_spilled, entity, false);
        FreeBlock(offset, capacity);
    }

    internal Playback* Reserve(int entity, int length)
    {
        var inline = InlineRun(entity);
        var count = _counts[entity];
        var spilled = IsSpilled(entity);
        if (length <= _slotsPerEntity)
        {
            if (spilled) Unspill(entity, inline, count);
            return inline;
        }
        var size = NextPow2(length);
        var oldOffset = spilled ? *(int*)inline : -1;
        var oldCapacity = spilled ? *(int*)((byte*)inline + 4) : 0;
        if (oldCapacity >= size) return _blocks + oldOffset;
        var offset = AllocBlock(size);
        var source = spilled ? _blocks + oldOffset : inline;
        Copy(source, _blocks + offset, count);
        if (spilled) FreeBlock(oldOffset, oldCapacity);
        else SetBit(_spilled, entity, true);
        *(int*)inline = offset;
        *(int*)((byte*)inline + 4) = size;
        return _blocks + offset;
    }

    internal void CloseSlot(int entity, int slot, bool forward)
    {
        var slots = SlotsOf(entity);
        ClosingList.Add(_closing, entity, slot, in slots[slot]);
        if (_kinds == null) RemoveSlot(entity, slot);
        else _kinds.Close(entity, slot, ref slots[slot], forward);
    }

    internal void ResetEntity(int entity)
    {
        _kinds?.ResetEntity(entity);
        var slots = SlotsOf(entity);
        for (var i = 0; i < _counts[entity]; i++) if ((slots[i].Flags & HasSideState) != 0) ClearSlot(entity, i);
        Flood(slots, default, _counts[entity]);
        _counts[entity] = 0;
        if (IsSpilled(entity)) Unspill(entity, InlineRun(entity));
        Flood(InlineRun(entity), default, _slotsPerEntity);
        SetPlaying(entity, false);
    }

    internal void RemoveSlot(int entity, int slot)
    {
        var slots = SlotsOf(entity);
        if ((slots[slot].Flags & HasSideState) != 0) ClearSlot(entity, slot);
        slots[slot] = default;
        var count = _counts[entity];
        while (count > 0 && slots[count - 1].Timeline == 0) count--;
        _counts[entity] = count;
        if (count <= _slotsPerEntity && IsSpilled(entity)) Unspill(entity, InlineRun(entity));
    }

    internal Playback* SlotsOf(int entity)
    {
        var inline = InlineRun(entity);
        return IsSpilled(entity) ? _blocks + *(int*)inline : inline;
    }

    internal int* Counts => _counts;

    public int TickOf(int entity, ushort timeline)
    {
        Alive.Settle(entity);
        var slots = new Slots(this, entity);
        var at = PlaybackRules.Find(ref slots, timeline);
        if (at < 0) return -1;
        var found = slots[at];
        if (Frozen) LazyTicks.Shift(&found, 1, Clock, Forward);
        return found.Tick;
    }

    public bool Find(int entity, byte channel, out Playback playback)
    {
        Alive.Settle(entity);
        var slots = new Slots(this, entity);
        var found = PlaybackRules.Find(ref slots, channel, out playback);
        if (Frozen) fixed (Playback* at = &playback) LazyTicks.Shift(at, 1, Clock, Forward);
        return found;
    }

    internal struct Slots : IPlaybackSlots
    {
        readonly PlaybackTable _table;
        readonly int _entity;
        readonly bool _forward;
        Playback* _items;

        public Slots(PlaybackTable table, int entity, bool forward = true)
        {
            _table = table;
            _entity = entity;
            _forward = forward;
            _items = table.SlotsOf(entity);
        }

        public int Length
        {
            [MethodImpl(Inline)]
            get => _table._counts[_entity];
        }

        public ref Playback this[int index]
        {
            [MethodImpl(Inline)]
            get => ref _items[index];
        }

        public bool StartsPending => _table._kinds != null;
        public uint InstanceKeyOf(int slot) => _table.KeyOf(_entity, slot);
        public void SetInstanceKey(int slot, uint key)
        {
            if (key != 0 || HasSide(slot)) _table.SetKey(_entity, slot, key);
        }

        public MotionHistory HistoryOf(int slot) => _table.HistoryOf(_entity, slot);

        public void SetHistory(int slot, in MotionHistory history)
        {
            if (HasSide(slot) || !history.Empty) _table.SetHistory(_entity, slot, history);
        }

        bool HasSide(int slot) => (_items[slot].Flags & HasSideState) != 0;

        public bool TryAdd(in Playback playback)
        {
            var count = _table._counts[_entity];
            if (count == MaxSlots) return false;
            if (count >= _table.RunCapacity(_entity) || (_table.IsSpilled(_entity) && count <= _table._slotsPerEntity))
                _items = _table.Reserve(_entity, count + 1);
            _items[count] = playback;
            _table._counts[_entity] = count + 1;
            return true;
        }

        public bool Admit(ushort timeline)
        {
#if TL_CHECKED
            _table._kinds?.ValidateStart(_entity, timeline);
#else
            if (_table._kinds is { } kinds && !kinds.Reaches(_entity, timeline)) { _table.DropStart(); return false; }
#endif
            return true;
        }

        public void Close(int index)
        {
            _table.CloseSlot(_entity, index, _forward);
            _items = _table.SlotsOf(_entity);
        }

        public void Purge(int index) => _table._kinds?.Purge(_entity, index);
    }

    void Add(int entity, ushort timeline, ushort at, RequestOp op, uint key = 0) => RequestQueue.Add(Alive._requests, entity, -1, timeline, at, op, key);
    public void Start(int entity, ushort timeline, ushort at = 0) => Add(entity, timeline, at, Op.Start);
    public void Start(int entity, ushort timeline, ushort at, uint instanceKey) => Add(entity, timeline, at, Op.Start, instanceKey);
    public void StopInstance(int entity, uint instanceKey) => Add(entity, 0, 0, Op.StopInstance, instanceKey);
    public void Stop(int entity, ushort timeline) => Add(entity, timeline, 0, Op.Stop);
    public void StopChannel(int entity, byte channel) => Add(entity, channel, 0, Op.StopChannel);
    public void StopAll(int entity) => Add(entity, 0, 0, Op.StopAll);
    public void Pause(int entity, ushort timeline) => Add(entity, timeline, 0, Op.Pause);
    public void Resume(int entity, ushort timeline) => Add(entity, timeline, 0, Op.Resume);
    public void Seek(int entity, ushort timeline, ushort tick) => Add(entity, timeline, tick, Op.Seek);
    public void Reverse(int entity, ushort timeline, bool reverse) => Add(entity, timeline, reverse ? (ushort)1 : (ushort)0, Op.Reverse);
    public void PauseChannel(int entity, byte channel) => Add(entity, channel, 0, Op.PauseChannel);
    public void ResumeChannel(int entity, byte channel) => Add(entity, channel, 0, Op.ResumeChannel);
    public void SeekChannel(int entity, byte channel, ushort tick) => Add(entity, channel, tick, Op.SeekChannel);
    public void ReverseChannel(int entity, byte channel, bool reverse) => Add(entity, channel, reverse ? (ushort)1 : (ushort)0, Op.ReverseChannel);
    public void SetSpeed(int entity, ushort timeline, ushort sixteenths) => Add(entity, timeline, sixteenths, Op.Speed);
    public void SetChannelSpeed(int entity, byte channel, ushort sixteenths) => Add(entity, channel, sixteenths, Op.SpeedChannel);
    public void Reset(int entity) => Add(entity, 0, 0, Op.Reset);

    public void Save(PlaybackImage image) => Image(image, true);

    public void Restore(PlaybackImage image)
    {
        try
        {
            Image(image, false, true);
            Image(image, false);
        }
        finally { image?.ReleaseReservations(); }
    }

    void Image(PlaybackImage m, bool saving, bool reserving = false)
    {
        if (m is null) throw new ArgumentNullException(nameof(m));
        _ = Alive;
        m.Begin(saving, reserving);
        m.Same((uint)~_entities);
        m.Same(_slotsPerEntity);
        if (saving) _kinds?.Sync();
        var e = m.Of(LibraryEpoch);
        if (e != 0 && (e != LibraryEpoch || !saving && Library != null && Library.PlaybackEpoch != e)) PlaybackImage.Mismatch();
        m.Same(_kinds?.Shape ?? -1);
        _kinds?.MatchRows(m);
        if (saving)
        {
            Thaw();
            _kinds?.Seal();
        }
        else if (!reserving)
        {
            Frozen = false;
            if (_dense != null) Flood(_dense, default, _playingWords);
            if (Stirred != null) Flood(Stirred, ~0ul, _playingWords);
            _kinds?.Forget();
        }
        var back = m.Of(Back);
        if (m.Installing) Back = back;
        m.Io(_slots, (long)_entities * _slotsPerEntity * Playback.Bytes);
        m.Io(_counts, _entities * 4L);
        m.Io(_spilled, _spilledWords * 8L);
        m.Io(_playing, _playingWords * 8L);
        var used = m.Of(_blocksUsed);
        if (reserving) Reserve(used);
        m.Io(_blocks, (long)used * Playback.Bytes);
        fixed (int* heads = _freeHeads) m.Io(heads, _freeHeads.Length * 4L);
        if (m.Installing) _blocksUsed = used;
        m.Io(ref Clock);
        m.Io(ref DenseClock);
        var dropped = m.Of(DroppedStarts);
        if (m.Installing) DroppedStarts = dropped;
        m.Io(ref _wait);
        m.Io(ref _back);
        RequestQueue.Image(_requests, m);
        ClosingList.Image(_closing, m);
        _keys.Image(m);
        _history.Image(m);
        var time = Time - m.Of(Time);
        for (var i = 0; m.Installing && time != 0 && i < _history.Capacity; i++) _history.Items[i].Value.Shift(time);
        _kinds?.Image(m);
        m.End();
        if (!reserving) _kinds?.ImagePack(m);
        m.Close();
    }

    internal bool Face(bool forward)
    {
        if (Back != forward) return false;
        Thaw();
        Back = !forward;
        for (var w = 0; w < _playingWords; w++)
            for (var rows = _kinds == null ? ~0ul : ~_kinds.CalmRows(w); rows != 0; rows &= rows - 1)
            {
                var e = (w << 6) + Tz(rows);
                if (e >= _entities) break;
                if (_counts[e] != 0) Turn(e);
            }
        return true;
    }

    internal void Turn(int entity)
    {
        var slots = SlotsOf(entity);
        for (var i = 0; i < _counts[entity]; i++) PlaybackRules.Turn(ref slots[i], _kinds != null);
        if (Stirred != null) Stirred[entity >> 6] |= 1ul << entity;
    }

    internal void Move(int time, int steps)
    {
        DenseClock = (ushort)(DenseClock + time - Time);
        _kinds?.Turn(time - Time);
        (Time, Steps, Settled) = (time, steps, false);
    }

    internal void Rest(PlaybackImage m)
    {
        var dropped = m.Of(DroppedStarts);
        var back = m.Of(Back);
        if (m.Installing) (DroppedStarts, Back) = (dropped, back);
        RequestQueue.Image(_requests, m);
        ClosingList.Image(_closing, m);
        _kinds?.Rest(m);
    }

    public void Dispose()
    {
        if (_disposed) return;
        Library = null;
        _kinds?.Dispose();
        _disposed = true;
        RequestQueue.Free(_requests);
        ClosingList.Free(_closing);
        Free4(_playing, _slots, _counts, _spilled);
        Free4(Next, _blockDue, _dense, _blocks);
        NativeMemory.AlignedFree(Stirred);
        Stirred = null;
        _keys.Dispose();
        _history.Dispose();
        GC.SuppressFinalize(this);
    }
}
