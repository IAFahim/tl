using System.Diagnostics;
using System.Globalization;
using Tl;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
foreach (var n in new[] { 0, 128, 8192 })
{
    const int count = 8192;
    using var world = new TimelineWorld(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "kinds.tlib")));
    using var players = new PlaybackTable(count);
    using var kinds = new KindStore(world, players);
    for (int i = 0; i < n; i++) players.Start(i * count / n, 1);
    world.Tick(players);
    var hits = kinds.Pulses<int>(Enumerable.Range(0, kinds.KindCount)
        .Select(kinds.NameOf).Single(x => x == "Damage" || x.EndsWith(".Damage", StringComparison.Ordinal)));
    for (var i = 0; i < n; i++) hits.To(i * count / n, i + 1);
    world.Tick(players);
    using var image = new PlaybackImage();
    players.Save(image);
    var expected = Digest(players, kinds);
    var entries = CountEntries(kinds);
    if (n != 0 && entries == 0) throw new Exception("Expected populated kind tables");
    Console.Write($"active={n}/{count} entries={entries} length={image.Length} ");
    foreach (var saving in new[] { true, false })
    {
        var ms = new double[7];
        var allocations = new long[7];
        for (var rep = -1; rep < ms.Length; rep++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            var start = Stopwatch.GetTimestamp();
            for (var i = 0; i < 48; i++)
                if (saving) players.Save(image); else players.Restore(image);
            if (rep < 0) continue;
            ms[rep] = Stopwatch.GetElapsedTime(start).TotalMilliseconds / 48;
            allocations[rep] = (GC.GetAllocatedBytesForCurrentThread() - before) / 48;
        }
        Array.Sort(ms); Array.Sort(allocations);
        Console.Write($"{(saving ? "save" : "restore")}Ms={ms[3]:F5} allocB={allocations[3]} ");
    }
    world.Tick(players);
    players.Restore(image);
    var restored = Digest(players, kinds);
    if (restored != expected) throw new Exception("Restored state mismatch");
    Console.WriteLine($"digest={restored:X16}");
}

static unsafe ulong Digest(PlaybackTable players, KindStore kinds)
{
    var hash = TlStateHash.Begin();
    var view = players.SystemView;
    for (var e = 0; e < players.EntityCapacity; e++)
    {
        hash.Int(view.CountOf(e));
        for (var s = 0; s < view.CountOf(e); s++)
            hash.Lane(*(ulong*)view.SlotOf(e, s));
    }
    for (var k = 0; k < kinds.KindCount; k++)
    {
        var table = kinds.Table(k);
        if (table == null) continue;
        for (var w = 0; w < table->Words; w++) { hash.Lane(table->Active[w]); hash.Lane(table->Enabled[w]); }
        for (var r = 0; r < table->Rows; r++)
        {
            var n = table->Length[r]; hash.Int(n);
            for (var i = 0; i < n * table->Stride; i++) hash.Int(table->Data(r)[i]);
        }
    }
    return hash.Value;
}

static unsafe long CountEntries(KindStore kinds)
{
    var visited = new HashSet<nint>();
    long n = 0;
    for (var k = 0; k < kinds.KindCount; k++)
    {
        var table = kinds.Table(k);
        if (table == null || !visited.Add((nint)table)) continue;
        for (var r = 0; r < table->Rows; r++) n += table->Length[r];
    }
    return n;
}
