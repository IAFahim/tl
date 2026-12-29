using System.Runtime.InteropServices;
using Tl.Gen.Tlb;
using Tl.Mathematics;
using Tl.Pack.Motion;
using Xunit;

namespace Tl.Packs.Tests;

public sealed class MotionTests
{
    internal const ulong Pinned = 1335420708725243860UL;
    internal const ushort Breathe = 1;
    internal const ushort Glide = 2;
    internal const ushort Hop = 3;

    static byte[] Bytes<T>(T value) where T : unmanaged => MemoryMarshal.AsBytes(new Span<T>(ref value)).ToArray();

    static TlCurve Ramp()
    {
        var curve = default(TlCurve);
        for (var i = 0; i < TlCurve.Samples; i++) curve[i] = i / (float)(TlCurve.Samples - 1);
        return curve;
    }

    static TlCurve Triangle()
    {
        var curve = default(TlCurve);
        for (var i = 0; i < TlCurve.Samples; i++) curve[i] = 1f - Math.Abs(2f * i / (TlCurve.Samples - 1) - 1f);
        return curve;
    }

    static TypedTrack Track<T>(params (uint Start, uint End, T Clip)[] clips) where T : unmanaged
    {
        var track = new TypedTrack { Type = typeof(TlNoSettings<T>) };
        foreach (var (start, end, clip) in clips) track.Clips.Add(new TypedClip { Type = typeof(T), Start = start, End = end, Data = Bytes(clip) });
        return track;
    }

    static readonly MoveClip Right = new() { From = new float3(-2f, 0f, 0f), To = new float3(2f, 0f, 0f), Ease = Ramp() };
    static readonly MoveClip Left = new() { From = new float3(2f, 0f, 0f), To = new float3(-2f, 0f, 0f), Ease = Ramp() };
    static readonly ScaleClip Swell = new() { From = new float3(1f), To = new float3(1.5f), Ease = Triangle() };
    static readonly TintClip Glow = new() { From = new Rgba(1f, 0f, 0f, 1f), To = new Rgba(1f, 1f, 0f, 1f), Ease = Triangle() };
    static readonly SpinClip Turn = new() { FromYaw = 0f, ToYaw = 360f, Ease = Ramp() };
    static readonly MoveClip Jump = new() { From = new float3(4f, 0f, 0f), To = new float3(4f, 1f, 0f), Ease = Triangle() };
    static readonly MoveClip Pull = new() { From = new float3(4f, 0f, 0f), To = new float3(5.5f, 0f, 0f), Ease = Ramp(), Priority = 5 };

    internal static byte[] Library()
    {
        var timelines = new List<TypedTimeline>
        {
            new() { Name = "breathe", Duration = 90, Loops = true, Tracks = { Track((0, 90, Swell)), Track((0, 90, Glow)) } },
            new() { Name = "glide", Duration = 120, Loops = true, Tracks = { Track((0, 60, Right), (60, 120, Left)) } },
            new() { Name = "hop", Duration = 120, Loops = true, Tracks = { Track((0, 120, Turn)), Track((0, 120, Jump)), Track((40, 80, Pull)) } },
        };
        var manifest = LibraryBake.Manifest(timelines.Select(static t => t.Name!).ToList(), [], 60);
        var kinds = LibraryBake.Kinds([typeof(Pose).Assembly]);
        var parts = new List<LibraryPart>();
        foreach (var timeline in timelines)
        {
            var tlb = LibraryBake.BakeTyped(timeline, manifest);
            parts.Add(new LibraryPart { Name = timeline.Name!, Tlb = tlb, Kinds = LibraryBake.KindPayload(timeline.Name!, tlb, kinds), Next = (ushort)LibraryAssembler.NextOf(tlb) });
        }
        return LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
    }

    static float3 At(MoveClip move, int tick, int ticks)
    {
        if (tick == ticks - 1) return move.To;
        var weight = move.Ease.Evaluate(tick / (float)(ticks - 1));
        return move.From + (move.To - move.From) * weight;
    }

    static float3 GlideAt(int tick) => tick < 60 ? At(Right, tick, 60) : At(Left, tick - 60, 60);

    static float3 HopAt(int tick) => tick >= 40 && tick < 80 ? At(Pull, tick - 40, 40) : At(Jump, tick, 120);

    static ulong Mix(ulong h, float v) { var s = new global::Tl.TlStateHash { Value = h }; s.Float(v); return s.Value; }

    static ulong Mix(ulong h, in Pose pose, in Tint tint)
    {
        h = Mix(Mix(Mix(h, pose.Position.x), pose.Position.y), pose.Position.z);
        h = Mix(Mix(Mix(h, pose.Scale.x), pose.Scale.y), pose.Scale.z);
        h = Mix(Mix(h, pose.Yaw), pose.Has);
        return Mix(Mix(Mix(Mix(Mix(h, tint.Color.R), tint.Color.G), tint.Color.B), tint.Color.A), tint.Has);
    }

    internal static ulong Run(byte[] library, int steps, Action<int, Pose[], Tint[]>? checkpoint, out long warm)
    {
        using var world = new TimelineWorld(library);
        using var players = new PlaybackTable(3);
        using var kinds = new KindStore(world, players);
        var poses = new Pose[3];
        var tints = new Tint[3];
        players.Start(0, Glide);
        players.Start(1, Breathe);
        players.Start(2, Hop);
        var h = global::Tl.TlStateHash.Seed;
        warm = 0;
        for (var step = 0; step < steps; step++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            world.Tick(players, true);
            new Tl.Generated.TlAuto_Tl_Pack_Motion { Pose = poses, Tint = tints }.Run(world, players, true);
            var delta = GC.GetAllocatedBytesForCurrentThread() - before;
            if (step >= 10) warm += delta;
            for (var e = 0; e < 3; e++) h = Mix(h, poses[e], tints[e]);
            checkpoint?.Invoke(step + 1, poses, tints);
        }
        return h;
    }

    static void Same(float3 expected, float3 actual)
    {
        Assert.Equal(BitConverter.SingleToInt32Bits(expected.x), BitConverter.SingleToInt32Bits(actual.x));
        Assert.Equal(BitConverter.SingleToInt32Bits(expected.y), BitConverter.SingleToInt32Bits(actual.y));
        Assert.Equal(BitConverter.SingleToInt32Bits(expected.z), BitConverter.SingleToInt32Bits(actual.z));
    }

    static TlFrame<T> Sample<T>(T clip, ushort tick, ushort length, FrameFlags flags) where T : unmanaged
        => new(new Frame<TlNoSettings<T>, T>(default, clip, tick, length, tick, 0, flags));

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(18)]
    [InlineData(60)]
    [InlineData(ushort.MaxValue)]
    public void LastPoseIsExactlyTheAuthoredTarget(ushort length)
    {
        var tick = (ushort)(length - 1);
        var start = new float3(float.MaxValue, -1e25f, 1e36f);
        var finish = new float3(-float.MaxValue, 2f, -3f);
        var color = new Rgba(-0.25f, 1f, 0.375f, 0.75f);
        var falling = Ramp();
        for (var i = 0; i < TlCurve.Samples; i++) falling[i] = 1f - falling[i];
        var move = new MoveClip { From = start, To = finish, Priority = 3, Ease = Ramp() };
        var active = Sample(move, tick, length, default);
        Assert.Equal(tick / (float)length, active.Progress);
        var placed = MoveTrack.Evaluate(active);
        Assert.Equal(3, placed.Priority);
        Same(finish, placed.Value);
        Same(finish, ScaleTrack.Evaluate(Sample(new ScaleClip { From = start, To = finish, Ease = falling }, tick, length, default)));
        var turn = new SpinClip { FromYaw = -float.MaxValue, ToYaw = 90f, Ease = Ramp() };
        Assert.Equal(90f, SpinTrack.Evaluate(Sample(turn, tick, length, default)));
        var other = new Rgba(1e20f, -float.MaxValue, 1e25f, float.MaxValue);
        var tint = new TintClip { From = other, To = color, Ease = TlCurve.Constant(0.25f) };
        Assert.Equal(color, TintTrack.Evaluate(Sample(tint, tick, length, default)));
        if (length > 1)
        {
            Same(start, MoveTrack.Evaluate(Sample(move, 0, length, default)).Value);
            Same(finish, ScaleTrack.Evaluate(Sample(new ScaleClip { From = start, To = finish, Ease = falling }, 0, length, default)));
        }
    }

    [Fact]
    public void EarlierFramesUseTheAuthoredCurve()
    {
        var move = new MoveClip { From = new float3(0f), To = new float3(6f), Ease = Ramp() };
        var turn = new SpinClip { FromYaw = 0, ToYaw = 90f, Ease = Ramp() };
        var scale = new ScaleClip { From = new float3(1f), To = new float3(3f), Ease = Triangle() };
        var tint = new TintClip { From = new Rgba(1, 0, 0, 1), To = new Rgba(0, 1, 1, 0), Ease = TlCurve.Constant(0.25f) };
        for (ushort tick = 0; tick < 60; tick++)
        {
            var expected = tick == 59 ? move.To : new float3(6f * move.Ease.Evaluate(tick / 59f));
            Same(expected, MoveTrack.Evaluate(Sample(move, tick, 60, default)).Value);
        }
        for (ushort tick = 0; tick < 18; tick++)
        {
            var expected = tick == 17 ? 90f : 90f * turn.Ease.Evaluate(tick / 17f);
            Assert.Equal(expected, SpinTrack.Evaluate(Sample(turn, tick, 18, default)));
        }
        Same(new float3(1f + 2f * scale.Ease.Evaluate(0.25f)), ScaleTrack.Evaluate(Sample(scale, 1, 5, default)));
        Assert.Equal(new Rgba(0.75f, 0.25f, 0.25f, 0.75f), TintTrack.Evaluate(Sample(tint, 3, 5, default)));
        Assert.Equal(tint.To, TintTrack.Evaluate(Sample(tint, 4, 5, default)));
        var overshoot = new SpinClip { FromYaw = 20f, ToYaw = 100f, Ease = TlCurve.Constant(1.25f) };
        Assert.Equal(120f, SpinTrack.Evaluate(Sample(overshoot, 1, 3, default)));
        Assert.Equal(100f, SpinTrack.Evaluate(Sample(overshoot, 2, 3, default)));
    }

    [Fact]
    public void PlayingATickBackwardShowsTheTickBeforeIt()
    {
        var bend = Ramp();
        for (var i = 0; i < TlCurve.Samples; i++) bend[i] = MathF.Sin(i * 1.7f) * 1.3f;
        var move = new MoveClip { From = new float3(1.3f, -2.7f, 0.1f), To = new float3(6.1f, 3.3f, -4.9f), Priority = 2, Ease = bend };
        var scale = new ScaleClip { From = move.From, To = move.To, Ease = bend };
        var turn = new SpinClip { FromYaw = 20.3f, ToYaw = -90.7f, Ease = bend };
        var tint = new TintClip { From = new Rgba(1f, 0.1f, 0.3f, 0.7f), To = new Rgba(0.2f, 0.9f, 1f, 0f), Ease = bend };
        foreach (var length in new ushort[] { 1, 2, 18, 60 })
            for (ushort tick = 0; tick < length; tick++)
            {
                var before = (ushort)Math.Max(tick - 1, 0);
                Assert.Equal(MoveTrack.Evaluate(Sample(move, before, length, default)), MoveTrack.Evaluate(Sample(move, tick, length, FrameFlags.Reverse)));
                Assert.Equal(ScaleTrack.Evaluate(Sample(scale, before, length, default)), ScaleTrack.Evaluate(Sample(scale, tick, length, FrameFlags.Reverse)));
                Assert.Equal(SpinTrack.Evaluate(Sample(turn, before, length, default)), SpinTrack.Evaluate(Sample(turn, tick, length, FrameFlags.Reverse)));
                Assert.Equal(TintTrack.Evaluate(Sample(tint, before, length, default)), TintTrack.Evaluate(Sample(tint, tick, length, FrameFlags.Reverse)));
            }
    }

    [Fact]
    public void PositionsMatchAScalarReferenceAndTheOverrideWinsByPriority()
    {
        var checks = 0;
        Run(Library(), 120, (step, poses, tints) =>
        {
            if (step % 30 != 0) return;
            var tick = step - 1;
            Same(GlideAt(tick), poses[0].Position);
            Same(HopAt(tick), poses[2].Position);
            Assert.Equal(1, poses[0].Has);
            Assert.Equal(2, poses[1].Has);
            Assert.Equal(5, poses[2].Has);
            Assert.Equal(0, tints[0].Has);
            Assert.Equal(1, tints[1].Has);
            checks++;
        }, out _);
        Assert.Equal(4, checks);
    }

    static readonly StepClip StepBack = new() { By = new float3(-1.5f, 0f, 0.5f), Ease = Ramp() };

    static byte[] StepLibrary()
    {
        var timelines = new List<TypedTimeline>
        {
            new() { Name = "snap", Duration = 1, Tracks = { Track((0, 1, StepBack)) } },
            new() { Name = "step_back", Duration = 40, Tracks = { Track((0, 30, StepBack)) } },
        };
        var manifest = LibraryBake.Manifest(timelines.Select(static t => t.Name!).ToList(), [], 60);
        var kinds = LibraryBake.Kinds([typeof(Pose).Assembly]);
        var parts = new List<LibraryPart>();
        foreach (var timeline in timelines)
        {
            var tlb = LibraryBake.BakeTyped(timeline, manifest);
            parts.Add(new LibraryPart { Name = timeline.Name!, Tlb = tlb, Kinds = LibraryBake.KindPayload(timeline.Name!, tlb, kinds), Next = (ushort)LibraryAssembler.NextOf(tlb) });
        }
        return LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
    }

    static void Near(float3 expected, float3 actual)
    {
        Assert.InRange(actual.x, expected.x - 1e-5f, expected.x + 1e-5f);
        Assert.InRange(actual.y, expected.y - 1e-5f, expected.y + 1e-5f);
        Assert.InRange(actual.z, expected.z - 1e-5f, expected.z + 1e-5f);
    }

    [Fact]
    public void AStepMovesEachUnitByTheSameOffsetFromWhereItIsAndPlaysBackExactly()
    {
        using var world = new TimelineWorld(StepLibrary());
        using var players = new PlaybackTable(3);
        using var kinds = new KindStore(world, players);
        var starts = new[] { new float3(3f, 0f, 0f), new float3(-7f, 2f, 1f), new float3(0f) };
        var poses = new Pose[3];
        var tints = new Tint[3];
        for (var e = 0; e < 3; e++) poses[e].Position = starts[e];
        players.Start(0, 2);
        players.Start(1, 2);
        players.Start(2, 1);
        void Step(bool forward)
        {
            world.Tick(players, forward);
            new Tl.Generated.TlAuto_Tl_Pack_Motion { Pose = poses, Tint = tints }.Run(world, players, forward);
        }

        var seen = new List<float3[]>();
        for (var tick = 0; tick < 36; tick++)
        {
            Step(true);
            seen.Add(new[] { poses[0].Position, poses[1].Position, poses[2].Position });
            if (tick == 0) Near(starts[2] + StepBack.By, poses[2].Position);
            if (tick == 14)
                for (var e = 0; e < 2; e++) Near(starts[e] + StepBack.By * StepBack.Ease.Evaluate(StepTrack.Along(14, 30)), poses[e].Position);
        }
        for (var e = 0; e < 2; e++)
        {
            Near(starts[e] + StepBack.By, poses[e].Position);
            Assert.Equal(1, poses[e].Has);
        }
        Near(starts[2] + StepBack.By, poses[2].Position);

        for (var back = 1; back <= 20; back++)
        {
            Step(false);
            for (var e = 0; e < 2; e++) Near(seen[35 - back][e], poses[e].Position);
        }
        for (var e = 0; e < 2; e++) Assert.NotEqual(seen[35][e].x, poses[e].Position.x);
        for (var tick = 0; tick < 20; tick++) Step(true);
        for (var e = 0; e < 2; e++) Near(seen[35][e], poses[e].Position);
    }

    [Fact]
    public void SixHundredStepsKeepThePinnedHashAndAllocateNothingWarm()
    {
        var library = Library();
        var golden = Path.Combine(ForceTests.Root(), "tests", "Tl.Packs.Tests", "Motion", "motion.tlib");
        if (Environment.GetEnvironmentVariable("TL_UPDATE_SNAPSHOT") == "1") File.WriteAllBytes(golden, library);
        Assert.Equal(File.ReadAllBytes(golden), library);
        var hash = Run(library, 600, null, out var warm);
        Assert.Equal(hash, Run(library, 600, null, out _));
        Assert.Equal(0L, warm);
        Assert.Equal(Pinned, hash);
    }

    [Fact]
    public void PoseContainsOnlyPortableFieldsAndLeavesPaddingZero()
    {
        Assert.Equal(32, Marshal.SizeOf<Pose>());
        var fields = typeof(Pose).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        Assert.Equal(new[] { "Position", "Scale", "Yaw", "Has" }, fields.Select(static f => f.Name).ToArray());
        var pose = default(Pose);
        MotionPosition.Apply(new Placed { Value = new float3(1f, 2f, 3f), Priority = 1 }, ref pose);
        Assert.Equal(1, pose.Has);
        var raw = MemoryMarshal.AsBytes(new Span<Pose>(ref pose));
        for (var i = 29; i < 32; i++) Assert.Equal(0, raw[i]);
    }

    [Fact]
    public void ThePackUnityTestPinsTheSameLibraryAndHash()
    {
        var tests = Path.Combine(ForceTests.Root(), "packs", "Motion", "Tl.Pack.Motion.Tests");
        Assert.Contains("\"" + Convert.ToBase64String(Library()) + "\"", File.ReadAllText(Path.Combine(tests, "MotionLibraryBytes.cs")));
        Assert.Contains($"const ulong Pinned = {Pinned}UL;", File.ReadAllText(Path.Combine(tests, "MotionPackTests.cs")));
    }
}
