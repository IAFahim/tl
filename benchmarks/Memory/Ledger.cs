using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Tl;

namespace MemoryBench;

public enum Where { Slots, Cells, Ahead, Rows, Entity, Waiting, Rare, Columns, Game, Library, Values, Packed }

public readonly record struct Part(Where Where, string Name, long Bytes)
{
    public bool Shared => Where >= Where.Library;
}

public sealed unsafe class Ledger
{
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly MethodInfo Reader = typeof(Ledger).GetMethod(nameof(Read), BindingFlags.Static | BindingFlags.NonPublic)!;
    static readonly Dictionary<(Type, string), FieldInfo> Fields = [];
    static readonly Dictionary<Type, Func<nint, int, object>> Readers = [];

    readonly Dictionary<(Where, string), long> _parts = [];
    readonly HashSet<nint> _seen = [];

    [DllImport("libc")] static extern nuint malloc_usable_size(void* block);
    [DllImport("libc")] static extern Info mallinfo2();
    [DllImport("libc")] static extern int malloc_trim(nuint pad);

    struct Info
    {
#pragma warning disable CS0649
        public nuint Arena, Ordblks, Smblks, Hblks, Hblkhd, Usmblks, Fsmblks, Uordblks, Fordblks, Keepcost;
#pragma warning restore CS0649
    }

    public static bool Supported => OperatingSystem.IsLinux() && RuntimeInformation.RuntimeIdentifier.IndexOf("musl", StringComparison.Ordinal) < 0;

    public static long Allocated()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        malloc_trim(0);
        var info = mallinfo2();
        return (long)(info.Uordblks + info.Hblkhd);
    }

    public static long Resident()
    {
        foreach (var line in File.ReadLines("/proc/self/status"))
            if (line.StartsWith("RssAnon:", StringComparison.Ordinal)) return long.Parse(line.Split(' ', StringSplitOptions.RemoveEmptyEntries)[1]) * 1024;
        return 0;
    }

    public static Part[] Of(IScene scene)
    {
        var ledger = new Ledger();
        ledger.Table(scene.Players);
        ledger.Store(scene.Store, scene.Players);
        ledger.World(scene.World);
        foreach (var block in scene.Blocks) ledger.Add(Where.Game, "the game's own components and orders", block);
        foreach (var events in scene.Events) ledger.Add(Where.Waiting, "events", Item(events, "_header"), "Items");
        foreach (var events in scene.Events) ledger.Add(Where.Waiting, "events", At(events, "_header"));
        return [.. ledger._parts.Select(static p => new Part(p.Key.Item1, p.Key.Item2, p.Value)).OrderBy(static p => p.Where).ThenByDescending(static p => p.Bytes)];
    }

    static object Read<T>(nint at, int index) where T : unmanaged => ((T*)at)[index];

    static FieldInfo Field(Type type, string name)
    {
        if (!Fields.TryGetValue((type, name), out var field))
            Fields.Add((type, name), field = type.GetField(name, Any) ?? throw new MissingFieldException(type.Name, name));
        return field;
    }

    static T Get<T>(object owner, string name) => (T)Field(owner.GetType(), name).GetValue(owner)!;

    static nint At(object owner, string name) => Field(owner.GetType(), name).GetValue(owner) is { } value ? (nint)Pointer.Unbox(value) : 0;

    static object Item(object owner, string name, int index = 0)
    {
        var type = Field(owner.GetType(), name).FieldType.GetElementType()!;
        if (!Readers.TryGetValue(type, out var read)) Readers.Add(type, read = Reader.MakeGenericMethod(type).CreateDelegate<Func<nint, int, object>>());
        return read(At(owner, name), index);
    }

    void Add(Where where, string name, nint block)
    {
        if (block == 0 || !_seen.Add(block)) return;
        _parts[(where, name)] = _parts.GetValueOrDefault((where, name)) + (long)malloc_usable_size((void*)block);
    }

    void Add(Where where, string name, object owner, params ReadOnlySpan<string> fields)
    {
        foreach (var field in fields) Add(where, name, At(owner, field));
    }

    void Many(Where where, string name, nint blocks, int count)
    {
        for (var i = 0; blocks != 0 && i < count; i++) Add(where, name, ((nint*)blocks)[i]);
    }

    void Table(PlaybackTable players)
    {
        Add(Where.Slots, "playback slots", players, "_slots");
        Add(Where.Slots, "slots of entities that hold more", players, "_blocks");
        Add(Where.Slots, "due ticks without kinds", players, "Next", "_blockDue");
        Add(Where.Entity, "playback counts", players, "_counts");
        Add(Where.Entity, "bits per entity", players, "_spilled", "_playing", "_dense", "Stirred");
        foreach (var queue in new[] { "_consumer", "_pending", "_closing" })
        {
            Add(Where.Waiting, "requests", At(players, queue));
            Add(Where.Waiting, "requests", Item(players, queue), "_items");
        }
        Add(Where.Rare, "instance keys", Get<object>(players, "_keys"), "Items");
        Add(Where.Rare, "handover history", Get<object>(players, "_history"), "Items");
    }

    void Store(KindStore store, PlaybackTable players)
    {
        var kinds = Math.Max(1, store.KindCount);
        var words = players.PlayingWords;
        Add(Where.Entity, "kinds each entity can reach", store, "_mask");
        Add(Where.Entity, "bits per entity", store, "_closedEntity", "_unpacked", "_tries", "_tells");
        Add(Where.Entity, "chunk headers", store, "_chunks", "_sides");
        Many(Where.Entity, "bits per entity", At(store, "_ranks"), kinds);
        Many(Where.Entity, "bits per entity", At(store, "_listed"), kinds);
        Many(Where.Entity, "bits per entity", At(store, "_allowed"), 64);
        foreach (var at in Get<System.Collections.IDictionary>(store, "_columns").Values) Add(Where.Columns, "columns the store owns", (nint)at);
        for (var w = 0; At(store, "_chunks") != 0 && w < words; w++)
        {
            var chunk = Item(store, "_chunks", w);
            Add(Where.Cells, "cells and due ticks", chunk, "Due");
            Add(Where.Ahead, "values read 32 ticks ahead", chunk, "Window");
            Add(Where.Cells, "cells of other speeds", Item(store, "_sides", w), "Below");
        }
        Add(Where.Ahead, "values kept for the next system", store, "_kept");
        for (var k = 0; k < store.KindCount; k++) if (store.Table(k) is not null and var table) Rows(*table);
        Add(Where.Waiting, "queued pulses", store, "_queues", "_pulseHits");
        for (var k = 0; k < store.KindCount; k++)
        {
            Add(Where.Waiting, "queued pulses", Item(store, "_queues", k), "Items");
            Add(Where.Waiting, "queued pulses", Item(store, "_pulseHits", k), "Items");
        }
        var crossings = Get<object>(store, "_crossings");
        Add(Where.Waiting, "ticks crossed at other speeds", crossings, "Items");
        for (var i = 0; i < Get<int>(crossings, "Capacity"); i++) Add(Where.Waiting, "ticks crossed at other speeds", Get<object>(Item(crossings, "Items", i), "Value"), "Items");
        Shared(store, kinds);
        if (At(store, "_pack") != 0) Pack(Item(store, "_pack"));
    }

    void Rows(object table)
    {
        var rows = Get<int>(table, "Rows");
        Add(Where.Entity, "kind rows, fixed part", table, "Entity", "Length");
        Add(Where.Entity, "bits per entity", table, "Active", "Enabled", "Spilled", "_pages");
        Many(Where.Rows, "kind entries", At(table, "_pages"), Get<int>(table, "Words"));
        Add(Where.Entity, "kind rows, fixed part", table, "_heap", "_provenance");
        for (var r = 0; r < rows; r++)
            if ((((ulong*)At(table, "Spilled"))[r >> 6] >> r & 1) != 0)
            {
                var bytes = Get<int>(table, "_rowBytes");
                Add(Where.Rows, "kind entries", Get<int>(table, "Inline") == 0 ? ((nint*)At(table, "_heap"))[r] : *(nint*)(((nint*)At(table, "_pages"))[r >> 6] + (r & 63) * bytes));
            }
        Many(Where.Rows, "kind entries", At(table, "_provenance"), rows);
    }

    void Shared(KindStore store, int kinds)
    {
        const string Index = "which clips play at each tick", Spans = "value of each tick", Pulses = "pulses of each tick";
        Add(Where.Values, Index, store, "_closure", "_pairs", "_pairStart", "_windowBase", "_spanMeta", "_pulseBase", "_pulseBits", "_pulseMasks", "_ranks", "_listed", "_tables", "_allowed", "_packFrom", "_shapes", "_ears");
        var windows = Get<int>(store, "_windowTotal");
        for (var w = 0; At(store, "_windows") != 0 && w < windows; w++) Add(Where.Values, Index, Item(store, "_windows", w), "Steps");
        Add(Where.Values, Index, store, "_windows");
        Add(Where.Values, Index, store.Score, "CellBase", "Start", "Spans");
        foreach (var routes in Get<ushort*[]>(store, "_routes")) Add(Where.Values, Index, (nint)routes);
        for (var k = 0; k < kinds; k++)
        {
            Add(Where.Values, Spans, Item(store, "_values", k), "Row", "Data");
            Add(Where.Values, Pulses, Item(store, "_pulseValues", k), "Start", "Data", "Origin");
            if (At(store, "_capturedPulses") != 0) Add(Where.Waiting, "queued pulses", Item(store, "_capturedPulses", k), "Start");
        }
        Add(Where.Values, Spans, store, "_values");
        Add(Where.Values, Pulses, store, "_pulseValues");
        for (var k = 0; At(store, "_lists") != 0 && k < 128; k++) Add(Where.Values, "values listed one by one", Item(store, "_lists", k), "Start", "Data", "Origin");
        Add(Where.Values, "values listed one by one", store, "_lists");
    }

    void Pack(object pack)
    {
        const string Coded = "values of each tick as 16-bit words", Now = "this tick's words", Listed = "values listed one by one";
        Add(Where.Packed, Coded, pack, "Spans", "Lifts", "Calm", "Edges", "CalmAt", "Span", "Duration", "Word", "Fields", "Kind", "Ear", "EarBit", "Ticks");
        Add(Where.Packed, Now, pack, "Frame", "Rise", "Where", "First", "Now", "Used", "Cast", "Marked");
        foreach (var bag in new[] { "Few", "Runs", "Whole" }) Add(Where.Packed, Now, Get<object>(pack, bag), "Items");
        for (var k = 0; k < 64; k++)
        {
            var kind = Item(pack, "Kind", k);
            for (var i = 0; i < Get<int>(kind, "Count"); i++) Add(Where.Packed, Coded, Item(pack, "Fields", Get<int>(kind, "First") + i), "Table");
        }
        for (var i = 0; At(pack, "Lists") != 0 && i < 192; i++) Add(Where.Packed, Listed, Item(pack, "Lists", i), "At", "Data");
        Add(Where.Packed, Listed, pack, "Lists");
    }

    void World(TimelineWorld world)
    {
        const string Steps = "clips laid out for playing";
        var view = world.SystemView;
        Add(Where.Library, "baked file", world, "_base");
        Add(Where.Library, Steps, world, "_markers", "_chained");
        Add(Where.Library, Steps, (nint)view.Timelines);
        Add(Where.Library, Steps, (nint)view.Texts);
        for (var t = 0; t < view.TimelineCount; t++)
        {
            ref var timeline = ref view.Timelines[t];
            Add(Where.Library, Steps, (nint)timeline.Events);
            Add(Where.Library, Steps, (nint)timeline.EventTickBits);
            Add(Where.Library, Steps, (nint)timeline.Binds);
            for (var s = 0; s < timeline.StageCount; s++)
            {
                if (timeline.Stages[s].Steps == null) continue;
                Add(Where.Library, Steps, (nint)timeline.Stages[s].Steps);
                break;
            }
            Add(Where.Library, Steps, (nint)timeline.Stages);
        }
        foreach (var arena in Get<List<nint>>(world, "_arenas")) Add(Where.Library, Steps, arena);
    }
}
