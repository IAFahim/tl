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

    internal readonly bool Sets => !Pulses && (Lists & KindLists.Sets) != 0;
    internal readonly bool Alone => (Lists & ~KindLists.Sets) == KindLists.Pulses && Count == 0;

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
    internal int Now, Time, Length, From;
}

internal unsafe struct KindPack
{
    internal const int Ahead = 32, Pad = 32, Empty = 1;
    internal int Timelines, Words, Floats, Record, Size, Cells, SpanCells;
    internal bool Wide, Narrow, Mixed, HasLists, Holds, Rounds;
    internal ulong Kinds, Pulses, Listed, Ties, Held, Setters;
    internal int* First, Duration, Span, Where;
    internal ushort* Calm;
    internal int* CalmAt;
    internal byte* Edges;
    internal ushort* Spans;
    internal float* Lifts;
    internal PackLap* Laps;
    internal void* Owner;
    internal PackWord* Word;
    internal PackField* Fields;
    internal PackKind* Kind;
    internal KindLists* Lists;
    internal uint* Ear;
    internal ushort* EarBit, Ticks;
    internal int Hears, Half, Shift;
    internal long Clock, Serial, Bytes;

    internal readonly bool Backward => _back;
    internal readonly int Base => _back && !Mixed ? Half : 0;
    bool _back;
    long _placed;

    [MethodImpl(Inline)]
    internal readonly int NowOf(int line)
    {
        var lap = *(long*)(Laps + line);
        return (int)(lap >> 32) == (int)Clock ? (int)lap : Aim(Laps + line, lap);
    }

    [MethodImpl(Optimized)]
    internal readonly void Aim()
    {
        for (var v = Lines; v >= 0; v--) NowOf(v);
    }

    readonly int Aim(PackLap* to, long lap)
    {
        var now = (int)lap + (int)Clock - (int)(lap >> 32);
        if ((uint)now >= (uint)to->Length)
        {
            now %= to->Length;
            now += now >> 31 & to->Length;
        }
        *(long*)to = (long)(int)Clock << 32 | (uint)now;
        return now;
    }

    [MethodImpl(Inline)]
    internal readonly int LineOf(Playback* s) => (s->Flags & PlaybackFlags.Reverse) != 0 ? s->Timeline + Timelines : s->Timeline;

    [MethodImpl(Inline)]
    internal readonly int PlaceOf(int line, int phase)
    {
        var x = phase + NowOf(line);
        if (x >= Laps[line].Length) x -= Laps[line].Length;
        return Laps[line].From + (_back ? ~x : x);
    }

    [MethodImpl(Inline)]
    internal readonly int CellAt(byte* cells, int at) => Wide ? ((int*)cells)[at] : ((ushort*)cells)[at];

    [MethodImpl(Inline)]
    internal readonly int PlaceOf(int cell)
    {
        if (cell == Empty) return Ahead;
        var line = CellAt((byte*)Owner, cell);
        return PlaceOf(line, cell - First[line - 1]);
    }

    internal readonly int CellOf(int timeline, bool reverse, int tick, int lead)
    {
        var duration = Duration[timeline];
        var phase = (reverse ? duration - 1 - tick : tick) - NowOf(timeline + 1) + lead;
        phase += phase >> 31 & duration;
        return First[reverse ? timeline + Timelines : timeline] + phase - (duration - 1 - phase >> 31 & duration);
    }

    [MethodImpl(Inline)]
    internal readonly int TickOf(int timeline, bool reverse, int cell, int lead)
    {
        var duration = Duration[timeline];
        var at = cell - First[reverse ? timeline + Timelines : timeline] + NowOf(timeline + 1) - lead;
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

    internal void Return(long clock, bool back)
    {
        (Clock, _back, Shift) = (clock, back, -1);
        for (var v = 0; v < Lines; v++)
        {
            int t = v % Timelines, length = Math.Max(1, Duration[t]), now = (int)(clock % length);
            Laps[v + 1] = new() { Now = now + (now >> 31 & length), Time = (int)clock, Length = length, From = From(v, t) + (back ? length : 0) };
        }
    }

    [MethodImpl(Optimized)]
    internal int* Place()
    {
        if (Where == null)
        {
            Where = Zeroed<int>(Cells);
            Bytes += 4L * Cells;
        }
        var follows = Shift++ >= 0 && Math.Abs(Clock - _placed) == 1;
        if (!follows) Shift = 0;
        _placed = Clock;
        Where[Empty] = Base + Ahead - Shift;
        for (var v = 1; v <= Lines; v++)
        {
            int cell = First[v - 1], length = Laps[v].Length, from = Laps[v].From;
            if (cell == 0) continue;
            var now = NowOf(v);
            if (follows) Where[cell + (_back ? length - 1 - now : (length - now) % length)] -= length;
            else for (var i = 0; i < length; i++, now = now + 1 == length ? 0 : now + 1) Where[cell + i] = from + (_back ? ~now : now);
        }
        return Where;
    }

    internal void Turn(int step, int by)
    {
        if (_back != step < 0) Return(Clock + by, step < 0);
        else Clock += by;
    }

    readonly int From(int v, int t) => Span[(v >= Timelines != _back ? Timelines : 0) + t];

    readonly int Lines => Mixed ? 2 * Timelines : Timelines;

    internal readonly int Room => (Lines + 1) * sizeof(PackLap);

    internal void Start(void* room)
    {
        Laps = (PackLap*)room;
        Where = null;
        *Laps = new() { Length = int.MaxValue };
        Return(0, false);
    }

    internal static void Free(KindPack* p)
    {
        if (p == null) return;
        Free4(p->First, p->Duration, p->Span, p->Calm);
        Free4(p->CalmAt, p->Spans, p->Lifts, p->Laps);
        Free4(p->Owner, p->Where, null, null);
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

    internal readonly void Gather<TStart>(TStart* starts, int columns, int stride, byte* record, ulong rows, ulong lanes, int ahead) where TStart : unmanaged
    {
        var used = PackKernels.Used(rows);
        for (var w = 0; w < Words; w++)
        {
            if ((lanes >> 4 * w & 15) == 0) continue;
            if (used != 64) Flood((long*)(record + w * 512), default, 64);
            PackKernels.Gather(starts, columns, stride, in Word[w], Spans + (nint)w * SpanCells + ahead, (ushort*)record + w * 256, used);
        }
        for (var f = 0; f < Floats; f++)
            if ((lanes >> 4 * Words + 2 * f & 3) != 0) PackKernels.Gather(starts, columns, stride, Lifts + (nint)f * SpanCells + ahead, (float*)(record + Words * 512) + f * 64, used);
    }

    internal readonly void Gather(int* starts, int columns, int stride, byte* record, int row)
    {
        for (var w = 0; w < Words; w++) PackKernels.One(starts, columns, stride, in Word[w], Spans + (nint)w * SpanCells, (ushort*)record + w * 256 + row);
        for (var f = 0; f < Floats; f++) PackKernels.One(starts, columns, stride, Lifts + (nint)f * SpanCells, (float*)(record + Words * 512) + f * 64 + row);
    }

    internal readonly void Spell(byte* from, int width, ulong lanes, byte* record)
    {
        for (var m = Held; m != 0; m &= m - 1, from += 2 * width)
            if ((lanes & m & 0ul - m) != 0) Line(from, record + Tz(m) * 128);
        for (var f = 0; f < Floats; f++, from += 4 * width)
            for (var i = 0; (lanes >> 4 * Words + 2 * f & 3) != 0 && i < 4 * width; i += 128) Line(from + i, record + Words * 512 + f * 256 + i);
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
