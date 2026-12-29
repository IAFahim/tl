using System.Reflection;
using Xunit;

namespace Tl.Testing.Tests;

public sealed class GoesBackTests
{
    static readonly Assembly Here = typeof(GoesBackTests).Assembly;

    [GoesBack(typeof(SummonClip), typeof(Health), typeof(Pack), typeof(Wolf))]
    static void Summons(Stage stage) => Summon(stage, Fault.None, false);

    static void Summon(Stage stage, Fault fault, bool leavesWolvesBehind)
    {
        var wolves = new Wolves { LeavesThemBehind = leavesWolvesBehind };
        stage.Give(new Health { Value = 100 })
            .Keep(wolves.All)
            .Play(new SummonClip { Heals = 5, Wolves = 2, Fault = fault })
            .EachTick((world, players, kinds, forward) =>
            {
                new Tl.Generated.TlAuto_Tl_Testing_Tests().Run(world, players, forward);
                wolves.Follow(kinds.Column<Pack>());
            });
    }

    [GoesBack(typeof(GlowClip), typeof(Glow), typeof(Shield))]
    static void Glows(Stage stage) => stage.Play(new GlowClip { Strength = 3f });

    static IReadOnlyList<string> CheckWith(Fault fault, bool leavesWolvesBehind = false)
        => GoesBack.Check(stage => Summon(stage, fault, leavesWolvesBehind), new GoesBackAttribute(typeof(SummonClip), typeof(Health)));

    [Fact]
    public void AClipThatUndoesItselfPasses() => Assert.Empty(GoesBack.Check(Assert.Single(GoesBack.Samples(Here), static sample => sample.Name == nameof(Summons))));

    [Fact]
    public void AValueThatIsSetWhileItsClipIsOnComesBackOnTheSameTick()
        => Assert.Empty(GoesBack.Check(static stage => stage.Play(new GlowClip { Strength = 3f }), new GoesBackAttribute(typeof(GlowClip), typeof(Glow), typeof(Shield))));

    [Fact]
    public void ALibrarysOwnSystemsRunWithoutBeingNamed()
        => Assert.Empty(GoesBack.Check(static stage => stage.Play(new SummonClip { Heals = 5 }), new GoesBackAttribute(typeof(SummonClip), typeof(Health))));

    [Theory]
    [InlineData(Fault.KeepsTheHealth, "Health.Value")]
    [InlineData(Fault.KeepsTheHealthOnTheFirstTick, "Health.Value")]
    [InlineData(Fault.KeepsTheHealthOnTheLastTick, "Health.Value")]
    [InlineData(Fault.ChangesAFieldNobodyLooksAt, "Pack.Seen")]
    public void AClipThatLeavesSomethingBehindFails(Fault fault, string expected)
        => Assert.Contains(expected, Assert.Single(CheckWith(fault), static one => one.StartsWith("SummonClip played backward:", StringComparison.Ordinal)));

    [Fact]
    public void SomethingSpawnedThatStaysFails()
        => Assert.Contains("Wolf.", Assert.Single(CheckWith(Fault.None, true), static one => one.StartsWith("SummonClip played backward:", StringComparison.Ordinal)));

    [Fact]
    public void AClipThatChangesNothingProvesNothing()
        => Assert.Contains("Health never changed", string.Join("\n", GoesBack.Check(static stage => stage.Play(new SummonClip()), new GoesBackAttribute(typeof(SummonClip), typeof(Health)))));

    [Fact]
    public void ASampleThatForgetsItsClipProvesNothing()
        => Assert.Contains("never plays SummonClip", string.Join("\n", GoesBack.Check(static stage => stage.EachTick(static (_, _, _, _) => { }), new GoesBackAttribute(typeof(SummonClip), typeof(Health)))));

    [Fact]
    public void AClipWithoutAProofIsNamed()
    {
        Assert.Empty(GoesBack.Missing([Here], GoesBack.Samples(Here)));
        var missing = GoesBack.Missing([Here], []);
        Assert.Equal(2, missing.Count);
        Assert.Contains(missing, static one => one.Contains("GlowClip", StringComparison.Ordinal));
        Assert.Contains(missing, static one => one.Contains("SummonClip", StringComparison.Ordinal));
    }

    [Fact]
    public void TlAddsTheTestsItself()
    {
        var added = Here.GetType("Tl.Generated.Tl_Testing_Tests.EveryClipGoesBack")!;
        var cases = (IEnumerable<object[]>)added.GetMethod("Cases")!.Invoke(null, null)!;
        var names = cases.Select(static one => (string)one[0]).ToList();
        Assert.Equal(10, names.Count);
        Assert.Contains("every clip has a proof", names);
        Assert.Contains("SummonClip in GoesBackTests.Summons", names);
    }
}
