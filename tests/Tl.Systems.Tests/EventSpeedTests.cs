using System.Reflection;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Tl.Gen.Tlb;
using Xunit;

namespace Tl.Systems.Tests;

public sealed class EventSpeedTests
{
    const string Name = "Speedy";

    const string DomainSource = """
        using Tl;

        namespace Speedy
        {
            [TlState]
            public partial struct Chime
            {
                public int Count;
            }

            [TlClip("Speedy/Chime")]
            public struct ChimeClip
            {
                public int Rings;
            }

            public struct Ding { public int Rings; }
            public struct Dong { public int Rings; }
            public struct Hum { public int Rings; public int Tick; }

            [TlKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
            public struct ChimeKind
            {
                public static void Apply(in int rings, ref Chime chime) => chime.Count += rings;
            }

            public struct ChimeTrack : ITlTrack<ChimeClip>
            {
                [Pulse(typeof(ChimeKind), On = ClipEvent.Start)]
                public static int Ring(in TlFrame<ChimeClip> frame) => frame.Direction * frame.Clip.Rings;

                public static void OnClipStart(in TlFrame<ChimeClip> frame, ref Events<Ding> dings) => dings.Raise(new Ding { Rings = frame.Clip.Rings });

                public static void OnClipEnd(in TlFrame<ChimeClip> frame, ref Events<Dong> dongs) => dongs.Raise(new Dong { Rings = frame.Clip.Rings });

                public static void ExecuteActive(in TlFrame<ChimeClip> frame, ref Events<Hum> hums)
                {
                    if (frame.Clip.Rings < 0) throw new System.InvalidOperationException("chime failed");
                    hums.Raise(new Hum { Rings = frame.Clip.Rings, Tick = frame.Tick });
                }
            }
        }
        """;

    const string HostSource = """
        using System.Linq;
        using Tl;

        public static class SpeedyHost
        {
            public static string[] Play(byte[] library, int rate, int steps, bool kinds, bool rewind, int horizon)
            {
                using var world = new TimelineWorld(library);
                using var players = new PlaybackTable(1, 4, horizon) { KeepHandovers = true };
                using var store = kinds ? new KindStore(world, players) : null;
                using var dings = new Events<Speedy.Ding>(8);
                using var dongs = new Events<Speedy.Dong>(8);
                using var hums = new Events<Speedy.Hum>(8);
                var chime = new Speedy.Chime[1];
                var trace = new string[steps];
                players.Start(0, 1);
                for (var step = 0; step < steps; step++)
                {
                    if (step == 1 && rate != 16) players.SetSpeed(0, 1, (ushort)rate);
                    var forward = !rewind || step == 0;
                    if (kinds) world.Tick(players, forward);
                    else
                    {
                        world.ApplyRequests(players, forward);
                        world.Advance(players, forward);
                    }
                    new Tl.Generated.TlAuto_Speedy { Chime = chime, Ding = dings.Writer, Dong = dongs.Writer, Hum = hums.Writer }.Run(world, players, forward);
                    var d = string.Join(",", dings.Drain().ToArray().Select(static r => r.Value.Rings).OrderBy(static x => x));
                    var e = string.Join(",", dongs.Drain().ToArray().Select(static r => r.Value.Rings).OrderBy(static x => x));
                    var h = string.Join(",", hums.Drain().ToArray().Select(static r => r.Value.Rings).OrderBy(static x => x));
                    trace[step] = "start " + d + " end " + e + " active " + h + " chime " + chime[0].Count;
                }
                return trace;
            }

            public static (int Slot, int Tick)[] AtCapacity(byte[] library, int count, ushort rate)
            {
                using var world = new TimelineWorld(library);
                using var players = new PlaybackTable(1) { KeepHandovers = true };
                using var store = new KindStore(world, players);
                using var dings = new Events<Speedy.Ding>(count);
                using var dongs = new Events<Speedy.Dong>(count);
                using var hums = new Events<Speedy.Hum>(count * 16);
                var system = new Tl.Generated.TlAuto_Speedy { Chime = new Speedy.Chime[1], Ding = dings.Writer, Dong = dongs.Writer, Hum = hums.Writer };
                for (var slot = 0; slot < count; slot++) players.Start(0, 1);
                world.Tick(players);
                system.Run(world, players);
                hums.Drain();
                players.SetSpeed(0, 1, rate);
                world.Tick(players);
                system.Run(world, players);
                hums.Drain();
                world.Tick(players);
                using var image = new PlaybackImage();
                players.Save(image);
                world.Tick(players);
                players.Restore(image);
                system.Run(world, players);
                return hums.Drain().ToArray().Select(static e => (e.Slot, e.Value.Tick)).ToArray();
            }

            public static int[] RewindPulse(byte[] library, int mode)
            {
                using var world = new TimelineWorld(library);
                using var players = new PlaybackTable(1) { KeepHandovers = true };
                using var store = new KindStore(world, players);
                using var dings = new Events<Speedy.Ding>(8);
                using var dongs = new Events<Speedy.Dong>(8);
                using var hums = new Events<Speedy.Hum>(8);
                using var image = new PlaybackImage();
                var chime = new Speedy.Chime[1];
                int Step(bool forward)
                {
                    world.Tick(players, forward);
                    var system = new Tl.Generated.TlAuto_Speedy { Chime = chime, Ding = dings.Writer, Dong = dongs.Writer, Hum = hums.Writer };
                    system.Run(world, players, forward);
                    dings.Drain();
                    dongs.Drain();
                    hums.Drain();
                    return chime[0].Count;
                }

                players.Start(0, 1);
                Step(true);
                if (mode == 0)
                {
                    Step(true);
                    return new[] { Step(false), Step(false), Step(false) };
                }
                if (mode == 2)
                {
                    Step(true);
                    Step(true);
                    Step(true);
                    return new[] { Step(false), Step(false), Step(false), Step(false) };
                }

                players.Pause(0, 1);
                var paused = Step(false);
                players.Resume(0, 1);
                players.SetSpeed(0, 1, 8);
                var fractional = Step(false);
                players.Save(image);
                var exit = Step(false);
                players.Restore(image);
                chime[0].Count = fractional;
                return new[] { paused, fractional, exit, Step(false), Step(false) };
            }

            public static int[] StartsAndActives(byte[] library, bool read, bool parallel)
            {
                using var world = new TimelineWorld(library);
                using var players = new PlaybackTable(130);
                using var store = new KindStore(world, players);
                using var workers = new TlWorkers(2);
                using var dings = new Events<Speedy.Ding>(8);
                using var dongs = new Events<Speedy.Dong>(8);
                using var hums = new Events<Speedy.Hum>(8);
                var chime = new Speedy.Chime[130];
                for (var entity = 0; entity < 130; entity++) players.Start(entity, 1);
                for (var step = 0; step < 24; step++)
                {
                    world.Tick(players);
                    var system = new Tl.Generated.TlAuto_Speedy { Chime = chime, Ding = dings.Writer, Hum = hums.Writer };
                    if (read) system.Dong = dongs.Writer;
                    if (parallel) system.Run(world, players, true, workers);
                    else system.Run(world, players);
                }
                return [dings.Count, dongs.Count, hums.Count, .. chime.Select(static c => c.Count)];
            }


            public static string[] ResetAfterQueuedClose(byte[] library, int oldCount, bool parallel, bool hasOldOccupant, bool reset, bool stopBeforeReset)
            {
                using var world = new TimelineWorld(library);
                using var players = new PlaybackTable(66, 1, 255) { KeepHandovers = true };
                using var store = new KindStore(world, players);
                using var workers = new TlWorkers(2);
                using var dings = new Events<Speedy.Ding>(8);
                using var dongs = new Events<Speedy.Dong>(8);
                using var hums = new Events<Speedy.Hum>(8);
                var columns = new Speedy.Chime[66];
                const int row = 32, before = 1, after = 65, neighbor = 63;
                players.Start(before, 3, 0, 51);
                players.Start(after, 3, 0, 52);
                players.Start(neighbor, 3, 0, 53);
                for (var slot = 0; hasOldOccupant && slot < oldCount; slot++) players.Start(row, 1, 0, (uint)(1000 + slot));
                var taps = store.Pulses<int>("Speedy.ChimeKind");
                for (var step = 0; step < 4; step++)
                {
                    if (step == 1 && hasOldOccupant) players.SetSpeed(row, 1, 48);
                    Run();
                    dings.Drain();
                    dongs.Drain();
                    hums.Drain();
                }
                if (hasOldOccupant) taps.To(row, 100000);
                if (hasOldOccupant && stopBeforeReset) world.Requests(players).For(row, -1).StopAll();
                players.StopAll(before);
                players.StopAll(after);
                if (reset)
                {
                    players.Reset(row);
                    columns[row].Count = 177;
                }
                players.Start(row, 2, 0, 71);
                players.Start(row, 2, 3, 72);
                players.SetSpeed(row, 2, 32);
                var trace = new System.Collections.Generic.List<string>();
                var oldEnds = 0;
                for (var step = 0; step < 12; step++)
                {
                    if (step != 0) taps.To(row, step);
                    Run();
                    var starts = dings.Drain().ToArray();
                    var ends = dongs.Drain().ToArray();
                    var active = hums.Drain().ToArray();
                    oldEnds += ends.Count(e => e.Entity.Index == row && e.Value.Rings == 101);
                    if (step == 0 && (ends.Count(e => e.Entity.Index == before && e.Value.Rings == 301) != 1
                        || ends.Count(e => e.Entity.Index == after && e.Value.Rings == 301) != 1))
                        throw new System.InvalidOperationException("another row lost its StopAll end callback");
                    trace.Add(string.Join(",", starts.Select(e => (e.Entity.Index, e.Slot, e.Value.Rings))) + " / "
                        + string.Join(",", ends.Select(e => (e.Entity.Index, e.Slot, e.Value.Rings))) + " / "
                        + string.Join(",", active.Select(e => (e.Entity.Index, e.Slot, e.Value.Rings, e.Value.Tick))) + " / "
                        + columns[row].Count + " / " + columns[neighbor].Count + " / " + players.CountOf(row));
                }
                trace.Insert(0, "oldEnds=" + oldEnds);
                return trace.ToArray();

                void Run()
                {
                    if (parallel) world.Tick(players, true, workers);
                    else world.Tick(players);
                    var system = new Tl.Generated.TlAuto_Speedy { Chime = columns, Ding = dings.Writer, Dong = dongs.Writer, Hum = hums.Writer };
                    if (parallel) system.Run(world, players, true, workers);
                    else system.Run(world, players);
                }
            }

            public static unsafe bool ClosingLifecycle(byte[] library)
            {
                using var world = new TimelineWorld(library);
                using var players = new PlaybackTable(66, 1, 0);
                using var image = new PlaybackImage();
                foreach (var row in new[] { 1, 32, 65 })
                    for (var slot = 0; slot < 2; slot++) players.Start(row, 1, 0, (uint)(row * 10 + slot + 1));
                world.ApplyRequests(players);
                world.Advance(players);
                foreach (var row in new[] { 65, 32, 1 }) players.StopAll(row);
                world.ApplyRequests(players);
                var original = Closing();
                if (original.Length != 6 || !original.Select(x => x.Row).SequenceEqual(new[] { 1, 1, 32, 32, 65, 65 })) return false;
                players.Save(image);
                var expected = original.Where(x => x.Row != 32).ToArray();
                for (var pass = 0; pass < 2; pass++)
                {
                    players.Reset(32);
                    world.ApplyRequests(players);
                    if (!Closing().SequenceEqual(expected)) return false;
                    players.Restore(image);
                    if (!Closing().SequenceEqual(original)) return false;
                }
                players.Reset(32);
                players.Start(32, 2, 0, 19);
                players.StopAll(32);
                world.ApplyRequests(players);
                var closed = Closing();
                return closed.Length == expected.Length + 1 && closed.Take(expected.Length).SequenceEqual(expected)
                    && closed[closed.Length - 1].Row == 32 && closed[closed.Length - 1].Timeline == 2;

                (int Row, int Slot, ushort Timeline, ushort Tick)[] Closing()
                {
                    var values = new (int, int, ushort, ushort)[players.Closing->Count];
                    for (var k = 0; k < values.Length; k++)
                    {
                        players.Closing->Get(k, out var row, out var slot, out var playback);
                        values[k] = (row, slot, playback.Timeline, playback.Tick);
                    }
                    return values;
                }
            }

            public static unsafe bool ResetPrefixLaw(byte[] library)
            {
                using var world = new TimelineWorld(library);
                using var players = new PlaybackTable(97, 4, 0);
                using var image = new PlaybackImage();
                var rows = Enumerable.Range(0, 97).OrderBy(row => row * 71 % 97).ToArray();
                foreach (var row in rows)
                    for (var slot = 0; slot < 2; slot++) players.Start(row, 1, 0, (uint)(slot + 1));
                world.ApplyRequests(players);
                world.Advance(players);
                foreach (var group in rows.Chunk(7))
                {
                    foreach (var row in group) players.StopAll(row);
                    world.ApplyRequests(players);
                }
                var original = Closing();
                if (original.Length != 194 || original.Select(x => x.Row).SequenceEqual(original.Select(x => x.Row).OrderBy(row => row))) return false;
                var reset = rows.Where(row => row % 3 != 1).ToHashSet();
                var expected = original.Where(x => !reset.Contains(x.Row)).Concat(reset.OrderBy(row => row).Select(row => (row, 0, (ushort)2, (ushort)0))).ToArray();
                players.Save(image);
                for (var repeat = 0; repeat < 3; repeat++)
                {
                    players.Restore(image);
                    if (!Closing().SequenceEqual(original)) return false;
                    foreach (var row in rows)
                    {
                        if (!reset.Contains(row)) continue;
                        players.Reset(row);
                        players.Start(row, 2, 0, 3);
                        players.StopAll(row);
                        players.Reset(row);
                        players.Start(row, 2, 0, 4);
                        players.StopAll(row);
                    }
                    world.ApplyRequests(players);
                    if (!Closing().SequenceEqual(expected)) return false;
                }
                return true;

                (int Row, int Slot, ushort Timeline, ushort Tick)[] Closing()
                {
                    var values = new (int, int, ushort, ushort)[players.Closing->Count];
                    for (var k = 0; k < values.Length; k++)
                    {
                        players.Closing->Get(k, out var row, out var slot, out var playback);
                        values[k] = (row, slot, playback.Timeline, playback.Tick);
                    }
                    return values;
                }
            }

            public static unsafe bool ResetCapacity(byte[] library)
            {
                foreach (var slots in new[] { 8, 16, 64 })
                {
                    using var world = new TimelineWorld(library);
                    using var players = new PlaybackTable(3, 4, 0);
                    for (var slot = 0; slot < slots; slot++) players.Start(1, 1, 0, (uint)(slot + 1));
                    world.ApplyRequests(players);
                    world.Advance(players);
                    players.StopAll(1);
                    world.ApplyRequests(players);
                    var capacity = Capacity();
                    if (players.Closing->Count != slots || capacity != slots) return false;
                    players.Reset(1);
                    players.Start(2, 2, 0, 1);
                    players.StopAll(2);
                    world.ApplyRequests(players);
                    if (players.Closing->Count != 1 || Capacity() != capacity) return false;
                    players.Closing->Get(0, out var row, out var closedSlot, out var playback);
                    if (row != 2 || closedSlot != 0 || playback.Timeline != 2 || playback.Tick != 0) return false;

                    int Capacity() => (int)typeof(ClosingList).GetField("_capacity", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(*players.Closing)!;
                }
                return true;
            }

            public static bool ParallelFailure(byte[] library)
            {
                using var world = new TimelineWorld(library);
                using var players = new PlaybackTable(65) { KeepHandovers = true };
                using var store = new KindStore(world, players);
                using var workers = new TlWorkers(2);
                using var dings = new Events<Speedy.Ding>(8);
                using var dongs = new Events<Speedy.Dong>(8);
                using var hums = new Events<Speedy.Hum>(8);
                players.Start(0, 1);
                players.Start(64, 2);
                world.Tick(players);
                var system = new Tl.Generated.TlAuto_Speedy { Chime = new Speedy.Chime[65], Ding = dings.Writer, Dong = dongs.Writer, Hum = hums.Writer };
                try
                {
                    system.Run(world, players, true, workers);
                }
                catch (System.InvalidOperationException error) when (error.Message == "chime failed")
                {
                    if (dings.Count != 0 || dongs.Count != 0 || hums.Count != 0) return false;
                    players.Reset(0);
                    world.Tick(players);
                    system.Run(world, players, true, workers);
                    return hums.Count == 1 && hums.Item(0).Entity.Index == 64;
                }
                return false;
            }
        }
        """;

    sealed class Built
    {
        public Assembly Domain = null!;
        public Assembly Host = null!;
        public string Generated = "";
    }

    static Built Build()
    {
        var references = EmissionTests.References().ToList();
        var image = TestDomain.Compile(Name, DomainSource, references, Name, out var generated, out var warnings);
        Assert.Empty(warnings);
        var host = TestDomain.Compile("SpeedyHost", HostSource, references.Append(MetadataReference.CreateFromImage(image)).ToList(), "", out _, out _);
        var context = new AssemblyLoadContext(Name, false);
        return new Built { Domain = context.LoadFromStream(new MemoryStream(image)), Host = context.LoadFromStream(new MemoryStream(host)), Generated = generated };
    }

    static readonly Lazy<Built> Assemblies = new(Build);


    [Theory]
    [InlineData(1, false)]
    [InlineData(5, true)]
    [InlineData(65, true)]
    public void ResetDropsEndsCollectedEarlierInTheSameTickButNotOtherRows(int oldCount, bool parallel)
    {
        var library = Chimes((80, [(0, 80, 101)]), (14, [(0, 4, 7), (5, 7, 8), (7, 14, 9)]), (120, [(0, 120, 301)]));
        var host = Assemblies.Value.Host.GetType("SpeedyHost", true)!.GetMethod("ResetAfterQueuedClose")!;
        string[] Play(bool hasOld, bool reset, bool stop) => (string[])host.Invoke(null, [library, oldCount, parallel, hasOld, reset, stop])!;
        var expected = Play(false, true, true);
        Assert.Equal("oldEnds=0", expected[0]);
        Assert.Equal(expected, Play(true, true, false));
        Assert.Equal(expected, Play(true, true, true));
        Assert.Equal("oldEnds=" + oldCount, Play(true, false, true)[0]);
    }

    [Fact]
    public void ResetFiltersOnlyTheReusedRowFromClosingImagesAndKeepsALaterClose()
    {
        var library = Chimes((80, [(0, 80, 101)]), (14, [(0, 14, 7)]));
        var host = Assemblies.Value.Host.GetType("SpeedyHost", true)!.GetMethod("ClosingLifecycle")!;
        Assert.True((bool)host.Invoke(null, [library])!);
    }

    [Fact]
    public void ResetPreservesUnsortedEarlierClosuresAndEachLastReplacementClose()
    {
        var library = Chimes((80, [(0, 80, 101)]), (14, [(0, 14, 7)]));
        var host = Assemblies.Value.Host.GetType("SpeedyHost", true)!.GetMethod("ResetPrefixLaw")!;
        Assert.True((bool)host.Invoke(null, [library])!);
    }

    [Fact]
    public void ResetReclaimsFullClosingCapacityBeforeAppendingTheNewRowClose()
    {
        var library = Chimes((80, [(0, 80, 101)]), (14, [(0, 14, 7)]));
        var host = Assemblies.Value.Host.GetType("SpeedyHost", true)!.GetMethod("ResetCapacity")!;
        Assert.True((bool)host.Invoke(null, [library])!);
    }

    static readonly (uint Start, uint End)[] Clips = [(5, 7), (7, 8), (8, 11), (12, 13), (13, 16)];

    static string[] Play(int rate, int steps, bool kinds = true)
        => Play(rate, steps, kinds, 20, false, 0, Clips);

    static byte[] Chimes(params (uint Duration, (uint Start, uint End, int Rings)[] Clips)[] inputs)
    {
        var built = Assemblies.Value;
        var chime = built.Domain.GetType("Speedy.ChimeClip", true)!;
        var timelines = inputs.Select((input, i) => new TypedTimeline
        {
            Name = "chimes" + i,
            Duration = input.Duration,
            Tracks = { TestDomain.Track(chime, input.Clips.Select(static c => (c.Start, c.End, TestDomain.Pack(c.Rings))).ToArray()) },
        }).ToList();
        return TestDomain.Library(timelines, built.Domain);
    }

    static string[] Play(int rate, int steps, bool kinds, uint duration, bool rewind, int horizon, params (uint Start, uint End)[] clips)
    {
        var built = Assemblies.Value;
        var library = Chimes((duration, clips.Select(static c => (c.Start, c.End, (int)c.Start)).ToArray()));
        return (string[])built.Host.GetType("SpeedyHost", true)!.GetMethod("Play")!.Invoke(null, [library, rate, steps, kinds, rewind, horizon])!;
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 0)]
    [InlineData(false, 255)]
    public void RatedEventsSurviveTheStepThatRemovesThePlayback(bool kinds, int horizon)
    {
        var slow = Play(16, 4, kinds, 3, false, horizon, (2, 3));
        var fast = Play(48, 3, kinds, 3, false, horizon, (2, 3));
        var crossed = kinds ? 2 : 1;
        Assert.Equal("start 2 end 2 active 2 chime " + (kinds ? 2 : 0), slow[crossed]);
        Assert.Equal(slow[crossed], fast[1]);
        Assert.Equal(slow[crossed + 1], fast[2]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(255)]
    public void KindFreeTerminalStepDispatchesEveryCrossedFrameOnce(int horizon)
    {
        var fast = Play(48, 3, false, 4, false, horizon, (2, 4));
        Assert.Equal("start  end  active  chime 0", fast[0]);
        Assert.Equal("start 2 end 2 active 2,2 chime 0", fast[1]);
        Assert.Equal(fast[0], fast[2]);
    }

    [Theory]
    [InlineData(53, 64, 4, 4)]
    [InlineData(PlaybackTable.MaxSlots, 255, 15, 16)]
    public void EveryRatedCrossingEmitsItsSourceSlotAndTick(int count, int rate, int initialTick, int crossings)
    {
        var host = Assemblies.Value.Host.GetType("SpeedyHost", true)!;
        var actual = ((int Slot, int Tick)[])host.GetMethod("AtCapacity")!.Invoke(null, [Chimes((80, [(0, 80, 1)])), count, (ushort)rate])!;
        var expected = from slot in Enumerable.Range(0, count)
                       from tick in Enumerable.Range(initialTick + 1, crossings)
                       select (slot, tick);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void RewindBeforeStartUndoesTheFirstPulse()
    {
        var library = Chimes((3, [(0, 1, 5)]));
        var host = Assemblies.Value.Host.GetType("SpeedyHost", true)!;
        var trace = (string[])host.GetMethod("Play")!.Invoke(null, [library, 16, 3, true, true, 0])!;
        Assert.EndsWith("chime 5", trace[0], StringComparison.Ordinal);
        Assert.EndsWith("chime 0", trace[1], StringComparison.Ordinal);
        Assert.EndsWith("chime 0", trace[2], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void RewindUndoesEveryPulseItCrosses(int mode)
    {
        var built = Assemblies.Value;
        var chime = built.Domain.GetType("Speedy.ChimeClip", true)!;
        var library = mode == 2
            ? TestDomain.Library([
                new TypedTimeline { Name = "chimes0", Duration = 1, Next = "chimes1", Tracks = { TestDomain.Track(chime, (0, 1, TestDomain.Pack(5))) } },
                new TypedTimeline { Name = "chimes1", Duration = 1, Loops = true, Tracks = { TestDomain.Track(chime, (0, 1, TestDomain.Pack(3))) } },
            ], built.Domain)
            : Chimes((3, [(0, 1, 5)]));
        var host = built.Host.GetType("SpeedyHost", true)!;
        var actual = (int[])host.GetMethod("RewindPulse")!.Invoke(null, [library, mode])!;
        int[] expected = mode switch { 0 => [5, 0, 0], 1 => [5, 0, 0, 0, 0], _ => [11, 8, 5, 0] };
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnEventFieldLeftEmptyDropsOnlyItsOwnEvents(bool parallel)
    {
        var library = Chimes((20, Clips.Select(static c => (c.Start, c.End, (int)c.Start)).ToArray()));
        var play = Assemblies.Value.Host.GetType("SpeedyHost", true)!.GetMethod("StartsAndActives")!;
        var expected = (int[])play.Invoke(null, [library, true, parallel])!;
        Assert.Equal(130 * Clips.Length, expected[1]);
        expected[1] = 0;
        Assert.Equal(expected, (int[])play.Invoke(null, [library, false, parallel])!);
    }

    [Fact]
    public void ParallelEventSegmentsAreDisposedWhenAWorkerThrows()
    {
        var built = Assemblies.Value;
        var library = Chimes((3, [(0, 3, -1)]), (3, [(0, 3, 1)]));
        var parallel = built.Host.GetType("SpeedyHost", true)!.GetMethod("ParallelFailure")!;
        Assert.True((bool)parallel.Invoke(null, [library])!);

        var generated = CSharpSyntaxTree.ParseText(built.Generated).GetRoot();
        var run = Assert.Single(generated.DescendantNodes().OfType<MethodDeclarationSyntax>(),
            static m => m.Identifier.ValueText == "Run" && m.ParameterList.Parameters.Any(p => p.Identifier.ValueText == "workers"));
        var cleanup = Assert.Single(run.DescendantNodes().OfType<TryStatementSyntax>(),
            static t => t.Finally?.Block.ToString().Contains("__segs0", StringComparison.Ordinal) == true);
        Assert.Contains("workers.Sweep", cleanup.Block.ToString());
        foreach (var segment in new[] { "__segs0", "__segs1", "__segs2" })
        {
            Assert.Contains(segment + "[__i] = new", cleanup.Block.ToString());
            Assert.Contains("ConcatSegments(" + segment, cleanup.Block.ToString());
            Assert.Contains(segment + "[__j].Dispose()", cleanup.Finally!.ToString());
        }
    }

    static string[] Trace(int rate)
    {
        var steps = Play(rate, 24);
        var trace = new List<string>();
        var before = "chime 0";
        foreach (var (step, line) in steps.Select(static (line, step) => (step, line)))
        {
            var chime = line[line.IndexOf("chime", StringComparison.Ordinal)..];
            if (!line.StartsWith("start  end  active  ", StringComparison.Ordinal) || chime != before)
                trace.Add(step + ": " + line);
            before = chime;
        }
        return [.. trace];
    }

    internal static readonly Dictionary<int, string[]> Pinned = new()
    {
        [8] =
        [
            "10: start 5 end  active 5 chime 5",
            "12: start  end 5 active 5 chime 5",
            "14: start 7 end 7 active 7 chime 12",
            "16: start 8 end  active 8 chime 20",
            "18: start  end  active 8 chime 20",
            "20: start  end 8 active 8 chime 20"
        ],
        [16] =
        [
            "5: start 5 end  active 5 chime 5",
            "6: start  end 5 active 5 chime 5",
            "7: start 7 end 7 active 7 chime 12",
            "8: start 8 end  active 8 chime 20",
            "9: start  end  active 8 chime 20",
            "10: start  end 8 active 8 chime 20",
            "12: start 12 end 12 active 12 chime 32",
            "13: start 13 end  active 13 chime 45",
            "14: start  end  active 13 chime 45",
            "15: start  end 13 active 13 chime 45"
        ],
        [24] =
        [
            "4: start 5 end 5 active 5,5 chime 5",
            "5: start 7 end 7 active 7 chime 12",
            "6: start 8 end  active 8,8 chime 20",
            "7: start  end 8 active 8 chime 20",
            "8: start 12 end 12 active 12 chime 32",
            "9: start 13 end  active 13 chime 45",
            "10: start  end 13 active 13,13 chime 45"
        ],
        [32] =
        [
            "3: start 5 end 5 active 5,5 chime 5",
            "4: start 7,8 end 7 active 7,8 chime 20",
            "5: start  end 8 active 8,8 chime 20",
            "6: start 12 end 12 active 12 chime 32",
            "7: start 13 end  active 13,13 chime 45",
            "8: start  end 13 active 13 chime 45"
        ],
        [40] =
        [
            "2: start 5 end  active 5 chime 5",
            "3: start 7 end 5,7 active 5,7 chime 12",
            "4: start 8 end 8 active 8,8,8 chime 20",
            "5: start 12 end 12 active 12 chime 32",
            "6: start 13 end 13 active 13,13,13 chime 45"
        ],
        [48] =
        [
            "2: start 5 end 5 active 5,5 chime 5",
            "3: start 7,8 end 7 active 7,8,8 chime 20",
            "4: start 12 end 8,12 active 8,12 chime 32",
            "5: start 13 end 13 active 13,13,13 chime 45"
        ],
        [64] =
        [
            "2: start 5,7,8 end 5,7 active 5,5,7,8 chime 20",
            "3: start 12 end 8,12 active 8,8,12 chime 32",
            "4: start 13 end 13 active 13,13,13 chime 45"
        ],
    };

    [Fact]
    public void ClipEventsAtEachSpeedMatchThePinnedTraceTheUnityHostAlsoChecks()
    {
        foreach (var (rate, expected) in Pinned)
            Assert.Equal(expected, Trace(rate));
    }

    [Theory]
    [InlineData(8, true)]
    [InlineData(16, true)]
    [InlineData(24, true)]
    [InlineData(32, true)]
    [InlineData(40, true)]
    [InlineData(48, true)]
    [InlineData(64, true)]
    [InlineData(8, false)]
    [InlineData(16, false)]
    [InlineData(24, false)]
    [InlineData(32, false)]
    [InlineData(48, false)]
    [InlineData(64, false)]
    public void EveryClipStartEndAndActiveTickIsRaisedOnceAtEachSpeed(int rate, bool kinds)
    {
        var steps = Play(rate, 48, kinds);
        var starts = new List<int>();
        var ends = new List<int>();
        var active = new List<int>();
        foreach (var line in steps)
        {
            var parts = line.Split(' ');
            starts.AddRange(Numbers(parts[1]));
            ends.AddRange(Numbers(parts[3]));
            active.AddRange(Numbers(parts[5]));
        }
        var rings = Clips.Select(static c => (int)c.Start).ToArray();
        Assert.Equal(rings, starts.Order());
        Assert.Equal(rings, ends.Order());
        Assert.Equal(Clips.SelectMany(static c => Enumerable.Repeat((int)c.Start, (int)(c.End - c.Start))), active.Order());
        Assert.EndsWith(kinds ? "chime 45" : "chime 0", steps[^1], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(24)]
    [InlineData(32)]
    [InlineData(40)]
    [InlineData(48)]
    [InlineData(64)]
    public void EachClipStartIsRaisedOnTheStepItsKindPulseLands(int rate)
    {
        var before = 0;
        foreach (var line in Play(rate, 48))
        {
            var parts = line.Split(' ');
            var chime = int.Parse(parts[^1]);
            Assert.Equal(chime - before, Numbers(parts[1]).Sum());
            before = chime;
        }
    }

    static IEnumerable<int> Numbers(string list) => list.Length == 0 ? [] : list.Split(',').Select(int.Parse);
}
