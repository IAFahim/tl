#pragma warning disable
namespace Rv.Fused1_0
{
using System; using Tl;
public struct Pk { public float X; public int P; } public struct Ca { public int X; public float F; public int N; } public struct Cb { public float Y, Z; } public struct Aux { public float F; public int I; } public static class H { public static int Now; }
public struct Clip0 { public int I; public float F; } public struct Tr0 : IBlend<Clip0> { public float S; public void Blend(in Clip0 a, in Clip0 b, float t, out Clip0 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 0)] public struct K0orflag { public static void Combine(ref byte total, in byte next) { total |= next; } public static void Apply(in byte v, in Aux x, ref Ca a, ref Cb b) { a.N |= v; b.Z += v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex0 : ITrack<Tr0, Clip0> { [Feeds(typeof(K0orflag))] public static byte E(in Frame<Tr0, Clip0> f) => (byte)f.Clip.I;  }
public struct Clip1 { public int I; public float F; } public struct Tr1 : IBlend<Clip1> { public float S; public void Blend(in Clip1 a, in Clip1 b, float t, out Clip1 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 1)] public struct K1horner { public static void Combine(ref int total, in int next) { total = total * 2 + next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X * 3 + v; a.N++; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex1 : ITrack<Tr1, Clip1> { [Feeds(typeof(K1horner))] public static int E(in Frame<Tr1, Clip1> f) => f.Clip.I;  }
public struct Clip2 { public int I; public float F; } public struct Tr2 : IBlend<Clip2> { public float S; public void Blend(in Clip2 a, in Clip2 b, float t, out Clip2 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 2, Accepts = KindEntries.Both)] public struct K2both { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { b.Y -= v * a.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex2 : ITrack<Tr2, Clip2> { [Feeds(typeof(K2both))] public static int E(in Frame<Tr2, Clip2> f) => f.Clip.I; [Pulse(typeof(K2both), On = ClipEvent.Start)] public static int P(in Frame<Tr2, Clip2> f) => f.Clip.I + 1; [Pulse(typeof(K2both), On = ClipEvent.End)] public static int Q(in Frame<Tr2, Clip2> f) => f.Clip.I + 2; }
public struct Clip3 { public int I; public float F; } public struct Tr3 : IBlend<Clip3> { public float S; public void Blend(in Clip3 a, in Clip3 b, float t, out Clip3 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 3)] public struct K3pick { public static void Combine(ref Pk total, in Pk next) { if (next.P >= total.P) total = next; } public static void Apply(in Pk v, in Aux x, ref Ca a, ref Cb b) { b.Y = a.X + v.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex3 : ITrack<Tr3, Clip3> { [Feeds(typeof(K3pick))] public static Pk E(in Frame<Tr3, Clip3> f) => new Pk { X = f.Clip.F, P = f.Clip.I };  }
[TimelineSystem] public ref partial struct Sys { public Span<Ca> A; public Span<Cb> B; public ReadOnlySpan<Aux> X; }
public struct Both { public Ca A; public Cb B; }
public sealed class Go() : Game("Fused1_0", [typeof(Clip0), typeof(Clip1), typeof(Clip2), typeof(Clip3)], typeof(Tr0)) { Ca[] a = []; Cb[] b = []; Aux[] x = [];
 public override void Open(int n, int seed) { a = new Ca[n]; b = new Cb[n]; x = new Aux[n]; H.Now = 0; var r = new Random(seed); for (var i = 0; i < n; i++) { a[i] = new Ca { X = r.Next(9), F = r.Next(9) * 0.3f }; b[i].Y = i * 0.1f; x[i] = new Aux { F = r.Next(5) * 0.7f, I = r.Next(-3, 4) }; } }
 public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.Now++; var s = new Sys { A = a, B = b, X = x }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
 public override byte[] State() => [.. System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()), .. System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan())];
 public override string Show(int e) => Library.Text(a[e]) + " " + Library.Text(b[e]) + " | " + Library.Text(x[e]); }
}
namespace Rv.Fused1_1
{
using System; using Tl;
public struct Pk { public float X; public int P; } public struct Ca { public int X; public float F; public int N; } public struct Cb { public float Y, Z; } public struct Aux { public float F; public int I; } public static class H { public static int Now; }
public struct Clip0 { public int I; public float F; } public struct Tr0 : IBlend<Clip0> { public float S; public void Blend(in Clip0 a, in Clip0 b, float t, out Clip0 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 0)] public struct K0entity { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X - v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex0 : ITrack<Tr0, Clip0> { [Feeds(typeof(K0entity))] public static int E(in Frame<Tr0, Clip0> f, in Aux x) => f.Clip.I * x.I;  }
[TimelineKind(Order = 1)] public struct K1lane2 { public static void Combine(ref float total, in float next) { total += next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { b.Z = b.Y; b.Y = v; a.F -= b.Z; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex1 : ITrack<Tr0, Clip0> { [Feeds(typeof(K1lane2))] public static float E(in Frame<Tr0, Clip0> f) => f.Clip.F;  }
[TimelineKind(Order = 2, Accepts = KindEntries.Pulses, Mode = KindMode.Each)] public struct K2pulseachh {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X * 3 - v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex2 : ITrack<Tr0, Clip0> {  [Pulse(typeof(K2pulseachh), On = ClipEvent.End)] public static int P(in Frame<Tr0, Clip0> f) => f.Clip.I + 1; }
[TimelineKind(Order = 3)] public struct K3impure { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X ^= v; b.Z += a.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex3 : ITrack<Tr0, Clip0> { [Feeds(typeof(K3impure))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I + H.Now;  }
[TimelineKind(Order = 4)] public struct K4pick { public static void Combine(ref Pk total, in Pk next) { if (next.P >= total.P) total = next; } public static void Apply(in Pk v, in Aux x, ref Ca a, ref Cb b) { b.Y = a.X + v.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex4 : ITrack<Tr0, Clip0> { [Feeds(typeof(K4pick))] public static Pk E(in Frame<Tr0, Clip0> f) => new Pk { X = f.Clip.F, P = f.Clip.I };  }
[TimelineKind(Order = 5)] public struct K5entity { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X - v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex5 : ITrack<Tr0, Clip0> { [Feeds(typeof(K5entity))] public static int E(in Frame<Tr0, Clip0> f, in Aux x) => f.Clip.I * x.I;  }
[TimelineSystem] public ref partial struct Sys { public Span<Ca> A; public Span<Cb> B; public ReadOnlySpan<Aux> X; }
public struct Both { public Ca A; public Cb B; }
public sealed class Go() : Game("Fused1_1", [typeof(Clip0)], typeof(Tr0)) { Ca[] a = []; Cb[] b = []; Aux[] x = [];
 public override void Open(int n, int seed) { a = new Ca[n]; b = new Cb[n]; x = new Aux[n]; H.Now = 0; var r = new Random(seed); for (var i = 0; i < n; i++) { a[i] = new Ca { X = r.Next(9), F = r.Next(9) * 0.3f }; b[i].Y = i * 0.1f; x[i] = new Aux { F = r.Next(5) * 0.7f, I = r.Next(-3, 4) }; } }
 public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.Now++; var s = new Sys { A = a, B = b, X = x }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
 public override byte[] State() => [.. System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()), .. System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan())];
 public override string Show(int e) => Library.Text(a[e]) + " " + Library.Text(b[e]) + " | " + Library.Text(x[e]); }
}
namespace Rv.Fused1_2
{
using System; using Tl;
public struct Pk { public float X; public int P; } public struct Ca { public int X; public float F; public int N; } public struct Cb { public float Y, Z; } public struct Aux { public float F; public int I; } public static class H { public static int Now; }
public struct Clip0 { public int I; public float F; } public struct Tr0 : IBlend<Clip0> { public float S; public void Blend(in Clip0 a, in Clip0 b, float t, out Clip0 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 0, Accepts = KindEntries.Pulses, Mode = KindMode.Each)] public struct K0pulseachh {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X * 3 - v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex0 : ITrack<Tr0, Clip0> {  [Pulse(typeof(K0pulseachh), On = ClipEvent.End)] public static int P(in Frame<Tr0, Clip0> f) => f.Clip.I + 1; }
public struct Clip1 { public int I; public float F; } public struct Tr1 : IBlend<Clip1> { public float S; public void Blend(in Clip1 a, in Clip1 b, float t, out Clip1 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 1)] public struct K1idle { public static void Combine(ref float total, in float next) { total = next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = v + a.X; } public static void Idle(ref Ca a) { a.F *= 0.5f; a.N--; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex1 : ITrack<Tr1, Clip1> { [Feeds(typeof(K1idle))] public static float E(in Frame<Tr1, Clip1> f) => f.Clip.F;  }
public struct Clip2 { public int I; public float F; } public struct Tr2 : IBlend<Clip2> { public float S; public void Blend(in Clip2 a, in Clip2 b, float t, out Clip2 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 2)] public struct K2lane { public static void Combine(ref float total, in float next) { total = next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { b.Y = v * x.F + b.Z; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex2 : ITrack<Tr2, Clip2> { [Feeds(typeof(K2lane))] public static float E(in Frame<Tr2, Clip2> f) => f.Clip.F;  }
public struct Clip3 { public int I; public float F; } public struct Tr3 : IBlend<Clip3> { public float S; public void Blend(in Clip3 a, in Clip3 b, float t, out Clip3 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 3)] public struct K3setsum { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = v; a.N++; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex3 : ITrack<Tr3, Clip3> { [Feeds(typeof(K3setsum))] public static int E(in Frame<Tr3, Clip3> f) => f.Clip.I;  }
public struct Clip4 { public int I; public float F; } public struct Tr4 : IBlend<Clip4> { public float S; public void Blend(in Clip4 a, in Clip4 b, float t, out Clip4 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 4, Accepts = KindEntries.Pulses, Group = "G")] public struct K4groupedp { public static void Combine(ref int total, in int next) { total = total * 2 + next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X += v * 5; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex4 : ITrack<Tr4, Clip4> {  [Pulse(typeof(K4groupedp), On = ClipEvent.Start)] public static int P(in Frame<Tr4, Clip4> f) => f.Clip.I + 1; }
public struct Clip5 { public int I; public float F; } public struct Tr5 : IBlend<Clip5> { public float S; public void Blend(in Clip5 a, in Clip5 b, float t, out Clip5 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 5, Accepts = KindEntries.Both)] public struct K5idlesum { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.N += v; b.Y = a.F; } public static void Idle(ref Ca a, ref Cb b) { b.Y += a.X; a.N ^= 5; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex5 : ITrack<Tr5, Clip5> { [Feeds(typeof(K5idlesum))] public static int E(in Frame<Tr5, Clip5> f) => f.Clip.I;  }
public struct Clip6 { public int I; public float F; } public struct Tr6 : IBlend<Clip6> { public float S; public void Blend(in Clip6 a, in Clip6 b, float t, out Clip6 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 6, Accepts = KindEntries.Both)] public struct K6both { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { b.Y -= v * a.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex6 : ITrack<Tr6, Clip6> { [Feeds(typeof(K6both))] public static int E(in Frame<Tr6, Clip6> f) => f.Clip.I; [Pulse(typeof(K6both), On = ClipEvent.Start)] public static int P(in Frame<Tr6, Clip6> f) => f.Clip.I + 1; [Pulse(typeof(K6both), On = ClipEvent.End)] public static int Q(in Frame<Tr6, Clip6> f) => f.Clip.I + 2; }
public struct Clip7 { public int I; public float F; } public struct Tr7 : IBlend<Clip7> { public float S; public void Blend(in Clip7 a, in Clip7 b, float t, out Clip7 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 7, Mode = KindMode.Each)] public struct K7eachh {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X * 2 + v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex7 : ITrack<Tr7, Clip7> { [Feeds(typeof(K7eachh))] public static int E(in Frame<Tr7, Clip7> f) => f.Clip.I;  }
public struct Clip8 { public int I; public float F; } public struct Tr8 : IBlend<Clip8> { public float S; public void Blend(in Clip8 a, in Clip8 b, float t, out Clip8 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 8)] public struct K8orflag { public static void Combine(ref byte total, in byte next) { total |= next; } public static void Apply(in byte v, in Aux x, ref Ca a, ref Cb b) { a.N |= v; b.Z += v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex8 : ITrack<Tr8, Clip8> { [Feeds(typeof(K8orflag))] public static byte E(in Frame<Tr8, Clip8> f) => (byte)f.Clip.I;  }
[TimelineSystem] public ref partial struct Sys { public Span<Ca> A; public Span<Cb> B; public ReadOnlySpan<Aux> X; }
public struct Both { public Ca A; public Cb B; }
public sealed class Go() : Game("Fused1_2", [typeof(Clip0), typeof(Clip1), typeof(Clip2), typeof(Clip3), typeof(Clip4), typeof(Clip5), typeof(Clip6), typeof(Clip7), typeof(Clip8)], typeof(Tr0)) { Ca[] a = []; Cb[] b = []; Aux[] x = [];
 public override void Open(int n, int seed) { a = new Ca[n]; b = new Cb[n]; x = new Aux[n]; H.Now = 0; var r = new Random(seed); for (var i = 0; i < n; i++) { a[i] = new Ca { X = r.Next(9), F = r.Next(9) * 0.3f }; b[i].Y = i * 0.1f; x[i] = new Aux { F = r.Next(5) * 0.7f, I = r.Next(-3, 4) }; } }
 public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.Now++; var s = new Sys { A = a, B = b, X = x }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
 public override byte[] State() => [.. System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()), .. System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan())];
 public override string Show(int e) => Library.Text(a[e]) + " " + Library.Text(b[e]) + " | " + Library.Text(x[e]); }
}
namespace Rv.Fused1_3
{
using System; using Tl;
public struct Pk { public float X; public int P; } public struct Ca { public int X; public float F; public int N; } public struct Cb { public float Y, Z; } public struct Aux { public float F; public int I; } public static class H { public static int Now; }
public struct Clip0 { public int I; public float F; } public struct Tr0 : IBlend<Clip0> { public float S; public void Blend(in Clip0 a, in Clip0 b, float t, out Clip0 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 0)] public struct K0setsum { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = v; a.N++; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex0 : ITrack<Tr0, Clip0> { [Feeds(typeof(K0setsum))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I;  }
[TimelineKind(Order = 1)] public struct K1setsum { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = v; a.N++; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex1 : ITrack<Tr0, Clip0> { [Feeds(typeof(K1setsum))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I;  }
[TimelineKind(Order = 2)] public struct K2setsum { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = v; a.N++; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex2 : ITrack<Tr0, Clip0> { [Feeds(typeof(K2setsum))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I;  }
[TimelineKind(Order = 3)] public struct K3lane2 { public static void Combine(ref float total, in float next) { total += next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { b.Z = b.Y; b.Y = v; a.F -= b.Z; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex3 : ITrack<Tr0, Clip0> { [Feeds(typeof(K3lane2))] public static float E(in Frame<Tr0, Clip0> f) => f.Clip.F;  }
[TimelineKind(Order = 4)] public struct K4max { public static void Combine(ref int total, in int next) { total = Math.Max(total, next); } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = Math.Max(a.X, v); }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex4 : ITrack<Tr0, Clip0> { [Feeds(typeof(K4max))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I;  }
[TimelineSystem] public ref partial struct Sys { public Span<Ca> A; public Span<Cb> B; public ReadOnlySpan<Aux> X; }
public struct Both { public Ca A; public Cb B; }
public sealed class Go() : Game("Fused1_3", [typeof(Clip0)], typeof(Tr0)) { Ca[] a = []; Cb[] b = []; Aux[] x = [];
 public override void Open(int n, int seed) { a = new Ca[n]; b = new Cb[n]; x = new Aux[n]; H.Now = 0; var r = new Random(seed); for (var i = 0; i < n; i++) { a[i] = new Ca { X = r.Next(9), F = r.Next(9) * 0.3f }; b[i].Y = i * 0.1f; x[i] = new Aux { F = r.Next(5) * 0.7f, I = r.Next(-3, 4) }; } }
 public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.Now++; var s = new Sys { A = a, B = b, X = x }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
 public override byte[] State() => [.. System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()), .. System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan())];
 public override string Show(int e) => Library.Text(a[e]) + " " + Library.Text(b[e]) + " | " + Library.Text(x[e]); }
}
namespace Rv.Fused1_4
{
using System; using Tl;
public struct Pk { public float X; public int P; } public struct Ca { public int X; public float F; public int N; } public struct Cb { public float Y, Z; } public struct Aux { public float F; public int I; } public static class H { public static int Now; }
public struct Clip0 { public int I; public float F; } public struct Tr0 : IBlend<Clip0> { public float S; public void Blend(in Clip0 a, in Clip0 b, float t, out Clip0 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 0, Accepts = KindEntries.Both, Group = "G")] public struct K0grouped { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X += v * 7; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex0 : ITrack<Tr0, Clip0> { [Feeds(typeof(K0grouped))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I; [Pulse(typeof(K0grouped), On = ClipEvent.Start)] public static int P(in Frame<Tr0, Clip0> f) => f.Clip.I + 1; }
public struct Clip1 { public int I; public float F; } public struct Tr1 : IBlend<Clip1> { public float S; public void Blend(in Clip1 a, in Clip1 b, float t, out Clip1 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 1)] public struct K1impure { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X ^= v; b.Z += a.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex1 : ITrack<Tr1, Clip1> { [Feeds(typeof(K1impure))] public static int E(in Frame<Tr1, Clip1> f) => f.Clip.I + H.Now;  }
public struct Clip2 { public int I; public float F; } public struct Tr2 : IBlend<Clip2> { public float S; public void Blend(in Clip2 a, in Clip2 b, float t, out Clip2 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 2)] public struct K2idle { public static void Combine(ref float total, in float next) { total = next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = v + a.X; } public static void Idle(ref Ca a) { a.F *= 0.5f; a.N--; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex2 : ITrack<Tr2, Clip2> { [Feeds(typeof(K2idle))] public static float E(in Frame<Tr2, Clip2> f) => f.Clip.F;  }
public struct Clip3 { public int I; public float F; } public struct Tr3 : IBlend<Clip3> { public float S; public void Blend(in Clip3 a, in Clip3 b, float t, out Clip3 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 3)] public struct K3setsum { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = v; a.N++; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex3 : ITrack<Tr3, Clip3> { [Feeds(typeof(K3setsum))] public static int E(in Frame<Tr3, Clip3> f) => f.Clip.I;  }
public struct Clip4 { public int I; public float F; } public struct Tr4 : IBlend<Clip4> { public float S; public void Blend(in Clip4 a, in Clip4 b, float t, out Clip4 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 4, Mode = KindMode.Each)] public struct K4entityeach {  public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = a.F * 0.5f + v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex4 : ITrack<Tr4, Clip4> { [Feeds(typeof(K4entityeach))] public static float E(in Frame<Tr4, Clip4> f, in Aux x) => f.Clip.F * x.F;  }
public struct Clip5 { public int I; public float F; } public struct Tr5 : IBlend<Clip5> { public float S; public void Blend(in Clip5 a, in Clip5 b, float t, out Clip5 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 5, Mode = KindMode.Each)] public struct K5eachh {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X * 2 + v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex5 : ITrack<Tr5, Clip5> { [Feeds(typeof(K5eachh))] public static int E(in Frame<Tr5, Clip5> f) => f.Clip.I;  }
[TimelineSystem] public ref partial struct Sys { public Span<Ca> A; public Span<Cb> B; public ReadOnlySpan<Aux> X; }
public struct Both { public Ca A; public Cb B; }
public sealed class Go() : Game("Fused1_4", [typeof(Clip0), typeof(Clip1), typeof(Clip2), typeof(Clip3), typeof(Clip4), typeof(Clip5)], typeof(Tr0)) { Ca[] a = []; Cb[] b = []; Aux[] x = [];
 public override void Open(int n, int seed) { a = new Ca[n]; b = new Cb[n]; x = new Aux[n]; H.Now = 0; var r = new Random(seed); for (var i = 0; i < n; i++) { a[i] = new Ca { X = r.Next(9), F = r.Next(9) * 0.3f }; b[i].Y = i * 0.1f; x[i] = new Aux { F = r.Next(5) * 0.7f, I = r.Next(-3, 4) }; } }
 public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.Now++; var s = new Sys { A = a, B = b, X = x }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
 public override byte[] State() => [.. System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()), .. System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan())];
 public override string Show(int e) => Library.Text(a[e]) + " " + Library.Text(b[e]) + " | " + Library.Text(x[e]); }
}
namespace Rv.Fused1_5
{
using System; using Tl;
public struct Pk { public float X; public int P; } public struct Ca { public int X; public float F; public int N; } public struct Cb { public float Y, Z; } public struct Aux { public float F; public int I; } public static class H { public static int Now; }
public struct Clip0 { public int I; public float F; } public struct Tr0 : IBlend<Clip0> { public float S; public void Blend(in Clip0 a, in Clip0 b, float t, out Clip0 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 0)] public struct K0max { public static void Combine(ref int total, in int next) { total = Math.Max(total, next); } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = Math.Max(a.X, v); }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex0 : ITrack<Tr0, Clip0> { [Feeds(typeof(K0max))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I;  }
public struct Clip1 { public int I; public float F; } public struct Tr1 : IBlend<Clip1> { public float S; public void Blend(in Clip1 a, in Clip1 b, float t, out Clip1 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 1, Mode = KindMode.Each)] public struct K1eachh {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X * 2 + v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex1 : ITrack<Tr1, Clip1> { [Feeds(typeof(K1eachh))] public static int E(in Frame<Tr1, Clip1> f) => f.Clip.I;  }
public struct Clip2 { public int I; public float F; } public struct Tr2 : IBlend<Clip2> { public float S; public void Blend(in Clip2 a, in Clip2 b, float t, out Clip2 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 2, Accepts = KindEntries.Pulses, Mode = KindMode.Each)] public struct K2pulseach {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X -= v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex2 : ITrack<Tr2, Clip2> {  [Pulse(typeof(K2pulseach), On = ClipEvent.Start)] public static int P(in Frame<Tr2, Clip2> f) => f.Clip.I + 1; }
public struct Clip3 { public int I; public float F; } public struct Tr3 : IBlend<Clip3> { public float S; public void Blend(in Clip3 a, in Clip3 b, float t, out Clip3 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 3, Mode = KindMode.Each)] public struct K3eachh {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X * 2 + v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex3 : ITrack<Tr3, Clip3> { [Feeds(typeof(K3eachh))] public static int E(in Frame<Tr3, Clip3> f) => f.Clip.I;  }
public struct Clip4 { public int I; public float F; } public struct Tr4 : IBlend<Clip4> { public float S; public void Blend(in Clip4 a, in Clip4 b, float t, out Clip4 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 4, Accepts = KindEntries.Both, Group = "G")] public struct K4grouped { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X += v * 7; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex4 : ITrack<Tr4, Clip4> { [Feeds(typeof(K4grouped))] public static int E(in Frame<Tr4, Clip4> f) => f.Clip.I; [Pulse(typeof(K4grouped), On = ClipEvent.Start)] public static int P(in Frame<Tr4, Clip4> f) => f.Clip.I + 1; }
public struct Clip5 { public int I; public float F; } public struct Tr5 : IBlend<Clip5> { public float S; public void Blend(in Clip5 a, in Clip5 b, float t, out Clip5 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 5, Mode = KindMode.Each)] public struct K5eachh {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X * 2 + v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex5 : ITrack<Tr5, Clip5> { [Feeds(typeof(K5eachh))] public static int E(in Frame<Tr5, Clip5> f) => f.Clip.I;  }
[TimelineSystem] public ref partial struct Sys { public Span<Ca> A; public Span<Cb> B; public ReadOnlySpan<Aux> X; }
public struct Both { public Ca A; public Cb B; }
public sealed class Go() : Game("Fused1_5", [typeof(Clip0), typeof(Clip1), typeof(Clip2), typeof(Clip3), typeof(Clip4), typeof(Clip5)], typeof(Tr0)) { Ca[] a = []; Cb[] b = []; Aux[] x = [];
 public override void Open(int n, int seed) { a = new Ca[n]; b = new Cb[n]; x = new Aux[n]; H.Now = 0; var r = new Random(seed); for (var i = 0; i < n; i++) { a[i] = new Ca { X = r.Next(9), F = r.Next(9) * 0.3f }; b[i].Y = i * 0.1f; x[i] = new Aux { F = r.Next(5) * 0.7f, I = r.Next(-3, 4) }; } }
 public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.Now++; var s = new Sys { A = a, B = b, X = x }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
 public override byte[] State() => [.. System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()), .. System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan())];
 public override string Show(int e) => Library.Text(a[e]) + " " + Library.Text(b[e]) + " | " + Library.Text(x[e]); }
}
namespace Rv.Fused1_6
{
using System; using Tl;
public struct Pk { public float X; public int P; } public struct Ca { public int X; public float F; public int N; } public struct Cb { public float Y, Z; } public struct Aux { public float F; public int I; } public static class H { public static int Now; }
public struct Clip0 { public int I; public float F; } public struct Tr0 : IBlend<Clip0> { public float S; public void Blend(in Clip0 a, in Clip0 b, float t, out Clip0 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 0)] public struct K0setsum { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = v; a.N++; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex0 : ITrack<Tr0, Clip0> { [Feeds(typeof(K0setsum))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I;  }
[TimelineKind(Order = 1)] public struct K1idle { public static void Combine(ref float total, in float next) { total = next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = v + a.X; } public static void Idle(ref Ca a) { a.F *= 0.5f; a.N--; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex1 : ITrack<Tr0, Clip0> { [Feeds(typeof(K1idle))] public static float E(in Frame<Tr0, Clip0> f) => f.Clip.F;  }
[TimelineKind(Order = 2)] public struct K2max { public static void Combine(ref int total, in int next) { total = Math.Max(total, next); } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = Math.Max(a.X, v); }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex2 : ITrack<Tr0, Clip0> { [Feeds(typeof(K2max))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I;  }
[TimelineKind(Order = 3)] public struct K3lane2 { public static void Combine(ref float total, in float next) { total += next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { b.Z = b.Y; b.Y = v; a.F -= b.Z; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex3 : ITrack<Tr0, Clip0> { [Feeds(typeof(K3lane2))] public static float E(in Frame<Tr0, Clip0> f) => f.Clip.F;  }
[TimelineKind(Order = 4)] public struct K4pick { public static void Combine(ref Pk total, in Pk next) { if (next.P >= total.P) total = next; } public static void Apply(in Pk v, in Aux x, ref Ca a, ref Cb b) { b.Y = a.X + v.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex4 : ITrack<Tr0, Clip0> { [Feeds(typeof(K4pick))] public static Pk E(in Frame<Tr0, Clip0> f) => new Pk { X = f.Clip.F, P = f.Clip.I };  }
[TimelineSystem] public ref partial struct Sys { public Span<Ca> A; public Span<Cb> B; public ReadOnlySpan<Aux> X; }
public struct Both { public Ca A; public Cb B; }
public sealed class Go() : Game("Fused1_6", [typeof(Clip0)], typeof(Tr0)) { Ca[] a = []; Cb[] b = []; Aux[] x = [];
 public override void Open(int n, int seed) { a = new Ca[n]; b = new Cb[n]; x = new Aux[n]; H.Now = 0; var r = new Random(seed); for (var i = 0; i < n; i++) { a[i] = new Ca { X = r.Next(9), F = r.Next(9) * 0.3f }; b[i].Y = i * 0.1f; x[i] = new Aux { F = r.Next(5) * 0.7f, I = r.Next(-3, 4) }; } }
 public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.Now++; var s = new Sys { A = a, B = b, X = x }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
 public override byte[] State() => [.. System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()), .. System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan())];
 public override string Show(int e) => Library.Text(a[e]) + " " + Library.Text(b[e]) + " | " + Library.Text(x[e]); }
}
namespace Rv.Fused1_7
{
using System; using Tl;
public struct Pk { public float X; public int P; } public struct Ca { public int X; public float F; public int N; } public struct Cb { public float Y, Z; } public struct Aux { public float F; public int I; } public static class H { public static int Now; }
public struct Clip0 { public int I; public float F; } public struct Tr0 : IBlend<Clip0> { public float S; public void Blend(in Clip0 a, in Clip0 b, float t, out Clip0 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 0, Accepts = KindEntries.Both)] public struct K0bothodd { public static void Combine(ref int total, in int next) { total = total * 2 + next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { b.Y = b.Y * 0.5f + v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex0 : ITrack<Tr0, Clip0> { [Feeds(typeof(K0bothodd))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I; [Pulse(typeof(K0bothodd), On = ClipEvent.Start)] public static int P(in Frame<Tr0, Clip0> f) => f.Clip.I + 1; }
[TimelineKind(Order = 1)] public struct K1pick { public static void Combine(ref Pk total, in Pk next) { if (next.P >= total.P) total = next; } public static void Apply(in Pk v, in Aux x, ref Ca a, ref Cb b) { b.Y = a.X + v.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex1 : ITrack<Tr0, Clip0> { [Feeds(typeof(K1pick))] public static Pk E(in Frame<Tr0, Clip0> f) => new Pk { X = f.Clip.F, P = f.Clip.I };  }
[TimelineKind(Order = 2, Accepts = KindEntries.Pulses)] public struct K2pulses { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X -= v; b.Z = b.Z * 0.5f + a.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex2 : ITrack<Tr0, Clip0> {  [Pulse(typeof(K2pulses), On = ClipEvent.Start)] public static int P(in Frame<Tr0, Clip0> f) => f.Clip.I + 1; }
[TimelineKind(Order = 3, Accepts = KindEntries.Pulses, Group = "G")] public struct K3groupedp { public static void Combine(ref int total, in int next) { total = total * 2 + next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X += v * 5; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex3 : ITrack<Tr0, Clip0> {  [Pulse(typeof(K3groupedp), On = ClipEvent.Start)] public static int P(in Frame<Tr0, Clip0> f) => f.Clip.I + 1; }
[TimelineKind(Order = 4, Mode = KindMode.Each)] public struct K4entityeach {  public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = a.F * 0.5f + v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex4 : ITrack<Tr0, Clip0> { [Feeds(typeof(K4entityeach))] public static float E(in Frame<Tr0, Clip0> f, in Aux x) => f.Clip.F * x.F;  }
[TimelineKind(Order = 5)] public struct K5idle { public static void Combine(ref float total, in float next) { total = next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = v + a.X; } public static void Idle(ref Ca a) { a.F *= 0.5f; a.N--; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex5 : ITrack<Tr0, Clip0> { [Feeds(typeof(K5idle))] public static float E(in Frame<Tr0, Clip0> f) => f.Clip.F;  }
[TimelineKind(Order = 6, Mode = KindMode.Each)] public struct K6entityeach {  public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = a.F * 0.5f + v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex6 : ITrack<Tr0, Clip0> { [Feeds(typeof(K6entityeach))] public static float E(in Frame<Tr0, Clip0> f, in Aux x) => f.Clip.F * x.F;  }
[TimelineKind(Order = 7, Accepts = KindEntries.Both, Group = "G")] public struct K7grouped { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X += v * 7; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex7 : ITrack<Tr0, Clip0> { [Feeds(typeof(K7grouped))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I; [Pulse(typeof(K7grouped), On = ClipEvent.Start)] public static int P(in Frame<Tr0, Clip0> f) => f.Clip.I + 1; }
[TimelineSystem] public ref partial struct Sys { public Span<Ca> A; public Span<Cb> B; public ReadOnlySpan<Aux> X; }
public struct Both { public Ca A; public Cb B; }
public sealed class Go() : Game("Fused1_7", [typeof(Clip0)], typeof(Tr0)) { Ca[] a = []; Cb[] b = []; Aux[] x = [];
 public override void Open(int n, int seed) { a = new Ca[n]; b = new Cb[n]; x = new Aux[n]; H.Now = 0; var r = new Random(seed); for (var i = 0; i < n; i++) { a[i] = new Ca { X = r.Next(9), F = r.Next(9) * 0.3f }; b[i].Y = i * 0.1f; x[i] = new Aux { F = r.Next(5) * 0.7f, I = r.Next(-3, 4) }; } }
 public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.Now++; var s = new Sys { A = a, B = b, X = x }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
 public override byte[] State() => [.. System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()), .. System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan())];
 public override string Show(int e) => Library.Text(a[e]) + " " + Library.Text(b[e]) + " | " + Library.Text(x[e]); }
}
namespace Rv.Fused1_8
{
using System; using Tl;
public struct Pk { public float X; public int P; } public struct Ca { public int X; public float F; public int N; } public struct Cb { public float Y, Z; } public struct Aux { public float F; public int I; } public static class H { public static int Now; }
public struct Clip0 { public int I; public float F; } public struct Tr0 : IBlend<Clip0> { public float S; public void Blend(in Clip0 a, in Clip0 b, float t, out Clip0 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 0)] public struct K0orflag { public static void Combine(ref byte total, in byte next) { total |= next; } public static void Apply(in byte v, in Aux x, ref Ca a, ref Cb b) { a.N |= v; b.Z += v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex0 : ITrack<Tr0, Clip0> { [Feeds(typeof(K0orflag))] public static byte E(in Frame<Tr0, Clip0> f) => (byte)f.Clip.I;  }
public struct Clip1 { public int I; public float F; } public struct Tr1 : IBlend<Clip1> { public float S; public void Blend(in Clip1 a, in Clip1 b, float t, out Clip1 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 1)] public struct K1entity { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X - v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex1 : ITrack<Tr1, Clip1> { [Feeds(typeof(K1entity))] public static int E(in Frame<Tr1, Clip1> f, in Aux x) => f.Clip.I * x.I;  }
public struct Clip2 { public int I; public float F; } public struct Tr2 : IBlend<Clip2> { public float S; public void Blend(in Clip2 a, in Clip2 b, float t, out Clip2 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 2, Mode = KindMode.Each)] public struct K2entityeach {  public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = a.F * 0.5f + v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex2 : ITrack<Tr2, Clip2> { [Feeds(typeof(K2entityeach))] public static float E(in Frame<Tr2, Clip2> f, in Aux x) => f.Clip.F * x.F;  }
public struct Clip3 { public int I; public float F; } public struct Tr3 : IBlend<Clip3> { public float S; public void Blend(in Clip3 a, in Clip3 b, float t, out Clip3 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 3, Accepts = KindEntries.Pulses, Mode = KindMode.Each)] public struct K3pulseachh {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X * 3 - v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex3 : ITrack<Tr3, Clip3> {  [Pulse(typeof(K3pulseachh), On = ClipEvent.End)] public static int P(in Frame<Tr3, Clip3> f) => f.Clip.I + 1; }
public struct Clip4 { public int I; public float F; } public struct Tr4 : IBlend<Clip4> { public float S; public void Blend(in Clip4 a, in Clip4 b, float t, out Clip4 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 4)] public struct K4orflag { public static void Combine(ref byte total, in byte next) { total |= next; } public static void Apply(in byte v, in Aux x, ref Ca a, ref Cb b) { a.N |= v; b.Z += v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex4 : ITrack<Tr4, Clip4> { [Feeds(typeof(K4orflag))] public static byte E(in Frame<Tr4, Clip4> f) => (byte)f.Clip.I;  }
[TimelineSystem] public ref partial struct Sys { public Span<Ca> A; public Span<Cb> B; public ReadOnlySpan<Aux> X; }
public struct Both { public Ca A; public Cb B; }
public sealed class Go() : Game("Fused1_8", [typeof(Clip0), typeof(Clip1), typeof(Clip2), typeof(Clip3), typeof(Clip4)], typeof(Tr0)) { Ca[] a = []; Cb[] b = []; Aux[] x = [];
 public override void Open(int n, int seed) { a = new Ca[n]; b = new Cb[n]; x = new Aux[n]; H.Now = 0; var r = new Random(seed); for (var i = 0; i < n; i++) { a[i] = new Ca { X = r.Next(9), F = r.Next(9) * 0.3f }; b[i].Y = i * 0.1f; x[i] = new Aux { F = r.Next(5) * 0.7f, I = r.Next(-3, 4) }; } }
 public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.Now++; var s = new Sys { A = a, B = b, X = x }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
 public override byte[] State() => [.. System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()), .. System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan())];
 public override string Show(int e) => Library.Text(a[e]) + " " + Library.Text(b[e]) + " | " + Library.Text(x[e]); }
}
namespace Rv.Fused1_9
{
using System; using Tl;
public struct Pk { public float X; public int P; } public struct Ca { public int X; public float F; public int N; } public struct Cb { public float Y, Z; } public struct Aux { public float F; public int I; } public static class H { public static int Now; }
public struct Clip0 { public int I; public float F; } public struct Tr0 : IBlend<Clip0> { public float S; public void Blend(in Clip0 a, in Clip0 b, float t, out Clip0 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 0, Mode = KindMode.Each)] public struct K0eachh {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X * 2 + v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex0 : ITrack<Tr0, Clip0> { [Feeds(typeof(K0eachh))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I;  }
public struct Clip1 { public int I; public float F; } public struct Tr1 : IBlend<Clip1> { public float S; public void Blend(in Clip1 a, in Clip1 b, float t, out Clip1 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 1, Accepts = KindEntries.Pulses, Mode = KindMode.Each)] public struct K1pulseachh {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X * 3 - v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex1 : ITrack<Tr1, Clip1> {  [Pulse(typeof(K1pulseachh), On = ClipEvent.End)] public static int P(in Frame<Tr1, Clip1> f) => f.Clip.I + 1; }
public struct Clip2 { public int I; public float F; } public struct Tr2 : IBlend<Clip2> { public float S; public void Blend(in Clip2 a, in Clip2 b, float t, out Clip2 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 2)] public struct K2idle { public static void Combine(ref float total, in float next) { total = next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = v + a.X; } public static void Idle(ref Ca a) { a.F *= 0.5f; a.N--; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex2 : ITrack<Tr2, Clip2> { [Feeds(typeof(K2idle))] public static float E(in Frame<Tr2, Clip2> f) => f.Clip.F;  }
public struct Clip3 { public int I; public float F; } public struct Tr3 : IBlend<Clip3> { public float S; public void Blend(in Clip3 a, in Clip3 b, float t, out Clip3 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 3, Accepts = KindEntries.Both, Group = "G")] public struct K3grouped { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X += v * 7; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex3 : ITrack<Tr3, Clip3> { [Feeds(typeof(K3grouped))] public static int E(in Frame<Tr3, Clip3> f) => f.Clip.I; [Pulse(typeof(K3grouped), On = ClipEvent.Start)] public static int P(in Frame<Tr3, Clip3> f) => f.Clip.I + 1; }
public struct Clip4 { public int I; public float F; } public struct Tr4 : IBlend<Clip4> { public float S; public void Blend(in Clip4 a, in Clip4 b, float t, out Clip4 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 4)] public struct K4fsum { public static void Combine(ref float total, in float next) { total += next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = a.F * 0.5f + v * b.Y; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex4 : ITrack<Tr4, Clip4> { [Feeds(typeof(K4fsum))] public static float E(in Frame<Tr4, Clip4> f) => f.Clip.F;  }
public struct Clip5 { public int I; public float F; } public struct Tr5 : IBlend<Clip5> { public float S; public void Blend(in Clip5 a, in Clip5 b, float t, out Clip5 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 5, Accepts = KindEntries.Pulses, Mode = KindMode.Each)] public struct K5pulseach {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X -= v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex5 : ITrack<Tr5, Clip5> {  [Pulse(typeof(K5pulseach), On = ClipEvent.Start)] public static int P(in Frame<Tr5, Clip5> f) => f.Clip.I + 1; }
[TimelineSystem] public ref partial struct Sys { public Span<Ca> A; public Span<Cb> B; public ReadOnlySpan<Aux> X; }
public struct Both { public Ca A; public Cb B; }
public sealed class Go() : Game("Fused1_9", [typeof(Clip0), typeof(Clip1), typeof(Clip2), typeof(Clip3), typeof(Clip4), typeof(Clip5)], typeof(Tr0)) { Ca[] a = []; Cb[] b = []; Aux[] x = [];
 public override void Open(int n, int seed) { a = new Ca[n]; b = new Cb[n]; x = new Aux[n]; H.Now = 0; var r = new Random(seed); for (var i = 0; i < n; i++) { a[i] = new Ca { X = r.Next(9), F = r.Next(9) * 0.3f }; b[i].Y = i * 0.1f; x[i] = new Aux { F = r.Next(5) * 0.7f, I = r.Next(-3, 4) }; } }
 public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.Now++; var s = new Sys { A = a, B = b, X = x }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
 public override byte[] State() => [.. System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()), .. System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan())];
 public override string Show(int e) => Library.Text(a[e]) + " " + Library.Text(b[e]) + " | " + Library.Text(x[e]); }
}
namespace Rv.Fused1_10
{
using System; using Tl;
public struct Pk { public float X; public int P; } public struct Ca { public int X; public float F; public int N; } public struct Cb { public float Y, Z; } public struct Aux { public float F; public int I; } public static class H { public static int Now; }
public struct Clip0 { public int I; public float F; } public struct Tr0 : IBlend<Clip0> { public float S; public void Blend(in Clip0 a, in Clip0 b, float t, out Clip0 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 0, Accepts = KindEntries.Both, Group = "G")] public struct K0grouped { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X += v * 7; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex0 : ITrack<Tr0, Clip0> { [Feeds(typeof(K0grouped))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I; [Pulse(typeof(K0grouped), On = ClipEvent.Start)] public static int P(in Frame<Tr0, Clip0> f) => f.Clip.I + 1; }
public struct Clip1 { public int I; public float F; } public struct Tr1 : IBlend<Clip1> { public float S; public void Blend(in Clip1 a, in Clip1 b, float t, out Clip1 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 1, Accepts = KindEntries.Pulses, Mode = KindMode.Each)] public struct K1pulseach {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X -= v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex1 : ITrack<Tr1, Clip1> {  [Pulse(typeof(K1pulseach), On = ClipEvent.Start)] public static int P(in Frame<Tr1, Clip1> f) => f.Clip.I + 1; }
public struct Clip2 { public int I; public float F; } public struct Tr2 : IBlend<Clip2> { public float S; public void Blend(in Clip2 a, in Clip2 b, float t, out Clip2 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 2)] public struct K2horner { public static void Combine(ref int total, in int next) { total = total * 2 + next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X * 3 + v; a.N++; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex2 : ITrack<Tr2, Clip2> { [Feeds(typeof(K2horner))] public static int E(in Frame<Tr2, Clip2> f) => f.Clip.I;  }
public struct Clip3 { public int I; public float F; } public struct Tr3 : IBlend<Clip3> { public float S; public void Blend(in Clip3 a, in Clip3 b, float t, out Clip3 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 3, Accepts = KindEntries.Both)] public struct K3idlesum { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.N += v; b.Y = a.F; } public static void Idle(ref Ca a, ref Cb b) { b.Y += a.X; a.N ^= 5; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex3 : ITrack<Tr3, Clip3> { [Feeds(typeof(K3idlesum))] public static int E(in Frame<Tr3, Clip3> f) => f.Clip.I;  }
public struct Clip4 { public int I; public float F; } public struct Tr4 : IBlend<Clip4> { public float S; public void Blend(in Clip4 a, in Clip4 b, float t, out Clip4 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 4, Accepts = KindEntries.Both, Group = "G")] public struct K4grouped { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X += v * 7; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex4 : ITrack<Tr4, Clip4> { [Feeds(typeof(K4grouped))] public static int E(in Frame<Tr4, Clip4> f) => f.Clip.I; [Pulse(typeof(K4grouped), On = ClipEvent.Start)] public static int P(in Frame<Tr4, Clip4> f) => f.Clip.I + 1; }
public struct Clip5 { public int I; public float F; } public struct Tr5 : IBlend<Clip5> { public float S; public void Blend(in Clip5 a, in Clip5 b, float t, out Clip5 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 5, Mode = KindMode.Each)] public struct K5entityeach {  public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = a.F * 0.5f + v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex5 : ITrack<Tr5, Clip5> { [Feeds(typeof(K5entityeach))] public static float E(in Frame<Tr5, Clip5> f, in Aux x) => f.Clip.F * x.F;  }
public struct Clip6 { public int I; public float F; } public struct Tr6 : IBlend<Clip6> { public float S; public void Blend(in Clip6 a, in Clip6 b, float t, out Clip6 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 6)] public struct K6pick { public static void Combine(ref Pk total, in Pk next) { if (next.P >= total.P) total = next; } public static void Apply(in Pk v, in Aux x, ref Ca a, ref Cb b) { b.Y = a.X + v.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex6 : ITrack<Tr6, Clip6> { [Feeds(typeof(K6pick))] public static Pk E(in Frame<Tr6, Clip6> f) => new Pk { X = f.Clip.F, P = f.Clip.I };  }
public struct Clip7 { public int I; public float F; } public struct Tr7 : IBlend<Clip7> { public float S; public void Blend(in Clip7 a, in Clip7 b, float t, out Clip7 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 7)] public struct K7fsum { public static void Combine(ref float total, in float next) { total += next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = a.F * 0.5f + v * b.Y; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex7 : ITrack<Tr7, Clip7> { [Feeds(typeof(K7fsum))] public static float E(in Frame<Tr7, Clip7> f) => f.Clip.F;  }
[TimelineSystem] public ref partial struct Sys { public Span<Ca> A; public Span<Cb> B; public ReadOnlySpan<Aux> X; }
public struct Both { public Ca A; public Cb B; }
public sealed class Go() : Game("Fused1_10", [typeof(Clip0), typeof(Clip1), typeof(Clip2), typeof(Clip3), typeof(Clip4), typeof(Clip5), typeof(Clip6), typeof(Clip7)], typeof(Tr0)) { Ca[] a = []; Cb[] b = []; Aux[] x = [];
 public override void Open(int n, int seed) { a = new Ca[n]; b = new Cb[n]; x = new Aux[n]; H.Now = 0; var r = new Random(seed); for (var i = 0; i < n; i++) { a[i] = new Ca { X = r.Next(9), F = r.Next(9) * 0.3f }; b[i].Y = i * 0.1f; x[i] = new Aux { F = r.Next(5) * 0.7f, I = r.Next(-3, 4) }; } }
 public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.Now++; var s = new Sys { A = a, B = b, X = x }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
 public override byte[] State() => [.. System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()), .. System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan())];
 public override string Show(int e) => Library.Text(a[e]) + " " + Library.Text(b[e]) + " | " + Library.Text(x[e]); }
}
namespace Rv.Fused1_11
{
using System; using Tl;
public struct Pk { public float X; public int P; } public struct Ca { public int X; public float F; public int N; } public struct Cb { public float Y, Z; } public struct Aux { public float F; public int I; } public static class H { public static int Now; }
public struct Clip0 { public int I; public float F; } public struct Tr0 : IBlend<Clip0> { public float S; public void Blend(in Clip0 a, in Clip0 b, float t, out Clip0 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 0, Accepts = KindEntries.Pulses, Mode = KindMode.Each)] public struct K0pulseach {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X -= v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex0 : ITrack<Tr0, Clip0> {  [Pulse(typeof(K0pulseach), On = ClipEvent.Start)] public static int P(in Frame<Tr0, Clip0> f) => f.Clip.I + 1; }
public struct Clip1 { public int I; public float F; } public struct Tr1 : IBlend<Clip1> { public float S; public void Blend(in Clip1 a, in Clip1 b, float t, out Clip1 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 1)] public struct K1entity { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X - v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex1 : ITrack<Tr1, Clip1> { [Feeds(typeof(K1entity))] public static int E(in Frame<Tr1, Clip1> f, in Aux x) => f.Clip.I * x.I;  }
public struct Clip2 { public int I; public float F; } public struct Tr2 : IBlend<Clip2> { public float S; public void Blend(in Clip2 a, in Clip2 b, float t, out Clip2 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 2)] public struct K2setsum { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = v; a.N++; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex2 : ITrack<Tr2, Clip2> { [Feeds(typeof(K2setsum))] public static int E(in Frame<Tr2, Clip2> f) => f.Clip.I;  }
public struct Clip3 { public int I; public float F; } public struct Tr3 : IBlend<Clip3> { public float S; public void Blend(in Clip3 a, in Clip3 b, float t, out Clip3 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 3)] public struct K3entity { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X - v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex3 : ITrack<Tr3, Clip3> { [Feeds(typeof(K3entity))] public static int E(in Frame<Tr3, Clip3> f, in Aux x) => f.Clip.I * x.I;  }
public struct Clip4 { public int I; public float F; } public struct Tr4 : IBlend<Clip4> { public float S; public void Blend(in Clip4 a, in Clip4 b, float t, out Clip4 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 4, Mode = KindMode.Each)] public struct K4eachadd {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X += v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex4 : ITrack<Tr4, Clip4> { [Feeds(typeof(K4eachadd))] public static int E(in Frame<Tr4, Clip4> f) => f.Clip.I * f.Direction;  }
public struct Clip5 { public int I; public float F; } public struct Tr5 : IBlend<Clip5> { public float S; public void Blend(in Clip5 a, in Clip5 b, float t, out Clip5 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 5, Accepts = KindEntries.Both)] public struct K5bothodd { public static void Combine(ref int total, in int next) { total = total * 2 + next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { b.Y = b.Y * 0.5f + v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex5 : ITrack<Tr5, Clip5> { [Feeds(typeof(K5bothodd))] public static int E(in Frame<Tr5, Clip5> f) => f.Clip.I; [Pulse(typeof(K5bothodd), On = ClipEvent.Start)] public static int P(in Frame<Tr5, Clip5> f) => f.Clip.I + 1; }
[TimelineSystem] public ref partial struct Sys { public Span<Ca> A; public Span<Cb> B; public ReadOnlySpan<Aux> X; }
public struct Both { public Ca A; public Cb B; }
public sealed class Go() : Game("Fused1_11", [typeof(Clip0), typeof(Clip1), typeof(Clip2), typeof(Clip3), typeof(Clip4), typeof(Clip5)], typeof(Tr0)) { Ca[] a = []; Cb[] b = []; Aux[] x = [];
 public override void Open(int n, int seed) { a = new Ca[n]; b = new Cb[n]; x = new Aux[n]; H.Now = 0; var r = new Random(seed); for (var i = 0; i < n; i++) { a[i] = new Ca { X = r.Next(9), F = r.Next(9) * 0.3f }; b[i].Y = i * 0.1f; x[i] = new Aux { F = r.Next(5) * 0.7f, I = r.Next(-3, 4) }; } }
 public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.Now++; var s = new Sys { A = a, B = b, X = x }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
 public override byte[] State() => [.. System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()), .. System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan())];
 public override string Show(int e) => Library.Text(a[e]) + " " + Library.Text(b[e]) + " | " + Library.Text(x[e]); }
}
namespace Rv.Fused1_12
{
using System; using Tl;
public struct Pk { public float X; public int P; } public struct Ca { public int X; public float F; public int N; } public struct Cb { public float Y, Z; } public struct Aux { public float F; public int I; } public static class H { public static int Now; }
public struct Clip0 { public int I; public float F; } public struct Tr0 : IBlend<Clip0> { public float S; public void Blend(in Clip0 a, in Clip0 b, float t, out Clip0 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 0)] public struct K0orflag { public static void Combine(ref byte total, in byte next) { total |= next; } public static void Apply(in byte v, in Aux x, ref Ca a, ref Cb b) { a.N |= v; b.Z += v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex0 : ITrack<Tr0, Clip0> { [Feeds(typeof(K0orflag))] public static byte E(in Frame<Tr0, Clip0> f) => (byte)f.Clip.I;  }
[TimelineKind(Order = 1)] public struct K1orflag { public static void Combine(ref byte total, in byte next) { total |= next; } public static void Apply(in byte v, in Aux x, ref Ca a, ref Cb b) { a.N |= v; b.Z += v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex1 : ITrack<Tr0, Clip0> { [Feeds(typeof(K1orflag))] public static byte E(in Frame<Tr0, Clip0> f) => (byte)f.Clip.I;  }
[TimelineKind(Order = 2, Accepts = KindEntries.Pulses, Mode = KindMode.Each)] public struct K2pulseachh {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X * 3 - v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex2 : ITrack<Tr0, Clip0> {  [Pulse(typeof(K2pulseachh), On = ClipEvent.End)] public static int P(in Frame<Tr0, Clip0> f) => f.Clip.I + 1; }
[TimelineKind(Order = 3)] public struct K3lane2 { public static void Combine(ref float total, in float next) { total += next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { b.Z = b.Y; b.Y = v; a.F -= b.Z; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex3 : ITrack<Tr0, Clip0> { [Feeds(typeof(K3lane2))] public static float E(in Frame<Tr0, Clip0> f) => f.Clip.F;  }
[TimelineKind(Order = 4)] public struct K4fsum { public static void Combine(ref float total, in float next) { total += next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = a.F * 0.5f + v * b.Y; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex4 : ITrack<Tr0, Clip0> { [Feeds(typeof(K4fsum))] public static float E(in Frame<Tr0, Clip0> f) => f.Clip.F;  }
[TimelineKind(Order = 5)] public struct K5fsum { public static void Combine(ref float total, in float next) { total += next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = a.F * 0.5f + v * b.Y; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex5 : ITrack<Tr0, Clip0> { [Feeds(typeof(K5fsum))] public static float E(in Frame<Tr0, Clip0> f) => f.Clip.F;  }
[TimelineKind(Order = 6, Mode = KindMode.Each)] public struct K6entityeach {  public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = a.F * 0.5f + v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex6 : ITrack<Tr0, Clip0> { [Feeds(typeof(K6entityeach))] public static float E(in Frame<Tr0, Clip0> f, in Aux x) => f.Clip.F * x.F;  }
[TimelineSystem] public ref partial struct Sys { public Span<Ca> A; public Span<Cb> B; public ReadOnlySpan<Aux> X; }
public struct Both { public Ca A; public Cb B; }
public sealed class Go() : Game("Fused1_12", [typeof(Clip0)], typeof(Tr0)) { Ca[] a = []; Cb[] b = []; Aux[] x = [];
 public override void Open(int n, int seed) { a = new Ca[n]; b = new Cb[n]; x = new Aux[n]; H.Now = 0; var r = new Random(seed); for (var i = 0; i < n; i++) { a[i] = new Ca { X = r.Next(9), F = r.Next(9) * 0.3f }; b[i].Y = i * 0.1f; x[i] = new Aux { F = r.Next(5) * 0.7f, I = r.Next(-3, 4) }; } }
 public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.Now++; var s = new Sys { A = a, B = b, X = x }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
 public override byte[] State() => [.. System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()), .. System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan())];
 public override string Show(int e) => Library.Text(a[e]) + " " + Library.Text(b[e]) + " | " + Library.Text(x[e]); }
}
namespace Rv.Fused1_13
{
using System; using Tl;
public struct Pk { public float X; public int P; } public struct Ca { public int X; public float F; public int N; } public struct Cb { public float Y, Z; } public struct Aux { public float F; public int I; } public static class H { public static int Now; }
public struct Clip0 { public int I; public float F; } public struct Tr0 : IBlend<Clip0> { public float S; public void Blend(in Clip0 a, in Clip0 b, float t, out Clip0 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 0)] public struct K0impure { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X ^= v; b.Z += a.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex0 : ITrack<Tr0, Clip0> { [Feeds(typeof(K0impure))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I + H.Now;  }
[TimelineKind(Order = 1)] public struct K1max { public static void Combine(ref int total, in int next) { total = Math.Max(total, next); } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = Math.Max(a.X, v); }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex1 : ITrack<Tr0, Clip0> { [Feeds(typeof(K1max))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I;  }
[TimelineKind(Order = 2)] public struct K2max { public static void Combine(ref int total, in int next) { total = Math.Max(total, next); } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = Math.Max(a.X, v); }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex2 : ITrack<Tr0, Clip0> { [Feeds(typeof(K2max))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I;  }
[TimelineSystem] public ref partial struct Sys { public Span<Ca> A; public Span<Cb> B; public ReadOnlySpan<Aux> X; }
public struct Both { public Ca A; public Cb B; }
public sealed class Go() : Game("Fused1_13", [typeof(Clip0)], typeof(Tr0)) { Ca[] a = []; Cb[] b = []; Aux[] x = [];
 public override void Open(int n, int seed) { a = new Ca[n]; b = new Cb[n]; x = new Aux[n]; H.Now = 0; var r = new Random(seed); for (var i = 0; i < n; i++) { a[i] = new Ca { X = r.Next(9), F = r.Next(9) * 0.3f }; b[i].Y = i * 0.1f; x[i] = new Aux { F = r.Next(5) * 0.7f, I = r.Next(-3, 4) }; } }
 public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.Now++; var s = new Sys { A = a, B = b, X = x }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
 public override byte[] State() => [.. System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()), .. System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan())];
 public override string Show(int e) => Library.Text(a[e]) + " " + Library.Text(b[e]) + " | " + Library.Text(x[e]); }
}
namespace Rv.Fused1_14
{
using System; using Tl;
public struct Pk { public float X; public int P; } public struct Ca { public int X; public float F; public int N; } public struct Cb { public float Y, Z; } public struct Aux { public float F; public int I; } public static class H { public static int Now; }
public struct Clip0 { public int I; public float F; } public struct Tr0 : IBlend<Clip0> { public float S; public void Blend(in Clip0 a, in Clip0 b, float t, out Clip0 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 0, Accepts = KindEntries.Pulses, Mode = KindMode.Each)] public struct K0pulseach {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X -= v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex0 : ITrack<Tr0, Clip0> {  [Pulse(typeof(K0pulseach), On = ClipEvent.Start)] public static int P(in Frame<Tr0, Clip0> f) => f.Clip.I + 1; }
public struct Clip1 { public int I; public float F; } public struct Tr1 : IBlend<Clip1> { public float S; public void Blend(in Clip1 a, in Clip1 b, float t, out Clip1 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 1)] public struct K1orflag { public static void Combine(ref byte total, in byte next) { total |= next; } public static void Apply(in byte v, in Aux x, ref Ca a, ref Cb b) { a.N |= v; b.Z += v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex1 : ITrack<Tr1, Clip1> { [Feeds(typeof(K1orflag))] public static byte E(in Frame<Tr1, Clip1> f) => (byte)f.Clip.I;  }
public struct Clip2 { public int I; public float F; } public struct Tr2 : IBlend<Clip2> { public float S; public void Blend(in Clip2 a, in Clip2 b, float t, out Clip2 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 2, Accepts = KindEntries.Pulses, Mode = KindMode.Each)] public struct K2pulseach {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X -= v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex2 : ITrack<Tr2, Clip2> {  [Pulse(typeof(K2pulseach), On = ClipEvent.Start)] public static int P(in Frame<Tr2, Clip2> f) => f.Clip.I + 1; }
public struct Clip3 { public int I; public float F; } public struct Tr3 : IBlend<Clip3> { public float S; public void Blend(in Clip3 a, in Clip3 b, float t, out Clip3 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 3, Accepts = KindEntries.Both)] public struct K3idlesum { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.N += v; b.Y = a.F; } public static void Idle(ref Ca a, ref Cb b) { b.Y += a.X; a.N ^= 5; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex3 : ITrack<Tr3, Clip3> { [Feeds(typeof(K3idlesum))] public static int E(in Frame<Tr3, Clip3> f) => f.Clip.I;  }
public struct Clip4 { public int I; public float F; } public struct Tr4 : IBlend<Clip4> { public float S; public void Blend(in Clip4 a, in Clip4 b, float t, out Clip4 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 4, Accepts = KindEntries.Both)] public struct K4both { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { b.Y -= v * a.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex4 : ITrack<Tr4, Clip4> { [Feeds(typeof(K4both))] public static int E(in Frame<Tr4, Clip4> f) => f.Clip.I; [Pulse(typeof(K4both), On = ClipEvent.Start)] public static int P(in Frame<Tr4, Clip4> f) => f.Clip.I + 1; [Pulse(typeof(K4both), On = ClipEvent.End)] public static int Q(in Frame<Tr4, Clip4> f) => f.Clip.I + 2; }
public struct Clip5 { public int I; public float F; } public struct Tr5 : IBlend<Clip5> { public float S; public void Blend(in Clip5 a, in Clip5 b, float t, out Clip5 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 5, Accepts = KindEntries.Both, Group = "G")] public struct K5grouped { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X += v * 7; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex5 : ITrack<Tr5, Clip5> { [Feeds(typeof(K5grouped))] public static int E(in Frame<Tr5, Clip5> f) => f.Clip.I; [Pulse(typeof(K5grouped), On = ClipEvent.Start)] public static int P(in Frame<Tr5, Clip5> f) => f.Clip.I + 1; }
public struct Clip6 { public int I; public float F; } public struct Tr6 : IBlend<Clip6> { public float S; public void Blend(in Clip6 a, in Clip6 b, float t, out Clip6 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 6)] public struct K6max { public static void Combine(ref int total, in int next) { total = Math.Max(total, next); } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = Math.Max(a.X, v); }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex6 : ITrack<Tr6, Clip6> { [Feeds(typeof(K6max))] public static int E(in Frame<Tr6, Clip6> f) => f.Clip.I;  }
[TimelineSystem] public ref partial struct Sys { public Span<Ca> A; public Span<Cb> B; public ReadOnlySpan<Aux> X; }
public struct Both { public Ca A; public Cb B; }
public sealed class Go() : Game("Fused1_14", [typeof(Clip0), typeof(Clip1), typeof(Clip2), typeof(Clip3), typeof(Clip4), typeof(Clip5), typeof(Clip6)], typeof(Tr0)) { Ca[] a = []; Cb[] b = []; Aux[] x = [];
 public override void Open(int n, int seed) { a = new Ca[n]; b = new Cb[n]; x = new Aux[n]; H.Now = 0; var r = new Random(seed); for (var i = 0; i < n; i++) { a[i] = new Ca { X = r.Next(9), F = r.Next(9) * 0.3f }; b[i].Y = i * 0.1f; x[i] = new Aux { F = r.Next(5) * 0.7f, I = r.Next(-3, 4) }; } }
 public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.Now++; var s = new Sys { A = a, B = b, X = x }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
 public override byte[] State() => [.. System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()), .. System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan())];
 public override string Show(int e) => Library.Text(a[e]) + " " + Library.Text(b[e]) + " | " + Library.Text(x[e]); }
}
namespace Rv.Fused1_15
{
using System; using Tl;
public struct Pk { public float X; public int P; } public struct Ca { public int X; public float F; public int N; } public struct Cb { public float Y, Z; } public struct Aux { public float F; public int I; } public static class H { public static int Now; }
public struct Clip0 { public int I; public float F; } public struct Tr0 : IBlend<Clip0> { public float S; public void Blend(in Clip0 a, in Clip0 b, float t, out Clip0 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 0)] public struct K0setsum { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = v; a.N++; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex0 : ITrack<Tr0, Clip0> { [Feeds(typeof(K0setsum))] public static int E(in Frame<Tr0, Clip0> f) => f.Clip.I;  }
public struct Clip1 { public int I; public float F; } public struct Tr1 : IBlend<Clip1> { public float S; public void Blend(in Clip1 a, in Clip1 b, float t, out Clip1 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 1, Accepts = KindEntries.Pulses, Mode = KindMode.Each)] public struct K1pulseachh {  public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = a.X * 3 - v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex1 : ITrack<Tr1, Clip1> {  [Pulse(typeof(K1pulseachh), On = ClipEvent.End)] public static int P(in Frame<Tr1, Clip1> f) => f.Clip.I + 1; }
public struct Clip2 { public int I; public float F; } public struct Tr2 : IBlend<Clip2> { public float S; public void Blend(in Clip2 a, in Clip2 b, float t, out Clip2 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 2, Mode = KindMode.Each)] public struct K2entityeach {  public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = a.F * 0.5f + v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex2 : ITrack<Tr2, Clip2> { [Feeds(typeof(K2entityeach))] public static float E(in Frame<Tr2, Clip2> f, in Aux x) => f.Clip.F * x.F;  }
public struct Clip3 { public int I; public float F; } public struct Tr3 : IBlend<Clip3> { public float S; public void Blend(in Clip3 a, in Clip3 b, float t, out Clip3 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 3)] public struct K3pickgt { public static void Combine(ref Pk total, in Pk next) { if (next.P > total.P) total = next; } public static void Apply(in Pk v, in Aux x, ref Ca a, ref Cb b) { b.Z = b.Y - v.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex3 : ITrack<Tr3, Clip3> { [Feeds(typeof(K3pickgt))] public static Pk E(in Frame<Tr3, Clip3> f) => new Pk { X = f.Clip.F, P = f.Clip.I };  }
public struct Clip4 { public int I; public float F; } public struct Tr4 : IBlend<Clip4> { public float S; public void Blend(in Clip4 a, in Clip4 b, float t, out Clip4 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 4, Mode = KindMode.Each)] public struct K4entityeach {  public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = a.F * 0.5f + v; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex4 : ITrack<Tr4, Clip4> { [Feeds(typeof(K4entityeach))] public static float E(in Frame<Tr4, Clip4> f, in Aux x) => f.Clip.F * x.F;  }
public struct Clip5 { public int I; public float F; } public struct Tr5 : IBlend<Clip5> { public float S; public void Blend(in Clip5 a, in Clip5 b, float t, out Clip5 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 5)] public struct K5max { public static void Combine(ref int total, in int next) { total = Math.Max(total, next); } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X = Math.Max(a.X, v); }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex5 : ITrack<Tr5, Clip5> { [Feeds(typeof(K5max))] public static int E(in Frame<Tr5, Clip5> f) => f.Clip.I;  }
public struct Clip6 { public int I; public float F; } public struct Tr6 : IBlend<Clip6> { public float S; public void Blend(in Clip6 a, in Clip6 b, float t, out Clip6 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 6)] public struct K6impure { public static void Combine(ref int total, in int next) { total += next; } public static void Apply(in int v, in Aux x, ref Ca a, ref Cb b) { a.X ^= v; b.Z += a.X; }  }
[TimelineSystemMember(typeof(Sys))] public struct Ex6 : ITrack<Tr6, Clip6> { [Feeds(typeof(K6impure))] public static int E(in Frame<Tr6, Clip6> f) => f.Clip.I + H.Now;  }
public struct Clip7 { public int I; public float F; } public struct Tr7 : IBlend<Clip7> { public float S; public void Blend(in Clip7 a, in Clip7 b, float t, out Clip7 r) { r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; } }
[TimelineKind(Order = 7)] public struct K7idle { public static void Combine(ref float total, in float next) { total = next; } public static void Apply(in float v, in Aux x, ref Ca a, ref Cb b) { a.F = v + a.X; } public static void Idle(ref Ca a) { a.F *= 0.5f; a.N--; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex7 : ITrack<Tr7, Clip7> { [Feeds(typeof(K7idle))] public static float E(in Frame<Tr7, Clip7> f) => f.Clip.F;  }
[TimelineSystem] public ref partial struct Sys { public Span<Ca> A; public Span<Cb> B; public ReadOnlySpan<Aux> X; }
public struct Both { public Ca A; public Cb B; }
public sealed class Go() : Game("Fused1_15", [typeof(Clip0), typeof(Clip1), typeof(Clip2), typeof(Clip3), typeof(Clip4), typeof(Clip5), typeof(Clip6), typeof(Clip7)], typeof(Tr0)) { Ca[] a = []; Cb[] b = []; Aux[] x = [];
 public override void Open(int n, int seed) { a = new Ca[n]; b = new Cb[n]; x = new Aux[n]; H.Now = 0; var r = new Random(seed); for (var i = 0; i < n; i++) { a[i] = new Ca { X = r.Next(9), F = r.Next(9) * 0.3f }; b[i].Y = i * 0.1f; x[i] = new Aux { F = r.Next(5) * 0.7f, I = r.Next(-3, 4) }; } }
 public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.Now++; var s = new Sys { A = a, B = b, X = x }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
 public override byte[] State() => [.. System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()), .. System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan())];
 public override string Show(int e) => Library.Text(a[e]) + " " + Library.Text(b[e]) + " | " + Library.Text(x[e]); }
}
namespace Rv { public static partial class Games { public static IEnumerable<Game> All => [new Rv.Fused1_0.Go(), new Rv.Fused1_1.Go(), new Rv.Fused1_2.Go(), new Rv.Fused1_3.Go(), new Rv.Fused1_4.Go(), new Rv.Fused1_5.Go(), new Rv.Fused1_6.Go(), new Rv.Fused1_7.Go(), new Rv.Fused1_8.Go(), new Rv.Fused1_9.Go(), new Rv.Fused1_10.Go(), new Rv.Fused1_11.Go(), new Rv.Fused1_12.Go(), new Rv.Fused1_13.Go(), new Rv.Fused1_14.Go(), new Rv.Fused1_15.Go()]; } }
