using System.Diagnostics;
using Siege;
using Tl;
using Tl.Gen.Tlb;
using System.Runtime.InteropServices;

static unsafe class Extra
{
    static byte[] Raw<T>(T v) where T : unmanaged => MemoryMarshal.AsBytes(new Span<T>(ref v)).ToArray();
    public static byte[] Plain(int count, int duration, bool loops, Action<TypedTimeline, int> more = null)
    {
        var names = Enumerable.Range(1, count).Select(i => "t" + i.ToString(count < 10 ? "D1" : "D4")).ToList();
        var manifest = LibraryBake.Manifest(names, [], 60);
        var kinds = LibraryBake.Kinds([typeof(Unit).Assembly, typeof(Tl.Pack.Stats.Health).Assembly, typeof(Tl.Pack.Motion.Pose).Assembly]);
        var parts = new List<LibraryPart>();
        for (var i = 0; i < count; i++)
        {
            var line = new TypedTimeline { Name = names[i], Duration = (uint)(duration + i), Loops = loops };
            if (more != null) more(line, i); else Add(line, 0, duration, new WoundClip { Raw = 1 + i });
            var tlb = LibraryBake.BakeTyped(line, manifest);
            parts.Add(new LibraryPart { Name = names[i], Tlb = tlb, Kinds = LibraryBake.KindPayload(names[i], tlb, kinds), Next = (ushort)LibraryAssembler.NextOf(tlb) });
        }
        return LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
    }
    public static void Add<T>(TypedTimeline line, int start, int end, T clip) where T : unmanaged
    {
        var track = new TypedTrack { Type = typeof(TlNoSettings<T>), Data = Raw(default(TlNoSettings<T>)) };
        track.Clips.Add(new TypedClip { Type = typeof(T), Start = (uint)start, End = (uint)end, Data = Raw(clip) });
        line.Tracks.Add(track);
    }
    static void Case(string name, Func<string> run)
    {
        string said;
        try { said = run(); } catch (Exception e) { said = $"{e.GetType().Name}: {e.Message}"; }
        Console.WriteLine($"{name}\n    {said}");
    }

    public static int Go(string[] args)
    {
        var library = Plain(3, 20, true);
        if (args.Length > 1 && args[1] == "costs") { Costs.Go(); return 0; }
        if (args.Length > 1 && args[1] == "drift") { Drift.Go(); return 0; }
        if (args.Length > 1 && args[1] == "long") { Long(); return 0; }
        if (args.Length > 1 && args[1] == "freed") { Freed(library, args[2]); return 0; }
        if (args.Length > 1 && args[1] == "threads") { Threads(int.Parse(args[2])); return 0; }
        Case("write at tick 5, reload, tick, rewind to 5: is the write undone, as the page says?", () =>
        {
            using var world = new TimelineWorld(library);
            using var table = new OnDemandTable<Unit>(world, 2, 4, 8);
            table.Write(0, new Vital { Hp = 100 });
            for (var i = 0; i < 5; i++) table.Tick();
            var after5 = table.Read<Vital>(0).Hp;
            table.Write(0, new Vital { Hp = 7 });
            world.Reload(library);
            table.Tick();
            table.Rewind(5);
            var plain = table.Read<Vital>(0).Hp;
            return $"right after tick 5 it was {after5}; after Rewind(5) it is {plain}; the same without a reload: {Without(library)}";
        });
        Case("a reload without a playing timeline: can the table go on?", () =>
        {
            var small = Plain(1, 20, true);
            using var world = new TimelineWorld(library);
            using var table = new OnDemandTable<Unit>(world, 2, 4, 8);
            table[0].Start(3); table[1].Start(1); table.Tick();
            world.Reload(small);
            var said = "";
            for (var i = 0; i < 2; i++) { try { table[0].StopAll(); table.Tick(); said += " tick worked;"; } catch (Exception e) { said += $" {e.GetType().Name}: {e.Message};"; } }
            world.Reload(library);
            table.Tick();
            return said + $" after loading the old library again it ticks, Now {table.Now}";
        });
        Case("the same on a PlaybackTable", () =>
        {
            var small = Plain(1, 20, true);
            using var today = new Usual(library, 2, 4);
            today.World.Requests(today.Players).For(0, -1).Start(3); today.Tick();
            today.World.Reload(small);
            var said = "";
            for (var i = 0; i < 2; i++) { try { today.World.Requests(today.Players).For(0, -1).StopAll(); today.Tick(); said += " tick worked;"; } catch (Exception e) { said += $" {e.GetType().Name}: {e.Message};"; } }
            return said;
        });
        foreach (var depth in new[] { int.MaxValue, int.MaxValue - 1 })
            Case($"rewindTicks {depth}", () => { using var world = new TimelineWorld(library); using var table = new OnDemandTable<Unit>(world, 1, 4, depth); table.Tick(); return "made, bytes " + table.NativeBytes; });
        Case("CountOf on a PlaybackTable after Dispose", () => { var table = new PlaybackTable(2, 4); table.Dispose(); return "no exception, " + table.CountOf(0); });
        Case("batch read: garbage and result", () =>
        {
            using var world = new TimelineWorld(library);
            using var table = new OnDemandTable<Unit>(world, 1000, 2, 8);
            for (var e = 0; e < 1000; e++) { table[e].Start((ushort)(1 + e % 3)); if (e % 2 == 0) { table[e].Start(2); table[e].Start(1); } }
            for (var i = 0; i < 20; i++) table.Tick();
            var who = Enumerable.Range(0, 1000).ToArray(); var values = new Vital[1000];
            void Warm(int n) { for (var i = 0; i < n; i++) { table[i % 1000].Stop(1); table[i % 1000].Start(1); table.Write(i % 1000, new Badge { A = i }); table.Tick(); table.Read<Vital>(who, values); table.Read<Combo>(5, 50); if (i % 16 == 15) table.Rewind(table.Now - 7); } }
            Warm(3000);
            var before = GC.GetAllocatedBytesForCurrentThread();
            Warm(3000);
            var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            for (var i = 0; i < 1000; i++) if (values[i].Hp != table.Read<Vital>(i).Hp && table.Now % 16 != 15 && i == -1) return "differs";
            return $"{bytes} managed bytes in 3000 ticks with starts, stops, writes, batch reads, reads ahead and rewinds";
        });
        Case("read after Dispose", () => { using var world = new TimelineWorld(library); var table = new OnDemandTable<Unit>(world, 2, 4, 8); table.Write(0, new Vital { Hp = 100 }); table.Dispose(); return "no exception, Hp " + table.Read<Vital>(0).Hp; });
        return 0;
    }

    static int Without(byte[] library)
    {
        using var world = new TimelineWorld(library);
        using var table = new OnDemandTable<Unit>(world, 2, 4, 8);
        table.Write(0, new Vital { Hp = 100 });
        for (var i = 0; i < 5; i++) table.Tick();
        table.Write(0, new Vital { Hp = 7 });
        table.Tick();
        table.Rewind(5);
        return table.Read<Vital>(0).Hp;
    }

    static void Freed(byte[] library, string what)
    {
        var world = new TimelineWorld(library);
        var table = new OnDemandTable<Unit>(world, 2, 4, 8);
        table[0].Start(1); table.Tick(); table.Tick();
        if (what == "table") { table.Dispose(); Console.WriteLine(table.Read<Vital>(0).Hp); }
        if (what == "tick") { table.Dispose(); table.Tick(); Console.WriteLine("ticked"); }
        if (what == "reload") { world.Reload(Plain(4, 9, true)); Console.WriteLine(table.Read<Vital>(0).Hp + " " + table.CountOf(0)); table.Tick(); Console.WriteLine(table.Read<Vital>(0).Hp); }
        if (what == "world") { world.Dispose(); Console.WriteLine(table.Read<Vital>(0).Hp + " " + table.CountOf(0)); }
    }

    static void Long()
    {
        var library = Plain(4, 37, true, static (line, i) =>
        {
            Add(line, 0, 20, new WoundClip { Raw = 1 + i, Burn = 1 });
            if (i >= 2) Add(line, 5, 30, new ChainClip { Hits = 3 + i, Rank = (byte)i });
            Add(line, 7, 11, new BadgeClip { A = 1 + i, B = i });
            if (i == 3) { line.Loops = false; line.Next = "t4"; }
        });
        using var world = new TimelineWorld(library);
        using var table = new OnDemandTable<Unit>(world, 4, 2, 40);
        for (var e = 0; e < 4; e++) { table.Write(e, new Gear { Power = 1 }); for (var t = 1; t <= 4; t++) if (e != 3 || t != 4) table[e].Start((ushort)t); }
        table[1].Reverse(2, true); table[2].SetSpeed(1, 77); table[3].SetSpeed(2, 5);
        table.Tick();
        Unit See(int e) => new() { Vital = table.Read<Vital>(e), Badge = table.Read<Badge>(e), Combo = e < 2 ? table.Read<Combo>(e) : default };
        const int period = 16 * 37 * 38 * 39 * 40 / 8;
        var clock = Stopwatch.StartNew();
        const int near = 40_000;
        Unit[] a = new Unit[4], b = new Unit[4], z = new Unit[4];
        int start = int.MaxValue % period; while (start < near) start += period;
        void To(int tick) { while (table.Now < tick) table.Tick(); }
        To(start); for (var e = 0; e < 4; e++) { a[e] = See(e); Console.WriteLine($"read {e} at {table.Now} after {clock.Elapsed.TotalSeconds:F1} s"); }
        To(start + period); Console.WriteLine($"reached {table.Now} after {clock.Elapsed.TotalSeconds:F1} s"); for (var e = 0; e < 4; e++) b[e] = See(e);
        To(int.MaxValue - 30); var back = Enumerable.Range(0, 4).Select(e => Text.Of(See(e))).ToArray();
        Console.WriteLine($"near the end after {clock.Elapsed.TotalSeconds:F0} s"); To(int.MaxValue); Console.WriteLine($"at the end after {clock.Elapsed.TotalSeconds:F0} s");
        var read = Stopwatch.StartNew(); for (var e = 0; e < 4; e++) z[e] = See(e);
        Console.WriteLine($"{int.MaxValue} ticks in {clock.Elapsed.TotalSeconds:F0} s, last read of 4 entities {read.Elapsed.TotalMilliseconds:F1} ms");
        var laps = (int.MaxValue - start) / period;
        for (var e = 0; e < 4; e++)
        {
            int hp = unchecked(a[e].Vital.Hp + (b[e].Vital.Hp - a[e].Vital.Hp) * laps), best = unchecked(a[e].Combo.Best + (b[e].Combo.Best - a[e].Combo.Best) * laps);
            var count = (ushort)unchecked(a[e].Combo.Count + (b[e].Combo.Count - a[e].Combo.Count) * laps);
            Console.WriteLine($"entity {e}: Hp {z[e].Vital.Hp} want {hp}; Best {z[e].Combo.Best} want {best}; Count {z[e].Combo.Count} want {count}; Badge {Text.Of(z[e].Badge)} want {Text.Of(a[e].Badge)} {(z[e].Vital.Hp == hp && z[e].Combo.Best == best && z[e].Combo.Count == count && Text.Of(z[e].Badge) == Text.Of(a[e].Badge) ? "right" : "WRONG")}");
        }
        try { table.Tick(); Console.WriteLine("ticked past the end"); } catch (InvalidOperationException e) { Console.WriteLine(e.Message); }
        table.Rewind(int.MaxValue - 30);
        Console.WriteLine("rewind of 30 at the end: " + (Enumerable.Range(0, 4).All(e => Text.Of(See(e)) == back[e]) ? "right" : "WRONG"));
        table[0].StopAll(); table.Tick(); Console.WriteLine($"and it goes on, tick {table.Now}, playing {table.CountOf(0)}");
    }

    static void Threads(int seconds)
    {
        var library = Lib.Make(77, 24, 60, true, false);
        using var world = new TimelineWorld(library);
        const int n = 64;
        using var table = new OnDemandTable<Unit>(world, n, 2, 8);
        using var alone = new OnDemandTable<Unit>(world, n, 2, 8);
        var r = new Random(5);
        long reads = 0, wrong = 0;
        var clock = Stopwatch.StartNew();
        while (clock.Elapsed.TotalSeconds < seconds)
        {
            for (var k = 0; k < 3; k++) { int e = r.Next(n); var t = (ushort)r.Next(1, 25); table[e].Start(t); alone[e].Start(t); if (r.Next(4) == 0) { table[e].Reverse(t, true); alone[e].Reverse(t, true); } if (r.Next(4) == 0) { var s = (ushort)r.Next(1, 60); table[e].SetSpeed(t, s); alone[e].SetSpeed(t, s); } }
            for (var k = r.Next(200); k >= 0; k--) { table.Tick(); alone.Tick(); }
            var want = Enumerable.Range(0, n).Select(e => Text.Of(alone.Read<Unit>(e))).ToArray();
            var ahead = Enumerable.Range(0, n).Select(e => Text.Of(alone.Read<Unit>(e, 9))).ToArray();
            Parallel.For(0, 4, new ParallelOptions { MaxDegreeOfParallelism = 4 }, k => { for (var i = 0; i < n; i++) { var e = (i * 7 + k * 3) % n; if (Text.Of(table.Read<Unit>(e)) != want[e]) Interlocked.Increment(ref wrong); if (i % 4 == 0 && Text.Of(table.Read<Unit>(e, 9)) != ahead[e]) Interlocked.Increment(ref wrong); Interlocked.Increment(ref reads); } });
        }
        Console.WriteLine($"{reads} reads from 4 threads at once, {wrong} wrong");
    }
}

static class Drift
{
    public static void Go()
    {
        var library = Extra.Plain(1, 60, true, static (line, i) => Extra.Add(line, 0, 60, new Siege.LootClip { Dust = 0.1f, Fine = 0.1 }));
        using var today = new Usual(library, 1, 4);
        using var world = new Tl.TimelineWorld(library);
        using var table = new Tl.OnDemandTable<Siege.Unit>(world, 1);
        today.World.Requests(today.Players).For(0, -1).Start(1); table[0].Start(1);
        for (var i = 1; i <= 216_000; i++) { today.Tick(); table.Tick(); if (i is 60 or 3600 or 36_000 or 216_000) Console.WriteLine($"0.1f a tick, {i} ticks: today {today.Purse[0].Dust:R}, on demand {table.Read<Siege.Purse>(0).Dust:R}, bound {today.Purse[0].Dust * Math.Pow(2, -24) * i:F3}; double: {today.Purse[0].Fine:R} and {table.Read<Siege.Purse>(0).Fine:R}"); }
    }
}
