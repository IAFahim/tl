using Tl.Gen.Tlb;
using Xunit;

namespace Tl.Systems.Tests;

public sealed unsafe class SetterFeedbackTests
{
    const string Source = """
        using Tl;
        namespace FeedbackFixture;

        [TlState] public partial struct Near { public int Value; }
        [TlClip("Feedback/Near")] public struct NearClip { public int Seed; }

        public struct NearTrack : ITlTrack<NearClip>
        {
            [Feeds(typeof(While<Near>))]
            public static Near Follow(in TlFrame<NearClip> frame, in Near near)
                => new() { Value = System.Math.Abs(frame.Tick - near.Value) <= 1 ? frame.Tick : near.Value };
        }
        """;

    const string Host = """
        using System;
        using Tl;

        public static class NearHost
        {
            public static (Action, Func<int>) Bind(TimelineWorld world, PlaybackTable players)
            {
                var rows = players.EntityCapacity;
                @DECL@
                return (() => new /*AUTO*/ { /*INIT*/ }.Run(world, players, true), () => a0[0].Value);
            }
        }
        """;

    [Fact]
    public void AFeedThatReadsWhatItSetsSeesEveryTickOfAFastStep()
    {
        var domain = TestDomain.Build("FeedbackFixture", Source, "FeedbackFixture", Host);
        var timeline = new TypedTimeline { Name = "near", Duration = 8 };
        timeline.Tracks.Add(TestDomain.Track(domain.Domain.GetType("FeedbackFixture.NearClip", true)!, (0, 8, TestDomain.Pack(0))));
        var library = TestDomain.Library([timeline], domain.Domain);
        var bind = domain.Host.GetType("NearHost", true)!.GetMethod("Bind")!;
        int After(int steps, ushort speed)
        {
            using var world = new TimelineWorld(library);
            using var players = new PlaybackTable(1);
            using var kinds = new KindStore(world, players) { DenseEnabled = false };
            var (run, value) = ((Action, Func<int>))bind.Invoke(null, [world, players])!;
            players.Start(0, 1);
            world.Tick(players);
            run();
            players.SetSpeed(0, 1, speed);
            for (var i = 0; i < steps; i++)
            {
                world.Tick(players);
                run();
            }
            Assert.Equal(speed == 16 ? 0 : 2, kinds.SamplesOf(0));
            Assert.Equal(2, players.TickOf(0, 1));
            return value();
        }
        Assert.Equal(2, After(2, 16));
        Assert.Equal(2, After(1, 32));
    }
}
