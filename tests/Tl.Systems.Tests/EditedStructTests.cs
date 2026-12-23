using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Tl.Gen.CSharp;
using Tl.Gen.Tlb;
using Xunit;

namespace Tl.Systems.Tests;

public sealed class EditedStructTests
{
    const string Data = """
        using Tl;
        namespace Edited
        {
            public enum Element : byte { Fire, Ice }
            public enum Weather : byte { Fire, Ice }
            public struct Reach { public float Near; private float _far; public float Far => _far; }
            public struct Strike<T> where T : unmanaged { public T Value; }
            public unsafe struct HitClip
            {
                public const int Version = 1;
                public static int Loaded;
                public float Distance;
                public float ComeBack;
                public Element Element;
                public fixed byte First[4];
                public fixed byte Second[8];
                public Reach Reach;
                public Strike<int> Strike;
                public (int Low, float High) Range;
                public System.DateTime Since;
                public nint Handle;
                public TlText Line;
                public int Power { get; set; }
            }
            public struct HitTrack : IBlend<HitClip>
            {
                public float Gain;
                public float Loss;
                public void Blend(in HitClip first, in HitClip second, float factor, out HitClip result) => result = first;
            }
            public struct Call { public int Voice; public int Volume; }
        }
        """;

    const string Systems = """
        using Tl;
        using Edited;
        namespace Edited.Game
        {
            [TlState] public partial struct Total { public int Marks; }
            public struct Hit { public float Value; }
            public struct Hits : ITrack<HitTrack, HitClip>
            {
                public static void OnClipStart(in Frame<HitTrack, HitClip> frame, ref Events<Hit> hits) => hits.Raise(new Hit { Value = frame.Clip.Distance * frame.Track.Gain });
            }
            [TlKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
            public struct Calls { public static void Apply(in int volume, ref Total total) => total.Marks += volume; }
            public struct CallTrack : IMarker<Call>
            {
                [Pulse(typeof(Calls), On = ClipEvent.Marker)] public static int Called(in MarkerFrame<Call> frame) => frame.Marker.Volume;
            }
        }
        """;

    const string Host = """
        using Tl;
        public static class Host
        {
            public static float Play(TimelineWorld world, bool workers)
            {
                using var players = new PlaybackTable(1);
                using var kinds = new KindStore(world, players);
                using var hits = new Events<Edited.Game.Hit>(8);
                var total = kinds.Column<Edited.Game.Total>();
                var value = 0f;
                players.Start(0, 1);
                using var pool = workers ? new TlWorkers(2) : null;
                for (var step = 0; step < 20; step++)
                {
                    world.Tick(players, true);
                    if (workers) new Tl.Generated.TlAuto_SYSTEM { E0_Hit = hits.Writer }.Run(world, players, true, pool);
                    else new Tl.Generated.TlAuto_SYSTEM { E0_Hit = hits.Writer }.Run(world, players, true);
                    foreach (var hit in hits.Drain()) value += hit.Value.Value;
                }
                return value * 100 + total[0].Marks;
            }
        }
        """;

    static readonly CSharpParseOptions Parse = new(LanguageVersion.Latest);
    static readonly CSharpCompilationOptions Options = new(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true, optimizationLevel: OptimizationLevel.Release);

    static byte[] Compile(string name, bool generate, IEnumerable<MetadataReference> references, params string[] sources)
    {
        var compilation = CSharpCompilation.Create(name, sources.Select((s, i) => CSharpSyntaxTree.ParseText(s, Parse, name + i + ".cs")), references, Options);
        if (generate)
        {
            var emitted = SystemGeneration.Emit(compilation, name.Replace('.', '_'));
            Assert.True(emitted.Diagnostics.Count == 0, string.Join("\n", emitted.Diagnostics.Select(static d => d.Code + ": " + d.Message)));
            compilation = compilation.AddSyntaxTrees(emitted.Artifacts.Select(a => CSharpSyntaxTree.ParseText(a.Content, Parse, a.RelativePath)));
        }
        using var stream = new MemoryStream();
        var result = compilation.Emit(stream);
        Assert.True(result.Success, string.Join("\n", result.Diagnostics.Where(static d => d.Severity == DiagnosticSeverity.Error)));
        return stream.ToArray();
    }

    sealed record Game(Assembly Types, Assembly Systems, Func<TimelineWorld, bool, float> Play);

    static Game Build(string data, bool split)
    {
        var references = EmissionTests.References().ToList();
        var context = new AssemblyLoadContext("Edited");
        Assembly Load(byte[] image)
        {
            references.Add(MetadataReference.CreateFromImage(image));
            return context.LoadFromStream(new MemoryStream(image));
        }
        var types = split ? Load(Compile("Edited.Data", false, references, data)) : null;
        var systems = Load(split ? Compile("Edited.Game", true, references, Systems) : Compile("Edited.Game", true, references, data, Systems));
        var host = Load(Compile("Edited.Host", false, references, Host.Replace("SYSTEM", "Edited_Game")));
        var play = host.GetType("Host", true)!.GetMethod("Play")!;
        return new(types ?? systems, systems, (world, workers) =>
        {
            try { return (float)play.Invoke(null, [world, workers])!; }
            catch (TargetInvocationException thrown) { throw thrown.InnerException!; }
        });
    }

    static byte[] Bytes(Type type, params (string Field, object Value)[] fields)
    {
        var box = Activator.CreateInstance(type)!;
        foreach (var (field, value) in fields)
            if (type.GetField(field) is { } info && info.FieldType == value.GetType()) info.SetValue(box, value);
        return (byte[])typeof(EditedStructTests).GetMethod(nameof(Image), BindingFlags.NonPublic | BindingFlags.Static)!.MakeGenericMethod(type).Invoke(null, [box])!;
    }

    static byte[] Image<T>(T value) where T : unmanaged => MemoryMarshal.AsBytes(new ReadOnlySpan<T>(in value)).ToArray();

    static byte[] Library(Game game)
    {
        Type clip = game.Types.GetType("Edited.HitClip", true)!, track = game.Types.GetType("Edited.HitTrack", true)!, call = game.Types.GetType("Edited.Call", true)!;
        var timeline = new TypedTimeline { Name = "hit", Duration = 10 };
        var row = new TypedTrack { Type = track, Data = Bytes(track, ("Gain", 2f), ("Loss", 50f)) };
        row.Clips.Add(new() { Type = clip, Start = 2, End = 6, Data = Bytes(clip, ("Distance", 3f), ("ComeBack", 70f)) });
        timeline.Tracks.Add(row);
        timeline.Markers.Add(new() { Type = call, Tick = 4, Data = Bytes(call, ("Voice", 9), ("Volume", 5)) });
        var manifest = LibraryBake.Manifest(["hit"], [], 60);
        var tlb = LibraryBake.BakeTyped(timeline, manifest);
        var kinds = LibraryBake.Kinds([game.Types, game.Systems]);
        return LibraryAssembler.Assemble([new LibraryPart { Name = "hit", Tlb = tlb, Kinds = LibraryBake.KindPayload("hit", tlb, kinds) }], 60, LibrarySettings.Default);
    }

    static readonly Lazy<Game> One = new(() => Build(Data, false)), Two = new(() => Build(Data, true));
    static readonly Lazy<byte[]> Baked = new(() => Library(One.Value));

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void AnUneditedGameRunsItsLibraryWhereverItsStructsLive(bool split, bool workers)
    {
        var game = split ? Two.Value : One.Value;
        foreach (var library in new[] { Baked.Value, Library(game) })
        {
            using var world = new TimelineWorld(library);
            Assert.Equal(605f, game.Play(world, workers));
            Assert.Equal(605f, game.Play(world, workers));
        }
    }

    [Theory]
    [InlineData("public float Distance;\n        public float ComeBack;", "public float ComeBack;\n        public float Distance;", "Edited.HitClip")]
    [InlineData("public float ComeBack;", "public float Return;", "Edited.HitClip")]
    [InlineData("public float ComeBack;", "public int ComeBack;", "Edited.HitClip")]
    [InlineData("public float ComeBack;", "public float ComeBack; public float More;", "Edited.HitClip")]
    [InlineData("public Element Element;", "public Weather Element;", "Edited.HitClip")]
    [InlineData("First[4];\n        public fixed byte Second[8];", "First[8];\n        public fixed byte Second[4];", "Edited.HitClip")]
    [InlineData("public float Near; private float _far;", "private float _far; public float Near;", "Edited.HitClip")]
    [InlineData("public Strike<int> Strike;", "public Strike<float> Strike;", "Edited.HitClip")]
    [InlineData("public float Gain;\n        public float Loss;", "public float Loss;\n        public float Gain;", "Edited.HitTrack")]
    [InlineData("public int Voice; public int Volume;", "public int Volume; public int Voice;", "Edited.Call")]
    [InlineData("public unsafe struct HitClip", "[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential, Size = 128)] public unsafe struct HitClip", "Edited.HitClip")]
    public void AnEditWithoutABakeNamesTheStructAndAsksForABake(string before, string after, string type)
    {
        Assert.Contains(before, Data);
        foreach (var split in new[] { false, true })
        {
            var edited = Build(Data.Replace(before, after), split);
            using var world = new TimelineWorld(Baked.Value);
            foreach (var workers in new[] { false, true, false })
            {
                var stale = Assert.Throws<InvalidOperationException>(() => edited.Play(world, workers));
                Assert.Equal($"The fields of '{type}' changed since the library was baked; bake it again with tl.", stale.Message);
            }
            world.Reload(Library(edited));
            Assert.Equal(605f, edited.Play(world, false));
            world.Reload(Baked.Value);
            Assert.Throws<InvalidOperationException>(() => edited.Play(world, false));
        }
    }

    [Fact]
    public void AnEditInAnotherFileRenewsTheGeneratedSystem()
    {
        var data = CSharpSyntaxTree.ParseText(Data, Parse, "Data.cs");
        var before = CSharpCompilation.Create("Edited.Game", [data, CSharpSyntaxTree.ParseText(Systems, Parse, "Systems.cs")], EmissionTests.References(), Options);
        var after = before.ReplaceSyntaxTree(data, CSharpSyntaxTree.ParseText(Data.Replace("ComeBack", "Return"), Parse, "Data.cs"));
        GeneratorDriver driver = CSharpGeneratorDriver.Create([new TimelineIncrementalGenerator().AsSourceGenerator()], parseOptions: Parse);
        string Run(CSharpCompilation compilation)
        {
            driver = driver.RunGenerators(compilation);
            return driver.GetRunResult().GeneratedTrees.Select(static t => t.ToString()).Single(static t => t.Contains("Shapes =", StringComparison.Ordinal));
        }
        var first = Run(before);
        var second = Run(after);
        Assert.NotEqual(first, second);
        Assert.Equal(first, Run(before));
        Assert.Contains(SystemGeneration.Emit(after, "Edited_Game").Artifacts, a => a.Content == second);
    }

    [Theory]
    [InlineData("public static int Loaded;", "")]
    [InlineData("public const int Version = 1;", "public const int Version = 2; public static float Speed = 3;")]
    [InlineData("public struct Reach", "public readonly struct Unused { } public struct Reach")]
    [InlineData("{ Fire, Ice }", "{ Fire, Ice, Wind }")]
    public void AnEditThatLeavesTheFieldsAloneNeedsNoBake(string before, string after)
    {
        var edited = Build(Data.Replace(before, after), false);
        using var world = new TimelineWorld(Baked.Value);
        Assert.Equal(605f, edited.Play(world, false));
    }
}
