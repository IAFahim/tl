using System.Runtime.InteropServices;
using Tl.Gen.Tlb;
using Xunit;

namespace Tl.Systems.Tests;

public sealed unsafe class TurnTests
{
    public enum Arm { Packed, Plain, Bare }

    const int Rows = 130, Laps = 60;

    static readonly byte[] Library = Bake();

    static byte[] Bake(uint firstEnd = 2)
    {
        var kinds = LibraryBake.Kinds([typeof(TallyTrack).Assembly]);
        string[] names = ["a-loop", "b-lap", "c-first", "d-second", "e-third", "f-once", "g-one", "h-tail", "i-tens"];
        var manifest = LibraryBake.Manifest(names, [], 60);
        TypedTimeline[] timelines =
        [
            Timeline("a-loop", 7, true, null, (0, 1, 5), (2, 6, 3)), Timeline("b-lap", 1, true, null, (0, 1, 2)), Timeline("c-first", 3, false, "d-second", (0, firstEnd, 4)), Timeline("d-second", 1, false, "e-third", (0, 1, 9)),
            Timeline("e-third", 5, true, null, (0, 5, 1), (4, 5, 6)), Timeline("f-once", 6, false, null, (0, 1, 8), (3, 6, 2)), Timeline("g-one", 1, false, null, (0, 1, 7)), Timeline("h-tail", 4, false, null, (3, 4, 5)),
            Timeline("i-tens", 8, false, null, Enumerable.Range(0, 8).Select(i => ((uint)i, (uint)i + 1, (int)Math.Pow(10, i))).ToArray()),
        ];
        var parts = timelines.Select(timeline =>
        {
            var tlb = LibraryBake.BakeTyped(timeline, manifest);
            return new LibraryPart { Name = timeline.Name!, Tlb = tlb, Next = timeline.Next == null ? (ushort)0 : (ushort)(Array.IndexOf(names, timeline.Next) + 1), Kinds = LibraryBake.KindPayload(timeline.Name!, tlb, kinds) };
        }).ToArray();
        return LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
    }

    static TypedTimeline Timeline(string name, uint duration, bool loops, string? next, params (uint Start, uint End, int Amount)[] clips)
    {
        var timeline = new TypedTimeline { Name = name, Duration = duration, Loops = loops, Next = next };
        foreach (var (start, end, amount) in clips)
        {
            var track = new TypedTrack { Type = typeof(TallyTrack) };
            track.Clips.Add(new TypedClip { Type = typeof(TallyClip), Start = start, End = end, Data = BitConverter.GetBytes(amount) });
            timeline.Tracks.Add(track);
            var light = new TypedTrack { Type = typeof(TlNoSettings<LitClip>), Data = new byte[1] };
            light.Clips.Add(new TypedClip { Type = typeof(LitClip), Start = start, End = end, Data = BitConverter.GetBytes(amount) });
            timeline.Tracks.Add(light);
        }
        timeline.Markers.Add(new TypedMarker { Type = typeof(TallyMark), Tick = 0, Data = BitConverter.GetBytes(11) });
        if (duration > 1) timeline.Markers.Add(new TypedMarker { Type = typeof(TallyMark), Tick = duration - 1, Data = BitConverter.GetBytes(17) });
        return timeline;
    }

    sealed class Game : IDisposable
    {
        readonly TimelineWorld _world;
        readonly KindStore? _kinds;
        readonly Events<Toll> _tolls = new(64);
        readonly Tally[] _tallies = new Tally[Rows];
        readonly Lit[] _lits = new Lit[Rows];
        readonly Glare[] _glares = new Glare[Rows];
        readonly Beam[] _beams = new Beam[Rows];
        public (bool Lits, bool Glares) Packed { get; private set; }
        public readonly PlaybackTable Players = new(Rows, 2) { KeepHandovers = true };
        public readonly int[] Heard = new int[Rows];
        int _steps;

        public Game(Arm arm, byte[]? library = null)
        {
            _world = new(library ?? Library);
            if (arm == Arm.Bare) return;
            _kinds = new KindStore(_world, Players) { DenseEnabled = arm == Arm.Packed };
        }

        public (Tally, int) this[int entity] => (_tallies[entity], Heard[entity]);

        public (bool On, int Amount, int Tick, int Wide, int Beam) LightOf(int entity) => (_lits[entity].On, _lits[entity].Amount, _lits[entity].Tick, _glares[entity].Wide, _beams[entity].Reach);

        public void Reload() => _world.Reload(Library);

        public void Step(bool forward)
        {
            if (_kinds != null) _world.Tick(Players, forward);
            else
            {
                _world.ApplyRequests(Players, forward);
                if (_steps++ != 0) _world.Advance(Players, forward);
            }
            new TallySystem { Tallies = _tallies, Tolls = _tolls.Writer }.Run(_world, Players, forward);
            if (_kinds != null)
            {
                new LitSystem { Lits = _lits, Glares = _glares, Beams = _beams }.Run(_world, Players, forward);
                Packed = (Packed.Lits | _kinds.IsPacking(_kinds.IndexOf("Tl.Derived.While_Tl_Systems_Tests_Lit")), Packed.Glares | _kinds.HasLists(_kinds.IndexOf("Tl.Derived.While_Tl_Systems_Tests_Glare")));
            }
            foreach (var toll in _tolls.Drain()) Heard[toll.Entity.Index] += toll.Value.Amount;
        }

        public void Dispose()
        {
            _tolls.Dispose();
            _kinds?.Dispose();
            Players.Dispose();
            _world.Dispose();
        }
    }

    static (Tally, int)[] Straight(Arm arm, ushort timeline)
    {
        using var game = new Game(arm);
        game.Players.Start(0, timeline);
        var values = new (Tally, int)[Laps + 1];
        for (var at = 1; at <= Laps; at++)
        {
            game.Step(true);
            values[at] = game[0];
        }
        var (tally, heard) = values[^1];
        if (arm != Arm.Bare) Assert.True(tally.Sum != 0 && tally.Starts != 0 && tally.Ends != 0 && tally.Marks != 0, tally.ToString());
        Assert.NotEqual(0, heard);
        return values;
    }

    sealed class Walker
    {
        public int Count, Phase, Rate = 16;
        public bool Back, Paused;
        bool _forward = true, _crossed = true;

        public bool CameBack => !_crossed;

        public void Turn()
        {
            _forward = !_forward;
            if (Rate != 16) Phase = 15 - Phase;
        }

        public void Speed(int rate)
        {
            if (rate == 16) Phase = 0;
            else if (Rate == 16) Phase = _forward == _crossed ? 0 : 15;
            Rate = rate;
        }

        public int Next => Paused ? Count : Count + (_forward ? Phase + Rate >> 4 : -(Phase + Rate >> 4));

        public void Step()
        {
            if (Paused) return;
            if (Next != Count) _crossed = _forward;
            (Count, Phase) = (Next, Phase + Rate & 15);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(63)]
    [InlineData(64)]
    [InlineData(Rows - 1)]
    public void AViewCanWakeAPausedRowAfterRestoringAnImage(int target)
    {
        using var game = new Game(Arm.Packed);
        using var image = new PlaybackImage();
        for (var row = 0; row < Rows; row++) game.Players.Start(row, 1);
        game.Step(true);
        game.Step(true);
        game.Players.Pause(target, 1);
        game.Step(true);
        game.Step(true);
        game.Players.Save(image);
        game.Players.Reset(target);
        game.Step(true);
        Assert.Equal(0, game.Players.SlotCountOf(target));
        game.Players.Restore(image);
        var slot = game.Players.View.RunOf(target);
        Assert.True((slot->Flags & PlaybackFlags.Paused) != 0);
        var before = slot->Tick;
        slot->Flags &= ~PlaybackFlags.Paused;
        game.Step(true);
        Assert.Equal(before + 1, game.Players.TickOf(target, 1));
    }

    [Theory]
    [InlineData(Arm.Packed)]
    [InlineData(Arm.Plain)]
    [InlineData(Arm.Bare)]
    public void ClearingPausedThroughViewMatchesResume(Arm arm)
    {
        using var edited = new Game(arm);
        using var resumed = new Game(arm);
        foreach (var game in new[] { edited, resumed })
        {
            game.Players.Start(0, 1);
            game.Step(true);
            game.Step(true);
            game.Players.Pause(0, 1);
            game.Step(true);
            game.Step(true);
        }
        edited.Players.View.RunOf(0)->Flags &= ~PlaybackFlags.Paused;
        resumed.Players.Resume(0, 1);
        for (var i = 0; i < 10; i++)
        {
            edited.Step(true);
            resumed.Step(true);
            Assert.Equal(resumed.Players.View.RunOf(0)->Tick, edited.Players.View.RunOf(0)->Tick);
            Assert.Equal(resumed[0], edited[0]);
        }
    }

    [Theory]
    [InlineData(Arm.Packed, 1)]
    [InlineData(Arm.Packed, 2)]
    [InlineData(Arm.Packed, 3)]
    [InlineData(Arm.Plain, 1)]
    [InlineData(Arm.Plain, 2)]
    [InlineData(Arm.Plain, 3)]
    [InlineData(Arm.Bare, 1)]
    [InlineData(Arm.Bare, 2)]
    [InlineData(Arm.Bare, 3)]
    public void EveryZigzagLeavesExactlyTheTicksThatWereNotPlayedBack(Arm arm, ushort timeline)
    {
        var expected = Straight(arm, timeline);
        for (var seed = 0; seed < 40; seed++)
        {
            var random = new Random(seed * 31 + timeline);
            using var game = new Game(arm);
            var walkers = new Walker[Rows];
            for (var e = 0; e < Rows; e++)
            {
                walkers[e] = new Walker();
                game.Players.Start(e, timeline);
            }
            var world = true;
            var own = seed % 4;
            for (var step = 0; step < 120; step++)
            {
                if (step > 0 && random.Next(own == 1 ? 1000 : 6) == 0)
                {
                    world = !world;
                    foreach (var walker in walkers) walker.Turn();
                }
                for (var e = 0; e < Rows; e++)
                {
                    var walker = walkers[e];
                    if (step > 0 && own != 0 && random.Next(9) == 0) Reverse(e);
                    if (step > 0 && own == 2 && random.Next(9) == 0)
                    {
                        if (walker.Paused = !walker.Paused) game.Players.Pause(e, Playing(game, e));
                        else game.Players.Resume(e, Playing(game, e));
                    }
                    if (step > 0 && own == 3 && random.Next(9) == 0) Speed(e, random.Next(4) switch { 0 => 16, 1 => 8, 2 when arm != Arm.Bare => 48, _ => random.Next(1, arm == Arm.Bare ? 16 : 60) });
                    if (walker.Next is < 0 or > Laps) Reverse(e);
                    if (walker.Next is < 0 or > Laps) Speed(e, 16);
                    if (walker.Next is < 0 or > Laps) Reverse(e);
                    walker.Step();
                }
                game.Step(world);
                for (var e = 0; e < Rows; e++)
                    if (expected[walkers[e].Count] != game[e]) Assert.Fail($"{arm} timeline {timeline} seed {seed} step {step} entity {e} after {walkers[e].Count} ticks, world {(world ? "forward" : "backward")}: {game[e]}, expected {expected[walkers[e].Count]}, slot {Show(game, e)}");
            }

            void Reverse(int e)
            {
                game.Players.Reverse(e, Playing(game, e), walkers[e].Back = !walkers[e].Back);
                walkers[e].Turn();
            }

            void Speed(int e, int rate)
            {
                game.Players.SetSpeed(e, Playing(game, e), (ushort)rate);
                walkers[e].Speed(rate);
            }
        }
    }

    static (bool On, int Amount, int Tick, int Wide, int Beam)[] Lights(Arm arm, ushort timeline)
    {
        using var game = new Game(arm);
        game.Players.Start(0, timeline);
        var lights = new (bool On, int Amount, int Tick, int Wide, int Beam)[Laps + 10];
        for (var at = 1; at < lights.Length; at++)
        {
            game.Step(true);
            lights[at] = game.LightOf(0);
        }
        Assert.Contains(lights, static lit => lit.On);
        return lights;
    }

    static int LitBy(ushort timeline, int done, bool cameBack) => !cameBack ? done : (timeline, done) switch { (1, 0) => 7, (2, 0) => 1, (5, 0) => 5, (3, 4) or (4, 1) => done + 5, _ => done };

    [Theory]
    [InlineData(Arm.Packed)]
    [InlineData(Arm.Plain)]
    public void ASetterLooksBackToTheRememberedPredecessor(Arm arm)
    {
        using var game = new Game(arm, Bake(firstEnd: 3));
        for (var row = 0; row < Rows; row++) game.Players.Start(row, 3);
        for (var step = 0; step < 3; step++) game.Step(true);
        Assert.Equal((true, 4, 3, 402, 802), game.LightOf(0));
        game.Step(true);
        Assert.Equal((true, 9, 1, 900, 1800), game.LightOf(0));
        Assert.Equal((arm == Arm.Packed, arm == Arm.Packed), game.Packed);
        game.Step(false);
        Assert.Equal((true, 4, 3, 402, 802), game.LightOf(0));
    }

    [Theory]
    [InlineData(Arm.Packed)]
    [InlineData(Arm.Plain)]
    public void ASetterAtTheStartCannotUseAnInstanceKeyAsHistory(Arm arm)
    {
        using var game = new Game(arm);
        for (var row = 0; row < Rows; row++) game.Players.Start(row, 6, 0, row == 1 ? 0u : 71u);
        game.Step(true);
        Assert.Equal((true, 8, 1, 800, 1600), game.LightOf(0));
        Assert.Equal(game.LightOf(0), game.LightOf(1));
        game.Step(false);
        Assert.Equal(default, game.LightOf(1));
        Assert.Equal(default, game.LightOf(0));
    }

    [Theory]
    [InlineData(Arm.Packed, 1)]
    [InlineData(Arm.Packed, 2)]
    [InlineData(Arm.Packed, 3)]
    [InlineData(Arm.Packed, 4)]
    [InlineData(Arm.Packed, 5)]
    [InlineData(Arm.Plain, 1)]
    [InlineData(Arm.Plain, 2)]
    [InlineData(Arm.Plain, 3)]
    [InlineData(Arm.Plain, 4)]
    [InlineData(Arm.Plain, 5)]
    public void AValueThatIsSetWhileAClipIsOnDependsOnlyOnTheTicksThatAreDone(Arm arm, ushort timeline)
    {
        var lights = Lights(arm, timeline);
        var packed = (Lits: false, Glares: false);
        for (var seed = 0; seed < 60; seed++)
        {
            var random = new Random(seed * 17 + timeline);
            using var game = new Game(arm);
            var walkers = new Walker[Rows];
            for (var e = 0; e < Rows; e++)
            {
                walkers[e] = new Walker();
                game.Players.Start(e, timeline);
            }
            var world = true;
            for (var step = 0; step < 120; step++)
            {
                if (step > 0 && random.Next(seed % 4 == 1 ? 1000 : 6) == 0)
                {
                    world = !world;
                    foreach (var walker in walkers) walker.Turn();
                }
                for (var e = 0; e < Rows; e++)
                {
                    var walker = walkers[e];
                    if (step > 0 && seed % 4 != 0 && random.Next(9) == 0) Reverse(e);
                    if (step > 0 && seed % 4 == 2 && random.Next(9) == 0)
                    {
                        if (walker.Paused = !walker.Paused) game.Players.Pause(e, Playing(game, e));
                        else game.Players.Resume(e, Playing(game, e));
                    }
                    if (step > 0 && seed % 4 == 3 && random.Next(9) == 0) Speed(e, random.Next(4) switch { 0 => 16, 1 => 8, 2 => 48, _ => random.Next(1, 60) });
                    if (walker.Next is < 0 or > Laps) Reverse(e);
                    if (walker.Next is < 0 or > Laps) Speed(e, 16);
                    if (walker.Next is < 0 or > Laps) Reverse(e);
                    walker.Step();
                }
                game.Step(world);
                for (var e = 0; e < Rows; e++)
                {
                    var by = LitBy(timeline, walkers[e].Count, walkers[e].CameBack);
                    if (lights[by] != game.LightOf(e))
                        Assert.Fail($"{arm} timeline {timeline} seed {seed} step {step} entity {e} {(walkers[e].CameBack ? "back" : "on")} to {walkers[e].Count} ticks, world {(world ? "forward" : "backward")}: {game.LightOf(e)}, expected {lights[by]}, slot {Show(game, e)}");
                }
            }
            packed = (packed.Lits | game.Packed.Lits, packed.Glares | game.Packed.Glares);

            void Reverse(int e)
            {
                game.Players.Reverse(e, Playing(game, e), walkers[e].Back = !walkers[e].Back);
                walkers[e].Turn();
            }

            void Speed(int e, int rate)
            {
                game.Players.SetSpeed(e, Playing(game, e), (ushort)rate);
                walkers[e].Speed(rate);
            }
        }
        Assert.Equal((arm == Arm.Packed, arm == Arm.Packed), packed);
    }

    [Theory]
    [InlineData(Arm.Packed, false)]
    [InlineData(Arm.Packed, true)]
    [InlineData(Arm.Plain, false)]
    [InlineData(Arm.Plain, true)]
    [InlineData(Arm.Bare, false)]
    [InlineData(Arm.Bare, true)]
    public void PlayingBackShowsEveryRecordedStepAgainAndSoDoesPlayingForwardAfterThat(Arm arm, bool verb)
    {
        for (var seed = 0; seed < 60; seed++)
        {
            var random = new Random(seed);
            using var game = new Game(arm);
            for (var e = 0; e < Rows; e++)
            {
                var timeline = (ushort)(1 + random.Next(4));
                game.Players.Start(e, timeline == 4 ? (ushort)6 : timeline);
                var rate = timeline == 4 ? random.Next(1, 3) : seed % 3 == 0 ? 16 : random.Next(6) switch { 0 => 8, 1 => 16, 2 => arm == Arm.Bare ? 4 : 32, 3 => arm == Arm.Bare ? 15 : 255, _ => random.Next(1, arm == Arm.Bare ? 17 : 80) };
                if (rate != 16) game.Players.SetSpeed(e, timeline == 4 ? (ushort)6 : timeline, (ushort)rate);
            }
            int laps = random.Next(1, 41), at = 0;
            var history = new (Tally, int)[laps + 1][];
            history[0] = Now();
            for (; at < laps; history[at] = Now())
            {
                game.Step(true);
                at++;
            }
            var world = true;
            for (var turn = 0; turn < 4; turn++)
            {
                if (!verb) world = !world;
                for (var e = 0; verb && e < Rows; e++) game.Players.Reverse(e, Playing(game, e), turn % 2 == 0);
                var to = turn % 2 == 0 ? turn == 0 ? 0 : random.Next(at) : laps;
                while (at != to)
                {
                    game.Step(world);
                    at += Math.Sign(to - at);
                    for (var e = 0; e < Rows; e++)
                        if (history[at][e] != game[e]) Assert.Fail($"{arm} seed {seed} turn {turn} entity {e} at step {at} of {laps}: {game[e]}, recorded {history[at][e]}, slot {Show(game, e)}");
                }
            }

            (Tally, int)[] Now() => [.. Enumerable.Range(0, Rows).Select(e => game[e])];
        }
    }

    [Theory]
    [InlineData(Arm.Packed)]
    [InlineData(Arm.Plain)]
    [InlineData(Arm.Bare)]
    public void ThreeStepsForwardAndThreeBackReadOneElevenAHundredElevenElevenOneNothing(Arm arm)
    {
        using var game = new Game(arm);
        for (var e = 0; e < Rows; e++) game.Players.Start(e, 9);
        int[] heard = [5, 65, 765, 65, 5, 0], starts = [1, 11, 111, 11, 1, 0];
        for (var step = 0; step < 6; step++)
        {
            game.Step(step < 3);
            for (var e = 0; e < Rows; e++) Assert.Equal((arm == Arm.Bare ? 0 : starts[step], heard[step]), (game[e].Item1.Starts, game[e].Item2));
            Assert.Equal(arm == Arm.Bare ? (new[] { 0, 1, 2, 2, 1, 0 })[step] : (new[] { 1, 2, 3, 3, 2, 1 })[step], game.Players.Time);
            var slot = game.Players.SystemView.SlotOf(0, 0);
            Assert.Equal((0, 0), (slot->Rate, slot->Phase));
        }
    }

    [Theory]
    [InlineData(Arm.Packed, false)]
    [InlineData(Arm.Packed, true)]
    [InlineData(Arm.Plain, false)]
    [InlineData(Arm.Plain, true)]
    public void ASlowPlaybackThatTurnsBeforeItsFirstTickUndoesNothing(Arm arm, bool verb)
    {
        for (var waits = 1; waits <= 3; waits++)
        {
            using var game = new Game(arm);
            for (var e = 0; e < Rows; e++)
            {
                game.Players.Start(e, 9);
                game.Players.SetSpeed(e, 9, 4);
            }
            for (var step = 0; step < waits; step++) Step(false);
            for (var step = 0; step < 10; step++) Step(true);
            for (var step = 0; step < 10; step++) Assert.Equal(0, Step(true));
            Assert.Equal(verb, game.Players.IsPlaying(0, 9));
            if (!verb) continue;
            var heard = new List<int> { 0 };
            for (var step = 0; step < 40; step++)
                if (Step(false) is var now && now != heard[^1]) heard.Add(now);
            Assert.Equal(new[] { 0, 5, 65, 765, 8765, 98765, 1098765, 12098765, 132098765 }, heard);

            int Step(bool back)
            {
                for (var e = 0; verb && e < Rows; e++) game.Players.Reverse(e, 9, back);
                game.Step(verb || !back);
                for (var e = 1; e < Rows; e++) Assert.Equal(game[0], game[e]);
                return game[0].Item2;
            }
        }
    }

    [Theory]
    [InlineData(Arm.Packed, 16)]
    [InlineData(Arm.Packed, 5)]
    [InlineData(Arm.Plain, 16)]
    [InlineData(Arm.Plain, 5)]
    public void AWorldThatGoesBackToAStartPlaysItAgainAndOneTickFurtherItIsGone(Arm arm, int speed)
    {
        foreach (var further in new[] { false, true })
        {
            using var game = new Game(arm);
            game.Players.Start(0, 9);
            game.Players.SetSpeed(0, 9, (ushort)speed);
            var steps = speed == 16 ? 7 : 17;
            var seen = new List<int> { 0 };
            for (var step = 0; step < steps; step++)
            {
                game.Step(true);
                seen.Add(game[0].Item2);
            }
            for (var step = steps - 1; step >= 0; step--)
            {
                game.Step(false);
                Assert.Equal(seen[step], game[0].Item2);
            }
            for (var step = 0; further && step < 4; step++) game.Step(false);
            Assert.Equal(!further, game.Players.IsPlaying(0, 9));
            for (var step = 1; step <= steps; step++)
            {
                game.Step(true);
                Assert.Equal(further ? 0 : seen[step], game[0].Item2);
            }
        }
    }

    [Theory]
    [InlineData(Arm.Packed)]
    [InlineData(Arm.Plain)]
    public void TurningTwiceBeforeTheFirstTickPutsASlowPlaybackBackWhereItWas(Arm arm)
    {
        using var game = new Game(arm);
        using var straight = new Game(arm);
        foreach (var each in new[] { game, straight })
        {
            each.Players.Start(0, 9, 3);
            each.Players.SetSpeed(0, 9, 3);
        }
        game.Step(true);
        game.Step(true);
        game.Step(false);
        game.Step(false);
        straight.Step(true);
        for (var step = 0; step < 30; step++)
        {
            if (step != 0) straight.Step(true);
            game.Step(true);
            if (step > 0) Assert.Equal(straight[0], game[0]);
        }
    }

    [Theory]
    [InlineData(Arm.Packed)]
    [InlineData(Arm.Plain)]
    public void APlaybackThatFacesBackwardFromTheStartPlaysItsFirstTickBackward(Arm arm)
    {
        using var game = new Game(arm);
        game.Players.Start(0, 9, 2);
        game.Players.SetSpeed(0, 9, 8);
        game.Players.Reverse(0, 9, true);
        var heard = new List<int> { 0 };
        for (var step = 0; step < 12; step++)
        {
            game.Step(true);
            if (game[0].Item2 != heard[^1]) heard.Add(game[0].Item2);
        }
        Assert.Equal(3, heard.Count - 1);
    }

    [Theory]
    [InlineData(Arm.Packed)]
    [InlineData(Arm.Plain)]
    public void ASeekBeforeTheFirstTickPlaysTheTickItWasSentToWhicheverWayItFaces(Arm arm)
    {
        foreach (var turns in new[] { 0, 1, 2, 3 })
        {
            using var game = new Game(arm);
            game.Players.Start(0, 9, 1);
            game.Players.SetSpeed(0, 9, 4);
            game.Step(true);
            game.Step(true);
            if ((turns & 1) != 0) game.Players.Reverse(0, 9, true);
            game.Players.Seek(0, 9, 3);
            if ((turns & 2) != 0) game.Players.Reverse(0, 9, (turns & 1) == 0);
            var way = turns is 1 or 2 ? -1 : 1;
            while (game[0].Item2 == 0) game.Step(true);
            Assert.Equal(way * 8000, game[0].Item2);
            while (game[0].Item2 == way * 8000) game.Step(true);
            Assert.Equal(way > 0 ? 98000 : -8700, game[0].Item2);
        }
    }

    [Theory]
    [InlineData(Arm.Packed, 16)]
    [InlineData(Arm.Packed, 4)]
    [InlineData(Arm.Packed, 40)]
    [InlineData(Arm.Plain, 16)]
    [InlineData(Arm.Plain, 4)]
    [InlineData(Arm.Plain, 40)]
    public void APauseOnlyDelaysAPlaybackWhereverItIs(Arm arm, int speed)
    {
        for (var turn = 0; turn <= 3; turn++)
            for (var at = 0; at <= 9; at++)
            {
                using var game = new Game(arm);
                using var straight = new Game(arm);
                foreach (var each in new[] { game, straight })
                {
                    each.Players.Start(0, 9);
                    each.Players.SetSpeed(0, 9, (ushort)speed);
                    for (var step = 0; step < at; step++) each.Step(true);
                }
                if (turn == 1) game.Players.Reverse(0, 9, true);
                game.Players.Pause(0, 9);
                if (turn == 2) game.Players.Reverse(0, 9, true);
                var before = game[0];
                for (var step = 0; step < 3; step++)
                {
                    game.Step(true);
                    Assert.Equal(before, game[0]);
                }
                if (turn == 3) game.Players.Reverse(0, 9, true);
                game.Players.Resume(0, 9);
                if (turn != 0) straight.Players.Reverse(0, 9, true);
                for (var step = 0; step < 40; step++)
                {
                    game.Step(true);
                    straight.Step(true);
                    Assert.Equal(straight[0], game[0]);
                }
            }
    }

    [Theory]
    [CombinatorialRequests]
    public void RequestsOfOneStepGiveTheSameResultInEitherOrder(Arm arm, bool seeks, int from, int to, int steps)
    {
        using var game = new Game(arm);
        for (var e = 0; e < 2; e++)
        {
            game.Players.Start(e, 9);
            game.Players.SetSpeed(e, 9, (ushort)from);
        }
        for (var step = 0; step < steps; step++) game.Step(true);
        for (var e = 0; e < 2; e++)
        {
            if (e == 0) game.Players.Reverse(e, 9, true);
            if (seeks) game.Players.Seek(e, 9, 5);
            else game.Players.SetSpeed(e, 9, (ushort)to);
            if (e == 1) game.Players.Reverse(e, 9, true);
        }
        for (var step = 0; step < 30; step++)
        {
            game.Step(true);
            Assert.Equal(game[0], game[1]);
            Assert.Equal(Show(game, 0), Show(game, 1));
        }
    }

    [Theory]
    [InlineData(Arm.Packed)]
    [InlineData(Arm.Plain)]
    [InlineData(Arm.Bare)]
    public void AFastPlaybackTurnedOnItsLastTickCrossesThatTickFirst(Arm arm)
    {
        using var game = new Game(arm);
        for (var e = 0; e < Rows; e++) game.Players.Start(e, 9);
        var heard = new List<int>();
        for (var step = 0; step < 8; step++)
        {
            if (step == 2) for (var e = 0; e < Rows; e++) game.Players.SetSpeed(e, 9, 48);
            game.Step(step < 4);
            heard.Add(game[Rows - 1].Item2);
        }
        Assert.Equal(heard[1], heard[5]);
        Assert.Equal(heard[2], heard[4]);
        Assert.Equal(65, heard[1]);
    }

    static string Show(Game game, int entity)
    {
        var slot = game.Players.View.SlotOf(entity, 0);
        return $"{slot->Timeline}@{slot->Tick} {slot->Flags} rate {slot->Rate} phase {slot->Phase}";
    }

    static ushort Playing(Game game, int entity) => game.Players.SystemView.SlotOf(entity, 0)->Timeline;

    [Theory]
    [CombinatorialArms]
    public void PlayingBackPastTheStartLeavesNothing(Arm arm, ushort timeline, bool verb)
    {
        for (var forth = 1; forth < 12; forth++)
        {
            using var game = new Game(arm);
            for (var e = 0; e < Rows; e++) game.Players.Start(e, timeline);
            for (var i = 0; i < forth; i++) game.Step(true);
            for (var e = 0; e < Rows; e++)
                if (verb && Playing(game, e) != 0) game.Players.Reverse(e, Playing(game, e), true);
            var gone = !verb || Playing(game, 0) != 0;
            for (var i = 0; i < forth + 2; i++) game.Step(verb);
            for (var e = 0; e < Rows && gone; e++) Assert.True(default((Tally, int)) == game[e] || Ended(timeline, forth), $"{arm} timeline {timeline} after {forth} ticks: {game[e]}");
        }
    }

    [Theory]
    [InlineData(Arm.Packed)]
    [InlineData(Arm.Plain)]
    [InlineData(Arm.Bare)]
    public void APlaybackReversedBeforeItsFirstTickCrossesThatTickOnce(Arm arm)
    {
        using var game = new Game(arm);
        game.Players.Start(0, 1, 3);
        game.Players.Reverse(0, 1, true);
        game.Players.Start(1, 1);
        game.Players.Start(1, 6);
        game.Players.Reverse(1, 1, true);
        game.Step(true);
        var once = Enumerable.Range(0, 2).Select(e => game[e].Item2).ToArray();
        Assert.Equal([-(5 + 3) * 3, -5 * 5 + 5 * 8], once);
        game.Step(true);
        Assert.Equal(once[0] - (5 + 2) * 3, game[0].Item2);
    }

    [Theory]
    [InlineData(Arm.Packed)]
    [InlineData(Arm.Plain)]
    [InlineData(Arm.Bare)]
    public void ATurnBeforeOrAfterALibraryReloadGivesTheSameResult(Arm arm)
    {
        for (var forth = 1; forth < 12; forth++)
        {
            using var before = new Game(arm);
            using var after = new Game(arm);
            foreach (var game in new[] { before, after })
            {
                game.Players.Start(0, 1);
                for (var i = 0; i < forth; i++) game.Step(true);
                game.Players.Pause(0, 1);
                if (game == before) game.Players.Reverse(0, 1, true);
                game.Step(true);
                game.Reload();
                if (game == after) game.Players.Reverse(0, 1, true);
                game.Players.Resume(0, 1);
            }
            for (var back = 1; back <= forth; back++)
            {
                before.Step(true);
                after.Step(true);
                Assert.True(before[0] == after[0], $"{arm} after {forth} ticks, {back} back: {before[0]} != {after[0]}");
            }
        }
    }

    static bool Ended(ushort timeline, int forth) => forth > timeline switch { 6 => 6, 7 => 1, _ => 4 };

    sealed class CombinatorialRequestsAttribute : Xunit.Sdk.DataAttribute
    {
        public override IEnumerable<object[]> GetData(System.Reflection.MethodInfo method)
        {
            foreach (var arm in Enum.GetValues<Arm>())
                foreach (var seeks in new[] { false, true })
                    foreach (var from in new[] { 5, 8, 16 })
                        foreach (var to in new[] { 3, 8, 16 })
                            foreach (var steps in new[] { 1, 9 })
                                if (seeks || steps > 1) yield return [arm, seeks, from, to, steps];
        }
    }

    sealed class CombinatorialArmsAttribute : Xunit.Sdk.DataAttribute
    {
        public override IEnumerable<object[]> GetData(System.Reflection.MethodInfo method)
        {
            foreach (var arm in Enum.GetValues<Arm>())
                foreach (var timeline in new ushort[] { 6, 7, 8 })
                    foreach (var verb in new[] { false, true }) yield return [arm, timeline, verb];
        }
    }
}

[TlState]
public partial struct Tally : IEquatable<Tally>
{
    public int Sum, Starts, Ends, Marks;

    public readonly bool Equals(Tally other) => (Sum, Starts, Ends, Marks) == (other.Sum, other.Starts, other.Ends, other.Marks);
    public override readonly bool Equals(object? other) => other is Tally tally && Equals(tally);
    public override readonly int GetHashCode() => (Sum, Starts, Ends, Marks).GetHashCode();
    public static bool operator ==(Tally a, Tally b) => a.Equals(b);
    public static bool operator !=(Tally a, Tally b) => !a.Equals(b);
    public override readonly string ToString() => $"sum {Sum} starts {Starts} ends {Ends} marks {Marks}";
}

public struct TallyClip { public int Amount; }

public struct TallyMark { public int Amount; }

public struct Toll { public int Amount; }

[TlKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
public struct TallyStarts { public static void Apply(in int amount, ref Tally tally) => tally.Starts += amount; }

[TimelineKind(Combine = KindCombine.Sum, Accepts = KindEntries.Pulses)]
public struct TallyEnds
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Tally tally) => tally.Ends += total;
}

[TlKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
public struct TallyMarks { public static void Apply(in int amount, ref Tally tally) => tally.Marks += amount; }

[TimelineKind(Combine = KindCombine.Sum)]
public struct TallySum
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Tally tally) => tally.Sum += total;
}

[TimelineSystemMember(typeof(TallySystem))]
public struct TallyTrack : ITrack<TallyTrack, TallyClip>, IBlend<TallyClip>, IBlend<Pose>
{
    public void Blend(in Pose first, in Pose second, float factor, out Pose result) => result = first;

    public void Blend(in TallyClip first, in TallyClip second, float factor, out TallyClip result) => result = first;

    [Feeds(typeof(TallySum))]
    public static int Every(in Frame<TallyTrack, TallyClip> frame) => frame.Direction * frame.Clip.Amount * (3 + frame.Tick * frame.Tick);

    [Pulse(typeof(TallyStarts), On = ClipEvent.Start)]
    public static int Start(in Frame<TallyTrack, TallyClip> frame) => frame.Direction * frame.Clip.Amount;

    [Pulse(typeof(TallyEnds), On = ClipEvent.End)]
    public static int End(in Frame<TallyTrack, TallyClip> frame) => frame.Direction * frame.Clip.Amount;

    public static void ExecuteActive(in Frame<TallyTrack, TallyClip> frame, ref Events<Toll> tolls) => tolls.Raise(new Toll { Amount = frame.Direction * frame.Clip.Amount * (5 + frame.Tick) });
}

[TimelineSystemMember(typeof(TallySystem))]
public struct TallyMarkTrack : IMarker<TallyMark>
{
    [Pulse(typeof(TallyMarks), On = ClipEvent.Marker)]
    public static int Mark(in MarkerFrame<TallyMark> frame) => frame.Direction * frame.Marker.Amount;
}

[TlState]
public partial struct Lit { public bool On; public int Amount, Tick; }

[TlState]
public partial struct Glare { public int Wide; }

[TlState]
public partial struct Beam { public int Reach; }

[TlKind(Mode = KindMode.Each, Sets = true)]
public struct Beaming
{
    public static void Apply(in int reach, ref Beam beam) => beam.Reach = reach;
    public static void Idle(ref Beam beam) => beam = default;
}

[TlClip("Turn/Lit")]
public struct LitClip { public int Amount; }

[TimelineSystemMember(typeof(LitSystem))]
public struct LitTrack : ITlTrack<LitClip>
{
    [Feeds(typeof(While<Lit>))]
    public static Lit Shine(in TlFrame<LitClip> frame) => new() { On = true, Amount = frame.Clip.Amount % 10, Tick = frame.Tick + 1 };

    [Feeds(typeof(While<Glare>))]
    public static Glare Blind(in TlFrame<LitClip> frame) => new() { Wide = 100 * frame.Clip.Amount + frame.Tick };

    [Feeds(typeof(Beaming))]
    public static int Reach(in TlFrame<LitClip> frame) => 200 * frame.Clip.Amount + frame.Tick;
}

[TimelineSystem]
public ref partial struct LitSystem
{
    public Span<Lit> Lits;
    public Span<Glare> Glares;
    public Span<Beam> Beams;
}

[TimelineSystem]
public ref partial struct TallySystem
{
    public Span<Tally> Tallies;
    public Events<Toll> Tolls;
}
