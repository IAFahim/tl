using System.ComponentModel;
using static Tl.KindStore;

namespace Tl;

[EditorBrowsable(EditorBrowsableState.Never)]
public unsafe struct KindLists
{
    internal const int Values = 1, Cues = 2, Pulses = 4, Sets = 8;
    internal byte* Cells;
    internal int* Places;
    internal int Lanes;
    internal KindPack* Pack;
    internal int* At;
    internal byte* Data;
    internal ushort* Ticks;

    [MethodImpl(Inline)]
    public readonly byte* Of(int lane, int slot, out int count)
    {
        count = 0;
        if (Cells == null && Places == null || At == null) return null;
        var at = At[Place(lane, slot)];
        count = at > 0 ? 1 : 0;
        if (at >= 0) return Data + at;
        count = *(int*)(Data - at);
        return Data - at + 8;
    }

    [MethodImpl(Inline)]
    public readonly ushort TickOf(int lane, int slot) => Ticks[Place(lane, slot)];

    [MethodImpl(Inline)]
    readonly int Place(int lane, int slot) => Places != null ? Places[slot * Lanes + lane] : Pack->PlaceOf(Pack->CellAt(Cells, slot * Lanes + lane));
}

[EditorBrowsable(EditorBrowsableState.Never)]
public unsafe struct KindCue
{
    public byte* Row;
    public ushort* Binds;
    public float Blend;
    public ushort Start, Length, Track, Duration, First, Second;
    public sbyte Direction;
    public byte Case;
    public bool Blends;
}

public sealed unsafe partial class KindStore
{
    KindPulseValues* _lists;
    ulong _packLists;
    int _markers;

    [EditorBrowsable(Hide)]
    public void List<T, TEval>(int kind, int part, bool pulses, ref TEval eval) where T : unmanaged where TEval : struct, IKindSpanValues<T>
    {
        var at = 2 * kind + (pulses ? 1 : 0);
        if (_lists != null && _lists[at].Cells != 0 || !SpanValuesEnabled) return;
        lock (_joinGate)
        {
            if (_lists == null) _lists = Zeroed<KindPulseValues>(128);
            if (_lists[at].Cells != 0 || _routes[kind] == null) return;
            var steps = new Steps { Store = this };
            var built = new KindPulseValues { Cells = -1 };
            try { built = pulses ? KindPulseValues.Build<T, TEval, Steps>(in _t, kind, part, _routes[kind], ref eval, ref steps) : KindPulseValues.Build<T, TEval>(in _score, _tls, kind, part, _routes[kind], ref eval); }
            catch (Exception) { }
            if (built.Cells == 0) built.Cells = 1;
            _lists[at] = built;
            _valuesEpoch++;
        }
    }

    [EditorBrowsable(Hide)]
    public bool HasListed => _b.Pack != null && _b.Pack->HasLists;

    [EditorBrowsable(Hide)]
    public bool HasLists(int kind) => (_packLists >> kind & 1) != 0;

    [EditorBrowsable(Hide)]
    public bool HasCues(int kind) => (_packLive | _packLists) != 0 && _b.Pack->Kind[kind].Side[2] != 0;

    internal static int Listing(int kind, int side) => side == 2 ? 128 + kind : 2 * kind + side;

    [EditorBrowsable(Hide)]
    public ulong ListRows(int kind, int side, int word, byte* totals)
    {
        var mark = _b.Pack->Kind[kind].Side[side];
        if (mark == 0) return 0;
        var rows = _b.Packed[word];
        if (side == 1) rows = PulseRows(kind, word, rows);
        return rows == 0 ? 0 : rows & PackKernels.Marks(totals, mark, 64);
    }

    [EditorBrowsable(Hide)]
    public KindLists ListsOf(int kind, int side, int word, int level = 0)
    {
        var list = _b.Pack->Lists[Listing(kind, side)];
        var c = _b.Chunks + word;
        var d = _b.Sides + word;
        list.Cells = level == 0 ? c->Cells : null;
        list.Places = level == 0 || DeepRows(word) == 0 || level > d->Depth ? null : d->Below + (level - 1) * c->Columns * c->Lanes;
        list.Lanes = c->Lanes;
        list.Pack = _b.Pack;
        list.Ticks = _b.Pack->Ticks;
        return list;
    }

    [EditorBrowsable(Hide)]
    public ulong PulseRows(int kind, int word, ulong rows)
    {
        var from = _packFrom[kind] - (word << 6);
        if (from > 0) rows = from >= 64 ? 0 : rows & ~0ul << from;
        return _allowed[kind] == null ? rows : rows & _allowed[kind][word];
    }

    void ReleaseLists()
    {
        for (var k = 0; _lists != null && k < 128; k++) _lists[k].Free();
        NativeMemory.AlignedFree(_lists);
        _lists = null;
    }
}

internal unsafe partial struct KindPackBuild
{
    struct Listing
    {
        internal int To, Used, Room;
        internal int* At;
        internal byte* Data;
    }

    struct Kept
    {
        internal ulong Hash;
        internal int At;
    }

    bool Side(int kind) => (Bound >> kind & 1) == 0 && (lanes[kind].Pulses || (lanes[kind].Lists & KindLists.Pulses) != 0 && sides != null && sides[2 * kind + 1].Data != null);

    readonly KindPulseValues* Parts(int kind, int side)
    {
        var from = lanes[kind].Pulses ? table + kind : side == 0 && spans[kind].Mixed ? &spans[kind].Parts : sides == null ? null : sides + 2 * kind + side % 2;
        return from == null || from->Data == null ? null : from;
    }

    bool List(int kind, int side)
    {
        var pulses = side == 1;
        var values = spans + kind;
        var from = Parts(kind, side);
        var cues = side == 2 || !pulses && (lanes[kind].Lists & KindLists.Cues) != 0;
        var size = cues ? sizeof(KindCue) : lanes[kind].Bytes;
        var mark = Zeroed<int>(Rows);
        ref var plan = ref Add(kind, mark, 1);
        (plan.Side, plan.Marks) = (side, true);
        ref var list = ref _lists.Add(new Listing { To = KindStore.Listing(kind, side), Used = 16, Room = 4096, At = Zeroed<int>(Rows), Data = Zeroed<byte>(4096) });
        _cues |= cues;
        Flood(_kept, default, _room);
        _known = _last = 0;
        var cue = stackalloc KindCue[cues ? 256 : 1];
        var routes = cues ? Routes[kind] : null;
        var sets = !pulses && lanes[kind].Sets;
        for (var t = 0; t < tables.TimelineCount; t++)
        {
            if (!_fits[t]) continue;
            var duration = (int)tables.Timelines[t].Duration;
            for (var tick = 0; tick < duration; tick++)
                for (var d = 0; d < 2; d++)
                {
                    byte* value = null;
                    var count = 0;
                    var shown = sets && d == 1 ? Before(t, tick) : tick;
                    if (shown < 0) continue;
                    if (pulses)
                    {
                        var cell = tables.PulseCell(t, tick, d);
                        if (cell < 0) continue;
                        count = from->Start[cell + 1] - from->Start[cell];
                        value = from->Data + (nint)from->Start[cell] * size;
                    }
                    else
                    {
                        var cell = score.CellOf((ushort)(t + 1), shown, kind);
                        if (cell < 0 || score.Start[cell] == score.Start[cell + 1]) continue;
                        for (var f = score.Start[cell]; cues && f < score.Start[cell + 1]; f++)
                        {
                            var step = score.Spans[f].Step;
                            var route = routes[score.Spans[f].Ordinal];
                            if (route >> 8 != 0 || step == null) continue;
                            if (count == 256) return false;
                            var at0 = shown - (int)step->FactorStart;
                            cue[count++] = new()
                            {
                                Row = (byte*)step->FrameRow, Case = (byte)route, Blends = step->FactorSpan != 0,
                                Blend = step->FactorSpan == 0 ? 0f : step->FactorSpan <= 1 ? 0.5f : at0 / (float)(step->FactorSpan - 1),
                                Start = (ushort)step->WindowStart, Length = (ushort)(step->WindowEnd - step->WindowStart), Track = (ushort)step->TrackIndex,
                                Duration = (ushort)duration, Direction = (sbyte)(1 - 2 * d), First = step->FirstBind, Second = step->SecondBind, Binds = tables.Timelines[t].Binds,
                            };
                        }
                        if (cues && count == 0) continue;
                        value = (byte*)cue;
                        if (!cues)
                        {
                            count = 1;
                            var head = from != null ? null : values->HeadOf((ushort)(t + 1), (ushort)shown);
                            if (from != null) (count, cell) = (from->Start[2 * cell + d + 1] - from->Start[2 * cell + d], from->Start[2 * cell + d]);
                            if (from != null ? count == 0 : head == null || (*head >> (values->Shift + 1 + d) & 1) == 0) return false;
                            value = from != null ? from->Data + (nint)cell * size : (byte*)head + (d == 0 ? values->Front : values->Back);
                        }
                    }
                    if (count == 0) continue;
                    var row = Row(_half, _at[t], duration, tick, d);
                    list.At[row] = Keep(ref list, value, count, size);
                    mark[row] = 1;
                }
        }
        if (_known != 0) return true;
        NativeMemory.AlignedFree(mark);
        Free4(list.At, list.Data);
        _plans.Count--;
        _lists.Count--;
        return true;
    }

    int Keep(ref Listing list, byte* value, int count, int size)
    {
        var bytes = new ReadOnlySpan<byte>(value, count * size);
        if (_last > 0 && count == 1 && bytes.SequenceEqual(new ReadOnlySpan<byte>(list.Data + _last, size))) return _last;
        var hash = 14695981039346656037ul + (uint)count;
        foreach (var b in bytes) hash = (hash ^ b) * 1099511628211;
        hash ^= hash >> 32;
        if (2 * _known >= _room) Rehash();
        var slot = (int)hash & _room - 1;
        for (; _kept[slot].At != 0; slot = slot + 1 & _room - 1)
        {
            var at = _kept[slot].At;
            if (_kept[slot].Hash == hash && at > 0 == (count == 1) && (at > 0 || *(int*)(list.Data - at) == count)
                && bytes.SequenceEqual(new ReadOnlySpan<byte>(list.Data + (at > 0 ? at : 8 - at), bytes.Length))) return _last = at;
        }
        var to = list.Used + 7 & ~7;
        var used = checked(to + bytes.Length + (count == 1 ? 0 : 8));
        Reserve(ref list.Data, ref list.Room, used, list.Used, 4096);
        list.Used = used;
        if (count != 1) *(int*)(list.Data + to) = count;
        bytes.CopyTo(new Span<byte>(list.Data + (count == 1 ? to : to + 8), bytes.Length));
        _known++;
        _last = count == 1 ? to : -to;
        _kept[slot] = new Kept { Hash = hash, At = _last };
        return _last;
    }

    void Rehash()
    {
        var room = Math.Max(1024, 2 * _room);
        var next = Zeroed<Kept>(room);
        for (var i = 0; i < _room; i++)
        {
            if (_kept[i].At == 0) continue;
            var slot = (int)_kept[i].Hash & room - 1;
            while (next[slot].At != 0) slot = slot + 1 & room - 1;
            next[slot] = _kept[i];
        }
        NativeMemory.AlignedFree(_kept);
        _kept = next;
        _room = room;
    }

    void Lists(KindPack* p)
    {
        p->Lists = Zeroed<KindLists>(192);
        p->HasLists = _lists.Count != 0;
        for (var i = 0; i < _lists.Count; i++)
        {
            ref var list = ref _lists[i];
            var to = p->Lists + list.To;
            to->At = Zeroed<int>(p->SpanCells);
            to->Data = Zeroed<byte>(list.Used);
            Copy(list.Data, to->Data, list.Used);
            p->Bytes += 4L * p->SpanCells + list.Used;
        }
        if (!_cues) return;
        p->Ticks = Zeroed<ushort>(p->SpanCells);
        p->Bytes += 2L * p->SpanCells;
        for (var v = 0; v < 2 * p->Timelines; v++)
            for (int i = 0, duration = p->Duration[v % p->Timelines]; duration != 0 && i < duration + KindPack.Ahead; i++)
                p->Ticks[p->Span[v] + i] = (ushort)(v < p->Timelines ? i % duration : duration - 1 - i % duration);
    }
}
