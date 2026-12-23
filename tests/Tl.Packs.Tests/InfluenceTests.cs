using System.Runtime.InteropServices;
using Tl.Gen.Tlb;
using Tl.Mathematics;
using Tl.Pack.Influence;
using Xunit;

namespace Tl.Packs.Tests;

public sealed class InfluenceTests
{
    internal const ulong Pinned = 11919029966980232776UL;
    internal const ushort Glow = 1;

    static byte[] Bytes<T>(T value) where T : unmanaged => MemoryMarshal.AsBytes(new Span<T>(ref value)).ToArray();

    static TypedTrack Track<T>(params (uint Start, uint End, T Clip)[] clips) where T : unmanaged
    {
        var track = new TypedTrack { Type = typeof(TlNoSettings<T>) };
        foreach (var (start, end, clip) in clips) track.Clips.Add(new TypedClip { Type = typeof(T), Start = start, End = end, Data = Bytes(clip) });
        return track;
    }

    static TlCurve Ramp(float from, float to)
    {
        var curve = default(TlCurve);
        for (var i = 0; i < TlCurve.Samples; i++) curve[i] = from + (to - from) * i / (TlCurve.Samples - 1);
        return curve;
    }

    internal static readonly AuraClip Swell = new() { Gain = 12, Envelope = Ramp(0f, 1f) };
    internal static readonly AuraClip Steady = new() { Gain = 5, Envelope = TlCurve.Constant(1f) };
    internal static readonly AuraClip Repel = new() { Gain = -7, Envelope = Ramp(1f, 0.25f) };
    internal static readonly MarkClip Scent = new() { Gain = 9, Ticks = 240 };
    internal static readonly MarkClip Scorch = new() { Gain = -4, Ticks = 30 };

    internal static byte[] Library()
    {
        var timelines = new List<TypedTimeline>
        {
            new() { Name = "glow", Duration = 120, Tracks = { Track((10, 90, Swell)), Track((40, 70, Steady)), Track((20, 21, Scent), (60, 61, Scorch)) } },
            new() { Name = "pulse", Duration = 48, Loops = true, Tracks = { Track((8, 40, Steady)), Track((8, 9, Scent)) } },
            new() { Name = "ward", Duration = 90, Channel = "fx", Tracks = { Track((0, 60, Repel)), Track((0, 1, Scorch)) } },
        };
        var manifest = LibraryBake.Manifest(timelines.Select(static t => t.Name!).ToList(), ["fx"], 60);
        var kinds = LibraryBake.Kinds([typeof(AuraClip).Assembly]);
        var parts = new List<LibraryPart>();
        foreach (var timeline in timelines)
        {
            var tlb = LibraryBake.BakeTyped(timeline, manifest);
            parts.Add(new LibraryPart { Name = timeline.Name!, Tlb = tlb, Kinds = LibraryBake.KindPayload(timeline.Name!, tlb, kinds), Next = (ushort)LibraryAssembler.NextOf(tlb) });
        }
        var settings = LibrarySettings.Default;
        settings.ChannelCount = 1;
        return LibraryAssembler.Assemble(parts, 60, settings);
    }

    static int AuraGain(in AuraClip clip, int within, int length)
    {
        var scaled = clip.Gain * clip.Envelope.Evaluate(length == 0 ? 0f : within / (float)length);
        return (int)(scaled >= 0f ? scaled + 0.5f : scaled - 0.5f);
    }

    static int GlowAuraGainAfter(int steps)
    {
        var tick = steps - 1;
        if (tick >= 120) return 0;
        var any = false;
        var total = 0;
        if (tick >= 10 && tick < 90)
        {
            total += AuraGain(Swell, tick - 10, 80);
            any = true;
        }
        if (tick >= 40 && tick < 70)
        {
            total += AuraGain(Steady, tick - 40, 30);
            any = true;
        }
        return any ? total : 0;
    }

    static Emission[] RunGlow(byte[] library, int forwardSteps, int backwardSteps)
    {
        using var world = new TimelineWorld(library);
        using var players = new PlaybackTable(1);
        using var kinds = new KindStore(world, players);
        var emission = new Emission[1];
        players.Start(0, Glow);
        for (var step = 0; step < forwardSteps + backwardSteps; step++)
        {
            var forward = step < forwardSteps;
            world.Tick(players, forward);
            new Tl.Generated.TlAuto_Tl_Pack_Influence { C0_Emission = emission }.Run(world, players, forward);
        }
        return emission;
    }

    [Fact]
    public void AnAurasGainFollowsItsEnvelopeAndDropsToZeroWhereNoClipPlays()
    {
        var library = Library();
        foreach (var steps in new[] { 1, 10, 11, 30, 41, 55, 70, 71, 89, 90, 91, 119 })
            Assert.Equal(GlowAuraGainAfter(steps), RunGlow(library, steps, 0)[0].AuraGain);
        Assert.Equal(0, RunGlow(library, 95, 0)[0].AuraGain);
    }

    [Fact]
    public void EachMarkIsLeftOnceAtItsClipStart()
    {
        var library = Library();
        var beforeAny = RunGlow(library, 20, 0)[0];
        var afterScent = RunGlow(library, 21, 0)[0];
        var afterBoth = RunGlow(library, 110, 0)[0];
        Assert.Equal(0, beforeAny.MarksLeft);
        Assert.Equal((1, Scent.Gain, Scent.Ticks), (afterScent.MarksLeft, afterScent.MarkGainSum, afterScent.MarkTicksSum));
        Assert.Equal((2, Scent.Gain + Scorch.Gain, Scent.Ticks + Scorch.Ticks), (afterBoth.MarksLeft, afterBoth.MarkGainSum, afterBoth.MarkTicksSum));
    }

    [Fact]
    public void RunningBackOverTheMarksTakesThemBackExactly()
    {
        var library = Library();
        var forwardOnly = RunGlow(library, 45, 0)[0];
        var thereAndBack = RunGlow(library, 110, 65)[0];
        Assert.Equal(forwardOnly, thereAndBack);
        Assert.Equal(default, RunGlow(library, 110, 110)[0] with { AuraGain = 0 });
    }

    static uint Next(ref uint state)
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        return state;
    }

    static ulong Mix(ulong h, int v) { var s = new global::Tl.TlStateHash { Value = h }; s.Int(v); return s.Value; }

    internal static ulong Play(byte[] library, int rows, int steps, out long warm)
    {
        using var world = new TimelineWorld(library);
        using var players = new PlaybackTable(rows);
        using var kinds = new KindStore(world, players);
        var emission = new Emission[rows];
        var rng = 0x6D2B79F5u;
        var h = global::Tl.TlStateHash.Seed;
        warm = 0;
        for (var step = 0; step < steps; step++)
        {
            var forward = !(step >= 300 && step < 340);
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var e = 0; e < rows; e++)
            {
                var r = Next(ref rng);
                switch (r & 7)
                {
                    case 0:
                        players.Start(e, (ushort)(1 + (r >> 8) % 3));
                        break;
                    case 1:
                        if (((r >> 8) & 3) == 0) players.Stop(e, (ushort)(1 + (r >> 10) % 3));
                        break;
                    case 2:
                        if (((r >> 8) & 31) == 0) players.StopAll(e);
                        break;
                }
            }
            world.Tick(players, forward);
            new Tl.Generated.TlAuto_Tl_Pack_Influence { C0_Emission = emission }.Run(world, players, forward);
            var delta = GC.GetAllocatedBytesForCurrentThread() - before;
            if (step >= 100) warm += delta;
            for (var e = 0; e < rows; e++)
                h = Mix(Mix(Mix(Mix(h, emission[e].AuraGain), emission[e].MarksLeft), emission[e].MarkGainSum), emission[e].MarkTicksSum);
        }
        return h;
    }

    [Fact]
    public void SixHundredMixedStepsKeepThePinnedHashAndAllocateNothingWarm()
    {
        var library = Library();
        var golden = Path.Combine(ForceTests.Root(), "tests", "Tl.Packs.Tests", "Influence", "influence.tlib");
        if (Environment.GetEnvironmentVariable("TL_UPDATE_SNAPSHOT") == "1") File.WriteAllBytes(golden, library);
        Assert.Equal(File.ReadAllBytes(golden), library);
        var hash = Play(library, 8, 600, out var warm);
        Assert.Equal(hash, Play(library, 8, 600, out _));
        Assert.Equal(0L, warm);
        Assert.Equal(Pinned, hash);
    }

    [Fact]
    public void ThePackUnityTestPinsTheSameLibraryAndHash()
    {
        var tests = Path.Combine(ForceTests.Root(), "packs", "Influence", "Tests");
        Assert.Contains("\"" + Convert.ToBase64String(Library()) + "\"", File.ReadAllText(Path.Combine(tests, "InfluenceLibraryBytes.cs")));
        Assert.Contains($"const ulong Pinned = {Pinned}UL;", File.ReadAllText(Path.Combine(tests, "InfluencePackTests.cs")));
    }

    [Fact]
    public void ThePackKeepsTheFoldLayoutOfItsClipsAndColumn()
    {
        Assert.Equal(4 + 4 * TlCurve.Samples, Marshal.SizeOf<AuraClip>());
        Assert.Equal(8, Marshal.SizeOf<MarkClip>());
        Assert.Equal(16, Marshal.SizeOf<Emission>());
    }
}
