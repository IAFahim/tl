using System.Text;
using Tl.Gen.Tlb;
using Xunit;

namespace Tl.Bake.Tests;

public sealed class TypedTimelineBoundaryTests
{
    static string[] Names(int count) => Enumerable.Range(1, count).Select(i => $"cue{i:D5}").ToArray();

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(65534)]
    [InlineData(65535)]
    public void TypedManifestPreservesEveryValidTimelineIdAndNext(int count)
    {
        var names = Names(count);
        var json = TlJson.ExportProject(names, [], 60);
        using var exported = TlJson.ReadProject(Encoding.UTF8.GetBytes(json));
        var manifest = LibraryBake.Manifest(names, [], 60);
        Assert.Equal(count, manifest.Timelines.Count);
        for (var i = 0; i < count; i++)
            Assert.Equal((ushort)(i + 1), manifest.Timelines[names[i]]);
        if (count > 1)
        {
            var tlb = LibraryBake.BakeTyped(new TypedTimeline { Name = names[0], Duration = 8, Next = names[^1] }, manifest);
            Assert.Equal((uint)count, LibraryAssembler.NextOf(tlb));
        }
    }

    [Theory]
    [InlineData(65536)]
    [InlineData(65537)]
    public void TypedManifestRejectsTimelineIdsThatWouldWrapToNoneOrAliasAnother(int count)
    {
        var names = Names(count);
        var expected = Assert.Throws<BakeDiagnosticException>(() => TlJson.ExportProject(names, [], 60));
        uint? next = null;
        var actual = Record.Exception(() =>
        {
            var manifest = LibraryBake.Manifest(names, [], 60);
            var tlb = LibraryBake.BakeTyped(new TypedTimeline { Name = names[0], Duration = 8, Next = names[^1] }, manifest);
            next = LibraryAssembler.NextOf(tlb);
        });
        Assert.True(actual is BakeDiagnosticException, $"Typed manifest accepted {count} names and baked Next={next}; JSON says {expected.Message}.");
        Assert.Equal(expected.Message, actual!.Message);
    }


    [Fact]
    public void DuplicateNameAndChannelDiagnosticsStayDistinct()
    {
        Assert.Equal("duplicate timeline 'cue'.", Assert.Throws<BakeDiagnosticException>(() => LibraryBake.Manifest(["cue", "cue"], [], 60)).Message);
        Assert.Equal("duplicate channel 'lane'.", Assert.Throws<BakeDiagnosticException>(() => LibraryBake.Manifest(["cue"], ["lane", "lane"], 60)).Message);
        Assert.Equal("project.channels has too many entries.", Assert.Throws<BakeDiagnosticException>(() => LibraryBake.Manifest(["cue"], Names(256), 60)).Message);
    }

    [Fact]
    public void ExpandedCliGlobKeepsOrdinalIdsAndTypedHandover()
    {
        var dir = Directory.CreateTempSubdirectory("tl-timeline-boundary-");
        try
        {
            string[] names = ["a", "b"];
            string[] channels = ["lane"];
            var manifest = LibraryBake.Manifest(names, channels, 60);
            var a = new TypedTimeline { Name = "a", Duration = 8, Channel = "lane", Next = "b" };
            var b = new TypedTimeline { Name = "b", Duration = 8, Channel = "lane" };
            File.WriteAllText(Path.Combine(dir.FullName, "tl.project.json"), TlJson.ExportProject(["cue*.json"], channels, 60));
            File.WriteAllText(Path.Combine(dir.FullName, "cue-z.json"), TimelineJson.Export(a, manifest));
            File.WriteAllText(Path.Combine(dir.FullName, "cue-a.json"), TimelineJson.Export(b, manifest));
            var input = LibraryPack.LoadKindInputs(dir.FullName, [], false);
            Assert.Equal(names, input.Names.Select(n => n.Name));
            Assert.Equal(2u, LibraryAssembler.NextOf(input.Parts[0].Tlb));
            Assert.Equal(1u, LibraryAssembler.ChannelOf(input.Parts[0].Tlb));
            Assert.Equal(LibraryBake.BakeTyped(a, manifest), input.Parts[0].Tlb);
            Assert.Equal(LibraryBake.BakeTyped(b, manifest), input.Parts[1].Tlb);
            using var world = new TimelineWorld(LibraryAssembler.Assemble(input.Parts, input.TickRate, input.Settings));
            Assert.Equal((ushort)1, world.Find("a"));
            Assert.Equal((ushort)2, world.Find("b"));
        }
        finally { dir.Delete(true); }
    }
}
