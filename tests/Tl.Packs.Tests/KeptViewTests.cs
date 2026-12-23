using System.Runtime.InteropServices;
using Tl.Gen.Tlb;
using Tl.Pack.Motion;
using Xunit;

namespace Tl.Packs.Tests;

public sealed unsafe class KeptViewTests : IDisposable
{
    readonly TimelineWorld _world = new(Library());
    readonly PlaybackTable _players = new(4, 2);
    readonly KindStore _kinds;
    readonly Pose[] _poses = new Pose[4];
    readonly Tint[] _tints = new Tint[4];

    public KeptViewTests()
    {
        _kinds = new KindStore(_world, _players);
        for (var e = 0; e < 4; e++) _players.Start(e, 1);
        Step(5);
        Assert.True(_players.SystemView.IsDense(0));
    }

    public void Dispose()
    {
        _kinds.Dispose();
        _players.Dispose();
        _world.Dispose();
    }

    static byte[] Library()
    {
        var manifest = LibraryBake.Manifest(["walk"], ["body"], 60);
        var clip = new StepClip();
        var timeline = new TypedTimeline { Name = "walk", Duration = 40, Loops = true, Channel = "body" };
        var track = new TypedTrack { Type = typeof(TlNoSettings<StepClip>) };
        track.Clips.Add(new TypedClip { Type = typeof(StepClip), Start = 0, End = 40, Data = MemoryMarshal.AsBytes(new Span<StepClip>(ref clip)).ToArray() });
        timeline.Tracks.Add(track);
        var tlb = LibraryBake.BakeTyped(timeline, manifest);
        return LibraryAssembler.Assemble([new LibraryPart { Name = "walk", Tlb = tlb, Kinds = LibraryBake.KindPayload("walk", tlb, LibraryBake.Kinds([typeof(MoveClip).Assembly])), Next = (ushort)LibraryAssembler.NextOf(tlb) }], 60, LibrarySettings.Default);
    }

    void Step(int steps)
    {
        for (var i = 0; i < steps; i++)
        {
            _world.Tick(_players);
            new Tl.Generated.TlAuto_Tl_Pack_Motion { C0_Pose = _poses, C1_Tint = _tints }.Run(_world, _players);
        }
    }

    [Fact]
    public void ReadingTheViewAgainBringsAKeptPointerUpToDate()
    {
        var slot = _players.View.SlotOf(0, 0);
        var from = slot->Tick;
        for (var i = 1; i < 6; i++)
        {
            Step(1);
            _ = _players.View;
            Assert.Equal(from + i, slot->Tick);
        }
        Assert.True(_players.SystemView.IsDense(0));
    }

    [Fact]
    public void AWriteThroughAViewIsPlayedByTheNextTick()
    {
        foreach (var tick in new ushort[] { 20, 7 })
        {
            var slot = _players.View.SlotOf(0, 0);
            slot->Tick = tick;
            Step(1);
            Assert.True(_players.Find(0, slot->Channel, out var now));
            Assert.Equal(tick + 1, now.Tick);
            Step(3);
        }
    }
}
