#if TL_JIT
using System.Runtime.Intrinsics.X86;
#endif
using static Tl.KindStore;
using static Tl.PlaybackFlags;
using static Tl.KindPack;

namespace Tl;

[Flags]
internal enum PackEdge : byte { Begins = 1, Reenters = 2, Outside = 4, Idles = 8, Fires = 16, Ties = 32, Extra = 64, Holds = 128 }

internal unsafe interface IPackHost
{
    Playback* SlotsOf(int row, out int count);
    bool Speaks(int row, ulong kinds);
    bool Bounds(int row);
    MotionHistory HistoryOf(int row, int slot);
    void SetHistory(int row, int slot, in MotionHistory history);
    bool Runs(int row, int slot, int by);
    void Count(int row);
    void ClearSlot(int row, int slot);
    bool Phases { get; }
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
    internal int From, Kept, Stirred;
    internal ushort Columns, Load, Lanes, Laid;
    internal bool Live;
}

internal unsafe struct PackSide
{
    internal int* Below;
    internal ulong Deep, Fixed, Runs;
    internal int Depth, Room, Capacity, Span;
}

internal unsafe struct KindBlocks
{
    const int Near = 4, Histories = 16, Never = 1 << 20, AheadLoad = 12, Burst = 16;
    internal KindPack* Pack;
    internal PackChunk* Chunks;
    internal PackSide* Sides;
    internal ulong* Packed, Tries, Tells, Playing, Stirred;
    internal int* Where;
    internal KindTables Still;
    internal LibraryTimeline* Tls;
    internal int Words, Step, Turned, Lead, FewRows, CrowdRows;
    internal ushort Clock;
    internal bool Mixes, Deepens, Crowded, Settled;
    bool _laps;
    internal long Bytes;
    long _first, _later;
    internal ulong Keeps;
    byte* _kept;
    int _keptLanes;

    internal void Open<THost>(THost host, KindPack* pack, ulong* packed, int words) where THost : struct, IPackHost
    {
        Pack = pack;
        Packed = packed;
        Words = words;
        var bytes = (nuint)words * (nuint)(16 + sizeof(PackChunk) + sizeof(PackSide));
        Chunks = (PackChunk*)host.Take(bytes);
        Flood((byte*)Chunks, default, (int)bytes);
        Sides = (PackSide*)(Chunks + words);
        for (var w = 0; w < words; w++) Chunks[w].Lanes = 64;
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
        this = new() { FewRows = FewRows, CrowdRows = CrowdRows, Step = Step, Turned = Turned, Mixes = Mixes };
    }

    internal void Retry()
    {
        if (Tries != null) Flood(Tries, ~0ul, Words);
    }

    internal void Forget(int w)
    {
        (Chunks[w].Load, Chunks[w].Laid, Chunks[w].Finite, Chunks[w].Near, Sides[w].Deep, Sides[w].Fixed, Chunks[w].Live) = (0, 0, 0, 0, 0, 0, false);
        (Packed[w], Tries[w], Tells[w]) = (0, ~0ul, 0);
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
        for (int w = 0, load = 0; host.Phases && w < Words && load <= 10 * p->Timelines; w++)
            if (Packed[w] != 0 && (load += Chunks[w].Load) > 10 * p->Timelines) p->Aim();
        Step++;
        if (by == 0 || back != p->Backward || _laps != Still.Handovers) Turned = Step;
        _laps = Still.Handovers;
        Lead = by;
        for (var w = 0; Deepens && w < Words; w++) Sides[w].Deep = 0;
        Deepens = false;
        Still.KindCount = 0;
        Still.PulseBase = null;
        if (Keeps != (ulong)_later) Keep(host);
        _first = _later = 0;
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

    internal ulong Share(ulong lanes, long asker)
    {
        if (Volatile.Read(ref _first) == asker || Interlocked.CompareExchange(ref _first, asker, 0) is var first && (first == 0 || first == asker)) return lanes;
        for (long old = Volatile.Read(ref _later), mine = (long)lanes, seen; (old | mine) != old; old = seen)
            if ((seen = Interlocked.CompareExchange(ref _later, old | mine, old)) == old) break;
        return lanes;
    }

    [MethodImpl(Inline)]
    internal readonly bool Reads(int word) => Packed[word] == 0 || Step - Chunks[word].From < Ahead;

    [MethodImpl(Inline)]
    internal readonly bool Leads(int word) => Chunks[word].Live && Reads(word);

    readonly int Since(int word) => Step - (word >> 1) - (word << 4) & Ahead - 1;

    [MethodImpl(Optimized)]
    internal byte* Totals(int word, ulong lanes, byte* scratch)
    {
        var c = Chunks + word;
        if (Leads(word))
        {
            var line = LineOf(c);
            Fetch(c, word + 1);
            if (c->Lanes * Pack->Size == Pack->Record) return line;
            Pack->Spell(line, c->Lanes, lanes, scratch);
            return scratch;
        }
        var kept = _kept + (nint)word * _keptLanes * 128;
        if (c->Kept == Step && (lanes & ~Keeps) == 0)
        {
            for (var m = Keeps; m != 0; m &= m - 1, kept += 128)
                if ((lanes & m & 0ul - m) != 0) PackKernels.Line(kept, scratch + Tz(m) * 128);
            return scratch;
        }
        Fetch(c, word + 1);
        if (Pack->Narrow) Pack->Gather((ushort*)c->Window, c->Laid, c->Lanes, scratch, Packed[word], lanes | Keeps, Step - c->From + Pack->Base);
        else Pack->Gather((int*)c->Window, c->Laid, c->Lanes, scratch, Packed[word], lanes | Keeps, Step - c->From + Pack->Base);
        if ((Keeps & ~lanes) == 0) return scratch;
        for (var m = Keeps; m != 0; m &= m - 1, kept += 128) PackKernels.Line(scratch + Tz(m) * 128, kept);
        c->Kept = Step;
        return scratch;
    }

    [MethodImpl(Inline)]
    readonly byte* LineOf(PackChunk* c) => c->Window + (nint)(Step - c->From) * c->Lanes * Pack->Size;

    [MethodImpl(Inline)]
    readonly void Fetch(PackChunk* c, int next)
    {
        if (next < Words) Fetch(c[1].Live ? LineOf(c + 1) : c[1].Window);
    }

    [MethodImpl(Inline)]
    static void Fetch(byte* at)
    {
#if TL_JIT
        for (var i = 0; Sse.IsSupported && i < 512; i += 64) Sse.Prefetch0(at + i);
#endif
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
        var starts = d->Below + (level - 1) * c->Columns * c->Lanes;
        if (Pop(rows) > 15) p->Gather(starts, c->Columns, c->Lanes, scratch, rows, ~0ul, 0);
        else Flood((long*)scratch, default, p->Record / 8);
        for (; Pop(rows) is > 0 and < 16; rows &= rows - 1) p->Gather(starts + Tz(rows), c->Columns, c->Lanes, scratch, Tz(rows));
        return scratch;
    }

    [MethodImpl(Optimized)]
    internal void Settle<THost>(THost host, int entity) where THost : struct, IPackHost
    {
        if ((Sides[entity >> 6].Fixed >> entity & 1) != 0) return;
        var slots = host.SlotsOf(entity, out var n);
        for (var i = 0; i < n; i++)
            if (Shows(slots + i)) slots[i].Tick = (ushort)Pack->TickOf(slots[i].Timeline - 1, (slots[i].Flags & Reverse) != 0, CellOf(entity, i), Lead);
    }

    internal bool Moved<THost>(THost host, int entity) where THost : struct, IPackHost
    {
        var slots = host.SlotsOf(entity, out var n);
        for (var i = 0; i < n; i++)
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

        public readonly MotionHistory HistoryOf(int row, int slot) => Host.HistoryOf(row, At[slot]);

        internal readonly MotionHistory Left(int row, int slot)
        {
            for (var i = 0; i < Count; i++)
                if (Items[i].Slot == At[slot]) return Items[i].History;
            return HistoryOf(row, slot);
        }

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
                var slot = Host.SlotsOf(row, out _) + Items[i].Slot;
                if (slot->Timeline == 0) *slot = default;
            }
        }
    }

    internal static bool Shows(Playback* s) => s->Timeline != 0 && s->Rate == 0 && KindScore.Listed(s->Flags) && (s->Flags & Paused) == 0;

    int Held(Playback* s)
    {
        var t = s->Timeline - 1;
        var reverse = (s->Flags & Reverse) != 0;
        var known = t >= 0 && t < Pack->Timelines && s->Tick < Pack->Duration[t];
        if (!Shows(s)) return known && (s->Flags & Paused) != 0 && (Pack->EdgeOf(t, reverse, s->Tick, Pack->Backward) & PackEdge.Idles) != 0 ? -1 : Empty;
        return known && Pack->First[reverse ? t + Pack->Timelines : t] != 0 ? Pack->CellOf(t, reverse, s->Tick, 0) : -1;
    }

    [MethodImpl(Inline)]
    readonly bool Counts(Playback* s)
        => Still.Handovers && ((s->Flags & HasSideState) != 0 ? Tls[s->Timeline - 1].Loop != 0 : Pack->Rounds && Tls[s->Timeline - 1].Loop > 1);

    [MethodImpl(Inline)]
    readonly int Lap(Playback* s, bool back)
        => !Counts(s) ? Never : (s->Flags & Reverse) != 0 == back ? Pack->Duration[s->Timeline - 1] - s->Tick : Math.Max(1, (int)s->Tick);

    bool Fresh<THost>(in Quiet<THost> rows, int row, Playback* hot, int count, bool back) where THost : struct, IPackHost
    {
        for (var i = 0; i < count + rows.Samples; i++)
        {
            var s = i < count ? hot[i] : rows.Copies[i - count].AsPlayback();
            if (s.Timeline != 0 && s.Rate == 0 && s.Tick == 0 && (s.Flags & Reverse) != 0 != back && KindScore.Listed(s.Flags) && Counts(&s)
                && (i >= count || rows.Left(row, i).Before(s.Timeline, 0) != s.Timeline)) return true;
        }
        return false;
    }

    [MethodImpl(Inline)]
    static int Gap(int calm) => calm == ushort.MaxValue ? Never : calm;

    [MethodImpl(Inline)]
    int Wait(Playback* s, int step, bool runs)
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
        int due = Gap(Pack->CalmOf(t, reverse, s->Tick, step < 0));
        if (runs && (f & HasSideState) != 0 && Tls[t].Loop != 0 && reverse == step < 0) return due;
        due = Math.Min(due, Lap(s, step < 0));
        return (f & HasSideState) == 0 ? due : Math.Min(due, reverse == step < 0 ? Pack->Duration[t] - s->Tick : Pack->Holds && s->Tick != 0 ? s->Tick : s->Tick + 1);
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
        var slots = host.SlotsOf(entity, out var n);
        var due = Never;
        bool stays = Lead == 0, acts = false, back = step < 0, runs = true;
        for (var i = 0; i < n; i++)
        {
            var s = slots + i;
            if (s->Timeline != 0 && ((byte)(s->Flags & ~Reverse) | s->Rate) == 0)
            {
                var at = p->At(s->Timeline - 1, s->Flags != 0, s->Tick, back);
                int lap = Lap(s, back), calm = Math.Min(lap, Gap(p->Calm[at]));
                due = Math.Min(due, calm);
                acts |= stays ? ((PackEdge)p->Edges[at] & PackEdge.Outside) != 0 || s->Tick == 0 && lap == 1 : calm == 1;
                continue;
            }
            runs = false;
            var wait = Wait(s, step, (Sides[entity >> 6].Runs >> entity & 1) != 0);
            due = Math.Min(due, wait);
            acts |= stays && Shows(s) && (s->Flags & Began) == 0 ? (p->EdgeOf(s->Timeline - 1, (s->Flags & Reverse) != 0, s->Tick, back) & ((s->Flags & HasSideState) != 0 ? PackEdge.Outside | PackEdge.Holds : PackEdge.Outside)) != 0 || s->Tick == 0 && Lap(s, back) == 1 : wait == 1;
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
        if ((edge & PackEdge.Idles) != 0 && (rated || !shown) || (edge & PackEdge.Holds) != 0 && (f & HasSideState) != 0) return -1;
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
        return p->CellOf(t, reverse, tick, 0);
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
            else if ((s->Flags & (Began | Paused)) == (Began | Paused) || Pack->Duration[s->Timeline - 1] == 0
                || (Pack->EdgeOf(s->Timeline - 1, (s->Flags & Reverse) != 0, s->Tick, back) & ((s->Flags & HasSideState) != 0 ? PackEdge.Idles | PackEdge.Holds : PackEdge.Idles)) != 0) return false;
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

    bool SharesSetter(Playback* slots, int count, KindCrossing* copies = null, int samples = 0)
    {
        ulong paced = 0, once = 0, twice = 0;
        int cursor = 0;
        for (var i = 0; Pack->Setters != 0 && i < count; i++)
        {
            ref var s = ref slots[i];
            ulong kinds = 0;
            if (s.Timeline != 0 && (s.Flags & (Paused | Ended)) == 0)
            {
                kinds = Still.Sec.Timelines[s.Timeline - 1].KindMask & Pack->Setters;
                if (KindRules.Paced(in s)) paced |= kinds;
            }
            while (cursor < samples && copies[cursor].Slot == i)
            {
                ref var cross = ref copies[cursor++];
                if (cross.Timeline == 0 || !KindScore.Listed(cross.Flags)) continue;
                var crossed = Still.Sec.Timelines[cross.Timeline - 1].KindMask & Pack->Setters;
                kinds |= crossed;
                paced |= crossed;
            }
            twice |= once & kinds;
            once |= kinds;
        }
        return (paced & twice) != 0;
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
        var at = column * Chunks[entity >> 6].Lanes + (entity & 63);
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
        var slots = host.SlotsOf(entity, out var n);
        var saved = stackalloc Playback[n];
        var hot = stackalloc Playback[n];
        var at = stackalloc byte[n];
        var cells = stackalloc int[n];
        int count = 0, due = Never;
        var lazy = packed && !Settled && (Sides[w].Fixed & bit) == 0;
        bool rated = false, edge = false, live = false, back = step < 0;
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
                var calm = Math.Min(Lap(s, back), Gap(Pack->CalmOf(t, reverse, s->Tick, back)));
                if (calm > 1 && Pack->First[reverse ? t + Pack->Timelines : t] != 0)
                {
                    s->Tick = Beside(s, back);
                    cells[i] = cell != Empty ? cell : Pack->CellOf(t, reverse, s->Tick, 0);
                    due = Math.Min(due, calm - 1);
                    live = true;
                    continue;
                }
            }
            hot[count] = *s;
            at[count++] = (byte)i;
            if (KindRules.Paced(in *s))
            {
                if (!rated && SharesSetter(slots, n))
                {
                    Copy(saved, slots, i + 1);
                    return false;
                }
                rated = true;
            }
            if ((s->Flags & HasSideState) == 0 && Tls[t].Next == 0 && !Counts(s)) continue;
            edge |= s->Tick + 1 >= Tls[t].Duration || s->Tick == 0;
        }
        var kept = edge && !rated ? Histories : 0;
        var items = stackalloc Slotted[kept];
        var rows = new Quiet<THost> { Host = host, Items = items, Room = kept, At = at };
        var none = default(NoPulseSink);
        PackEdge seen = 0;
        live |= KindRules.TickEntity(in Still, hot, count, ref rows, entity, step, ref none);
        if (rows.Count > kept || Still.Handovers && Pack->Setters != 0 && Fresh(in rows, entity, hot, count, back) || !Seats(count, hot, at, n, slots, cells, back, rows.Copies, rows.Samples, ref seen))
        {
            Copy(saved, slots, n);
            return false;
        }
        for (var h = 0; h < count; h++) slots[at[h]] = hot[h];
        if (rated && SharesSetter(slots, n, rows.Copies, rows.Samples))
        {
            Copy(saved, slots, n);
            return false;
        }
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
        var runs = true;
        for (var h = 0; h < count; h++)
        {
            var s = slots + at[h];
            var run = (s->Flags & HasSideState) == 0 || Tls[s->Timeline - 1].Loop == 0 || Still.Handovers && host.Runs(entity, at[h], Lead);
            runs &= run;
            due = Math.Min(due, Wait(s, step, run));
        }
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
        d->Runs = runs ? d->Runs | bit : d->Runs & ~bit;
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
        host.SlotsOf(entity, out var count);
        c->Load -= (ushort)count;
        host.Count(entity);
    }

    internal int Crossed<THost>(THost host, int entity, KindCrossing* into, out bool cold) where THost : struct, IPackHost
    {
        var slots = host.SlotsOf(entity, out var n);
        int from = n, count = 0, depth = 1;
        var copies = host.Copies(entity, out var samples);
        cold = samples != 0 || host.Bounds(entity);
        for (var i = 0; i < n; i++)
        {
            if (slots[i].Timeline == 0) continue;
            if (KindRules.Paced(in slots[i])) (cold, from) = (true, Math.Min(from, i));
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
        var need = d->Depth * c->Columns * c->Lanes + 8;
        if (need > d->Room)
        {
            host.Give(d->Below);
            Interlocked.Add(ref Bytes, 4L * (need - d->Room));
            d->Below = (int*)host.Take(4 * (nuint)need);
            d->Room = need;
        }
        Flood(d->Below, Ahead, need);
        for (var bits = d->Deep; bits != 0; bits &= bits - 1)
        {
            var e = Tz(bits);
            for (var i = 0; i < rows[e].Count; i++)
            {
                ref var copy = ref rows[e].Items[i];
                if (copy.Timeline == 0 || copy.Substep == 0 || !KindScore.Listed(copy.Flags) || (copy.Flags & Paused) != 0) continue;
                d->Below[((copy.Substep - 1) * c->Columns + copy.Slot) * c->Lanes + e] = Pack->PlaceOf(copy.Timeline - 1, (copy.Flags & Reverse) != 0, copy.Tick);
            }
        }
    }

    [MethodImpl(Inline)]
    internal int CellOf(int entity, int slot) => Pack->CellAt(Chunks[entity >> 6].Cells, slot * Chunks[entity >> 6].Lanes + (entity & 63));

    void Blank(byte* cells, int from, int count)
    {
        if (Pack->Wide) Flood((int*)cells + from, Empty, count);
        else Flood((ushort*)cells + from, (ushort)Empty, count);
    }

    internal void Fill(int rows) => Crowded = rows >= (Crowded ? CrowdRows * 3 / 4 : CrowdRows);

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
                if (c->Cells == null && Turned == Step) Restore(host, w);
                if (Turned == Step)
                {
                    c->From = Step - Ahead;
                    for (var bits = packed & ~d->Fixed; bits != 0; bits &= bits - 1)
                        if (Redue(host, (w << 6) + Tz(bits), step)) todo |= bits & 0ul - bits;
                }
                else if (c->Finite != 0) todo |= PackKernels.Equal(c->Due, to) & c->Finite & packed;
                if (c->Near != 0) todo |= d->Fixed & packed;
            }
            if (todo == 0) continue;
            if (packed != 0 && c->Cells == null) Restore(host, w);
            c->Stirred = Step;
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
        var stride = c->Lanes * (Pack->Wide ? 4 : 2);
        if (columns > d->Capacity)
        {
            var capacity = Math.Max(columns, d->Capacity + d->Capacity / 2);
            var due = (ushort*)host.Take((nuint)(192 + capacity * stride));
            if (c->Due != null) Copy((byte*)c->Due, (byte*)due, 128 + c->Columns * stride);
            Interlocked.Add(ref Bytes, (long)(capacity - d->Capacity) * stride + (c->Due == null ? 128 : 0));
            host.Give(c->Due);
            c->Due = due;
            c->Cells = (byte*)due + 128;
            d->Capacity = capacity;
        }
        Blank(c->Cells, c->Columns * c->Lanes, (columns - c->Columns) * c->Lanes + 8);
        c->Columns = (ushort)columns;
    }

    void Restore<THost>(THost host, int w) where THost : struct, IPackHost
    {
        var c = Chunks + w;
        int columns = c->Columns;
        c->Columns = 0;
        Widen(host, c, columns, false);
        for (var bits = Packed[w]; bits != 0; bits &= bits - 1)
        {
            var e = (w << 6) + Tz(bits);
            var slots = host.SlotsOf(e, out var n);
            for (var i = 0; i < n; i++)
                if (Shows(slots + i)) Lay(c->Cells, i, e, Pack->First[Pack->LineOf(slots + i) - 1] + slots[i].Tick);
        }
    }

    void Drop<THost>(THost host, PackChunk* c) where THost : struct, IPackHost
    {
        var due = c->Finite == 0 ? null : (ushort*)host.Take(128);
        if (due != null) Copy(c->Due, due, 64);
        Interlocked.Add(ref Bytes, -(long)Sides[c - Chunks].Capacity * c->Lanes * (Pack->Wide ? 4 : 2) - (due == null ? 128 : 0));
        host.Give(c->Due);
        c->Due = due;
        c->Cells = null;
        Sides[c - Chunks].Capacity = 0;
    }

    [MethodImpl(Optimized)]
    internal void Refill<THost>(THost host, int first, int end) where THost : struct, IPackHost
    {
        var p = Pack;
        var room = stackalloc byte[p->Record];
        for (var w = first; w < end; w++)
        {
            var c = Chunks + w;
            var d = Sides + w;
            ulong packed = Packed[w], dirty = c->Dirty & packed, near = c->Near & packed;
            if (c->Dirty != 0) c->Dirty = 0;
            if (packed == 0) continue;
            int tick = Since(w), record = c->Lanes * p->Size;
            var live = c->Load >= AheadLoad * Pop(packed) && (tick == 0 || c->Live || Pop(dirty) >= Burst);
            if (tick == 0 || !Reads(w) || live != c->Live || !live && c->Laid != c->Columns)
            {
                var need = live ? Ahead * record + 256 : (Pack->Narrow ? 2 : 4) * c->Columns * c->Lanes + 32;
                if (need > d->Span || 2 * need < d->Span)
                {
                    host.Give(c->Window);
                    c->Window = (byte*)host.Take((nuint)need);
                    Interlocked.Add(ref Bytes, need - d->Span);
                    d->Span = need;
                }
                if (!live || !c->Live) Flood((long*)c->Window, default, need / 8);
                if (host.Phases && c->Cells != null && near == 0 && d->Fixed == 0 && Step - c->Stirred >= Ahead) Drop(host, c);
                (c->From, c->Live, c->Laid, dirty) = (Step - tick, live, c->Columns, packed);
                if (w + 33 < Words)
                {
                    var next = c + 33 - 2 * (w & 1);
                    Fetch(next->Cells);
                    Fetch(next->Window);
                }
            }
            if (live && dirty != 0) Look(host, w, dirty, tick);
            if (!live) near |= dirty;
            if (near != 0) Lay(host, w, near, room);
        }
    }

    [MethodImpl(Optimized)]
    void Lay<THost>(THost host, int w, ulong rows, byte* room) where THost : struct, IPackHost
    {
        var c = Chunks + w;
        int since = Step - c->From, columns = c->Laid, lanes = c->Lanes, less = since + Pack->Base;
        if (!c->Live && Where != null && c->Cells != null && Pack->Narrow && rows == Packed[w])
        {
            var cells = (ushort*)c->Cells;
            var gap = less - Pack->Shift;
            for (var i = 0; i < columns * lanes; i++) ((ushort*)c->Window)[i] = (ushort)(Where[cells[i]] - gap);
            return;
        }
        var starts = stackalloc int[c->Columns + 8];
        for (var bits = rows; bits != 0; bits &= bits - 1)
        {
            var e = Tz(bits);
            var n = Starts(host, c, (w << 6) + e, starts);
            if (c->Live) Pack->Gather(starts, n, 1, room, e);
            else
                for (int i = 0, at = e; i < columns; i++, at += lanes)
                {
                    var start = i < n ? starts[i] - less : 0;
                    if (Pack->Narrow) ((ushort*)c->Window)[at] = (ushort)start;
                    else ((int*)c->Window)[at] = start;
                }
        }
        if (c->Live) Pack->Lay(room, c->Window + (nint)since * lanes * Pack->Size, lanes, rows);
    }

    [MethodImpl(Optimized)]
    int Starts<THost>(THost host, PackChunk* c, int entity, int* to) where THost : struct, IPackHost
    {
        var slots = host.SlotsOf(entity, out var count);
        if (host.Phases && (Sides[entity >> 6].Fixed >> entity & 1) == 0) return PackKernels.Starts(Pack, slots, count, to);
        count = Math.Min(c->Columns, count);
        int n = 0, at = entity & 63, shift = Pack->Shift;
        if (Where != null && !Pack->Wide)
        {
            for (var cell = (ushort*)c->Cells + at; n < count; cell += c->Lanes) to[n++] = Where[*cell] + shift;
            return n;
        }
        for (; count > 0; count--, at += c->Lanes)
        {
            var cell = Pack->CellAt(c->Cells, at);
            if (cell != Empty) to[n++] = Where != null ? Where[cell] + shift : Pack->PlaceOf(cell);
        }
        return n;
    }

    [MethodImpl(Optimized)]
    void Look<THost>(THost host, int word, ulong rows, int tick) where THost : struct, IPackHost
    {
        var p = Pack;
        var c = Chunks + word;
        int columns = c->Columns, lanes = c->Lanes, record = lanes * p->Size;
        var starts = stackalloc int[8 * columns + 8];
        var counts = stackalloc int[8];
        var memory = stackalloc byte[64 * Ahead + 64];
        var lines = (byte*)((nint)memory + 63 & ~63);
        for (var g = 0; g < lanes; g += 8)
        {
            int mask = (int)(rows >> g) & 255, all = (int)(Packed[word] >> g) & 255;
            if (mask == 0) continue;
            for (var bits = ~all & 255; bits != 0; bits &= bits - 1) Flood((long*)(lines + Tz((ulong)bits) * 8 * Ahead), 0, Ahead);
            for (var bits = mask; bits != 0; bits &= bits - 1)
            {
                var e = Tz((ulong)bits);
                counts[e] = Starts(host, c, (word << 6) + g + e, starts + e * columns);
            }
            var into = c->Window + (nint)tick * record;
            for (var w = 0; w < p->Words; w++)
            {
                for (var bits = mask; bits != 0; bits &= bits - 1)
                {
                    var e = Tz((ulong)bits);
                    PackKernels.Ahead(starts + e * columns, counts[e], in p->Word[w], p->Spans + (nint)w * p->SpanCells, (ushort*)lines + e * 4 * Ahead);
                }
                for (var used = p->Held >> 4 * w & 15; used != 0; used &= used - 1, into += 2 * lanes)
                    PackKernels.Turn((ushort*)lines + Tz(used) * Ahead, into + 2 * g, record, Ahead - tick, mask == all ? 255 : mask);
            }
            for (var f = 0; f < p->Floats; f++, into += 4 * lanes)
                for (var bits = mask; bits != 0; bits &= bits - 1)
                {
                    var e = Tz((ulong)bits);
                    PackKernels.Ahead(starts + e * columns, counts[e], p->Lifts + (nint)f * p->SpanCells, (float*)lines);
                    for (var j = 0; j < Ahead - tick; j++) *(float*)(into + (nint)j * record + 4 * (g + e)) = ((float*)lines)[j];
                }
        }
    }
}
