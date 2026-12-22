#pragma warning disable
namespace Rv.Wall4
{
using System; using Tl; using System.Runtime.InteropServices;
public struct Out { public float X; } public struct Aux { public float F; public int I; public uint U; }
public struct Clip { public float V; public float W; } public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) => r = a; }
[TimelineKind] public struct K { public static void Combine(ref float total, in float next) => total += next; public static void Apply(in float v, in Aux a, ref Out o) { o.X = o.X * 0.5f + v * a.F; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex : ITrack<Tr, Clip> { [Feeds(typeof(K))] public static float E(in Frame<Tr, Clip> f) => f.Clip.V; }
[TimelineSystem] public ref partial struct Sys { public Span<Out> O; public ReadOnlySpan<Aux> A; }
public sealed unsafe class Go() : Game("Wall4", [typeof(Clip)], typeof(Tr))
{
    [DllImport("libc")] static extern void* mmap(void* at, nint size, int prot, int flags, int fd, nint offset);
    [DllImport("libc")] static extern int mprotect(void* at, nint size, int prot);
    Out* o; Aux* a; int n;
    static byte* Wall(int size) { var body = (size + 4095) / 4096 * 4096; var p = (byte*)mmap(null, body + 8192, 0, 0x22, -1, 0); mprotect(p + 4096, body, 3); return p + 4096 + body - size; }
    public override void Open(int count, int seed)
    {
        n = count; o = (Out*)Wall(n * sizeof(Out)); a = (Aux*)Wall(n * sizeof(Aux)); var r = new Random(seed * 31 + 7);
        for (var i = 0; i < n; i++) { o[i] = (Out)Library.Value(typeof(Out), r, 1); a[i] = (Aux)Library.Value(typeof(Aux), r, 1); }
    }
    public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { var s = new Sys { O = new(o, n), A = new(a, n) }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
    public override byte[] State() => new Span<byte>(o, n * sizeof(Out)).ToArray();
    public override string Show(int e) => Library.Text(o[e]);
}
}
namespace Rv.Wall8
{
using System; using Tl; using System.Runtime.InteropServices;
public struct Out { public float X, Y; } public struct Aux { public float F; public int I; public uint U; }
public struct Clip { public float V; public float W; } public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) => r = a; }
[TimelineKind] public struct K { public static void Combine(ref float total, in float next) => total += next; public static void Apply(in float v, in Aux a, ref Out o) { o.Y = o.X; o.X = v + a.I; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex : ITrack<Tr, Clip> { [Feeds(typeof(K))] public static float E(in Frame<Tr, Clip> f) => f.Clip.V; }
[TimelineSystem] public ref partial struct Sys { public Span<Out> O; public ReadOnlySpan<Aux> A; }
public sealed unsafe class Go() : Game("Wall8", [typeof(Clip)], typeof(Tr))
{
    [DllImport("libc")] static extern void* mmap(void* at, nint size, int prot, int flags, int fd, nint offset);
    [DllImport("libc")] static extern int mprotect(void* at, nint size, int prot);
    Out* o; Aux* a; int n;
    static byte* Wall(int size) { var body = (size + 4095) / 4096 * 4096; var p = (byte*)mmap(null, body + 8192, 0, 0x22, -1, 0); mprotect(p + 4096, body, 3); return p + 4096 + body - size; }
    public override void Open(int count, int seed)
    {
        n = count; o = (Out*)Wall(n * sizeof(Out)); a = (Aux*)Wall(n * sizeof(Aux)); var r = new Random(seed * 31 + 7);
        for (var i = 0; i < n; i++) { o[i] = (Out)Library.Value(typeof(Out), r, 1); a[i] = (Aux)Library.Value(typeof(Aux), r, 1); }
    }
    public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { var s = new Sys { O = new(o, n), A = new(a, n) }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
    public override byte[] State() => new Span<byte>(o, n * sizeof(Out)).ToArray();
    public override string Show(int e) => Library.Text(o[e]);
}
}
namespace Rv.Wall8i
{
using System; using Tl; using System.Runtime.InteropServices;
public struct Out { public int I; public uint U; } public struct Aux { public float F; public int I; public uint U; }
public struct Clip { public int V; public int W; } public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) => r = a; }
[TimelineKind] public struct K { public static void Combine(ref int total, in int next) => total += next; public static void Apply(in int v, in Aux a, ref Out o) { o.I = v - o.I; o.U -= 3; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex : ITrack<Tr, Clip> { [Feeds(typeof(K))] public static int E(in Frame<Tr, Clip> f) => f.Clip.V; }
[TimelineSystem] public ref partial struct Sys { public Span<Out> O; public ReadOnlySpan<Aux> A; }
public sealed unsafe class Go() : Game("Wall8i", [typeof(Clip)], typeof(Tr))
{
    [DllImport("libc")] static extern void* mmap(void* at, nint size, int prot, int flags, int fd, nint offset);
    [DllImport("libc")] static extern int mprotect(void* at, nint size, int prot);
    Out* o; Aux* a; int n;
    static byte* Wall(int size) { var body = (size + 4095) / 4096 * 4096; var p = (byte*)mmap(null, body + 8192, 0, 0x22, -1, 0); mprotect(p + 4096, body, 3); return p + 4096 + body - size; }
    public override void Open(int count, int seed)
    {
        n = count; o = (Out*)Wall(n * sizeof(Out)); a = (Aux*)Wall(n * sizeof(Aux)); var r = new Random(seed * 31 + 7);
        for (var i = 0; i < n; i++) { o[i] = (Out)Library.Value(typeof(Out), r, 1); a[i] = (Aux)Library.Value(typeof(Aux), r, 1); }
    }
    public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { var s = new Sys { O = new(o, n), A = new(a, n) }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
    public override byte[] State() => new Span<byte>(o, n * sizeof(Out)).ToArray();
    public override string Show(int e) => Library.Text(o[e]);
}
}
namespace Rv.Wall12
{
using System; using Tl; using System.Runtime.InteropServices;
public struct Out { public float X, Y, Z; } public struct Aux { public float F; public int I; public uint U; }
public struct Clip { public float V; public float W; } public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) => r = a; }
[TimelineKind] public struct K { public static void Combine(ref float total, in float next) => total += next; public static void Apply(in float v, in Aux a, ref Out o) { o.Z += v; o.X = o.Z * a.F; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex : ITrack<Tr, Clip> { [Feeds(typeof(K))] public static float E(in Frame<Tr, Clip> f) => f.Clip.V; }
[TimelineSystem] public ref partial struct Sys { public Span<Out> O; public ReadOnlySpan<Aux> A; }
public sealed unsafe class Go() : Game("Wall12", [typeof(Clip)], typeof(Tr))
{
    [DllImport("libc")] static extern void* mmap(void* at, nint size, int prot, int flags, int fd, nint offset);
    [DllImport("libc")] static extern int mprotect(void* at, nint size, int prot);
    Out* o; Aux* a; int n;
    static byte* Wall(int size) { var body = (size + 4095) / 4096 * 4096; var p = (byte*)mmap(null, body + 8192, 0, 0x22, -1, 0); mprotect(p + 4096, body, 3); return p + 4096 + body - size; }
    public override void Open(int count, int seed)
    {
        n = count; o = (Out*)Wall(n * sizeof(Out)); a = (Aux*)Wall(n * sizeof(Aux)); var r = new Random(seed * 31 + 7);
        for (var i = 0; i < n; i++) { o[i] = (Out)Library.Value(typeof(Out), r, 1); a[i] = (Aux)Library.Value(typeof(Aux), r, 1); }
    }
    public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { var s = new Sys { O = new(o, n), A = new(a, n) }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
    public override byte[] State() => new Span<byte>(o, n * sizeof(Out)).ToArray();
    public override string Show(int e) => Library.Text(o[e]);
}
}
namespace Rv.Wall16
{
using System; using Tl; using System.Runtime.InteropServices;
public struct Out { public long L; public int I; public float F; } public struct Aux { public float F; public int I; public uint U; }
public struct Clip { public int V; public int W; } public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) => r = a; }
[TimelineKind] public struct K { public static void Combine(ref int total, in int next) => total = Math.Max(total, next); public static void Apply(in int v, in Aux a, ref Out o) { o.I = Math.Max(o.I, v); o.F = v; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex : ITrack<Tr, Clip> { [Feeds(typeof(K))] public static int E(in Frame<Tr, Clip> f) => f.Clip.V; }
[TimelineSystem] public ref partial struct Sys { public Span<Out> O; public ReadOnlySpan<Aux> A; }
public sealed unsafe class Go() : Game("Wall16", [typeof(Clip)], typeof(Tr))
{
    [DllImport("libc")] static extern void* mmap(void* at, nint size, int prot, int flags, int fd, nint offset);
    [DllImport("libc")] static extern int mprotect(void* at, nint size, int prot);
    Out* o; Aux* a; int n;
    static byte* Wall(int size) { var body = (size + 4095) / 4096 * 4096; var p = (byte*)mmap(null, body + 8192, 0, 0x22, -1, 0); mprotect(p + 4096, body, 3); return p + 4096 + body - size; }
    public override void Open(int count, int seed)
    {
        n = count; o = (Out*)Wall(n * sizeof(Out)); a = (Aux*)Wall(n * sizeof(Aux)); var r = new Random(seed * 31 + 7);
        for (var i = 0; i < n; i++) { o[i] = (Out)Library.Value(typeof(Out), r, 1); a[i] = (Aux)Library.Value(typeof(Aux), r, 1); }
    }
    public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { var s = new Sys { O = new(o, n), A = new(a, n) }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
    public override byte[] State() => new Span<byte>(o, n * sizeof(Out)).ToArray();
    public override string Show(int e) => Library.Text(o[e]);
}
}
namespace Rv.Wall28
{
using System; using Tl; using System.Runtime.InteropServices;
public struct Out { public float A, B, C, D, E, F, X; } public struct Aux { public float F; public int I; public uint U; }
public struct Clip { public float V; public float W; } public struct Tr : IBlend<Clip> { public float S; public void Blend(in Clip a, in Clip b, float t, out Clip r) => r = a; }
[TimelineKind] public struct K { public static void Combine(ref float total, in float next) => total += next; public static void Apply(in float v, in Aux a, ref Out o) { o.X = v; o.A -= v; } }
[TimelineSystemMember(typeof(Sys))] public struct Ex : ITrack<Tr, Clip> { [Feeds(typeof(K))] public static float E(in Frame<Tr, Clip> f) => f.Clip.V; }
[TimelineSystem] public ref partial struct Sys { public Span<Out> O; public ReadOnlySpan<Aux> A; }
public sealed unsafe class Go() : Game("Wall28", [typeof(Clip)], typeof(Tr))
{
    [DllImport("libc")] static extern void* mmap(void* at, nint size, int prot, int flags, int fd, nint offset);
    [DllImport("libc")] static extern int mprotect(void* at, nint size, int prot);
    Out* o; Aux* a; int n;
    static byte* Wall(int size) { var body = (size + 4095) / 4096 * 4096; var p = (byte*)mmap(null, body + 8192, 0, 0x22, -1, 0); mprotect(p + 4096, body, 3); return p + 4096 + body - size; }
    public override void Open(int count, int seed)
    {
        n = count; o = (Out*)Wall(n * sizeof(Out)); a = (Aux*)Wall(n * sizeof(Aux)); var r = new Random(seed * 31 + 7);
        for (var i = 0; i < n; i++) { o[i] = (Out)Library.Value(typeof(Out), r, 1); a[i] = (Aux)Library.Value(typeof(Aux), r, 1); }
    }
    public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { var s = new Sys { O = new(o, n), A = new(a, n) }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
    public override byte[] State() => new Span<byte>(o, n * sizeof(Out)).ToArray();
    public override string Show(int e) => Library.Text(o[e]);
}
}
namespace Rv { public static partial class Games { public static IEnumerable<Game> All => [new Rv.Wall4.Go(), new Rv.Wall8.Go(), new Rv.Wall8i.Go(), new Rv.Wall12.Go(), new Rv.Wall16.Go(), new Rv.Wall28.Go()]; } }
