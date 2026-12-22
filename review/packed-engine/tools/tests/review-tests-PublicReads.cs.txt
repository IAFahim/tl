using System.Text;
using Tl.Gen.Tlb;
using Xunit;
using Xunit.Abstractions;

namespace Tl.Packs.Tests;

public sealed unsafe class PublicReadsTests(ITestOutputHelper output)
{
    static byte[] Library()
    {
        var names = new List<string> { "a_walk", "b_once" };
        var manifest = LibraryBake.Manifest(names, ["body"], 60);
        var kinds = LibraryBake.Kinds([typeof(Pack.Motion.MoveClip).Assembly]);
        var parts = new List<LibraryPart>();
        foreach (var name in names)
        {
            var timeline = new TypedTimeline { Name = name, Duration = 40, Loops = name == "a_walk", Channel = name == "a_walk" ? "body" : null };
            var track = new TypedTrack { Type = typeof(TlNoSettings<>).MakeGenericType(typeof(Pack.Motion.StepClip)) };
            var clip = new Pack.Motion.StepClip();
            track.Clips.Add(new TypedClip { Type = clip.GetType(), Start = 0, End = 40, Data = System.Runtime.InteropServices.MemoryMarshal.AsBytes(new Span<Pack.Motion.StepClip>(ref clip)).ToArray() });
            timeline.Tracks.Add(track);
            var tlb = LibraryBake.BakeTyped(timeline, manifest);
            parts.Add(new LibraryPart { Name = name, Tlb = tlb, Kinds = LibraryBake.KindPayload(name, tlb, kinds), Next = (ushort)LibraryAssembler.NextOf(tlb) });
        }
        return LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
    }

    static void Step(TimelineWorld world, PlaybackTable players, Pack.Motion.Pose[] poses, Pack.Motion.Tint[] tints)
    {
        world.Tick(players, true);
        new Tl.Generated.TlAuto_Tl_Pack_Motion { C0_Pose = poses, C1_Tint = tints }.Run(world, players, true);
    }

    [Fact]
    public void AViewKeptAcrossTicksReadsTheLiveTick()
    {
        using var world = new TimelineWorld(Library());
        using var players = new PlaybackTable(4, 2);
        using var kinds = new KindStore(world, players);
        var poses = new Pack.Motion.Pose[4]; var tints = new Pack.Motion.Tint[4];
        for (var e = 0; e < 4; e++) players.Start(e, 1);
        for (var i = 0; i < 5; i++) Step(world, players, poses, tints);
        var kept = players.View;
        var text = new StringBuilder();
        var stale = 0;
        for (var i = 0; i < 5; i++)
        {
            Step(world, players, poses, tints);
            var seen = kept.SlotOf(0, 0)->Tick;
            players.Find(0, players.View.SlotOf(0, 0)->Channel, out var now);
            text.Append($"{seen}/{now.Tick} ");
            if (seen != now.Tick) stale++;
            kept = i == 0 ? kept : kept;
        }
        output.WriteLine("kept view / Find: " + text);
        Assert.True(stale == 0, "kept view / Find: " + text);
    }

    [Fact]
    public void AViewKeptAcrossTicksReadsTheLiveTickWithNoOtherRead()
    {
        using var world = new TimelineWorld(Library());
        using var players = new PlaybackTable(4, 2);
        using var kinds = new KindStore(world, players);
        var poses = new Pack.Motion.Pose[4]; var tints = new Pack.Motion.Tint[4];
        for (var e = 0; e < 4; e++) players.Start(e, 1);
        for (var i = 0; i < 5; i++) Step(world, players, poses, tints);
        var kept = players.View;
        var from = kept.SlotOf(0, 0)->Tick;
        for (var i = 0; i < 5; i++) Step(world, players, poses, tints);
        Assert.Equal(from + 5, kept.SlotOf(0, 0)->Tick);
    }

    [Fact]
    public void AWriteThroughThePublicViewIsPlayed()
    {
        using var world = new TimelineWorld(Library());
        using var players = new PlaybackTable(4, 2);
        using var kinds = new KindStore(world, players);
        var poses = new Pack.Motion.Pose[4]; var tints = new Pack.Motion.Tint[4];
        for (var e = 0; e < 4; e++) players.Start(e, 1);
        for (var i = 0; i < 5; i++) Step(world, players, poses, tints);
        players.View.SlotOf(0, 0)->Tick = 20;
        Step(world, players, poses, tints);
        players.Find(0, players.View.SlotOf(0, 0)->Channel, out var now);
        Assert.Equal(21, now.Tick);
    }

    [Fact]
    public void PublicReadersAgreeWithoutAnEarlierSettle()
    {
        var text = new StringBuilder();
        using var world = new TimelineWorld(Library());
        using var players = new PlaybackTable(70, 2);
        using var kinds = new KindStore(world, players);
        var poses = new Pack.Motion.Pose[70]; var tints = new Pack.Motion.Tint[70];
        var random = new Random(5);
        for (var step = 0; step < 300; step++)
        {
            for (var n = random.Next(3); n > 0; n--)
            {
                var e = random.Next(70); var id = (ushort)random.Next(1, 3);
                switch (random.Next(6)) { case 0: players.Stop(e, id); break; case 1: players.Pause(e, id); break; case 2: players.Resume(e, id); break; case 3: players.Seek(e, id, (ushort)random.Next(40)); break; default: players.Start(e, id, (ushort)random.Next(5), (uint)random.Next(3)); break; }
            }
            Step(world, players, poses, tints);
            for (var e = step % 7; e < 70; e += 7)
            {
                text.Append(players.IsPlaying(e, 1) ? '1' : '0').Append(players.IsPlaying(e, 2) ? '1' : '0').Append(players.CountOf(e)).Append('k').Append(players.InstanceKeyOf(e, 0));
                if (e % 2 == 0) { var f = players.Find(e, (byte)(step % 3), out var p); text.Append(f ? $"[{p.Timeline},{p.Tick},{p.Flags}]" : "[]"); }
            }
            if (step % 50 == 0) { var view = players.View; for (var e = 0; e < 70; e++) for (var i = 0; i < view.CountOf(e); i++) text.Append(*(ulong*)view.SlotOf(e, i)).Append(' '); }
        }
        var digest = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())))[..16];
        System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "reads-" + (typeof(KindStore).GetMethod("PackedOf") is null ? "main" : "new") + ".txt"), text.ToString());
        output.WriteLine("digest " + digest);
    }
}

public sealed unsafe class PublicPulseReadsTests(Xunit.Abstractions.ITestOutputHelper output)
{
    static T Filled<T>(int seed) where T : unmanaged
    {
        object boxed = default(T);
        foreach (var f in typeof(T).GetFields()) if (f.FieldType == typeof(int)) f.SetValue(boxed, seed);
        return (T)boxed;
    }

    static TypedTrack Track<T>(params (uint From, uint To)[] at) where T : unmanaged
    {
        var track = new TypedTrack { Type = typeof(TlNoSettings<>).MakeGenericType(typeof(T)) };
        foreach (var (from, to) in at) { var clip = Filled<T>(3); track.Clips.Add(new TypedClip { Type = typeof(T), Start = from, End = to, Data = System.Runtime.InteropServices.MemoryMarshal.AsBytes(new Span<T>(ref clip)).ToArray() }); }
        return track;
    }

    [Fact]
    public void EntriesAndHitsBetweenTickAndRun()
    {
        var manifest = LibraryBake.Manifest(["a"], [], 60);
        var kinds = LibraryBake.Kinds([typeof(Pack.Stats.HitClip).Assembly]);
        var timeline = new TypedTimeline { Name = "a", Duration = 12, Loops = true };
        timeline.Tracks.Add(Track<Pack.Stats.HitClip>((1, 3), (6, 8)));
        timeline.Tracks.Add(Track<Pack.Stats.BuffClip>((2, 5)));
        timeline.Tracks.Add(Track<Pack.Stats.PoisonClip>((0, 12)));
        var tlb = LibraryBake.BakeTyped(timeline, manifest);
        var library = LibraryAssembler.Assemble([new LibraryPart { Name = "a", Tlb = tlb, Kinds = LibraryBake.KindPayload("a", tlb, kinds), Next = (ushort)LibraryAssembler.NextOf(tlb) }], 60, LibrarySettings.Default);
        using var world = new TimelineWorld(library);
        using var players = new PlaybackTable(4, 2);
        using var store = new KindStore(world, players);
        var health = new Pack.Stats.Health[4]; var attack = new Pack.Stats.Attack[4];
        for (var e = 0; e < 4; e++) players.Start(e, 1);
        var entries = new StringBuilder(); var hits = new StringBuilder();
        for (var step = 0; step < 40; step++)
        {
            world.Tick(players, true);
            for (var k = 0; k < store.KindCount; k++)
            {
                var table = store.Table(k);
                if (table != null) for (var r = 0; r < table->Rows; r++) entries.Append(table->Length[r]);
                entries.Append(',');
                if (step % 2 == 0) hits.Append(store.PulseHitsOf(k)->Count).Append(',');
            }
            new Tl.Generated.TlAuto_Tl_Pack_Stats { C0_Health = health, C1_Attack = attack }.Run(world, players, true);
            entries.Append(' '); hits.Append(' ');
        }
        output.WriteLine($"health {health[0].Value} attack {attack[0].Bonus}");
        Assert.Fail($"health {health[0].Value} attack {attack[0].Bonus}\nentries {entries}\nhits {hits}");
    }
}
