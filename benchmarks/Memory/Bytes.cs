using Tl;

namespace MemoryBench;

public sealed record Bytes
{
    public required string Scene { get; init; }
    public required int Entities { get; init; }
    public required int Slots { get; init; }
    public required int Kinds { get; init; }
    public required double Playing { get; init; }
    public required int Steps { get; init; }
    public required Part[] Parts { get; init; }
    public required long Allocated { get; init; }
    public required long Resident { get; init; }
    public required long GameColumns { get; init; }
    public long Named => Parts.Sum(static p => p.Bytes);
    public long Unnamed => Allocated - Named;

    public static Bytes Of(Func<IScene> open, int steps)
    {
        using (var first = open())
        {
            for (var i = 0; i < 64; i++) first.Step(i);
            _ = Live(first) + Ledger.Of(first).Length;
        }
        _ = Ledger.Allocated();
        var resident = Ledger.Resident();
        var scene = open();
        for (var i = 0; i < steps; i++) scene.Step(i);
        var live = Live(scene);
        var parts = Ledger.Of(scene);
        var allocated = Ledger.Allocated();
        resident = Ledger.Resident() - resident;
        var bytes = new Bytes
        {
            Scene = scene.Name,
            Entities = scene.Players.EntityCapacity,
            Slots = scene.Players.SlotsPerEntity,
            Kinds = Reached(scene.Store),
            Playing = live / (double)scene.Players.EntityCapacity,
            Steps = steps,
            Parts = parts,
            Allocated = 0,
            Resident = resident,
            GameColumns = scene.Columns.Sum(static c => c.Bytes),
        };
        scene.Dispose();
        return bytes with { Allocated = allocated - Ledger.Allocated() };
    }

    static unsafe int Reached(KindStore store)
    {
        var count = 0;
        for (var k = 0; k < store.KindCount; k++) if (store.Table(k) != null) count++;
        return count;
    }

    public static unsafe long Live(IScene scene)
    {
        _ = scene.Players.SystemPlaying;
        var view = scene.Players.SystemView;
        var live = 0L;
        for (var e = 0; e < view.EntityCount; e++)
        {
            var slots = view.RunOf(e);
            for (var i = 0; i < view.SlotCountOf(e); i++) if (slots[i].Timeline != 0) live++;
        }
        return live;
    }

    public long Each => Parts.Where(static p => p.Where < Where.Game).Sum(static p => p.Bytes);
    public long Once => Parts.Where(static p => p.Shared).Sum(static p => p.Bytes);

    public void Print(TextWriter to)
    {
        to.WriteLine($"{Scene}: {Entities:N0} entities, {Slots} slots each, {Playing:0.0} playing, {Kinds} kinds, after {Steps} steps");
        foreach (var part in Parts)
            if (part.Bytes > 0) to.WriteLine($"  {(part.Shared ? "once" : "each"),-5}{part.Where,-9}{part.Name,-40}{part.Bytes,14:N0} B{(part.Shared ? "" : $"{part.Bytes / (double)Entities,10:0.0} B/entity")}");
        to.WriteLine($"  per entity {Each / (double)Entities:0.0} B, per playing timeline {Each / Math.Max(1, Playing * Entities):0.0} B, shared {Once / 1048576.0:0.00} MB, game columns {GameColumns / (double)Entities:0.0} B/entity (not counted)");
        to.WriteLine($"  named {Named:N0} B, allocated {Allocated:N0} B, unnamed {Unnamed:N0} B ({100.0 * Unnamed / Math.Max(1, Allocated):0.00}%), resident {Resident:N0} B");
    }
}
