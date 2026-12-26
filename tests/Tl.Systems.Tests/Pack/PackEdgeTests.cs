using System.Runtime.InteropServices;
using System.Text;
using Tl.Gen.Tlb;
using Xunit;

namespace Tl.Systems.Tests.Edges;

public struct Rises
{
    public float Total;
}

public struct RiseClip
{
    public float Height;
}

[TimelineSystemMember(typeof(RiseSystem))]
public struct RiseTrack : ITlTrack<RiseClip>
{
    [Feeds(typeof(Rise))]
    public static float Lift(in TlFrame<RiseClip> f) => f.Clip.Height;
}

[TimelineKind]
public struct Rise
{
    public static void Combine(ref float total, in float next) => total += next;
    public static void Apply(in float total, ref Rises rises) => rises.Total = total;
}

[TimelineSystem]
public ref partial struct RiseSystem
{
    public Span<Rises> Rises;
}

public struct ShareClip
{
    public int Whole, By;
}

public struct Shares
{
    public float Total;
}

[TimelineSystemMember(typeof(ShareSystem))]
public struct ShareTrack : ITlTrack<ShareClip>
{
    [Feeds(typeof(Share))]
    public static float Divide(in TlFrame<ShareClip> f) => f.Clip.Whole / f.Clip.By;
}

[TimelineKind]
public struct Share
{
    public static void Combine(ref float total, in float next) => total += next;
    public static void Apply(in float total, ref Shares shares) => shares.Total += total;
}

[TimelineSystem]
public ref partial struct ShareSystem
{
    public Span<Shares> Shares;
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct Tight
{
    public byte Before;
    public int Sum;
    public byte A, B, C;
}

[StructLayout(LayoutKind.Explicit)]
public struct Shared
{
    [FieldOffset(0)] public float X;
    [FieldOffset(0)] public int Bits;
    [FieldOffset(4)] public float Seen;
}

public struct GrainClip
{
    public int Amount;
}

[TimelineSystemMember(typeof(GrainSystem))]
public struct GrainTrack : ITlTrack<GrainClip>
{
    [Feeds(typeof(Grain))]
    public static int Add(in TlFrame<GrainClip> f) => f.Clip.Amount + (f.Tick & 1);

    [Feeds(typeof(Mirror))]
    public static float Show(in TlFrame<GrainClip> f) => f.Clip.Amount * 0.3f + f.Tick;
}

[TimelineKind(Combine = KindCombine.Sum)]
public struct Grain
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Tight tight) => tight.Sum += total;
}

[TimelineKind]
public struct Mirror
{
    public static void Combine(ref float total, in float next) => total = next;
    public static void Apply(in float total, ref Shared shared)
    {
        shared.X = total;
        shared.Seen = shared.Bits;
    }
}

[TimelineSystem]
public ref partial struct GrainSystem
{
    public Span<Tight> Tight;
    public Span<Shared> Shared;
}

[StructLayout(LayoutKind.Explicit)]
public struct Twice
{
    [FieldOffset(0)] public int A;
    [FieldOffset(0)] public int B;
}

public struct TwiceClip
{
    public int A;
}

public struct TwiceTrack : ITlTrack<TwiceClip>
{
    [Feeds(typeof(Sum<Twice>))]
    public static Twice Add(in TlFrame<TwiceClip> f) => new Twice { A = f.Clip.A };
}

public struct Turns
{
    public int Applied, Idled, Declared;
}

public struct TurnClip
{
    public int V;
}

public static class Tally
{
    [ThreadStatic] static int _next;
    public static int Next() => ++_next;
    public static void Reset() => _next = 0;
}

[TimelineSystemMember(typeof(TurnSystem))]
public struct TurnTrack : ITlTrack<TurnClip>
{
    [Feeds(typeof(Resting))]
    public static int Last(in TlFrame<TurnClip> f) => f.Clip.V;

    [Feeds(typeof(Counted))]
    public static int Count(in TlFrame<TurnClip> f) => f.Clip.V;
}

[TimelineKind]
public struct Resting
{
    public static void Combine(ref int total, in int next) => total = next;
    public static void Apply(in int total, ref Turns turns) => turns.Applied = total;
    public static void Idle(ref Turns turns) => turns.Idled = Tally.Next();
}

[TimelineKind(Combine = KindCombine.Sum)]
public struct Counted
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Turns turns) => turns.Declared = total * 1000 + Tally.Next();
}

[TimelineSystem]
public ref partial struct TurnSystem
{
    public Span<Turns> Turns;
}

public sealed class PackEdgeTests
{
    const int Rows = 72;

    delegate void Systems(TimelineWorld world, PlaybackTable players);

    static byte[] Bytes<T>(T value) where T : unmanaged => MemoryMarshal.AsBytes(new ReadOnlySpan<T>(in value)).ToArray();

    internal static TypedTrack Track<T>(params (int From, int To, T Clip)[] clips) where T : unmanaged
    {
        var track = new TypedTrack { Type = typeof(TlNoSettings<T>) };
        foreach (var (from, to, clip) in clips) track.Clips.Add(new TypedClip { Type = typeof(T), Start = (uint)from, End = (uint)to, Data = Bytes(clip) });
        return track;
    }

    static TypedTimeline Loop(params TypedTrack[] tracks)
    {
        var timeline = new TypedTimeline { Duration = 20, Loops = true };
        timeline.Tracks.AddRange(tracks);
        return timeline;
    }

    internal static byte[] Bake(params TypedTimeline[] timelines)
    {
        for (var i = 0; i < timelines.Length; i++) timelines[i].Name = "t" + (i + 1);
        var kinds = LibraryBake.Kinds([typeof(PackEdgeTests).Assembly]);
        var manifest = LibraryBake.Manifest(timelines.Select(static t => t.Name!).ToList(), [], 60);
        var parts = new List<LibraryPart>();
        foreach (var timeline in timelines)
        {
            var tlb = LibraryBake.BakeTyped(timeline, manifest);
            parts.Add(new LibraryPart { Name = timeline.Name!, Tlb = tlb, Kinds = LibraryBake.KindPayload(timeline.Name!, tlb, kinds), Next = (ushort)LibraryAssembler.NextOf(tlb) });
        }
        return LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public unsafe void TickOfGivesTheTickOfTheFirstPlaybackOfATimeline(bool packs)
    {
        var library = Bake(Loop(Track((2, 9, new GrainClip { Amount = 1 }))), Loop(Track((0, 20, new GrainClip { Amount = 2 }))), Loop(Track((0, 20, new GrainClip { Amount = 3 }))));
        using var world = new TimelineWorld(library);
        using var players = new PlaybackTable(Rows, 4);
        using var kinds = new KindStore(world, players) { DenseEnabled = packs };
        for (var e = 0; e < Rows; e++)
        {
            players.Start(e, 1, (ushort)(e % 20));
            players.Start(e, 2, 3);
            players.Start(e, 1, 7);
        }
        Assert.Equal(-1, players.TickOf(0, 1));
        var packed = false;
        for (var step = 0; step < 50; step++)
        {
            if (step == 30) players.Stop(5, 2);
            world.Tick(players, step < 40);
            new GrainSystem { Tight = new Tight[Rows], Shared = new Shared[Rows] }.Run(world, players, step < 40);
            packed |= kinds.PackedEntities > 0;
            var on = step < 40 ? step : 79 - step;
            for (var e = 0; e < Rows; e++)
            {
                Assert.Equal((e % 20 + on) % 20, players.TickOf(e, 1));
                Assert.Equal(e == 5 && step >= 30 ? -1 : (3 + on) % 20, players.TickOf(e, 2));
                Assert.Equal(-1, players.TickOf(e, 3));
            }
        }
        Assert.Equal(packs, packed);
    }

    static string Play<T>(byte[] library, bool packs, Action<PlaybackTable> start, Func<T[], Systems> run) where T : unmanaged
    {
        using var world = new TimelineWorld(library);
        using var players = new PlaybackTable(Rows, 4);
        using var kinds = new KindStore(world, players) { DenseEnabled = packs };
        var column = new T[Rows];
        var systems = run(column);
        var text = new StringBuilder();
        Tally.Reset();
        start(players);
        for (var step = 0; step < 24; step++)
        {
            world.Tick(players);
            systems(world, players);
            for (var e = 0; e < Rows; e++) text.Append(step).Append(' ').Append(e).Append(' ').AppendLine(Convert.ToHexString(Bytes(column[e])));
        }
        Assert.Equal(packs, kinds.PackedEntities > 0);
        return text.ToString();
    }

    static void Same<T>(byte[] library, Action<PlaybackTable> start, Func<T[], Systems> run) where T : unmanaged
        => Assert.Equal(Play(library, false, start, run), Play(library, true, start, run));

    [Theory]
    [InlineData(65534)]
    [InlineData(65535)]
    public void MaximumLoopPacksAcrossTheSeam(int duration)
    {
        var loop = Loop(Track((0, 4, new RiseClip { Height = 2 }), (duration - 4, duration, new RiseClip { Height = 7 })));
        loop.Duration = (uint)duration;
        Same<Rises>(Bake(loop), players =>
        {
            for (var row = 0; row < Rows; row++) players.Start(row, 1, (ushort)(duration - 8));
        }, static rises => (world, players) => new RiseSystem { Rises = rises }.Run(world, players));
    }

    [Fact]
    public void PartsOfAFloatSumThatCancelAreStillAddedOneByOne()
    {
        var library = Bake(
            Loop(Track((0, 20, new RiseClip { Height = 1e8f })), Track((0, 20, new RiseClip { Height = -1e8f }))),
            Loop(Track((0, 20, new RiseClip { Height = 1.5f }))),
            Loop(Track((0, 20, new RiseClip { Height = 0.3f })), Track((0, 20, new RiseClip { Height = -0.2f })), Track((0, 20, new RiseClip { Height = 0.4f }))));
        Same<Rises>(library, static players =>
        {
            for (var e = 0; e < Rows; e++)
            {
                players.Start(e, 2);
                players.Start(e, e % 2 == 0 ? (ushort)1 : (ushort)3);
                if (e % 3 == 0) players.Start(e, 3);
            }
        }, static rises => (world, players) => new RiseSystem { Rises = rises }.Run(world, players));
    }

    [Fact]
    public void AClipThatThrowsWhileItsValuesAreTabledLeavesTheOtherClipsAsTheyAre()
    {
        var good = new ShareClip { Whole = 6, By = 2 };
        var library = Bake(Loop(Track((0, 20, good)), Track((0, 20, good))), Loop(Track((0, 20, new ShareClip { Whole = 1 }))));
        for (var round = 0; round < 20; round++)
        {
            using var world = new TimelineWorld(library);
            using var players = new PlaybackTable(Rows, 4);
            using var kinds = new KindStore(world, players);
            var shares = new Shares[Rows];
            for (var e = 0; e < Rows; e++) players.Start(e, 1, (ushort)(e % 20));
            for (var step = 1; step <= 24; step++)
            {
                world.Tick(players);
                new ShareSystem { Shares = shares }.Run(world, players);
                Assert.All(shares, share => Assert.Equal(6f * step, share.Total));
            }
        }
    }

    struct NoValues : IKindSpanValues<float>
    {
        public unsafe bool Evaluate(int feeder, LibraryStep* step, LibraryTimeline* timeline, ushort tick, bool backward, out float value) => throw new InvalidOperationException();
        public void Combine(ref float total, in float next) => throw new InvalidOperationException();
    }

    [Fact]
    public unsafe void AKindThatTheLibraryDoesNotKnowLeavesNoRuleForTheNextOne()
    {
        var build = new KindBuild { Exact = true };
        var none = default(NoValues);
        build.Add<float, NoValues>(-1, 0, null, ref none);
        Assert.False(build.Exact);
        Assert.Equal(0ul, build.Kinds);
    }

    static byte[] Grains() => Bake(Loop(Track((0, 14, new GrainClip { Amount = 1 }))), Loop(Track((3, 20, new GrainClip { Amount = 5 }))));

    static void Pair(PlaybackTable players)
    {
        for (var e = 0; e < Rows; e++) players.Start(e, (ushort)(1 + (e & 1)), (ushort)(e % 9));
    }

    [Fact]
    public void AColumnThatIsPackedByTheByteKeepsItsNeighbours()
        => Same<Tight>(Grains(), Pair, static tight => (world, players) => new GrainSystem { Tight = tight, Shared = new Shared[Rows] }.Run(world, players));

    [Fact]
    public void AColumnWhoseFieldsShareBytesIsReadAfterEachWrite()
        => Same<Shared>(Grains(), Pair, static shared => (world, players) => new GrainSystem { Tight = new Tight[Rows], Shared = shared }.Run(world, players));

    [Fact]
    public void ASumWhoseFieldsShareBytesAddsThemInTurn()
        => Same<Twice>(Bake(Loop(Track((0, 14, new TwiceClip { A = 1 }))), Loop(Track((3, 20, new TwiceClip { A = 5 })))), static players =>
        {
            Pair(players);
            Pair(players);
        }, static twice => (world, players) => new Tl.Generated.TlAuto_Tl_Systems_Tests { Twice = twice }.Run(world, players));

    [Fact]
    public void AnApplyOrAnIdleThatCountsRunsInEntityOrder()
        => Same<Turns>(Bake(Loop(Track((0, 14, new TurnClip { V = 1 }))), Loop(Track((3, 20, new TurnClip { V = 5 })))), static players =>
        {
            for (var e = 0; e < Rows; e += 3) players.Start(e, (ushort)(1 + (e & 1)), (ushort)(e % 9));
        }, static turns => (world, players) => new TurnSystem { Turns = turns }.Run(world, players));

    [Fact]
    public void WorkersMayStepPlaybacksWhileOthersTakeTheirFirstSpeed()
    {
        const int rows = 60000;
        var library = Grains();
        using var workers = new TlWorkers(4);
        for (var round = 0; round < 6; round++)
        {
            var columns = new Tight[2][];
            for (var arm = 0; arm < 2; arm++)
            {
                using var world = new TimelineWorld(library);
                using var players = new PlaybackTable(rows, 1);
                using var kinds = new KindStore(world, players);
                var tight = columns[arm] = new Tight[rows];
                var shared = new Shared[rows];
                for (var e = 0; e < rows; e++) players.Start(e, 1);
                for (var step = 0; step < 5; step++)
                {
                    for (var e = 0; step == 3 && e < rows / 2; e++) players.SetSpeed(e, 1, 40);
                    for (var e = rows / 2; e < rows; e++) players.Seek(e, 1, (ushort)(step % 3));
                    var system = new GrainSystem { Tight = tight, Shared = shared };
                    if (arm == 0) world.Tick(players, true, workers); else world.Tick(players);
                    if (arm == 0) system.Run(world, players, true, workers); else system.Run(world, players);
                }
                Assert.True(kinds.PackedEntities > 0);
            }
            Assert.True(MemoryMarshal.AsBytes<Tight>(columns[0]).SequenceEqual(MemoryMarshal.AsBytes<Tight>(columns[1])));
        }
    }
}
