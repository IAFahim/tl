using Tl.TestSupport;
using Xunit;

namespace Tl.Core.Tests;

public sealed unsafe class RequestTrimTests
{
    struct Clip { public int Value; }
    struct Track : IBlend<Clip>
    {
        public void Blend(in Clip first, in Clip second, float factor, out Clip result) => result = first;
    }

    [Fact]
    public void ARequestHeavyWorldKeepsItsQueueAndAQuietStepReleasesIt()
    {
        var tlb = new DomainBaker().Track<Track, Clip>(default).Clip(0, 0, 64, new Clip { Value = 1 }).Looping().Bake();
        using var world = new TimelineWorld(LibraryAssembler.Assemble([new LibraryPart { Name = "Run", Tlb = tlb }], 60, LibrarySettings.Default));
        using var players = new PlaybackTable(8192);
        for (var step = 0; step < 3; step++)
        {
            for (var e = 0; e < 8192; e++) players.Start(e, 1);
            world.ApplyRequests(players);
            Assert.True(RequestQueue.CapacityOf(players.Pending) >= 8192);
        }
        world.ApplyRequests(players);
        Assert.Equal(0, RequestQueue.CapacityOf(players.Pending));
        Assert.True(players.IsPlaying(8191, 1));
    }

    [Fact]
    public void ABurstOfStartsReleasesItsQueueOnceTheStepsBecomeLight()
    {
        var tlb = new DomainBaker().Track<Track, Clip>(default).Clip(0, 0, 64, new Clip { Value = 1 }).Looping().Bake();
        using var world = new TimelineWorld(LibraryAssembler.Assemble([new LibraryPart { Name = "Run", Tlb = tlb }], 60, LibrarySettings.Default));
        using var players = new PlaybackTable(8192);
        for (var e = 0; e < 8192; e++) players.Start(e, 1);
        world.ApplyRequests(players);
        Assert.True(RequestQueue.CapacityOf(players.Pending) >= 8192);
        for (var step = 0; step < 3; step++)
        {
            for (var e = 0; e < 600; e++) players.Start(e, 1);
            world.ApplyRequests(players);
            Assert.True(RequestQueue.CapacityOf(players.Pending) < 8192);
        }
        Assert.True(players.IsPlaying(8191, 1));
    }

    [Theory]
    [InlineData(19)]
    [InlineData(20)]
    [InlineData(21)]
    public void MixedRequestBurstsAndRewindsMatchAnIndependentlyOrderedWorld(int count)
    {
        var stack = new DomainBaker().Track<Track, Clip>(default).Clip(0, 0, 64, new Clip { Value = 1 }).Looping().Bake();
        var channel = (byte[])stack.Clone();
        LibraryLayout.Put(channel, LibraryLayout.TlbChannelAt, 1);
        using var world = new TimelineWorld(LibraryAssembler.Assemble([new() { Name = "A", Tlb = stack }, new() { Name = "B", Tlb = channel }], 60, LibrarySettings.Default));
        using var actual = new PlaybackTable(4, 1, 0);
        using var oracle = new PlaybackTable(4, 1, 0);
        using var checkpoint = new PlaybackImage();
        foreach (var p in new[] { actual, oracle })
        {
            for (var e = 0; e < 4; e++)
            {
                p.Start(e, 1, 1, 41);
                p.Start(e, 2, 2, 42);
            }
            world.ApplyRequests(p);
        }
        (int E, int S, RequestOp Op, ushort T, ushort At, uint Key)[] actions = [
            (3, 1, RequestOp.Start, 1, 3, 43), (0, 1, RequestOp.StopInstance, 0, 0, 41),
            (2, 0, RequestOp.PauseChannel, 1, 0, 0), (0, 0, RequestOp.Reset, 0, 0, 0),
            (3, 0, RequestOp.Seek, 1, 5, 0), (1, 0, RequestOp.StopChannel, 1, 0, 0),
            (0, 0, RequestOp.Start, 1, 4, 41), (2, 0, RequestOp.ReverseChannel, 1, 1, 0),
            (1, 0, RequestOp.Start, 2, 12, 52), (3, 0, RequestOp.Speed, 1, 32, 0),
            (2, 0, RequestOp.SeekChannel, 1, 8, 0), (0, 1, RequestOp.Start, 1, 6, 49),
            (1, 0, RequestOp.Pause, 2, 0, 0), (3, 0, RequestOp.Reverse, 1, 1, 0),
            (2, 0, RequestOp.SpeedChannel, 1, 24, 0), (1, 0, RequestOp.Resume, 2, 0, 0),
            (3, 2, RequestOp.Stop, 2, 0, 0), (2, 0, RequestOp.ResumeChannel, 1, 0, 0),
            (1, 1, RequestOp.StopAll, 0, 0, 0), (3, 2, RequestOp.Start, 2, 7, 55),
            (2, 0, RequestOp.StopInstance, 0, 0, 42)];
        void Enqueue(PlaybackTable p, bool ordered)
        {
            var batch = actions.Take(count);
            if (ordered) batch = batch.OrderBy(x => x.E).ThenBy(x => x.S);
            foreach (var x in batch) RequestQueue.Add(p.Pending, x.E, x.S, x.T, x.At, x.Op, x.Key);
        }
        ulong[] Replay(PlaybackTable p)
        {
            var trace = new ulong[6];
            for (var step = 0; step < trace.Length; step++)
            {
                if (step == 2) { p.StopInstance(3, 43); p.Reset(2); p.Start(2, 2, 11, 77); }
                if (step == 4) { p.StopInstance(2, 77); p.Start(3, 1, 9, 99); }
                world.ApplyRequests(p);
                world.Advance(p, (step & 1) == 0);
                var hash = TlStateHash.Begin();
                var view = p.View;
                for (var e = 0; e < 4; e++) { hash.Slots(in view, p, e); hash.Int(p.IsSpilled(e) ? 1 : 0); }
                hash.Lane(p.PlayingBits[0]);
                trace[step] = hash.Value;
                if (step == 0) Assert.Contains(49u, Enumerable.Range(0, p.SlotCountOf(0)).Select(s => p.InstanceKeyOf(0, s)));
            }
            return trace;
        }
        Enqueue(oracle, true);
        Enqueue(actual, false);
        actual.Save(checkpoint);
        var expected = Replay(oracle);
        Assert.Equal(expected, Replay(actual));
        for (var pass = 0; pass < 2; pass++) { actual.Restore(checkpoint); Assert.Equal(expected, Replay(actual)); }
    }
}
