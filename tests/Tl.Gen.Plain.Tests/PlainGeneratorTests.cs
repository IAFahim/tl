extern alias dotnetgen;

using System.Collections.Immutable;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Tl.Gen.Unity;
using Tl.Gen.Tlb;
using Xunit;

namespace Tl.Gen.Plain.Tests;

public sealed class PlainGeneratorTests
{
    [Fact]
    public void UnityClipDefaultsCompileAndRoundTrip()
    {
        var source = """
            using System.ComponentModel;
            namespace UnityEngine
            {
                public class AnimationCurve { }
                public class HideInInspector : System.Attribute { }
            }
            namespace Tl { public struct TlBaker { } }
            namespace Tl.Unity
            {
                public struct TlClipChain { public TlClipChain(string field, string key) { } }
                public static class TlClipBytes
                {
                    public static int SizeOf<T>() => 0;
                    public static void Write<T>(in T value, byte[] destination, int offset) { }
                }
                public abstract class TlClipData
                {
                    public abstract string MenuName { get; }
                    public abstract System.Type ClipType { get; }
                    public abstract int ClipSize { get; }
                    public abstract TlClipData CreateDefault();
                    public abstract void WriteClip(byte[] destination, int offset);
                    public abstract void Bake(ref Tl.TlBaker baker);
                    public abstract void Chains(System.Collections.Generic.List<TlClipChain> chains);
                }
            }
            namespace Items { public enum Item : byte { Wood, Plank } }
            [Tl.TlClip("Defaults")]
            public struct Defaults
            {
                [DefaultValue(0.5f)] public float Weight;
                [DefaultValue(-0.125f)] public Tl.Mathematics.float3 Scale;
                [DefaultValue(float.NaN)] public float Missing;
                [DefaultValue(float.PositiveInfinity)] public float Upper;
                [DefaultValue(float.NegativeInfinity)] public float Lower;
                [DefaultValue(double.NaN)] public double Invalid;
                [DefaultValue(double.PositiveInfinity)] public double Limit;
                [DefaultValue(0.12345678901234567)] public double Precision;
                [DefaultValue(float.Epsilon)] public float Tiny;
                [DefaultValue(float.MaxValue)] public float Large;
                [DefaultValue(Items.Item.Plank)] public Items.Item Output;
                [DefaultValue(uint.MaxValue)] public uint Count;
                [DefaultValue(long.MinValue)] public long Minimum;
                [DefaultValue(ulong.MaxValue)] public ulong Maximum;
            }
            """;
        var compilation = CSharpCompilation.Create("MirrorDefaults", [CSharpSyntaxTree.ParseText(source)], References(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var driver = CSharpGeneratorDriver.Create(new TlGenUnityGenerator()).RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);
        Assert.Contains(driver.GetRunResult().GeneratedTrees, tree => tree.FilePath.EndsWith("TlUnity.Clips.g.cs", StringComparison.Ordinal));
        using var bytes = new MemoryStream();
        var result = output.Emit(bytes);
        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));
        bytes.Position = 0;
        var assembly = AssemblyLoadContext.Default.LoadFromStream(bytes);
        var mirror = assembly.GetTypes().Single(type => type.Name.EndsWith("_TlData", StringComparison.Ordinal));
        var data = Activator.CreateInstance(mirror);
        var clip = mirror.GetMethod("ToClip")!.Invoke(data, null)!;
        object Read(string field) => clip.GetType().GetField(field)!.GetValue(clip)!;
        Assert.Equal(0.5f, Read("Weight"));
        Assert.Equal(new Tl.Mathematics.float3(-0.125f), Read("Scale"));
        Assert.Equal(float.NaN, Read("Missing"));
        Assert.Equal(float.PositiveInfinity, Read("Upper"));
        Assert.Equal(float.NegativeInfinity, Read("Lower"));
        Assert.Equal(double.NaN, Read("Invalid"));
        Assert.Equal(double.PositiveInfinity, Read("Limit"));
        Assert.Equal(0.12345678901234567, Read("Precision"));
        Assert.Equal(float.Epsilon, Read("Tiny"));
        Assert.Equal(float.MaxValue, Read("Large"));
        Assert.Equal("Plank", Read("Output").ToString());
        Assert.Equal(uint.MaxValue, Read("Count"));
        Assert.Equal(long.MinValue, Read("Minimum"));
        Assert.Equal(ulong.MaxValue, Read("Maximum"));
    }

    const string ZeroConfig = """
        using Tl;

        namespace Hello
        {
            [TlClip("Hello/Teleport")]
            public struct TeleportClip
            {
                public float Distance;
                public bool ComeBack;
            }

            public struct TeleportTrack : ITlTrack<TeleportClip>
            {
                [Pulse(typeof(TeleportKind), On = ClipEvent.Start)]
                public static float JumpAtClipStart(in TlFrame<TeleportClip> frame) => frame.Direction * frame.Clip.Distance;

                [Pulse(typeof(TeleportKind), On = ClipEvent.End)]
                public static float ReturnAtClipEnd(in TlFrame<TeleportClip> frame) => frame.Clip.ComeBack ? -frame.Direction * frame.Clip.Distance : 0f;
            }

            [TlKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
            public struct TeleportKind
            {
                public static void Apply(in float jumpDistance, ref Teleported player) => player.Offset += jumpDistance;
            }

            [TlState]
            public partial struct Teleported
            {
                public float Offset;
            }
        }
        """;

    const string Trigger = """
        namespace Hello
        {
            [Tl.TimelineSystem]
            public ref partial struct HelloSystem
            {
            }
        }
        """;

    const string Plain = """
        namespace Hello
        {
            public struct Health
            {
                public float Value;
            }
        }
        """;

    [Fact]
    public void ZeroConfigAssemblyGetsTheSameSourcesAsTheDotNetGenerator()
    {
        var plain = Run(new TlGenPlainGenerator(), ZeroConfig);
        Assert.NotEmpty(plain);
        Assert.Contains(plain, source => source.Text.Contains("TlAuto_Hello_Game", StringComparison.Ordinal));
        Assert.Equal(Run(new dotnetgen::Tl.Gen.CSharp.TimelineIncrementalGenerator(), ZeroConfig), plain);
    }

    [Fact]
    public void AssemblyWithATimelineSystemGetsTheSameSourcesAsTheDotNetGenerator()
    {
        var plain = Run(new TlGenPlainGenerator(), ZeroConfig, Trigger);
        Assert.NotEmpty(plain);
        Assert.Equal(Run(new dotnetgen::Tl.Gen.CSharp.TimelineIncrementalGenerator(), ZeroConfig, Trigger), plain);
    }

    [Fact]
    public void AssemblyWithoutTimelineDeclarationsGetsNothing()
    {
        Assert.Empty(Run(new TlGenPlainGenerator(), Plain));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void APragmaSuppressesWarningsInTheDeclaringTree(bool unity)
    {
        const string declaration = """
            using Tl;
            [TlState] public partial struct Position
            {
            #pragma warning disable TLGEN114
                public float Unused;
            #pragma warning restore TLGEN114
            }
            """;
        var parse = CSharpParseOptions.Default;
        var other = CSharpSyntaxTree.ParseText(Plain, parse, "Shared.cs");
        var declared = CSharpSyntaxTree.ParseText(declaration, parse, "Shared.cs");
        var compilation = CSharpCompilation.Create("DiagnosticGame", [other, declared], References(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, reportSuppressedDiagnostics: true));
        IIncrementalGenerator generator = unity ? new TlGenUnityGenerator() : new TlGenPlainGenerator();
        var driver = CSharpGeneratorDriver.Create([generator.AsSourceGenerator()], parseOptions: parse).RunGenerators(compilation);
        var warning = Assert.Single(driver.GetRunResult().Diagnostics, diagnostic => diagnostic.Id == "TLGEN114");
        Assert.True(warning.IsSuppressed);
        Assert.Same(declared, warning.Location.SourceTree);
        Assert.Equal("Unused", declared.GetText().ToString(warning.Location.SourceSpan));

        var activeDeclaration = declaration.Replace("#pragma", "// #pragma", StringComparison.Ordinal);
        var active = CSharpSyntaxTree.ParseText(activeDeclaration, parse, "Shared.cs");
        driver = driver.RunGenerators(compilation.ReplaceSyntaxTree(declared, active));
        warning = Assert.Single(driver.GetRunResult().Diagnostics, diagnostic => diagnostic.Id == "TLGEN114");
        Assert.False(warning.IsSuppressed);
        Assert.Same(active, warning.Location.SourceTree);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void APragmaCannotSuppressAnInvalidKindError(bool unity)
    {
        const string declaration = """
            using Tl;
            #pragma warning disable TLGEN116
            [TlKind(Combine = KindCombine.Or)] public struct GaugeKind
            {
                public static void Combine(ref float total, in float next) { }
                public static void Apply(in float total) { }
            }
            """;
        var tree = CSharpSyntaxTree.ParseText(declaration, path: "Gauge.cs");
        var compilation = CSharpCompilation.Create("DiagnosticGame", [tree], References(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        IIncrementalGenerator generator = unity ? new TlGenUnityGenerator() : new TlGenPlainGenerator();
        var result = CSharpGeneratorDriver.Create(generator).RunGenerators(compilation).GetRunResult();
        var error = Assert.Single(result.Diagnostics, diagnostic => diagnostic.Id == "TLGEN116");
        Assert.Equal(DiagnosticSeverity.Error, error.Severity);
        Assert.Contains(WellKnownDiagnosticTags.NotConfigurable, error.Descriptor.CustomTags);
        Assert.False(error.IsSuppressed);
        Assert.Same(tree, error.Location.SourceTree);
        Assert.Empty(result.GeneratedTrees);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MixedKindsExcludeDeliveredPulsesFromTheSameTickIdlePass(bool each)
    {
        const string source = """
            using Tl;
            namespace Mixed
            {
                [TlState] public partial struct Input { public int Value; }
                [TlKind(Accepts = KindEntries.Both)]
                public struct Cue
                {
                    public static void Combine(ref int total, in int next) => total += next;
                    public static void Apply(in int value, ref Input input) => input.Value += value;
                    public static void Idle(ref Input input) => input.Value = -1;
                }
                [TlClip("Mixed/Tap")] public struct TapClip { public int Value; }
                public struct TapTrack : ITlTrack<TapClip>
                {
                    [Pulse(typeof(Cue), On = ClipEvent.Start)]
                    public static int Start(in TlFrame<TapClip> frame) => frame.Clip.Value;
                }
                [TlClip("Mixed/Hold")] public struct HoldClip { public int Value; }
                public struct HoldTrack : ITlTrack<HoldClip>
                {
                    [Feeds(typeof(Cue))]
                    public static int Hold(in TlFrame<HoldClip> frame) => frame.Clip.Value;
                }
            }
            """;
        string domain = each ? source.Replace("KindEntries.Both", "KindEntries.Both, Mode = KindMode.Each")
            .Replace("public static void Combine(ref int total, in int next) => total += next;", "") : source;
        var job = Assert.Single(RunUnity(domain), s => s.Text.Contains("global::Mixed.Cue.Idle(", StringComparison.Ordinal)).Text;
        Assert.Contains("__pulsedLo |= 1ul << __row", job, StringComparison.Ordinal);
        Assert.Contains("__pulsedHi |= 1ul << (__row - 64)", job, StringComparison.Ordinal);
        Assert.Contains("__ib &= ~(__iw == 0 ? __pulsedLo : __pulsedHi);", job, StringComparison.Ordinal);
        Assert.Contains("__active[__row] = __listed;", job, StringComparison.Ordinal);
        var withoutIdle = domain.Replace("public static void Idle(ref Input input) => input.Value = -1;", "");
        Assert.DoesNotContain(RunUnity(withoutIdle), s => s.Text.Contains("__pulsed", StringComparison.Ordinal));
    }

    [Fact]
    public void APausedBothKindKeepsItsLastValueWhenReenabled()
    {
        const string host = """
            using Tl;
            using AutoKinds;

            public static class PausedBothHost
            {
                public static unsafe bool[] Play(byte[] library)
                {
                    using var world = new TimelineWorld(library);
                    using var players = new PlaybackTable(1);
                    using var kinds = new KindStore(world, players);
                    var kind = kinds.IndexOf("AutoKinds.DoubleJumpWithIdleKind");
                    var trace = new bool[5];
                    players.Start(0, 1);
                    trace[0] = Step();
                    players.Pause(0, 1);
                    trace[1] = Step();
                    kinds.Table(kind)->SetEnabled(0, false);
                    trace[2] = Step();
                    kinds.Table(kind)->SetEnabled(0, true);
                    trace[3] = Step();
                    players.Stop(0, 1);
                    trace[4] = Step();
                    return trace;

                    bool Step()
                    {
                        world.Tick(players);
                        new Tl.Generated.TlAuto_PausedBoth().Run(world, players);
                        return kinds.Column<Abilities>()[0].CanDoubleJumpWithIdle;
                    }
                }
            }
            """;
        using var resource = typeof(PlainGeneratorTests).Assembly.GetManifestResourceStream("AutoKinds.cs")!;
        using var reader = new StreamReader(resource);
        var parse = new CSharpParseOptions(LanguageVersion.Latest);
        var compilation = CSharpCompilation.Create("PausedBoth",
            [CSharpSyntaxTree.ParseText(reader.ReadToEnd(), parse), CSharpSyntaxTree.ParseText(host, parse)],
            References(), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
        CSharpGeneratorDriver.Create([new TlGenPlainGenerator().AsSourceGenerator()], parseOptions: parse)
            .RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);
        Assert.DoesNotContain(diagnostics, diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning);
        using var image = new MemoryStream();
        var emitted = output.Emit(image);
        Assert.True(emitted.Success, string.Join(Environment.NewLine, emitted.Diagnostics));
        image.Position = 0;
        var assembly = AssemblyLoadContext.Default.LoadFromStream(image);
        var clip = assembly.GetType("AutoKinds.DoubleJumpClip", throwOnError: true)!;
        var track = new TypedTrack { Type = typeof(TlNoSettings<>).MakeGenericType(clip) };
        track.Clips.Add(new TypedClip { Type = clip, Start = 0, End = 60, Data = [1] });
        var timeline = new TypedTimeline { Name = "PausedDoubleJump", Duration = 60, Tracks = { track } };
        var manifest = LibraryBake.Manifest([timeline.Name], ["move"], 60);
        var tlb = LibraryBake.BakeTyped(timeline, manifest);
        var part = new LibraryPart { Name = timeline.Name, Tlb = tlb, Kinds = LibraryBake.KindPayload(timeline.Name, tlb, LibraryBake.Kinds([assembly])) };
        var library = LibraryAssembler.Assemble([part], 60, new LibrarySettings { ChannelCount = 1, StackDepth = 1, MaxInlineBytes = 64 });
        var play = assembly.GetType("PausedBothHost", throwOnError: true)!.GetMethod("Play")!.CreateDelegate<Func<byte[], bool[]>>();

        Assert.Equal(new[] { true, true, true, true, false }, play(library));
    }

    [Fact]
    public void SpanSystemReadsPackedTotalsAndKeepsPulseCodeOut()
    {
        const string source = """
            using System;
            using Tl;

            namespace SpanOnly
            {
                [TlState]
                public partial struct Motion { public float X; }

                [TimelineKind(Combine = KindCombine.Sum)]
                public struct MoveKind
                {
                    public static void Combine(ref float total, in float next) => total += next;
                    public static void Apply(in float total, ref Motion motion) => motion.X += total;
                }

                [TlClip("SpanOnly/Move")]
                public struct MoveClip { public float Step; }

                [TimelineSystemMember(typeof(MoveSystem))]
                public struct MoveTrack : ITlTrack<MoveClip>
                {
                    [Feeds(typeof(MoveKind))]
                    public static float Evaluate(in TlFrame<MoveClip> frame) => frame.Clip.Step;
                }

                [TimelineSystem]
                public ref partial struct MoveSystem
                {
                    public Span<Motion> Motions;
                }
            }
            """;
        var sources = RunUnity(source);
        Assert.DoesNotContain(sources, s => s.Name == "TlUnity.DenseDispatch.g.cs");
        var fused = Assert.Single(sources, s => s.Name == "TlUnity.Fused.g.cs").Text;
        Assert.DoesNotContain("IJobChunk", fused, StringComparison.Ordinal);
        Assert.DoesNotContain("KindDense.Register(", fused, StringComparison.Ordinal);
        Assert.Contains("_system0.DenseEnabled = DenseEnabled;", fused, StringComparison.Ordinal);
        var job = Assert.Single(sources, s => s.Name == "TlUnity.MoveSystem.g.cs").Text;
        Assert.DoesNotContain("TablePulses", job, StringComparison.Ordinal);
        Assert.Contains("lanes.Add(&value, &value, 8);", job, StringComparison.Ordinal);
        Assert.Contains("global::Tl.Unity.KindDense.Lanes(dense, kind, lanes, false);", job, StringComparison.Ordinal);
        Assert.Contains("if (DenseEnabled && !index.PerEntity(__id0))", job, StringComparison.Ordinal);
        Assert.Contains("global::Tl.Unity.KindDense.Register(index.Dense, own, spans, pulses);", job, StringComparison.Ordinal);
        Assert.Contains("Pack = global::Tl.Unity.KindPackView.Of(in _dense, in index, forward, 0ul)", job, StringComparison.Ordinal);
        Assert.Contains("__pk.Read(__kid, __hits, __values);", job, StringComparison.Ordinal);
        Assert.Contains("if (__dense && !Pack.Reads) continue;", job, StringComparison.Ordinal);
        Assert.Contains("__dense ? Pack.TickOf(__pb) : global::Tl.Unity.TimelineTicks.Real(__pb, __clock);", job, StringComparison.Ordinal);
        Assert.DoesNotContain("__copy", job, StringComparison.Ordinal);
        foreach (var pulse in new[] { "EntityHandle", "ThreadIndex", "HeldSeen", "Pack.Lanes", "PulseCell", ".Owe(" })
            Assert.DoesNotContain(pulse, job, StringComparison.Ordinal);
    }

    [Fact]
    public void PulseSystemsDeliverPackedPulsesAndTheFacadeSchedulesThemInOrder()
    {
        const string source = """
            using System;
            using Tl;

            namespace PulseFused
            {
                [TlState]
                public partial struct Health { public int Value; }

                [TlState]
                public partial struct Observed { public int Value; }

                [TimelineKind(Accepts = KindEntries.Pulses)]
                public struct HitKind
                {
                    public static void Combine(ref int total, in int next) => total += next;
                    public static void Apply(in int total, ref Health health) => health.Value -= total;
                }

                [TimelineKind(Combine = KindCombine.Sum)]
                public struct WatchKind
                {
                    public static void Combine(ref int total, in int next) => total += next;
                    public static void Apply(in int total, in Health health, ref Observed observed) => observed.Value = health.Value;
                }

                [TlClip("PulseFused/Hit")]
                public struct HitClip { public int Amount; }

                [TlClip("PulseFused/Watch")]
                public struct WatchClip { }

                [TimelineSystemMember(typeof(HitSystem))]
                public struct HitTrack : ITlTrack<HitClip>
                {
                    [Pulse(typeof(HitKind), On = ClipEvent.Start)]
                    public static int Start(in TlFrame<HitClip> frame) => frame.Clip.Amount;
                }

                [TimelineSystemMember(typeof(WatchSystem))]
                public struct WatchTrack : ITlTrack<WatchClip>
                {
                    [Feeds(typeof(WatchKind))]
                    public static int Evaluate(in TlFrame<WatchClip> frame) => 1;
                }

                [TimelineSystem]
                public ref partial struct HitSystem
                {
                    public Span<Health> Health;
                }

                [TimelineSystem]
                public ref partial struct WatchSystem
                {
                    public ReadOnlySpan<Health> Health;
                    public Span<Observed> Observed;
                }
            }
            """;
        var sources = RunUnity(source);
        var fused = Assert.Single(sources, s => s.Name == "TlUnity.Fused.g.cs").Text;
        var order = new[]
        {
            "if ((Skip >> 0 & 1) == 0) _system0.Tables(ref index, dependsOn);",
            "if ((Skip >> 1 & 1) == 0) _system1.Tables(ref index, dependsOn);",
            "if ((Skip >> 0 & 1) == 0) dependsOn = _system0.Start(",
            "if ((Skip >> 1 & 1) == 0) dependsOn = _system1.Start(",
        }.Select(step => fused.IndexOf(step, StringComparison.Ordinal)).ToArray();
        Assert.True(order[0] >= 0);
        Assert.Equal(order.Order(), order);
        var job = Assert.Single(sources, s => s.Name == "TlUnity.HitSystem.g.cs").Text;
        Assert.Contains("new global::Tl.KindLanes(1, true, sizeof(int))", job, StringComparison.Ordinal);
        Assert.Contains("global::Tl.Unity.KindDense.Lanes(dense, kind, lanes, true);", job, StringComparison.Ordinal);
        Assert.Contains("(*index.TablePulses >> __id0 & 1) != 0", job, StringComparison.Ordinal);
        Assert.Contains("(Pack.Lanes >> __kid & 1) == 0", job, StringComparison.Ordinal);
        Assert.Contains("__pk.Owe(__kid, __rows, ref Index, ThreadIndex, in chunk, EntityHandle, ref PlaybackHandle);", job, StringComparison.Ordinal);
        Assert.Contains("Interlocked.Increment(ref Index.HeldSeen[__kid0])", job, StringComparison.Ordinal);
        Assert.Contains("KindPackView.Of(in _dense, in index, forward, ((uint)__id0 < 64u ? 1ul << __id0 : 0ul))", job, StringComparison.Ordinal);
        Assert.DoesNotContain("Settle(", job, StringComparison.Ordinal);
    }

    [Fact]
    public void PulseKindsShareOneJobUntilTwoOfThemTouchTheSameComponent()
    {
        static string Kind(string name, string apply) => $$"""
                [TimelineKind(Accepts = KindEntries.Pulses)]
                public struct {{name}}Kind
                {
                    public static void Combine(ref int total, in int next) => total += next;
                    public static void Apply({{apply}};
                }

                [TlClip("PulseGroups/{{name}}")]
                public struct {{name}}Clip { public int Amount; }

            """;
        static string Track(string name, string system) => $$"""
                [TimelineSystemMember(typeof({{system}}))]
                public struct {{name}}Track : ITlTrack<{{name}}Clip>
                {
                    [Pulse(typeof({{name}}Kind), On = ClipEvent.Start)]
                    public static int Start(in TlFrame<{{name}}Clip> frame) => frame.Clip.Amount;
                }

            """;
        var source = """
            using System;
            using Tl;

            namespace PulseGroups
            {
                [TlState]
                public partial struct Health { public int Value; }

                [TlState]
                public partial struct Mana { public int Value; }

                [TlState]
                public partial struct Score { public int Value; }

            """
            + Kind("Hit", "in int total, ref Health health) => health.Value -= total") + Track("Hit", "LifeSystem")
            + Kind("Mend", "in int total, ref Mana mana) => mana.Value += total") + Track("Mend", "LifeSystem")
            + Kind("Rot", "in int total, in Mana mana, ref Health health) => health.Value -= total * mana.Value") + Track("Rot", "LifeSystem")
            + Kind("Win", "in int total, ref Score score) => score.Value += total") + Track("Win", "ScoreSystem")
            + """
                [TimelineSystem]
                public ref partial struct LifeSystem
                {
                    public Span<Health> Health;
                    public Span<Mana> Mana;
                }

                [TimelineSystem]
                public ref partial struct ScoreSystem
                {
                    public Span<Score> Score;
                }
            }
            """;
        var sources = RunUnity(source);
        var own = Assert.Single(sources, s => s.Name == "TlUnity.LifeSystem.g.cs").Text;
        var fused = Assert.Single(sources, s => s.Name == "TlUnity.Fused.g.cs").Text;
        Assert.Equal(new[] { 2, 1 }, KindsOfEachJob(own, "LifeSystemPulsesJob_"));
        Assert.Equal(new[] { 2, 2 }, KindsOfEachJob(fused, "TlFusedPulsesJob0_"));

        static int[] KindsOfEachJob(string text, string name) => text.Split("public unsafe struct " + name).Skip(1)
            .Select(job => job[..job.IndexOf("public void Execute", StringComparison.Ordinal)].Split(" Pulse").Length - 1).ToArray();
    }

    [Fact]
    public void TlStateToggleInvalidatesCachedDirectColumnsForKindlessAndKindedSystems()
    {
        const string unityStubs = """
            namespace Unity.Entities
            {
                public interface IComponentData { }
            }
            """;
        const string systemsSource = """
            using System;
            using Tl;

            namespace Demo
            {
                [TimelineKind(Combine = KindCombine.Sum)]
                public struct StepKind
                {
                    public static void Combine(ref int total, in int next) => total += next;
                    public static void Apply(in int total, ref Stat stat) => stat.Value += total;
                }

                [TlClip("Demo/Step")]
                public struct StepClip { public int Delta; }

                [TimelineSystemMember(typeof(KindedSystem))]
                public struct StepTrack : ITlTrack<StepClip>
                {
                    [Feeds(typeof(StepKind))]
                    public static int Evaluate(in TlFrame<StepClip> frame) => frame.Clip.Delta;
                }

                [TimelineSystem]
                public ref partial struct KindedSystem
                {
                    public Span<Stat> Stats;
                }

                [TimelineSystem]
                public ref partial struct KindlessSystem
                {
                    public Span<Stat> Stats;
                }
            }
            """;
        const string plainState = """
            namespace Demo
            {
                public partial struct Stat { public int Value; }
            }
            """;
        const string directState = """
            namespace Demo
            {
                [Tl.TlState]
                public partial struct Stat { public int Value; }
            }
            """;
        var parse = new CSharpParseOptions(LanguageVersion.Latest);
        var stubsTree = CSharpSyntaxTree.ParseText(unityStubs, parse, "Stubs.cs");
        var systemsTree = CSharpSyntaxTree.ParseText(systemsSource, parse, "Systems.cs");
        var plainTree = CSharpSyntaxTree.ParseText(plainState, parse, "State.cs");
        var directTree = CSharpSyntaxTree.ParseText(directState, parse, "State.cs");
        var compilation = CSharpCompilation.Create(
            "Demo.Game",
            [stubsTree, systemsTree, plainTree],
            References(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
        GeneratorDriver driver = CSharpGeneratorDriver.Create([new TlGenUnityGenerator().AsSourceGenerator()], parseOptions: parse);

        driver = driver.RunGenerators(compilation);
        var initial = GeneratedMap(driver);
        Assert.DoesNotContain("TlUnity.States.g.cs", initial.Keys);
        Assert.Contains("public struct KindlessSystem_StatsData : IComponentData", initial["TlUnity.KindlessSystem.g.cs"], StringComparison.Ordinal);
        Assert.Contains("public struct KindedSystem_StatsData : IComponentData", initial["TlUnity.KindedSystem.g.cs"], StringComparison.Ordinal);
        Assert.Contains("KindlessSystem_StatsData", initial["TlUnity.Registration.g.cs"], StringComparison.Ordinal);
        Assert.Contains("KindedSystem_StatsData", initial["TlUnity.Registration.g.cs"], StringComparison.Ordinal);

        compilation = compilation.ReplaceSyntaxTree(plainTree, directTree);
        driver = driver.RunGenerators(compilation);
        var enabled = GeneratedMap(driver);
        Assert.Contains("partial struct Stat : global::Unity.Entities.IComponentData", enabled["TlUnity.States.g.cs"], StringComparison.Ordinal);
        Assert.Contains("public struct KindlessSystem_StatsData : IComponentData", enabled["TlUnity.KindlessSystem.g.cs"], StringComparison.Ordinal);
        Assert.Contains("ComponentTypeHandle<KindlessSystem_StatsData> StatsHandle", enabled["TlUnity.KindlessSystem.g.cs"], StringComparison.Ordinal);
        Assert.Contains("public struct KindedSystem_StatsData : IComponentData", enabled["TlUnity.KindedSystem.g.cs"], StringComparison.Ordinal);
        Assert.Contains("ComponentTypeHandle<KindedSystem_StatsData> StatsHandle", enabled["TlUnity.KindedSystem.g.cs"], StringComparison.Ordinal);
        Assert.Contains("ComponentTypeHandle<global::Demo.Stat>", enabled["TlUnity.KindedSystem.g.cs"], StringComparison.Ordinal);
        Assert.Contains("global::Demo.Stat", enabled["TlUnity.Registration.g.cs"], StringComparison.Ordinal);
        Assert.Contains("KindlessSystem_StatsData", enabled["TlUnity.Registration.g.cs"], StringComparison.Ordinal);
        Assert.Contains("KindedSystem_StatsData", enabled["TlUnity.Registration.g.cs"], StringComparison.Ordinal);

        var wrapperTrees = new[] { enabled["TlUnity.KindlessSystem.g.cs"], enabled["TlUnity.KindedSystem.g.cs"] }
            .Select(source => CSharpSyntaxTree.ParseText(source, parse).GetRoot().DescendantNodes()
                .OfType<Microsoft.CodeAnalysis.CSharp.Syntax.StructDeclarationSyntax>()
                .Single(node => node.Identifier.ValueText.EndsWith("_StatsData", StringComparison.Ordinal)))
            .Select(wrapper => CSharpSyntaxTree.ParseText("using Unity.Entities; namespace Demo { " + wrapper + " }", parse));
        var caller = CSharpSyntaxTree.ParseText("""
            using Demo;
            public static class MainCompatibleCaller
            {
                public static int Read(KindlessSystem_StatsData first, KindedSystem_StatsData second)
                    => first.Value.Value + second.Value.Value;
            }
            """, parse);
        var callerProbe = CSharpCompilation.Create("MainCompatibleCaller",
            wrapperTrees.Concat([stubsTree, plainTree, caller]), References(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        Assert.Empty(callerProbe.GetDiagnostics());

        compilation = compilation.ReplaceSyntaxTree(directTree, plainTree);
        driver = driver.RunGenerators(compilation);
        var reverted = GeneratedMap(driver);
        Assert.DoesNotContain("TlUnity.States.g.cs", reverted.Keys);
        Assert.Contains("public struct KindlessSystem_StatsData : IComponentData", reverted["TlUnity.KindlessSystem.g.cs"], StringComparison.Ordinal);
        Assert.Contains("public struct KindedSystem_StatsData : IComponentData", reverted["TlUnity.KindedSystem.g.cs"], StringComparison.Ordinal);
        Assert.Contains("KindlessSystem_StatsData", reverted["TlUnity.Registration.g.cs"], StringComparison.Ordinal);
        Assert.Contains("KindedSystem_StatsData", reverted["TlUnity.Registration.g.cs"], StringComparison.Ordinal);
    }

    [Fact]
    public void OnlyPlainArithmeticApplyGetsAVectorLoop()
    {
        const string source = """
            using System;
            using Tl;

            namespace ApplyLoops
            {
                [TlState]
                public partial struct Health { public int Value; }

                [TlState]
                public partial struct Shield { public int Value; }

                [TimelineKind(Accepts = KindEntries.Pulses)]
                public struct PeekKind
                {
                    public static void Combine(ref int total, in int next) => total += next;
                    public static void Apply(in int total, in Health health, ref Shield shield) => shield.Value += health.Value > total ? 1 : 0;
                }

                [TimelineKind(Combine = KindCombine.Sum)]
                public struct HealKind
                {
                    public static void Combine(ref int total, in int next) => total += next;
                    public static void Apply(in int total, ref Health health) => health.Value += total;
                }

                [TlClip("ApplyLoops/Peek")]
                public struct PeekClip { public int Threshold; }

                [TlClip("ApplyLoops/Heal")]
                public struct HealClip { public int Amount; }

                [TimelineSystemMember(typeof(PeekSystem))]
                public struct PeekTrack : ITlTrack<PeekClip>
                {
                    [Pulse(typeof(PeekKind), On = ClipEvent.Start)]
                    public static int Start(in TlFrame<PeekClip> frame) => frame.Clip.Threshold;
                }

                [TimelineSystemMember(typeof(HealSystem))]
                public struct HealTrack : ITlTrack<HealClip>
                {
                    [Feeds(typeof(HealKind))]
                    public static int Evaluate(in TlFrame<HealClip> frame) => frame.Clip.Amount;
                }

                [TimelineSystem]
                public ref partial struct PeekSystem
                {
                    public ReadOnlySpan<Health> Health;
                    public Span<Shield> Shield;
                }

                [TimelineSystem]
                public ref partial struct HealSystem
                {
                    public Span<Health> Health;
                }
            }
            """;
        var sources = RunUnity(source);
        var peek = Assert.Single(sources, s => s.Name == "TlUnity.PeekSystem.g.cs").Text;
        Assert.DoesNotContain("KindPackRows.Spread(", peek, StringComparison.Ordinal);
        Assert.Contains("ApplyLoops.PeekKind.Apply(in __t[__row], in __c0[__row], ref __c1[__row]);", peek, StringComparison.Ordinal);
        var heal = Assert.Single(sources, s => s.Name == "TlUnity.HealSystem.g.cs").Text;
        Assert.Contains("KindPackRows.Spread(__hits, __count, __on);", heal, StringComparison.Ordinal);
        Assert.Contains("ApplyLoops.HealKind.Apply(in __t[__row], ref __n0);", heal, StringComparison.Ordinal);
        Assert.Contains("__c0[__row].@Value = __on[__row] != 0 ? __n0.@Value : __o0.@Value;", heal, StringComparison.Ordinal);
    }

    const string PackedGame = """
        using Tl;
        namespace Packed
        {
            [TlState] public partial struct Lamp { public float Light; }
            [TlClip("Packed/Glow")] public struct GlowClip { public float Amount; }
            [TlKind(COMBINE)]
            public struct GlowKind
            {
                public static void Combine(ref float total, in float next) => total += next;
                public static void Apply(in float total, ref Lamp lamp) => lamp.Light += total;
            }
            public struct GlowTrack : ITlTrack<GlowClip>
            {
                [Feeds(typeof(GlowKind))] public static float Evaluate(in TlFrame<GlowClip> frame) => frame.Clip.Amount;
            }
        }
        """;

    [Theory]
    [InlineData("(Combine = KindCombine.Sum)")]
    [InlineData("")]
    public void TheGeneratedSystemPacksItsRows(string rule)
    {
        var made = RunUnity(PackedGame.Replace("(COMBINE)", rule, StringComparison.Ordinal));
        Assert.DoesNotContain(made, s => s.Name == "TlUnity.Fused.g.cs");
        Assert.DoesNotContain(made, s => s.Text.Contains("public static partial class TimelineJobs", StringComparison.Ordinal));
        Assert.Contains(made, s => s.Name == "TlUnity.AutoFused.g.cs");
        Assert.Contains(made, s => s.Text.Contains("KindDense.Register(", StringComparison.Ordinal) && s.Text.Contains("Lanes_0(index.Dense, __id0);", StringComparison.Ordinal));
        var auto = made.Single(s => s.Name == "TlUnity.AutoSystem.g.cs").Text;
        Assert.Contains("global::Tl.Generated.TimelineJobs.Fused _jobs;", auto, StringComparison.Ordinal);
        Assert.Contains("_jobs.Skip = 0ul;\n_jobs.Create(ref state);", auto, StringComparison.Ordinal);
        Assert.Contains(made, s => s.Text.Contains("__pk.Hits(__kid, __live)", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AForeignFeedOnlyRegistersPredecessorHandlesForASetter(bool sets)
    {
        var parse = new CSharpParseOptions(LanguageVersion.Latest);
        var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true);
        var references = References();
        var owner = CSharpCompilation.Create("ForeignKind.Owner", [CSharpSyntaxTree.ParseText($$"""
            using Tl;
            namespace Unity.Entities { public interface IComponentData { } }
            namespace ForeignKind.Owner
            {
                public struct Shield : Unity.Entities.IComponentData { public int Strength; }
                [TlKind(Sets = {{(sets ? "true" : "false")}})]
                public struct Shielding
                {
                    public static void Combine(ref int total, in int next) => total = System.Math.Max(total, next);
                    public static void Apply(in int total, ref Shield shield) => shield.Strength = total;
                    public static void Idle(ref Shield shield) => shield = default;
                }
            }
            """, parse)], references, options);
        using var image = new MemoryStream();
        var emitted = owner.Emit(image);
        Assert.True(emitted.Success, string.Join("\n", emitted.Diagnostics));

        var consumer = CSharpCompilation.Create("ForeignKind.Consumer", [CSharpSyntaxTree.ParseText("""
            using Tl;
            using ForeignKind.Owner;
            namespace ForeignKind.Consumer
            {
                [TlClip("Sample/Ward")] public struct WardClip { public int Strength; }
                public struct WardTrack : ITlTrack<WardClip>
                {
                    [Feeds(typeof(Shielding))]
                    public static int Ward(in TlFrame<WardClip> frame) => frame.Clip.Strength + frame.Tick;
                }
            }
            """, parse)], references.Add(MetadataReference.CreateFromImage(image.ToArray())), options);
        Assert.DoesNotContain(consumer.GetDiagnostics(), diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        var driver = CSharpGeneratorDriver.Create([new TlGenUnityGenerator().AsSourceGenerator()], parseOptions: parse).RunGenerators(consumer);
        Assert.DoesNotContain(driver.GetRunResult().Diagnostics, diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);

        var feed = GeneratedMap(driver)["TlUnity.FeedSystem.g.cs"];
        Assert.Contains("global::ForeignKind.Consumer.WardTrack.Ward(", feed, StringComparison.Ordinal);
        Assert.Contains("BufferTypeHandle<global::ForeignKind.Owner.ShieldingEntry>", feed, StringComparison.Ordinal);
        Assert.Contains("return global::Tl.Unity.KindStep.Schedule(ref job, _query, in index, dependsOn);", feed, StringComparison.Ordinal);
        if (!sets)
        {
            Assert.DoesNotContain("SetterSides", feed, StringComparison.Ordinal);
            Assert.DoesNotContain("EntityTypeHandle", feed, StringComparison.Ordinal);
            Assert.DoesNotContain("SetterPredecessor", feed, StringComparison.Ordinal);
            Assert.DoesNotContain("PlaybackFlags.HasSideState", feed, StringComparison.Ordinal);
            return;
        }

        Assert.Contains("[ReadOnly] public BufferTypeHandle<global::Tl.Unity.PlaybackSideState> SetterSides;", feed, StringComparison.Ordinal);
        Assert.Contains("[ReadOnly] public EntityTypeHandle EntityHandle;", feed, StringComparison.Ordinal);
        Assert.Contains("jobs._SetterSides = state.GetBufferTypeHandle<global::Tl.Unity.PlaybackSideState>(true);", feed, StringComparison.Ordinal);
        Assert.Contains("jobs._EntityHandle = state.GetEntityTypeHandle();", feed, StringComparison.Ordinal);
        Assert.Contains("_SetterSides.Update(ref state);", feed, StringComparison.Ordinal);
        Assert.Contains("_EntityHandle.Update(ref state);", feed, StringComparison.Ordinal);
        Assert.Contains("SetterSides = _SetterSides", feed, StringComparison.Ordinal);
        Assert.Contains("EntityHandle = _EntityHandle", feed, StringComparison.Ordinal);
        Assert.Contains("if (__play.Tick == 0 && (uint)(__play.Timeline - 1) < (uint)Index.TimelineCount && ((__play.Flags & global::Tl.PlaybackFlags.HasSideState) != 0 || Index.Timelines[__play.Timeline - 1].Loop > 1))", feed, StringComparison.Ordinal);
        Assert.Contains("global::Tl.KindRules.SetterPredecessor(__cross, __smp, __q, out var __laps);", feed, StringComparison.Ordinal);
        Assert.Contains("Index.SetterPredecessor(in chunk, ref SetterSides, EntityHandle, __row, __sample ? __cross[__q].Slot : __i, __play.Timeline, __laps);", feed, StringComparison.Ordinal);
        Assert.Contains("global::Tl.KindRules.SetPredecessor(ref __play, Index.Timelines, Index.TimelineCount, __before)", feed, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("BeatKind", true)]
    [InlineData("ZapKind", false)]
    public void APulseKindKeepsItsTurnWhenALaterKindSharesItsData(string name, bool keeps)
    {
        var game = PackedGame.Replace("(COMBINE)", "", StringComparison.Ordinal)
            .Replace("public struct GlowTrack", "[TlKind(Accepts = KindEntries.Pulses)] public struct " + name + " { public static void Combine(ref int total, in int next) => total += next; public static void Apply(in int total, ref Lamp lamp) => lamp.Light *= total; }\npublic struct GlowTrack", StringComparison.Ordinal)
            .Replace("[Feeds(typeof(GlowKind))]", "[Pulse(typeof(" + name + "), On = ClipEvent.Start)] public static int Beat(in TlFrame<GlowClip> frame) => 2;\n[Feeds(typeof(GlowKind))]", StringComparison.Ordinal);
        var made = RunUnity(game);
        Assert.Contains(made, s => s.Text.Contains("index.NeedsPulseValues(__id" + (keeps ? 0 : 1) + ")", StringComparison.Ordinal));
        Assert.Equal(keeps, made.Any(s => s.Text.Contains("index.KeepsTurn(__id0)", StringComparison.Ordinal)));
        Assert.DoesNotContain(made, s => s.Text.Contains("index.KeepsTurn(__id1)", StringComparison.Ordinal));
    }

    [Fact]
    public void AKindWithoutPackedValuesIsWalkedInsideThePackedJob()
    {
        var parse = new CSharpParseOptions(LanguageVersion.Latest);
        const string stubs = "namespace Unity.Entities { public interface IComponentData { } }";
        var sources = new[] { stubs, PackedGame.Replace("(COMBINE)", "", StringComparison.Ordinal).Replace("total += next", "total = total * 0.5f + next", StringComparison.Ordinal) };
        var compilation = CSharpCompilation.Create("Hello.Unity", sources.Select((text, i) => CSharpSyntaxTree.ParseText(text, parse, $"Source{i}.cs")), References(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
        var driver = CSharpGeneratorDriver.Create([new TlGenUnityGenerator().AsSourceGenerator()], parseOptions: parse).RunGenerators(compilation);
        Assert.DoesNotContain(driver.GetRunResult().Diagnostics, diagnostic => diagnostic.Id == "TLUNITY9110");
        var made = GeneratedMap(driver);
        Assert.Contains(made.Values, text => text.Contains("KindDense.Register(", StringComparison.Ordinal));
        Assert.DoesNotContain(made.Values, text => text.Contains("Lanes_0", StringComparison.Ordinal));
        Assert.Contains(made.Values, text => text.Contains("void Packed_0(", StringComparison.Ordinal));
        Assert.Contains(made.Values, text => text.Contains("if (__pk.Marks(__kid))\n{\nvar __on = __pk.Hits(__kid, __rows);", StringComparison.Ordinal));
        Assert.All(made.Values, text => Assert.Equal(text.Split("if (__pk.Marks(__kid))").Length, text.Split("__pk.Hits(").Length));
        Assert.DoesNotContain(made.Values, text => text.Contains("__pk.Read(", StringComparison.Ordinal));
    }

    [Fact]
    public void ASystemWithAContextSaysWhyThereIsNoFusedJobSet()
    {
        var parse = new CSharpParseOptions(LanguageVersion.Latest);
        const string stubs = "namespace Unity.Entities { public interface IComponentData { } }";
        const string system = """
            using System;
            using Tl;
            namespace Packed
            {
                public struct Sun { public float Height; }
                [TimelineSystem]
                public ref partial struct LampSystem
                {
                    public Span<Lamp> Lamps;
                    public ref Sun Sun;
                }
                public static class Uses { public const string Name = "TimelineJobs.Fused"; }
            }
            """;
        var sources = new[] { stubs, PackedGame.Replace("COMBINE", "Combine = KindCombine.Sum", StringComparison.Ordinal).Replace("ref Lamp lamp) =>", "ref Lamp lamp, in Sun sun) =>", StringComparison.Ordinal), system };
        var compilation = CSharpCompilation.Create("Hello.Unity", sources.Select((text, i) => CSharpSyntaxTree.ParseText(text, parse, $"Source{i}.cs")), References(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
        var driver = CSharpGeneratorDriver.Create([new TlGenUnityGenerator().AsSourceGenerator()], parseOptions: parse).RunGenerators(compilation);
        var warning = Assert.Single(driver.GetRunResult().Diagnostics, diagnostic => diagnostic.Id == "TLUNITY9110");
        Assert.Contains("'LampSystem' can't join it: it takes a context", warning.GetMessage(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.DoesNotContain("TlUnity.Fused.g.cs", GeneratedMap(driver).Keys);
    }

    static Dictionary<string, string> GeneratedMap(GeneratorDriver driver)
    {
        return driver.GetRunResult().Results
            .SelectMany(static result => result.GeneratedSources)
            .ToDictionary(
                static source => source.HintName,
                static source => source.SourceText.ToString().Replace("\r\n", "\n"),
                StringComparer.Ordinal);
    }

    static IReadOnlyList<(string Name, string Text)> RunUnity(params string[] sources)
    {
        const string unityStubs = """
            namespace Unity.Entities
            {
                public interface IComponentData { }
            }
            """;
        var parse = new CSharpParseOptions(LanguageVersion.Latest);
        var trees = sources.Select((text, index) => CSharpSyntaxTree.ParseText(text, parse, $"Source{index}.cs"))
            .Prepend(CSharpSyntaxTree.ParseText(unityStubs, parse, "UnityStubs.cs"));
        var compilation = CSharpCompilation.Create(
            "Hello.Unity",
            trees,
            References(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
        var driver = CSharpGeneratorDriver.Create([new TlGenUnityGenerator().AsSourceGenerator()], parseOptions: parse)
            .RunGenerators(compilation);
        var result = driver.GetRunResult();
        Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        return result.Results
            .SelectMany(static r => r.GeneratedSources)
            .Select(static s => (s.HintName, s.SourceText.ToString().Replace("\r\n", "\n")))
            .OrderBy(static s => s.HintName, StringComparer.Ordinal)
            .ToList();
    }

    static IReadOnlyList<(string Name, string Text)> Run(IIncrementalGenerator generator, params string[] sources)
    {
        var parse = new CSharpParseOptions(LanguageVersion.Latest);
        var compilation = CSharpCompilation.Create(
            "Hello.Game",
            sources.Select((text, index) => CSharpSyntaxTree.ParseText(text, parse, $"Source{index}.cs")),
            References(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
        var driver = CSharpGeneratorDriver.Create([generator.AsSourceGenerator()], parseOptions: parse).RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);
        Assert.DoesNotContain(diagnostics, diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        Assert.DoesNotContain(output.GetDiagnostics(), diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        return driver.GetRunResult().Results
            .SelectMany(static result => result.GeneratedSources)
            .Select(static source => (source.HintName, source.SourceText.ToString().Replace("\r\n", "\n")))
            .OrderBy(static source => source.HintName, StringComparer.Ordinal)
            .ToList();
    }

    static ImmutableArray<MetadataReference> References()
    {
        var platform = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);
        return [.. platform.Select(static path => (MetadataReference)MetadataReference.CreateFromFile(path)), MetadataReference.CreateFromFile(typeof(Tl.TlKindAttribute).Assembly.Location)];
    }
}
