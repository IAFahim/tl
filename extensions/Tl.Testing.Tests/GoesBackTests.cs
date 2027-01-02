using System.Reflection;
using Xunit;

namespace Tl.Testing.Tests;

public sealed class GoesBackTests
{
    static readonly Assembly Here = typeof(GoesBackTests).Assembly;

    [GoesBack(typeof(SummonClip), typeof(Health), typeof(Pack), typeof(Wolf))]
    static void Summons(Stage stage) => Summon(stage, Fault.None, false);

    [GoesBack(typeof(MaxClip), typeof(MaxLevel), Mode = GoesBackMode.Recorded)]
    static void RecordsMax(Stage stage) => Max(stage, 2);

    [GoesBack(typeof(BeepClip), typeof(Events<Beep>))]
    static void Beeps(Stage stage) => stage.Play(new BeepClip { Code = 3 });

    [GoesBack(typeof(BeepWithMaximumClip), typeof(Events<Beep>))]
    static void BeepsWithMaximum(Stage stage) => stage.Play(new BeepWithMaximumClip { Code = 3, RequiresCue = true, SeededCue = 1 });

    [Fact]
    public void AnEventOnlyClipHasAProof()
    {
        var sample = Assert.Single(GoesBack.Samples(Here), static one => one.Name == nameof(Beeps));
        Assert.Empty(GoesBack.Check(sample));
    }

    [Theory]
    [InlineData(BeepBehavior.Silent)]
    [InlineData(BeepBehavior.OtherEvent)]
    public void TheDeclaredEventMustActuallyBeRaised(BeepBehavior behavior)
    {
        var found = GoesBack.Check(stage => stage.Play(new BeepClip { Code = 3, Behavior = behavior }),
            new GoesBackAttribute(typeof(BeepClip), typeof(Events<Beep>)));
        Assert.Contains("additional forward event", string.Join("\n", found));
    }

    [Fact]
    public void AnOverlappingClipCannotSupplyTheNamedClipsEvent()
    {
        static void Play(Stage stage) => stage
            .Play(new BeepClip { Code = 3, Behavior = BeepBehavior.Silent })
            .Play(new BeepWithMaximumClip { Code = 3, OnlyOnSecondTrack = true });
        var found = GoesBack.Check(Play, new GoesBackAttribute(typeof(BeepClip), typeof(Events<Beep>)));
        Assert.Contains("additional forward event", string.Join("\n", found));
        Assert.Empty(GoesBack.Check(Play, new GoesBackAttribute(typeof(BeepWithMaximumClip), typeof(Events<Beep>))));
    }

    [Fact]
    public void AnEventDependentOnTheNamedClipCannotSupplyItsProof()
    {
        static void Play(Stage stage) => stage
            .Play(new BeepClip { Code = 3, Behavior = BeepBehavior.OtherEvent })
            .Play(new BeepWithMaximumClip { Code = 3, OnlyOnSecondTrack = true, RequiresCue = true });
        var proof = new GoesBackAttribute(typeof(BeepClip), typeof(Events<OtherBeep>), typeof(Events<Beep>))
        {
            Mode = GoesBackMode.Recorded
        };
        var found = GoesBack.Check(Play, proof);
        var expected = new[]
        {
            "BeepClip with recorded rewind at 60 ticks a second:\n  Beep was raised only alongside other timeline types",
            "BeepClip with recorded rewind at 30 ticks a second:\n  Beep was raised only alongside other timeline types"
        };
        Assert.Equal(expected, found);
    }

    [Fact]
    public void ACustomTickIsNotSilentlyReplacedToProveAnEvent()
    {
        var found = GoesBack.Check(static stage => stage
            .Play(new BeepClip { Code = 3 })
            .EachTick(static (_, _, _, _) => { }),
            new GoesBackAttribute(typeof(BeepClip), typeof(Events<Beep>)));
        Assert.Contains("cannot be observed through Stage.EachTick", string.Join("\n", found));
    }

    [Fact]
    public void AnEventRaisedWhilePlayingBackwardFailsTheProof()
    {
        var found = GoesBack.Check(static stage => stage.Play(new BeepClip { Code = 3, Behavior = BeepBehavior.BothDirections }),
            new GoesBackAttribute(typeof(BeepClip), typeof(Events<Beep>)));
        var reported = string.Join("\n", found);
        Assert.Contains("raised while playing backward", reported);
        Assert.DoesNotContain("additional forward event", reported);
    }

    [Fact]
    public void AnEventProofStillDetectsAnUndeclaredValueLeftBehind()
    {
        var found = GoesBack.Check(static stage => stage
            .Give(new MaxLevel { Value = 2 })
            .Play(new BeepWithMaximumClip { Code = 3, Maximum = 5 }),
            new GoesBackAttribute(typeof(BeepWithMaximumClip), typeof(Events<Beep>)));
        var reported = string.Join("\n", found);
        Assert.Contains("MaxLevel.Value", reported);
        Assert.Contains("back from tick", reported);
        Assert.DoesNotContain("additional forward event", reported);
    }

    static void Max(Stage stage, int initial)
        => stage.Give(new MaxLevel { Value = initial })
            .Play(new MaxClip { Value = 5 })
            .Play(new MaxClip { Value = 7 }, start: 5);

    static GoesBackAttribute Recorded(Type clip, Type changes) => new(clip, changes) { Mode = GoesBackMode.Recorded };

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
    public void TheSameMaxCommandPassesRecordedAndFailsDirectionalProof()
    {
        var sample = Assert.Single(GoesBack.Samples(Here), static one => one.Name == nameof(RecordsMax));
        Assert.Empty(GoesBack.Check(sample));
        var otherStart = GoesBack.Check(static stage => Max(stage, 1), Recorded(typeof(MaxClip), typeof(MaxLevel)));
        Assert.Empty(otherStart);
        var directional = GoesBack.Check(RecordsMax, new GoesBackAttribute(typeof(MaxClip), typeof(MaxLevel)));
        Assert.Contains("MaxClip played backward:", string.Join("\n", directional));
    }

    [Fact]
    public void RecordedProofMustChangeTheDeclaredState()
    {
        var found = GoesBack.Check(static stage => Max(stage, 7), Recorded(typeof(MaxClip), typeof(MaxLevel)));
        Assert.Contains("MaxLevel never changed", string.Join("\n", found));
    }

    [Theory]
    [InlineData(GoesBackMode.Directional)]
    [InlineData(GoesBackMode.Recorded)]
    public void TrackSettingsDoNotCountAsAPlayedClip(GoesBackMode mode)
    {
        var settings = typeof(TlNoSettings<SummonClip>);
        var proof = new GoesBackAttribute(settings, typeof(Health)) { Mode = mode };
        var found = GoesBack.Check(stage => stage.Play(new SummonClip { Heals = 5 }), proof);
        Assert.Contains($"never plays {settings.Name}", string.Join("\n", found));
    }

    [Theory]
    [InlineData(typeof(MaxClip))]
    [InlineData(typeof(MaxKind))]
    public void RecordedProofRequiresTheNamedClipToPlay(Type name)
    {
        var found = GoesBack.Check(static stage => stage.Play(new SummonClip { Heals = 5 }), Recorded(name, typeof(Health)));
        Assert.Contains($"never plays {name.Name}", string.Join("\n", found));
    }

    [Fact]
    public void RecordedProofCannotObserveAnArrayThatWasNotKept()
    {
        var found = GoesBack.Check(static stage =>
        {
            var witness = new MaxWitness[1];
            Max(stage, 2);
            stage.EachTick((world, players, kinds, forward) =>
            {
                new Tl.Generated.TlAuto_Tl_Testing_Tests().Run(world, players, forward);
                witness[0].Value = kinds.Column<MaxLevel>()[0].Value;
            });
        }, Recorded(typeof(MaxClip), typeof(MaxWitness)));
        Assert.Contains("MaxWitness never changed", string.Join("\n", found));
    }

    [Fact]
    public void RecordedProofDetectsAnUndeclaredNeighborChangingOnReplay()
    {
        var found = GoesBack.Check(static stage =>
        {
            var neighbor = new MaxWitness[1];
            var next = 0;
            Max(stage, 2);
            stage.Keep(neighbor).EachTick((world, players, kinds, forward) =>
            {
                new Tl.Generated.TlAuto_Tl_Testing_Tests().Run(world, players, forward);
                if (kinds.Column<MaxLevel>()[0].Value > 2) neighbor[0].Value = ++next;
            });
        }, Recorded(typeof(MaxClip), typeof(MaxLevel)));
        Assert.Contains("played again from tick", string.Join("\n", found));
        Assert.Contains("MaxWitness.Value", string.Join("\n", found));
    }

    [Fact]
    public void AnUnknownModeFailsBeforeCreatingTheStage()
    {
        var proof = new GoesBackAttribute(typeof(MaxClip), typeof(MaxLevel));
        Assert.Equal(GoesBackMode.Directional, proof.Mode);
        proof.Mode = (GoesBackMode)37;
        var found = GoesBack.Check(static _ => throw new InvalidOperationException("The sample started."), proof);
        Assert.Contains("unknown GoesBack mode 37", Assert.Single(found));
    }

    struct MaxWitness
    {
        public int Value;
    }

    [Fact]
    public void AClipWithoutAProofIsNamed()
    {
        Assert.Empty(GoesBack.Missing([Here], GoesBack.Samples(Here)));
        var missing = GoesBack.Missing([Here], []);
        Assert.Equal(14, missing.Count);
        Assert.Contains(missing, static one => one.Contains("SummonClip", StringComparison.Ordinal));
        Assert.Contains(missing, static one => one.Contains("GlowClip", StringComparison.Ordinal));
        Assert.Contains(missing, static one => one.Contains("MaxClip", StringComparison.Ordinal));
        Assert.Contains(missing, static one => one.Contains("BeepClip", StringComparison.Ordinal));
        Assert.Contains(missing, static one => one.Contains("BeepWithMaximumClip", StringComparison.Ordinal));
    }

    [Fact]
    public void TlAddsTheTestsItself()
    {
        var added = Here.GetType("Tl.Generated.Tl_Testing_Tests.EveryClipGoesBack")!;
        var cases = (IEnumerable<object[]>)added.GetProperty("Cases")!.GetValue(null)!;
        var names = cases.Select(static one => (string)one[0]).ToList();
        Assert.Equal(22, names.Count);
        Assert.Contains("every clip has a proof", names);
        Assert.Contains("SummonClip in GoesBackTests.Summons", names);
        Assert.Contains("GlowClip in GoesBackTests.Glows", names);
        Assert.Contains("MaxClip in GoesBackTests.RecordsMax [recorded]", names);
        Assert.Contains("BeepClip in GoesBackTests.Beeps", names);
        Assert.Contains("BeepWithMaximumClip in GoesBackTests.BeepsWithMaximum", names);
    }
}
