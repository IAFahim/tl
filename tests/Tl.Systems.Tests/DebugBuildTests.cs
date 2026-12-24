using System.Reflection;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Tl.Gen.CSharp;
using Tl.Gen.Tlb;
using Xunit;

namespace Tl.Systems.Tests;

public sealed class DebugBuildTests
{
    const string Source = """
        using Tl;
        namespace Debugged
        {
            public struct HitClip { public int Power; }
            public struct Hit { public int Power; }
            [TlState] public partial struct Heat { public int Value; }
            public struct HitTrack : ITlTrack<HitClip>
            {
                public static void OnClipStart(in TlFrame<HitClip> frame, ref Events<Hit> hits) => hits.Raise(new Hit { Power = frame.Clip.Power });
            }
            public struct EndClip { public int Power; }
            public struct EndTrack : ITlTrack<EndClip>
            {
                public static void OnClipEnd(in TlFrame<EndClip> frame, ref Events<Hit> hits) => hits.Raise(new Hit { Power = 10 * frame.Clip.Power });
            }
            [TlKind(Mode = KindMode.Each)]
            public struct Warms { public static void Apply(in int power, ref Heat heat) => heat.Value += power; }
            public struct WarmTrack : ITlTrack<HitClip>
            {
                [Feeds(typeof(Warms))] public static int Warm(in TlFrame<HitClip> frame) => frame.Clip.Power;
            }
            public static class Host
            {
                public static long Play(TimelineWorld world, int[] seen)
                {
                    using var players = new PlaybackTable(1);
                    using var kinds = new KindStore(world, players);
                    using var hits = new Events<Hit>(8);
                    players.Start(0, 1);
                    var least = long.MaxValue;
                    for (var window = 0; window < 4; window++)
                    {
                        var before = System.GC.GetAllocatedBytesForCurrentThread();
                        for (var step = 0; step < 20; step++)
                        {
                            world.Tick(players, true);
                            new Tl.Generated.TlAuto_Debugged { Hit = hits.Writer }.Run(world, players, true);
                            foreach (var hit in hits.Drain()) seen[0] += hit.Value.Power;
                        }
                        if (window != 0) least = System.Math.Min(least, System.GC.GetAllocatedBytesForCurrentThread() - before);
                    }
                    seen[1] = kinds.Column<Heat>()[0].Value;
                    return least;
                }
            }
        }
        """;

    [Theory]
    [InlineData(OptimizationLevel.Debug)]
    [InlineData(OptimizationLevel.Release)]
    public void AWarmStepAllocatesNothingInADebugBuildToo(OptimizationLevel level)
    {
        var parse = new CSharpParseOptions(LanguageVersion.Latest);
        var compilation = CSharpCompilation.Create("Debugged", [CSharpSyntaxTree.ParseText(Source, parse, "Game.cs")], EmissionTests.References(), new(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true, optimizationLevel: level));
        var generated = SystemGeneration.Emit(compilation, "Debugged");
        Assert.True(generated.Diagnostics.Count == 0, string.Join("\n", generated.Diagnostics.Select(static d => d.Code + ": " + d.Message)));
        compilation = compilation.AddSyntaxTrees(generated.Artifacts.Select(a => CSharpSyntaxTree.ParseText(a.Content, parse, a.RelativePath)));
        using var image = new MemoryStream();
        var emitted = compilation.Emit(image);
        Assert.True(emitted.Success, string.Join("\n", emitted.Diagnostics.Where(static d => d.Severity == DiagnosticSeverity.Error)));
        image.Position = 0;
        var game = new AssemblyLoadContext("Debugged", isCollectible: true).LoadFromStream(image);

        var timeline = new TypedTimeline { Name = "hits", Duration = 10, Loops = true };
        foreach (var name in new[] { "Debugged.HitClip", "Debugged.EndClip" })
        {
            var clip = game.GetType(name, true)!;
            var track = new TypedTrack { Type = typeof(TlNoSettings<>).MakeGenericType(clip) };
            track.Clips.Add(new() { Type = clip, Start = 2, End = 6, Data = BitConverter.GetBytes(3) });
            timeline.Tracks.Add(track);
        }
        var manifest = LibraryBake.Manifest(["hits"], [], 60);
        var tlb = LibraryBake.BakeTyped(timeline, manifest);
        var kinds = LibraryBake.Kinds([game]);
        using var world = new TimelineWorld(LibraryAssembler.Assemble([new LibraryPart { Name = "hits", Tlb = tlb, Kinds = LibraryBake.KindPayload("hits", tlb, kinds) }], 60, LibrarySettings.Default));

        var seen = new int[2];
        var play = (Func<TimelineWorld, int[], long>)game.GetType("Debugged.Host", true)!.GetMethod("Play")!.CreateDelegate(typeof(Func<TimelineWorld, int[], long>));
        var allocated = play(world, seen);
        Assert.Equal(264, seen[0]);
        Assert.Equal(96, seen[1]);
        Assert.Equal(0L, allocated);
    }
}
