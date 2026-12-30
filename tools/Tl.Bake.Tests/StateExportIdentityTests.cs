using System.Text.Json;
using Tl.Gen.Tlb;
using Xunit;

public struct ExportPoint { public int Value; }

namespace ExportWorld
{
    public struct Position { public int Value; }
    public struct Color { public int Value; }
    public struct ExportPoint { public int Value; }
}

namespace ExportScreen
{
    public struct Position { public int Value; }
}

namespace ExportOther
{
    public struct NestedPosition { public int Value; }
    public struct ExportWorld { public NestedPosition Position; }
}

namespace ExportNestedWorld
{
    public struct Outer { public struct Coord { public int Value; } }
}

namespace ExportNestedScreen
{
    public struct Inner { public struct Coord { public int Value; } }
}

namespace ExportAmbiguous
{
    public struct One { public struct Point { public int Value; } }
    public struct Two { public struct Point { public int Value; } }
}

namespace Tl.Bake.Tests
{
    public sealed class StateExportIdentityTests
    {
        const string World = """{"namespace":"ExportWorld","type":"Position","data":{"Value":11}}""";
        const string Screen = """{"namespace":"ExportScreen","type":"Position","data":{"Value":29}}""";
        const string Color = """{"namespace":"ExportWorld","type":"Color","data":{"Value":47}}""";
        const string Shadow = """{"namespace":"ExportOther","type":"ExportWorld","data":{"Position":{"Value":83}}}""";

        [Theory]
        [InlineData("unique")]
        [InlineData("duplicate")]
        [InlineData("reverse")]
        [InlineData("dotted-shadow")]
        [InlineData("nested")]
        [InlineData("generic")]
        [InlineData("global")]
        public void EachStateColumnKeepsItsIdentityInTheTickExport(string mode)
        {
            string[] states = mode switch
            {
                "unique" => [World, Color],
                "duplicate" => [World, Screen, Color],
                "reverse" => [Color, Screen, World],
                "dotted-shadow" => [World, Screen, Shadow, Color],
                "nested" => [
                    """{"namespace":"ExportNestedWorld","type":"Coord","data":{"Value":11}}""",
                    """{"namespace":"ExportNestedScreen","type":"Coord","data":{"Value":29}}""", Color],
                "generic" => [
                    """{"namespace":"Tl.Bake.Tests","type":"SceneCell<Tl.Bake.Tests.SceneHealth>","data":{"Value":{"Value":11}}}""",
                    """{"namespace":"Tl.Bake.Tests","type":"SceneCell<Tl.Bake.Tests.SceneArmor>","data":{"Value":{"Value":29}}}""", Color],
                "global" => [
                    """{"namespace":"","type":"ExportPoint","data":{"Value":11}}""",
                    """{"namespace":"ExportWorld","type":"ExportPoint","data":{"Value":29}}""", Color],
                _ => throw new ArgumentException(mode)
            };
            Run(states, (rows, bytes) =>
            {
                var snapshots = rows.EnumerateArray().ToArray();
                Assert.Equal(2, snapshots.Length);
                for (var i = 0; i < snapshots.Length; i++)
                {
                    var row = snapshots[i];
                    Assert.Equal(i + 1, row.GetProperty("step").GetInt32());
                    Assert.Equal("actor", row.GetProperty("entity").GetString());
                    Assert.Equal($"1:{i}", row.GetProperty("playback").GetString());
                    Assert.Equal(47, row.GetProperty("Color.Value").GetInt32());
                    switch (mode)
                    {
                        case "unique":
                            Value("Position.Value", 11);
                            break;
                        case "nested":
                            Value("ExportNestedWorld::Outer+Coord.Value", 11);
                            Value("ExportNestedScreen::Inner+Coord.Value", 29);
                            break;
                        case "generic":
                            Value("Tl.Bake.Tests::SceneCell<Tl.Bake.Tests.SceneHealth>.Value.Value", 11);
                            Value("Tl.Bake.Tests::SceneCell<Tl.Bake.Tests.SceneArmor>.Value.Value", 29);
                            break;
                        case "global":
                            Value("::ExportPoint.Value", 11);
                            Value("ExportWorld::ExportPoint.Value", 29);
                            break;
                        default:
                            Value("ExportWorld::Position.Value", 11);
                            Value("ExportScreen::Position.Value", 29);
                            if (mode == "dotted-shadow") Value("ExportWorld.Position.Value", 83);
                            break;
                    }
                    Assert.Equal(states.Length + 3, row.EnumerateObject().Count());
                    void Value(string key, int expected)
                    {
                        Assert.True(row.TryGetProperty(key, out var cell), row.GetRawText());
                        Assert.Equal(expected, cell.GetInt32());
                    }
                }
                if (mode == "unique")
                    Assert.Equal("[\n{\"step\":1,\"entity\":\"actor\",\"playback\":\"1:0\",\"Color.Value\":47,\"Position.Value\":11},\n{\"step\":2,\"entity\":\"actor\",\"playback\":\"1:1\",\"Color.Value\":47,\"Position.Value\":11}\n]\n", bytes);
            });
        }

        [Fact]
        public void AmbiguousAuthoredTypeDoesNotReplaceAnExistingExport()
            => Run(["""{"namespace":"ExportAmbiguous","type":"Point","data":{"Value":11}}"""], (_, _) => throw new InvalidOperationException(), true);

        [Fact]
        public void ZeroStepsWritesAnEmptyCompleteExport()
            => Run([World, Color], (rows, bytes) =>
            {
                Assert.Empty(rows.EnumerateArray());
                Assert.Equal("[]\n", bytes);
            }, steps: 0);

        [Fact]
        public void IncompleteExportDisposesItsTemporaryAndKeepsPriorOutput()
        {
            var folder = Directory.CreateTempSubdirectory("tl-export-cleanup-");
            try
            {
                var path = Path.Combine(folder.FullName, "states.json");
                const string earlier = "[{\"step\":1}]\n";
                File.WriteAllText(path, earlier);
                using (var export = new Tl.Bake.StateExport(path, 1))
                {
                    export.Prepare([typeof(global::ExportWorld.Position)]);
                    Assert.Single(Directory.GetFiles(folder.FullName, ".tl-export-*.tmp"));
                    Assert.Equal(earlier, File.ReadAllText(path));
                }
                Assert.Empty(Directory.GetFiles(folder.FullName, ".tl-export-*.tmp"));
                Assert.Equal(earlier, File.ReadAllText(path));
            }
            finally { folder.Delete(true); }
        }

        static void Run(string[] states, Action<JsonElement, string> check, bool ambiguous = false, int steps = 2)
        {
            var folder = Directory.CreateTempSubdirectory("tl-export-columns-");
            var stdout = Console.Out;
            var stderr = Console.Error;
            using var output = new StringWriter();
            using var errors = new StringWriter();
            try
            {
                var assembly = typeof(StateExportIdentityTests).Assembly.Location;
                var resolver = BakerAssemblyResolver.FromAssemblies([typeof(StateExportIdentityTests).Assembly]);
                var tlb = TimelineBaker.BakeJson("""
                    {"duration":4,"tracks":[{"namespace":"Tlb","type":"AlphaTrack","clips":[
                        {"namespace":"Tlb","type":"AlphaClip","start":0,"end":4,"data":{"Value":5}}
                    ]}]}
                    """, resolver);
                var library = Path.Combine(folder.FullName, "game.tlib");
                File.WriteAllBytes(library, LibraryAssembler.Assemble([new LibraryPart { Name = "cue", Tlb = tlb }], 60, LibrarySettings.Default));
                var scene = Path.Combine(folder.FullName, "scene.json");
                File.WriteAllText(scene, $$$"""
                    {"schema":1,"entities":[{"name":"actor","states":[{{{string.Join(",", states)}}}],"play":[{"timeline":"cue"}]}]}
                    """);
                var export = Path.Combine(folder.FullName, "states.json");
                string[] args = ["run", scene, "--steps", steps.ToString(System.Globalization.CultureInfo.InvariantCulture), "--assembly", assembly, "--library", library];
                Console.SetOut(output);
                Console.SetError(errors);
                if (ambiguous)
                {
                    const string earlier = "[{\"step\":1,\"entity\":\"previous\",\"playback\":\"1:0\"}]\n";
                    File.WriteAllText(export, earlier);
                    Assert.Equal(1, Tl.Bake.Program.Main([.. args, "--export", export]));
                    Assert.Contains("ambiguous type", errors.ToString());
                    Assert.Equal(earlier, File.ReadAllText(export));
                    Assert.Empty(Directory.GetFiles(folder.FullName, ".tl-export-*.tmp"));
                    return;
                }
                Assert.True(Tl.Bake.Program.Main(args) == 0, errors.ToString());
                var withoutExport = output.ToString();
                Assert.Contains($"steps={steps} entities=1", withoutExport);
                output.GetStringBuilder().Clear();
                File.WriteAllText(export, "[{\"step\":1}]\n");
                Assert.True(Tl.Bake.Program.Main([.. args, "--export", export]) == 0, errors.ToString());
                Assert.Empty(Directory.GetFiles(folder.FullName, ".tl-export-*.tmp"));
                Assert.Equal(withoutExport, output.ToString());
                var bytes = File.ReadAllText(export);
                using var rows = JsonDocument.Parse(bytes);
                check(rows.RootElement, bytes);
            }
            finally
            {
                Console.SetOut(stdout);
                Console.SetError(stderr);
                folder.Delete(true);
            }
        }
    }
}
