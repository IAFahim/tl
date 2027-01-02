using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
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

    [GoesBack(typeof(GlobalHealing), typeof(Health))]
    static void HealsWithoutANamespace(Stage stage) => stage
        .EachTick(static (world, players, kinds, forward) => GlobalHealing.Apply(forward ? 5 : -5, ref kinds.Column<Health>()[0]));

    [GoesBack(typeof(HealingOnlyNamed), typeof(Health))]
    static void HealsOnlyNamed(Stage stage) => stage
        .EachTick(static (world, players, kinds, forward) => HealingOnlyNamed.Apply(forward ? 5 : -5, ref kinds.Column<Health>()[0]));

    [GoesBack(typeof(HealingNeverSent), typeof(Health))]
    static void HealsNeverSent(Stage stage) => stage
        .EachTick(static (world, players, kinds, forward) => HealingNeverSent.Apply(forward ? 5 : -5, ref kinds.Column<Health>()[0]));

    [GoesBack(typeof(HealingOnlyBoxed), typeof(Health))]
    static void HealsOnlyBoxed(Stage stage) => stage
        .EachTick(static (world, players, kinds, forward) => HealingOnlyBoxed.Apply(forward ? 5 : -5, ref kinds.Column<Health>()[0]));

    [GoesBack(typeof(HealingOnlyAnArgument), typeof(Health))]
    static void HealsOnlyAnArgument(Stage stage) => stage
        .EachTick(static (world, players, kinds, forward) => HealingOnlyAnArgument.Apply(forward ? 5 : -5, ref kinds.Column<Health>()[0]));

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
    public void AKindCalledOnlyByAnUnplayedSettingsTypeGetsNoProof()
    {
        static void Heal(Stage stage) => stage.Play(new RelayClip(), new SummonClip { Heals = 5 });
        Assert.Contains("the sample never plays Healing, so nothing was proven", Check(typeof(Healing), Heal));
        Assert.Empty(Check(typeof(Summoning), Heal));
        Assert.Empty(Check(typeof(Healing), Relays));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OnlyTheActualTrackOrMarkerCanProveItsKind(bool mark)
    {
        void Heal(Stage stage)
        {
            var relay = new RelayClip { Heals = 5 };
            if (mark) stage.Mark(relay);
            else stage.Play(new OtherRelay(), relay);
        }

        Assert.Contains("the sample never plays Healing, so nothing was proven", Check(typeof(Healing), Heal));
        Assert.Empty(Check(typeof(Summoning), Heal));
        Assert.Contains("the sample never plays Summoning, so nothing was proven", Check(typeof(Summoning), Relays));
        Assert.Empty(Check(typeof(Healing), Relays));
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

public sealed class KindsBehindASystemTests
{
    static bool Runs(Type kind, Type system)
        => (bool)typeof(GoesBack).GetMethod("Runs", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [kind, new Stage(), Array.Empty<Assembly>(), new[] { system }])!;

    [Fact]
    public void AKindIsFoundThroughALibraryThatNeverUsesTl()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        Build("Helper", "public static class Help { public static void Heal(ref Tl.Testing.Tests.Health health) => Tl.Testing.Tests.Healing.Apply(5, ref health); }", typeof(Healing).Assembly.Location);
        var host = Build("Host", "public static class Hosts { public static void Run() => Help.Heal(ref System.Runtime.CompilerServices.Unsafe.NullRef<Tl.Testing.Tests.Health>()); } public static class Idles { public static void Run() { } }", typeof(Healing).Assembly.Location, Path.Combine(folder, "Helper.dll"));
        Assert.Contains(AppDomain.CurrentDomain.GetAssemblies(), one => one == Assembly.LoadFrom(Path.Combine(folder, "Helper.dll")));

        Assert.True(Runs(typeof(Healing), host.GetType("Hosts")!));
        Assert.False(Runs(typeof(Healing), host.GetType("Idles")!));
        Assert.False(Runs(typeof(Relaying), host.GetType("Hosts")!));

        Assembly Build(string name, string text, params string[] others)
        {
            var platform = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Concat(others).Distinct().Select(static path => MetadataReference.CreateFromFile(path));
            var path = Path.Combine(folder, name + ".dll");
            var result = CSharpCompilation.Create(name, [CSharpSyntaxTree.ParseText(text)], platform, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)).Emit(path);
            Assert.True(result.Success, string.Join("\n", result.Diagnostics));
            return Assembly.LoadFrom(path);
        }
    }

    [Fact]
    public void TheSenderOfAKindWithoutANamespaceRunsIt()
    {
        Assert.True(Runs(typeof(GlobalHealing), typeof(SendsGlobalHealing)));
        Assert.False(Runs(typeof(Healing), typeof(SendsGlobalHealing)));
    }

    [Theory]
    [InlineData(typeof(HealingOnlyNamed))]
    [InlineData(typeof(HealingNeverSent))]
    [InlineData(typeof(HealingOnlyBoxed))]
    [InlineData(typeof(HealingOnlyAnArgument))]
    public void NamingAKindWithoutCallingItProvesNothing(Type kind)
    {
        var found = GoesBack.Check(static stage => stage.Play(new RelayClip { Heals = 5 }), new GoesBackAttribute(kind, typeof(Health)));
        Assert.Contains($"the sample never plays {kind.Name}, so nothing was proven", string.Join("\n", found));
        Assert.False(Runs(kind, typeof(NamesKinds)));
    }

    [Fact]
    public void AnObjectBehindAnInterfaceRunsWhatItImplementsAndNothingElse()
    {
        Assert.True(Runs(typeof(Healing), typeof(HealsThroughAnObject)));
        Assert.False(Runs(typeof(HealingNeverSent), typeof(HealsThroughAnObject)));
        Assert.True(Runs(typeof(Healing), typeof(HealsThroughABoxedValue)));
        Assert.False(Runs(typeof(HealingNeverSent), typeof(HealsThroughABoxedValue)));
        Assert.True(Runs(typeof(Healing), typeof(HealsThroughAGenericValue)));
        Assert.False(Runs(typeof(HealingNeverSent), typeof(HealsThroughAGenericValue)));
        Assert.False(Runs(typeof(HealingOnlyAnArgument), typeof(HealsThroughAGenericValue)));
    }

    [Fact]
    public void AValueGivenToOutsideCodeRunsWhatItImplementsAndItsTypeAloneDoesNot()
    {
        Assert.True(Runs(typeof(Healing), typeof(ComparesGivenKeys)));
        Assert.True(Runs(typeof(Healing), typeof(SortsGivenKeys)));
        Assert.True(Runs(typeof(Healing), typeof(ComparesKeys)));
        Assert.True(Runs(typeof(Healing), typeof(WaitsForAKey)));
        Assert.False(Runs(typeof(Healing), typeof(HasNoKeys)));
    }

    [Fact]
    public void TheGeneratedJobsThatServeEveryKindProveNone() => Assert.False(Runs(typeof(Healing), typeof(ServesEveryKind)));

    static class NamesKinds
    {
        public static Type Name() => typeof(HealingOnlyNamed);
        public static Type Other() => typeof(HealingNeverSent);
        public static object Boxed() => default(HealingOnlyBoxed);
        public static void Argument() => Heals.Nothing<HealingOnlyAnArgument>();
    }

    static class HealsThroughAnObject
    {
        interface IHealer
        {
            void Heal(ref Health health);
        }

        sealed class Healer : IHealer
        {
            public void Heal(ref Health health) => Healing.Apply(5, ref health);
            public static void Never(ref Health health) => HealingNeverSent.Apply(5, ref health);
        }

        public static void Run(ref Health health) => ((IHealer)new Healer()).Heal(ref health);
    }

    static class HealsThroughABoxedValue
    {
        interface IHealer
        {
            void Heal(ref Health health);
        }

        struct Healer : IHealer
        {
            public void Heal(ref Health health) => Healing.Apply(5, ref health);
            public static void Never(ref Health health) => HealingNeverSent.Apply(5, ref health);
        }

        public static void Run(ref Health health)
        {
            IHealer healer = new Healer();
            healer.Heal(ref health);
        }
    }

    readonly struct Key(int value) : IComparable<Key>
    {
        static Health health;

        public int CompareTo(Key other)
        {
            Healing.Apply(value, ref health);
            return 0;
        }
    }

    static class ComparesKeys
    {
        public static int Run() => Comparer<Key>.Default.Compare(new Key(5), default);
    }

    static class ComparesGivenKeys
    {
        public static int Run(in Key left, in Key right) => Comparer<Key>.Default.Compare(left, right);
    }

    static class SortsGivenKeys
    {
        public static void Run(List<Key> keys) => keys.Sort();
    }

    static class WaitsForAKey
    {
        static Health health;

        public static async Task Run()
        {
            await Task.Yield();
            Healing.Apply(5, ref health);
        }
    }

    static class HasNoKeys
    {
        public static void Run()
        {
            GC.KeepAlive(Array.Empty<Key>());
            GC.KeepAlive(Comparer<Key>.Default);
        }
    }

    static class HealsThroughAGenericValue
    {
        interface IHealer
        {
            void Heal(ref Health health);
        }

        struct Healer : IHealer
        {
            void IHealer.Heal(ref Health health) => Healing.Apply(5, ref health);
            public void Never(ref Health health) => HealingNeverSent.Apply(5, ref health);
        }

        struct Idler : IHealer
        {
            void IHealer.Heal(ref Health health) => HealingOnlyAnArgument.Apply(5, ref health);
        }

        static void Heal<T>(ref Health health) where T : struct, IHealer => default(T).Heal(ref health);
        static void Deeper<T>(int depth, ref Health health)
        {
            if (depth > 0) Deeper<List<T>>(depth - 1, ref health);
            Heals.Nothing<T>();
        }

        public static void Run(ref Health health)
        {
            Deeper<Idler>(3, ref health);
            Heals.Nothing<Healer>();
            Heal<Healer>(ref health);
        }
    }

    static class SendsGlobalHealing
    {
        public static void Send(KindStore kinds) => TlUnityGenerated.GlobalHealingKind.Pulses(kinds).To(0, 5);
    }

    static class ServesEveryKind
    {
        public static void Run(ref Health health) => default(TimelineJobs.Fused).Run(ref health);
    }

    static class TimelineJobs
    {
        public struct Fused
        {
            public readonly void Run(ref Health health) => Healing.Apply(5, ref health);
        }
    }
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

    public static void Nothing<T>() => GC.KeepAlive(typeof(T));
}

[TlKind(Accepts = KindEntries.Pulses, GamePulses = 2, Order = 7)]
public struct HealingOnlyNamed
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Health health) => health.Value += total;
}

[TlKind(Accepts = KindEntries.Pulses, GamePulses = 2, Order = 8)]
public struct HealingNeverSent
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Health health) => health.Value += total;
}

[TlKind(Accepts = KindEntries.Pulses, GamePulses = 2, Order = 9)]
public struct HealingOnlyBoxed
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Health health) => health.Value += total;
}

[TlKind(Accepts = KindEntries.Pulses, GamePulses = 2, Order = 10)]
public struct HealingOnlyAnArgument : IHeal
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Health health) => health.Value += total;
    static void IHeal.Heal(int total, ref Health health) => Apply(total, ref health);
}

[TlClip("Sample/Relay")]
public struct RelayClip : IBlend<SummonClip>
{
    public int Heals;
    public void Blend(in SummonClip a, in SummonClip b, float factor, out SummonClip result) => result = a;
}

public struct RelaySummonTrack : ITrack<RelayClip, SummonClip>
{
    [Feeds(typeof(Summoning))]
    public static Summoned Heal(in Frame<RelayClip, SummonClip> frame) => new() { Health = frame.Direction * frame.Clip.Heals };
}

public struct OtherRelay : IBlend<RelayClip>
{
    public int Value;
    public void Blend(in RelayClip a, in RelayClip b, float factor, out RelayClip result) => result = a;
}

public struct OtherRelayTrack : ITrack<OtherRelay, RelayClip>
{
    [Feeds(typeof(Summoning))]
    public static Summoned Heal(in Frame<OtherRelay, RelayClip> frame) => new() { Health = frame.Direction * frame.Clip.Heals };
}

public struct RelayMarker : IMarker<RelayClip>
{
    [Pulse(typeof(Summoning), On = ClipEvent.Marker)]
    public static Summoned Heal(in MarkerFrame<RelayClip> frame) => new() { Health = frame.Direction * frame.Marker.Heals };
}

public struct RelayTrack : ITlTrack<RelayClip>
{
    [Feeds(typeof(Relaying))]
    public static int Heal(in TlFrame<RelayClip> frame) => frame.Direction * frame.Clip.Heals;

    public static Type Named() => typeof(HealingOnlyNamed);

    public static void Unused(ref Health health) => HealingNeverSent.Apply(5, ref health);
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
        GC.KeepAlive(default(HealingOnlyBoxed));
        Heals.Nothing<HealingOnlyAnArgument>();
    }
}
