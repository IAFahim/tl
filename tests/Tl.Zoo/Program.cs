using System.Runtime.InteropServices;
using Zoo;
using Tl;
using Tl.Gen.Tlb;

namespace Zoo
{
    [TlState] public partial struct MaxI { public int V; }
    [TlState] public partial struct MaxIPlain { public int V; }
    [TlState] public partial struct MaxN { public int V; }
    [TlState] public partial struct EachI { public int V; public float F; }
    [TlState] public partial struct EachIPlain { public int V; public float F; }
    [TlState] public partial struct EachN { public int V; }
    [TlState] public partial struct Last { public int V; public float F; }
    [TlState] public partial struct LastPlain { public int V; public float F; }
    [TlState] public partial struct Pick { public int V; public int Rank; }
    [TlState] public partial struct Total { public int V; }
    [TlState] public partial struct Flagged { public int V; }
    [TlState] public partial struct Sum { public long V; }
    [TlState] public partial struct Ear { public int V; }
    [TlState] public partial struct Shared { public int Now, Sum; }
    [TlState] public partial struct Wrong { public int V; }
    [TlState] public partial struct Mild { public int V; }
    [TlState] public partial struct Lit { public int V; public float F; }
    [TlState] public partial struct Stood { public int V; public float F; }
    [TlState] public partial struct Bits { public int V; }
    [TlKind(Sets = true)] public struct BitsKind { public static void Combine(ref int t, in int n) => t |= n; public static void Apply(in int t, ref Bits c) { ref var v = ref c.V; v &= ~255; v |= t & 255; } public static void Idle(ref Bits c) { ref var v = ref c.V; v &= ~255; } }
    public struct Pair { public int V; public float F; }
    public struct Ranked { public int V; public int Rank; }
    public struct Long { public long V; }

    [TlKind(Sets = true)] public struct MaxIKind { public static void Combine(ref int t, in int n) => t = System.Math.Max(t, n); public static void Apply(in int t, ref MaxI c) => c.V = t; public static void Idle(ref MaxI c) => c.V = -1; }
    [TlKind] public struct MaxIPlainKind { public static void Combine(ref int t, in int n) => t = System.Math.Max(t, n); public static void Apply(in int t, ref MaxIPlain c) => c.V = t; public static void Idle(ref MaxIPlain c) => c.V = -1; }
    [TlKind(Sets = true)] public struct MaxNKind { public static void Combine(ref int t, in int n) => t = System.Math.Max(t, n); public static void Apply(in int t, ref MaxN c) => c.V = t; }
    [TlKind(Mode = KindMode.Each, Sets = true)] public struct EachIKind { public static void Apply(in Pair t, ref EachI c) { c.V = t.V; c.F = t.F; } public static void Idle(ref EachI c) { c.V = 0; c.F = 0; } }
    [TlKind(Mode = KindMode.Each)] public struct EachIPlainKind { public static void Apply(in Pair t, ref EachIPlain c) { c.V = t.V; c.F = t.F; } public static void Idle(ref EachIPlain c) { c.V = 0; c.F = 0; } }
    [TlKind(Mode = KindMode.Each, Sets = true)] public struct EachNKind { public static void Apply(in int t, ref EachN c) => c.V = t; }
    [TlKind(Sets = true, Order = 2)] public struct LastKind { public static void Combine(ref Pair t, in Pair n) => t = n; public static void Apply(in Pair t, ref Last c) { c.V = t.V; c.F = t.F * 2; } public static void Idle(ref Last c) { c.V = 0; c.F = 0; } }
    [TlKind(Order = 2)] public struct LastPlainKind { public static void Combine(ref Pair t, in Pair n) => t = n; public static void Apply(in Pair t, ref LastPlain c) { c.V = t.V; c.F = t.F * 2; } public static void Idle(ref LastPlain c) { c.V = 0; c.F = 0; } }
    [TlKind(Sets = true, Combine = KindCombine.Pick, Priority = "Rank")] public struct PickKind { public static void Combine(ref Ranked t, in Ranked n) { if (n.Rank >= t.Rank) t = n; } public static void Apply(in Ranked t, ref Pick c) { c.V = t.V; c.Rank = t.Rank; } public static void Idle(ref Pick c) { c.V = 0; c.Rank = 0; } }
    [TlKind(Order = -3)] public struct TotalKind { public static void Combine(ref int t, in int n) => t += n; public static void Apply(in int t, ref Total c) => c.V += t; }
    [TlKind(Sets = true)] public struct FlaggedKind { public static void Combine(ref int t, in int n) => t ^= n; public static void Apply(in int t, ref Flagged c) => c.V = t; public static void Idle(ref Flagged c) => c.V = 0; }
    [TlKind(Sets = true, Combine = KindCombine.Sum)] public struct SumKind { public static void Combine(ref Long t, in Long n) => t.V += n.V; public static void Apply(in Long t, ref Zoo.Sum c) => c.V = t.V; public static void Idle(ref Zoo.Sum c) => c.V = 0; }
    [TlKind(Sets = true, Order = 1)] public struct EarKind { public static void Combine(ref int t, in int n) => t = System.Math.Max(t, n); public static void Apply(in int t, ref Ear c, in Total total) => c.V = t * 3 + total.V; public static void Idle(ref Ear c, in Total total) => c.V = -total.V; }
    [TlKind(Sets = true)] public struct NowKind { public static void Combine(ref int t, in int n) => t = System.Math.Min(t, n); public static void Apply(in int t, ref Shared c) => c.Now = t; public static void Idle(ref Shared c) => c.Now = 7; }
    [TlKind] public struct AddKind { public static void Combine(ref int t, in int n) => t += n; public static void Apply(in int t, ref Shared c) => c.Sum += t; }
    [TlKind(Sets = true)] public struct WrongKind { public static void Combine(ref int t, in int n) => t += n; public static void Apply(in int t, ref Wrong c) => c.V = System.Math.Min(c.V + t, 1 << 30); }
    [TlKind(Sets = true)] public struct MildKind { public static void Combine(ref int t, in int n) => t += n; public static void Apply(in int t, ref Mild c) { if (t % 3 != 0) c.V = t; } public static void Idle(ref Mild c) => c.V = c.V / 2; }

    public struct ZClip : IBlend<ZClip>
    {
        public int N; public float F;
        public void Blend(in ZClip a, in ZClip b, float x, out ZClip r) => r = new ZClip { N = a.N | b.N, F = a.F + (b.F - a.F) * x };
    }

    public struct ZTrack : ITlTrack<ZClip>
    {
        static int Code(in TlFrame<ZClip> f) => f.Clip.N * 4096 + f.Tick * 64 + f.WithinClip % 64;
        static Pair Both(in TlFrame<ZClip> f) => new() { V = f.Clip.N * 4096 + f.Tick * 64 + f.WithinClip % 64, F = f.Clip.F + f.Progress };
        [Feeds(typeof(MaxIKind))] public static int A(in TlFrame<ZClip> f) => f.Clip.N * 4096 + f.Tick * 64 + f.WithinClip % 64;
        [Feeds(typeof(MaxIPlainKind))] public static int A1(in TlFrame<ZClip> f) => f.Clip.N * 4096 + f.Tick * 64 + f.WithinClip % 64;
        [Feeds(typeof(MaxNKind))] public static int B(in TlFrame<ZClip> f) => f.Clip.N * 4096 + f.Tick * 64 + f.WithinClip % 64;
        [Feeds(typeof(EachIKind))] public static Pair C(in TlFrame<ZClip> f) => new() { V = f.Clip.N * 4096 + f.Tick * 64 + f.WithinClip % 64, F = f.Clip.F + f.Progress };
        [Feeds(typeof(EachIPlainKind))] public static Pair C1(in TlFrame<ZClip> f) => new() { V = f.Clip.N * 4096 + f.Tick * 64 + f.WithinClip % 64, F = f.Clip.F + f.Progress };
        [Feeds(typeof(EachNKind))] public static int D(in TlFrame<ZClip> f) => f.Clip.N * 4096 + f.Tick * 64 + f.WithinClip % 64;
        [Feeds(typeof(LastKind))] public static Pair E(in TlFrame<ZClip> f) => new() { V = f.Clip.N * 4096 + f.Tick * 64 + f.WithinClip % 64, F = f.Clip.F + f.Progress };
        [Feeds(typeof(LastPlainKind))] public static Pair E1(in TlFrame<ZClip> f) => new() { V = f.Clip.N * 4096 + f.Tick * 64 + f.WithinClip % 64, F = f.Clip.F + f.Progress };
        [Feeds(typeof(PickKind))] public static Ranked G(in TlFrame<ZClip> f) => new() { V = f.Clip.N * 64 + f.Tick, Rank = f.Clip.N % 7 };
        [Feeds(typeof(TotalKind))] public static int H(in TlFrame<ZClip> f) => f.Direction * (f.Clip.N + f.Tick);
        [Feeds(typeof(FlaggedKind))] public static int I(in TlFrame<ZClip> f) => (f.Clip.N * 64 + f.Tick) * 4 + (f.Has(FrameFlags.Synthetic) ? 2 : 0) + (f.IsBackward ? 1 : 0);
        [Feeds(typeof(SumKind))] public static Long J(in TlFrame<ZClip> f) => new() { V = f.Clip.N * 4096L + f.Tick };
        [Feeds(typeof(EarKind))] public static int K(in TlFrame<ZClip> f) => f.Clip.N * 64 + f.Tick;
        [Feeds(typeof(NowKind))] public static int L(in TlFrame<ZClip> f) => f.Clip.N * 64 + f.Tick;
        [Feeds(typeof(AddKind))] public static int M(in TlFrame<ZClip> f) => f.Direction * (f.Clip.N + f.Tick);
        [Feeds(typeof(WrongKind))] public static int N(in TlFrame<ZClip> f) => f.Direction * (f.Clip.N + f.Tick);
        [Feeds(typeof(While<Lit>))] public static Lit P(in TlFrame<ZClip> f) => new() { V = f.Clip.N * 4096 + f.Tick * 64 + f.WithinClip % 64, F = f.Clip.F + f.Progress };
        [Feeds(typeof(Set<Stood>))] public static Stood Q(in TlFrame<ZClip> f) => new() { V = f.Clip.N * 4096 + f.Tick * 64 + f.WithinClip % 64, F = f.Clip.F + f.Progress };
        [Feeds(typeof(BitsKind))] public static int R(in TlFrame<ZClip> f) => f.Clip.N + f.Tick;
        [Feeds(typeof(MildKind))] public static int O(in TlFrame<ZClip> f) => f.Clip.N + f.Tick;
    }

    [OnDemand] public partial struct View { public MaxI MaxI; public MaxIPlain MaxIPlain; public MaxN MaxN; public EachI EachI; public EachN EachN; public Last Last; public Pick Pick; public Total Total; public Flagged Flagged; public Zoo.Sum Sum; public Shared Shared; public Lit Lit; public Stood Stood; }
#if WRONG
    [OnDemand] public partial struct WrongView { public Wrong Wrong; }
#endif
}

unsafe static class Program
{
    static byte[] Raw<T>(T v) where T : unmanaged => MemoryMarshal.AsBytes(new Span<T>(ref v)).ToArray();
    const int Rows = 130;
    static readonly string[] Names = ["MaxI", "MaxIPlain", "MaxN", "EachI", "EachIPlain", "EachN", "Last", "LastPlain", "Pick", "Total", "Flagged", "Sum", "Ear", "Shared.Now", "Shared.Sum", "Wrong", "Mild", "While<T>", "Set<T>", "Bits"];
    static readonly bool[] SetsLaw = [true, false, false, true, false, false, true, false, true, true, false, true, true, true, true, false, false, true, false, true];

    static byte[] Bake(Random r, int count, bool lawful, out bool[] loops, out int[] durations)
    {
        var names = Enumerable.Range(1, count).Select(i => $"line{i:D3}").ToList();
        var manifest = LibraryBake.Manifest(names, [], 60);
        var kinds = LibraryBake.Kinds([typeof(ZClip).Assembly]);
        var parts = new List<LibraryPart>();
        loops = new bool[count + 1]; durations = new int[count + 1];
        for (var i = 0; i < count; i++)
        {
            var loop = r.Next(2) == 0;
            var duration = lawful ? loop ? 1 + r.Next(14) : 70 + r.Next(20) : 1 + r.Next(12);
            var line = new TypedTimeline { Name = names[i], Duration = (uint)duration };
            if (lawful) line.Loops = loop;
            else switch (r.Next(5)) { case 0 or 1: line.Loops = true; break; case 2: line.Hold = true; break; case 3: line.Next = names[r.Next(count)]; break; }
            (loops[i + 1], durations[i + 1]) = (line.Loops, duration);
            for (var n = 1 + r.Next(2); n > 0; n--)
            {
                var track = new TypedTrack { Type = typeof(TlNoSettings<ZClip>), Data = new byte[1] };
                int at = r.Next(3) == 0 ? 0 : r.Next(Math.Max(1, Math.Min(duration, 6))), last = 0;
                while (at < duration)
                {
                    var end = Math.Min(duration, Math.Max(last + 1, at + 1 + r.Next(6)));
                    track.Clips.Add(new TypedClip { Type = typeof(ZClip), Start = (uint)at, End = (uint)end, Data = Raw(new ZClip { N = r.Next(1, 400), F = r.Next(1, 40) }) });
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

    interface IGame : IDisposable
    {
        void Start(int e, ushort t); void StartAt(int e, ushort t, ushort at, uint key); void Speed(int e, ushort t, ushort rate); void Pause(int e, ushort t, bool on);
        void Reverse(int e, ushort t, bool back); void Seek(int e, ushort t, ushort at); void Stop(int e, ushort t); void Turn(ushort[][] plays); void Step();
        void Read(int e, long[] into);
    }

    static long F(float f) => BitConverter.SingleToInt32Bits(f);
    static long P(int v, float f) => ((long)v << 32) ^ (uint)BitConverter.SingleToInt32Bits(f);

    sealed class Table : IGame
    {
        readonly TimelineWorld _w; readonly PlaybackTable _p; readonly KindStore _k; bool _on = true, _back; readonly bool _each;
        readonly MaxI[] a = new MaxI[Rows]; readonly MaxIPlain[] a1 = new MaxIPlain[Rows]; readonly MaxN[] b = new MaxN[Rows]; readonly EachI[] c = new EachI[Rows]; readonly EachIPlain[] c1 = new EachIPlain[Rows];
        readonly EachN[] d = new EachN[Rows]; readonly Last[] l = new Last[Rows]; readonly LastPlain[] l1 = new LastPlain[Rows]; readonly Pick[] g = new Pick[Rows]; readonly Total[] h = new Total[Rows];
        readonly Flagged[] i = new Flagged[Rows]; readonly Zoo.Sum[] j = new Zoo.Sum[Rows]; readonly Ear[] k = new Ear[Rows]; readonly Shared[] m = new Shared[Rows]; readonly Wrong[] n = new Wrong[Rows]; readonly Mild[] o = new Mild[Rows]; readonly Lit[] li = new Lit[Rows]; readonly Stood[] st = new Stood[Rows]; readonly Bits[] bi = NewBits(); static Bits[] NewBits() { var b = new Bits[Rows]; for (var x = 0; x < Rows; x++) b[x].V = 5 << 8; return b; }
        public static readonly long[] Packs = new long[20]; public static long PackedSteps; public bool Packed;
        static readonly string[] Kinds = ["MaxIKind", "MaxIPlainKind", "MaxNKind", "EachIKind", "EachIPlainKind", "EachNKind", "LastKind", "LastPlainKind", "PickKind", "TotalKind", "FlaggedKind", "SumKind", "EarKind", "NowKind", "AddKind", "WrongKind", "MildKind", "BitsKind", "BitsKind", "BitsKind"];
        public Table(byte[] lib, bool dense, bool each, bool keep) { _w = new(lib); _p = new(Rows, 4) { KeepHandovers = keep }; _k = new(_w, _p) { DenseEnabled = dense }; _each = each; }
        public void Flip() => _on = !_on;
        public void Start(int e, ushort t) => _p.Start(e, t);
        public void StartAt(int e, ushort t, ushort at, uint key) => _p.Start(e, t, at, key);
        public void Speed(int e, ushort t, ushort r) => _p.SetSpeed(e, t, r);
        public void Pause(int e, ushort t, bool on) { if (on) _p.Pause(e, t); else _p.Resume(e, t); }
        public void Reverse(int e, ushort t, bool back) => _p.Reverse(e, t, back);
        public void Seek(int e, ushort t, ushort at) => _p.Seek(e, t, at);
        public void Stop(int e, ushort t) => _p.Stop(e, t);
        public void Turn(ushort[][] plays) { if (!_each) { _on = !_on; return; } _back = !_back; for (var e = 0; e < Rows; e++) foreach (var t in plays[e]) _p.Reverse(e, t, _back); }
        public void Step()
        {
            _w.Tick(_p, _on);
            new Tl.Generated.TlAuto_Tl_Fuzz { MaxI = a, MaxIPlain = a1, MaxN = b, EachI = c, EachIPlain = c1, EachN = d, Last = l, LastPlain = l1, Pick = g, Total = h, Flagged = i, Sum = j, Ear = k, Shared = m, Wrong = n, Mild = o, Lit = li, Stood = st, Bits = bi }.Run(_w, _p, _on);
            PackedSteps += _k.PackedEntities; Packed |= _k.PackedEntities != 0;
            if (_k.PackedEntities != 0) for (var x = 0; x < 20; x++) { var at = _k.IndexOf("Zoo." + Kinds[x]); if (at >= 0 && (_k.IsPacking(at) || _k.HasLists(at))) Packs[x]++; }
        }
        public void Read(int e, long[] v)
        {
            v[0] = a[e].V; v[1] = a1[e].V; v[2] = b[e].V; v[3] = P(c[e].V, c[e].F); v[4] = P(c1[e].V, c1[e].F); v[5] = d[e].V; v[6] = P(l[e].V, l[e].F); v[7] = P(l1[e].V, l1[e].F); v[8] = ((long)g[e].V << 32) + g[e].Rank; v[9] = h[e].V;
            v[10] = i[e].V; v[11] = j[e].V; v[12] = k[e].V; v[13] = m[e].Now; v[14] = m[e].Sum; v[15] = n[e].V; v[16] = o[e].V; v[17] = P(li[e].V, li[e].F); v[18] = P(st[e].V, st[e].F); v[19] = bi[e].V;
        }
        public string Slots(int e) { var v = _p.View; var s = ""; for (var x = 0; x < v.SlotCountOf(e); x++) { var y = v.RunOf(e)[x]; s += $"[tl {y.Timeline} tick {y.Tick} {y.Flags} rate {y.Rate} phase {y.Phase}] "; } return s; }
        public void Dispose() { _k.Dispose(); _p.Dispose(); _w.Dispose(); }
    }

    static readonly bool[] OnDemandHas = [true, true, true, true, false, true, true, false, true, true, true, true, false, true, true, false, false, true, true, false];
    sealed class Demand : IGame
    {
        readonly TimelineWorld _w; readonly OnDemandTable<View> _t; bool _back;
        public Demand(byte[] lib, bool keep) { _w = new(lib); _t = new(_w, Rows, 4, 0, keep); }
        public void Start(int e, ushort t) => _t[e].Start(t);
        public void StartAt(int e, ushort t, ushort at, uint key) => _t[e].Start(t, at, key);
        public void Speed(int e, ushort t, ushort r) => _t[e].SetSpeed(t, r);
        public void Pause(int e, ushort t, bool on) { if (on) _t[e].Pause(t); else _t[e].Resume(t); }
        public void Reverse(int e, ushort t, bool back) => _t[e].Reverse(t, back);
        public void Seek(int e, ushort t, ushort at) => _t[e].Seek(t, at);
        public void Stop(int e, ushort t) => _t[e].Stop(t);
        public void Turn(ushort[][] plays) { _back = !_back; for (var e = 0; e < Rows; e++) foreach (var t in plays[e]) _t[e].Reverse(t, _back); }
        public void Step() => _t.Tick();
        public void Read(int e, long[] v)
        {
            Array.Clear(v);
            v[0] = _t.Read<MaxI>(e).V; v[1] = _t.Read<MaxIPlain>(e).V; v[2] = _t.Read<MaxN>(e).V; var c = _t.Read<EachI>(e); v[3] = P(c.V, c.F); v[5] = _t.Read<EachN>(e).V; var l = _t.Read<Last>(e); v[6] = P(l.V, l.F);
            var g = _t.Read<Pick>(e); v[8] = ((long)g.V << 32) + g.Rank; v[9] = _t.Read<Total>(e).V; v[10] = _t.Read<Flagged>(e).V; v[11] = _t.Read<Zoo.Sum>(e).V; var m = _t.Read<Shared>(e); v[13] = m.Now; v[14] = m.Sum; var li = _t.Read<Lit>(e); v[17] = P(li.V, li.F); var st = _t.Read<Stood>(e); v[18] = P(st.V, st.F);
        }
        public void Dispose() { _t.Dispose(); _w.Dispose(); }
    }

    static void Law(int seeds)
    {
        foreach (var arm in new[] { "packed/world", "plain/world", "packed/each", "plain/each", "ondemand" })
        {
            long compared = 0, atStart = 0; var wrong = new long[20]; var twins = new long[3]; string? first = null; var packed = 0;
            for (var seed = 0; seed < seeds; seed++)
            {
                var r = new Random(seed * 7919 + 13);
                var lib = Bake(r, 8, true, out var loops, out _);
                using IGame game = arm == "ondemand" ? new Demand(lib, seed % 2 == 0) : new Table(lib, arm.StartsWith("packed"), arm.EndsWith("each"), seed % 2 == 0);
                var plays = new ushort[Rows][];
                for (var e = 0; e < Rows; e++) { plays[e] = Enumerable.Range(1, 8).Select(i => (ushort)i).OrderBy(_ => r.Next()).Take(1 + r.Next(3)).ToArray(); foreach (var t in plays[e]) game.Start(e, t); }
                var top = 15 + r.Next(4);
                var forward = new long[80, Rows, 20]; var now = new long[20];
                for (var s = 1; s <= top; s++)
                {
                    game.Step();
                    for (var e = 0; e < Rows; e++)
                    {
                        game.Read(e, now); for (var x = 0; x < 20; x++) forward[s, e, x] = now[x];
                        if (now[0] != now[1]) twins[0]++; if (arm != "ondemand") { if (now[3] != now[4]) twins[1]++; if (now[6] != now[7]) twins[2]++; }
                    }
                }
                int at = top, dir = 1;
                for (var turn = 0; turn < 6; turn++)
                {
                    game.Turn(plays); dir = -dir;
                    var steps = dir < 0 ? 1 + r.Next(at - 1) : 1 + r.Next(top - at + 1);
                    for (var s = 0; s < steps && at + dir >= 1 && at + dir <= top; s++)
                    {
                        game.Step(); at += dir;
                        for (var e = 0; e < Rows; e++)
                        {
                            game.Read(e, now); compared++;
                            for (var x = 0; x < 20; x++)
                            {
                                if (arm == "ondemand" && !OnDemandHas[x]) continue;
                                if (now[x] == forward[at, e, x]) continue;
                                if (x is 2 or 5 && forward[at, e, 0] == -1) continue;
                                wrong[x]++;
                                if (SetsLaw[x] || x is 2 or 5) first ??= $"{Names[x]} seed {seed} at {at} dir {dir} e {e}: now {now[x]:x} then {forward[at, e, x]:x}";
                            }
                        }
                    }
                }
                if (game is Table { Packed: true }) packed++;
            }
            Console.WriteLine($"law {arm,-13} {compared} compared, packed games {packed}/{seeds}, forward differs from the kind without Sets: {string.Join("/", twins)}\n   differs: {string.Join(" ", Names.Select((n, x) => arm == "ondemand" && !OnDemandHas[x] ? "" : $"{n}={wrong[x]}"))}{(first == null ? "" : "\n   first: " + first)}");
        }
    }

    static void Duel(int from, int seconds)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        long compared = 0; int games = 0, packedGames = 0; var pf = new long[20]; var of = new long[20]; var shown = new HashSet<string>(); long twins = 0, twinSteps = 0;
        var (p, q, o) = (new long[20], new long[20], new long[20]);
        for (var seed = from; watch.Elapsed.TotalSeconds < seconds; seed++, games++)
        {
            var r = new Random(seed);
            var lib = Bake(r, 10, false, out _, out var durations);
            var keep = r.Next(2) == 0; var worldTurns = r.Next(3) == 0; var never = r.Next(4) == 0;
            using var a = new Table(lib, true, false, keep); using var b = new Table(lib, false, false, keep); using var c = new Demand(lib, keep);
            var most = r.Next(3) == 0 ? 40 : 8; var broken = new bool[20, Rows];
            for (var step = 0; step < 90; step++)
            {
                if (worldTurns && !never && r.Next(10) == 0) { a.Flip(); b.Flip(); }
                for (var e = 0; e < Rows; e++)
                {
                    if (step != 0 && r.Next(most) != 0) continue;
                    var t = (ushort)(1 + r.Next(10)); var x = r.Next(durations[t]);
                    var pick = step == 0 ? 0 : r.Next(12);
                    if (never && pick is 4 or 5 or 6 or 11) continue;
                    switch (pick)
                    {
                        case 0 or 1: Each(g => g.Start(e, t)); break;
                        case 2: Each(g => g.StartAt(e, t, (ushort)x, 0)); break;
                        case 3: { var key = (uint)(1 + r.Next(3)); Each(g => g.StartAt(e, t, (ushort)(x % 2 == 0 ? 0 : x), key)); break; }
                        case 4 or 5 or 6: { if (never) break; var back = r.Next(3) != 0; for (ushort k = 1; k <= 10; k++) { var n = k; Each(g => g.Reverse(e, n, back)); } break; }
                        case 7: { var on = r.Next(2) == 0; for (ushort k = 1; k <= 10; k++) { var n = k; Each(g => g.Pause(e, n, on)); } break; }
                        case 8: { var rate = (ushort)(r.Next(3) == 0 ? 16 : 1 + r.Next(60)); Each(g => g.Speed(e, t, rate)); break; }
                        case 9: Each(g => g.Seek(e, t, (ushort)x)); break;
                        case 10: Each(g => g.Stop(e, t)); break;
                        case 11: if (!never) Each(g => g.Reverse(e, t, true)); break;
                    }
                }
                a.Step(); b.Step(); if (!worldTurns) c.Step();
                for (var e = 0; e < Rows; e++)
                {
                    a.Read(e, p); b.Read(e, q); compared++; if (!worldTurns) c.Read(e, o);
                    if (never) { twinSteps++; if (q[0] != q[1] || q[3] != q[4] || q[6] != q[7]) twins++; }
                    for (var x = 0; x < 20; x++)
                    {
                        if (p[x] != q[x] && !broken[x, e]) { broken[x, e] = true; pf[x]++; if (shown.Add("P" + x)) Console.WriteLine($"PACKED {Names[x]} seed {seed} step {step} e {e}: packed {p[x]:x} exact {q[x]:x} {b.Slots(e)}"); }
                        if (!worldTurns && OnDemandHas[x] && o[x] != q[x] && !broken[x, e]) { broken[x, e] = true; of[x]++; if (shown.Add("O" + x)) Console.WriteLine($"ONDEMAND {Names[x]} seed {seed} step {step} e {e} keep {keep}: ondemand {o[x]:x} exact {q[x]:x} {b.Slots(e)}"); }
                    }
                }
            }
            if (a.Packed) packedGames++;
            void Each(Action<IGame> act) { act(a); act(b); if (!worldTurns) act(c); }
        }
        Console.WriteLine($"duel {games} games from {from}, {compared} entity steps, packed in {packedGames}, packed entity steps {Table.PackedSteps}, forward-only twins differ {twins} of {twinSteps}, {watch.Elapsed.TotalSeconds:0} s");
        Console.WriteLine("  packed against exact, broken rows: " + string.Join(" ", Names.Select((n, x) => $"{n}={pf[x]}")));
        Console.WriteLine("  on demand against exact, broken rows: " + string.Join(" ", Names.Select((n, x) => OnDemandHas[x] ? $"{n}={of[x]}" : "")));
        Console.WriteLine("  steps in packed form: " + string.Join(" ", Names.Select((n, x) => $"{n}={Table.Packs[x]}")));
    }

    static void Speeds(int seeds)
    {
        foreach (var (one, two) in new[] { (16, 16), (16, 32), (16, 48), (32, 32), (32, 48), (48, 48), (64, 16), (80, 32), (24, 24), (8, 8), (4, 4), (16, 24), (16, 8), (32, 24) })
            foreach (var arm in new[] { "packed", "exact", "ondemand" })
            {
                var line = $"{one / 16.0}x + {two / 16.0}x {arm,-8}";
                for (var gap = 0; gap < 4; gap++)
                {
                    long compared = 0; var wrong = new long[20]; string first = "";
                    for (var seed = 0; seed < seeds; seed++)
                    {
                        var r = new Random(seed * 7919 + 13);
                        var lib = Bake(r, 8, true, out var loops, out var durations);
                        using IGame game = arm == "ondemand" ? new Demand(lib, seed % 2 == 0) : new Table(lib, arm == "packed", true, seed % 2 == 0);
                        var plays = new ushort[Rows][];
                        for (var e = 0; e < Rows; e++) { plays[e] = Enumerable.Range(1, 8).Select(i => (ushort)i).OrderBy(_ => r.Next()).Take(2).ToArray(); game.Start(e, plays[e][0]); if (one != 16) game.Speed(e, plays[e][0], (ushort)one); }
                        const int top = 12; var forward = new long[80, Rows, 20]; var now = new long[20];
                        for (var s = 1; s <= top; s++)
                        {
                            if (s == gap + 1) for (var e = 0; e < Rows; e++) { game.Start(e, plays[e][1]); if (two != 16) game.Speed(e, plays[e][1], (ushort)two); }
                            game.Step();
                            for (var e = 0; e < Rows; e++) { game.Read(e, now); for (var x = 0; x < 20; x++) forward[s, e, x] = now[x]; }
                        }
                        game.Turn(plays);
                        for (var at = top - 1; at >= 1; at--)
                        {
                            game.Step();
                            for (var e = 0; e < Rows; e++)
                            {
                                if (loops[plays[e][0]] && at * one / 16 <= 0 || loops[plays[e][1]] && (at - gap) * two / 16 <= 0) continue;
                                game.Read(e, now); compared++;
                                foreach (var x in new[] { 0, 3, 6, 8, 11, 13, 14, 17 }) if (now[x] != forward[at, e, x]) { wrong[x]++; if (first == "" && x == 0) first = $" [seed {seed} at {at} e {e} {loops[plays[e][0]]}/{loops[plays[e][1]]} {durations[plays[e][0]]}/{durations[plays[e][1]]}]"; }
                            }
                        }
                    }
                    line += $" | gap {gap}: {wrong[0]}/{wrong[3]}/{wrong[6]}/{wrong[8]}/{wrong[11]}/{wrong[13]} While {wrong[17]} sums {wrong[14]} of {compared}{(Environment.GetEnvironmentVariable("WHERE") == "1" ? first : "")}";
                }
                Console.WriteLine(line);
            }
    }

    static byte[] Pair2(int a0, int a1, int b0, int b1)
    {
        List<string> names = ["one", "two"];
        var manifest = LibraryBake.Manifest(names, [], 60); var kinds = LibraryBake.Kinds([typeof(ZClip).Assembly]);
        return LibraryAssembler.Assemble(names.Select((n, i) =>
        {
            var line = new TypedTimeline { Name = n, Duration = 60 };
            var track = new TypedTrack { Type = typeof(TlNoSettings<ZClip>), Data = new byte[1] };
            track.Clips.Add(new TypedClip { Type = typeof(ZClip), Start = (uint)(i == 0 ? a0 : b0), End = (uint)(i == 0 ? a1 : b1), Data = Raw(new ZClip { N = 1 << i, F = 1 }) });
            line.Tracks.Add(track);
            var tlb = LibraryBake.BakeTyped(line, manifest);
            return new LibraryPart { Name = n, Tlb = tlb, Kinds = LibraryBake.KindPayload(n, tlb, kinds), Next = 0 };
        }).ToArray(), 60, LibrarySettings.Default);
    }

    static void Tiny()
    {
        foreach (var (one, two, b0, b1) in new[] { (1, 2, 0, 60), (1, 2, 0, 7), (1, 2, 0, 8), (1, 2, 5, 60), (1, 2, 6, 60), (1, 3, 0, 60), (1, 3, 0, 10), (2, 3, 0, 60), (2, 3, 0, 10), (2, 2, 0, 7), (2, 2, 5, 60) })
        {
            using var g = new Table(Pair2(0, 60, b0, b1), false, false, false);
            g.Start(0, 1); g.Start(0, 2); if (one != 1) g.Speed(0, 1, (ushort)(one * 16)); if (two != 1) g.Speed(0, 2, (ushort)(two * 16));
            var now = new long[20]; var on = new List<long>(); var back = new List<long>();
            for (var i = 0; i < 9; i++) { g.Step(); g.Read(0, now); on.Add(now[11] / 4096); }
            g.Turn(new ushort[Rows][]);
            for (var i = 0; i < 8; i++) { g.Step(); g.Read(0, now); back.Add(now[11] / 4096); }
            back.Reverse();
            Console.WriteLine($"timeline 1 at {one}x with its clip on ticks 0..59, timeline 2 at {two}x with its clip on ticks {b0}..{b1 - 1}\n   forward after steps 1..8: {string.Join(" ", on.Take(8))}\n   back to   steps 1..8:    {string.Join(" ", back)}   {(on.Take(8).SequenceEqual(back) ? "same" : "DIFFERENT")}");
        }
    }

    static void Misuse()
    {
        foreach (var start in new[] { 0, 3 })
        {
            var lib = Pair2(start, start + 10, 0, 1); var now = new long[20];
            using var g = new Table(lib, false, false, false); g.Start(0, 1);
            var on = new List<long>(); for (var i = 0; i < 5; i++) { g.Step(); g.Read(0, now); on.Add(now[15]); }
            g.Turn(new ushort[Rows][]); var back = new List<long>(); for (var i = 0; i < 5; i++) { g.Step(); g.Read(0, now); back.Add(now[15]); }
            Console.WriteLine($"a kind that adds and says Sets, clip on ticks {start}..{start + 9}: forward {string.Join(" ", on)} | back {string.Join(" ", back)}");
#if WRONG
            using var w = new TimelineWorld(lib); using var t = new OnDemandTable<WrongView>(w, 1, 4, 0, false); t[0].Start(1);
            on.Clear(); back.Clear(); for (var i = 0; i < 15; i++) { t.Tick(); on.Add(t.Read<Wrong>(0).V); } t[0].Reverse(1, true); for (var i = 0; i < 15; i++) { t.Tick(); back.Add(t.Read<Wrong>(0).V); }
            Console.WriteLine($"   on demand: forward {string.Join(" ", on)} | back {string.Join(" ", back)}");
#endif
        }
    }

    static void Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "misuse") { Misuse(); return; }
        if (args.Length == 1 && args[0] == "tiny") { Tiny(); return; }
        if (args.Length == 1 && args[0] == "speeds") { Speeds(4); return; }
        if (args.Length > 1) Duel(int.Parse(args[0]), int.Parse(args[1])); else Law(args.Length > 0 ? int.Parse(args[0]) : 12);
    }
}
