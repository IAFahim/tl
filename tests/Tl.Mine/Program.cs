using System.Runtime.InteropServices;
using Mine;
using Tl;
using Tl.Gen.Tlb;

namespace Mine
{
    [TlState] public partial struct Lamp { public bool On; public int Bits; public float Level; }
    [TlState] public partial struct Mask { public int Bits; }
    [TlState] public partial struct Peak { public float Level; }
    [TlState] public partial struct Total { public int Value; }

    public struct LampClip { public int Bits; public float Level; }

    [TlKind]
    public struct TotalKind
    {
        public static void Combine(ref int total, in int next) => total += next;
        public static void Apply(in int total, ref Total t) => t.Value += total;
    }

    public struct LampTrack : ITlTrack<LampClip>
    {
        [Feeds(typeof(While<Lamp>))] public static Lamp A(in TlFrame<LampClip> f) => new() { On = true, Bits = f.Clip.Bits | 1 << (f.Tick % 20), Level = f.Clip.Level + f.Progress };
        [Feeds(typeof(While<Mask>))] public static Mask B(in TlFrame<LampClip> f) => new() { Bits = f.Clip.Bits };
        [Feeds(typeof(While<Peak>))] public static Peak C(in TlFrame<LampClip> f) => new() { Level = f.Clip.Level + f.WithinClip };
        [Feeds(typeof(TotalKind))] public static int D(in TlFrame<LampClip> f) => f.Direction * (f.Clip.Bits + f.Tick);
    }

    [TlState] public partial struct Seen { public int Value; public float Mix; public bool Late; }
    [TlState] public partial struct Shade { public int Value; }
    public struct EyeClip : IBlend<EyeClip>
    {
        public int Near; public float Far;
        public void Blend(in EyeClip a, in EyeClip b, float x, out EyeClip r) => r = new EyeClip { Near = a.Near | b.Near, Far = a.Far + (b.Far - a.Far) * x };
    }

    public struct EyeTrack : ITlTrack<EyeClip>
    {
        [Feeds(typeof(While<Seen>))] public static Seen See(in TlFrame<EyeClip> f, in Total total) => new() { Value = f.Clip.Near ^ total.Value * 64 + f.Tick + 1000 * f.WithinClip, Mix = f.Clip.Far + f.Progress + total.Value % 7, Late = f.Has(FrameFlags.Synthetic) || f.IsBackward };
        [Feeds(typeof(While<Shade>))] public static Shade Dim(in TlFrame<EyeClip> f) => new() { Value = f.Clip.Near << (f.Has(FrameFlags.Synthetic) ? 4 : 0) | f.Tick << 12 | (f.IsBackward ? 1 << 30 : 0) };
    }

    [OnDemand]
    public partial struct LampView { public Lamp Lamp; public Mask Mask; public Peak Peak; public Total Total; }
}

unsafe static class Program
{
    static byte[] Raw<T>(T v) where T : unmanaged => MemoryMarshal.AsBytes(new Span<T>(ref v)).ToArray();

    static byte[] Bake(Random r, int count, out bool[] loops, out int[] durations)
    {
        var names = Enumerable.Range(1, count).Select(i => $"line{i:D3}").ToList();
        var manifest = LibraryBake.Manifest(names, [], 60);
        var kinds = LibraryBake.Kinds([typeof(Lamp).Assembly]);
        var parts = new List<LibraryPart>();
        loops = new bool[count + 1];
        durations = new int[count + 1];
        for (var i = 0; i < count; i++)
        {
            var loop = r.Next(2) == 0;
            var duration = loop ? 1 + r.Next(14) : 70 + r.Next(20);
            (loops[i + 1], durations[i + 1]) = (loop, duration);
            var line = new TypedTimeline { Name = names[i], Duration = (uint)duration, Loops = loop };
            for (var n = 1 + r.Next(2); n > 0; n--)
            {
                var track = new TypedTrack { Type = typeof(TlNoSettings<LampClip>), Data = new byte[1] };
                for (var at = r.Next(Math.Max(1, Math.Min(duration, 6))); at < duration;)
                {
                    var end = Math.Min(duration, at + 1 + r.Next(5));
                    track.Clips.Add(new TypedClip { Type = typeof(LampClip), Start = (uint)at, End = (uint)end, Data = Raw(new LampClip { Bits = 1 << r.Next(24), Level = r.Next(1, 40) }) });
                    at = end + r.Next(4);
                }
                line.Tracks.Add(track);
            }
            var tlb = LibraryBake.BakeTyped(line, manifest);
            parts.Add(new LibraryPart { Name = names[i], Tlb = tlb, Kinds = LibraryBake.KindPayload(names[i], tlb, kinds), Next = (ushort)LibraryAssembler.NextOf(tlb) });
        }
        return LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
    }

    const int Rows = 130;

    interface IGame : IDisposable
    {
        void Start(int e, ushort t);
        void Speed(int e, ushort t, ushort rate);
        void Pause(int e, ushort t, bool on);
        void Turn(ushort[][] plays);
        void Step();
        void StartAt(int e, ushort t, ushort at, uint key);
        void Reverse(int e, ushort t, bool back);
        void Seek(int e, ushort t, ushort at);
        void Stop(int e, ushort t);
        LampView Read(int e);
        bool Packed { get; }
    }

    sealed class Table : IGame
    {
        readonly TimelineWorld _w; readonly PlaybackTable _p; readonly KindStore _k; bool _on = true; readonly bool _each; bool _back;
        readonly Lamp[] _a = new Lamp[Rows]; readonly Mask[] _b = new Mask[Rows]; readonly Peak[] _c = new Peak[Rows]; readonly Total[] _d = new Total[Rows]; readonly Seen[] _s = new Seen[Rows]; readonly Shade[] _h = new Shade[Rows]; public (int, float, bool, int) Eye(int e) => (_s[e].Value, _s[e].Mix, _s[e].Late, _h[e].Value);
        public bool Packed { get; private set; } public static long PackedSteps; public static long[] Live = new long[3], Listed = new long[3];
        public void StartAt(int e, ushort t, ushort at, uint key) => _p.Start(e, t, at, key);
        public void Reverse(int e, ushort t, bool back) => _p.Reverse(e, t, back);
        public void Seek(int e, ushort t, ushort at) => _p.Seek(e, t, at);
        public void Stop(int e, ushort t) => _p.Stop(e, t);
        public void Flip() => _on = !_on;
        public string Slots(int e) { var v = _p.View; var s = ""; for (var i = 0; i < v.SlotCountOf(e); i++) { var x = v.RunOf(e)[i]; s += $"[tl {x.Timeline} tick {x.Tick} {x.Flags} rate {x.Rate} phase {x.Phase}] "; } return s; }
        public Table(byte[] lib, bool dense, bool each, bool keep) { _w = new(lib); _p = new(Rows, 4) { KeepHandovers = keep }; _k = new(_w, _p) { DenseEnabled = dense }; _each = each; }
        public void Start(int e, ushort t) => _p.Start(e, t);
        public void Speed(int e, ushort t, ushort r) => _p.SetSpeed(e, t, r);
        public void Pause(int e, ushort t, bool on) { if (on) _p.Pause(e, t); else _p.Resume(e, t); }
        public void Turn(ushort[][] plays)
        {
            if (!_each) { _on = !_on; return; }
            _back = !_back;
            for (var e = 0; e < Rows; e++) foreach (var t in plays[e]) _p.Reverse(e, t, _back);
        }
        public void Step()
        {
            _w.Tick(_p, _on);
            new Tl.Generated.TlAuto_Tl_Fuzz { Lamp = _a, Mask = _b, Peak = _c, Total = _d, Seen = _s, Shade = _h }.Run(_w, _p, _on);
            PackedSteps += _k.PackedEntities; for (var i = 0; i < 3; i++) { var k = _k.IndexOf("Tl.Derived.While_Mine_" + (i == 0 ? "Lamp" : i == 1 ? "Mask" : "Seen")); if (_k.PackedEntities != 0) { Live[i] += _k.IsPacking(k) ? 1 : 0; Listed[i] += _k.HasLists(k) ? 1 : 0; } } Packed |= _k.PackedEntities != 0;
        }
        public LampView Read(int e) => new() { Lamp = _a[e], Mask = _b[e], Peak = _c[e], Total = _d[e] };
        public void Dispose() { _k.Dispose(); _p.Dispose(); _w.Dispose(); }
    }

    sealed class Demand : IGame
    {
        readonly TimelineWorld _w; readonly OnDemandTable<LampView> _t; bool _back;
        public bool Packed => true;
        public void StartAt(int e, ushort t, ushort at, uint key) => _t[e].Start(t, at, key);
        public void Reverse(int e, ushort t, bool back) => _t[e].Reverse(t, back);
        public void Seek(int e, ushort t, ushort at) => _t[e].Seek(t, at);
        public void Stop(int e, ushort t) => _t[e].Stop(t);
        public Demand(byte[] lib, bool keep = false) { _w = new(lib); _t = new(_w, Rows, 4, 0, keep); }
        public void Start(int e, ushort t) => _t[e].Start(t);
        public void Speed(int e, ushort t, ushort r) => _t[e].SetSpeed(t, r);
        public void Pause(int e, ushort t, bool on) { if (on) _t[e].Pause(t); else _t[e].Resume(t); }
        public void Turn(ushort[][] plays) { _back = !_back; for (var e = 0; e < Rows; e++) foreach (var t in plays[e]) _t[e].Reverse(t, _back); }
        public void Step() => _t.Tick();
        public LampView Read(int e) => new() { Lamp = _t.Read<Lamp>(e), Mask = _t.Read<Mask>(e), Peak = _t.Read<Peak>(e), Total = _t.Read<Total>(e) };
        public void Dispose() { _t.Dispose(); _w.Dispose(); }
    }

    static byte[] Chains(Random r, int count, out int[] durations, bool eyes = false)
    {
        var names = Enumerable.Range(1, count).Select(i => $"line{i:D3}").ToList();
        var manifest = LibraryBake.Manifest(names, [], 60);
        var kinds = LibraryBake.Kinds([typeof(Lamp).Assembly]);
        var parts = new List<LibraryPart>();
        durations = new int[count + 1];
        for (var i = 0; i < count; i++)
        {
            var duration = 1 + r.Next(12);
            durations[i + 1] = duration;
            var line = new TypedTimeline { Name = names[i], Duration = (uint)duration };
            switch (r.Next(5)) { case 0 or 1: line.Loops = true; break; case 2: line.Hold = true; break; case 3: line.Next = names[r.Next(count)]; break; }
            for (var n = 1 + r.Next(2); n > 0; n--)
            {
                var track = new TypedTrack { Type = typeof(TlNoSettings<LampClip>), Data = new byte[1] };
                for (var at = r.Next(3) == 0 ? 0 : r.Next(duration); at < duration;)
                {
                    var end = Math.Min(duration, at + 1 + r.Next(5));
                    track.Clips.Add(new TypedClip { Type = typeof(LampClip), Start = (uint)at, End = (uint)end, Data = Raw(new LampClip { Bits = 1 << r.Next(24), Level = r.Next(1, 40) }) });
                    at = end + r.Next(4);
                }
                line.Tracks.Add(track);
            }
            for (var n = eyes ? 1 + r.Next(2) : 0; n > 0; n--)
            {
                var track = new TypedTrack { Type = typeof(TlNoSettings<EyeClip>), Data = new byte[1] };
                int at = r.Next(3) == 0 ? 0 : r.Next(duration), last = 0;
                while (at < duration)
                {
                    var end = Math.Min(duration, Math.Max(last + 1, at + 1 + r.Next(6)));
                    track.Clips.Add(new TypedClip { Type = typeof(EyeClip), Start = (uint)at, End = (uint)end, Data = Raw(new EyeClip { Near = 1 << r.Next(12), Far = r.Next(1, 40) }) });
                    at = end - at > 3 && last <= at && r.Next(2) == 0 ? end - 1 - r.Next(2) : end + r.Next(4);
                    last = end;
                }
                line.Tracks.Add(track);
            }
            var tlb = LibraryBake.BakeTyped(line, manifest);
            parts.Add(new LibraryPart { Name = names[i], Tlb = tlb, Kinds = LibraryBake.KindPayload(names[i], tlb, kinds), Next = (ushort)LibraryAssembler.NextOf(tlb) });
        }
        return LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
    }

    static void Forward()
    {
        var hash = 14695981039346656037ul; long steps = 0;
        for (var seed = 0; seed < 150; seed++)
        {
            var r = new Random(seed);
            var lib = Chains(r, 10, out var durations, true);
            foreach (var dense in new[] { true, false })
            {
                var q = new Random(seed);
                using var a = new Table(lib, dense, false, seed % 2 == 0);
                for (var step = 0; step < 90; step++)
                {
                    for (var e = 0; e < Rows; e++)
                    {
                        if (step != 0 && q.Next(8) != 0) continue;
                        var t = (ushort)(1 + q.Next(10)); var x = (ushort)q.Next(durations[t]);
                        switch (step == 0 ? 0 : q.Next(7))
                        {
                            case 0 or 1: a.Start(e, t); break;
                            case 2: a.StartAt(e, t, x, (uint)q.Next(3)); break;
                            case 3: a.Pause(e, t, q.Next(2) == 0); break;
                            case 4: a.Speed(e, t, (ushort)(1 + q.Next(60))); break;
                            case 5: a.Seek(e, t, x); break;
                            case 6: a.Stop(e, t); break;
                        }
                    }
                    a.Step();
                    for (var e = 0; e < Rows; e++)
                    {
                        var v = a.Read(e); var y = a.Eye(e); steps++;
                        foreach (var n in new[] { v.Lamp.On ? 1 : 0, v.Lamp.Bits, BitConverter.SingleToInt32Bits(v.Lamp.Level), v.Mask.Bits, BitConverter.SingleToInt32Bits(v.Peak.Level), v.Total.Value, y.Item1, BitConverter.SingleToInt32Bits(y.Item2), y.Item3 ? 1 : 0, y.Item4 }) hash = (hash ^ (uint)n) * 1099511628211;
                    }
                }
            }
        }
        Console.WriteLine($"forward only: {steps} entity steps, state hash {hash:x16}");
        using var g = new Table(Two(), true, false, false);
        g.Start(0, 1); g.Start(0, 2); g.Speed(0, 2, 8);
        var seen = new List<int>();
        for (var i = 0; i < 12; i++) { g.Step(); seen.Add(g.Read(0).Mask.Bits); }
        g.Turn(new ushort[Rows][]);
        var back = new List<int>();
        for (var i = 0; i < 11; i++) { g.Step(); back.Add(g.Read(0).Mask.Bits); }
        back.Reverse();
        Console.WriteLine($"timeline 1 at 1x lights bit 1, timeline 2 at half speed lights bit 2, both clips on all the time\n  forward, after step 1..12: {string.Join(" ", seen)}\n  going back, after step 1..11: {string.Join(" ", back)}");
    }

    static byte[] Two(int duration = 60, bool loop = false)
    {
        List<string> names = ["one", "two"];
        var manifest = LibraryBake.Manifest(names, [], 60); var kinds = LibraryBake.Kinds([typeof(Lamp).Assembly]);
        return LibraryAssembler.Assemble(names.Select((n, i) =>
        {
            var line = new TypedTimeline { Name = n, Duration = (uint)duration, Loops = loop };
            var track = new TypedTrack { Type = typeof(TlNoSettings<LampClip>), Data = new byte[1] };
            track.Clips.Add(new TypedClip { Type = typeof(LampClip), Start = 0, End = (uint)duration, Data = Raw(new LampClip { Bits = 1 << i, Level = 1 }) });
            line.Tracks.Add(track);
            var tlb = LibraryBake.BakeTyped(line, manifest);
            return new LibraryPart { Name = n, Tlb = tlb, Kinds = LibraryBake.KindPayload(n, tlb, kinds), Next = 0 };
        }).ToArray(), 60, LibrarySettings.Default);
    }

    static void Fast()
    {
        var lib = Chains(new Random(5), 10, out _);
        const int N = 20000;
        foreach (var dense in new[] { true, false })
        {
            using var w = new TimelineWorld(lib); using var p = new PlaybackTable(N, 4); using var k = new KindStore(w, p) { DenseEnabled = dense };
            var (a, b, c, d, s, h) = (new Lamp[N], new Mask[N], new Peak[N], new Total[N], new Seen[N], new Shade[N]);
            var loops = Enumerable.Range(1, 10).Where(t => { using var x = new TimelineWorld(lib); using var y = new PlaybackTable(1, 1); using var z = new KindStore(x, y); y.Start(0, (ushort)t); for (var i = 0; i < 40; i++) { x.Tick(y); } return y.SlotCountOf(0) != 0 && y.View.RunOf(0)->Timeline == t && (y.View.RunOf(0)->Flags & PlaybackFlags.Ended) == 0; }).ToArray();
            for (var e = 0; e < N; e++) p.Start(e, (ushort)loops[e % loops.Length]);
            double Time(bool on)
            {
                var best = double.MaxValue;
                for (var round = 0; round < 12; round++)
                {
                    var t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    for (var i = 0; i < 40; i++) { w.Tick(p, on); new Tl.Generated.TlAuto_Tl_Fuzz { Lamp = a, Mask = b, Peak = c, Total = d, Seen = s, Shade = h }.Run(w, p, on); }
                    best = Math.Min(best, System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalNanoseconds / (40.0 * N));
                }
                return best;
            }
            Time(true); Time(false);
            var z0 = GC.GetAllocatedBytesForCurrentThread();
            double f = Time(true), z1 = GC.GetAllocatedBytesForCurrentThread() - z0, g = Time(false), z2 = GC.GetAllocatedBytesForCurrentThread() - z0 - z1;
            for (var i = 0; i < 2; i++) { z0 = GC.GetAllocatedBytesForCurrentThread(); f = Math.Min(f, Time(true)); z1 += GC.GetAllocatedBytesForCurrentThread() - z0; z0 = GC.GetAllocatedBytesForCurrentThread(); g = Math.Min(g, Time(false)); z2 += GC.GetAllocatedBytesForCurrentThread() - z0; }
            Console.WriteLine($"{(dense ? "packed" : "exact ")} forward {f:0.0} back {g:0.0} ns per entity and step, allocated {z1} B forward, {z2} B back");
        }
    }

    static readonly bool Eyes = Environment.GetEnvironmentVariable("EYES") == "1";
    static void Duel(int from, int seconds)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        long compared = 0, backs = 0, lit = 0; int games = 0, faults = 0, packedGames = 0;
        for (var seed = from; watch.Elapsed.TotalSeconds < seconds && faults < 5; seed++, games++)
        {
            var r = new Random(seed);
            var lib = Chains(r, 10, out var durations, Eyes);
            var keep = r.Next(2) == 0;
            var worldTurns = r.Next(3) == 0;
            using var a = new Table(lib, true, false, keep); using var b = new Table(lib, false, false, keep); using var c = Eyes ? null : new Demand(lib, keep);
            var world = true;
            var most = r.Next(3) == 0 ? 40 : 8;
            for (var step = 0; step < 90 && faults < 5; step++)
            {
                if (worldTurns && r.Next(10) == 0) { world = !world; a.Flip(); b.Flip(); }
                for (var e = 0; e < Rows; e++)
                {
                    if (step != 0 && r.Next(most) != 0) continue;
                    var t = (ushort)(1 + r.Next(10));
                    var x = r.Next(durations[t]);
                    switch (step == 0 ? 0 : r.Next(12))
                    {
                        case 0 or 1: Each(g => g.Start(e, t)); break;
                        case 2: Each(g => g.StartAt(e, t, (ushort)x, 0)); break;
                        case 3: { var key = (uint)(1 + r.Next(3)); Each(g => g.StartAt(e, t, (ushort)(x % 2 == 0 ? 0 : x), key)); break; }
                        case 4 or 5 or 6: { var back = r.Next(3) != 0; for (ushort k = 1; k <= 10; k++) { var n = k; Each(g => g.Reverse(e, n, back)); } break; }
                        case 7: { var on = r.Next(2) == 0; for (ushort k = 1; k <= 10; k++) { var n = k; Each(g => g.Pause(e, n, on)); } break; }
                        case 8: { var rate = (ushort)(r.Next(3) == 0 ? 16 : 1 + r.Next(60)); Each(g => g.Speed(e, t, rate)); break; }
                        case 9: Each(g => g.Seek(e, t, (ushort)x)); break;
                        case 10: Each(g => g.Stop(e, t)); break;
                        case 11: Each(g => g.Reverse(e, t, true)); break;
                    }
                }
                a.Step(); b.Step(); if (!worldTurns && c != null) c.Step();
                for (var e = 0; e < Rows; e++)
                {
                    var (p, q) = (a.Read(e), b.Read(e));
                    compared++;
                    if (q.Lamp.On) lit++;
                    if (!While(p, q) || p.Total.Value != q.Total.Value || a.Eye(e) != b.Eye(e)) { faults++; Console.WriteLine($"PACKED seed {seed} step {step} entity {e}\n  packed {Show(p)} {a.Eye(e)}\n  exact  {Show(q)} {b.Eye(e)}\n  {b.Slots(e)}"); break; }
                    if (worldTurns || c == null) continue;
                    var o = c.Read(e);
                    if (!While(o, q) || o.Total.Value != q.Total.Value) { faults++; Console.WriteLine($"ONDEMAND seed {seed} step {step} entity {e} keep {keep}\n  ondemand {Show(o)}\n  exact    {Show(q)}\n  {b.Slots(e)}"); break; }
                }
            }
            if (a.Packed) packedGames++;
            void Each(Action<IGame> act) { act(a); act(b); if (!worldTurns && c != null) act(c); }
        }
        Console.WriteLine($"packed entity steps {Table.PackedSteps}, steps with Lamp/Mask/Peak in packed totals {string.Join("/", Table.Live)}, in lists {string.Join("/", Table.Listed)}");
        Console.WriteLine($"{games} games from seed {from}, {compared} entity steps, lit {lit}, packed in {packedGames}, faults {faults}, {watch.Elapsed.TotalSeconds:0} s");
    }

    static string Show(LampView v) => $"On={v.Lamp.On} Bits={v.Lamp.Bits:x} Level={v.Lamp.Level} Mask={v.Mask.Bits:x} Peak={v.Peak.Level} Total={v.Total.Value}";
    static bool While(LampView a, LampView b) => (a.Lamp.On, a.Lamp.Bits, a.Lamp.Level, a.Mask.Bits, a.Peak.Level) == (b.Lamp.On, b.Lamp.Bits, b.Lamp.Level, b.Mask.Bits, b.Peak.Level);

    static void Zero()
    {
        foreach (var loop in new[] { false, true })
            foreach (var arm in new[] { "packed/world", "plain/world", "packed/each", "plain/each", "ondemand" })
            {
                var lib = Two(5, loop);
                using IGame game = arm == "ondemand" ? new Demand(lib) : new Table(lib, arm.StartsWith("packed"), arm.EndsWith("each"), false);
                var plays = Enumerable.Range(0, Rows).Select(_ => new ushort[] { 1 }).ToArray();
                for (var e = 0; e < Rows; e++) game.Start(e, 1);
                var line = $"{(loop ? "loop of 5" : "line of 5"),-10} {arm,-13} start {Bit(game.Read(0))} | forward";
                var top = loop ? 7 : 4;
                for (var s = 1; s <= top; s++) { game.Step(); line += " " + Bit(game.Read(0)); }
                game.Turn(plays); line += " | back";
                for (var s = top - 1; s >= 0; s--) { game.Step(); line += " " + Bit(game.Read(0)); }
                Console.WriteLine(line + (game.Packed ? "" : " (not packed)"));
            }
        static string Bit(LampView v) => v.Lamp.On ? "t" + (System.Numerics.BitOperations.Log2((uint)v.Lamp.Bits & ~1u | (v.Lamp.Bits == 1 ? 1u : 0))) : "-";
    }

    static void Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "zero") { Zero(); return; }
        if (args.Length == 1 && args[0] == "fwd") { Forward(); return; }
        if (args.Length == 1 && args[0] == "speed") { Fast(); return; }
        if (args.Length > 1) { Duel(int.Parse(args[0]), int.Parse(args[1])); return; }
        var seeds = args.Length > 0 ? int.Parse(args[0]) : 40;
        var shapes = new (string Name, int Plays, Func<Random, int, int> Rate)[]
        {
            ("one playback, 1x", 1, (r, i) => 16),
            ("up to three playbacks, 1x", 3, (r, i) => 16),
            ("one playback, own speed", 1, (r, i) => r.Next(1, 60)),
            ("one playback at 1x + one at half speed", 2, (r, i) => i == 0 ? 16 : 8),
            ("one playback at 1x + one at 1.5x", 2, (r, i) => i == 0 ? 16 : 24),
            ("one playback at 1x + one at 2x", 2, (r, i) => i == 0 ? 16 : 32),
            ("two playbacks at half speed", 2, (r, i) => 8),
        };
        foreach (var shape in args.Length > 0 && Environment.GetEnvironmentVariable("SLOW") == "1" ? shapes.Where((_, i) => i is 2 or 6) : shapes)
            foreach (var arm in new[] { "packed/world", "plain/world", "packed/each", "plain/each", "ondemand" })
            {
                int compared = 0, wrong = 0, sums = 0, packed = 0, start = 0; string? first = null;
                for (var seed = 0; seed < seeds; seed++)
                {
                    var r = new Random(seed * 7919 + 13);
                    var lib = Bake(r, 8, out var loops, out var durations);
                    using IGame game = arm == "ondemand" ? new Demand(lib) : new Table(lib, arm.StartsWith("packed"), arm.EndsWith("each"), seed % 2 == 0);
                    var plays = new ushort[Rows][]; var rates = new int[Rows][];
                    for (var e = 0; e < Rows; e++)
                    {
                        plays[e] = Enumerable.Range(1, 8).Select(i => (ushort)i).OrderBy(_ => r.Next()).Take(shape.Plays == 3 ? 1 + r.Next(3) : shape.Plays).ToArray();
                        rates[e] = new int[plays[e].Length];
                        for (var i = 0; i < plays[e].Length; i++)
                        {
                            game.Start(e, plays[e][i]);
                            var rate = rates[e][i] = shape.Rate(r, i);
                            if (rate != 16) game.Speed(e, plays[e][i], (ushort)rate);
                        }
                    }
                    var forward = new LampView[80, Rows];
                    var top = 15 + r.Next(4);
                    for (var s = 1; s <= top; s++) { game.Step(); for (var e = 0; e < Rows; e++) forward[s, e] = game.Read(e); }
                    var at = top;
                    var dir = 1;
                    for (var turn = 0; turn < 6; turn++)
                    {
                        game.Turn(plays); dir = -dir;
                        var steps = dir < 0 ? 1 + r.Next(at - 1) : 1 + r.Next(top - at + 1);
                        for (var s = 0; s < steps; s++)
                        {
                            if (at + dir < 1 || at + dir > top) break;
                            game.Step(); at += dir;
                            for (var e = 0; e < Rows; e++)
                            {
                                var now = game.Read(e);
                                compared++;
                                if (now.Total.Value != forward[at, e].Total.Value) sums++;
                                if (While(now, forward[at, e])) continue;
                                if (Enumerable.Range(0, plays[e].Length).Any(i => loops[plays[e][i]] && at * rates[e][i] / 16 == 0)) { start++; continue; }
                                wrong++;
                                first ??= $"seed {seed} turn {turn} at {at} dir {dir} entity {e} plays [{string.Join(",", plays[e].Select(t => $"{t}:{(loops[t] ? "loop" : "line")}{durations[t]}"))}]\n      now  {Show(now)}\n      then {Show(forward[at, e])}";
                            }
                        }
                    }
                    if (game.Packed) packed++;
                }
                Console.WriteLine($"{shape.Name,-42} {arm,-13} compared {compared,7} While differs {wrong,6} loop start {start,5} sum differs {sums,6} packed games {packed}/{seeds}{(first == null ? "" : "\n    first: " + first)}");
            }
    }
}
