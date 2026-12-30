using Xunit;

namespace Tl.Testing.Tests;

public class ValueAttributionWitness
{
    [Theory]
    [InlineData(GoesBackMode.Directional)]
    [InlineData(GoesBackMode.Recorded)]
    public void ANoOpNamedHitCannotBorrowHealsHealthChange(GoesBackMode mode)
    {
        var proof = new GoesBackAttribute(typeof(Tl.Pack.Stats.HitClip), typeof(Tl.Pack.Stats.Health)) { Mode = mode };
        Assert.Contains("Health never changed", string.Join("\n", GoesBack.Check(static stage =>
            stage.Play(new Tl.Pack.Stats.HitClip { Amount = 0 }), proof)));
        Assert.Empty(GoesBack.Check(static stage =>
            stage.Play(new Tl.Pack.Stats.HitClip { Amount = 3 }), proof));
        Assert.Empty(GoesBack.Check(static stage =>
            stage.Play(new Tl.Pack.Stats.HealClip { Amount = 3 }),
            new GoesBackAttribute(typeof(Tl.Pack.Stats.HealClip), typeof(Tl.Pack.Stats.Health)) { Mode = mode }));
        var borrowed = GoesBack.Check(static stage =>
            stage.Play(new Tl.Pack.Stats.HitClip { Amount = 0 }).Play(new Tl.Pack.Stats.HealClip { Amount = 3 }), proof);
        Assert.NotEmpty(borrowed);
    }
    [Theory]
    [InlineData(GoesBackMode.Directional)]
    [InlineData(GoesBackMode.Recorded)]
    public void NamedValueChangeWithAnotherWriterRemainsAProof(GoesBackMode mode)
    {
        var proof = new GoesBackAttribute(typeof(Tl.Pack.Stats.HitClip), typeof(Tl.Pack.Stats.Health)) { Mode = mode };
        Assert.Empty(GoesBack.Check(static stage => stage
            .Play(new Tl.Pack.Stats.HitClip { Amount = 2 })
            .Play(new Tl.Pack.Stats.HealClip { Amount = 3 }), proof));
    }

    [Theory]
    [InlineData(GoesBackMode.Directional)]
    [InlineData(GoesBackMode.Recorded)]
    public void KeptArraysAreComparedByTheirOwnChannelAndCausalInput(GoesBackMode mode)
    {
        static void Sample(Stage stage)
        {
            var first = new Witness[1];
            var second = new[] { new Witness { Value = 17 }, new Witness { Value = 19 } };
            stage.Play(new SummonClip()).Play(new GlowClip { Strength = 3 })
                .Keep(first).Keep(second).EachTick((world, players, kinds, forward) =>
                {
                    new Tl.Generated.TlAuto_Tl_Testing_Tests().Run(world, players, forward);
                    var strength = (int)kinds.Column<Shield>()[0].Strength;
                    first[0].Value = strength;
                    second[0].Value = 17 + strength;
                });
        }
        Assert.Empty(GoesBack.Check(Sample, new GoesBackAttribute(typeof(GlowClip), typeof(Witness)) { Mode = mode }));
        var found = GoesBack.Check(Sample, new GoesBackAttribute(typeof(SummonClip), typeof(Witness)) { Mode = mode });
        Assert.Contains("without the named clip", string.Join("\n", found));
    }

    struct Witness
    {
        public int Value;
    }
    [Theory]
    [InlineData(GoesBackMode.Directional)]
    [InlineData(GoesBackMode.Recorded)]
    public void OmissionDoesNotMutateTheOriginalRehearsalsKeptArray(GoesBackMode mode)
    {
        var shared = new Witness[1];
        var found = GoesBack.Check(stage =>
        {
            shared[0] = default;
            stage.Give(new Health()).Play(new SummonClip { Heals = 3 }).Keep(shared)
                .EachTick((world, players, kinds, forward) =>
                {
                    var before = kinds.Column<Health>()[0].Value;
                    new Tl.Generated.TlAuto_Tl_Testing_Tests().Run(world, players, forward);
                    shared[0].Value += kinds.Column<Health>()[0].Value - before;
                });
        }, new GoesBackAttribute(typeof(SummonClip), typeof(Witness)) { Mode = mode });
        Assert.Empty(found);
    }

    [Fact]
    public void AttributionUsesZeroMemoryForAnUnmaterializedKindColumn()
    {
        var type = typeof(Constructed);
        Assert.Equal(9, new Constructed().Value);
        Assert.False(StateDiffers([(type, [default(Constructed)])], 0, [], 0, type));
        Assert.True(StateDiffers([(type, [new Constructed()])], 0, [], 0, type));
    }

    [Fact]
    public void AttributionMatchesKindsByTypeAndKeptArraysByRegistration()
    {
        var type = typeof(Witness);
        object[] first = [new Witness { Value = 1 }];
        object[] second = [new Witness { Value = 2 }, new Witness { Value = 3 }];
        object[] kind = [new Witness { Value = 4 }];
        object[] neighbor = [9];
        Assert.False(StateDiffers([(type, first), (type, second), (typeof(int), neighbor), (type, kind)], 2,
            [(type, first), (type, second), (type, kind), (typeof(int), neighbor)], 2, type));
        Assert.True(StateDiffers([(type, first), (type, second), (type, kind)], 2,
            [(type, first), (type, [new Witness { Value = 2 }]), (type, kind)], 2, type));
        Assert.True(StateDiffers([(type, first), (type, second), (type, kind)], 2,
            [(type, first), (type, kind)], 1, type));
    }

    static bool StateDiffers((Type Type, object[] Rows)[] full, int fullKept,
        (Type Type, object[] Rows)[] omitted, int omittedKept, Type compared)
    {
        var type = typeof(GoesBack).Assembly.GetType("Tl.Testing.WorldState", true)!;
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
        var left = Activator.CreateInstance(type, flags, null, [full, fullKept], null)!;
        var right = Activator.CreateInstance(type, flags, null, [omitted, omittedKept], null)!;
        return (bool)type.GetMethod("AttributionDiffers", flags)!.Invoke(left, [right, compared])!;
    }

    struct Constructed
    {
        public int Value;
        public Constructed() => Value = 9;
    }
}
