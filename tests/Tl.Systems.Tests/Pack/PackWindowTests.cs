using System.Runtime.CompilerServices;
using KindGame;
using Xunit;

namespace Tl.Systems.Tests;

public sealed unsafe class PackWindowTests
{
    const int Rows = 64, Busy = 40, Each = 14;

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Dirty()
    {
        var bytes = stackalloc byte[1 << 17];
        new Span<byte>(bytes, 1 << 17).Fill(0xFF);
        Assert.Equal(0xFF, bytes[77]);
    }

    [Fact]
    public void TheWindowOfAChunkHoldsNothingForItsEntitiesThatAreNotPacked()
    {
        using var world = new TimelineWorld(File.ReadAllBytes(KindRunTests.Path("game.tlib")));
        using var players = new PlaybackTable(Rows, Each);
        using var store = new KindStore(world, players);
        var motion = new Motion[Rows];
        var stat = new WalkStat[Rows];
        var power = new JumpPower[Rows];
        var stamina = new Stamina[Rows];
        var heat = new Heat[Rows];
        var health = new Health[Rows];
        ushort loop = 1;
        while (world.SystemView.Timelines[loop - 1].Loop == 0) loop++;
        for (var e = 0; e < Busy; e++)
            for (var i = 0; i < Each; i++) players.Start(e, loop, (ushort)(i % world.SystemView.Timelines[loop - 1].Duration));
        for (var step = 0; step < 6; step++)
        {
            Dirty();
            world.Tick(players);
            new Movement { Motion = motion, WalkStat = stat, JumpPower = power, Stamina = stamina, Heat = heat }.Run(world, players);
            new Vitals { Health = health }.Run(world, players);
        }
        Assert.Equal(Busy, store.PackedEntities);
        var size = store.PackRecord;
        Assert.True(size >= 512);
        var scratch = new byte[size + 64];
        fixed (byte* room = scratch)
        {
            var at = room + (-(nint)room & 63);
            var record = store.PackTotals(0, ~0ul, at);
            Assert.True(store.Blocks.Leads(0), "the chunk has no window");
            for (var lane = 0; lane < size / 128; lane++)
                for (var e = Busy; e < Rows; e++) Assert.Equal(0, ((ushort*)record)[lane * 64 + e]);
        }
    }
}
