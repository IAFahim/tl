using System.ComponentModel;
using static Tl.PlaybackFlags;
using static Tl.KindPack;

namespace Tl;

public sealed unsafe partial class KindStore
{
    struct PackChunk
    {
        internal byte* Cells;
        internal ushort* Due;
        internal byte* Window;
        internal ulong Finite, Dirty, Near;
        internal int From, Kept;
        internal ushort Columns, Load;
        internal bool Live;
    }

    struct PackSide
    {
        internal byte* Below;
        internal ulong Deep, Fixed;
        internal int Depth, Room, Capacity;
    }

    internal const MethodImplOptions Optimized = (MethodImplOptions)512, Inline = MethodImplOptions.AggressiveInlining;
    const EditorBrowsableState Hide = EditorBrowsableState.Never;
    const int AheadLoad = 12, Burst = 16;
    internal static int Few = 16, Crowd = 64;
    internal int FewRows = Few, CrowdRows = Crowd;
    internal bool DenseEnabled = true, PulseHitsEnabled = true, SpanValuesEnabled = true;
    internal int PackLimit = ushort.MaxValue + 1;
    internal ulong PackKinds = ulong.MaxValue;
    KindLanes* _shapes;
    ulong _laneKinds;
    KindPack* _pack;
    PackChunk* _chunks;
    PackSide* _sides;
    ulong* _packed, _unpacked, _tries;
    ulong** _allowed;
    bool _mixes, _mixing, _deep, _waited, _packs, _crowded;
    int _packEpoch = -1, _valuesEpoch;
    static long _serials;
    int _packStep, _packTurned, _packLead, _counts;
    long _packBase, _packWaste, _packLimit;
    ulong _packLive, _packOwed, _packFirst, _packLater, _packKeep;
    int* _packFrom;
    byte* _kept;
    int _keptLanes;
    long _packBytes;

    internal long PackBytes => _packBytes + (_pack == null ? 0 : _pack->Bytes);
    internal long PackWork => _pack == null ? 0 : _pack->Work;
    internal int PackedEntities { get { var n = 0; for (var w = 0; _packed != null && w < _players.PlayingWords; w++) n += Pop(_packed[w]); return n; } }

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
        if (kind < 0 ? _packed != null : IsPacking(kind)) return _packed;
        if (_unpacked == null)
            lock (_joinGate) _unpacked = _unpacked == null ? Zeroed<ulong>(_players.PlayingWords) : _unpacked;
        return _unpacked;
    }

    [EditorBrowsable(Hide)]
    public int PackRecord => (_packLive | _packLists) == 0 ? 0 : Math.Max(64, _pack->Record);

    [EditorBrowsable(Hide)]
    public ulong PackLanes(ulong kinds)
    {
        var lanes = 0ul;
        for (kinds &= _packLive | _packLists; kinds != 0; kinds &= kinds - 1) lanes |= _pack->Kind[Tz(kinds)].Lanes;
        return lanes == 0 ? 0 : Share(lanes);
    }

    [EditorBrowsable(Hide)]
    [MethodImpl(Optimized)]
    public byte* PackTotals(int word, ulong lanes, byte* scratch)
    {
        var c = _chunks + word;
        if (c->Live) return c->Window + (nint)(_packStep - c->From) * _pack->Record;
        var kept = (ulong*)(_kept + (nint)word * _keptLanes * 128);
        if (c->Kept == _packStep && (lanes & ~_packKeep) == 0)
        {
            for (var m = _packKeep; m != 0; m &= m - 1, kept += 16)
                if ((lanes & m & 0ul - m) != 0) PackKernels.Line(kept, (ulong*)(scratch + Tz(m) * 128));
            return scratch;
        }
        if (_pack->Wide) Gather((int*)c->Cells, c->Columns, scratch, lanes | _packKeep);
        else Gather((ushort*)c->Cells, c->Columns, scratch, lanes | _packKeep);
        if ((_packKeep & ~lanes) == 0) return scratch;
        for (var m = _packKeep; m != 0; m &= m - 1, kept += 16) PackKernels.Line((ulong*)(scratch + Tz(m) * 128), kept);
        c->Kept = _packStep;
        return scratch;
    }

    [EditorBrowsable(Hide)]
    [MethodImpl(Optimized)]
    public ulong PackRows(int kind, int word, byte* totals, ulong rows)
    {
        if (_shapes[kind].Pulses) rows = PulseRows(kind, word, rows);
        return rows == 0 ? 0 : _pack->Has(kind, totals, rows);
    }

    [EditorBrowsable(Hide)]
    [MethodImpl(Optimized)]
    public void PackRead<T>(int kind, byte* totals, ulong rows, T* into) where T : unmanaged => _pack->Read(kind, totals, rows, into);

    [EditorBrowsable(Hide)]
    [MethodImpl(Optimized)]
    public int* PackLane(int kind, byte* totals, int at, int* room) => _pack->Lane(kind, totals, at, room);

    [MethodImpl(Inline)]
    void Gather<TCell>(TCell* cells, int columns, byte* record, ulong lanes = ~0ul) where TCell : unmanaged
    {
        var p = _pack;
        for (var w = 0; w < p->Words; w++)
            if ((lanes >> 4 * w & 15) != 0) PackKernels.Gather(cells, columns, in p->Word[w], p->Frame + (nint)w * p->Cells, (ushort*)record + w * 256);
        for (var f = 0; f < p->Floats; f++)
            if ((lanes >> 4 * p->Words + 2 * f & 3) != 0) PackKernels.Gather(cells, columns, p->Rise + (nint)f * p->Cells, (float*)(record + p->Words * 512) + f * 64);
    }

    void ReleasePack()
    {
        if (_chunks != null)
            for (var w = 0; w < _players.PlayingWords; w++)
            {
                NativeMemory.AlignedFree(_chunks[w].Due);
                NativeMemory.AlignedFree(_chunks[w].Window);
                NativeMemory.AlignedFree(_sides[w].Below);
            }
        if (_allowed != null)
            for (var k = 0; k < 64; k++) NativeMemory.AlignedFree(_allowed[k]);
        Free4(_chunks, _sides, _tries, _tells);
        Free4(_allowed, _packFrom, _kept);
        _kept = null;
        _packLater = _packKeep = 0;
        _keptLanes = 0;
        Free(_pack);
        _pack = null;
        _chunks = null;
        _sides = null;
        _deep = false;
        _packed = _tries = _tells = null;
        _allowed = null;
        _packFrom = null;
        _packLive = _packLists = _packOwed = 0;
        _packBytes = 0;
        _packEpoch = -1;
    }

    void ReleaseLanes()
    {
        NativeMemory.AlignedFree(_ears);
        _ears = null;
        _earCount = 0;
        Free4(_shapes, _unpacked, null, null);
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
        _mixing = _mixes;
        var build = new KindPackBuild(_t, _score, _shapes, _values, _pulseValues, _lists, _spanMeta, _mixing) { Ears = _ears, EarCount = _earCount, Routes = _routes, Bound = bound };
        _pack = build.Build(kinds, PackLimit);
        if (_pack == null) return;
        _pack->Serial = Interlocked.Increment(ref _serials);
        _packBase = -1;
        _packed = _players.EnsureDense();
        _tries = Zeroed<ulong>(words);
        _tells = Zeroed<ulong>(words);
        _chunks = Zeroed<PackChunk>(words);
        _sides = Zeroed<PackSide>(words);
        _allowed = (ulong**)Zeroed(64 * (nuint)sizeof(nint));
        _packFrom = Zeroed<int>(64);
        Retry();
    }

    void Retry()
    {
        if (_tries != null) new Span<ulong>(_tries, _players.PlayingWords).Fill(~0ul);
    }

    void Unpack()
    {
        for (var w = 0; _packed != null && w < _players.PlayingWords; w++)
            for (var bits = _packed[w]; bits != 0; bits &= bits - 1) Undense((w << 6) + Tz(bits));
    }

    internal void Seal()
    {
        Pay();
        _players.SettleAll();
    }

    internal void Forget()
    {
        if (_packed == null) return;
        new Span<ulong>(_packed, _players.PlayingWords).Clear();
        for (var w = 0; w < _players.PlayingWords; w++) (_chunks[w].Load, _chunks[w].Finite, _chunks[w].Near, _sides[w].Deep, _sides[w].Fixed, _chunks[w].Live) = (0, 0, 0, 0, 0, false);
        _packLive = _packLists = _packOwed = 0;
        Retry();
    }

    struct PackShape
    {
        internal ulong Packed, Finite, Near, Fixed;
        internal ushort Columns, Load;
    }

    internal void ImagePack(PlaybackImage m)
    {
        int words = _players.PlayingWords, stride = _pack != null && _pack->Wide ? 256 : 128;
        var serial = m.Of(_packed == null ? 0 : _pack->Serial);
        if (serial == 0) return;
        if (!m.Saving && (_packed == null || _pack->Serial != serial)) return;
        var clock = m.Of(_pack->Clock);
        var turns = m.Of((_pack->Backward ? 1 : 0) | (_packTurned == _packStep + 1 ? 2 : 0));
        var counts = m.Of(_counts);
        if (m.Installing)
        {
            _packStep++;
            if ((turns & 2) != 0) _packTurned = _packStep + 1;
            _pack->Return(clock, (turns & 1) != 0);
        }
        for (var w = 0; w < words; w++)
        {
            var c = _chunks + w;
            var d = _sides + w;
            var rows = m.Of(new PackShape { Packed = _packed[w], Finite = c->Finite, Near = c->Near, Fixed = d->Fixed, Columns = c->Columns, Load = c->Load });
            if (rows.Packed == 0) continue;
            if (m.Installing)
            {
                Widen(c, rows.Columns, true);
                (c->Dirty, c->Finite, c->Near, d->Fixed, c->Load) = (_packed[w] = rows.Packed, rows.Finite, rows.Near, rows.Fixed, rows.Load);
            }
            m.Io(c->Due, 128 + rows.Columns * stride);
            var far = m.Installing ? _packed[w] & _players.SystemView.Spilled[w] : 0;
            _tries[w] |= far;
            for (; far != 0; far &= far - 1) Leave((w << 6) + Tz(far));
        }
        if (!m.Installing) return;
        if (counts != _counts) Recount();
        _pack->Spread();
    }

    [MethodImpl(Inline)]
    int CellOf(int entity, int slot)
    {
        var at = slot * 64 + (entity & 63);
        var cells = _chunks[entity >> 6].Cells;
        return _pack->Wide ? ((int*)cells)[at] : ((ushort*)cells)[at];
    }

    [MethodImpl(Optimized)]
    internal void Settle(int entity)
    {
        if (_players.Settled || (_sides[entity >> 6].Fixed >> entity & 1) != 0) return;
        var slots = _players.SlotsOf(entity);
        var p = _pack;
        var lead = _packLead;
        for (int i = 0, n = _players.SlotCountOf(entity); i < n; i++)
            if (Shows(slots + i)) slots[i].Tick = (ushort)p->TickOf(slots[i].Timeline - 1, (slots[i].Flags & Reverse) != 0, CellOf(entity, i), lead);
    }

    internal void Undense(int entity)
    {
        Pay();
        Settle(entity);
        Leave(entity);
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
                for (var rows = _packed[w] & (_allowed[kind] == null ? ~0ul : _allowed[kind][w]); rows != 0; rows &= rows - 1)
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
        var count = Crossed(entity, fired, out var cold);
        var values = PulsesOf(kind);
        for (var i = 0; i < count; i++)
        {
            ref var at = ref fired[i];
            var back = (at.Flags & Reverse) != 0 != _pack->Backward;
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
        if (!DenseEnabled || !PulseHitsEnabled || !SpanValuesEnabled || _players.EntityCapacity < CrowdRows)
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
        if (_packEpoch != _valuesEpoch || _mixes != _mixing || _packBound != Bound) BuildPack();
        return _pack != null;
    }

    void PackPass(int step, int by, int words, TlWorkers? workers)
    {
        var p = _pack;
        var back = p->Backward;
        p->Turn(step, by);
        _packStep++;
        if (_packBase < 0) (_packBase, _packWaste) = (p->Work, 0);
        _packWaste += p->Work - _packBase;
        if ((_packStep & 255) == 0 || _packWaste > _packLimit)
        {
            var load = 0L;
            for (var w = 0; w < words; w++) load += _chunks[w].Load;
            var small = load <= 8192;
            _packLimit = small ? 64 + 2 * load : long.MaxValue;
            if (_packWaste > _packLimit || p->Work > (small ? 64 : 4096) + 4 * load) Recount();
        }
        if (by == 0 || back != p->Backward) _packTurned = _packStep;
        _packLead = by;
        for (var w = 0; _deep && w < words; w++) _sides[w].Deep = 0;
        _deep = false;
        _still = _t;
        _still.KindCount = 0;
        _still.PulseBase = null;
        for (var m = p->Pulses; m != 0; m &= m - 1)
        {
            var k = Tz(m);
            _packFrom[k] = 0;
            var disabled = _tables[k]->Disabled != 0;
            if (!disabled && _allowed[k] == null) continue;
            if (_allowed[k] == null) _allowed[k] = Zeroed<ulong>(words);
            Copy(_tables[k]->Enabled, _allowed[k], words);
        }
        p->Gathers = true;
        if (_packKeep != _packLater) Keep(words);
        _crowded = IsCrowded(words);
        _packFirst = _packLater = 0;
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
            Repack(step, 0, words);
            p->Spread();
            Refill(0, words);
        }
        _packLead = 0;
    }

    bool IsCrowded(int words)
    {
        var missing = _crowded ? CrowdRows * 3 / 4 : CrowdRows;
        for (var w = 0; w < words && missing > 0; w++) missing -= Pop(_players.PlayingBits[w]);
        return missing <= 0;
    }

    bool Packs(int words)
    {
        for (var w = 0; w < words; w++) if (_packed[w] != 0) return true;
        return false;
    }

    void Recount()
    {
        _counts++;
        _packBase = -1;
        _pack->Unmark();
        for (var w = 0; w < _players.PlayingWords; w++)
            for (var bits = _packed[w] & ~_sides[w].Fixed; bits != 0; bits &= bits - 1)
            {
                var e = (w << 6) + Tz(bits);
                var slots = _players.SlotsOf(e);
                for (int i = 0, n = _players.SlotCountOf(e); i < n; i++)
                {
                    if (!Shows(slots + i)) continue;
                    var t = slots[i].Timeline - 1;
                    if (_pack->Used[t] == 0) _pack->Set(t);
                    _pack->Mark((slots[i].Flags & Reverse) != 0 ? t + _pack->Timelines : t, CellOf(e, i));
                }
            }
    }

    void Keep(int words)
    {
        _packKeep = _packLater;
        var lanes = Pop(_packKeep);
        if (lanes <= _keptLanes) return;
        NativeMemory.AlignedFree(_kept);
        _kept = (byte*)NativeMemory.AlignedAlloc((nuint)words * (nuint)lanes * 128, 64);
        _packBytes += (long)words * (lanes - _keptLanes) * 128;
        _keptLanes = lanes;
    }

    static void Repack(void* state, int first, int end, int part)
        => ((KindStore)TlWorkers.Target(*(IntPtr*)state)!).Repack((int)((IntPtr*)state)[1], first, end);

    static void Refill(void* state, int first, int end, int part)
        => ((KindStore)TlWorkers.Target(*(IntPtr*)state)!).Refill(first, end);

    [MethodImpl(Optimized)]
    void Repack(int step, int first, int end)
    {
        var to = (ushort)(_players.DenseClock + _packLead);
        for (var w = first; w < end; w++)
        {
            var c = _chunks + w;
            var packed = _packed[w];
            var todo = _tries[w] & _players.PlayingBits[w] & ~packed;
            if (_tries[w] != 0) _tries[w] = 0;
            if (!_crowded || Pop(_players.PlayingBits[w]) < (packed != 0 ? FewRows / 2 : FewRows))
            {
                for (var bits = packed; bits != 0; bits &= bits - 1)
                {
                    var e = (w << 6) + Tz(bits);
                    Settle(e);
                    if (_packLead == 0 && (_sides[w].Fixed >> e & 1) == 0) _players.Turn(e);
                    Leave(e);
                }
                continue;
            }
            var d = _sides + w;
            if (packed != 0)
            {
                if (_packTurned == _packStep)
                {
                    c->Live = false;
                    for (var bits = packed & ~d->Fixed; bits != 0; bits &= bits - 1)
                        if (Redue((w << 6) + Tz(bits), step)) todo |= bits & 0ul - bits;
                }
                else if (c->Finite != 0) todo |= PackKernels.Equal(c->Due, to) & c->Finite & packed;
                todo |= d->Fixed & packed;
            }
            if (todo == 0) continue;
            if (_players.Stirred != null) _players.Stirred[w] |= todo;
            for (var bits = todo; bits != 0; bits &= bits - 1)
            {
                var e = (w << 6) + Tz(bits);
                if (!Adopt(e, step) && _players.IsDense(e)) Leave(e);
            }
            if (_deep && d->Deep != 0) Deepen(c, w);
        }
    }

    void Widen(PackChunk* c, int columns, bool empty)
    {
        var d = _sides + (c - _chunks);
        if (empty) (c->Columns, c->Dirty, c->Near, c->Finite, d->Fixed) = (0, 0, 0, 0, 0);
        if (columns <= c->Columns) return;
        var stride = _pack->Wide ? 256 : 128;
        if (columns > d->Capacity)
        {
            var capacity = Math.Max(columns, d->Capacity + d->Capacity / 2);
            var due = (ushort*)NativeMemory.AlignedAlloc((nuint)(128 + capacity * stride), 64);
            if (c->Due != null) Copy((byte*)c->Due, (byte*)due, 128 + c->Columns * stride);
            Interlocked.Add(ref _packBytes, (long)(capacity - d->Capacity) * stride + (c->Due == null ? 128 : 0));
            NativeMemory.AlignedFree(c->Due);
            c->Due = due;
            c->Cells = (byte*)due + 128;
            d->Capacity = capacity;
        }
        int from = c->Columns * 64, count = (columns - c->Columns) * 64;
        if (_pack->Wide) new Span<int>((int*)c->Cells + from, count).Fill(Empty);
        else new Span<ushort>((ushort*)c->Cells + from, count).Fill(Empty);
        c->Columns = (ushort)columns;
    }

    [MethodImpl(Optimized)]
    void Refill(int first, int end)
    {
        var p = _pack;
        for (var w = first; w < end; w++)
        {
            var c = _chunks + w;
            var packed = _packed[w];
            var dirty = c->Dirty & packed;
            if (c->Dirty != 0) c->Dirty = 0;
            if (packed == 0 || p->Record == 0 || c->Load < AheadLoad * Pop(packed))
            {
                if (c->Live) c->Live = false;
                continue;
            }
            var tick = _packStep - w & Ahead - 1;
            var ready = c->Live && _packStep - c->From < Ahead;
            if (tick != 0 && !ready && Pop(dirty) < Burst) { c->Live = false; continue; }
            if (tick == 0 || !ready)
            {
                dirty = packed;
                c->From = _packStep - tick;
                c->Live = true;
                if (c->Window == null)
                {
                    c->Window = Zeroed<byte>(Ahead * p->Record);
                    Interlocked.Add(ref _packBytes, Ahead * (long)p->Record);
                }
            }
            var near = c->Near & packed;
            if (dirty != 0) Look(c, w, dirty, tick, dirty == packed);
            if (near != 0) Now(c->Cells, c->Columns, c->Window + (nint)(_packStep - c->From) * p->Record, near);
        }
    }

    [MethodImpl(Optimized)]
    void Look(PackChunk* c, int word, ulong rows, int tick, bool whole)
    {
        var p = _pack;
        var record = p->Record;
        var starts = stackalloc int[64 * PlaybackTable.MaxSlots];
        var counts = stackalloc int[64];
        for (var bits = rows; bits != 0; bits &= bits - 1)
        {
            var e = Tz(bits);
            var n = counts[e] = _players.SlotCountOf((word << 6) + e);
            var to = starts + e * PlaybackTable.MaxSlots;
            if (p->Wide)
                for (var i = 0; i < n; i++) to[i] = p->Where[((int*)c->Cells)[i * 64 + e]];
            else
                for (var i = 0; i < n; i++) to[i] = p->Where[((ushort*)c->Cells)[i * 64 + e]];
        }
        var memory = stackalloc byte[64 * 8 * Ahead + 64];
        var lines = (byte*)((nint)memory + 63 & ~63);
        if (whole && ~rows != 0) NativeMemory.Clear(lines, 64 * 8 * Ahead);
        for (var w = 0; w < p->Words; w++)
        {
            var into = c->Window + (nint)tick * record + w * 512;
            for (var bits = rows; bits != 0; bits &= bits - 1)
            {
                var e = Tz(bits);
                var row = (ushort*)lines + e * 4 * Ahead;
                PackKernels.Ahead(starts + e * PlaybackTable.MaxSlots, counts[e], in p->Word[w], p->Spans + (nint)w * p->SpanCells, row);
                if (!whole) PackKernels.Turn(row, into + e * 2, record, Ahead - tick);
            }
            if (whole) PackKernels.TurnAll((ushort*)lines, into, record, Ahead - tick);
        }
        for (var f = 0; f < p->Floats; f++)
        {
            var row = (float*)lines;
            var into = c->Window + (nint)tick * record + p->Words * 512 + f * 256;
            for (var bits = rows; bits != 0; bits &= bits - 1)
            {
                var e = Tz(bits);
                PackKernels.Ahead(starts + e * PlaybackTable.MaxSlots, counts[e], p->Lifts + (nint)f * p->SpanCells, row);
                for (var j = 0; j < Ahead - tick; j++) *(float*)(into + (nint)j * record + e * 4) = row[j];
            }
        }
    }
}
