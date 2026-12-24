using Tl.Gen.Tlb;
using Xunit;

namespace Tl.Systems.Tests;

public sealed unsafe class TickZeroPulseTests
{
    const ushort Predecessor = 1, Source = 2, Witness = 3;

    [Theory]
    [InlineData(ClipEvent.Start)]
    [InlineData(ClipEvent.End)]
    [InlineData(ClipEvent.Marker)]
    public void FiniteBackwardExitUndoesTheDeliveredPulse(ClipEvent trigger)
    {
        using var game = new Trial(trigger);
        game.Start(Source);
        game.Step();
        game.AssertSlot(0, Source, 0);
        game.AssertEffects(3, 1);

        game.Step(false);
        game.AssertSlot(0, Source, 0);
        game.AssertEffects(0, 2);
        game.Step(false);
        game.AssertSlot(0, 0, 0);
        game.AssertEffects(0, 2);
    }

    [Fact]
    public void BackwardWrapUndoesThePulseFromTickZero()
    {
        using var game = new Trial(loops: true);
        game.Start(Source);
        game.Step();
        game.AssertSlot(0, Source, 0);
        game.AssertEffects(3, 1);

        game.Step(false);
        game.AssertSlot(0, Source, 0);
        game.AssertEffects(0, 2);
        game.Step(false);
        game.AssertSlot(0, Source, 3);
        game.AssertEffects(0, 2);
    }

    [Fact]
    public void BackwardNextReturnUndoesTheSuccessorsTickZeroPulse()
    {
        using var game = new Trial(next: true);
        game.Start(Predecessor);
        game.Step();
        game.AssertSlot(0, Predecessor, 0);
        game.Step();
        game.AssertSlot(0, Predecessor, 1);
        game.AssertEffects(0, 0);
        game.Step();
        game.AssertSlot(0, Source, 0);
        game.AssertEffects(3, 1);

        game.Step(false);
        game.AssertSlot(0, Source, 0);
        game.AssertEffects(0, 2);
        game.Step(false);
        game.AssertSlot(0, Predecessor, 1);
        game.AssertEffects(0, 2);
    }

    [Fact]
    public void ReverseBeforeFirstAdvanceParksWithThePulseUndone()
    {
        using var game = new Trial();
        game.Start(Source);
        game.Step();
        game.AssertSlot(0, Source, 0);
        game.AssertEffects(3, 1);

        game.Players.Reverse(0, Source, true);
        game.Step();
        game.AssertSlot(0, Source, 0);
        Assert.False(PlaybackRules.IsParked(game.Slot(0).Flags));
        game.AssertEffects(0, 2);
        game.Step();
        game.AssertSlot(0, Source, 0);
        Assert.True(PlaybackRules.IsParked(game.Slot(0).Flags));
        game.AssertEffects(0, 2);
    }

    [Fact]
    public void BackwardExitFreesOnlyTheKeyedCopyAtZeroAndItsSlotCanBeReused()
    {
        using var game = new Trial();
        game.Start(Source, 42);
        game.Step();
        game.AssertSlot(0, Source, 0, 42);
        game.AssertEffects(3, 1);
        game.Step();
        game.Start(Source, 7);
        game.Step();
        game.AssertSlot(0, Source, 2, 42);
        game.AssertSlot(1, Source, 0, 7);
        game.AssertEffects(6, 2);

        game.Step(false);
        game.AssertSlot(0, Source, 2, 42);
        game.AssertSlot(1, Source, 0, 7);
        game.AssertEffects(3, 3);
        game.Step(false);
        game.AssertSlot(0, Source, 1, 42);
        game.AssertSlot(1, 0, 0);
        game.AssertEffects(3, 3);

        game.Start(Source, 9);
        game.Step();
        game.AssertSlot(0, Source, 1, 42);
        game.AssertSlot(1, Source, 0, 9);
        game.AssertEffects(6, 4);
        game.Step();
        game.AssertSlot(0, Source, 2, 42);
        game.AssertSlot(1, Source, 1, 9);
        game.AssertEffects(6, 4);
    }

    public enum Edit { FullPublish, SwapSource, SwapWitness, ReplaceMarker, RemoveMarker, RebindParameter, RemoveSecondKind }

    [Theory]
    [InlineData(Edit.FullPublish, false)]
    [InlineData(Edit.FullPublish, true)]
    [InlineData(Edit.SwapSource, false)]
    [InlineData(Edit.SwapSource, true)]
    [InlineData(Edit.SwapWitness, false)]
    [InlineData(Edit.SwapWitness, true)]
    [InlineData(Edit.ReplaceMarker, false)]
    [InlineData(Edit.ReplaceMarker, true)]
    [InlineData(Edit.RemoveMarker, false)]
    [InlineData(Edit.RemoveMarker, true)]
    [InlineData(Edit.RebindParameter, false)]
    [InlineData(Edit.RebindParameter, true)]
    [InlineData(Edit.RemoveSecondKind, false)]
    [InlineData(Edit.RemoveSecondKind, true)]
    public void BackwardExitCrossesTickZeroWithTheCurrentSourceUnlessAReloadCameBetween(Edit edit, bool secondDisabled)
    {
        var trigger = edit is Edit.ReplaceMarker or Edit.RemoveMarker ? ClipEvent.Marker : ClipEvent.Start;
        var reenters = edit is Edit.FullPublish or Edit.SwapSource or Edit.SwapWitness or Edit.RemoveSecondKind;
        var expectedSecondary = secondDisabled ? 0 : 3;
        var expectedSecondaryCalls = secondDisabled ? 0 : 1;
        using var game = new Trial(trigger, second: true, bound: edit == Edit.RebindParameter);
        if (secondDisabled) game.EnableSecond(false);
        game.Start(Source);
        game.Step();
        game.AssertSlot(0, Source, 0);
        game.AssertEffects(3, 1, expectedSecondary, expectedSecondaryCalls);

        if (secondDisabled && edit == Edit.RemoveSecondKind) game.EnableSecond(true);
        var marker = new CountedPulseMarker { Delta = 5 };
        if (edit is Edit.ReplaceMarker or Edit.RemoveMarker) game.ChangeMarker(&marker, edit == Edit.ReplaceMarker);
        else game.Change(edit);
        if (secondDisabled && edit != Edit.RemoveSecondKind) game.EnableSecond(true);
        game.AssertSlot(0, Source, 0);
        Assert.Equal(reenters, (game.Slot(0).Flags & PlaybackFlags.ReenterPending) != 0);

        if (edit == Edit.RemoveMarker)
        {
            Assert.Throws<InvalidOperationException>(() => game.Step(false));
            return;
        }
        game.Step(false);
        if (reenters)
        {
            game.AssertSlot(0, Source, 0);
            Assert.Equal(PlaybackFlags.ReenterPending | PlaybackFlags.Began, game.Slot(0).Flags);
            game.AssertEffects(3, 1, expectedSecondary, expectedSecondaryCalls);
            game.Step(false);
            game.AssertSlot(0, 0, 0);
            game.AssertEffects(3, 1, expectedSecondary, expectedSecondaryCalls);
            return;
        }
        game.AssertSlot(0, Source, 0);
        game.AssertEffects(3 - 5, 2, expectedSecondary - 3, expectedSecondaryCalls + 1);
        game.Step(false);
        game.AssertSlot(0, 0, 0);
        game.AssertEffects(3 - 5, 2, expectedSecondary - 3, expectedSecondaryCalls + 1);

        if (edit == Edit.RebindParameter)
        {
            game.Start(Source);
            game.Step();
            game.AssertSlot(0, Source, 0);
            game.AssertEffects(3, 3, expectedSecondary, expectedSecondaryCalls + 2);
        }
    }

    [Theory]
    [InlineData(ClipEvent.Start, false, false)]
    [InlineData(ClipEvent.Start, false, true)]
    [InlineData(ClipEvent.Start, true,  false)]
    [InlineData(ClipEvent.Start, true,  true)]
    [InlineData(ClipEvent.End, false, false)]
    [InlineData(ClipEvent.End, false, true)]
    [InlineData(ClipEvent.End, true, false)]
    [InlineData(ClipEvent.End, true, true)]
    [InlineData(ClipEvent.Marker, false, false)]
    [InlineData(ClipEvent.Marker, false, true)]
    [InlineData(ClipEvent.Marker, true,  false)]
    [InlineData(ClipEvent.Marker, true,  true)]
    public void ReloadChainMustNotDependOnAnIntermediateSync(ClipEvent trigger, bool replace, bool midSync)
    {
        using var trial = new Trial(trigger);
        trial.CheckReloadChain(trigger, replace, midSync);
    }

    [Theory]
    [InlineData(ClipEvent.Start, true, true)]
    [InlineData(ClipEvent.Start, true, false)]
    [InlineData(ClipEvent.Start, false, true)]
    [InlineData(ClipEvent.Start, false, false)]
    [InlineData(ClipEvent.Marker, true, true)]
    [InlineData(ClipEvent.Marker, true, false)]
    [InlineData(ClipEvent.Marker, false, true)]
    [InlineData(ClipEvent.Marker, false, false)]
    public void PublicationRetiresImagesSeparatelyFromColdHits(ClipEvent trigger, bool valid, bool restore)
    {
        using var trial = new Trial(trigger);
        trial.CheckImageAndDelivery(trigger,valid,restore);
    }

    sealed class ProbeModule : ITlModule
    {
        int _thread = -1;
        internal bool Reject { set => _thread = value ? Environment.CurrentManagedThreadId : -1; }
        public int PairCount => _thread == Environment.CurrentManagedThreadId ? throw new InvalidOperationException("test-module-materialization") : 0;
        public ulong PairKey(int n) => throw new NotSupportedException();
        public int FoldLaneBytes(int n) => throw new NotSupportedException();
        public void FoldStep(int n,byte* t,byte* a,byte* b,float v,ushort k,ushort w,ushort j,ushort h,ushort d,sbyte dir,byte* lane) => throw new NotSupportedException();
    }

    [Theory]
    [InlineData(ClipEvent.Start, true)]
    [InlineData(ClipEvent.End, true)]
    [InlineData(ClipEvent.Start, false)]
    [InlineData(ClipEvent.End, false)]
    public void RetryAfterIncompletePublication(ClipEvent trigger,bool interrupt)
    {
        using var t=new Trial(trigger);
        t.CheckModuleFailure(trigger,interrupt);
    }
    sealed class Trial : IDisposable
    {
        readonly TimelineWorld _world;
        KindStore _store;
        readonly ParamTable _params = new(1, 1, 1);
        readonly LibraryPart[] _parts;
        readonly LibrarySettings _settings = LibrarySettings.Default;
        readonly BakeKinds _catalog = LibraryBake.Kinds([typeof(PrimaryPulseKind).Assembly]);
        readonly PrimaryPulseColumn[] _primary = new PrimaryPulseColumn[1];
        readonly SecondaryPulseColumn[] _secondary = new SecondaryPulseColumn[1];
        readonly int[] _feeds = new int[2];
        readonly PulseCallProbe[] _probe = new PulseCallProbe[1];

        public PlaybackTable Players { get; } = new(1) { KeepHandovers = true };

        public Trial(ClipEvent trigger = ClipEvent.Start, bool loops = false, bool next = false, bool second = false, bool bound = false)
        {
            var predecessor = new TypedTimeline { Name = "predecessor", Duration = 2, Next = next ? "source" : null };
            _parts = [Part(predecessor), Part(PulseTimeline(trigger, loops, second), bound), Part(WitnessTimeline(4))];
            if (bound) _settings.Params = [new LibraryParamDecl { Name = "delta", Type = ParamType.Int }];
            _world = new TimelineWorld(Bake());
            _store = new KindStore(_world, Players);
            if (bound)
            {
                _params.SetLayout(0, _params.AddLayout([0]));
                _params.ValuesOf(0)[0] = 3;
                Players.Params = _params.Rows;
            }
        }

        public void Start(ushort timeline, uint key = 0) => Players.Start(0, timeline, 0, key);

        public Playback Slot(int index) => *Players.View.SlotOf(0, index);

        public void AssertSlot(int index, ushort timeline, ushort tick, uint key = 0)
        {
            var slot = Slot(index);
            Assert.Equal((timeline, tick, key), (slot.Timeline, slot.Tick, Players.InstanceKeyOf(0, index)));
        }

        public void Step(bool forward = true)
        {
            _world.Tick(Players, forward);
            fixed (int* feeds = _feeds)
            {
                _probe[0].Calls = (nint)feeds;
                new PulseExitSystem { Primary = _primary, Secondary = _secondary, Probe = _probe }.Run(_world, Players, forward);
            }
        }

        public void CheckReloadChain(ClipEvent trigger, bool replace, bool midSync)
        {
            _store.PulseHitsEnabled = false;
            void Dispatch()
            {
                fixed (int* f = _feeds)
                {
                    _probe[0].Calls = (nint)f;
                    new PulseExitSystem { Primary = _primary, Secondary = _secondary, Probe = _probe }.Run(_world, Players);
                }
            }
            Dispatch();
            Start(Source);
            _world.Tick(Players);
            int kind = _store.IndexOf(typeof(PrimaryPulseKind).FullName!);
            var row = _store.RowOf(0, kind);
            var table = _store.Table(kind);
            Assert.Equal(0, _store.PulseHitsOf(kind)->Count);
            Assert.Equal(1, table->LengthOf(row));
            Assert.Equal(KindEntryFlags.Pulse, table->At(row,0)->Flags & (KindEntryFlags.Pulse | KindEntryFlags.Ready | KindEntryFlags.Span));
            var a=Bake();
            if (replace) _parts[Source-1] = Part(PulseTimeline(trigger, amount:7));
            var b=Bake();
            Assert.Equal(!replace,a.AsSpan().SequenceEqual(b));
            _world.Reload(b);
            if (midSync) _store.Sync(_world);
            _world.Reload(a);
            _store.Sync(_world);
            var dropped = _store.DroppedPulses;
            Dispatch();
            var first = _primary[0].Value;
            Dispatch();
            Console.WriteLine($"chain {trigger} replace={replace} midSync={midSync} first={first} repeat={_primary[0].Value} feed={_feeds[0]} apply={_primary[0].ApplyCalls} drops={dropped}");
            Assert.Equal(0L,(long)dropped);
            var carry = !replace && trigger != ClipEvent.Marker;
            AssertEffects(carry ? 3 : 0, carry ? 1 : 0);
        }

        public void AssertEffects(int primary, int primaryCalls, int secondary = 0, int secondaryCalls = 0)
        {
            Assert.Equal((primary, primaryCalls, primaryCalls), (_primary[0].Value, _feeds[0], _primary[0].ApplyCalls));
            Assert.Equal((secondary, secondaryCalls, secondaryCalls), (_secondary[0].Value, _feeds[1], _secondary[0].ApplyCalls));
        }

        public void EnableSecond(bool enabled)
        {
            var kind = _store.IndexOf(typeof(SecondaryPulseKind).FullName!);
            var row = _store.RowOf(0, kind);
            _store.Table(kind)->SetEnabled(row, enabled);
        }

        public void ChangeMarker(CountedPulseMarker* marker, bool replace)
        {
            MarkerTableRegistry.Register(_world, Source, marker, sizeof(CountedPulseMarker), replace ? 1 : 0);
            Assert.Equal(replace, MarkerTableRegistry.TryResolve(_world, Source, 0, sizeof(CountedPulseMarker), out var value));
            if (replace) Assert.Equal(5, ((CountedPulseMarker*)value)->Delta);
        }

        public void Change(Edit edit)
        {
            if (edit == Edit.RebindParameter)
            {
                _params.ValuesOf(0)[0] = 5;
                return;
            }
            if (edit is Edit.FullPublish or Edit.SwapWitness) _parts[Witness - 1] = Part(WitnessTimeline(5));
            if (edit != Edit.SwapWitness)
            {
                var removeSecond = edit == Edit.RemoveSecondKind;
                _parts[Source - 1] = Part(PulseTimeline(ClipEvent.Start, second: !removeSecond, amount: removeSecond ? 3 : 5));
            }
            if (edit == Edit.RemoveSecondKind) _store.Dispose();
            _world.Reload(Bake());
            if (edit == Edit.RemoveSecondKind)
            {
                _store = new KindStore(_world, Players, [typeof(PrimaryPulseKind).FullName!, typeof(SecondaryPulseKind).FullName!], [1]);
                var kind = _store.IndexOf(typeof(SecondaryPulseKind).FullName!);
                Assert.Equal(0ul, _world.View.Kinds.Timelines[Source - 1].KindMask & (1ul << kind));
                Assert.Equal(-1, _store.RowOf(0, kind));
            }
            else _store.Sync(_world);
        }

        public void CheckImageAndDelivery(ClipEvent trigger,bool valid,bool restore)
        {
            _store.PulseHitsEnabled = false;
            void Dispatch()
            {
                fixed(int* f=_feeds)
                {
                    _probe[0].Calls=(nint)f;
                    new PulseExitSystem{Primary=_primary,Secondary=_secondary,Probe=_probe}.Run(_world,Players);
                }
            }
            _world.Tick(Players);
            Dispatch();
            using var empty=new PlaybackImage();
            Players.Save(empty);
            Assert.Equal(0,Players.SlotCountOf(0));
            Start(Source,42);
            _world.Tick(Players);
            var k=_store.IndexOf(typeof(PrimaryPulseKind).FullName!);
            var table=_store.Table(k);
            var row=_store.RowOf(0,k);
            Assert.Equal(1,table->LengthOf(row));
            var entry=*table->At(row,0);
            var slot=Slot(0);
            var before=_world.PlaybackEpoch;
            var data=Bake();
            if(valid) _world.Reload(data);
            else
            {
                data[^1]^=1;
                Assert.Contains("digest mismatch",Assert.Throws<ArgumentException>(()=>_world.Reload(data)).Message);
            }
            Assert.Equal(valid,before!=_world.PlaybackEpoch);
            if(restore && !valid)
            {
                Players.Restore(empty);
                Assert.Equal(0,Players.SlotCountOf(0));
                Assert.Equal(0,_store.Table(k)->LengthOf(row));
            }
            else
            {
                if(restore)
                    Assert.Contains("does not match",Assert.Throws<InvalidOperationException>(()=>Players.Restore(empty)).Message);
                Assert.Equal(1,Players.SlotCountOf(0));
                Assert.Equal(slot, Slot(0));
                Assert.Equal(42u,Players.InstanceKeyOf(0,0));
                Assert.Equal(1,table->LengthOf(row));
                Assert.Equal(entry,*table->At(row,0));
            }
            _store.Sync(_world);
            Dispatch();
            var first=_primary[0].Value;
            Dispatch();
            Console.WriteLine($"image trigger={trigger} valid={valid} restore={restore} epochChanged={before!=_world.PlaybackEpoch} first={first} repeat={_primary[0].Value} calls={_primary[0].ApplyCalls} drops={_store.DroppedPulses}");
            var delivered = !valid ? !restore : trigger != ClipEvent.Marker;
            AssertEffects(delivered ? 3 : 0, delivered ? 1 : 0);
            Assert.Equal(0L,(long)_store.DroppedPulses);
        }

        public void CheckModuleFailure(ClipEvent ev,bool interrupt)
        {
            var a=Bake();
            _store.PulseHitsEnabled=false;
            void Run()
            {
                fixed(int* ptr=_feeds) {
                    _probe[0].Calls=(nint)ptr;
                    new PulseExitSystem{Primary=_primary,Secondary=_secondary,Probe=_probe}.Run(_world,Players);
                }
            }
            Run(); Start(Source,31); _world.Tick(Players);
            using var image=new PlaybackImage(); Players.Save(image);
            var probe=new ProbeModule(); TlGenerated.Install(probe);
            var old=_world.PlaybackEpoch;
            try {
                if(interrupt)
                {
                    probe.Reject=true;
                    var ex=Assert.Throws<InvalidOperationException>(()=>_world.Reload(a));
                    Assert.Equal("test-module-materialization",ex.Message);
                }
                else _world.Reload(a);
            } finally { probe.Reject=false; }
            Assert.NotEqual(old,_world.PlaybackEpoch);
            _world.Reload(a); _store.Sync(_world);
            Assert.Throws<InvalidOperationException>(()=>Players.Restore(image));
            for(int i=0;i<2;i++) { Run(); AssertEffects(interrupt?0:3,interrupt?0:1); }
            Assert.Equal(0UL,(ulong)_store.DroppedPulses);
        }

        byte[] Bake() => LibraryAssembler.Assemble(_parts, 60, _settings);

        LibraryPart Part(TypedTimeline timeline, bool bound = false)
        {
            var manifest = LibraryBake.Manifest(["predecessor", "source", "witness"], [], 60);
            var tlb = LibraryBake.BakeTyped(timeline, manifest);
            var name = timeline.Name!;
            return new LibraryPart
            {
                Name = name, Tlb = tlb, Next = timeline.Next == null ? (ushort)0 : Source,
                Kinds = LibraryBake.KindPayload(name, tlb, _catalog),
                Params = bound ? [new LibraryParam { Name = "delta", Width = 4 }] : null,
            };
        }

        static TypedTimeline WitnessTimeline(uint duration) => new() { Name = "witness", Duration = duration };

        static TypedTimeline PulseTimeline(ClipEvent trigger, bool loops = false, bool second = false, int amount = 3)
        {
            var timeline = new TypedTimeline { Name = "source", Duration = 4, Loops = loops };
            if (trigger == ClipEvent.Marker)
                timeline.Markers.Add(new TypedMarker { Type = typeof(CountedPulseMarker), Tick = 0, Data = BitConverter.GetBytes(amount) });
            if (trigger == ClipEvent.Start)
                AddClip<CountedStartTrack, CountedStartClip>(timeline, amount);
            if (trigger == ClipEvent.End)
                AddClip<CountedEndTrack, CountedEndClip>(timeline, amount);
            if (second) AddClip<CountedSecondTrack, CountedSecondClip>(timeline, 3);
            return timeline;
        }

        static void AddClip<TTrack, TClip>(TypedTimeline timeline, int amount)
        {
            var track = new TypedTrack { Type = typeof(TTrack) };
            track.Clips.Add(new TypedClip { Type = typeof(TClip), Start = 0, End = 1, Data = BitConverter.GetBytes(amount) });
            timeline.Tracks.Add(track);
        }

        public void Dispose()
        {
            _store.Dispose();
            Players.Dispose();
            _params.Dispose();
            _world.Dispose();
        }
    }
}

[TlState]
public partial struct PrimaryPulseColumn { public int Value, ApplyCalls; }

[TlState]
public partial struct SecondaryPulseColumn { public int Value, ApplyCalls; }

public unsafe struct PulseCallProbe
{
    public nint Calls;

    public int Count(int kind, int value)
    {
        ((int*)Calls)[kind]++;
        return value;
    }
}

[TlKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
public struct PrimaryPulseKind
{
    public static void Apply(in int delta, ref PrimaryPulseColumn column)
    {
        column.Value += delta;
        column.ApplyCalls++;
    }
}

[TlKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
public struct SecondaryPulseKind
{
    public static void Apply(in int delta, ref SecondaryPulseColumn column)
    {
        column.Value += delta;
        column.ApplyCalls++;
    }
}

public struct CountedStartClip { public int Delta; }

public struct CountedEndClip { public int Delta; }

public struct CountedSecondClip { public int Delta; }

public struct CountedPulseMarker { public int Delta; }

[TimelineSystemMember(typeof(PulseExitSystem))]
public struct CountedStartTrack : ITrack<CountedStartTrack, CountedStartClip>, IBlend<CountedStartClip>
{
    public void Blend(in CountedStartClip first, in CountedStartClip second, float factor, out CountedStartClip result) => result = first;

    [Pulse(typeof(PrimaryPulseKind), On = ClipEvent.Start)]
    public static int Feed(in Frame<CountedStartTrack, CountedStartClip> frame, in PulseCallProbe probe) => probe.Count(0, frame.Direction * frame.Clip.Delta);
}

[TimelineSystemMember(typeof(PulseExitSystem))]
public struct CountedEndTrack : ITrack<CountedEndTrack, CountedEndClip>, IBlend<CountedEndClip>
{
    public void Blend(in CountedEndClip first, in CountedEndClip second, float factor, out CountedEndClip result) => result = first;

    [Pulse(typeof(PrimaryPulseKind), On = ClipEvent.End)]
    public static int Feed(in Frame<CountedEndTrack, CountedEndClip> frame, in PulseCallProbe probe) => probe.Count(0, frame.Direction * frame.Clip.Delta);
}

[TimelineSystemMember(typeof(PulseExitSystem))]
public struct CountedMarkerTrack : IMarker<CountedPulseMarker>
{
    [Pulse(typeof(PrimaryPulseKind), On = ClipEvent.Marker)]
    public static int Feed(in MarkerFrame<CountedPulseMarker> frame, in PulseCallProbe probe) => probe.Count(0, frame.Direction * frame.Marker.Delta);
}

[TimelineSystemMember(typeof(PulseExitSystem))]
public struct CountedSecondTrack : ITrack<CountedSecondTrack, CountedSecondClip>, IBlend<CountedSecondClip>
{
    public void Blend(in CountedSecondClip first, in CountedSecondClip second, float factor, out CountedSecondClip result) => result = first;

    [Pulse(typeof(SecondaryPulseKind), On = ClipEvent.Start)]
    public static int Feed(in Frame<CountedSecondTrack, CountedSecondClip> frame, in PulseCallProbe probe) => probe.Count(1, frame.Direction * frame.Clip.Delta);
}

[TimelineSystem]
public ref partial struct PulseExitSystem
{
    public Span<PrimaryPulseColumn> Primary;
    public Span<SecondaryPulseColumn> Secondary;
    public ReadOnlySpan<PulseCallProbe> Probe;
}
