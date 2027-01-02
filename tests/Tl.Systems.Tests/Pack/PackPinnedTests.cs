using Xunit;

namespace Tl.Systems.Tests;

public sealed partial class PackStressTests
{
    static PackLibrary Of(params PackTimeline[] timelines)
    {
        var library = new PackLibrary();
        library.Timelines.AddRange(timelines);
        return library;
    }

    static PackTimeline Loop(int duration, params PackTrack[] tracks)
    {
        var timeline = new PackTimeline("t01") { Duration = duration, Loops = true };
        timeline.Tracks.AddRange(tracks);
        return timeline;
    }

    static PackTrack Track(string clip, params (int Start, int End, object[] Data)[] clips)
    {
        var track = new PackTrack(clip);
        foreach (var (start, end, data) in clips) track.Clips.Add(new PackClip(start, end, data));
        return track;
    }

    static int Only(params string[] systems) => (1 << PackScript.Systems) - 1 & ~systems.Sum(static name => 1 << Array.IndexOf(PackScript.SystemNames, name));

    [Theory]
    [InlineData("chimes", 15, 4, 0, 1)]
    [InlineData("plain", 57, 6, 8, 2)]
    [InlineData("wild", 43, 6, 0, 1)]
    public void APlaybackThatTurnedAroundKeepsItsNextPulseThroughAChangedLibrary(string flavor, int library, int line, int start, int turn) => Same(new PackScript
    {
        Flavor = flavor, Library = library, Rows = 1, Slots = 1, Steps = turn + 2, Soil = 1,
        Acts = [new(PackOp.Start) { A = line, B = start }, new(PackOp.Flip) { Step = turn }, new(PackOp.Reload) { Step = turn + 1, At = 1, A = 1 }],
    });

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(7)]
    public void AGamePulseReachesAPackedEntityWhoseLibraryFeedsNothingThePackHolds(int pulse) => Same(new PackScript
    {
        Own = Of(Loop(40, Track("Fire", (3, 9, [4, 5])))), Rows = 3, Steps = 6, Mute = Only("Pulse", "Both"),
        Acts = [new(PackOp.Start) { Entity = 1, A = 1 }, new(PackOp.Pulse) { Step = 3, Entity = 1, A = pulse, B = 7 }, new(PackOp.Pulse) { Step = 3, Entity = 2, A = pulse, B = 3 }],
    });

    [Fact]
    public void IdleRunsForAPackedEntityWhoseLibraryFeedsNothingThePackHolds() => Same(new PackScript
    {
        Own = Of(Loop(40, Track("Fire", (3, 9, [4, 5])))), Rows = 3, Steps = 6, Mute = Only("Tuned", "Both"),
        Acts = [new(PackOp.Start) { Entity = 1, A = 1 }],
    });

    [Theory]
    [InlineData(40, 2)]
    [InlineData(40, 4)]
    [InlineData(208, 2)]
    public void IdleRunsForAPackedEntityWhoseWaitingPulseGivesNoValue(int speed, int skipped)
    {
        var tally = new PackTally();
        var script = new PackScript
        {
            Own = Of(Loop(65, Track("Blend", (0, 9, [8, 3]), (9, 12, [4, 5]), (11, 13, [6, 2])))), Rows = 1, Steps = skipped + 2, Mute = Only("Both"),
            Acts = [new(PackOp.Start) { A = 1, B = 9 }, new(PackOp.Speed) { Step = 2, A = 1, B = speed }, .. Enumerable.Range(1, skipped).Select(static step => new PackAct(PackOp.Skip) { Step = step, A = 4 })],
        };
        if (Play(script, tally) is { } fault) Assert.Fail(script.Print(fault, script.Own));
        Assert.Equal(skipped, tally.Packed);
    }

    [Theory]
    [InlineData(6)]
    [InlineData(7)]
    public void AWaitingPulseThatGivesNoValueStaysWithAnEntityThatLeavesThePack(int paused) => Same(new PackScript
    {
        Own = Of(Loop(63, Track("Blend", (10, 18, [-3, 2]), (11, 21, [-1, 2]), (19, 22, [0, -1])))), Rows = 1, Steps = paused + 1, Mute = Only("Both"),
        Acts = [new(PackOp.Flip), new(PackOp.Start) { A = 1, B = 24 }, new(PackOp.Pause) { Step = paused, A = 1 }, .. Enumerable.Range(3, paused - 3).Select(static step => new PackAct(PackOp.Skip) { Step = step, A = 4 })],
    });

    [Theory]
    [InlineData("Tuned")]
    [InlineData("Bent")]
    public void IdleRunsForAPackedEntityWithBoundClipValues(string clip) => Same(new PackScript
    {
        Own = Of(Loop(20, Track(clip, (4, 9, [3, 0.5f, false])))), Rows = 3, Steps = 30,
        Acts = [new(PackOp.Start) { Entity = 1, A = 1 }, new(PackOp.Start) { Entity = 2, A = 1 }, new(PackOp.Bind) { Step = 2, Entity = 1, A = 2 }],
    });

    [Theory]
    [InlineData("Blend", 4)]
    [InlineData("Stir", 4)]
    [InlineData("Hit", 3)]
    [InlineData("Combo", 3)]
    [InlineData("Glow", 3)]
    [InlineData("Prize", 3)]
    public void ASecondRunInAFastStepDeliversNoPulseAgain(string clip, int system) => Same(new PackScript
    {
        Own = Of(Loop(5, Track(clip, (0, 1, Tapped(clip, 3)), (1, 2, Tapped(clip, 4)), (2, 4, Tapped(clip, 5))))), Rows = 3, Steps = 24,
        Acts =
        [
            new(PackOp.Start) { Entity = 1, A = 1 }, new(PackOp.Start) { Entity = 2, A = 1 }, new(PackOp.Speed) { Step = 1, Entity = 1, A = 1, B = 40 },
            .. Enumerable.Range(2, 22).Select(step => new PackAct(PackOp.Twice) { Step = step, A = system }),
        ],
    });

    [Fact]
    public void AFastStepThatFiresAPulseRunsNoIdleForItsOtherTick() => Same(new PackScript
    {
        Flavor = "alone", Library = 38, Rows = 3, Slots = 1, Steps = 8, Reach = 3,
        Without = [(0, 0), (0, -1), (1, 0), (1, -1), (2, 0), (2, -1), (3, 2), (3, 1), (3, -1), (4, 1), (4, 0), (4, -1), (5, 0), (5, -1), (6, 1), (6, 0), (6, -1), (7, 1), (7, 0), (7, -1)],
        Acts = [new(PackOp.Start) { Step = 0, Entity = 2, A = 4, B = 53917 }, new(PackOp.Speed) { Step = 6, Entity = 2, A = 4, B = 32 }],
    });

    [Fact]
    public void APausedPlaybackMovedOntoAClipThroughTheViewStopsIdle() => Same(new PackScript
    {
        Seed = 9100003, Flavor = "wild", Library = 40, Rows = 63, Steps = 4, Soil = 1,
        Acts =
        [
            new(PackOp.Start) { Entity = 62, A = 1 }, new(PackOp.Start) { Entity = 62, A = 6 }, new(PackOp.Start) { Entity = 62, A = 1 },
            new(PackOp.Pause) { Step = 1, Entity = 62, A = 1 }, new(PackOp.Poke) { Step = 2, Entity = 62, A = 2, B = 16 },
        ],
    });

    static object[] Tapped(string clip, int value) => clip == "Glow" ? [value * 0.3f, value * 0.7f] : [value, value + 1];

    [Fact]
    public void APulseSurvivesTheFirstLayoutSetBetweenTheTickAndTheSystem() => Same(new PackScript
    {
        Own = Of(Loop(4, Track("Tuned", (0, 1, [8, 0.5f, true]), (2, 4, [3, 0.25f, false])))), Rows = 3, Steps = 14,
        Acts = [new(PackOp.Start) { Entity = 1, A = 1 }, new(PackOp.Start) { Entity = 2, A = 1 }, new(PackOp.Bind) { Step = 8, At = 1, Entity = 1, A = 2 }],
    });

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void APulseThatWaitsKeepsItsOwnValueWhenTheFirstLayoutIsSetAfterIt(int layout) => Same(new PackScript
    {
        Own = Of(Loop(4, Track("Tuned", (0, 1, [8, 0.5f, true]), (2, 4, [3, 0.25f, false])))), Rows = 3, Steps = 14,
        Acts = [new(PackOp.Start) { Entity = 1, A = 1 }, new(PackOp.Start) { Entity = 2, A = 1 }, new(PackOp.Skip) { Step = 8, A = 8 }, new(PackOp.Bind) { Step = 9, Entity = 1, A = layout }],
    });

    [Fact]
    public void AFastPlaybackThatEndsLeavesItsEntityPacked()
    {
        var tally = new PackTally();
        var script = new PackScript
        {
            Own = Of(Loop(40, Track("Coin", (3, 30, [4, 5]))), new PackTimeline("t02") { Duration = 9, Tracks = { Track("Coin", (0, 9, [2, 1])) } }), Rows = 1, Steps = 30,
            Acts = [new(PackOp.Start) { A = 1 }, new(PackOp.Start) { Step = 4, A = 2 }, new(PackOp.Speed) { Step = 4, A = 2, B = 40 }],
        };
        Assert.Null(Play(script, tally));
        Assert.Equal(script.Steps - 1, tally.Packed);
    }

    [Theory]
    [InlineData(15, 0)]
    [InlineData(16, 16)]
    public void ABlockPacksOnceEnoughOfItsRowsPlay(int rows, int packed)
    {
        var tally = new PackTally();
        var script = new PackScript { Own = Of(Loop(40, Track("Coin", (3, 30, [4, 5])))), Rows = 64, Steps = 30, Few = 16, Acts = [.. Enumerable.Range(0, rows).Select(static e => new PackAct(PackOp.Start) { Entity = 3 * e, A = 1, B = e })] };
        Assert.Null(Play(script, tally));
        Assert.Equal(packed * (script.Steps - 1), tally.Packed);
    }

    [Fact]
    public void ABlockStaysPackedUntilHalfOfThoseRowsStopped()
    {
        var tally = new PackTally();
        var script = new PackScript
        {
            Own = Of(Loop(40, Track("Coin", (3, 30, [4, 5])))), Rows = 64, Steps = 40, Few = 16,
            Acts = [.. Enumerable.Range(0, 16).Select(static e => new PackAct(PackOp.Start) { Entity = 3 * e, A = 1, B = e }), .. Enumerable.Range(0, 8).Select(static e => new PackAct(PackOp.StopAll) { Step = 10, Entity = 3 * e }), new(PackOp.StopAll) { Step = 20, Entity = 24 }, .. Enumerable.Range(0, 9).Select(static e => new PackAct(PackOp.Start) { Step = 30, Entity = 3 * e, A = 1, B = e })],
        };
        Assert.Null(Play(script, tally));
        Assert.Equal(10 * 16 + 10 * 8 + 7 + 10 * 16, tally.Packed);
    }

    [Theory]
    [InlineData(47, 0, 0)]
    [InlineData(48, 0, 48)]
    [InlineData(48, 12, 36)]
    [InlineData(48, 13, 0)]
    public void AWorldPacksOnceEnoughOfItsRowsPlay(int rows, int stopped, int packed)
    {
        var last = new PackTally();
        var tally = new PackTally();
        var script = new PackScript
        {
            Own = Of(Loop(40, Track("Coin", (3, 30, [4, 5])))), Rows = 200, Steps = 30, Crowd = 48,
            Acts = [.. Enumerable.Range(0, rows).Select(static e => new PackAct(PackOp.Start) { Entity = 4 * e, A = 1, B = e % 40 }), .. Enumerable.Range(0, stopped).Select(static e => new PackAct(PackOp.StopAll) { Step = 9, Entity = 16 * (e % 12) + e / 12 * 4 })],
        };
        Assert.Null(Play(script, tally));
        Assert.Null(Play(script.With(steps: script.Steps - 1), last));
        Assert.Equal(packed, tally.Packed - last.Packed);
    }

    [Theory]
    [InlineData(16, 1, 8)]
    [InlineData(16, 1, 9)]
    [InlineData(1, 64, 8)]
    [InlineData(1, 64, 9)]
    public void EntitiesThatLeaveThePackAsTimeTurnsStillTurn(int few, int crowd, int stop) => Same(new PackScript
    {
        Own = Of(Loop(40, Track("Coin", (3, 30, [4, 5])))), Rows = 100, Steps = 40, Few = few, Crowd = crowd,
        Acts =
        [
            .. Enumerable.Range(0, 100).Select(static e => new PackAct(PackOp.Start) { Entity = e, A = 1, B = e % 40 }),
            .. Enumerable.Range(0, 100).Where(static e => e % 10 > 0).Select(e => new PackAct(PackOp.StopAll) { Step = stop, Entity = e }),
            new(PackOp.Flip) { Step = 10 }, new(PackOp.Flip) { Step = 25 },
        ],
    });

    [Fact]
    public void AStepCostsWhatIsPlayedAndNotHowLongItsTimelinesAre()
    {
        var tally = new PackTally();
        Assert.Null(Play(new PackScript { Own = Of(Loop(20000, Track("Coin", (3, 19000, [4, 5])))), Rows = 3, Steps = 40, Acts = [new(PackOp.Start) { A = 1 }, new(PackOp.Start) { Entity = 1, A = 1, B = 900 }] }, tally));
        Assert.InRange(tally.Work, 0, 1);
    }

    [Fact]
    public void ACrowdedTimelineLeavesTheLineOfTheNextOneAlone() => Same(new PackScript
    {
        Own = Of([.. Enumerable.Range(0, 5).Select(static t => new PackTimeline($"t{t + 1:00}") { Duration = 9 + 2 * t, Loops = true, Tracks = { Track("Coin", (1, 4 + t, [4 + t, 5]), (5 + t, 9 + t, [9, 2 + t])) } })]), Rows = 20, Slots = 16, Steps = 40,
        Acts = [.. Enumerable.Range(0, 300).Select(static i => new PackAct(PackOp.Start) { Step = i / 60, Entity = i % 20, A = 5 - i / 60, B = i * 7 % (17 - 2 * (i / 60)) })],
    });

    [Fact]
    public void TimelinesThatNobodyPlaysAnyMoreAreDroppedFromTheStep()
    {
        var once = Enumerable.Range(0, 40).Select(static t => new PackTimeline($"t{t + 1:00}") { Duration = 200, Tracks = { Track("Coin", (3, 190, [4, 5])) } }).ToArray();
        once[39].Loops = true;
        var tally = new PackTally();
        Assert.Null(Play(new PackScript
        {
            Own = Of(once), Rows = 41, Slots = 2, Steps = 620, Watch = 20,
            Acts = [new(PackOp.Start) { A = 40 }, new(PackOp.Start) { Entity = 40, A = 40, B = 90 }, new(PackOp.Reverse) { Step = 1, Entity = 40, A = 40, B = 1 }, .. Enumerable.Range(0, 39 * 40).Select(static i => new PackAct(PackOp.Start) { Step = i % 7, Entity = i % 40, A = i / 40 + 1, B = i * 7 % 190 })],
        }, tally));
        Assert.InRange(tally.Work, 0, 2);
    }

    [Fact]
    public void TheSameLibraryPacksTheSameKindsEveryTime()
    {
        var script = PackScript.Make("everything", 3).With(steps: 40);
        var split = (0L, 0L);
        for (var round = 0; round < 6; round++)
        {
            Dirty(round * 8);
            var tally = new PackTally();
            Assert.Null(Play(script, tally));
            if (round != 0) Assert.Equal(split, (tally.Worded, tally.Listed));
            split = (tally.Worded, tally.Listed);
        }
    }

    static int Dirty(int seed)
    {
        Span<int> room = stackalloc int[30000];
        for (var i = 0; i < room.Length; i++) room[i] = i % 97 * seed;
        return room[seed];
    }
}
