using System.Runtime.InteropServices;
using Tl;
namespace KernE2E;

public struct Stats { public int Top; public int Chosen; public float Rise; public int Sum; }

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct Tight { public byte Before; public int Sum; public byte A, B, C; }

public struct PeakClip { public int Top; }

[TimelineSystemMember(typeof(PeakSystem))]
public struct PeakTrack : ITlTrack<PeakClip>
{
    [Feeds(typeof(Top))] public static int Reach(in TlFrame<PeakClip> f) => f.Clip.Top;
}

[TimelineKind(Combine = KindCombine.Max)]
public struct Top
{
    public static void Combine(ref int total, in int next) => total = Math.Max(total, next);
    public static void Apply(in int total, ref Stats stats) => stats.Top = total;
}

[TimelineSystem]
public ref partial struct PeakSystem { public Span<Stats> Stats; }

public struct Order { public int Priority; public int Value; public long A, B, C, D, E, F; }

public struct OrderClip { public int Priority; public int Value; }

[TimelineSystemMember(typeof(OrderSystem))]
public struct OrderTrack : ITlTrack<OrderClip>
{
    [Feeds(typeof(Chosen))] public static Order Give(in TlFrame<OrderClip> f) => new() { Priority = f.Clip.Priority, Value = f.Clip.Value, A = 1 };
}

[TimelineKind(Combine = KindCombine.Pick, Priority = nameof(Order.Priority))]
public struct Chosen
{
    public static void Combine(ref Order total, in Order next) { if (next.Priority >= total.Priority) total = next; }
    public static void Apply(in Order total, ref Stats stats) => stats.Chosen = total.Value;
}

[TimelineSystem]
public ref partial struct OrderSystem { public Span<Stats> Stats; }

public struct RiseClip { public float Height; }

[TimelineSystemMember(typeof(RiseSystem))]
public struct RiseTrack : ITlTrack<RiseClip>
{
    [Feeds(typeof(Rise))] public static float Lift(in TlFrame<RiseClip> f) => f.Clip.Height;
}

[TimelineKind]
public struct Rise
{
    public static void Combine(ref float total, in float next) => total += next;
    public static void Apply(in float total, ref Stats stats) => stats.Rise = total;
}

[TimelineSystem]
public ref partial struct RiseSystem { public Span<Stats> Stats; }

public struct GrainClip { public int Amount; }

[TimelineSystemMember(typeof(GrainSystem))]
public struct GrainTrack : ITlTrack<GrainClip>
{
    [Feeds(typeof(Grain))] public static int Add(in TlFrame<GrainClip> f) => f.Clip.Amount;
}

[TimelineKind(Combine = KindCombine.Sum)]
public struct Grain
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Tight tight) => tight.Sum += total;
}

[TimelineSystem]
public ref partial struct GrainSystem { public Span<Tight> Tight; }
