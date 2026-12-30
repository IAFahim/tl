using System.Text.Json.Nodes;
using Tl;
using Xunit;
namespace Tl.Params.Tests;
[TlClip("Params/ConstructorOffsetProbe")]
public struct ConstructorOffsetClip
{
    public int Other, Amount;
    public ConstructorOffsetClip() { Other = 1; Amount = 0; }
}
public sealed class ConstructorParamTests
{
    [Fact]
    public void ParameterBindingUsesZeroedClipLayoutNotConstructorValues()
    {
        var folder = Directory.CreateTempSubdirectory("tl-parameter-constructor-");
        try
        {
            File.WriteAllText(Path.Combine(folder.FullName,"tl.project.json"),"""
                {"schema":1,"tickRate":60,"channels":[],"timelines":["act.json"],"params":[{"name":"amount","type":"int"}]}
                """);
            var path = Path.Combine(folder.FullName,"act.json");
            const string authored = """
                {"schema":1,"name":"act","duration":3,"tracks":[{"namespace":"Tl","type":"TlNoSettings<Tl.Params.Tests.ConstructorOffsetClip>","data":{},"clips":[{"namespace":"Tl.Params.Tests","type":"ConstructorOffsetClip","start":0,"end":3,"data":{"Amount":{"param":"amount","default":2}}}]}]}
                """;
            string[] assemblies = [typeof(ConstructorOffsetClip).Assembly.Location];
            Dictionary<string,JsonNode?> defaults = new();
            File.WriteAllText(path,authored);
            var ordinary = ParamPack.Pack(folder.FullName,assemblies,defaults);
            Assert.Empty(ordinary.Chained);
            Assert.Equal(1u,BitConverter.ToUInt32(ordinary.Bytes,4));
            File.WriteAllText(path,authored.Replace("\"Amount\":", "\"Other\":0,\"Amount\":"));
            Assert.Equal(ordinary.Bytes,ParamPack.Pack(folder.FullName,assemblies,defaults).Bytes);
            File.WriteAllText(path,authored);
            var param = ParamPack.Pack(folder.FullName,assemblies);
            Assert.Equal(3u,BitConverter.ToUInt32(param.Bytes,4));
            Assert.Single(param.Chained);
            Assert.Contains("timeline act track 0 clip at tick 0 bytes 4+4 <- amount",ParamDump.Text(param.Bytes));
            using var world = new TimelineWorld(param.Bytes);
            Assert.Equal(0,world.ParamOf("amount"));
        }
        finally { folder.Delete(true); }
    }
}
