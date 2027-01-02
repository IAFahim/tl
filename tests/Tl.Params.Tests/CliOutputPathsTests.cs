using ParamGame;
using Xunit;

namespace Tl.Params.Tests;

[CollectionDefinition("Params CLI output", DisableParallelization = true)]
public sealed class ParamsCliOutputCollection { }

[Collection("Params CLI output")]
public sealed unsafe class CliOutputPathsTests
{
    static readonly string Project = Path.Combine(AppContext.BaseDirectory, "Timelines", "tl.project.json");
    static readonly string Game = typeof(Body).Assembly.Location;

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void LibraryAndIdsSupportRequestedNestedDirectories(bool newLibraryDirectory, bool newIdsDirectory)
    {
        var folder = Directory.CreateTempSubdirectory("tl-params-cli-output-");
        try
        {
            var baseline = Directory.CreateDirectory(Path.Combine(folder.FullName, "baseline"));
            var originalLibrary = Path.Combine(baseline.FullName, "game.tlib");
            var originalIds = Path.Combine(baseline.FullName, "Timelines.g.cs");
            var original = Run(originalLibrary, originalIds);
            Assert.True(original.Code == 0, original.Error);
            var correct = File.ReadAllBytes(originalLibrary);
            Assert.Equal(ParamPack.Pack(Project, [Game]).Bytes, correct);
            var ids = File.ReadAllText(originalIds);
            Assert.Contains("namespace ParamOutput", ids);
            Assert.Contains("public const ushort Act = 1;", ids);
            Assert.Contains("public const ushort Loop = 2;", ids);
            Assert.Contains("public const ushort Walk = 3;", ids);
            Assert.Contains("public const uint TickRate = 60;", ids);
            var expectedReplay = Replay(correct);

            var parent = Path.Combine(folder.FullName, "requested");
            Directory.CreateDirectory(parent);
            var libraryDirectory = newLibraryDirectory ? Path.Combine(parent, "nested", "build") : Path.Combine(parent, "build");
            var idsDirectory = newIdsDirectory ? Path.Combine(parent, "generated", "source") : Path.Combine(parent, "source");
            if (!newLibraryDirectory) Directory.CreateDirectory(libraryDirectory);
            if (!newIdsDirectory) Directory.CreateDirectory(idsDirectory);
            Assert.Equal(!newLibraryDirectory, Directory.Exists(libraryDirectory));
            Assert.Equal(!newIdsDirectory, Directory.Exists(idsDirectory));
            var targetLibrary = Path.Combine(libraryDirectory, "game.tlib");
            var targetIds = Path.Combine(idsDirectory, "Timelines.g.cs");
            var actual = Run(targetLibrary, targetIds);
            Assert.True(actual.Code == 0, "CLI exit " + actual.Code + ": " + actual.Error);
            var output = File.ReadAllBytes(targetLibrary);
            Assert.Equal(correct, output);
            Assert.Equal(File.ReadAllBytes(originalIds), File.ReadAllBytes(targetIds));
            Assert.Equal(expectedReplay, Replay(output));
        }
        finally { folder.Delete(true); }
    }

    [Fact]
    public void MissingRequiredAssemblyFailsBeforeCreatingOutputDirectories()
    {
        var folder = Directory.CreateTempSubdirectory("tl-params-cli-error-");
        try
        {
            var output = Path.Combine(folder.FullName, "new", "game.tlib");
            var ids = Path.Combine(folder.FullName, "generated", "Timelines.g.cs");
            var result = Invoke(["library", Project, "--out", output, "--ids", ids]);
            Assert.Equal(1, result.Code);
            Assert.Contains("needs --assembly", result.Error);
            Assert.False(Directory.Exists(Path.GetDirectoryName(output)));
            Assert.False(Directory.Exists(Path.GetDirectoryName(ids)));
        }
        finally { folder.Delete(true); }
    }

    [Fact]
    public void AmbiguousGeneratedIdsFailBeforeCreatingTheIdsDirectory()
    {
        var folder = Directory.CreateTempSubdirectory("tl-params-cli-id-error-");
        try
        {
            var project = Path.Combine(folder.FullName, "tl.project.json");
            File.WriteAllText(project, """
                {"schema":1,"tickRate":60,"timelines":["first.json","second.json"],
                 "params":[{"name":"jump_height","type":"float"}]}
                """);
            const string clip = """
                {"name":"move-left","duration":4,"tracks":[{"namespace":"Tl",
                 "type":"TlNoSettings<ParamGame.JumpClip>","clips":[{"namespace":"ParamGame",
                 "type":"JumpClip","start":0,"end":4,"data":{"Height":{"param":"jump_height","default":5}}}]}]}
                """;
            File.WriteAllText(Path.Combine(folder.FullName, "first.json"), clip);
            File.WriteAllText(Path.Combine(folder.FullName, "second.json"), clip.Replace("move-left", "move_left", StringComparison.Ordinal));
            var library = Path.Combine(folder.FullName, "game.tlib");
            var ids = Path.Combine(folder.FullName, "generated", "Timelines.g.cs");
            var result = Invoke(["library", project, "--assembly", Game, "--out", library, "--ids", ids]);
            Assert.Equal(1, result.Code);
            Assert.Contains("timeline id collision:", result.Error);
            Assert.Contains("MoveLeft", result.Error);
            Assert.False(Directory.Exists(Path.GetDirectoryName(ids)));
            using var world = new TimelineWorld(File.ReadAllBytes(library));
            Assert.Equal((ushort)1, world.Find("move-left"));
            Assert.Equal((ushort)2, world.Find("move_left"));
        }
        finally { folder.Delete(true); }
    }

    static (int Code, string Error) Run(string library, string ids)
        => Invoke(["library", Project, "--assembly", Game, "--out", library, "--ids", ids, "--namespace", "ParamOutput"]);

    static (int Code, string Error) Invoke(string[] args)
    {
        var stdout = Console.Out;
        var stderr = Console.Error;
        using var output = new StringWriter();
        using var error = new StringWriter();
        try
        {
            Console.SetOut(output);
            Console.SetError(error);
            var code = (int)typeof(ParamPack).Assembly.EntryPoint!.Invoke(null, [args])!;
            return (code, error.ToString());
        }
        finally
        {
            Console.SetOut(stdout);
            Console.SetError(stderr);
        }
    }

    static (float Plain, float Strong)[] Replay(byte[] bytes)
    {
        using var world = new TimelineWorld(bytes);
        using var players = new PlaybackTable(2);
        using var kinds = new KindStore(world, players);
        using var values = new ParamTable(world.ParamCount, 1, 2);
        Assert.Equal(5, world.ParamCount);
        var act = world.Find("act");
        Assert.Equal((ushort)1, act);
        var height = world.ParamOf("jump_height");
        Assert.InRange(height, 0, world.ParamCount - 1);
        Assert.Equal(ParamType.Float, world.ParamTypeOf(height));
        var layout = values.AddLayout([(ushort)height]);
        values.SetLayout(1, layout);
        values.ValuesOf(1)[0] = BitConverter.SingleToInt32Bits(7f);
        players.Params = values.Rows;
        players.Start(0, act);
        players.Start(1, act);
        var body = kinds.Column<Body>();
        var trace = new (float Plain, float Strong)[21];
        for (var step = 0; step < trace.Length; step++)
        {
            world.Tick(players);
            new Tl.Generated.TlAuto_Tl_Params_Tests().Run(world, players);
            trace[step] = (body[0].Y, body[1].Y);
        }
        Assert.InRange(trace[^1].Plain, 4.9f, 5.1f);
        Assert.InRange(trace[^1].Strong, 6.9f, 7.1f);
        return trace;
    }
}
