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

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void EveryTestFrameworkOfAMixedProjectSeesTheAddedTest(bool nunit, bool mstest)
    {
        var others = new List<MetadataReference> { Built("Tl.Testing", Rules), Built("Quiet.Clips", Library) };
        if (nunit) others.Add(Built("nunit.framework", "namespace NUnit.Framework; public sealed class TestCaseSourceAttribute(string source) : System.Attribute { public string Source => source; }"));
        if (mstest) others.Add(Built("MSTest.TestFramework", "namespace Microsoft.VisualStudio.TestTools.UnitTesting; public sealed class TestClassAttribute : System.Attribute; public sealed class TestMethodAttribute : System.Attribute; public sealed class DynamicDataAttribute(string source) : System.Attribute { public string Source => source; }"));

        var added = Added([.. others])!;

        Assert.Contains("[global::Xunit.Theory", added);
        Assert.Equal(nunit, added.Contains("[global::NUnit.Framework.TestCaseSource(", StringComparison.Ordinal));
        Assert.Equal(mstest, added.Contains("UnitTesting.TestClass]", StringComparison.Ordinal));
        Assert.Equal(mstest, added.Contains("UnitTesting.DynamicData(", StringComparison.Ordinal));
        Assert.Single(added.Split("void Forward_and_back(").Skip(1));
    }

    [Fact]
    public void ATestProjectWithoutTheTestLibraryGetsNoTest()
    {
        Assert.Null(Added(Built("Quiet.Clips", Library)));
        Assert.Null(AddedTo("Game.Tests", NUnitTest, Built("Tl.Unity", Library), NUnit));
    }
}
