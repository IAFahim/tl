using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis.CSharp;
using Tl.Gen.CSharp.Analysis;
using Tl.Gen.CSharp.Model;

namespace Tl.Gen.CSharp;

internal sealed partial class SystemEmitter
{
    internal static string EmitOnDemand(OnDemandRow row) => new SystemEmitter().EmitOnDemandSource(row);

    string EmitOnDemandSource(OnDemandRow row)
    {
        _source.Append("#nullable disable\n#pragma warning disable\nusing __FF = Tl.FrameFlags;\nnamespace TlOnDemand\n{\n");
        var kinds = new List<string>();
        for (var i = 0; i < row.Kinds.Count; i++) kinds.Add(EmitOnDemandKind(row, row.Kinds[i], $"{row.Id}_{i}"));
        _source.Append("}\n");
        if (row.Namespace.Length != 0) _source.Append("namespace ").Append(row.Namespace).Append("\n{\n");
        _source.Append($"unsafe partial struct @{row.Name} : global::Tl.IOnDemandRow\n{{\n");
        _source.Append($"int global::Tl.IOnDemandRow.KindCount => {row.Kinds.Count};\n");
        _source.Append($"string global::Tl.IOnDemandRow.Known => {SymbolDisplay.FormatLiteral(row.Known, true)};\n");
        _source.Append("void global::Tl.IOnDemandRow.Kinds<TVisitor>(ref TVisitor visitor)\n{\n");
        for (var i = 0; i < row.Kinds.Count; i++)
            _source.Append($"visitor.Visit<global::TlOnDemand.{row.Id}_{i}, {row.Kinds[i].Kind.ValueTypeName}, {kinds[i]}>({i}, {row.Kinds[i].Writes}UL, default);\n");
        _source.Append($"}}\nulong global::Tl.IOnDemandRow.Column<T>(out int offset)\n{{\n@{row.Name} __r;\noffset = 0;\nif (typeof(T) == typeof(@{row.Name})) return ulong.MaxValue;\n");
        for (var c = 0; c < row.Columns.Count; c++)
            _source.Append($"if (typeof(T) == typeof({row.Columns[c].TypeName})) {{ offset = (int)((byte*)&__r.@{row.Columns[c].Name} - (byte*)&__r); return {1ul << c}UL; }}\n");
        _source.Append("return 0;\n}\n}\n");
        if (row.Namespace.Length != 0) _source.Append("}\n");
        return _source.ToString().Replace("\r\n", "\n");
    }

    internal static string EmitOnDemandDerived(IEnumerable<OnDemandRow> rows)
    {
        var derived = rows.SelectMany(static r => r.Kinds).Select(static k => k.Kind).Where(static k => k.Derived != DerivedKind.None).GroupBy(static k => k.Id).Select(static g => g.First()).OrderBy(static k => k.Id, StringComparer.Ordinal).ToList();
        return derived.Count == 0 ? "" : Regex.Replace(DerivedKindsEmitter.Emit(derived).Replace("namespace Tl.Derived\n", "namespace TlOnDemand\n"), @"^\[.*\n", "", RegexOptions.Multiline);
    }

    string EmitOnDemandKind(OnDemandRow row, OnDemandKind on, string name)
    {
        var kind = on.Kind;
        var assignment = row.Assignment;
        var feeders = FeedersOf(assignment, kind);
        var value = kind.ValueTypeName;
        string Args(IReadOnlyList<ConsumerParam> parameters, string root = "((" + "ROW" + "*)row)->@") => string.Join(", ", parameters.Select(p => $"{(p.Kind == ConsumerParamKind.Column ? "ref " : "in ")}{root.Replace("ROW", "global::" + (row.Namespace.Length == 0 ? "" : row.Namespace + ".") + "@" + row.Name)}{row.Columns.First(c => c.TypeName == p.TypeName).Name}"));
        var tail = kind.ApplyParams.Count == 0 ? "" : ", " + Args(kind.ApplyParams);
        var types = "byte, byte";
        if (on.Sums.Count != 0)
        {
            types = $"global::TlOnDemand.{name}_Delta, global::TlOnDemand.{name}_Sum";
            Open($"internal struct {name}_Delta");
            for (var i = 0; i < on.Sums.Count; i++) W($"public {on.Sums[i].Type} _{i};");
            Close();
            Open($"internal struct {name}_Sum");
            for (var i = 0; i < on.Sums.Count; i++) W($"public {Wide(on.Sums[i].Type)} _{i};");
            Close();
        }
        var delta = on.Sums.Count == 0 ? "byte" : name + "_Delta";
        var sum = on.Sums.Count == 0 ? "byte" : name + "_Sum";
        Open($"internal unsafe struct {name} : Tl.IOnDemandKind<{value}, {delta}, {sum}>");
        W($"public string Id => \"{kind.Id}\";");
        W($"public string Feeders => \"{Signature(assignment, kind)}\";");
        var traits = new List<string>();
        if (kind.Each) traits.Add("Tl.OnDemandTraits.Each");
        if (kind.IdleParams is not null) traits.Add("Tl.OnDemandTraits.Idle");
        if (on.Proof.Adds) traits.Add("Tl.OnDemandTraits.Adds");
        if (on.Proof.Adds && !kind.Each && !on.Proof.SumsUp) traits.Add("Tl.OnDemandTraits.Folds");
        if (on.Proof.Marks) traits.Add("Tl.OnDemandTraits.Marks");
        if (on.Proof.Adds && !on.OnRow) traits.Add("Tl.OnDemandTraits.Reads");
        W($"public Tl.OnDemandTraits Traits => {(traits.Count == 0 ? "Tl.OnDemandTraits.None" : string.Join(" | ", traits))};");
        foreach (var c in feeders.Where(static f => f.feeder.Trigger != FeederTrigger.Marker).Select(static f => f.consumer).Distinct()) EmitFrameHelper(assignment.Consumers[c], c);
        EmitOnDemandEvaluate(assignment, value, feeders);
        Open("public int MarkerBytes(int feeder)");
        for (var i = 0; i < feeders.Count; i++)
            if (feeders[i].feeder.Trigger == FeederTrigger.Marker) W($"if (feeder == {i}) return sizeof({assignment.Consumers[feeders[i].consumer].MarkerTypeName});");
        W("return 0;");
        Close();
        W($"public void Combine(ref {value} total, in {value} next) {(kind.Each ? "=> total = next;" : $"=> {kind.TypeName}.Combine(ref total, in next);")}");
        W($"public void Apply(in {value} total, void* row) => {kind.TypeName}.Apply(in total{tail});");
        W($"public void Idle(void* row) {{ {(kind.IdleParams is null ? "" : $"{kind.TypeName}.Idle({Args(kind.IdleParams)});")} }}");
        EmitOnDemandSums(row, on, value, delta, sum, tail);
        Close();
        return types;
    }

    void EmitOnDemandEvaluate(SystemAssignment assignment, string value, List<(int consumer, FeederDecl feeder)> feeders)
    {
        Open($"public bool Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, __FF __extra, void* __marker, out {value} __v)");
        W("__v = default;");
        EmitFrameFlags(null, null);
        W("__kflags |= __extra;");
        if (feeders.Count != 0)
        {
            Open("switch (__r)");
            for (var i = 0; i < feeders.Count; i++)
            {
                var (c, feeder) = feeders[i];
                var consumer = assignment.Consumers[c];
                Open($"case {i}:");
                var frame = $"__f{c}";
                if (feeder.Trigger == FeederTrigger.Marker)
                {
                    frame = $"__mf{c}";
                    W($"{consumer.MarkerTypeName} __m{c} = *({consumer.MarkerTypeName}*)__marker;");
                    W($"var {frame} = new Tl.MarkerFrame<{consumer.MarkerTypeName}>(in __m{c}, __tick, 0, __kflags);");
                }
                else
                {
                    EmitMaterialize(consumer, c, "__kflags", false);
                    if (feeder.Method.Params.Any(static p => p.Kind == ConsumerParamKind.FoldFeed)) EmitFeeds(consumer, c);
                    if (IsTlFrame(feeder.Method.Params))
                    {
                        W($"var __tf{c} = new Tl.TlFrame<{consumer.ClipTypeName}>(in {frame});");
                        frame = $"__tf{c}";
                    }
                }
                W($"__v = {consumer.ConsumerTypeName}.{feeder.MethodName}({CallArgs(null!, feeder.Method.Params, frame, $"__fd{c}_")});");
                W("__ok = true;");
                W("break;");
                Close();
            }
            Close();
        }
        W("return __ok;");
        Close();
    }

    static string Wide(string type) => type is "float" or "double" ? "double" : type is "long" or "ulong" ? type : type is "sbyte" or "short" or "int" ? "int" : "uint";

    void EmitOnDemandSums(OnDemandRow row, OnDemandKind on, string value, string delta, string sum, string tail)
    {
        string Each(Func<int, OnDemandLane, string> line) => string.Concat(on.Sums.Select((lane, i) => line(i, lane) + " "));
        string Path(string root, OnDemandLane lane) => lane.Path.Length == 0 ? root : root + "." + lane.Path;
        var type = "global::" + (row.Namespace.Length == 0 ? "" : row.Namespace + ".") + "@" + row.Name;
        if (on.OnRow)
        {
            W($"public void Delta(in {value} value, out {delta} delta) {{ delta = default; {(on.Sums.Count == 0 ? "" : $"{type} __b = default; var row = &__b; Apply(in value, row); {Each((i, l) => $"delta._{i} = __b.{l.Path};")}")} }}");
            var marks = on.Proof.Marks ? $"{Each((i, l) => $"var __{i} = __r->{l.Path};")}if (sample != null) Apply(in *({value}*)sample, row); " : "";
            W($"public void Merge(in {delta} delta, void* sample, void* row) {{ {(on.Sums.Count == 0 ? "" : $"var __r = ({type}*)row; {marks}unchecked {{ {Each((i, l) => $"__r->{l.Path} = ({l.Type})({(on.Proof.Marks ? "__" + i : "__r->" + l.Path)} + delta._{i});")} }}")} }}");
        }
        else
        {
            W($"public void Delta(in {value} value, out {delta} delta) {{ delta = default; {Each((i, l) => $"delta._{i} = {Path("value", l)};")} }}");
            W($"public void Merge(in {delta} delta, void* sample, void* row) {{ {value} __v = default; {Each((i, l) => $"{Path("__v", l)} = delta._{i};")} {on.Kind.TypeName}.Apply(in __v{tail}); }}");
        }
        W($"public void Add(ref {sum} sum, in {delta} delta, long times) {{ unchecked {{ {Each((i, l) => $"sum._{i} += ({Wide(l.Type)})delta._{i} * ({Wide(l.Type)})times;")} }} }}");
        W(on.Sums.Count == 0 ? "" : $"public void Add(ref {sum} sum, in {sum} other, long times) {{ unchecked {{ {Each((i, l) => $"sum._{i} += other._{i} * ({Wide(l.Type)})times;")} }} }}");
        W($"public bool Rough(in {sum} sum) => {string.Join(" || ", on.Sums.Select(static (l, i) => (l, i)).Where(static s => Wide(s.l.Type) == "double").Select(static s => $"!(global::System.Math.Abs(sum._{s.i}) < 1 << 24)").Append("false"))};");
        W($"public {delta} Total(in {sum} sum) {{ {delta} __d = default; unchecked {{ {Each((i, l) => $"__d._{i} = ({l.Type})sum._{i};")} }} return __d; }}");
    }
}
