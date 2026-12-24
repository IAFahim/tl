using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Tl.Gen.CSharp;
using Xunit;

namespace Tl.Gen.CSharp.Tests;

public sealed class NewStyleAnalyzerTests
{
    const string Source = """
        using Tl;
        namespace Portable;
        [TlState] public partial struct Push { public float X; }
        [TlClip("Push")] public struct PushClip { public float X; }
        [TlKind] public struct PushKind
        {
            public static void Combine(ref float total, in float next) => total += next;
            public static void Apply(in float total, ref Push push) => push.X += total;
        }
        public struct PushTrack : ITlTrack<PushClip>
        {
            [Feeds(typeof(PushKind))]
            public static float Evaluate(in TlFrame<PushClip> frame) => frame.Clip.X;
        }
        """;

    [Fact]
    public void OrdinaryAnalyzerEmitsTheSharedFrontEndSystem()
    {
        var parse = new CSharpParseOptions(LanguageVersion.Latest);
        var compilation = CSharpCompilation.Create("Portable.Pack", [CSharpSyntaxTree.ParseText(Source, parse, "Push.cs")], References(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true, optimizationLevel: OptimizationLevel.Release));
        GeneratorDriver driver = CSharpGeneratorDriver.Create([new TimelineIncrementalGenerator().AsSourceGenerator()], parseOptions: parse);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);
        Assert.Empty(diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));
        Assert.Empty(output.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error));
        var generated = string.Join("\n", driver.GetRunResult().GeneratedTrees.Select(tree => tree.ToString()));
        Assert.Contains("TlAuto_Portable_Pack", generated);
        Assert.Contains("global::Portable.PushKind.Apply", generated);
        Assert.Contains("global::Portable.PushTrack.Evaluate", generated);
        Assert.NotNull(output.GetTypeByMetadataName("Tl.Generated.TlAuto_Portable_Pack"));
        using var bytes = new MemoryStream();
        Assert.True(output.Emit(bytes).Success);
    }

    const string EventSource = """
        using Tl;
        namespace Portable;
        [TlState] public partial struct Push { public float X; }
        [TlClip("Push")] public struct PushClip { public float X; public int Amount; }
        public struct Strike { public int Amount; }
        public struct Ring { public int Count; }
        [TlKind] public struct PushKind
        {
            public static void Combine(ref float total, in float next) => total += next;
            public static void Apply(in float total, ref Push push) => push.X += total;
        }
        public struct PushTrack : ITlTrack<PushClip>
        {
            [Feeds(typeof(PushKind))]
            public static float Evaluate(in TlFrame<PushClip> frame) => frame.Clip.X;
            public static void OnClipStart(in TlFrame<PushClip> frame, ref Events<Strike> strikes) => strikes.Raise(new Strike { Amount = frame.Clip.Amount });
        }
        public struct BellTrack : ITlTrack<PushClip>
        {
            public static void OnClipEnd(in TlFrame<PushClip> frame, ref Events<Ring> rings) => rings.Raise(new Ring { Count = 1 });
        }
        """;

    [Fact]
    public void TrackClipEventsLandInTheAutoSystem()
    {
        var parse = new CSharpParseOptions(LanguageVersion.Latest);
        var compilation = CSharpCompilation.Create("Portable.Pack", [CSharpSyntaxTree.ParseText(EventSource, parse, "Push.cs")], References(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true, optimizationLevel: OptimizationLevel.Release));
        GeneratorDriver driver = CSharpGeneratorDriver.Create([new TimelineIncrementalGenerator().AsSourceGenerator()], parseOptions: parse);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);
        Assert.Empty(diagnostics.Where(d => d.Severity != DiagnosticSeverity.Hidden));
        Assert.Empty(output.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error));
        var auto = output.GetTypeByMetadataName("Tl.Generated.TlAuto_Portable_Pack");
        Assert.NotNull(auto);
        var fields = auto!.GetMembers().OfType<IFieldSymbol>().Select(field => field.Type.ToDisplayString()).ToArray();
        Assert.Contains("Tl.Events<Portable.Strike>", fields);
        Assert.Contains("Tl.Events<Portable.Ring>", fields);
        var generated = string.Join("\n", driver.GetRunResult().GeneratedTrees.Select(tree => tree.ToString()));
        Assert.Contains("global::Portable.PushTrack.OnClipStart", generated);
        Assert.Contains("global::Portable.BellTrack.OnClipEnd", generated);
        var key = 14695981039346656037UL;
        foreach (var c in "Tl.TlNoSettings`1<Portable.PushClip,\0Portable.PushClip") key = (key ^ c) * 1099511628211UL;
        Assert.Contains((key | 1UL) + "UL", generated);
        using var bytes = new MemoryStream();
        Assert.True(output.Emit(bytes).Success);
    }

    static string Kind(string name, string column) => $$"""
        [TlKind] public struct {{name}}Kind
        {
            public static void Combine(ref float total, in float next) => total += next;
            public static void Apply(in float total, ref {{column}} value) { }
        }
        public struct {{name}}Track : ITlTrack<Game.ShotClip>
        {
            [Feeds(typeof({{name}}Kind))] public static float Evaluate(in TlFrame<Game.ShotClip> frame) => frame.Clip.X;
        }

        """;

    static string Event(string name, string type) => $$"""
        public struct {{name}}Track : ITlTrack<Game.ShotClip>
        {
            public static void OnClipStart(in TlFrame<Game.ShotClip> frame, ref Events<{{type}}> events) => events.Raise(default);
        }

        """;

    const string NamedTypes = """
        using Tl;
        namespace Game
        {
            [TlClip("Shot")] public struct ShotClip { public float X; }
            public struct Health { public float X; }
            public struct Struck { public float X; }
            public struct Run { public float X; }
            public struct System { public float X; }
            public struct TlSystems { public float X; }
            public struct world { public float X; }
            public struct @event { public float X; }
            public struct Boost<T> where T : unmanaged { public T X; public struct Peak { public float X; } }
        }
        namespace Game.Fx { public struct Health { public float X; } }

        """;

    [Theory]
    [InlineData("global::Game.Health", "global::Game.Struck", "Health", "Struck")]
    [InlineData("global::Game.Health", "global::Game.Fx.Health", "Game_Health", "Game_Fx_Health")]
    [InlineData("global::Game.Health", "global::Game.Health", "Game_Health", "Game_Health_2")]
    [InlineData("global::Game.Run", "global::Game.TlSystems", "Game_Run", "Game_TlSystems")]
    [InlineData("global::Game.System", "global::Game.Run", "Game_System", "Game_Run")]
    [InlineData("global::Game.world", "global::Game.@event", "world", "Event")]
    [InlineData("global::Game.Health", "int", "Health", "Int")]
    [InlineData("global::Game.Boost<float>", "global::Game.Boost<int>", "Game_Boost_float", "Game_Boost_int")]
    [InlineData("global::Game.Boost<global::Game.Struck>", "global::Game.Struck", "Boost", "Struck")]
    [InlineData("global::Game.Boost<global::Game.Fx.Health>.Peak", "global::Game.Health", "Peak", "Health")]
    public void FieldsAreNamedAfterTheirType(string column, string raised, string columnField, string eventField)
    {
        var parse = new CSharpParseOptions(LanguageVersion.Latest);
        var source = NamedTypes + Kind("Applied", column) + Event("Raised", raised);
        var compilation = CSharpCompilation.Create("Portable.Pack", [CSharpSyntaxTree.ParseText(source, parse, "Names.cs")], References(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true, optimizationLevel: OptimizationLevel.Release));
        GeneratorDriver driver = CSharpGeneratorDriver.Create([new TimelineIncrementalGenerator().AsSourceGenerator()], parseOptions: parse);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);
        Assert.Empty(diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));
        Assert.Empty(output.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error));
        var auto = output.GetTypeByMetadataName("Tl.Generated.TlAuto_Portable_Pack")!;
        Assert.Equal([columnField, eventField], auto.GetMembers().OfType<IFieldSymbol>().Select(field => field.Name));
    }

    [Fact]
    public void RepeatedAnalyzerRunsKeepTheGeneratedSourceIdentical()
    {
        var parse = new CSharpParseOptions(LanguageVersion.Latest);
        var compilation = CSharpCompilation.Create("Portable.Pack", [CSharpSyntaxTree.ParseText(Source, parse, "Push.cs")], References(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
        GeneratorDriver driver = CSharpGeneratorDriver.Create([new TimelineIncrementalGenerator().AsSourceGenerator()], parseOptions: parse);
        driver = driver.RunGenerators(compilation);
        var first = driver.GetRunResult().GeneratedTrees.Select(tree => tree.ToString()).ToArray();
        driver = driver.RunGenerators(compilation);
        Assert.Equal(first, driver.GetRunResult().GeneratedTrees.Select(tree => tree.ToString()));
    }

    static IEnumerable<MetadataReference> References()
    {
        var paths = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);
        return paths.Append(typeof(ITrack<,>).Assembly.Location).Distinct().Select(path => MetadataReference.CreateFromFile(path));
    }
}
