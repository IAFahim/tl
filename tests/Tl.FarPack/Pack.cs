using Tl;
namespace FarPack;
[TlState] public partial struct Top { public int V; }
[TlState] public partial struct One { public int V; }
[TlState] public partial struct Stays { public int V; }
[TlState] public partial struct Adds { public int V; }
[TlState] public partial struct Plain { public int V; }
[TlKind(Sets = true)] public struct TopKind { public static void Combine(ref int t, in int n) => t = System.Math.Max(t, n); public static void Apply(in int t, ref Top c) => c.V = t; public static void Idle(ref Top c) => c.V = -1; }
[TlKind(Mode = KindMode.Each, Sets = true)] public struct OneKind { public static void Apply(in int t, ref One c) => c.V = t; public static void Idle(ref One c) => c.V = -1; }
[TlKind(Sets = true)] public struct StaysKind { public static void Combine(ref int t, in int n) => t = n; public static void Apply(in int t, ref Stays c) => c.V = t; }
[TlKind] public struct AddsKind { public static void Combine(ref int t, in int n) => t += n; public static void Apply(in int t, ref Adds c) => c.V += t; }
[TlKind] public struct PlainKind { public static void Combine(ref int t, in int n) => t = System.Math.Max(t, n); public static void Apply(in int t, ref Plain c) => c.V = t; public static void Idle(ref Plain c) => c.V = -1; }
public struct NearClip { public int N; }
public struct NearTrack : ITlTrack<NearClip>
{
    [Feeds(typeof(TopKind))] public static int A(in TlFrame<NearClip> f) => f.Clip.N * 4096 + f.Tick * 64 + f.WithinClip % 64;
    [Feeds(typeof(OneKind))] public static int B(in TlFrame<NearClip> f) => f.Clip.N * 4096 + f.Tick * 64 + f.WithinClip % 64;
    [Feeds(typeof(StaysKind))] public static int C(in TlFrame<NearClip> f) => f.Clip.N * 4096 + f.Tick * 64 + f.WithinClip % 64;
    [Feeds(typeof(AddsKind))] public static int D(in TlFrame<NearClip> f) => f.Direction * (f.Clip.N + f.Tick);
    [Feeds(typeof(PlainKind))] public static int E(in TlFrame<NearClip> f) => f.Clip.N * 4096 + f.Tick * 64 + f.WithinClip % 64;
}
