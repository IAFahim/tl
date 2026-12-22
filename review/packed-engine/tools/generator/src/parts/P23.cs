#pragma warning disable
namespace Rv.Fused3_0
{
using System; using Tl;
public struct Pk { public float X; public int P; } public struct Ca { public int X; public float F; public int N; } public struct Cb { public float Y, Z; } public struct Aux { public float F; public int I; } public static class H { public static int Now; }
public struct Clip0 { public int I; public float F; } public struct Tr0 : IBlend<Clip0> { public float S; public void Blend(in Clip0 a, in Clip0 b, float t, out Clip0 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 0)] public struct K0orflag { public static void Combine(ref byte total, in byte next) { total |= next; } public static void Apply(in byte v, in Aux x, ref Ca a, ref Cb b) { a.N |= v; b.Z += v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex0 : ITrack<Tr0, Clip0> { [Feeds(typeof(K0orflag))] public static byte E(in Frame<Tr0, Clip0> f) => (byte)f.Clip.I;  }
[TimelineKind(Order = 1)] public struct K1max { public static void Combine(ref int total, in int next) { total = Math.Max(total, next); } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = Math.Max(a.X, v); }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex1 : ITrack<Tr0, Clip0> { [Feeds(typeof(K1max))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I;  }
[TimelineKind(Order = 2)] public struct K2pickgt { public static void Combine(ref Pk total, in Pk next) { if (next.P > total.P) total = next; } public static void Apply(in Pk v, in Aux x, ref Ca a, ref Cb b) { b.Z = b.Y - v.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex2 : ITrack<Tr0, Clip0> { [Feeds(typeof(K2pickgt))] public static Pk E(in Frame<Tr0, Clip0> f) => new Pk { X = f.Clip.F, P = f.Clip.I };  }
[TimelineKind(Order = 3, Accepts = KindEntries.Pulses, Mode = KindMode.Each)] public struct K3pulseach {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X -= v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex3 : ITrack<Tr0, Clip0> {  [Pulse(typeof(K3pulseach), On = ClipEvent.Start)] public static int P(in Frame<Tr0, Clip0> f) => f.Clip.I + 1; }
[TimelineKind(Order = 4)] public struct K4lane { public static void Combine(ref float total, in float next) { total = next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { b.Y = v * x.F + b.Z; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex4 : ITrack<Tr0, Clip0> { [Feeds(typeof(K4lane))] public static float E(in Frame<Tr0, Clip0> f) => f.Clip.F;  }
[TimelineKind(Order = 5)] public struct K5entity { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X - v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex5 : ITrack<Tr0, Clip0> { [Feeds(typeof(K5entity))] public static int E(in Frame<Tr0, Clip0> f, in Aux x) => f.Clip.I * x.I;  }
[TimelineKind(Order = 6)] public struct K6lane2 { public static void Combine(ref float total, in float next) { total += next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { b.Z = b.Y; b.Y = v; a.F -= b.Z; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex6 : ITrack<Tr0, Clip0> { [Feeds(typeof(K6lane2))] public static float E(in Frame<Tr0, Clip0> f) => f.Clip.F;  }
[TimelineKind(Order = 7)] public struct K7orflag { public static void Combine(ref byte total, in byte next) { total |= next; } public static void Apply(in byte v, in Aux x, ref Ca a, ref Cb b) { a.N |= v; b.Z += v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex7 : ITrack<Tr0, Clip0> { [Feeds(typeof(K7orflag))] public static byte E(in Frame<Tr0, Clip0> f) => (byte)f.Clip.I;  }
[TimelineKind(Order = 8)] public struct K8horner { public static void Combine(ref int total, in int next) { total = total * 2 + next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X * 3 + v; a.N++; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex8 : ITrack<Tr0, Clip0> { [Feeds(typeof(K8horner))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I;  }
[TimelineKind(Order = 9)] public struct K9lane { public static void Combine(ref float total, in float next) { total = next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { b.Y = v * x.F + b.Z; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex9 : ITrack<Tr0, Clip0> { [Feeds(typeof(K9lane))] public static float E(in Frame<Tr0, Clip0> f) => f.Clip.F;  }
[TimelineKind(Order = 10)] public struct K10setsum { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = v; a.N++; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex10 : ITrack<Tr0, Clip0> { [Feeds(typeof(K10setsum))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I;  }
[TimelineKind(Order = 11)] public struct K11entity { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X - v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex11 : ITrack<Tr0, Clip0> { [Feeds(typeof(K11entity))] public static int E(in Frame<Tr0, Clip0> f, in Aux x) => f.Clip.I * x.I;  }
[TimelineSystem] public ref partial struct Sys { public Span<Ca> A; public Span<Cb> B; public ReadOnlySpan<Aux> X; }
public struct Both { public Ca A; public Cb B; }
public sealed class Go() : Game("Fused3_0", [typeof(Clip0)], typeof(Tr0)) { Ca[] a = []; Cb[] b = []; Aux[] x = [];
 public override void Open(int n, int seed) { a = new Ca[n]; b = new Cb[n]; x = new Aux[n]; H.Now = 0; var r = new Random(seed); for (var i = 0; i < n; i++) { a[i] = new Ca { X = r.Next(9), F = r.Next(9) * 0.3f }; b[i].Y = i * 0.1f; x[i] = new Aux { F = r.Next(5) * 0.7f, I = r.Next(-3, 4) }; } }
 public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.Now++; var s = new Sys { A = a, B = b, X = x }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
 public override byte[] State() => [.. System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()), .. System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan())];
 public override string Show(int e) => Library.Text(a[e]) + " " + Library.Text(b[e]) + " | " + Library.Text(x[e]); }
}
namespace Rv.Fused3_1
{
using System; using Tl;
public struct Pk { public float X; public int P; } public struct Ca { public int X; public float F; public int N; } public struct Cb { public float Y, Z; } public struct Aux { public float F; public int I; } public static class H { public static int Now; }
public struct Clip0 { public int I; public float F; } public struct Tr0 : IBlend<Clip0> { public float S; public void Blend(in Clip0 a, in Clip0 b, float t, out Clip0 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 0)] public struct K0impure { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X ^= v; b.Z += a.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex0 : ITrack<Tr0, Clip0> { [Feeds(typeof(K0impure))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I + H.Now;  }
public struct Clip1 { public int I; public float F; } public struct Tr1 : IBlend<Clip1> { public float S; public void Blend(in Clip1 a, in Clip1 b, float t, out Clip1 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 1, Accepts = KindEntries.Pulses, Group = "G")] public struct K1groupedp { public static void Combine(ref int total, in int next) { total = total * 2 + next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X += v * 5; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex1 : ITrack<Tr1, Clip1> {  [Pulse(typeof(K1groupedp), On = ClipEvent.Start)] public static int P(in Frame<Tr1, Clip1> f) => f.Clip.I + 1; }
public struct Clip2 { public int I; public float F; } public struct Tr2 : IBlend<Clip2> { public float S; public void Blend(in Clip2 a, in Clip2 b, float t, out Clip2 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 2)] public struct K2entity { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X - v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex2 : ITrack<Tr2, Clip2> { [Feeds(typeof(K2entity))] public static int E(in Frame<Tr2, Clip2> f, in Aux x) => f.Clip.I * x.I;  }
public struct Clip3 { public int I; public float F; } public struct Tr3 : IBlend<Clip3> { public float S; public void Blend(in Clip3 a, in Clip3 b, float t, out Clip3 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 3)] public struct K3max { public static void Combine(ref int total, in int next) { total = Math.Max(total, next); } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = Math.Max(a.X, v); }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex3 : ITrack<Tr3, Clip3> { [Feeds(typeof(K3max))] public static int E(in Frame<Tr3, Clip3> f) => f.Clip.I;  }
public struct Clip4 { public int I; public float F; } public struct Tr4 : IBlend<Clip4> { public float S; public void Blend(in Clip4 a, in Clip4 b, float t, out Clip4 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 4)] public struct K4max { public static void Combine(ref int total, in int next) { total = Math.Max(total, next); } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = Math.Max(a.X, v); }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex4 : ITrack<Tr4, Clip4> { [Feeds(typeof(K4max))] public static int E(in Frame<Tr4, Clip4> f) => f.Clip.I;  }
public struct Clip5 { public int I; public float F; } public struct Tr5 : IBlend<Clip5> { public float S; public void Blend(in Clip5 a, in Clip5 b, float t, out Clip5 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 5)] public struct K5entity { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X - v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex5 : ITrack<Tr5, Clip5> { [Feeds(typeof(K5entity))] public static int E(in Frame<Tr5, Clip5> f, in Aux x) => f.Clip.I * x.I;  }
public struct Clip6 { public int I; public float F; } public struct Tr6 : IBlend<Clip6> { public float S; public void Blend(in Clip6 a, in Clip6 b, float t, out Clip6 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 6, Accepts = KindEntries.Pulses, Mode = KindMode.Each)] public struct K6pulseachh {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X * 3 - v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex6 : ITrack<Tr6, Clip6> {  [Pulse(typeof(K6pulseachh), On = ClipEvent.End)] public static int P(in Frame<Tr6, Clip6> f) => f.Clip.I + 1; }
public struct Clip7 { public int I; public float F; } public struct Tr7 : IBlend<Clip7> { public float S; public void Blend(in Clip7 a, in Clip7 b, float t, out Clip7 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 7)] public struct K7lane2 { public static void Combine(ref float total, in float next) { total += next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { b.Z = b.Y; b.Y = v; a.F -= b.Z; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex7 : ITrack<Tr7, Clip7> { [Feeds(typeof(K7lane2))] public static float E(in Frame<Tr7, Clip7> f) => f.Clip.F;  }
public struct Clip8 { public int I; public float F; } public struct Tr8 : IBlend<Clip8> { public float S; public void Blend(in Clip8 a, in Clip8 b, float t, out Clip8 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 8)] public struct K8pickgt { public static void Combine(ref Pk total, in Pk next) { if (next.P > total.P) total = next; } public static void Apply(in Pk v, in Aux x, ref Ca a, ref Cb b) { b.Z = b.Y - v.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex8 : ITrack<Tr8, Clip8> { [Feeds(typeof(K8pickgt))] public static Pk E(in Frame<Tr8, Clip8> f) => new Pk { X = f.Clip.F, P = f.Clip.I };  }
public struct Clip9 { public int I; public float F; } public struct Tr9 : IBlend<Clip9> { public float S; public void Blend(in Clip9 a, in Clip9 b, float t, out Clip9 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 9, Mode = KindMode.Each)] public struct K9eachh {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X * 2 + v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex9 : ITrack<Tr9, Clip9> { [Feeds(typeof(K9eachh))] public static int E(in Frame<Tr9, Clip9> f) => f.Clip.I;  }
public struct Clip10 { public int I; public float F; } public struct Tr10 : IBlend<Clip10> { public float S; public void Blend(in Clip10 a, in Clip10 b, float t, out Clip10 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 10)] public struct K10lane2 { public static void Combine(ref float total, in float next) { total += next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { b.Z = b.Y; b.Y = v; a.F -= b.Z; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex10 : ITrack<Tr10, Clip10> { [Feeds(typeof(K10lane2))] public static float E(in Frame<Tr10, Clip10> f) => f.Clip.F;  }
public struct Clip11 { public int I; public float F; } public struct Tr11 : IBlend<Clip11> { public float S; public void Blend(in Clip11 a, in Clip11 b, float t, out Clip11 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 11)] public struct K11pickgt { public static void Combine(ref Pk total, in Pk next) { if (next.P > total.P) total = next; } public static void Apply(in Pk v, in Aux x, ref Ca a, ref Cb b) { b.Z = b.Y - v.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex11 : ITrack<Tr11, Clip11> { [Feeds(typeof(K11pickgt))] public static Pk E(in Frame<Tr11, Clip11> f) => new Pk { X = f.Clip.F, P = f.Clip.I };  }
[TimelineSystem] public ref partial struct Sys { public Span<Ca> A; public Span<Cb> B; public ReadOnlySpan<Aux> X; }
public struct Both { public Ca A; public Cb B; }
public sealed class Go() : Game("Fused3_1", [typeof(Clip0), typeof(Clip1), typeof(Clip2), typeof(Clip3), typeof(Clip4), typeof(Clip5), typeof(Clip6), typeof(Clip7), typeof(Clip8), typeof(Clip9), typeof(Clip10), typeof(Clip11)], typeof(Tr0)) { Ca[] a = []; Cb[] b = []; Aux[] x = [];
 public override void Open(int n, int seed) { a = new Ca[n]; b = new Cb[n]; x = new Aux[n]; H.Now = 0; var r = new Random(seed); for (var i = 0; i < n; i++) { a[i] = new Ca { X = r.Next(9), F = r.Next(9) * 0.3f }; b[i].Y = i * 0.1f; x[i] = new Aux { F = r.Next(5) * 0.7f, I = r.Next(-3, 4) }; } }
 public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.Now++; var s = new Sys { A = a, B = b, X = x }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
 public override byte[] State() => [.. System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()), .. System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan())];
 public override string Show(int e) => Library.Text(a[e]) + " " + Library.Text(b[e]) + " | " + Library.Text(x[e]); }
}
namespace Rv.Fused3_2
{
using System; using Tl;
public struct Pk { public float X; public int P; } public struct Ca { public int X; public float F; public int N; } public struct Cb { public float Y, Z; } public struct Aux { public float F; public int I; } public static class H { public static int Now; }
public struct Clip0 { public int I; public float F; } public struct Tr0 : IBlend<Clip0> { public float S; public void Blend(in Clip0 a, in Clip0 b, float t, out Clip0 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 0, Accepts = KindEntries.Pulses, Mode = KindMode.Each)] public struct K0pulseachh {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X * 3 - v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex0 : ITrack<Tr0, Clip0> {  [Pulse(typeof(K0pulseachh), On = ClipEvent.End)] public static int P(in Frame<Tr0, Clip0> f) => f.Clip.I + 1; }
public struct Clip1 { public int I; public float F; } public struct Tr1 : IBlend<Clip1> { public float S; public void Blend(in Clip1 a, in Clip1 b, float t, out Clip1 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 1)] public struct K1setsum { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = v; a.N++; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex1 : ITrack<Tr1, Clip1> { [Feeds(typeof(K1setsum))] public static int E(in Frame<Tr1, Clip1> f) => f.Clip.I;  }
public struct Clip2 { public int I; public float F; } public struct Tr2 : IBlend<Clip2> { public float S; public void Blend(in Clip2 a, in Clip2 b, float t, out Clip2 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 2, Accepts = KindEntries.Both, Group = "G")] public struct K2grouped { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X += v * 7; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex2 : ITrack<Tr2, Clip2> { [Feeds(typeof(K2grouped))] public static int E(in Frame<Tr2, Clip2> f) => f.Clip.I; [Pulse(typeof(K2grouped), On = ClipEvent.Start)] public static int P(in Frame<Tr2, Clip2> f) => f.Clip.I + 1; }
public struct Clip3 { public int I; public float F; } public struct Tr3 : IBlend<Clip3> { public float S; public void Blend(in Clip3 a, in Clip3 b, float t, out Clip3 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 3)] public struct K3horner { public static void Combine(ref int total, in int next) { total = total * 2 + next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X * 3 + v; a.N++; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex3 : ITrack<Tr3, Clip3> { [Feeds(typeof(K3horner))] public static int E(in Frame<Tr3, Clip3> f) => f.Clip.I;  }
public struct Clip4 { public int I; public float F; } public struct Tr4 : IBlend<Clip4> { public float S; public void Blend(in Clip4 a, in Clip4 b, float t, out Clip4 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 4)] public struct K4fsum { public static void Combine(ref float total, in float next) { total += next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = a.F * 0.5f + v * b.Y; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex4 : ITrack<Tr4, Clip4> { [Feeds(typeof(K4fsum))] public static float E(in Frame<Tr4, Clip4> f) => f.Clip.F;  }
public struct Clip5 { public int I; public float F; } public struct Tr5 : IBlend<Clip5> { public float S; public void Blend(in Clip5 a, in Clip5 b, float t, out Clip5 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 5)] public struct K5orflag { public static void Combine(ref byte total, in byte next) { total |= next; } public static void Apply(in byte v, in Aux x, ref Ca a, ref Cb b) { a.N |= v; b.Z += v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex5 : ITrack<Tr5, Clip5> { [Feeds(typeof(K5orflag))] public static byte E(in Frame<Tr5, Clip5> f) => (byte)f.Clip.I;  }
public struct Clip6 { public int I; public float F; } public struct Tr6 : IBlend<Clip6> { public float S; public void Blend(in Clip6 a, in Clip6 b, float t, out Clip6 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 6, Mode = KindMode.Each)] public struct K6eachadd {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X += v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex6 : ITrack<Tr6, Clip6> { [Feeds(typeof(K6eachadd))] public static int E(in Frame<Tr6, Clip6> f) => f.Clip.I * f.Direction;  }
public struct Clip7 { public int I; public float F; } public struct Tr7 : IBlend<Clip7> { public float S; public void Blend(in Clip7 a, in Clip7 b, float t, out Clip7 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 7, Accepts = KindEntries.Both)] public struct K7bothodd { public static void Combine(ref int total, in int next) { total = total * 2 + next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { b.Y = b.Y * 0.5f + v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex7 : ITrack<Tr7, Clip7> { [Feeds(typeof(K7bothodd))] public static int E(in Frame<Tr7, Clip7> f) => f.Clip.I; [Pulse(typeof(K7bothodd), On = ClipEvent.Start)] public static int P(in Frame<Tr7, Clip7> f) => f.Clip.I + 1; }
public struct Clip8 { public int I; public float F; } public struct Tr8 : IBlend<Clip8> { public float S; public void Blend(in Clip8 a, in Clip8 b, float t, out Clip8 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 8)] public struct K8setsum { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = v; a.N++; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex8 : ITrack<Tr8, Clip8> { [Feeds(typeof(K8setsum))] public static int E(in Frame<Tr8, Clip8> f) => f.Clip.I;  }
public struct Clip9 { public int I; public float F; } public struct Tr9 : IBlend<Clip9> { public float S; public void Blend(in Clip9 a, in Clip9 b, float t, out Clip9 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 9, Accepts = KindEntries.Both)] public struct K9both { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { b.Y -= v * a.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex9 : ITrack<Tr9, Clip9> { [Feeds(typeof(K9both))] public static int E(in Frame<Tr9, Clip9> f) => f.Clip.I; [Pulse(typeof(K9both), On = ClipEvent.Start)] public static int P(in Frame<Tr9, Clip9> f) => f.Clip.I + 1; [Pulse(typeof(K9both), On = ClipEvent.End)] public static int Q(in Frame<Tr9, Clip9> f) => f.Clip.I + 2; }
public struct Clip10 { public int I; public float F; } public struct Tr10 : IBlend<Clip10> { public float S; public void Blend(in Clip10 a, in Clip10 b, float t, out Clip10 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 10)] public struct K10entity { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X - v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex10 : ITrack<Tr10, Clip10> { [Feeds(typeof(K10entity))] public static int E(in Frame<Tr10, Clip10> f, in Aux x) => f.Clip.I * x.I;  }
public struct Clip11 { public int I; public float F; } public struct Tr11 : IBlend<Clip11> { public float S; public void Blend(in Clip11 a, in Clip11 b, float t, out Clip11 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 11)] public struct K11lane { public static void Combine(ref float total, in float next) { total = next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { b.Y = v * x.F + b.Z; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex11 : ITrack<Tr11, Clip11> { [Feeds(typeof(K11lane))] public static float E(in Frame<Tr11, Clip11> f) => f.Clip.F;  }
public struct Clip12 { public int I; public float F; } public struct Tr12 : IBlend<Clip12> { public float S; public void Blend(in Clip12 a, in Clip12 b, float t, out Clip12 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 12, Accepts = KindEntries.Pulses, Mode = KindMode.Each)] public struct K12pulseachh {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X * 3 - v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex12 : ITrack<Tr12, Clip12> {  [Pulse(typeof(K12pulseachh), On = ClipEvent.End)] public static int P(in Frame<Tr12, Clip12> f) => f.Clip.I + 1; }
public struct Clip13 { public int I; public float F; } public struct Tr13 : IBlend<Clip13> { public float S; public void Blend(in Clip13 a, in Clip13 b, float t, out Clip13 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 13, Accepts = KindEntries.Pulses, Group = "G")] public struct K13groupedp { public static void Combine(ref int total, in int next) { total = total * 2 + next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X += v * 5; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex13 : ITrack<Tr13, Clip13> {  [Pulse(typeof(K13groupedp), On = ClipEvent.Start)] public static int P(in Frame<Tr13, Clip13> f) => f.Clip.I + 1; }
public struct Clip14 { public int I; public float F; } public struct Tr14 : IBlend<Clip14> { public float S; public void Blend(in Clip14 a, in Clip14 b, float t, out Clip14 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 14)] public struct K14idle { public static void Combine(ref float total, in float next) { total = next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = v + a.X; } public static void Idle(ref Ca a) { a.F *= 0.5f; a.N--; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex14 : ITrack<Tr14, Clip14> { [Feeds(typeof(K14idle))] public static float E(in Frame<Tr14, Clip14> f) => f.Clip.F;  }
[TimelineSystem] public ref partial struct Sys { public Span<Ca> A; public Span<Cb> B; public ReadOnlySpan<Aux> X; }
public struct Both { public Ca A; public Cb B; }
public sealed class Go() : Game("Fused3_2", [typeof(Clip0), typeof(Clip1), typeof(Clip2), typeof(Clip3), typeof(Clip4), typeof(Clip5), typeof(Clip6), typeof(Clip7), typeof(Clip8), typeof(Clip9), typeof(Clip10), typeof(Clip11), typeof(Clip12), typeof(Clip13), typeof(Clip14)], typeof(Tr0)) { Ca[] a = []; Cb[] b = []; Aux[] x = [];
 public override void Open(int n, int seed) { a = new Ca[n]; b = new Cb[n]; x = new Aux[n]; H.Now = 0; var r = new Random(seed); for (var i = 0; i < n; i++) { a[i] = new Ca { X = r.Next(9), F = r.Next(9) * 0.3f }; b[i].Y = i * 0.1f; x[i] = new Aux { F = r.Next(5) * 0.7f, I = r.Next(-3, 4) }; } }
 public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.Now++; var s = new Sys { A = a, B = b, X = x }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
 public override byte[] State() => [.. System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()), .. System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan())];
 public override string Show(int e) => Library.Text(a[e]) + " " + Library.Text(b[e]) + " | " + Library.Text(x[e]); }
}
namespace Rv.Fused3_3
{
using System; using Tl;
public struct Pk { public float X; public int P; } public struct Ca { public int X; public float F; public int N; } public struct Cb { public float Y, Z; } public struct Aux { public float F; public int I; } public static class H { public static int Now; }
public struct Clip0 { public int I; public float F; } public struct Tr0 : IBlend<Clip0> { public float S; public void Blend(in Clip0 a, in Clip0 b, float t, out Clip0 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 0, Accepts = KindEntries.Both)] public struct K0idlesum { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.N += v; b.Y = a.F; } public static void Idle(ref Ca a, ref Cb b) { b.Y += a.X; a.N ^= 5; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex0 : ITrack<Tr0, Clip0> { [Feeds(typeof(K0idlesum))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I;  }
public struct Clip1 { public int I; public float F; } public struct Tr1 : IBlend<Clip1> { public float S; public void Blend(in Clip1 a, in Clip1 b, float t, out Clip1 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 1)] public struct K1pickgt { public static void Combine(ref Pk total, in Pk next) { if (next.P > total.P) total = next; } public static void Apply(in Pk v, in Aux x, ref Ca a, ref Cb b) { b.Z = b.Y - v.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex1 : ITrack<Tr1, Clip1> { [Feeds(typeof(K1pickgt))] public static Pk E(in Frame<Tr1, Clip1> f) => new Pk { X = f.Clip.F, P = f.Clip.I };  }
public struct Clip2 { public int I; public float F; } public struct Tr2 : IBlend<Clip2> { public float S; public void Blend(in Clip2 a, in Clip2 b, float t, out Clip2 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 2, Accepts = KindEntries.Pulses, Mode = KindMode.Each)] public struct K2pulseach {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X -= v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex2 : ITrack<Tr2, Clip2> {  [Pulse(typeof(K2pulseach), On = ClipEvent.Start)] public static int P(in Frame<Tr2, Clip2> f) => f.Clip.I + 1; }
public struct Clip3 { public int I; public float F; } public struct Tr3 : IBlend<Clip3> { public float S; public void Blend(in Clip3 a, in Clip3 b, float t, out Clip3 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 3)] public struct K3pick { public static void Combine(ref Pk total, in Pk next) { if (next.P >= total.P) total = next; } public static void Apply(in Pk v, in Aux x, ref Ca a, ref Cb b) { b.Y = a.X + v.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex3 : ITrack<Tr3, Clip3> { [Feeds(typeof(K3pick))] public static Pk E(in Frame<Tr3, Clip3> f) => new Pk { X = f.Clip.F, P = f.Clip.I };  }
public struct Clip4 { public int I; public float F; } public struct Tr4 : IBlend<Clip4> { public float S; public void Blend(in Clip4 a, in Clip4 b, float t, out Clip4 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 4, Mode = KindMode.Each)] public struct K4eachadd {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X += v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex4 : ITrack<Tr4, Clip4> { [Feeds(typeof(K4eachadd))] public static int E(in Frame<Tr4, Clip4> f) => f.Clip.I * f.Direction;  }
public struct Clip5 { public int I; public float F; } public struct Tr5 : IBlend<Clip5> { public float S; public void Blend(in Clip5 a, in Clip5 b, float t, out Clip5 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 5)] public struct K5pickgt { public static void Combine(ref Pk total, in Pk next) { if (next.P > total.P) total = next; } public static void Apply(in Pk v, in Aux x, ref Ca a, ref Cb b) { b.Z = b.Y - v.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex5 : ITrack<Tr5, Clip5> { [Feeds(typeof(K5pickgt))] public static Pk E(in Frame<Tr5, Clip5> f) => new Pk { X = f.Clip.F, P = f.Clip.I };  }
public struct Clip6 { public int I; public float F; } public struct Tr6 : IBlend<Clip6> { public float S; public void Blend(in Clip6 a, in Clip6 b, float t, out Clip6 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 6)] public struct K6entity { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X - v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex6 : ITrack<Tr6, Clip6> { [Feeds(typeof(K6entity))] public static int E(in Frame<Tr6, Clip6> f, in Aux x) => f.Clip.I * x.I;  }
public struct Clip7 { public int I; public float F; } public struct Tr7 : IBlend<Clip7> { public float S; public void Blend(in Clip7 a, in Clip7 b, float t, out Clip7 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 7)] public struct K7impure { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X ^= v; b.Z += a.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex7 : ITrack<Tr7, Clip7> { [Feeds(typeof(K7impure))] public static int E(in Frame<Tr7, Clip7> f) => f.Clip.I + H.Now;  }
public struct Clip8 { public int I; public float F; } public struct Tr8 : IBlend<Clip8> { public float S; public void Blend(in Clip8 a, in Clip8 b, float t, out Clip8 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 8, Accepts = KindEntries.Both)] public struct K8both { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { b.Y -= v * a.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex8 : ITrack<Tr8, Clip8> { [Feeds(typeof(K8both))] public static int E(in Frame<Tr8, Clip8> f) => f.Clip.I; [Pulse(typeof(K8both), On = ClipEvent.Start)] public static int P(in Frame<Tr8, Clip8> f) => f.Clip.I + 1; [Pulse(typeof(K8both), On = ClipEvent.End)] public static int Q(in Frame<Tr8, Clip8> f) => f.Clip.I + 2; }
public struct Clip9 { public int I; public float F; } public struct Tr9 : IBlend<Clip9> { public float S; public void Blend(in Clip9 a, in Clip9 b, float t, out Clip9 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 9, Accepts = KindEntries.Both, Group = "G")] public struct K9grouped { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X += v * 7; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex9 : ITrack<Tr9, Clip9> { [Feeds(typeof(K9grouped))] public static int E(in Frame<Tr9, Clip9> f) => f.Clip.I; [Pulse(typeof(K9grouped), On = ClipEvent.Start)] public static int P(in Frame<Tr9, Clip9> f) => f.Clip.I + 1; }
public struct Clip10 { public int I; public float F; } public struct Tr10 : IBlend<Clip10> { public float S; public void Blend(in Clip10 a, in Clip10 b, float t, out Clip10 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 10)] public struct K10idle { public static void Combine(ref float total, in float next) { total = next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = v + a.X; } public static void Idle(ref Ca a) { a.F *= 0.5f; a.N--; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex10 : ITrack<Tr10, Clip10> { [Feeds(typeof(K10idle))] public static float E(in Frame<Tr10, Clip10> f) => f.Clip.F;  }
public struct Clip11 { public int I; public float F; } public struct Tr11 : IBlend<Clip11> { public float S; public void Blend(in Clip11 a, in Clip11 b, float t, out Clip11 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 11)] public struct K11lane2 { public static void Combine(ref float total, in float next) { total += next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { b.Z = b.Y; b.Y = v; a.F -= b.Z; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex11 : ITrack<Tr11, Clip11> { [Feeds(typeof(K11lane2))] public static float E(in Frame<Tr11, Clip11> f) => f.Clip.F;  }
public struct Clip12 { public int I; public float F; } public struct Tr12 : IBlend<Clip12> { public float S; public void Blend(in Clip12 a, in Clip12 b, float t, out Clip12 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 12, Accepts = KindEntries.Both)] public struct K12bothodd { public static void Combine(ref int total, in int next) { total = total * 2 + next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { b.Y = b.Y * 0.5f + v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex12 : ITrack<Tr12, Clip12> { [Feeds(typeof(K12bothodd))] public static int E(in Frame<Tr12, Clip12> f) => f.Clip.I; [Pulse(typeof(K12bothodd), On = ClipEvent.Start)] public static int P(in Frame<Tr12, Clip12> f) => f.Clip.I + 1; }
public struct Clip13 { public int I; public float F; } public struct Tr13 : IBlend<Clip13> { public float S; public void Blend(in Clip13 a, in Clip13 b, float t, out Clip13 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 13)] public struct K13idle { public static void Combine(ref float total, in float next) { total = next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = v + a.X; } public static void Idle(ref Ca a) { a.F *= 0.5f; a.N--; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex13 : ITrack<Tr13, Clip13> { [Feeds(typeof(K13idle))] public static float E(in Frame<Tr13, Clip13> f) => f.Clip.F;  }
public struct Clip14 { public int I; public float F; } public struct Tr14 : IBlend<Clip14> { public float S; public void Blend(in Clip14 a, in Clip14 b, float t, out Clip14 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 14, Mode = KindMode.Each)] public struct K14entityeach {  public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = a.F * 0.5f + v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex14 : ITrack<Tr14, Clip14> { [Feeds(typeof(K14entityeach))] public static float E(in Frame<Tr14, Clip14> f, in Aux x) => f.Clip.F * x.F;  }
[TimelineSystem] public ref partial struct Sys { public Span<Ca> A; public Span<Cb> B; public ReadOnlySpan<Aux> X; }
public struct Both { public Ca A; public Cb B; }
public sealed class Go() : Game("Fused3_3", [typeof(Clip0), typeof(Clip1), typeof(Clip2), typeof(Clip3), typeof(Clip4), typeof(Clip5), typeof(Clip6), typeof(Clip7), typeof(Clip8), typeof(Clip9), typeof(Clip10), typeof(Clip11), typeof(Clip12), typeof(Clip13), typeof(Clip14)], typeof(Tr0)) { Ca[] a = []; Cb[] b = []; Aux[] x = [];
 public override void Open(int n, int seed) { a = new Ca[n]; b = new Cb[n]; x = new Aux[n]; H.Now = 0; var r = new Random(seed); for (var i = 0; i < n; i++) { a[i] = new Ca { X = r.Next(9), F = r.Next(9) * 0.3f }; b[i].Y = i * 0.1f; x[i] = new Aux { F = r.Next(5) * 0.7f, I = r.Next(-3, 4) }; } }
 public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.Now++; var s = new Sys { A = a, B = b, X = x }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
 public override byte[] State() => [.. System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()), .. System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan())];
 public override string Show(int e) => Library.Text(a[e]) + " " + Library.Text(b[e]) + " | " + Library.Text(x[e]); }
}
namespace Rv.Fused3_4
{
using System; using Tl;
public struct Pk { public float X; public int P; } public struct Ca { public int X; public float F; public int N; } public struct Cb { public float Y, Z; } public struct Aux { public float F; public int I; } public static class H { public static int Now; }
public struct Clip0 { public int I; public float F; } public struct Tr0 : IBlend<Clip0> { public float S; public void Blend(in Clip0 a, in Clip0 b, float t, out Clip0 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 0, Accepts = KindEntries.Pulses, Mode = KindMode.Each)] public struct K0pulseach {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X -= v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex0 : ITrack<Tr0, Clip0> {  [Pulse(typeof(K0pulseach), On = ClipEvent.Start)] public static int P(in Frame<Tr0, Clip0> f) => f.Clip.I + 1; }
public struct Clip1 { public int I; public float F; } public struct Tr1 : IBlend<Clip1> { public float S; public void Blend(in Clip1 a, in Clip1 b, float t, out Clip1 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 1)] public struct K1max { public static void Combine(ref int total, in int next) { total = Math.Max(total, next); } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = Math.Max(a.X, v); }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex1 : ITrack<Tr1, Clip1> { [Feeds(typeof(K1max))] public static int E(in Frame<Tr1, Clip1> f) => f.Clip.I;  }
public struct Clip2 { public int I; public float F; } public struct Tr2 : IBlend<Clip2> { public float S; public void Blend(in Clip2 a, in Clip2 b, float t, out Clip2 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 2)] public struct K2orflag { public static void Combine(ref byte total, in byte next) { total |= next; } public static void Apply(in byte v, in Aux x, ref Ca a, ref Cb b) { a.N |= v; b.Z += v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex2 : ITrack<Tr2, Clip2> { [Feeds(typeof(K2orflag))] public static byte E(in Frame<Tr2, Clip2> f) => (byte)f.Clip.I;  }
public struct Clip3 { public int I; public float F; } public struct Tr3 : IBlend<Clip3> { public float S; public void Blend(in Clip3 a, in Clip3 b, float t, out Clip3 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 3)] public struct K3idle { public static void Combine(ref float total, in float next) { total = next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = v + a.X; } public static void Idle(ref Ca a) { a.F *= 0.5f; a.N--; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex3 : ITrack<Tr3, Clip3> { [Feeds(typeof(K3idle))] public static float E(in Frame<Tr3, Clip3> f) => f.Clip.F;  }
public struct Clip4 { public int I; public float F; } public struct Tr4 : IBlend<Clip4> { public float S; public void Blend(in Clip4 a, in Clip4 b, float t, out Clip4 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 4)] public struct K4orflag { public static void Combine(ref byte total, in byte next) { total |= next; } public static void Apply(in byte v, in Aux x, ref Ca a, ref Cb b) { a.N |= v; b.Z += v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex4 : ITrack<Tr4, Clip4> { [Feeds(typeof(K4orflag))] public static byte E(in Frame<Tr4, Clip4> f) => (byte)f.Clip.I;  }
public struct Clip5 { public int I; public float F; } public struct Tr5 : IBlend<Clip5> { public float S; public void Blend(in Clip5 a, in Clip5 b, float t, out Clip5 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 5, Mode = KindMode.Each)] public struct K5eachh {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X * 2 + v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex5 : ITrack<Tr5, Clip5> { [Feeds(typeof(K5eachh))] public static int E(in Frame<Tr5, Clip5> f) => f.Clip.I;  }
public struct Clip6 { public int I; public float F; } public struct Tr6 : IBlend<Clip6> { public float S; public void Blend(in Clip6 a, in Clip6 b, float t, out Clip6 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 6, Accepts = KindEntries.Pulses)] public struct K6pulses { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X -= v; b.Z = b.Z * 0.5f + a.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex6 : ITrack<Tr6, Clip6> {  [Pulse(typeof(K6pulses), On = ClipEvent.Start)] public static int P(in Frame<Tr6, Clip6> f) => f.Clip.I + 1; }
public struct Clip7 { public int I; public float F; } public struct Tr7 : IBlend<Clip7> { public float S; public void Blend(in Clip7 a, in Clip7 b, float t, out Clip7 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 7, Accepts = KindEntries.Both, Group = "G")] public struct K7grouped { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X += v * 7; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex7 : ITrack<Tr7, Clip7> { [Feeds(typeof(K7grouped))] public static int E(in Frame<Tr7, Clip7> f) => f.Clip.I; [Pulse(typeof(K7grouped), On = ClipEvent.Start)] public static int P(in Frame<Tr7, Clip7> f) => f.Clip.I + 1; }
public struct Clip8 { public int I; public float F; } public struct Tr8 : IBlend<Clip8> { public float S; public void Blend(in Clip8 a, in Clip8 b, float t, out Clip8 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 8)] public struct K8setsum { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = v; a.N++; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex8 : ITrack<Tr8, Clip8> { [Feeds(typeof(K8setsum))] public static int E(in Frame<Tr8, Clip8> f) => f.Clip.I;  }
public struct Clip9 { public int I; public float F; } public struct Tr9 : IBlend<Clip9> { public float S; public void Blend(in Clip9 a, in Clip9 b, float t, out Clip9 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 9, Accepts = KindEntries.Both)] public struct K9both { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { b.Y -= v * a.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex9 : ITrack<Tr9, Clip9> { [Feeds(typeof(K9both))] public static int E(in Frame<Tr9, Clip9> f) => f.Clip.I; [Pulse(typeof(K9both), On = ClipEvent.Start)] public static int P(in Frame<Tr9, Clip9> f) => f.Clip.I + 1; [Pulse(typeof(K9both), On = ClipEvent.End)] public static int Q(in Frame<Tr9, Clip9> f) => f.Clip.I + 2; }
public struct Clip10 { public int I; public float F; } public struct Tr10 : IBlend<Clip10> { public float S; public void Blend(in Clip10 a, in Clip10 b, float t, out Clip10 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 10)] public struct K10lane { public static void Combine(ref float total, in float next) { total = next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { b.Y = v * x.F + b.Z; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex10 : ITrack<Tr10, Clip10> { [Feeds(typeof(K10lane))] public static float E(in Frame<Tr10, Clip10> f) => f.Clip.F;  }
public struct Clip11 { public int I; public float F; } public struct Tr11 : IBlend<Clip11> { public float S; public void Blend(in Clip11 a, in Clip11 b, float t, out Clip11 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 11, Accepts = KindEntries.Both, Group = "G")] public struct K11grouped { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X += v * 7; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex11 : ITrack<Tr11, Clip11> { [Feeds(typeof(K11grouped))] public static int E(in Frame<Tr11, Clip11> f) => f.Clip.I; [Pulse(typeof(K11grouped), On = ClipEvent.Start)] public static int P(in Frame<Tr11, Clip11> f) => f.Clip.I + 1; }
public struct Clip12 { public int I; public float F; } public struct Tr12 : IBlend<Clip12> { public float S; public void Blend(in Clip12 a, in Clip12 b, float t, out Clip12 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 12, Accepts = KindEntries.Pulses, Group = "G")] public struct K12groupedp { public static void Combine(ref int total, in int next) { total = total * 2 + next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X += v * 5; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex12 : ITrack<Tr12, Clip12> {  [Pulse(typeof(K12groupedp), On = ClipEvent.Start)] public static int P(in Frame<Tr12, Clip12> f) => f.Clip.I + 1; }
public struct Clip13 { public int I; public float F; } public struct Tr13 : IBlend<Clip13> { public float S; public void Blend(in Clip13 a, in Clip13 b, float t, out Clip13 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 13)] public struct K13fsum { public static void Combine(ref float total, in float next) { total += next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = a.F * 0.5f + v * b.Y; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex13 : ITrack<Tr13, Clip13> { [Feeds(typeof(K13fsum))] public static float E(in Frame<Tr13, Clip13> f) => f.Clip.F;  }
public struct Clip14 { public int I; public float F; } public struct Tr14 : IBlend<Clip14> { public float S; public void Blend(in Clip14 a, in Clip14 b, float t, out Clip14 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 14, Accepts = KindEntries.Pulses, Group = "G")] public struct K14groupedp { public static void Combine(ref int total, in int next) { total = total * 2 + next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X += v * 5; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex14 : ITrack<Tr14, Clip14> {  [Pulse(typeof(K14groupedp), On = ClipEvent.Start)] public static int P(in Frame<Tr14, Clip14> f) => f.Clip.I + 1; }
[TimelineSystem] public ref partial struct Sys { public Span<Ca> A; public Span<Cb> B; public ReadOnlySpan<Aux> X; }
public struct Both { public Ca A; public Cb B; }
public sealed class Go() : Game("Fused3_4", [typeof(Clip0), typeof(Clip1), typeof(Clip2), typeof(Clip3), typeof(Clip4), typeof(Clip5), typeof(Clip6), typeof(Clip7), typeof(Clip8), typeof(Clip9), typeof(Clip10), typeof(Clip11), typeof(Clip12), typeof(Clip13), typeof(Clip14)], typeof(Tr0)) { Ca[] a = []; Cb[] b = []; Aux[] x = [];
 public override void Open(int n, int seed) { a = new Ca[n]; b = new Cb[n]; x = new Aux[n]; H.Now = 0; var r = new Random(seed); for (var i = 0; i < n; i++) { a[i] = new Ca { X = r.Next(9), F = r.Next(9) * 0.3f }; b[i].Y = i * 0.1f; x[i] = new Aux { F = r.Next(5) * 0.7f, I = r.Next(-3, 4) }; } }
 public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.Now++; var s = new Sys { A = a, B = b, X = x }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
 public override byte[] State() => [.. System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()), .. System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan())];
 public override string Show(int e) => Library.Text(a[e]) + " " + Library.Text(b[e]) + " | " + Library.Text(x[e]); }
}
namespace Rv.Fused3_5
{
using System; using Tl;
public struct Pk { public float X; public int P; } public struct Ca { public int X; public float F; public int N; } public struct Cb { public float Y, Z; } public struct Aux { public float F; public int I; } public static class H { public static int Now; }
public struct Clip0 { public int I; public float F; } public struct Tr0 : IBlend<Clip0> { public float S; public void Blend(in Clip0 a, in Clip0 b, float t, out Clip0 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 0)] public struct K0orflag { public static void Combine(ref byte total, in byte next) { total |= next; } public static void Apply(in byte v, in Aux x, ref Ca a, ref Cb b) { a.N |= v; b.Z += v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex0 : ITrack<Tr0, Clip0> { [Feeds(typeof(K0orflag))] public static byte E(in Frame<Tr0, Clip0> f) => (byte)f.Clip.I;  }
[TimelineKind(Order = 1)] public struct K1orflag { public static void Combine(ref byte total, in byte next) { total |= next; } public static void Apply(in byte v, in Aux x, ref Ca a, ref Cb b) { a.N |= v; b.Z += v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex1 : ITrack<Tr0, Clip0> { [Feeds(typeof(K1orflag))] public static byte E(in Frame<Tr0, Clip0> f) => (byte)f.Clip.I;  }
[TimelineKind(Order = 2)] public struct K2pick { public static void Combine(ref Pk total, in Pk next) { if (next.P >= total.P) total = next; } public static void Apply(in Pk v, in Aux x, ref Ca a, ref Cb b) { b.Y = a.X + v.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex2 : ITrack<Tr0, Clip0> { [Feeds(typeof(K2pick))] public static Pk E(in Frame<Tr0, Clip0> f) => new Pk { X = f.Clip.F, P = f.Clip.I };  }
[TimelineKind(Order = 3, Accepts = KindEntries.Pulses, Group = "G")] public struct K3groupedp { public static void Combine(ref int total, in int next) { total = total * 2 + next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X += v * 5; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex3 : ITrack<Tr0, Clip0> {  [Pulse(typeof(K3groupedp), On = ClipEvent.Start)] public static int P(in Frame<Tr0, Clip0> f) => f.Clip.I + 1; }
[TimelineKind(Order = 4)] public struct K4lane2 { public static void Combine(ref float total, in float next) { total += next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { b.Z = b.Y; b.Y = v; a.F -= b.Z; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex4 : ITrack<Tr0, Clip0> { [Feeds(typeof(K4lane2))] public static float E(in Frame<Tr0, Clip0> f) => f.Clip.F;  }
[TimelineKind(Order = 5)] public struct K5impure { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X ^= v; b.Z += a.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex5 : ITrack<Tr0, Clip0> { [Feeds(typeof(K5impure))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I + H.Now;  }
[TimelineKind(Order = 6)] public struct K6lane2 { public static void Combine(ref float total, in float next) { total += next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { b.Z = b.Y; b.Y = v; a.F -= b.Z; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex6 : ITrack<Tr0, Clip0> { [Feeds(typeof(K6lane2))] public static float E(in Frame<Tr0, Clip0> f) => f.Clip.F;  }
[TimelineKind(Order = 7)] public struct K7orflag { public static void Combine(ref byte total, in byte next) { total |= next; } public static void Apply(in byte v, in Aux x, ref Ca a, ref Cb b) { a.N |= v; b.Z += v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex7 : ITrack<Tr0, Clip0> { [Feeds(typeof(K7orflag))] public static byte E(in Frame<Tr0, Clip0> f) => (byte)f.Clip.I;  }
[TimelineKind(Order = 8, Accepts = KindEntries.Both)] public struct K8both { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { b.Y -= v * a.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex8 : ITrack<Tr0, Clip0> { [Feeds(typeof(K8both))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I; [Pulse(typeof(K8both), On = ClipEvent.Start)] public static int P(in Frame<Tr0, Clip0> f) => f.Clip.I + 1; [Pulse(typeof(K8both), On = ClipEvent.End)] public static int Q(in Frame<Tr0, Clip0> f) => f.Clip.I + 2; }
[TimelineKind(Order = 9, Accepts = KindEntries.Both)] public struct K9bothodd { public static void Combine(ref int total, in int next) { total = total * 2 + next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { b.Y = b.Y * 0.5f + v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex9 : ITrack<Tr0, Clip0> { [Feeds(typeof(K9bothodd))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I; [Pulse(typeof(K9bothodd), On = ClipEvent.Start)] public static int P(in Frame<Tr0, Clip0> f) => f.Clip.I + 1; }
[TimelineKind(Order = 10)] public struct K10pick { public static void Combine(ref Pk total, in Pk next) { if (next.P >= total.P) total = next; } public static void Apply(in Pk v, in Aux x, ref Ca a, ref Cb b) { b.Y = a.X + v.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex10 : ITrack<Tr0, Clip0> { [Feeds(typeof(K10pick))] public static Pk E(in Frame<Tr0, Clip0> f) => new Pk { X = f.Clip.F, P = f.Clip.I };  }
[TimelineKind(Order = 11)] public struct K11horner { public static void Combine(ref int total, in int next) { total = total * 2 + next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X * 3 + v; a.N++; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex11 : ITrack<Tr0, Clip0> { [Feeds(typeof(K11horner))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I;  }
[TimelineKind(Order = 12)] public struct K12entity { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X - v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex12 : ITrack<Tr0, Clip0> { [Feeds(typeof(K12entity))] public static int E(in Frame<Tr0, Clip0> f, in Aux x) => f.Clip.I * x.I;  }
[TimelineKind(Order = 13)] public struct K13lane2 { public static void Combine(ref float total, in float next) { total += next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { b.Z = b.Y; b.Y = v; a.F -= b.Z; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex13 : ITrack<Tr0, Clip0> { [Feeds(typeof(K13lane2))] public static float E(in Frame<Tr0, Clip0> f) => f.Clip.F;  }
[TimelineKind(Order = 14)] public struct K14entity { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X - v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex14 : ITrack<Tr0, Clip0> { [Feeds(typeof(K14entity))] public static int E(in Frame<Tr0, Clip0> f, in Aux x) => f.Clip.I * x.I;  }
[TimelineSystem] public ref partial struct Sys { public Span<Ca> A; public Span<Cb> B; public ReadOnlySpan<Aux> X; }
public struct Both { public Ca A; public Cb B; }
public sealed class Go() : Game("Fused3_5", [typeof(Clip0)], typeof(Tr0)) { Ca[] a = []; Cb[] b = []; Aux[] x = [];
 public override void Open(int n, int seed) { a = new Ca[n]; b = new Cb[n]; x = new Aux[n]; H.Now = 0; var r = new Random(seed); for (var i = 0; i < n; i++) { a[i] = new Ca { X = r.Next(9), F = r.Next(9) * 0.3f }; b[i].Y = i * 0.1f; x[i] = new Aux { F = r.Next(5) * 0.7f, I = r.Next(-3, 4) }; } }
 public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.Now++; var s = new Sys { A = a, B = b, X = x }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
 public override byte[] State() => [.. System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()), .. System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan())];
 public override string Show(int e) => Library.Text(a[e]) + " " + Library.Text(b[e]) + " | " + Library.Text(x[e]); }
}
namespace Rv.Fused3_6
{
using System; using Tl;
public struct Pk { public float X; public int P; } public struct Ca { public int X; public float F; public int N; } public struct Cb { public float Y, Z; } public struct Aux { public float F; public int I; } public static class H { public static int Now; }
public struct Clip0 { public int I; public float F; } public struct Tr0 : IBlend<Clip0> { public float S; public void Blend(in Clip0 a, in Clip0 b, float t, out Clip0 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 0)] public struct K0idle { public static void Combine(ref float total, in float next) { total = next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = v + a.X; } public static void Idle(ref Ca a) { a.F *= 0.5f; a.N--; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex0 : ITrack<Tr0, Clip0> { [Feeds(typeof(K0idle))] public static float E(in Frame<Tr0, Clip0> f) => f.Clip.F;  }
public struct Clip1 { public int I; public float F; } public struct Tr1 : IBlend<Clip1> { public float S; public void Blend(in Clip1 a, in Clip1 b, float t, out Clip1 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 1)] public struct K1pickgt { public static void Combine(ref Pk total, in Pk next) { if (next.P > total.P) total = next; } public static void Apply(in Pk v, in Aux x, ref Ca a, ref Cb b) { b.Z = b.Y - v.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex1 : ITrack<Tr1, Clip1> { [Feeds(typeof(K1pickgt))] public static Pk E(in Frame<Tr1, Clip1> f) => new Pk { X = f.Clip.F, P = f.Clip.I };  }
public struct Clip2 { public int I; public float F; } public struct Tr2 : IBlend<Clip2> { public float S; public void Blend(in Clip2 a, in Clip2 b, float t, out Clip2 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 2)] public struct K2setsum { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = v; a.N++; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex2 : ITrack<Tr2, Clip2> { [Feeds(typeof(K2setsum))] public static int E(in Frame<Tr2, Clip2> f) => f.Clip.I;  }
public struct Clip3 { public int I; public float F; } public struct Tr3 : IBlend<Clip3> { public float S; public void Blend(in Clip3 a, in Clip3 b, float t, out Clip3 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 3, Accepts = KindEntries.Both)] public struct K3bothodd { public static void Combine(ref int total, in int next) { total = total * 2 + next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { b.Y = b.Y * 0.5f + v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex3 : ITrack<Tr3, Clip3> { [Feeds(typeof(K3bothodd))] public static int E(in Frame<Tr3, Clip3> f) => f.Clip.I; [Pulse(typeof(K3bothodd), On = ClipEvent.Start)] public static int P(in Frame<Tr3, Clip3> f) => f.Clip.I + 1; }
public struct Clip4 { public int I; public float F; } public struct Tr4 : IBlend<Clip4> { public float S; public void Blend(in Clip4 a, in Clip4 b, float t, out Clip4 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 4)] public struct K4idle { public static void Combine(ref float total, in float next) { total = next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = v + a.X; } public static void Idle(ref Ca a) { a.F *= 0.5f; a.N--; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex4 : ITrack<Tr4, Clip4> { [Feeds(typeof(K4idle))] public static float E(in Frame<Tr4, Clip4> f) => f.Clip.F;  }
public struct Clip5 { public int I; public float F; } public struct Tr5 : IBlend<Clip5> { public float S; public void Blend(in Clip5 a, in Clip5 b, float t, out Clip5 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 5)] public struct K5idle { public static void Combine(ref float total, in float next) { total = next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = v + a.X; } public static void Idle(ref Ca a) { a.F *= 0.5f; a.N--; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex5 : ITrack<Tr5, Clip5> { [Feeds(typeof(K5idle))] public static float E(in Frame<Tr5, Clip5> f) => f.Clip.F;  }
public struct Clip6 { public int I; public float F; } public struct Tr6 : IBlend<Clip6> { public float S; public void Blend(in Clip6 a, in Clip6 b, float t, out Clip6 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 6)] public struct K6pick { public static void Combine(ref Pk total, in Pk next) { if (next.P >= total.P) total = next; } public static void Apply(in Pk v, in Aux x, ref Ca a, ref Cb b) { b.Y = a.X + v.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex6 : ITrack<Tr6, Clip6> { [Feeds(typeof(K6pick))] public static Pk E(in Frame<Tr6, Clip6> f) => new Pk { X = f.Clip.F, P = f.Clip.I };  }
public struct Clip7 { public int I; public float F; } public struct Tr7 : IBlend<Clip7> { public float S; public void Blend(in Clip7 a, in Clip7 b, float t, out Clip7 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 7, Mode = KindMode.Each)] public struct K7eachadd {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X += v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex7 : ITrack<Tr7, Clip7> { [Feeds(typeof(K7eachadd))] public static int E(in Frame<Tr7, Clip7> f) => f.Clip.I * f.Direction;  }
public struct Clip8 { public int I; public float F; } public struct Tr8 : IBlend<Clip8> { public float S; public void Blend(in Clip8 a, in Clip8 b, float t, out Clip8 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 8)] public struct K8lane { public static void Combine(ref float total, in float next) { total = next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { b.Y = v * x.F + b.Z; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex8 : ITrack<Tr8, Clip8> { [Feeds(typeof(K8lane))] public static float E(in Frame<Tr8, Clip8> f) => f.Clip.F;  }
public struct Clip9 { public int I; public float F; } public struct Tr9 : IBlend<Clip9> { public float S; public void Blend(in Clip9 a, in Clip9 b, float t, out Clip9 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 9)] public struct K9lane { public static void Combine(ref float total, in float next) { total = next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { b.Y = v * x.F + b.Z; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex9 : ITrack<Tr9, Clip9> { [Feeds(typeof(K9lane))] public static float E(in Frame<Tr9, Clip9> f) => f.Clip.F;  }
public struct Clip10 { public int I; public float F; } public struct Tr10 : IBlend<Clip10> { public float S; public void Blend(in Clip10 a, in Clip10 b, float t, out Clip10 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 10, Mode = KindMode.Each)] public struct K10eachadd {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X += v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex10 : ITrack<Tr10, Clip10> { [Feeds(typeof(K10eachadd))] public static int E(in Frame<Tr10, Clip10> f) => f.Clip.I * f.Direction;  }
[TimelineSystem] public ref partial struct Sys { public Span<Ca> A; public Span<Cb> B; public ReadOnlySpan<Aux> X; }
public struct Both { public Ca A; public Cb B; }
public sealed class Go() : Game("Fused3_6", [typeof(Clip0), typeof(Clip1), typeof(Clip2), typeof(Clip3), typeof(Clip4), typeof(Clip5), typeof(Clip6), typeof(Clip7), typeof(Clip8), typeof(Clip9), typeof(Clip10)], typeof(Tr0)) { Ca[] a = []; Cb[] b = []; Aux[] x = [];
 public override void Open(int n, int seed) { a = new Ca[n]; b = new Cb[n]; x = new Aux[n]; H.Now = 0; var r = new Random(seed); for (var i = 0; i < n; i++) { a[i] = new Ca { X = r.Next(9), F = r.Next(9) * 0.3f }; b[i].Y = i * 0.1f; x[i] = new Aux { F = r.Next(5) * 0.7f, I = r.Next(-3, 4) }; } }
 public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.Now++; var s = new Sys { A = a, B = b, X = x }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
 public override byte[] State() => [.. System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()), .. System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan())];
 public override string Show(int e) => Library.Text(a[e]) + " " + Library.Text(b[e]) + " | " + Library.Text(x[e]); }
}
namespace Rv.Fused3_7
{
using System; using Tl;
public struct Pk { public float X; public int P; } public struct Ca { public int X; public float F; public int N; } public struct Cb { public float Y, Z; } public struct Aux { public float F; public int I; } public static class H { public static int Now; }
public struct Clip0 { public int I; public float F; } public struct Tr0 : IBlend<Clip0> { public float S; public void Blend(in Clip0 a, in Clip0 b, float t, out Clip0 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 0, Accepts = KindEntries.Pulses)] public struct K0pulses { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X -= v; b.Z = b.Z * 0.5f + a.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex0 : ITrack<Tr0, Clip0> {  [Pulse(typeof(K0pulses), On = ClipEvent.Start)] public static int P(in Frame<Tr0, Clip0> f) => f.Clip.I + 1; }
[TimelineKind(Order = 1)] public struct K1max { public static void Combine(ref int total, in int next) { total = Math.Max(total, next); } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = Math.Max(a.X, v); }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex1 : ITrack<Tr0, Clip0> { [Feeds(typeof(K1max))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I;  }
[TimelineKind(Order = 2, Accepts = KindEntries.Both)] public struct K2both { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { b.Y -= v * a.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex2 : ITrack<Tr0, Clip0> { [Feeds(typeof(K2both))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I; [Pulse(typeof(K2both), On = ClipEvent.Start)] public static int P(in Frame<Tr0, Clip0> f) => f.Clip.I + 1; [Pulse(typeof(K2both), On = ClipEvent.End)] public static int Q(in Frame<Tr0, Clip0> f) => f.Clip.I + 2; }
[TimelineKind(Order = 3, Mode = KindMode.Each)] public struct K3entityeach {  public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = a.F * 0.5f + v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex3 : ITrack<Tr0, Clip0> { [Feeds(typeof(K3entityeach))] public static float E(in Frame<Tr0, Clip0> f, in Aux x) => f.Clip.F * x.F;  }
[TimelineKind(Order = 4, Mode = KindMode.Each)] public struct K4eachh {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X * 2 + v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex4 : ITrack<Tr0, Clip0> { [Feeds(typeof(K4eachh))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I;  }
[TimelineKind(Order = 5, Mode = KindMode.Each)] public struct K5eachadd {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X += v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex5 : ITrack<Tr0, Clip0> { [Feeds(typeof(K5eachadd))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I * f.Direction;  }
[TimelineKind(Order = 6, Accepts = KindEntries.Both)] public struct K6bothodd { public static void Combine(ref int total, in int next) { total = total * 2 + next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { b.Y = b.Y * 0.5f + v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex6 : ITrack<Tr0, Clip0> { [Feeds(typeof(K6bothodd))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I; [Pulse(typeof(K6bothodd), On = ClipEvent.Start)] public static int P(in Frame<Tr0, Clip0> f) => f.Clip.I + 1; }
[TimelineKind(Order = 7)] public struct K7setsum { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = v; a.N++; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex7 : ITrack<Tr0, Clip0> { [Feeds(typeof(K7setsum))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I;  }
[TimelineKind(Order = 8)] public struct K8horner { public static void Combine(ref int total, in int next) { total = total * 2 + next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X * 3 + v; a.N++; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex8 : ITrack<Tr0, Clip0> { [Feeds(typeof(K8horner))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I;  }
[TimelineKind(Order = 9)] public struct K9pick { public static void Combine(ref Pk total, in Pk next) { if (next.P >= total.P) total = next; } public static void Apply(in Pk v, in Aux x, ref Ca a, ref Cb b) { b.Y = a.X + v.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex9 : ITrack<Tr0, Clip0> { [Feeds(typeof(K9pick))] public static Pk E(in Frame<Tr0, Clip0> f) => new Pk { X = f.Clip.F, P = f.Clip.I };  }
[TimelineKind(Order = 10)] public struct K10lane { public static void Combine(ref float total, in float next) { total = next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { b.Y = v * x.F + b.Z; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex10 : ITrack<Tr0, Clip0> { [Feeds(typeof(K10lane))] public static float E(in Frame<Tr0, Clip0> f) => f.Clip.F;  }
[TimelineKind(Order = 11)] public struct K11max { public static void Combine(ref int total, in int next) { total = Math.Max(total, next); } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = Math.Max(a.X, v); }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex11 : ITrack<Tr0, Clip0> { [Feeds(typeof(K11max))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I;  }
[TimelineKind(Order = 12, Mode = KindMode.Each)] public struct K12eachadd {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X += v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex12 : ITrack<Tr0, Clip0> { [Feeds(typeof(K12eachadd))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I * f.Direction;  }
[TimelineKind(Order = 13)] public struct K13impure { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X ^= v; b.Z += a.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex13 : ITrack<Tr0, Clip0> { [Feeds(typeof(K13impure))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I + H.Now;  }
[TimelineKind(Order = 14)] public struct K14idle { public static void Combine(ref float total, in float next) { total = next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = v + a.X; } public static void Idle(ref Ca a) { a.F *= 0.5f; a.N--; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex14 : ITrack<Tr0, Clip0> { [Feeds(typeof(K14idle))] public static float E(in Frame<Tr0, Clip0> f) => f.Clip.F;  }
[TimelineSystem] public ref partial struct Sys { public Span<Ca> A; public Span<Cb> B; public ReadOnlySpan<Aux> X; }
public struct Both { public Ca A; public Cb B; }
public sealed class Go() : Game("Fused3_7", [typeof(Clip0)], typeof(Tr0)) { Ca[] a = []; Cb[] b = []; Aux[] x = [];
 public override void Open(int n, int seed) { a = new Ca[n]; b = new Cb[n]; x = new Aux[n]; H.Now = 0; var r = new Random(seed); for (var i = 0; i < n; i++) { a[i] = new Ca { X = r.Next(9), F = r.Next(9) * 0.3f }; b[i].Y = i * 0.1f; x[i] = new Aux { F = r.Next(5) * 0.7f, I = r.Next(-3, 4) }; } }
 public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.Now++; var s = new Sys { A = a, B = b, X = x }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
 public override byte[] State() => [.. System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()), .. System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan())];
 public override string Show(int e) => Library.Text(a[e]) + " " + Library.Text(b[e]) + " | " + Library.Text(x[e]); }
}
namespace Rv { public static partial class Games { public static IEnumerable<Game> All => [new Rv.Fused3_0.Go(), new Rv.Fused3_1.Go(), new Rv.Fused3_2.Go(), new Rv.Fused3_3.Go(), new Rv.Fused3_4.Go(), new Rv.Fused3_5.Go(), new Rv.Fused3_6.Go(), new Rv.Fused3_7.Go()]; } }
