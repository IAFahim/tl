using System.Runtime.InteropServices;
using Tl.Gen.Tlb;
using Tl.Systems.Tests;
using Xunit;

namespace Tl.Rewind.Tests;

public sealed unsafe partial class UseTests
{
    const int Rows = 90;

    internal static readonly byte[] Library = Bake();

    static byte[] Bake()
    {
        var kinds = LibraryBake.Kinds([typeof(TallyTrack).Assembly]);
        (string Name, uint Duration, bool Loops, int Amount)[] all = [("a-walk", 9, true, 3), ("b-hit", 4, false, 7), ("c-idle", 1, true, 1)];
        var manifest = LibraryBake.Manifest(all.Select(static t => t.Name).ToList(), [], 60);
        var parts = all.Select(t =>
        {
            var timeline = new TypedTimeline { Name = t.Name, Duration = t.Duration, Loops = t.Loops };
            var track = new TypedTrack { Type = typeof(TallyTrack) };
            track.Clips.Add(new TypedClip { Type = typeof(TallyClip), Start = 0, End = Math.Max(1, t.Duration / 2), Data = BitConverter.GetBytes(t.Amount) });
            timeline.Tracks.Add(track);
            timeline.Markers.Add(new TypedMarker { Type = typeof(TallyMark), Tick = 0, Data = BitConverter.GetBytes(11) });
            var tlb = LibraryBake.BakeTyped(timeline, manifest);
            return new LibraryPart { Name = t.Name, Tlb = tlb, Kinds = LibraryBake.KindPayload(t.Name, tlb, kinds) };
        }).ToArray();
        return LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
    }

    sealed class Game : IDisposable
    {
        readonly TimelineWorld _world = new(Library);
        KindStore _kinds;
        public KindStore Kinds => _kinds;
        readonly Events<Toll> _tolls = new(64);
        readonly Random _random = new(3);
        public readonly PlaybackTable Players = new(Rows, 2);
        public readonly Tally[] Tallies = new Tally[Rows];
        public readonly int[] Bag = new int[Rows];

        public Game(bool packed = true) => _kinds = new KindStore(_world, Players) { DenseEnabled = packed };

        public void Enable(int entity, bool value)
        {
            for (var k = 0; k < _kinds.KindCount; k++)
            {
                var table = _kinds.Table(k);
                if (table == null || table->Kind != k) continue;
                var row = entity * (table->Rows / Rows);
                if (table->EntityOf(row) == entity) table->SetEnabled(row, value);
            }
        }

        public void Step(bool asks = true)
        {
            for (var n = asks ? _random.Next(6) : 0; n > 0; n--)
            {
                Players.Start(_random.Next(Rows), (ushort)_random.Next(1, 4), 0);
                Bag[_random.Next(Rows)]++;
            }
            _world.Tick(Players, true);
            new TallySystem { Tallies = Tallies, Tolls = _tolls.Writer }.Run(_world, Players, true);
            _tolls.Drain();
        }

        public void Replace()
        {
            _kinds.Dispose();
            _kinds = new KindStore(_world, Players);
        }

        public void Reload() => _world.Reload(Library);

        public (Tally[], int[], int[]) Look() => ([.. Tallies], [.. Bag], [.. Enumerable.Range(0, Rows).Select(Players.SlotCountOf)]);

        public void Dispose()
        {
            _tolls.Dispose();
            _kinds.Dispose();
            Players.Dispose();
            _world.Dispose();
        }
    }

    static void Same((Tally[], int[], int[]) right, (Tally[], int[], int[]) mine)
    {
        Assert.Equal(right.Item1, mine.Item1);
        Assert.Equal(right.Item2, mine.Item2);
        Assert.Equal(right.Item3, mine.Item3);
    }

    static List<(Tally[], int[], int[])> Play(Game game, RewindBuffer buffer, int ticks)
    {
        var seen = new List<(Tally[], int[], int[])> { game.Look() };
        for (var t = 0; t < ticks; t++)
        {
            game.Step();
            buffer.Record();
            seen.Add(game.Look());
        }
        return seen;
    }

    [Fact]
    public void KindColumnsAreKeptByThemselvesAndTheGamesOwnArraysOnceNamed()
    {
        using var game = new Game();
        game.Step();
        using var buffer = new RewindBuffer(game.Players, 100).Keep(game.Tallies).Keep(game.Bag);
        Assert.Contains("Int32", buffer.Kept);
        var seen = Play(game, buffer, 60);
        foreach (var tick in new[] { 59, 20, 0, 41, 60, 3 })
        {
            Assert.True(buffer.GoTo(tick));
            Assert.Equal(tick != 60, buffer.Looking);
            Same(seen[tick], game.Look());
        }
        Assert.True(buffer.Back());
        Same(seen[2], game.Look());
        Assert.True(buffer.Forward());
        Same(seen[3], game.Look());
        Assert.True(buffer.Forward(10));
        Same(seen[13], game.Look());
        Assert.True(buffer.Back(5));
        Same(seen[8], game.Look());
        Assert.False(buffer.Back(9));
        Assert.True(buffer.Forward(1000));
        Assert.Equal((60L, false), (buffer.Now, buffer.Looking));
        Assert.True(buffer.GoTo(8));
        Assert.False(buffer.GoTo(-1));
        Assert.False(buffer.GoTo(61));
        buffer.Return();
        Same(seen[60], game.Look());
        Assert.False(buffer.Forward());
        Assert.True(buffer.GoTo(1));
        Assert.True(buffer.Forward(long.MaxValue));
        Assert.Equal(60L, buffer.Now);
        Same(seen[60], game.Look());
        Assert.False(buffer.Forward(long.MaxValue));
    }

    [Fact]
    public void AnArrayCanBeKeptByItsAddressAndLeftOutAgain()
    {
        using var game = new Game();
        var held = (int*)NativeMemory.AllocZeroed(700, 4);
        try
        {
            using var buffer = new RewindBuffer(game.Players, 100).Keep(held, 700);
            for (var t = 1; t <= 20; t++)
            {
                held[t * 34] = held[699] = t;
                buffer.Record();
            }
            Assert.True(buffer.GoTo(9));
            Assert.Equal((9, 9, 0), (held[699], held[9 * 34], held[10 * 34]));
            buffer.Return();
            Assert.Equal(20, held[699]);
            buffer.Leave<int>();
            Assert.True(buffer.GoTo(9));
            Assert.Equal(20, held[699]);
        }
        finally { NativeMemory.Free(held); }
    }

    [Fact]
    public void EditsInThePresentStayAndEditsInThePastDoNot()
    {
        using var game = new Game();
        using var buffer = new RewindBuffer(game.Players, 100).Keep(game.Bag);
        void Play(int to) { for (var t = (int)buffer.Latest; t < to; t++) { game.Step(false); buffer.Record(); } }
        game.Bag[7] = 1;
        Play(10);
        game.Bag[7] = 2;
        Play(20);
        game.Bag[7] = 3;
        buffer.GoTo(15);
        Assert.Equal(2, game.Bag[7]);
        game.Bag[7] = 9;
        buffer.GoTo(5);
        Assert.Equal(1, game.Bag[7]);
        buffer.Return();
        Assert.Equal(3, game.Bag[7]);
        buffer.GoTo(15);
        game.Bag[7] = 4;
        buffer.Resume();
        Assert.Equal((4, 15L), (game.Bag[7], buffer.Latest));
        Play(16);
        buffer.GoTo(15);
        Assert.Equal(4, game.Bag[7]);
        buffer.GoTo(14);
        Assert.Equal(2, game.Bag[7]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void KindsThatWereOffInThePastAreOffAgain(bool packed)
    {
        using var game = new Game(packed);
        using var buffer = new RewindBuffer(game.Players, 100).Keep(game.Tallies);
        void Play(int to)
        {
            for (var t = (int)buffer.Latest; t < to; t++)
            {
                if (t % 4 == 0) game.Players.Start(5, 2, 0);
                game.Step(false);
                buffer.Record();
            }
        }
        Play(8);
        game.Enable(5, false);
        Play(20);
        var right = game.Tallies[5];
        game.Enable(5, true);
        Play(30);
        Assert.NotEqual(right, game.Tallies[5]);
        buffer.Rewind(10);
        Play(20);
        Assert.Equal(right, game.Tallies[5]);
        buffer.Rewind(5);
        Play(8);
        Play(20);
        Assert.NotEqual(right, game.Tallies[5]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AKindThatIsOffAgainAfterGoingBackStaysOffWhenTheLibraryChanges(bool packed)
    {
        using var game = new Game(packed);
        using var buffer = new RewindBuffer(game.Players, 100).Keep(game.Tallies);
        void Play(int ticks)
        {
            for (; ticks > 0; ticks--)
            {
                game.Players.Start(5, 2, 0);
                game.Step(false);
                buffer.Record();
            }
        }
        Play(5);
        game.Enable(5, false);
        Play(5);
        var off = game.Tallies[5];
        game.Enable(5, true);
        Play(5);
        Assert.NotEqual(off, game.Tallies[5]);
        buffer.Rewind(10);
        game.Reload();
        Play(5);
        Assert.Equal(off, game.Tallies[5]);
    }

    [Fact]
    public void AnOldValueCanBeReadWithoutGoingBack()
    {
        using var game = new Game();
        using var buffer = new RewindBuffer(game.Players, 50).Keep(game.Tallies).Keep(game.Bag);
        var seen = Play(game, buffer, 80);
        Assert.Equal(30, buffer.Oldest);
        for (var tick = 30; tick <= 80; tick++)
            for (var row = 0; row < Rows; row += 7)
            {
                Assert.Equal(seen[tick].Item1[row], buffer.Read<Tally>(row, tick));
                Assert.Equal(seen[tick].Item2[row], buffer.Read<int>(row, tick));
            }
        Assert.Throws<ArgumentOutOfRangeException>(() => buffer.Read<int>(0, 29));
        Assert.Throws<ArgumentOutOfRangeException>(() => buffer.Read<int>(0, 81));
        Assert.Throws<ArgumentOutOfRangeException>(() => buffer.Read<int>(Rows, 80));
        Assert.Throws<ArgumentException>(() => buffer.Read<double>(0, 80));
    }

    [Fact]
    public void AByteLimitDropsTheOldestTicksFirst()
    {
        using var game = new Game();
        using var free = new Game();
        using var wide = new RewindBuffer(free.Players, 2000).Keep(free.Tallies).Keep(free.Bag);
        var limit = wide.NativeBytes + 200_000;
        using var buffer = new RewindBuffer(game.Players, 2000, limit).Keep(game.Tallies).Keep(game.Bag);
        var seen = Play(game, buffer, 1500);
        Play(free, wide, 1500);
        Assert.Equal(0, wide.Oldest);
        Assert.InRange(buffer.Oldest, 1, 1499);
        Assert.InRange(buffer.NativeBytes, 1, limit);
        Assert.True(wide.NativeBytes > limit);
        Assert.True(buffer.GoTo(buffer.Oldest));
        Same(seen[(int)buffer.Oldest], game.Look());
        Assert.False(buffer.GoTo(buffer.Oldest - 1));
    }

    [Fact]
    public void AgainPlaysUpToTheTickItLeft()
    {
        using var game = new Game();
        using var buffer = new RewindBuffer(game.Players, 50).Keep(game.Tallies).Keep(game.Bag);
        for (var t = 0; t < 40; t++) { game.Step(t == 0); buffer.Record(); }
        var right = game.Look();
        var steps = 0;
        Assert.True(buffer.Again(5, () => { Assert.True(buffer.Repeating); game.Step(false); buffer.Record(); steps++; }));
        Assert.Equal((35, 40L, false), (steps, buffer.Now, buffer.Repeating));
        Same(right, game.Look());
        Assert.False(buffer.Again(41, () => { }));
        Assert.Throws<InvalidOperationException>(() => buffer.Again(5, () => { }));
        Assert.False(buffer.Repeating);
        Assert.Throws<ArgumentOutOfRangeException>(() => buffer.Rewind(41));
    }

    [Theory]
    [InlineData(0, false, false)]
    [InlineData(1, false, false)]
    [InlineData(1, true, false)]
    [InlineData(1, false, true)]
    [InlineData(1, true, true)]
    public void NestedReplayKeepsTheOuterStepQuiet(int back, bool innerFails, bool outerFails)
    {
        using var game = new Game();
        using var buffer = new RewindBuffer(game.Players, 50).Keep(game.Tallies).Keep(game.Bag);
        var seen = new List<(Tally[], int[], int[])> { game.Look() };
        for (var t = 0; t < 5; t++)
        {
            game.Step(t == 0);
            buffer.Record();
            seen.Add(game.Look());
        }
        var calls = 0;
        var quiet = true;
        void Inner()
        {
            Assert.True(buffer.Repeating);
            calls++;
            game.Step(false);
            buffer.Record();
            if (innerFails) throw new ApplicationException();
        }
        void Outer()
        {
            quiet &= buffer.Repeating;
            var start = buffer.Latest - back;
            if (innerFails) Assert.Throws<ApplicationException>(() => buffer.Again(start, Inner));
            else Assert.True(buffer.Again(start, Inner));
            quiet &= buffer.Repeating;
            if (outerFails) throw new OperationCanceledException();
            game.Step(false);
            buffer.Record();
        }
        if (outerFails) Assert.Throws<OperationCanceledException>(() => buffer.Again(3, Outer));
        else Assert.True(buffer.Again(3, Outer));
        var end = outerFails ? 3 : 5;
        Assert.Equal((outerFails ? 1 : 2) * back, calls);
        Assert.False(buffer.Repeating);
        Assert.False(buffer.Looking);
        Assert.Equal(end, buffer.Latest);
        Assert.Equal(end, buffer.Now);
        Same(seen[end], game.Look());
        for (var tick = end - 1; tick > 0; tick--)
        {
            Assert.True(buffer.GoTo(tick));
            Same(seen[tick], game.Look());
        }
        buffer.Return();
        Assert.Equal(end, buffer.Now);
        Assert.False(buffer.Looking);
        Same(seen[end], game.Look());
        Assert.True(quiet);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void AgainRequiresOneForwardRecordAndThePresent(int mode)
    {
        using var game = new Game();
        using var buffer = new RewindBuffer(game.Players, 50).Keep(game.Tallies).Keep(game.Bag);
        for (var t = 0; t < 4; t++) { game.Step(t == 0); buffer.Record(); }
        var right = game.Look();
        var calls = 0;
        void Step()
        {
            Assert.True(buffer.Repeating);
            calls++;
            if (mode == 1) return;
            game.Step(false); buffer.Record();
            if (mode == 2) { game.Step(false); buffer.Record(); }
            if (mode == 3) Assert.True(buffer.GoTo(2));
            if (mode == 0) Assert.True(buffer.GoTo(buffer.Latest));
        }
        if (mode == 0)
        {
            Assert.True(buffer.Again(3, Step));
            Same(right, game.Look());
        }
        else Assert.Throws<InvalidOperationException>(() => buffer.Again(3, Step));
        Assert.Equal(1, calls);
        Assert.False(buffer.Repeating);
        Assert.Equal(mode == 1 ? 3L : mode == 2 ? 5L : 4L, buffer.Latest);
        Assert.Equal(mode == 3, buffer.Looking);
        Assert.Equal(mode == 3 ? 2L : buffer.Latest, buffer.Now);
        if (buffer.Looking) buffer.Return();
        Assert.Equal(buffer.Latest, buffer.Now);
        Assert.False(buffer.Looking);
    }

    [Fact]
    public void TheParameterTableGoesBackToo()
    {
        using var game = new Game();
        using var table = new ParamTable(3, 2, 300);
        var layout = table.AddLayout([0, 2]);
        game.Players.Params = table.Rows;
        using var buffer = new RewindBuffer(game.Players, 100);
        var random = new Random(5);
        var seen = new List<int[]>();
        int[] Look()
        {
            var header = table.Rows.Header;
            return [.. new Span<int>(header->Layouts, 300), .. new Span<int>(header->Values, 600), .. new Span<int>(header->Words, 10), header->Bound];
        }
        seen.Add(Look());
        for (var t = 1; t <= 60; t++)
        {
            for (var n = random.Next(t % 9 == 0 ? 200 : 4); n > 0; n--)
            {
                var row = random.Next(300);
                if (random.Next(3) == 0) table.SetLayout(row, random.Next(2) == 0 ? layout : 0);
                else table.ValuesOf(row)[random.Next(2)] = random.Next(5);
            }
            game.Step();
            buffer.Record();
            seen.Add(Look());
        }
        for (var n = 0; n < 60; n++)
        {
            var tick = random.Next(61);
            Assert.True(buffer.GoTo(tick));
            Assert.Equal(seen[tick], Look());
        }
        buffer.Rewind(30);
        Assert.Equal(seen[30], Look());
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void ADisposedTableRefusesRewindWithoutTakingOwnership(bool handovers, bool attached)
    {
        using var players = new PlaybackTable(1) { KeepHandovers = handovers };
        using var original = attached ? new RewindBuffer(players, 1) : null;
        players.Dispose();
        Assert.Throws<ArgumentOutOfRangeException>(() => new RewindBuffer(players, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RewindBuffer(players, 1, -1));
        for (var attempt = 0; attempt < 2; attempt++)
        {
            var error = Assert.Throws<ObjectDisposedException>(() => new RewindBuffer(players, 1));
            Assert.Equal(nameof(PlaybackTable), error.ObjectName);
            Assert.Equal((false, handovers), (players.Stirred != null, players.KeepHandovers));
            if (original != null) Assert.Throws<ObjectDisposedException>(original.Record);
        }
    }

    [Fact]
    public void ATableHasOneBufferAndGetsItsOwnSettingsBack()
    {
        using var game = new Game();
        Assert.True(game.Players.Stirred == null);
        Assert.False(game.Players.KeepHandovers);
        Assert.Throws<ArgumentNullException>(() => new RewindBuffer(null!, 5));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RewindBuffer(game.Players, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RewindBuffer(game.Players, 5, -1));
        var buffer = new RewindBuffer(game.Players, 5).Keep(game.Bag);
        Assert.Throws<InvalidOperationException>(() => new RewindBuffer(game.Players, 5));
        Assert.True(game.Players.KeepHandovers);
        var seen = Play(game, buffer, 5);
        buffer.GoTo(2);
        Assert.Throws<InvalidOperationException>(buffer.Record);
        Assert.Throws<InvalidOperationException>(() => buffer.Keep(game.Tallies));
        Assert.Throws<InvalidOperationException>(() => buffer.Leave<int>());
        buffer.Dispose();
        buffer.Dispose();
        Assert.Equal(seen[5].Item2, game.Bag);
        Assert.False(game.Players.KeepHandovers);
        Assert.Throws<ObjectDisposedException>(buffer.Record);
        Assert.Throws<ObjectDisposedException>(() => buffer.GoTo(0));
        Assert.Throws<ObjectDisposedException>(buffer.Resume);
        game.Step();
        using var next = new RewindBuffer(game.Players, 5);
    }

    [Fact]
    public void TheBufferHoldsExactlyAsManyTicksAsAskedFor()
    {
        using var game = new Game();
        using var buffer = new RewindBuffer(game.Players, 7).Keep(game.Tallies).Keep(game.Bag);
        var seen = Play(game, buffer, 30);
        Assert.Equal((23L, 30L), (buffer.Oldest, buffer.Latest));
        Assert.False(buffer.GoTo(22));
        Assert.True(buffer.GoTo(23));
        Same(seen[23], game.Look());
    }

    [Fact]
    public void PlayingTheSameTicksOverAndOverTakesNoMoreMemory()
    {
        using var game = new Game();
        using var table = new ParamTable(3, 2, 300);
        game.Players.Params = table.Rows;
        var floats = new float[5000];
        using var buffer = new RewindBuffer(game.Players, 1000).Keep(game.Tallies).Keep(floats);
        void Play(int ticks)
        {
            for (var n = 0; n < ticks; n++)
            {
                var now = (int)buffer.Latest;
                for (var i = 0; i < floats.Length; i++) floats[i] = now * 3 + i;
                for (var i = 0; i < 300; i++) (table.ValuesOf(i)[0], table.ValuesOf(i)[1]) = (now, i + now);
                for (var i = 0; i < Rows; i++) game.Players.Start(i, (ushort)(1 + (now + i) % 3), 0);
                game.Step(false);
                buffer.Record();
            }
        }
        long[] Parts() => [.. buffer.LogBytes];
        Play(60);
        buffer.Rewind(20);
        Play(40);
        var once = Parts();
        for (var n = 0; n < 30; n++)
        {
            buffer.Rewind(20);
            Play(40);
        }
        Assert.Equal(once, Parts());
        Assert.True(once.Count(static bytes => bytes != 0) >= 5, string.Join(" ", once));
    }

    [Theory]
    [InlineData(24, false)]
    [InlineData(24, true)]
    [InlineData(7, false)]
    [InlineData(7, true)]
    public void APlaybackThatSimplyRunsOnAtItsOwnSpeedStoresNothing(int speed, bool reverse)
    {
        using var game = new Game();
        using var buffer = new RewindBuffer(game.Players, 1000);
        long SlotLog() => buffer.LogBytes.ElementAt(1);
        for (var i = 0; i < Rows; i++)
        {
            game.Players.Start(i, 1, (ushort)(i % 9));
            game.Players.SetSpeed(i, 1, (ushort)speed);
            game.Players.Reverse(i, 1, reverse);
        }
        for (var t = 0; t < 20; t++) { game.Step(false); buffer.Record(); }
        var once = SlotLog();
        for (var t = 0; t < 300; t++) { game.Step(false); buffer.Record(); }
        Assert.Equal(once, SlotLog());
    }

    [Fact]
    public void KeyedPlaybacksThatStoppedLeaveNothingBehind()
    {
        static long Held(int entities)
        {
            using var game = new Game();
            using var buffer = new RewindBuffer(game.Players, 5);
            for (var t = 0; t < 180; t++)
            {
                game.Players.StopAll((t + entities - 1) % entities);
                game.Players.Start(t % entities, 1, 0, 7);
                game.Step(false);
                buffer.Record();
            }
            return buffer.NativeBytes - buffer.LogBytes.Sum();
        }
        Assert.Equal(Held(2), Held(Rows));
    }

    [Fact]
    public void AColumnThatKeepsChangingALittleGetsWholeCopiesToJumpFrom()
    {
        const int Blocks = 100, Cells = Blocks * RewindColumn.Block / sizeof(int), Ticks = 2000;
        long LogAfter(bool keys)
        {
            var cells = new int[Cells];
            using var column = RewindColumn.Of(cells, Ticks + 2);
            for (var t = 1; t <= Ticks; t++)
            {
                for (var i = 0; i < Cells; i += Cells / Blocks) cells[i] = t;
                column.Mark(t);
                column.Record(true, keys);
            }
            return column.LogBytes;
        }
        Assert.InRange(LogAfter(true) - LogAfter(false), 10 * Blocks * RewindColumn.Block, long.MaxValue);
    }

    [Fact]
    public void AChangedLibraryHoldsTheWorldInThePresentUntilTheNextRecord()
    {
        using var game = new Game();
        using var buffer = new RewindBuffer(game.Players, 100).Keep(game.Tallies).Keep(game.Bag);
        var seen = Play(game, buffer, 20);
        game.Reload();
        Assert.False(buffer.GoTo(10));
        Same(seen[20], game.Look());
        Assert.True(buffer.GoTo(20));
        Assert.False(buffer.Looking);
        game.Step();
        buffer.Record();
        Assert.Equal((21L, 21L), (buffer.Oldest, buffer.Latest));
    }

    [Fact]
    public void AnotherParameterTableOfTheSameSizeTakesOverTheHistory()
    {
        using var game = new Game();
        using var first = new ParamTable(3, 2, 300);
        using var second = new ParamTable(3, 2, 300);
        game.Players.Params = first.Rows;
        using var buffer = new RewindBuffer(game.Players, 100);
        for (var t = 1; t <= 20; t++)
        {
            if (t == 11) game.Players.Params = second.Rows;
            (t < 11 ? first : second).ValuesOf(7)[1] = t;
            game.Step(false);
            buffer.Record();
        }
        Assert.Equal(0, buffer.Oldest);
        foreach (var tick in new[] { 15, 10, 4, 12 })
        {
            Assert.True(buffer.GoTo(tick));
            Assert.Equal((tick, 10), (second.ValuesOf(7)[1], first.ValuesOf(7)[1]));
        }
        buffer.Return();
        Assert.Equal((20, 10), (second.ValuesOf(7)[1], first.ValuesOf(7)[1]));
    }

    [Fact]
    public void AParameterTableOfAnotherSizeStartsTheBufferAgain()
    {
        using var game = new Game();
        using var small = new ParamTable(3, 2, 300);
        using var large = new ParamTable(3, 2, 600);
        using var buffer = new RewindBuffer(game.Players, 100);
        Play(game, buffer, 10);
        game.Players.Params = small.Rows;
        Play(game, buffer, 1);
        Assert.InRange(buffer.Oldest, 10, 11);
        Play(game, buffer, 9);
        game.Players.Params = large.Rows;
        Play(game, buffer, 1);
        Assert.InRange(buffer.Oldest, 20, 21);
        Assert.False(buffer.GoTo(15));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AViewTakenBeforeGoingBackShowsThePast(bool packed)
    {
        using var game = new Game(packed);
        using var buffer = new RewindBuffer(game.Players, 100);
        for (var i = 0; i < Rows; i++) game.Players.Start(i, 1, (ushort)(i % 9));
        for (var t = 0; t < 40; t++) { game.Step(false); buffer.Record(); }
        var view = game.Players.View;
        ushort At(int entity) => view.SlotOf(entity, 0)->Tick;
        var now = Enumerable.Range(0, Rows).Select(At).ToArray();
        for (var back = 1; back <= 8; back++)
        {
            Assert.True(buffer.GoTo(40 - back));
            for (var i = 0; i < Rows; i++) Assert.Equal((now[i] + 9 - back) % 9, At(i));
        }
        buffer.Return();
        Assert.Equal(now, Enumerable.Range(0, Rows).Select(At));
    }
}
