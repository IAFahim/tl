using Tl.Gen.Tlb;
using Xunit;

namespace Tl.Systems.Tests;

public sealed class MixedRateSettersTests
{
    const ushort Fast = 1, Slow = 2;
    const int Rows = 130;

    static TypedTrack Light(uint start, uint end, int bits)
    {
        var track = new TypedTrack { Type = typeof(TlNoSettings<LitClip>), Data = new byte[1] };
        track.Clips.Add(new TypedClip { Type = typeof(LitClip), Start = start, End = end, Data = BitConverter.GetBytes(bits) });
        return track;
    }

    static byte[] Bake(bool changing)
    {
        var manifest = LibraryBake.Manifest(["fast", "slow"], [], 60);
        var kinds = LibraryBake.Kinds([typeof(LitTrack).Assembly]);
        var fast = new TypedTimeline { Name = "fast", Duration = 24, Tracks = { Light(0, 24, 1) } };
        var slow = new TypedTimeline { Name = "slow", Duration = 24, Tracks = { Light(0, changing ? 2u : 24u, 2) } };
        if (changing) slow.Tracks.Add(Light(2, 3, 4));
        slow.Markers.Add(new TypedMarker { Type = typeof(TallyMark), Tick = 2, Data = BitConverter.GetBytes(7) });
        var parts = new[] { fast, slow }.Select(line =>
        {
            var tlb = LibraryBake.BakeTyped(line, manifest);
            return new LibraryPart { Name = line.Name!, Tlb = tlb, Kinds = LibraryBake.KindPayload(line.Name!, tlb, kinds) };
        }).ToArray();
        return LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
    }

    sealed class Game : IDisposable
    {
        readonly TimelineWorld world;
        readonly KindStore kinds;
        readonly Lit[] lights = new Lit[Rows];
        readonly Glare[] glares = new Glare[Rows];
        readonly Tally[] tallies = new Tally[Rows];
        readonly Events<Toll> tolls = new(64);
        public readonly PlaybackTable Players = new(Rows, 2);

        public Game(bool dense, bool changing)
        {
            world = new TimelineWorld(Bake(changing));
            kinds = new KindStore(world, Players) { DenseEnabled = dense };
            for (var row = 0; row < Rows; row++)
            {
                Players.Start(row, Fast);
                Players.Start(row, Slow);
            }
            Step();
        }

        public int Marks => tallies[0].Marks;
        public bool Packed => kinds.IsPacking(kinds.IndexOf("Tl.Derived.While_Tl_Systems_Tests_Lit"));
        public int LightAt(int row) => lights[row].Amount;
        public void Write(int row, int value) => lights[row].Amount = value;

        public void Step(bool forward = true)
        {
            world.Tick(Players, forward);
            new TallySystem { Tallies = tallies, Tolls = tolls.Writer }.Run(world, Players, forward);
            new LitSystem { Lits = lights, Glares = glares }.Run(world, Players, forward);
        }

        public void Dispose()
        {
            tolls.Dispose();
            kinds.Dispose();
            Players.Dispose();
            world.Dispose();
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MixedRateSettersKeepBothBitsForwardAndBackward(bool dense)
    {
        using var game = new Game(dense, changing: false);
        Assert.Equal(3, game.LightAt(0));
        game.Players.SetSpeed(0, Slow, 8);
        var forwardBits = new int[12];
        var backBits = new int[11];
        var packed = false;
        for (var i = 0; i < forwardBits.Length; i++)
        {
            game.Step();
            packed |= game.Packed;
            forwardBits[i] = game.LightAt(0);
            Assert.Equal(3, game.LightAt(1));
        }
        Assert.Equal(7, game.Marks);
        for (var i = 0; i < backBits.Length; i++)
        {
            game.Step(forward: false);
            packed |= game.Packed;
            backBits[i] = game.LightAt(0);
            Assert.Equal(3, game.LightAt(1));
        }
        Assert.Equal(0, game.Marks);
        Assert.Equal(Enumerable.Repeat(3, 12), forwardBits);
        Assert.Equal(Enumerable.Repeat(3, 11), backBits);
        Assert.Equal(dense, packed);
    }

    [Theory]
    [InlineData(false, 24, 16, false)]
    [InlineData(true, 24, 16, false)]
    [InlineData(false, 40, 24, false)]
    [InlineData(true, 40, 24, false)]
    [InlineData(false, 24, 24, true)]
    [InlineData(true, 24, 24, true)]
    [InlineData(false, 4, 4, true)]
    [InlineData(true, 8, 8, true)]
    [InlineData(true, 12, 12, true)]
    public void MixedRateSettersKeepBothBitsAcrossSubsteps(bool dense, ushort fastRate, ushort slowRate, bool stagger)
    {
        using var game = new Game(dense, changing: false);
        game.Players.SetSpeed(0, Fast, fastRate);
        if (stagger) game.Step();
        game.Players.SetSpeed(0, Slow, slowRate);
        for (var i = 0; i < 8; i++)
        {
            game.Step();
            Assert.Equal(3, game.LightAt(0));
        }
        for (var i = 0; i < 7; i++)
        {
            game.Step(forward: false);
            Assert.Equal(3, game.LightAt(0));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MixedRateSettersUseTheCurrentSpanAcrossPauseAndRateChanges(bool dense)
    {
        using var game = new Game(dense, changing: true);
        void Check(int tick, int bits, int marks)
            => Assert.Equal((tick, bits, marks), (game.Players.TickOf(0, Slow), game.LightAt(0), game.Marks));

        game.Players.SetSpeed(0, Slow, 8);
        game.Step();
        Check(0, 3, 0);
        game.Step();
        Check(1, 3, 0);
        game.Players.Pause(0, Fast);
        game.Players.Pause(0, Slow);
        var beforePause = game.Players.TickOf(0, Fast);
        game.Step();
        Check(1, 3, 0);
        game.Step();
        Check(1, 3, 0);
        Assert.Equal(beforePause, game.Players.TickOf(0, Fast));
        game.Players.Resume(0, Fast);
        game.Players.Resume(0, Slow);
        game.Players.SetSpeed(0, Slow, 16);
        game.Step();
        Check(2, 5, 7);
        game.Players.SetSpeed(0, Slow, 8);
        game.Step();
        Check(2, 5, 7);
        game.Step();
        Check(3, 1, 7);
        game.Step();
        Check(3, 1, 7);
    }

    [Theory]
    [InlineData(false, 1)]
    [InlineData(false, 2)]
    [InlineData(true, 1)]
    [InlineData(true, 2)]
    public void TwoInstancesOfOneTimelineAtHalfSpeedBothKeepTheirBits(bool dense, int slotsPerEntity)
    {
        var line = new TypedTimeline { Name = "pair", Duration = 96, Tracks = { Light(0, 32, 1), Light(32, 64, 2), Light(64, 96, 4) } };
        var tlb = LibraryBake.BakeTyped(line, LibraryBake.Manifest(["pair"], [], 60));
        var part = new LibraryPart { Name = "pair", Tlb = tlb, Kinds = LibraryBake.KindPayload("pair", tlb, LibraryBake.Kinds([typeof(LitTrack).Assembly])) };
        using var world = new TimelineWorld(LibraryAssembler.Assemble([part], 60, LibrarySettings.Default));
        using var players = new PlaybackTable(Rows, slotsPerEntity);
        using var kinds = new KindStore(world, players) { DenseEnabled = dense };
        var lights = new Lit[Rows];
        var glares = new Glare[Rows];
        var pair = world.Find("pair");

        void Play(bool forward = true)
        {
            world.Tick(players, forward);
            new LitSystem { Lits = lights, Glares = glares }.Run(world, players, forward);
        }

        void Check(int bits, bool forward = true)
        {
            Play(forward);
            for (var row = 0; row < Rows; row++) Assert.Equal(bits, lights[row].Amount);
        }

        for (var row = 0; row < Rows; row++) players.Start(row, pair, 4, 101);
        for (var row = 0; row < Rows; row++) players.SetSpeed(row, pair, 8);
        Play();
        Play();
        Check(1);
        for (var row = 0; row < Rows; row++) players.Start(row, pair, 36, 202);
        for (var row = 0; row < Rows; row++) players.SetSpeed(row, pair, 8);
        Play();
        Play();
        for (var i = 0; i < 8; i++) Check(3);
        for (var i = 0; i < 7; i++) Check(3, forward: false);
        for (var row = 0; row < Rows; row++) players.StopInstance(row, 202);
        for (var row = 0; row < Rows; row++) players.Start(row, pair, 68, 202);
        for (var row = 0; row < Rows; row++) players.SetSpeed(row, pair, 8);
        Play();
        Play();
        for (var i = 0; i < 8; i++) Check(5);
    }

    [Theory]
    [InlineData(false, 24u, 1u, false, "3 2 2 2 2 2 2")]
    [InlineData(true, 24u, 1u, false, "3 2 2 2 2 2 2")]
    [InlineData(false, 24u, 2u, false, "3 3 2 2 2 2 2")]
    [InlineData(true, 24u, 2u, false, "3 3 2 2 2 2 2")]
    [InlineData(false, 24u, 24u, false, "3 3 3 3 3 3 3")]
    [InlineData(false, 2u, 1u, true, "3 2 2 2 2 2 2")]
    [InlineData(false, 2u, 2u, false, "3 3 2 2 2 2 2")]
    [InlineData(true, 2u, 2u, false, "3 3 2 2 2 2 2")]
    [InlineData(false, 1u, 1u, false, "3 2 2 2 2 2 2")]
    [InlineData(true, 1u, 1u, false, "3 2 2 2 2 2 2")]
    [InlineData(false, 1u, 1u, true, "3 2 2 2 2 2 2")]
    [InlineData(true, 1u, 1u, true, "3 2 2 2 2 2 2")]
    [InlineData(false, 9u, 9u, false, "3 3 2 2 2 2 2", 8, 1)]
    [InlineData(true, 9u, 9u, false, "3 3 2 2 2 2 2", 8, 1)]
    public void ASetterWhoseClipEndedLeavesWhileTheOtherPlaybackStands(bool dense, uint duration, uint end, bool hold, string expected, int seek = 0, ushort speed = 8)
    {
        var first = new TypedTimeline { Name = "first", Duration = duration, Tracks = { Light(0, end, 1) }, Hold = hold };
        var second = new TypedTimeline { Name = "second", Duration = 24, Tracks = { Light(0, 24, 2) } };
        var manifest = LibraryBake.Manifest(["first", "second"], [], 60);
        var kinds = LibraryBake.Kinds([typeof(LitTrack).Assembly]);
        var parts = new[] { first, second }.Select(line =>
        {
            var tlb = LibraryBake.BakeTyped(line, manifest);
            return new LibraryPart { Name = line.Name!, Tlb = tlb, Kinds = LibraryBake.KindPayload(line.Name!, tlb, kinds) };
        }).ToArray();
        using var world = new TimelineWorld(LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default));
        using var players = new PlaybackTable(Rows, 2);
        using var store = new KindStore(world, players) { DenseEnabled = dense };
        var lights = new Lit[Rows];
        var glares = new Glare[Rows];
        for (var row = 0; row < Rows; row++)
        {
            players.Start(row, world.Find("first"));
            players.Start(row, world.Find("second"));
        }
        var seen = new List<int>();
        void Play(bool forward = true)
        {
            world.Tick(players, forward);
            new LitSystem { Lits = lights, Glares = glares }.Run(world, players, forward);
            seen.Add(lights[0].Amount);
        }
        Play();
        for (var row = 0; row < Rows; row++)
        {
            players.SetSpeed(row, world.Find("second"), speed);
            if (seek != 0) players.Seek(row, world.Find("first"), (ushort)seek);
        }
        for (var i = 0; i < 6; i++) Play();
        Assert.Equal(expected, string.Join(" ", seen));
        if (duration < second.Duration) return;
        var forward = seen.ToArray();
        seen.Clear();
        for (var i = 0; i < 6; i++) Play(false);
        Assert.Equal(forward.Reverse().Skip(1), seen);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void APlaybackThatEndsMidStepLeavesTheNextOnesValueInPlace(bool dense)
    {
        var manifest = LibraryBake.Manifest(["first", "second"], [], 60);
        var kinds = LibraryBake.Kinds([typeof(LitTrack).Assembly]);
        var parts = new[] { new TypedTimeline { Name = "first", Duration = 2, Tracks = { Light(0, 2, 1) } }, new TypedTimeline { Name = "second", Duration = 24, Tracks = { Light(0, 2, 2), Light(2, 24, 4) } } }.Select(line =>
        {
            var tlb = LibraryBake.BakeTyped(line, manifest);
            return new LibraryPart { Name = line.Name!, Tlb = tlb, Kinds = LibraryBake.KindPayload(line.Name!, tlb, kinds) };
        }).ToArray();
        using var world = new TimelineWorld(LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default));
        using var players = new PlaybackTable(Rows, 2);
        using var store = new KindStore(world, players) { DenseEnabled = dense };
        var lights = new Lit[Rows];
        var glares = new Glare[Rows];
        var seen = new List<int>();
        for (var row = 0; row < Rows; row++)
            for (ushort line = 1; line < 3; line++)
            {
                players.Start(row, line);
                players.SetSpeed(row, line, 24);
            }
        for (var i = 0; i < 5; i++)
        {
            world.Tick(players, true);
            new LitSystem { Lits = lights, Glares = glares }.Run(world, players, true);
            Assert.All(lights, lit => Assert.Equal(lights[0].Amount, lit.Amount));
            seen.Add(lights[0].Amount);
        }
        Assert.Equal([3, 4, 4, 4, 4], seen);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASetterStaysOnBetweenItsStepsAfterASeek(bool dense)
    {
        using var game = new Game(dense, changing: false);
        game.Players.SetSpeed(0, Slow, 8);
        game.Players.Seek(0, Slow, 5);
        game.Step();
        for (var i = 0; i < 8; i++)
        {
            game.Step();
            Assert.Equal(3, game.LightAt(0));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AStoppedSetterLeavesWhileTheOtherPlaybackStands(bool dense)
    {
        using var game = new Game(dense, changing: false);
        game.Players.SetSpeed(0, Slow, 1);
        game.Step();
        Assert.Equal(3, game.LightAt(0));
        game.Players.Stop(0, Fast);
        for (var i = 0; i < 20; i++)
        {
            game.Step();
            Assert.Equal(2, game.LightAt(0));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASeekShowsTheClipItLandsOnAndNotTheOneItLeft(bool dense)
    {
        using var game = new Game(dense, changing: true);
        game.Players.SetSpeed(0, Slow, 8);
        game.Step();
        Assert.Equal(3, game.LightAt(0));
        game.Players.Seek(0, Slow, 2);
        game.Step();
        var seen = new List<int>();
        for (var i = 0; i < 4; i++)
        {
            game.Step();
            seen.Add(game.LightAt(0));
        }
        Assert.Equal([5, 5, 1, 1], seen);
    }

    [Theory]
    [InlineData(false, 8, 16)]
    [InlineData(false, 16, 8)]
    [InlineData(false, 40, 8)]
    [InlineData(true, 8, 16)]
    [InlineData(true, 16, 8)]
    [InlineData(true, 40, 8)]
    public void TheLaterSlotWinsAtAnyMixOfSpeeds(bool dense, ushort firstSpeed, ushort secondSpeed)
    {
        static TypedTimeline Line(string name, int color)
        {
            var track = new TypedTrack { Type = typeof(TlNoSettings<PaintClip>), Data = new byte[1] };
            track.Clips.Add(new TypedClip { Type = typeof(PaintClip), Start = 0, End = 90, Data = BitConverter.GetBytes(color) });
            return new TypedTimeline { Name = name, Duration = 90, Tracks = { track } };
        }

        var manifest = LibraryBake.Manifest(["blue", "red"], [], 60);
        var kinds = LibraryBake.Kinds([typeof(PaintTrack).Assembly]);
        var parts = new[] { Line("blue", 2), Line("red", 1) }.Select(line =>
        {
            var tlb = LibraryBake.BakeTyped(line, manifest);
            return new LibraryPart { Name = line.Name!, Tlb = tlb, Kinds = LibraryBake.KindPayload(line.Name!, tlb, kinds) };
        }).ToArray();
        using var world = new TimelineWorld(LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default));
        using var players = new PlaybackTable(Rows, 2);
        using var store = new KindStore(world, players) { DenseEnabled = dense };
        var paints = new Paint[Rows];
        for (var row = 0; row < Rows; row++)
        {
            var first = world.Find(row % 2 == 0 ? "red" : "blue");
            var second = world.Find(row % 2 == 0 ? "blue" : "red");
            players.Start(row, first);
            players.Start(row, second);
            players.SetSpeed(row, first, firstSpeed);
            players.SetSpeed(row, second, secondSpeed);
        }
        for (var i = 0; i < 24; i++)
        {
            world.Tick(players, true);
            new PaintSystem { Paints = paints }.Run(world, players, true);
            for (var row = 0; i > 1 && row < Rows; row++) Assert.Equal(row % 2 == 0 ? 2 : 1, paints[row].Color);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PackedTerminalSampleRestoresStandingPaint(bool dense) => CheckPackedTerminalPaint(dense, true);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MultiplePaintSamplesFromOneSlotRemainPackable(bool dense) => CheckPackedTerminalPaint(dense, false);

    static unsafe void CheckPackedTerminalPaint(bool dense, bool sharedSetter)
    {
        static TypedTimeline Line<T>(string name, uint duration, byte[] data, string? next = null, bool loops = false)
            where T : unmanaged
        {
            var track = new TypedTrack { Type = typeof(TlNoSettings<T>), Data = new byte[1] };
            track.Clips.Add(new TypedClip { Type = typeof(T), Start = 0, End = duration, Data = data });
            return new TypedTimeline { Name = name, Duration = duration, Next = next, Loops = loops, Tracks = { track } };
        }

        var lines = new[]
        {
            sharedSetter
                ? Line<PaintClip>("aStanding", 64, BitConverter.GetBytes(2), loops: true)
                : Line<Edges.RiseClip>("aStanding", 64, BitConverter.GetBytes(2f), loops: true),
            Line<Edges.RiseClip>("bFirst", 12, BitConverter.GetBytes(3f), "cPaint"),
            Line<PaintClip>("cPaint", 1, BitConverter.GetBytes(9), "dLast"),
            sharedSetter
                ? Line<Edges.RiseClip>("dLast", 1, BitConverter.GetBytes(5f))
                : Line<PaintClip>("dLast", 1, BitConverter.GetBytes(5)),
        };
        var manifest = LibraryBake.Manifest(lines.Select(line => line.Name!).ToList(), [], 60);
        var kinds = LibraryBake.Kinds([typeof(PaintTrack).Assembly]);
        var parts = lines.Select(line =>
        {
            var tlb = LibraryBake.BakeTyped(line, manifest);
            return new LibraryPart { Name = line.Name!, Tlb = tlb, Kinds = LibraryBake.KindPayload(line.Name!, tlb, kinds), Next = (ushort)LibraryAssembler.NextOf(tlb) };
        }).ToArray();
        using var world = new TimelineWorld(LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default));
        using var players = new PlaybackTable(Rows, 2) { KeepHandovers = false };
        using var store = new KindStore(world, players) { DenseEnabled = dense };
        (store.Blocks.FewRows, store.Blocks.CrowdRows) = (16, 64);
        var paints = new Paint[Rows];
        var rises = new Edges.Rises[Rows];
        var standing = world.Find("aStanding");
        var first = world.Find("bFirst");
        var paint = world.Find("cPaint");
        var last = world.Find("dLast");
        var paintKind = store.IndexOf("Tl.Systems.Tests.Painting");
        Assert.InRange(paintKind, 0, 63);

        void Run()
        {
            new PaintSystem { Paints = paints }.Run(world, players);
            new Edges.RiseSystem { Rises = rises }.Run(world, players);
        }

        void CheckPacking(bool sampled)
        {
            if (sampled && sharedSetter && dense && store.PackedEntities == 0)
            {
                Assert.False(store.IsPacking(paintKind));
                return;
            }
            Assert.Equal(dense ? 128 : 0, store.PackedEntities);
            Assert.Equal(dense, store.IsPacking(paintKind));
            if (!dense) return;
            var packed = store.PackedOf(paintKind);
            Assert.Equal(ulong.MaxValue, packed[0]);
            Assert.Equal(ulong.MaxValue, packed[1]);
            Assert.Equal(0ul, packed[2]);
            if (!sampled) return;
            Assert.True(store.Deepens);
            Assert.Equal(ulong.MaxValue, store.DeepRows(0));
            Assert.Equal(ulong.MaxValue, store.DeepRows(1));
            Assert.Equal(0ul, store.DeepRows(2));
        }

        for (var row = 0; row < Rows; row++)
        {
            players.Start(row, standing);
            players.Start(row, first);
        }
        for (var step = 0; step < 11; step++)
        {
            world.Tick(players);
            Run();
        }
        CheckPacking(false);
        Assert.All(paints, p => Assert.Equal(sharedSetter ? 2 : 0, p.Color));
        Assert.All(rises, r => Assert.Equal(sharedSetter ? 3f : 5f, r.Total));
        for (var row = 0; row < Rows; row++)
        {
            players.SetSpeed(row, standing, 4);
            players.SetSpeed(row, first, 64);
        }
        world.Tick(players);
        CheckPacking(true);
        Assert.True(store.HasSamples);
        var view = players.SystemView;
        for (var row = 0; row < Rows; row++)
        {
            Assert.Equal(2, view.SlotCountOf(row));
            var slots = view.RunOf(row);
            Assert.Equal((standing, (ushort)10, (byte)4, (byte)4), (slots[0].Timeline, slots[0].Tick, slots[0].Rate, slots[0].Phase));
            Assert.Equal((ushort)0, slots[1].Timeline);
            Assert.Equal(4, store.SamplesOf(row));
            var samples = store.CrossingsOf(row);
            var expected = new (ushort Timeline, ushort Tick)[] { (first, 11), (paint, 0), (last, 0), (0, 0) };
            for (var substep = 0; substep < expected.Length; substep++)
            {
                Assert.Equal((1, substep), ((int)samples[substep].Slot, (int)samples[substep].Substep));
                var playback = samples[substep].AsPlayback();
                Assert.Equal(expected[substep], (playback.Timeline, playback.Tick));
            }
        }
        Run();
        CheckPacking(true);
        Assert.All(rises, r => Assert.Equal(sharedSetter ? 5f : 3f, r.Total));
        var color = sharedSetter ? 2 : 5;
        for (var row = 0; row < Rows; row++)
            Assert.True(paints[row].Color == color, $"row {row}: paint {color}, actual {paints[row].Color}");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AHeldSetterDoesNotOverwriteARowWhereNothingMoved(bool dense)
    {
        using var game = new Game(dense, changing: false);
        for (var row = 0; row < Rows; row++)
        {
            game.Players.SetSpeed(row, Fast, 8);
            game.Players.SetSpeed(row, Slow, 8);
        }
        game.Step();
        var moved = 0;
        var still = 0;
        for (var i = 0; i < 8; i++)
        {
            var tick = game.Players.TickOf(0, Slow);
            game.Write(0, 99);
            game.Step();
            if (game.Players.TickOf(0, Slow) == tick) { still++; Assert.Equal(99, game.LightAt(0)); }
            else { moved++; Assert.Equal(3, game.LightAt(0)); }
        }
        Assert.Equal((4, 4), (moved, still));
    }
}

[TlState]
public partial struct Paint { public int Color; }

[TlKind(Sets = true)]
public struct Painting
{
    public static void Combine(ref int total, in int next) => total = next;
    public static void Apply(in int color, ref Paint paint) => paint.Color = color;
}

[TlClip("Turn/Paint")]
public struct PaintClip { public int Color; }

[TimelineSystemMember(typeof(PaintSystem))]
public struct PaintTrack : ITlTrack<PaintClip>
{
    [Feeds(typeof(Painting))]
    public static int Coat(in TlFrame<PaintClip> frame) => frame.Clip.Color;
}

[TimelineSystem]
public ref partial struct PaintSystem
{
    public Span<Paint> Paints;
}
