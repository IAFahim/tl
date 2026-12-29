using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Tl;
using Xunit;

namespace Tl.OnDemand.Tests;

public sealed class GeneratorTests
{
    const string Game = """
        using Tl;
        namespace Game;
        [TlState] public partial struct Life { public int Value; }
        [TlState] public partial struct Armor { public int Value; }
        public struct HitClip { public int Amount; }
        [TlKind(Accepts = KindEntries.Pulses)]
        public struct Hurt
        {
            public static void Combine(ref int total, in int next) => total += next;
            public static void Apply(in int total, in Armor armor, ref Life life) => life.Value -= total * armor.Value;
        }
        public struct HitTrack : ITlTrack<HitClip>
        {
            [Pulse(typeof(Hurt), On = ClipEvent.Start)] public static int Hit(in TlFrame<HitClip> frame) => frame.Clip.Amount;
        }

        """;

    static (IReadOnlyList<Diagnostic> Reported, IReadOnlyList<Diagnostic> Errors, GeneratorDriver Driver, Compilation Compilation) Run(string source, GeneratorDriver? driver = null) => Run([source], driver);

    static (IReadOnlyList<Diagnostic> Reported, IReadOnlyList<Diagnostic> Errors, GeneratorDriver Driver, Compilation Compilation) Run(string[] sources, GeneratorDriver? driver = null)
    {
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Where(path => Path.GetFileName(path) is not ("Tl.OnDemand.Tests.dll" or "Tl.Gen.CSharp.dll") && (sources.Length == 1 || !Path.GetFileName(path).StartsWith("Tl.Pack.", StringComparison.Ordinal))).Select(static path => MetadataReference.CreateFromFile(path));
        var compilation = CSharpCompilation.Create("Game", sources.Select(static source => CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Latest))), references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true, nullableContextOptions: NullableContextOptions.Enable));
        var path = typeof(GeneratorTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(static a => a.Key == "OnDemandGenerator").Value!;
        var generator = (IIncrementalGenerator)Activator.CreateInstance(Assembly.LoadFrom(path).GetType("Tl.Gen.CSharp.OnDemandGenerator")!)!;
        driver ??= CSharpGeneratorDriver.Create(generator);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var reported);
        return (reported, output.GetDiagnostics().Where(static d => d.Severity == DiagnosticSeverity.Error).ToList(), driver, compilation);
    }

    [Theory]
    [InlineData("[OnDemand] public partial struct View { public Life Life; public Armor Armor; }", null, null)]
    [InlineData("[OnDemand] public partial struct View { public Life Life; public readonly Armor Armor; }", null, null)]
    [InlineData("[OnDemand] public partial struct View { public Life Life; }", "TLGEN202", "also needs 'Game.Armor'")]
    [InlineData("[OnDemand] public partial struct View { public Armor Armor; }", "TLGEN205", "add the components your kinds' Apply takes by ref")]
    [InlineData("[OnDemand] public struct View { public Life Life; public Armor Armor; }", "TLGEN201", "must be a top-level partial struct")]
    [InlineData("public class Outer { [OnDemand] public partial struct View { public Life Life; public Armor Armor; } }", "TLGEN201", "must be a top-level partial struct")]
    [InlineData("[OnDemand] public partial struct View<T> where T : unmanaged { public Life Life; public Armor Armor; }", "TLGEN201", "must be a top-level partial struct")]
    [InlineData("[OnDemand] public partial struct View { public Life Life; public Armor Armor; public string Name; }", "TLGEN201", "managed fields")]
    [InlineData("[OnDemand] public partial struct View { public Life Life; public Life Other; public Armor Armor; }", "TLGEN201", "can appear once")]
    [InlineData("[OnDemand] public partial struct View { public Life Life { get; set; } public Armor Armor; }", "TLGEN201", "make it a field")]
    [InlineData("[OnDemand] public partial struct View { public Life Life; private Armor _armor; }", "TLGEN201", "field '_armor' is private")]
    [InlineData("[OnDemand] public partial struct View { }", "TLGEN201", "needs 1 to 63")]
    [InlineData("[OnDemand] public partial struct View { public readonly Life Life; public Armor Armor; }", "TLGEN201", "field 'Life' is readonly, but kind 'Game.Hurt' changes it")]
    [InlineData("[OnDemand] public readonly partial struct View { public readonly Life Life; public readonly Armor Armor; }", "TLGEN201", "not a record or readonly")]
    [InlineData("[OnDemand] public partial record struct View { public Life Life; public Armor Armor; }", "TLGEN201", "not a record or readonly")]
    public void TheStructIsCheckedAtBuildTime(string view, string? code, string? message) => Expect(Game + view, code, message);

    static string Glowing(string feeder, string kind, string more = "") => Game + $$"""
        [TlState] public partial struct Shine { public int Value; public int Peak; public float Soft; public byte Seen; public bool Up; {{more}} }
        public struct GlowClip { public int Amount; public float Soft; }
        public static class Settings { public static int Difficulty = 2; public static readonly int Fixed = 2; public static int Now => System.Environment.TickCount; public static int Twice(int n) => n * 2; }
        [TlKind] public struct Glow { {{kind}} }
        public struct GlowTrack : ITlTrack<GlowClip> { {{feeder}} }
        [OnDemand] public partial struct View { public Shine Shine; public Armor Armor; }
        """;

    const string Plain = "[Feeds(typeof(Glow))] public static int On(in TlFrame<GlowClip> frame) => frame.Clip.Amount;";
    const string Newest = "public static void Combine(ref int total, in int next) => total = next; ";
    const string Total = "public static void Combine(ref int total, in int next) => total += next; ";
    const string Put = Newest + "public static void Apply(in int total, ref Shine shine) => shine.Value = total;";

    [Theory]
    [InlineData("[Feeds(typeof(Glow))] public static int On(in TlFrame<GlowClip> frame, in Armor armor) => armor.Value;", "from 'Game.Armor', which can change between ticks")]
    [InlineData("[Feeds(typeof(Glow))] public static int On(in TlFrame<GlowClip> frame) => frame.Clip.Amount * Settings.Difficulty;", "it uses 'Settings.Difficulty', which can change between ticks")]
    [InlineData("[Feeds(typeof(Glow))] public static int On(in TlFrame<GlowClip> frame) => Settings.Now;", "it uses 'System.Environment.TickCount', which can change between ticks")]
    [InlineData("[Feeds(typeof(Glow))] public static int On(in TlFrame<GlowClip> frame) => System.Random.Shared.Next();", "'System.Random.Shared.Next()' is code that can't be checked")]
    [InlineData("[Feeds(typeof(Glow))] public static int On(in TlFrame<GlowClip> frame) => Settings.Twice(frame.Clip.Amount) * Settings.Fixed + System.Math.Max(1, (int)frame.WithinClip);", null)]
    public void AFeederMayOnlyLookAtTime(string feeder, string? message) => Expect(Glowing(feeder, Put), message == null ? null : "TLGEN204", message);

    [Theory]
    [InlineData(Put, "", null)]
    [InlineData(Newest + "public static void Apply(in int total, ref Shine shine) { shine.Value = total * 2; shine.Seen |= 1; shine.Up = true; }", "", null)]
    [InlineData(Newest + "public static void Apply(in int total, ref Shine shine) { shine.Value = 0; if (total > 3) shine.Value = total; }", "", null)]
    [InlineData(Newest + "public static void Apply(in int total, ref Shine shine) { if (total > 3) shine.Value = total; }", "", "only for some of its totals")]
    [InlineData(Newest + "public static void Apply(in int total, ref Shine shine) { if (total < 3) return; shine.Value = total; }", "", "only for some of its totals")]
    [InlineData(Total + "public static void Apply(in int total, ref Shine shine) { shine.Value += total; if (shine.Value > 1000) shine.Up = true; }", "", "it looks at 'shine.Value', a value that it changes itself")]
    [InlineData(Total + "public static void Apply(in int total, ref Shine shine) => shine.Value = System.Math.Min(20, shine.Value + total);", "", "it looks at 'shine.Value'")]
    [InlineData(Total + "public static void Apply(in int total, ref Shine shine) => shine.Value *= total;", "", "depends on the value that it changes")]
    [InlineData(Total + "public static void Apply(in int total, ref Shine shine) => shine.Value = shine.Value + (total > 5 ? 1 : 0);", "", null)]
    [InlineData(Total + "public static void Apply(in int total, ref Shine shine) { shine.Value += total; shine.Peak = total; }", "", "it adds to one field and replaces another, 'Value' and 'Peak'; split it into two kinds")]
    [InlineData(Total + "public static void Apply(in int total, ref Shine shine) { shine.Value += total; if (total > 5) shine.Seen |= 1; }", "", "only for some of its totals")]
    [InlineData(Total + "public static void Apply(in int total, ref Shine shine) => shine.Value += 100 / total;", "", null)]
    [InlineData(Total + "public static void Apply(in int total, ref Shine shine) => shine.Value += total * Settings.Difficulty;", "", "it uses 'Settings.Difficulty', which can change between ticks")]
    [InlineData(Total + "public static void Apply(in int total, ref Shine shine) => shine.Grow(total);", "public void Grow(int by) { for (var i = 0; i < by; i++) Value += i; Peak -= by; }", "it changes a component, or returns, inside a loop, which can't be followed")]
    [InlineData(Total + "public static void Apply(in int total, ref Shine shine) => shine.Grow(total);", "public void Grow(int by) { var sum = 0; for (var i = 0; i < by; i++) sum += i; Value += sum; Peak -= by; }", null)]
    [InlineData(Total + "public static void Apply(in int total, ref Shine shine) => shine.Grow(total);", "public void Grow(int by) { if (Peak < by) Value += by; }", "it looks at 'Peak'")]
    [InlineData(Total + "public static void Apply(in int total, ref Shine shine) { ref var value = ref shine.Value; value += total; }", "", null)]
    [InlineData(Total + "public static void Apply(in int total, ref Shine shine) { ref var value = ref shine.Value; if (value < 9) value += total; }", "", "it looks at 'value'")]
    [InlineData(Total + "public static void Apply(in int total, in Armor armor, ref Shine shine) => shine.Value += total * armor.Value;", "", null)]
    [InlineData(Total + "public static void Apply(in int total, in Armor armor, ref Shine shine) => shine.Value += total - armor.Value;", "", "what it adds isn't its total")]
    [InlineData(Total + "public static void Apply(in int total, in Armor armor, ref Shine shine) => shine.Soft += total * armor.Value;", "", "in the same number type")]
    [InlineData(Total + "public static void Apply(in int total, in Armor armor, ref Shine shine) { if (total > armor.Value) shine.Value += total; }", "", "what it adds isn't its total")]
    [InlineData(Total + "public static void Apply(in int total, ref Shine shine) => shine.Value += total; public static void Idle(ref Shine shine) => shine.Value = 0;", "", "its Apply and its Idle have to put a value in the same fields, every time")]
    [InlineData(Newest + "public static void Apply(in int total, ref Shine shine) { shine.Value = total; shine.Seen = 1; } public static void Idle(ref Shine shine) => shine.Value = 0;", "", "its Apply and its Idle have to put a value in the same fields, every time")]
    [InlineData(Newest + "public static void Apply(in int total, ref Shine shine) => shine.Value = total; public static void Idle(ref Shine shine) => shine.Value = shine.Value * 9 / 10;", "", "it looks at 'shine.Value'")]
    [InlineData(Newest + "public static void Apply(in int total, ref Shine shine) => shine.Value = total; public static void Idle(ref Shine shine) => shine.Value = 0;", "", null)]
    [InlineData("public static void Combine(ref int total, in int next) => total = System.Math.Min(50, total + next); public static void Apply(in int total, ref Shine shine) => shine.Value += total;", "", null)]
    [InlineData("public static void Combine(ref int total, in int next) => total += next * Settings.Difficulty; public static void Apply(in int total, ref Shine shine) => shine.Value += total;", "", "it uses 'Settings.Difficulty', which can change between ticks")]
    public void AKindIsProvenAtBuildTime(string kind, string more, string? message) => Expect(Glowing(Plain, kind, more), message == null ? null : "TLGEN206", message);

    [Theory]
    [InlineData("_hidden", "int _hidden; public void Grow(int by) => _hidden += by;")]
    [InlineData("Price", "public decimal Price; public void Grow(int by) => Price += by;")]
    public void AddingToAFieldThatCannotBeReachedIsRefused(string name, string more)
        => Expect(Glowing(Plain, Total + "public static void Apply(in int total, ref Shine shine) => shine.Grow(total);", more), name == "Price" ? "TLGEN206" : "TLGEN203", name == "Price" ? "depends on the value that it changes" : "Shine._hidden");

    const string Second = """
        public struct OtherClip { public int Amount; }
        [TlKind(Order = 1)] public struct Other
        {
            public static void Combine(ref int total, in int next) => total += next;
            public static void Apply(APPLY
        }
        public struct OtherTrack : ITlTrack<OtherClip> { [Feeds(typeof(Other))] public static int On(in TlFrame<OtherClip> frame) => frame.Clip.Amount; }
        """;

    [Theory]
    [InlineData("in int total, ref Shine shine) => shine.Value += total;", null)]
    [InlineData("in int total, ref Shine shine) => shine.Value = total;", null)]
    [InlineData("in int total, ref Shine shine) { shine.Peak += total; shine.Seen |= 2; }", null)]
    [InlineData("in int total, ref Shine shine) { shine.Peak += total; shine.Seen = 2; }", "it changes 'Shine.Seen' in a different way from kind 'Game.Glow'")]
    [InlineData("in int total, in Shine shine, ref Armor armor) => armor.Value += total * shine.Value;", "it reads 'Game.Shine', which kind 'Game.Glow' changes")]
    public void KindsThatShareAComponentAreCheckedTogether(string apply, string? message)
        => Expect(Glowing(Plain, Total + "public static void Apply(in int total, ref Shine shine) { shine.Value += total; shine.Seen |= 1; }") + Second.Replace("APPLY", apply), message == null ? null : "TLGEN206", message);

    [Fact]
    public void StructsWhoseNamesLookAlikeGetTheirOwnFiles()
        => Expect("using Tl;\nnamespace A_B { [OnDemand] public partial struct C { public Game.Life Life; public Game.Armor Armor; } }\nnamespace A { [OnDemand] public partial struct B_C { public Game.Life Life; public Game.Armor Armor; } }\n" + Game.Replace("using Tl;\nnamespace Game;", "namespace Game {") + "}", null, null);

    [Fact]
    public void TheShippedPacksAreProvenFromTheirSource()
    {
        var root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "tl.slnx"))) root = Path.GetDirectoryName(root)!;
        var sources = new[] { "tests/Fixtures/Force", "tests/Fixtures/Influence", "demos/shared/Inventory/Tl.Pack.Inventory", "packs/Motion/Tl.Pack.Motion", "demos/shared/Stats/Tl.Pack.Stats" }.SelectMany(pack => Directory.GetFiles(Path.Combine(root, pack), "*.cs")).Select(File.ReadAllText);
        var views = "using Tl; [OnDemand] public partial struct View { public Tl.Pack.Force.Force Force; public Tl.Pack.Influence.Emission Emission; public Tl.Pack.Inventory.Bag Bag; public Tl.Pack.Stats.Health Health; public Tl.Pack.Stats.Attack Attack; public Tl.Pack.Motion.Tint Tint; public Tl.Pack.Motion.Pose Pose; }";
        var shipped = Run([views]);
        var proven = Run([.. sources, views]);
        Assert.Empty(shipped.Reported);
        Assert.Empty(proven.Reported);
        Assert.Contains("Tl.Pack.Motion.MotionStep", Generated(proven.Driver));
        Assert.Equal(Generated(shipped.Driver), Generated(proven.Driver));

        static string Generated(GeneratorDriver driver) => System.Text.RegularExpressions.Regex.Replace(string.Join("\n", driver.GetRunResult().GeneratedTrees.Select(static t => t.ToString())), "[0-9]+", "#");
    }

    [Fact]
    public void AGroupedKindIsRefused()
        => Expect(Game.Replace("Accepts = KindEntries.Pulses", "Accepts = KindEntries.Pulses, Group = \"vitals\"") + "[OnDemand] public partial struct View { public Life Life; public Armor Armor; }", "TLGEN202", "is in the group 'vitals'");

    [Fact]
    public void AStructInTheGlobalNamespaceWorks()
        => Expect("using Tl; using Game;\n[OnDemand] public partial struct View { public Life Life; public Armor Armor; }\n" + Game.Replace("using Tl;\nnamespace Game;", "namespace Game {") + "}", null, null);

    [Fact]
    public void AnUnrelatedEditKeepsTheGeneratedSources()
    {
        const string view = "[OnDemand] public partial struct View { public Life Life; public Armor Armor; }";
        var first = Run(Game + view);
        var second = Run(Game + view + "\npublic static class Unrelated { public const int Value = 3; }", first.Driver);
        Assert.Equal(first.Driver.GetRunResult().GeneratedTrees.Select(static t => t.ToString()), second.Driver.GetRunResult().GeneratedTrees.Select(static t => t.ToString()));
        Assert.Empty(second.Errors);
    }

    static void Expect(string source, string? code, string? message)
    {
        var (reported, errors, _, _) = Run(source);
        if (code == null)
        {
            Assert.Empty(reported);
            Assert.Empty(errors);
            return;
        }
        var found = Assert.Single(reported);
        Assert.Equal(code, found.Id);
        Assert.Contains(message!, found.GetMessage());
        Assert.True(found.Location.IsInSource);
    }
}
