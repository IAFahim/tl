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
            public static void Apply(in int total, in Armor armor, ref Life life) => life.Value -= total - armor.Value;
        }
        public struct HitTrack : ITlTrack<HitClip>
        {
            [Pulse(typeof(Hurt), On = ClipEvent.Start)] public static int Hit(in TlFrame<HitClip> frame) => frame.Clip.Amount;
        }

        """;

    static (IReadOnlyList<Diagnostic> Reported, IReadOnlyList<Diagnostic> Errors, GeneratorDriver Driver, Compilation Compilation) Run(string source, GeneratorDriver? driver = null)
    {
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Where(static path => Path.GetFileName(path) is not ("Tl.OnDemand.Tests.dll" or "Tl.Gen.CSharp.dll")).Select(static path => MetadataReference.CreateFromFile(path));
        var compilation = CSharpCompilation.Create("Game", [CSharpSyntaxTree.ParseText(source)], references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true, nullableContextOptions: NullableContextOptions.Enable));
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
    public void TheStructIsCheckedAtBuildTime(string view, string? code, string? message) => Expect(Game + view, code, message);

    [Theory]
    [InlineData("[Feeds(typeof(Glow))] public static int Shine(in TlFrame<GlowClip> frame, in Armor armor) => armor.Value;", "public int Value;", "TLGEN204", "from 'Game.Armor', which can change between ticks")]
    [InlineData("[Feeds(typeof(Glow))] public static int Shine(in TlFrame<GlowClip> frame) => 1;", "int _value; public int Value { get => _value; set => _value = value; }", "TLGEN203", "holds 'Shine._value'")]
    [InlineData("[Feeds(typeof(Glow))] public static int Shine(in TlFrame<GlowClip> frame) => 1;", "public int Value; public System.IntPtr Handle;", "TLGEN203", "holds 'Shine.Handle'")]
    [InlineData("[Feeds(typeof(Glow))] public static int Shine(in TlFrame<GlowClip> frame) => 1;", "public int Value { get; set; }", "TLGEN203", "holds 'Shine.Value'")]
    [InlineData("[Feeds(typeof(Glow))] internal static int Shine(in TlFrame<GlowClip> frame) => 1;", "public int Value; public char Letter; public decimal Price;", "TLGEN203", "can't be checked from here")]
    public void KindsAndFeedersAreCheckedAtBuildTime(string feeder, string fields, string? code, string? message)
        => Expect(Game + $$"""
            [TlState] public partial struct Shine { {{fields}} }
            public struct GlowClip { public int Amount; }
            [TlKind] public struct Glow
            {
                public static void Combine(ref int total, in int next) => total = next;
                public static void Apply(in int total, ref Shine shine) => shine.Value = total;
            }
            public struct GlowTrack : ITlTrack<GlowClip> { {{feeder}} }
            [OnDemand] public partial struct View { public Shine Shine; public Armor Armor; }
            """, code, message);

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
