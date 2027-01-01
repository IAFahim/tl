#if TLCORE21
using NativeMemory = Tl.NativeAlloc;
#else
using NativeMemory = System.Runtime.InteropServices.NativeMemory;
#endif
using Tl.TestSupport;
using Xunit;

namespace Tl.Core.Tests;

[Collection("GlideWorld")]
public sealed unsafe class PlaybackImageTests
{
    struct Clip { public int Value; }
    struct Track : IBlend<Clip>
    {
        public void Blend(in Clip first, in Clip second, float factor, out Clip result) => result = first;
    }

    static byte[] Library(int count = 6)
    {
        var parts = new LibraryPart[count];
        for (var i = 0; i < parts.Length; i++)
        {
            var baker = new DomainBaker().Track<Track, Clip>(default).Clip(0, 0, (uint)(9 + 7 * i), new Clip { Value = i });
            parts[i] = new() { Name = "T" + i, Tlb = (i % 2 == 0 ? baker.Looping() : baker).Bake() };
        }
        return LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
    }

    [Theory]
    [InlineData(50u, 100)]
    [InlineData(60u, 120)]
    [InlineData(120u, 240)]
    public void ProjectRateLoadsTwoSecondsAndReplaysEveryLogicalTick(uint rate, int ticks)
    {
        var tlb = new DomainBaker().Track<Track, Clip>(default).Clip(0, 0, 2 * rate, new Clip { Value = 1 }).Bake();
        var bytes = LibraryAssembler.Assemble([new() { Name = "Run", Tlb = tlb }], rate, LibrarySettings.Default);
        Assert.Equal(rate, System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(24)));
        using var world = new TimelineWorld(bytes);
        Assert.Equal((uint)ticks, world.View.Timelines[0].Duration);
        using var players = new PlaybackTable(1, 1, 0);
        using var image = new PlaybackImage();
        players.Start(0, 1);
        players.Save(image);
        for (var pass = 0; pass < 2; pass++)
        {
            players.Restore(image);
            for (var tick = 0; tick < ticks; tick++)
            {
                world.ApplyRequests(players);
                Assert.True(players.IsPlaying(0, 1));
                Assert.Equal(tick, players.SlotsOf(0)[0].Tick);
                world.Advance(players);
            }
            Assert.False(players.IsPlaying(0, 1));
        }
    }

    static uint Next(ref uint state)
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        return state;
    }

    static void Controls(PlaybackTable players, ref uint rng)
    {
        for (var e = 0; e < players.EntityCapacity; e++)
        {
            var roll = Next(ref rng);
            if (roll % 5 != 0) continue;
            var timeline = (ushort)(1 + (roll >> 8) % 6);
            var at = (ushort)((roll >> 16) % 30);
            switch ((roll >> 3) % 12)
            {
                case 0: players.Pause(e, timeline); break;
                case 1: players.Resume(e, timeline); break;
                case 2: players.Reverse(e, timeline, (at & 1) != 0); break;
                case 3: players.SetSpeed(e, timeline, (ushort)(8 + at)); break;
                case 4: players.Seek(e, timeline, at); break;
                case 5: players.Stop(e, timeline); break;
                case 6: players.Reset(e); break;
                default: players.Start(e, timeline, at); break;
            }
        }
    }

    static ulong Digest(PlaybackTable players)
    {
        var hash = TlStateHash.Begin();
        for (var e = 0; e < players.EntityCapacity; e++)
        {
            var slots = players.SlotsOf(e);
            hash.Int(players.SlotCountOf(e));
            for (var i = 0; i < players.SlotCountOf(e); i++)
            {
                var playback = slots[i];
                if (players.Frozen) LazyTicks.Shift(&playback, 1, players.Clock, players.Forward);
                hash.Lane(*(ulong*)&playback);
            }
        }
        for (var w = 0; w < players.PlayingWords; w++) hash.Lane(players.PlayingBits[w]);
        hash.Lane((ulong)players.DroppedStarts);
        return hash.Value;
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(255)]
    public void RestoreReplaysEveryStepExactlyThroughControlsSpillsAndTheLazyHorizon(int limit)
    {
        const int Steps = 400, At = 150;
        using var world = new TimelineWorld(Library());
        using var players = new PlaybackTable(130, 2, limit) { KeepHandovers = true };
        using var twin = new PlaybackTable(130, 2, limit) { KeepHandovers = true };
        using var image = new PlaybackImage();
        var digests = new ulong[Steps];
        uint rng = 0xC0FFEE12, twinRng = rng, savedRng = 0;
        var forward = true;
        var savedForward = true;
        var spilled = 0;
        var frozen = 0;
        for (var step = 0; step < Steps; step++)
        {
            if (step % 53 == 31) forward = !forward;
            Controls(players, ref rng);
            Controls(twin, ref twinRng);
            if (step == At)
            {
                players.Save(image);
                savedRng = rng;
                savedForward = forward;
            }
            foreach (var table in new[] { players, twin })
            {
                world.ApplyRequests(table);
                world.Advance(table, forward);
            }
            digests[step] = Digest(players);
            Assert.Equal(Digest(twin), digests[step]);
            for (var e = 0; e < players.EntityCapacity; e++) if (players.IsSpilled(e)) spilled++;
            if (players.Frozen) frozen++;
        }
        Assert.True(spilled > 0);
        Assert.True(limit == 0 || frozen > Steps / 4);
        Assert.True(image.Length > 0);
        for (var pass = 0; pass < 2; pass++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            players.Restore(image);
            if (pass == 1) Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
            rng = savedRng;
            forward = savedForward;
            for (var step = At; step < Steps; step++)
            {
                if (step != At)
                {
                    if (step % 53 == 31) forward = !forward;
                    Controls(players, ref rng);
                }
                world.ApplyRequests(players);
                world.Advance(players, forward);
                Assert.Equal(digests[step], Digest(players));
            }
        }
        var length = image.Length;
        var start = GC.GetAllocatedBytesForCurrentThread();
        players.Save(image);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - start);
        Assert.True(image.Length >= length / 2);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(64)]
    public void AnImageSavedBeforeTheFirstTickRestoresAndReplaysTheStraightRun(int limit)
    {
        const int Steps = 160, Later = 40;
        using var world = new TimelineWorld(Library());
        using var players = new PlaybackTable(70, 2, limit) { KeepHandovers = true };
        using var first = new PlaybackImage();
        using var later = new PlaybackImage();
        var digests = new ulong[Steps];
        var rngAfterControls = new uint[Steps];
        uint rng = 0x725A11u;
        for (var step = 0; step < Steps; step++)
        {
            Controls(players, ref rng);
            rngAfterControls[step] = rng;
            if (step == 0) players.Save(first);
            if (step == Later) players.Save(later);
            world.ApplyRequests(players);
            world.Advance(players);
            digests[step] = Digest(players);
        }
        Assert.NotEqual(digests[0], digests[Steps - 1]);
        foreach (var replayFrom in new[] { 0, Later, 0 })
        {
            players.Restore(first);
            if (replayFrom == Later) players.Restore(later);
            rng = rngAfterControls[replayFrom];
            for (var step = replayFrom; step < Steps; step++)
            {
                if (step != replayFrom) Controls(players, ref rng);
                world.ApplyRequests(players);
                world.Advance(players);
                Assert.Equal(digests[step], Digest(players));
            }
        }
        Assert.Same(world, players.Library);
    }

    [Fact]
    public void TheFirstRestoreOfAnImageThatNeedsMoreStorageAllocatesNoManagedMemory()
    {
        using var world = new TimelineWorld(Library());
        using var players = new PlaybackTable(64, 2);
        using var warm = new PlaybackImage();
        using var image = new PlaybackImage();
        for (var e = 0; e < players.EntityCapacity; e++) players.Start(e, (ushort)(1 + e % 6), (ushort)(e % 9));
        players.Save(warm);
        players.Save(image);
        world.ApplyRequests(players);
        world.Advance(players);
        var expected = Digest(players);
        Assert.Equal(0, First(warm, out _));
        Assert.Equal(0, First(image, out var digest));
        Assert.Equal(expected, digest);

        long First(PlaybackImage from, out ulong digest)
        {
            using var target = new PlaybackTable(64, 2);
            var before = GC.GetAllocatedBytesForCurrentThread();
            target.Restore(from);
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            world.ApplyRequests(target);
            world.Advance(target);
            digest = Digest(target);
            return allocated;
        }
    }

    struct ReservationAllocationStage
    {
        internal long Bytes;
        internal int NonzeroSamples;
        internal int NegativeSamples;
        internal int FirstPass;
        internal int FirstIndex;
    }

    static object? reservationAllocationControl;

    static void ReservationAllocationSample(ref ReservationAllocationStage stage, int pass, int index, ref long previous)
    {
        var current = GC.GetAllocatedBytesForCurrentThread();
        var delta = current - previous;
        previous = current;
        stage.Bytes += delta;
        if (delta < 0) stage.NegativeSamples++;
        if (delta == 0) return;
        if (stage.NonzeroSamples == 0)
        {
            stage.FirstPass = pass;
            stage.FirstIndex = index;
        }
        stage.NonzeroSamples++;
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(300)]
    public void ReservingAnyNumberOfBlocksKeepsTheirOrderAndAllocatesNoManagedMemory(int blocks)
    {
        using var image = new PlaybackImage();
        image.Begin(true);
        image.Of(1);
        image.End();
        Span<ReservationAllocationStage> stages = stackalloc ReservationAllocationStage[8];
        for (var i = 0; i < stages.Length; i++) stages[i] = default;
        var before = GC.GetAllocatedBytesForCurrentThread();
        var previous = before;
        for (var pass = 0; pass < 2; pass++)
        {
            image.Begin(false, true);
            ReservationAllocationSample(ref stages[0], pass, -1, ref previous);
            for (var i = 0; i < blocks; i++)
            {
                if (image.Acquire((nuint)(8 + 64 * i)) != null) Assert.Fail("reserving returned a block");
                ReservationAllocationSample(ref stages[1], pass, i, ref previous);
            }
            image.Begin(false);
            ReservationAllocationSample(ref stages[2], pass, -1, ref previous);
            for (var i = 0; i < blocks - pass; i++)
            {
                var block = (byte*)image.Acquire((nuint)(8 + 64 * i));
                ReservationAllocationSample(ref stages[3], pass, i, ref previous);
                if (new ReadOnlySpan<byte>(block, 8 + 64 * i).ContainsAnyExcept((byte)0)) Assert.Fail("a reserved block is not empty");
                ReservationAllocationSample(ref stages[4], pass, i, ref previous);
                new Span<byte>(block, 8 + 64 * i).Fill(0xA5);
                ReservationAllocationSample(ref stages[5], pass, i, ref previous);
                NativeMemory.AlignedFree(block);
                ReservationAllocationSample(ref stages[6], pass, i, ref previous);
            }
            image.ReleaseReservations();
            ReservationAllocationSample(ref stages[7], pass, -1, ref previous);
        }
        var after = GC.GetAllocatedBytesForCurrentThread();
        var allocated = after - before;
        var trailing = after - previous;
        long attributed = trailing;
        bool nonnegative = trailing >= 0;
        for (var i = 0; i < stages.Length; i++)
        {
            attributed += stages[i].Bytes;
            nonnegative &= stages[i].Bytes >= 0 && stages[i].NegativeSamples == 0;
        }

        if (allocated != 0 || attributed != allocated || !nonnegative)
        {
            ReservationAllocationStage idle = default, positive = default;
            var controlBefore = GC.GetAllocatedBytesForCurrentThread();
            var controlPrevious = controlBefore;
            ReservationAllocationSample(ref idle, 0, -1, ref controlPrevious);
            reservationAllocationControl = new byte[257];
            ReservationAllocationSample(ref positive, 0, 0, ref controlPrevious);
            var controlAfter = GC.GetAllocatedBytesForCurrentThread();
            GC.KeepAlive(reservationAllocationControl);
            reservationAllocationControl = null;

            var calibration = idle.Bytes == 0 && idle.NonzeroSamples == 0 &&
                positive.Bytes >= 257 && positive.NonzeroSamples == 1 &&
                positive.FirstPass == 0 && positive.FirstIndex == 0 &&
                controlAfter - controlPrevious == 0 && controlAfter - controlBefore == positive.Bytes;

            string[] names = ["reserve-begin", "reserve-acquire", "install-begin", "install-acquire",
                "zero-check", "poison-fill", "free-block", "release-reservations"];
            var report = new System.Text.StringBuilder();
            for (var i = 0; i < names.Length; i++)
            {
                var stage = stages[i];
                report.AppendLine($"{names[i]} bytes={stage.Bytes} samples={stage.NonzeroSamples} negative={stage.NegativeSamples} firstPass={stage.FirstPass} firstIndex={stage.FirstIndex}");
            }
            Assert.Fail($"RESERVATION_ALLOCATION blocks={blocks} allocated={allocated} attributed={attributed} trailing={trailing} " +
                $"calibrated={calibration} idle={idle.Bytes} positive={positive.Bytes} controlTotal={controlAfter - controlBefore}\n{report}");
        }
        Assert.Equal(0, allocated);
        Assert.Throws<InvalidOperationException>(() => { image.Acquire(8); });
    }

    [Fact]
    public void RestoreRefusesAnEmptyImageAndATableOfAnotherShape()
    {
        using var world = new TimelineWorld(Library());
        using var players = new PlaybackTable(8, 2) { KeepHandovers = true };
        using var other = new PlaybackTable(9, 2) { KeepHandovers = true };
        using var image = new PlaybackImage();
        Assert.Throws<InvalidOperationException>(() => players.Restore(image));
        players.Start(0, 1);
        world.ApplyRequests(players);
        world.Advance(players);
        players.Save(image);
        var saved = Digest(players);
        Assert.Throws<InvalidOperationException>(() => other.Restore(image));
        world.Advance(players);
        Assert.NotEqual(saved, Digest(players));
        players.Restore(image);
        Assert.Equal(saved, Digest(players));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RestoreRejectsAnotherLibraryBeforeWritingAnyState(bool reload)
    {
        var original = Library();
        var replacement = LibraryAssembler.Assemble(
            [new LibraryPart { Name = "replacement", Tlb = new DomainBaker().Track<Track, Clip>(default).Clip(0, 0, 20, new Clip { Value = 42 }).Bake() }],
            60, LibrarySettings.Default);
        using var world = new TimelineWorld(original);
        using var other = new TimelineWorld(replacement);
        using var players = new PlaybackTable(1) { KeepHandovers = true };
        using var image = new PlaybackImage();
        players.Start(0, 1);
        world.ApplyRequests(players);
        world.Advance(players);
        players.Save(image);
        world.Advance(players);
        if (reload) world.Reload(replacement);
        else other.Advance(players);
        var before = Digest(players);
        Assert.Throws<InvalidOperationException>(() => players.Restore(image));
        Assert.Equal(before, Digest(players));
    }

    [Fact]
    public void KindBackedRestoreRejectsAnotherWorldWithTheSameKindCount()
    {
        var original = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "kinds.tlib"));
        var replacement = (byte[])original.Clone();
        replacement[24] ^= 1;
        System.Security.Cryptography.SHA256.HashData(replacement.AsSpan(0, replacement.Length - 32), replacement.AsSpan(replacement.Length - 32));
        using var world = new TimelineWorld(original);
        using var other = new TimelineWorld(replacement);
        using var players = new PlaybackTable(1) { KeepHandovers = true };
        using var target = new PlaybackTable(1) { KeepHandovers = true };
        using var kinds = new KindStore(world, players);
        using var otherKinds = new KindStore(other, target);
        using var image = new PlaybackImage();
        Assert.Equal(kinds.KindCount, otherKinds.KindCount);
        Assert.True(kinds.KindCount > 0);
        players.Start(0, 1);
        world.Tick(players);
        players.Save(image);
        var before = Digest(target);
        Assert.Throws<InvalidOperationException>(() => target.Restore(image));
        Assert.Equal(before, Digest(target));
    }

    [Fact]
    public void KindBackedRestoreRejectsStaleImageBeforeRebuilding()
    {
        var original = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "kinds.tlib"));
        using var world = new TimelineWorld(original);
        using var players = new PlaybackTable(1) { KeepHandovers = true };
        using var kinds = new KindStore(world, players);
        using var image = new PlaybackImage();
        players.Start(0, 1);
        world.Tick(players);
        players.Save(image);
        var before = Digest(players);
        var kindCount = kinds.KindCount;
        world.Reload(Library());
        Assert.Throws<InvalidOperationException>(() => players.Restore(image));
        Assert.Equal(kindCount, kinds.KindCount);
        Assert.Equal(before, Digest(players));
    }

    [Fact]
    public void AKindBackedTableRefusesAnImageSavedBeforeAnyBindAndKeepsItsState()
    {
        using var world = new TimelineWorld(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "kinds.tlib")));
        using var neverTicked = new PlaybackTable(1) { KeepHandovers = true };
        using var players = new PlaybackTable(1) { KeepHandovers = true };
        using var kinds = new KindStore(world, players);
        using var image = new PlaybackImage();
        neverTicked.Start(0, 1);
        neverTicked.Save(image);
        players.Start(0, 1);
        world.Tick(players);
        var before = Digest(players);
        Assert.Throws<InvalidOperationException>(() => players.Restore(image));
        Assert.Equal(before, Digest(players));
        Assert.Same(world, players.Library);
    }

    [Theory]
    [InlineData(0UL, 0UL)]
    [InlineData(0UL, ulong.MaxValue)]
    public void KindBackedRestoreChecksRowCountsAndEntityMapping(ulong first, ulong second)
    {
        var bytes = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "kinds.tlib"));
        using var world = new TimelineWorld(bytes);
        using var players = new PlaybackTable(2) { KeepHandovers = true };
        using var target = new PlaybackTable(2) { KeepHandovers = true };
        using var image = new PlaybackImage();
        var section = world.View.Kinds;
        var names = Enumerable.Range(0, section.KindCount).Select(kind => world.View.Kinds.NameOf(kind)).ToArray();
        using var kinds = new KindStore(world, players, names, [ulong.MaxValue, 0]);
        using var otherKinds = new KindStore(world, target, names, [first, second]);
        players.Start(0, 1);
        world.Tick(players);
        players.Save(image);
        var before = Digest(target);
        Assert.Throws<InvalidOperationException>(() => target.Restore(image));
        Assert.Equal(before, Digest(target));
    }

    [Fact]
    public void KindBackedRestoreAcceptsAnotherTableWithTheSameEntityMapping()
    {
        var bytes = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "kinds.tlib"));
        using var world = new TimelineWorld(bytes);
        using var players = new PlaybackTable(1) { KeepHandovers = true };
        using var target = new PlaybackTable(1) { KeepHandovers = true };
        using var kinds = new KindStore(world, players);
        using var otherKinds = new KindStore(world, target);
        using var image = new PlaybackImage();
        players.Start(0, 1);
        world.Tick(players);
        players.Save(image);
        target.Restore(image);
        Assert.Equal(Digest(players), Digest(target));
    }

    [Fact]
    public void KindBackedRestoreKeepsTheReturnPointAndInstanceKeyInAFreshStore()
    {
        LibraryTimeline* timelines = stackalloc LibraryTimeline[]
        {
            new() { Id = 1, Next = 2, Duration = 2 },
            new() { Id = 2, Duration = 3 }
        };
        using var world = new TimelineWorld();
        world.AdoptView(new LibraryView { Timelines = timelines, TimelineCount = 2 });
        using var players = new PlaybackTable(1) { KeepHandovers = true };
        using var store = new KindStore(world, players);
        using var restored = new PlaybackTable(1) { KeepHandovers = true };
        using var fresh = new KindStore(world, restored);
        using var image = new PlaybackImage();
        players.Start(0, 1, 0, 71);
        for (var i = 0; i < 3; i++) world.Tick(players);
        Assert.Equal((2, 0, 71u), Observe(players));

        (int Timeline, int Tick, uint Key)[] RewindThenPlay(PlaybackTable table)
        {
            var trace = new (int, int, uint)[6];
            for (var i = 0; i < trace.Length; i++)
            {
                world.Tick(table, i >= 3);
                trace[i] = Observe(table);
            }
            return trace;
        }

        static (int Timeline, int Tick, uint Key) Observe(PlaybackTable table)
        {
            var slot = table.View.SlotOf(0, 0);
            return (slot->Timeline, slot->Tick, table.InstanceKeyOf(0, 0));
        }

        players.Save(image);
        var uninterrupted = RewindThenPlay(players);
        Assert.Equal([(2, 0, 71u), (1, 1, 71u), (1, 0, 71u), (1, 0, 71u), (1, 1, 71u), (2, 0, 71u)], uninterrupted);
        players.Restore(image);
        Assert.Equal(uninterrupted, RewindThenPlay(players));
        restored.Restore(image);
        Assert.Equal(uninterrupted, RewindThenPlay(restored));
        store.Dispose();
        using var recreated = new KindStore(world, players);
        players.Restore(image);
        Assert.Equal(uninterrupted, RewindThenPlay(players));
    }

    [Fact]
    public void LegacyImageAtTheNextReturnPointIsRejectedBeforeReservingStorage()
    {
        const System.Reflection.BindingFlags fields = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        LibraryTimeline* timelines = stackalloc LibraryTimeline[]
        {
            new() { Id = 1, Next = 2, Duration = 2 },
            new() { Id = 2, Duration = 3 }
        };
        using var world = new TimelineWorld();
        world.AdoptView(new LibraryView { Timelines = timelines, TimelineCount = 2 });
        using var source = new PlaybackTable(1) { KeepHandovers = true };
        using var store = new KindStore(world, source);
        using var target = new PlaybackTable(1) { KeepHandovers = true };
        using var targetStore = new KindStore(world, target);
        using var image = new PlaybackImage();
        source.Start(0, 1);
        for (var i = 0; i < 3; i++) world.Tick(source);
        Assert.Equal(((ushort)2, (ushort)0), (source.View.SlotOf(0, 0)->Timeline, source.View.SlotOf(0, 0)->Tick));
        Assert.Equal(0, store.KindCount);

        var history = (SparseRows<MotionHistory>)typeof(PlaybackTable).GetField("_history", fields)!.GetValue(source)!;
        ref var returnPoint = ref history.GetOrAdd(SparseRows.Key(0, 0));
        Assert.Equal((ushort)1, returnPoint.Predecessor);
        var storeEpoch = (ulong)typeof(KindStore).GetField("_epoch", fields)!.GetValue(store)!;
        returnPoint.Generation = (uint)storeEpoch;
        source.Save(image);
        *(long*)System.Reflection.Pointer.Unbox(typeof(PlaybackImage).GetField("_data", fields)!.GetValue(image)!) = source.EntityCapacity;
        var before = Digest(target);

        Assert.Throws<InvalidOperationException>(() => target.Restore(image));
        Assert.True(System.Reflection.Pointer.Unbox(typeof(PlaybackImage).GetField("_allocations", fields)!.GetValue(image)!) == null);
        Assert.Equal(before, Digest(target));
    }

    [Fact]
    public void AnInterruptedOverwriteInvalidatesThePreviousImage()
    {
        using var players = new PlaybackTable(1) { KeepHandovers = true };
        using var image = new PlaybackImage();
        players.Save(image);
        Assert.True(image.Length > 0);

        image.Begin(true);
        image.Of(17);
        Assert.Equal(0, image.Length);
        Assert.Throws<InvalidOperationException>(() => players.Restore(image));

        players.Save(image);
        players.Restore(image);
    }

    [Fact]
    public void RepublishingTheSameLibraryRejectsTheImageAndDropsTheReturnPoint()
    {
        LibraryTimeline* timelines = stackalloc LibraryTimeline[]
        {
            new() { Id = 1, Next = 2, Duration = 2 },
            new() { Id = 2, Duration = 3 }
        };
        var publication = new LibraryView { Timelines = timelines, TimelineCount = 2 };
        using var world = new TimelineWorld();
        world.AdoptView(publication);
        using var players = new PlaybackTable(1) { KeepHandovers = true };
        using var store = new KindStore(world, players);
        using var image = new PlaybackImage();
        players.Start(0, 1, 0, 71);
        for (var i = 0; i < 3; i++) world.Tick(players);
        Assert.Equal(2, players.View.SlotOf(0, 0)->Timeline);
        Assert.Equal(1, players.HistoryOf(0, 0).Predecessor);
        players.Save(image);

        world.AdoptView(publication);
        Assert.Throws<InvalidOperationException>(() => players.Restore(image));
        store.Sync(world);
        Assert.Throws<InvalidOperationException>(() => players.Restore(image));
        Assert.True(players.HistoryOf(0, 0).Empty);
        world.Tick(players, false);
        Assert.False(players.IsPlaying(0, 1));
    }

    [Fact]
    public void AWorldSwitchValidatesSlotsBeforeBindingToTheNewLibrary()
    {
        using var world = new TimelineWorld(Library());
        using var other = new TimelineWorld(Library(1));
        using var players = new PlaybackTable(1) { KeepHandovers = true };
        players.Start(0, 2);
        world.ApplyRequests(players);
        world.Advance(players);
        Assert.NotEqual(world.PlaybackEpoch, other.PlaybackEpoch);
        Assert.Throws<ArgumentException>(() => other.ApplyRequests(players));
        Assert.Same(world, players.Library);
        Assert.True(players.IsPlaying(0, 2));
    }
}
