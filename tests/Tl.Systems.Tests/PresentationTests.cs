using Tl.Gen.Tlb;
using Xunit;

namespace Tl.Systems.Tests;

[TlPresentation]
public struct Pose { public int Id; }

public struct PoseTrack : IBlend<Pose>
{
    public void Blend(in Pose first, in Pose second, float factor, out Pose result) => result = first;
}

[TlPresentation]
public struct Face { public int Id; }

public struct MixedPoseTrack : IBlend<Pose>, IBlend<Face>, IBlend<TallyClip>
{
    public void Blend(in Pose first, in Pose second, float factor, out Pose result) => result = first;
    public void Blend(in Face first, in Face second, float factor, out Face result) => result = first;
    public void Blend(in TallyClip first, in TallyClip second, float factor, out TallyClip result) => result = first;
}

public sealed class PresentationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SharedStartsResolveByPair(bool reverse)
    {
        foreach (var a in Enum.GetValues<PresentationClock>())
        foreach (var b in Enum.GetValues<PresentationClock>())
        {
            var timeline = new TypedTimeline { Name = "shared", Duration = 20 };
            var track = new TypedTrack { Type = typeof(MixedPoseTrack), Name = "actor" };
            timeline.Tracks.Add(track);
            track.Clips.Add(new TypedClip { Name = "pose", Type = typeof(Pose), Start = 5, End = 15, Clock = a });
            track.Clips.Add(new TypedClip { Name = "face", Type = typeof(Face), Start = 5, End = 12, Clock = b });
            track.Clips.Add(new TypedClip { Name = "hit", Type = typeof(TallyClip), Start = 5, End = 10 });
            if (reverse) track.Clips.Reverse();
            var bytes = TimelineBaker.BakeTyped(timeline);
            var loaded = TimelineJson.Read(bytes);
            Assert.Equal(bytes, TimelineBaker.BakeTyped(loaded));
            Assert.Equal(bytes, TimelineBaker.BakeJson(TimelineJson.Export(loaded)));
            Assert.Equal(PresentationClock.Logical, PresentationTime.ClockAt(bytes, 0, 5));
            var rows = TlbMetadata.Read(bytes).Clips;
            var table = BitConverter.ToInt32(bytes, 28);
            for (var i = 0; i < rows.Count; i++)
            {
                var expected = track.Clips[i];
                var actual = loaded.Tracks[0].Clips[i];
                Assert.Equal((expected.Name, expected.Type, expected.Clock), (actual.Name, actual.Type, actual.Clock));
                var key = BitConverter.ToUInt64(bytes, table + rows[i].Pair * 48);
                Assert.Equal(expected.Clock, PresentationTime.ClockAt(bytes, 0, 5, key));
                var time = new PresentationTime();
                time.Sample(expected.Clock, 0, 50, 0, 0, true);
                var ticks = time.Sample(PresentationTime.ClockAt(bytes, 0, 5, key), 1.25, 50, 0.01, 0.04, false);
                Assert.Equal(expected.Clock switch
                {
                    PresentationClock.UnityScaled => 0.5,
                    PresentationClock.UnityUnscaled => 2,
                    PresentationClock.Interpolated => 1.25,
                    _ => 1
                }, ticks);
            }
            track.Clips.Single(c => c.Type == typeof(TallyClip)).Clock = PresentationClock.UnityScaled;
            Assert.Throws<BakeDiagnosticException>(() => TimelineBaker.BakeTyped(timeline));
            Assert.Throws<BakeDiagnosticException>(() => TimelineBaker.BakeJson(TimelineJson.Export(timeline)));
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SharedGameplayRunsOncePerTickAfterJsonRoundTrip(bool visualFirst)
    {
        var timeline = new TypedTimeline { Name = "strike", Duration = 10 };
        var track = new TypedTrack { Type = typeof(TallyTrack) };
        timeline.Tracks.Add(track);
        track.Clips.Add(new TypedClip { Type = typeof(TallyClip), End = 10, Data = BitConverter.GetBytes(2) });
        track.Clips.Add(new TypedClip { Type = typeof(Pose), End = 10, Clock = PresentationClock.UnityUnscaled });
        if (visualFirst) track.Clips.Reverse();
        var manifest = LibraryBake.Manifest(["strike"], [], 50);
        var baked = LibraryBake.BakeTyped(timeline, manifest);
        var bytes = TimelineBaker.BakeJson(TimelineJson.Export(TimelineJson.Read(baked)), manifest: manifest);
        Assert.Equal(baked, bytes);
        var kinds = LibraryBake.Kinds([typeof(TallyTrack).Assembly]);
        var part = new LibraryPart { Name = "strike", Tlb = bytes, Kinds = LibraryBake.KindPayload("strike", bytes, kinds) };
        using var world = new TimelineWorld(LibraryAssembler.Assemble([part], 50, LibrarySettings.Default));
        using var players = new PlaybackTable(1, 2);
        using var store = new KindStore(world, players);
        using var tolls = new Events<Toll>(64);
        var tallies = new Tally[1];
        players.Start(0, 1);
        var ticks = new List<int>();
        for (var tick = 0; tick < 10; tick++)
        {
            world.Tick(players);
            new TallySystem { Tallies = tallies, Tolls = tolls.Writer }.Run(world, players, true);
            foreach (var toll in tolls.Drain()) ticks.Add(toll.Value.Amount);
        }
        Assert.Equal(Enumerable.Range(0, 10).Select(i => 2 * (5 + i)), ticks);
        Assert.Equal(630, tallies[0].Sum);
    }

    [Fact]
    public void Mixed()
    {
        var timeline = new TypedTimeline { Duration = 50 };
        var gameplay = new TypedTrack { Type = typeof(TallyTrack) };
        gameplay.Clips.Add(new TypedClip { Type = typeof(TallyClip), End = 50 });
        timeline.Tracks.Add(gameplay);
        var visual = new TypedTrack { Type = typeof(PoseTrack) };
        visual.Clips.Add(new TypedClip { Type = typeof(Pose), End = 50, Clock = PresentationClock.Interpolated });
        timeline.Tracks.Add(visual);
        visual.Clips.Add(new TypedClip { Type = typeof(Pose), Start = 23, End = 47, Clock = PresentationClock.UnityUnscaled });
        var json = TimelineJson.Export(timeline);
        var bytes = TimelineBaker.BakeTyped(timeline);
        Assert.Equal(bytes, TimelineBaker.BakeJson(json));
        Assert.Equal(PresentationClock.Logical, PresentationTime.ClockAt(bytes, 0, 0));
        Assert.Equal(PresentationClock.Logical, PresentationTime.ClockAt(bytes, 1, 22));
        Assert.Equal(PresentationClock.UnityUnscaled, PresentationTime.ClockAt(bytes, 1, 23));
        Assert.Equal(PresentationClock.Logical, PresentationTime.ClockAt(TlbMetadata.Strip(bytes), 1, 23));
        var loaded = TimelineJson.Read(TimelineBaker.BakeJson(json));
        Assert.Equal(PresentationClock.Logical, loaded.Tracks[0].Clips[0].Clock);
        Assert.Equal(PresentationClock.Interpolated, loaded.Tracks[1].Clips[0].Clock);
    }

    [Fact]
    public void GameplayCannotRequestPresentation()
    {
        var timeline = new TypedTimeline { Duration = 10 };
        var track = new TypedTrack { Type = typeof(TallyTrack) };
        var clip = new TypedClip { Type = typeof(TallyClip), End = 10 };
        track.Clips.Add(clip);
        timeline.Tracks.Add(track);
        var json = TimelineJson.Export(timeline);
        Assert.DoesNotContain("\"clock\"", json);
        var explicitDefault = json.Replace("\"start\":", "\"clock\": \"Logical\", \"start\":");
        Assert.Equal(TimelineBaker.BakeJson(json), TimelineBaker.BakeJson(explicitDefault));
        Assert.Throws<BakeDiagnosticException>(() => TimelineBaker.BakeJson(explicitDefault.Replace("Logical", "UnityScaled")));
        Assert.Throws<BakeDiagnosticException>(() => TimelineBaker.BakeJson(explicitDefault.Replace("Logical", "System")));
        clip.Clock = PresentationClock.Interpolated;
        Assert.Throws<BakeDiagnosticException>(() => TimelineBaker.BakeTyped(timeline));
    }

    [Fact]
    public void ClocksRebaseIndependently()
    {
        var scaled = new PresentationTime();
        var raw = new PresentationTime();
        var phase = new PresentationTime();
        Assert.Equal(0.25, scaled.Sample(PresentationClock.UnityScaled, 0.25, 50, 1, 1, false));
        Assert.Equal(0.25, raw.Sample(PresentationClock.UnityUnscaled, 0.25, 50, 1, 1, false));
        Assert.Equal(0.25, scaled.Sample(PresentationClock.UnityScaled, 0.75, 50, 0, 0.01, false));
        Assert.Equal(0.75, raw.Sample(PresentationClock.UnityUnscaled, 0.75, 50, 0, 0.01, false));
        Assert.Equal(0.75, raw.Sample(PresentationClock.UnityUnscaled, 0.75, 50, 0, 0, false));
        Assert.Equal(0.25, raw.Sample(PresentationClock.UnityUnscaled, 0.25, 50, 1, 1, true));
        Assert.Equal(0, scaled.Sample(PresentationClock.UnityScaled, 0.25, 50, -0.005, 1, false));
        Assert.Equal(12.5, phase.Sample(PresentationClock.Interpolated, 12.5, 60, 0, 0, false));
        Assert.Equal(1.25, phase.Sample(PresentationClock.Interpolated, 1.25, 60, 0, 0, false));
        raw = default;
        Assert.Equal(4, raw.Sample(PresentationClock.UnityUnscaled, 4, 60, 1, 1, false));
    }

    [Theory]
    [InlineData(50, 30)]
    [InlineData(50, 60)]
    [InlineData(50, 144)]
    [InlineData(60, 30)]
    [InlineData(60, 60)]
    [InlineData(60, 144)]
    public void OrderedGameplay(int rate, int fps)
    {
        var timeline = new TypedTimeline { Name = "mix", Duration = (uint)rate };
        var action = new TypedTrack { Type = typeof(TallyTrack) };
        action.Clips.Add(new TypedClip { Type = typeof(TallyClip), End = (uint)rate, Data = BitConverter.GetBytes(2) });
        timeline.Tracks.Add(action);
        var pose = new TypedTrack { Type = typeof(PoseTrack) };
        pose.Clips.Add(new TypedClip { Type = typeof(Pose), End = (uint)rate, Clock = PresentationClock.Interpolated });
        timeline.Tracks.Add(pose);
        var manifest = LibraryBake.Manifest(["mix"], [], (uint)rate);
        var bytes = LibraryBake.BakeTyped(timeline, manifest);
        var clock = PresentationTime.ClockAt(bytes, 1, 0);
        var kinds = LibraryBake.Kinds([typeof(TallyTrack).Assembly]);
        var part = new LibraryPart { Name = "mix", Tlb = bytes, Kinds = LibraryBake.KindPayload("mix", bytes, kinds) };
        using var world = new TimelineWorld(LibraryAssembler.Assemble([part], (uint)rate, LibrarySettings.Default));
        using var players = new PlaybackTable(1, 2);
        using var store = new KindStore(world, players);
        using var tolls = new Events<Toll>(64);
        var tallies = new Tally[1];
        players.Start(0, 1);
        var timer = new PresentationTime();
        var tick = 0;
        var heard = new List<int>();
        var sum = 0;
        for (int frame = 0; frame < fps; frame++)
        {
            var phase = frame * rate / (double)fps;
            while (tick <= (int)phase)
            {
                world.Tick(players);
                new TallySystem { Tallies = tallies, Tolls = tolls.Writer }.Run(world, players, true);
                foreach (var toll in tolls.Drain()) heard.Add(toll.Value.Amount);
                tick++;
            }
            Assert.Equal(phase, timer.Sample(clock, phase, (uint)rate, 0, 0, false));
        }
        while (tick < rate)
        {
            world.Tick(players);
            new TallySystem { Tallies = tallies, Tolls = tolls.Writer }.Run(world, players, true);
            foreach (var toll in tolls.Drain()) heard.Add(toll.Value.Amount);
            tick++;
        }
        for (var i = 0; i < rate; i++) sum += 2 * (3 + i * i);
        Assert.Equal(sum, tallies[0].Sum);
        Assert.Equal(Enumerable.Range(0, rate).Select(i => 2 * (5 + i)), heard);
    }

    [Fact]
    public void WarmSamplingAllocatesNothing()
    {
        var time = new PresentationTime();
        double sum = 0;
        for (int pass = 0; pass < 3; pass++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 10000; i++)
                sum += time.Sample(PresentationClock.UnityScaled, 0, 50, 0.01, 0, false);
            if (pass > 0) Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }
        Assert.True(sum > 0);
    }
}
