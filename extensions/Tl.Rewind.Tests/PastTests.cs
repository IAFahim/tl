using Tl.Systems.Tests;
using Xunit;

namespace Tl.Rewind.Tests;

public sealed unsafe partial class UseTests
{
    [Fact]
    public void ATableMayBeDisposedBeforeItsBuffer()
    {
        var game = new Game();
        var buffer = new RewindBuffer(game.Players, 20).Keep(game.Tallies);
        Play(game, buffer, 10);
        game.Dispose();
        buffer.Dispose();
        for (var i = 0; i < 100; i++) { using var g = new Game(); g.Step(); }
    }

    [Fact]
    public void ATableMayBeDisposedBeforeItsBufferWhileThePastIsShown()
    {
        var game = new Game();
        var buffer = new RewindBuffer(game.Players, 20).Keep(game.Tallies);
        Play(game, buffer, 10);
        buffer.GoTo(4);
        game.Dispose();
        buffer.Dispose();
    }

    [Fact]
    public void ReturnPutsBackACellOnlyWrittenInThePast()
    {
        using var game = new Game();
        var cells = new int[5000];
        using var buffer = new RewindBuffer(game.Players, 20).Keep(cells);
        for (var t = 1; t <= 10; t++) { cells[3] = t; buffer.Record(); }
        buffer.GoTo(5);
        cells[4000] = 77;
        buffer.Return();
        Assert.Equal((10, 0), (cells[3], cells[4000]));
    }

    [Fact]
    public void ReturnPutsBackTheWorldAfterTicksPlayedInThePast()
    {
        using var game = new Game();
        using var buffer = new RewindBuffer(game.Players, 20).Keep(game.Tallies).Keep(game.Bag);
        var seen = Play(game, buffer, 15);
        buffer.GoTo(14);
        for (var i = 0; i < 6; i++) game.Step();
        buffer.Return();
        Same(seen[15], game.Look());
    }

    [Fact]
    public void ReturnStillShowsThePresentAfterAReloadInThePast()
    {
        using var game = new Game();
        using var buffer = new RewindBuffer(game.Players, 20).Keep(game.Tallies).Keep(game.Bag);
        var seen = Play(game, buffer, 15);
        buffer.GoTo(4);
        game.Reload();
        buffer.Return();
        Assert.False(buffer.Looking, "Return left the world in the past");
        Same(seen[15], game.Look());
    }

    [Fact]
    public void ResumePlaysOnAfterAReloadAndATickInThePast()
    {
        using var game = new Game();
        using var buffer = new RewindBuffer(game.Players, 20).Keep(game.Tallies).Keep(game.Bag);
        Play(game, buffer, 15);
        buffer.GoTo(4);
        game.Reload();
        game.Step();
        buffer.Resume();
        for (var i = 0; i < 40; i++) { game.Step(); buffer.Record(); }
        buffer.GoTo(buffer.Oldest);
        buffer.Return();
    }

    [Fact]
    public void AnEmptyAndAOneByteColumnAreKept()
    {
        using var game = new Game();
        var one = new byte[1];
        using var buffer = new RewindBuffer(game.Players, 1).Keep(new int[0]).Keep(one);
        for (var t = 1; t < 50; t++) { one[0] = (byte)t; buffer.Record(); Assert.True(buffer.GoTo(t - 1)); Assert.Equal(t == 1 ? 0 : t - 1, one[0]); buffer.Return(); Assert.Equal(t, one[0]); Assert.False(buffer.GoTo(t - 2)); }
    }

    [Fact]
    public void AColumnKeptLaterStartsAtItsFirstTick()
    {
        using var game = new Game();
        var a = new int[70000]; 
        using var buffer = new RewindBuffer(game.Players, 7);
        for (var t = 1; t < 400; t++)
        {
            if (t == 200) buffer.Keep(a);
            for (var i = 0; i < a.Length; i += 3) a[i] = t;
            buffer.Record();
            for (var g = buffer.Oldest; g <= buffer.Latest; g++) { Assert.True(buffer.GoTo(g)); if (t >= 200) Assert.Equal(Math.Max(g, 199), a[3]); }
            buffer.Return();
            if (t == 300) { buffer.Rewind(295); Assert.Equal(295, a[3]); t = 295; for (;;) { t++; for (var i = 0; i < a.Length; i += 3) a[i] = t; buffer.Record(); if (t == 330) break; } }
        }
    }

    static Playback[][] SlotsOf(Game game) => [.. Enumerable.Range(0, Rows).Select(e => { game.Players.Settle(e); return new Span<Playback>(game.Players.SlotsOf(e), game.Players.SlotCountOf(e)).ToArray(); })];

    [Fact]
    public void ASaveTakenInThePastCanBeRestoredInThePresent()
    {
        foreach (var packed in new[] { false, true })
        {
            using var game = new Game(packed);
            using var buffer = new RewindBuffer(game.Players, 100).Keep(game.Tallies).Keep(game.Bag);
            var seen = Play(game, buffer, 60);
            using var image = new PlaybackImage();
            Playback[][] Slots() => SlotsOf(game);
            buffer.GoTo(30); game.Players.Save(image); var tallies = (Tally[])game.Tallies.Clone(); var auto = game.Kinds.Column<int>().ToArray(); var there = Slots();
            buffer.Return(); Same(seen[60], game.Look());
            game.Players.Restore(image); Assert.Equal(there, Slots());
            tallies.CopyTo(game.Tallies, 0); auto.CopyTo(game.Kinds.Column<int>());
            buffer.Record();
            Assert.Equal(seen[30].Item1, game.Tallies);
            buffer.GoTo(60); Same(seen[60], game.Look()); buffer.GoTo(59); Same(seen[59], game.Look()); buffer.GoTo(61); Assert.Equal(there, Slots());
            buffer.GoTo(35); game.Players.Restore(image); Assert.Equal(there, Slots()); buffer.GoTo(20); Same(seen[20], game.Look()); buffer.Return(); Assert.Equal(there, Slots());
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASaveOfAWrongTurnLoadedInThePastIsGoneOneStepFurtherBack(bool packed)
    {
        using var game = new Game(packed);
        using var buffer = new RewindBuffer(game.Players, 100).Keep(game.Tallies).Keep(game.Bag);
        using var image = new PlaybackImage();
        void Step(int t) { game.Players.Start(t * 7 % Rows, (ushort)(1 + t % 3), 0); game.Step(false); }
        for (var t = 0; t < 60; t++) { Step(t); buffer.Record(); }
        buffer.GoTo(37);
        var there = SlotsOf(game);
        for (var entity = 0; entity < Rows; entity++)
        {
            buffer.GoTo(37);
            game.Players.StopAll(entity);
            Step(37);
            game.Players.Save(image);
            buffer.Return();
            buffer.GoTo(40);
            buffer.Back(2);
            game.Players.Restore(image);
            buffer.Back();
            Assert.Equal(there, SlotsOf(game));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TwoSavesLoadedInTurnWithoutATickAreToldApartOneStepAtATime(bool packed)
    {
        using var game = new Game(packed);
        using PlaybackImage early = new(), late = new();
        for (var t = 0; t < 10; t++) game.Step();
        game.Players.Save(early);
        for (var t = 0; t < 10; t++) game.Step();
        game.Players.Save(late);
        using var buffer = new RewindBuffer(game.Players, 100);
        var seen = new List<Playback[][]> { SlotsOf(game) };
        for (var n = 0; n < 6; n++)
        {
            game.Players.Restore(n % 2 == 0 ? early : late);
            buffer.Record();
            seen.Add(SlotsOf(game));
        }
        while (buffer.Back()) Assert.Equal(seen[(int)buffer.Now], SlotsOf(game));
        Assert.Equal(0, buffer.Now);
    }

    [Fact]
    public void AStepThatThrowsLeavesTheBufferUsable()
    {
        using var game = new Game();
        using var buffer = new RewindBuffer(game.Players, 100).Keep(game.Tallies);
        Play(game, buffer, 20);
        Assert.Throws<Exception>(() => buffer.Again(10, () => throw new Exception("x")));
        Assert.Equal(10, buffer.Latest); Assert.False(buffer.Repeating);
    }

    [Fact]
    public void TheStepCounterMayWrap()
    {
        using var game = new Game();
        using var buffer = new RewindBuffer(game.Players, 100).Keep(game.Tallies).Keep(game.Bag);
        Play(game, buffer, 3);
        game.Players.Time = game.Players.Steps = int.MaxValue - 20;
        buffer.Dispose();
        using var b2 = new RewindBuffer(game.Players, 100).Keep(game.Tallies).Keep(game.Bag);
        var seen = Play(game, b2, 60);
        for (var t = 60; t >= 0; t--) { Assert.True(b2.GoTo(t)); Same(seen[t], game.Look()); }
        b2.Rewind(5);
    }

    [Fact]
    public void RecordWorksAfterAReloadInThePastAndAReturn()
    {
        using var game = new Game();
        using var buffer = new RewindBuffer(game.Players, 20).Keep(game.Tallies);
        Play(game, buffer, 15);
        buffer.GoTo(4);
        game.Reload();
        buffer.Return();
        Assert.Null(Record.Exception(buffer.Record));
    }

    [Fact]
    public void TheBufferMayBeDisposedAfterAReloadInThePast()
    {
        using var game = new Game();
        var buffer = new RewindBuffer(game.Players, 20).Keep(game.Tallies);
        var seen = Play(game, buffer, 15);
        buffer.GoTo(4);
        game.Reload(); game.Step();
        buffer.Dispose();
    }

    [Fact]
    public void AWriteAfterRecordBelongsToTheNextTick()
    {
        using var game = new Game();
        using var buffer = new RewindBuffer(game.Players, 20).Keep(game.Bag);
        for (var t = 1; t <= 5; t++) { game.Bag[7] = t; buffer.Record(); }
        game.Bag[7] = 99;
        buffer.GoTo(3); buffer.Return();
        Assert.Equal(99, game.Bag[7]);
        buffer.Record();
        buffer.GoTo(5);
        Assert.Equal(5, game.Bag[7]);
    }

    [Fact]
    public void ParamsSwappedInThePastGetThePresentsValues()
    {
        using var game = new Game();
        var first = new ParamTable(3, 2, 300); using var second = new ParamTable(3, 2, 300);
        game.Players.Params = first.Rows;
        using var buffer = new RewindBuffer(game.Players, 100);
        for (var t = 1; t <= 20; t++) { first.ValuesOf(7)[1] = t; game.Step(false); buffer.Record(); }
        buffer.GoTo(10);
        game.Players.Params = second.Rows; first.Dispose();
        buffer.Return();
        Assert.Equal(20, second.ValuesOf(7)[1]);
    }

    [Fact]
    public void AKindColumnMadeLaterIsKeptBesideAnArrayOfTheSameType()
    {
        using var game = new Game();
        using var buffer = new RewindBuffer(game.Players, 100).Keep(game.Bag);
        for (var t = 1; t <= 20; t++) { game.Kinds.Column<int>()[5] = t; game.Step(false); buffer.Record(); }
        buffer.GoTo(10);
        Assert.Equal(10, game.Kinds.Column<int>()[5]);
    }

    [Fact]
    public void ARollbackEveryTickMatchesAGameThatNeverWentBack()
    {
        using var game = new Game(); using var pure = new Game();
        pure.Players.KeepHandovers = true;
        using var buffer = new RewindBuffer(game.Players, 45).Keep(game.Tallies).Keep(game.Bag);
        var asks = new List<(int, ushort, ushort)>[400]; var r = new Random(9);
        for (var i = 0; i < 400; i++) { asks[i] = []; for (var n = r.Next(5); n > 0; n--) asks[i].Add((r.Next(Rows), (ushort)r.Next(1, 4), (ushort)r.Next(3))); }
        void One(Game g, int t) { foreach (var (e, l, at) in asks[t]) if (at == 2) g.Players.StopAll(e); else g.Players.Start(e, l, at); g.Step(false); }
        for (var t = 0; t < 400; t++) One(pure, t);
        for (var t = 0; t < 400; t++)
        {
            One(game, t); buffer.Record();
            var back = Math.Min(buffer.Latest, r.Next(30, 41));
            buffer.GoTo(Math.Max(buffer.Oldest, buffer.Latest - back - r.Next(5))); 
            var at = (int)(buffer.Latest - back);
            Assert.True(buffer.Again(at, () => { One(game, at++); buffer.Record(); }));
        }
        Same(pure.Look(), game.Look());
        Assert.Equal(pure.Players.PlayingWords, game.Players.PlayingWords);
        for (var e = 0; e < Rows; e++) { pure.Players.Settle(e); game.Players.Settle(e); Assert.Equal(new Span<Playback>(pure.Players.SlotsOf(e), pure.Players.SlotCountOf(e)).ToArray(), new Span<Playback>(game.Players.SlotsOf(e), game.Players.SlotCountOf(e)).ToArray()); }
    }

    [Fact]
    public void DisposingTheBufferLeavesTheGameAsItWas()
    {
        using var game = new Game(); using var pure = new Game();
        for (var t = 0; t < 30; t++) { game.Step(); pure.Step(); }
        using (var b = new RewindBuffer(game.Players, 45).Keep(game.Tallies).Keep(game.Bag)) { for (var t = 0; t < 30; t++) { game.Step(); pure.Step(); b.Record(); if (t % 3 == 0) { b.GoTo(b.Oldest); b.Return(); } } b.GoTo(3); }
        for (var t = 0; t < 30; t++) { game.Step(); pure.Step(); }
        Same(pure.Look(), game.Look());
    }

    [Fact]
    public void ReturnSaysSoWhenTheGamePlayedOnInThePastWithAnotherLibrary()
    {
        using var game = new Game();
        using var buffer = new RewindBuffer(game.Players, 20).Keep(game.Tallies);
        Play(game, buffer, 15);
        buffer.GoTo(4);
        game.Reload();
        game.Step();
        Assert.Throws<InvalidOperationException>(buffer.Return);
        Assert.True(buffer.Looking);
        buffer.Resume();
        Assert.Equal((4L, 4L, false), (buffer.Now, buffer.Oldest, buffer.Looking));
        var seen = Play(game, buffer, 5);
        Assert.True(buffer.GoTo(buffer.Latest - 2));
        Assert.Equal(seen[3].Item1, game.Tallies);
    }

    [Fact]
    public void AStartAfterRecordBelongsToTheNextTick()
    {
        using var game = new Game();
        using var buffer = new RewindBuffer(game.Players, 20).Keep(game.Tallies).Keep(game.Bag);
        var seen = Play(game, buffer, 6);
        game.Players.Start(5, 1, 0);
        game.Bag[5] = 40;
        Assert.True(buffer.GoTo(2));
        Same(seen[2], game.Look());
        buffer.Return();
        Assert.Equal(40, game.Bag[5]);
        game.Bag[5]++;
        Assert.True(buffer.GoTo(4));
        buffer.Return();
        Assert.Equal(41, game.Bag[5]);
        game.Step(false);
        buffer.Record();
        var after = game.Look();
        Assert.True(buffer.GoTo(6));
        Same(seen[6], game.Look());
        buffer.Return();
        Same(after, game.Look());
    }

    [Fact]
    public void ATableThatIsGoneIsNamed()
    {
        var game = new Game();
        using var buffer = new RewindBuffer(game.Players, 20);
        Play(game, buffer, 3);
        game.Dispose();
        Assert.Throws<ObjectDisposedException>(buffer.Record);
        Assert.Throws<ObjectDisposedException>(() => buffer.GoTo(1));
    }

    [Fact]
    public void ReturnSaysSoWhenTheParamsInThePastGotAnotherShape()
    {
        using var game = new Game();
        using var first = new ParamTable(3, 2, 300);
        using var second = new ParamTable(3, 4, 300);
        game.Players.Params = first.Rows;
        using var buffer = new RewindBuffer(game.Players, 100);
        for (var t = 1; t <= 20; t++) { first.ValuesOf(7)[1] = t; game.Step(false); buffer.Record(); }
        Assert.True(buffer.GoTo(10));
        game.Players.Params = second.Rows;
        Assert.Throws<InvalidOperationException>(buffer.Return);
        buffer.Resume();
        Assert.Equal((10L, false), (buffer.Latest, buffer.Looking));
        for (var t = 11; t <= 15; t++) { second.ValuesOf(7)[1] = t; game.Step(false); buffer.Record(); }
        Assert.True(buffer.GoTo(12));
        Assert.Equal(12, second.ValuesOf(7)[1]);
    }

    [Fact]
    public void AnotherKindStoreStartsTheHistoryAgain()
    {
        using var game = new Game();
        using var buffer = new RewindBuffer(game.Players, 50).Keep(game.Tallies);
        game.Kinds.Column<int>()[5] = 7;
        Play(game, buffer, 10);
        Assert.Contains("Int32", buffer.Kept);
        Assert.True(buffer.GoTo(4));
        game.Replace();
        Assert.Throws<InvalidOperationException>(buffer.Return);
        buffer.Resume();
        Assert.DoesNotContain("Int32", buffer.Kept);
        var column = game.Kinds.Column<int>();
        for (var t = 1; t <= 10; t++) { column[5] = 100 + t; game.Step(false); buffer.Record(); }
        Assert.Single(buffer.Kept, "Int32");
        Assert.True(buffer.GoTo(buffer.Latest - 4));
        Assert.Equal(106, game.Kinds.Column<int>()[5]);
    }
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void APlayingBitChangedInThePastIsPutRight(bool packed, bool throughTheKinds)
    {
        using var game = new Game(packed);
        using var buffer = new RewindBuffer(game.Players, 100);
        var bits = new List<ulong[]> { Playing(game) };
        for (var t = 0; t < 60; t++)
        {
            game.Players.Start(t * 7 % Rows, (ushort)(1 + t % 3));
            if (t > 40) game.Players.StopAll((t - 3) * 7 % Rows);
            game.Step(false);
            buffer.Record();
            bits.Add(Playing(game));
        }
        for (var e = 0; e < Rows; e++)
        {
            Assert.True(buffer.GoTo(45));
            Assert.True(buffer.Back());
            (throughTheKinds ? game.Kinds.Playing : game.Players.Playing)[e >> 6] ^= 1ul << e;
            Assert.True(buffer.Back());
            Assert.Equal(bits[43], Playing(game));
            buffer.Return();
            Assert.Equal(bits[60], Playing(game));
        }
    }

    static ulong[] Playing(Game game) => new Span<ulong>(game.Players.PlayingBits, game.Players.PlayingWords).ToArray();

    [Theory]
    [InlineData(1.5)]
    [InlineData(0.5)]
    public void LookingBackWithAByteLimitKeepsTheHistory(double room)
    {
        using var game = new Game();
        var big = new int[100_000];
        long still;
        using (var empty = new RewindBuffer(game.Players, 200).Keep(big)) still = empty.NativeBytes;
        var limit = still + 200_000 + (long)(room * big.Length * sizeof(int));
        using var buffer = new RewindBuffer(game.Players, 200, limit).Keep(big);
        for (var t = 1; t <= 100; t++) { big[t]++; buffer.Record(); }
        for (var t = 101; t <= 150; t++)
        {
            for (var n = 1; n <= 4; n++)
            {
                Assert.True(buffer.Back());
                Assert.Equal((1, 0), (big[t - 1 - n], big[t - n]));
                Assert.InRange(buffer.NativeBytes, 0, limit);
            }
            buffer.Return();
            big[t]++;
            buffer.Record();
        }
        Assert.Equal((0L, 150L), (buffer.Oldest, buffer.Latest));
    }

    [Fact]
    public void LookingBackLeavesAsManyTicksUnderAByteLimitAsNotLooking()
    {
        var (looked, stayed) = (Oldest(true), Oldest(false));
        for (var t = 0; t < looked.Length; t++) Assert.InRange(looked[t], stayed[t] - 20, stayed[t] + 20);
        Assert.InRange(stayed[^1], 20, 190);

        static long[] Oldest(bool look)
        {
            using var game = new Game();
            var big = new int[100_000];
            long still;
            using (var empty = new RewindBuffer(game.Players, 2000).Keep(big)) still = empty.NativeBytes;
            var limit = still + 2L * big.Length * sizeof(int);
            using var buffer = new RewindBuffer(game.Players, 2000, limit).Keep(big);
            var oldest = new long[200];
            for (var t = 0; t < oldest.Length; t++)
            {
                for (var n = 0; n < 300; n++) big[(t * 300 + n) * 97 % big.Length]++;
                buffer.Record();
                oldest[t] = buffer.Oldest;
                Assert.InRange(buffer.NativeBytes, 0, limit);
                if (look) { buffer.Back(2); buffer.Back(); buffer.Return(); }
            }
            return oldest;
        }
    }

    [Fact]
    public void ParamsThatAppearRightBeforeLookingStartTheHistoryAgain()
    {
        using var game = new Game();
        using var first = new ParamTable(3, 2, 300);
        using var buffer = new RewindBuffer(game.Players, 100).Keep(game.Bag);
        for (var t = 1; t <= 50; t++) { game.Bag[5] = t; game.Step(false); buffer.Record(); }
        game.Players.Params = first.Rows;
        Assert.False(buffer.GoTo(10));
        Assert.Equal((50, 50L, false), (game.Bag[5], buffer.Oldest, buffer.Looking));
        for (var t = 51; t <= 60; t++) { first.ValuesOf(7)[1] = game.Bag[5] = t; game.Step(false); buffer.Record(); }
        Assert.True(buffer.GoTo(55));
        Assert.Equal((55, 55), (game.Bag[5], first.ValuesOf(7)[1]));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NonemptyParamsAppearingWhileLookingCannotReturnToAbsentHistory(bool grow)
    {
        using var game = new Game();
        using var table = new ParamTable(3, 2, grow ? 0 : 300);
        var layout = table.AddLayout([0, 1]);
        if (grow) game.Players.Params = table.Rows;
        game.Players.Start(7, 1);
        using var buffer = new RewindBuffer(game.Players, 100).Keep(game.Bag);
        for (var t = 1; t <= 20; t++) { game.Bag[5] = t; game.Step(false); buffer.Record(); }
        Assert.True(buffer.GoTo(10));
        var shown = game.Players.TickOf(7, 1);
        if (grow) table.Resize(300);
        else game.Players.Params = table.Rows;
        table.SetLayout(7, layout);
        table.ValuesOf(7)[1] = 777;

        Assert.False(buffer.GoTo(8));
        Assert.Throws<InvalidOperationException>(buffer.Return);
        Assert.Equal((10L, 20L, 0L, true), (buffer.Now, buffer.Latest, buffer.Oldest, buffer.Looking));
        Assert.Equal((10, shown, 777, 1), (game.Bag[5], game.Players.TickOf(7, 1), table.ValuesOf(7)[1], table.Rows.Bound));
        buffer.Resume();
        Assert.Equal((10L, 10L, 10L, false), (buffer.Now, buffer.Latest, buffer.Oldest, buffer.Looking));
        Assert.Equal(777, table.ValuesOf(7)[1]);
        for (var t = 11; t <= 15; t++) { game.Bag[5] = table.ValuesOf(7)[1] = t; game.Step(false); buffer.Record(); }
        Assert.True(buffer.GoTo(12));
        Assert.Equal((12, 12), (game.Bag[5], table.ValuesOf(7)[1]));
        buffer.Return();
        Assert.Equal((15, 15), (game.Bag[5], table.ValuesOf(7)[1]));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void RemovedParamsStartHistoryAgainWithoutWritingTheDetachedTable(bool empty, bool record)
    {
        using var game = new Game();
        using var first = new ParamTable(3, 2, 300);
        using var zero = new ParamTable(3, 2, 0);
        using var next = new ParamTable(3, 2, 300);
        game.Players.Params = first.Rows;
        game.Players.Start(7, 1);
        using var buffer = new RewindBuffer(game.Players, 100).Keep(game.Bag);
        for (var t = 1; t <= 20; t++) { game.Bag[5] = first.ValuesOf(7)[1] = t; game.Step(false); buffer.Record(); }
        game.Players.Params = empty ? zero.Rows : default;
        first.ValuesOf(7)[1] = 999;
        if (record) { game.Bag[5] = 21; game.Step(false); buffer.Record(); }
        var now = buffer.Latest;
        var shown = game.Players.TickOf(7, 1);
        Assert.False(buffer.GoTo(10));
        Assert.Equal((int)now, game.Bag[5]);
        Assert.Equal(shown, game.Players.TickOf(7, 1));
        Assert.Equal(999, first.ValuesOf(7)[1]);
        Assert.Equal((now, now, false), (buffer.Now, buffer.Latest, buffer.Looking));
        Assert.InRange(buffer.Oldest, 20, now);
        game.Players.Params = next.Rows;
        for (var t = (int)now + 1; t <= now + 3; t++) { game.Bag[5] = next.ValuesOf(7)[1] = t; game.Step(false); buffer.Record(); }
        Assert.True(buffer.GoTo(now + 2));
        Assert.Equal(((int)now + 2, (int)now + 2), (game.Bag[5], next.ValuesOf(7)[1]));
        buffer.Return();
        Assert.Equal((999, (int)now + 3), (first.ValuesOf(7)[1], next.ValuesOf(7)[1]));
        game.Players.Params = default;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NoRowsAndAnEmptyParamTableHaveTheSameRecordedSize(bool attach)
    {
        using var game = new Game();
        using var zero = new ParamTable(3, 2, 0);
        if (!attach) game.Players.Params = zero.Rows;
        using var buffer = new RewindBuffer(game.Players, 100).Keep(game.Bag);
        for (var t = 1; t <= 20; t++) { game.Bag[5] = t; game.Step(false); buffer.Record(); }
        Assert.True(buffer.GoTo(10));
        game.Players.Params = attach ? zero.Rows : default;
        Assert.True(buffer.GoTo(8));
        Assert.Equal(8, game.Bag[5]);
        buffer.Return();
        Assert.Equal((20, 0L, false), (game.Bag[5], buffer.Oldest, buffer.Looking));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SameTickDetachAndReattachOnlyStartsFreshHistoryIfObserved(bool observe)
    {
        using var game = new Game();
        using var first = new ParamTable(3, 2, 300);
        using var second = new ParamTable(3, 2, 300);
        var a = first.AddLayout([0, 1]);
        var b = second.AddLayout([0, 1]);
        first.SetLayout(7, a);
        game.Players.Params = first.Rows;
        using var buffer = new RewindBuffer(game.Players, 100).Keep(game.Bag);
        for (var t = 1; t <= 20; t++)
        {
            first.SetLayout(130, t % 2 == 0 ? a : 0);
            game.Bag[5] = first.ValuesOf(7)[1] = t;
            first.ValuesOf(130)[0] = 1000 + t;
            game.Step(false);
            buffer.Record();
        }

        game.Players.Params = default;
        first.ValuesOf(7)[1] = 999;
        first.ValuesOf(130)[0] = 1111;
        if (observe)
        {
            Assert.False(buffer.GoTo(9));
            Assert.Equal((20L, 20L, false), (buffer.Oldest, buffer.Now, buffer.Looking));
        }
        second.SetLayout(130, b);
        second.ValuesOf(7)[1] = 777;
        second.ValuesOf(130)[0] = 888;
        game.Players.Params = second.Rows;

        if (observe)
        {
            Assert.True(buffer.GoTo(20));
            Assert.False(buffer.GoTo(9));
            Assert.Equal(20L, buffer.Oldest);
        }
        else
        {
            Assert.True(buffer.GoTo(9));
            Assert.Equal((9, 9, 1009, a, 0, 1), (game.Bag[5], second.ValuesOf(7)[1], second.ValuesOf(130)[0], second.Rows.Header->Layouts[7], second.Rows.Header->Layouts[130], second.Rows.Bound));
            Assert.Equal(0L, buffer.Oldest);
            buffer.Return();
        }

        Assert.Equal((20, 777, 888, 0, b, 1), (game.Bag[5], second.ValuesOf(7)[1], second.ValuesOf(130)[0], second.Rows.Header->Layouts[7], second.Rows.Header->Layouts[130], second.Rows.Bound));
        second.SetLayout(7, b);
        game.Bag[5] = second.ValuesOf(7)[1] = 21;
        game.Step(false);
        buffer.Record();
        second.SetLayout(130, 0);
        game.Bag[5] = second.ValuesOf(7)[1] = 22;
        game.Step(false);
        buffer.Record();
        Assert.True(buffer.GoTo(21));
        Assert.Equal((21, 21, 888, b, b, 2), (game.Bag[5], second.ValuesOf(7)[1], second.ValuesOf(130)[0], second.Rows.Header->Layouts[7], second.Rows.Header->Layouts[130], second.Rows.Bound));
        buffer.Return();
        Assert.Equal((22, 22, 888, b, 0, 1), (game.Bag[5], second.ValuesOf(7)[1], second.ValuesOf(130)[0], second.Rows.Header->Layouts[7], second.Rows.Header->Layouts[130], second.Rows.Bound));
        Assert.Equal((999, 1111, a, a, 2), (first.ValuesOf(7)[1], first.ValuesOf(130)[0], first.Rows.Header->Layouts[7], first.Rows.Header->Layouts[130], first.Rows.Bound));
    }

}
