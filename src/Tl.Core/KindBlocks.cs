using static Tl.KindStore;
using static Tl.PlaybackFlags;
using static Tl.KindPack;

namespace Tl;

[Flags]
internal enum PackEdge : byte { Begins = 1, Reenters = 2, Outside = 4, Idles = 8, Fires = 16, Ties = 32, Extra = 64 }

internal unsafe interface IPackHost
{
    Playback* SlotsOf(int row);
    int CountOf(int row);
    bool Speaks(int row, ulong kinds);
    bool Bounds(int row);
    MotionHistory HistoryOf(int row, int slot);
    void SetHistory(int row, int slot, in MotionHistory history);
    void ClearSlot(int row, int slot);
    void Turn(int row);
    KindCrossing* Copies(int row, out int samples);
    KindCrossing* ReserveCrossings(int row, ushort length);
    void Sampled(int row, ushort samples);
    void* Take(nuint bytes);
    void Give(void* block);
}

internal unsafe struct PackChunk
{
    internal byte* Cells;
    internal ushort* Due;
    internal byte* Window;
    internal ulong Finite, Dirty, Near;
    internal int From, Kept;
    internal ushort Columns, Load;
    internal bool Live;
}

internal unsafe struct PackSide
{
    internal byte* Below;
    internal ulong Deep, Fixed;
    internal int Depth, Room, Capacity;
}

internal unsafe struct KindBlocks
{
    const int Near = 4, Histories = 16, Never = 1 << 20, AheadLoad = 12, Burst = 16;
    internal static int Few = 16, Crowd = 64;
    internal KindPack* Pack;
    internal PackChunk* Chunks;
    internal PackSide* Sides;
    internal ulong* Packed, Tries, Tells, Playing, Stirred;
    internal KindTables Still;
    internal LibraryTimeline* Tls;
    internal int Words, Step, Turned, Lead, Counts, FewRows, CrowdRows;
    internal ushort Clock;
    internal bool Mixes, Deepens, Crowded, Settled;
    internal long Bytes;
    long _base, _waste, _limit;
    long _first, _later;
    internal ulong Keeps;
    byte* _kept;
    int _keptLanes;

    internal void Open<THost>(THost host, KindPack* pack, ulong* packed, int words) where THost : struct, IPackHost
    {
        Pack = pack;
        Packed = packed;
        (Words, _base) = (words, -1);
        var bytes = (nuint)words * (nuint)(16 + sizeof(PackChunk) + sizeof(PackSide));
        Chunks = (PackChunk*)host.Take(bytes);
        NativeMemory.Clear(Chunks, bytes);
        Sides = (PackSide*)(Chunks + words);
        Tries = (ulong*)(Sides + words);
        Tells = Tries + words;
        Retry();
    }

    internal void Release<THost>(THost host) where THost : struct, IPackHost
    {
        for (var w = 0; Chunks != null && w < Words; w++)
        {
            host.Give(Chunks[w].Due);
            host.Give(Chunks[w].Window);
            host.Give(Sides[w].Below);
        }
        host.Give(Chunks);
        host.Give(_kept);
        Pack = null;
        Chunks = null;
        Sides = null;
        Packed = Tries = Tells = null;
        _kept = null;
        (_later, Keeps, _keptLanes, Bytes, Deepens) = (0, 0, 0, 0, false);
    }

    internal void Retry()
    {
        if (Tries != null) Flood(Tries, ~0ul, Words);
    }

    internal void Forget()
    {
        Flood(Packed, default, Words);
        for (var w = 0; w < Words; w++) (Chunks[w].Load, Chunks[w].Finite, Chunks[w].Near, Sides[w].Deep, Sides[w].Fixed, Chunks[w].Live) = (0, 0, 0, 0, 0, false);
        Retry();
    }

    internal readonly bool Any()
    {
        for (var w = 0; w < Words; w++) if (Packed[w] != 0) return true;
        return false;
    }

    internal void Begin<THost>(THost host, int step, int by) where THost : struct, IPackHost
    {
        var p = Pack;
        var back = p->Backward;
        p->Turn(step, by);
        Step++;
        if (_base < 0) (_base, _waste) = (p->Work, 0);
        _waste += p->Work - _base;
        if ((Step & 255) == 0 || _waste > _limit)
        {
            var load = 0L;
            for (var w = 0; w < Words; w++) load += Chunks[w].Load;
            var small = load <= 8192;
            _limit = small ? 64 + 2 * load : long.MaxValue;
            if (_waste > _limit || p->Work > (small ? 64 : 4096) + 4 * load) Recount(host);
        }
        if (by == 0 || back != p->Backward) Turned = Step;
        Lead = by;
        for (var w = 0; Deepens && w < Words; w++) Sides[w].Deep = 0;
        Deepens = false;
        Still.KindCount = 0;
        Still.PulseBase = null;
        p->Gathers = true;
        if (Keeps != (ulong)_later) Keep(host);
        _first = _later = 0;
        Crowded = IsCrowded();
    }

    void Keep<THost>(THost host) where THost : struct, IPackHost
    {
        Keeps = (ulong)_later;
        var lanes = Pop(Keeps);
        if (lanes <= _keptLanes) return;
        host.Give(_kept);
        _kept = (byte*)host.Take((nuint)Words * (nuint)lanes * 128);
        Bytes += (long)Words * (lanes - _keptLanes) * 128;
        _keptLanes = lanes;
    }

    internal ulong Share(ulong lanes)
    {
        var mine = (long)lanes;
        if (Volatile.Read(ref _first) == mine || Interlocked.CompareExchange(ref _first, mine, 0) is var first && (first == 0 || first == mine)) return lanes;
        for (long old = Volatile.Read(ref _later), seen; (old | mine) != old; old = seen)
            if ((seen = Interlocked.CompareExchange(ref _later, old | mine, old)) == old) break;
        return lanes;
    }

    [MethodImpl(Optimized)]
    internal byte* Totals(int word, ulong lanes, byte* scratch)
    {
        var c = Chunks + word;
        if (c->Live) return c->Window + (nint)(Step - c->From) * Pack->Record;
        var kept = (ulong*)(_kept + (nint)word * _keptLanes * 128);
        if (c->Kept == Step && (lanes & ~Keeps) == 0)
        {
            for (var m = Keeps; m != 0; m &= m - 1, kept += 16)
                if ((lanes & m & 0ul - m) != 0) PackKernels.Line(kept, (ulong*)(scratch + Tz(m) * 128));
            return scratch;
        }
        if (Pack->Wide) Gather((int*)c->Cells, c->Columns, scratch, lanes | Keeps);
        else Gather((ushort*)c->Cells, c->Columns, scratch, lanes | Keeps);
        if ((Keeps & ~lanes) == 0) return scratch;
        for (var m = Keeps; m != 0; m &= m - 1, kept += 16) PackKernels.Line((ulong*)(scratch + Tz(m) * 128), kept);
        c->Kept = Step;
        return scratch;
    }

    internal byte* Deep(int word, int level, byte* scratch)
    {
        var c = Chunks + word;
        var d = Sides + word;
        var rows = d->Deep & Packed[word];
        if (rows == 0 || level > d->Depth) return null;
        var p = Pack;
        scratch += p->Record;
        var mark = (long*)(scratch + p->Record);
        var here = (long)word << 5 | (uint)level;
        if (*mark == here) return scratch;
        *mark = here;
        var cells = d->Below + (nint)(level - 1) * c->Columns * (p->Wide ? 256 : 128);
        if (Pop(rows) > 15)
        {
            if (p->Wide) Gather((int*)cells, c->Columns, scratch);
            else Gather((ushort*)cells, c->Columns, scratch);
            return scratch;
        }
        NativeMemory.Clear(scratch, (nuint)p->Words * 512);
        Flood((float*)(scratch + p->Words * 512), -0f, 64 * p->Floats);
        Now(cells, c->Columns, scratch, rows);
        return scratch;
    }

    [MethodImpl(Optimized)]
    internal void Settle<THost>(THost host, int entity) where THost : struct, IPackHost
    {
        if ((Sides[entity >> 6].Fixed >> entity & 1) != 0) return;
        var slots = host.SlotsOf(entity);
        for (int i = 0, n = host.CountOf(entity); i < n; i++)
            if (Shows(slots + i)) slots[i].Tick = (ushort)Pack->TickOf(slots[i].Timeline - 1, (slots[i].Flags & Reverse) != 0, CellOf(entity, i), Lead);
    }

    internal bool Moved<THost>(THost host, int entity) where THost : struct, IPackHost
    {
        var slots = host.SlotsOf(entity);
        for (int i = 0, n = host.CountOf(entity); i < n; i++)
            if (CellOf(entity, i) != Held(slots + i)) return true;
        return false;
    }

    struct Slotted
    {
        internal MotionHistory History;
        internal int Slot;
        internal bool Clears;
    }

    struct Quiet<THost> : IKindRows where THost : struct, IPackHost
    {
        internal THost Host;
        internal Slotted* Items;
        internal int Count, Room, Samples;
        internal KindCrossing* Copies;
        internal byte* At;

        public KindEntry* Append(int row, LibraryFeeder* feeder, KindProvenance provenance) => null;
        public void Purge(int row, byte slot) { }

        public MotionHistory HistoryOf(int row, int slot) => Host.HistoryOf(row, At[slot]);

        void Push(int slot, in MotionHistory history, bool clears)
        {
            if (Count < Room) Items[Count] = new() { Slot = At[slot], History = history, Clears = clears };
            Count++;
        }

        public void SetHistory(int row, int slot, in MotionHistory history) => Push(slot, in history, false);
        public void ClearSlot(int row, int slot) => Push(slot, default, true);

        public KindCrossing* ReserveCrossings(int row, ushort length) => Copies = Host.ReserveCrossings(row, length);

        public void Sampled(int row, ushort samples)
        {
            Samples = samples;
            for (var i = 0; i < samples; i++) Copies[i].Slot = At[Copies[i].Slot];
            Host.Sampled(row, samples);
        }

        internal readonly void Commit(int row)
        {
            for (var i = 0; i < Count; i++)
            {
                if (Items[i].Clears) Host.ClearSlot(row, Items[i].Slot);
                else Host.SetHistory(row, Items[i].Slot, Items[i].History);
                var slot = Host.SlotsOf(row) + Items[i].Slot;
                if (slot->Timeline == 0) *slot = default;
            }
        }
    }

    static bool Shows(Playback* s) => s->Timeline != 0 && s->Rate == 0 && KindScore.Listed(s->Flags) && (s->Flags & Paused) == 0;

    int Held(Playback* s)
    {
        var t = s->Timeline - 1;
        var reverse = (s->Flags & Reverse) != 0;
        var known = t >= 0 && t < Pack->Timelines && s->Tick < Pack->Duration[t];
        if (!Shows(s)) return known && (s->Flags & Paused) != 0 && (Pack->EdgeOf(t, reverse, s->Tick, Pack->Backward) & PackEdge.Idles) != 0 ? -1 : Empty;
        return known && Pack->First[reverse ? t + Pack->Timelines : t] != 0 ? Pack->CellOf(t, reverse, s->Tick, 0) : -1;
    }

    [MethodImpl(Inline)]
    int Wait(Playback* s, int step)
    {
        var f = s->Flags;
        if (s->Timeline == 0) return Never;
        if ((f & (Stopping | Began | ReenterPending)) != 0) return 1;
        if (PlaybackRules.IsParked(f)) return PlaybackRules.Resumes(f, step > 0) ? 1 : Never;
        if ((f & (StartPending | Paused)) == StartPending) return 1;
        if ((f & (Paused | Ended)) != 0) return Never;
        if (s->Rate != 0) return 1;
        var t = s->Timeline - 1;
        var reverse = (f & Reverse) != 0;
        int due = Pack->CalmOf(t, reverse, s->Tick, step < 0);
        if (due == ushort.MaxValue) due = Never;
        return (f & HasSideState) == 0 ? due : Math.Min(due, reverse != step < 0 ? s->Tick + 1 : Pack->Duration[t] - s->Tick);
    }

    [MethodImpl(Inline)]
    void SetDue(PackChunk* c, int entity, int due, int step)
    {
        var bit = 1ul << entity;
        if (due > ushort.MaxValue) { c->Finite &= ~bit; return; }
        c->Finite |= bit;
        c->Due[entity & 63] = (ushort)(Clock + Lead + step * due);
    }

    [MethodImpl(Optimized)]
    bool Redue<THost>(THost host, int entity, int step) where THost : struct, IPackHost
    {
        if (!Settled) Settle(host, entity);
        var p = Pack;
        var slots = host.SlotsOf(entity);
        int n = host.CountOf(entity), due = Never;
        bool stays = Lead == 0, acts = false, back = step < 0, runs = true;
        for (var i = 0; i < n; i++)
        {
            var s = slots + i;
            if (s->Timeline != 0 && ((byte)(s->Flags & ~Reverse) | s->Rate) == 0)
            {
                var at = p->At(s->Timeline - 1, s->Flags != 0, s->Tick, back);
                int calm = p->Calm[at];
                if (calm != ushort.MaxValue) due = Math.Min(due, calm);
                acts |= stays ? ((PackEdge)p->Edges[at] & PackEdge.Outside) != 0 : calm == 1;
                continue;
            }
            runs = false;
            var wait = Wait(s, step);
            due = Math.Min(due, wait);
            acts |= stays && Shows(s) && (s->Flags & Began) == 0 ? (p->EdgeOf(s->Timeline - 1, (s->Flags & Reverse) != 0, s->Tick, back) & PackEdge.Outside) != 0 : wait == 1;
        }
        for (var i = 0; stays && !(runs && !acts) && i < n; i++)
        {
            if (!acts && Shows(slots + i)) continue;
            PlaybackRules.Turn(ref slots[i], true);
            if (Stirred != null) Stirred[entity >> 6] |= 1ul << entity;
        }
        SetDue(Chunks + (entity >> 6), entity, stays ? due : due - 1, step);
        return acts;
    }

    [MethodImpl(Inline)]
    int Seat(ushort timeline, ushort tick, PlaybackFlags f, bool rated, bool back, ref PackEdge seen)
    {
        var p = Pack;
        var t = timeline - 1;
        if (p->Duration[t] == 0) return -1;
        var reverse = (f & Reverse) != 0;
        var shown = (f & Paused) == 0;
        var edge = p->EdgeOf(t, reverse, tick, back);
        if ((edge & PackEdge.Idles) != 0 && (rated || !shown)) return -1;
        if ((f & ReenterPending) != 0)
        {
            if (shown && (edge & PackEdge.Reenters) != 0) return -1;
        }
        else if ((f & Began) != 0 && (edge & (shown ? PackEdge.Begins : PackEdge.Fires)) != 0) return -1;
        else if (shown) seen |= (f & Began) != 0 ? edge : edge & ~PackEdge.Extra;
        if (!shown) return Empty;
        if (p->First[reverse ? t + p->Timelines : t] == 0)
        {
            Mixes = true;
            return -1;
        }
        return Take(p, t, reverse, tick);
    }

    [MethodImpl(Inline)]
    int Take(KindPack* p, int t, bool reverse, int tick)
    {
        if (Volatile.Read(ref p->Used[t]) == 0) p->Use(t);
        int cell = p->CellOf(t, reverse, tick, 0), v = reverse ? t + p->Timelines : t;
        if (!p->Marks(v, cell)) p->Claim(v, cell);
        return cell;
    }

    [MethodImpl(Optimized)]
    bool Seats(int count, Playback* hot, byte* at, int n, Playback* slots, int* cells, bool back, KindCrossing* copies, int samples, ref PackEdge seen)
    {
        var tie = n;
        for (var i = 0; samples != 0 && Pack->Ties != 0 && i < n; i++)
        {
            var s = slots + i;
            if (cells[i] != Empty && (Pack->EdgeOf(s->Timeline - 1, s->Flags != 0, s->Tick, back) & PackEdge.Ties) != 0) tie = Math.Min(tie, i);
        }
        for (var h = 0; h < count; h++)
        {
            var s = hot + h;
            int i = at[h];
            if (s->Timeline == 0 || !KindScore.Listed(s->Flags)) continue;
            PackEdge edge = 0;
            if (s->Rate == 0) cells[i] = Seat(s->Timeline, s->Tick, s->Flags, false, back, ref edge);
            else if ((s->Flags & (Began | Paused)) == (Began | Paused) || Pack->Duration[s->Timeline - 1] == 0 || (Pack->EdgeOf(s->Timeline - 1, (s->Flags & Reverse) != 0, s->Tick, back) & PackEdge.Idles) != 0) return false;
            if (cells[i] < 0) return false;
            if ((edge & PackEdge.Ties) != 0) tie = Math.Min(tie, i);
            seen |= edge;
        }
        if (samples == 0) return true;
        var room = stackalloc int[n];
        int first = 0, last = 0;
        for (var i = 0; i < samples; i++)
        {
            ref var copy = ref copies[i];
            if (copy.Timeline == 0 || !KindScore.Listed(copy.Flags)) continue;
            PackEdge edge = 0;
            var cell = Seat(copy.Timeline, copy.Tick, copy.Flags, true, back, ref edge);
            if (cell < 0 || copy.Substep == 0 && (edge & PackEdge.Ties) != 0 && copy.Slot > tie) return false;
            if (copy.Substep == 0) room[first++] = cell;
            seen |= edge;
        }
        for (var i = 0; i < n; i++)
            if (cells[i] != Empty) room[first++] = cells[i];
        for (; last < n; last++) cells[last] = last < first ? room[last] : Empty;
        return true;
    }

    [MethodImpl(Inline)]
    ushort Beside(Playback* s, bool back)
    {
        int tick = s->Tick + ((s->Flags & Reverse) != 0 != back ? -1 : 1), duration = Pack->Duration[s->Timeline - 1];
        return (ushort)(tick < 0 ? duration - 1 : tick == duration ? 0 : tick);
    }

    [MethodImpl(Inline)]
    void Lay(byte* cells, int column, int entity, int cell)
    {
        var at = column * 64 + (entity & 63);
        if (Pack->Wide) ((int*)cells)[at] = cell;
        else ((ushort*)cells)[at] = (ushort)cell;
    }

    [MethodImpl(Optimized)]
    bool Adopt<THost>(THost host, int entity, int step) where THost : struct, IPackHost
    {
        var w = entity >> 6;
        var bit = 1ul << entity;
        var packed = (Packed[w] & bit) != 0;
        if (!packed && host.Speaks(entity, Pack->Ties)) return false;
        var slots = host.SlotsOf(entity);
        var n = host.CountOf(entity);
        var saved = stackalloc Playback[n];
        var hot = stackalloc Playback[n];
        var at = stackalloc byte[n];
        var cells = stackalloc int[n];
        int count = 0, due = Never;
        var lazy = packed && !Settled && (Sides[w].Fixed & bit) == 0;
        bool rated = false, edge = false, live = false, back = step < 0, fits = true;
        for (var i = 0; i < n; i++)
        {
            var s = slots + i;
            var cell = Empty;
            cells[i] = cell;
            saved[i] = *s;
            if (s->Timeline == 0) continue;
            var t = s->Timeline - 1;
            if (lazy && Shows(s)) saved[i].Tick = s->Tick = (ushort)Pack->TickOf(t, (s->Flags & Reverse) != 0, cell = CellOf(entity, i), Lead);
            if ((s->Flags & ~Reverse) == 0 && s->Rate == 0 && Pack->Duration[t] != 0)
            {
                var reverse = s->Flags != 0;
                int calm = Pack->CalmOf(t, reverse, s->Tick, back);
                if (calm > 1 && Pack->First[reverse ? t + Pack->Timelines : t] != 0)
                {
                    s->Tick = Beside(s, back);
                    cells[i] = cell != Empty ? cell : Take(Pack, t, reverse, s->Tick);
                    if (calm != ushort.MaxValue) due = Math.Min(due, calm - 1);
                    live = true;
                    continue;
                }
            }
            hot[count] = *s;
            at[count++] = (byte)i;
            rated |= s->Rate != 0 && !PlaybackRules.Once(in *s);
            var side = (s->Flags & HasSideState) != 0;
            if (!side && Tls[t].Next == 0) continue;
            fits &= !side || s->Tick != 0 || (s->Flags & Reverse) != 0 == back;
            edge |= s->Tick + 1 >= Tls[t].Duration || s->Tick == 0;
        }
        var kept = edge && !rated ? Histories : 0;
        var items = stackalloc Slotted[kept];
        var rows = new Quiet<THost> { Host = host, Items = items, Room = kept, At = at };
        var none = default(NoPulseSink);
        PackEdge seen = 0;
        if (fits) live |= KindRules.TickEntity(in Still, hot, count, ref rows, entity, step, ref none);
        if (!fits || rows.Count > kept || !Seats(count, hot, at, n, slots, cells, back, rows.Copies, rows.Samples, ref seen))
        {
            Copy(saved, slots, n);
            return false;
        }
        for (var h = 0; h < count; h++) slots[at[h]] = hot[h];
        rows.Commit(entity);
        if (!live)
        {
            Playing[w] &= ~bit;
            if (packed) Leave(host, entity);
            return true;
        }
        var c = Chunks + w;
        Widen(host, c, n, Packed[w] == 0);
        for (var i = 0; i < c->Columns; i++) Lay(c->Cells, i, entity, i < n ? cells[i] : Empty);
        if (rows.Samples != 0) due = 1;
        for (var h = 0; h < count; h++) due = Math.Min(due, Wait(slots + at[h], step));
        SetDue(c, entity, due, step);
        if (!packed) c->Load += (ushort)n;
        if (due < Near) c->Near |= bit;
        else (c->Near, c->Dirty) = (c->Near & ~bit, c->Dirty | bit);
        var d = Sides + w;
        if (rows.Samples != 0)
        {
            d->Fixed |= bit;
            if (KindRules.Depth(rows.Copies, rows.Samples) > 1) (d->Deep, Deepens) = (d->Deep | bit, true);
        }
        else d->Fixed &= ~bit;
        if ((seen & (PackEdge.Outside | PackEdge.Extra)) != 0) Tells[w] |= bit;
        Packed[w] |= bit;
        return true;
    }

    [MethodImpl(Inline)]
    internal void Leave<THost>(THost host, int entity) where THost : struct, IPackHost
    {
        var c = Chunks + (entity >> 6);
        var bit = 1ul << entity;
        Packed[entity >> 6] &= ~bit;
        c->Finite &= ~bit;
        c->Near &= ~bit;
        Sides[entity >> 6].Deep &= ~bit;
        Sides[entity >> 6].Fixed &= ~bit;
        c->Load -= (ushort)host.CountOf(entity);
    }

    internal int Crossed<THost>(THost host, int entity, KindCrossing* into, out bool cold) where THost : struct, IPackHost
    {
        var slots = host.SlotsOf(entity);
        int n = host.CountOf(entity), from = n, count = 0, depth = 1;
        var copies = host.Copies(entity, out var samples);
        cold = samples != 0 || host.Bounds(entity);
        for (var i = 0; i < n; i++)
        {
            if (slots[i].Timeline == 0) continue;
            if (slots[i].Rate != 0 && !PlaybackRules.Once(in slots[i])) (cold, from) = (true, Math.Min(from, i));
            cold |= (slots[i].Flags & (Began | ReenterPending)) == Began;
        }
        if (samples != 0) (from, depth) = (Math.Min(from, copies[0].Slot), KindRules.Depth(copies, samples));
        for (var i = 0; i < from; i++) Push(slots, i);
        for (var j = 0; j < depth; j++)
            for (int i = from, at = 0; i < n; i++)
            {
                if (j == 0) Push(slots, i);
                for (; at < samples && copies[at].Slot <= i; at++)
                    if (copies[at].Timeline != 0 && copies[at].Substep == j && KindScore.Listed(copies[at].Flags) && (copies[at].Flags & ReenterPending) == 0) into[count++] = copies[at];
            }
        return count;

        void Push(Playback* slots, int i)
        {
            var s = slots + i;
            if (Shows(s) && (s->Flags & ReenterPending) == 0)
                into[count++] = new() { Timeline = s->Timeline, Tick = s->Tick, Flags = s->Flags, Slot = (byte)i };
        }
    }

    void Deepen<THost>(THost host, PackChunk* c, int word) where THost : struct, IPackHost
    {
        var d = Sides + word;
        d->Depth = 0;
        var rows = stackalloc KindCrossingRow[64];
        for (var bits = d->Deep; bits != 0; bits &= bits - 1)
        {
            var e = Tz(bits);
            rows[e] = new() { Items = host.Copies((word << 6) + e, out var samples), Count = (ushort)samples };
            d->Depth = Math.Max(d->Depth, KindRules.Depth(rows[e].Items, samples) - 1);
        }
        if (d->Depth == 0) return;
        var wide = Pack->Wide;
        int size = wide ? 256 : 128, need = d->Depth * c->Columns * size;
        if (need > d->Room)
        {
            host.Give(d->Below);
            Interlocked.Add(ref Bytes, need - d->Room);
            d->Below = (byte*)host.Take((nuint)need);
            d->Room = need;
        }
        if (wide) Flood((int*)d->Below, Empty, need / 4);
        else Flood((ushort*)d->Below, (ushort)Empty, need / 2);
        for (var bits = d->Deep; bits != 0; bits &= bits - 1)
        {
            var e = Tz(bits);
            for (var i = 0; i < rows[e].Count; i++)
            {
                ref var copy = ref rows[e].Items[i];
                if (copy.Timeline == 0 || copy.Substep == 0 || !KindScore.Listed(copy.Flags) || (copy.Flags & Paused) != 0) continue;
                var cell = Pack->CellOf(copy.Timeline - 1, (copy.Flags & Reverse) != 0, copy.Tick, 0);
                Lay(d->Below, (copy.Substep - 1) * c->Columns + copy.Slot, e, cell);
            }
        }
    }

    void Now(byte* cells, int columns, byte* into, ulong rows)
    {
        var p = Pack;
        for (; rows != 0; rows &= rows - 1)
        {
            var e = Tz(rows);
            for (var w = 0; w < p->Words; w++)
                if (p->Wide) PackKernels.One((int*)cells + e, columns, in p->Word[w], p->Frame + (nint)w * p->Cells, (ushort*)into + w * 256 + e);
                else PackKernels.One((ushort*)cells + e, columns, in p->Word[w], p->Frame + (nint)w * p->Cells, (ushort*)into + w * 256 + e);
            for (var f = 0; f < p->Floats; f++)
            {
                var sum = -0f;
                for (var i = 0; i < columns; i++) sum += p->Rise[(nint)f * p->Cells + (p->Wide ? ((int*)cells)[i * 64 + e] : ((ushort*)cells)[i * 64 + e])];
                ((float*)(into + p->Words * 512))[f * 64 + e] = sum;
            }
        }
    }

    [MethodImpl(Inline)]
    internal int CellOf(int entity, int slot)
    {
        var at = slot * 64 + (entity & 63);
        var cells = Chunks[entity >> 6].Cells;
        return Pack->Wide ? ((int*)cells)[at] : ((ushort*)cells)[at];
    }

    bool IsCrowded()
    {
        var missing = Crowded ? CrowdRows * 3 / 4 : CrowdRows;
        for (var w = 0; w < Words && missing > 0; w++) missing -= Pop(Playing[w]);
        return missing <= 0;
    }

    internal void Recount<THost>(THost host) where THost : struct, IPackHost
    {
        Counts++;
        _base = -1;
        Pack->Unmark();
        for (var w = 0; w < Words; w++)
            for (var bits = Packed[w] & ~Sides[w].Fixed; bits != 0; bits &= bits - 1)
            {
                var e = (w << 6) + Tz(bits);
                var slots = host.SlotsOf(e);
                for (int i = 0, n = host.CountOf(e); i < n; i++)
                {
                    if (!Shows(slots + i)) continue;
                    var t = slots[i].Timeline - 1;
                    if (Pack->Used[t] == 0) Pack->Set(t);
                    Pack->Mark((slots[i].Flags & Reverse) != 0 ? t + Pack->Timelines : t, CellOf(e, i));
                }
            }
    }

    [MethodImpl(Optimized)]
    internal void Repack<THost>(THost host, int step, int first, int end) where THost : struct, IPackHost
    {
        var to = (ushort)(Clock + Lead);
        for (var w = first; w < end; w++)
        {
            var c = Chunks + w;
            var packed = Packed[w];
            var todo = Tries[w] & Playing[w] & ~packed;
            if (Tries[w] != 0) Tries[w] = 0;
            if (!Crowded || Pop(Playing[w]) < (packed != 0 ? FewRows / 2 : FewRows))
            {
                for (var bits = packed; bits != 0; bits &= bits - 1)
                {
                    var e = (w << 6) + Tz(bits);
                    if (!Settled) Settle(host, e);
                    if (Lead == 0 && (Sides[w].Fixed >> e & 1) == 0) host.Turn(e);
                    Leave(host, e);
                }
                continue;
            }
            var d = Sides + w;
            if (packed != 0)
            {
                if (Turned == Step)
                {
                    c->Live = false;
                    for (var bits = packed & ~d->Fixed; bits != 0; bits &= bits - 1)
                        if (Redue(host, (w << 6) + Tz(bits), step)) todo |= bits & 0ul - bits;
                }
                else if (c->Finite != 0) todo |= PackKernels.Equal(c->Due, to) & c->Finite & packed;
                todo |= d->Fixed & packed;
            }
            if (todo == 0) continue;
            if (Stirred != null) Stirred[w] |= todo;
            for (var bits = todo; bits != 0; bits &= bits - 1)
            {
                var e = (w << 6) + Tz(bits);
                if (!Adopt(host, e, step) && (Packed[w] >> e & 1) != 0) Leave(host, e);
            }
            if (Deepens && d->Deep != 0) Deepen(host, c, w);
        }
    }

    internal void Widen<THost>(THost host, PackChunk* c, int columns, bool empty) where THost : struct, IPackHost
    {
        var d = Sides + (c - Chunks);
        if (empty) (c->Columns, c->Dirty, c->Near, c->Finite, d->Fixed) = (0, 0, 0, 0, 0);
        if (columns <= c->Columns) return;
        var stride = Pack->Wide ? 256 : 128;
        if (columns > d->Capacity)
        {
            var capacity = Math.Max(columns, d->Capacity + d->Capacity / 2);
            var due = (ushort*)host.Take((nuint)(128 + capacity * stride));
            if (c->Due != null) Copy((byte*)c->Due, (byte*)due, 128 + c->Columns * stride);
            Interlocked.Add(ref Bytes, (long)(capacity - d->Capacity) * stride + (c->Due == null ? 128 : 0));
            host.Give(c->Due);
            c->Due = due;
            c->Cells = (byte*)due + 128;
            d->Capacity = capacity;
        }
        int from = c->Columns * 64, count = (columns - c->Columns) * 64;
        if (Pack->Wide) Flood((int*)c->Cells + from, Empty, count);
        else Flood((ushort*)c->Cells + from, (ushort)Empty, count);
        c->Columns = (ushort)columns;
    }

    [MethodImpl(Optimized)]
    internal void Refill<THost>(THost host, int first, int end) where THost : struct, IPackHost
    {
        var p = Pack;
        for (var w = first; w < end; w++)
        {
            var c = Chunks + w;
            var packed = Packed[w];
            var dirty = c->Dirty & packed;
            if (c->Dirty != 0) c->Dirty = 0;
            if (packed == 0 || p->Record == 0 || c->Load < AheadLoad * Pop(packed))
            {
                if (c->Live) c->Live = false;
                continue;
            }
            var tick = Step - w & Ahead - 1;
            var ready = c->Live && Step - c->From < Ahead;
            if (tick != 0 && !ready && Pop(dirty) < Burst) { c->Live = false; continue; }
            if (tick == 0 || !ready)
            {
                dirty = packed;
                c->From = Step - tick;
                c->Live = true;
                if (c->Window == null)
                {
                    c->Window = (byte*)host.Take((nuint)(Ahead * p->Record));
                    Interlocked.Add(ref Bytes, Ahead * (long)p->Record);
                }
            }
            var near = c->Near & packed;
            if (dirty != 0) Look(host, c, w, dirty, tick, dirty == packed);
            if (near != 0) Now(c->Cells, c->Columns, c->Window + (nint)(Step - c->From) * p->Record, near);
        }
    }

    [MethodImpl(Optimized)]
    void Look<THost>(THost host, PackChunk* c, int word, ulong rows, int tick, bool whole) where THost : struct, IPackHost
    {
        var p = Pack;
        var record = p->Record;
        var starts = stackalloc int[64 * PlaybackTable.MaxSlots];
        var counts = stackalloc int[64];
        for (var bits = rows; bits != 0; bits &= bits - 1)
        {
            var e = Tz(bits);
            var n = counts[e] = host.CountOf((word << 6) + e);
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

    [MethodImpl(Inline)]
    void Gather<TCell>(TCell* cells, int columns, byte* record, ulong lanes = ~0ul) where TCell : unmanaged
    {
        var p = Pack;
        for (var w = 0; w < p->Words; w++)
            if ((lanes >> 4 * w & 15) != 0) PackKernels.Gather(cells, columns, in p->Word[w], p->Frame + (nint)w * p->Cells, (ushort*)record + w * 256);
        for (var f = 0; f < p->Floats; f++)
            if ((lanes >> 4 * p->Words + 2 * f & 3) != 0) PackKernels.Gather(cells, columns, p->Rise + (nint)f * p->Cells, (float*)(record + p->Words * 512) + f * 64);
    }
}
