using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Tl.OnDemand.Tests;

public sealed class ProofTests
{
    const string Prelude = """
        using Tl; using System;
        namespace Game;
        [TlState] public partial struct Shine { public int Value; public int Peak; public float Soft; public byte Seen; public bool Up; public long Big; MORE }
        [TlState] public partial struct Armor { public int Value; public float Rate; }
        public struct GlowClip { public int Amount; public float Soft; }
        public static class Settings { public static int Difficulty = 2; public static readonly int Fixed = 2; public static readonly int[] Table = [1, 2, 4, 8, 16, 32, 64, 128, 256, 512, 1024, 2048, 4096, 1, 2, 3, 4]; public static int Next() => Difficulty++; }

        """;

    const string Lines = "Line(duration, random.Next(2) == 0, null, Enumerable.Range(0, 1 + duration / 8).Select(n => (Start: Math.Min(duration - 1, n * 8 + random.Next(3)), End: Math.Min(duration, n * 8 + 3 + random.Next(5)), Clip: new GlowClip { Amount = random.Next(-1, 9), Soft = random.Next(5) * 0.25f })).ToArray())";

    static readonly CSharpParseOptions Options = new(LanguageVersion.Latest);
    static readonly List<MetadataReference> References = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
        .Where(static path => Path.GetFileName(path) is not ("Tl.OnDemand.Tests.dll" or "Tl.Gen.CSharp.dll")).Select(static path => (MetadataReference)MetadataReference.CreateFromFile(path)).ToList();
    static readonly string Rig = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ProofRig.txt"));

    sealed class Alone : AssemblyLoadContext;

    static IIncrementalGenerator Load(string key)
    {
        var assembly = new Alone().LoadFromAssemblyPath(typeof(ProofTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == key).Value!);
        return (IIncrementalGenerator)Activator.CreateInstance(assembly.GetTypes().Single(static t => t.Name is "OnDemandGenerator" or "TimelineIncrementalGenerator"))!;
    }

    static readonly IIncrementalGenerator Today = Load("TodayGenerator"), OnDemand = Load("OnDemandGenerator");

    static (Compilation Output, List<Diagnostic> Said) Build(string source, string name, params MetadataReference[] more)
    {
        var compilation = CSharpCompilation.Create(name, [CSharpSyntaxTree.ParseText(source, Options)], References.Concat(more), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true, optimizationLevel: OptimizationLevel.Release));
        CSharpGeneratorDriver.Create([Today.AsSourceGenerator(), OnDemand.AsSourceGenerator()], parseOptions: Options).RunGeneratorsAndUpdateCompilation(compilation, out var output, out var said);
        return (output, said.Where(static d => d.Severity == DiagnosticSeverity.Error || d.Id.StartsWith("CS", StringComparison.Ordinal)).ToList());
    }

    static string Judge(string name, string body)
    {
        var rules = Regex.Match(body, "^LIB (.*)$", RegexOptions.Multiline);
        var assembly = "Game_" + Regex.Replace(name, @"\W", "_");
        MetadataReference[] library = [];
        if (rules.Success)
        {
            using var image = new MemoryStream();
            var (built, refused) = Build(rules.Groups[1].Value, assembly + "_Rules");
            if (refused.Count != 0 || !built.Emit(image).Success) return "the library does not compile: " + refused.FirstOrDefault();
            body = body.Replace(rules.Value, "");
            library = [MetadataReference.CreateFromImage(image.ToArray())];
            var loaded = Assembly.Load(image.ToArray());
            AppDomain.CurrentDomain.AssemblyResolve += (_, asked) => new AssemblyName(asked.Name).Name == assembly + "_Rules" ? loaded : null;
        }
        var more = Regex.Match(body, "^MORE (.*)$", RegexOptions.Multiline);
        if (more.Success) body = body.Replace(more.Value, "");
        var bare = body.Contains("NOPRELUDE", StringComparison.Ordinal);
        if (!body.Contains("struct GlowTrack", StringComparison.Ordinal)) body += "\npublic struct GlowTrack : ITlTrack<GlowClip> { [Feeds(typeof(Glow))] public static int On(in TlFrame<GlowClip> frame) => frame.Clip.Amount; }\n";
        if (!body.Contains("[OnDemand]", StringComparison.Ordinal)) body += body.Contains("Armor ", StringComparison.Ordinal) ? "\n[OnDemand] public partial struct View { public Shine Shine; public Armor Armor; }\n" : "\n[OnDemand] public partial struct View { public Shine Shine; }\n";
        var source = bare ? body.Replace("NOPRELUDE", "") : Prelude.Replace("MORE", more.Groups[1].Value) + body;
        var close = body.Contains("//OPEN", StringComparison.Ordinal) ? "\n}" : "";
        var (first, said) = Build(source + close, assembly, library);
        if (said.Count != 0) return "refused: " + said[0].Id + " " + said[0].GetMessage();
        if (first.GetDiagnostics().FirstOrDefault(static d => d.Severity == DiagnosticSeverity.Error) is { } broken) return "does not compile: " + broken;
        if (body.Contains("NORUN", StringComparison.Ordinal)) return "same as today";
        var all = string.Join("\n", first.SyntaxTrees.Skip(1).Select(static t => t.ToString()));
        var fields = Regex.Matches(source[source.IndexOf("[OnDemand]", StringComparison.Ordinal)..], @"public (?:readonly )?(\w+) (\w+);").Select(static m => (Type: m.Groups[1].Value, Name: m.Groups[2].Value)).ToList();
        string Column(string type) => Regex.Match(all, @"Span<global::[\w.]*\b" + type + @"> (\w+);").Groups[1].Value;
        string Fill(string type) => string.Join(" ", Regex.Matches(Regex.Match(source, "partial struct " + type + @"\s*\{([^}]*)").Groups[1].Value, @"public (\w+) (\w+);").Select(static m => m.Groups[1].Value switch
        {
            "bool" => $"w.{m.Groups[2].Value} = random.Next(2) == 0;",
            "float" => $"w.{m.Groups[2].Value} = random.Next(4) * 0.5f;",
            "int" or "byte" or "long" or "short" => $"w.{m.Groups[2].Value} = ({m.Groups[1].Value})random.Next(1, 7);",
            _ => "",
        }));
        var rig = Rig.Replace("[typeof(View).Assembly]", "[typeof(View).Assembly, typeof(Rig).Assembly]").Replace("AUTO", Regex.Match(all, @"struct (TlAuto_\w+)").Groups[1].Value + " { " + string.Join(", ", fields.Where(f => Column(f.Type) != "").Select(f => $"{Column(f.Type)} = a{f.Name}")) + " }")
            .Replace("ARRAYS", string.Join(" ", fields.Select(static f => $"var a{f.Name} = new {f.Type}[1];")))
            .Replace("WRITES", string.Join(" ", fields.Select(f => $"{{ {f.Type} w = default; {Fill(f.Type)} a{f.Name}[0] = w; table.Write(0, w); log += $\"t{{tick}} write {{Show(w)}}\\n\"; }}")))
            .Replace("TODAY", string.Join(", ", fields.Select(static f => $"{f.Name} = a{f.Name}[0]"))).Replace("HERE", string.Join(", ", fields.Select(static f => $"{f.Name} = table.Read<{f.Type}>(0)")))
            .Replace("MAKE", Regex.Match(body, "//MAKE (.*)") is { Success: true } made ? made.Groups[1].Value : Lines);
        var second = first.AddSyntaxTrees(CSharpSyntaxTree.ParseText($"using System; using System.Linq; using Tl;{(library.Length == 0 ? "" : " using Rules;")}\nnamespace Game;\n{rig}", Options));
        using var bytes = new MemoryStream();
        var emitted = second.Emit(bytes);
        if (!emitted.Success) return "the rig does not compile: " + emitted.Diagnostics.First(static d => d.Severity == DiagnosticSeverity.Error);
        var go = Assembly.Load(bytes.ToArray()).GetTypes().Single(static t => t.Name == "Rig").GetMethod("Go")!.CreateDelegate<Func<int, string?>>();
        for (var seed = 0; seed < 25; seed++)
            try
            {
                if (go(seed) is { } wrong) return $"differs from today at seed {seed}\n{wrong}";
            }
            catch (InvalidOperationException e) when (e.Message.Contains("was not compiled with", StringComparison.Ordinal))
            {
                return "refused at load: " + e.Message;
            }
        return "same as today";
    }

    [Fact]
    public void EveryAcceptedKindMatchesTodayAndTheRestAreRefused()
    {
        var wrong = new ConcurrentBag<string>();
        var cases = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ProofCases.txt")).Replace("\r\n", "\n").Split("### ", StringSplitOptions.RemoveEmptyEntries);
        Assert.InRange(cases.Length, 100, 1000);
        Parallel.ForEach(cases, item =>
        {
            var title = item[..item.IndexOf('\n')].Split(" | ");
            string judged;
            try { judged = Judge(title[0], item[item.IndexOf('\n')..].TrimEnd() + "\n"); }
            catch (Exception e) { judged = e.ToString(); }
            if (title[1] == "same as today" ? judged != title[1] : !Regex.IsMatch(judged, "^refused(: TLGEN20| at load: )") || !judged.Contains(title[1]["refused: ".Length..], StringComparison.Ordinal))
                wrong.Add($"{title[0]}: expected {title[1]}\n    {judged.Replace("\n", "\n    ")}");
        });
        Assert.True(wrong.IsEmpty, string.Join("\n", wrong.Order(StringComparer.Ordinal)));
    }

    [Fact]
    public void AProjectReferenceInAnEditorWorksLikeABuiltAssembly()
    {
        CSharpCompilation Make(string name, IEnumerable<string> texts, params MetadataReference[] more)
            => CSharpCompilation.Create(name, texts.Select((text, i) => CSharpSyntaxTree.ParseText(text, Options, name + i + ".cs")), References.Where(r => !r.Display!.EndsWith("Tl.Pack.Stats.dll", StringComparison.Ordinal)).Concat(more), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
        string Report(string game, CSharpCompilation library, bool built)
        {
            using var image = new MemoryStream();
            Assert.True(library.Emit(image).Success);
            var compilation = Make("Game", [game], built ? MetadataReference.CreateFromImage(image.ToArray()) : library.ToMetadataReference());
            CSharpGeneratorDriver.Create([OnDemand.AsSourceGenerator()], parseOptions: Options).RunGeneratorsAndUpdateCompilation(compilation, out var output, out var said);
            return string.Join("\n", said.Select(static d => d.ToString())) + string.Join("\n", output.SyntaxTrees.Skip(1).Select(static t => t.ToString()));
        }
        var root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "tl.slnx"))) root = Path.GetDirectoryName(root)!;
        var pack = Make("Tl.Pack.Stats", Directory.GetFiles(Path.Combine(root, "demos", "shared", "Stats", "Tl.Pack.Stats"), "*.cs").Select(File.ReadAllText).Append("global using System;"));
        const string view = "using Tl; [OnDemand] public partial struct View { public Tl.Pack.Stats.Health Health; }";
        Assert.Contains("StatsDamage", Report(view, pack, true));
        Assert.Equal(Report(view, pack, true), Report(view, pack, false));
        var rules = Make("Rules", ["public static class Rules { public static int Twice(int n) => n * 2; }"]);
        var game = Prelude.Replace("MORE", "") + "[TlKind] public struct Glow { public static void Combine(ref int total, in int next) => total += next; public static void Apply(in int total, ref Shine shine) => shine.Value += Rules.Twice(total); }\npublic struct GlowTrack : ITlTrack<GlowClip> { [Feeds(typeof(Glow))] public static int On(in TlFrame<GlowClip> frame) => frame.Clip.Amount; }\n[OnDemand] public partial struct View { public Shine Shine; }";
        Assert.Contains("it calls 'Rules.Twice', which can't be checked from here", Report(game, rules, true));
        Assert.Equal(Report(game, rules, true), Report(game, rules, false));
    }
}
