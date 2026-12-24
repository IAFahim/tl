using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Tl.Gen.Unity;

var repository = Path.GetFullPath(args[0]);
var check = args.Length == 2 && args[1] == "--check";
var fixture = Path.Combine(repository, "com.tl.unity", "Tests", "Kinds");
using var definition = JsonDocument.Parse(File.ReadAllText(Path.Combine(fixture, "Tl.Unity.Kinds.asmdef")));
var name = definition.RootElement.GetProperty("name").GetString();
var parse = CSharpParseOptions.Default.WithPreprocessorSymbols("UNITY_INCLUDE_TESTS", "UNITY_EDITOR", "UNITY_7000_0_OR_NEWER");
var destination = Path.Combine(fixture, "Generated");
var game = Path.Combine(fixture, "Game");
var inputs = AssemblySources(fixture).Order(StringComparer.Ordinal)
    .Select(file => CSharpSyntaxTree.ParseText(File.ReadAllText(file), parse, file))
    .Append(CSharpSyntaxTree.ParseText("""
        namespace Unity.Collections
        {
            public sealed class ReadOnlyAttribute : System.Attribute { }
        }
        namespace Unity.Entities
        {
            public interface IComponentData { }
            public struct Entity { public int Index, Version; }
            public struct ComponentLookup<T> where T : unmanaged, IComponentData
            {
                public bool TryGetComponent(Entity entity, out T value) { value = default; return false; }
            }
        }
        """, parse));
var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
    .Select(path => MetadataReference.CreateFromFile(path));
var compilation = CSharpCompilation.Create(name, inputs, references,
    new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
var diagnostics = compilation.GetParseDiagnostics().Concat(compilation.GetDiagnostics()
    .Where(d => d.Location.SourceTree is { } tree && Path.GetDirectoryName(tree.FilePath) == game))
    .Where(d => d.Severity == DiagnosticSeverity.Error).Distinct().ToArray();
if (diagnostics.Length != 0)
{
    foreach (var diagnostic in diagnostics) Console.Error.WriteLine(diagnostic);
    return 1;
}
var result = CSharpGeneratorDriver.Create([new TlGenUnityGenerator().AsSourceGenerator()], parseOptions: parse)
    .RunGenerators(compilation).GetRunResult();
if (result.Diagnostics.Any(d => d.Severity >= DiagnosticSeverity.Warning))
{
    foreach (var diagnostic in result.Diagnostics) Console.Error.WriteLine(diagnostic);
    return 1;
}
foreach (var problem in GlobalNamespaceProblems())
{
    Console.Error.WriteLine(problem);
    return 1;
}
var generated = result.Results.Single().GeneratedSources
    .Where(source => source.HintName != "TlUnity.Registration.g.cs")
    .ToDictionary(
        source => source.HintName == "TlUnity.KindTypes.g.cs" ? "TlUnity.Kinds.g.cs" : source.HintName,
        source => source.SourceText.ToString().ReplaceLineEndings("\n"), StringComparer.Ordinal);
var ok = true;
foreach (var file in Directory.EnumerateFiles(Path.Combine(repository, "com.tl.unity"), "TlUnity.*.g.cs", SearchOption.AllDirectories))
{
    if (Path.GetDirectoryName(file) != destination)
    {
        Console.Error.WriteLine($"Unexpected fixture {Path.GetRelativePath(repository, file)}");
        return 1;
    }
    if (generated.ContainsKey(Path.GetFileName(file))) continue;
    if (!check) File.Delete(file);
    else
    {
        Console.Error.WriteLine($"{Path.GetRelativePath(repository, file)} is stale. Run bash eng/sync-unity-fixtures.sh.");
        ok = false;
    }
}

foreach (var (file, source) in generated.OrderBy(entry => entry.Key, StringComparer.Ordinal))
{
    var path = Path.Combine(destination, file);
    if (File.Exists(path) && File.ReadAllText(path).ReplaceLineEndings("\n") == source) continue;
    if (!check)
        File.WriteAllText(path, source);
    else
    {
        Console.Error.WriteLine($"{Path.GetRelativePath(repository, path)} is stale. Run bash eng/sync-unity-fixtures.sh.");
        ok = false;
    }
}

if (ok) Console.WriteLine($"{generated.Count} Unity generator fixtures {(check ? "match the generator" : "regenerated")}");
return ok ? 0 : 1;

IEnumerable<string> GlobalNamespaceProblems()
{
    var source = CSharpSyntaxTree.ParseText("""
        using System;
        using Tl;
        public struct Health : Unity.Entities.IComponentData { public int Value; }
        public struct HitClip { public int Amount; }
        public struct HitTrack { public float Scale; }
        [TlKind(FoldsPulses = true, Inline = 0)]
        public struct Damage
        {
            public static void Combine(ref int total, in int next) => total += next;
            public static void Apply(in int total, ref Health health) => health.Value -= total;
        }
        [TimelineSystemMember(typeof(Battle))]
        public struct Hit : ITrack<HitTrack, HitClip>
        {
            [Feeds(typeof(Damage))]
            public static int Feed(in Frame<HitTrack, HitClip> frame) => frame.Clip.Amount;
        }
        [TimelineSystem]
        public ref partial struct Battle { public Span<Health> Health; }
        [TlState] public partial struct Clock { public int Value; }
        [TlState] public partial struct Playing { public int Value; }
        [TlKind]
        public struct Wind
        {
            public static void Combine(ref int total, in int next) => total += next;
            public static void Apply(in int total, ref Clock clock, ref Playing playing) => clock.Value += playing.Value += total;
        }
        public struct WindClip { public int Turns; }
        public struct WindTrack : ITlTrack<WindClip>
        {
            [Feeds(typeof(Wind))]
            public static int Feed(in TlFrame<WindClip> frame) => frame.Clip.Turns;
        }
        public struct Stopwatch : Unity.Entities.IComponentData { public int Value; }
        [TlKind]
        public struct Count
        {
            public static void Combine(ref int total, in int next) => total += next;
            public static void Apply(in int total, ref Stopwatch watch) => watch.Value += total;
        }
        [TimelineSystemMember(typeof(Timer))]
        public struct Tock : ITrack<HitTrack, HitClip>
        {
            [Feeds(typeof(Count))]
            public static int Feed(in Frame<HitTrack, HitClip> frame) => frame.Clip.Amount;
        }
        [TimelineSystem]
        public ref partial struct Timer { public Span<Stopwatch> Clock; }
        """, parse, "Global.cs");
    var world = CSharpCompilation.Create("Global", [source, inputs.Last()], references, compilation.Options);
    foreach (var error in world.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error)) yield return error.ToString();
    var run = CSharpGeneratorDriver.Create([new TlGenUnityGenerator().AsSourceGenerator()], parseOptions: parse).RunGenerators(world).GetRunResult();
    var job = run.Results.Single().GeneratedSources.Single(s => s.HintName == "TlUnity.Battle.g.cs").SourceText.ToString();
    if (!job.Contains("global::Damage.Apply(")) yield return "A [TimelineSystem] outside a namespace gets a job that does not run its kinds.";
    foreach (var file in run.Results.Single().GeneratedSources)
        foreach (var type in file.SyntaxTree.GetRoot().DescendantNodes().OfType<StructDeclarationSyntax>())
            foreach (var twice in type.Members.OfType<FieldDeclarationSyntax>().SelectMany(f => f.Declaration.Variables).GroupBy(v => v.Identifier.Text).Where(g => g.Count() > 1))
                yield return $"{file.HintName}: {type.Identifier.Text} has two fields named {twice.Key}.";
    foreach (var system in new[] { "Timer", "TlAuto_Global" })
        if (!run.Results.Single().GeneratedSources.Any(s => s.HintName == "TlUnity." + system + ".g.cs" && s.SourceText.ToString().Contains("ClockColumnHandle"))) yield return system + " has no handle for its column Clock.";
    foreach (var id in new[] { "TLUNITY9108", "TLUNITY9111" })
        if (run.Diagnostics.Count(d => d.Id == id) != 1) yield return id + " is not reported once: " + string.Join(", ", run.Diagnostics);
}

IEnumerable<string> AssemblySources(string directory)
{
    foreach (var file in Directory.EnumerateFiles(directory, "*.cs"))
        yield return file;
    foreach (var child in Directory.EnumerateDirectories(directory))
    {
        if (child == destination || child.EndsWith('~') || Directory.EnumerateFiles(child, "*.asmdef").Any()) continue;
        foreach (var file in AssemblySources(child))
            yield return file;
    }
}
