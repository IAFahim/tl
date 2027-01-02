using System.Text;

namespace Tl;

public enum KindEventOp : byte { Remove, Insert, PulseStart, PulseEnd, PulseMarker }

public struct LibraryKind
{
    internal const ushort Sets = 2;
    public uint NameOffset, NameLength, ValueBytes, EntryBytes, Capacity;
    public byte Accepts, Mode;
    public ushort Flags;
    public int Order;
    public uint GroupNameOffset, GroupNameLength, GroupCapacity;
}

public struct LibraryFeeder
{
    public ushort Kind;
    public byte Trigger, Ordinal;
    public uint Layout;
    public ulong SourceKey;
    public uint ConsumerOffset, ConsumerLength, MethodOffset, MethodLength;
}

public struct LibraryKindTimeline
{
    public ulong KindMask;
    public uint Windows, WindowCount, EventBits, EventIndex, Events, EventCount, WrapForward, WrapForwardCount, WrapBackward, WrapBackwardCount;
}

public struct LibraryWindow
{
    public ushort Track, Pair, Start, End;
    public uint Slot, Flags;
}

public struct LibraryKindEvent
{
    public ushort Window, Feeder;
    public byte Op, _p0;
    public ushort _p1;
}

public unsafe struct KindSectionView
{
    public byte* Base;
    public uint Bytes;
    public int KindCount, FeederCount, TimelineCount;
    public LibraryKind* Kinds;
    public LibraryFeeder* Feeders;
    public LibraryKindTimeline* Timelines;
    public byte* Strings;
    public uint StringsLength;

    public bool IsEmpty => Base == null;

    public string NameOf(int kind) => Text(Kinds[kind].NameOffset, Kinds[kind].NameLength);

    public string GroupOf(int kind) => Text(Kinds[kind].GroupNameOffset, Kinds[kind].GroupNameLength);

    public string Text(uint offset, uint length) => length == 0 ? string.Empty : Encoding.UTF8.GetString(Strings + offset, (int)length);

    internal string FeederOf(int f) => Text(Feeders[f].ConsumerOffset, Feeders[f].ConsumerLength) + "." + Text(Feeders[f].MethodOffset, Feeders[f].MethodLength) + ":" + Feeders[f].Trigger;

    internal void Fits(int kind, int bytes)
    {
        if (Kinds[kind].ValueBytes != bytes) throw new InvalidOperationException($"Kind '{NameOf(kind)}' is {bytes} bytes in code but {Kinds[kind].ValueBytes} in the loaded library; rebake the library with tl.");
    }

    public int IndexOf(string name)
    {
        for (var k = 0; k < KindCount; k++) if (NameOf(k) == name) return k;
        return -1;
    }

    public LibraryKindTimeline* TimelineOf(ushort timeline) => timeline == 0 || timeline > TimelineCount ? null : Timelines + (timeline - 1);

    public LibraryWindow* Windows(LibraryKindTimeline* t) => (LibraryWindow*)(Base + t->Windows);

    public LibraryKindEvent* Events(LibraryKindTimeline* t) => (LibraryKindEvent*)(Base + t->Events);

    public byte EventBitsAt(LibraryKindTimeline* t, int tick) => (Base + t->EventBits)[tick];

    public uint EventStart(LibraryKindTimeline* t, int tick, int direction) => ((uint*)(Base + t->EventIndex))[tick * 2 + direction];

    public uint EventEnd(LibraryKindTimeline* t, int tick, int direction) => ((uint*)(Base + t->EventIndex))[tick * 2 + direction + 1];

    internal List<uint> PairsOf(int timelines, int* start)
    {
        var pairs = new List<uint>();
        for (var t = 0; t < timelines; t++)
        {
            start[t] = pairs.Count;
            if (KindCount == 0 || Timelines[t].KindMask == 0) continue;
            var set = new SortedSet<uint>();
            foreach (var ev in new ReadOnlySpan<LibraryKindEvent>(Events(Timelines + t), (int)Timelines[t].EventCount))
                if (ev.Op != 0) set.Add((uint)ev.Window << 16 | ev.Feeder);
            pairs.AddRange(set);
        }
        start[timelines] = pairs.Count;
        return pairs;
    }
}

internal static unsafe class KindSectionReader
{
    internal static KindSectionView Create(byte* section, uint length, int timelineCount, LibraryTimeline* timelines)
    {
        if (length < 64) throw Fail("truncated");
        var u = (uint*)section;
        if (u[0] != LibraryLayout.SectionMagic) throw Fail("magic invalid");
        if (u[1] != 1u) throw Fail("version unknown");
        var kinds = u[2];
        var feeders = u[3];
        if (kinds > 64) throw Fail("more than 64 kinds");
        if (u[4] != (uint)timelineCount) throw Fail("timeline count differs from the manifest");
        var feederAt = 64u + 40u * kinds;
        var timelineAt = feederAt + 32u * feeders;
        var dataAt = timelineAt + 48u * (uint)timelineCount;
        if (u[5] != 64u || u[6] != feederAt || u[7] != timelineAt) throw Fail("table offsets invalid");
        if (feederAt < 64u || dataAt < timelineAt || dataAt > length || u[8] < dataAt || (ulong)u[8] + u[9] > length) throw Fail("tables out of bounds");
        var view = CreateView(section, length, timelineCount);
        for (var k = 0; k < view.KindCount; k++)
        {
            var kind = view.Kinds[k];
            if ((ulong)kind.NameOffset + kind.NameLength > view.StringsLength || (ulong)kind.GroupNameOffset + kind.GroupNameLength > view.StringsLength) throw Fail($"kind {k} name out of bounds");
            if (kind.Accepts > 2 || kind.Mode > 1 || kind.Capacity > ushort.MaxValue || kind.Flags > 2 || (kind.Flags != 0 && (kind.Accepts == 0) != (kind.Flags == 2)) || (kind.Flags == 1 && kind.Mode != 0)) throw Fail($"kind {k} fields out of range");
            if (kind.EntryBytes != (kind.Accepts == 0 ? 8u : 8u + ((kind.ValueBytes + 3u) & ~3u))) throw Fail($"kind {k} entry size does not follow its value size");
        }
        for (var f = 0; f < view.FeederCount; f++)
        {
            var feeder = view.Feeders[f];
            if (feeder.Kind >= view.KindCount || feeder.Trigger > 3) throw Fail($"feeder {f} fields out of range");
            if ((ulong)feeder.ConsumerOffset + feeder.ConsumerLength > view.StringsLength || (ulong)feeder.MethodOffset + feeder.MethodLength > view.StringsLength) throw Fail($"feeder {f} name out of bounds");
        }
        for (var i = 0; i < timelineCount; i++) CheckTimeline(view, view.Timelines + i, timelines[i].Duration, i);
        return view;
    }
    internal static KindSectionView CreateView(byte* section, uint length, int timelineCount)
    {
        var u = (uint*)section;
        var kinds = u[2];
        var feeders = u[3];
        var feederAt = 64u + 40u * kinds;
        var timelineAt = feederAt + 32u * feeders;
        return new KindSectionView
        {
            Base = section,
            Bytes = length,
            KindCount = (int)kinds,
            FeederCount = (int)feeders,
            TimelineCount = timelineCount,
            Kinds = (LibraryKind*)(section + 64),
            Feeders = (LibraryFeeder*)(section + feederAt),
            Timelines = (LibraryKindTimeline*)(section + timelineAt),
            Strings = section + u[8],
            StringsLength = u[9],
        };
    }

    static void CheckTimeline(in KindSectionView view, LibraryKindTimeline* t, uint duration, int index)
    {
        if (t->KindMask == 0) return;
        var where = $"timeline {index + 1}";
        if (view.KindCount < 64 && (t->KindMask >> view.KindCount) != 0) throw Fail($"{where} names a kind past the table");
        var total = (ulong)t->EventCount + t->WrapForwardCount + t->WrapBackwardCount;
        if (t->Windows % 8 != 0 || t->EventBits % 8 != 0 || t->EventIndex % 8 != 0 || t->Events % 8 != 0) throw Fail($"{where} offsets must be 8-aligned");
        if ((ulong)t->Windows + 16ul * t->WindowCount > view.Bytes
            || (ulong)t->EventBits + duration > view.Bytes
            || (ulong)t->EventIndex + 4ul * (2ul * duration + 1) > view.Bytes
            || (ulong)t->Events + 8ul * total > view.Bytes) throw Fail($"{where} data out of bounds");
        if (t->WrapForward != t->EventCount || t->WrapBackward != t->EventCount + t->WrapForwardCount) throw Fail($"{where} wrap lists must follow the tick events");
        var windows = (LibraryWindow*)(view.Base + t->Windows);
        for (var w = 0; w < t->WindowCount; w++)
            if (windows[w].Start >= windows[w].End || windows[w].End > duration) throw Fail($"{where} window {w} lies outside the timeline");
        var starts = (uint*)(view.Base + t->EventIndex);
        var last = 0u;
        for (var i = 0; i <= 2 * (int)duration; i++)
        {
            if (starts[i] < last) throw Fail($"{where} event index not ascending");
            last = starts[i];
        }
        if (starts[0] != 0 || last != t->EventCount) throw Fail($"{where} event index does not cover the events");
        var events = (LibraryKindEvent*)(view.Base + t->Events);
        for (ulong e = 0; e < total; e++)
        {
            var ev = events[e];
            if (ev.Window >= t->WindowCount || ev.Feeder >= view.FeederCount || ev.Op > (byte)KindEventOp.PulseMarker) throw Fail($"{where} event {e} fields out of range");
            if ((t->KindMask & (1ul << view.Feeders[ev.Feeder].Kind)) == 0) throw Fail($"{where} event {e} feeds a kind outside the kind mask");
        }
    }

    static ArgumentException Fail(string reason) => new($"game.tlib kind section {reason}; rebake with current tl.");
}
