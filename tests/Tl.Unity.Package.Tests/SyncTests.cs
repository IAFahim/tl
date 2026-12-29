using System.Text.RegularExpressions;
using Xunit;

namespace Tl.Unity.Package.Tests;

public class SyncTests
{
    static readonly string Root = FindRoot();
    static readonly string Package = Path.Combine(Root, "unity", "com.tl.unity");

    static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "tl.slnx")))
                return dir.FullName;
        throw new DirectoryNotFoundException($"Cannot locate tl.slnx above {AppContext.BaseDirectory}");
    }

    [Theory]
    [InlineData("src/Tl.Core", "Tl.Core")]
    [InlineData("tools/Tl.Gen.Tlb", "Tl.Unity.Bake/Tlb", "BakeCacheKey.cs", "TlbInspection.cs", "TlbReport.cs")]
    public void TheUnityCopyEqualsTheSource(string source, string copy, params string[] leftOut)
    {
        var from = Path.Combine(Root, source);
        var to = Path.Combine(Package, copy);
        var expected = Sources(from).Except(leftOut).Append("GlobalUsings.cs").Order(StringComparer.Ordinal);
        Assert.Equal(expected, Sources(to));
        foreach (var name in Sources(from).Except(leftOut))
            Assert.True(Text(from, name) == Text(to, name), $"{copy}/{name} differs from {source}: run tools/sync-unity.sh");
    }

    [Fact]
    public void EveryAssetHasItsOwnGuid()
    {
        var guids = new Dictionary<string, string>();
        var assets = Directory.EnumerateFileSystemEntries(Package, "*", SearchOption.AllDirectories)
            .Where(path => !Hidden(path) && !path.EndsWith(".gen.csproj") && !path.EndsWith(".gen.props"))
            .ToArray();
        foreach (var meta in assets.Where(path => path.EndsWith(".meta")))
            Assert.True(Path.Exists(meta[..^5]), $"{Relative(meta)} belongs to nothing");
        foreach (var asset in assets.Where(path => !path.EndsWith(".meta")))
        {
            Assert.True(File.Exists(asset + ".meta"), $"{Relative(asset)} has no .meta");
            var guid = Regex.Match(File.ReadAllText(asset + ".meta"), "^guid: ([0-9a-f]{32})\\r?$", RegexOptions.Multiline).Groups[1].Value;
            Assert.True(guid.Length == 32, $"{Relative(asset)}.meta has no GUID");
            Assert.True(guids.TryAdd(guid, asset), $"{Relative(asset)} has the GUID of {Relative(guids[guid])}");
        }
    }

    static bool Hidden(string path) =>
        Relative(path).Split('/').Any(part => part.EndsWith('~') || part.StartsWith('.'));

    static string Relative(string path) => Path.GetRelativePath(Package, path).Replace('\\', '/');

    static IEnumerable<string> Sources(string folder) =>
        Directory.EnumerateFiles(folder, "*.cs").Select(path => Path.GetFileName(path)!).Order(StringComparer.Ordinal);

    static string Text(string folder, string name) => File.ReadAllText(Path.Combine(folder, name)).ReplaceLineEndings("\n");
}
