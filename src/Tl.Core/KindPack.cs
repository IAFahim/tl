using System.ComponentModel;
using static Tl.KindStore;
using static Tl.PackKernels;

namespace Tl;

[EditorBrowsable(EditorBrowsableState.Never)]
public unsafe struct KindLanes(int combine, bool linear, int bytes)
{
    internal const int Most = 9, Float = 8, Double = 9, Bool = 10;
    internal readonly byte Combine = (byte)combine;
    internal readonly bool Linear = linear;
    internal readonly int Bytes = bytes;
    internal bool Pulses;
    public byte Lists;
    public bool Idles;
    internal int Count;
    internal LaneList List;

    public void Add(void* value, void* field, int type)
    {
        if (Count < Most)
        {
            List.At[Count] = (int)((byte*)field - (byte*)value);
            List.Type[Count] = (byte)type;
        }
        Count++;
    }

    internal readonly bool Alone => Lists == KindLists.Pulses && Count == 0;

    internal readonly bool Fits
    {
        get
        {
            var fits = Count is > 0 and <= Most && Bytes <= 64 && Combine is > 0 and < 6;
            for (var i = Combine == 5 ? 1 : 0; fits && Combine != 5 && i < Count; i++) fits = List.Type[i] is not (6 or 7 or Double) || Combine is 2 or 3 && List.Type[i] == 6;
            return fits;
        }
    }

    internal static int SizeOf(int type) => type switch { 0 or 1 or Bool => 1, 2 or 3 => 2, 6 or 7 or Double => 8, _ => 4 };

    internal static long Read(byte* at, int type) => type switch
    {
        0 => *(sbyte*)at,
        1 or Bool => *at,
        2 => *(short*)at,
        3 => *(ushort*)at,
        4 => *(int*)at,
        5 => *(uint*)at,
        6 => *(long*)at,
        _ => 0,
    };

    internal void Join(byte* total, byte* next)
    {
        if (Combine == 5)
        {
            if (Read(next + List.At[0], List.Type[0]) >= Read(total + List.At[0], List.Type[0])) Buffer.MemoryCopy(next, total, Bytes, Bytes);
            return;
        }
        for (var i = 0; i < Count; i++)
        {
            var to = total + List.At[i];
            if (List.Type[i] == Float)
            {
                *(float*)to += *(float*)(next + List.At[i]);
                continue;
            }
            long a = Read(to, List.Type[i]), b = Read(next + List.At[i], List.Type[i]);
            var value = Combine switch { 1 => a + b, 2 => Math.Max(a, b), 3 => Math.Min(a, b), _ => a | b };
            Buffer.MemoryCopy(&value, to, 8, SizeOf(List.Type[i]));
        }
    }
}

internal unsafe struct LaneList
{
    internal fixed int At[KindLanes.Most];
    internal fixed byte Type[KindLanes.Most];
}

internal struct PackWord
{
    internal ushort Sums, Rank;
    internal byte Second, Third, Key, Slots, Bits, Marks;
    internal PackTop Top;
}

internal enum PackTop : byte { Most, Any, Last }

internal unsafe struct PackField
{
    internal const int Refs = 9;
    internal PackOp Op;
    internal int At, Size, Count, Lane, Back, Direct;
    internal uint Minus, Mask;
    internal bool Flip;
    internal float Scale;
    internal byte* Table;
    internal fixed ushort Ref[Refs];
    internal fixed byte Up[Refs];
}

internal enum PackOp : byte { Int, Float, Table }

internal unsafe struct PackKind
{
    internal const int Refs = 24;
    internal int First, Count, Bytes, Marks;
    internal ulong Lanes;
    internal fixed uint Mark[Refs];
    internal fixed uint Side[3];
}

internal struct PackLap
{
    internal int At, Length, From, Now;
}

internal unsafe struct KindPack
{
    internal const int Ahead = 32, Pad = 32, Empty = 1, Thin = 8;
    internal int Timelines, Words, Floats, Record, Size, Cells, SpanCells;
    internal bool Wide, Mixed, HasLists;
    internal ulong Kinds, Pulses, Listed, Ties, Held;
    internal int* First, Now, Duration, Span;
    internal byte* Used;
    internal int* Cast;
    internal ulong* Marked;
    internal PackBag<int> Few, Runs, Whole;
    internal ushort* Calm;
    internal int* CalmAt;
    internal byte* Edges;
    internal ushort* Spans;
    internal float* Lifts;
    internal ushort* Frame;
    internal float* Rise;
    internal PackLap* Laps;
    internal void* Owner;
    internal PackWord* Word;
    internal PackField* Fields;
    internal PackKind* Kind;
    internal KindLists* Lists;
    internal uint* Ear;
    internal ushort* EarBit, Ticks;
    internal int Hears;
    internal long Clock, Serial, Bytes, Work;
    internal bool Made, Joined;

    internal readonly bool Backward => _back;
    bool _back;
    int _gate, _asked;

    [MethodImpl(Inline)]
    readonly int LapOf(int cell) => Wide ? ((int*)Owner)[cell] : ((ushort*)Owner)[cell];

    [MethodImpl(Inline)]
    internal readonly int PlaceOf(int cell) => Place(Laps + LapOf(cell), cell, _back);

    [MethodImpl(Inline)]
    internal readonly int LapOf(Playback* s, out PackLap* lap)
    {
        var v = (s->Flags & PlaybackFlags.Reverse) != 0 ? s->Timeline - 1 + Timelines : s->Timeline - 1;
        lap = Laps + v + 1;
        return First[v] + s->Tick;
    }

    [MethodImpl(Inline)]
    internal static int Place(PackLap* lap, int cell, bool back)
    {
        var x = cell + lap->At;
        if (x >= lap->Length) x -= lap->Length;
        return lap->From + (back ? ~x : x);
    }

    internal readonly int CellOf(int timeline, bool reverse, int tick, int lead)
    {
        var duration = Duration[timeline];
        var phase = (reverse ? duration - 1 - tick : tick) - Now[timeline] + lead;
        phase += phase >> 31 & duration;
        return First[reverse ? timeline + Timelines : timeline] + phase - (duration - 1 - phase >> 31 & duration);
    }

    [MethodImpl(Inline)]
    internal readonly int TickOf(int timeline, bool reverse, int cell, int lead)
    {
        var duration = Duration[timeline];
        var at = cell - First[reverse ? timeline + Timelines : timeline] + Now[timeline] - lead;
        at += at >> 31 & duration;
        at -= duration - 1 - at >> 31 & duration;
        return reverse ? duration - 1 - at : at;
    }

    [MethodImpl(Inline)]
    internal readonly int At(int timeline, bool reverse, int tick, bool backward)
        => reverse != backward ? CalmAt[Timelines + timeline] + Duration[timeline] - 1 - tick : CalmAt[timeline] + tick;

    [MethodImpl(Inline)]
    internal readonly int CalmOf(int timeline, bool reverse, int tick, bool backward) => Calm[At(timeline, reverse, tick, backward)];

    [MethodImpl(Inline)]
    internal readonly PackEdge EdgeOf(int timeline, bool reverse, int tick, bool backward) => (PackEdge)Edges[At(timeline, reverse, tick, backward)];

    internal void Set(int timeline)
    {
        var now = (int)(Clock % Duration[timeline]);
        Aim(timeline, now < 0 ? now + Duration[timeline] : now);
        if (Used[timeline] != 0) return;
        Runs.Push(timeline);
        Volatile.Write(ref Used[timeline], 1);
    }

    [MethodImpl(Inline)]
    void Aim(int t, int now)
    {
        Now[t] = now;
        for (var v = t; v < (Mixed ? 2 : 1) * Timelines; v += Timelines) Laps[v + 1] = new() { At = now - First[v], Length = Duration[t], From = From(v, t) + (_back ? Duration[t] : 0), Now = now };
    }

    internal void Return(long clock, bool back)
    {
        (Clock, _back, Made) = (clock, back, false);
        for (var i = 0; i < Runs.Count; i++) Set(Runs[i]);
    }

    internal readonly bool Marks(int v, int cell) => Volatile.Read(ref Cast[v]) < 0 || (Volatile.Read(ref Marked[cell >> 6]) >> cell & 1) != 0;

    internal void Mark(int v, int cell)
    {
        if (Marks(v, cell)) return;
        Few.Push(cell);
        Marked[cell >> 6] |= 1ul << cell;
        Work++;
        if (Made) Lay(cell);
        var duration = Duration[v < Timelines ? v : v - Timelines];
        if (++Cast[v] <= duration / Thin) return;
        Whole.Push(v);
        Work += duration - Cast[v];
        (Cast[v], Joined) = (-1, true);
        if (Made) Run(v);
    }

    internal void Use(int timeline)
    {
        Enter();
        Set(timeline);
        Volatile.Write(ref _gate, 0);
    }

    internal void Claim(int v, int cell)
    {
        Enter();
        Mark(v, cell);
        Volatile.Write(ref _gate, 0);
    }

    internal void Need()
    {
        if (Volatile.Read(ref Made)) return;
        Enter();
        if (!Made)
        {
            Spread();
            Volatile.Write(ref Made, true);
        }
        Volatile.Write(ref _gate, 0);
    }

    internal bool Asks(int slots)
    {
        if (!Volatile.Read(ref Made) && 8L * Interlocked.Add(ref _asked, slots) > Work) Need();
        return Made;
    }

    void Enter()
    {
        while (Interlocked.CompareExchange(ref _gate, 1, 0) != 0) { }
    }

    internal void Unmark()
    {
        Flood(Cast, default, 2 * Timelines);
        Flood(Marked, default, Cells / 64);
        Flood(Used, default, Timelines);
        Few.Count = Runs.Count = Whole.Count = 0;
        (Work, Made) = (0, false);
    }

    [MethodImpl(Optimized)]
    internal void Turn(int step, int by)
    {
        Clock += by;
        (Made, _asked) = (false, 0);
        if (_back != step < 0)
        {
            _back = step < 0;
            for (var i = 0; i < Runs.Count; i++) Set(Runs[i]);
            return;
        }
        for (var i = 0; by != 0 && i < Runs.Count; i++)
        {
            var t = Runs[i];
            var now = Now[t] + by;
            now = now < 0 ? Duration[t] - 1 : now == Duration[t] ? 0 : now;
            Now[t] = now;
            for (var v = t; v < (Mixed ? 2 : 1) * Timelines; v += Timelines) (Laps[v + 1].At, Laps[v + 1].Now) = (now - First[v], now);
        }
    }

    [MethodImpl(Optimized)]
    void Spread()
    {
        for (var i = 0; i < Whole.Count; i++) Run(Whole[i]);
        var kept = 0;
        for (var i = 0; i < Few.Count; i++)
        {
            var cell = Few[i];
            if (Joined && Cast[LapOf(cell) - 1] < 0) continue;
            if (Joined) Few[kept++] = cell;
            Lay(cell);
        }
        if (Joined) (Few.Count, Joined) = (kept, false);
    }

    readonly void Run(int v)
    {
        int t = v < Timelines ? v : v - Timelines, duration = Duration[t], first = First[v], from = From(v, t);
        for (var w = 0; w < Words; w++) Rotate(Spans + (nint)w * SpanCells + from, Frame + (nint)w * Cells + first, duration, Now[t], _back);
        for (var f = 0; f < Floats; f++) Rotate(Lifts + (nint)f * SpanCells + from, Rise + (nint)f * Cells + first, duration, Now[t], _back);
    }

    [MethodImpl(Inline)]
    readonly void Lay(int cell)
    {
        var at = PlaceOf(cell);
        for (var w = 0; w < Words; w++) Frame[(nint)w * Cells + cell] = Spans[(nint)w * SpanCells + at];
        for (var f = 0; f < Floats; f++) Rise[(nint)f * Cells + cell] = Lifts[(nint)f * SpanCells + at];
    }

    readonly int From(int v, int t) => Span[(v >= Timelines != _back ? Timelines : 0) + t];

    internal readonly nint Room => 2 * ((nint)Words * Cells + 2 * Pad) + 4 * ((nint)Floats * Cells + 2 * Pad) + Cells / 8 + 4 * (Cells / Thin) + (Mixed ? 65 : 49) * (nint)Timelines + sizeof(PackLap) + 7 & ~7;

    internal void Start(void* room)
    {
        Flood((long*)room, default, (int)(Room / 8));
        Frame = (ushort*)room;
        Rise = (float*)(Frame + (nint)Words * Cells + 2 * Pad);
        Flood(Rise, -0f, Floats * Cells);
        Marked = (ulong*)(Rise + (nint)Floats * Cells + 2 * Pad);
        Few = new() { Items = (int*)(Marked + Cells / 64) };
        Cast = Few.Items + Cells / Thin + 2 * Timelines;
        Now = Cast + 2 * Timelines;
        Runs = new() { Items = Now + Timelines };
        Whole = new() { Items = Runs.Items + Timelines };
        Laps = (PackLap*)(Whole.Items + 2 * Timelines);
        *Laps = new() { At = -Empty, Length = int.MaxValue, From = 1 };
        Used = (byte*)(Laps + (Mixed ? 2 : 1) * Timelines + 1);
    }

    internal static void Free(KindPack* p)
    {
        if (p == null) return;
        Free4(p->First, p->Duration, p->Span, p->Calm);
        Free4(p->CalmAt, p->Spans, p->Lifts, p->Frame);
        NativeMemory.AlignedFree(p->Owner);
        for (var k = 0; p->Kind != null && k < 64; k++)
            for (var i = 0; i < p->Kind[k].Count; i++) NativeMemory.AlignedFree(p->Fields[p->Kind[k].First + i].Table);
        for (var i = 0; p->Lists != null && i < 192; i++) Free4(p->Lists[i].At, p->Lists[i].Data);
        Free4(p->Word, p->Fields, p->Kind, p->Lists);
        NativeMemory.AlignedFree(p->Ticks);
        Free4(p->Edges, p->Ear, p->EarBit, p);
    }

    internal readonly int PlaceOf(int timeline, bool reverse, int tick)
    {
        var last = Duration[timeline] - 1;
        return From(reverse ? timeline + Timelines : timeline, timeline) + (reverse != _back ? last - tick : tick);
    }

    [MethodImpl(Inline)]
    internal readonly void Gather<TCell>(TCell* cells, int columns, int stride, byte* record, ulong rows, ulong lanes = ~0ul, bool places = false) where TCell : unmanaged
    {
        var used = PackKernels.Used(rows);
        for (var w = 0; w < Words; w++)
        {
            if ((lanes >> 4 * w & 15) == 0) continue;
            if (used != 64) Flood((long*)(record + w * 512), default, 64);
            PackKernels.Gather(cells, columns, stride, in Word[w], places ? Spans + (nint)w * SpanCells : Frame + (nint)w * Cells, (ushort*)record + w * 256, used);
        }
        for (var f = 0; f < Floats; f++)
            if ((lanes >> 4 * Words + 2 * f & 3) != 0) PackKernels.Gather(cells, columns, stride, places ? Lifts + (nint)f * SpanCells : Rise + (nint)f * Cells, (float*)(record + Words * 512) + f * 64, used);
    }

    internal readonly void Spell(byte* from, int width, ulong lanes, byte* record)
    {
        for (var m = Held; m != 0; m &= m - 1, from += 2 * width)
            if ((lanes & m & 0ul - m) != 0) Line((ulong*)from, (ulong*)(record + Tz(m) * 128));
        for (var f = 0; f < Floats; f++, from += 4 * width)
            for (var i = 0; (lanes >> 4 * Words + 2 * f & 3) != 0 && i < 4 * width; i += 128) Line((ulong*)(from + i), (ulong*)(record + Words * 512 + f * 256 + i));
    }

    internal readonly void Lay(byte* record, byte* to, int width, ulong rows)
    {
        for (; rows != 0; rows &= rows - 1)
        {
            var e = Tz(rows);
            var at = to;
            for (var m = Held; m != 0; m &= m - 1, at += 2 * width) ((ushort*)at)[e] = ((ushort*)(record + Tz(m) * 128))[e];
            for (var f = 0; f < Floats; f++, at += 4 * width) ((float*)at)[e] = ((float*)(record + Words * 512))[f * 64 + e];
        }
    }

    [MethodImpl(Inline)]
    internal readonly ulong Has(int kind, byte* record, ulong rows)
    {
        ref readonly var k = ref Kind[kind];
        var has = 0ul;
        for (var i = 0; i < k.Marks; i++) has |= PackKernels.Marks(record, k.Mark[i], PackKernels.Used(rows));
        return has & rows;
    }

    [MethodImpl(Inline)]
    readonly int* Sum(PackField* f, byte* record, ulong rows, int* room)
    {
        if (f->Op == PackOp.Float) return (int*)(record + Words * 512 + f->Lane * 256);
        PackKernels.Sum((ushort*)record, f, _back && !Mixed && f->Flip ? ~f->Minus : f->Minus, rows, room);
        return room;
    }

    [MethodImpl(Inline)]
    internal readonly int* Lane(int kind, byte* record, int at, int* room)
    {
        var f = Fields + Kind[kind].First;
        while (at < f->At || at >= f->At + f->Size) f++;
        if (f->Op != PackOp.Table || f->Mask != 0 && at == f->Direct) return Sum(f, record, ~0ul, room);
        Look((ushort*)record + f->Ref[0], f->Table + (_back && !Mixed ? f->Back : 0) + at - f->At, f->Size, room);
        return room;
    }

    [MethodImpl(Inline)]
    internal readonly void Read(int kind, byte* record, ulong rows, void* into)
    {
        ref readonly var k = ref Kind[kind];
        if (k.Bytes == 4 && Fields[k.First] is { Op: PackOp.Int, Size: 4 })
        {
            Sum(Fields + k.First, record, rows, (int*)into);
            return;
        }
        var room = stackalloc int[64];
        for (var i = 0; i < k.Count; i++)
        {
            var f = Fields + k.First + i;
            var to = (byte*)into + f->At;
            if (f->Op == PackOp.Table) Look((ushort*)record + f->Ref[0], f->Table + (_back && !Mixed ? f->Back : 0), f->Size, rows, to, k.Bytes);
            else Put((byte*)Sum(f, record, rows, room), f->Size, rows, to, k.Bytes);
        }
    }
}
