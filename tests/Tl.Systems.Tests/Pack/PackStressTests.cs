using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Tl.Gen.CSharp;
using Tl.Gen.Tlb;
using Xunit;
using Xunit.Abstractions;

namespace Tl.Systems.Tests;

public sealed partial class PackStressTests(ITestOutputHelper output)
{
    static readonly bool ExpectPacked = true;

    sealed class Built
    {
        public Assembly Domain = null!;
        public BakeKinds Kinds = null!;
        public Func<PackScript, byte[][], PackTally, PackFault?> Run = null!;
        public readonly Dictionary<string, byte[]> Baked = new();
    }

    static readonly Lazy<Built> Game = new(Build);

    internal static byte[] Compile(string name, IEnumerable<MetadataReference> references, bool generate, params string[] more)
    {
        var parse = new CSharpParseOptions(LanguageVersion.Latest, preprocessorSymbols: ["NET", "NET8_0_OR_GREATER", "NET9_0_OR_GREATER", "NET10_0_OR_GREATER"]);
        var compilation = CSharpCompilation.Create(name, [CSharpSyntaxTree.ParseText(EmissionTests.ReadResource("Tl.Systems.Tests.Pack." + name + ".cs"), parse, name + ".cs"), .. more.Select(text => CSharpSyntaxTree.ParseText(text, parse))], references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true, optimizationLevel: OptimizationLevel.Release, nullableContextOptions: NullableContextOptions.Enable));
        if (generate)
        {
            var emitted = SystemGeneration.Emit(compilation, name);
            var problems = emitted.Diagnostics.Where(static d => d.Code != "TLGEN107").Select(static d => d.Code + ": " + d.Message).ToList();
            Assert.True(problems.Count == 0, string.Join("\n", problems));
            foreach (var artifact in emitted.Artifacts) compilation = compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText(artifact.Content, parse, artifact.RelativePath));
        }
        using var stream = new MemoryStream();
        var result = compilation.Emit(stream);
        Assert.True(result.Success, string.Join("\n", result.Diagnostics.Where(static d => d.Severity == DiagnosticSeverity.Error)));
        return stream.ToArray();
    }

    static Built Build()
    {
        _ = Assembly.Load("System.Runtime.Intrinsics");
        var references = EmissionTests.References().ToList();
        var domain = Compile("PackGame", references, true);
        Assert.True(domain.AsSpan().IndexOf("KindSimd"u8) >= 0, "the game has no vector loops");
        var host = Compile("PackStressHost", references.Append(MetadataReference.CreateFromImage(domain)).Append(MetadataReference.CreateFromFile(typeof(PackScript).Assembly.Location)), false);
        var context = new AssemblyLoadContext("PackGame");
        var loaded = context.LoadFromStream(new MemoryStream(domain));
        var run = context.LoadFromStream(new MemoryStream(host)).GetType("PackStressHost", true)!.GetMethod("Run")!;
        return new Built { Domain = loaded, Kinds = LibraryBake.Kinds([loaded]), Run = run.CreateDelegate<Func<PackScript, byte[][], PackTally, PackFault?>>() };
    }

    static byte[] Library(PackScript script, int variant)
    {
        var game = Game.Value;
        if (script.Own is { } own) return own.Bake(game.Domain, game.Kinds);
        var key = $"{script.Flavor} {script.Library} {variant} {string.Join(" ", script.Without)}";
        if (game.Baked.TryGetValue(key, out var bytes)) return bytes;
        if (game.Baked.Count > 200) game.Baked.Clear();
        return game.Baked[key] = PackLibrary.Make(script.Flavor, script.Library, variant, script.Without).Bake(game.Domain, game.Kinds);
    }

    static PackFault? Play(PackScript script, PackTally tally)
    {
        var first = Library(script, 0);
        return Game.Value.Run(script, [first, script.Acts.Any(static a => a.Op == PackOp.Reload && a.A == 1) ? Library(script, 1) : first], tally);
    }

    static void Same(PackScript script)
    {
        if (Play(script, new PackTally()) is { } fault) Assert.Fail(script.Print(fault, script.Own ?? PackLibrary.Make(script.Flavor, script.Library, 0, script.Without)));
    }

    static string? Check(string profile, int seed, PackTally tally, double shrink)
    {
        var script = PackScript.Make(profile, seed);
        if (Play(script, tally) is not { } fault) return null;
        var watch = Stopwatch.StartNew();
        var (small, last) = new PackShrinker(static s => Play(s, new PackTally()), shrink).Shrink(script, fault);
        return $"seed {seed} profile {profile} first failed at step {fault.Step} entity {fault.Entity} with {script.Acts.Count} acts on {script.Rows} entities: {fault.Where}, new {fault.New}, old {fault.Old}\nshrunk to {small.Acts.Count} acts in {watch.Elapsed.TotalSeconds:0.0} s\n" + small.Print(last, PackLibrary.Make(small.Flavor, small.Library, 0, small.Without));
    }

    static string Tier => Avx512BW.IsSupported ? "AVX-512" : Avx2.IsSupported ? "AVX2" : Sse2.IsSupported ? "Vector128" : RuntimeInformation.ProcessArchitecture + " scalar";

    [Theory]
    [InlineData("calm", 12)]
    [InlineData("churn", 10)]
    [InlineData("shots", 10)]
    [InlineData("chains", 10)]
    [InlineData("rated", 10)]
    [InlineData("rewinds", 10)]
    [InlineData("events", 8)]
    [InlineData("pulses", 12)]
    [InlineData("alone", 24)]
    [InlineData("again", 10)]
    [InlineData("returns", 8)]
    [InlineData("waits", 10)]
    [InlineData("everything", 12)]
    [InlineData("full", 4)]
    [InlineData("long", 2)]
    [InlineData("tight", 60)]
    [InlineData("gaps", 60)]
    [InlineData("wrap", 1)]
    public void ANewWorldMatchesTheReferenceWorldEveryStep(string profile, int seeds)
    {
        var tally = new PackTally();
        _ = Game.Value;
        var watch = Stopwatch.StartNew();
        for (var seed = 0; seed < seeds; seed++)
            if (Check(profile, seed, tally, 20) is { } report) Assert.Fail(report);
        output.WriteLine($"{profile} on {Tier}: {seeds} seeds in {watch.Elapsed.TotalSeconds:0.00} s, {tally}");
        if (ExpectPacked) Assert.True(tally.Packed > 0, "no entity was packed");
    }

    [Fact]
    public void EditingALooseSlotAfterPackingMatchesTheReferenceHistory() => Same(PackScript.Make("alone", 2000045));

    [Fact]
    public void WhatPacksDoesNotDependOnWhatTheStackHeld()
    {
        for (var seed = 0; seed < 12; seed++)
        {
            var script = PackScript.Make(seed % 2 == 0 ? "calm" : "churn", seed).With(steps: 6);
            PackTally clean = new(), dirty = new();
            Assert.Null(Play(script.With(soil: 0), clean));
            Assert.Null(Play(script.With(soil: 0x7F), dirty));
            Assert.Equal(clean.Shape, dirty.Shape);
        }
    }

    [Fact]
    public void ALongRunIsAskedForWithTheEnvironment()
    {
        var range = (Environment.GetEnvironmentVariable("TL_STRESS_SEEDS") ?? "").Split('-');
        var seconds = double.TryParse(Environment.GetEnvironmentVariable("TL_STRESS_SECONDS"), out var limit) ? limit : 0;
        if (range.Length != 2 && seconds == 0) return;
        var from = range.Length == 2 ? int.Parse(range[0]) : 1000;
        var to = range.Length == 2 ? int.Parse(range[1]) : int.MaxValue;
        if (seconds == 0) seconds = double.MaxValue;
        var only = Environment.GetEnvironmentVariable("TL_STRESS_PROFILE");
        var log = Environment.GetEnvironmentVariable("TL_STRESS_LOG");
        var shrink = double.TryParse(Environment.GetEnvironmentVariable("TL_STRESS_SHRINK"), out var patience) ? patience : 60;
        var faults = int.TryParse(Environment.GetEnvironmentVariable("TL_STRESS_FAULTS"), out var most) ? most : 5;
        var profiles = PackProfile.All.Where(p => only is null || only.Split(',').Contains(p.Name)).ToList();
        var tallies = profiles.ToDictionary(static p => p.Name, static _ => new PackTally());
        var reports = new List<string>();
        void Write(string line)
        {
            if (log != null) File.AppendAllText(log, line + "\n");
        }
        _ = Game.Value;
        var watch = Stopwatch.StartNew();
        var played = 0;
        for (var seed = from; seed <= to && reports.Count < faults && watch.Elapsed.TotalSeconds < seconds; seed++)
            foreach (var profile in profiles)
            {
                if (profile.Name == "wrap" && seed % 16 != 0 && only is null || reports.Count == faults || watch.Elapsed.TotalSeconds >= seconds) continue;
                var began = watch.Elapsed.TotalSeconds;
                Write($"{began:0.00} {profile.Name} {seed}");
                played++;
                if (Check(profile.Name, seed, tallies[profile.Name], shrink) is not { } report) continue;
                reports.Add($"after {began:0.0} s and {played} scripts, " + report);
                Write(reports[^1]);
            }
        foreach (var (name, tally) in tallies) output.WriteLine($"{name} on {Tier}: {tally}");
        output.WriteLine($"{played} scripts in {watch.Elapsed.TotalSeconds:0.0} s");
        Assert.True(reports.Count == 0, string.Join("\n\n", reports));
    }
}
