namespace Tl.Pack.Stats
{
    [TlState]
    public partial struct Health
    {
        public int Value;
#pragma warning disable TLGEN114
        public int Max;
#pragma warning restore TLGEN114
    }

    [TlState]
    public partial struct Attack
    {
        public int Base;
        public int Bonus;
        public int Value => Base + Bonus;
    }

    [TlClip("Stats/Hit")]
    public struct HitClip
    {
        [System.ComponentModel.DefaultValue(1), System.ComponentModel.Description("Health points per hit or heal.")]
        public int Amount;
    }

    [TlClip("Stats/Heal")]
    public struct HealClip
    {
        [System.ComponentModel.DefaultValue(1), System.ComponentModel.Description("Health points per hit or heal.")]
        public int Amount;
    }

    [TlClip("Stats/Poison")]
    public struct PoisonClip
    {
        [System.ComponentModel.DefaultValue(1), System.ComponentModel.Description("Damage per hit. The first hit lands on the first tick of the clip.")]
        public int Amount;
        [System.ComponentModel.DefaultValue(30), System.ComponentModel.Description("Interval in ticks (30 ticks = 0.5 seconds at 60 Hz). Zero disables damage.")]
        public int Every;
    }

    [TlClip("Stats/Buff")]
    public struct BuffClip
    {
        [System.ComponentModel.DefaultValue(1), System.ComponentModel.Description("Attack points added while active.")]
        public int AttackBonus;
    }

    [TlKind(Accepts = KindEntries.Both, GamePulses = 8)]
    public struct StatsDamage
    {
        public static void Combine(ref int total, in int next) => total += next;
        public static void Apply(in int total, ref Health health) => health.Value -= total;
    }

    [TlKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
    public struct StatsAttackBonus
    {
        public static void Apply(in int delta, ref Attack attack) => attack.Bonus += delta;
    }

    public struct HitTrack : ITlTrack<HitClip>
    {
        [Pulse(typeof(StatsDamage), On = ClipEvent.Start)]
        public static int Hit(in TlFrame<HitClip> frame) => frame.Direction * frame.Clip.Amount;
    }

    public struct HealTrack : ITlTrack<HealClip>
    {
        [Pulse(typeof(StatsDamage), On = ClipEvent.Start)]
        public static int Heal(in TlFrame<HealClip> frame) => -frame.Direction * frame.Clip.Amount;
    }

    public struct PoisonTrack : ITlTrack<PoisonClip>
    {
        [Feeds(typeof(StatsDamage))]
        public static int Tick(in TlFrame<PoisonClip> frame) => frame.Clip.Every > 0 && frame.WithinClip % frame.Clip.Every == 0 ? frame.Direction * frame.Clip.Amount : 0;
    }

    public struct BuffTrack : ITlTrack<BuffClip>
    {
        [Pulse(typeof(StatsAttackBonus), On = ClipEvent.Start)]
        public static int Gain(in TlFrame<BuffClip> frame) => frame.Direction * frame.Clip.AttackBonus;

        [Pulse(typeof(StatsAttackBonus), On = ClipEvent.End)]
        public static int Lose(in TlFrame<BuffClip> frame) => -frame.Direction * frame.Clip.AttackBonus;
    }
}
