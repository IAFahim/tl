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
        [Feeds(typeof(While<Shield>))] public static Shield Guard(in TlFrame<ShieldClip> frame) => new() { Strength = frame.Clip.Strength, Glow = frame.Clip.Glow + frame.Tick, Up = true };
    }

    public struct TrailTrack : ITlTrack<TrailClip>
    {
        [Feeds(typeof(TrailKind))] public static int Grow(in TlFrame<TrailClip> frame) => frame.Clip.By;
    }

    public struct HeatTrack : ITlTrack<HeatClip>
    {
        [Feeds(typeof(HeatKind))] public static float Warm(in TlFrame<HeatClip> frame) => frame.Clip.Rate * frame.Direction;
    }

    [TlState] public partial struct Life { public int Value; }
    [TlState] public partial struct Gold { public int Value; }
    [TlState] public partial struct Bank { public long Value; }
    [TlState] public partial struct Ore { public int Half; public int Hits; }
    [TlState] public partial struct Orbit { public double Angle; }
    [TlState] public partial struct Mix { public int Level, Seen, Peak, Now; }
    public struct BiteClip { public byte Damage; }
    public struct IncomeClip { public float Coins; }
    public struct DepositClip { public int Coins; }
    public struct DigClip { public int Amount; }
    public struct OrbitClip { public double Speed; public int Priority; }
    public struct ClearMixClip { public int Any; }
    public struct SetMixClip { public int To; }
    public struct BoostMixClip { public int By; }
    public struct DripMixClip { public int By; }
    public struct ShowMixClip { public int Peak; }
    public struct Turn { public double By; public int Priority; }

    [TlKind]
    public struct BiteKind
    {
        public static void Combine(ref byte total, in byte next) => total += next;
        public static void Apply(in byte total, ref Life life) => life.Value -= total;
    }

    [TlKind]
    public struct IncomeKind
    {
        public static void Combine(ref float total, in float next) => total += next;
        public static void Apply(in float total, ref Gold gold) => gold.Value += (int)total;
    }

    [TlKind]
    public struct DepositKind
    {
        public static void Combine(ref int total, in int next) => total += next;
        public static void Apply(in int total, ref Bank bank) => bank.Value += total;
    }

    [TlKind]
    public struct DigKind
    {
        public static void Combine(ref int total, in int next) => total += next;

        public static void Apply(in int total, ref Ore ore)
        {
            var half = total / 2;
            ore.Half += Math.Min(half, 9);
            if (total > 4) ore.Hits++;
        }
    }

    [TlKind]
    public struct OrbitKind
    {
        public static void Combine(ref Turn total, in Turn next) { if (next.Priority >= total.Priority) total = next; }
        public static void Apply(in Turn total, ref Orbit orbit) => orbit.Angle += total.By;
    }

    [TlKind]
    public struct ClearMix
    {
        public static void Combine(ref int total, in int next) => total = next;
        public static void Apply(in int total, ref Mix mix) => mix.Seen = 0;
    }

    [TlKind(Order = 1)]
    public struct SetMix
    {
        public static void Combine(ref int total, in int next) => total = next;
        public static void Apply(in int total, ref Mix mix) => mix.Level = total;
    }

    [TlKind(Accepts = KindEntries.Both, Order = 2)]
    public struct BoostMix
    {
        public static void Combine(ref int total, in int next) => total = Math.Max(total, next);
        public static void Apply(in int total, ref Mix mix) { mix.Level += total; mix.Seen |= 1; }
    }

    [TlKind(Accepts = KindEntries.Both, Order = 3)]
    public struct DripMix
    {
        public static void Combine(ref int total, in int next) => total += next;
        public static void Apply(in int total, ref Mix mix) { mix.Level += total; mix.Seen |= 2; }
    }

    [TlKind(Order = 4)]
    public struct ShowMix
    {
        public static void Combine(ref int total, in int next) => total = next;
        public static void Apply(in int total, ref Mix mix) => mix.Peak = total;
        public static void Idle(ref Mix mix) => mix.Peak = -1;
    }

    [TlKind(Order = 5, Sets = true)]
    public struct NowMix
    {
        public static void Combine(ref int total, in int next) => total = Math.Max(total, next);
        public static void Apply(in int total, ref Mix mix) => mix.Now = total;
        public static void Idle(ref Mix mix) => mix.Now = -1;
    }

    public struct BiteTrack : ITlTrack<BiteClip>
    {
        [Feeds(typeof(BiteKind))] public static byte Bite(in TlFrame<BiteClip> frame) => frame.Clip.Damage;
    }

    public struct IncomeTrack : ITlTrack<IncomeClip>
    {
        [Feeds(typeof(IncomeKind))] public static float Earn(in TlFrame<IncomeClip> frame) => frame.Clip.Coins;
    }

    public struct DepositTrack : ITlTrack<DepositClip>
    {
        [Feeds(typeof(DepositKind))] public static int Save(in TlFrame<DepositClip> frame) => frame.Clip.Coins;
    }

    public struct DigTrack : ITlTrack<DigClip>
    {
        [Feeds(typeof(DigKind))]
        public static int Dig(in TlFrame<DigClip> frame)
            => (frame.Flags & FrameFlags.Synthetic) != 0 && frame.Clip.Amount == 77 ? throw new InvalidOperationException("dug too late") : frame.Clip.Amount;
    }

    public struct OrbitTrack : ITlTrack<OrbitClip>
    {
        [Feeds(typeof(OrbitKind))] public static Turn Turn(in TlFrame<OrbitClip> frame) => new() { By = frame.Clip.Speed, Priority = frame.Clip.Priority };
    }

    public struct ClearMixTrack : ITlTrack<ClearMixClip>
    {
        [Feeds(typeof(ClearMix))] public static int Clear(in TlFrame<ClearMixClip> frame) => 1;
    }

    public struct SetMixTrack : ITlTrack<SetMixClip>
    {
        [Feeds(typeof(SetMix))] public static int Set(in TlFrame<SetMixClip> frame) => frame.Clip.To + frame.WithinClip % 3;
    }

    public struct BoostMixTrack : ITlTrack<BoostMixClip>
    {
        [Feeds(typeof(BoostMix))] public static int Boost(in TlFrame<BoostMixClip> frame) => frame.Clip.By + (frame.WithinClip & 1);
        [Pulse(typeof(BoostMix), On = ClipEvent.End)] public static int Last(in TlFrame<BoostMixClip> frame) => 2 * frame.Clip.By;
    }

    public struct DripMixTrack : ITlTrack<DripMixClip>
    {
        [Feeds(typeof(DripMix))] public static int Drip(in TlFrame<DripMixClip> frame) => frame.Direction * frame.Clip.By;
        [Pulse(typeof(DripMix), On = ClipEvent.Start)] public static int First(in TlFrame<DripMixClip> frame) => 10 * frame.Clip.By;
    }

    public struct ShowMixTrack : ITlTrack<ShowMixClip>
    {
        [Feeds(typeof(ShowMix))] public static int Show(in TlFrame<ShowMixClip> frame) => frame.Clip.Peak;
        [Feeds(typeof(NowMix))] public static int Now(in TlFrame<ShowMixClip> frame) => 100 * frame.Clip.Peak + frame.Tick;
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

    [TlState] public partial struct Purse { public int Value; }
    [TlState] public partial struct Fee { public int Value; }
    public struct TollClip { public int By; }
    public struct FeeClip { public int By; }

    [TlKind]
    public struct TollKind
    {
        public static void Combine(ref int total, in int next) => total = Math.Max(total, next);
        public static void Apply(in int total, ref Purse purse) => purse.Value = 100 / total;
    }

    [TlKind]
    public struct FeeKind
    {
        public static void Combine(ref int total, in int next) => total += next;
        public static void Apply(in int total, ref Fee fee) => fee.Value += 100 / total;
    }

    public struct TollTrack : ITlTrack<TollClip>
    {
        [Feeds(typeof(TollKind))] public static int Ask(in TlFrame<TollClip> frame) => frame.Clip.By;
    }

    public struct FeeTrack : ITlTrack<FeeClip>
    {
        [Feeds(typeof(FeeKind))] public static int Ask(in TlFrame<FeeClip> frame) => frame.Clip.By;
    }

    [TlState] public partial struct Tide { public int Value; }
    [TlState] public partial struct Mast { public int Value; }
    public struct TideClip { public int To; }
    public struct MastClip { public int To; }
    public struct RopeClip { public int By; }

    [TlKind]
    public struct TideKind
    {
        public static void Combine(ref int total, in int next) => total = next;
        public static void Apply(in int total, ref Tide tide) => tide.Value = total;
    }

    [TlKind(Order = 1)]
    public struct MastKind
    {
        public static void Combine(ref int total, in int next) => total = next;
        public static void Apply(in int total, ref Mast mast) => mast.Value = total;
    }

    [TlKind(Order = 2)]
    public struct RopeKind
    {
        public static void Combine(ref int total, in int next) => total = Math.Max(total, next);
        public static void Apply(in int total, ref Tide tide, ref Mast mast) { tide.Value += total; mast.Value += total; }
    }

    public struct TideTrack : ITlTrack<TideClip>
    {
        [Feeds(typeof(TideKind))] public static int Turn(in TlFrame<TideClip> frame) => frame.Clip.To;
    }

    public struct MastTrack : ITlTrack<MastClip>
    {
        [Feeds(typeof(MastKind))] public static int Raise(in TlFrame<MastClip> frame) => frame.Clip.To;
    }

    public struct RopeTrack : ITlTrack<RopeClip>
    {
        [Feeds(typeof(RopeKind))] public static int Pull(in TlFrame<RopeClip> frame) => frame.Clip.By;
    }

    [OnDemand]
    public partial struct HarborView
    {
        public Tide Tide;
        public Mast Mast;
    }

    [OnDemand]
    public partial struct TollView
    {
        public Life Life;
        public Purse Purse;
        public Fee Fee;
    }

    [OnDemand]
    public partial struct OreView
    {
        public Life Life;
        public Gold Gold;
        public Bank Bank;
        public Ore Ore;
        public Orbit Orbit;
    }

    [OnDemand]
    public partial struct MixView
    {
        public Mix Mix;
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
