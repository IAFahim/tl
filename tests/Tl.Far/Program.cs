using System.Runtime.InteropServices;
using FarPack; using Far; using Tl; using Tl.Gen.Tlb;
namespace Far
{
    public struct FarClip { public int N; }
    [TlState] public partial struct Own { public int V; }
    public struct FarTrack : ITlTrack<FarClip>
    {
        [Feeds(typeof(TopKind))] public static int A(in TlFrame<FarClip> f) => f.Clip.N * 4096 + f.Tick * 64 + f.WithinClip % 64;
        [Feeds(typeof(OneKind))] public static int B(in TlFrame<FarClip> f) => f.Clip.N * 4096 + f.Tick * 64 + f.WithinClip % 64;
        [Feeds(typeof(StaysKind))] public static int C(in TlFrame<FarClip> f) => f.Clip.N * 4096 + f.Tick * 64 + f.WithinClip % 64;
        [Feeds(typeof(AddsKind))] public static int D(in TlFrame<FarClip> f) => f.Direction * (f.Clip.N + f.Tick);
        [Feeds(typeof(PlainKind))] public static int E(in TlFrame<FarClip> f) => f.Clip.N * 4096 + f.Tick * 64 + f.WithinClip % 64;
        [Feeds(typeof(While<Own>))] public static Own F(in TlFrame<FarClip> f) => new() { V = f.Clip.N * 4096 + f.Tick * 64 + f.WithinClip % 64 };
    }
}
unsafe static class Program
{
    static byte[] Raw<T>(T v) where T : unmanaged => MemoryMarshal.AsBytes(new Span<T>(ref v)).ToArray();
    const int Rows = 130;
    // near: 0 all clips from the game, 1 all from the pack, 2 mixed tracks. The same timelines otherwise.
    static byte[] Bake(int seed, bool lawful, int near, out bool[] loops, out int[] durations)
    {
        var r = new Random(seed); const int count = 8;
        var names = Enumerable.Range(1, count).Select(i => $"line{i:D3}").ToList(); var manifest = LibraryBake.Manifest(names, [], 60);
        var kinds = LibraryBake.Kinds([typeof(Top).Assembly, typeof(FarClip).Assembly]); var parts = new List<LibraryPart>(); loops = new bool[count + 1]; durations = new int[count + 1];
        for (var i = 0; i < count; i++)
        {
            var loop = r.Next(2) == 0; var duration = lawful ? loop ? 1 + r.Next(14) : 70 + r.Next(20) : 1 + r.Next(12);
            var line = new TypedTimeline { Name = names[i], Duration = (uint)duration };
            var shape = r.Next(5); var next = names[r.Next(count)];
            if (lawful) line.Loops = loop; else switch (shape) { case 0 or 1: line.Loops = true; break; case 2: line.Hold = true; break; case 3: line.Next = next; break; }
            (loops[i + 1], durations[i + 1]) = (line.Loops, duration);
            for (var n = 1 + r.Next(2); n > 0; n--)
            {
                var here = near == 1 || near == 2 && r.Next(2) == 0;
                var track = new TypedTrack { Type = here ? typeof(TlNoSettings<NearClip>) : typeof(TlNoSettings<FarClip>), Data = new byte[1] };
                for (var at = r.Next(3) == 0 ? 0 : r.Next(Math.Max(1, Math.Min(duration, 6))); at < duration;)
                {
                    var end = Math.Min(duration, at + 1 + r.Next(6)); var v = r.Next(1, 400);
                    track.Clips.Add(new TypedClip { Type = here ? typeof(NearClip) : typeof(FarClip), Start = (uint)at, End = (uint)end, Data = here ? Raw(new NearClip { N = v }) : Raw(new FarClip { N = v }) });
                    at = end + r.Next(4);
                }
                line.Tracks.Add(track);
            }
            var tlb = LibraryBake.BakeTyped(line, manifest);
            parts.Add(new LibraryPart { Name = names[i], Tlb = tlb, Kinds = LibraryBake.KindPayload(names[i], tlb, kinds), Next = (ushort)LibraryAssembler.NextOf(tlb) });
        }
        return LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
    }
    sealed class Game : IDisposable
    {
        readonly TimelineWorld _w; public readonly PlaybackTable P; readonly KindStore _k; public bool On = true, Packed;
        readonly Top[] a = new Top[Rows]; readonly One[] b = new One[Rows]; readonly Stays[] c = new Stays[Rows]; readonly Adds[] d = new Adds[Rows]; readonly Plain[] e = new Plain[Rows]; readonly Own[] o = new Own[Rows];
        public Game(byte[] lib, bool dense, bool keep) { _w = new(lib); P = new(Rows, 4) { KeepHandovers = keep }; _k = new(_w, P) { DenseEnabled = dense }; }
        public void Step() { _w.Tick(P, On); new Tl.Generated.TlAuto_Tl_Fuzz { Own = o }.Run(_w, P, On); new Tl.Generated.TlAuto_Tl_FarPack { Top = a, One = b, Stays = c, Adds = d, Plain = e }.Run(_w, P, On); Packed |= _k.PackedEntities != 0; }
        public (int, int, int, int, int, int) this[int x] => (a[x].V, b[x].V, c[x].V, d[x].V, e[x].V, o[x].V);
        public string Slots(int x) { var v = P.View; var s = ""; for (var i = 0; i < v.SlotCountOf(x); i++) { var y = v.RunOf(x)[i]; s += $"[tl {y.Timeline} tick {y.Tick} {y.Flags} rate {y.Rate} phase {y.Phase}] "; } return s; }
        public void Dispose() { _k.Dispose(); P.Dispose(); _w.Dispose(); }
    }
    static void Main(string[] args)
    {
        foreach (var near in new[] { 0, 1, 2 })
            foreach (var dense in new[] { true, false })
            {
                long compared = 0, top = 0, one = 0, stays = 0, adds = 0, plain = 0; var packed = 0; string first = "";
                for (var seed = 0; seed < 14; seed++)
                {
                    using var g = new Game(Bake(seed * 31 + 7, true, near, out var loops, out _), dense, seed % 2 == 0); var r = new Random(seed);
                    var plays = new ushort[Rows][]; for (var e = 0; e < Rows; e++) { plays[e] = Enumerable.Range(1, 8).Select(i => (ushort)i).OrderBy(_ => r.Next()).Take(1 + r.Next(3)).ToArray(); foreach (var t in plays[e]) g.P.Start(e, t); }
                    var on = new (int, int, int, int, int, int)[40, Rows]; var most = 15 + r.Next(4);
                    for (var s = 1; s <= most; s++) { g.Step(); for (var e = 0; e < Rows; e++) on[s, e] = g[e]; }
                    int at = most, dir = 1;
                    for (var turn = 0; turn < 6; turn++)
                    {
                        dir = -dir; if (seed % 3 == 0) { for (var e = 0; e < Rows; e++) foreach (var t in plays[e]) g.P.Reverse(e, t, dir < 0); } else g.On = !g.On;
                        for (var n = dir < 0 ? 1 + r.Next(at - 1) : 1 + r.Next(most - at + 1); n > 0 && at + dir >= 1 && at + dir <= most; n--)
                        {
                            g.Step(); at += dir;
                            for (var e = 0; e < Rows; e++) { var (x, y) = (g[e], on[at, e]); compared++; if (x.Item1 != y.Item1) { top++; if (first == "") first = $"seed {seed} at {at} e {e} {x} then {y}"; } if (x.Item2 != y.Item2) one++; if (x.Item3 != y.Item3 && y.Item1 != -1) stays++; if (x.Item4 != y.Item4) adds++; if (x.Item5 != y.Item5) plain++; }
                        }
                    }
                    if (g.Packed) packed++;
                }
                Console.WriteLine($"law, clips from {(near == 0 ? "the game" : near == 1 ? "the pack" : "both")}, {(dense ? "packed" : "exact ")}: {compared} compared, packed games {packed}, differ Top {top} One {one} Stays {stays} Adds {adds}, without Sets {plain} {first}");
            }
        var watch = System.Diagnostics.Stopwatch.StartNew(); long steps = 0, pf = 0, nf = 0; var games = 0; string p1 = "", n1 = "";
        for (var seed = 1000; watch.Elapsed.TotalSeconds < 25; seed++, games++)
        {
            var r = new Random(seed); var near = seed % 2 * 2; var lib = Bake(seed, false, near, out _, out var durations); var keep = r.Next(2) == 0; var turns = r.Next(3) == 0;
            // The same timelines with every clip declared in the pack: same values, without a foreign feeder. Only when no draw depends on near.
            using var a = new Game(lib, true, keep); using var b = new Game(lib, false, keep); using var c = near == 0 ? new Game(Bake(seed, false, 1, out _, out _), false, keep) : null;
            for (var step = 0; step < 80; step++)
            {
                if (turns && r.Next(10) == 0) { a.On = !a.On; b.On = !b.On; if (c != null) c.On = !c.On; }
                for (var e = 0; e < Rows; e++)
                {
                    if (step != 0 && r.Next(8) != 0) continue; var t = (ushort)(1 + r.Next(8)); var x = (ushort)r.Next(durations[t]); var what = step == 0 ? 0 : r.Next(11); var back = r.Next(3) != 0; var rate = (ushort)(r.Next(3) == 0 ? 16 : 1 + r.Next(60)); var key = (uint)r.Next(3);
                    foreach (var g in new[] { a, b, c }) { if (g == null) continue; switch (what) { case 0 or 1: g.P.Start(e, t); break; case 2: g.P.Start(e, t, x, key); break; case 3 or 4 or 5: for (ushort k = 1; k <= 8; k++) g.P.Reverse(e, k, back); break; case 6: for (ushort k = 1; k <= 8; k++) if (back) g.P.Pause(e, k); else g.P.Resume(e, k); break; case 7: g.P.SetSpeed(e, t, rate); break; case 8: g.P.Seek(e, t, x); break; case 9: g.P.Stop(e, t); break; case 10: g.P.Reverse(e, t, true); break; } }
                }
                a.Step(); b.Step(); c?.Step();
                for (var e = 0; e < Rows; e++) { steps++; if (a[e] != b[e]) { pf++; if (p1 == "") p1 = $"seed {seed} step {step} e {e}: packed {a[e]} exact {b[e]} {b.Slots(e)}"; } if (c != null) { var (x, y) = (b[e], c[e]); x.Item6 = y.Item6 = 0; if (x != y) { nf++; if (n1 == "") n1 = $"seed {seed} step {step} e {e}: from the game {x} from the pack {y} {b.Slots(e)}"; } } }
            }
        }
        Console.WriteLine($"duel {games} games, {steps} entity steps: packed against exact {pf} differ {p1}\n   clips of the game against the same clips of the pack {nf} differ {n1}");
    }
}
