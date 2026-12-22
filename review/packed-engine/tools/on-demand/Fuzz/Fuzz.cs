using System.Diagnostics;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

const string Prelude = """
using Tl; using System;
namespace Game;
[TlState] public partial struct Shine { public int Value; public int Peak; public float Soft; public byte Seen; public bool Up; public long Big;
  public void Grow(int by) => Value += by; public void Lift(float by) { Soft += by; Seen |= 4; } public void Put(int to) { if (to > 0) Peak = to; else Peak = -to; } public void Half(int by) { if (by == 0) return; Big += by; } public readonly int Twice(int n) => n * 2; }
[TlState] public partial struct Armor { public int Value; public float Rate; public readonly int Double => Value * 2; }
public struct Hit { public int D; public float F; public byte B; public long L; public readonly int Sum => D + B; public static Hit operator +(Hit a, Hit b) => new Hit { D = a.D + b.D, F = a.F + b.F, B = (byte)(a.B + b.B), L = a.L + b.L }; }
public static class Util
{
  public static readonly int[] Table = [3, 1, 4, 1, 5, 9, 2, 6];
  public static void AddTo(ref int field, int by) => field += by;
  public static void Mark(ref Shine shine, in Hit hit) { shine.Seen |= 2; shine.Value -= hit.D; }
  public static void Set(ref int field, int to) { field = to; }
  public static void Maybe(ref int field, int to) { if (to % 2 == 0) { field = to; return; } field = 1; }
  public static void Plus(ref float field, float by) { var x = by * 2; field = field + x; }
  public static int Clip(int x) => Math.Min(x, 5);
  public static float Wave(float x) => MathF.Abs(x) + 1;
}
public struct AClip { public int Amount; public float Soft; public byte Small; }
public struct BClip { public int Amount; public float Soft; public byte Small; }

""";
var options = new CSharpParseOptions(LanguageVersion.Latest);
var tree = args[0];
int first = int.Parse(args[1]), count = int.Parse(args[2]), seconds = int.Parse(args[3]);
var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")).Split(Path.PathSeparator).Where(static p => Path.GetFileName(p) is not "Fuzz.dll").Select(static p => (MetadataReference)MetadataReference.CreateFromFile(p)).ToList();
IIncrementalGenerator Load(string path) => (IIncrementalGenerator)Activator.CreateInstance(new Alone().LoadFromAssemblyPath(path).GetTypes().Single(static t => t.Name is "OnDemandGenerator" or "TimelineIncrementalGenerator"));
var today = Load(tree + "/src/Tl.Gen.CSharp/bin/Release/netstandard2.0/Tl.Gen.CSharp.dll");
var demand = Load(tree + "/extensions/Tl.OnDemand.Gen/bin/Release/netstandard2.0/Tl.OnDemand.Gen.dll");
var rig = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Rig.cs"));
int accepted = 0, refused = 0, broken = 0, wrong = 0, ran = 0;
var clock = Stopwatch.StartNew();
var why = new Dictionary<string, int>();
for (var seed = first; seed < first + count && clock.Elapsed.TotalSeconds < seconds; seed++)
{
    ran++;
    var one = args.Length > 4;
    var source = Prelude + (one ? File.ReadAllText(args[4]) : new Maker(seed).Source());
    var compilation = CSharpCompilation.Create("Game" + seed, [CSharpSyntaxTree.ParseText(source, options)], references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true, optimizationLevel: OptimizationLevel.Release));
    var error = compilation.GetDiagnostics().FirstOrDefault(static d => d.Severity == DiagnosticSeverity.Error);
    if (error is not null) { broken++; if (one) Console.WriteLine(error); continue; }
    CSharpGeneratorDriver.Create([demand.AsSourceGenerator()], parseOptions: options).RunGeneratorsAndUpdateCompilation(compilation, out _, out var said);
    if (said.FirstOrDefault(static d => d.Severity == DiagnosticSeverity.Error) is { } no) { refused++; var key = Regex.Replace(no.GetMessage(), "'[^']*'", "X"); why[key] = why.GetValueOrDefault(key) + 1; if (one) Console.WriteLine(no.GetMessage()); continue; }
    CSharpGeneratorDriver.Create([today.AsSourceGenerator(), demand.AsSourceGenerator()], parseOptions: options).RunGeneratorsAndUpdateCompilation(compilation, out var full, out said);
    if (said.FirstOrDefault(static d => d.Severity == DiagnosticSeverity.Error) is { } bad) { broken++; if (one) Console.WriteLine(bad); continue; }
    var all = string.Join("\n", full.SyntaxTrees.Skip(1).Select(static t => t.ToString()));
    var columns = Regex.Matches(all, @"public [^;]*Span<[^;]*> (C\d+_(Shine|Armor));").Select(static m => $"{m.Groups[1].Value} = a{m.Groups[2].Value}");
    var tracks = source.Contains("struct BTrack") ? "r.Next(2) == 0 ? Track<AClip>(r, duration, () => new() { Amount = r.Next(-2, 9), Soft = r.Next(-3, 6) * .25f, Small = (byte)r.Next(9) }) : Track<BClip>(r, duration, () => new() { Amount = r.Next(-2, 9), Soft = r.Next(-3, 6) * .25f, Small = (byte)r.Next(9) })" : "Track<AClip>(r, duration, () => new() { Amount = r.Next(-2, 9), Soft = r.Next(-3, 6) * .25f, Small = (byte)r.Next(9) })";
    var text = rig.Replace("AUTO", Regex.Match(all, @"struct (TlAuto_\w+)").Groups[1].Value).Replace("FIELDS", string.Join(", ", columns)).Replace("TRACKS", tracks);
    var second = full.AddSyntaxTrees(CSharpSyntaxTree.ParseText(text, options));
    using var bytes = new MemoryStream();
    var emitted = second.Emit(bytes);
    if (!emitted.Success) { broken++; Console.WriteLine($"seed {seed}: generated code or rig does not compile: {emitted.Diagnostics.First(static d => d.Severity == DiagnosticSeverity.Error)}\n{source[Prelude.Length..]}"); continue; }
    accepted++;
    var go = Assembly.Load(bytes.ToArray()).GetTypes().Single(static t => t.Name == "Rig").GetMethod("Go")!.CreateDelegate<Func<int, string>>();
    for (var n = 0; n < 30; n++)
    {
        string fault;
        try { fault = go(n); } catch (Exception e) { fault = e.GetType().Name + ": " + e.Message; if (fault.Contains("can't be worked out")) { why["(refused at load)"] = why.GetValueOrDefault("(refused at load)") + 1; break; } }
        if (fault == null) continue;
        wrong++;
        Console.WriteLine($"=== seed {seed} run {n}\n{source[Prelude.Length..]}\n{fault}\n");
        break;
    }
    if (one) break;
}
Console.WriteLine($"{ran} random games: {accepted} accepted and run 30 times each, {refused} refused, {broken} did not compile, {wrong} wrong, {clock.Elapsed.TotalSeconds:F0} s");
foreach (var (key, n) in why.OrderByDescending(static p => p.Value).Take(12)) Console.WriteLine($"  {n,5} {(key.Length > 150 ? key[..150] : key)}");

sealed class Alone : AssemblyLoadContext;

sealed class Maker(int seed)
{
    readonly Random _r = new(seed);
    int _locals;
    bool _hit, _armor, _each;
    readonly List<(string Name, string Type)> _seen = [];
    string One(params string[] from) => from[_r.Next(from.Length)];
    static readonly string[] Ints = ["shine.Value", "shine.Peak"];
    string Int(int depth)
    {
        if (depth <= 0 || _r.Next(3) == 0)
            return _r.Next(12) switch
            {
                < 6 => _hit ? One("total.D", "total.D", "total.B", "(int)total.L", "total.Sum") : "total",
                6 when _armor => One("armor.Value", "armor.Double"),
                7 when _seen.Any(static s => s.Type == "int") => _seen.Where(static s => s.Type == "int").ElementAt(_r.Next(_seen.Count(static s => s.Type == "int"))).Name,
                8 when _r.Next(6) == 0 => One(Ints),
                _ => One("1", "2", "3", "-1", "0"),
            };
        return _r.Next(16) switch
        {
            0 or 1 => $"({Int(depth - 1)} + {Int(depth - 1)})",
            2 => $"({Int(depth - 1)} - {Int(depth - 1)})",
            3 or 4 => $"({Int(depth - 1)} * {Int(depth - 1)})",
            5 => $"({Int(depth - 1)} / {One("2", "3", "4")})",
            6 => $"({Int(depth - 1)} % {One("2", "3")})",
            7 => $"Math.{One("Max", "Min")}({Int(depth - 1)}, {Int(depth - 1)})",
            8 => $"({Cond(depth - 1)} ? {Int(depth - 1)} : {Int(depth - 1)})",
            9 => $"(int)({One("byte", "sbyte", "short", "ushort", "uint", "long")})({Int(depth - 1)})",
            10 => $"(int){Float(depth - 1)}",
            11 => $"-{Int(depth - 1)}",
            12 => $"Util.Clip({Int(depth - 1)})",
            13 => $"Util.Table[{Int(depth - 1)} & 7]",
            14 => $"({Int(depth - 1)} {One(">>", "<<", "&", "|", "^")} {One("1", "2")})",
            _ => $"shine.Twice({Int(depth - 1)})",
        };
    }
    string Float(int depth)
    {
        if (depth <= 0 || _r.Next(3) == 0) return _r.Next(5) switch { 0 when _armor => "armor.Rate", 1 => "0.5f", 2 => "(float)" + Int(0), _ => _hit ? "total.F" : "(float)total" };
        return _r.Next(8) switch
        {
            0 or 1 => $"({Float(depth - 1)} + {Float(depth - 1)})",
            2 or 3 => $"({Float(depth - 1)} * {Float(depth - 1)})",
            4 => $"({Float(depth - 1)} / {One("2f", "4f")})",
            5 => $"(float)((double){Float(depth - 1)} * 0.5)",
            6 => $"Util.Wave({Float(depth - 1)})",
            _ => $"({Float(depth - 1)} - {Float(depth - 1)})",
        };
    }
    string Cond(int depth) => _r.Next(7) switch { 0 when _armor => $"armor.Value > {One("1", "3")}", 1 => $"{Float(depth)} > 1f", 2 => $"{Int(depth)} % 2 == 0", 3 when _r.Next(4) == 0 => $"{One(Ints)} > 3", 4 when _hit => "total is { D: > 2 }", 5 => $"({Int(depth)} is 1 or 3)", _ => $"{Int(depth)} {One(">", "<", "==", "!=")} {One("0", "2", "4")}" };
    string Statement(int depth)
    {
        var field = One(Ints);
        switch (_r.Next(24))
        {
            case 0 or 1 or 2: return $"{field} += {Int(2)};";
            case 3: return $"{field} -= {Int(2)};";
            case 4: return $"{field} = {Int(2)};";
            case 5: return $"{field} = {field} + {Int(2)};";
            case 6: return $"{field} = {Int(2)} + {field};";
            case 7: return $"{field} = (int)({One("long", "uint", "short")})({field} {One("+", "-")} {Int(1)});";
            case 8: return One($"{field}++;", $"{field}--;", $"shine.Big++;", "shine.Seen++;");
            case 9: return $"shine.Seen |= {One("1", "2", "(byte)4")};";
            case 10: return $"shine.Seen = {One("1", "(byte)(" + Int(1) + ")", "0")};";
            case 11: return $"shine.Soft {One("+=", "-=", "=", "+=")} {Float(2)};";
            case 12: return $"shine.Big {One("+=", "-=", "=")} {Int(2)};";
            case 13: return $"shine.Up = {One("true", "false", Cond(1))};";
            case 14 when depth > 0: return $"if ({Cond(1)}) {{ {Statement(depth - 1)} }}";
            case 15 when depth > 0: { var n = _seen.Count; var a = Statement(depth - 1); _seen.RemoveRange(n, _seen.Count - n); var b = Statement(depth - 1); _seen.RemoveRange(n, _seen.Count - n); return $"if ({Cond(1)}) {{ {a} }} else {{ {b} }}"; }
            case 16 when depth > 0: { var f = One(Ints); return $"switch ({Int(1)}) {{ case 0: {f} = {Int(1)}; break; case 1: case 2: {f} = {Int(1)}; break; default: {f} = {Int(0)}; break; }}"; }
            case 17: { var name = "v" + _locals++; var s = $"var {name} = (int)({Int(2)});"; _seen.Add((name, "int")); if (_r.Next(4) == 0) s += $" {name} += {Int(1)};"; return s; }
            case 18 when depth == 2: return $"if ({Cond(1)}) return;";
            case 19: return One($"shine.Grow({Int(1)});", $"shine.Lift({Float(1)});", $"shine.Put({Int(1)});", $"shine.Half({Int(1)});");
            case 20: return One($"Util.AddTo(ref {field}, {Int(1)});", $"Util.Set(ref {field}, {Int(1)});", $"Util.Maybe(ref {field}, {Int(1)});", $"Util.Plus(ref shine.Soft, {Float(1)});", _hit ? "Util.Mark(ref shine, in total);" : $"Util.AddTo(ref {field}, total);");
            case 21: return $"unchecked {{ {field} += {Int(2)}; }}";
            case 22: { var name = "p" + _locals++; return $"ref var {name} = ref {field}; {name} {One("+=", "-=", "=")} {Int(1)};"; }
            case 23: { var name = "i" + _locals++; var sum = "s" + _locals++; _seen.Add((sum, "int")); return $"var {sum} = 0; for (var {name} = 0; {name} < 3; {name}++) {sum} += {Int(1)};"; }
            default: return $"{field} += {(_hit ? One("total.D", "total.B") : "total")};";
        }
    }
    string Kind(string name, int order)
    {
        _hit = _r.Next(2) == 0; _armor = _r.Next(3) == 0; _each = _r.Next(6) == 0; _locals = 0; _seen.Clear();
        var type = _hit ? "Hit" : "int";
        var combine = _hit ? One("total += next;", "total.D += next.D; total.F += next.F; total.B += next.B; total.L += next.L;", "if (next.D >= total.D) total = next;", "if (next.B > total.B) total = next;", "total = next;", "total = new Hit { D = total.D * 2 + next.D, F = next.F, B = next.B, L = total.L - next.L };", "total.D += next.D; total.F += next.F;", "total.D += next.D; total.F += next.F; total.B += next.B; total.L += next.L;")
            : One("total += next;", "total += next;", "total = Math.Max(total, next);", "total = Math.Min(total, next);", "total = next;", "total = total * 2 - next;", "total |= next;", "if (next * next > total * total) total = next;", "total = total + next;", "total ^= next;");
        var body = string.Join(" ", Enumerable.Range(0, 1 + _r.Next(3)).Select(_ => Statement(2)));
        var idle = _r.Next(6) == 0 ? "public static void Idle(ref Shine shine) { " + One("shine.Value = 0;", "shine.Peak = 1;", "shine.Value = 0; shine.Peak = 2;", "shine.Soft = 0;") + " }" : "";
        if (idle != "" && _r.Next(3) != 0) body = idle.Contains("Value") && idle.Contains("Peak") ? $"shine.Value = {Int(2)}; shine.Peak = {Int(2)};" : idle.Contains("Value") ? $"shine.Value = {Int(2)};" : idle.Contains("Peak") ? $"shine.Peak = {Int(2)};" : $"shine.Soft = {Float(2)};";
        return $"[TlKind(Accepts = KindEntries.Both, Order = {order}{(_each ? ", Mode = KindMode.Each" : "")})] public struct {name} {{ {(_each ? "" : $"public static void Combine(ref {type} total, in {type} next) {{ {combine} }}")} public static void Apply(in {type} total, {(_armor ? "in Armor armor, " : "")}ref Shine shine) {{ {body} }} {idle} }}\n";
    }
    string Track(string letter)
    {
        var type = _hit ? "Hit" : "int";
        string Value() => _hit ? One("new Hit { D = frame.Clip.Amount, F = frame.Clip.Soft, B = frame.Clip.Small, L = frame.Clip.Amount * 5L }", "new Hit { D = frame.Clip.Amount * frame.Direction, F = frame.Progress, B = (byte)(frame.WithinClip * 40), L = frame.Tick }") : One("frame.Clip.Amount", "frame.Clip.Amount * frame.Direction", "frame.WithinClip % 4", "frame.Clip.Amount + frame.Tick % 3");
        var pulse = _r.Next(2) == 0 ? $" [Pulse(typeof({letter}Kind), On = ClipEvent.{One("Start", "End")})] public static {type} Beat(in TlFrame<{letter}Clip> frame) => {Value()};" : "";
        return $"public struct {letter}Track : ITlTrack<{letter}Clip> {{ [Feeds(typeof({letter}Kind))] public static {type} On(in TlFrame<{letter}Clip> frame) => {Value()};{pulse} }}\n";
    }
    public string Source()
    {
        var order = _r.Next(2);
        var text = Kind("AKind", order) + Track("A");
        if (_r.Next(3) == 0) text += Kind("BKind", 1 - order) + Track("B");
        return text + "[OnDemand] public partial struct View { public Shine Shine; public Armor Armor; }\n";
    }
}
