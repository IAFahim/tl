#pragma warning disable
namespace Rv.BlendStatic
{
using System; using Tl;
public static class H { public static float Scale = 2; } 
public struct Out { public float X; public float Y; public int N; } public struct Aux { public float F; public int I; public uint U; }
public struct Clip { public float V; public float W; } public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) { r = a; r.V = a.V * H.Scale; } }
[TimelineKind] public partial struct K { public static void Combine(ref float total, in float next) => total = next; public static void Apply(in float v, in Aux a, ref Out o) { o.X = v; o.N++; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex : ITrack<Tr, Clip> { [Feeds(typeof(K))] public static float E(in Frame<Tr, Clip> f) => f.Clip.V; }
[TimelineSystem] public ref partial struct Sys { public Span<Out> O; public ReadOnlySpan<Aux> A; }
public static class Go { public static void Run(Out[] o, Aux[] a, TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { var s = new Sys { O = o, A = a }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); H.Scale += 0.25f; } }
}
namespace Rv.NestedKind
{
using System; using Tl;
public static class H { public static float Scale = 2; } 
public struct Out { public float X; public float Y; public int N; } public struct Aux { public float F; public int I; public uint U; }
public struct Clip { public float V; public float W; } public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) { r = t < 0.5f ? a : b; } }
public static class Outer { [TimelineKind] internal struct K { public static void Combine(ref float total, in float next) => total += next; public static void Apply(in float v, ref Out o) => o.X = v; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex : ITrack<Tr, Clip> { [Feeds(typeof(Outer.K))] internal static float E(in Frame<Tr, Clip> f) => f.Clip.V; }
[TimelineSystem] public ref partial struct Sys { public Span<Out> O; public ReadOnlySpan<Aux> A; }
public static class Go { public static void Run(Out[] o, Aux[] a, TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { var s = new Sys { O = o, A = a }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); H.Scale += 0.25f; } }
}
namespace Rv.Split
{
using System; using Tl;
public static class H { public static float Scale = 2; } 
public struct Out { public float X; public float Y; public int N; } public struct Aux { public float F; public int I; public uint U; }
public struct Clip { public float V; public float W; } public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) { r = t < 0.5f ? a : b; } }
[TimelineKind] public partial struct K { public static void Combine(ref float total, in float next) => total += next; } public partial struct K { public static void Apply(in float v, in Aux a, ref Out o) { o.X += v; o.Y = o.X * a.F; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex : ITrack<Tr, Clip> { [Feeds(typeof(K))] public static float E(in Frame<Tr, Clip> f) => f.Clip.V; }
[TimelineSystem] public ref partial struct Sys { public Span<Out> O; public ReadOnlySpan<Aux> A; }
public static class Go { public static void Run(Out[] o, Aux[] a, TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { var s = new Sys { O = o, A = a }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); H.Scale += 0.25f; } }
}
namespace Rv.StaticVirtual
{
using System; using Tl;
public static class H { public static float Scale = 2; } public interface IGive { static virtual float Give() => 1f; } public struct Mine : IGive { public static float Give() => H.Scale; }
public struct Out { public float X; public float Y; public int N; } public struct Aux { public float F; public int I; public uint U; }
public struct Clip { public float V; public float W; } public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) { r = t < 0.5f ? a : b; } }
[TimelineKind] public partial struct K { public static void Combine(ref float total, in float next) => total = next; public static void Apply(in float v, in Aux a, ref Out o) => o.X = v; }
[TimelineSystemMember(typeof(Sys))] public struct Ex : ITrack<Tr, Clip> { [Feeds(typeof(K))] public static float E(in Frame<Tr, Clip> f) => f.Clip.V + Get<Mine>(); static float Get<T>() where T : IGive => T.Give(); }
[TimelineSystem] public ref partial struct Sys { public Span<Out> O; public ReadOnlySpan<Aux> A; }
public static class Go { public static void Run(Out[] o, Aux[] a, TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { var s = new Sys { O = o, A = a }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); H.Scale += 0.25f; } }
}
namespace Rv.ClassVirtual
{
using System; using Tl;
public static class H { public static float Scale = 2; } 
public struct Out { public float X; public float Y; public int N; } public struct Aux { public float F; public int I; public uint U; }
public struct Clip { public float V; public float W; public override int GetHashCode() => (int)H.Scale; } public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) { r = t < 0.5f ? a : b; } }
[TimelineKind] public partial struct K { public static void Combine(ref float total, in float next) => total = next; public static void Apply(in float v, in Aux a, ref Out o) => o.X = v; }
[TimelineSystemMember(typeof(Sys))] public struct Ex : ITrack<Tr, Clip> { [Feeds(typeof(K))] public static float E(in Frame<Tr, Clip> f) => f.Clip.V + f.Clip.GetHashCode(); }
[TimelineSystem] public ref partial struct Sys { public Span<Out> O; public ReadOnlySpan<Aux> A; }
public static class Go { public static void Run(Out[] o, Aux[] a, TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { var s = new Sys { O = o, A = a }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); H.Scale += 0.25f; } }
}
namespace Rv.InPlaceFold
{
using System; using Tl;
public static class H { public static float Scale = 2; } 
public struct Out { public float X; public float Y; public int N; } public struct Aux { public float F; public int I; public uint U; }
public struct Clip { public float V; public float W; } public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) { r = t < 0.5f ? a : b; } }
[TimelineKind] public partial struct K { public static void Combine(ref float total, in float next) => total += next; public static void Apply(in float v, in Aux a, ref Out o) { o.X = v - o.X; o.X = o.X - v * -1f; o.Y -= o.X / 3f; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex : ITrack<Tr, Clip> { [Feeds(typeof(K))] public static float E(in Frame<Tr, Clip> f) => f.Clip.V; }
[TimelineSystem] public ref partial struct Sys { public Span<Out> O; public ReadOnlySpan<Aux> A; }
public static class Go { public static void Run(Out[] o, Aux[] a, TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { var s = new Sys { O = o, A = a }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); H.Scale += 0.25f; } }
}
namespace Rv.ConstMin
{
using System; using Tl;
public static class H { public static float Scale = 2; } 
public struct Out { public float X; public float Y; public int N; } public struct Aux { public float F; public int I; public uint U; }
public struct Clip { public float V; public float W; } public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) { r = t < 0.5f ? a : b; } }
[TimelineKind] public partial struct K { public static void Combine(ref int total, in int next) => total = next; public static void Apply(in int v, in Aux a, ref Out o) { o.N = v + int.MinValue; o.X = v - 2147483647; o.Y = int.MinValue + 0.5f * v; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex : ITrack<Tr, Clip> { [Feeds(typeof(K))] public static int E(in Frame<Tr, Clip> f) => (int)f.Clip.V; }
[TimelineSystem] public ref partial struct Sys { public Span<Out> O; public ReadOnlySpan<Aux> A; }
public static class Go { public static void Run(Out[] o, Aux[] a, TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { var s = new Sys { O = o, A = a }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); H.Scale += 0.25f; } }
}
namespace Rv { public static partial class Games { public static IEnumerable<Game> All => [new Game<Rv.BlendStatic.Out, Rv.BlendStatic.Aux>("BlendStatic", [typeof(Rv.BlendStatic.Clip)], typeof(Rv.BlendStatic.Tr), Rv.BlendStatic.Go.Run), new Game<Rv.NestedKind.Out, Rv.NestedKind.Aux>("NestedKind", [typeof(Rv.NestedKind.Clip)], typeof(Rv.NestedKind.Tr), Rv.NestedKind.Go.Run), new Game<Rv.Split.Out, Rv.Split.Aux>("Split", [typeof(Rv.Split.Clip)], typeof(Rv.Split.Tr), Rv.Split.Go.Run), new Game<Rv.StaticVirtual.Out, Rv.StaticVirtual.Aux>("StaticVirtual", [typeof(Rv.StaticVirtual.Clip)], typeof(Rv.StaticVirtual.Tr), Rv.StaticVirtual.Go.Run), new Game<Rv.ClassVirtual.Out, Rv.ClassVirtual.Aux>("ClassVirtual", [typeof(Rv.ClassVirtual.Clip)], typeof(Rv.ClassVirtual.Tr), Rv.ClassVirtual.Go.Run), new Game<Rv.InPlaceFold.Out, Rv.InPlaceFold.Aux>("InPlaceFold", [typeof(Rv.InPlaceFold.Clip)], typeof(Rv.InPlaceFold.Tr), Rv.InPlaceFold.Go.Run), new Game<Rv.ConstMin.Out, Rv.ConstMin.Aux>("ConstMin", [typeof(Rv.ConstMin.Clip)], typeof(Rv.ConstMin.Tr), Rv.ConstMin.Go.Run)]; } }
