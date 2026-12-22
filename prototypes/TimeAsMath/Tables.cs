using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using KindPure;
using Tl;
using MovementCode = TlSystems.TlSystem_TimeAsMath_global__KindPure_Movement;
using VitalsCode = TlSystems.TlSystem_TimeAsMath_global__KindPure_Vitals;

namespace TimeAsMath;

public struct Cell
{
    public float Lift, Speed;
    public int Stat, Damage, LateStat, LateDamage;
    public short Priority;
}

[StructLayout(LayoutKind.Sequential, Size = 32)]
public struct Segment
{
    public double Lift;
    public float Slope;
    public int Start, Stat, Damage, LateStat, LateDamage;
}

[StructLayout(LayoutKind.Sequential, Size = 16)]
public struct Block
{
    public ulong Edges;
    public int First;
}

[StructLayout(LayoutKind.Sequential, Size = 64)]
public struct Row
{
    public double Lift;
    public int Duration, Stat, Damage, Block, Mirror, Span;
    public long Dense;
    public byte Loops;
}

public struct Level
{
    public int Bits;
    public float Speed;
}

public sealed unsafe class Tables : IDisposable
{
    public const int Reach = 64;
    public const int Palette = 256;
    readonly List<nint> _owned = new();
    public readonly Row* Rows;
    public readonly Block* Blocks;
    public readonly Segment* Segments;
    public readonly ulong* Bits;
    public readonly Level* Levels;
    public readonly int* LevelStart;
    public readonly byte* Dense;
    public readonly float* Speeds;
    public readonly int RowCount, ClassCount, SegmentCount, SpeedCount;
    public long LazyBytes { get; private set; }
    public long DenseBytes { get; private set; }

    public Tables(byte[] library, bool dense)
    {
        using var world = new TimelineWorld(library);
        using var players = new PlaybackTable(1, 1);
        using var store = new KindStore(world, players, Today.KindNames, [(1ul << Today.KindNames.Length) - 1]);
        var view = world.View;
        var count = view.TimelineCount;
        RowCount = 1 + 2 * count;
        var rows = new Cell[RowCount][];
        rows[0] = [new Cell { Priority = -1 }];
        for (var t = 0; t < count; t++)
        {
            rows[1 + t] = Read(store, in view, t, false);
            rows[1 + count + t] = Read(store, in view, t, true);
        }

        var classes = rows.SelectMany(static r => r).Where(static c => c.Priority >= 0).Select(static c => c.Priority).Distinct().OrderDescending().ToArray();
        var speeds = rows.SelectMany(static r => r).Where(static c => c.Priority >= 0).Select(static c => c.Speed).Distinct().Order().ToArray();
        ClassCount = classes.Length;
        Rows = Own<Row>(RowCount);
        LevelStart = Own<int>(RowCount * ClassCount + 1);
        var blocks = new List<Block>();
        var segments = new List<Segment>();
        var bits = new List<ulong>();
        var levels = new List<Level>();
        for (var r = 0; r < RowCount; r++)
        {
            var cells = rows[r];
            var row = Rows + r;
            var t = r == 0 ? 0 : (r - 1) % count;
            row->Loops = r == 0 ? (byte)1 : view.Timelines[t].Loop;
            row->Duration = cells.Length;
            row->Mirror = r == 0 ? 0 : r <= count ? r + count : r - count;
            row->Block = blocks.Count;
            Integrate(cells, row, blocks, segments);
            for (var c = 0; c < ClassCount; c++)
            {
                LevelStart[r * ClassCount + c] = levels.Count;
                foreach (var speed in cells.Where(cell => cell.Priority == classes[c]).Select(static cell => cell.Speed).Distinct())
                {
                    levels.Add(new Level { Bits = bits.Count, Speed = speed });
                    var words = new ulong[(cells.Length + Reach) / 64 + 2];
                    for (var i = 0; i < words.Length * 64; i++)
                        if (Extended(cells, row->Loops != 0, i) is { } cell && cell.Priority == classes[c] && cell.Speed == speed)
                            words[i >> 6] |= 1ul << i;
                    bits.AddRange(words);
                }
            }
        }
        LevelStart[RowCount * ClassCount] = levels.Count;
        SegmentCount = segments.Count;
        Blocks = Own(blocks);
        Segments = Own(segments);
        Bits = Own(bits);
        Levels = Own(levels);
        LazyBytes = DenseBytes;
        DenseBytes = 0;
        Speeds = Own<float>(Palette);
        if (!dense) return;
        if (classes.Length >= Palette || speeds.Length >= Palette) throw new NotSupportedException("The every-tick tables hold 255 priorities and 255 speeds.");
        speeds.CopyTo(new Span<float>(Speeds + 1, Palette - 1));
        SpeedCount = speeds.Length + 1;
        long bytes = 0;
        for (var r = 0; r < RowCount; r++)
        {
            Rows[r].Span = (rows[r].Length + 1 + Reach + 63) & ~63;
            Rows[r].Dense = bytes;
            bytes += Rows[r].Span * 10L;
        }
        Dense = Own<byte>(bytes);
        for (var r = 0; r < RowCount; r++)
        {
            var span = Rows[r].Span;
            var lift = (float*)(Dense + Rows[r].Dense);
            var key = (ushort*)(lift + span);
            var stat = (short*)(key + span);
            var damage = stat + span;
            for (var i = 0; i < span; i++)
            {
                if (Extended(rows[r], Rows[r].Loops != 0, i) is not { } cell) continue;
                lift[i] = cell.Lift;
                key[i] = cell.Priority < 0 ? (ushort)0 : (ushort)((ClassCount - Array.IndexOf(classes, cell.Priority)) << 8 | 1 + Array.BinarySearch(speeds, cell.Speed));
                stat[i] = checked((short)cell.Stat);
                damage[i] = checked((short)cell.Damage);
            }
        }
    }

    static Cell? Extended(Cell[] cells, bool loops, int at) => loops ? cells[at % cells.Length] : at < cells.Length ? cells[at] : null;

    static void Integrate(Cell[] cells, Row* row, List<Block> blocks, List<Segment> segments)
    {
        var n = cells.Length;
        var edges = new ulong[(n >> 6) + 1];
        var first = segments.Count;
        double lift = 0;
        int stat = 0, damage = 0;
        for (var p = 0; p <= n; p++)
        {
            var now = p < n ? cells[p] : default;
            var was = p > 0 ? cells[p - 1] : default;
            if (p == 0 || p == n || now.Lift != was.Lift || was.Stat != 0 || was.Damage != 0 || now.LateStat != was.LateStat || now.LateDamage != was.LateDamage)
            {
                edges[p >> 6] |= 1ul << p;
                segments.Add(new Segment { Lift = lift, Slope = now.Lift, Start = p, Stat = stat, Damage = damage, LateStat = now.LateStat, LateDamage = now.LateDamage });
            }
            lift += now.Lift;
            stat += now.Stat;
            damage += now.Damage;
        }
        foreach (var word in edges)
        {
            blocks.Add(new Block { Edges = word, First = first - 1 });
            first += BitOperations.PopCount(word);
        }
        row->Lift = lift;
        row->Stat = stat;
        row->Damage = damage;
    }

    static Cell[] Read(KindStore store, in LibraryView view, int timeline, bool backward)
    {
        var tl = view.Timelines + timeline;
        var id = (ushort)(timeline + 1);
        var cells = new Cell[(int)tl->Duration];
        var fill = new MovementCode.KindFill { Store = store };
        store.Join("KindPure.Lift", sizeof(float), "KindPure.Jump.Evaluate:0", 0, out var liftPart);
        store.Join("KindPure.Locomotion", sizeof(Speed), "KindPure.Walk.Evaluate:0", 0, out var walkPart);
        var lift = store.SpanValues(store.IndexOf("KindPure.Lift"), liftPart, ref fill);
        var walk = store.SpanValues(store.IndexOf("KindPure.Locomotion"), walkPart, ref fill);
        var stat = new Pulses<MovementCode.KindPulses_2>(store, in view, timeline, "KindPure.StatChange", "KindPure.ChangeStat.Start:1", backward);
        var damage = new Pulses<VitalsCode.KindPulses_0>(store, in view, timeline, "KindPure.Damage", "KindPure.Hit.Start:1", backward);
        for (var i = 0; i < cells.Length; i++)
        {
            var tick = backward ? cells.Length - 1 - i : i;
            ref var cell = ref cells[i];
            cell.Lift = Span<float>(lift, id, tick, backward, out _);
            var speed = Span<Speed>(walk, id, tick, backward, out var has);
            cell.Speed = speed.Value;
            cell.Priority = has ? speed.Priority : (short)-1;
            cell.Stat = stat.Crossing(tick);
            cell.Damage = damage.Crossing(tick);
            cell.LateStat = stat.Entering(tick) - cell.Stat;
            cell.LateDamage = damage.Entering(tick) - cell.Damage;
        }
        return cells;
    }

    static T Span<T>(KindValues* values, ushort timeline, int tick, bool backward, out bool has) where T : unmanaged
    {
        var head = values->HeadOf(timeline, (ushort)tick);
        has = head != null && (*head >> values->Shift + (backward ? 2 : 1) & 1) != 0;
        return has ? *(T*)((byte*)head + (backward ? values->Back : values->Front)) : default;
    }

    readonly struct Pulses<TEval> where TEval : struct, IKindSpanValues<int>
    {
        readonly KindStore _store;
        readonly KindSectionView _section;
        readonly LibraryTimeline* _timeline;
        readonly LibraryKindTimeline* _kinds;
        readonly ushort* _routes;
        readonly int _kind, _part, _side;
        readonly ushort _id;
        readonly HashSet<(ushort Window, ushort Feeder)> _starts = new();

        internal Pulses(KindStore store, in LibraryView view, int timeline, string kind, string method, bool backward)
        {
            _store = store;
            _section = view.Kinds;
            _timeline = view.Timelines + timeline;
            _id = (ushort)(timeline + 1);
            _kinds = _section.TimelineOf(_id);
            _kind = store.IndexOf(kind);
            _side = backward ? 1 : 0;
            _routes = store.Join(kind, sizeof(int), method, 0, out _part);
            for (var tick = 0; tick < _timeline->Duration; tick++)
                foreach (var e in At(tick, 0))
                    if (e.Op == (byte)KindEventOp.PulseStart) _starts.Add((e.Window, e.Feeder));
        }

        IEnumerable<LibraryKindEvent> At(int tick, int side)
        {
            var found = new List<LibraryKindEvent>();
            var events = _section.Events(_kinds);
            for (var n = _section.EventStart(_kinds, tick, side); n < _section.EventEnd(_kinds, tick, side); n++)
                if (events[n].Op >= (byte)KindEventOp.PulseStart && _section.Feeders[events[n].Feeder].Kind == _kind) found.Add(events[n]);
            return found;
        }

        int Value(ushort window, ushort feeder, int tick)
        {
            var route = _routes[_section.Feeders[feeder].Ordinal];
            var step = _store.StepOf(_id, window, (ushort)tick);
            var eval = default(TEval);
            return route >> 8 == _part && step != null && eval.Evaluate(route & 0xff, step, _timeline, (ushort)tick, _side == 1, out var value) ? value : 0;
        }

        internal int Crossing(int tick)
        {
            var total = 0;
            foreach (var e in At(tick, _side)) total += Value(e.Window, e.Feeder, tick);
            return total;
        }

        internal int Entering(int tick)
        {
            var total = 0;
            var windows = _section.Windows(_kinds);
            foreach (var (window, feeder) in _starts)
                if (tick >= windows[window].Start && tick < windows[window].End) total += Value(window, feeder, tick);
            foreach (var e in At(tick, _side))
                if (e.Op != (byte)KindEventOp.PulseStart) total += Value(e.Window, e.Feeder, tick);
            return total;
        }
    }

    T* Own<T>(long count) where T : unmanaged
    {
        var bytes = (nuint)Math.Max(1, count) * (nuint)sizeof(T);
        var at = Native.Zeroed(bytes);
        _owned.Add((nint)at);
        DenseBytes += (long)bytes;
        return (T*)at;
    }

    T* Own<T>(List<T> items) where T : unmanaged
    {
        var at = Own<T>(items.Count);
        CollectionsMarshal.AsSpan(items).CopyTo(new Span<T>(at, items.Count));
        return at;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static uint Wrap(Row* row, uint at)
        => at < (uint)row->Duration ? at : row->Loops != 0 ? at % (uint)row->Duration : (uint)row->Duration;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Segment* Locate(Row* row, uint at)
    {
        var block = Blocks + row->Block + (at >> 6);
        return Segments + block->First + BitOperations.PopCount(block->Edges & ulong.MaxValue >> (int)(63 - (at & 63)));
    }

    public void Dispose()
    {
        foreach (var at in _owned) NativeMemory.AlignedFree((void*)at);
        _owned.Clear();
    }
}

static unsafe class Native
{
    internal static void* Zeroed(nuint bytes)
    {
        var at = NativeMemory.AlignedAlloc(bytes, 64);
        NativeMemory.Clear(at, bytes);
        return at;
    }

    internal static T* Zeroed<T>(long count) where T : unmanaged => (T*)Zeroed((nuint)count * (nuint)sizeof(T));
}
