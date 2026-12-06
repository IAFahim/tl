using System.Reflection;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Tl.Gen.CSharp;
using Tl.Gen.Tlb;
using Xunit;

namespace Tl.Systems.Tests;

public sealed class PureControlDigestTests
{
    static readonly Lazy<Assembly> Host = new(Build);

    static byte[] Compile(string name, IEnumerable<string> sources, IEnumerable<MetadataReference> references, bool generate)
    {
        var parse = new CSharpParseOptions(LanguageVersion.Latest);
        var compilation = CSharpCompilation.Create(name, sources.Select((s, i) => CSharpSyntaxTree.ParseText(s, parse, name + i + ".cs")), references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true, optimizationLevel: OptimizationLevel.Release, nullableContextOptions: NullableContextOptions.Enable));
        if (generate)
        {
            var emitted = SystemGeneration.Emit(compilation, "KindShape");
            Assert.True(emitted.Diagnostics.Count == 0, string.Join("\n", emitted.Diagnostics.Select(static d => d.Code + ": " + d.Message)));
            foreach (var artifact in emitted.Artifacts) compilation = compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText(artifact.Content, parse, artifact.RelativePath));
        }
        using var stream = new MemoryStream();
        var result = compilation.Emit(stream);
        Assert.True(result.Success, string.Join("\n", result.Diagnostics.Where(static d => d.Severity == DiagnosticSeverity.Error)));
        return stream.ToArray();
    }

    static Assembly Build()
    {
        var bake = typeof(LibraryBake).Assembly.Location;
        var references = EmissionTests.References().Where(r => r.Display != bake).Append(MetadataReference.CreateFromFile(bake)).ToList();
        var domain = Compile("KindShape", [EmissionTests.ReadResource("Tl.Systems.Tests.KindShapeBench.PureDomain.cs")], references, true);
        var host = Compile("PureControlHost", [EmissionTests.ReadResource("Tl.Systems.Tests.PureControls.PureControls.cs"), EmissionTests.ReadResource("Tl.Systems.Tests.PureControls.PureControlHost.cs")], references.Append(MetadataReference.CreateFromImage(domain)), false);
        var context = new AssemblyLoadContext("PureControls");
        context.LoadFromStream(new MemoryStream(domain));
        return context.LoadFromStream(new MemoryStream(host));
    }

    [Theory]
    [InlineData(0, 0xE75038D29470FB0DUL)]
    [InlineData(1, 0x27C7AE40CEE0F18FUL)]
    [InlineData(2, 0x6A6A2675D1B1C4A7UL)]
    [InlineData(3, 0xBB43CA6FCF202054UL)]
    [InlineData(4, 0x165EA3ADE02CEA05UL)]
    [InlineData(5, 0x621F2D813DB41A50UL)]
    [InlineData(6, 0x274928F50EA2688EUL)]
    [InlineData(7, 0x280EFAF900AA74F1UL)]
    [InlineData(8, 0x914F84DE0581C0E6UL)]
    [InlineData(9, 0x08BB734C30445F3DUL)]
    public void EachUnityControlScriptHashesLikeThePinnedDotNetDigest(int control, ulong pinned)
    {
        var controls = Host.Value.GetType("KindPure.PureControls", true)!;
        var first = (byte[])controls.GetMethod("Library")!.Invoke(null, [false])!;
        var second = (byte[])controls.GetMethod("Library")!.Invoke(null, [true])!;
        var digest = (ulong)Host.Value.GetType("KindPure.PureControlHost", true)!.GetMethod("Digest")!.Invoke(null, [control, first, second])!;
        Assert.True(pinned == digest, $"{Enum.GetName(controls.Assembly.GetType("KindPure.PureControl", true)!, control)} hashes {digest:X16}, pinned {pinned:X16}.");
    }
}
