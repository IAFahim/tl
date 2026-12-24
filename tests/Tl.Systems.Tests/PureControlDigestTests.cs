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

    [Theory]
    [InlineData("Returned", 14)]
    [InlineData("Parked", 3)]
    [InlineData("Handed", 31)]
    public void PromotionCreditsOnlyCrossingsAndTheForwardBegin(string motion, int expected)
    {
        var method = Host.Value.GetType("KindPure.PureControlHost", true)!.GetMethod("Promotion")!;
        Assert.Equal(expected, (int)method.Invoke(null, [motion])!);
    }

    [Fact]
    public void PromotionKeepsTheLastAcceptedHitAndDropsTheRejectedHit()
    {
        var method = Host.Value.GetType("KindPure.PureControls", true)!.GetMethod("FilteredPromotion")!;
        Assert.Equal(new[] { 2, 1, 1, 254, 3, 3, 1, 0 }, (int[])method.Invoke(null, null)!);
    }

    [Theory]
    [InlineData(false, 999_997)]
    [InlineData(true, 1_000_000)]
    public void AnArcHitIsDeliveredOnlyIfItsKindIsEnabledAtFlush(bool disable, int expected)
    {
        var method = Host.Value.GetType("KindPure.PureControlHost", true)!.GetMethod("FlushArcHit")!;
        Assert.Equal(expected, (int)method.Invoke(null, [disable])!);
    }

    [Fact]
    public void DenseClockRolloverKeepsTheOneLiveSlotExact()
    {
        var method = Host.Value.GetType("KindPure.PureControlHost", true)!.GetMethod("ClockCycle")!;
        Assert.Equal(new ushort[] { 2, 0, 0, 0 }, (ushort[])method.Invoke(null, null)!);
    }

    [Fact]
    public unsafe void ConcurrentSettlementOfCertifiedRowsMatchesEveryExplicitStepThroughSeekAndRewind()
    {
        var dense = StoreField("DenseEnabled");
        var expected = CertifiedTrace((_, store, _) => dense.SetValue(store, false));
        var serial = CertifiedTrace((table, _, step) =>
        {
            if (step is 82 or 108)
            {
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
    public unsafe void RestoringASpilledRowMatchesAnUndisturbedWorld()
    {
        using var image = new PlaybackImage();
        ulong[] Run(bool restore) => CertifiedTrace((table, _, step) =>
        {
            if (step == 0)
            {
                Assert.True(table.SystemView.Blocks == null);
                for (var i = 0; i < 64; i++) table.Start(0, 4, 1);
            }
            if (step == 80)
            {
                Assert.Equal(66, table.SlotCountOf(0));
                Assert.True(table.SystemView.IsDense(0));
                if (restore)
                {
                    table.Save(image);
                    table.Restore(image);
                    Assert.False(table.SystemView.IsDense(0));
                }
            }
        });
        Assert.Equal(Run(false), Run(true));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(255)]
    public unsafe void CertifiedSpillMatchesExplicitPulsesNextHistoryAndKeys(int horizon)
    {
        var method = Host.Value.GetType("KindPure.PureControlHost", true)!.GetMethod("SpilledTrace")!;
        ulong[] Run(bool dense, bool restore = false) => (ulong[])method.Invoke(null, [
            (Action<KindStore>)(store => store.DenseEnabled = dense),
            (Action<PlaybackTable, int, int>)((table, step, health) =>
            {
                var view = table.SystemView;
                if (!dense)
                    Assert.False(view.IsDense(0));
                if (step is 4 or 5 or 11)
                {
                    Assert.Equal(dense, view.IsDense(0));
                    Assert.Equal(5, table.SlotCountOf(0));
                }
                if (step is 4 or 5 or 6) Assert.Equal(100, health);
                if (step == 5) Assert.Equal((ushort)3, table.View.SlotOf(0, 0)->Tick);
                if (step == 10) Assert.Equal((ushort)2, table.View.SlotOf(0, 0)->Timeline);
                if (step == 13) Assert.Equal(((ushort)2, (ushort)0), (table.View.SlotOf(0, 0)->Timeline, table.View.SlotOf(0, 0)->Tick));
                if (step == 14)
                {
                    var slot = table.View.SlotOf(0, 0);
                    Assert.Equal(((ushort)1, (ushort)7), (slot->Timeline, slot->Tick));
                    Assert.Equal(17u, table.InstanceKeyOf(0, 0));
                }
                if (step == 14)
                    Assert.Equal(new uint[] { 31, 0, 33, 34 }, Enumerable.Range(1, 4).Select(i => table.InstanceKeyOf(0, i)));
                if (step == 16) Assert.False(table.IsPlaying(0, 3));
            }), restore, horizon])!;
        var exact = Run(false);
        Assert.Equal(exact, Run(true));
        Assert.Equal(exact, Run(true, true));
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
    [InlineData(0, 0x254AFAB410B27D9FUL)]
    [InlineData(1, 0xBCBBA053126DB6F7UL)]
    [InlineData(2, 0xEA6C234CEB108D37UL)]
    [InlineData(3, 0x8EE25F112B25D212UL)]
    [InlineData(4, 0xC7322EFB6F816E6BUL)]
    [InlineData(5, 0xECEB86588119DB6BUL)]
    [InlineData(6, 0xE5C6C368586A1F33UL)]
    [InlineData(7, 0xF277B5EBE4FE9FE0UL)]
    [InlineData(8, 0x7081DC8213ABA316UL)]
    [InlineData(9, 0xA3E9B127B6F48913UL)]
    public void EachUnityControlScriptHashesLikeThePinnedDotNetDigest(int control, ulong pinned)
    {
        var controls = Host.Value.GetType("KindPure.PureControls", true)!;
        var first = (byte[])controls.GetMethod("Library")!.Invoke(null, [false])!;
        var second = (byte[])controls.GetMethod("Library")!.Invoke(null, [true])!;
        var digest = (ulong)Host.Value.GetType("KindPure.PureControlHost", true)!.GetMethod("Digest")!.Invoke(null, [control, first, second])!;
        Assert.True(pinned == digest, $"{Enum.GetName(controls.Assembly.GetType("KindPure.PureControl", true)!, control)} hashes {digest:X16}, pinned {pinned:X16}.");
    }
}
