using Tl.Gen.Tlb;
using Xunit;

namespace Tl.Systems.Tests;

public sealed class WaitingPulseReloadTests
{
    const string Source = """
        using Tl;
        namespace Mix
        {
            [TlState] public partial struct Input { public int Value, IdleCalls; }
            [TlKind(Accepts = KindEntries.Both)]
            public struct Cue
            {
                public static void Combine(ref int total, in int next) => total += next;
                public static void Apply(in int value, ref Input input) => input.Value += value;
                public static void Idle(ref Input input) { input.Value = -1; input.IdleCalls++; }
            }
            [TlClip("Mix/Tap")] public struct TapClip { public int Value; }
            public struct TapTrack : ITlTrack<TapClip>
            {
                [Pulse(typeof(Cue), On = ClipEvent.Start)]
                public static int Tap(in TlFrame<TapClip> frame) => frame.Clip.Value;
            }
        }
        """;

    const string Host = """
        using Mix;
        using Tl;
        public static class Waits
        {
            public static byte[] Play(byte[] bytes, int rows, int mode)
            {
                for (var wait = 0; wait < 14; wait++)
                {
                    var world = new TimelineWorld(bytes);
                    var players = new PlaybackTable(rows);
                    var store = new KindStore(world, players);
                    for (var e = 0; e < rows; e++) players.Start(e, (ushort)(1 + e % 3));
                    for (int t = 0; t < 12; t++) { world.Tick(players); new Tl.Generated.TlAuto_Mix().Run(world, players); }
                    for (int t = 0; t <= wait; t++) world.Tick(players);
                    if (mode == 1) { world.Dispose(); players.Dispose(); store.Dispose(); }
                    if (mode == 2) { world.Reload(bytes); _ = players.View; new Tl.Generated.TlAuto_Mix().Run(world, players); store.Dispose(); players.Dispose(); world.Dispose(); }
                    if (mode == 0) { store.Dispose(); players.Dispose(); world.Dispose(); }
                }
                return [1];
            }
        }
        """;

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void APulseThatWaitsWithoutAValueNeverReadsAFreedLibrary(int mode)
    {
        var game = TestDomain.Build("Mix", Source, "Mix", Host);
        var all = new List<TypedTimeline>();
        for (var i = 0; i < 2000; i++)
        {
            var timeline = new TypedTimeline { Name = $"Test{i:0000}", Duration = 9 };
            timeline.Loops = true;
            timeline.Tracks.Add(TestDomain.Track(game.Domain.GetType("Mix.TapClip", true)!, (0, 4, TestDomain.Pack(3)), (3, 6, TestDomain.Pack(4)), (5, 8, TestDomain.Pack(5))));
            all.Add(timeline);
        }
        Assert.Equal(1, game.Play("Waits", TestDomain.Library(all, game.Domain), 80, mode)[0]);
    }
}
