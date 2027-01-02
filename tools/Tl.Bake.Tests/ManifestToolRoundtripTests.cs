using System.Buffers.Binary;
using System.Security.Cryptography;
using Tl.Gen.Tlb;
using Xunit;

namespace Tl.Bake.Tests;

public sealed class ManifestToolRoundtripTests
{
    const string Timeline = """
        {
          "schema": 1,
          "duration": 2,
          "tracks": [
            {
              "namespace": "Tlb", "type": "AlphaTrack", "data": { "Code": 1 },
              "clips": [
                { "namespace": "Tlb", "type": "AlphaClip", "start": 0, "end": 2, "data": { "Value": 5 } }
              ]
            }
          ],
          "markers": [
            { "namespace": "Tlb", "type": "FootMarker", "tick": 1, "data": { "Kind": 7 } }
          ]
        }
        """;

    static string AssemblyPath => typeof(Tlb.AlphaTrack).Assembly.Location;

    static int Word(byte[] bytes, int at) => checked((int)BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(at)));

    static (int Exit, string Out, string Error) Command(params string[] args)
    {
        var priorOut = Console.Out;
        var priorError = Console.Error;
        using var output = new StringWriter();
        using var errors = new StringWriter();
        Console.SetOut(output);
        Console.SetError(errors);
        try { return (global::Tl.Bake.Program.Main(args), output.ToString(), errors.ToString()); }
        finally
        {
            Console.SetOut(priorOut);
            Console.SetError(priorError);
        }
    }

    static (int Exit, string Out, string Error) TryBake(string root, string name)
    {
        var authoring = Path.Combine(root, "authoring");
        Directory.CreateDirectory(authoring);
        File.WriteAllText(Path.Combine(authoring, name + ".json"), Timeline);
        File.WriteAllText(Path.Combine(authoring, "tl.project.json"), TlJson.ExportProject([name + ".json"], [], 60));
        return Command("bake", authoring, "-o", Path.Combine(root, "valid.tlib"), "--assembly", AssemblyPath);
    }

    static byte[] Bake(string root, string name)
    {
        var baked = TryBake(root, name);
        Assert.True(baked.Exit == 0, baked.Error + baked.Out);
        var library = File.ReadAllBytes(Path.Combine(root, "valid.tlib"));
        Assert.Equal(1, Word(library, 4));
        return library;
    }

    static byte[] WithParams(byte[] library)
    {
        TlScene.ManifestOf(library, out var entries);
        var (name, tlb) = Assert.Single(entries);
        var settings = LibrarySettings.Default;
        settings.Params = [new LibraryParamDecl { Name = "value", Type = ParamType.Int }];
        var part = new LibraryPart
        {
            Name = name,
            Tlb = tlb,
            Params = [new LibraryParam { Name = "value", Track = 0, ClipStart = 0, Width = 4 }]
        };
        return LibraryAssembler.Assemble([part], 60, settings);
    }

    static void NamesMatchRuntime(byte[] library)
    {
        using var world = new TimelineWorld(library);
        var manifest = TlScene.ManifestOf(library, out var entries);
        Assert.Equal(Word(library, 8), entries.Count);
        for (var i = 0; i < entries.Count; i++)
        {
            var id = (ushort)(i + 1);
            Assert.Equal(world.NameOf(id), entries[i].Name);
            Assert.Equal(id, manifest.Timelines[entries[i].Name]);
        }
    }

    [Fact]
    public void HistoricalLibraryNamesMatchRuntime()
    {
        var bytes = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "v1.tlib"));
        Assert.Equal(1, Word(bytes, 4));
        NamesMatchRuntime(bytes);
    }

    [Fact]
    public void HistoricalChannelMetadataRemainsRuntimeReadableButRequiresRebakeForTools()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "kinds.tlib");
        var bytes = File.ReadAllBytes(path);
        Assert.Equal(2, Word(bytes, 4));
        Assert.Equal(LibraryError.None, TimelineWorld.Check(bytes, out _, out _));
        using var world = new TimelineWorld(bytes);
        Assert.Equal(new[] { "jump", "potion_hop", "run", "stomp" }, Enumerable.Range(1, 4).Select(id => world.NameOf((ushort)id)).ToArray());
        var first = Word(bytes, 12);
        Assert.Equal(1, Word(bytes, first + 4));
        var tlb = Word(bytes, first + 16);
        var metadata = tlb + Word(bytes, tlb + 44);
        Assert.Equal(1, Word(bytes, metadata + 4));
        const string reason = "TLB1 metadata tail magic or version invalid; rebake the asset.";
        Assert.Equal(reason, Assert.Throws<ArgumentException>(() => TlScene.ManifestOf(bytes, out _)).Message);
        var root = Directory.CreateTempSubdirectory("tl-manifest-old-channel-").FullName;
        try
        {
            var inspected = Command("inspect", path, "jump", "--markers");
            Assert.Equal(1, inspected.Exit);
            Assert.Contains(reason, inspected.Error);
            Assert.Equal("", inspected.Out);
            var decoded = Path.Combine(root, "decoded");
            var result = Command("decode", path, "-o", decoded, "--assembly", AssemblyPath);
            Assert.Equal(1, result.Exit);
            Assert.Contains(reason, result.Error);
            Assert.False(Directory.Exists(decoded));
        }
        finally { Directory.Delete(root, true); }
    }

    [Theory]
    [InlineData("café-étude")]
    [InlineData("জল-বন")]
    public void ValidUnicodeNamesKeepTheirSpellingThroughBakeInspectDecodeAndRebake(string name)
    {
        var root = Directory.CreateTempSubdirectory("tl-manifest-roundtrip-").FullName;
        try
        {
            var bytes = Bake(root, name);
            using (var world = new TimelineWorld(bytes)) Assert.Equal(name, world.NameOf(1));
            NamesMatchRuntime(bytes);
            var original = Path.Combine(root, "valid.tlib");
            var inspected = Command("inspect", original, name, "--markers");
            Assert.True(inspected.Exit == 0, inspected.Error);
            Assert.Contains("\tmarker\t", inspected.Out);

            var decoded = Path.Combine(root, "decoded");
            var exported = Command("decode", original, "-o", decoded, "--assembly", AssemblyPath);
            Assert.True(exported.Exit == 0, exported.Error);
            Assert.True(File.Exists(Path.Combine(decoded, name + ".json")));
            using (var project = TlJson.ReadProject(File.ReadAllBytes(Path.Combine(decoded, "tl.project.json"))))
                Assert.Equal(name + ".json", project.RootElement.GetProperty("timelines")[0].GetString());
            var rebaked = Path.Combine(root, "rebaked.tlib");
            var result = Command("bake", decoded, "-o", rebaked, "--assembly", AssemblyPath);
            Assert.True(result.Exit == 0, result.Error);
            Assert.Equal(bytes, File.ReadAllBytes(rebaked));
            Assert.Equal(inspected, Command("inspect", rebaked, name, "--markers"));
        }
        finally { Directory.Delete(root, true); }
    }

    [Theory]
    [InlineData("literal-\ufffd")]
    [InlineData("বাংলা-😀")]
    public void InvalidSourceIdentifiersRemainRejectedByTheAuthoringCli(string name)
    {
        var root = Directory.CreateTempSubdirectory("tl-manifest-invalid-id-").FullName;
        try
        {
            var result = TryBake(root, name);
            Assert.Equal(1, result.Exit);
            Assert.Contains($"timeline name '{name}' maps to invalid identifier", result.Error);
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public void ARealReplacementCharacterInAValidArchiveKeepsItsNameButCannotGenerateAnIdentifier()
    {
        var root = Directory.CreateTempSubdirectory("tl-manifest-literal-").FullName;
        try
        {
            var original = Bake(root, "ordinary");
            TlScene.ManifestOf(original, out var entries);
            const string name = "literal-\ufffd";
            var bytes = LibraryAssembler.Assemble([new LibraryPart { Name = name, Tlb = Assert.Single(entries).Tlb }], 60, LibrarySettings.Default);
            NamesMatchRuntime(bytes);
            using (var world = new TimelineWorld(bytes)) Assert.Equal(name, world.NameOf(1));
            var path = Path.Combine(root, "literal.tlib");
            File.WriteAllBytes(path, bytes);
            var inspected = Command("inspect", path, name, "--markers");
            Assert.True(inspected.Exit == 0, inspected.Error);
            Assert.Contains("\tmarker\t", inspected.Out);
            var decoded = Path.Combine(root, "decoded");
            var result = Command("decode", path, "-o", decoded, "--assembly", AssemblyPath);
            Assert.True(result.Exit == 0, result.Error);
            Assert.True(File.Exists(Path.Combine(decoded, name + ".json")));
            using (var project = TlJson.ReadProject(File.ReadAllBytes(Path.Combine(decoded, "tl.project.json"))))
                Assert.Equal(name + ".json", project.RootElement.GetProperty("timelines")[0].GetString());
            var rejected = Command("bake", decoded, "-o", Path.Combine(root, "rebaked.tlib"), "--assembly", AssemblyPath);
            Assert.Equal(1, rejected.Exit);
            Assert.Contains($"timeline name '{name}' maps to invalid identifier", rejected.Error);
        }
        finally { Directory.Delete(root, true); }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void MalformedNamesAreRejectedBeforeInspectOrDecodeCanUseAReplacementName(int version)
    {
        var root = Directory.CreateTempSubdirectory("tl-manifest-invalid-").FullName;
        try
        {
            var bytes = version == 2
                ? File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "golden", "kinds", "game.tlib"))
                : Bake(root, "ordinary");
            if (version == 3) bytes = WithParams(bytes);
            Assert.Equal(version, Word(bytes, 4));
            NamesMatchRuntime(bytes);
            TlScene.ManifestOf(bytes, out var entries);
            var name = entries[0].Name;
            var firstRow = Word(bytes, 12);
            var firstName = Word(bytes, firstRow + 8);
            Assert.InRange(name[0], 'a', 'z');
            Assert.Equal((byte)name[0], bytes[firstName]);

            var validPath = Path.Combine(root, "valid.tlib");
            File.WriteAllBytes(validPath, bytes);
            var goodInspection = Command("inspect", validPath, name, "--markers");
            Assert.True(goodInspection.Exit == 0, goodInspection.Error);
            Assert.Contains("\tmarker\t", goodInspection.Out);
            var goodOutput = Path.Combine(root, "valid-decoded");
            var goodDecode = Command("decode", validPath, "-o", goodOutput, "--assembly", AssemblyPath);
            Assert.True(goodDecode.Exit == 0, goodDecode.Error);
            Assert.True(File.Exists(Path.Combine(goodOutput, name + ".json")));
            if (version == 2) Assert.Contains("kind settings", goodDecode.Out);
            if (version == 3) Assert.Contains("params (value)", goodDecode.Out);

            var malformed = bytes.ToArray();
            malformed[firstName] = 0xff;
            SHA256.HashData(malformed.AsSpan(0, malformed.Length - 32), malformed.AsSpan(malformed.Length - 32));
            Assert.Equal(LibraryError.ManifestNameNotUtf8, TimelineWorld.Check(malformed, out var offset, out var reason));
            Assert.Equal(firstRow, offset);
            Assert.Contains("name is not valid UTF-8", reason);
            var badPath = Path.Combine(root, "malformed.tlib");
            File.WriteAllBytes(badPath, malformed);
            var replacement = "\ufffd" + name[1..];
            var badOutput = Path.Combine(root, "malformed-decoded");
            var manifestError = Record.Exception(() => TlScene.ManifestOf(malformed, out _));
            var inspection = Command("inspect", badPath, replacement, "--markers");
            var decode = Command("decode", badPath, "-o", badOutput, "--assembly", AssemblyPath);

            Assert.True(manifestError is BakeDiagnosticException && manifestError.Message == reason &&
                inspection.Exit == 1 && inspection.Error.Contains(reason, StringComparison.Ordinal) && string.IsNullOrEmpty(inspection.Out) &&
                decode.Exit == 1 && decode.Error.Contains(reason, StringComparison.Ordinal) && !Directory.Exists(badOutput),
                $"v{version}: manifest {manifestError}; inspect {inspection}; decode {decode}; partial output {Directory.Exists(badOutput)}");
        }
        finally { Directory.Delete(root, true); }
    }
}
