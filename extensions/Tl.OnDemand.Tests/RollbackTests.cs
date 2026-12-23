using Arena;
using Tl;
using Tl.Gen.Tlb;
using Xunit;

namespace Tl.OnDemand.Tests;

public sealed unsafe class RollbackTests
{
    public static TheoryData<int> Seeds() => DifferentialTests.Seeds(1, 12);

    static byte[] Bits<T>(T value) where T : unmanaged => new ReadOnlySpan<byte>(&value, sizeof(T)).ToArray();

    static List<(ushort, ushort, PlaybackFlags)> Playing(OnDemandTable<OreView> table, int entity)
    {
        var slots = new Playback[PlaybackTable.MaxSlots];
        return slots.Take(table.Slots(entity, slots)).Select(static s => (s.Timeline, s.Tick, s.Flags)).ToList();
    }

    static byte[] Digs(Random random, int lines)
    {
        var made = new List<TypedTimeline>();
        for (var i = 0; i < lines; i++)
        {
            var duration = 2 + random.Next(40);
            var loops = random.Next(3) == 0;
            (int, int) Range()
            {
                int a = random.Next(duration), b = random.Next(duration);
                return (Math.Min(a, b), Math.Max(a, b) + 1);
            }
            var (start, end) = Range();
            var line = Libraries.Line(duration, loops, !loops && random.Next(2) == 0 ? $"line{1 + random.Next(lines)}" : null, (start, end, new BiteClip { Damage = (byte)random.Next(1, 90) }));
            (start, end) = Range();
            line.Tracks.AddRange(Libraries.Line(duration, false, null, (start, end, new DigClip { Amount = random.Next(-3, 12) })).Tracks);
            (start, end) = Range();
            line.Tracks.AddRange(Libraries.Line(duration, false, null, (start, end, new OrbitClip { Speed = random.NextDouble(), Priority = random.Next(3) })).Tracks);
            line.Hold = !loops && line.Next == null && random.Next(3) == 0;
            made.Add(line);
        }
        made.Add(Libraries.Line(50, true, null, (0, 50, new DigClip { Amount = 77 })));
        return Libraries.Of([.. made]);
    }

    static Action<Requests> Edit(Random random, int lines, int longest)
    {
        var (line, at, key, speed, channel) = ((ushort)random.Next(1, lines + 1), (ushort)random.Next(longest), random.Next(2) == 0 ? (uint)random.Next(1, 5) : 0, (ushort)random.Next(70), (byte)random.Next(1, 4));
        return random.Next(12) switch
        {
            < 4 => r => r.Start(line, at, key),
            4 => r => r.SetSpeed(line, speed),
            5 => r => r.Reverse(line, at % 2 == 0),
            6 => r => r.StopInstance(key),
            7 => r => r.Seek(line, at),
            8 => r => { if (at % 3 == 0) r.Pause(line); else r.Resume(line); },
            9 => r => r.ReverseChannel(channel, at % 2 == 0),
            10 => r => r.SetChannelSpeed(channel, speed),
            _ => r => r.Stop(line),
        };
    }

    static void Compare<TRow>(int seed, bool digs) where TRow : unmanaged, IOnDemandRow
    {
        var random = new Random(seed);
        var lines = digs ? 8 : 24;
        var longest = digs ? 40 : new[] { 5, 60, 300, 2000 }[random.Next(4)];
        using var world = new TimelineWorld(digs ? Digs(random, lines) : Libraries.Random(new Shape(seed, Whole: false, Longest: longest, Channels: random.Next(3))));
        var entities = 1 + random.Next(6);
        using var plain = new OnDemandTable<TRow>(world, entities, 256, keepHandovers: seed % 2 == 0);
        using var busy = new OnDemandTable<TRow>(world, entities, 1 + random.Next(4), 1 + random.Next(20), seed % 2 == 0);
        var rare = new[] { 5, 60, 400 }[random.Next(3)];
        for (var tick = 0; tick < 1500; tick++)
        {
            if (random.Next(10) == 0)
            {
                var guess = 1 + random.Next(busy.RewindTicks);
                for (var i = 0; i < guess; i++)
                {
                    if (random.Next(2) == 0) Edit(random, lines, longest)(busy[random.Next(entities)]);
                    if (random.Next(3) == 0) busy.Write(random.Next(entities), default(TRow));
                    busy.Tick();
                    busy.Read<TRow>(random.Next(entities));
                }
                busy.Rewind(busy.Now - guess);
            }
            for (var n = random.Next(rare) == 0 ? random.Next(1, 5) : 0; n > 0; n--)
            {
                var (e, edit) = (random.Next(entities), Edit(random, lines, longest));
                edit(plain[e]);
                edit(busy[e]);
            }
            if (random.Next(rare) == 0)
            {
                var e = random.Next(entities);
                plain.Write(e, busy.Read<TRow>(e));
                busy.Write(e, busy.Read<TRow>(e));
            }
            plain.Tick();
            busy.Tick();
            for (var e = 0; e < entities; e++)
            {
                if (random.Next(4) == 0) busy.Read<TRow>(e, random.Next(60));
                if (random.Next(rare) == 0) Assert.True(Bits(plain.Read<TRow>(e)).AsSpan().SequenceEqual(Bits(busy.Read<TRow>(e))), $"{typeof(TRow).Name}: entity {e} differs after tick {tick}");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void ReadsAndDroppedGuessesNeverChangeALaterValueByOneBit(int seed)
        => Parallel.Invoke(() => Compare<ArenaView>(seed, false), () => Compare<PureView>(seed, false), () => Compare<PackView>(seed, false), () => Compare<PoseView>(seed, false), () => Compare<OreView>(seed, false), () => Compare<MixView>(seed, false), () => Compare<OreView>(seed, true));

    static void Travel<TRow>(int seed, bool digs) where TRow : unmanaged, IOnDemandRow
    {
        const int depth = 1000, length = 1500, entities = 5;
        var random = new Random(seed);
        var (lines, longest) = digs ? (8, 40) : (24, 400);
        using var world = new TimelineWorld(digs ? Digs(random, lines) : Libraries.Random(new Shape(seed, Whole: false, Longest: longest)));
        using var straight = new OnDemandTable<TRow>(world, entities, 1 + seed % 3, keepHandovers: seed % 2 == 0);
        using var table = new OnDemandTable<TRow>(world, entities, 1 + seed % 3, depth, seed % 2 == 0);
        var script = new List<(int Entity, Action<Requests>? Edit, TRow Value)>[length];
        var seen = new List<byte[]>[length + 1];
        List<byte[]> Look(OnDemandTable<TRow> from)
        {
            var all = new List<byte[]> { BitConverter.GetBytes(from.DroppedStarts) };
            var slots = new Playback[PlaybackTable.MaxSlots];
            for (var e = 0; e < entities; e++)
            {
                all.Add(Bits(from.Read<TRow>(e)));
                all.Add(System.Runtime.InteropServices.MemoryMarshal.AsBytes(slots.AsSpan(0, from.Slots(e, slots))).ToArray());
            }
            return all;
        }
        void Play(OnDemandTable<TRow> on)
        {
            foreach (var (entity, edit, value) in script[on.Now])
                if (edit != null) edit(on[entity]);
                else on.Write(entity, value);
            on.Tick();
        }
        void Check() => Assert.True(seen[table.Now].Zip(Look(table), static (a, b) => a.AsSpan().SequenceEqual(b)).All(static same => same), $"{typeof(TRow).Name}: tick {table.Now} differs from the run that never went back");
        for (var tick = 0; tick < length; tick++)
        {
            script[tick] = new();
            for (var n = random.Next(tick < 200 ? 3 : 12) == 0 ? random.Next(1, 4) : 0; n > 0; n--)
            {
                var entity = random.Next(entities);
                script[tick].Add(random.Next(6) == 0 ? (entity, null, straight.Read<TRow>(random.Next(entities))) : (entity, Edit(random, lines, longest), default));
            }
            seen[tick] = Look(straight);
            Play(straight);
        }
        seen[length] = Look(straight);
        while (table.Now < length) Play(table);
        for (var jump = 0; jump < 8; jump++)
        {
            table.Rewind(jump == 0 ? length - depth : table.Now - random.Next(1, table.Now - (length - depth) + 1));
            Check();
            for (var redo = jump % 3 == 0 ? length - table.Now : random.Next(length - table.Now); redo > 0; redo--)
            {
                Play(table);
                if (random.Next(8) == 0) Check();
            }
            if (table.Now == length - depth) Play(table);
        }
        while (table.Now < length) Play(table);
        for (var back = 1; back <= depth; back++)
        {
            table.Rewind(length - back);
            Check();
        }
        Assert.Throws<ArgumentOutOfRangeException>(() => table.Rewind(length - depth - 1));
        while (table.Now < length)
        {
            Play(table);
            Check();
        }
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void AThousandTicksBackAndForthMatchARunThatNeverWentBack(int seed)
        => Parallel.Invoke(() => Travel<ArenaView>(seed, false), () => Travel<PureView>(seed, false), () => Travel<PackView>(seed, false), () => Travel<PoseView>(seed, false), () => Travel<OreView>(seed, false), () => Travel<MixView>(seed, false), () => Travel<OreView>(seed, true));

    [Theory]
    [MemberData(nameof(Seeds))]
    public void TicksThatThrowLeaveNoTrace(int seed)
    {
        var random = new Random(seed);
        const int lines = 8;
        using var world = new TimelineWorld(Digs(random, lines));
        var (entities, slots) = (1 + random.Next(8), 1 + random.Next(5));
        using var plain = new OnDemandTable<OreView>(world, entities, slots, keepHandovers: seed % 2 == 0);
        using var busy = new OnDemandTable<OreView>(world, entities, slots, random.Next(7), seed % 2 == 0);
        for (var tick = 0; tick < 600; tick++)
        {
            for (var n = random.Next(4) == 0 ? random.Next(1, 7) : 0; n > 0; n--)
            {
                var (e, edit) = (random.Next(entities), Edit(random, lines, 40));
                edit(plain[e]);
                plain.Tick();
                edit(busy[e]);
                busy.Tick();
            }
            for (var n = random.Next(4) == 0 ? random.Next(8) : -1; n >= 0; n--)
            {
                Edit(random, lines, 40)(busy[random.Next(entities)]);
                if (n != 0) continue;
                busy[random.Next(entities)].Start(lines + 1, 7);
                Assert.Equal("dug too late", Assert.Throws<InvalidOperationException>(busy.Tick).Message);
            }
            for (var e = 0; e < entities; e++)
            {
                Assert.Equal((plain.Now, plain.DroppedStarts), (busy.Now, busy.DroppedStarts));
                Assert.Equal(Playing(plain, e), Playing(busy, e));
                Assert.Equal(Bits(plain.Read<OreView>(e)), Bits(busy.Read<OreView>(e)));
            }
            plain.Tick();
            busy.Tick();
        }
    }

    [Fact]
    public void AKeyedLoopPlayedBackwardForgetsNoDueTick()
    {
        using var world = new TimelineWorld(Libraries.Single(7, true, (0, 7, new HeatClip { Rate = 0.1f })));
        using var clean = new OnDemandTable<ArenaView>(world, 1, rewindTicks: 8, keepHandovers: true);
        using var rolled = new OnDemandTable<ArenaView>(world, 1, rewindTicks: 8, keepHandovers: true);
        foreach (var table in new[] { clean, rolled })
        {
            table[0].Start(1, 0, 5);
            table.Tick();
            table[0].Reverse(1, true);
            for (var i = 0; i < 16; i++) table.Tick();
            for (var n = 0; n < 3; n++)
            {
                table.Write(0, new Rage { Level = n });
                for (var i = 0; i < 7; i++) table.Tick();
            }
        }
        rolled[0].Pause(1);
        rolled.Tick();
        rolled.Rewind(clean.Now);
        for (var i = 0; i < 400; i++)
        {
            clean.Tick();
            rolled.Tick();
            Assert.Equal(Bits(clean.Read<Heat>(0)), Bits(rolled.Read<Heat>(0)));
        }
    }

    [Fact]
    public void AWriteThatThrowsLeavesTheValue()
    {
        using var world = new TimelineWorld(Libraries.Of(Libraries.Line(100, true, null, (0, 100, new BiteClip { Damage = 1 })), Libraries.Line(100, true, null, (0, 5, new TollClip { By = 2 }), (5, 6, new TollClip { By = 0 }), (6, 100, new TollClip { By = 4 }))));
        using var table = new OnDemandTable<TollView>(world, 2, rewindTicks: 4);
        table[0].Start(1);
        table[0].Start(2);
        table[1].Start(1);
        for (var i = 0; i < 6; i++) table.Tick();
        for (var again = 0; again < 4; again++)
        {
            Assert.Throws<DivideByZeroException>(() => table.Write(0, new Life { Value = 50 }));
            Assert.Throws<DivideByZeroException>(() => table.Read<Purse>(0));
            Assert.Equal((-6, -6), (table.Read<Life>(0).Value, table.Read<Life>(1).Value));
        }
        table.Tick();
        table.Write(0, new Life { Value = 50 });
        Assert.Equal((50, 25), (table.Read<Life>(0).Value, table.Read<Purse>(0).Value));
    }

    [Fact]
    public void AReloadThatThrowsLeavesEveryValue()
    {
        byte[] Library(int duration) => Libraries.Of(Libraries.Line(duration, true, null, (0, 3, new BiteClip { Damage = 1 }), (3, duration, new BiteClip { Damage = 10 })), Libraries.Line(100, true, null, (0, 5, new TollClip { By = 2 }), (5, 6, new TollClip { By = 0 }), (6, 100, new TollClip { By = 4 })));
        using var world = new TimelineWorld(Library(100));
        using var table = new OnDemandTable<TollView>(world, 2, rewindTicks: 4);
        table[0].Start(1);
        table[1].Start(2);
        for (var i = 0; i < 6; i++) table.Tick();
        world.Reload(Library(60));
        for (var again = 0; again < 3; again++)
        {
            Assert.Throws<DivideByZeroException>(table.Tick);
            Assert.Equal((6, -33), (table.Now, table.Read<Life>(0).Value));
            Assert.Throws<ArgumentOutOfRangeException>(() => table.Rewind(3));
            Assert.Contains("call Tick before reading ahead", Assert.Throws<InvalidOperationException>(() => table.Read<Life>(0, 1)).Message);
        }
    }

    [Fact]
    public void EditingAnEntityThatWaitsForAHandoverKeepsTheTableSmall()
    {
        using var world = new TimelineWorld(Libraries.Of(Libraries.Line(4, false, "line2", (0, 1, new BiteClip { Damage = 1 })), Libraries.Line(60000, false, null, (0, 1, new BiteClip { Damage = 1 }))));
        using var table = new OnDemandTable<OreView>(world, 64, rewindTicks: 8, keepHandovers: true);
        for (var e = 0; e < 64; e++) table[e].Start(1);
        for (var i = 0; i < 50000; i++) table.Tick();
        for (var e = 0; e < 64; e++) table[e].Reverse(2, true);
        table.Tick();
        long before = 0;
        for (var i = 0; i < 2000; i++)
        {
            for (var e = 0; e < 64; e++) table[e].Pause(3);
            for (var n = 0; n < 5; n++) table.Tick();
            table.Rewind(table.Now - 4);
            if (i == 50) before = table.NativeBytes;
        }
        Assert.InRange(table.NativeBytes, 1, before);
    }

    [Fact]
    public void ATableAtTheLastTickItCanCountSaysSo()
    {
        using var world = new TimelineWorld(Libraries.Single(20, true, (0, 10, new HeatClip { Rate = 1 })));
        using var table = new OnDemandTable<ArenaView>(world, 1, rewindTicks: 8);
        typeof(OnDemandTable<ArenaView>).GetProperty("Now")!.SetValue(table, int.MaxValue);
        Assert.Contains("2,147,483,647 ticks", Assert.Throws<InvalidOperationException>(table.Tick).Message);
    }

    [Fact]
    public void AKindThatThrowsWhileLoadingIsNamed()
    {
        using var world = new TimelineWorld(Libraries.Of(Libraries.Line(9, true, null, (0, 9, new BiteClip { Damage = 1 })), Libraries.Line(9, true, null, (0, 5, new FeeClip { By = 2 }), (5, 6, new FeeClip { By = 0 }))));
        var refused = Assert.Throws<InvalidOperationException>(() => new OnDemandTable<TollView>(world, 1));
        Assert.Contains("Kind 'Arena.FeeKind' can't be worked out at tick 5 of timeline 2: ", refused.Message);
        Assert.IsType<DivideByZeroException>(refused.InnerException);
    }
}
