using Tl.Gen.Tlb;
using Xunit;

namespace Tl.Systems.Tests;

public sealed class PausedSettersTests
{
    const int Rows = 130;

    static TypedTimeline Line(string name, uint duration, params (uint start, uint end, int bits)[] lights)
    {
        var line = new TypedTimeline { Name = name, Duration = duration };
        foreach (var (start, end, bits) in lights)
        {
            var track = new TypedTrack { Type = typeof(TlNoSettings<LitClip>), Data = new byte[1] };
            track.Clips.Add(new TypedClip { Type = typeof(LitClip), Start = start, End = end, Data = BitConverter.GetBytes(bits) });
            line.Tracks.Add(track);
        }
        return line;
    }

    static void Paint(TypedTimeline line, uint end, int color)
    {
        var track = new TypedTrack { Type = typeof(TlNoSettings<PaintClip>), Data = new byte[1] };
        track.Clips.Add(new TypedClip { Type = typeof(PaintClip), Start = 0, End = end, Data = BitConverter.GetBytes(color) });
        line.Tracks.Add(track);
    }

    static byte[] Bake()
    {
        var chained = Line("chained", 4, (0, 4, 1));
        chained.Next = "empty";
        var other = Line("other", 3);
        var stance = Line("stance", 8, (0, 6, 2));
        stance.Loops = true;
        var empty = Line("empty", 40);
        empty.Loops = true;
        TypedTimeline[] lines = [Line("blue", 8), chained, empty, Line("inside", 12, (2, 6, 1)), other, Line("rash", 2), Line("red", 4), Line("rush", 1), stance, Line("whole", 4, (0, 4, 1))];
        Paint(lines[0], 6, 2);
        lines[0].Loops = true;
        lines[5].Next = "rush";
        Paint(lines[6], 3, 1);
        Paint(lines[7], 1, 1);
        var manifest = LibraryBake.Manifest([.. lines.Select(static line => line.Name!)], [], 60);
        var kinds = LibraryBake.Kinds([typeof(LitTrack).Assembly]);
        return LibraryAssembler.Assemble([.. lines.Select(line =>
        {
            var tlb = LibraryBake.BakeTyped(line, manifest);
            return new LibraryPart { Name = line.Name!, Tlb = tlb, Next = (ushort)LibraryAssembler.NextOf(tlb), Kinds = LibraryBake.KindPayload(line.Name!, tlb, kinds) };
        })], 60, LibrarySettings.Default);
    }

    sealed class Game : IDisposable
    {
        readonly TimelineWorld world = new(Bake());
        readonly KindStore kinds;
        readonly Glare[] glares = new Glare[Rows];
        readonly Paint[] paints = new Paint[Rows];
        public readonly PlaybackTable Players = new(Rows, 3);
        public readonly Lit[] Lights = new Lit[Rows];

        public Game(bool dense) => kinds = new KindStore(world, Players) { DenseEnabled = dense };

        public void SetSpeed(string line, ushort speed) => All(row => Players.SetSpeed(row, world.Find(line), speed));

        public void Start(string line, ushort speed = 16, ushort at = 0) => All(row =>
        {
            Players.Start(row, world.Find(line), at);
            if (speed != 16) Players.SetSpeed(row, world.Find(line), speed);
        });

        public void Pause(string line) => All(row => Players.Pause(row, world.Find(line)));
        public void Resume(string line) => All(row => Players.Resume(row, world.Find(line)));
        public void Stop(string line) => All(row => Players.Stop(row, world.Find(line)));
        public void Write(int bits) => All(row => Lights[row].Amount = bits);

        static void All(Action<int> act)
        {
            for (var row = 0; row < Rows; row++) act(row);
        }

        public string Play(int steps, bool forward = true)
        {
            var seen = new List<int>();
            var colors = new List<int>();
            for (var i = 0; i < steps; i++)
            {
                world.Tick(Players, forward);
                new LitSystem { Lits = Lights, Glares = glares }.Run(world, Players, forward);
                new PaintSystem { Paints = paints }.Run(world, Players, forward);
                Assert.All(Lights, lit => Assert.Equal(Lights[0].Amount, lit.Amount));
                Assert.All(paints, paint => Assert.Equal(paints[0].Color, paint.Color));
                seen.Add(Lights[0].Amount);
                colors.Add(paints[0].Color);
            }
            Colors = string.Join(" ", colors);
            return string.Join(" ", seen);
        }

        public string Colors { get; private set; } = "";

        public void Dispose()
        {
            kinds.Dispose();
            Players.Dispose();
            world.Dispose();
        }
    }

    public static TheoryData<bool, string, ushort, string> Visits
    {
        get
        {
            var visits = new TheoryData<bool, string, ushort, string>();
            foreach (var dense in new[] { false, true })
            {
                visits.Add(dense, "inside", 16, "2 2 3 3 3 3 2 2 2 2 2 2 2 2");
                visits.Add(dense, "whole", 16, "3 3 3 3 2 2 2 2");
                visits.Add(dense, "chained", 16, "3 3 3 3 2 2 2 2");
                visits.Add(dense, "whole", 32, "3 3 2 2 2 2");
                visits.Add(dense, "chained", 32, "3 3 2 2 2 2");
                visits.Add(dense, "whole", 8, "2 3 3 3 3 3 3 3 3 2 2 2");
            }
            return visits;
        }
    }

    [Theory]
    [MemberData(nameof(Visits))]
    public void AnotherPlaybackComesAndGoesOverASlowSetter(bool dense, string visitor, ushort speed, string expected)
    {
        using var game = new Game(dense);
        game.Start("stance");
        game.Play(3);
        game.SetSpeed("stance", 1);
        Assert.Equal("2 2", game.Play(2));
        game.Start(visitor, speed);
        Assert.Equal(expected, game.Play(expected.Split(' ').Length));
    }

    [Theory]
    [MemberData(nameof(Visits))]
    public void AnotherPlaybackComesAndGoesOverAPausedSetter(bool dense, string visitor, ushort speed, string expected)
    {
        using var game = new Game(dense);
        game.Start("stance");
        Assert.Equal("2 2 2", game.Play(3));
        game.Pause("stance");
        Assert.Equal("2 2", game.Play(2));
        game.Start(visitor, speed);
        Assert.Equal(expected, game.Play(expected.Split(' ').Length));
        game.Resume("stance");
        Assert.Equal("2 2 2 0 0 2", game.Play(6));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AKindWithoutAnIdleShowsThePausedSetterAgain(bool dense)
    {
        using var game = new Game(dense);
        game.Start("blue");
        game.Play(3);
        Assert.Equal("2 2 2", game.Colors);
        game.Pause("blue");
        game.Play(2);
        Assert.Equal("2 2", game.Colors);
        game.Start("red");
        game.Play(6);
        Assert.Equal("1 1 1 2 2 2", game.Colors);
        game.Start("rash");
        game.Play(1);
        game.SetSpeed("rash", 64);
        game.Play(3);
        Assert.Equal("2 2 2", game.Colors);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EveryOtherSlotHandsOverAtFullSpeedBesideAPausedSetter(bool dense)
    {
        using var world = new TimelineWorld(Bake());
        using var players = new PlaybackTable(1, PlaybackTable.MaxSlots);
        using var kinds = new KindStore(world, players) { DenseEnabled = dense };
        var lights = new Lit[1];
        void Step()
        {
            world.Tick(players);
            new LitSystem { Lits = lights, Glares = new Glare[1] }.Run(world, players);
        }

        players.Start(0, world.Find("stance"));
        Step();
        players.Pause(0, world.Find("stance"));
        for (uint key = 1; key < PlaybackTable.MaxSlots; key++) players.Start(0, world.Find("chained"), 3, key);
        Step();
        Assert.Equal(3, lights[0].Amount);
        players.SetSpeed(0, world.Find("chained"), 1);
        for (var i = 0; i < 15; i++) Step();
        Assert.Equal(3, lights[0].Amount);
        players.SetSpeed(0, world.Find("chained"), 255);
        Step();
        Assert.Equal(2, lights[0].Amount);
        Assert.Equal(17 * (PlaybackTable.MaxSlots - 1), kinds.SamplesOf(0));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void AStoppedOrPausedVisitorOverAPausedSetter(bool dense, bool pause)
    {
        using var game = new Game(dense);
        game.Start("stance");
        game.Play(3);
        game.Pause("stance");
        game.Start("inside", at: 2);
        Assert.Equal("3 3", game.Play(2));
        if (pause) game.Pause("inside"); else game.Stop("inside");
        Assert.Equal(pause ? "3 3 3" : "2 2 2", game.Play(3));
        game.Stop("stance");
        game.Stop("inside");
        Assert.Equal("0", game.Play(3).Split(' ')[^1]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASetterPausedPastItsClipLeavesNothingBehind(bool dense)
    {
        using var game = new Game(dense);
        game.Start("stance", at: 6);
        game.Play(1);
        game.Pause("stance");
        game.Start("whole");
        Assert.Equal("1 1 1 1 0 0", game.Play(6));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void APausedSetterDoesNotOverwriteARowWhereNothingOfItsKindMoved(bool dense)
    {
        using var game = new Game(dense);
        game.Start("stance");
        game.Play(3);
        game.Pause("stance");
        game.Play(1);
        game.Write(99);
        Assert.Equal("99 99 99", game.Play(3));
        game.Start("other");
        game.Start("red");
        Assert.Equal("99 99 99 99 99 99", game.Play(6));
    }

    [Theory]
    [InlineData(false, 16)]
    [InlineData(true, 16)]
    [InlineData(false, 8)]
    [InlineData(true, 8)]
    public void APausedSetterGoesBackExactly(bool dense, ushort speed)
    {
        using var game = new Game(dense);
        game.Start("stance");
        game.Play(3);
        game.Pause("stance");
        game.Start("inside", speed);
        var forward = game.Play(10).Split(' ');
        var back = game.Play(9, forward: false).Split(' ');
        Assert.Equal(forward.Reverse().Skip(1), back);
        Assert.Equal(forward.Skip(1), game.Play(9).Split(' '));
    }
}
