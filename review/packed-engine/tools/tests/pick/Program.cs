using System.Reflection;
using System.Runtime.InteropServices;
using Tl; using Tl.Gen.Tlb;
namespace PickGame {
[TlState] public partial struct Out { public int Vbyte; public int Pbyte; public int Vsbyte; public int Psbyte; public int Vshort; public int Pshort; public int Vushort; public int Pushort; public int Vint; public int Pint; public int Vuint; public int Puint; public int Runs; }
public struct PickClip { public uint P; public int V; }
public struct PickTrack : ITlTrack<PickClip> {
  [Feeds(typeof(Kbyte))] public static Rbyte Fbyte(in TlFrame<PickClip> f) => new Rbyte { Value = f.Clip.V, Priority = unchecked((byte)f.Clip.P) };
  [Feeds(typeof(Ksbyte))] public static Rsbyte Fsbyte(in TlFrame<PickClip> f) => new Rsbyte { Value = f.Clip.V, Priority = unchecked((sbyte)f.Clip.P) };
  [Feeds(typeof(Kshort))] public static Rshort Fshort(in TlFrame<PickClip> f) => new Rshort { Value = f.Clip.V, Priority = unchecked((short)f.Clip.P) };
  [Feeds(typeof(Kushort))] public static Rushort Fushort(in TlFrame<PickClip> f) => new Rushort { Value = f.Clip.V, Priority = unchecked((ushort)f.Clip.P) };
  [Feeds(typeof(Kint))] public static Rint Fint(in TlFrame<PickClip> f) => new Rint { Value = f.Clip.V, Priority = unchecked((int)f.Clip.P) };
  [Feeds(typeof(Kuint))] public static Ruint Fuint(in TlFrame<PickClip> f) => new Ruint { Value = f.Clip.V, Priority = unchecked((uint)f.Clip.P) };
}
public struct Rbyte { public int Value; public byte Priority; }
[TimelineKind(Combine = KindCombine.Pick, Priority = nameof(Rbyte.Priority))] public struct Kbyte {
 public static void Combine(ref Rbyte total, in Rbyte next) { if (next.Priority >= total.Priority) total = next; }
 public static void Apply(in Rbyte total, ref Out o) { o.Vbyte = o.Vbyte * 31 + total.Value; o.Pbyte = o.Pbyte * 31 + unchecked((int)total.Priority); } }
public struct Rsbyte { public int Value; public sbyte Priority; }
[TimelineKind(Combine = KindCombine.Pick, Priority = nameof(Rsbyte.Priority))] public struct Ksbyte {
 public static void Combine(ref Rsbyte total, in Rsbyte next) { if (next.Priority >= total.Priority) total = next; }
 public static void Apply(in Rsbyte total, ref Out o) { o.Vsbyte = o.Vsbyte * 31 + total.Value; o.Psbyte = o.Psbyte * 31 + unchecked((int)total.Priority); } }
public struct Rshort { public int Value; public short Priority; }
[TimelineKind(Combine = KindCombine.Pick, Priority = nameof(Rshort.Priority))] public struct Kshort {
 public static void Combine(ref Rshort total, in Rshort next) { if (next.Priority >= total.Priority) total = next; }
 public static void Apply(in Rshort total, ref Out o) { o.Vshort = o.Vshort * 31 + total.Value; o.Pshort = o.Pshort * 31 + unchecked((int)total.Priority); } }
public struct Rushort { public int Value; public ushort Priority; }
[TimelineKind(Combine = KindCombine.Pick, Priority = nameof(Rushort.Priority))] public struct Kushort {
 public static void Combine(ref Rushort total, in Rushort next) { if (next.Priority >= total.Priority) total = next; }
 public static void Apply(in Rushort total, ref Out o) { o.Vushort = o.Vushort * 31 + total.Value; o.Pushort = o.Pushort * 31 + unchecked((int)total.Priority); } }
public struct Rint { public int Value; public int Priority; }
[TimelineKind(Combine = KindCombine.Pick, Priority = nameof(Rint.Priority))] public struct Kint {
 public static void Combine(ref Rint total, in Rint next) { if (next.Priority >= total.Priority) total = next; }
 public static void Apply(in Rint total, ref Out o) { o.Vint = o.Vint * 31 + total.Value; o.Pint = o.Pint * 31 + unchecked((int)total.Priority); } }
public struct Ruint { public int Value; public uint Priority; }
[TimelineKind(Combine = KindCombine.Pick, Priority = nameof(Ruint.Priority))] public struct Kuint {
 public static void Combine(ref Ruint total, in Ruint next) { if (next.Priority >= total.Priority) total = next; }
 public static void Apply(in Ruint total, ref Out o) { o.Vuint = o.Vuint * 31 + total.Value; o.Puint = o.Puint * 31 + unchecked((int)total.Priority); } }
[TimelineSystem] public ref partial struct Picking { public Span<Out> Out; }
}

public static unsafe class Program {
 static byte[] Bytes<T>(T v) where T : unmanaged => MemoryMarshal.AsBytes(new Span<T>(ref v)).ToArray();
 static byte[] Library(Random r) {
  var names = Enumerable.Range(0, 8).Select(i => "t" + i).ToList(); var manifest = LibraryBake.Manifest(names, [], 60); var kinds = LibraryBake.Kinds([typeof(PickGame.PickClip).Assembly]);
  uint[] odd = [0, 1, 127, 128, 255, 256, 32767, 32768, 65535, 65536, 0x7FFFFFFF, 0x80000000, 0x80000001, 0xFFFFFFFE, 0xFFFFFFFF];
  var parts = new List<LibraryPart>();
  foreach (var n in names) {
   var d = (uint)r.Next(6, 40); var t = new TypedTimeline { Name = n, Duration = d, Loops = r.Next(4) != 0 };
   for (var k = r.Next(1, 4); k > 0; k--) { var track = new TypedTrack { Type = typeof(PickGame.PickTrack) is var _ ? typeof(TlNoSettings<PickGame.PickClip>) : null };
    for (var at = (uint)r.Next(3); at < d;) { var e = Math.Min(d, at + 1 + (uint)r.Next(9)); track.Clips.Add(new TypedClip { Type = typeof(PickGame.PickClip), Start = at, End = e, Data = Bytes(new PickGame.PickClip { P = r.Next(3) == 0 ? (uint)r.NextInt64(1L << 32) : odd[r.Next(odd.Length)], V = r.Next() }) }); at = e + (uint)r.Next(3); }
    if (track.Clips.Count > 0) t.Tracks.Add(track); }
   var tlb = LibraryBake.BakeTyped(t, manifest); parts.Add(new LibraryPart { Name = n, Tlb = tlb, Kinds = LibraryBake.KindPayload(n, tlb, kinds), Next = (ushort)LibraryAssembler.NextOf(tlb) }); }
  return LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default); }
 public static int Main(string[] args) {
  var hash = 17L; long dense = 0, total = 0;
  for (var seed = 0; seed < int.Parse(args[0]); seed++) {
   var lib = Library(new Random(seed)); const int N = 130;
   var a = new PickGame.Out[N]; var b = new PickGame.Out[N];
   using var wa = new TimelineWorld(lib); using var pa = new PlaybackTable(N, 6); using var ka = new KindStore(wa, pa);
   using var wb = new TimelineWorld(lib); using var pb = new PlaybackTable(N, 6); using var kb = new KindStore(wb, pb);
   typeof(KindStore).GetField("DenseEnabled", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(kb, false);
   for (var s = 0; s < 200; s++) {
    var forward = s % 60 < 50;
    foreach (var p in new[] { pa, pb }) { var r = new Random(seed * 1000 + s); if (s == 0) for (var e = 0; e < N; e++) for (var k = r.Next(1, 14); k > 0; k--) p.Start(e, (ushort)r.Next(1, 9), (ushort)r.Next(5)); else if (s % 9 == 0) p.Start(r.Next(N), (ushort)r.Next(1, 9)); }
    wa.Tick(pa, forward); wb.Tick(pb, forward);
    new PickGame.Picking { Out = a }.Run(wa, pa, forward); new PickGame.Picking { Out = b }.Run(wb, pb, forward);
    for (var e = 0; e < N; e++) { total++; if (pa.SystemView.IsDense(e)) dense++; }
    if (!MemoryMarshal.AsBytes<PickGame.Out>(a).SequenceEqual(MemoryMarshal.AsBytes<PickGame.Out>(b))) { for (var e = 0; e < N; e++) if (!a[e].Equals(b[e])) { Console.WriteLine($"DIFF seed {seed} step {s} entity {e}"); foreach (var f in typeof(PickGame.Out).GetFields()) Console.WriteLine($"  {f.Name} packed {f.GetValue(a[e])} exact {f.GetValue(b[e])}"); return 1; } }
   }
   foreach (var x in MemoryMarshal.Cast<PickGame.Out, int>(a)) hash = hash * 1000003 + x; }
  Console.WriteLine($"same, dense {dense} of {total}, hash {hash:X}"); return 0; } }
