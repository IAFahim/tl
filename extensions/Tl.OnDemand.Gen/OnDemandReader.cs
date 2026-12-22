using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Tl.Gen.CSharp.Model;

namespace Tl.Gen.CSharp.Analysis;

internal enum LaneShape : byte { Number, Other, Choice, Hidden }

internal sealed record OnDemandLane(string Path, string Type, LaneShape Shape, bool Writable);

internal sealed record OnDemandColumn(string Name, string TypeName, IReadOnlyList<OnDemandLane> Lanes);

internal sealed record OnDemandKind(KindDecl Kind, ulong Writes, IReadOnlyList<OnDemandLane> Sums, bool OnRow);

internal sealed record OnDemandRow(string Namespace, string Name, string Id, SystemAssignment Assignment, IReadOnlyList<OnDemandColumn> Columns, IReadOnlyList<OnDemandKind> Kinds, IReadOnlyList<DeclarationDiagnostic> Diagnostics);

internal static partial class SystemReader
{
    internal static OnDemandRow? ReadOnDemand(CSharpCompilation compilation, INamedTypeSymbol type, SyntaxNode node)
    {
        if (Contracts(compilation) is null || KindContractsOf(compilation) is not { } contracts) return null;
        var errors = new DiagnosticList(compilation);
        void Error(string code, string message) => Symbols.Error(errors, node, code, message);
        var name = Symbols.Name(type).Replace("global::", "");
        var columns = new List<OnDemandColumn>();
        var fields = new List<SystemField>();
        var space = type.ContainingNamespace is { IsGlobalNamespace: false } outer ? outer.ToDisplayString() : "";
        OnDemandRow Row(IReadOnlyList<OnDemandKind> kinds, IReadOnlyList<SystemConsumer> consumers)
            => new(space, type.Name, string.Concat(name.Select(static c => char.IsLetterOrDigit(c) ? c : '_')),
                new SystemAssignment(new SystemDecl(name, false, 0, fields), consumers, []), columns, kinds, errors.Items);
        if (!IsPartial(type) || type.ContainingType is not null || type.IsGenericType || type.IsRefLikeType || !type.IsUnmanagedType)
            Error("TLGEN201", $"[OnDemand] struct '{name}' must be a top-level partial struct without type parameters or managed fields.");
        foreach (var field in type.GetMembers().OfType<IFieldSymbol>())
        {
            if (field.IsStatic || field.IsConst) continue;
            var column = Symbols.Name(field.Type);
            if (field.AssociatedSymbol is not null) Error("TLGEN201", $"[OnDemand] struct '{name}' holds the property '{field.AssociatedSymbol.Name}'; make it a field.");
            else if (field.IsFixedSizeBuffer || columns.Any(c => c.TypeName == column)) Error("TLGEN201", $"[OnDemand] struct '{name}' field '{field.Name}': each component type can appear once, and fixed buffers can't be components.");
            else if (!compilation.IsSymbolAccessibleWithin(field, compilation.Assembly)) Error("TLGEN201", $"[OnDemand] struct '{name}' field '{field.Name}' is private; make it public or internal.");
            var lanes = new List<OnDemandLane>();
            Spread(field.Type, "@" + field.Name, true, compilation, lanes);
            columns.Add(new(field.Name, column, lanes));
            fields.Add(new("@" + field.Name, column, SystemFieldKind.Column, column));
        }
        if (columns.Count is 0 or > 63) Error("TLGEN201", $"[OnDemand] struct '{name}' needs 1 to 63 component fields, the ones your kinds change or read.");
        if (errors.Items.Count != 0) return Row([], []);
        var kinds = new Dictionary<string, (KindDecl Kind, INamedTypeSymbol? Type, ITypeSymbol Value)>(StringComparer.Ordinal);
        var consumers = new List<(SystemConsumer Consumer, INamedTypeSymbol Type)>();
        foreach (var candidate in TimelineTypes(compilation, contracts.Feeds.ContainingAssembly))
        {
            if (candidate.TypeKind == TypeKind.Struct && candidate.GetAttributes().Any(a => IsKindContract(contracts, a.AttributeClass))
                && KindOf(compilation, candidate, node)?.KindDecl is { } kind)
                kinds[kind.Id] = (kind, candidate, ApplyLike(candidate, "Apply")!.Parameters[0].Type);
            var feeder = candidate.GetMembers().OfType<IMethodSymbol>().FirstOrDefault(m => m.GetAttributes().Any(a => Symbols.Same(a.AttributeClass, contracts.Feeds) || Symbols.Same(a.AttributeClass, contracts.Pulse)));
            if (feeder is null || TrackOf(compilation, candidate, node)?.Consumer is not { } consumer || FeederOf(compilation, feeder, node) is not { Feeders: { } feeders } model) continue;
            consumers.Add((consumer with { Feeders = feeders }, candidate));
            foreach (var (derived, _) in model.Derived ?? [])
                if (!kinds.ContainsKey(derived.Id) && ValueOf(candidate, derived, contracts) is { } value) kinds[derived.Id] = (derived, null, value);
        }
        var chosen = new List<OnDemandKind>();
        foreach (var (kind, symbol, value) in kinds.Values.OrderBy(static k => k.Kind.Order).ThenBy(static k => k.Kind.Name, StringComparer.Ordinal).ThenBy(static k => k.Kind.Id, StringComparer.Ordinal))
        {
            var used = kind.ApplyParams.Concat(kind.IdleParams ?? []).ToList();
            int At(ConsumerParam p) => columns.FindIndex(c => c.TypeName == p.TypeName);
            if (!used.Any(p => p.Kind == ConsumerParamKind.Column && At(p) >= 0)) continue;
            var before = errors.Items.Count;
            if (used.FirstOrDefault(p => At(p) < 0) is { } missing)
                Error("TLGEN202", $"Kind '{kind.Id}' changes a component of '{name}' and also needs '{missing.TypeName.Replace("global::", "")}'; add a field of that type to '{name}', so that every value it depends on is worked out together.");
            if (kind.Group.Length != 0) Error("TLGEN202", $"Kind '{kind.Id}' is in the group '{kind.Group}'; grouped kinds can't be read on demand. Take it out of the group, or play its timelines on a PlaybackTable.");
            if (symbol is not null && !compilation.IsSymbolAccessibleWithin(symbol, compilation.Assembly)) Error("TLGEN202", $"Kind '{kind.Id}' changes a component of '{name}' but isn't visible here; make it public.");
            foreach (var p in used)
                if (At(p) is >= 0 and var c && columns[c].Lanes.FirstOrDefault(static l => l.Shape == LaneShape.Hidden) is { } hidden)
                    Error("TLGEN203", $"Component '{columns[c].TypeName.Replace("global::", "")}' of '{name}' holds '{hidden.Path.Replace("@", "")}' ({hidden.Type.Replace("global::", "")}), which can't be checked from here; make it a public or internal field of a number, bool, enum or struct type.");
            foreach (var (consumer, owner) in consumers)
                foreach (var feeder in consumer.Feeders)
                {
                    if (feeder.KindName != kind.Id) continue;
                    if (feeder.Method.Params.FirstOrDefault(static p => p.Kind is not (ConsumerParamKind.Frame or ConsumerParamKind.MarkerFrame or ConsumerParamKind.FoldFeed)) is { } entity)
                        Error("TLGEN204", $"'{feeder.ConsumerMetadata}.{feeder.MethodName}' feeds kind '{kind.Id}' from '{entity.TypeName.Replace("global::", "")}', which can change between ticks, so its value can't be worked out from time alone. Read that component in the kind's Apply instead, or play its timelines on a PlaybackTable.");
                    if (!owner.GetMembers(feeder.MethodName).Any(m => compilation.IsSymbolAccessibleWithin(m, compilation.Assembly)))
                        Error("TLGEN204", $"'{feeder.ConsumerMetadata}.{feeder.MethodName}' feeds kind '{kind.Id}' but isn't visible here; make it public.");
                }
            if (errors.Items.Count != before) continue;
            ulong writes = 0;
            foreach (var p in used) if (p.Kind == ConsumerParamKind.Column) writes |= 1ul << At(p);
            var sums = new List<OnDemandLane>();
            Spread(value, "", true, compilation, sums);
            var onRow = sums.Any(static l => l.Shape != LaneShape.Number || !l.Writable);
            if (onRow)
            {
                sums.Clear();
                if (kind.ApplyParams.All(static p => p.Kind == ConsumerParamKind.Column))
                    foreach (var p in kind.ApplyParams) sums.AddRange(columns[At(p)].Lanes.Where(static l => l.Shape == LaneShape.Number && l.Writable));
            }
            chosen.Add(new(kind.Derived == DerivedKind.None ? kind : kind with { TypeName = "global::TlOnDemand." + kind.Name }, writes, sums, onRow));
        }
        if (chosen.Count == 0 && errors.Items.Count == 0)
            Error("TLGEN205", $"[OnDemand] struct '{name}' holds no component that a [TlKind] in this project or its references changes; add the components your kinds' Apply takes by ref.");
        if (chosen.Count > 64) Error("TLGEN205", $"[OnDemand] struct '{name}' is changed by {chosen.Count} kinds; split it so that each has 64 or fewer.");
        return Row(chosen, consumers.ConvertAll(static c => c.Consumer));
    }

    static ITypeSymbol? ValueOf(INamedTypeSymbol consumer, KindDecl derived, KindContracts contracts)
        => consumer.GetMembers().OfType<IMethodSymbol>().Where(m => m.GetAttributes().Any(a => (Symbols.Same(a.AttributeClass, contracts.Feeds) || Symbols.Same(a.AttributeClass, contracts.Pulse))
            && a.ConstructorArguments.Length == 1 && a.ConstructorArguments[0].Value is INamedTypeSymbol fed && DerivedKinds.TemplateOf(fed, out var value) == derived.Derived && value is not null && Symbols.Name(value) == derived.ValueTypeName))
            .Select(static m => m.ReturnType).FirstOrDefault();

    static IEnumerable<INamedTypeSymbol> TimelineTypes(CSharpCompilation compilation, IAssemblySymbol core)
    {
        var assemblies = new List<IAssemblySymbol> { compilation.Assembly };
        foreach (var assembly in compilation.SourceModule.ReferencedAssemblySymbols)
            if (assembly.Modules.Any(m => m.ReferencedAssemblies.Any(r => r.Name == core.Name))) assemblies.Add(assembly);
        var open = new Stack<INamespaceOrTypeSymbol>(assemblies.Select(static a => a.GlobalNamespace));
        while (open.Count != 0)
            foreach (var member in open.Pop().GetMembers())
            {
                if (member is not INamespaceOrTypeSymbol inner) continue;
                open.Push(inner);
                if (inner is INamedTypeSymbol { IsGenericType: false } type) yield return type;
            }
    }

    static void Spread(ITypeSymbol type, string path, bool writable, CSharpCompilation compilation, List<OnDemandLane> lanes)
    {
        if (Keyword(type) is { } keyword) lanes.Add(new(path, keyword, keyword == "bool" ? LaneShape.Other : LaneShape.Number, writable));
        else if (type.TypeKind == TypeKind.Enum) lanes.Add(new(path, Symbols.Name(type), LaneShape.Choice, writable));
        else if (type.TypeKind != TypeKind.Struct || type.SpecialType != SpecialType.None) lanes.Add(new(path, Symbols.Name(type), LaneShape.Hidden, false));
        else
            foreach (var field in type.GetMembers().OfType<IFieldSymbol>())
            {
                if (field.IsStatic || field.IsConst) continue;
                var at = path.Length == 0 ? "@" + field.Name : path + ".@" + field.Name;
                if (field.IsFixedSizeBuffer || field.AssociatedSymbol is not null || !compilation.IsSymbolAccessibleWithin(field, compilation.Assembly))
                    lanes.Add(new(path.Length == 0 ? field.AssociatedSymbol?.Name ?? field.Name : path + "." + (field.AssociatedSymbol?.Name ?? field.Name), Symbols.Name(field.Type), LaneShape.Hidden, false));
                else Spread(field.Type, at, writable && !field.IsReadOnly, compilation, lanes);
            }
    }
}
