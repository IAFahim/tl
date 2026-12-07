using System.Reflection;
using System.Runtime.InteropServices;
using Xunit;

namespace Tl.Core.Tests;

public sealed unsafe class KindGlideTests
{
    const int Capacity = 512;

    sealed class KindLibrary : IDisposable
    {
        public readonly TimelineWorld World;
        public readonly PlaybackTable Players;
        public readonly KindStore Store;
        public readonly KindTables Tables;
        public readonly KindCalm Calm;
        readonly byte* _forward;
        readonly byte* _backward;
        readonly int* _start;

        public KindLibrary()
        {
            World = new TimelineWorld(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "kinds.tlib")));
            Players = new PlaybackTable(1);
            Store = new KindStore(World, Players);
            Tables = (KindTables)typeof(KindStore).GetField("_t", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(Store)!;
            var length = Math.Max(1, KindCalm.Length(in Tables));
            _forward = (byte*)NativeMemory.AllocZeroed((nuint)length);
            _backward = (byte*)NativeMemory.AllocZeroed((nuint)length);
            _start = (int*)NativeMemory.AllocZeroed((nuint)Math.Max(1, Tables.TimelineCount) * 4);
            Calm = KindCalm.Build(in Tables, _forward, _backward, _start);
        }

        public int Duration(int timeline) => (int)Tables.Timelines[timeline - 1].Duration;

        public bool Event(int timeline, int tick, int bit)
            => Tables.KindCount != 0 && Tables.Sec.Timelines[timeline - 1].KindMask != 0 && (Tables.Sec.EventBitsAt(Tables.Sec.Timelines + (timeline - 1), tick) & bit) != 0;

        public void Dispose()
        {
            NativeMemory.Free(_forward);
            NativeMemory.Free(_backward);
            NativeMemory.Free(_start);
            Store.Dispose();
            Players.Dispose();
            World.Dispose();
        }
    }

    struct RecordingRows : IKindRows
    {
        public bool HasMarker(ushort timeline, int window) => true;
        public List<string> Log;
        public KindEntry* Entries;
        public int Appended;
        public KindCrossing* Crossings;
        public KindProvenance* Provenance;
        public byte Route;

        public KindEntry* Append(int row, LibraryFeeder* feeder, KindProvenance provenance)
        {
            Log.Add("append " + row + " " + (nint)feeder);
            if (Provenance != null) Provenance[Appended] = provenance;
            Entries[Appended] = new KindEntry { Owner = Route };
            return Entries + Appended++;
        }

        Dictionary<(int, int), MotionHistory>? _history;
        public MotionHistory HistoryOf(int row, int slot) => _history?.GetValueOrDefault((row, slot)) ?? default;
        public void SetHistory(int row, int slot, in MotionHistory history)
        {
            if (history.Empty) _history?.Remove((row, slot));
            else (_history ??= new())[(row, slot)] = history;
        }

        public void Purge(int row, byte slot) => Log.Add("purge " + row + " " + slot);

        public KindCrossing* ReserveCrossings(int row, ushort length)
        {
            Log.Add("reserve " + row + " " + length);
            return Crossings;
        }

        public void Sampled(int row, ushort samples) { }
        public void ClearSlot(int row, int slot) { }

        public void Seal()
        {
            for (var i = 0; i < Appended; i++) Log.Add("entry " + *(ulong*)(Entries + i));
            Appended = 0;
        }
    }

    static RecordingRows Rows(KindCrossing* crossings, KindEntry* entries) => new() { Log = new List<string>(), Entries = entries, Crossings = crossings };

    static int Brute(KindLibrary library, int timeline, int tick, bool forward)
    {
        var duration = library.Duration(timeline);
        var steps = 0;
        for (var at = tick; steps < Horizon.Max; steps++)
        {
            var next = forward ? at + 1 : at - 1;
            if (next < 0 || next >= duration || library.Event(timeline, next, forward ? 1 : 2)) break;
            at = next;
        }
        return steps;
    }

    [Fact]
    public void AnAgedStopIsNotASyntheticBegin()
    {
        var step = new LibraryStep { WindowStart = 1, WindowEnd = 5 };
        Assert.True(KindScore.Synthetic(PlaybackFlags.Began, 2, &step, false));
        Assert.False(KindScore.Synthetic(PlaybackFlags.Stopping | PlaybackFlags.Began, 2, &step, false));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MissingPulseLookupUsesTheBakedEvents(bool omitBits)
    {
        using var library = new KindLibrary();
        var tables = library.Tables;
        var entries = stackalloc KindEntry[64];
        for (ushort id = 1; id <= tables.TimelineCount; id++)
        {
            var pulseBase = tables.PulseBase[id - 1];
            if (pulseBase < 0) continue;
            for (ushort tick = 1; tick < tables.Timelines[id - 1].Duration; tick++)
            {
                if ((tables.PulseBits[pulseBase + tick] & 1) == 0) continue;
                var original = new Playback { Timeline = id, Tick = (ushort)(tick - 1) };
                var expected = original;
                var rows = Rows(null, entries);
                Assert.True(KindRules.TickEntity(in tables, &expected, 1, ref rows, 0, 1));
                rows.Seal();
                var fallback = tables;
                if (omitBits) fallback.PulseBits = null;
                else fallback.PulseMasks = null;
                var actual = Rows(null, entries);
                Assert.True(KindRules.TickEntity(in fallback, &original, 1, ref actual, 0, 1));
                actual.Seal();
                Assert.NotEmpty(rows.Log);
                Assert.Equal(rows.Log, actual.Log);
                Assert.Equal(expected.Tick, original.Tick);
                return;
            }
        }
        Assert.Fail("The fixture has no forward pulse after tick zero.");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASpanAtZeroDoesNotCreateWrapHistoryWithAPartialPulseLookup(bool omitBits)
    {
        using var library = new KindLibrary();
        var tables = library.Tables;
        for (ushort id = 1; id <= tables.TimelineCount; id++)
        {
            var pb = tables.PulseBase[id - 1];
            if (tables.Timelines[id - 1].Loop == 0 ||
                !library.Event(id, 0, 1) || pb >= 0 && (tables.PulseBits[pb] & 1) != 0) continue;

            var fallback = tables;
            if (omitBits) fallback.PulseBits = null;
            else fallback.PulseMasks = null;
            var playback = new Playback { Timeline = id, Tick = (ushort)(library.Duration(id) - 1) };
            var rows = Rows(null, null);

            Assert.True(KindRules.TickEntity(in fallback, &playback, 1, ref rows, 0, 1));
            Assert.Equal(0, playback.Tick);
            Assert.Equal(PlaybackFlags.None, playback.Flags);
            Assert.True(rows.HistoryOf(0, 0).Empty);
            Assert.Empty(rows.Log);
            return;
        }
        Assert.Fail("The fixture has no span-only loop beginning at zero.");
    }

    [Theory]
    [InlineData(PlaybackFlags.Paused)]
    [InlineData(PlaybackFlags.Ended)]
    public void MotionHistoryDoesNotKeepAnInertSlotOnTheDueList(PlaybackFlags flags)
    {
        var playback = new Playback { Timeline = 1, Flags = flags | PlaybackFlags.HasSideState };
        var rows = Rows(null, null);
        var tables = new KindTables();
        Assert.False(KindRules.TickSlot(in tables, ref rows, 0, 0, &playback, 1));
        Assert.True(SlotWord.IsInert(*(ulong*)&playback));

        playback.Flags = PlaybackRules.Parked | PlaybackFlags.HasSideState;
        Assert.False(SlotWord.IsInert(*(ulong*)&playback));
    }

    [Fact]
    public void RatedPulsePreservesTheAdapterRouteAndUsesSeparateCrossingStorage()
    {
        using var library = new KindLibrary();
        var t = library.Tables;
        var slots = stackalloc Playback[2];
        var crossings = stackalloc KindCrossing[32];
        var entries = stackalloc KindEntry[64];
        var provenance = stackalloc KindProvenance[64];
        for (ushort id = 1; id <= t.TimelineCount; id++)
        {
            var first = t.PulseBase[id - 1];
            if (first < 0) continue;
            for (ushort tick = 1; tick + 1 < t.Timelines[id - 1].Duration; tick++)
            {
                if ((t.PulseBits[first + tick] & 1) == 0) continue;
                slots[0] = new Playback { Timeline = id, Tick = (ushort)(tick - 1), Rate = 32 };
                slots[1] = new Playback { Timeline = id, Tick = tick, Flags = PlaybackFlags.Paused };
                var rows = Rows(crossings, entries);
                rows.Route = 17;
                rows.Provenance = provenance;
                Assert.True(KindRules.TickEntity(in t, slots, 2, ref rows, 0, 1));
                Assert.Equal(id, slots[1].Timeline);
                Assert.Equal(tick, slots[1].Tick);
                Assert.Equal(PlaybackFlags.Paused, slots[1].Flags);
                Assert.Equal(tick + 1, crossings[1].Tick);
                Assert.Equal(1, crossings[1].Substep);
                Assert.True(rows.Appended > 0);
                for (var pulse = 0; pulse < rows.Appended; pulse++)
                {
                    Assert.Equal(17, entries[pulse].Owner);
                    Assert.Equal(1, provenance[pulse].Direction);
                    Assert.Equal(tick + provenance[pulse].Substep, provenance[pulse].Tick);
                }
                return;
            }
        }
        Assert.Fail("The fixture has no interior pulse for a two-tick crossing.");
    }

    [Fact]
    public void CalmTableEqualsABruteForceScanOfKindEventsForEveryTickAndDirection()
    {
        using var library = new KindLibrary();
        Assert.True(library.Tables.KindCount > 0);
        var tabled = 0;
        var edges = 0;
        for (var timeline = 1; timeline <= library.Tables.TimelineCount; timeline++)
            for (var tick = 0; tick < library.Duration(timeline); tick++)
                foreach (var forward in new[] { false, true })
                {
                    var slot = new Playback { Timeline = (ushort)timeline, Tick = (ushort)tick, Flags = forward ? PlaybackFlags.None : PlaybackFlags.Reverse };
                    var expected = Brute(library, timeline, tick, forward);
                    Assert.Equal((byte)expected, Horizon.OfKindRun(&slot, 1, in library.Tables, in library.Calm, 0, Horizon.Max));
                    Assert.Equal((byte)Brute(library, timeline, tick, !forward), Horizon.OfKindRun(&slot, 1, in library.Tables, in library.Calm, SlotWord.ReverseBit, Horizon.Max));
                    if (library.Calm.Start[timeline - 1] >= 0) tabled++;
                    if (expected < (forward ? library.Duration(timeline) - 1 - tick : tick)) edges++;
                }
        Assert.True(tabled > 0);
        Assert.True(edges > 0);
    }

    [Fact]
    public void KindFreeTablesFallBackToTheMotionHorizon()
    {
        using var library = new KindLibrary();
        var tables = library.Tables;
        tables.KindCount = 0;
        Assert.Equal(0, KindCalm.Length(in tables));
        var start = stackalloc int[tables.TimelineCount];
        byte none = 0;
        var calm = KindCalm.Build(in tables, &none, &none, start);
        var random = new Random(77);
        var slots = stackalloc Playback[6];
        for (var round = 0; round < 20_000; round++)
        {
            var count = random.Next(1, 7);
            for (var i = 0; i < count; i++) slots[i] = RandomSlot(random, library);
            var reverse = random.Next(2) == 0 ? 0ul : SlotWord.ReverseBit;
            var limit = random.Next(-1, 300);
            Assert.Equal(Horizon.OfRun(slots, count, tables.Timelines, tables.TimelineCount, reverse, limit), Horizon.OfKindRun(slots, count, in tables, in calm, reverse, limit));
        }
        Assert.Equal((byte)0, Horizon.OfKindRun(slots, 1, in tables, default, 0, Horizon.Max));
    }

    [Fact]
    public void StepsBeforeEdgeIsNotCappedAtTheHorizonWithoutATableRow()
    {
        var unrowed = default(KindCalm);
        Assert.Equal(699, unrowed.StepsBeforeEdge(0, 300, 1000, true));
        Assert.Equal(300, unrowed.StepsBeforeEdge(0, 300, 1000, false));
        var start = -1;
        var rowless = new KindCalm { Start = &start };
        Assert.Equal(699, rowless.StepsBeforeEdge(0, 300, 1000, true));
        Assert.Equal(300, rowless.StepsBeforeEdge(0, 300, 1000, false));
    }

    [Fact]
    public void EveryFlagByteAtEveryKindTickGlidesExactlyLikeTickEntityWithoutTouchingKindRows()
    {
        using var library = new KindLibrary();
        var slots = (Playback*)NativeMemory.AllocZeroed(Capacity * (nuint)sizeof(Playback));
        var expected = (Playback*)NativeMemory.AllocZeroed(Capacity * (nuint)sizeof(Playback));
        var expectedCrossings = stackalloc KindCrossing[Capacity * 16];
        var entries = (KindEntry*)NativeMemory.AllocZeroed(4096 * 8);
        try
        {
            var glides = 0;
            var fixedPoints = 0;
            var cases = 0;
            foreach (var stepDir in new[] { 1, -1 })
                for (var timeline = 1; timeline <= library.Tables.TimelineCount; timeline++)
                    for (var tick = 0; tick < library.Duration(timeline); tick++)
                        for (var flags = 0; flags < 256; flags++)
                            foreach (var rate in new byte[] { 0, 1, 16, 255 })
                            {
                                var start = new Playback { Timeline = (ushort)timeline, Tick = (ushort)tick, Channel = 0x5A, Flags = (PlaybackFlags)flags, Rate = rate, Phase = (byte)(rate == 0 ? 0 : 7) };
                                var word = *(ulong*)&start;
                                var reverse = SlotWord.WorldReverse(stepDir > 0);
                                slots[0] = start;
                                expected[0] = start;
                                var rows = Rows(expectedCrossings, entries);
                                if (SlotWord.IsInert(word))
                                {
                                    Assert.False(KindRules.TickEntity(in library.Tables, expected, 1, ref rows, 0, stepDir));
                                    rows.Seal();
                                    Assert.Empty(rows.Log);
                                    Assert.Equal(word, *(ulong*)expected);
                                    expected[0] = start;
                                    fixedPoints++;
                                }
                                var horizon = Horizon.OfKindRun(slots, 1, in library.Tables, in library.Calm, reverse, Horizon.Max);
                                for (var step = 0; step < horizon; step++)
                                {
                                    Assert.True(KindRules.TickEntity(in library.Tables, expected, 1, ref rows, 0, stepDir));
                                    GlideKernel.RunScalar((ulong*)slots, 1, reverse);
                                    rows.Seal();
                                    Assert.Empty(rows.Log);
                                    Assert.Equal(*(ulong*)expected, *(ulong*)slots);
                                    glides++;
                                }
                                cases++;
                            }
            Assert.True(cases > 10_000);
            Assert.True(glides > 1000);
            Assert.True(fixedPoints > 1000);
        }
        finally
        {
            NativeMemory.Free(slots);
            NativeMemory.Free(expected);
            NativeMemory.Free(entries);
        }
    }

    static Playback RandomSlot(Random random, KindLibrary library)
    {
        var timeline = random.Next(8) == 0 ? 0 : random.Next(1, library.Tables.TimelineCount + 1);
        var duration = timeline == 0 ? 1 : library.Duration(timeline);
        var tick = random.Next(4) switch
        {
            0 => 0,
            1 => duration - 1,
            _ => random.Next(duration),
        };
        var flags = random.Next(10) switch
        {
            < 5 => PlaybackFlags.None,
            < 7 => PlaybackFlags.Reverse,
            7 => PlaybackFlags.Paused | (PlaybackFlags)(random.Next(2)),
            _ => (PlaybackFlags)random.Next(256),
        };
        var rate = random.Next(8) == 0 ? (byte)new[] { 1, 8, 16, 40, 255 }[random.Next(5)] : (byte)0;
        return new Playback { Timeline = (ushort)timeline, Tick = (ushort)tick, Channel = (byte)random.Next(3), Flags = flags, Rate = rate, Phase = rate == 0 ? (byte)0 : (byte)random.Next(16) };
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(7)]
    [InlineData(255)]
    public void RandomKindRunsGlideLikeTheEdgeLawAcrossRequestsAndDirectionFlips(int limit)
    {
        using var library = new KindLibrary();
        var reference = (Playback*)NativeMemory.AllocZeroed(Capacity * (nuint)sizeof(Playback));
        var referenceCrossings = stackalloc KindCrossing[Capacity * 16];
        var candidate = (Playback*)NativeMemory.AllocZeroed(Capacity * (nuint)sizeof(Playback));
        var candidateCrossings = stackalloc KindCrossing[Capacity * 16];
        var referenceEntries = (KindEntry*)NativeMemory.AllocZeroed(4096 * 8);
        var candidateEntries = (KindEntry*)NativeMemory.AllocZeroed(4096 * 8);
        try
        {
            var random = new Random(limit * 7919);
            var glides = 0;
            var edges = 0;
            for (var run = 0; run < 400; run++)
            {
                var count = random.Next(1, 7);
                NativeMemory.Clear(reference, Capacity * (nuint)sizeof(Playback));
                for (var i = 0; i < count; i++) reference[i] = RandomSlot(random, library);
                NativeMemory.Copy(reference, candidate, Capacity * (nuint)sizeof(Playback));
                var forward = true;
                var playing = true;
                byte horizon = 0;
                for (var tick = 0; tick < 600; tick++)
                {
                    if (random.Next(97) == 0)
                    {
                        forward = !forward;
                        horizon = 0;
                    }
                    if (random.Next(61) == 0)
                    {
                        var at = random.Next(count);
                        reference[at] = RandomSlot(random, library);
                        candidate[at] = reference[at];
                        horizon = 0;
                        playing = true;
                    }
                    if (!playing) continue;
                    var stepDir = forward ? 1 : -1;
                    var reverse = SlotWord.WorldReverse(forward);
                    var referenceRows = Rows(referenceCrossings, referenceEntries);
                    var candidateRows = Rows(candidateCrossings, candidateEntries);
                    var referenceLive = KindRules.TickEntity(in library.Tables, reference, count, ref referenceRows, 0, stepDir);
                    bool candidateLive;
                    if (horizon != 0)
                    {
                        horizon--;
                        for (var i = 0; i < count; i++) GlideKernel.RunScalar((ulong*)(candidate + i), 1, reverse);
                        candidateLive = true;
                        glides++;
                    }
                    else
                    {
                        candidateLive = KindRules.TickEntity(in library.Tables, candidate, count, ref candidateRows, 0, stepDir);
                        horizon = Horizon.OfKindRun(candidate, count, in library.Tables, in library.Calm, reverse, limit);
                        edges++;
                    }
                    referenceRows.Seal();
                    candidateRows.Seal();
                    Assert.Equal(referenceLive, candidateLive);
                    Assert.Equal(referenceRows.Log, candidateRows.Log);
                    Assert.True(new ReadOnlySpan<byte>(reference, Capacity * sizeof(Playback)).SequenceEqual(new ReadOnlySpan<byte>(candidate, Capacity * sizeof(Playback))));
                    playing = referenceLive;
                }
            }
            Assert.True(glides > 1000);
            Assert.True(edges > 1000);
        }
        finally
        {
            NativeMemory.Free(reference);
            NativeMemory.Free(candidate);
            NativeMemory.Free(referenceEntries);
            NativeMemory.Free(candidateEntries);
        }
    }
}
