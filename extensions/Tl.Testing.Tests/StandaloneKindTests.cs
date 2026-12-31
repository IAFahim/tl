using Tl.Pack.Stats;
using Xunit;
using HitPoints = Tl.Pack.Stats.Health;

namespace Tl.Testing.Tests;

public sealed class StandaloneKindTests
{
    [GoesBack(typeof(Healing), typeof(Health))]
    static void HealsFromTheHost(Stage stage) => stage
        .Give(new Health { Value = 100 })
        .EachTick(static (world, players, kinds, forward) =>
        {
            var total = 0;
            Healing.Combine(ref total, 5);
            Healing.Apply(forward ? total : -total, ref kinds.Column<Health>()[0]);
        });

    [GoesBack(typeof(RelayClip), typeof(Health))]
    static void Relays(Stage stage) => stage.Play(new RelayClip { Heals = 5 });

    [GoesBack(typeof(HealingThroughAGeneric), typeof(Health))]
    static void RelaysThroughAGeneric(Stage stage) => Relays(stage);

    [GoesBack(typeof(HealingThroughADelegate), typeof(Health))]
    static void RelaysThroughADelegate(Stage stage) => Relays(stage);

    static string Check(Type kind, Action<Stage> sample)
        => string.Join("\n", GoesBack.Check(sample, new GoesBackAttribute(kind, typeof(Health))));

    [Fact]
    public void AKindThatNothingFeedsOrCallsCannotBorrowAClipsChange()
    {
        Assert.Contains("the sample never plays Healing, so nothing was proven", Check(typeof(Healing), static stage => stage.Play(new SummonClip { Heals = 5 })));
        Assert.Contains("the sample never plays Relaying, so nothing was proven", Check(typeof(Relaying), static stage => stage.Play(new SummonClip { Heals = 5 })));
        Assert.Empty(Check(typeof(SummonClip), static stage => stage.Play(new SummonClip { Heals = 5 })));
    }

    [Fact]
    public void AKindThatThePlayedClipFeedsHasAProof() => Assert.Empty(Check(typeof(Summoning), static stage => stage.Play(new SummonClip { Heals = 5 })));

    [Fact]
    public void AKindOfAnotherLibraryNeedsAClipThatFeedsIt()
    {
        static string Damage(Action<Stage> sample) => string.Join("\n", GoesBack.Check(sample, new GoesBackAttribute(typeof(StatsDamage), typeof(HitPoints), typeof(Attack))));
        Assert.DoesNotContain("never plays", Damage(static stage => stage.Play(new HitClip { Amount = 3 })));
        Assert.Contains("the sample never plays StatsDamage, so nothing was proven", Damage(static stage => stage.Play(new BuffClip { AttackBonus = 3 })));
    }

    [Theory]
    [InlineData(typeof(Relaying))]
    [InlineData(typeof(Healing))]
    [InlineData(typeof(HealingThroughAGeneric))]
    [InlineData(typeof(HealingThroughADelegate))]
    public void AKindThatAnotherKindCallsHasAProof(Type kind) => Assert.Empty(Check(kind, Relays));

    [Fact]
    public void AKindThatTheHostCallsHasAProof() => Assert.Empty(GoesBack.Check(Assert.Single(GoesBack.Samples(typeof(StandaloneKindTests).Assembly), static one => one.Name == nameof(HealsFromTheHost))));

    [Fact]
    public void AKindThatTheHostCallsWithoutADirectionFails()
        => Assert.Contains("Health.Value", Check(typeof(Healing), static stage => stage.EachTick(static (world, players, kinds, forward) => Healing.Apply(5, ref kinds.Column<Health>()[0]))));
}

[TlKind(Accepts = KindEntries.Pulses, GamePulses = 2, Order = 2)]
public struct Healing
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Health health) => health.Value += total;
}

[TlKind(Accepts = KindEntries.Pulses, GamePulses = 2, Order = 3)]
public struct HealingThroughAGeneric : IHeal
{
    public static void Apply(in int total, ref Health health) => health.Value += total;
    public static void Combine(ref int total, in int next) => total += next;
    static void IHeal.Heal(int total, ref Health health) => Apply(total, ref health);
}

[TlKind(Accepts = KindEntries.Pulses, GamePulses = 2, Order = 4)]
public struct HealingThroughADelegate
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Health health) => health.Value += total;
}

public interface IHeal
{
    static abstract void Heal(int total, ref Health health);
}

static class Heals
{
    public delegate void Healer(in int total, ref Health health);

    public static readonly Healer Stored = HealingThroughADelegate.Apply;

    public static void With<T>(int total, ref Health health) where T : IHeal => T.Heal(total, ref health);
}

[TlClip("Sample/Relay")]
public struct RelayClip
{
    public int Heals;
}

public struct RelayTrack : ITlTrack<RelayClip>
{
    [Feeds(typeof(Relaying))]
    public static int Heal(in TlFrame<RelayClip> frame) => frame.Direction * frame.Clip.Heals;
}

[TlKind(Order = 5)]
public struct Relaying
{
    public static void Combine(ref int total, in int next) => Healing.Combine(ref total, next);

    public static void Apply(in int total, ref Health health)
    {
        Healing.Apply(total, ref health);
        Heals.With<HealingThroughAGeneric>(total, ref health);
        Heals.Stored(total, ref health);
    }
}
