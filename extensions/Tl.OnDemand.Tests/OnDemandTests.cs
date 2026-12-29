using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using Arena;
using Tl;
using Xunit;

namespace Tl.OnDemand.Tests;

public sealed unsafe class OnDemandTests
{
    [Fact]
    public void ReadingAComponentTheStructDoesNotHoldNamesBoth()
    {
        using var world = new TimelineWorld(Libraries.Single(20, true, (0, 10, new RageClip { Gain = 2 })));
        using var table = new OnDemandTable<ArenaView>(world, 4);
        Assert.Contains("ArenaView holds no Life", Assert.Throws<ArgumentException>(() => table.Read<Life>(0)).Message);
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
        Assert.Contains("can go back 0 ticks", Assert.Throws<ArgumentOutOfRangeException>(() => table.Rewind(6)).Message);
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
        table.Write(0, new Heat { Value = 50 });
        table[0].Pause(1);
        table.Tick();
        before = table.Read<Heat>(0).Value;
        table.Write(0, new Heat { Value = 70 });
        table.Tick();
        table.Rewind(8);
        Assert.Equal(before, table.Read<Heat>(0).Value);
        table.Write(0, new Heat { Value = 90 });
        world.Reload(Libraries.Single(20, true, (0, 10, new HeatClip { Rate = 1 })));
        table.Tick();
        Assert.Contains("can go back 0 ticks", Assert.Throws<ArgumentOutOfRangeException>(() => table.Rewind(8)).Message);
        Assert.Equal(90, table.Read<Heat>(0).Value);
        table.Write(0, new Heat { Value = 100 });
        table.Tick();
        table.Rewind(9);
        Assert.Equal(90, table.Read<Heat>(0).Value);
    }

    [Fact]
    public void AReloadForgetsEveryEarlierTickAlsoWhenTheTickThrows()
    {
        using var world = new TimelineWorld(Libraries.Single(20, true, (0, 10, new HeatClip { Rate = 1 })));
        using var table = new OnDemandTable<ArenaView>(world, 1, rewindTicks: 8);
        table.Write(0, new Heat { Value = 100 });
        for (var i = 0; i < 5; i++) table.Tick();
        table.Write(0, new Heat { Value = 7 });
        world.Reload(Libraries.Single(20, true, (0, 10, new HeatClip { Rate = 2 })));
        table[0].Start(9);
        Assert.Throws<ArgumentException>(table.Tick);
        Assert.Throws<ArgumentOutOfRangeException>(() => table.Rewind(5));
        table.Tick();
        Assert.Throws<ArgumentOutOfRangeException>(() => table.Rewind(5));
        table.Rewind(6);
        Assert.Equal(7, table.Read<Heat>(0).Value);
    }

    [Fact]
    public void ADisposedTableThrows()
    {
        using var world = new TimelineWorld(Libraries.Single(20, true, (0, 10, new HeatClip { Rate = 1 })));
        var table = new OnDemandTable<ArenaView>(world, 4, rewindTicks: 2);
        table[1].Start(1);
        table.Tick();
        table.Dispose();
        table.Dispose();
        Action[] uses = [() => table.Read<Heat>(1), () => table.Read<Heat>(1, 3), () => table.Read([1], new Heat[1]), () => table.Write(1, new Heat()), () => table[1].Stop(1), () => table.CountOf(1), () => table.IsPlaying(1, 1), () => table.Reader<Heat>(),
            table.Tick, () => table.Rewind(1), () => _ = table.NativeBytes];
        foreach (var use in uses) Assert.Throws<ObjectDisposedException>(use);
    }

    [Fact]
    public void ALibraryBakedFromOtherClipFieldsIsRefused()
    {
        var library = Libraries.Single(20, true, (0, 10, new HeatClip { Rate = 1 }));
        var timeline = BitConverter.ToInt32(library, BitConverter.ToInt32(library, 12) + 16);
        library[timeline + BitConverter.ToInt32(library, timeline + 28) + 46] ^= 1;
        SHA256.HashData(library.AsSpan(0, library.Length - 32), library.AsSpan(library.Length - 32));
        using var world = new TimelineWorld(library);
        var stale = Assert.Throws<InvalidOperationException>(() => new OnDemandTable<ArenaView>(world, 4));
        Assert.Equal("The fields of 'Arena.HeatClip' changed since the library was baked; bake it again with tl.", stale.Message);
    }

    [Fact]
    public void KindsLinkedThroughASecondComponentKeepTheirSumsApart()
    {
        using var world = new TimelineWorld(Libraries.Of(
            Libraries.Line(90, false, null, (0, 3, new TideClip { To = 5 })), Libraries.Line(300, false, null, (200, 203, new MastClip { To = 9 })),
            Libraries.Line(20, true, null, (0, 10, new RopeClip { By = 2 })), Libraries.Line(33, true, null, (0, 30, new RopeClip { By = 1 }))));
        using var table = new OnDemandTable<HarborView>(world, 4);
        using var once = new OnDemandTable<HarborView>(world, 4);
        for (var tick = 0; tick < 2000; tick++)
        {
            if (tick % 50 == 0 && tick < 200)
                for (ushort n = 1; n <= 4; n++) { table[tick / 50].Start(n); once[tick / 50].Start(n); }
            table.Tick();
            once.Tick();
            for (var e = 0; e < 4; e++) table.Read<HarborView>(e);
        }
        for (var e = 0; e < 4; e++) Assert.Equal(once.Read<HarborView>(e), table.Read<HarborView>(e));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public void AReadAfterALongTimeCostsNoMoreWhenOneKindReplacesWhatAnotherAdds(int sets)
    {
        var lines = Enumerable.Range(0, sets).Select(n => Libraries.Line(90 + 7 * n, n % 2 == 1, null, (n, n + 3, new SetMixClip { To = 5 + n })))
            .Append(Libraries.Line(50, false, null, (2, 4, new ClearMixClip())))
            .Append(Libraries.Line(20, true, null, (0, 10, new BoostMixClip { By = 2 }))).Append(Libraries.Line(33, true, null, (0, 30, new BoostMixClip { By = 1 }))).ToArray();
        using var world = new TimelineWorld(Libraries.Of(lines));
        using var table = new OnDemandTable<MixView>(world, 1, 32);
        using var once = new OnDemandTable<MixView>(world, 1, 32);
        for (var n = 1; n <= lines.Length; n++) { table[0].Start((ushort)n); once[0].Start((ushort)n); }
        for (var i = 0; i < 2_000_000; i++) { table.Tick(); once.Tick(); }
        table.Read<Mix>(0);
        var watch = Stopwatch.StartNew();
        for (var i = 0; i < 2000; i++) { table.Tick(); once.Tick(); table.Read<Mix>(0); }
        Assert.InRange(watch.Elapsed.TotalSeconds, 0, 5);
        Assert.Equal(once.Read<Mix>(0), table.Read<Mix>(0));
    }

    [Fact]
    public void TurningAroundUndoesTheTickItStandsOn()
    {
        var library = Libraries.Single(100, false, (0, 100, new HeatClip { Rate = 1 }));
        using var world = new TimelineWorld(library);
        using var table = new OnDemandTable<ArenaView>(world, 4);
        using var today = new Today(library, 4, 4, false);
        var sent = false;
        void Send(int entity, Action<Requests> command) { sent = true; command(table[entity]); command(today.World.Requests(today.Players).For(entity, -1)); }
        void Tick(int ticks, float plain, float slowed, float slow)
        {
            var ahead = Enumerable.Range(0, 4).Select(e => table.Read<Heat>(e, ticks).Value).ToArray();
            for (var i = 0; i < ticks; i++) { table.Tick(); today.Tick(); }
            float[] want = [plain, slowed, slow, slowed];
            Assert.Equal(want, today.Arena.Select(static view => view.Heat.Value));
            Assert.Equal(want, Enumerable.Range(0, 4).Select(e => table.Read<Heat>(e).Value));
            if (!sent) Assert.Equal(want, ahead);
            sent = false;
        }
        for (var e = 0; e < 4; e++) Send(e, static r => r.Start(1));
        Tick(5, 5, 5, 5);
        Send(2, static r => r.SetSpeed(1, 4));
        Tick(4, 9, 9, 6);
        Send(3, static r => r.SetSpeed(1, 4));
        for (var e = 0; e < 4; e++) Send(e, static r => r.Reverse(1, true));
        Send(1, static r => r.SetSpeed(1, 4));
        Tick(1, 8, 8, 5);
        Tick(3, 5, 8, 5);
        Tick(1, 4, 7, 4);
        Tick(90, 0, 0, 0);
    }

    [Fact]
    public void ASeekDecidesWhereATurnedPlaybackBegins()
    {
        var library = Libraries.Single(9, false, (0, 9, new HeatClip { Rate = 1 }));
        using var world = new TimelineWorld(library);
        using var table = new OnDemandTable<ArenaView>(world, 3);
        using var today = new Today(library, 3, 4, false);
        void Send(int entity, Action<Requests> command) { command(table[entity]); command(today.World.Requests(today.Players).For(entity, -1)); }
        void Tick(int ticks)
        {
            for (; ticks > 0; ticks--)
            {
                table.Tick();
                today.Tick();
                Assert.Equal(today.Arena.Select(static view => view.Heat.Value), Enumerable.Range(0, 3).Select(e => table.Read<Heat>(e).Value));
            }
        }
        Send(0, static r => { r.Start(1, 1); r.SetSpeed(1, 4); });
        Send(1, static r => r.Start(1));
        Send(2, static r => r.Start(1));
        Tick(2);
        Send(0, static r => { r.Reverse(1, true); r.Seek(1, 3); });
        Tick(4);
        Assert.Equal(-1, table.Read<Heat>(0).Value);
        Send(1, static r => { r.Seek(1, 3); r.Reverse(1, true); });
        Send(2, static r => { r.Reverse(1, true); r.Seek(1, 3); });
        Tick(40);
        Assert.Equal((-4, 2, 2), (table.Read<Heat>(0).Value, table.Read<Heat>(1).Value, table.Read<Heat>(2).Value));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(15)]
    [InlineData(16)]
    [InlineData(17)]
    [InlineData(40)]
    [InlineData(255)]
    public void EveryStepBackUndoesOneStepAndEveryStepForwardPlaysItAgain(int speed)
    {
        var random = new Random(speed);
        using var world = new TimelineWorld(Libraries.Of(
            Libraries.Line(7, true, null, (0, 2, new HeatClip { Rate = 3 }), (4, 6, new HeatClip { Rate = 5 })), Libraries.Line(6000, false, null, (0, 9, new HeatClip { Rate = 2 }), (30, 4000, new HeatClip { Rate = 1 })),
            Libraries.Line(4, false, "line4", (0, 3, new HeatClip { Rate = 7 })), Libraries.Line(5, true, null, (1, 5, new HeatClip { Rate = 4 }))));
        for (var length = 1; length <= 200; length += 1 + random.Next(9))
        {
            using var table = new OnDemandTable<ArenaView>(world, 6, keepHandovers: true);
            using var seldom = new OnDemandTable<ArenaView>(world, 6, keepHandovers: true);
            var seen = new float[length + 1, 6];
            void Turn(bool back) { for (var e = 0; e < 6; e++) for (ushort line = 1; line <= 4; line++) { table[e].Reverse(line, back); seldom[e].Reverse(line, back); } }
            void Step(int at)
            {
                table.Tick();
                seldom.Tick();
                for (var e = 0; e < 6; e++)
                {
                    Assert.Equal(seen[at, e], table.Read<Heat>(e).Value);
                    if (random.Next(20) == 0) Assert.Equal(seen[at, e], seldom.Read<Heat>(e).Value);
                }
            }
            for (var e = 0; e < 6; e++)
                foreach (var on in new[] { table, seldom })
                {
                    on[e].Start((ushort)(1 + e % 3));
                    on[e].SetSpeed((ushort)(1 + e % 3), (ushort)(e < 3 ? 16 : speed));
                }
            for (var at = 1; at <= length; at++)
            {
                table.Tick();
                seldom.Tick();
                for (var e = 0; e < 6; e++) seen[at, e] = table.Read<Heat>(e).Value;
            }
            var turn = random.Next(length + 1);
            Turn(true);
            for (var at = length - 1; at >= turn; at--) Step(at);
            Turn(false);
            for (var at = turn + 1; at <= length; at++) Step(at);
            Turn(true);
            for (var at = length - 1; at >= 0; at--) Step(at);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void ASlowPlaybackThatTurnsBeforeItsFirstTickPlaysNothingUntilItTurnsAgain(int waited)
    {
        using var world = new TimelineWorld(Libraries.Single(9, false, (0, 9, new HeatClip { Rate = 1 })));
        using var table = new OnDemandTable<ArenaView>(world, 1);
        table[0].Start(1);
        table[0].SetSpeed(1, 4);
        for (var i = 0; i < waited; i++) table.Tick();
        table[0].Reverse(1, true);
        for (var i = 0; i < 10; i++)
        {
            table.Tick();
            Assert.Equal((0, 0), (table.Read<Heat>(0).Value, table.Read<Heat>(0, 30).Value));
        }
        table[0].Reverse(1, false);
        var played = 0f;
        for (var i = 0; i < 60; i++)
        {
            table.Tick();
            var now = table.Read<Heat>(0).Value;
            Assert.InRange(now - played, 0, 1);
            played = now;
        }
        Assert.Equal(9, played);
    }

    [Fact]
    public void ASlowPlaybackReversedInTheStepItStartsPlaysItsFirstTickBackward()
    {
        using var world = new TimelineWorld(Libraries.Single(9, false, (0, 9, new HeatClip { Rate = 1 })));
        using var table = new OnDemandTable<ArenaView>(world, 1);
        table[0].Start(1, 8);
        table[0].SetSpeed(1, 4);
        table[0].Reverse(1, true);
        for (var i = 0; i < 4; i++) table.Tick();
        Assert.Equal(-1, table.Read<Heat>(0).Value);
        for (var i = 0; i < 60; i++) table.Tick();
        Assert.Equal(-9, table.Read<Heat>(0).Value);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GoingBackThroughAHandoverNeedsKeepHandovers(bool keeps)
    {
        using var world = new TimelineWorld(Libraries.Of(Libraries.Line(4, false, "line2", (0, 4, new HeatClip { Rate = 1 })), Libraries.Line(100, false, null, (0, 100, new HeatClip { Rate = 1 }))));
        using var table = new OnDemandTable<ArenaView>(world, 1, keepHandovers: keeps);
        Assert.Equal(keeps, table.KeepHandovers);
        table[0].Start(1);
        for (var i = 0; i < 50; i++) table.Tick();
        table[0].Pause(9);
        table.Tick();
        Assert.Equal(51, table.Read<Heat>(0).Value);
        table[0].Reverse(2, true);
        for (var i = 0; i < 90; i++) table.Tick();
        Assert.Equal((keeps ? 0 : 4, keeps), (table.Read<Heat>(0).Value, table.IsPlaying(0, 1)));
    }

    static (int Strength, int GlowBits, bool Up) ShieldOf(OnDemandTable<ArenaView> table, int ahead = 0)
    {
        var shield = table.Read<Shield>(0, ahead);
        return (shield.Strength, BitConverter.SingleToInt32Bits(shield.Glow), shield.Up);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASetterLooksBackOnlyThroughARememberedHandover(bool keeps)
    {
        using var world = new TimelineWorld(Libraries.Of(
            Libraries.Line(3, false, "line2", (0, 3, new ShieldClip { Strength = 2, Glow = 0.25f })),
            Libraries.Line(4, false, null, (0, 4, new ShieldClip { Strength = 7, Glow = 0.5f }))));
        using var table = new OnDemandTable<ArenaView>(world, 1, keepHandovers: keeps);
        table[0].Start(1);
        for (var step = 0; step < 3; step++) table.Tick();
        var predecessor = (2, BitConverter.SingleToInt32Bits(2.25f), true);
        Assert.Equal(predecessor, ShieldOf(table));
        table.Tick();
        Assert.Equal((7, BitConverter.SingleToInt32Bits(0.5f), true), ShieldOf(table));
        table[0].Reverse(2, true);
        table.Tick();
        Assert.Equal(keeps ? predecessor : default, ShieldOf(table));
    }

    [Theory]
    [InlineData(0u)]
    [InlineData(71u)]
    public void ASetterAtTheStartCannotUseAnInstanceKeyAsHistory(uint key)
    {
        using var world = new TimelineWorld(Libraries.Single(4, false, (0, 4, new ShieldClip { Strength = 5, Glow = 0.25f })));
        using var table = new OnDemandTable<ArenaView>(world, 1);
        table[0].Start(1, 0, key);
        table.Tick();
        Assert.Equal((5, BitConverter.SingleToInt32Bits(0.25f), true), ShieldOf(table));
        table[0].Reverse(1, true);
        table.Tick();
        Assert.Equal(default, ShieldOf(table));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void APausedSetterAtTickZeroKeepsItsLiveValueInLaterReads(bool cameFromPredecessor)
    {
        using var world = new TimelineWorld(Libraries.Of(
            Libraries.Line(3, false, "line2", (0, 3, new ShieldClip { Strength = 2, Glow = 0.25f })),
            Libraries.Line(4, false, null, (0, 4, new ShieldClip { Strength = 7, Glow = 0.5f }))));
        using var table = new OnDemandTable<ArenaView>(world, 1, keepHandovers: true);
        (int Strength, int GlowBits, bool Up) expected = default;
        if (cameFromPredecessor)
        {
            table[0].Start(1);
            for (var step = 0; step < 3; step++) table.Tick();
            expected = (2, BitConverter.SingleToInt32Bits(2.25f), true);
            Assert.Equal(expected, ShieldOf(table));
        }
        else table[0].Start(2, 0, 71);

        table.Tick();
        Assert.Equal((7, BitConverter.SingleToInt32Bits(0.5f), true), ShieldOf(table));
        table[0].Reverse(2, true);
        table.Tick();
        Assert.Equal(expected, ShieldOf(table));

        table[0].Pause(2);
        table.Tick();
        Assert.Equal(expected, ShieldOf(table));
        var forecast = ShieldOf(table, ahead: 1);
        table.Tick();
        var shield = table.Reader<Shield>()[0];
        Assert.Equal(expected, (shield.Strength, BitConverter.SingleToInt32Bits(shield.Glow), shield.Up));
        Assert.Equal((expected, expected), (forecast, ShieldOf(table)));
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
            for (var e = 0; e < 64; e++) arena.Read<Rage>(e, 40);
            var reader = arena.Reader<Rage>();
            for (var e = 0; e < 64; e++) rages[e] = reader[e];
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
            var reader = table.Reader<PureView>();
            Parallel.For(0, 4, n => { many[n] = new PureView[256]; for (var e = 0; e < 256; e++) many[n][e] = n % 2 == 0 ? table.Read<PureView>(e) : reader[e]; });
            for (var e = 0; e < 256; e++)
            {
                var one = table.Read<PureView>(e);
                for (var n = 0; n < 4; n++) Assert.Equal((one.Motion.X, one.Motion.Y, one.Health.Value, one.Stamina.Value), (many[n][e].Motion.X, many[n][e].Motion.Y, many[n][e].Health.Value, many[n][e].Stamina.Value));
            }
        }
    }

    static byte[] TwoOrbits() => Libraries.Of(
        Libraries.Line(20, true, null, (0, 10, new OrbitClip { Speed = 1, Priority = 1 })),
        Libraries.Line(30, true, null, (0, 30, new OrbitClip { Speed = 3, Priority = 0 })));

    [Fact]
    public void ANoteThatAnotherThreadIsWritingIsNotUsed()
    {
        using var world = new TimelineWorld(TwoOrbits());
        using var table = new OnDemandTable<OreView>(world, 1);
        table[0].Start(1);
        table[0].Start(2);
        for (var i = 0; i < 100; i++) table.Tick();
        var expected = table.Read<Orbit>(0).Angle;
        var view = (View)typeof(OnDemandTable<OreView>).GetField("_view", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(table)!;
        var notes = 0;
        for (var k = 0; k < view.KindCount; k++)
        {
            if (!view.Kinds[k].Folds) continue;
            var note = (Memo<double>*)(view.Memos + view.Kinds[k].Memo);
            if (note->Version != 2 || note->Ticks != 64) continue;
            note->Version = 3;
            note->Sum += 1000;
            notes++;
        }
        Assert.Equal(1, notes);
        Assert.Equal(expected, table.Read<Orbit>(0).Angle);
        Assert.Equal(expected, table.Reader<Orbit>()[0].Angle);
    }

    [Fact]
    public void ManyThreadsThatReadOneEntityNeverSeeAHalfWrittenNote()
    {
        const int Threads = 6, Entities = 8, Reads = 2;
        using var world = new TimelineWorld(TwoOrbits());
        using var shared = new OnDemandTable<OreView>(world, Entities);
        using var alone = new OnDemandTable<OreView>(world, Entities);
        for (var e = 0; e < Entities; e++)
            foreach (var table in new[] { shared, alone })
            {
                table[e].Start(1, (ushort)e);
                table[e].Start(2, (ushort)(3 * e));
            }
        var expected = new double[Entities];
        var wrong = 0;
        using var ready = new Barrier(Threads, _ =>
        {
            for (var i = 0; i < 67; i++)
            {
                shared.Tick();
                alone.Tick();
            }
            for (var e = 0; e < Entities; e++) expected[e] = alone.Read<Orbit>(e).Angle;
        });
        var threads = Enumerable.Range(0, Threads).Select(_ => new Thread(() =>
        {
            for (var round = 0; round < 10_000; round++)
            {
                ready.SignalAndWait();
                var reader = shared.Reader<Orbit>();
                for (var i = 0; i < Entities * Reads; i++)
                    if (!reader[i % Entities].Angle.Equals(expected[i % Entities])) Interlocked.Increment(ref wrong);
            }
        })).ToArray();
        foreach (var thread in threads) thread.Start();
        foreach (var thread in threads) thread.Join();
        Assert.Equal(0, wrong);
    }

    [Fact]
    public void NoGeneratedKindHasTwoMethodsThatLookTheSameToIl2Cpp()
    {
        const BindingFlags all = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        var kinds = typeof(OnDemandTests).Assembly.GetTypes().Where(static t => t.GetInterfaces().Any(static i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IOnDemandKind<,,>))).ToList();
        Assert.True(kinds.Count > 20);
        foreach (var kind in kinds)
            Assert.Empty(kind.GetMethods(all).GroupBy(static m => m.Name + "(" + string.Join(", ", m.GetParameters().Select(static p => p.ParameterType)) + ")").Where(static g => g.Count() > 1).Select(g => kind.Name + "." + g.Key));
    }

    [Fact]
    public void AReaderKnowsItsTableAndItsComponent()
    {
        using var world = new TimelineWorld(Libraries.Single(20, true, (0, 10, new HeatClip { Rate = 1 })));
        using var table = new OnDemandTable<ArenaView>(world, 4);
        table[1].Start(1);
        for (var i = 0; i < 25; i++) table.Tick();
        var reader = table.Reader<Heat>();
        Assert.Equal((4, 15f, 0f), (reader.EntityCapacity, reader[1].Value, reader[3].Value));
        Assert.Throws<ArgumentOutOfRangeException>(() => reader[4]);
        Assert.Throws<ArgumentOutOfRangeException>(() => reader[-1]);
        Assert.Throws<ArgumentOutOfRangeException>(() => default(OnDemandReader<ArenaView, Heat>)[0]);
        Assert.Contains("ArenaView holds no Life", Assert.Throws<ArgumentException>(() => table.Reader<Life>()).Message);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(70)]
    public void ALongChainReadsRightInOneGo(int playing)
    {
        const int Count = 900;
        Tl.Gen.Tlb.TypedTimeline Link(int n)
        {
            var next = n + 1 < Count ? $"line{n + 2:D3}" : null;
            var duration = 1 + n % 3;
            return (n % 7) switch
            {
                0 => Libraries.Line(duration, false, next, (0, 1, new HeatClip { Rate = 1 + n % 5 })),
                1 => Libraries.Line(duration, false, next, (0, duration, new BoostMixClip { By = 1 + n % 4 })),
                2 => Libraries.Line(duration, false, next, (0, duration, new LiftClip { To = n })),
                3 => Libraries.Line(duration, false, next, (0, 1, new ClimbClip { By = 1 + n % 3 })),
                4 when n % 5 == 0 => Libraries.Line(duration, false, next, (0, 1, new SetMixClip { To = n })),
                5 => Libraries.Line(duration, false, next, (0, duration, new DripMixClip { By = 1 + n % 6 })),
                _ => Libraries.Line(duration, false, next, (0, 1, new ShowMixClip { Peak = 1 + n % 9 })),
            };
        }
        var library = Libraries.Of(Enumerable.Range(0, Count).Select(Link).ToArray());
        using var today = new Today(library, 1, playing, false);
        using var arena = new Rows<ArenaView>(library, 1, playing, 0, false);
        using var pose = new Rows<PoseView>(library, 1, playing, 0, false);
        using var mix = new Rows<MixView>(library, 1, playing, 0, false);
        for (var n = 1; n <= playing; n++)
        {
            today.World.Requests(today.Players).For(0, -1).Start((ushort)n);
            arena.Table[0].Start((ushort)n);
            pose.Table[0].Start((ushort)n);
            mix.Table[0].Start((ushort)n);
        }
        for (var tick = 1; tick <= 2 * Count; tick++)
        {
            today.Tick();
            arena.Table.Tick();
            pose.Table.Tick();
            mix.Table.Tick();
            if (tick % 97 != 0 && tick != 2 * Count) continue;
            Assert.Equal((today.Arena[0].Heat, today.Pose[0].Height, today.Mix[0].Mix), (arena.Read(0, 0).Heat, pose.Read(0, 0).Height, mix.Read(0, 0).Mix));
        }
    }

    [Fact]
    public void AQuietTickGivesBackTheMemoryOfManyRequests()
    {
        using var world = new TimelineWorld(Libraries.Single(7, true, (0, 7, new HeatClip { Rate = 0.1f })));
        using var table = new OnDemandTable<ArenaView>(world, 8192);
        var empty = table.NativeBytes;
        for (var e = 0; e < 8192; e++) table[e].Start(1);
        Assert.InRange(table.NativeBytes, empty + 2 * 8192 * sizeof(RequestRecord), long.MaxValue);
        table.Tick();
        table.Tick();
        Assert.InRange(table.NativeBytes, 1, empty + 4096);
    }

    [Fact]
    public void AMillionTicksWithoutEditsKeepEveryEntityRight()
    {
        using var world = new TimelineWorld(Libraries.Single(20, true, (0, 10, new HeatClip { Rate = 1 }), (12, 13, new HeatClip { Rate = 5 })));
        using var table = new OnDemandTable<ArenaView>(world, 100_000);
        for (var e = 0; e < 100_000; e++) table[e].Start(1);
        table.Tick();
        var bytes = table.NativeBytes;
        for (var i = 0; i < 1_000_000; i++) table.Tick();
        Assert.Equal(1_000_000 / 20 * 15 + 1, table.Read<Heat>(99_999).Value);
        Assert.InRange(table.NativeBytes, 1, bytes);
    }

    static byte[] Bits<T>(T value) where T : unmanaged => ValueBytes.Of(value);

    [Fact]
    public void ReadingTwiceOnATickGivesTheSameValue()
    {
        using var world = new TimelineWorld(Libraries.Single(100, true, (50, 60, new BoostMixClip { By = 2 }), (70, 71, new BoostMixClip { By = 5 })));
        using var table = new OnDemandTable<MixView>(world, 1);
        table[0].Start(1);
        table[0].Start(1);
        for (var i = 0; i < 10; i++) table.Tick();
        Assert.Equal((0, 0), (table.Read<Mix>(0).Level, table.Read<Mix>(0).Seen));
        Assert.Equal((0, 0), (table.Read<Mix>(0).Level, table.Read<Mix>(0).Seen));
    }

    [Fact]
    public void ReadingNeverChangesALaterValue()
    {
        for (var seed = 1; seed <= 12; seed++)
        {
            var random = new Random(seed);
            using var world = new TimelineWorld(Libraries.Random(new Shape(seed, Whole: false, Longest: 200)));
            using var watched = new OnDemandTable<OreView>(world, 8, rewindTicks: 8);
            using var alone = new OnDemandTable<OreView>(world, 8, rewindTicks: 8);
            for (var tick = 0; tick < 900; tick++)
            {
                if (random.Next(tick < 200 ? 4 : 150) == 0)
                {
                    var (e, line, at, speed) = (random.Next(8), (ushort)random.Next(1, 25), (ushort)random.Next(100), (ushort)random.Next(40));
                    foreach (var table in new[] { watched, alone }) { table[e].Start(line, at); if (speed > 30) table[e].SetSpeed(line, speed); }
                }
                foreach (var table in new[] { watched, alone }) table.Tick();
                for (var e = 0; e < 8; e++) if (random.Next(3) == 0) watched.Read<OreView>(e, random.Next(3));
                if (random.Next(20) == 0)
                {
                    var (e, back) = (random.Next(8), random.Next(1, 9));
                    for (var i = 0; i < back; i++) watched.Tick();
                    watched.Read<OreView>(e);
                    watched.Rewind(watched.Now - back);
                    Assert.Equal(Bits(alone.Read<OreView>(e)), Bits(watched.Read<OreView>(e)));
                }
                for (var e = 0; tick % 37 == 0 && e < 8; e++) Assert.Equal(Bits(alone.Read<OreView>(e)), Bits(watched.Read<OreView>(e)));
            }
        }
    }

    [Fact]
    public void AForgottenGuessLeavesNoTraceInLaterValues()
    {
        using var world = new TimelineWorld(Libraries.Of(Libraries.Line(40, false, "line2", (0, 1, new BiteClip { Damage = 1 })), Libraries.Line(500, false, null, (0, 1, new BiteClip { Damage = 1 })), Libraries.Line(7, true, null, (0, 7, new HeatClip { Rate = 0.1f }))));
        using var clean = new OnDemandTable<ArenaView>(world, 1, rewindTicks: 8);
        using var rolled = new OnDemandTable<ArenaView>(world, 1, rewindTicks: 8);
        foreach (var table in new[] { clean, rolled })
        {
            table[0].Start(1);
            table[0].Start(3);
            for (var i = 0; i < 100; i++) table.Tick();
        }
        rolled[0].Reverse(2, true);
        rolled.Tick();
        rolled.Rewind(100);
        for (var i = 0; i < 400; i++)
        {
            clean.Tick();
            rolled.Tick();
            Assert.Equal(Bits(clean.Read<Heat>(0)), Bits(rolled.Read<Heat>(0)));
        }
    }

    [Fact]
    public void AReloadThatDropsTheTimelineAChainMovedOnToIsRefused()
    {
        using var world = new TimelineWorld(Libraries.Of(Libraries.Line(4, false, "line3", (0, 4, new BiteClip { Damage = 1 })), Libraries.Line(9, true, null, (0, 4, new BiteClip { Damage = 1 })), Libraries.Line(50, true, null, (0, 50, new BiteClip { Damage = 1 }))));
        using var table = new OnDemandTable<OreView>(world, 1);
        table[0].Start(1);
        for (var i = 0; i < 10; i++) table.Tick();
        world.Reload(Libraries.Of(Libraries.Line(4, false, null, (0, 4, new BiteClip { Damage = 1 })), Libraries.Line(9, true, null, (0, 4, new BiteClip { Damage = 1 }))));
        Assert.Contains("Entity 0 plays timeline 3", Assert.Throws<ArgumentException>(table.Tick).Message);
        Assert.Equal(-10, table.Read<Life>(0).Value);
    }

    [Fact]
    public void ARequestForAnEntityOutsideTheTableIsRefused()
    {
        using var world = new TimelineWorld(Libraries.Single(20, true, (0, 10, new HeatClip { Rate = 1 })));
        using var table = new OnDemandTable<ArenaView>(world, 4);
        table[0].For(4, -1).Start(1);
        Assert.Contains("Entity 4 is outside the table, which holds 4", Assert.Throws<ArgumentOutOfRangeException>(table.Tick).Message);
        table.Tick();
        Assert.Equal(1, table.Now);
        Assert.Throws<ArgumentOutOfRangeException>(() => table.Read<Heat>(0, int.MaxValue));
        Assert.Equal(0, table.Read<Heat>(0, int.MaxValue - 1).Value);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void ATickThatThrowsDidNotHappen(int rewind)
    {
        using var world = new TimelineWorld(Libraries.Of(Libraries.Line(50, true, null, (0, 50, new DigClip { Amount = 2 })), Libraries.Line(50, true, null, (0, 50, new DigClip { Amount = 77 }))));
        using var table = new OnDemandTable<OreView>(world, 3, rewindTicks: rewind);
        table[2].Start(1);
        table.Tick();
        table.Write(0, new Life { Value = 5 });
        for (var again = 0; again < 3; again++)
        {
            table[0].Start(1);
            table[1].Start(2, 5);
            Assert.Equal("dug too late", Assert.Throws<InvalidOperationException>(table.Tick).Message);
            Assert.Equal((1, 0, 5), (table.Now, table.CountOf(0), table.Read<Life>(0).Value));
        }
        table[0].Start(1);
        table.Tick();
        Assert.Equal((2, 1, 1, 2), (table.Now, table.CountOf(0), table.Read<Ore>(0).Half, table.Read<Ore>(2).Half));
    }

    [Fact]
    public void WritingEveryTickKeepsTheTableSmall()
    {
        using var world = new TimelineWorld(Libraries.Of(Libraries.Line(4, false, "line2", (0, 1, new BiteClip { Damage = 1 })), Libraries.Line(60000, false, null, (0, 1, new BiteClip { Damage = 1 }))));
        using var table = new OnDemandTable<OreView>(world, 2, slotsPerEntity: 256, rewindTicks: 2, keepHandovers: true);
        table[0].Start(1);
        for (var i = 0; i < 59000; i++) table.Tick();
        table[0].Reverse(2, true);
        for (var i = 0; i < 9; i++) table.Tick();
        for (var i = 0; i < 50; i++) table.Write(i & 1, new Life { Value = i });
        var before = table.NativeBytes;
        for (var i = 0; i < 20000; i++)
        {
            if (i % 10 == 0) table.Tick();
            table.Write(i & 1, new Life { Value = i });
        }
        Assert.InRange(table.NativeBytes, 1, before + 3 * 8192);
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
