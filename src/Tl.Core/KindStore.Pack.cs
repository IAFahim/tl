using System.ComponentModel;
using static Tl.PlaybackFlags;
using static Tl.KindPack;

namespace Tl;

public sealed unsafe partial class KindStore
{
    internal const MethodImplOptions Optimized = (MethodImplOptions)512, Inline = MethodImplOptions.AggressiveInlining;
    const EditorBrowsableState Hide = EditorBrowsableState.Never;
    internal bool DenseEnabled = true, PulseHitsEnabled = true, SpanValuesEnabled = true;
    internal int PackLimit = ushort.MaxValue + 1;
    internal ulong PackKinds = ulong.MaxValue;
    KindLanes* _shapes;
    ulong _laneKinds;
    KindBlocks _b = new() { FewRows = KindBlocks.Few, CrowdRows = KindBlocks.Crowd };
    ulong* _unpacked;
    ulong** _allowed;
    bool _mixing, _waited, _packs;
    int _packEpoch = -1, _valuesEpoch;
    static long _serials;
    ulong _packLive, _packOwed;
    int* _packFrom;
    ulong _packBound;
    bool _shared;

    internal ref KindBlocks Blocks => ref _b;
    internal long PackBytes => _b.Bytes + (_b.Pack == null ? 0 : _b.Pack->Bytes);
    internal long PackWork => _b.Pack == null ? 0 : _b.Pack->Work;
    internal int PackedEntities { get { var n = 0; for (var w = 0; _b.Packed != null && w < _players.PlayingWords; w++) n += Pop(_b.Packed[w]); return n; } }

    [EditorBrowsable(Hide)]
    public void AddLanes(int kind, KindLanes lanes, bool pulses)
    {
        if ((uint)kind >= (uint)_kindCount || (_laneKinds >> kind & 1) != 0) return;
        lock (_joinGate)
        {
            if ((_laneKinds >> kind & 1) != 0) return;
            if (_shapes == null) _shapes = Zeroed<KindLanes>(64);
            lanes.Pulses = pulses;
            _shapes[kind] = lanes;
            Volatile.Write(ref _laneKinds, _laneKinds | 1ul << kind);
            _valuesEpoch++;
        }
    }

    [EditorBrowsable(Hide)]
    public bool HasLanes(int kind) => (uint)kind >= 64 || (Volatile.Read(ref _laneKinds) >> kind & 1) != 0;

    [EditorBrowsable(Hide)]
    public bool IsPacking(int kind) => (uint)kind < 64 && (_packLive >> kind & 1) != 0;

    [EditorBrowsable(Hide)]
    public bool Splits(int kind) => !IsPacking(kind) || (Bound >> kind & 1) != 0;

    [EditorBrowsable(Hide)]
    public ulong* PackedOf(int kind)
    {
        if (kind < 0 ? _b.Packed != null : IsPacking(kind)) return _b.Packed;
        if (_unpacked == null)
            lock (_joinGate) _unpacked = _unpacked == null ? Zeroed<ulong>(_players.PlayingWords) : _unpacked;
        return _unpacked;
    }

    [EditorBrowsable(Hide)]
    public int PackRecord => (_packLive | _packLists) == 0 ? 0 : Math.Max(64, _b.Pack->Record);

    [EditorBrowsable(Hide)]
    public ulong PackLanes(ulong kinds)
    {
        var lanes = 0ul;
        for (kinds &= _packLive | _packLists; kinds != 0; kinds &= kinds - 1) lanes |= _b.Pack->Kind[Tz(kinds)].Lanes;
        return lanes == 0 ? 0 : _b.Share(lanes);
    }

    [EditorBrowsable(Hide)]
    [MethodImpl(Optimized)]
    public ulong PackRows(int kind, int word, byte* totals, ulong rows)
    {
        if (_shapes[kind].Pulses) rows = PulseRows(kind, word, rows);
        return rows == 0 ? 0 : _b.Pack->Has(kind, totals, rows);
    }

    [EditorBrowsable(Hide)]
    [MethodImpl(Optimized)]
    public void PackRead<T>(int kind, byte* totals, ulong rows, T* into) where T : unmanaged => _b.Pack->Read(kind, totals, rows, into);

    [EditorBrowsable(Hide)]
    [MethodImpl(Optimized)]
    public int* PackLane(int kind, byte* totals, int at, int* room) => _b.Pack->Lane(kind, totals, at, room);

    [EditorBrowsable(Hide)]
    public byte* PackTotals(int word, ulong lanes, byte* scratch) => _b.Totals(word, lanes, scratch);

    void ReleasePack()
    {
        for (var k = 0; _allowed != null && k < 64; k++) NativeMemory.AlignedFree(_allowed[k]);
        Free4(_allowed, _packFrom);
        KindPack.Free(_b.Pack);
        _b.Release(Here);
        _allowed = null;
        _packFrom = null;
        _packLive = _packLists = _packOwed = 0;
        _packEpoch = -1;
    }

    void ReleaseLanes()
    {
        Free4(_ears, _shapes, _unpacked);
        _ears = null;
        _earCount = 0;
        _shapes = null;
        _unpacked = null;
        _laneKinds = 0;
        _waited = false;
    }

    void BuildPack()
    {
        Unpack();
        ReleasePack();
        ulong kinds = 0, bound = Bound;
        for (var k = 0; k < _kindCount; k++)
        {
            if ((_laneKinds & PackKinds & 1ul << k) == 0 || (bound >> k & 1) != 0 && (_shapes[k].Pulses || _shapes[k].Alone) || !RowsAreEntities(k) || _feeding.Contains(_kindNames[k])) continue;
            if (_shapes[k].Pulses ? (_tablePulses >> k & 1) != 0 && _pulseValues[k].Data != null
                : (_shapes[k].Lists & KindLists.Cues) != 0 || (_lists != null ? _lists + 2 * k + (_shapes[k].Alone ? 1 : 0) : null) is var list && list != null && list->Data != null || _values[k].Data != null && _values[k].Part >= 0) kinds |= 1ul << k;
        }
        var words = _players.PlayingWords;
        _packBound = bound;
        _packEpoch = _valuesEpoch;
        _mixing = _b.Mixes;
        var build = new KindPackBuild(_t, _score, _shapes, _values, _pulseValues, _lists, _spanMeta, _mixing) { Ears = _ears, EarCount = _earCount, Routes = _routes, Bound = bound };
        var pack = build.Build(kinds, PackLimit);
        if (pack == null) return;
        pack->Serial = Interlocked.Increment(ref _serials);
        _b.Open(Here, pack, _players.EnsureDense(), words);
        _allowed = (ulong**)Zeroed(64 * (nuint)sizeof(nint));
        _packFrom = Zeroed<int>(64);
    }

    void Unpack()
    {
        for (var w = 0; _b.Packed != null && w < _players.PlayingWords; w++)
            for (var bits = _b.Packed[w]; bits != 0; bits &= bits - 1) Undense((w << 6) + Tz(bits));
    }

    internal void Seal()
    {
        Pay();
        _players.SettleAll();
    }

    internal void Forget()
    {
        if (_b.Packed == null) return;
        _packLive = _packLists = _packOwed = 0;
        for (var w = 0; w < _b.Words; w++) _b.Forget(w);
    }

    struct PackShape
    {
        internal ulong Packed, Finite, Near, Fixed;
        internal ushort Columns, Load;
    }

    internal void ImagePack(PlaybackImage m)
    {
        int words = _players.PlayingWords, stride = _b.Pack != null && _b.Pack->Wide ? 256 : 128;
        var serial = m.Of(_b.Packed == null ? 0 : _b.Pack->Serial);
        if (serial == 0) return;
        if (!m.Saving && (_b.Packed == null || _b.Pack->Serial != serial)) return;
        var clock = m.Of(_b.Pack->Clock);
        var turns = m.Of((_b.Pack->Backward ? 1 : 0) | (_b.Turned == _b.Step + 1 ? 2 : 0));
        var counts = m.Of(_b.Counts);
        if (m.Installing)
        {
            _b.Step++;
            if ((turns & 2) != 0) _b.Turned = _b.Step + 1;
            _b.Pack->Return(clock, (turns & 1) != 0);
        }
        for (var w = 0; w < words; w++)
        {
            var c = _b.Chunks + w;
            var d = _b.Sides + w;
            var rows = m.Of(new PackShape { Packed = _b.Packed[w], Finite = c->Finite, Near = c->Near, Fixed = d->Fixed, Columns = c->Columns, Load = c->Load });
            if (rows.Packed == 0) continue;
            if (m.Installing)
            {
                _b.Widen(Here, c, rows.Columns, true);
                (c->Dirty, c->Finite, c->Near, d->Fixed, c->Load) = (_b.Packed[w] = rows.Packed, rows.Finite, rows.Near, rows.Fixed, rows.Load);
            }
            m.Io(c->Due, 128 + rows.Columns * stride);
            var far = m.Installing ? _b.Packed[w] & _players.SystemView.Spilled[w] : 0;
            _b.Tries[w] |= far;
            for (; far != 0; far &= far - 1) _b.Leave(Here, (w << 6) + Tz(far));
        }
        if (!m.Installing) return;
        if (counts != _b.Counts)
        {
            _b.Unmark();
            for (var w = 0; w < words; w++) _b.Remark(Here, w);
        }
        _b.Pack->Spread();
    }

    internal void Settle(int entity)
    {
        if (!_players.Settled) _b.Settle(Here, entity);
    }

    internal void Undense(int entity)
    {
        Pay();
        Settle(entity);
        _b.Leave(Here, entity);
    }

    internal void Pay()
    {
        if (_packOwed != 0) Owe();
    }

    void Owe()
    {
        var owed = _packOwed;
        _packOwed = 0;
        if (_generation != _world.PlaybackEpoch) _t.Sec = _generation >= _world.ClipEpoch ? _world._view.Kinds : default;
        _packLive &= ~owed;
        _packLists &= ~owed;
        for (; owed != 0; owed &= owed - 1)
        {
            var kind = Tz(owed);
            KindPulseBuffer found = default, spelled = default;
            var slow = (_tickTablePulses >> kind & 1) == 0;
            for (var w = _packFrom[kind] >> 6; w < _players.PlayingWords; w++)
                for (var rows = _b.Packed[w] & (_allowed[kind] == null ? ~0ul : _allowed[kind][w]); rows != 0; rows &= rows - 1)
                {
                    var e = (w << 6) + Tz(rows);
                    if (e < _packFrom[kind]) continue;
                    Owe(kind, e, slow, ref found, ref spelled);
                }
            if (spelled.Count != 0) Spell(kind, in spelled);
            Merge(_pulseHits + kind, in found);
            spelled.Free();
            found.Free();
        }
    }

    void Owe(int kind, int entity, bool slow, ref KindPulseBuffer found, ref KindPulseBuffer spelled)
    {
        Settle(entity);
        var fired = stackalloc KindCrossing[_players.SlotCountOf(entity) + SamplesOf(entity)];
        var count = _b.Crossed(Here, entity, fired, out var cold);
        var values = PulsesOf(kind);
        for (var i = 0; i < count; i++)
        {
            ref var at = ref fired[i];
            var back = (at.Flags & Reverse) != 0 != _b.Pack->Backward;
            var cell = _t.PulseCell(at.Timeline - 1, at.Tick, back ? 1 : 0);
            if (cell < 0 || (_pulseMasks[cell] >> kind & 1) == 0) continue;
            if (_shapes[kind].Idles && values->Start[cell] == values->Start[cell + 1])
            {
                KindRules.ApplyEventsFiltered(in _t, ref _kindRows, entity, at.Slot, at.Timeline, at.Tick, back ? -1 : 1, at.Substep, 1ul << kind);
                continue;
            }
            if (cold || slow) spelled.Push(entity, cell, at.Slot, at.Substep);
            else found.Push(entity, cell, at.Slot);
        }
    }

    KindPulseValues* PulsesOf(int kind) => _shapes[kind].Pulses ? _pulseValues + kind : _lists + 2 * kind + 1;

    void Spell(int kind, in KindPulseBuffer hits)
    {
        var table = _tables[kind];
        var values = PulsesOf(kind);
        for (var i = 0; i < hits.Count;)
        {
            var row = hits.Items[i].Entity;
            var old = table->LengthOf(row);
            for (var first = i; i < hits.Count && hits.Items[i].Entity == hits.Items[first].Entity; i++)
            {
                var firing = Firing(null, hits.Items[i].Cell);
                for (var n = values->Start[hits.Items[i].Cell]; n < values->Start[hits.Items[i].Cell + 1]; n++)
                {
                    var entry = table->Append(row);
                    *entry = new() { Flags = KindEntryFlags.Pulse, Timeline = firing.Timeline, Slot = (byte)hits.Items[i].Slot, Step = (ushort)(values->Origin[n] >> 16), Feeder = (byte)values->Origin[n] };
                    table->SetProvenance(row, table->LengthOf(row) - 1, new KindProvenance(firing.Tick, firing.Direction, hits.Items[i].Substep));
                    if (table->Grouped) *(ushort*)((byte*)entry + KindEntry.Bytes) = (ushort)kind;
                }
            }
            int all = table->LengthOf(row), kept = table->DeferredOf(row), late = old - kept;
            for (var n = 0; n < late; n++) table->Append(row);
            for (var n = 0; n < late; n++) table->CopyEntry(row, kept + n, all + n);
            for (var n = kept; late != 0 && n < all; n++) table->CopyEntry(row, late + n, n);
            table->Keep(row, all);
        }
        _slowPulseMask |= 1ul << kind;
    }

    static void Merge(KindPulseBuffer* into, in KindPulseBuffer from)
    {
        into->Room(from.Count);
        int a = into->Count - 1, o = into->Count + from.Count;
        into->Count = o;
        for (var b = from.Count - 1; b >= 0; b--)
        {
            while (a >= 0 && into->Items[a].Entity > from.Items[b].Entity) into->Items[--o] = into->Items[a--];
            into->Items[--o] = from.Items[b];
        }
    }

    bool PackBegin()
    {
        if (!DenseEnabled || !PulseHitsEnabled || !SpanValuesEnabled || _players.EntityCapacity < _b.CrowdRows)
        {
            Unpack();
            _packLive = _packLists = 0;
            return false;
        }
        if (_shapes == null && !_waited)
        {
            _waited = true;
            return false;
        }
        if (_packEpoch != _valuesEpoch || _b.Mixes != _mixing || _packBound != Bound) BuildPack();
        return _b.Pack != null;
    }

    void PackPass(int step, int by, int words, TlWorkers? workers)
    {
        (_b.Still, _b.Clock, _b.Settled) = (_t, _players.DenseClock, _players.Settled);
        _b.Tls = _tls;
        _b.Playing = _players.PlayingBits;
        _b.Stirred = _players.Stirred;
        var crowd = 0;
        for (var w = 0; w < words; w++) crowd += Pop(_b.Playing[w]);
        _b.Fill(crowd);
        _b.Begin(Here, step, by);
        var p = _b.Pack;
        for (var m = p->Pulses; m != 0; m &= m - 1)
        {
            var k = Tz(m);
            _packFrom[k] = 0;
            var disabled = _tables[k]->Disabled != 0;
            if (!disabled && _allowed[k] == null) continue;
            if (_allowed[k] == null) _allowed[k] = Zeroed<ulong>(words);
            Copy(_tables[k]->Enabled, _allowed[k], words);
        }
        if (workers?.WorkerCount > 1 && words > 1)
        {
            var parts = Math.Min(workers.WorkerCount * 4, words);
            var ends = stackalloc int[parts];
            for (var i = 0; i < parts; i++) ends[i] = (int)((long)words * (i + 1) / parts);
            var state = stackalloc IntPtr[] { TlWorkers.Pin(this), (IntPtr)step };
            _shared = true;
            try
            {
                workers.Sweep(&Repack, state, ends, parts);
                p->Spread();
                workers.Sweep(&Refill, state, ends, parts);
            }
            finally
            {
                _shared = false;
                TlWorkers.Free(state[0]);
            }
        }
        else
        {
            _b.Repack(Here, step, 0, words);
            p->Spread();
            _b.Refill(Here, 0, words);
        }
        _b.Lead = 0;
    }

    static void Repack(void* state, int first, int end, int part)
    {
        var on = (KindStore)TlWorkers.Target(*(IntPtr*)state)!;
        on._b.Repack(on.Here, (int)((IntPtr*)state)[1], first, end);
    }

    static void Refill(void* state, int first, int end, int part)
    {
        var on = (KindStore)TlWorkers.Target(*(IntPtr*)state)!;
        on._b.Refill(on.Here, first, end);
    }

    readonly struct Host(KindStore store) : IPackHost
    {
        public Playback* SlotsOf(int row) => store._players.SlotsOf(row);
        public int CountOf(int row) => store._players.SlotCountOf(row);

        public bool Speaks(int row, ulong kinds)
        {
            if (!store._hasClosed || (store._closedEntity[row >> 6] >> row & 1) == 0) return false;
            for (kinds &= store._mask[row]; kinds != 0; kinds &= kinds - 1)
            {
                var at = store.RowOf(row, Tz(kinds));
                if (at >= 0 && store._tables[Tz(kinds)]->IsActive(at)) return true;
            }
            return false;
        }

        public bool Bounds(int row)
        {
            var h = store._players.Params.Header;
            return store._packBound != 0 && h != null && (uint)row < (uint)h->Count && h->Layouts[row] != 0;
        }

        public MotionHistory HistoryOf(int row, int slot)
        {
            using var held = store.Hold();
            return store._kindRows.HistoryOf(row, slot);
        }

        public void SetHistory(int row, int slot, in MotionHistory history)
        {
            using var held = store.Hold();
            store._players.SetHistory(row, slot, history);
        }

        public void ClearSlot(int row, int slot)
        {
            using var held = store.Hold();
            store._players.ClearSlot(row, slot);
        }

        public void Turn(int row) => store._players.Turn(row);

        public KindCrossing* Copies(int row, out int samples)
        {
            samples = 0;
            if (!store._sampled) return null;
            using var held = store.Hold();
            var found = store._crossings.Get((uint)row + 1);
            samples = found.Count;
            return samples == 0 ? null : found.Items;
        }

        public KindCrossing* ReserveCrossings(int row, ushort length)
        {
            using var held = store.Hold();
            return store.ReserveCrossings(row, length);
        }

        public void Sampled(int row, ushort samples)
        {
            using var held = store.Hold();
            store._kindRows.Sampled(row, samples);
        }

        public void* Take(nuint bytes) => NativeMemory.AlignedAlloc(bytes, 64);
        public void Give(void* block) => NativeMemory.AlignedFree(block);
    }

    Host Here => new(this);

    readonly ref struct Gate
    {
        readonly object _on;

        internal Gate(object on)
        {
            _on = on;
            if (on != null) Monitor.Enter(on);
        }

        public void Dispose()
        {
            if (_on != null) Monitor.Exit(_on);
        }
    }

    Gate Hold() => new(_shared ? _joinGate : null!);

    internal void Touch(int entity)
    {
        if (_players.Stirred != null) _players.Stirred[entity >> 6] |= 1ul << entity;
        if (_b.Packed == null) return;
        if ((_b.Packed[entity >> 6] >> entity & 1) != 0) Undense(entity);
        _b.Tries[entity >> 6] |= 1ul << entity;
    }

    internal void Compare()
    {
        for (var w = 0; _b.Packed != null && w < _players.PlayingWords; w++)
            for (var bits = _b.Packed[w] & ~_b.Sides[w].Fixed; bits != 0; bits &= bits - 1)
                if (_b.Moved(Here, (w << 6) + Tz(bits))) Touch((w << 6) + Tz(bits));
    }

    ulong Bound => _players.Params.Bound == 0 ? 0 : _boundKinds;

    void Tell(int entity, int step)
    {
        var fired = stackalloc KindCrossing[_players.SlotCountOf(entity) + SamplesOf(entity)];
        var count = _b.Crossed(Here, entity, fired, out var cold);
        for (var i = 0; i < count; i++)
        {
            ref var at = ref fired[i];
            var d = (at.Flags & Reverse) != 0 != step < 0 ? 1 : 0;
            if ((at.Flags & Began) != 0)
            {
                var begun = at.AsPlayback();
                KindRules.Boundary(in _t, ref _kindRows, entity, at.Slot, ref begun, 1 - 2 * d, at.Substep, false, ~_b.Pack->Pulses);
                continue;
            }
            var cell = _t.PulseCell(at.Timeline - 1, at.Tick, d);
            if (cell < 0) continue;
            var kinds = _pulseMasks[cell] & ~_b.Pack->Pulses;
            var fast = cold ? 0 : kinds & _t.FastPulseMask;
            for (var m = fast; m != 0; m &= m - 1)
                if (_tables[Tz(m)]->IsEnabled(entity)) _pulseHits[Tz(m)].Push(entity, cell, at.Slot);
            if ((kinds & ~fast) != 0) KindRules.ApplyEventsFiltered(in _t, ref _kindRows, entity, at.Slot, at.Timeline, at.Tick, 1 - 2 * d, at.Substep, kinds & ~fast);
        }
    }

    [EditorBrowsable(Hide)]
    public bool Deepens => _b.Deepens;

    [EditorBrowsable(Hide)]
    public byte* PackDeep(int word, int level, byte* scratch) => _b.Deep(word, level, scratch);

    [EditorBrowsable(Hide)]
    public ulong DeepRows(int word) => _b.Sides[word].Deep & _b.Packed[word];
}
