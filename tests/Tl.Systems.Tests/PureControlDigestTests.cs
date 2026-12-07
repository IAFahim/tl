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

    static ulong[] CertifiedTrace(Action<PlaybackTable, KindStore, int> observe)
    {
        var method = Host.Value.GetType("KindPure.PureControlHost", true)!.GetMethod("CertifiedTrace")!;
        return (ulong[])method.Invoke(null, [observe])!;
    }

    static FieldInfo StoreField(string name) => typeof(KindStore).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!;

    [Fact]
    public unsafe void ConcurrentSettlementOfCertifiedRowsMatchesEveryExplicitStepThroughSeekAndRewind()
    {
        var dense = StoreField("DenseEnabled");
        var certified = StoreField("_deferWraps");
        var expected = CertifiedTrace((_, store, _) => dense.SetValue(store, false));
        var serial = CertifiedTrace((table, store, step) =>
        {
            if (step is 82 or 108)
            {
                Assert.True((bool)certified.GetValue(store)!);
                Assert.True(table.SystemView.IsDense(0));
                Assert.True(table.SystemView.IsDense(1));
            }
        });
        var concurrent = CertifiedTrace((table, _, _) => Parallel.For(0, table.EntityCapacity, row => table.Settle(row)));
        Assert.Equal(expected, serial);
        var digest = TlStateHash.Begin();
        foreach (var hash in expected) digest.Lane(hash);
        var controls = Host.Value.GetType("KindPure.PureControls", true)!;
        var pinned = (ulong)controls.GetField("CertifiedDigest")!.GetRawConstantValue()!;
        Assert.Equal(pinned, digest.Value);
        Assert.Equal(expected, concurrent);
    }

    [Fact]
    public unsafe void RestoreDiscardsTheUnsettledSegmentAndSpillsNeverReserveDenseOrigins()
    {
        using var image = new PlaybackImage();
        CertifiedTrace((table, store, step) =>
        {
            if (step == 0) table.Save(image);
            if (step == 80)
            {
                Assert.True(table.SystemView.IsDense(0));
                var anchor = (ushort*)Pointer.Unbox(StoreField("_denseSince").GetValue(store)!);
                var since = anchor[0];
                Assert.NotEqual(table.SystemView.Clock, since);
                table.Restore(image);
                Assert.False(table.SystemView.IsDense(0));
                Assert.Equal(since, anchor[0]);
                for (var i = 0; i < 64; i++) table.Start(0, 4, 1);
            }
            if (step == 81)
            {
                Assert.True(table.CountOf(0) > table.SlotsPerEntity);
                Assert.False(table.SystemView.IsDense(0));
                Assert.True(table.SystemView.BlockOrigins == null);
            }
        });
    }

    [Fact]
    public void MixedControlDenseCoverageMatchesTheSharedReceipt()
    {
        var controls = Host.Value.GetType("KindPure.PureControls", true)!;
        var expected = (int)controls.GetField("MixedDenseRowSteps")!.GetRawConstantValue()!;
        var actual = (int)Host.Value.GetType("KindPure.PureControlHost", true)!.GetMethod("MixedDenseRowSteps")!.Invoke(null, null)!;
        Assert.Equal(expected, actual);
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
    [InlineData(8, 0x7C379862DEC7069EUL)]
    [InlineData(9, 0xB6D333F582A1C768UL)]
    public void EachUnityControlScriptHashesLikeThePinnedDotNetDigest(int control, ulong pinned)
    {
        var controls = Host.Value.GetType("KindPure.PureControls", true)!;
        var first = (byte[])controls.GetMethod("Library")!.Invoke(null, [false])!;
        var second = (byte[])controls.GetMethod("Library")!.Invoke(null, [true])!;
        var digest = (ulong)Host.Value.GetType("KindPure.PureControlHost", true)!.GetMethod("Digest")!.Invoke(null, [control, first, second])!;
        Assert.True(pinned == digest, $"{Enum.GetName(controls.Assembly.GetType("KindPure.PureControl", true)!, control)} hashes {digest:X16}, pinned {pinned:X16}.");
    }
}
