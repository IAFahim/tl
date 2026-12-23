using KindGame;
using Tl;
using Tl.Gen.Tlb;
using Xunit;

namespace Tl.Systems.Tests;

public sealed unsafe class KindSpeedTests
{
    const ushort Jump = 1, Run = 3, SpeedBoost = 5, Stomp = 6;

    sealed class Game : IDisposable
    {
        public readonly TimelineWorld World;
        public readonly PlaybackTable Players;
        public readonly KindStore Store;
        public readonly Motion[] Motion;
        readonly WalkStat[] _stat;
        readonly JumpPower[] _power;
        public readonly Stamina[] Stamina;
        readonly Heat[] _heat;
        public readonly Health[] Health;

        public Game(int n)
        {
            var dir = AppContext.BaseDirectory;
            for (var i = 0; i < 8 && !File.Exists(Path.Combine(dir, "tl.slnx")); i++) dir = Path.GetDirectoryName(dir)!;
            World = new TimelineWorld(File.ReadAllBytes(Path.Combine(dir, "tests", "Tl.Systems.Tests", "KindLibrary", "game.tlib")));
            Players = new PlaybackTable(n);
            Store = new KindStore(World, Players);
            Motion = new Motion[n];
            _stat = new WalkStat[n];
            _power = new JumpPower[n];
            Stamina = new Stamina[n];
            _heat = new Heat[n];
            Health = new Health[n];
            for (var i = 0; i < n; i++)
            {
                _stat[i] = new WalkStat { Value = 1f };
                _power[i] = new JumpPower { Value = 2f };
                Health[i] = new Health { Value = 100 };
            }
        }

        public void Step(bool forward = true)
        {
            World.Tick(Players, forward);
            new Movement { Motion = Motion, WalkStat = _stat, JumpPower = _power, Stamina = Stamina, Heat = _heat }.Run(World, Players, forward);
            new Vitals { Health = Health }.Run(World, Players, forward);
        }

        public void Dispose()
        {
            Players.Dispose();
            World.Dispose();
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BackwardExitKeepsThePulsesFromEnabledKinds(bool loop)
    {
        var timeline = new TypedTimeline
        {
            Name = "pulses", Duration = 3, Loops = loop,
            Tracks =
            {
                new TypedTrack { Type = typeof(HitTrack), Clips = { new TypedClip { Type = typeof(HitClip), Start = 0, End = 3, Data = TestDomain.Pack(5) } } },
                new TypedTrack { Type = typeof(StatTrack), Clips = { new TypedClip { Type = typeof(StatClip), Start = 0, End = 3, Data = TestDomain.Pack(9) } } },
            },
        };
        using var world = new TimelineWorld(TestDomain.Library([timeline], typeof(Hit).Assembly));
        using var players = new PlaybackTable(1);
        using var kinds = new KindStore(world, players);
        var damage = kinds.Table(kinds.IndexOf("KindGame.Damage"));
        var stat = kinds.Table(kinds.IndexOf("KindGame.StatChange"));
        var stamina = new Stamina[1];
        var movement = new Movement { Motion = new Motion[1], WalkStat = new WalkStat[1], JumpPower = new JumpPower[1], Stamina = stamina, Heat = new Heat[1] };
        var health = new Health[1];
        var vitals = new Vitals { Health = health };

        stat->SetEnabled(0, false);
        players.Start(0, 1);
        world.Tick(players);
        Assert.Equal(1, damage->Length[0]);
        Assert.Equal(0, stat->Length[0]);
        movement.Run(world, players, true);
        vitals.Run(world, players, true);
        Assert.Equal(0, stamina[0].Value);
        if (loop)
        {
            world.Tick(players);
            world.Tick(players);
            damage->SetEnabled(0, false);
            stat->SetEnabled(0, true);
            world.Tick(players);
            _ = kinds.PulseHitsOf(kinds.IndexOf("KindGame.StatChange"));
            Assert.Equal(0, damage->Length[0]);
            Assert.Equal(1, stat->Length[0]);
            movement.Run(world, players, true);
            Assert.Equal(9, stamina[0].Value);
        }
        damage->SetEnabled(0, true);
        stat->SetEnabled(0, true);
        using var image = new PlaybackImage();
        players.Save(image);
        for (var run = 0; run < 2; run++)
        {
            world.Tick(players, false);
            Assert.Equal(0, damage->Length[0]);
            Assert.Equal(0, stat->Length[0]);
            movement.Run(world, players, false);
            vitals.Run(world, players, false);
            Assert.Equal(loop ? 9 : 0, stamina[0].Value);
            Assert.Equal(-5, health[0].Value);
            if (loop)
            {
                world.Tick(players, false);
                world.Tick(players, false);
                _ = kinds.PulseHitsOf(kinds.IndexOf("KindGame.StatChange"));
                Assert.Equal(1, stat->Length[0]);
                Assert.Equal(0, stat->Provenance(0, 0).Tick);
                Assert.Equal(-1, stat->Provenance(0, 0).Direction);
                movement.Run(world, players, false);
                vitals.Run(world, players, false);
                Assert.Equal(0, stamina[0].Value);
            }
            players.Restore(image);
            stamina[0].Value = loop ? 9 : 0;
        }
    }

    [Fact]
    public void FiftyTwoRatedPlaybacksApplyEverySpanContribution()
    {
        const int Count = 52;
        var timelines = Enumerable.Range(0, Count).Select(i => new TypedTimeline
        {
            Name = $"t{i:D2}",
            Duration = 20,
            Tracks =
            {
                new TypedTrack
                {
                    Type = typeof(FlameTrack),
                    Data = TestDomain.Pack(1f),
                    Clips = { new TypedClip { Type = typeof(FlameClip), Start = 0, End = 20, Data = TestDomain.Pack(1f) } },
                },
            },
        }).ToArray();
        using var world = new TimelineWorld(TestDomain.Library(timelines, typeof(Flame).Assembly));
        using var players = new PlaybackTable(1);
        using var kinds = new KindStore(world, players);
        var heat = new Heat[1];
        var system = new Movement { Motion = new Motion[1], WalkStat = new WalkStat[1], JumpPower = new JumpPower[1], Stamina = new Stamina[1], Heat = heat };
        for (ushort id = 1; id <= Count; id++) players.Start(0, id);
        world.Tick(players);
        system.Run(world, players);
        var before = heat[0].Value;
        Assert.Equal(Count, before);
        for (ushort id = 1; id <= Count; id++) players.SetSpeed(0, id, 64);
        world.Tick(players);
        system.Run(world, players);
        for (var slot = 0; slot < Count; slot++) Assert.Equal(4, players.View.SlotOf(0, slot)->Tick);
        Assert.Equal(BitConverter.SingleToInt32Bits(4f * Count), BitConverter.SingleToInt32Bits(heat[0].Value - before));
    }

    [Fact]
    public void TwoRatesFeedingOneKindResolvePriorityPerSubstep()
    {
        using var game = new Game(1);
        game.Players.Start(0, Run);
        game.Players.Start(0, SpeedBoost);
        game.Players.SetSpeed(0, SpeedBoost, 32);
        var expected = 0f;
        for (var s = 1; s <= 14; s++)
        {
            game.Step();
            expected += s <= 10 ? 5f + 5f : 2f;
            Assert.Equal(expected, game.Motion[0].X);
        }
        Assert.Equal(108f, game.Motion[0].X);
    }

    [Fact]
    public void TwoXOverSixStepsEqualsOneXOverTwelveWithEachModePulsesAndMarkers()
    {
        using var fast = new Game(1);
        using var slow = new Game(1);
        fast.Players.Start(0, Jump);
        fast.Players.SetSpeed(0, Jump, 32);
        slow.Players.Start(0, Jump);
        for (var s = 1; s <= 7; s++)
        {
            fast.Step();
            slow.Step();
            slow.Step();
            Assert.Equal(slow.Motion[0].X, fast.Motion[0].X);
            Assert.Equal(slow.Motion[0].Y, fast.Motion[0].Y);
            Assert.Equal(slow.Stamina[0].Value, fast.Stamina[0].Value);
        }
        Assert.Equal(12f, fast.Motion[0].X);
        Assert.Equal(72f, fast.Motion[0].Y);
        Assert.Equal(9, fast.Stamina[0].Value);
    }

    [Fact]
    public void HalfSpeedContributesNothingInAZeroCrossingStep()
    {
        using var game = new Game(2);
        game.Players.Start(0, Run);
        game.Players.SetSpeed(0, Run, 8);
        game.Players.Start(1, Jump);
        game.Players.SetSpeed(1, Jump, 8);
        var xs = new float[6];
        var ys = new float[6];
        for (var s = 0; s < 6; s++)
        {
            game.Step();
            xs[s] = game.Motion[0].X;
            ys[s] = game.Motion[1].Y;
        }
        Assert.Equal(new[] { 0f, 2f, 2f, 4f, 4f, 6f }, xs);
        Assert.Equal(new[] { 0f, 6f, 6f, 12f, 12f, 18f }, ys);
        Assert.Equal(-1, game.Stamina[1].Value);
    }

    [Fact]
    public void ReversingAtTwoXUndoesWhatOneXUndoesInTwiceTheSteps()
    {
        using var fast = new Game(1);
        using var slow = new Game(1);
        fast.Players.Start(0, Jump);
        fast.Players.SetSpeed(0, Jump, 32);
        slow.Players.Start(0, Jump);
        for (var s = 0; s < 4; s++) fast.Step();
        for (var s = 0; s < 8; s++) slow.Step();
        Assert.Equal(slow.Stamina[0].Value, fast.Stamina[0].Value);
        fast.Players.Reverse(0, Jump, true);
        slow.Players.Reverse(0, Jump, true);
        for (var s = 1; s <= 4; s++)
        {
            fast.Step();
            slow.Step();
            slow.Step();
            Assert.Equal(slow.Motion[0].X, fast.Motion[0].X);
            Assert.Equal(slow.Motion[0].Y, fast.Motion[0].Y);
            Assert.Equal(slow.Stamina[0].Value, fast.Stamina[0].Value);
            Assert.Equal(slow.Players.View.SlotOf(0, 0)->Tick, fast.Players.View.SlotOf(0, 0)->Tick);
        }
        Assert.Equal(PlaybackRules.Parked | PlaybackFlags.Reverse, fast.Players.View.SlotOf(0, 0)->Flags);
        Assert.Equal(6f, fast.Motion[0].Y);
    }

    [Fact]
    public void AGamePulseLandsOnceInSubstepZeroOfASampledEntity()
    {
        using var game = new Game(1);
        var damage = game.Store.Pulses<int>("KindGame.Damage");
        game.Players.Start(0, Stomp);
        game.Players.SetSpeed(0, Stomp, 48);
        var health = new int[4];
        for (var s = 0; s < 4; s++)
        {
            damage.To(0, 1);
            game.Step();
            health[s] = game.Health[0].Value;
        }
        Assert.Equal(new[] { 74, 63, 62, 61 }, health);
    }

    [Fact]
    public void ARatedPlaybackThatEndsLeavesNoCopiesForLaterSteps()
    {
        using var fast = new Game(2);
        using var slow = new Game(2);
        var fastDamage = fast.Store.Pulses<int>("KindGame.Damage");
        var slowDamage = slow.Store.Pulses<int>("KindGame.Damage");
        fast.Players.Start(0, Jump);
        fast.Players.SetSpeed(0, Jump, 32);
        fast.Players.Start(1, Stomp);
        fast.Players.SetSpeed(1, Stomp, 32);
        slow.Players.Start(0, Jump);
        slow.Players.Start(1, Stomp);
        for (var s = 0; s < 16; s++)
        {
            fastDamage.To(1, 1);
            slowDamage.To(1, 1);
            fast.Step();
            slow.Step();
            slow.Step();
            Assert.Equal(slow.Motion[0].X, fast.Motion[0].X);
            Assert.Equal(slow.Motion[0].Y, fast.Motion[0].Y);
            Assert.Equal(slow.Stamina[0].Value, fast.Stamina[0].Value);
            Assert.Equal(slow.Health[1].Value, fast.Health[1].Value);
        }
        Assert.Equal(0, fast.Store.SamplesOf(0));
        Assert.Equal(0, fast.Store.SamplesOf(1));
        Assert.Equal(0, fast.Players.View.SlotOf(0, 0)->Timeline);
    }

    [Theory]
    [InlineData(176)]
    [InlineData(192)]
    [InlineData(255)]
    public void APlaybackThatBeginsAndEndsInsideOneStepStillAppliesEveryTick(int speed)
    {
        using var fast = new Game(1);
        using var slow = new Game(1);
        fast.Players.Start(0, Jump);
        fast.Players.SetSpeed(0, Jump, (byte)speed);
        slow.Players.Start(0, Jump);
        var slowSteps = 0;
        for (var s = 1; s <= 3; s++)
        {
            fast.Step();
            for (; slowSteps < s * speed / 16; slowSteps++) slow.Step();
            if (speed % 16 != 0) continue;
            Assert.Equal(slow.Motion[0].X, fast.Motion[0].X);
            Assert.Equal(slow.Motion[0].Y, fast.Motion[0].Y);
            Assert.Equal(slow.Stamina[0].Value, fast.Stamina[0].Value);
        }
        for (var s = 0; s < 4; s++)
        {
            fast.Step();
            slow.Step();
        }
        Assert.Equal(12f, fast.Motion[0].X);
        Assert.Equal(72f, fast.Motion[0].Y);
        Assert.Equal(slow.Motion[0].X, fast.Motion[0].X);
        Assert.Equal(slow.Motion[0].Y, fast.Motion[0].Y);
        Assert.Equal(slow.Stamina[0].Value, fast.Stamina[0].Value);
        Assert.Equal(0, fast.Store.SamplesOf(0));
    }
}
