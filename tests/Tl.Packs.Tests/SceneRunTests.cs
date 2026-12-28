using Tl.Bake;
using Tl.Gen.Tlb;
using Tl.Pack.Inventory;
using Tl.Pack.Stats;
using Xunit;

namespace Tl.Packs.Tests;

public sealed class SceneRunTests
{
    internal const ulong InventoryHash = 9418530760093645464UL;
    internal const ulong StatsHash = 17066186686448159530UL;
    internal const ulong CrowdHash = 16020710923590891551UL;
    internal const ulong InventoryFastHash = 12868531973391114407UL;
    internal const ulong InventoryMixedHash = 3868938547492460125UL;
    const string DemoBag = "player Bag: Wood 1, Stone 3, Plank 2, Potion 1, Sword 1, Coin 10, Key 0, Gem 1\n";

    static string Demo(string name, string file) => Path.Combine(ForceTests.Root(), "demos", name, file);

    static (ulong Hash, string Text) Run(string demo, string scene, Type pack, int steps, int every)
    {
        var output = new StringWriter();
        var hash = RunCommand.Scene(Demo(demo, scene), null, [pack.Assembly.Location], steps, every, every > 0, output, out _);
        return (hash, output.ToString().Replace("\r\n", "\n"));
    }

    [Theory]
    [InlineData("play")]
    [InlineData("Start")]
    [InlineData("Seek")]
    [InlineData("SeekChannel")]
    public void SceneTicksMustFitThePlaybackPosition(string op)
    {
        var manifest = LibraryBake.Manifest(["Gift"], ["action"], 60);
        var resolver = BakerAssemblyResolver.FromAssemblies([typeof(Bag).Assembly]);
        ushort Read(long? tick)
        {
            var entry = new Dictionary<string, object>();
            if (tick.HasValue) entry["tick"] = tick.Value;
            entry[op == "SeekChannel" ? "channel" : "timeline"] = op == "SeekChannel" ? "action" : "Gift";
            if (op != "play")
            {
                entry["step"] = 1;
                entry["entity"] = 0;
                entry["op"] = op;
            }
            var json = op == "play"
                ? System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new { schema = 1, entities = new[] { new { play = new[] { entry } } } })
                : System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new { schema = 1, entities = new[] { new { } }, requests = new[] { entry } });
            var scene = TlScene.Read(json, resolver, manifest);
            return op == "play" ? scene.Entities[0].Play[0].Tick : scene.Requests[0].Value;
        }
        if (op is "play" or "Start") Assert.Equal(0, Read(null));
        Assert.Equal(0, Read(0));
        Assert.Equal(65535, Read(65535));
        foreach (var value in new[] { -1L, 65536, 4294967296 })
            Assert.Contains("tick " + value, Assert.Throws<BakeDiagnosticException>(() => Read(value)).Message);
    }

    [Fact]
    public void EditorGiftOnlyAddsWoodWhenTheClipStarts()
    {
        var scene = Path.Combine(ForceTests.Root(), "tests", "Tl.Packs.Tests", "EditorExport", "export.scene.json");
        var json = File.ReadAllText(Path.Combine(Path.GetDirectoryName(scene)!, "Gift.json")).Replace("\r\n", "\n");
        var resolver = BakerAssemblyResolver.FromAssemblies([typeof(Bag).Assembly, typeof(TlNoSettings<>).Assembly]);
        Assert.Equal(json, TimelineJson.Decode(TimelineBaker.BakeJson(json, resolver), resolver));
        var assembly = new List<string> { typeof(Bag).Assembly.Location };
        var sceneBytes = File.ReadAllBytes(scene);
        var manifest = Tl.Gen.Tlb.TlScene.ManifestOf(RunCommand.BakeProject(scene, sceneBytes, assembly), out _);
        var exported = Tl.Gen.Tlb.TlScene.Read(sceneBytes, resolver, manifest).ToJson(manifest);
        Assert.Equal(File.ReadAllText(scene).Replace("\r\n", "\n").TrimEnd('\n'), exported);
        var output = new StringWriter();
        RunCommand.Scene(scene, null, assembly, 120, 30, true, output, out var entities);
        Assert.Equal(1, entities);
        var rows = output.ToString().Split('\n').Where(line => line.Contains("Backpack Bag:")).ToArray();
        Assert.Equal(4, rows.Length);
        Assert.Contains("Wood 0, Stone 2,", rows[0]);
        Assert.Contains("Wood 0, Stone 2,", rows[1]);
        Assert.Contains("Wood 7, Stone 2,", rows[2]);
        Assert.Contains("Wood 7, Stone 2,", rows[3]);
    }

    [Fact]
    public void AnUnknownItemInTheEditorGiftIsRejectedBeforePlayback()
    {
        var source = Path.Combine(ForceTests.Root(), "tests", "Tl.Packs.Tests", "EditorExport", "Gift.json");
        var json = File.ReadAllText(source).Replace("\"Wood\"", "\"UnknownItem\"");
        var resolver = BakerAssemblyResolver.FromAssemblies([typeof(Bag).Assembly, typeof(TlNoSettings<>).Assembly]);
        var error = Assert.Throws<Tl.Gen.Tlb.BakeDiagnosticException>(() => TimelineBaker.BakeJson(json, resolver));
        Assert.Contains("UnknownItem", error.Message);
    }

    [Fact]
    public void TheDemoProjectsBakeToThePinnedPackLibraries()
    {
        Assert.Equal(InventoryTests.Library(), RunCommand.BakeProject(Demo("inventory", "inventory.scene.json"), File.ReadAllBytes(Demo("inventory", "inventory.scene.json")), [typeof(Bag).Assembly.Location]));
        Assert.Equal(StatsTests.Library(), RunCommand.BakeProject(Demo("stats", "stats.scene.json"), File.ReadAllBytes(Demo("stats", "stats.scene.json")), [typeof(Health).Assembly.Location]));
    }

    [Fact]
    public void RunResolvesUsedChannelsAcrossGapsInTheBakedManifest()
    {
        var folder = Directory.CreateTempSubdirectory("tl-scene-channel-");
        try
        {
            var project = Path.Combine(folder.FullName, "tl.project.json");
            var timeline = Path.Combine(folder.FullName, "loot_run.json");
            var scene = Path.Combine(folder.FullName, "scene.json");
            File.WriteAllText(project, File.ReadAllText(Demo("inventory", "tl.project.json")).Replace("\"channels\": []", "\"channels\": [\"body\", \"voice\"]"));
            File.WriteAllText(timeline, File.ReadAllText(Demo("inventory", "loot_run.json")).Insert(1, "\"channel\":\"voice\","));
            const string setup = """{"schema":1,"project":"tl.project.json","entities":[{"play":[{"timeline":"loot_run"}]}]""";
            const string requests = setup + ""","requests":[{"step":2,"entity":0,"op":"StopChannel","channel":"voice"}]}""";
            File.WriteAllText(scene, requests);
            var assembly = new List<string> { typeof(Bag).Assembly.Location };
            var baked = Path.Combine(folder.FullName, "game.tlib");
            File.WriteAllBytes(baked, RunCommand.BakeProject(scene, File.ReadAllBytes(scene), assembly));
            var hash = RunCommand.Scene(scene, baked, assembly, 4, 0, false, new StringWriter(), out var entities);
            Assert.Equal(1, entities);
            Assert.Equal(hash, RunCommand.Scene(scene, null, assembly, 4, 0, false, new StringWriter(), out _));
            File.WriteAllText(scene, setup + ""","requests":[{"step":2,"entity":0,"op":"Stop","timeline":"loot_run"}]}""");
            Assert.Equal(hash, RunCommand.Scene(scene, baked, assembly, 4, 0, false, new StringWriter(), out _));
            File.WriteAllText(scene, setup + "}");
            Assert.NotEqual(hash, RunCommand.Scene(scene, baked, assembly, 4, 0, false, new StringWriter(), out _));
            var decoded = Path.Combine(folder.FullName, "decoded");
            Assert.Throws<Tl.Gen.Tlb.BakeDiagnosticException>(() =>
                DecodeCommand.Run([baked, "--assembly", assembly[0], "-o", decoded]));
            Assert.False(Directory.Exists(decoded));
            File.WriteAllText(scene, requests.Replace("\"voice\"", "\"body\""));
            var error = Assert.Throws<Tl.Gen.Tlb.BakeDiagnosticException>(() => RunCommand.Scene(scene, baked, assembly, 4, 0, false, new StringWriter(), out _));
            Assert.Contains("unknown channel 'body'", error.Message);
        }
        finally { folder.Delete(true); }
    }

    [Fact]
    public void TheInventorySceneRewindsToAnEmptyBagAndEndsWithTheDemoBag()
    {
        var (hash, text) = Run("inventory", "inventory.scene.json", typeof(Bag), 1500, 300);
        Assert.Contains("step 900 hash=", text);
        Assert.Contains("player Bag: Wood 0, Stone 0, Plank 0, Potion 0, Sword 0, Coin 0, Key 0, Gem 0\nstep 1200", text);
        Assert.EndsWith("player Bag: Wood 1, Stone 3, Plank 2, Potion 1, Sword 1, Coin 10, Key 0, Gem 1\n", text);
        Assert.Equal(InventoryHash, hash);
        Assert.Equal(hash, Run("inventory", "inventory.scene.json", typeof(Bag), 1500, 0).Hash);
    }

    [Fact]
    public void TheStatsSceneGivesTheDemoCheckpointsAndItsPinnedHash()
    {
        var (hash, text) = Run("stats", "stats.scene.json", typeof(Health), 600, 50);
        Assert.Contains("step 200 hash=1736941759326868133\n  hero Attack: Base 10, Bonus 10\n  hero Health: Value 64, Max 100\n", text);
        Assert.Contains("step 450 hash=17536459014900680354\n  hero Attack: Base 10, Bonus 10\n  hero Health: Value 53, Max 100\n", text);
        Assert.Contains("step 600 hash=17066186686448159530\n  hero Attack: Base 10, Bonus 0\n  hero Health: Value 72, Max 100\n", text);
        Assert.Equal(StatsHash, hash);
    }

    [Fact]
    public void ExportWritesEveryColumnFieldAtEachStepWithoutChangingTheHash()
    {
        var path = Path.Combine(Path.GetTempPath(), "tl-export-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            using (var export = new StateExport(path, 100))
            {
                var hash = RunCommand.Scene(Demo("stats", "stats.scene.json"), null, [typeof(Health).Assembly.Location], 600, 0, false, new StringWriter(), out _, export);
                Assert.Equal(StatsHash, hash);
            }
            using var rows = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));
            Assert.Equal([100, 200, 300, 400, 500, 600], rows.RootElement.EnumerateArray().Select(r => r.GetProperty("step").GetInt32()));
            var at200 = rows.RootElement[1];
            Assert.Equal("hero", at200.GetProperty("entity").GetString());
            Assert.Equal("1:199 2:99", at200.GetProperty("playback").GetString());
            Assert.Equal(64, at200.GetProperty("Health.Value").GetInt32());
            Assert.Equal(10, at200.GetProperty("Attack.Bonus").GetInt32());
            Assert.Equal(72, rows.RootElement[5].GetProperty("Health.Value").GetInt32());
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void ExportEveryStepGivesOneRowPerStep()
    {
        var path = Path.Combine(Path.GetTempPath(), "tl-export-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            using (var export = new StateExport(path, 1))
                RunCommand.Scene(Demo("stats", "stats.scene.json"), null, [typeof(Health).Assembly.Location], 600, 0, false, new StringWriter(), out _, export);
            using var rows = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));
            Assert.Equal(600, rows.RootElement.GetArrayLength());
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void ACheckpointHashIsTheRunningHashOfAShorterRun()
    {
        var (_, text) = Run("stats", "stats.scene.json", typeof(Health), 600, 50);
        Assert.Contains($"step 200 hash={Run("stats", "stats.scene.json", typeof(Health), 200, 0).Hash}\n", text);
    }

    [Fact]
    public void TheInventoryDoubledEndsWithTheDemoBagInHalfTheSteps()
    {
        var (hash, text) = Run("inventory", "inventory-fast.scene.json", typeof(Bag), 300, 100);
        Assert.EndsWith(DemoBag, text);
        Assert.Equal(InventoryFastHash, hash);
        Assert.Equal(hash, Run("inventory", "inventory-fast.scene.json", typeof(Bag), 300, 0).Hash);
    }

    [Fact]
    public void TheInventoryWithChangingSpeedsEndsWithTheDemoBag()
    {
        var (hash, text) = Run("inventory", "inventory-mixed.scene.json", typeof(Bag), 700, 100);
        Assert.Contains("step 400 hash=875631324406180337\n  player Bag: Wood 1, Stone 3, Plank 2, Potion 1, Sword 0, Coin 10, Key 0, Gem 1\n", text);
        Assert.EndsWith(DemoBag, text);
        Assert.Equal(InventoryMixedHash, hash);
    }

    [Fact]
    public void ASpeedThatIsNotAMultipleOfOneSixteenthIsRefused()
    {
        var folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        foreach (var file in Directory.GetFiles(Path.GetDirectoryName(Demo("inventory", "tl.project.json"))!))
            File.Copy(file, Path.Combine(folder, Path.GetFileName(file)));
        var path = Path.Combine(folder, "inventory-fast.scene.json");
        File.WriteAllText(path, File.ReadAllText(path).Replace("\"speed\": 2", "\"speed\": 0.3"));
        try
        {
            var error = Assert.Throws<Tl.Gen.Tlb.BakeDiagnosticException>(() => RunCommand.Scene(path, null, [typeof(Bag).Assembly.Location], 10, 0, false, new StringWriter(), out _));
            Assert.Contains("multiple of 1/16", error.Message);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Theory]
    [InlineData("inventory", "inventory.scene.json", 1500, InventoryHash, typeof(Bag))]
    [InlineData("inventory", "inventory-fast.scene.json", 300, InventoryFastHash, typeof(Bag))]
    [InlineData("inventory", "inventory-mixed.scene.json", 700, InventoryMixedHash, typeof(Bag))]
    [InlineData("stats", "stats.scene.json", 600, StatsHash, typeof(Health))]
    public void AnExportedSceneIsStableAndRunsToTheSameHash(string demo, string file, int steps, ulong expected, Type pack)
    {
        var assemblies = new List<string> { pack.Assembly.Location };
        var library = demo == "inventory" ? InventoryTests.Library() : StatsTests.Library();
        var original = File.ReadAllBytes(Demo(demo, file));
        var manifest = Tl.Gen.Tlb.TlScene.ManifestOf(library, out _);
        var scene = Tl.Gen.Tlb.TlScene.Read(original, new Tl.Gen.Tlb.BakerAssemblyResolver(assemblies), manifest);
        var exported = scene.ToJson(manifest);
        var again = Tl.Gen.Tlb.TlScene.Read(System.Text.Encoding.UTF8.GetBytes(exported), new Tl.Gen.Tlb.BakerAssemblyResolver(assemblies), manifest).ToJson(manifest);
        Assert.Equal(exported, again);
        var folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            foreach (var path in Directory.GetFiles(Path.GetDirectoryName(Demo(demo, file))!))
                File.Copy(path, Path.Combine(folder, Path.GetFileName(path)));
            var target = Path.Combine(folder, "exported.scene.json");
            File.WriteAllText(target, exported);
            Assert.Equal(expected, RunCommand.Scene(target, null, assemblies, steps, 0, false, new StringWriter(), out _));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void TheCrowdSceneGivesItsPinnedCheckpointsAndTheCommittedLibraryMatchesTheJson()
    {
        var scene = Demo("crowd", "crowd.scene.json");
        var baked = RunCommand.BakeProject(scene, File.ReadAllBytes(scene), [typeof(Tl.Pack.Motion.Pose).Assembly.Location]);
        if (Environment.GetEnvironmentVariable("TL_UPDATE_SNAPSHOT") == "1") File.WriteAllBytes(Demo("crowd", "crowd.tlib"), baked);
        Assert.Equal(File.ReadAllBytes(Demo("crowd", "crowd.tlib")), baked);
        var (hash, text) = Run("crowd", "crowd.scene.json", typeof(Tl.Pack.Motion.Pose), 600, 150);
        Assert.Contains("step 150 hash=5757853526201358503\n", text);
        Assert.Contains("step 300 hash=3102900473566384015\n", text);
        Assert.Contains("step 450 hash=13734267214361596210\n", text);
        Assert.Equal(CrowdHash, hash);
        Assert.Equal(hash, Run("crowd", "crowd.scene.json", typeof(Tl.Pack.Motion.Pose), 600, 0).Hash);
    }

    [Fact]
    public void AServerThatUsesOnlyCoreTheLibraryAndThePackGivesTheCrowdHash()
    {
        Assert.Equal(CrowdHash, CrowdServer.Host.Run(File.ReadAllBytes(Demo("crowd", "crowd.tlib")), CrowdServer.Host.Steps));
    }
}
