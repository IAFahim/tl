using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Tl.Gen.CSharp.Tests;

public sealed class GoesBackTests
{
    const string Library = """
        using Tl;
        namespace Quiet;
        [TlClip("Push")] public struct PushClip { public float X; }
        """;

    const string Test = "public class GameTests { [Xunit.Fact] public void Runs() { } }";

    const string NUnitTest = "public class GameTests { [NUnit.Framework.Test] public void Runs() { } }";

    static MetadataReference NUnit => Built("nunit.framework", "namespace NUnit.Framework; public sealed class TestAttribute : System.Attribute;");

    const string Rules = "namespace Tl.Testing; public static class GoesBack;";

    static CSharpCompilation Compile(string name, string text, params MetadataReference[] others)
    {
        var platform = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Append(typeof(ITrack<,>).Assembly.Location).Distinct().Select(static path => MetadataReference.CreateFromFile(path));
        return CSharpCompilation.Create(name, [CSharpSyntaxTree.ParseText(text)], [.. platform, .. others], new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }

    static MetadataReference Built(string name, string text)
    {
        using var image = new MemoryStream();
        var result = Compile(name, text).Emit(image);
        Assert.True(result.Success, string.Join("\n", result.Diagnostics));
        return MetadataReference.CreateFromImage(image.ToArray());
    }

    static string? Added(params MetadataReference[] others) => AddedTo("Game.Tests", Test, others);

    static string? AddedTo(string project, string text, params MetadataReference[] others)
        => CSharpGeneratorDriver.Create(new TimelineIncrementalGenerator()).RunGenerators(Compile(project, text, others)).GetRunResult()
            .GeneratedTrees.SingleOrDefault(static tree => tree.FilePath.EndsWith(GoesBackEmitter.File, StringComparison.Ordinal))?.ToString();

    [Fact]
    public void ATestProjectIsHeldToEveryLibraryItReferencesAlsoOneItNeverUses()
    {
        var added = Added(Built("Tl.Testing", Rules), Built("Quiet.Clips", Library), Built("Plain", "public class Nothing;"));

        Assert.Contains("[global::Xunit.Theory", added);
        Assert.Contains("namespace Tl.Generated.Game_Tests\n", added!.ReplaceLineEndings("\n"));
        Assert.Contains("\"Quiet.Clips\"", added);
        Assert.DoesNotContain("\"Plain\"", added);
    }

    [Fact]
    public void InUnityTheEditorIsAskedForTheTestLibraryBecauseItIsAlwaysThere()
    {
        var added = AddedTo("Game.Tests", NUnitTest, Built("Tl.Unity", Library), NUnit);

        Assert.Contains("\"Tl.Testing.GoesBack, Tl.Unity.Testing\"", added);
        Assert.Contains("\"Tl.Unity\"", added);
        Assert.Contains("#if UNITY_EDITOR\nnamespace Tl.Generated.Game_Tests\n", added!.ReplaceLineEndings("\n"));
        Assert.EndsWith("#endif", added.TrimEnd());
    }

    [Fact]
    public void InUnityTlsOwnEngineTestsAreLeftAlone()
        => Assert.Null(AddedTo("Engine.Tests", NUnitTest, Built("Tl.Unity", "[assembly: System.Runtime.CompilerServices.InternalsVisibleTo(\"Engine.Tests\")]\npublic class Engine;"), NUnit));

    [Fact]
    public void InNetATestProjectWithoutTheTestLibraryGetsATestThatFails()
    {
        var added = Added(Built("Quiet.Clips", Library));

        Assert.Contains("[global::Xunit.Fact]", added);
        Assert.Contains("throw new global::System.InvalidOperationException(\"Game.Tests uses tl, but nothing proves that its clips go back. Add a reference to Tl.Testing to this project.", added);
    }

    [Fact]
    public void InNetTlsOwnEngineTestsAreLeftAlone() => Assert.Null(AddedTo("Tl.Core.Tests", Test, Built("Quiet.Clips", Library)));

    [Fact]
    public void InNetAProjectWithoutTestsIsLeftAlone() => Assert.Null(AddedTo("Game", Library, Built("Quiet.Clips", Library)));

    [Fact]
    public void InUnityAnAssemblyWithoutTestsIsLeftAlone() => Assert.Null(AddedTo("Game", Library, Built("Tl.Unity", Library), NUnit));
}
