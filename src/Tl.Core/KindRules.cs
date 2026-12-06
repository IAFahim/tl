using System.ComponentModel;

namespace Tl;

[StructLayout(LayoutKind.Sequential, Size = 8)]
public struct KindPulseHit
{
    public int Entity;
    public int Cell;
}

public unsafe struct KindPulseBuffer
{
    public KindPulseHit* Items;
    public int Count;
    internal int Capacity;

    [MethodImpl(KindStore.Inline)]
    internal void Push(int entity, int cell)
    {
        if (Count == Capacity) Grow(1);
        Items[Count++] = new KindPulseHit { Entity = entity, Cell = cell };
    }

    [MethodImpl(KindStore.Inline)]
    internal void Room(int count)
    {
        if (Capacity - Count < count) Grow(count);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    void Grow(int count)
    {
        var next = Math.Max(Capacity == 0 ? 64 : Capacity * 2, Count + count);
        Items = KindStore.Resize(Items, Count, next);
        Capacity = next;
    }

    internal void Rewind(int entity)
    {
        while (Count > 0 && Items[Count - 1].Entity == entity) Count--;
    }

    public int LowerBound(int entity)
    {
        int lo = 0, hi = Count;
        while (lo < hi)
        {
            var mid = (int)(((uint)lo + (uint)hi) >> 1);
            if (Items[mid].Entity < entity) lo = mid + 1;
            else hi = mid;
        }
        return lo;
    }

    internal void Free()
    {
        NativeMemory.AlignedFree(Items);
        this = default;
    }
}

public unsafe struct KindTables
{
    public LibraryTimeline* Timelines;
    public int TimelineCount;
    public KindSectionView Sec;
    public int KindCount;
    public ulong* Closure;
    public uint* Pairs;
    public int* PairStart;
    public uint* SpanMeta;
    public int* PulseBase;
    public byte* PulseBits;
    public ulong* PulseMasks;
    internal KindPulseBuffer* PulseHits;
    internal ulong* EntryPulse;
    internal MotionHistory* History;
    public ulong FastPulseMask;

    [MethodImpl(KindStore.Inline)]
    public bool Reaches(ushort timeline, ulong reach) => KindCount == 0 || (Closure[timeline - 1] & ~reach) == 0;
}

public unsafe interface IKindRows
{
    KindEntry* Append(int row, LibraryFeeder* feeder);
    void Purge(int row, byte slot, ushort timeline);
    Playback* Reserve(int row, int used, int length);
    void Sampled(int row, int samples);
}

public unsafe interface IKindPulseSink
{
    bool Active { get; }
    void Push(in KindTables t, int kind, int row, int cell);
    void Rewind(in KindTables t, int kind, int row);
}

internal unsafe struct NoPulseSink : IKindPulseSink
{
    public bool Active => false;
    public void Push(in KindTables t, int kind, int row, int cell) { }
    public void Rewind(in KindTables t, int kind, int row) { }
}

internal unsafe struct BufferPulseSink : IKindPulseSink
{
    public bool Active => true;
    public void Push(in KindTables t, int kind, int row, int cell) => t.PulseHits[kind].Push(row, cell);
    public void Rewind(in KindTables t, int kind, int row) => t.PulseHits[kind].Rewind(row);
}

public static unsafe class KindRules
{
    public static bool Rebind<TRows>(in KindTables t, ref TRows rows, int row, ref Playback s, int slot) where TRows : struct, IKindRows
    {
        if (s.Timeline == 0) return false;
        rows.Purge(row, (byte)slot, s.Timeline);
        if (t.History != null) t.History->Clear(ref s);
        return PlaybackRules.Rebind(ref s, t.Timelines, t.TimelineCount);
    }

    public static void Close<TRows>(in KindTables t, ref TRows rows, int row, ref Playback s, int slot) where TRows : struct, IKindRows
    {
        Stop(in t, ref rows, row, in s, slot);
        s.Flags = (s.Flags & (PlaybackFlags.Reverse | PlaybackFlags.Paused | PlaybackFlags.Ended | PlaybackFlags.StartPending)) | PlaybackFlags.Stopping;
    }

    static void Stop<TRows>(in KindTables t, ref TRows rows, int row, in Playback s, int slot) where TRows : struct, IKindRows
    {
        if (t.KindCount == 0 || (s.Flags & (PlaybackFlags.StartPending | PlaybackFlags.Ended)) != 0) return;
        var id = s.Timeline;
        var tk = t.Sec.Timelines + (id - 1);
        if (tk->KindMask == 0) return;
        var windows = t.Sec.Windows(tk);
        int tick = s.Tick;
        for (var k = t.PairStart[id - 1]; k < t.PairStart[id]; k++)
        {
            var w = (int)(t.Pairs[k] >> 16);
            if (tick < windows[w].Start || tick >= windows[w].End) continue;
            var feeder = t.Sec.Feeders + (t.Pairs[k] & 0xffff);
            if (feeder->Trigger == 2 && tick < windows[w].End - 1) Append(ref rows, row, feeder, slot, id, w, KindEntryFlags.Pulse | KindEntryFlags.Interrupted, tick, 0);
        }
    }

    public const int MaxSampleSlots = PlaybackTable.MaxSlots * 16;

    public static int Depth(Playback* copies, int samples)
    {
        var depth = 1;
        for (var i = 0; i < samples; i++) depth = Math.Max(depth, copies[i].Phase + 1);
        return depth;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public static int Depth(KindCrossing* copies, int samples)
    {
        var depth = 1;
        for (var i = 0; i < samples; i++) depth = Math.Max(depth, copies[i].Substep + 1);
        return depth;
    }

    public static int CopiesOf(Playback* copies, int samples, ref int cursor, in Playback slot, out Playback* first)
    {
        for (var at = cursor; at < samples;)
        {
            var end = at + 1;
            while (end < samples && copies[end].Phase != 0) end++;
            if (copies[end - 1].Timeline == slot.Timeline && copies[end - 1].Tick == slot.Tick)
            {
                cursor = end;
                first = copies + at;
                return end - at;
            }
            at = end;
        }
        first = null;
        return 0;
    }

    public static bool Due(KindEntry* entry, int substep, Playback* run, int count) => entry->Owner == substep;

    public static bool TickEntity<TRows>(in KindTables t, Playback* slots, int count, ref TRows rows, int row, int stepDir) where TRows : struct, IKindRows
    {
        NoPulseSink none = default;
        return TickEntity(in t, slots, count, ref rows, row, stepDir, ref none);
    }

    public static bool TickEntity<TRows, TPulse>(in KindTables t, Playback* slots, int count, ref TRows rows, int row, int stepDir, ref TPulse pulse) where TRows : struct, IKindRows where TPulse : struct, IKindPulseSink
    {
        var fastMask = pulse.Active && (t.EntryPulse == null || (t.EntryPulse[row >> 6] >> row & 1) == 0) ? t.FastPulseMask : 0ul;
        ulong hitFast = 0;
        var live = false;
        for (var i = 0; i < count; i++)
        {
            var s = slots + i;
            var id = s->Timeline;
            if (id == 0) continue;
            var flags = s->Flags;
            if ((flags & ~PlaybackFlags.Reverse) == 0 && s->Rate == 0)
            {
                var tl = t.Timelines + (id - 1);
                var dir = flags == 0 ? stepDir : -stepDir;
                var tick = s->Tick + dir;
                if ((uint)tick >= tl->Duration)
                {
                    if (s->Predecessor != 0 || tl->Loop == 0 || (tick != (int)tl->Duration && tick != -1)) goto slow;
                    tick = tick < 0 ? (int)tl->Duration - 1 : 0;
                }
                s->Tick = (ushort)tick;
                QueueCrossing(in t, ref rows, row, i, s, dir, 0, fastMask, ref hitFast, ref pulse);
                live = true;
                continue;
            }
            else if (s->Rate != 0)
            {
                if (fastMask != 0) Promote(in t, slots, i, ref rows, row, stepDir, ref fastMask, ref hitFast, ref pulse);
                return TickRatedFrom(in t, slots, count, ref rows, row, i, stepDir, live);
            }
        slow:
            live |= TickSlotCore(in t, slots, i, ref rows, row, s, stepDir, ref fastMask, ref hitFast, ref pulse);
        }
        rows.Sampled(row, 0);
        return live;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static bool TickRatedFrom<TRows>(in KindTables t, Playback* slots, int count, ref TRows rows, int row, int from, int stepDir, bool live) where TRows : struct, IKindRows
    {
        ushort samples = 0;
        KindCrossing* copies = null;
        for (var i = from; i < count; i++)
        {
            var s = slots + i;
            if (s->Timeline == 0) continue;
            if (s->Rate == 0 || !PlaybackRules.Moves(s->Flags, stepDir > 0))
            {
                live |= TickSlot(in t, ref rows, row, i, s, stepDir);
                continue;
            }
            var crossings = PlaybackRules.Cross(ref *s);
            if (crossings == 0) { live = true; continue; }
            if (copies == null) copies = (KindCrossing*)rows.Reserve(row, 0, count * 16);
            var moving = true;
            for (byte j = 0; j < crossings; j++)
            {
                moving = TickSlot(in t, ref rows, row, i, s, stepDir, j);
                copies[samples++] = new KindCrossing { State = *s, Slot = (ushort)i, Substep = j };
                if (!moving || (s->Flags & (PlaybackFlags.Ended | PlaybackFlags.Paused)) != 0) break;
            }
            live |= moving;
        }
        rows.Sampled(row, samples);
        return live || samples != 0;
    }

    public static bool TickSlot<TRows>(in KindTables t, ref TRows rows, int row, int i, Playback* s, int stepDir) where TRows : struct, IKindRows
        => TickSlot(in t, ref rows, row, i, s, stepDir, 0);

    static bool TickSlot<TRows>(in KindTables t, ref TRows rows, int row, int i, Playback* s, int stepDir, byte substep) where TRows : struct, IKindRows
    {
        ulong zero = 0;
        NoPulseSink none = default;
        return TickSlotCore(in t, null, i, ref rows, row, s, stepDir, ref zero, ref zero, ref none, substep);
    }

    static bool TickSlotCore<TRows, TPulse>(in KindTables t, Playback* slots, int i, ref TRows rows, int row, Playback* s, int stepDir, ref ulong fastMask, ref ulong hitFast, ref TPulse pulse, byte substep = 0) where TRows : struct, IKindRows where TPulse : struct, IKindPulseSink
    {
        if ((s->Flags & (PlaybackFlags.Began | PlaybackFlags.ReenterPending)) == (PlaybackFlags.Began | PlaybackFlags.ReenterPending)) s->Flags &= ~PlaybackFlags.ReenterPending;
        s->Flags &= ~PlaybackFlags.Began;
        if ((s->Flags & PlaybackFlags.Stopping) != 0)
        {
            if ((s->Flags & PlaybackFlags.StopAged) != 0)
            {
                *s = default;
                return false;
            }
            s->Flags |= PlaybackFlags.StopAged;
            return true;
        }
        if (PlaybackRules.IsParked(s->Flags) && !PlaybackRules.Unpark(ref *s, stepDir > 0)) return true;
        var dir = (s->Flags & PlaybackFlags.Reverse) != 0 ? -stepDir : stepDir;
        if ((s->Flags & PlaybackFlags.StartPending) != 0)
        {
            if (fastMask != 0) Promote(in t, slots, i, ref rows, row, stepDir, ref fastMask, ref hitFast, ref pulse);
            Begin(in t, ref rows, row, i, s, dir, substep);
            return true;
        }
        if ((s->Flags & PlaybackFlags.ReenterPending) != 0)
        {
            s->Flags |= PlaybackFlags.Began;
            return true;
        }
        if ((s->Flags & PlaybackFlags.Paused) != 0) return false;
        if ((s->Flags & PlaybackFlags.Ended) != 0) return false;
        var before = *s;
        var motion = PlaybackRules.Move(ref *s, t.Timelines, t.TimelineCount, stepDir > 0, t.History);
        if (dir < 0 && before.TickZeroPulseApplied && before.Tick == 0 &&
            motion is PlaybackMotion.Returned or PlaybackMotion.Parked or PlaybackMotion.Removed or PlaybackMotion.Held)
        {
            if (fastMask != 0) Promote(in t, slots, i, ref rows, row, stepDir, ref fastMask, ref hitFast, ref pulse);
            ApplyEventsFiltered(in t, ref rows, row, i, before.Timeline, 0, -1, substep);
            if (motion != PlaybackMotion.Returned) s->TickZeroPulseApplied = false;
        }
        switch (motion)
        {
            case PlaybackMotion.Stepped:
            case PlaybackMotion.Wrapped:
                QueueCrossing(in t, ref rows, row, i, s, dir, substep, fastMask, ref hitFast, ref pulse);
                if (motion == PlaybackMotion.Wrapped && dir < 0 && s->Tick == 0 && s->Predecessor != 0)
                    s->TickZeroPulseApplied = before.TickZeroPulseApplied;
                return true;
            case PlaybackMotion.Handed:
                if (fastMask != 0) Promote(in t, slots, i, ref rows, row, stepDir, ref fastMask, ref hitFast, ref pulse);
                Begin(in t, ref rows, row, i, s, dir, substep);
                return true;
            case PlaybackMotion.Returned:
            case PlaybackMotion.Parked:
                return true;
            case PlaybackMotion.Removed:
            case PlaybackMotion.Unknown:
                if (t.History != null) t.History->Clear(ref *s);
                *s = default;
                return false;
            case PlaybackMotion.Held:
            default:
                return false;
        }
    }

    [MethodImpl(KindStore.Inline)]
    static void QueueCrossing<TRows, TPulse>(in KindTables t, ref TRows rows, int row, int slot, Playback* s, int dir, byte substep, ulong fastMask, ref ulong hitFast, ref TPulse pulse) where TRows : struct, IKindRows where TPulse : struct, IKindPulseSink
    {
        var id = s->Timeline;
        var tick = s->Tick;
        var d = dir > 0 ? 0 : 1;
        var queued = false;
        if (t.PulseBase != null && t.PulseBits != null && t.PulseMasks != null)
        {
            var pb = t.PulseBase[id - 1];
            if (pb >= 0 && (t.PulseBits[pb + tick] & (1 << d)) != 0)
            {
                var cell = ((pb + tick) << 1) + d;
                var km = t.PulseMasks[cell];
                var fast = pulse.Active ? km & fastMask : 0ul;
                hitFast |= fast;
                for (var m = fast; m != 0; m &= m - 1) pulse.Push(in t, KindStore.Tz(m), row, cell);
                var slow = km & ~fastMask;
                queued = fast != 0;
                if (slow != 0) queued |= ApplyEventsFiltered(in t, ref rows, row, slot, id, tick, dir, substep, slow);
            }
        }
        else if (t.KindCount != 0 && t.Sec.Timelines[id - 1].KindMask != 0 &&
            (t.Sec.EventBitsAt(t.Sec.Timelines + (id - 1), tick) & (1 << d)) != 0)
            queued = ApplyEventsFiltered(in t, ref rows, row, slot, id, tick, dir, substep);
        if (tick == 0) s->TickZeroPulseApplied = dir > 0 && queued;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Promote<TRows, TPulse>(in KindTables t, Playback* slots, int upto, ref TRows rows, int row, int stepDir, ref ulong fastMask, ref ulong hitFast, ref TPulse pulse) where TRows : struct, IKindRows where TPulse : struct, IKindPulseSink
    {
        fastMask = 0;
        if (!pulse.Active || hitFast == 0) return;
        for (var m = hitFast; m != 0; m &= m - 1) pulse.Rewind(in t, KindStore.Tz(m), row);
        if (slots != null)
            for (var j = 0; j < upto; j++)
            {
                var p = slots + j;
                var pid = p->Timeline;
                if (pid == 0 || (p->Flags & ~PlaybackFlags.Reverse) != 0 || p->Rate != 0) continue;
                var pb = t.PulseBase[pid - 1];
                if (pb < 0) continue;
                var dir = (p->Flags & PlaybackFlags.Reverse) == 0 ? stepDir : -stepDir;
                var d = dir > 0 ? 0 : 1;
                int tick = p->Tick;
                if ((t.PulseBits[pb + tick] & (1 << d)) == 0) continue;
                var km = t.PulseMasks[((pb + tick) << 1) + d] & hitFast;
                if (km != 0) ApplyEventsFiltered(in t, ref rows, row, j, pid, tick, dir, 0, km);
            }
        hitFast = 0;
    }

    static void Begin<TRows>(in KindTables t, ref TRows rows, int row, int i, Playback* s, int dir, byte substep) where TRows : struct, IKindRows
    {
        s->Flags = (s->Flags & ~PlaybackFlags.StartPending) | PlaybackFlags.Began;
        var id = s->Timeline;
        if (t.KindCount == 0 || t.Sec.Timelines[id - 1].KindMask == 0) return;
        var windows = t.Sec.Windows(t.Sec.Timelines + (id - 1));
        int tick = s->Tick;
        for (var k = t.PairStart[id - 1]; k < t.PairStart[id]; k++)
        {
            var w = (int)(t.Pairs[k] >> 16);
            var window = windows[w];
            var feeder = t.Sec.Feeders + (t.Pairs[k] & 0xffff);
            if (!(feeder->Trigger switch
            {
                0 => false,
                1 => tick >= window.Start && tick < window.End,
                2 => tick == window.End - 1,
                _ => tick == window.Start,
            })) continue;
            var flags = KindEntryFlags.Pulse;
            if (feeder->Trigger == 1 && tick != window.Start) flags |= KindEntryFlags.Synthetic;
            if (Append(ref rows, row, feeder, i, id, w, flags, tick, dir, substep) && tick == 0 && dir > 0) s->TickZeroPulseApplied = true;
        }
    }

    static bool ApplyEventsFiltered<TRows>(in KindTables t, ref TRows rows, int row, int i, ushort id, int tick, int dir, byte substep, ulong kindMask = ~0ul) where TRows : struct, IKindRows
    {
        var tk = t.Sec.Timelines + (id - 1);
        var events = t.Sec.Events(tk);
        var d = dir > 0 ? 0 : 1;
        var to = t.Sec.EventEnd(tk, tick, d);
        var queued = false;
        for (var n = t.Sec.EventStart(tk, tick, d); n < to; n++)
        {
            var ev = events[n];
            var feeder = t.Sec.Feeders + ev.Feeder;
            if (ev.Op >= (byte)KindEventOp.PulseStart && (kindMask >> feeder->Kind & 1) != 0) queued |= Append(ref rows, row, feeder, i, id, ev.Window, KindEntryFlags.Pulse, tick, dir, substep);
        }
        return queued;
    }

    [MethodImpl(KindStore.Inline)]
    static bool Append<TRows>(ref TRows rows, int row, LibraryFeeder* feeder, int slot, ushort timeline, int window, KindEntryFlags flags, int tick, int dir, byte substep = 0) where TRows : struct, IKindRows
    {
        var entry = rows.Append(row, feeder);
        if (entry == null) return false;
        *entry = new KindEntry { Timeline = timeline, Step = (ushort)window, Slot = (byte)slot, Flags = flags,
            Tick = (ushort)tick, Direction = (sbyte)dir, Owner = substep, Feeder = entry->Feeder };
        return true;
    }
}

[EditorBrowsable(EditorBrowsableState.Never)]
public struct KindCrossing
{
    public Playback State;
    public ushort Slot;
    public byte Substep;
}

internal unsafe struct KindCrossingRow
{
    internal KindCrossing* Items;
    internal ushort Count, Capacity;

    internal KindCrossing* Reserve(ushort size)
    {
        if (size > Capacity)
        {
            Items = KindStore.Resize(Items, 0, size);
            Capacity = size;
        }
        return Items;
    }
}
