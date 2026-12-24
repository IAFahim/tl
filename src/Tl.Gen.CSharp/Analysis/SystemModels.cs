using System.Text;
using Tl.Gen.CSharp.Model;

namespace Tl.Gen.CSharp.Analysis;

internal enum SystemModelKind : byte { System, Kind, State, Consumer, Feeder, Module }

internal sealed record SystemTypeModel(string TypeName, SystemModelKind Kind, string AssemblyName, string Fingerprint, DeclarationDiagnostic Site)
{
    public string Metadata { get; init; } = "";
    public int Ordinal { get; init; }
    public SystemDecl? System { get; init; }
    public KindDecl? KindDecl { get; init; }
    public SystemConsumer? Consumer { get; init; }
    public IReadOnlyList<FeederDecl>? Feeders { get; init; }
    public IReadOnlyList<KindDecl>? Foreign { get; init; }
    public IReadOnlyList<(KindDecl Kind, DeclarationDiagnostic Site)>? Derived { get; init; }
    public string? DerivedColumn { get; init; }
    public IReadOnlyList<DeclarationDiagnostic>? Diagnostics { get; init; }
    public IReadOnlyList<bool>? ApplyPlain { get; init; }
    public IReadOnlyList<bool>? IdlePlain { get; init; }
    public IReadOnlyList<string>? Events { get; init; }
    public IReadOnlyList<string>? Facts { get; init; }
    public bool Equals(SystemTypeModel? other) => other is not null && Kind == other.Kind && TypeName == other.TypeName && Fingerprint == other.Fingerprint;
    public override int GetHashCode() => (Kind, TypeName, Fingerprint).GetHashCode();
}

internal static class SystemDigest
{
    internal static string Of(SystemTypeModel m)
    {
        var b = new StringBuilder();
        Add(b, m.TypeName); Add(b, m.AssemblyName); Add(b, m.Metadata); Add(b, m.Ordinal.ToString());
        Add(b, m.Site.Fingerprint);
        if (m.System is not null) Add(b, OfSystem(m.System));
        if (m.KindDecl is not null) Add(b, OfKind(m.KindDecl));
        if (m.Consumer is not null) Add(b, OfConsumer(m.Consumer));
        foreach (var f in m.Feeders ?? []) Add(b, OfFeeder(f));
        foreach (var f in m.Foreign ?? []) Add(b, OfKind(f));
        if (m.DerivedColumn is not null) Add(b, "dc:" + m.DerivedColumn);
        foreach (var d in m.Derived ?? []) { Add(b, OfKind(d.Kind)); Add(b, d.Site.Fingerprint); }
        foreach (var d in m.Diagnostics ?? []) Add(b, d.Fingerprint);
        foreach (var p in m.ApplyPlain ?? []) Add(b, p ? "1" : "0");
        foreach (var p in m.IdlePlain ?? []) Add(b, p ? "1" : "0");
        foreach (var e in m.Events ?? []) Add(b, e);
        foreach (var f in m.Facts ?? []) Add(b, f);
        return b.ToString();
        static void Add(StringBuilder b, string v) => b.Append('\0').Append(v);
        static string OfField(SystemField f) => $"{f.Name}\0{f.TypeName}\0{(byte)f.Kind}\0{f.ElementTypeName}";
        static string OfParam(ConsumerParam p) => $"{p.Name}\0{p.TypeName}\0{p.Modifier}\0{(byte)p.Kind}\0{p.FoldIndex}\0{(p.ByValue ? 1 : 0)}";
        static string OfMethod(ConsumerMethod m) => $"{(byte)m.Kind}" + string.Join("\0", m.Params.Select(OfParam)) + "|" + string.Join("\0", m.FoldTypes) + "|" + string.Join("\0", m.FoldSizes.Select(x => x.ToString()));
        static string OfFeeder(FeederDecl f) => $"{f.KindName}\0{(byte)f.Trigger}\0{f.MethodName}\0{f.ConsumerMetadata}\0{f.ValueTypeName}\0{f.FlagRead}\0{f.Pure}\0{OfMethod(f.Method)}";
        static string OfKind(KindDecl k) => $"{k.Name}\0{k.TypeName}\0{k.ValueTypeName}\0{k.Each}\0{k.Accepts}\0{k.Order}\0{k.Group}\0{k.Foreign}\0{k.Id}\0{k.Associative}\0{k.Inferred}\0{k.Ordered}\0{k.Monoid}\0{k.Linear}\0{k.Adds}\0{k.Lanes?.Code}" + string.Join("\0", (k.Lanes?.Reads ?? []).Select(static r => $"{r.Param}{r.Path}:{r.Type}{r.Write}")) + string.Join("\0", k.LaneFields.Select(static f => f.Path + ":" + f.Type)) + "|" + string.Join("\0", k.ApplyParams.Select(OfParam)) + "|" + string.Join("\0", k.MemberSystems) + "|" + (k.IdleParams is null ? "" : string.Join("\0", k.IdleParams.Select(OfParam)));
        static string OfSystem(SystemDecl s) => $"{s.TypeName}\0{s.IsRef}\0{s.SystemKey}" + string.Join("\0", s.Fields.Select(OfField));
        static string OfConsumer(SystemConsumer c) => $"{c.ConsumerTypeName}\0{c.TrackTypeName}\0{c.ClipTypeName}\0{c.MarkerTypeName}\0{c.IsMarker}\0{c.TrackBlendable}\0{c.ClipBlendable}\0{c.PairKey}\0{c.Layout}" + string.Join("\0", c.MemberSystems) + "|" + string.Join("\0", c.Methods.Select(OfMethod)) + "|" + string.Join("\0", c.Feeders.Select(OfFeeder));
    }
}
