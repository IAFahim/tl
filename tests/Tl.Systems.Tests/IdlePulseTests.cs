using Tl.Gen.Tlb;
using Xunit;

namespace Tl.Systems.Tests;

public sealed class IdlePulseTests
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

            [TlClip("Mix/Hold")] public struct HoldClip { public int Value; }
            public struct HoldTrack : ITlTrack<HoldClip>
            {
                [Feeds(typeof(Cue))]
                public static int Hold(in TlFrame<HoldClip> frame) => frame.Clip.Value;
            }
        }
        """;

    const string Host = """
        using Mix;
        using Tl;
        public static class Probe
        {
            public static byte[] Play(byte[] bytes, int rows, int steps)
            {
                using var world = new TimelineWorld(bytes);
                using var players = new PlaybackTable(rows);
                using var store = new KindStore(world, players);
                players.Start(0, 1);
                players.Start(rows - 1, 1);
                var taps = store.Pulses<int>("Mix.Cue");
                var output = new byte[rows * steps * 2];
                var inputs = store.Column<Input>();
                for (int t = 0; t < steps; t++)
                {
                    inputs.Clear();
                    if (t == 7) taps.To(rows - 1, 9);
                    world.Tick(players);
                    new Tl.Generated.TlAuto_Mix().Run(world, players);
                    for (int i = 0; i < rows; i++)
                    {
                        output[2 * (t * rows + i)] = (byte)(inputs[i].Value + 1);
                        output[2 * (t * rows + i) + 1] = (byte)inputs[i].IdleCalls;
                    }
                }
                return output;
            }
        }
        """;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void IdleSkipsOnlyRowsFedByASpanOrPulseDuringThisTick(bool each)
    {
        var source = each ? Source.Replace("KindEntries.Both", "KindEntries.Both, Mode = KindMode.Each")
            .Replace("public static void Combine(ref int total, in int next) => total += next;", "") : Source;
        var game = TestDomain.Build("Mix", source, "Mix", Host);
        var timeline = new TypedTimeline { Name = "Test", Duration = 6 };
        timeline.Tracks.Add(TestDomain.Track(game.Domain.GetType("Mix.TapClip", true)!,
            (0, 2, TestDomain.Pack(3)), (2, 3, TestDomain.Pack(4)), (5, 6, TestDomain.Pack(5))));
        timeline.Tracks.Add(TestDomain.Track(game.Domain.GetType("Mix.HoldClip", true)!, (2, 4, TestDomain.Pack(2))));
        const int rows = 66, steps = 9;
        var result = game.Play("Probe", TestDomain.Library([timeline], game.Domain), rows, steps);
        int[] sequence = [3, -1, 6, 2, -1, 5, -1, -1, -1];
        for (int t = 0; t < steps; t++)
        for (int row = 0; row < rows; row++)
        {
            int expected = t == 7 && row == rows - 1 ? 9 : row == 0 || row == rows - 1 ? sequence[t] : -1;
            int index = 2 * (t * rows + row);
            Assert.Equal(expected, result[index] - 1);
            Assert.Equal(expected == -1 ? 1 : 0, (int)result[index + 1]);
        }
    }
}
