using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Tl.Gen.CSharp;

var output = Path.GetFullPath(args[0]);
Directory.CreateDirectory(output);
var parse = new CSharpParseOptions(LanguageVersion.Latest, preprocessorSymbols: ["NET", "NET8_0_OR_GREATER", "NET10_0_OR_GREATER"]);
var platform = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Append(typeof(Tl.KindStore).Assembly.Location).Distinct().Select(static path => (MetadataReference)MetadataReference.CreateFromFile(path)).ToList();
var units = new Dictionary<string, (string[] References, List<SyntaxTree> Trees, bool Nullable)>();
var skipped = new List<string>();
foreach (var game in args.Skip(1).Select(Path.GetFullPath)) Read(game);
var built = new Dictionary<string, MetadataReference>();
var failed = false;
foreach (var name in units.Keys) Build(name);
if (skipped.Count != 0) Console.WriteLine("note: only Unity compiles " + string.Join(", ", skipped));
if (built.Count == 0) Console.WriteLine("error: no file of the game compiles without Unity");
return failed || built.Count == 0 ? 1 : 0;

void Read(string game)
{
    var folders = new Dictionary<string, string>();
    foreach (var file in Files(game, "*.asmdef"))
    {
        using var json = JsonDocument.Parse(File.ReadAllText(file));
        var body = json.RootElement;
        string[] Texts(string key) => body.TryGetProperty(key, out var list) && list.ValueKind == JsonValueKind.Array ? list.EnumerateArray().Where(static v => v.ValueKind == JsonValueKind.String).Select(static v => v.GetString()!).ToArray() : [];
        var name = body.GetProperty("name").GetString()!;
        folders[Path.GetDirectoryName(file)!] = name;
        if (Texts("includePlatforms") is ["Editor"] || Texts("defineConstraints").Contains("UNITY_INCLUDE_TESTS") || Texts("optionalUnityReferences").Contains("TestAssemblies")) continue;
        var rsp = Path.Combine(Path.GetDirectoryName(file)!, "csc.rsp");
        units[name] = (Texts("references"), [], File.Exists(rsp) && File.ReadAllText(rsp).Contains("nullable:enable"));
    }
    foreach (var file in Files(game, "*.cs"))
    {
        var folder = Path.GetDirectoryName(file);
        while (folder != null && folder.Length >= game.Length && !folders.ContainsKey(folder)) folder = Path.GetDirectoryName(folder);
        var owner = folder != null && folders.TryGetValue(folder, out var found) ? found : Path.GetRelativePath(game, file).Split(Path.DirectorySeparatorChar).Contains("Editor") ? "" : "Assembly-CSharp";
        if (owner == "Assembly-CSharp" && !units.ContainsKey(owner)) units[owner] = (["*"], [], false);
        if (!units.TryGetValue(owner, out var unit)) continue;
        var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(file), parse, file);
        if (NeedsUnity(tree)) skipped.Add(Path.GetFileName(file));
        else unit.Trees.Add(tree);
    }
}

static IEnumerable<string> Files(string folder, string pattern)
    => Directory.GetFiles(folder, pattern, SearchOption.AllDirectories).Where(static f => !f.Contains("~" + Path.DirectorySeparatorChar)).Order(StringComparer.Ordinal);

static bool NeedsUnity(SyntaxTree tree) => tree.GetRoot().DescendantTokens().Any(static t =>
{
    if (!t.IsKind(SyntaxKind.IdentifierToken)) return false;
    if (t.Text != "Unity") return t.Text is "UnityEngine" or "UnityEditor";
    var before = t.GetPreviousToken();
    return before.IsKind(SyntaxKind.DotToken) ? before.GetPreviousToken().Text == "Tl" : t.GetNextToken().IsKind(SyntaxKind.DotToken);
});

void Build(string name)
{
    if (built.ContainsKey(name) || units[name].Trees.Count == 0) return;
    var (references, trees, nullable) = units[name];
    var needed = references.Contains("*") ? units.Keys.Where(k => k != name).ToArray() : references.Where(units.ContainsKey).ToArray();
    foreach (var other in needed) Build(other);
    var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true, optimizationLevel: OptimizationLevel.Release, nullableContextOptions: nullable ? NullableContextOptions.Enable : NullableContextOptions.Disable);
    var compilation = CSharpCompilation.Create(name, trees, platform.Concat(needed.Where(built.ContainsKey).Select(n => built[n])), options);
    var emitted = SystemGeneration.Emit(compilation, string.Concat(name.Select(static c => char.IsLetterOrDigit(c) ? c : '_')));
    compilation = compilation.AddSyntaxTrees(emitted.Artifacts.Select(a => CSharpSyntaxTree.ParseText(a.Content, parse, a.RelativePath)));
    var image = Path.Combine(output, name + ".dll");
    var result = compilation.Emit(image);
    if (result.Success)
    {
        built[name] = MetadataReference.CreateFromFile(image);
        return;
    }
    File.Delete(image);
    if (emitted.Artifacts.Count == 0)
    {
        skipped.Add(name);
        return;
    }
    failed = true;
    foreach (var fault in result.Diagnostics.Where(static d => d.Severity == DiagnosticSeverity.Error).Take(10)) Console.WriteLine($"error: {name} does not compile without Unity: {fault}");
}
