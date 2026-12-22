using Tl;

namespace Arena
{
    [TlState] public partial struct Rage { public int Level; public int Peak; }
    [TlState] public partial struct Score { public int Points; public float Bonus; }
    [TlState] public partial struct Stance { public int Kind; public float Lean; }
    [TlState] public partial struct Shield { public int Strength; public float Glow; public bool Up; }
    [TlState] public partial struct Trail { public int Length; public byte Seen; }
    [TlState] public partial struct Heat { public float Value; }

    public struct RageClip { public int Gain; }
    public struct ScoreClip { public int Points; public float Bonus; }
    public struct StanceClip { public int Kind; public float Lean; }
    public struct ShieldClip { public int Strength; public float Glow; }
    public struct TrailClip { public int By; }
    public struct HeatClip { public float Rate; }

    [TlKind(Accepts = KindEntries.Both)]
    public struct RageKind
    {
        public static void Combine(ref int total, in int next) => total = Math.Max(total, next);
        public static void Apply(in int total, ref Rage rage) => rage.Level += total;
    }

    [TlKind(Accepts = KindEntries.Both, Order = 2)]
    public struct TrailKind
    {
        public static void Combine(ref int total, in int next) => total += next;
        public static void Apply(in int total, ref Trail trail) { trail.Length += total; trail.Seen |= 1; }
    }

    [TlKind]
    public struct HeatKind
    {
        public static void Combine(ref float total, in float next) => total += next;
        public static void Apply(in float total, ref Heat heat) => heat.Value += total;
    }

    public struct RageTrack : ITlTrack<RageClip>
    {
        [Feeds(typeof(RageKind))] public static int Burn(in TlFrame<RageClip> frame) => frame.Direction * (frame.Clip.Gain + (frame.WithinClip & 1));
        [Pulse(typeof(RageKind), On = ClipEvent.Start)] public static int Burst(in TlFrame<RageClip> frame) => frame.Clip.Gain * 3;
    }

    public struct ScoreTrack : ITlTrack<ScoreClip>
    {
        [Pulse(typeof(Sum<Score>), On = ClipEvent.Start)] public static Score Gain(in TlFrame<ScoreClip> frame) => new() { Points = frame.Direction * frame.Clip.Points, Bonus = frame.Clip.Bonus };
        [Feeds(typeof(Sum<Score>))] public static Score Drip(in TlFrame<ScoreClip> frame) => new() { Points = 1, Bonus = 0.5f };
        [Pulse(typeof(Sum<Score>), On = ClipEvent.End)] public static Score Finish(in TlFrame<ScoreClip> frame) => new() { Points = (frame.Flags & FrameFlags.Interrupted) != 0 ? 100 : (frame.Flags & FrameFlags.Synthetic) != 0 ? 1000 : 10 };
    }

    public struct StanceTrack : ITlTrack<StanceClip>
    {
        [Feeds(typeof(Set<Stance>))] public static Stance Hold(in TlFrame<StanceClip> frame) => new() { Kind = frame.Clip.Kind + (frame.IsBackward ? 100 : 0) + ((frame.Flags & FrameFlags.Synthetic) != 0 ? 1000 : 0), Lean = frame.Clip.Lean * frame.WithinClip };
    }

    public struct ShieldTrack : ITlTrack<ShieldClip>
    {
        [Feeds(typeof(While<Shield>))] public static Shield Guard(in TlFrame<ShieldClip> frame) => new() { Strength = frame.Clip.Strength, Glow = frame.Clip.Glow, Up = true };
    }

    public struct TrailTrack : ITlTrack<TrailClip>
    {
        [Feeds(typeof(TrailKind))] public static int Grow(in TlFrame<TrailClip> frame) => frame.Clip.By;
    }

    public struct HeatTrack : ITlTrack<HeatClip>
    {
        [Feeds(typeof(HeatKind))] public static float Warm(in TlFrame<HeatClip> frame) => frame.Clip.Rate * frame.Direction;
    }

    [TlState] public partial struct Capped { public int Value; }
    [TlState] public partial struct Fuel { public int Value; }
    [TlState] public partial struct Spent { public int Value; }
    public struct CappedClip { public int Gain; }
    public struct FuelClip { public int Gain; }

    [TlKind]
    public struct CappedKind
    {
        public static void Combine(ref int total, in int next) => total += next;
        public static void Apply(in int total, ref Capped capped) => capped.Value = Math.Min(20, capped.Value + total);
    }

    [TlKind]
    public struct FuelKind
    {
        public static void Combine(ref int total, in int next) => total += next;
        public static void Apply(in int total, ref Fuel fuel) => fuel.Value += total;
    }

    [TlKind]
    public struct SpentKind
    {
        public static void Combine(ref int total, in int next) => total += next;
        public static void Apply(in int total, in Fuel fuel, ref Spent spent) => spent.Value += total * fuel.Value;
    }

    public struct CappedTrack : ITlTrack<CappedClip>
    {
        [Feeds(typeof(CappedKind))] public static int Gain(in TlFrame<CappedClip> frame) => frame.Clip.Gain;
    }

    public struct FuelTrack : ITlTrack<FuelClip>
    {
        [Feeds(typeof(FuelKind))] public static int Gain(in TlFrame<FuelClip> frame) => frame.Clip.Gain;
        [Feeds(typeof(SpentKind))] public static int Spend(in TlFrame<FuelClip> frame) => 1;
    }

    [TlState] public partial struct Height { public int Value; }
    public struct LiftClip { public int To; }
    public struct ClimbClip { public int By; }

    [TlKind]
    public struct LiftKind
    {
        public static void Combine(ref int total, in int next) => total = next;
        public static void Apply(in int total, ref Height height) => height.Value = total;
    }

    [TlKind(Accepts = KindEntries.Both, Order = 1)]
    public struct ClimbKind
    {
        public static void Combine(ref int total, in int next) => total += next;
        public static void Apply(in int total, ref Height height) => height.Value += total;
    }

    public struct LiftTrack : ITlTrack<LiftClip>
    {
        [Feeds(typeof(LiftKind))] public static int Lift(in TlFrame<LiftClip> frame) => frame.Clip.To + frame.WithinClip;
    }

    public struct ClimbTrack : ITlTrack<ClimbClip>
    {
        [Feeds(typeof(ClimbKind))] public static int Climb(in TlFrame<ClimbClip> frame) => (frame.Flags & FrameFlags.Synthetic) != 0 ? 1000 : frame.Clip.By;
        [Pulse(typeof(ClimbKind), On = ClipEvent.End)] public static int Top(in TlFrame<ClimbClip> frame) => 10 * frame.Clip.By;
    }

    [OnDemand]
    public partial struct CappedView
    {
        public Capped Capped;
    }

    [OnDemand]
    public partial struct FuelView
    {
        public Fuel Fuel;
        public Spent Spent;
    }

    [OnDemand]
    public partial struct ArenaView
    {
        public Rage Rage;
        public Score Score;
        public Stance Stance;
        public Shield Shield;
        public Trail Trail;
        public Heat Heat;
    }

    [OnDemand]
    public partial struct PureView
    {
        public KindPure.Motion Motion;
        public KindPure.Health Health;
        public KindPure.Stamina Stamina;
        public KindPure.WalkStat Walk;
        public KindPure.JumpPower Jump;
    }

    [OnDemand]
    public partial struct PackView
    {
        public Tl.Pack.Force.Force Force;
        public Tl.Pack.Influence.Emission Emission;
        public Tl.Pack.Inventory.Bag Bag;
        public Tl.Pack.Stats.Health Health;
        public Tl.Pack.Stats.Attack Attack;
        public Tl.Pack.Motion.Tint Tint;
    }

    [OnDemand]
    public partial struct PoseView
    {
        public Tl.Pack.Motion.Pose Pose;
        public Height Height;
    }
}
