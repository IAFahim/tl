using System.Runtime.InteropServices;
using Tl.Gen.Tlb;
using Xunit;

namespace Tl.Systems.Tests;

public sealed class WhileGamesTests
{
    const int Rows = 130, Timelines = 10;

    static byte[] Bake(Random random, out int[] durations)
    {
        var kinds = LibraryBake.Kinds([typeof(GazeTrack).Assembly]);
        var names = Enumerable.Range(1, Timelines).Select(static i => $"line{i:D2}").ToList();
        var manifest = LibraryBake.Manifest(names, [], 60);
        durations = new int[Timelines + 1];
        var parts = new List<LibraryPart>();
        foreach (var name in names)
        {
            var duration = durations[parts.Count + 1] = 1 + random.Next(12);
            var line = new TypedTimeline { Name = name, Duration = (uint)duration, Loops = random.Next(5) < 2 };
            if (!line.Loops && random.Next(3) == 0) line.Next = names[random.Next(names.Count)];
            for (var tracks = 1 + random.Next(2); tracks > 0; tracks--) line.Tracks.Add(Track(random, duration));
            var tlb = LibraryBake.BakeTyped(line, manifest);
            parts.Add(new LibraryPart { Name = name, Tlb = tlb, Kinds = LibraryBake.KindPayload(name, tlb, kinds), Next = (ushort)LibraryAssembler.NextOf(tlb) });
        }
        return LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
    }

    static TypedTrack Track(Random random, int duration)
    {
        var track = new TypedTrack { Type = typeof(TlNoSettings<GazeClip>), Data = new byte[1] };
        for (int at = random.Next(3) == 0 ? 0 : random.Next(duration), last = 0; at < duration;)
        {
            var end = Math.Min(duration, Math.Max(last + 1, at + 1 + random.Next(6)));
            var clip = new GazeClip { Near = 1 << random.Next(12), Far = random.Next(1, 40) };
            track.Clips.Add(new TypedClip { Type = typeof(GazeClip), Start = (uint)at, End = (uint)end, Data = MemoryMarshal.AsBytes(new Span<GazeClip>(ref clip)).ToArray() });
            (at, last) = (end - at > 3 && last <= at && random.Next(2) == 0 ? end - 1 - random.Next(2) : end + random.Next(4), end);
        }
        return track;
    }

    sealed class Game : IDisposable
    {
        readonly TimelineWorld _world;
        readonly KindStore _kinds;
        readonly Paid[] _paid = new Paid[Rows];
        readonly Sight[] _sights = new Sight[Rows];
        public readonly PlaybackTable Players;
        public bool Lists { get; private set; }

        public Game(byte[] library, bool packed, bool keepsHandovers)
        {
            _world = new(library);
            Players = new(Rows, 4) { KeepHandovers = keepsHandovers };
            _kinds = new(_world, Players) { DenseEnabled = packed };
        }

        public void Step(bool forward)
        {
            _world.Tick(Players, forward);
            new GazeSystem { Paid = _paid, Sights = _sights }.Run(_world, Players, forward);
            Lists |= _kinds.HasLists(_kinds.IndexOf("Tl.Derived.While_Tl_Systems_Tests_Sight"));
        }

        public (int Paid, int Value, float Mix, bool Synthetic) this[int entity] => (_paid[entity].Sum, _sights[entity].Value, _sights[entity].Mix, _sights[entity].Synthetic);

        public void Dispose()
        {
            _kinds.Dispose();
            Players.Dispose();
            _world.Dispose();
        }
    }

    static void Ask(PlaybackTable players, int request, int entity, ushort timeline, int at, int amount)
    {
        switch (request)
        {
            case 0 or 1: players.Start(entity, timeline); break;
            case 2: players.Start(entity, timeline, (ushort)at); break;
            case 3: players.Start(entity, timeline, (ushort)(at % 2 == 0 ? 0 : at), (uint)(1 + amount % 3)); break;
            case 4 or 5 or 6:
                for (ushort other = 1; other <= Timelines; other++) players.Reverse(entity, other, amount % 3 != 0);
                break;
            case 7: players.Pause(entity, timeline); break;
            case 8: players.Resume(entity, timeline); break;
            case 9: players.SetSpeed(entity, timeline, (ushort)(amount % 3 == 0 ? 16 : 1 + amount)); break;
            case 10: players.Seek(entity, timeline, (ushort)at); break;
            case 11: players.Stop(entity, timeline); break;
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void PackedRowsShowWhatExactPlayShowsWhenTheMethodReadsTheEntityTheBlendAndTheFlags(int start)
    {
        var lists = false;
        for (var seed = 100 * start; seed < 100 * start + 40; seed++)
        {
            var random = new Random(seed);
            var library = Bake(random, out var durations);
            var (keeps, turns, rarely) = (random.Next(2) == 0, random.Next(3) == 0, random.Next(3) == 0 ? 40 : 8);
            using var packed = new Game(library, true, keeps);
            using var exact = new Game(library, false, keeps);
            var forward = true;
            for (var step = 0; step < 90; step++)
            {
                if (turns && random.Next(10) == 0) forward = !forward;
                for (var entity = 0; entity < Rows; entity++)
                {
                    if (step != 0 && random.Next(rarely) != 0) continue;
                    var timeline = (ushort)(1 + random.Next(Timelines));
                    var (request, at, amount) = (step == 0 ? 0 : random.Next(12), random.Next(durations[timeline]), random.Next(60));
                    Ask(packed.Players, request, entity, timeline, at, amount);
                    Ask(exact.Players, request, entity, timeline, at, amount);
                }
                packed.Step(forward);
                exact.Step(forward);
                for (var entity = 0; entity < Rows; entity++)
                    Assert.True(packed[entity] == exact[entity], $"seed {seed}, step {step}, entity {entity}: packed {packed[entity]}, exact {exact[entity]}");
            }
            lists |= packed.Lists;
        }
        Assert.True(lists);
    }
}

[TlState]
public partial struct Paid { public int Sum; }

[TlState]
public partial struct Sight { public int Value; public float Mix; public bool Synthetic; }

[TlClip("Games/Gaze")]
public struct GazeClip : IBlend<GazeClip>
{
    public int Near;
    public float Far;

    public void Blend(in GazeClip first, in GazeClip second, float factor, out GazeClip result) => result = new() { Near = first.Near | second.Near, Far = first.Far + (second.Far - first.Far) * factor };
}

[TlKind]
public struct PaidKind
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Paid paid) => paid.Sum += total;
}

[TimelineSystemMember(typeof(GazeSystem))]
public struct GazeTrack : ITlTrack<GazeClip>
{
    [Feeds(typeof(PaidKind))]
    public static int Pay(in TlFrame<GazeClip> frame) => frame.Direction * (frame.Clip.Near + frame.Tick);

    [Feeds(typeof(While<Sight>))]
    public static Sight See(in TlFrame<GazeClip> frame, in Paid paid) => new()
    {
        Value = frame.Clip.Near ^ paid.Sum * 64 + frame.Tick + 1000 * frame.WithinClip,
        Mix = frame.Clip.Far + frame.Progress + paid.Sum % 7,
        Synthetic = frame.Has(FrameFlags.Synthetic),
    };
}

[TimelineSystem]
public ref partial struct GazeSystem
{
    public Span<Paid> Paid;
    public Span<Sight> Sights;
}
