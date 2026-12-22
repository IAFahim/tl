#pragma warning disable
namespace Rv.WholeSum
{
    using System; using Tl;
    public struct Weight { public float Value; }
    public struct Clip { public float W; }
    public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) => r = a; }
    [TimelineKind] public struct Mass
    {
        public static void Combine(ref float total, in float next) => total += next;
        public static void Apply(in float total, ref Weight w) => w.Value = total;
    }
    public struct Ex : ITrack<Tr, Clip> { [Feeds(typeof(Mass))] public static float E(in Frame<Tr, Clip> f) => f.Clip.W; }
    [TimelineSystem] public ref partial struct Sys { public Span<Weight> W; }
    public sealed class Go() : Game("WholeSum", [typeof(Clip)], typeof(Tr))
    {
        Weight[] w = [];
        public override bool Quiet => true;
        public override (uint, (uint, uint, object)[])[]? Fixed(int seed) => [(10, [(0, 10, new Clip { W = 1f })]), (10, [(0, 10, new Clip { W = 0.3f }), (0, 10, new Clip { W = 0.3f }), (0, 10, new Clip { W = 0.4f })])];
        public override void Open(int n, int seed) => w = new Weight[n];
        public override void Run(TimelineWorld world, PlaybackTable p, bool forward, TlWorkers? k) { var s = new Sys { W = w }; s.Run(world, p, forward); }
        public override byte[] State() => System.Runtime.InteropServices.MemoryMarshal.AsBytes(w.AsSpan()).ToArray();
        public override string Show(int e) => Library.Text(w[e]);
    }
}
namespace Rv.WholePulse
{
    using System; using Tl;
    public struct Hp { public float Value; }
    public struct Clip { public float W; }
    public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) => r = a; }
    [TimelineKind(Accepts = KindEntries.Pulses)] public struct Hit
    {
        public static void Combine(ref float total, in float next) => total += next;
        public static void Apply(in float total, ref Hp hp) => hp.Value = total;
    }
    public struct Ex : ITrack<Tr, Clip> { [Pulse(typeof(Hit), On = ClipEvent.Start)] public static float E(in Frame<Tr, Clip> f) => f.Clip.W; }
    [TimelineSystem] public ref partial struct Sys { public Span<Hp> H; }
    public sealed class Go() : Game("WholePulse", [typeof(Clip)], typeof(Tr))
    {
        Hp[] w = [];
        public override bool Quiet => true;
        public override (uint, (uint, uint, object)[])[]? Fixed(int seed) => [(10, [(2, 10, new Clip { W = 1f })]), (10, [(2, 10, new Clip { W = 0.3f }), (2, 10, new Clip { W = 0.3f }), (2, 10, new Clip { W = 0.4f })])];
        public override void Open(int n, int seed) => w = new Hp[n];
        public override void Run(TimelineWorld world, PlaybackTable p, bool forward, TlWorkers? k) { var s = new Sys { H = w }; s.Run(world, p, forward); }
        public override byte[] State() => System.Runtime.InteropServices.MemoryMarshal.AsBytes(w.AsSpan()).ToArray();
        public override string Show(int e) => Library.Text(w[e]);
    }
}
namespace Rv { public static partial class Games { public static IEnumerable<Game> All => [new WholeSum.Go(), new WholePulse.Go()]; } }
