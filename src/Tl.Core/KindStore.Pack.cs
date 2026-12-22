using System.ComponentModel;
using static Tl.PlaybackFlags;

namespace Tl;

public sealed unsafe partial class KindStore
{
    struct PackChunk
    {
        internal byte* Cells;
        internal ushort* Due;
        internal byte* Window;
        internal ulong Finite, Dirty;
        internal int Columns, Capacity, Load, From, Kept;
        internal bool Live;
    }

    internal const MethodImplOptions Optimized = (MethodImplOptions)512, Inline = MethodImplOptions.AggressiveInlining;
    const int AheadLoad = 12, Burst = 16;
    internal bool DenseEnabled = true, PulseHitsEnabled = true, SpanValuesEnabled = true;
    internal int PackLimit = ushort.MaxValue + 1;
    internal ulong PackKinds = ulong.MaxValue;
    KindLanes* _shapes;
    ulong _laneKinds;
    KindPack* _pack;
    PackChunk* _chunks;
    ulong* _packed;
    ulong* _unpacked;
    ulong* _tries;
    ulong** _allowed;
    bool _mixes, _mixing;
    int _packEpoch = -1, _valuesEpoch;
    int _packStep, _packTurned, _packLead;
    ulong _packLive, _packOwed;
    ulong _packFirst, _packLater, _packKeep;
    int* _packFrom;
    byte* _kept;
    int _keptLanes;
    long _packBytes;

    internal long PackBytes => _packBytes + (_pack == null ? 0 : _pack->Bytes);
    internal int PackedEntities { get { var n = 0; for (var w = 0; _packed != null && w < _players.PlayingWords; w++) n += Pop(_packed[w]); return n; } }

    [EditorBrowsable(EditorBrowsableState.Never)]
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

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool HasLanes(int kind) => (uint)kind >= 64 || (Volatile.Read(ref _laneKinds) >> kind & 1) != 0;

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool IsPacking(int kind) => (uint)kind < 64 && (_packLive >> kind & 1) != 0;

    [EditorBrowsable(EditorBrowsableState.Never)]
    public ulong* PackedOf(int kind)
    {
        if (kind < 0 ? _packed != null : IsPacking(kind)) return _packed;
        if (_unpacked == null)
            lock (_joinGate) _unpacked = _unpacked == null ? Zeroed<ulong>(_players.PlayingWords) : _unpacked;
        return _unpacked;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public int PackRecord => (_packLive | _packLists) == 0 ? 0 : _pack->Record;

    [EditorBrowsable(EditorBrowsableState.Never)]
    public ulong PackLanes(ulong kinds)
    {
        var lanes = 0ul;
        for (kinds &= _packLive | _packLists; kinds != 0; kinds &= kinds - 1) lanes |= _pack->Kind[Tz(kinds)].Lanes;
        if (lanes == 0) return 0;
        lock (_joinGate)
        {
            if (_packFirst == 0) _packFirst = lanes;
            else if (_packFirst != lanes) _packLater |= lanes;
        }
        return lanes;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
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
        if (_pack->Wide) Gather((int*)c->Cells, c->Columns, scratch);
        else Gather((ushort*)c->Cells, c->Columns, scratch);
        if ((_packKeep & ~lanes) == 0) return scratch;
        for (var m = _packKeep; m != 0; m &= m - 1, kept += 16) PackKernels.Line((ulong*)(scratch + Tz(m) * 128), kept);
        c->Kept = _packStep;
        return scratch;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public ulong PackRows(int kind, int word, byte* totals, ulong rows)
    {
        if (_shapes[kind].Pulses) rows = PulseRows(kind, word, rows);
        return rows == 0 ? 0 : _pack->Has(kind, totals, rows);
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public void PackRead<T>(int kind, byte* totals, ulong rows, T* into) where T : unmanaged => _pack->Read(kind, totals, rows, into);

    [EditorBrowsable(EditorBrowsableState.Never)]
    public int* PackLane(int kind, byte* totals, int at, int* room) => _pack->Lane(kind, totals, at, room);

    void Gather<TCell>(TCell* cells, int columns, byte* record) where TCell : unmanaged
    {
        var p = _pack;
        for (var w = 0; w < p->Words; w++) PackKernels.Gather(cells, columns, in p->Word[w], p->Frame + (nint)w * p->Cells, (ushort*)record + w * 256);
        for (var f = 0; f < p->Floats; f++) PackKernels.Gather(cells, columns, p->Rise + (nint)f * p->Cells, (float*)(record + p->Words * 512) + f * 64);
    }

    void ReleasePack()
    {
        if (_chunks != null)
            for (var w = 0; w < _players.PlayingWords; w++)
            {
                NativeMemory.AlignedFree(_chunks[w].Due);
                NativeMemory.AlignedFree(_chunks[w].Window);
            }
        if (_allowed != null)
            for (var k = 0; k < 64; k++) NativeMemory.AlignedFree(_allowed[k]);
        Free4(_chunks, _tries);
        Free4(_allowed, _packFrom, _kept);
        _kept = null;
        _packLater = _packKeep = 0;
        _keptLanes = 0;
        KindPack.Free(_pack);
        _pack = null;
        _chunks = null;
        _packed = _tries = null;
        _allowed = null;
        _packFrom = null;
        _packLive = _packLists = _packOwed = 0;
        _packBytes = 0;
        _packEpoch = -1;
    }

    void ReleaseLanes()
    {
        Free4(_shapes, _unpacked, null, null);
        _shapes = null;
        _unpacked = null;
        _laneKinds = 0;
    }

    void BuildPack()
    {
        Unpack();
        ReleasePack();
        var kinds = 0ul;
        for (var k = 0; k < _kindCount; k++)
        {
            if ((_laneKinds & PackKinds & 1ul << k) == 0 || !RowsAreEntities(k) || _feeding.Contains(_kindNames[k])) continue;
            if (_shapes[k].Pulses ? (_tablePulses >> k & 1) != 0 && _pulseValues[k].Data != null
                : (_shapes[k].Lists & KindLists.Cues) != 0 || (_lists != null ? _lists + 2 * k + (_shapes[k].Alone ? 1 : 0) : null) is var list && list != null && list->Data != null || _values[k].Data != null && _values[k].Part >= 0) kinds |= 1ul << k;
        }
        var words = _players.PlayingWords;
        _packEpoch = _valuesEpoch;
        _mixing = _mixes;
        _pack = new KindPackBuild(_t, _score, _shapes, _values, _pulseValues, _lists, _spanMeta, _mixing).Build(kinds, PackLimit);
        if (_pack == null) return;
        _packed = _players.EnsureDense();
        _tries = Zeroed<ulong>(words);
        _chunks = Zeroed<PackChunk>(words);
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
        if (_packOwed != 0) Owe();
        for (var w = 0; _packed != null && w < _players.PlayingWords; w++)
            for (var bits = _packed[w]; bits != 0; bits &= bits - 1) Settle((w << 6) + Tz(bits));
    }

    internal void Forget()
    {
        if (_packed == null) return;
        new Span<ulong>(_packed, _players.PlayingWords).Clear();
        for (var w = 0; w < _players.PlayingWords; w++) (_chunks[w].Load, _chunks[w].Finite, _chunks[w].Live) = (0, 0, false);
        _packLive = _packLists = _packOwed = 0;
        Retry();
    }

    int CellOf(int entity, int slot)
    {
        var at = slot * 64 + (entity & 63);
        var cells = _chunks[entity >> 6].Cells;
        return _pack->Wide ? ((int*)cells)[at] : ((ushort*)cells)[at];
    }

    internal void Settle(int entity)
    {
        var slots = _players.SlotsOf(entity);
        for (int i = 0, n = _players.CountOf(entity); i < n; i++)
        {
            var s = slots + i;
            if (s->Timeline == 0 || (s->Flags & (Paused | Ended)) != 0) continue;
            s->Tick = (ushort)_pack->TickOf(s->Timeline - 1, (s->Flags & Reverse) != 0, CellOf(entity, i), _packLead);
        }
    }

    internal void Undense(int entity)
    {
        if (_packOwed != 0) Owe();
        Settle(entity);
        var c = _chunks + (entity >> 6);
        var bit = 1ul << entity;
        _packed[entity >> 6] &= ~bit;
        c->Finite &= ~bit;
        c->Load -= _players.CountOf(entity);
    }

    void Owe()
    {
        var owed = _packOwed;
        _packOwed = 0;
        _packLive &= ~owed;
        _packLists &= ~owed;
        var d = _pack->Backward ? 1 : 0;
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
                    var slots = _players.SlotsOf(e);
                    var n = _players.CountOf(e);
                    var cold = slow;
                    for (var i = 0; i < n && !cold; i++) cold = slots[i].Rate != 0;
                    for (var i = 0; i < n; i++)
                    {
                        var s = slots + i;
                        if (s->Timeline == 0 || (s->Flags & (Paused | Ended)) != 0) continue;
                        var reverse = (s->Flags & Reverse) != 0;
                        var cell = _t.PulseCell(s->Timeline - 1, _pack->TickOf(s->Timeline - 1, reverse, CellOf(e, i), _packLead), reverse ? 1 - d : d);
                        if (cell < 0 || (_pulseMasks[cell] >> kind & 1) == 0) continue;
                        if (cold) spelled.Push(e, cell, i);
                        else found.Push(e, cell, i);
                    }
                }
            if (spelled.Count != 0) Spell(kind, in spelled);
            Merge(_pulseHits + kind, in found);
            spelled.Free();
            found.Free();
        }
    }

    void Spell(int kind, in KindPulseBuffer hits)
    {
        var table = _tables[kind];
        var values = _shapes[kind].Pulses ? _pulseValues + kind : _lists + 2 * kind + 1;
        for (var i = 0; i < hits.Count;)
        {
            var row = hits.Items[i].Entity;
            var old = (int)table->Length[row];
            for (var first = i; i < hits.Count && hits.Items[i].Entity == hits.Items[first].Entity; i++)
            {
                var firing = Firing(null, hits.Items[i].Cell);
                for (var n = values->Start[hits.Items[i].Cell]; n < values->Start[hits.Items[i].Cell + 1]; n++)
                {
                    var entry = table->Append(row);
                    *entry = new() { Flags = KindEntryFlags.Pulse, Timeline = firing.Timeline, Slot = (byte)hits.Items[i].Slot, Step = (ushort)(values->Origin[n] >> 16), Feeder = (byte)values->Origin[n] };
                    table->SetProvenance(row, table->Length[row] - 1, new KindProvenance(firing.Tick, firing.Direction, 0));
                    if (table->Grouped) *(ushort*)((byte*)entry + KindEntry.Bytes) = (ushort)kind;
                }
            }
            int all = table->Length[row], kept = table->Deferred[row], late = old - kept;
            for (var n = 0; n < late; n++) table->Append(row);
            for (var n = 0; n < late; n++) table->CopyEntry(row, kept + n, all + n);
            for (var n = kept; late != 0 && n < all; n++) table->CopyEntry(row, late + n, n);
            table->Length[row] = (ushort)all;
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
        if (!DenseEnabled || !PulseHitsEnabled || !SpanValuesEnabled)
        {
            Unpack();
            _packLive = _packLists = 0;
            return false;
        }
        if (_packEpoch != _valuesEpoch || _mixes != _mixing) BuildPack();
        return _pack != null;
    }

    void PackPass(int step, int words, TlWorkers? workers)
    {
        var p = _pack;
        var back = p->Backward;
        p->Turn(step);
        _packStep++;
        if (back != p->Backward) _packTurned = _packStep;
        _packLead = step;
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
        _packFirst = _packLater = 0;
        if (workers?.WorkerCount > 1 && words > 1)
        {
            var parts = Math.Min(workers.WorkerCount * 4, words);
            var ends = stackalloc int[parts];
            for (var i = 0; i < parts; i++) ends[i] = (int)((long)words * (i + 1) / parts);
            var state = stackalloc IntPtr[] { TlWorkers.Pin(this), (IntPtr)step };
            try
            {
                workers.Run(&Repack, state, ends, parts);
                p->Spread();
                workers.Run(&Refill, state, ends, parts);
            }
            finally { TlWorkers.Free(state[0]); }
        }
        else
        {
            Repack(step, 0, words);
            p->Spread();
            Refill(0, words);
        }
        _packLead = 0;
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
        var to = (ushort)(_players.DenseClock + step);
        var closed = _hasClosed ? _closedEntity : null;
        for (var w = first; w < end; w++)
        {
            var c = _chunks + w;
            var packed = _packed[w];
            var done = 0ul;
            if (packed != 0)
            {
                if (_packTurned == _packStep)
                {
                    c->Live = false;
                    for (var bits = packed; bits != 0; bits &= bits - 1)
                        if (!Redue((w << 6) + Tz(bits), step)) Undense((w << 6) + Tz(bits));
                }
                for (var bits = closed == null ? 0 : closed[w] & _packed[w]; bits != 0; bits &= bits - 1) Undense((w << 6) + Tz(bits));
                if (c->Finite != 0) done = PackKernels.Equal(c->Due, to) & c->Finite;
            }
            var tries = _tries[w];
            _tries[w] = done;
            if (tries == 0) continue;
            tries &= _players.PlayingBits[w] & ~_packed[w];
            if (closed != null) tries &= ~closed[w];
            for (; tries != 0; tries &= tries - 1) TryPack((w << 6) + Tz(tries), step);
            if (_packed[w] != 0 && _packed[w] == _players.PlayingBits[w])
                for (var k = 0; k < _kindCount; k++)
                    if (_owner[k] == k && RowsAreEntities(k)) _tables[k]->Trim(w);
        }
    }

    bool Land(int entity, int step)
    {
        Settle(entity);
        var slots = _players.SlotsOf(entity);
        var n = _players.CountOf(entity);
        int due = ushort.MaxValue - 1;
        for (var pass = 0; pass < 2; pass++)
            for (var i = 0; i < n; i++)
            {
                var s = slots + i;
                if (s->Timeline == 0 || (s->Flags & (Paused | Ended)) != 0) continue;
                int t = s->Timeline - 1, d = (s->Flags & Reverse) != 0 != step < 0 ? 1 : 0;
                if (pass == 0 && s->Tick == (d == 0 ? 0 : _pack->Duration[t] - 1) && (_tls[t].Loop == 0 || (s->Flags & HasSideState) != 0)) return false;
                var cell = _t.PulseCell(t, s->Tick, d);
                var kinds = cell < 0 ? 0 : _pulseMasks[cell] & ~_pack->Pulses;
                if (pass == 0)
                {
                    if ((kinds & ~_t.FastPulseMask) != 0) return false;
                    due = Math.Min(due, DueOf(s, step));
                    continue;
                }
                for (; kinds != 0; kinds &= kinds - 1)
                    if (_tables[Tz(kinds)]->IsEnabled(entity)) _pulseHits[Tz(kinds)].Push(entity, cell, i);
            }
        SetDue(_chunks + (entity >> 6), entity, due == ushort.MaxValue - 1 ? ushort.MaxValue : due + 1, step);
        return true;
    }

    bool Redue(int entity, int step)
    {
        var c = _chunks + (entity >> 6);
        var slots = _players.SlotsOf(entity);
        int due = ushort.MaxValue;
        Settle(entity);
        for (int i = 0, n = _players.CountOf(entity); i < n; i++)
            if (slots[i].Timeline != 0 && (slots[i].Flags & (Paused | Ended)) == 0) due = Math.Min(due, DueOf(slots + i, step));
        if (due <= 1) return false;
        SetDue(c, entity, due, step);
        return true;
    }

    int DueOf(Playback* s, int step)
    {
        var t = s->Timeline - 1;
        var reverse = (s->Flags & Reverse) != 0;
        var due = _pack->CalmOf(t, reverse, s->Tick, step < 0);
        if ((s->Flags & HasSideState) != 0)
            due = Math.Min(due, reverse != step < 0 ? s->Tick + 1 : _pack->Duration[t] - s->Tick);
        return due;
    }

    void SetDue(PackChunk* c, int entity, int due, int step)
    {
        var bit = 1ul << entity;
        if (due == ushort.MaxValue) { c->Finite &= ~bit; return; }
        c->Finite |= bit;
        c->Due[entity & 63] = (ushort)(_players.DenseClock + step * due);
    }

    static bool Idles(PlaybackFlags flags) => (flags & (Paused | Ended)) != 0 && (flags & (StartPending | ReenterPending | Began | Stopping)) == 0;

    bool Shows(Playback* s)
    {
        for (var kinds = _pack->Kinds; kinds != 0; kinds &= kinds - 1)
            if (_shapes[Tz(kinds)].Idles && _score.CellOf(s->Timeline, s->Tick, Tz(kinds)) is >= 0 and var cell && _score.Start[cell] != _score.Start[cell + 1]) return true;
        return false;
    }

    int Calm(int entity, int step)
    {
        var h = _players.Params.Header;
        if (_boundKinds != 0 && h != null && (uint)entity < (uint)h->Count && h->Layouts[entity] != 0) return 0;
        var slots = _players.SlotsOf(entity);
        int due = ushort.MaxValue, live = 0;
        for (int i = 0, n = _players.CountOf(entity); i < n; i++)
        {
            var s = slots + i;
            if (s->Timeline == 0 || (s->Flags & (Stopping | Began)) == (Stopping | Began)) continue;
            if (Idles(s->Flags))
            {
                if ((s->Flags & Ended) == 0 && Shows(s)) return 0;
                continue;
            }
            if ((s->Flags & ~(Reverse | HasSideState | Began)) != 0 || s->Rate != 0) return 0;
            var reverse = (s->Flags & Reverse) != 0;
            if (_pack->First[s->Timeline - 1 + (reverse ? _pack->Timelines : 0)] == 0)
            {
                if (reverse && _pack->First[s->Timeline - 1] != 0) _mixes = true;
                return 0;
            }
            due = Math.Min(due, DueOf(s, step));
            live++;
        }
        return live == 0 || due <= 2 ? 0 : due;
    }

    void TryPack(int entity, int step)
    {
        var due = Calm(entity, step);
        if (due == 0) return;
        var slots = _players.SlotsOf(entity);
        var n = _players.CountOf(entity);
        var c = _chunks + (entity >> 6);
        var lane = entity & 63;
        Widen(c, n, _packed[entity >> 6] == 0);
        var wide = _pack->Wide;
        for (var i = 0; i < c->Columns; i++)
        {
            var s = slots + i;
            var cell = KindPack.Empty;
            if (i < n && s->Timeline != 0)
            {
                if ((s->Flags & Stopping) != 0) *s = default;
                else if ((s->Flags & (Paused | Ended)) == 0)
                {
                    s->Flags &= ~Began;
                    var t = s->Timeline - 1;
                    var reverse = (s->Flags & Reverse) != 0;
                    if (!_pack->Uses(t, reverse)) lock (_joinGate) _pack->Use(t, reverse);
                    cell = _pack->CellOf(t, reverse, s->Tick, step);
                }
            }
            if (wide) ((int*)c->Cells)[i * 64 + lane] = cell;
            else ((ushort*)c->Cells)[i * 64 + lane] = (ushort)cell;
        }
        SetDue(c, entity, due, step);
        c->Load += n;
        c->Dirty |= 1ul << lane;
        _packed[entity >> 6] |= 1ul << lane;
    }

    void Widen(PackChunk* c, int columns, bool empty)
    {
        if (empty) c->Columns = 0;
        if (columns <= c->Columns) return;
        var stride = _pack->Wide ? 256 : 128;
        if (columns > c->Capacity)
        {
            var capacity = Math.Max(columns, c->Capacity + c->Capacity / 2);
            var due = (ushort*)NativeMemory.AlignedAlloc((nuint)(128 + capacity * stride), 64);
            if (c->Due != null) Copy((byte*)c->Due, (byte*)due, 128 + c->Columns * stride);
            Interlocked.Add(ref _packBytes, (long)(capacity - c->Capacity) * stride + (c->Due == null ? 128 : 0));
            NativeMemory.AlignedFree(c->Due);
            c->Due = due;
            c->Cells = (byte*)due + 128;
            c->Capacity = capacity;
        }
        int from = c->Columns * 64, count = (columns - c->Columns) * 64;
        if (_pack->Wide) new Span<int>((int*)c->Cells + from, count).Fill(KindPack.Empty);
        else new Span<ushort>((ushort*)c->Cells + from, count).Fill(KindPack.Empty);
        c->Columns = columns;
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
            c->Dirty = 0;
            if (packed == 0 || p->Record == 0 || c->Load < AheadLoad * Pop(packed)) { c->Live = false; continue; }
            var tick = _packStep - w & KindPack.Ahead - 1;
            var ready = c->Live && _packStep - c->From < KindPack.Ahead;
            if (tick != 0 && !ready && Pop(dirty) < Burst) { c->Live = false; continue; }
            if (tick == 0 || !ready)
            {
                dirty = packed;
                c->From = _packStep - tick;
                c->Live = true;
                if (c->Window == null)
                {
                    c->Window = (byte*)NativeMemory.AlignedAlloc((nuint)(KindPack.Ahead * p->Record), 64);
                    Interlocked.Add(ref _packBytes, KindPack.Ahead * (long)p->Record);
                }
            }
            if (dirty != 0) Look(c, w, dirty, tick, dirty == packed);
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
            var n = counts[e] = _players.CountOf((word << 6) + e);
            var to = starts + e * PlaybackTable.MaxSlots;
            if (p->Wide)
                for (var i = 0; i < n; i++) to[i] = p->Where[((int*)c->Cells)[i * 64 + e]];
            else
                for (var i = 0; i < n; i++) to[i] = p->Where[((ushort*)c->Cells)[i * 64 + e]];
        }
        var memory = stackalloc byte[64 * 8 * KindPack.Ahead + 64];
        var lines = (byte*)((nint)memory + 63 & ~63);
        for (var w = 0; w < p->Words; w++)
        {
            var into = c->Window + (nint)tick * record + w * 512;
            for (var bits = rows; bits != 0; bits &= bits - 1)
            {
                var e = Tz(bits);
                var row = (ushort*)lines + e * 4 * KindPack.Ahead;
                PackKernels.Ahead(starts + e * PlaybackTable.MaxSlots, counts[e], in p->Word[w], p->Spans + (nint)w * p->SpanCells, row);
                if (!whole) PackKernels.Turn(row, into + e * 2, record, KindPack.Ahead - tick);
            }
            if (whole) PackKernels.TurnAll((ushort*)lines, into, record, KindPack.Ahead - tick);
        }
        for (var f = 0; f < p->Floats; f++)
        {
            var row = (float*)lines;
            var into = c->Window + (nint)tick * record + p->Words * 512 + f * 256;
            for (var bits = rows; bits != 0; bits &= bits - 1)
            {
                var e = Tz(bits);
                PackKernels.Ahead(starts + e * PlaybackTable.MaxSlots, counts[e], p->Lifts + (nint)f * p->SpanCells, row);
                for (var j = 0; j < KindPack.Ahead - tick; j++) *(float*)(into + (nint)j * record + e * 4) = row[j];
            }
        }
    }
}
