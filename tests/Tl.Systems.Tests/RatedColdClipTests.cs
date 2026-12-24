using Tl.Gen.Tlb;
using Xunit;

namespace Tl.Systems.Tests;

public sealed unsafe class RatedColdClipTests
{

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void NonRatedZeroOrOneClip(bool hit, bool reload)
    {
        var normal = Bake(false, 3);
        using var world = new TimelineWorld(normal);
        using var players = new PlaybackTable(1);
        using var store = new KindStore(world, players) { PulseHitsEnabled = false };
        Span<RatedClipResult> result = stackalloc RatedClipResult[1];
        result.Clear();
        var calls = 0;
        var system = new RatedClipSystem
        {
            Result = result,
            Probe = [new() { Calls = (nint)(&calls) }],
        };
        system.Run(world, players);
        players.Start(0, 1, 0);
        world.Tick(players);
        if(hit) world.Tick(players);
        Assert.False(store.HasSamples);
        var kind=store.IndexOf(typeof(RatedClipKind).FullName!);
        var row=store.RowOf(0,kind);
        Assert.Equal(hit?1:0,store.Table(kind)->LengthOf(row));
        if(reload) world.Reload(normal);
        system.Run(world,players);
        system.Run(world,players);
        Assert.Equal(hit?(3,1,1):(0,0,0),(result[0].Value,result[0].Applies,calls));
    }

    sealed class PublicationProbe : ITlModule
    {
        readonly int _thread=Environment.CurrentManagedThreadId;
        internal Action? DuringLoad;
        public int PairCount {
            get {
                if(_thread==Environment.CurrentManagedThreadId) DuringLoad?.Invoke();
                return 0;
            }
        }
        public ulong PairKey(int n) => throw new NotSupportedException();
        public int FoldLaneBytes(int n) => throw new NotSupportedException();
        public void FoldStep(int n,byte* t,byte* a,byte* b,float v,ushort k,ushort w,ushort j,ushort h,ushort d,sbyte dir,byte* lane) => throw new NotSupportedException();
    }

    public enum Publication { None, Identical, Incompatible, Interrupted }

    [Theory]
    [InlineData(Publication.None, false, false)]
    [InlineData(Publication.None, false, true)]
    [InlineData(Publication.None, true, false)]
    [InlineData(Publication.None, true, true)]
    [InlineData(Publication.Identical, false, false)]
    [InlineData(Publication.Identical, false, true)]
    [InlineData(Publication.Identical, true, false)]
    [InlineData(Publication.Identical, true, true)]
    [InlineData(Publication.Incompatible, false, false)]
    [InlineData(Publication.Incompatible, false, true)]
    [InlineData(Publication.Incompatible, true, false)]
    [InlineData(Publication.Incompatible, true, true)]
    [InlineData(Publication.Interrupted, false, false)]
    [InlineData(Publication.Interrupted, false, true)]
    public void RatedClipBatchesSurviveOnlyCompatiblePublications(Publication publication, bool defer, bool marker)
    {
        var normal = Bake(marker, 3);
        using var world = new TimelineWorld(normal);
        using var players = new PlaybackTable(1);
        using var store = new KindStore(world, players) { PulseHitsEnabled = false };
        Span<RatedClipResult> result = stackalloc RatedClipResult[1];
        result.Clear();
        var calls = 0;
        var system = new RatedClipSystem
        {
            Result = result,
            Probe = [new() { Calls = (nint)(&calls) }],
        };
        system.Run(world, players);
        players.Start(0, 1, 0);
        world.Tick(players);
        system.Run(world, players);
        Assert.Equal(0, calls);
        players.SetSpeed(0, 1, 32);
        world.Tick(players);
        var kind = store.IndexOf(typeof(RatedClipKind).FullName!);
        var row = store.RowOf(0, kind);
        Assert.Equal(2, store.SamplesOf(0));
        Assert.Equal(marker ? 3 : 2, store.Table(kind)->LengthOf(row));
        if (defer) world.Tick(players);
        if (publication == Publication.Incompatible) world.Reload(Bake(marker, 7));
        if (publication == Publication.Interrupted)
        {
            var old=world.PlaybackEpoch;
            var module=new PublicationProbe();
            module.DuringLoad=()=>{
                Assert.True(world.ClipEpoch > old);
                Assert.True(store.HasSamples);
                Assert.Equal(0,store.Table(kind)->DeferredOf(row));
                throw new InvalidOperationException("interrupted before publish");
            };
            TlGenerated.Install(module);
            try {
                Assert.Equal("interrupted before publish",Assert.Throws<InvalidOperationException>(()=>world.Reload(normal)).Message);
            } finally { module.DuringLoad=null; }
        }
        if (publication != Publication.None) world.Reload(normal);
        system.Run(world, players);
        var first = (result[0].Value, result[0].Applies, calls);
        system.Run(world, players);
        var last = (result[0].Value, result[0].Applies, calls);
        Console.WriteLine($"{publication} defer={defer} marker={marker}: first={first} last={last} dropped={store.DroppedPulses}");
        var expected = publication switch
        {
            Publication.None when marker => (67, 2, 3),
            Publication.Incompatible or Publication.Interrupted => (0, 0, 0),
            _ => (56, 2, 2),
        };
        Assert.Equal(expected, first);
        Assert.Equal(first, last);
        Assert.Equal(0L, (long)store.DroppedPulses);
    }

    sealed class DirectionProbe(ulong key) : ITlModule
    {
        internal int Thread = Environment.CurrentManagedThreadId;
        public int PairCount => Thread == Environment.CurrentManagedThreadId ? 1 : 0;
        public ulong PairKey(int index) => key;
        public int FoldLaneBytes(int index) => sizeof(int);
        public void FoldStep(int index, byte* track, byte* a, byte* b, float blend, ushort tick,
            ushort length, ushort within, ushort trackIndex, ushort duration, sbyte dir, byte* lane)
        {
            Assert.Equal(8, (int)duration);
            Assert.Equal(1, (int)length);
            Assert.Equal(0, (int)within);
            Assert.Equal(*(int*)a, *(int*)b);
            *(int*)lane = *(int*)a * 100 + tick * 10 + dir;
        }
    }

    [Fact]
    public void ColdLayoutKeepsTheTwoFoldLanesAndFollowingBakedMarker()
    {
        var archive = Bake(true, 3, true);
        using var initial = new TimelineWorld(archive);
        var tl = initial.SystemView.Timelines;
        ulong key = 0;
        for (var s = 0; s < tl->StageCount; s++)
            if (tl->Stages[s].StepCount > 0) key = tl->Stages[s].Steps->PairKey;
        Assert.NotEqual(0ul, key);
        var probe = new DirectionProbe(key);
        TlGenerated.Install(probe);
        try
        {
            using var rebuilt = new TimelineWorld(archive);
            tl = rebuilt.SystemView.Timelines;
            var seen = new HashSet<uint>();
            for (var s = 0; s < tl->StageCount; s++)
                for (var i = 0; i < tl->Stages[s].StepCount; i++)
                {
                    var p = tl->Stages[s].Steps + i;
                    var t = p->WindowStart;
                    var expected = (t == 1 ? 3 : 5) * 100 + (int)t * 10;
                    var lanes = (int*)p->FoldLane;
                    Assert.True(lanes != null);
                    Assert.Equal((expected+1,expected-1), (lanes[0],lanes[1]));
                    seen.Add(t);
                }
            Assert.True(seen.SetEquals([1u,2u]));
            Assert.True(MarkerTableRegistry.TryResolve(rebuilt,1,0,sizeof(int),out var m));
            Assert.Equal(11, *(int*)m);
            Assert.True(MarkerTableRegistry.TryResolve(rebuilt, 1, 1, 16, out var wide));
            Assert.Equal(16L, wide - m);
            Assert.Equal(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 0, 0, 0, 0 }, new ReadOnlySpan<byte>(wide, 16).ToArray());
            Assert.Equal(new byte[12], new ReadOnlySpan<byte>(m + 4, 12).ToArray());
            Assert.False(MarkerTableRegistry.TryResolve(rebuilt, 1, 1, 17, out _));
            Assert.False(MarkerTableRegistry.TryResolve(rebuilt, 1, 2, 1, out _));
        }
        finally { probe.Thread = -1; }
    }


    static byte[] Bake(bool marker, int first, bool mixedWidths = false)
    {
        var line = new TypedTimeline { Name = "line", Duration = 8 };
        for (var tick = 1; tick <= 2; tick++)
        {
            var track = new TypedTrack { Type = typeof(RatedClipTrack) };
            track.Clips.Add(new TypedClip
            {
                Type = typeof(RatedClipAmount), Start = (uint)tick, End = (uint)(tick + 1),
                Data = BitConverter.GetBytes(tick == 1 ? first : 5),
            });
            line.Tracks.Add(track);
        }
        if (marker)
            line.Markers.Add(new TypedMarker { Type = typeof(RatedClipMarker), Tick = 2, Data = BitConverter.GetBytes(11) });
        if (mixedWidths)
            line.Markers.Add(new TypedMarker { Type = typeof(RatedClipWideMarker), Tick = 3, Data = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12] });
        var baked = LibraryBake.BakeTyped(line, LibraryBake.Manifest(["line"], [], 60));
        var catalog = LibraryBake.Kinds([typeof(RatedClipKind).Assembly]);
        var kinds = LibraryBake.KindPayload("line", baked, catalog);
        return LibraryAssembler.Assemble([new LibraryPart { Name = "line", Tlb = baked, Kinds = kinds }], 60, LibrarySettings.Default);
    }
}

public struct RatedClipWideMarker { public int A, B, C; }
public struct RatedClipAmount { public int Value; }
public struct RatedClipMarker { public int Value; }

[TlState]
public partial struct RatedClipResult { public int Value, Applies; }

public unsafe struct RatedClipProbe
{
    public nint Calls;

    public int Count(int value)
    {
        (*(int*)Calls)++;
        return value;
    }
}

[TlKind(Accepts = KindEntries.Pulses)]
public struct RatedClipKind
{
    public static void Combine(ref int total, in int next) => total += next;

    public static void Apply(in int value, ref RatedClipResult result)
    {
        result.Value = result.Value * 17 + value;
        result.Applies++;
    }
}

[TimelineSystemMember(typeof(RatedClipSystem))]
public struct RatedClipTrack : ITrack<RatedClipTrack, RatedClipAmount>, IBlend<RatedClipAmount>
{
    public void Blend(in RatedClipAmount first, in RatedClipAmount second, float factor, out RatedClipAmount result) => result = first;

    [Pulse(typeof(RatedClipKind), On = ClipEvent.Start)]
    public static int Feed(in Frame<RatedClipTrack, RatedClipAmount> frame, in RatedClipProbe probe) => probe.Count(frame.Clip.Value);
}

[TimelineSystemMember(typeof(RatedClipSystem))]
public struct RatedMarkerTrack : IMarker<RatedClipMarker>
{
    [Pulse(typeof(RatedClipKind), On = ClipEvent.Marker)]
    public static int Feed(in MarkerFrame<RatedClipMarker> frame, in RatedClipProbe probe) => probe.Count(frame.Marker.Value);
}

[TimelineSystem]
public ref partial struct RatedClipSystem
{
    public Span<RatedClipResult> Result;
    public ReadOnlySpan<RatedClipProbe> Probe;
}
