using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Tl.Gen.CSharp.Model;

namespace Tl.Gen.CSharp.Analysis;

internal enum LaneShape : byte { Number, Other, Choice, Hidden }

internal sealed record OnDemandLane(string Path, string Type, LaneShape Shape, bool Writable);

internal sealed record OnDemandColumn(string Name, string TypeName, IReadOnlyList<OnDemandLane> Lanes);

internal sealed record OnDemandKind(KindDecl Kind, ulong Writes, IReadOnlyList<OnDemandLane> Sums, bool OnRow, KindProof Proof);

internal sealed record OnDemandRow(string Namespace, string Name, string Id, SystemAssignment Assignment, IReadOnlyList<OnDemandColumn> Columns, IReadOnlyList<OnDemandKind> Kinds, string Known, IReadOnlyList<DeclarationDiagnostic> Diagnostics);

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
        OnDemandRow Row(IReadOnlyList<OnDemandKind> kinds, IReadOnlyList<SystemConsumer> consumers, string known = "")
            => new(space, type.Name, string.Concat(name.Select(static c => c == '_' ? "__" : char.IsLetterOrDigit(c) ? c.ToString() : "_")),
                new SystemAssignment(new SystemDecl(name, false, 0, fields), consumers, []), columns, kinds, known, errors.Items);
        if (!IsPartial(type) || type.ContainingType is not null || type.IsGenericType || type.IsRefLikeType || type.IsRecord || type.IsReadOnly || !type.IsUnmanagedType)
            Error("TLGEN201", $"[OnDemand] struct '{name}' must be a top-level partial struct, not a record or readonly, without type parameters or managed fields.");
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
        var kinds = new Dictionary<string, (KindDecl Kind, INamedTypeSymbol? Type)>(StringComparer.Ordinal);
        var consumers = new List<(SystemConsumer Consumer, INamedTypeSymbol Type)>();
        foreach (var candidate in TimelineTypes(compilation, contracts.Feeds.ContainingAssembly))
        {
            if (candidate.TypeKind == TypeKind.Struct && candidate.GetAttributes().Any(a => IsKindContract(contracts, a.AttributeClass))
                && KindOf(compilation, candidate, node)?.KindDecl is { } kind)
                kinds[kind.Id] = (kind, candidate);
            var feeder = candidate.GetMembers().OfType<IMethodSymbol>().FirstOrDefault(m => m.GetAttributes().Any(a => Symbols.Same(a.AttributeClass, contracts.Feeds) || Symbols.Same(a.AttributeClass, contracts.Pulse)));
            if (feeder is null || TrackOf(compilation, candidate, node)?.Consumer is not { } consumer || FeederOf(compilation, feeder, node) is not { Feeders: { } feeders } model) continue;
            consumers.Add((consumer with { Feeders = feeders }, candidate));
            foreach (var (derived, _) in model.Derived ?? [])
                if (!kinds.ContainsKey(derived.Id)) kinds[derived.Id] = (derived, null);
        }
        var chosen = new List<OnDemandKind>();
        IEnumerable<OnDemandLane> LanesOf(KindDecl kind, Effect effect)
        {
            var column = columns.First(c => c.TypeName == kind.ApplyParams[effect.Parameter].TypeName);
            return column.Lanes.Where(l => Prover.Covers("@" + column.Name + effect.Path, l.Path));
        }
        static string? Reader(KindDecl reads, KindDecl changes)
            => reads.ApplyParams.Concat(reads.IdleParams ?? []).FirstOrDefault(p => p.Kind != ConsumerParamKind.Column && changes.ApplyParams.Concat(changes.IdleParams ?? []).Any(c => c.Kind == ConsumerParamKind.Column && c.TypeName == p.TypeName))?.TypeName.Replace("global::", "");
        foreach (var (kind, symbol) in kinds.Values.OrderBy(static k => k.Kind.Order).ThenBy(static k => k.Kind.Name, StringComparer.Ordinal).ThenBy(static k => k.Kind.Id, StringComparer.Ordinal))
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
                if (p.Kind == ConsumerParamKind.Column && At(p) is >= 0 and var c && type.GetMembers(columns[c].Name).OfType<IFieldSymbol>().Any(static f => f.IsReadOnly))
                    Error("TLGEN201", $"[OnDemand] struct '{name}' field '{columns[c].Name}' is readonly, but kind '{kind.Id}' changes it; make it writable.");
            foreach (var (consumer, owner) in consumers)
                foreach (var feeder in consumer.Feeders)
                {
                    if (feeder.KindName != kind.Id) continue;
                    var method = feeder.ConsumerMetadata + "." + feeder.MethodName;
                    if (feeder.Method.Params.FirstOrDefault(static p => p.Kind is not (ConsumerParamKind.Frame or ConsumerParamKind.MarkerFrame or ConsumerParamKind.FoldFeed)) is { } entity)
                        Error("TLGEN204", $"'{method}' feeds kind '{kind.Id}' from '{entity.TypeName.Replace("global::", "")}', which can change between ticks, so its value can't be worked out from time alone. Read that component in the kind's Apply instead, or play its timelines on a PlaybackTable.");
                    if (!owner.GetMembers(feeder.MethodName).Any(m => compilation.IsSymbolAccessibleWithin(m, compilation.Assembly)))
                        Error("TLGEN204", $"'{method}' feeds kind '{kind.Id}' but isn't visible here; make it public.");
                    if (Purity.SourceOf(owner, compilation) is null)
                    {
                        if (!KindProof.Shipped(owner.ContainingAssembly)) Error("TLGEN204", $"'{method}' feeds kind '{kind.Id}' from '{owner.ContainingAssembly.Name}', whose code can't be checked from here. {Move()}");
                        continue;
                    }
                    var time = new Purity(compilation);
                    var parts = owner.AllInterfaces.Where(face => Symbols.Same(face.ContainingAssembly, contracts.Feeds.ContainingAssembly)).SelectMany(static face => face.TypeArguments).OfType<INamedTypeSymbol>().Append(owner)
                        .Where(part => Purity.SourceOf(part, compilation) is not null).SelectMany(part => part.AllInterfaces.Where(face => Symbols.Same(face.ContainingAssembly, contracts.Feeds.ContainingAssembly)).SelectMany(static face => face.GetMembers()).Select(part.FindImplementationForInterfaceMember))
                        .Concat(owner.GetMembers("Fold")).OfType<IMethodSymbol>().Where(part => Purity.SourceOf(part, compilation) is not null);
                    if (owner.AllInterfaces.Where(face => Symbols.Same(face.ContainingAssembly, contracts.Feeds.ContainingAssembly)).SelectMany(static face => face.TypeArguments).OfType<INamedTypeSymbol>().FirstOrDefault(part => Purity.SourceOf(part, compilation) is null && !KindProof.Shipped(part.ContainingAssembly) && part.AllInterfaces.Any(static face => face.Name == "IBlend")) is { } blends)
                    {
                        Error("TLGEN204", $"'{method}' feeds kind '{kind.Id}' and blends with '{blends.Name}' from '{blends.ContainingAssembly.Name}', whose code can't be checked from here. {Move()}");
                        continue;
                    }
                    if (!owner.GetMembers(feeder.MethodName).OfType<IMethodSymbol>().Concat(parts).All(time.Check))
                        Symbols.Error(errors, time.Where!, "TLGEN204", $"'{method}' feeds kind '{kind.Id}', but its value can't be worked out from time alone: {time.Why}. Change that, or play its timelines on a PlaybackTable.");
                }
            var proof = symbol is null ? KindProof.Derived(kind.Derived == DerivedKind.Sum) : Purity.SourceOf(symbol, compilation) is null && KindProof.Shipped(symbol.ContainingAssembly) ? KindProof.ShippedKind(kind.Id) : null;
            if (proof is null && Purity.SourceOf(symbol!, compilation) is null)
                Error("TLGEN206", $"Kind '{kind.Id}' is in '{symbol!.ContainingAssembly.Name}', whose code can't be checked from here. {Move()}");
            else if (proof is null)
            {
                var prover = new Prover(compilation);
                proof = prover.Kind(symbol!, kind.Each);
                if (proof is null) Refuse(prover.Where!, prover.Why!);
            }
            if (symbol is not null && ApplyLike(symbol, "Apply")!.Parameters[0].Type is var payload && (Overlap(payload) || payload.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)) Refuse(node, $"its value '{payload.Name}' is nullable or has fields that overlap");
            foreach (var p in used)
                if (p.Kind == ConsumerParamKind.Column && Overlap(type.GetMembers(columns[At(p)].Name).OfType<IFieldSymbol>().First().Type)) Refuse(node, $"it changes '{p.TypeName.Replace("global::", "").Split('.').Last()}', whose fields overlap");
            if (errors.Items.Count != before) continue;
            ulong writes = 0;
            foreach (var p in used) if (p.Kind == ConsumerParamKind.Column) writes |= 1ul << At(p);
            var onRow = kind.ApplyParams.All(static p => p.Kind == ConsumerParamKind.Column);
            var sums = new List<OnDemandLane>();
            foreach (var effect in proof!.Effects)
            {
                if (effect.Change != Change.Add) continue;
                var lanes = LanesOf(kind, effect).ToList();
                sums.AddRange(lanes.Except(sums).ToList());
                if (lanes.Count == 0) sums.Add(new(effect.Path.TrimStart('.'), "", LaneShape.Hidden, false));
            }
            if (sums.FirstOrDefault(static l => l.Shape != LaneShape.Number || !l.Writable) is { } hidden)
                Error("TLGEN203", $"Kind '{kind.Id}' adds to '{name}.{hidden.Path.Replace("@", "")}' ({hidden.Type.Replace("global::", "")}), which can't be added up from here; make it a public or internal number field.");
            if (!onRow && proof.Adds)
            {
                sums.Clear();
                Spread(ApplyLike(symbol!, "Apply")!.Parameters[0].Type, "", true, compilation, sums);
                sums.RemoveAll(l => !proof.Reads.Any(r => Prover.Covers(r, l.Path.Length == 0 ? "" : "." + l.Path)));
                if (sums.Count == 0 || sums.Any(static l => l.Shape != LaneShape.Number || !l.Writable)) Refuse(Purity.SourceOf(ApplyLike(symbol!, "Apply")!, compilation)!, "it also reads another component, and its value holds something other than public number fields, so many ticks can't be added up first");
                else if (!proof.Linear) Refuse(Purity.SourceOf(ApplyLike(symbol!, "Apply")!, compilation)!, "it also reads another component, and what it adds isn't its total, in the same number type, times something, so many ticks can't be added up first");
            }
            foreach (var earlier in chosen)
            {
                if (Reader(earlier.Kind, kind) is { } read) Refuse(node, $"it changes '{read}', which kind '{earlier.Kind.Id}' reads, so every tick depends on the one before");
                if (Reader(kind, earlier.Kind) is { } changed) Refuse(node, $"it reads '{changed}', which kind '{earlier.Kind.Id}' changes, so every tick depends on the one before");
                foreach (var mine in proof.Effects)
                    foreach (var other in earlier.Proof.Effects)
                        if ((proof.Adds && earlier.Proof.Adds ? mine.Change != other.Change || mine.Change == Change.Set : mine.Change == Change.Or && other.Change == Change.Add || mine.Change == Change.Add && other.Change == Change.Or) && LanesOf(kind, mine).Intersect(LanesOf(earlier.Kind, other)).FirstOrDefault() is { } both)
                            Refuse(node, $"it changes '{both.Path.Replace("@", "")}' in a different way from kind '{earlier.Kind.Id}', so their order on every tick matters");
            }
            if (errors.Items.Count != before) continue;
            chosen.Add(new(kind.Derived == DerivedKind.None ? kind : kind with { TypeName = "global::TlOnDemand." + kind.Name }, writes, sums, onRow, proof));

            string Move() => $"Declare '{name}' in the project that declares it, or play its timelines on a PlaybackTable.";
            void Refuse(SyntaxNode at, string why) => Symbols.Error(errors, at, "TLGEN206", $"Kind '{kind.Id}' can't be read on demand: {why}. Change that, or play the timelines that feed it on a PlaybackTable.");
        }
        if (chosen.Count == 0 && errors.Items.Count == 0)
            Error("TLGEN205", $"[OnDemand] struct '{name}' holds no component that a [TlKind] in this project or its references changes; add the components your kinds' Apply takes by ref.");
        if (chosen.Count > 64) Error("TLGEN205", $"[OnDemand] struct '{name}' is changed by {chosen.Count} kinds; split it so that each has 64 or fewer.");
        var named = type.GetAttributes().Where(static a => a.AttributeClass?.Name == "OnDemandAttribute").SelectMany(static a => a.ConstructorArguments).Where(static a => !a.IsNull).SelectMany(static a => a.Values).Select(static v => v.Value as string ?? "");
        return Row(chosen, consumers.ConvertAll(static c => c.Consumer), string.Join("\n", kinds.Keys.Concat(named).Distinct().OrderBy(static id => id, StringComparer.Ordinal)));
    }

    static bool Explicit(ITypeSymbol type)
        => type.OriginalDefinition is { MetadataToken: not 0 and var token, ContainingModule: { } module } && module.GetMetadata() is { } metadata
            && (metadata.GetMetadataReader().GetTypeDefinition((System.Reflection.Metadata.TypeDefinitionHandle)System.Reflection.Metadata.Ecma335.MetadataTokens.EntityHandle(token)).Attributes & System.Reflection.TypeAttributes.LayoutMask) == System.Reflection.TypeAttributes.ExplicitLayout;

    static bool Overlap(ITypeSymbol type)
        => type is INamedTypeSymbol { TypeKind: TypeKind.Struct, SpecialType: SpecialType.None } && (!Purity.Vector(type) && Explicit(type) || type.GetAttributes().Any(static a => a.AttributeClass?.Name == "StructLayoutAttribute" && a.ConstructorArguments.FirstOrDefault().Value is 2 or (short)2)
            || type.GetMembers().OfType<IFieldSymbol>().Any(static f => !f.IsStatic && Overlap(f.Type)));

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
                    lanes.Add(new((path.Length == 0 ? "@" : path + ".@") + (field.AssociatedSymbol?.Name ?? field.Name), Symbols.Name(field.Type), LaneShape.Hidden, false));
                else Spread(field.Type, at, writable && !field.IsReadOnly, compilation, lanes);
            }
    }
}
