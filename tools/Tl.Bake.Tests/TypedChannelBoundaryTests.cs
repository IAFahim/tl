using System.Reflection;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using Tl.Gen.Tlb;
using Xunit;
using Xunit.Abstractions;

namespace Tl.Bake.Tests;

public sealed unsafe class TypedChannelBoundaryTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(127)]
    [InlineData(254)]
    [InlineData(255)]
    [InlineData(256)]
    [InlineData(257)]
    [InlineData(512)]
    public void TypedChannelManifestMatchesJsonLimitAndPreservesChannelExclusivity(int count)
    {
        string[] names = ["first", "second"];
        var channels = Enumerable.Range(1, count).Select(i => $"channel{i:D3}").ToArray();
        if (count > byte.MaxValue)
        {
            var json = Assert.Throws<BakeDiagnosticException>(() => TlJson.ExportProject(names, channels, 60));
            var typed = Assert.Throws<BakeDiagnosticException>(() => LibraryBake.Manifest(names, channels, 60));
            Assert.Equal(json.Message, typed.Message);
            return;
        }

        var exported = TlJson.ExportProject(names, channels, 60);
        using var project = TlJson.ReadProject(Encoding.UTF8.GetBytes(exported));
        var manifest = LibraryBake.Manifest(names, channels, 60);
        var channel = count == 0 ? null : channels[^1];
        var parts = names.Select(name => new LibraryPart
        {
            Name = name,
            Tlb = LibraryBake.BakeTyped(new TypedTimeline { Name = name, Duration = 8, Channel = channel }, manifest),
        }).ToArray();
        foreach (var part in parts) Assert.Equal((uint)count, LibraryAssembler.ChannelOf(part.Tlb));
        var settings = LibrarySettings.Default;
        settings.ChannelCount = count;
        var library = LibraryAssembler.Assemble(parts, 60, settings);
        using var world = new TimelineWorld(library);
        using var players = new PlaybackTable(1, 4, 0);
        var first = world.Find(names[0]);
        var second = world.Find(names[1]);
        Assert.NotEqual((ushort)0, first);
        Assert.NotEqual((ushort)0, second);
        Assert.Equal((ushort)count, world.View.Timelines[first - 1].Channel);
        Assert.Equal((ushort)count, world.View.Timelines[second - 1].Channel);

        players.Start(0, first);
        world.ApplyRequests(players);
        world.Advance(players);
        Assert.Equal((byte)count, players.View.SlotOf(0, 0)->Channel);
        Assert.Equal(1, Live(players));
        players.Start(0, second);
        world.ApplyRequests(players);
        world.Advance(players);
        Assert.Equal(count == 0 ? 2 : 1, Live(players));
        players.StopChannel(0, (byte)count);
        world.ApplyRequests(players);
        world.Advance(players);
        Assert.Equal(count == 0 ? 2 : 0, Live(players));
        var framework = typeof(TimelineWorld).Assembly.GetCustomAttribute<TargetFrameworkAttribute>()!.FrameworkName;
        var core = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(typeof(TimelineWorld).Assembly.Location)));
        var tool = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(typeof(LibraryBake).Assembly.Location)));
        output.WriteLine($"valid channels={count} sha256={Convert.ToHexStringLower(SHA256.HashData(library))} framework={framework} core={core} tool={tool}");
    }

    static int Live(PlaybackTable players)
    {
        var view = players.View;
        int live = 0;
        for (var slot = 0; slot < view.SlotCountOf(0); slot++)
            if (PlaybackRules.IsLive(*view.SlotOf(0, slot))) live++;
        return live;
    }
}
