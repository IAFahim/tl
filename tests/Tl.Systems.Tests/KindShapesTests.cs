using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Tl.Gen.CSharp;
using Tl.Gen.CSharp.Analysis;
using Tl.Gen.CSharp.Model;
using Xunit;

namespace Tl.Systems.Tests;

public sealed class KindShapesTests
{
    const string Head = """
        using System;
        using System.Runtime.InteropServices;
        using Tl;
        using Tl.Mathematics;
        namespace Unity.Mathematics
        {
        public struct int2 { public int x, y; public static int2 operator +(int2 a, int2 b) => new int2 { x = a.x + b.x, y = a.y + b.y }; public static int2 operator |(int2 a, int2 b) => new int2 { x = a.x | b.x, y = a.y | b.y }; }
        public static class math { public static int2 max(int2 a, int2 b) => new int2 { x = Math.Max(a.x, b.x), y = Math.Max(a.y, b.y) }; }
        }
        namespace T
        {
        using Unity.Mathematics;
        public enum Rank { Low, High }
        public struct M { public float X; }
        public struct Cl { public float V; public int N; public Tag G; }
        public struct Tag { public int N; public override int GetHashCode() => N; }
        public struct Tr : IBlend<Cl> { public float Scale; public void Blend(in Cl a, in Cl b, float t, out Cl r) { r = a; r.V = a.V + (b.V - a.V) * t; } }
        [TimelineSystem] public ref partial struct S { public Span<M> M; }
        public struct Pair { public int A; public short B; }
        public struct Picked { public float V; public int P; }
        public struct Deep { public Pair In; public float F; }
        public struct Hidden { int _x; public Hidden(int x) => _x = x; }
        public struct Ranked { public int V; public Rank P; }
        public struct Long { public int V; public long P; }
        public struct Vec { public int A; public static Vec operator +(Vec a, Vec b) => new Vec { A = a.A - b.A }; }
        [StructLayout(LayoutKind.Explicit)] public struct Union { [FieldOffset(0)] public int A; [FieldOffset(2)] public int B; }

        """;

    static CSharpCompilation Compile(string body, bool check = false)
        => CSharpCompilation.Create("Shapes", [CSharpSyntaxTree.ParseText(Head + body + "\n}\n", new CSharpParseOptions(LanguageVersion.Latest), "Shapes.cs")], EmissionTests.References(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true, checkOverflow: check, nullableContextOptions: NullableContextOptions.Enable));

    static IReadOnlyList<KindDecl> Kinds(CSharpCompilation compilation)
    {
        Assert.Empty(compilation.GetDiagnostics().Where(static d => d.Severity == DiagnosticSeverity.Error && d.Id is not ("CS0751" or "CS0246" or "CS0234" or "CS0117" or "CS0103")));
        IncrementalParityTests.AssertParity(compilation);
        var read = SystemReader.AssignModels(SystemReader.Order(SystemReader.CollectModels(compilation), compilation, default), compilation.AssemblyName!);
        Assert.DoesNotContain(read.Diagnostics, static d => d.Severity == DiagnosticSeverity.Error || d.Code == "TLGEN115");
        return read.Assignments.SelectMany(static a => a.Kinds).ToList();
    }

    static string Shape(KindDecl k)
        => !k.Inferred ? "" : (k.Monoid == 5 && k.LaneFields[0].Path.Length == 0 ? "Last" : SystemReader.MonoidName(k.Monoid)) + (k.Ordered ? " ordered" : "") + (k.Precombined ? " table" : k.PrecombinedPulses ? " pulses" : "");

    static string Combine(string type, string body, bool check = false, string attribute = "")
        => Shape(Assert.Single(Kinds(Compile($$"""
            [TimelineKind{{attribute}}] public struct K { public static void Combine(ref {{type}} total, in {{type}} next) {{body}} public static void Apply(in {{type}} total, ref M m) => m.X = 1; }
            public struct C : ITrack<Tr, Cl> { [Feeds(typeof(K))] public static {{type}} E(in Frame<Tr, Cl> f) => default; }
            """, check))));

    [Theory]
    [InlineData("int", "=> total += next;", "Sum table")]
    [InlineData("byte", "=> total += next;", "Sum table")]
    [InlineData("int", "{ total = total + next; }", "Sum table")]
    [InlineData("int", "{ { total = next + total; } }", "Sum table")]
    [InlineData("float", "=> total += next;", "Sum ordered table")]
    [InlineData("float3", "=> total += next;", "Sum ordered table")]
    [InlineData("float3", "=> total = total + next;", "Sum ordered table")]
    [InlineData("float3", "{ total.x += next.x; total.z += next.z; total.y += next.y; }", "Sum ordered table")]
    [InlineData("int2", "=> total += next;", "Sum table")]
    [InlineData("Pair", "{ total.A += next.A; total.B += next.B; }", "Sum table")]
    [InlineData("Deep", "{ total.In.A += next.In.A; total.In.B += next.In.B; total.F += next.F; }", "Sum ordered table")]
    [InlineData("bool", "=> total |= next;", "Or table")]
    [InlineData("bool", "=> total = total || next;", "Or table")]
    [InlineData("ulong", "=> total = total | next;", "Or table")]
    [InlineData("int2", "=> total |= next;", "Or table")]
    [InlineData("int", "=> total = Math.Max(total, next);", "Max table")]
    [InlineData("int", "=> total = Math.Min(next, total);", "Min table")]
    [InlineData("int2", "=> total = math.max(total, next);", "Max table")]
    [InlineData("int", "{ if (next > total) total = next; }", "Max table")]
    [InlineData("int", "{ if (next >= total) { total = next; } }", "Max table")]
    [InlineData("short", "{ if (total < next) total = next; }", "Max table")]
    [InlineData("int", "{ if (next < total) total = next; }", "Min table")]
    [InlineData("int", "{ if (total >= next) total = next; }", "Min table")]
    [InlineData("int", "=> total = next > total ? next : total;", "Max table")]
    [InlineData("int", "=> total = total > next ? total : next;", "Max table")]
    [InlineData("int", "=> total = total < next ? total : next;", "Min table")]
    [InlineData("Pair", "{ if (next.A > total.A) total.A = next.A; if (next.B > total.B) total.B = next.B; }", "Max table")]
    [InlineData("Picked", "{ if (next.P >= total.P) total = next; }", "Pick table")]
    [InlineData("Picked", "{ if (total.P <= next.P) total = next; }", "Pick table")]
    [InlineData("Picked", "=> total = total.P > next.P ? total : next;", "Pick table")]
    [InlineData("Picked", "{ if (next.P > total.P) total = next; }", "Custom table")]
    [InlineData("Picked", "{ if (next.P <= total.P) total = next; }", "Custom table")]
    [InlineData("Long", "{ if (next.P >= total.P) total = next; }", "Custom table")]
    [InlineData("Deep", "{ if (next.In.A >= total.In.A) total = next; }", "Custom table")]
    [InlineData("int", "=> total = next;", "Last table")]
    [InlineData("bool", "=> total = next;", "Last table")]
    [InlineData("float3", "=> total = next;", "Last table")]
    [InlineData("Picked", "{ total.V = next.V; total.P = next.P; }", "Last table")]
    [InlineData("Hidden", "=> total = next;", "Custom table")]
    [InlineData("Int128", "=> total = next;", "Custom table")]
    public void AKnownCombineIsRecognisedFromItsBody(string type, string body, string shape) => Assert.Equal(shape, Combine(type, body));

    [Theory]
    [InlineData("int", "=> total -= next;")]
    [InlineData("int", "=> total *= next;")]
    [InlineData("int", "=> total += -next;")]
    [InlineData("int", "=> total += next + 1;")]
    [InlineData("int", "=> total += 2 * next;")]
    [InlineData("int", "=> total += total;")]
    [InlineData("int", "=> total = total - next;")]
    [InlineData("int", "=> total ^= next;")]
    [InlineData("int", "{ }")]
    [InlineData("int", "{ return; }")]
    [InlineData("int", "{ total += next; total += next; }")]
    [InlineData("int", "{ if (total != 0) total = next; }")]
    [InlineData("int", "{ if (next > 0) total = next; }")]
    [InlineData("int", "{ if (next != total) total = next; }")]
    [InlineData("int", "{ if (next > total) total = next; else total = 0; }")]
    [InlineData("int", "{ if (next > total) total += next; }")]
    [InlineData("int", "=> total = Math.Max(total, 5);")]
    [InlineData("int", "=> total = checked(total + next);")]
    [InlineData("int", "{ checked { total += next; } }")]
    [InlineData("bool", "=> total &= next;")]
    [InlineData("float", "{ if (next > total) total = next; }")]
    [InlineData("float", "=> total = Math.Max(total, next);")]
    [InlineData("float", "=> total = (int)total + next;")]
    [InlineData("byte", "=> total = (byte)(total + next);")]
    [InlineData("double", "=> total = total + (float)next;")]
    [InlineData("Pair", "{ total.A += next.A; }")]
    [InlineData("Pair", "{ total.A += next.A; total.A += next.B; }")]
    [InlineData("Pair", "{ total.A += next.A; total.B = next.B; }")]
    [InlineData("Pair", "{ total.A += next.A; total.B += next.B; total.A += next.A; }")]
    [InlineData("Picked", "{ if (next.P >= total.P) total.V = next.V; }")]
    [InlineData("Picked", "{ if (next.V >= total.V) total = next; }")]
    [InlineData("Picked", "{ if (next.P >= total.P) total = next; total.V = next.V; }")]
    [InlineData("Ranked", "{ if (next.P >= total.P) total = next; }")]
    [InlineData("Vec", "=> total += next;")]
    [InlineData("Union", "{ total.A += next.A; total.B += next.B; }")]
    [InlineData("Int128", "=> total += next;")]
    [InlineData("decimal", "=> total += next;")]
    [InlineData("int?", "=> total = next;")]
    public void AnyOtherCombineKeepsItsPath(string type, string body) => Assert.Equal("", Combine(type, body));

    [Fact]
    public void OverflowChecksAndADeclaredAnswerSwitchRecognitionOff()
    {
        Assert.Equal("", Combine("int", "=> total += next;", check: true));
        Assert.Equal("Last table", Combine("int", "=> total = next;", check: true));
        Assert.Equal("", Combine("int", "=> total += next;", attribute: "(Associative = false)"));
        Assert.Equal("", Combine("int", "=> total += next;", attribute: "(Combine = KindCombine.Custom)"));
        Assert.Equal("Custom table", Combine("int", "=> total += next;", attribute: "(Group = \"G\")"));
        Assert.Equal("Custom ordered table", Combine("float", "=> total += next;", attribute: "(Group = \"G\")"));
    }

    static string Feeder(string method, string more = "", string apply = "=> m.X = total;", string track = "Tr")
        => Shape(Assert.Single(Kinds(Compile($$"""
            [TimelineKind] public struct K { public static void Combine(ref float total, in float next) => total = next; public static void Apply(in float total, ref M m) {{apply}} }
            {{more}}
            public struct C : ITrack<{{track}}, Cl> { {{(method.Contains("[Feeds") ? method : "[Feeds(typeof(K))] public static float E(in Frame<" + track + ", Cl> f) " + method)}} }
            """))));

    [Theory]
    [InlineData("=> f.Clip.V * f.Direction * f.Track.Scale;", "")]
    [InlineData("=> f.ClipLength + f.Tick + f.WithinClip;", "")]
    [InlineData("{ var p = f.Clip.V; var s = 0f; for (var i = 0; i < 4; i++) s += p * i; while (s > 9) s--; return s; }", "")]
    [InlineData("=> H.Twice(f.Clip.V);", "public static class H { const float Two = 2; static readonly float One = 1; public static float Twice(float v) => MathF.Sin(v) * Two * One; }")]
    [InlineData("=> f.Clip.N switch { 1 => 2f, > 4 => 3f, _ => f.Clip.V };", "")]
    [InlineData("{ switch (f.Clip.N) { case 1: return 2f; default: return MathF.Sqrt(f.Clip.V); } }", "")]
    [InlineData("=> f.Clip.N > 0 && f.WithinClip % f.Clip.N == 0 ? 1f : 0f;", "")]
    [InlineData("=> H.Even(f.Clip.N) ? 1f : 0f;", "public static class H { public static bool Even(int n) => n == 0 || Odd(n - 1); static bool Odd(int n) => n != 0 && Even(n - 1); }")]
    [InlineData("=> new Q(f.Clip.V).Twice + new Q { A = 1 }.A;", "public struct Q { public float A; public float B { get; set; } public float Twice => A + B; public Q(float a) { A = a; B = a; } }")]
    [InlineData("=> new R(f.Clip.V, 1).A;", "public readonly record struct R(float A, int B);")]
    [InlineData("{ float Local(float v) => v + 1; return Local(f.Clip.V); }", "")]
    [InlineData("=> TlCurve.Constant(f.Clip.V).Evaluate(f.Clip.V) + new float3(1f).x + (new float3(2f) - new float3(f.Clip.V)).y;", "")]
    [InlineData("{ H.Split(f.Clip.V, out var a, out var b); return a - b; }", "public static class H { public static void Split(float v, out float a, out float b) { a = v; b = v * 2; } }")]
    [InlineData("public static void Fold(in Frame<Tr, Cl> f, out float v) => v = f.Clip.V; [Feeds(typeof(K))] public static float W(in float v) => v;", "")]
    [InlineData("=> f.Clip.V;", "public struct Tr2 : IBlend<Cl> { public void Blend(in Cl a, in Cl b, float t, out Cl r) => r = t < 0.5f ? a : b; }", "Tr2")]
    public void AFeederThatOnlyReadsItsClipGoesOnTheTables(string method, string more, string track = "Tr") => Assert.Equal("Last table", Feeder(method, more, track: track));

    const string Clock = "public static class H { public static float Now; public static readonly float[] Table = { 1f }; public static readonly float One = 1; public static float Read() => Now; public static float Bump() => Now++; [System.Runtime.InteropServices.DllImport(\"x\")] public static extern float Native(); }";

    const string Source = "public interface ISrc { float Get() => 1f; } public struct Src : ISrc { public float A; public float Get() => A * H.Scale; public float Read() => H.Call(this); } public static class H { public static float Scale; public static float Call<T>(T s) where T : struct, ISrc => s.Get(); public static float Of(ISrc s) => s.Get(); }";

    [Theory]
    [InlineData("=> H.Now;", Clock)]
    [InlineData("=> H.Read() * f.Clip.V;", Clock)]
    [InlineData("=> H.Bump();", Clock)]
    [InlineData("=> H.Table[0];", Clock)]
    [InlineData("=> H.Native();", Clock)]
    [InlineData("{ H.Now = f.Clip.V; return f.Clip.V; }", Clock)]
    [InlineData("=> Environment.TickCount;", "")]
    [InlineData("=> (float)DateTime.Now.TimeOfDay.TotalSeconds;", "")]
    [InlineData("=> (float)Random.Shared.NextDouble();", "")]
    [InlineData("=> f.Clip.G.GetHashCode() + HashCode.Combine(f.Clip.N);", "")]
    [InlineData("=> f.Clip.V > 0 ? f.Clip.V : throw new InvalidOperationException();", "")]
    [InlineData("{ foreach (var x in new[] { 1f, 2f }) return x; return 0; }", "")]
    [InlineData("{ Func<float, float> g = v => v; return g(f.Clip.V); }", "")]
    [InlineData("=> new Q(1).A;", "public struct Q { static int _n; public float A; public int B = _n++; public Q(float a) { A = a; } }")]
    [InlineData("=> new Q().A;", "public struct Q { static float _n; public float A; public Q() { A = _n; } }")]
    [InlineData("=> new Q { A = 1 }.B;", "public struct Q { static float _n; public float A; public float B => A + _n; }")]
    [InlineData("=> (Q)f.Clip.V;", "public struct Q { static float _n; public float A; public static implicit operator Q(float v) => new Q { A = v }; public static implicit operator float(Q q) => q.A + _n; }")]
    [InlineData("=> f.Has(FrameFlags.Synthetic) ? 0f : f.Clip.V;", "")]
    [InlineData("=> H.Of(f);", "public static class H { public static float Of(in Frame<Tr, Cl> f) => f.Clip.V; }")]
    [InlineData("[Feeds(typeof(K))] public static float W(in Frame<Tr, Cl> f, in M m) => m.X;", "")]
    [InlineData("static float _n; public static void Fold(in Frame<Tr, Cl> f, out float v) => v = _n; [Feeds(typeof(K))] public static float W(in float v) => v;", "")]
    [InlineData("=> f.Clip.V;", "public struct Tr2 : IBlend<Cl> { static int _n; public void Blend(in Cl a, in Cl b, float t, out Cl r) => r = _n++ == 0 ? a : b; }", "Tr2")]
    [InlineData("=> Generated.Value(f.Clip.V);", "")]
    [InlineData("=> H.Call(new Src { A = f.Clip.V });", Source)]
    [InlineData("=> new Src { A = f.Clip.V }.Read();", Source)]
    [InlineData("=> H.Of(new Src { A = f.Clip.V });", Source)]
    public void AFeederThatCouldSeeAnythingElseKeepsItsPath(string method, string more, string track = "Tr") => Assert.Equal("Custom", Feeder(method, more, track: track));

    [Fact]
    public void AnApplyThatTouchesSharedStateKeepsItsOrder()
    {
        Assert.Equal("", Feeder("=> f.Clip.V;", "public static class H { public static float Sum; }", "{ H.Sum += total; m.X = H.Sum; }"));
        Assert.Equal("", Feeder("=> f.Clip.V;", "", "{ GC.Collect(); m.X = total; }"));
    }

    [Theory]
    [InlineData("=> m.X = total;", "", false)]
    [InlineData("=> m.X = BitConverter.SingleToInt32Bits(total) + (float.IsNaN(total) ? 1 : 0);", "", false)]
    [InlineData("=> m.X = total;", "public static void Idle(ref M m) => m.X = 0;", false)]
    [InlineData("=> m.X = H.Read();", "", true)]
    [InlineData("=> m.X = total;", "public static void Idle(ref M m) => m.X = H.Read();", true)]
    public void AKindWhoseCallsCouldSeeEachOtherRunsThemInTurn(string apply, string idle, bool turns)
        => Assert.Equal(turns, Assert.Single(Kinds(Compile($$"""
            [TimelineKind(Combine = KindCombine.Sum)] public struct K { public static void Combine(ref float total, in float next) => total += next; public static void Apply(in float total, ref M m) {{apply}} {{idle}} }
            public static class H { static int _n; public static int Read() => _n++; }
            public struct C : ITrack<Tr, Cl> { [Feeds(typeof(K))] public static float E(in Frame<Tr, Cl> f) => f.Clip.V; }
            """))).InTurn);

    [Fact]
    public void AValueThatMayBeNullAndASetWithPrivateFieldsStillCompile()
    {
        var source = Compile("""
            [TimelineSystem] public ref partial struct P { public Span<Purse> Purses; }
            public struct Purse { public int A; int _b; public static Purse Of(int n) => new Purse { A = n, _b = n * 2 }; }
            [TimelineKind] public struct K { public static void Combine(ref int? total, in int? next) => total = next; public static void Apply(in int? total, ref M m) => m.X = total ?? 3; }
            [TimelineSystemMember(typeof(S))] public struct C : ITrack<Tr, Cl> { [Feeds(typeof(K))] public static int? E(in Frame<Tr, Cl> f) => f.Clip.N; }
            [TimelineSystemMember(typeof(P))] public struct D : ITrack<Tr, Cl> { [Feeds(typeof(Set<Purse>))] public static Purse P(in Frame<Tr, Cl> f) => Purse.Of(f.Clip.N); }
            """);
        var made = SystemGeneration.Emit(source, "Shapes");
        Assert.Empty(made.Diagnostics);
        Assert.Equal(["", "Custom table"], Kinds(source).Select(Shape).Order());
        var parse = new CSharpParseOptions(LanguageVersion.Latest);
        Assert.Empty(source.AddSyntaxTrees(made.Artifacts.Select(a => CSharpSyntaxTree.ParseText(a.Content, parse, a.RelativePath))).GetDiagnostics().Where(static d => d.Severity == DiagnosticSeverity.Error));
    }

    [Fact]
    public void DeclaredKindsKeepTheirTenPlaces()
    {
        string Kind(int n, string attribute) => $"[TimelineKind({attribute}Order = {n})] public struct K{n} {{ public static void Combine(ref int t, in int x) => t += x; public static void Apply(in int t, ref M m) => m.X = t; }}\n";
        var feeders = string.Concat(Enumerable.Range(0, 14).Select(static n => $"[Feeds(typeof(K{n}))] public static int E{n}(in Frame<Tr, Cl> f) => {n};\n"));
        var kinds = Kinds(Compile(string.Concat(Enumerable.Range(0, 14).Select(n => Kind(n, n >= 10 ? "Combine = KindCombine.Sum, " : ""))) + "public struct C : ITrack<Tr, Cl> {" + feeders + "}"));
        Assert.Equal("111111....1111", string.Concat(kinds.Select(static k => k.Precombined ? '1' : '.')));
    }

    static CSharpCompilation Sources(string name, params string[] files)
        => CSharpCompilation.Create(name, files.Select(file => CSharpSyntaxTree.ParseText(File.ReadAllText(Path.Combine(RunnerSnapshotTests.RepoRoot(), file)), new CSharpParseOptions(LanguageVersion.Latest), file)), EmissionTests.References(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true, nullableContextOptions: NullableContextOptions.Enable));

    [Theory]
    [InlineData("packs/Motion/Tl.Pack.Motion/Motion.cs", "MotionPosition Pick table, MotionScale Last table, MotionTint Last table, MotionYaw Last table, MotionStep Sum ordered table")]
    [InlineData("tests/Fixtures/Force/Force.cs", "ForceKind Sum ordered table")]
    [InlineData("demos/shared/Stats/Tl.Pack.Stats/Stats.cs", "StatsAttackBonus pulses, StatsDamage Sum table")]
    [InlineData("tests/Fixtures/Influence/Influence.cs", "InfluenceAura Sum table, InfluenceMark pulses")]
    [InlineData("demos/shared/Inventory/Tl.Pack.Inventory/Inventory.cs", "InventoryItems")]
    [InlineData("demos/film/Film.cs", "Flash pulses, MoveSweep Last table, ScenePhase Last table, ShowCaption Last table, ShowElements Last table, ShowFootage Last table, ShowFootageTick Last table, ShowScene Last table, StartVoice pulses")]
    [InlineData("demos/hello/Teleport.cs", "TeleportKind pulses")]
    [InlineData("demos/hello-side/Teleport.cs", "TeleportKind pulses")]
    [InlineData("demos/hello-ability/DoubleJump.cs", "DoubleJumpKind Or table")]
    [InlineData("samples/Runner/GameLogic.cs", "Footstep, Lift, Starts, StatChange pulses, Stride")]
    public void EveryShippedKindTakesItsFastestExactPath(string file, string expected)
    {
        var compilation = Sources("Shipped", file);
        IncrementalParityTests.AssertParity(compilation);
        var read = SystemReader.AssignModels(SystemReader.Order(SystemReader.CollectModels(compilation), compilation, default), "Shipped");
        Assert.Empty(read.Diagnostics);
        Assert.Equal(expected, string.Join(", ", read.Assignments.SelectMany(static a => a.Kinds).Select(static k => (k.Name + " " + (k.Inferred ? Shape(k) : k.PrecombinedPulses ? "pulses" : "")).Trim())));
    }
}
