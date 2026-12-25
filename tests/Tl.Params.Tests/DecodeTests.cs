using ParamGame;
using Xunit;

namespace Tl.Params.Tests;

public sealed class DecodeTests
{
    static readonly string Project = Path.Combine(AppContext.BaseDirectory, "Timelines", "tl.project.json");
    static readonly string Game = typeof(Body).Assembly.Location;

    static string Decode(byte[] library)
    {
        var folder = Directory.CreateTempSubdirectory("tl-decode-").FullName;
        var output = Console.Out;
        var printed = new StringWriter();
        try
        {
            var file = Path.Combine(folder, "game.tlib");
            File.WriteAllBytes(file, library);
            Console.SetOut(printed);
            Assert.Equal(0, Tl.Bake.Program.Main(["decode", file, "-o", Path.Combine(folder, "decoded"), "--assembly", Game]));
        }
        finally
        {
            Console.SetOut(output);
            Directory.Delete(folder, true);
        }
        return printed.ToString();
    }

    [Fact]
    public void DecodeNamesTheParamsItCannotWriteBack()
    {
        var library = ParamPack.Pack(Project, [Game]);
        var printed = Decode(library.Bytes);
        Assert.NotEmpty(library.Params);
        Assert.All(library.Params, param => Assert.Contains(param.Name, printed));
        Assert.Contains($"{library.Chained.Count} chained clip fields hold their default numbers", printed);
    }

    [Fact]
    public void DecodeOfALibraryWithoutParamsSaysNothingAboutThem()
    {
        var printed = Decode(ParamPack.Pack(Project, [Game], new Dictionary<string, System.Text.Json.Nodes.JsonNode?>()).Bytes);
        Assert.DoesNotContain("params", printed);
        Assert.DoesNotContain("default numbers", printed);
    }
}
