using System.Diagnostics;
using Arena;
using Tl;
using Xunit;

namespace Tl.OnDemand.Tests;

public sealed unsafe class OnDemandTests
{
    [Fact]
    public void AKindThatClampsIsRefusedByName()
    {
        using var world = new TimelineWorld(Libraries.Single(20, true, (0, 10, new CappedClip { Gain = 2 }), (12, 15, new CappedClip { Gain = -3 })));
        var error = Assert.Throws<NotSupportedException>(() => new OnDemandTable<CappedView>(world, 4));
        Assert.Contains("Kind 'Arena.CappedKind' can't be read on demand", error.Message);
        Assert.Contains("PlaybackTable", error.Message);
    }

    [Fact]
    public void AKindThatClampsReadsCorrectlyWhileNothingCanUndoTheClamp()
    {
        using var world = new TimelineWorld(Libraries.Single(20, true, (0, 10, new CappedClip { Gain = 2 })));
        using var table = new OnDemandTable<CappedView>(world, 1);
        table[0].Start(1);
        for (var tick = 1; tick <= 15; tick++)
        {
            table.Tick();
            Assert.Equal(Math.Min(20, 2 * Math.Min(tick, 10)), table.Read<Capped>(0).Value);
        }
    }

    [Fact]
    public void AKindThatMultipliesByAGrowingValueIsRefusedTogetherWithThatValue()
    {
        using var world = new TimelineWorld(Libraries.Single(20, true, (0, 10, new FuelClip { Gain = 2 })));
        var error = Assert.Throws<NotSupportedException>(() => new OnDemandTable<FuelView>(world, 4));
        Assert.Contains("Kinds 'Arena.FuelKind' and 'Arena.SpentKind' can't be read on demand together", error.Message);
    }

    [Fact]
    public void ReadingAComponentTheStructDoesNotHoldNamesBoth()
    {
        using var world = new TimelineWorld(Libraries.Single(20, true, (0, 10, new RageClip { Gain = 2 })));
        using var table = new OnDemandTable<ArenaView>(world, 4);
        Assert.Contains("ArenaView holds no Fuel", Assert.Throws<ArgumentException>(() => table.Read<Fuel>(0)).Message);
        Assert.Throws<ArgumentOutOfRangeException>(() => table.Read<Rage>(4));
        Assert.Throws<ArgumentOutOfRangeException>(() => table[-1]);
    }

    [Fact]
    public void AWorldWithoutALibraryReadsWhatWasWritten()
    {
        using var world = new TimelineWorld();
        using var table = new OnDemandTable<ArenaView>(world, 4, rewindTicks: 2);
        table.Write(1, new Rage { Level = 7 });
        for (var i = 0; i < 5; i++) table.Tick();
        Assert.Equal(7, table.Read<Rage>(1).Level);
        Assert.Equal(5, table.Now);
    }

    [Fact]
    public void RewindingFurtherThanKeptSaysHowMuchIsKept()
    {
        using var world = new TimelineWorld(Libraries.Single(20, true, (0, 10, new RageClip { Gain = 2 })));
        using var table = new OnDemandTable<ArenaView>(world, 4, rewindTicks: 3);
        using var plain = new OnDemandTable<ArenaView>(world, 4);
        for (var i = 0; i < 10; i++) { table.Tick(); plain.Tick(); }
        table.Rewind(7);
        Assert.Equal(7, table.Now);
        Assert.Contains("keeps 0 earlier ticks", Assert.Throws<ArgumentOutOfRangeException>(() => table.Rewind(6)).Message);
        Assert.Throws<ArgumentOutOfRangeException>(() => plain.Rewind(10));
    }

    [Fact]
    public void WritesAtTheTickYouRewindToAreUndone()
    {
        using var world = new TimelineWorld(Libraries.Single(20, true, (0, 10, new HeatClip { Rate = 1 })));
        using var table = new OnDemandTable<ArenaView>(world, 2, rewindTicks: 4);
        table[0].Start(1);
        for (var i = 0; i < 6; i++) table.Tick();
        var before = table.Read<Heat>(0).Value;
        table.Write(0, new Heat { Value = 50 });
        table[0].StopAll();
        table.Tick();
        table.Rewind(6);
        Assert.Equal(before, table.Read<Heat>(0).Value);
        table.Tick();
        Assert.Equal(before + 1, table.Read<Heat>(0).Value);
    }

    [Fact]
    public void AStartBeyondTheLibraryIsRefusedAndTheTableCarriesOn()
    {
        using var world = new TimelineWorld(Libraries.Single(20, true, (0, 10, new HeatClip { Rate = 1 })));
        using var table = new OnDemandTable<ArenaView>(world, 2);
        table[0].Start(9);
        Assert.Contains("the loaded library holds 1", Assert.Throws<ArgumentException>(table.Tick).Message);
        table[0].Start(1);
        table.Tick();
        Assert.True(table.IsPlaying(0, 1));
    }

    [Fact]
    public void TicksReadsEditsAndRewindsAllocateNothingWarm()
    {
        using var world = new TimelineWorld(Libraries.Random(new Shape(5)));
        using var arena = new OnDemandTable<ArenaView>(world, 64, 2, 8);
        using var pose = new OnDemandTable<PoseView>(world, 64, 2, 8);
        var entities = Enumerable.Range(0, 64).ToArray();
        var rages = new Rage[64];
        var poses = new Tl.Pack.Motion.Pose[64];
        void Round(int round)
        {
            for (var e = round % 7; e < 64; e += 7)
            {
                arena[e].Start((ushort)(1 + (round * 5 + e) % 24), (ushort)(round % 9));
                pose[e].Start((ushort)(1 + (round * 5 + e) % 24));
                if (round % 5 == 0) { arena[e].StopAll(); pose[e].StopAll(); }
                if (round % 11 == 0) arena[e].Reverse((ushort)(1 + e % 24), true);
            }
            arena.Tick();
            pose.Tick();
            arena.Read<Rage>(entities, rages);
            pose.Read<Tl.Pack.Motion.Pose>(entities, poses);
            arena.Write(round % 64, new Heat { Value = round });
            if (round % 16 == 15) { arena.Rewind(arena.Now - 5); pose.Rewind(pose.Now - 8); }
        }
        for (var i = 0; i < 2000; i++) Round(i);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 2000; i++) Round(i);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void ReadingFromManyThreadsGivesTheSameValues()
    {
        using var world = new TimelineWorld(Libraries.Random(new Shape(6)));
        using var table = new OnDemandTable<PureView>(world, 256);
        var random = new Random(1);
        for (var e = 0; e < 256; e++)
        {
            table.Write(e, new KindPure.WalkStat { Value = 1 });
            table.Write(e, new KindPure.JumpPower { Value = 1 });
            for (var n = 0; n < 4; n++) table[e].Start((ushort)random.Next(1, 25), (ushort)random.Next(20));
        }
        for (var round = 0; round < 50; round++)
        {
            for (var i = 0; i < 37; i++) table.Tick();
            var many = new PureView[4][];
            Parallel.For(0, 4, n => { many[n] = new PureView[256]; for (var e = 0; e < 256; e++) many[n][e] = table.Read<PureView>(e); });
            for (var e = 0; e < 256; e++)
            {
                var one = table.Read<PureView>(e);
                for (var n = 0; n < 4; n++) Assert.Equal((one.Motion.X, one.Motion.Y, one.Health.Value, one.Stamina.Value), (many[n][e].Motion.X, many[n][e].Motion.Y, many[n][e].Health.Value, many[n][e].Stamina.Value));
            }
        }
    }

    [Fact]
    public void AnIdleMillionTicksCostsNoMoreThanATickEach()
    {
        using var world = new TimelineWorld(Libraries.Single(20, true, (0, 10, new HeatClip { Rate = 1 }), (12, 13, new HeatClip { Rate = 5 })));
        using var table = new OnDemandTable<ArenaView>(world, 100_000);
        for (var e = 0; e < 100_000; e++) table[e].Start(1);
        table.Tick();
        var clock = Stopwatch.StartNew();
        for (var i = 0; i < 1_000_000; i++) table.Tick();
        Assert.True(clock.Elapsed.TotalSeconds < 5, $"a million ticks took {clock.Elapsed.TotalSeconds:F1} s");
        Assert.Equal(1_000_000 / 20 * 15 + 1, table.Read<Heat>(99_999).Value);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    public void ADamagedTableIsNoticed(int damage)
    {
        using var match = new Match(new Shape(3), 24, 4);
        match.Damage(damage);
        var noticed = Assert.ThrowsAny<Exception>(() => { for (var tick = 0; tick < 400; tick++) match.Tick(12); });
        Assert.Contains("today", noticed.Message);
    }
}
