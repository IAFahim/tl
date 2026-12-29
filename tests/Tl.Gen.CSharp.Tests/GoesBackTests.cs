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

    static string? Added(params MetadataReference[] others)
        => CSharpGeneratorDriver.Create(new TimelineIncrementalGenerator()).RunGenerators(Compile("Game.Tests", "", others)).GetRunResult()
            .GeneratedTrees.SingleOrDefault(static tree => tree.FilePath.EndsWith(GoesBackEmitter.File, StringComparison.Ordinal))?.ToString();

    [Fact]
    public void ATestProjectIsHeldToEveryLibraryItReferencesAlsoOneItNeverUses()
    {
        var added = Added(Built("Tl.Testing", Rules), Built("Quiet.Clips", Library), Built("Plain", "public class Nothing;"));

        Assert.Contains("[global::Xunit.Theory", added);
        Assert.Contains("\"Quiet.Clips\"", added);
        Assert.DoesNotContain("\"Plain\"", added);
    }

    [Fact]
    public void AProjectWithoutTheTestLibraryGetsNoTest() => Assert.Null(Added(Built("Quiet.Clips", Library)));
}
