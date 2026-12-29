using System.Reflection;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Tl.Gen.Tlb;
using Xunit;

namespace Tl.Systems.Tests;

public sealed class ForeignSetsTests
{
    const string Pack = """
        using Tl;
        namespace ShieldPack;
        [TlState] public partial struct Shield { public int Strength; }
        [TlClip("Pack/Guard")] public struct GuardClip { public int Strength; }
        [TlKind(Sets = true)]
        public struct Shielding
        {
            public static void Combine(ref int total, in int next) => total = System.Math.Max(total, next);
            public static void Apply(in int total, ref Shield shield) => shield.Strength = total;
            public static void Idle(ref Shield shield) => shield = default;
        }
        public struct GuardTrack : ITlTrack<GuardClip>
        {
            [Feeds(typeof(Shielding))]
            public static int Guard(in TlFrame<GuardClip> frame) => frame.Clip.Strength + frame.Tick;
        }
        """;

    const string Game = """
        using Tl;
        namespace ShieldGame;
        [TlClip("Game/Ward")] public struct WardClip { public int Strength; }
        public struct WardTrack : ITlTrack<WardClip>
        {
            [Feeds(typeof(ShieldPack.Shielding))]
            public static int Ward(in TlFrame<WardClip> frame) => frame.Clip.Strength + frame.Tick;
        }
        """;

    const string Host = """
        using Tl;
        public static class ShieldHost
        {
            public static int[] Play(byte[] library, ushort timeline, int steps)
            {
                using var world = new TimelineWorld(library);
                using var players = new PlaybackTable(1);
                using var kinds = new KindStore(world, players);
                var shields = new ShieldPack.Shield[1];
                var seen = new int[2 * steps + 1];
                players.Start(0, timeline);
                for (var step = 1; step <= 2 * steps; step++)
                {
                    var forward = step <= steps;
                    world.Tick(players, forward);
                    new Tl.Generated.TlAuto_ShieldGame().Run(world, players, forward);
                    new Tl.Generated.TlAuto_ShieldPack { Shield = shields }.Run(world, players, forward);
                    seen[step] = shields[0].Strength;
                }
                return seen;
            }
        }
        """;

    [Fact]
    public void AKindThatSetsItsValueGoesBackExactlyWhenAnotherAssemblyFeedsIt()
    {
        var references = EmissionTests.References().ToList();
        var pack = TestDomain.Compile("ShieldPack", Pack, references, "ShieldPack", out _, out _);
        references.Add(MetadataReference.CreateFromImage(pack));
        var game = TestDomain.Compile("ShieldGame", Game, references, "ShieldGame", out _, out _);
        references.Add(MetadataReference.CreateFromImage(game));
        var context = new AssemblyLoadContext("Shield", false);
        Assembly Load(byte[] image) => context.LoadFromStream(new MemoryStream(image));
        var (packed, played) = (Load(pack), Load(game));
        var play = Load(TestDomain.Compile("ShieldHost", Host, references, "", out _, out _)).GetType("ShieldHost", true)!.GetMethod("Play")!;
        var guard = packed.GetType("ShieldPack.GuardClip", true)!;
        var ward = played.GetType("ShieldGame.WardClip", true)!;
        var library = TestDomain.Library([
            new() { Name = "a", Duration = 24, Tracks = { TestDomain.Track(ward, (3, 11, TestDomain.Pack(100))) } },
            new() { Name = "b", Duration = 24, Tracks = { TestDomain.Track(guard, (0, 8, TestDomain.Pack(200))), TestDomain.Track(ward, (5, 15, TestDomain.Pack(300))) } },
            new() { Name = "c", Duration = 9, Loops = true, Tracks = { TestDomain.Track(ward, (0, 2, TestDomain.Pack(400)), (6, 9, TestDomain.Pack(500))) } },
        ], packed, played);
        for (ushort timeline = 1; timeline <= 3; timeline++)
        {
            var on = (int[])play.Invoke(null, [library, timeline, 23])!;
            Assert.Contains(on, static value => value != 0);
            for (var steps = 1; steps <= 23; steps++)
            {
                var seen = (int[])play.Invoke(null, [library, timeline, steps])!;
                for (var back = 1; back <= steps; back++)
                {
                    var before = timeline == 3 && back == steps ? on[9] : on[steps - back];
                    Assert.True(before == seen[steps + back], $"timeline {timeline}, {steps} forward, {back} back: {seen[steps + back]} instead of {before}");
                }
            }
        }
    }
}
