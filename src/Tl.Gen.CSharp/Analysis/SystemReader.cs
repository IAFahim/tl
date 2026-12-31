using static Tl.Gen.CSharp.Model.ConsumerParamKind;
using static Tl.Gen.CSharp.Model.FeederTrigger;
using static Tl.Gen.CSharp.Analysis.Symbols;
using static Tl.Gen.CSharp.Model.ConsumerMethodKind;

namespace Tl.Gen.CSharp.Analysis;

internal static partial class SystemReader
{
    internal sealed record ContractSet(
        INamedTypeSymbol Track,
        INamedTypeSymbol Frame,
        INamedTypeSymbol Blend,
        INamedTypeSymbol Marker,
        INamedTypeSymbol MarkerFrame,
        INamedTypeSymbol Requests,
        INamedTypeSymbol Events,
        INamedTypeSymbol System,
        INamedTypeSymbol? TlFrame,
        INamedTypeSymbol? NoSettings);

    internal sealed record KindContracts(INamedTypeSymbol? TimelineKind, INamedTypeSymbol? TlKind, INamedTypeSymbol Feeds, INamedTypeSymbol Pulse);

    static bool IsKindContract(KindContracts contracts, ISymbol? attribute)
        => Same(attribute, contracts.TimelineKind) || Same(attribute, contracts.TlKind);

    static KindContracts? KindContractsOf(Compilation compilation)
    {
        var timelineKind = compilation.GetTypeByMetadataName("Tl.TimelineKindAttribute");
        var tlKind = compilation.GetTypeByMetadataName("Tl.TlKindAttribute");
        var feeds = compilation.GetTypeByMetadataName("Tl.FeedsAttribute");
        var pulse = compilation.GetTypeByMetadataName("Tl.PulseAttribute");
        return feeds is null || pulse is null || timelineKind is null && tlKind is null ? null : new KindContracts(timelineKind, tlKind, feeds, pulse);
    }

    internal static (IReadOnlyList<SystemDecl> Systems, IReadOnlyList<SystemAssignment> Assignments, IReadOnlyList<DeclarationDiagnostic> Diagnostics) Read(CSharpCompilation compilation, SystemDecl? auto = null, ISet<string>? members = null)
    {
        var ordered = Order(CollectModels(compilation), compilation, default);
        var (systems, assignments, diagnostics, _) = AssignModels(ordered, "", withAuto: false, auto, members);
        var list = new List<DeclarationDiagnostic>(diagnostics);
        Connections.Warn(compilation, list);
        return (systems, assignments, list);
    }

    internal static ContractSet? Contracts(Compilation compilation)
    {
        INamedTypeSymbol?[] types =
        [
            compilation.GetTypeByMetadataName("Tl.ITrack`2"),
            compilation.GetTypeByMetadataName("Tl.Frame`2"),
            compilation.GetTypeByMetadataName("Tl.IBlend`1"),
            compilation.GetTypeByMetadataName("Tl.IMarker`1"),
            compilation.GetTypeByMetadataName("Tl.MarkerFrame`1"),
            compilation.GetTypeByMetadataName("Tl.Requests"),
            compilation.GetTypeByMetadataName("Tl.Events`1"),
            compilation.GetTypeByMetadataName("Tl.TimelineSystemAttribute"),
            compilation.GetTypeByMetadataName("Tl.TimelineSystemMemberAttribute"),
        ];
        if (types.Any(static type => type is null)) return null;
        return new ContractSet(types[0]!, types[1]!, types[2]!, types[3]!, types[4]!, types[5]!, types[6]!, types[7]!,
            compilation.GetTypeByMetadataName("Tl.TlFrame`1"), compilation.GetTypeByMetadataName("Tl.TlNoSettings`1"));
    }

    static bool IsSystem(INamedTypeSymbol type, ContractSet contracts)
    {
        foreach (var attribute in type.GetAttributes())
            if (Same(attribute.AttributeClass?.OriginalDefinition, contracts.System))
                return true;
        return false;
    }

    static bool IsFrame(ITypeSymbol type, ContractSet contracts, ITypeSymbol track, ITypeSymbol clip, out bool tlFrame)
    {
        tlFrame = false;
        if (Same(type, contracts.Frame.Construct(track, clip))) return true;
        if (type is INamedTypeSymbol named && contracts.TlFrame is not null && contracts.NoSettings is not null
            && Same(named.OriginalDefinition, contracts.TlFrame) && named.TypeArguments.Length == 1
            && Same(named.TypeArguments[0], clip)
            && track is INamedTypeSymbol trackNamed && Same(trackNamed.OriginalDefinition, contracts.NoSettings)
            && trackNamed.TypeArguments.Length == 1 && Same(trackNamed.TypeArguments[0], clip))
        {
            tlFrame = true;
            return true;
        }
        return false;
    }

    static SystemDecl ReadSystem(INamedTypeSymbol type, SyntaxNode site, DiagnosticList diagnostics)
    {
        var name = Name(type);
        var fields = new List<SystemField>();
        if (type.TypeKind != TypeKind.Struct)
            Error(diagnostics, site, "TLGEN99", $"System '{name}' must be declared as a struct; systems own column spans by value.");
        if (!IsPartial(type))
            Error(diagnostics, site, "TLGEN99", $"System '{name}' must be partial; the generator adds the Run wrapper to it.");
        foreach (var member in type.GetMembers().OfType<IFieldSymbol>())
        {
            if (member.IsStatic || member.IsConst) continue;
            var fieldType = member.Type as INamedTypeSymbol;
            if (fieldType is not null && SpanKind(fieldType) is { } span)
            {
                fields.Add(new(member.Name, Name(fieldType), span, Name(fieldType.TypeArguments[0])));
                continue;
            }
            if (fieldType is not null && IsTl(fieldType, "Requests") && !fieldType.IsGenericType)
            {
                fields.Add(new(member.Name, Name(fieldType), SystemFieldKind.Requests, ""));
                continue;
            }
            if (fieldType is not null && IsTl(fieldType, "Events") && fieldType.IsGenericType && fieldType.TypeArguments.Length == 1)
            {
                fields.Add(new(member.Name, Name(fieldType), SystemFieldKind.Events, Name(fieldType.TypeArguments[0])));
                continue;
            }
            if (member.Type.IsUnmanagedType)
            {
                fields.Add(new(member.Name, Name(member.Type), SystemFieldKind.Context, Name(member.Type)));
                continue;
            }
            Error(diagnostics, Site(member, site), "TLGEN99", $"System '{name}' field '{member.Name}' has managed type '{Name(member.Type)}'; context fields must be unmanaged.");
        }
        for (var i = 0; i < fields.Count; i++)
            for (var k = 0; k < i; k++)
                if ((fields[i].Kind is SystemFieldKind.Column or SystemFieldKind.ColumnReadOnly)
                    && fields[i].Kind == fields[k].Kind
                    && fields[i].ElementTypeName == fields[k].ElementTypeName)
                    Error(diagnostics, site, "TLGEN99", $"System '{name}' has two '{fields[i].ElementTypeName}' columns; column element types must be distinct.");
        return new(Name(type), type.IsRefLikeType, StableKey(type), fields);
    }

    static bool IsPartial(INamedTypeSymbol type)
    {
        foreach (var reference in type.DeclaringSyntaxReferences)
            if (reference.GetSyntax() is TypeDeclarationSyntax syntax
                && syntax.Modifiers.Any(static modifier => modifier.IsKind(SyntaxKind.PartialKeyword)))
                return true;
        return false;
    }

    static SystemFieldKind? SpanKind(ITypeSymbol type)
        => type is INamedTypeSymbol { IsGenericType: true, TypeArguments.Length: 1 } named
        && named.ConstructedFrom.ContainingNamespace?.ToDisplayString() == "System"
        ? named.Name switch { "Span" => SystemFieldKind.Column, "ReadOnlySpan" => SystemFieldKind.ColumnReadOnly, _ => null }
        : null;

    static bool IsTl(INamedTypeSymbol type, string name)
        => type.Name == name && type.ConstructedFrom.ContainingNamespace?.ToDisplayString() == "Tl";

    static SystemConsumer? ReadConsumer(INamedTypeSymbol type, SyntaxNode site, ContractSet contracts, Compilation compilation)
    {
        var name = Name(type);
        var local = new DiagnosticList(compilation);
        void Err(string code, string message) => Error(local, site, code, message);
        ITypeSymbol? track = null, clip = null, marker = null;
        var blendable = false;
        foreach (var face in type.AllInterfaces)
        {
            if (Same(face.OriginalDefinition, contracts.Track))
            {
                track = face.TypeArguments[0];
                clip = face.TypeArguments[1];
                if (!track.IsUnmanagedType || !clip.IsUnmanagedType)
                    Err("TLGEN93", $"Consumer '{name}' track and clip types must be unmanaged.");
            }
            if (Same(face.OriginalDefinition, contracts.Marker))
            {
                marker = face.TypeArguments[0];
                if (!marker.IsUnmanagedType) Err("TLGEN93", $"Consumer '{name}' marker type must be unmanaged.");
            }
        }
        if (track is INamedTypeSymbol trackNamed && clip is not null)
            blendable = trackNamed.AllInterfaces.Any(blend => Same(blend.OriginalDefinition, contracts.Blend) && blend.TypeArguments.Length == 1 && Same(blend.TypeArguments[0], clip));
        if (track is null && marker is null) return null;
        if (track is not null && marker is not null)
        {
            Err("TLGEN99", $"Consumer '{name}' implements both ITrack and IMarker; a consumer is either a pair consumer or a marker consumer.");
            return new(name, Name(track), Name(clip!), "", true, false, 0, MemberSystems(type), [], local.Items);
        }
        var members = MemberSystems(type);
        var methods = new List<ConsumerMethod>();
        var foldTypes = new List<string>();
        var foldSizes = new List<int>();
        var fold = track is null ? null : ReadFold(type, site, contracts, track, clip!, local, foldTypes, foldSizes);
        if (fold is not null) methods.Add(fold);
        if (track is not null)
        {
            foreach (var kind in new[] { ExecuteActive, OnClipStart, OnClipEnd })
                if (ReadEvent(type, kind, site, contracts, track, clip!, local) is { } events)
                    methods.Add(events);
        }
        foreach (var removed in new[] { "ExecuteBatch", "OnMarker" })
            if (HasMethod(type, removed)) RemovedConsumer(type, removed, site, local);
        if (fold is not null && !HasFeederMethods(type)) RemovedConsumer(type, "Fold", site, local);
        if (methods.Count == 0 && local.Items.Count == 0 && !HasFeederMethods(type) && !HasMethod(type, "OnClipStart") && !HasMethod(type, "OnClipEnd"))
            Err("TLGEN99", $"Consumer '{name}' declares no readable consumer method; add an event-only clip hook or a [Feeds]/[Pulse] method.");
        var key = track is null ? StableKey(marker!) : StablePairKey(track, clip!);
        return new(name, track is null ? "" : Name(track), clip is null ? "" : Name(clip), marker is null ? "" : Name(marker), marker is not null, blendable, key, members, methods, local.Items) { ClipBlendable = ClipBlends(type, contracts), Layout = StructShape.Of(track ?? marker!, clip) };
    }

    internal static bool ClipBlends(INamedTypeSymbol type, ContractSet? contracts)
        => contracts is not null && type.AllInterfaces.FirstOrDefault(face => Same(face.OriginalDefinition, contracts.Track)) is { } pair
        && Same(pair.TypeArguments[0].OriginalDefinition, contracts.NoSettings)
        && pair.TypeArguments[1].AllInterfaces.Any(blend => Same(blend.OriginalDefinition, contracts.Blend) && Same(blend.TypeArguments[0], pair.TypeArguments[1]));

    static bool HasFeederMethods(INamedTypeSymbol type) => type.GetMembers().Any(TypeAnalyzer.Feeds);

    static string MetadataName(INamedTypeSymbol type)
    {
        if (type.ContainingType is { } outer) return MetadataName(outer) + "+" + type.Name;
        return type.ContainingNamespace is { IsGlobalNamespace: false } space ? space.ToDisplayString() + "." + type.Name : type.Name;
    }

    static int NamedInt(AttributeData attribute, string name)
    {
        foreach (var pair in attribute.NamedArguments)
            if (pair.Key == name && pair.Value.Value is not null) return Convert.ToInt32(pair.Value.Value);
        return 0;
    }

    static string NamedString(AttributeData attribute, string name)
    {
        foreach (var pair in attribute.NamedArguments)
            if (pair.Key == name && pair.Value.Value is string text) return text;
        return "";
    }

    static List<FeederDecl> ReadFeeders(INamedTypeSymbol type, SyntaxNode site, ContractSet contracts, KindContracts kc, ITypeSymbol? track, ITypeSymbol? clip, ITypeSymbol? marker, List<string> foldTypes, DiagnosticList diagnostics, Compilation compilation, Dictionary<string, (INamedTypeSymbol Type, SyntaxNode Site)> foreign, Dictionary<string, (KindDecl Kind, DeclarationDiagnostic Site)> derived)
    {
        var result = new List<FeederDecl>();
        var assembly = compilation.Assembly;
        var name = Name(type);
        foreach (var method in type.GetMembers().OfType<IMethodSymbol>())
        {
            AttributeData? attribute = null;
            var isPulse = false;
            foreach (var candidate in method.GetAttributes())
            {
                if (Same(candidate.AttributeClass, kc.Feeds)) attribute = candidate;
                if (Same(candidate.AttributeClass, kc.Pulse)) { attribute = candidate; isPulse = true; }
            }
            if (attribute is null) continue;
            var where = Site(method, site);
            var label = isPulse ? "Pulse" : "Feeds";
            if (!method.IsStatic || method.ReturnsVoid || method.Arity != 0 || method.DeclaredAccessibility != Accessibility.Public && !SymbolEqualityComparer.Default.Equals(method.ContainingAssembly, type.ContainingAssembly))
            {
                Error(diagnostics, where, "TLGEN100", $"Consumer '{name}' [{label}] method '{method.Name}' must be a non-generic static method that returns the kind value.");
                continue;
            }
            if (attribute.ConstructorArguments.Length != 1 || attribute.ConstructorArguments[0].Value is not INamedTypeSymbol kindType)
            {
                Error(diagnostics, where, "TLGEN100", $"Consumer '{name}' [{label}] on '{method.Name}' needs typeof(<kind>).");
                continue;
            }
            var on = isPulse ? NamedInt(attribute, "On") : -1;
            var trigger = !isPulse ? Span : on switch { 0 => Start, 1 => End, _ => Marker };
            if (trigger == Marker ? marker is null : track is null)
            {
                Error(diagnostics, where, "TLGEN101", $"Consumer '{name}' '{method.Name}': {(trigger == Marker ? "On = Marker needs a consumer that implements IMarker<T>" : "[Feeds]/[Pulse] on a clip needs a consumer that implements ITrack<TTrack, TClip>")}.");
                continue;
            }
            if (!method.ReturnType.IsUnmanagedType)
            {
                Error(diagnostics, where, "TLGEN100", $"Consumer '{name}' '{method.Name}' returns managed type '{Name(method.ReturnType)}'; kind values are unmanaged.");
                continue;
            }
            var parameters = new List<ConsumerParam>();
            var index = 0;
            var ok = true;
            if (trigger == Marker)
            {
                var frame = contracts.MarkerFrame.Construct(marker!);
                if (method.Parameters.Length > 0 && method.Parameters[0].RefKind == RefKind.In && Same(method.Parameters[0].Type, frame))
                {
                    parameters.Add(new(method.Parameters[0].Name, Name(frame), "in ", MarkerFrame, -1));
                    index = 1;
                }
            }
            else
            {
                var frame = contracts.Frame.Construct(track!, clip!);
                if (method.Parameters.Length > 0 && method.Parameters[0].RefKind == RefKind.In && IsFrame(method.Parameters[0].Type, contracts, track!, clip!, out var tlFrame))
                {
                    parameters.Add(new(method.Parameters[0].Name, tlFrame ? Name(method.Parameters[0].Type) : Name(frame), "in ", Frame, -1));
                    index = 1;
                }
                var feed = 0;
                while (index < method.Parameters.Length && feed < foldTypes.Count
                    && method.Parameters[index].RefKind == RefKind.In
                    && string.Equals(Name(method.Parameters[index].Type), foldTypes[feed], StringComparison.Ordinal))
                {
                    parameters.Add(new(method.Parameters[index].Name, foldTypes[feed], "in ", FoldFeed, feed));
                    index++;
                    feed++;
                }
            }
            for (; index < method.Parameters.Length && ok; index++)
            {
                if (!BindValue(type, method.Name, method.Parameters[index], contracts, diagnostics, site, out var bound)) { ok = false; break; }
                if (bound.Kind is Requests or Events)
                {
                    Error(diagnostics, where, "TLGEN100", $"Consumer '{name}' '{method.Name}' takes {bound.Kind}; feeders are pure and return a value, so they take only the frame, folds, columns and context.");
                    ok = false;
                    break;
                }
                parameters.Add(bound);
            }
            if (!ok) continue;
            if (!CheckColumns(type, method.Name, parameters, diagnostics, site)) continue;
            var kindName = StableName(kindType);
            if (DerivedKinds.TemplateOf(kindType, out var value) is var template and not DerivedKind.None)
            {
                var decl = DerivedKinds.Build(kindType, template, value, where, diagnostics);
                kindName = decl.Id;
                if (!derived.ContainsKey(kindName)) derived[kindName] = (decl, diagnostics.Site(where));
            }
            else if (NewStyle.IsForeignKind(kindType, assembly) && !foreign.ContainsKey(Name(kindType))) foreign[Name(kindType)] = (kindType, site);
            var feeder = new FeederDecl(kindName, trigger, method.Name, MetadataName(type), Name(method.ReturnType), new(Feeder, parameters, [.. foldTypes], []));
            result.Add(feeder with { FlagRead = FlagReadOf(type, method, feeder, compilation), Pure = IsPureFeeder(type, method, contracts, compilation) });
        }
        return result;
    }

    internal static string FlagReadOf(INamedTypeSymbol type, IMethodSymbol method, FeederDecl feeder, Compilation compilation)
    {
        if (feeder.Trigger is not (Span or Start or End)) return "";
        var read = FlagRead(method, feeder.Method.Params.Count > 0 && feeder.Method.Params[0].Kind == Frame, compilation);
        if (read.Length == 0 && feeder.Method.Params.Any(static p => p.Kind == FoldFeed) && type.GetMembers("Fold").OfType<IMethodSymbol>().FirstOrDefault(static m => m.IsStatic && m.ReturnsVoid && m.Arity == 0 && m.Parameters.Length > 0) is { } fold && FlagRead(fold, true, compilation) is { Length: > 0 } folded)
            read = "takes a fold whose Fold " + folded;
        return read;
    }

    static string FlagRead(IMethodSymbol method, bool framed, Compilation compilation)
    {
        if (method.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is not MethodDeclarationSyntax syntax || !compilation.ContainsSyntaxTree(syntax.SyntaxTree) || ((SyntaxNode?)syntax.Body ?? syntax.ExpressionBody) is not { } body) return "has no source body";
        var model = compilation.GetSemanticModel(syntax.SyntaxTree);
        var ids = body.DescendantNodes().OfType<IdentifierNameSyntax>().ToList();
        foreach (var id in ids)
            if (model.GetSymbolInfo(id).Symbol is IFieldSymbol { Name: "Synthetic" or "Interrupted", ContainingType: { Name: "FrameFlags", ContainingNamespace.Name: "Tl" } } flag) return "reads FrameFlags." + flag.Name;
        var frame = framed && method.Parameters.Length > 0 ? method.Parameters[0] : null;
        foreach (var id in ids)
        {
            if (frame is null || !SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(id).Symbol, frame)) continue;
            var access = id.Parent is MemberAccessExpressionSyntax a && a.Expression == id ? a : null;
            var member = access?.Name.Identifier.ValueText ?? "";
            if (member is "Clip" or "Track" or "Tick" or "TimelineTick" or "ClipLength" or "WithinClip" or "TrackIndex" or "Direction" or "IsBackward" or "Progress") continue;
            if (member == "Has" && access!.Parent is InvocationExpressionSyntax { ArgumentList.Arguments.Count: 1 } call
                && model.GetConstantValue(call.ArgumentList.Arguments[0].Expression) is { HasValue: true, Value: { } value } && (Convert.ToInt64(value) & 0x300) == 0) continue;
            return member.Length == 0 ? $"passes '{frame.Name}' on whole" : $"reads {frame.Name}.{member}";
        }
        return "";
    }

    static KindDecl? ReadKind(INamedTypeSymbol type, SyntaxNode site, KindContracts kc, ContractSet contracts, DiagnosticList diagnostics, Compilation compilation)
    {
        AttributeData? attribute = null;
        foreach (var candidate in type.GetAttributes())
            if (IsKindContract(kc, candidate.AttributeClass)) attribute = candidate;
        if (attribute is null) return null;
        var name = Name(type);
        if (type.TypeKind != TypeKind.Struct)
        {
            Error(diagnostics, site, "TLGEN102", $"Kind '{name}' must be a struct.");
            return null;
        }
        var apply = ApplyLike(type, "Apply");
        if (apply is null || apply.Parameters.Length == 0 || apply.Parameters[0].RefKind != RefKind.In || !apply.Parameters[0].Type.IsUnmanagedType)
        {
            Error(diagnostics, site, "TLGEN102", $"Kind '{name}' needs public static void Apply(in <value> total, ...) with an unmanaged value type.");
            return null;
        }
        var value = apply.Parameters[0].Type;
        var each = NamedInt(attribute, "Mode") == 1;
        IMethodSymbol? combine = null;
        if (!each)
        {
            combine = type.GetMembers("Combine").OfType<IMethodSymbol>().FirstOrDefault(static m => m.IsStatic && m.ReturnsVoid && m.Arity == 0);
            if (combine is null || combine.Parameters.Length != 2 || combine.Parameters[0].RefKind != RefKind.Ref || combine.Parameters[1].RefKind != RefKind.In
                || !Same(combine.Parameters[0].Type, value) || !Same(combine.Parameters[1].Type, value))
            {
                Error(diagnostics, site, "TLGEN102", $"Kind '{name}' combines entries: add public static void Combine(ref {Name(value)} total, in {Name(value)} next), or set Mode = KindMode.Each.");
                return null;
            }
        }
        bool BindParams(string method, IMethodSymbol sym, int start, List<ConsumerParam> dst)
        {
            for (var i = start; i < sym.Parameters.Length; i++)
            {
                if (!BindValue(type, method, sym.Parameters[i], contracts, diagnostics, site, out var bound)) return false;
                if (bound.Kind is Requests or Events)
                {
                    Error(diagnostics, site, "TLGEN102", $"Kind '{name}' {method} takes {bound.Kind}; kinds apply to columns and context only.");
                    return false;
                }
                dst.Add(bound);
            }
            return true;
        }
        var parameters = new List<ConsumerParam>();
        if (!BindParams("Apply", apply, 1, parameters)) return null;
        var group = NamedString(attribute, "Group");
        var monoid = NamedInt(attribute, "Combine");
        var lanes = new List<LaneField>();
        var invalid = monoid == 0 ? "" : each ? "Mode is Each" : group.Length > 0 ? "it has a Group" : LaneFieldsOf(value, monoid, NamedString(attribute, "Priority"), lanes);
        if (invalid.Length > 0)
        {
            Error(diagnostics, site, "TLGEN116", $"Kind '{name}' declares Combine = {MonoidName(monoid)}, but {invalid}. Sum takes numeric fields, Max and Min integer fields, Or integer or bool fields, all public and writable; Pick names an integer field of the value with Priority.");
            return null;
        }
        var sets = NamedInt(attribute, "Sets") == 1;
        if (sets && (group.Length > 0 || NamedInt(attribute, "Accepts") != 0))
        {
            Error(diagnostics, site, "TLGEN118", $"Kind '{name}' declares Sets, which needs a kind that accepts only spans and has no Group: going back it shows the tick before, and a pulse has to be undone on its own tick.");
            return null;
        }
        List<ConsumerParam>? idleParams = null;
        var idle = ApplyLike(type, "Idle");
        if (sets && (Keeps(apply) ?? Keeps(idle)) is { } kept)
        {
            Error(diagnostics, site, "TLGEN118", $"Kind '{name}' declares Sets, but '{kept}' depends on the value it had before, so it can't go back. Set it from the total alone, or take Sets away and multiply by frame.Direction in the clip. If it already comes from the total alone, work it out in a local first.");
            return null;
        }
        if (idle is not null)
        {
            if (group.Length > 0 || NamedInt(attribute, "Accepts") == 1)
            {
                Error(diagnostics, site, "TLGEN102", $"Kind '{name}' declares Idle, which needs a kind that accepts spans and has no Group; a pulse leaves nothing to be idle after, and a group row is shared with other kinds.");
                return null;
            }
            idleParams = [];
            if (!BindParams("Idle", idle, 0, idleParams)) return null;
        }
        return new(type.Name, name, Name(value), each, NamedInt(attribute, "Accepts"), NamedInt(attribute, "Order"), group, parameters, MemberSystems(type)) { Id = StableName(type), IdleParams = idleParams, Sets = sets, Steady = sets && Steady(apply), Associative = NamedInt(attribute, "Associative") == 1 || monoid != 0, Monoid = monoid, LaneFields = lanes, Linear = Plain(apply, apply.Parameters[0], true, compilation), Adds = combine is not null && Plain(combine, combine.Parameters[1], false, compilation), Lanes = LaneBody.Of(apply, compilation), InTurn = !IsPure(apply, compilation) || idle is not null && !IsPure(idle, compilation) };
    }

    static string? Keeps(IMethodSymbol? method)
    {
        var set = new List<string>();
        foreach (var node in method?.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax().DescendantNodes() ?? [])
        {
            var (target, right) = node switch
            {
                AssignmentExpressionSyntax a => (a.Left, a.IsKind(SyntaxKind.SimpleAssignmentExpression) ? a.Right : null),
                PrefixUnaryExpressionSyntax p when p.IsKind(SyntaxKind.PreIncrementExpression) || p.IsKind(SyntaxKind.PreDecrementExpression) => (p.Operand, null),
                PostfixUnaryExpressionSyntax p when p.IsKind(SyntaxKind.PostIncrementExpression) || p.IsKind(SyntaxKind.PostDecrementExpression) => (p.Operand, null),
                _ => default((ExpressionSyntax?, ExpressionSyntax?)),
            };
            var path = target?.ToString() ?? "";
            if (!method!.Parameters.Any(p => p.RefKind == RefKind.Ref && (path == p.Name || path.StartsWith(p.Name + ".", StringComparison.Ordinal))) || set.Any(s => path == s || path.StartsWith(s + ".", StringComparison.Ordinal))) continue;
            if (right is null || right.DescendantNodesAndSelf().Any(e => e.Kind() is SyntaxKind.AddExpression or SyntaxKind.SubtractExpression or SyntaxKind.MultiplyExpression or SyntaxKind.DivideExpression && e.DescendantNodes().Any(n => n.ToString() == path && n.Parent is not MemberAccessExpressionSyntax))) return path;
            set.Add(path);
        }
        return null;
    }

    static bool Steady(IMethodSymbol apply)
    {
        if (apply.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is not MethodDeclarationSyntax syntax) return false;
        var sets = syntax.Body?.Statements.Select(static s => (s as ExpressionStatementSyntax)?.Expression) ?? [syntax.ExpressionBody?.Expression];
        return sets.All(e => e is AssignmentExpressionSyntax set && set.IsKind(SyntaxKind.SimpleAssignmentExpression)
            && !set.Right.DescendantNodesAndSelf().Any(n => n is AssignmentExpressionSyntax || n is IdentifierNameSyntax id && apply.Parameters.Any(p => p.RefKind == RefKind.Ref && p.Name == id.Identifier.ValueText)));
    }

    static bool Plain(IMethodSymbol method, IParameterSymbol value, bool either, Compilation compilation)
    {
        if (compilation.Options is CSharpCompilationOptions { CheckOverflow: true } || value.Type.SpecialType is not (SpecialType.System_Int32 or SpecialType.System_UInt32)) return false;
        if (method.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is not MethodDeclarationSyntax syntax || !compilation.ContainsSyntaxTree(syntax.SyntaxTree)) return false;
        var body = syntax.ExpressionBody?.Expression ?? (syntax.Body is { Statements.Count: 1 } block && block.Statements[0] is ExpressionStatementSyntax only ? only.Expression : null);
        if (body is not AssignmentExpressionSyntax set || !(set.IsKind(SyntaxKind.AddAssignmentExpression) || either && set.IsKind(SyntaxKind.SubtractAssignmentExpression))) return false;
        var path = new Stack<string>();
        var left = set.Left;
        for (; left is MemberAccessExpressionSyntax access; left = access.Expression) path.Push(access.Name.Identifier.ValueText);
        if (left is not IdentifierNameSyntax root || set.Right is not IdentifierNameSyntax added || added.Identifier.ValueText != value.Name) return false;
        var type = method.Parameters.FirstOrDefault(p => p.Name == root.Identifier.ValueText && p.RefKind == RefKind.Ref)?.Type;
        while (type is not null && path.Count > 0)
            type = type.GetMembers(path.Pop()).OfType<IFieldSymbol>().FirstOrDefault(static f => !f.IsStatic && !f.IsVolatile)?.Type;
        return type is not null && Same(type, value.Type);
    }

    internal static string MonoidName(int monoid) => monoid switch { 1 => "Sum", 2 => "Max", 3 => "Min", 4 => "Or", 5 => "Pick", _ => "Custom" };

    static string LaneFieldsOf(ITypeSymbol value, int monoid, string priority, List<LaneField> lanes)
    {
        if (monoid == 5)
        {
            var field = value.GetMembers(priority).OfType<IFieldSymbol>().FirstOrDefault(static f => !f.IsStatic);
            var type = field is null ? null : Keyword(field.Type);
            if (priority.Length == 0 || field is null || type is null or "float" or "double" or "bool" or "long" or "ulong" || field.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal))
                return $"'{Name(value)}' has no public integer field named by Priority ('{priority}') of at most 32 bits";
            lanes.Add(new LaneField("@" + priority, type));
            return Flatten(value, "", lanes) ? "" : $"'{Name(value)}' is not a struct of public writable primitive fields";
        }
        if (monoid is < 1 or > 4) return "the value is not a known Combine";
        if (!Flatten(value, "", lanes)) return $"'{Name(value)}' is not a primitive or a struct of public writable primitive fields";
        foreach (var lane in lanes)
            if (lane.Type == "bool" ? monoid != 4 : (lane.Type is "float" or "double") && monoid != 1)
                return lane.Path.Length == 0 ? $"its value is {lane.Type}" : $"field '{lane.Path.Replace("@", "")}' is {lane.Type}";
        return "";
    }

    static string? Keyword(ITypeSymbol type) => type.SpecialType switch
    {
        SpecialType.System_SByte => "sbyte", SpecialType.System_Byte => "byte", SpecialType.System_Int16 => "short", SpecialType.System_UInt16 => "ushort",
        SpecialType.System_Int32 => "int", SpecialType.System_UInt32 => "uint", SpecialType.System_Int64 => "long", SpecialType.System_UInt64 => "ulong",
        SpecialType.System_Single => "float", SpecialType.System_Double => "double", SpecialType.System_Boolean => "bool", _ => null,
    };

    static bool Flatten(ITypeSymbol type, string path, List<LaneField> lanes)
    {
        if (Keyword(type) is { } keyword)
        {
            lanes.Add(new LaneField(path, keyword));
            return true;
        }
        if (type.TypeKind != TypeKind.Struct) return false;
        var any = false;
        foreach (var field in type.GetMembers().OfType<IFieldSymbol>())
        {
            if (field.IsStatic || field.IsConst) continue;
            if (field.IsReadOnly || field.IsImplicitlyDeclared || field.IsFixedSizeBuffer || field.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal)
                || !Flatten(field.Type, path.Length == 0 ? "@" + field.Name : path + ".@" + field.Name, lanes)) return false;
            any = true;
        }
        return any;
    }

    static KindDecl? ReadForeignKind(INamedTypeSymbol type, SyntaxNode site, DiagnosticList diagnostics)
    {
        AttributeData? attribute = null;
        foreach (var candidate in type.GetAttributes())
            if (NewStyle.IsKindAttribute(candidate.AttributeClass)) attribute = candidate;
        var apply = ApplyLike(type, "Apply");
        if (attribute is null || type.TypeKind != TypeKind.Struct || apply is null || apply.Parameters.Length == 0 || !apply.Parameters[0].Type.IsUnmanagedType)
        {
            Error(diagnostics, site, "TLGEN102", $"Kind '{Name(type)}' from assembly '{type.ContainingAssembly?.Name}' needs public static void Apply(in <value> total, ...) with an unmanaged value type.");
            return null;
        }
        var group = NamedString(attribute, "Group");
        return new(type.Name, Name(type), Name(apply.Parameters[0].Type), NamedInt(attribute, "Mode") == 1, NamedInt(attribute, "Accepts"), NamedInt(attribute, "Order"), group, [], []) { Foreign = true, Sets = NamedInt(attribute, "Sets") == 1, Id = StableName(type) };
    }

    static IReadOnlyList<SystemAssignment> AssignKinds(IReadOnlyList<SystemDecl> systems, IReadOnlyList<SystemAssignment> assignments, List<KindDecl> kinds, IReadOnlyDictionary<string, DeclarationDiagnostic> kindSites, IReadOnlyDictionary<string, DeclarationDiagnostic> consumerSites, List<DeclarationDiagnostic> diagnostics)
    {
        var byName = new Dictionary<string, KindDecl>(StringComparer.Ordinal);
        foreach (var kind in kinds)
        {
            if (byName.ContainsKey(kind.Id)) Error(diagnostics, kindSites[kind.TypeName], "TLGEN102", $"Kind '{kind.Id}' is declared twice; Tl identifies kinds by full type name, so rename one or move it to another namespace.");
            else byName[kind.Id] = kind;
        }
        foreach (var assignment in assignments)
            foreach (var consumer in assignment.Consumers)
                foreach (var feeder in consumer.Feeders)
                {
                    if (!byName.TryGetValue(feeder.KindName, out var kind))
                    {
                        Error(diagnostics, consumerSites[consumer.ConsumerTypeName], "TLGEN103", $"Consumer '{consumer.ConsumerTypeName}' '{feeder.MethodName}' feeds '{feeder.KindName}', which is not a [TimelineKind] struct.");
                        continue;
                    }
                    if (kind.Accepts == 0 && feeder.Trigger != Span || kind.Accepts == 1 && feeder.Trigger == Span)
                        Error(diagnostics, consumerSites[consumer.ConsumerTypeName], "TLGEN106", $"Consumer '{consumer.ConsumerTypeName}' '{feeder.MethodName}' {(feeder.Trigger == Span ? "feeds spans" : "raises pulses")}, but kind '{kind.Name}' accepts {(kind.Accepts == 0 ? "spans only; set Accepts = KindEntries.Both or Pulses" : "pulses only; use [Pulse]")}.");
                    if (!string.Equals(kind.ValueTypeName, feeder.ValueTypeName, StringComparison.Ordinal))
                        Error(diagnostics, consumerSites[consumer.ConsumerTypeName], "TLGEN104", $"Consumer '{consumer.ConsumerTypeName}' '{feeder.MethodName}' returns '{feeder.ValueTypeName}', but kind '{kind.Name}' takes '{kind.ValueTypeName}'.");
                }
        var perSystem = new Dictionary<string, List<KindDecl>>(StringComparer.Ordinal);
        foreach (var system in systems) perSystem[system.TypeName] = new List<KindDecl>();
        foreach (var kind in byName.Values.OrderBy(static k => k.Order).ThenBy(static k => k.Name, StringComparer.Ordinal).ThenBy(static k => k.Id, StringComparer.Ordinal))
        {
            var site = kindSites[kind.TypeName];
            var fed = assignments.Where(a => a.Consumers.Any(c => c.Feeders.Any(f => f.KindName == kind.Id))).ToList();
            var applyMethods = new List<ConsumerMethod> { new(ExecuteActive, kind.ApplyParams, [], []) };
            if (kind.IdleParams is not null) applyMethods.Add(new(ExecuteActive, kind.IdleParams, [], []));
            var apply = new SystemConsumer(kind.TypeName, "", "", "", false, false, 0, kind.MemberSystems, applyMethods, []);
            SystemDecl? chosen = null;
            if (fed.Count > 1)
            {
                Error(diagnostics, site, "TLGEN105", $"Kind '{kind.Name}' is fed by consumers in {fed.Count} systems ({string.Join(", ", fed.Select(static a => a.System.TypeName))}); a kind belongs to exactly one system.");
                continue;
            }
            if (kind.Foreign)
            {
                if (fed.Count == 1) perSystem[fed[0].System.TypeName].Add(kind);
                continue;
            }
            if (fed.Count == 1) chosen = fed[0].System;
            else
            {
                var fitting = systems.Where(s => Fits(s, apply) && (kind.MemberSystems.Count == 0 || kind.MemberSystems.Contains(s.TypeName, StringComparer.Ordinal))).ToList();
                if (fitting.Count == 1) chosen = fitting[0];
                else
                {
                    Error(diagnostics, site, "TLGEN105", fitting.Count == 0
                        ? $"Kind '{kind.Name}' fits no system; its Apply or Idle needs {(FirstMissingParam(apply, systems) is { } m ? $"{m.Kind} '{m.Type}'" : "columns no system provides")}."
                        : $"Kind '{kind.Name}' fits {fitting.Count} systems; add [TimelineSystemMember(typeof(...))] to pick one.");
                    continue;
                }
            }
            if (!Fits(chosen, apply))
            {
                var missing = FirstMissingParam(apply, [chosen]);
                Error(diagnostics, site, "TLGEN105", $"Kind '{kind.Name}' is fed in system '{chosen.TypeName}', but its Apply or Idle needs {(missing is { } x ? $"{x.Kind} '{x.Type}'" : "columns")} that system does not provide.");
                continue;
            }
            perSystem[chosen.TypeName].Add(kind);
        }
        return assignments.Select(a =>
        {
            var parallel = a.Parallel;
            foreach (var kind in perSystem[a.System.TypeName])
            {
                var offending = RefContext(a.System, kind.ApplyParams.Concat(kind.IdleParams ?? []));
                if (offending is null) continue;
                if (parallel) Error(diagnostics, kindSites[kind.TypeName], "TLGEN107", $"System '{a.System.TypeName}' kind '{kind.TypeName}' parameter '{offending.Value.Item1}' ({offending.Value.Item2}) takes context by ref; parallel Run not emitted, runs sequentially.");
                parallel = false;
                break;
            }
            var routed = new List<KindDecl>();
            int precombined = 0, inferred = perSystem[a.System.TypeName].Count(static k => k.Associative);
            foreach (var kind in perSystem[a.System.TypeName]) routed.Add(Listing(Route(kind, a, kindSites, diagnostics, ref kind.Inferred ? ref inferred : ref precombined), a));
            return a with { Kinds = routed, Parallel = parallel };
        }).ToList();
    }

    static KindDecl Listing(KindDecl kind, SystemAssignment a)
    {
        if (kind.Foreign) return kind;
        var feeders = a.Consumers.SelectMany(static c => c.Feeders).Where(f => f.KindName == kind.Id).ToList();
        var spans = feeders.Where(static f => f.Trigger == Span).ToList();
        var pulses = feeders.Where(static f => f.Trigger != Span).ToList();
        bool Tables(FeederDecl f) => !kind.MayBeNull && f.Pure && f.FlagRead.Length == 0 && f.Method.Params.All(static p => p.Kind is (Frame or MarkerFrame or FoldFeed));
        var listed = spans.Count > 0 && !kind.Precombined && spans.All(Tables);
        return kind with
        {
            Listed = listed,
            Cued = spans.Count > 0 && !kind.Precombined && !listed,
            ListedPulses = pulses.Count > 0 && !kind.PrecombinedPulses && pulses.All(Tables),
            TakesRef = RefContext(a.System, kind.ApplyParams.Concat(kind.IdleParams ?? [])) is not null,
        };
    }

    static KindDecl Route(KindDecl kind, SystemAssignment a, IReadOnlyDictionary<string, DeclarationDiagnostic> kindSites, List<DeclarationDiagnostic> diagnostics, ref int precombined)
    {
        if (kind.Foreign) return kind;
        if (kind.Associative || kind.Inferred)
        {
            var spans = a.Consumers.SelectMany(static c => c.Feeders).Where(f => f.KindName == kind.Id && f.Trigger == Span)
                .OrderBy(static f => f.ConsumerMetadata, StringComparer.Ordinal).ThenBy(static f => f.MethodName, StringComparer.Ordinal).ToList();
            if (spans.Count > 0)
            {
                var why = kind.Each ? "Mode is Each" : precombined >= 10 ? "system already has 10 precombined span kinds" : "";
                foreach (var feeder in spans)
                {
                    if (why.Length > 0) break;
                    var taken = feeder.Method.Params.FirstOrDefault(static p => p.Kind is not (Frame or FoldFeed));
                    if (taken is not null) why = $"feeder '{feeder.ConsumerMetadata}.{feeder.MethodName}' takes '{taken.TypeName}'";
                    else if (feeder.FlagRead.Length > 0) why = $"feeder '{feeder.ConsumerMetadata}.{feeder.MethodName}' {feeder.FlagRead}";
                    else if (kind.Inferred && !feeder.Pure) why = "impure";
                }
                if (why.Length == 0) { precombined++; return kind with { Precombined = true }; }
                if (kind.Inferred) return kind with { Monoid = 0, LaneFields = [] };
                Error(diagnostics, kindSites[kind.TypeName], "TLGEN115", $"Kind '{kind.Name}' declares Associative but keeps the per-span path in system '{a.System.TypeName}': {why}. Precombined spans need span feeders that take only the frame and their folds and do not read Synthetic or Interrupted; move per-entity inputs into Apply.");
                return kind;
            }
        }
        if (kind.Group.Length == 0 && kind.Accepts == 1 && kind.IdleParams is null)
        {
            var pulses = a.Consumers.SelectMany(static c => c.Feeders).Where(f => f.KindName == kind.Id && f.Trigger != Span).ToList();
            if (pulses.Count > 0 && pulses.All(static f => f.Trigger is (Start or End) && f.FlagRead.Length == 0 && f.Method.Params.All(static p => p.Kind is (Frame or FoldFeed))))
                return kind with { PrecombinedPulses = true };
        }
        return kind;
    }

    static bool HasMethod(INamedTypeSymbol type, string name)
    {
        foreach (var member in type.GetMembers(name).OfType<IMethodSymbol>())
            if (member is { IsImplicitlyDeclared: false, IsStatic: true, ReturnsVoid: true, Arity: 0 }) return true;
        return false;
    }

    static List<string> MemberSystems(INamedTypeSymbol type)
    {
        var members = new List<string>();
        foreach (var attribute in type.GetAttributes())
        {
            var ctorArgs = attribute.ConstructorArguments;
            if (ctorArgs.Length == 1 && ctorArgs[0].Value is INamedTypeSymbol system)
                members.Add(Name(system));
        }
        return members;
    }

    static IMethodSymbol? Pick(INamedTypeSymbol type, string name, IAssemblySymbol assembly, DiagnosticList diagnostics, SyntaxNode site)
    {
        IMethodSymbol? found = null;
        var duplicates = 0;
        foreach (var member in type.GetMembers(name).OfType<IMethodSymbol>())
        {
            if (member is not { IsImplicitlyDeclared: false, IsStatic: true, ReturnsVoid: true, Arity: 0 }) continue;
            if (member.DeclaredAccessibility != Accessibility.Public
                && !SymbolEqualityComparer.Default.Equals(member.ContainingAssembly, assembly)) continue;
            if (member.Parameters.Any(static parameter => parameter.Type.TypeKind == TypeKind.Error)) continue;
            if (found is null) found = member;
            else duplicates++;
        }
        if (duplicates > 0)
            Error(diagnostics, site, "TLGEN99", $"Consumer '{Name(type)}' declares multiple {name} methods; keep exactly one.");
        return found;
    }

    static ConsumerMethod? ReadFold(INamedTypeSymbol type, SyntaxNode site, ContractSet contracts, ITypeSymbol track, ITypeSymbol clip, DiagnosticList diagnostics, List<string> foldTypes, List<int> foldSizes)
    {
        var method = Pick(type, "Fold", type.ContainingAssembly, diagnostics, site);
        if (method is null) return null;
        var name = Name(type);
        var frame = contracts.Frame.Construct(track, clip);
        var parameters = new List<ConsumerParam>();
        var index = 0;
        if (method.Parameters.Length > 0 && IsFrame(method.Parameters[0].Type, contracts, track, clip, out _))
            index = 1;
        else if (method.Parameters.Length > 0)
        {
            Error(diagnostics, site, "TLGEN96", $"Consumer '{name}' Fold must begin with in {Name(frame)}.");
            return null;
        }
        for (; index < method.Parameters.Length; index++)
        {
            var parameter = method.Parameters[index];
            if (parameter.IsOptional || parameter.IsParams || !parameter.Type.IsUnmanagedType || parameter.RefKind is not (RefKind.Ref or RefKind.Out))
            {
                Error(diagnostics, site, "TLGEN96", $"Consumer '{name}' Fold results must be required unmanaged out/ref ('{Name(parameter.Type)} {parameter.Name}' is not).");
                return null;
            }
            var size = ResultSize(parameter.Type);
            if (size is 0 or > 8 || foldTypes.Count >= 10)
            {
                Error(diagnostics, site, "TLGEN96", $"Consumer '{name}' Fold folds at most 10 unmanaged results of at most 8 bytes.");
                return null;
            }
            foldTypes.Add(Name(parameter.Type));
            foldSizes.Add(size);
            parameters.Add(new(parameter.Name, Name(parameter.Type), parameter.RefKind == RefKind.Out ? "out " : "ref ", FoldResult, foldTypes.Count - 1));
        }
        if (parameters.Count == 0)
        {
            Error(diagnostics, site, "TLGEN96", $"Consumer '{name}' Fold produces no result.");
            return null;
        }
        return new(Fold, parameters, [.. foldTypes], [.. foldSizes]);
    }

    static void RemovedConsumer(INamedTypeSymbol type, string method, SyntaxNode site, DiagnosticList diagnostics)
        => Error(diagnostics, site, "TLGEN95", $"Consumer '{Name(type)}' uses the removed {method} dispatch. Feed a kind via [Feeds] or [Pulse], or write an event-only clip hook.");

    static ConsumerMethod? ReadEvent(INamedTypeSymbol type, ConsumerMethodKind kind, SyntaxNode site, ContractSet contracts, ITypeSymbol track, ITypeSymbol clip, DiagnosticList diagnostics)
    {
        var name = kind.ToString();
        var method = Pick(type, name, type.ContainingAssembly, diagnostics, site);
        if (method is null) return null;
        if (method.Parameters.Length == 0 || method.Parameters[0].RefKind != RefKind.In || !IsFrame(method.Parameters[0].Type, contracts, track, clip, out _))
        {
            RemovedConsumer(type, name, site, diagnostics);
            return null;
        }
        var frame = method.Parameters[0];
        var parameters = new List<ConsumerParam> { new(frame.Name, Name(frame.Type), "in ", Frame, -1) };
        for (var i = 1; i < method.Parameters.Length; i++)
        {
            var parameter = method.Parameters[i];
            if (!Same(parameter.Type.OriginalDefinition, contracts.Events))
            {
                RemovedConsumer(type, name, site, diagnostics);
                return null;
            }
            if (!BindValue(type, name, parameter, contracts, diagnostics, site, out var bound)) return null;
            parameters.Add(bound);
        }
        if (parameters.Count > 1) return new(kind, parameters, [], []);
        if (kind == ExecuteActive) RemovedConsumer(type, name, site, diagnostics);
        return null;
    }

    static bool BindValue(INamedTypeSymbol type, string methodName, IParameterSymbol parameter, ContractSet contracts, DiagnosticList diagnostics, SyntaxNode site, out ConsumerParam bound)
    {
        bound = new("", "", "", Context, -1);
        var name = Name(type);
        if (parameter.Type is INamedTypeSymbol paramType)
        {
            var requests = Same(paramType.OriginalDefinition, contracts.Requests);
            if (requests || paramType.IsGenericType && Same(paramType.ConstructedFrom, contracts.Events))
            {
                if (parameter.RefKind != RefKind.Ref)
                {
                    var message = requests ? "Requests by in; Requests is bound per entity and must be ref." : "Events by in; the writer is bound per entity and must be ref.";
                    Error(diagnostics, Site(parameter, site), "TLGEN94", $"Consumer '{name}' {methodName} takes {message}");
                    return false;
                }
                bound = new(parameter.Name, Name(parameter.Type), "ref ", requests ? Requests : Events, -1);
                return true;
            }
        }
        if (SpanKind(parameter.Type) is not null)
        {
            Error(diagnostics, Site(parameter, site), "TLGEN93", $"Consumer '{name}' {methodName} parameter '{parameter.Name}' is a span; systems own spans, consumers take elements.");
            return false;
        }
        if (!parameter.Type.IsUnmanagedType || parameter.RefKind == RefKind.Out || parameter.IsOptional || parameter.IsParams)
        {
            Error(diagnostics, Site(parameter, site), "TLGEN93", $"Consumer '{name}' {methodName} parameter '{Name(parameter.Type)} {parameter.Name}' must be a required unmanaged in/ref column, context, Requests, or Events type.");
            return false;
        }
        var kind = parameter.RefKind == RefKind.Ref ? Column : ColumnReadOnly;
        bound = new(parameter.Name, Name(parameter.Type), parameter.RefKind == RefKind.Ref ? "ref " : "in ", kind, -1) { ByValue = parameter.RefKind == RefKind.None };
        return true;
    }

    static bool CheckColumns(INamedTypeSymbol type, string method, List<ConsumerParam> parameters, DiagnosticList diagnostics, SyntaxNode site)
    {
        var columns = parameters.Where(static p => p.Kind is Column or ColumnReadOnly).ToArray();
        if (columns.Length <= 30 && columns.Select(static p => (p.Kind, p.TypeName)).Distinct().Count() == columns.Length) return true;
        Error(diagnostics, site, "TLGEN90", $"Consumer '{Name(type)}' {method} must use at most 30 live columns with unique type keys.");
        return false;
    }

    static byte ResultSize(ITypeSymbol type)
        => type switch
        {
            INamedTypeSymbol { EnumUnderlyingType: { } u } => ResultSize(u),
            { SpecialType: SpecialType.System_Boolean or SpecialType.System_Byte or SpecialType.System_SByte } => 1,
            { SpecialType: SpecialType.System_Char or SpecialType.System_UInt16 or SpecialType.System_Int16 } => 2,
            { SpecialType: SpecialType.System_UInt32 or SpecialType.System_Int32 or SpecialType.System_Single } => 4,
            { SpecialType: SpecialType.System_UInt64 or SpecialType.System_Int64 or SpecialType.System_Double } => 8,
            _ => 0,
        };

    internal static ulong StablePairKey(ITypeSymbol track, ITypeSymbol clip) => StableKey(StableName(track) + "\0" + StableName(clip));

    internal static ulong StableKey(ITypeSymbol type) => StableKey(StableName(type));

    internal static ulong StableKey(string stableName)
    {
        var hash = 14695981039346656037UL;
        foreach (var c in stableName) hash = (hash ^ c) * 1099511628211UL;
        return hash | 1UL;
    }

    internal static string StableName(ITypeSymbol type)
    {
        var nested = new Stack<string>();
        var current = type;
        while (current is not null)
        {
            nested.Push(current.MetadataName + TypeArguments(current));
            current = current.ContainingType;
        }
        var prefix = type.ContainingNamespace is { IsGlobalNamespace: false } space ? space.ToDisplayString() + "." : "";
        return prefix + string.Join("+", nested);
    }

    static string TypeArguments(ITypeSymbol type)
    {
        if (type is not INamedTypeSymbol named || !named.IsGenericType) return "";
        var text = "<";
        foreach (var argument in named.TypeArguments) text += StableName(argument) + ",";
        return text;
    }

    static IReadOnlyList<SystemAssignment> Assign(
        IReadOnlyList<SystemDecl> systems,
        IReadOnlyList<SystemConsumer> consumers,
        IReadOnlyDictionary<string, DeclarationDiagnostic> sites,
        List<DeclarationDiagnostic> diagnostics)
    {
        var result = new List<SystemAssignment>();
        var systemNames = new HashSet<string>(systems.Select(static system => system.TypeName), StringComparer.Ordinal);
        var owned = new HashSet<SystemConsumer>();
        foreach (var system in systems)
        {
            var mine = new List<SystemConsumer>();
            foreach (var consumer in consumers)
            {
                if (!Fits(system, consumer)) continue;
                if (consumer.MemberSystems.Count == 0)
                {
                    var rivals = 0;
                    foreach (var other in systems)
                        if (other != system && Fits(other, consumer)) rivals++;
                    if (rivals > 0)
                    {
                        Error(diagnostics, sites[consumer.ConsumerTypeName], "TLGEN91", $"Consumer '{consumer.ConsumerTypeName}' fits {rivals + 1} systems; add [TimelineSystemMember(typeof({system.TypeName}))] to pick one.");
                        continue;
                    }
                    mine.Add(consumer);
                    owned.Add(consumer);
                    continue;
                }
                if (consumer.MemberSystems.Contains(system.TypeName, StringComparer.Ordinal))
                {
                    mine.Add(consumer);
                    owned.Add(consumer);
                }
            }
            var markers = new HashSet<string>(StringComparer.Ordinal);
            foreach (var ownedConsumer in mine)
                if (ownedConsumer.IsMarker) markers.Add(ownedConsumer.MarkerTypeName);
            if (markers.Count > 1)
                Error(diagnostics, sites[mine[0].ConsumerTypeName], "TLGEN99", $"System '{system.TypeName}' has {markers.Count} marker types; a system routes at most one marker type until marker keys ship in the library view.");
            var parallel = true;
            foreach (var consumer in mine)
            {
                var offending = RefContext(system, consumer.Methods.SelectMany(static m => m.Params));
                if (offending is null) continue;
                parallel = false;
                Error(diagnostics, sites[consumer.ConsumerTypeName], "TLGEN107", $"System '{system.TypeName}' consumer '{consumer.ConsumerTypeName}' parameter '{offending.Value.Item1}' ({offending.Value.Item2}) takes context by ref; parallel Run not emitted, runs sequentially.");
                break;
            }
            result.Add(new(system, mine, []) { Parallel = parallel });
        }
        foreach (var consumer in consumers)
        {
            if (owned.Contains(consumer)) continue;
            var memberUnknown = false;
            foreach (var member in consumer.MemberSystems)
                if (!systemNames.Contains(member))
                {
                    Error(diagnostics, sites[consumer.ConsumerTypeName], "TLGEN99", $"Consumer '{consumer.ConsumerTypeName}' names unknown system '{member}' in TimelineSystemMember.");
                    memberUnknown = true;
                }
            if (memberUnknown) continue;
            var fitting = 0;
            var membered = 0;
            foreach (var system in systems)
            {
                if (!Fits(system, consumer)) continue;
                fitting++;
                if (consumer.MemberSystems.Contains(system.TypeName, StringComparer.Ordinal)) membered++;
            }
            if (membered > 0) continue;
            void ReportMissing()
            {
                if (FirstMissingParam(consumer, systems) is { } m)
                    Error(diagnostics, sites[consumer.ConsumerTypeName], "TLGEN90", $"Consumer '{consumer.ConsumerTypeName}' needs {m.Kind} '{m.Type}' but no system provides it.");
                else
                    Error(diagnostics, sites[consumer.ConsumerTypeName], "TLGEN98", $"Consumer '{consumer.ConsumerTypeName}' fits no system; it never runs.");
            }
            if (consumer.MemberSystems.Count > 0)
            {
                if (fitting > 0)
                    Error(diagnostics, sites[consumer.ConsumerTypeName], "TLGEN91", $"Consumer '{consumer.ConsumerTypeName}' names systems that do not fit it; a fitting system exists outside its TimelineSystemMember list.");
                else
                    ReportMissing();
                continue;
            }
            if (fitting == 0) ReportMissing();
        }
        return result;
    }

    static bool HasField(SystemDecl system, SystemFieldKind kind, string? type)
        => system.Fields.Any(field => field.Kind == kind && (type is null || string.Equals(field.ElementTypeName, type, StringComparison.Ordinal)));

    static bool Covers(SystemDecl system, ConsumerParam parameter) => parameter.Kind switch
    {
        Frame or MarkerFrame or FoldFeed or FoldResult => true,
        Requests => HasField(system, SystemFieldKind.Requests, null),
        Events => HasField(system, SystemFieldKind.Events, EventElement(parameter.TypeName)),
        Column => HasField(system, SystemFieldKind.Column, parameter.TypeName) || HasField(system, SystemFieldKind.Context, parameter.TypeName),
        _ => HasField(system, SystemFieldKind.Column, parameter.TypeName) || HasField(system, SystemFieldKind.ColumnReadOnly, parameter.TypeName) || HasField(system, SystemFieldKind.Context, parameter.TypeName),
    };

    static (string Kind, string Type)? FirstMissingParam(SystemConsumer consumer, IReadOnlyList<SystemDecl> systems)
    {
        foreach (var method in consumer.Methods)
            foreach (var parameter in method.Params)
            {
                if (systems.Any(system => Covers(system, parameter))) continue;
                return (parameter.Kind switch
                {
                    Column or ColumnReadOnly => "column",
                    Context => "context",
                    Requests => "Requests",
                    _ => "Events",
                }, parameter.Kind == Events ? EventElement(parameter.TypeName) : parameter.TypeName);
            }
        return null;
    }

    static (string, string)? RefContext(SystemDecl system, IEnumerable<ConsumerParam> parameters)
    {
        foreach (var parameter in parameters)
        {
            if (parameter.Kind != Column || parameter.Modifier != "ref ") continue;
            if (HasField(system, SystemFieldKind.Column, parameter.TypeName)) continue;
            foreach (var field in system.Fields) if (field.Kind == SystemFieldKind.Context && string.Equals(field.ElementTypeName, parameter.TypeName, StringComparison.Ordinal)) return (field.Name, parameter.TypeName);
        }
        return null;
    }

    static bool Fits(SystemDecl system, SystemConsumer consumer) => consumer.Methods.All(method => method.Params.All(parameter => Covers(system, parameter)));

    internal static string EventElement(string typeName)
    {
        var start = typeName.IndexOf('<');
        var end = typeName.LastIndexOf('>');
        return start >= 0 && end > start ? typeName.Substring(start + 1, end - start - 1) : typeName;
    }
}
