using System.Runtime.InteropServices;
using Xunit;

namespace Tl.Systems.Tests;

public sealed class WhileReadsTests
{
    const string Source = """
        using Tl;
        namespace Lamps;
        [TlState] public partial struct Early { public int Sum; }
        [TlState] public partial struct Late { public int Sum; }
        [TlState] public partial struct SeesEarly { public int Value; }
        [TlState] public partial struct SeesLate { public int Value; }
        [TlClip("Lamps/Lamp")] public struct LampClip { public int Amount; }
        [TlKind(Order = -1)]
        public struct EarlyKind
        {
            public static void Combine(ref int total, in int next) => total += next;
            public static void Apply(in int total, ref Early early) => early.Sum += total;
        }
        [TlKind(Order = 1)]
        public struct LateKind
        {
            public static void Combine(ref int total, in int next) => total += next;
            public static void Apply(in int total, ref Late late) => late.Sum += total;
        }
        public struct LampTrack : ITlTrack<LampClip>
        {
            [Feeds(typeof(EarlyKind))]
            public static int AddEarly(in TlFrame<LampClip> frame) => frame.Direction * frame.Clip.Amount;

            [Feeds(typeof(LateKind))]
            public static int AddLate(in TlFrame<LampClip> frame) => frame.Direction * frame.Clip.Amount;

            [Feeds(typeof(While<SeesEarly>))]
            public static SeesEarly LookEarly(in TlFrame<LampClip> frame, in Early early) => new() { Value = 1000 * early.Sum + frame.Tick };

            [Feeds(typeof(While<SeesLate>))]
            public static SeesLate LookLate(in TlFrame<LampClip> frame, in Late late) => new() { Value = 1000 * late.Sum + frame.Tick };
        }
        """;

    const string Host = """
        using System.Collections.Generic;
        using Tl;
        public static class LampHost
        {
            public static byte[] Play(byte[] library, int rows, int steps)
            {
                using var world = new TimelineWorld(library);
                using var players = new PlaybackTable(rows);
                using var kinds = new KindStore(world, players);
                @DECL@
                var all = new List<byte>();
                for (var row = 0; row < rows; row++) players.Start(row, 1);
                @SNAP@
                for (var step = 0; step < 2 * steps; step++)
                {
                    world.Tick(players, step < steps);
                    new /*AUTO*/ { /*INIT*/ }.Run(world, players, step < steps);
                    @SNAP@
                }
                return all.ToArray();
            }
        }
        """;

    static readonly Lazy<Func<string, int, int, int>> Played = new(static () =>
    {
        var domain = TestDomain.Build("Lamps", Source, "Lamps", Host);
        var library = TestDomain.Library([new() { Name = "lamp", Duration = 24, Tracks = { TestDomain.Track(domain.Domain.GetType("Lamps.LampClip", true)!, (3, 14, TestDomain.Pack(2))) } }], domain.Domain);
        var seen = MemoryMarshal.Cast<byte, int>(domain.Play("LampHost", library, Rows, Steps)).ToArray();
        var columns = TestDomain.AutoColumns(domain.Generated, "Lamps").Select(static c => c.Type.Split('.')[^1]).ToList();
        return (column, step, row) => seen[(step * columns.Count + columns.IndexOf(column)) * Rows + row];
    });

    const int Rows = 70, Steps = 18;

    static IEnumerable<int> StepsBackThatDiffer(string column)
        => Enumerable.Range(1, Steps).Where(back => Enumerable.Range(0, Rows).Any(row => Played.Value(column, Steps - back, row) != Played.Value(column, Steps + back, row)));

    [Theory]
    [InlineData("Early")]
    [InlineData("Late")]
    [InlineData("SeesEarly")]
    public void AValueWorkedOutFromAColumnThatChangesBeforeItGoesBackExactly(string column) => Assert.Empty(StepsBackThatDiffer(column));

    [Fact]
    public void AValueWorkedOutFromAColumnThatChangesAfterItDiffersAsTheGuideSays() => Assert.Equal(Enumerable.Range(4, 11), StepsBackThatDiffer("SeesLate"));
}
