#pragma warning disable
namespace Rv.OrderPulse
{
using System; using Tl;
public static class H { public static int C; public static int Next() => ++C; }
public struct Out { public int V; public int N; public int Q; } public struct Aux { public float F; public int I; public uint U; }
public struct Clip { public int V; public int W; } public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) { r = t < 0.5f ? a : b; } }
[TimelineKind(Accepts = KindEntries.Pulses)] public partial struct K { public static void Combine(ref int total, in int next) => total += next; public static void Apply(in int v, in Aux a, ref Out o) { o.V = v; o.N = H.Next(); } }
[TimelineSystemMember(typeof(Sys))] public struct Ex : ITrack<Tr, Clip> { [Pulse(typeof(K), On = ClipEvent.Start)] public static int P(in Frame<Tr, Clip> f) => f.Clip.W; }
[TimelineSystem] public ref partial struct Sys { public Span<Out> O; public ReadOnlySpan<Aux> A; }
public static class Go { static int _last; public static void Run(Out[] o, Aux[] a, TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.C = 0; var s = new Sys { O = o, A = a }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); } }
}
namespace Rv.OrderDeclared
{
using System; using Tl;
public static class H { public static int C; public static int Next() => ++C; }
public struct Out { public int V; public int N; public int Q; } public struct Aux { public float F; public int I; public uint U; }
public struct Clip { public int V; public int W; } public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) { r = t < 0.5f ? a : b; } }
[TimelineKind(Combine = KindCombine.Sum)] public partial struct K { public static void Combine(ref int total, in int next) => total += next; public static void Apply(in int v, in Aux a, ref Out o) { o.V = v; o.N = H.Next(); } }
[TimelineSystemMember(typeof(Sys))] public struct Ex : ITrack<Tr, Clip> { [Feeds(typeof(K))] public static int E(in Frame<Tr, Clip> f) => f.Clip.V; }
[TimelineSystem] public ref partial struct Sys { public Span<Out> O; public ReadOnlySpan<Aux> A; }
public static class Go { static int _last; public static void Run(Out[] o, Aux[] a, TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.C = 0; var s = new Sys { O = o, A = a }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); } }
}
namespace Rv.OrderAssoc
{
using System; using Tl;
public static class H { public static int C; public static int Next() => ++C; }
public struct Out { public int V; public int N; public int Q; } public struct Aux { public float F; public int I; public uint U; }
public struct Clip { public int V; public int W; } public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) { r = t < 0.5f ? a : b; } }
[TimelineKind(Associative = true)] public partial struct K { public static void Combine(ref int total, in int next) => total += next; public static void Apply(in int v, in Aux a, ref Out o) { o.V = v; o.N = H.Next(); } }
[TimelineSystemMember(typeof(Sys))] public struct Ex : ITrack<Tr, Clip> { [Feeds(typeof(K))] public static int E(in Frame<Tr, Clip> f) => f.Clip.V; }
[TimelineSystem] public ref partial struct Sys { public Span<Out> O; public ReadOnlySpan<Aux> A; }
public static class Go { static int _last; public static void Run(Out[] o, Aux[] a, TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.C = 0; var s = new Sys { O = o, A = a }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); } }
}
namespace Rv.OrderInferred
{
using System; using Tl;
public static class H { public static int C; public static int Next() => ++C; }
public struct Out { public int V; public int N; public int Q; } public struct Aux { public float F; public int I; public uint U; }
public struct Clip { public int V; public int W; } public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) { r = t < 0.5f ? a : b; } }
[TimelineKind] public partial struct K { public static void Combine(ref int total, in int next) => total += next; public static void Apply(in int v, in Aux a, ref Out o) { o.V = v; o.N = H.Next(); } }
[TimelineSystemMember(typeof(Sys))] public struct Ex : ITrack<Tr, Clip> { [Feeds(typeof(K))] public static int E(in Frame<Tr, Clip> f) => f.Clip.V; }
[TimelineSystem] public ref partial struct Sys { public Span<Out> O; public ReadOnlySpan<Aux> A; }
public static class Go { static int _last; public static void Run(Out[] o, Aux[] a, TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.C = 0; var s = new Sys { O = o, A = a }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); } }
}
namespace Rv.OrderMax
{
using System; using Tl;
public static class H { public static int C; public static int Next() => ++C; }
public struct Out { public int V; public int N; public int Q; } public struct Aux { public float F; public int I; public uint U; }
public struct Clip { public int V; public int W; } public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) { r = t < 0.5f ? a : b; } }
[TimelineKind(Combine = KindCombine.Max)] public partial struct K { public static void Combine(ref int total, in int next) => total = Math.Max(total, next); public static void Apply(in int v, in Aux a, ref Out o) { o.V = v; o.N = H.Next(); } }
[TimelineSystemMember(typeof(Sys))] public struct Ex : ITrack<Tr, Clip> { [Feeds(typeof(K))] public static int E(in Frame<Tr, Clip> f) => f.Clip.V; }
[TimelineSystem] public ref partial struct Sys { public Span<Out> O; public ReadOnlySpan<Aux> A; }
public static class Go { static int _last; public static void Run(Out[] o, Aux[] a, TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.C = 0; var s = new Sys { O = o, A = a }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); } }
}
namespace Rv.OrderBothIdle
{
using System; using Tl;
public static class H { public static int C; public static int Next() => ++C; }
public struct Out { public int V; public int N; public int Q; } public struct Aux { public float F; public int I; public uint U; }
public struct Clip { public int V; public int W; } public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) { r = t < 0.5f ? a : b; } }
[TimelineKind(Accepts = KindEntries.Both, Combine = KindCombine.Sum)] public partial struct K { public static void Combine(ref int total, in int next) => total += next; public static void Apply(in int v, in Aux a, ref Out o) { o.V = v; o.N = H.Next(); } public static void Idle(ref Out o) => o.Q = H.Next(); }
[TimelineSystemMember(typeof(Sys))] public struct Ex : ITrack<Tr, Clip> { [Feeds(typeof(K))] public static int E(in Frame<Tr, Clip> f) => f.Clip.V;[Pulse(typeof(K), On = ClipEvent.Start)] public static int P(in Frame<Tr, Clip> f) => f.Clip.W; }
[TimelineSystem] public ref partial struct Sys { public Span<Out> O; public ReadOnlySpan<Aux> A; }
public static class Go { static int _last; public static void Run(Out[] o, Aux[] a, TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.C = 0; var s = new Sys { O = o, A = a }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); } }
}
namespace Rv.OrderIdle
{
using System; using Tl;
public static class H { public static int C; public static int Next() => ++C; }
public struct Out { public int V; public int N; public int Q; } public struct Aux { public float F; public int I; public uint U; }
public struct Clip { public int V; public int W; } public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) { r = t < 0.5f ? a : b; } }
[TimelineKind] public partial struct K { public static void Combine(ref int total, in int next) => total += next; public static void Apply(in int v, in Aux a, ref Out o) { o.V = v; o.N++; } public static void Idle(ref Out o) => o.Q = H.Next(); }
[TimelineSystemMember(typeof(Sys))] public struct Ex : ITrack<Tr, Clip> { [Feeds(typeof(K))] public static int E(in Frame<Tr, Clip> f) => f.Clip.V; }
[TimelineSystem] public ref partial struct Sys { public Span<Out> O; public ReadOnlySpan<Aux> A; }
public static class Go { static int _last; public static void Run(Out[] o, Aux[] a, TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.C = 0; var s = new Sys { O = o, A = a }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); } }
}
namespace Rv.OrderEachPulse
{
using System; using Tl;
public static class H { public static int C; public static int Next() => ++C; }
public struct Out { public int V; public int N; public int Q; } public struct Aux { public float F; public int I; public uint U; }
public struct Clip { public int V; public int W; } public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) { r = t < 0.5f ? a : b; } }
[TimelineKind(Mode = KindMode.Each, Accepts = KindEntries.Pulses)] public partial struct K { public static void Apply(in int v, in Aux a, ref Out o) { o.V = v; o.N = H.Next(); } }
[TimelineSystemMember(typeof(Sys))] public struct Ex : ITrack<Tr, Clip> { [Pulse(typeof(K), On = ClipEvent.Start)] public static int P(in Frame<Tr, Clip> f) => f.Clip.W; }
[TimelineSystem] public ref partial struct Sys { public Span<Out> O; public ReadOnlySpan<Aux> A; }
public static class Go { static int _last; public static void Run(Out[] o, Aux[] a, TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.C = 0; var s = new Sys { O = o, A = a }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); } }
}
namespace Rv.CheckedStmt
{
using System; using Tl;
public static class H { public static int C; public static int Next() => ++C; }
public struct Out { public int V; public int N; public int Q; } public struct Aux { public float F; public int I; public uint U; }
public struct Clip { public int V; public int W; } public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) { r = t < 0.5f ? a : b; } }
[TimelineKind] public partial struct K { public static void Combine(ref int total, in int next) { checked { total += next; } } public static void Apply(in int v, in Aux a, ref Out o) { o.V = v; o.N++; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex : ITrack<Tr, Clip> { [Feeds(typeof(K))] public static int E(in Frame<Tr, Clip> f) => f.Clip.V; }
[TimelineSystem] public ref partial struct Sys { public Span<Out> O; public ReadOnlySpan<Aux> A; }
public static class Go { static int _last; public static void Run(Out[] o, Aux[] a, TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.C = 0; var s = new Sys { O = o, A = a }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); } }
}
namespace Rv.CheckedExpr
{
using System; using Tl;
public static class H { public static int C; public static int Next() => ++C; }
public struct Out { public int V; public int N; public int Q; } public struct Aux { public float F; public int I; public uint U; }
public struct Clip { public int V; public int W; } public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) { r = t < 0.5f ? a : b; } }
[TimelineKind] public partial struct K { public static void Combine(ref int total, in int next) => total = checked(total + next); public static void Apply(in int v, in Aux a, ref Out o) { o.V = v; o.N++; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex : ITrack<Tr, Clip> { [Feeds(typeof(K))] public static int E(in Frame<Tr, Clip> f) => f.Clip.V; }
[TimelineSystem] public ref partial struct Sys { public Span<Out> O; public ReadOnlySpan<Aux> A; }
public static class Go { static int _last; public static void Run(Out[] o, Aux[] a, TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.C = 0; var s = new Sys { O = o, A = a }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); } }
}
namespace Rv.CheckedApply
{
using System; using Tl;
public static class H { public static int C; public static int Next() => ++C; }
public struct Out { public int V; public int N; public int Q; } public struct Aux { public float F; public int I; public uint U; }
public struct Clip { public int V; public int W; } public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) { r = t < 0.5f ? a : b; } }
[TimelineKind] public partial struct K { public static void Combine(ref int total, in int next) => total += next; public static void Apply(in int v, in Aux a, ref Out o) { checked { o.V += v; } o.N++; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex : ITrack<Tr, Clip> { [Feeds(typeof(K))] public static int E(in Frame<Tr, Clip> f) => f.Clip.V; }
[TimelineSystem] public ref partial struct Sys { public Span<Out> O; public ReadOnlySpan<Aux> A; }
public static class Go { static int _last; public static void Run(Out[] o, Aux[] a, TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.C = 0; var s = new Sys { O = o, A = a }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); } }
}
namespace Rv.CheckedApply2
{
using System; using Tl;
public static class H { public static int C; public static int Next() => ++C; }
public struct Out { public int V; public int N; public int Q; } public struct Aux { public float F; public int I; public uint U; }
public struct Clip { public int V; public int W; } public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) { r = t < 0.5f ? a : b; } }
[TimelineKind] public partial struct K { public static void Combine(ref int total, in int next) => total += next; public static void Apply(in int v, in Aux a, ref Out o) { o.V = checked(o.V + v); } }
[TimelineSystemMember(typeof(Sys))] public struct Ex : ITrack<Tr, Clip> { [Feeds(typeof(K))] public static int E(in Frame<Tr, Clip> f) => f.Clip.V; }
[TimelineSystem] public ref partial struct Sys { public Span<Out> O; public ReadOnlySpan<Aux> A; }
public static class Go { static int _last; public static void Run(Out[] o, Aux[] a, TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.C = 0; var s = new Sys { O = o, A = a }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); } }
}
namespace Rv.CheckedAdd
{
using System; using Tl;
public static class H { public static int C; public static int Next() => ++C; }
public struct Out { public int V; public int N; public int Q; } public struct Aux { public float F; public int I; public uint U; }
public struct Clip { public int V; public int W; } public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) { r = t < 0.5f ? a : b; } }
[TimelineKind(Mode = KindMode.Each)] public partial struct K { public static void Apply(in int v, in Aux a, ref Out o) { checked { o.V += v; } } }
[TimelineSystemMember(typeof(Sys))] public struct Ex : ITrack<Tr, Clip> { [Feeds(typeof(K))] public static int E(in Frame<Tr, Clip> f) => f.Clip.V; }
[TimelineSystem] public ref partial struct Sys { public Span<Out> O; public ReadOnlySpan<Aux> A; }
public static class Go { static int _last; public static void Run(Out[] o, Aux[] a, TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.C = 0; var s = new Sys { O = o, A = a }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); } }
}
namespace Rv { public static partial class Games { public static IEnumerable<Game> All => [new Game<Rv.OrderPulse.Out, Rv.OrderPulse.Aux>("OrderPulse", [typeof(Rv.OrderPulse.Clip)], typeof(Rv.OrderPulse.Tr), Rv.OrderPulse.Go.Run), new Game<Rv.OrderDeclared.Out, Rv.OrderDeclared.Aux>("OrderDeclared", [typeof(Rv.OrderDeclared.Clip)], typeof(Rv.OrderDeclared.Tr), Rv.OrderDeclared.Go.Run), new Game<Rv.OrderAssoc.Out, Rv.OrderAssoc.Aux>("OrderAssoc", [typeof(Rv.OrderAssoc.Clip)], typeof(Rv.OrderAssoc.Tr), Rv.OrderAssoc.Go.Run), new Game<Rv.OrderInferred.Out, Rv.OrderInferred.Aux>("OrderInferred", [typeof(Rv.OrderInferred.Clip)], typeof(Rv.OrderInferred.Tr), Rv.OrderInferred.Go.Run), new Game<Rv.OrderMax.Out, Rv.OrderMax.Aux>("OrderMax", [typeof(Rv.OrderMax.Clip)], typeof(Rv.OrderMax.Tr), Rv.OrderMax.Go.Run), new Game<Rv.OrderBothIdle.Out, Rv.OrderBothIdle.Aux>("OrderBothIdle", [typeof(Rv.OrderBothIdle.Clip)], typeof(Rv.OrderBothIdle.Tr), Rv.OrderBothIdle.Go.Run), new Game<Rv.OrderIdle.Out, Rv.OrderIdle.Aux>("OrderIdle", [typeof(Rv.OrderIdle.Clip)], typeof(Rv.OrderIdle.Tr), Rv.OrderIdle.Go.Run), new Game<Rv.OrderEachPulse.Out, Rv.OrderEachPulse.Aux>("OrderEachPulse", [typeof(Rv.OrderEachPulse.Clip)], typeof(Rv.OrderEachPulse.Tr), Rv.OrderEachPulse.Go.Run), new Game<Rv.CheckedStmt.Out, Rv.CheckedStmt.Aux>("CheckedStmt", [typeof(Rv.CheckedStmt.Clip)], typeof(Rv.CheckedStmt.Tr), Rv.CheckedStmt.Go.Run), new Game<Rv.CheckedExpr.Out, Rv.CheckedExpr.Aux>("CheckedExpr", [typeof(Rv.CheckedExpr.Clip)], typeof(Rv.CheckedExpr.Tr), Rv.CheckedExpr.Go.Run), new Game<Rv.CheckedApply.Out, Rv.CheckedApply.Aux>("CheckedApply", [typeof(Rv.CheckedApply.Clip)], typeof(Rv.CheckedApply.Tr), Rv.CheckedApply.Go.Run), new Game<Rv.CheckedApply2.Out, Rv.CheckedApply2.Aux>("CheckedApply2", [typeof(Rv.CheckedApply2.Clip)], typeof(Rv.CheckedApply2.Tr), Rv.CheckedApply2.Go.Run), new Game<Rv.CheckedAdd.Out, Rv.CheckedAdd.Aux>("CheckedAdd", [typeof(Rv.CheckedAdd.Clip)], typeof(Rv.CheckedAdd.Tr), Rv.CheckedAdd.Go.Run)]; } }
