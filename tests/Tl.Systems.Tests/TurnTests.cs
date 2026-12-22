using System.Runtime.InteropServices;
using Tl.Gen.Tlb;
using Xunit;

namespace Tl.Systems.Tests;

public sealed unsafe class TurnTests
{
    public enum Arm { Packed, Plain, Bare }

    const int Rows = 130, Laps = 60;

    static readonly byte[] Library = Bake();

    static byte[] Bake()
    {
        var kinds = LibraryBake.Kinds([typeof(TallyTrack).Assembly]);
        string[] names = ["a-loop", "b-lap", "c-first", "d-second", "e-third", "f-once", "g-one", "h-tail"];
        var manifest = LibraryBake.Manifest(names, [], 60);
        TypedTimeline[] timelines =
        [
            Timeline("a-loop", 7, true, null, (0, 1, 5), (2, 6, 3)), Timeline("b-lap", 1, true, null, (0, 1, 2)), Timeline("c-first", 3, false, "d-second", (0, 2, 4)), Timeline("d-second", 1, false, "e-third", (0, 1, 9)),
            Timeline("e-third", 5, true, null, (0, 5, 1), (4, 5, 6)), Timeline("f-once", 6, false, null, (0, 1, 8), (3, 6, 2)), Timeline("g-one", 1, false, null, (0, 1, 7)), Timeline("h-tail", 4, false, null, (3, 4, 5)),
        ];
        var parts = timelines.Select(timeline =>
        {
            var tlb = LibraryBake.BakeTyped(timeline, manifest);
            return new LibraryPart { Name = timeline.Name!, Tlb = tlb, Next = timeline.Next == null ? (ushort)0 : (ushort)(Array.IndexOf(names, timeline.Next) + 1), Kinds = LibraryBake.KindPayload(timeline.Name!, tlb, kinds) };
        }).ToArray();
        return LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
    }

    static TypedTimeline Timeline(string name, uint duration, bool loops, string? next, params (uint Start, uint End, int Amount)[] clips)
    {
        var timeline = new TypedTimeline { Name = name, Duration = duration, Loops = loops, Next = next };
        foreach (var (start, end, amount) in clips)
        {
            var track = new TypedTrack { Type = typeof(TallyTrack) };
            track.Clips.Add(new TypedClip { Type = typeof(TallyClip), Start = start, End = end, Data = BitConverter.GetBytes(amount) });
            timeline.Tracks.Add(track);
        }
        timeline.Markers.Add(new TypedMarker { Type = typeof(TallyMark), Tick = 0, Data = BitConverter.GetBytes(11) });
        if (duration > 1) timeline.Markers.Add(new TypedMarker { Type = typeof(TallyMark), Tick = duration - 1, Data = BitConverter.GetBytes(17) });
        return timeline;
    }

    sealed class Game : IDisposable
    {
        readonly TimelineWorld _world = new(Library);
        readonly KindStore? _kinds;
        readonly Events<Toll> _tolls = new(64);
        readonly Tally[] _tallies = new Tally[Rows];
        public readonly PlaybackTable Players = new(Rows, 2) { KeepHandovers = true };
        public readonly int[] Heard = new int[Rows];
        int _steps;

        public Game(Arm arm)
        {
            if (arm == Arm.Bare) return;
            _kinds = new KindStore(_world, Players) { DenseEnabled = arm == Arm.Packed };
        }

        public (Tally, int) this[int entity] => (_tallies[entity], Heard[entity]);

        public void Step(bool forward)
        {
            if (_kinds != null) _world.Tick(Players, forward);
            else
            {
                _world.ApplyRequests(Players, forward);
                if (_steps++ != 0) _world.Advance(Players, forward);
            }
            new TallySystem { Tallies = _tallies, Tolls = _tolls.Writer }.Run(_world, Players, forward);
            foreach (var toll in _tolls.Drain()) Heard[toll.Entity.Index] += toll.Value.Amount;
        }

        public void Dispose()
        {
            _tolls.Dispose();
            _kinds?.Dispose();
            Players.Dispose();
            _world.Dispose();
        }
    }

    static (Tally, int)[] Straight(Arm arm, ushort timeline)
    {
        using var game = new Game(arm);
        game.Players.Start(0, timeline);
        var values = new (Tally, int)[Laps + 1];
        for (var at = 1; at <= Laps; at++)
        {
            game.Step(true);
            values[at] = game[0];
        }
        var (tally, heard) = values[^1];
        if (arm != Arm.Bare) Assert.True(tally.Sum != 0 && tally.Starts != 0 && tally.Ends != 0 && tally.Marks != 0, tally.ToString());
        Assert.NotEqual(0, heard);
        return values;
    }

    sealed class Walker
    {
        public int At = -1, Phase, Rate = 16;
        public bool Back, Crossed = true, Paused;

        public void Step(bool world)
        {
            if (Paused) return;
            var sum = Phase + Rate;
            Phase = sum & 15;
            var forward = world != Back;
            for (var n = sum >> 4; n > 0; n--)
            {
                if (forward != Crossed) Crossed = forward;
                At += forward ? 1 : -1;
            }
        }

        public int Sum => Crossed ? At + 1 : At;
    }

    [Theory]
    [InlineData(Arm.Packed, 1)]
    [InlineData(Arm.Packed, 2)]
    [InlineData(Arm.Packed, 3)]
    [InlineData(Arm.Plain, 1)]
    [InlineData(Arm.Plain, 2)]
    [InlineData(Arm.Plain, 3)]
    [InlineData(Arm.Bare, 1)]
    [InlineData(Arm.Bare, 2)]
    [InlineData(Arm.Bare, 3)]
    public void EveryZigzagLeavesExactlyTheTicksThatWereNotPlayedBack(Arm arm, ushort timeline)
    {
        var expected = Straight(arm, timeline);
        for (var seed = 0; seed < 40; seed++)
        {
            var random = new Random(seed * 31 + timeline);
            using var game = new Game(arm);
            var walkers = new Walker[Rows];
            for (var e = 0; e < Rows; e++)
            {
                walkers[e] = new Walker();
                game.Players.Start(e, timeline);
            }
            var world = true;
            var own = seed % (arm == Arm.Bare ? 3 : 4);
            for (var step = 0; step < 120; step++)
            {
                if (step > 0 && random.Next(own == 1 ? 1000 : 6) == 0) world = !world;
                for (var e = 0; e < Rows; e++)
                {
                    var walker = walkers[e];
                    if (step > 0 && own != 0 && random.Next(9) == 0) game.Players.Reverse(e, Playing(game, e), walker.Back = !walker.Back);
                    if (step > 0 && own == 2 && random.Next(9) == 0)
                    {
                        if (walker.Paused = !walker.Paused) game.Players.Pause(e, Playing(game, e));
                        else game.Players.Resume(e, Playing(game, e));
                    }
                    if (step > 0 && own == 3 && random.Next(9) == 0)
                    {
                        walker.Rate = random.Next(4) switch { 0 => 16, 1 => 8, 2 => 48, _ => random.Next(1, 60) };
                        if (walker.Rate == 16) walker.Phase = 0;
                        game.Players.SetSpeed(e, Playing(game, e), (ushort)walker.Rate);
                    }
                    var ahead = new Walker { At = walker.At, Phase = walker.Phase, Rate = walker.Rate, Back = walker.Back, Paused = walker.Paused };
                    ahead.Step(world);
                    if (ahead.At < 0 || ahead.At >= Laps - 1) game.Players.Reverse(e, Playing(game, e), walker.Back = !walker.Back);
                    ahead = new Walker { At = walker.At, Phase = walker.Phase, Rate = walker.Rate, Back = walker.Back, Paused = walker.Paused };
                    ahead.Step(world);
                    if (ahead.At < 0 || ahead.At >= Laps - 1) { walker.Rate = 16; walker.Phase = 0; game.Players.SetSpeed(e, Playing(game, e), 16); }
                    walker.Step(world);
                }
                game.Step(world);
                for (var e = 0; e < Rows; e++)
                    if (expected[walkers[e].Sum] != game[e]) Assert.Fail($"{arm} timeline {timeline} seed {seed} step {step} entity {e} at {walkers[e].At} crossed {(walkers[e].Crossed ? "forward" : "backward")}, world {(world ? "forward" : "backward")}: {game[e]}, expected {expected[walkers[e].Sum]}, slot {Show(game, e)}");
            }
        }
    }

    static string Show(Game game, int entity)
    {
        var slot = game.Players.View.SlotOf(entity, 0);
        return $"{slot->Timeline}@{slot->Tick} {slot->Flags} rate {slot->Rate} phase {slot->Phase}";
    }

    static ushort Playing(Game game, int entity) => game.Players.SystemView.SlotOf(entity, 0)->Timeline;

    [Theory]
    [CombinatorialArms]
    public void PlayingBackPastTheStartLeavesNothing(Arm arm, ushort timeline, bool verb)
    {
        for (var forth = 1; forth < 12; forth++)
        {
            using var game = new Game(arm);
            for (var e = 0; e < Rows; e++) game.Players.Start(e, timeline);
            for (var i = 0; i < forth; i++) game.Step(true);
            for (var e = 0; e < Rows; e++)
                if (verb && Playing(game, e) != 0) game.Players.Reverse(e, Playing(game, e), true);
            var gone = !verb || Playing(game, 0) != 0;
            for (var i = 0; i < forth + 2; i++) game.Step(verb);
            for (var e = 0; e < Rows && gone; e++) Assert.True(default((Tally, int)) == game[e] || Ended(timeline, forth), $"{arm} timeline {timeline} after {forth} ticks: {game[e]}");
        }
    }

    [Theory]
    [InlineData(Arm.Packed)]
    [InlineData(Arm.Plain)]
    [InlineData(Arm.Bare)]
    public void APlaybackReversedBeforeItsFirstTickCrossesThatTickOnce(Arm arm)
    {
        using var game = new Game(arm);
        game.Players.Start(0, 1, 3);
        game.Players.Reverse(0, 1, true);
        game.Players.Start(1, 1);
        game.Players.Start(1, 6);
        game.Players.Reverse(1, 1, true);
        game.Step(true);
        var once = Enumerable.Range(0, 2).Select(e => game[e].Item2).ToArray();
        Assert.Equal([-(5 + 3) * 3, -5 * 5 + 5 * 8], once);
        game.Step(true);
        Assert.Equal(once[0] - (5 + 2) * 3, game[0].Item2);
    }

    static bool Ended(ushort timeline, int forth) => forth > timeline switch { 6 => 6, 7 => 1, _ => 4 };

    sealed class CombinatorialArmsAttribute : Xunit.Sdk.DataAttribute
    {
        public override IEnumerable<object[]> GetData(System.Reflection.MethodInfo method)
        {
            foreach (var arm in Enum.GetValues<Arm>())
                foreach (var timeline in new ushort[] { 6, 7, 8 })
                    foreach (var verb in new[] { false, true }) yield return [arm, timeline, verb];
        }
    }
}

[TlState]
public partial struct Tally : IEquatable<Tally>
{
    public int Sum, Starts, Ends, Marks;

    public readonly bool Equals(Tally other) => (Sum, Starts, Ends, Marks) == (other.Sum, other.Starts, other.Ends, other.Marks);
    public override readonly bool Equals(object? other) => other is Tally tally && Equals(tally);
    public override readonly int GetHashCode() => (Sum, Starts, Ends, Marks).GetHashCode();
    public static bool operator ==(Tally a, Tally b) => a.Equals(b);
    public static bool operator !=(Tally a, Tally b) => !a.Equals(b);
    public override readonly string ToString() => $"sum {Sum} starts {Starts} ends {Ends} marks {Marks}";
}

public struct TallyClip { public int Amount; }

public struct TallyMark { public int Amount; }

public struct Toll { public int Amount; }

[TlKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
public struct TallyStarts { public static void Apply(in int amount, ref Tally tally) => tally.Starts += amount; }

[TimelineKind(Combine = KindCombine.Sum, Accepts = KindEntries.Pulses)]
public struct TallyEnds
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Tally tally) => tally.Ends += total;
}

[TlKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
public struct TallyMarks { public static void Apply(in int amount, ref Tally tally) => tally.Marks += amount; }

[TimelineKind(Combine = KindCombine.Sum)]
public struct TallySum
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Tally tally) => tally.Sum += total;
}

[TimelineSystemMember(typeof(TallySystem))]
public struct TallyTrack : ITrack<TallyTrack, TallyClip>, IBlend<TallyClip>
{
    public void Blend(in TallyClip first, in TallyClip second, float factor, out TallyClip result) => result = first;

    [Feeds(typeof(TallySum))]
    public static int Every(in Frame<TallyTrack, TallyClip> frame) => frame.Direction * frame.Clip.Amount * (3 + frame.Tick * frame.Tick);

    [Pulse(typeof(TallyStarts), On = ClipEvent.Start)]
    public static int Start(in Frame<TallyTrack, TallyClip> frame) => frame.Direction * frame.Clip.Amount;

    [Pulse(typeof(TallyEnds), On = ClipEvent.End)]
    public static int End(in Frame<TallyTrack, TallyClip> frame) => frame.Direction * frame.Clip.Amount;

    public static void ExecuteActive(in Frame<TallyTrack, TallyClip> frame, ref Events<Toll> tolls) => tolls.Raise(new Toll { Amount = frame.Direction * frame.Clip.Amount * (5 + frame.Tick) });
}

[TimelineSystemMember(typeof(TallySystem))]
public struct TallyMarkTrack : IMarker<TallyMark>
{
    [Pulse(typeof(TallyMarks), On = ClipEvent.Marker)]
    public static int Mark(in MarkerFrame<TallyMark> frame) => frame.Direction * frame.Marker.Amount;
}

[TimelineSystem]
public ref partial struct TallySystem
{
    public Span<Tally> Tallies;
    public Events<Toll> Tolls;
}
