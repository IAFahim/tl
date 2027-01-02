using Xunit;

namespace Tl.Core.Tests;

public unsafe class PlaybackRulesTests
{
    struct ListSlots : IPlaybackSlots
    {
        public uint[] Keys;
        public MotionHistory[] History;
        public uint InstanceKeyOf(int slot) => Keys[slot];
        public void SetInstanceKey(int slot, uint key) => Keys[slot] = key;
        public MotionHistory HistoryOf(int slot) => History[slot];
        public void SetHistory(int slot, in MotionHistory history) => History[slot] = history;
        public Playback[] Items;
        public int Count;
        public int Closed;
        public int Purged;
        public bool Pending;

        public int Length => Count;
        public ref Playback this[int index] => ref Items[index];
        public bool StartsPending => Pending;

        public bool TryAdd(in Playback playback)
        {
            if (Count == Items.Length) return false;
            Items[Count++] = playback;
            return true;
        }

        public bool Admit(ushort timeline) => true;

        public void Purge(int index) { if (Items[index].Timeline != 0) Purged++; }

        public void Close(int index)
        {
            Closed++;
            Items[index] = default;
            while (Count > 0 && Items[Count - 1].Timeline == 0) Count--;
        }
    }

    static readonly LibraryTimeline[] Timelines =
    {
        new() { Id = 1, Channel = 1, Loop = 1, Duration = 10 },
        new() { Id = 2, Channel = 1, Next = 1, Duration = 6 },
        new() { Id = 3, Channel = 2, Duration = 8 },
        new() { Id = 4, Duration = 4 },
    };

    static ListSlots Slots(int capacity = 4) => new() { Items = new Playback[capacity], Keys = new uint[capacity], History = new MotionHistory[capacity] };

    [Fact]
    public void UnkeyedStartsFillTheFirstVacancy()
    {
        var slots = Slots();
        Assert.True(Start(ref slots, 4));
        Assert.True(Start(ref slots, 4));
        Assert.True(Start(ref slots, 4));
        slots.Close(1);
        Assert.True(Start(ref slots, 4, 2));
        Assert.Equal(3, slots.Length);
        Assert.Equal(2, slots[1].Tick);
        Assert.Equal(PlaybackFlags.None, slots[1].Flags & PlaybackFlags.HasSideState);
    }

    static bool Start(ref ListSlots slots, ushort timeline, ushort at = 0)
    {
        fixed (LibraryTimeline* t = Timelines) return PlaybackRules.Start(ref slots, t, Timelines.Length, timeline, at, out _);
    }

    [Fact]
    public void KindFreeStepRewindsFourHandoversAndParksAtTheRememberedFloor()
    {
        var chain = stackalloc LibraryTimeline[6];
        for (ushort i = 0; i < 6; i++)
            chain[i] = new LibraryTimeline { Duration = 1, Next = i == 5 ? (ushort)0 : (ushort)(i + 2) };
        var playback = new Playback { Timeline = 1 };
        MotionHistory history = default;
        for (var i = 0; i < 5; i++)
            Assert.Equal(AdvanceResult.Kept, PlaybackRules.Step(ref playback, chain, 6, true, ref history));
        for (ushort timeline = 5; timeline >= 2; timeline--)
        {
            Assert.Equal(AdvanceResult.Kept, PlaybackRules.Step(ref playback, chain, 6, false, ref history));
            Assert.Equal(timeline, playback.Timeline);
        }
        Assert.Equal(AdvanceResult.Kept, PlaybackRules.Step(ref playback, chain, 6, false, ref history));
        Assert.Equal((ushort)2, playback.Timeline);
        Assert.Equal((ushort)0, playback.Tick);
        Assert.True(PlaybackRules.IsParked(playback.Flags));
    }

    [Fact]
    public void ResetAndStartClearAHostKeyIndependentlyOfPurge()
    {
        var slots = Slots();
        fixed (LibraryTimeline* timelines = Timelines)
        {
            PlaybackRules.Apply(ref slots, timelines, Timelines.Length, RequestOp.Start, 4, 0, 23);
            Assert.Equal(23u, slots.InstanceKeyOf(0));
            PlaybackRules.Apply(ref slots, timelines, Timelines.Length, RequestOp.Reset, 0, 0);
            Assert.Equal(0u, slots.InstanceKeyOf(0));
            slots.SetInstanceKey(0, 23);
            Assert.True(Start(ref slots, 4));
            PlaybackRules.Apply(ref slots, timelines, Timelines.Length, RequestOp.StopInstance, 0, 0, 23);
            Assert.Equal(0u, slots.InstanceKeyOf(0));
            Assert.True(PlaybackRules.IsPlaying(ref slots, 4));
        }
    }

    [Theory]
    [InlineData(RequestOp.Pause, 0)]
    [InlineData(RequestOp.Resume, 0)]
    [InlineData(RequestOp.Seek, 2)]
    [InlineData(RequestOp.Reverse, 1)]
    [InlineData(RequestOp.Speed, 32)]
    public void AControlWithAnInstanceKeyReachesThatInstanceAlone(RequestOp op, int at)
    {
        var slots = Slots();
        fixed (LibraryTimeline* timelines = Timelines)
        {
            foreach (var key in new uint[] { 23, 0, 24 }) PlaybackRules.Apply(ref slots, timelines, Timelines.Length, RequestOp.Start, 4, 0, key);
            if (op == RequestOp.Resume) Apply(ref slots, RequestOp.Pause, 4);
            var before = slots.Items.ToArray();
            PlaybackRules.Apply(ref slots, timelines, Timelines.Length, op, 0, (ushort)at, 25);
            Assert.Equal(before, slots.Items);
            PlaybackRules.Apply(ref slots, timelines, Timelines.Length, op, 0, (ushort)at, 24);
            Assert.Equal(before[0], slots[0]);
            Assert.Equal(before[1], slots[1]);
            Assert.NotEqual(before[2], slots[2]);
            var keyed = slots[2];
            slots.Items[2] = before[2];
            Apply(ref slots, op, 4, (ushort)at);
            Assert.Equal(keyed, slots[2]);
            Assert.NotEqual(before[0], slots[0]);
            Assert.NotEqual(before[1], slots[1]);
        }
    }

    [Fact]
    public void SeekClearsPredecessorAndRetainsKeyEvenOnPendingEntry()
    {
        var slots = Slots();
        fixed (LibraryTimeline* timelines = Timelines)
        {
            PlaybackRules.Apply(ref slots, timelines, Timelines.Length, RequestOp.Start, 2, 5, 23);
            PlaybackRules.Step(ref slots[0], timelines, Timelines.Length, true, ref slots.History[0]);
            Assert.Equal((ushort)1, slots[0].Timeline);
            Assert.False(slots.History[0].Empty);
            Assert.True(PlaybackRules.Seek(ref slots, timelines, Timelines.Length, 0, 0));
            Assert.True(slots.History[0].Empty);
            Assert.Equal(23u, slots.InstanceKeyOf(0));
        }
    }

    [Fact]
    public void StartClampsAndPendsOnlyPastTickZero()
    {
        var slots = Slots();
        Assert.True(Start(ref slots, 3, 20));
        Assert.Equal(7, slots[0].Tick);
        Assert.Equal(PlaybackFlags.StartPending, slots[0].Flags);
        Assert.True(Start(ref slots, 1, 23));
        Assert.Equal(3, slots[1].Tick);
        Assert.True(Start(ref slots, 4));
        Assert.Equal(PlaybackFlags.None, slots[2].Flags);
        var kinds = Slots();
        kinds.Pending = true;
        Assert.True(Start(ref kinds, 4));
        Assert.Equal(PlaybackFlags.StartPending, kinds[0].Flags);
    }

    [Fact]
    public void ChannelStartReplacesAndUnchannelledStartsCoexist()
    {
        var slots = Slots();
        Assert.True(Start(ref slots, 1));
        Assert.True(Start(ref slots, 2));
        Assert.Equal(1, slots.Closed);
        Assert.Equal(1, slots.Length);
        Assert.Equal(2, slots[0].Timeline);
        Assert.True(Start(ref slots, 2, 3));
        Assert.Equal(2, slots.Closed);
        Assert.Equal(3, slots[0].Tick);
        Assert.True(Start(ref slots, 4));
        Assert.True(Start(ref slots, 4));
        Assert.Equal(3, slots.Length);
    }

    [Fact]
    public void NextHandoverKeepsTheOriginalChannelExclusive()
    {
        LibraryTimeline* timelines = stackalloc LibraryTimeline[]
        {
            new() { Id = 1, Channel = 1, Next = 2, Duration = 1 },
            new() { Id = 2, Channel = 2, Duration = 5 },
            new() { Id = 3, Channel = 2, Duration = 5 },
        };
        var slots = Slots();
        Assert.True(PlaybackRules.Start(ref slots, timelines, 3, 1, 0, out _));
        Assert.True(PlaybackRules.Start(ref slots, timelines, 3, 3, 0, out _));
        Assert.Equal(AdvanceResult.Kept, PlaybackRules.Advance(ref slots[0], timelines, 3, true));
        Assert.Equal((ushort)2, slots[0].Timeline);
        Assert.Equal((byte)1, slots[0].Channel);
        Assert.False(PlaybackRules.Start(ref slots, timelines, 3, 2, 0, out var replaced));
        Assert.False(replaced);
        Assert.Equal(0, slots.Closed);
        Assert.Equal((ushort)3, slots[1].Timeline);
        Assert.True(PlaybackRules.StopChannel(ref slots, 2));
        Assert.Equal((ushort)2, slots[0].Timeline);
        Assert.Equal(1, slots.Length);
    }

    [Fact]
    public void WorldRewindReturnsToTheActualPredecessorOfNext()
    {
        LibraryTimeline* timelines = stackalloc LibraryTimeline[]
        {
            new() { Id = 1, Next = 3, Duration = 2 },
            new() { Id = 2, Next = 3, Duration = 5 },
            new() { Id = 3, Duration = 3 },
        };
        using var world = new TimelineWorld();
        world.AdoptView(new LibraryView { Timelines = timelines, TimelineCount = 3 });
        using var players = new PlaybackTable(2) { KeepHandovers = true };
        players.Start(0, 1, 1);
        players.Start(1, 2, 4);
        world.ApplyRequests(players);
        world.Advance(players);
        for (var entity = 0; entity < 2; entity++)
        {
            Assert.Equal((ushort)3, players.View.SlotOf(entity, 0)->Timeline);
            Assert.Equal((ushort)0, players.View.SlotOf(entity, 0)->Tick);
        }
        world.Advance(players, false);
        for (var entity = 0; entity < 2; entity++) Assert.Equal((3, 0), (players.View.SlotOf(entity, 0)->Timeline, players.View.SlotOf(entity, 0)->Tick));
        world.Advance(players, false);
        for (var entity = 0; entity < 2; entity++)
        {
            Assert.Equal((ushort)(entity + 1), players.View.SlotOf(entity, 0)->Timeline);
            Assert.Equal((ushort)(1 + entity * 3), players.View.SlotOf(entity, 0)->Tick);
        }
    }

    [Fact]
    public void TwoStartsOfTheSameUnchannelledTimelineKeepBothPositions()
    {
        var slots = Slots();
        Assert.True(Start(ref slots, 4, 0));
        Assert.True(Start(ref slots, 4, 2));
        Assert.Equal(2, slots.Length);
        Assert.Equal((ushort)0, slots[0].Tick);
        Assert.Equal((ushort)2, slots[1].Tick);
    }

    [Fact]
    public void TimelineControlsVisitEveryLiveMatchAndKeysStopOnlyTheirOwner()
    {
        LibraryTimeline* timelines = stackalloc LibraryTimeline[]
        {
            new() { Id = 1, Next = 2, Duration = 4 },
            new() { Id = 2, Duration = 32 },
        };
        using var world = new TimelineWorld();
        world.AdoptView(new LibraryView { Timelines = timelines, TimelineCount = 2 });
        using var players = new PlaybackTable(1, 1) { KeepHandovers = true };
        players.Start(0, 1, 0, 400_001);
        world.ApplyRequests(players);
        world.Requests(players).For(0, 0).Start(1, 2, 400_002);
        world.ApplyRequests(players);
        players.Start(0, 1, 0, 400_001);
        world.ApplyRequests(players);
        Assert.Equal(2, players.View.SlotCountOf(0));
        players.Pause(0, 1);
        players.Seek(0, 1, 3);
        players.Reverse(0, 1, true);
        players.SetSpeed(0, 1, 32);
        world.ApplyRequests(players);
        for (var i = 0; i < 2; i++)
        {
            var slot = players.View.SlotOf(0, i);
            Assert.Equal(3, slot->Tick);
            Assert.Equal(32, slot->Rate);
            Assert.True(slot->Flags.HasFlag(PlaybackFlags.Paused));
            Assert.True(slot->Flags.HasFlag(PlaybackFlags.Reverse));
        }
        players.Resume(0, 1);
        players.Reverse(0, 1, false);
        world.ApplyRequests(players);
        world.Advance(players);
        world.Advance(players);
        for (var i = 0; i < 2; i++)
            Assert.Equal(2, players.View.SlotOf(0, i)->Timeline);
        using var image = new PlaybackImage();
        players.Save(image);
        world.Requests(players).For(0, 0).StopInstance(400_001);
        world.ApplyRequests(players);
        Assert.Equal(2, players.View.RunOf(0)[1].Timeline);
        Assert.Equal(400_002u, players.InstanceKeyOf(0, 1));
        Assert.Equal(0, players.View.RunOf(0)[0].Timeline);
        players.Restore(image);
        players.StopInstance(0, 400_002);
        world.ApplyRequests(players);
        Assert.Equal(400_001u, players.InstanceKeyOf(0, 0));
        players.Start(0, 2);
        world.ApplyRequests(players);
        players.Stop(0, 2);
        world.ApplyRequests(players);
        Assert.Equal(0, players.View.SlotCountOf(0));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(255)]
    public void CountOfCountsWhatPlaysAndNotTheSlots(int horizon)
    {
        LibraryTimeline* timelines = stackalloc LibraryTimeline[]
        {
            new() { Id = 1, Duration = 2 },
            new() { Id = 2, Duration = 2, Hold = 1 },
            new() { Id = 3, Duration = 32, Loop = 1 },
        };
        using var world = new TimelineWorld();
        world.AdoptView(new LibraryView { Timelines = timelines, TimelineCount = 3 });
        using var players = new PlaybackTable(2, 1, horizon);
        for (ushort timeline = 1; timeline <= 3; timeline++) players.Start(1, timeline);
        (int Playing, int Slots) Now()
        {
            var playing = Enumerable.Range(1, 3).Count(timeline => players.IsPlaying(1, (ushort)timeline));
            Assert.Equal((0, playing), (players.CountOf(0), players.CountOf(1)));
            return (playing, players.SlotCountOf(1));
        }
        Assert.Equal((0, 0), Now());
        world.ApplyRequests(players);
        Assert.Equal((3, 3), Now());
        for (var step = 0; step < 3; step++) world.Advance(players);
        Assert.Equal((2, 3), Now());
        players.Pause(1, 3);
        world.ApplyRequests(players);
        Assert.Equal((2, 3), Now());
        players.StopAll(1);
        world.ApplyRequests(players);
        Assert.Equal((0, 0), Now());
    }

    [Fact]
    public void ATurnThatWaitsForItsStepDoesNotCountAsACrossing()
    {
        for (var rate = 1; rate < 256; rate++)
            for (var phase = 0; phase < 16; phase++)
                Assert.Equal((phase + rate) / 16, PlaybackRules.Crossings(new Playback { Timeline = 1, Rate = (byte)rate, Phase = (byte)(phase | 0x40) }));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(16, 1)]
    [InlineData(48, 3)]
    public void RewindStandsWhereTheNextStepsCrossTheSameTicksAgain(int rate, int crossed)
    {
        var timeline = new LibraryTimeline { Id = 1, Duration = 9 };
        foreach (var forward in new[] { true, false })
        {
            var end = new Playback { Timeline = 1, Tick = (ushort)(forward ? 8 : 0), Rate = (byte)rate };
            var slot = end;
            Assert.Equal(crossed, PlaybackRules.Rewind(ref slot, crossed, &timeline, 1, forward));
            for (var i = 0; i < crossed; i++)
            {
                Assert.Equal(AdvanceResult.Kept, PlaybackRules.Advance(ref slot, &timeline, 1, forward));
                Assert.Equal(forward ? 9 - crossed + i : crossed - 1 - i, slot.Tick);
            }
            Assert.Equal((end.Timeline, end.Tick, end.Flags), (slot.Timeline, slot.Tick, slot.Flags));
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(255)]
    public void StatelessWrapsKeepTheSlotFreeOfHistory(int horizon)
    {
        var timeline = new LibraryTimeline { Id = 1, Duration = 3, Loop = 1 };
        using var world = new TimelineWorld();
        world.AdoptView(new LibraryView { Timelines = &timeline, TimelineCount = 1 });
        Assert.True(world.SystemView.NoNext);
        using var players = new PlaybackTable(1, 1, horizon) { KeepHandovers = true };
        players.Start(0, 1);
        world.ApplyRequests(players);
        for (var step = 0; step < 30; step++) world.Advance(players);
        for (var step = 0; step < 31; step++) world.Advance(players, false);
        Assert.Equal(0, players.View.SlotOf(0, 0)->Tick);
        Assert.Equal(PlaybackFlags.None, players.View.SlotOf(0, 0)->Flags);
        Assert.True(players.HistoryOf(0, 0).Empty);
    }

    [Fact]
    public void KindFreeReloadKeepsTheRetainedKeyAndClearsTheVacatedKey()
    {
        var timelines = stackalloc LibraryTimeline[2];
        timelines[0] = new LibraryTimeline { Duration = 3 };
        timelines[1] = new LibraryTimeline { Duration = 3 };
        using var world = new TimelineWorld();
        world.AdoptView(new LibraryView { Timelines = timelines, TimelineCount = 2 });
        using var players = new PlaybackTable(1, 2) { KeepHandovers = true };
        players.Start(0, 1, 0, 42);
        players.Start(0, 2, 0, 43);
        world.ApplyRequests(players);
        timelines[1].Duration = 0;
        world.AdoptView(new LibraryView { Timelines = timelines, TimelineCount = 2 });
        world.ApplyRequests(players);
        Assert.Equal(1, players.View.SlotCountOf(0));
        Assert.Equal(42u, players.InstanceKeyOf(0, 0));
        Assert.Equal(0u, players.InstanceKeyOf(0, 1));
        players.Start(0, 1);
        world.ApplyRequests(players);
        Assert.Equal(2, players.View.SlotCountOf(0));
        Assert.Equal(0u, players.InstanceKeyOf(0, 1));
    }

    [Fact]
    public void KeyedLoopKeepsHistoryWhenTheBakedLibraryHasNoHandovers()
    {
        var loop = new LibraryTimeline { Duration = 2, Loop = 1 };
        using var world = new TimelineWorld();
        world.AdoptView(new LibraryView { Timelines = &loop, TimelineCount = 1 });
        using var players = new PlaybackTable(1, 1) { KeepHandovers = true };
        players.Start(0, 1, 0, 42);
        world.ApplyRequests(players);
        Assert.True(world.SystemView.NoNext);
        world.Advance(players);
        world.Advance(players);
        Assert.False(players.HistoryOf(0, 0).Empty);
        world.Advance(players, false);
        Assert.False(players.HistoryOf(0, 0).Empty);
        world.Advance(players, false);
        Assert.True(players.HistoryOf(0, 0).Empty);
        Assert.Equal(42u, players.InstanceKeyOf(0, 0));
        Assert.True((players.View.SlotOf(0, 0)->Flags & PlaybackFlags.HasSideState) != 0);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(255)]
    public void ImageRestoresMultiplePredecessorsAndSuccessorWraps(int horizon)
    {
        LibraryTimeline* timelines = stackalloc LibraryTimeline[]
        {
            new() { Id = 1, Next = 2, Duration = 3 },
            new() { Id = 2, Next = 3, Duration = 2 },
            new() { Id = 3, Loop = 1, Duration = 4 },
        };
        using var world = new TimelineWorld();
        world.AdoptView(new LibraryView { Timelines = timelines, TimelineCount = 3 });
        Assert.False(world.SystemView.NoNext);
        using var players = new PlaybackTable(1, 1, horizon) { KeepHandovers = true };
        players.Start(0, 1, 2, 700_003);
        world.ApplyRequests(players);
        for (var i = 0; i < 15; i++) world.Advance(players);
        using var image = new PlaybackImage();
        players.Save(image);
        for (var attempt = 0; attempt < 2; attempt++)
        {
            for (var i = 12; i >= 0; i--)
            {
                world.Advance(players, false);
                var slot = *players.View.SlotOf(0, 0);
                Assert.Equal(3, slot.Timeline);
                Assert.Equal(i % 4, slot.Tick);
                Assert.Equal(700_003u, players.InstanceKeyOf(0, 0));
            }
            foreach (var (timeline, tick) in new[] { (2, 1), (2, 0), (1, 2) })
            {
                world.Advance(players, false);
                var slot = *players.View.SlotOf(0, 0);
                Assert.Equal(timeline, slot.Timeline);
                Assert.Equal(tick, slot.Tick);
            }
            players.Restore(image);
        }
    }

    [Fact]
    public void StopsPauseAndQueries()
    {
        var slots = Slots();
        Start(ref slots, 1);
        Start(ref slots, 3, 2);
        Start(ref slots, 4);
        Assert.True(PlaybackRules.Find(ref slots, 2, out var found));
        Assert.Equal(2, found.Tick);
        Assert.False(PlaybackRules.Find(ref slots, 0, out _));
        Assert.True(PlaybackRules.Pause(ref slots, 4, true));
        Assert.Equal(PlaybackFlags.Paused, slots[2].Flags);
        Assert.True(PlaybackRules.StopChannel(ref slots, 2));
        Assert.False(PlaybackRules.IsPlaying(ref slots, 3));
        Assert.Equal(0, slots[1].Timeline);
        Assert.True(PlaybackRules.Stop(ref slots, 1));
        PlaybackRules.StopAll(ref slots);
        Assert.Equal(0, slots.Length);
        Assert.Equal(3, slots.Closed);
    }

    [Fact]
    public void StartReusesTheFirstHoleAndFailsWhenFull()
    {
        var slots = Slots(2);
        Start(ref slots, 3);
        Start(ref slots, 4);
        PlaybackRules.Stop(ref slots, 3);
        Assert.Equal(2, slots.Length);
        Assert.True(Start(ref slots, 1));
        Assert.Equal(1, slots[0].Timeline);
        Assert.False(Start(ref slots, 3));
    }

    static AdvanceResult Advance(ref Playback slot, bool forward = true)
    {
        fixed (LibraryTimeline* t = Timelines) return PlaybackRules.Advance(ref slot, t, Timelines.Length, forward);
    }

    [Fact]
    public void AdvanceWrapsLoopsAndHandsOverToNext()
    {
        var run = new Playback { Timeline = 1, Tick = 9, Channel = 1 };
        Assert.Equal(AdvanceResult.Kept, Advance(ref run));
        Assert.Equal(0, run.Tick);
        Assert.Equal(AdvanceResult.Kept, Advance(ref run, false));
        Assert.Equal(9, run.Tick);
        var jump = new Playback { Timeline = 2, Tick = 5, Channel = 7, Flags = PlaybackFlags.StartPending };
        Assert.Equal(AdvanceResult.Kept, Advance(ref jump));
        Assert.Equal(1, jump.Timeline);
        Assert.Equal(0, jump.Tick);
        Assert.Equal(7, jump.Channel);
        Assert.Equal(PlaybackFlags.StartPending, jump.Flags);
        Assert.Equal(AdvanceResult.Kept, Advance(ref jump));
        Assert.Equal(PlaybackFlags.None, jump.Flags);
    }

    [Fact]
    public void AdvanceEndsRemovesPausesAndReverses()
    {
        var slide = new Playback { Timeline = 3, Tick = 7 };
        Assert.Equal(AdvanceResult.Removed, Advance(ref slide));
        var back = new Playback { Timeline = 3, Tick = 4, Flags = PlaybackFlags.Reverse };
        Assert.Equal(AdvanceResult.Kept, Advance(ref back));
        Assert.Equal(3, back.Tick);
        var paused = new Playback { Timeline = 1, Tick = 4, Flags = PlaybackFlags.Paused | PlaybackFlags.StartPending };
        Assert.Equal(AdvanceResult.Kept, Advance(ref paused));
        Assert.Equal(4, paused.Tick);
        Assert.Equal(PlaybackFlags.Paused, paused.Flags);
        var lost = new Playback { Timeline = 9 };
        Assert.Equal(AdvanceResult.Unknown, Advance(ref lost));
    }

    [Fact]
    public void AReversedPlaybackParksAtItsStartAndBeginsWhenItFacesForward()
    {
        var slide = new Playback { Timeline = 2, Tick = 0, Channel = 1, Flags = PlaybackFlags.Reverse, Rate = 0x05, Phase = 0x03 };
        Assert.Equal(AdvanceResult.Kept, Advance(ref slide));
        Assert.Equal(PlaybackRules.Parked | PlaybackFlags.Reverse, slide.Flags);
        Assert.Equal((ushort)2, slide.Timeline);
        Assert.Equal(0, slide.Tick);
        Assert.Equal(0x05, slide.Rate);
        Assert.Equal(0x03, slide.Phase);
        Assert.Equal(AdvanceResult.Kept, Advance(ref slide));
        Assert.Equal(PlaybackRules.Parked | PlaybackFlags.Reverse, slide.Flags);
        Assert.False(PlaybackRules.Resumes(slide.Flags, true));
        Assert.True(PlaybackRules.Resumes(slide.Flags, false));
        var slots = Slots();
        slots.Items[0] = slide;
        slots.Count = 1;
        Apply(ref slots, RequestOp.Reverse, 2, 0);
        Assert.Equal(PlaybackRules.Parked, slots[0].Flags);
        Apply(ref slots, RequestOp.Pause, 2);
        var paused = slots[0];
        Assert.Equal(AdvanceResult.Kept, Advance(ref paused));
        Assert.Equal(PlaybackRules.Parked | PlaybackFlags.Paused, paused.Flags);
        Apply(ref slots, RequestOp.Resume, 2);
        var go = slots[0];
        Assert.Equal(AdvanceResult.Kept, Advance(ref go));
        Assert.Equal(1, go.Tick);
        Assert.Equal(PlaybackFlags.None, go.Flags);
        Apply(ref slots, RequestOp.Seek, 2, 4);
        Assert.Equal(4, slots[0].Tick);
        Assert.Equal(PlaybackFlags.StartPending, slots[0].Flags);
        Assert.Equal(1, slots.Purged);
        var world = new Playback { Timeline = 3, Tick = 0 };
        Assert.Equal(AdvanceResult.Removed, Advance(ref world, false));
        var loop = new Playback { Timeline = 1, Tick = 0, Flags = PlaybackFlags.Reverse };
        Assert.Equal(AdvanceResult.Kept, Advance(ref loop));
        Assert.Equal(9, loop.Tick);
        Assert.Equal(PlaybackFlags.Reverse, loop.Flags);
    }

    static void Apply(ref ListSlots slots, RequestOp op, ushort timeline, ushort at = 0)
    {
        fixed (LibraryTimeline* t = Timelines) PlaybackRules.Apply(ref slots, t, Timelines.Length, op, timeline, at);
    }

    static AdvanceResult Step(ref Playback slot, bool forward = true)
    {
        fixed (LibraryTimeline* t = Timelines) return PlaybackRules.Step(ref slot, t, Timelines.Length, forward);
    }

    [Fact]
    public void SpeedStoresSixteenthsAndOneXIsZero()
    {
        var slots = Slots();
        slots.Items[0] = new Playback { Timeline = 3, Channel = 2, Phase = 9 };
        slots.Items[1] = new Playback { Timeline = 4, Phase = 5 };
        slots.Count = 2;
        Apply(ref slots, RequestOp.Speed, 3, 8);
        Assert.Equal(8, slots[0].Rate);
        Assert.Equal(9, slots[0].Phase);
        Apply(ref slots, RequestOp.SpeedChannel, 2, 300);
        Assert.Equal(255, slots[0].Rate);
        Apply(ref slots, RequestOp.SpeedChannel, 2, 16);
        Assert.Equal(0, slots[0].Rate);
        Assert.Equal(0, slots[0].Phase);
        Apply(ref slots, RequestOp.SpeedChannel, 0, 40);
        Apply(ref slots, RequestOp.Speed, 4, 0);
        Assert.Equal(0, slots[1].Rate);
        Assert.Equal(0, slots[1].Phase);
        Assert.Equal(0, slots[0].Rate);
    }

    [Fact]
    public void StepCrossesWholeTicksCarriesThePhaseHoldsAndHandsOver()
    {
        var half = new Playback { Timeline = 3, Rate = 8 };
        Step(ref half);
        Assert.Equal(0, half.Tick);
        Assert.Equal(8, half.Phase);
        Step(ref half);
        Assert.Equal(1, half.Tick);
        Assert.Equal(0, half.Phase);
        var fast = new Playback { Timeline = 3, Tick = 4, Rate = 40 };
        Step(ref fast);
        Assert.Equal(6, fast.Tick);
        Assert.Equal(8, fast.Phase);
        Assert.Equal(AdvanceResult.Removed, Step(ref fast));
        var handover = new Playback { Timeline = 2, Tick = 4, Rate = 64, Phase = 3 };
        Assert.Equal(AdvanceResult.Kept, Step(ref handover));
        Assert.Equal((ushort)1, handover.Timeline);
        Assert.Equal(2, handover.Tick);
        Assert.Equal(64, handover.Rate);
        Assert.Equal(3, handover.Phase);
        var paused = new Playback { Timeline = 3, Tick = 2, Rate = 24, Phase = 7, Flags = PlaybackFlags.Paused };
        Step(ref paused);
        Assert.Equal(2, paused.Tick);
        Assert.Equal(7, paused.Phase);
        var back = new Playback { Timeline = 1, Tick = 1, Rate = 48 };
        Step(ref back, false);
        Assert.Equal(8, back.Tick);
        var parks = new Playback { Timeline = 3, Tick = 1, Rate = 64, Flags = PlaybackFlags.Reverse };
        Step(ref parks);
        Assert.Equal(PlaybackRules.Parked | PlaybackFlags.Reverse, parks.Flags);
        Assert.Equal(0, parks.Tick);
    }

    [Fact]
    public void SeekClampsWrapsPurgesAndKeepsPauseAndDirection()
    {
        var slots = Slots();
        slots.Items[0] = new Playback { Timeline = 3, Tick = 7, Channel = 2, Flags = PlaybackFlags.Ended | PlaybackFlags.Paused | PlaybackFlags.Reverse, Rate = 0x34, Phase = 0x12 };
        slots.Items[1] = new Playback { Timeline = 1, Tick = 4, Channel = 1, Flags = PlaybackFlags.Began };
        slots.Count = 2;
        Apply(ref slots, RequestOp.Seek, 3, 500);
        Assert.Equal(7, slots[0].Tick);
        Assert.Equal(PlaybackFlags.Paused | PlaybackFlags.Reverse | PlaybackFlags.ReenterPending, slots[0].Flags);
        Assert.Equal(0x34, slots[0].Rate);
        Assert.Equal(0, slots[0].Phase);
        Assert.Equal(1, slots.Purged);
        Apply(ref slots, RequestOp.SeekChannel, 1, 23);
        Assert.Equal(3, slots[1].Tick);
        Assert.Equal(PlaybackFlags.ReenterPending, slots[1].Flags);
        Assert.Equal(2, slots.Purged);
        Apply(ref slots, RequestOp.SeekChannel, 0, 1);
        Apply(ref slots, RequestOp.Seek, 2, 1);
        Assert.Equal(2, slots.Purged);
    }

    [Fact]
    public void SeekOnAPendingStartOnlyMovesWhereItBegins()
    {
        var slots = Slots();
        slots.Items[0] = new Playback { Timeline = 3, Tick = 2, Flags = PlaybackFlags.StartPending };
        slots.Count = 1;
        Apply(ref slots, RequestOp.Seek, 3, 5);
        Assert.Equal(5, slots[0].Tick);
        Assert.Equal(PlaybackFlags.StartPending, slots[0].Flags);
        Assert.Equal(1, slots.Purged);
    }

    [Fact]
    public void ReverseLeavesAHoldOnlyAtTheEndItFacesAway()
    {
        var slots = Slots();
        slots.Items[0] = new Playback { Timeline = 3, Tick = 7, Channel = 2, Flags = PlaybackFlags.Ended };
        slots.Items[1] = new Playback { Timeline = 4, Tick = 0, Flags = PlaybackFlags.Ended | PlaybackFlags.Reverse };
        slots.Count = 2;
        Apply(ref slots, RequestOp.Reverse, 3, 0);
        Assert.Equal(PlaybackFlags.Ended, slots[0].Flags);
        Apply(ref slots, RequestOp.ReverseChannel, 2, 1);
        Assert.Equal(PlaybackFlags.Reverse, slots[0].Flags);
        Assert.Equal((7, 16, PlaybackRules.Owes), (slots[0].Tick, slots[0].Rate, slots[0].Phase));
        Apply(ref slots, RequestOp.Reverse, 4, 1);
        Assert.Equal(PlaybackFlags.Ended | PlaybackFlags.Reverse, slots[1].Flags);
        Apply(ref slots, RequestOp.Reverse, 4, 0);
        Assert.Equal(PlaybackFlags.None, slots[1].Flags);
        Assert.Equal((0, 16, PlaybackRules.Owes), (slots[1].Tick, slots[1].Rate, slots[1].Phase));
        Assert.Equal(0, slots.Purged);
    }

    [Fact]
    public void ChannelPauseAndResumeTouchOnlyThatChannel()
    {
        var slots = Slots();
        slots.Items[0] = new Playback { Timeline = 3, Channel = 2 };
        slots.Items[1] = new Playback { Timeline = 4 };
        slots.Count = 2;
        Apply(ref slots, RequestOp.PauseChannel, 0);
        Assert.Equal(PlaybackFlags.None, slots[1].Flags);
        Apply(ref slots, RequestOp.PauseChannel, 2);
        Assert.Equal(PlaybackFlags.Paused, slots[0].Flags);
        Assert.Equal(PlaybackFlags.None, slots[1].Flags);
        Apply(ref slots, RequestOp.ResumeChannel, 2);
        Assert.Equal(PlaybackFlags.None, slots[0].Flags);
    }
}
