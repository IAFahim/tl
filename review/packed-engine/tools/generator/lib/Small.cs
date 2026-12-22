using System;
using Tl;
namespace Small
{
    public struct Health { public int Value; public float Heat; }
    public struct Pose { public float X, Y; }
    public struct Power { public float Factor; }
    public struct Best { public float Speed; public int Priority; }
    public struct Clip { public float Speed; public int Damage; public int Priority; }
    public struct Track : IBlend<Clip> { public float Scale; public void Blend(in Clip a, in Clip b, float t, out Clip r) { r = a; r.Speed = a.Speed + (b.Speed - a.Speed) * t; } }
    [TimelineKind(Order = 0)] public struct Move { public static void Combine(ref Best total, in Best next) { if (next.Priority >= total.Priority) total = next; } public static void Apply(in Best v, in Power power, ref Pose pose) { pose.X += v.Speed * power.Factor; } }
    [TimelineKind(Order = 1)] public struct Warm { public static void Combine(ref float total, in float next) => total += next; public static void Apply(in float v, ref Health h) => h.Heat = v; public static void Idle(ref Health h) => h.Heat = 0; }
    [TimelineKind(Order = 2, Accepts = KindEntries.Pulses)] public struct Hurt { public static void Combine(ref int total, in int next) => total += next; public static void Apply(in int v, ref Health h) => h.Value -= v; }
    [TimelineKind(Order = 3, Mode = KindMode.Each)] public struct Drift { public static void Apply(in float v, ref Pose pose) { pose.Y = pose.Y * 0.5f + v; } }
    [TimelineKind(Order = 4)] public struct Aim { public static void Combine(ref int total, in int next) => total = Math.Max(total, next); public static void Apply(in int v, ref Health h) => h.Value = Math.Max(h.Value, v); }
    [TimelineSystemMember(typeof(GameSystem))] public struct Walk : ITrack<Track, Clip>
    {
        [Feeds(typeof(Move))] public static Best M(in Frame<Track, Clip> f) { return new Best { Speed = f.Clip.Speed * f.Track.Scale, Priority = f.Clip.Priority }; }
        [Feeds(typeof(Warm))] public static float W(in Frame<Track, Clip> f) => f.Clip.Speed;
        [Pulse(typeof(Hurt), On = ClipEvent.Start)] public static int H(in Frame<Track, Clip> f) => f.Clip.Damage;
        [Feeds(typeof(Drift))] public static float D(in Frame<Track, Clip> f, in Power p) => f.Clip.Speed * p.Factor;
        [Feeds(typeof(Aim))] public static int A(in Frame<Track, Clip> f) => f.Clip.Damage;
    }
    [TimelineSystem] public ref partial struct GameSystem { public Span<Health> Health; public Span<Pose> Pose; public ReadOnlySpan<Power> Power; }
}
