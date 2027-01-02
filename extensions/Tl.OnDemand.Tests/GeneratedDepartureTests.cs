using Arena;
using Tl.Gen.Tlb;
using Xunit;

namespace Tl.OnDemand.Tests;

public sealed unsafe class GeneratedDepartureTests
{
    [Theory]
    [InlineData(0, 16, 0)]
    [InlineData(0, 16, 1)]
    [InlineData(0, 255, 0)]
    [InlineData(0, 255, 1)]
    [InlineData(1, 32, 0)]
    [InlineData(1, 32, 1)]
    [InlineData(1, 255, 0)]
    [InlineData(1, 255, 1)]
    [InlineData(2, 48, 0)]
    [InlineData(2, 48, 1)]
    [InlineData(2, 48, 2)]
    [InlineData(2, 255, 0)]
    [InlineData(2, 255, 1)]
    [InlineData(2, 255, 2)]
    public void TerminalRefreshFollowsOnlyItsOwnContributors(int links, int speed, int setter)
    {
        var lines = new List<TypedTimeline>();
        var next = links == 0 ? null : "line3";
        var first = Libraries.Line(2, false, next, (0, 2, new HeatClip { Rate = 1 }));
        if (setter == 1) first.Tracks.AddRange(Libraries.Line(2, false, null, (0, 2, new ShieldClip { Strength = 1 })).Tracks);
        lines.Add(first);
        lines.Add(Libraries.Line(24, false, null, (0, 24, new ShieldClip { Strength = 2 })));
        if (links > 0)
        {
            var third = Libraries.Line(1, false, links > 1 ? "line4" : null, (0, 1, new HeatClip { Rate = 1 }));
            if (setter == 2) third.Tracks.AddRange(Libraries.Line(1, false, null, (0, 1, new ShieldClip { Strength = 5 })).Tracks);
            lines.Add(third);
        }
        if (links > 1) lines.Add(Libraries.Line(1, false, null, (0, 1, new HeatClip { Rate = 1 })));
        var library = Libraries.Of(lines.ToArray());
        foreach (var swap in new[] { false, true })
        foreach (var restore in new[] { false, true })
        {
            using var game = new Today(library, 1, 2, false);
            var ask = game.World.Requests(game.Players).For(0, -1);
            ask.Start(swap ? (ushort)2 : (ushort)1);
            ask.Start(swap ? (ushort)1 : (ushort)2);
            game.Tick();
            game.World.Requests(game.Players).For(0, -1).SetSpeed(2, 4);
            game.Tick();
            Assert.Equal(1, game.Players.TickOf(0, 1));
            Assert.Equal(0, game.Players.TickOf(0, 2));
            Assert.Equal(setter == 1 ? 3 : 2, game.Arena[0].Shield.Strength);
            game.Arena[0] = new ArenaView { Shield = new Shield { Strength = 99, Glow = 99 }, Heat = new Heat { Value = 123 } };
            game.Push(0);
            game.World.Requests(game.Players).For(0, -1).SetSpeed(1, (ushort)speed);
            game.World.Tick(game.Players);
            using var image = new PlaybackImage();
            using var other = new PlaybackTable(1, 2) { KeepHandovers = false };
            using var kinds = new KindStore(game.World, other);
            if (restore)
            {
                game.Players.Save(image);
                other.Restore(image);
            }
            var players = restore ? other : game.Players;
            Assert.Equal(1, players.CountOf(0));
            Assert.Equal(8, sizeof(KindCrossing));
            Assert.Equal(links + 1, players.Kinds!.SamplesOf(0));
            var copies = players.Kinds.CrossingsOf(0);
            for (var i = 0; i <= links; i++)
            {
                Assert.Equal(swap ? 1 : 0, copies[i].Slot);
                Assert.Equal(i, copies[i].Substep);
                Assert.Equal(i == links ? 0 : i + 3, copies[i].Timeline);
                Assert.Equal(i == links ? 1 : 0, copies[i].Tick);
            }
            Assert.Equal(default(Playback), copies[links].AsPlayback());
            game.Consume(players);
            Assert.Equal(0, players.TickOf(0, 2));
            Assert.Equal(123f + links, game.Arena[0].Heat.Value);
            var value = game.Arena[0].Shield;
            Assert.Equal(setter == 0 ? (99, 99f, false) : (2, 0f, true), (value.Strength, value.Glow, value.Up));
        }
    }

    static Span<byte> Bytes(PlaybackImage image)
    {
        const System.Reflection.BindingFlags fields = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var pointer = System.Reflection.Pointer.Unbox(typeof(PlaybackImage).GetField("_data", fields)!.GetValue(image)!);
        return new Span<byte>(pointer, checked((int)image.Length));
    }

    [Fact]
    public void OnlyTerminalImagesNeedOriginAndRejectOldDataBeforeInstallation()
    {
        using var game = new Today(Libraries.Of(
            Libraries.Line(2, false, null, (0, 2, new HeatClip { Rate = 1 })),
            Libraries.Line(24, false, null, (0, 24, new ShieldClip { Strength = 2 }))), 1, 2, false);
        var ask = game.World.Requests(game.Players).For(0, -1);
        ask.Start(1);
        ask.Start(2);
        game.Tick();
        game.World.Requests(game.Players).For(0, -1).SetSpeed(2, 4);
        game.Tick();
        using var ordinary = new PlaybackImage();
        game.Players.Save(ordinary);
        const int shape = 3 * sizeof(long);
        Assert.Equal(0, Bytes(ordinary)[shape] & 128);
        game.World.Tick(game.Players);
        using var image = new PlaybackImage();
        game.Players.Save(image);
        Assert.Equal(128, Bytes(image)[shape] & 128);
        Assert.Equal(1, game.Players.Kinds!.SamplesOf(0));

        using var before = new PlaybackImage();
        using var after = new PlaybackImage();
        using var other = new PlaybackTable(1, 2) { KeepHandovers = false };
        using var kinds = new KindStore(game.World, other);
        other.Restore(ordinary);
        game.World.Requests(other).For(0, -1).SetSpeed(2, 8);
        other.Save(before);
        void Reject(PlaybackImage bad)
        {
            Assert.Throws<InvalidOperationException>(() => other.Restore(bad));
            other.Save(after);
            Assert.Equal(Bytes(before).ToArray(), Bytes(after).ToArray());
        }
        Bytes(ordinary)[shape] |= 128;
        Reject(ordinary);
        Bytes(image)[shape] &= 127;
        Reject(image);
        Bytes(image)[shape] |= 128;

        // Locate the source word by changing just that word in a second save.
        game.Players.Kinds.CrossingsOf(0)[0].Tick = 2;
        using var probe = new PlaybackImage();
        game.Players.Save(probe);
        Assert.Equal(image.Length, probe.Length);
        int offset = -1;
        for (int i = 0; i < image.Length; i++)
            if (Bytes(probe)[i] != Bytes(image)[i])
            {
                Assert.Equal(-1, offset);
                offset = i;
            }
        Assert.True(offset > shape);
        Assert.Equal(1, Bytes(image)[offset]);
        Bytes(image)[offset] = 0;
        Reject(image);
        Bytes(image)[shape] &= 127;
        Reject(image);
        Bytes(image)[shape] |= 128;
        Bytes(image)[offset] = 3;
        Reject(image);
        Bytes(image)[offset] = 1;
        other.Restore(image);
        Assert.Equal(1, kinds.CrossingsOf(0)[0].Tick);
        Assert.Equal(default(Playback), kinds.CrossingsOf(0)[0].AsPlayback());
    }
}
