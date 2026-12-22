using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace Tl.Gen.CSharp.Analysis;

internal enum Change : byte { Add, Put, Set, Or }

internal readonly record struct Effect(int Parameter, string Path, Change Change);

internal sealed record KindProof(IReadOnlyList<Effect> Effects, IReadOnlyList<string> Reads, bool Linear, bool SumsUp)
{
    internal bool Adds => Effects.Any(static e => e.Change == Change.Add);
    internal bool Marks => Adds && Effects.Any(static e => e.Change != Change.Add);

    static KindProof Whole(Change change, bool sums, params string[] paths) => new(paths.Select(p => new Effect(0, p, change)).ToList(), [""], true, sums);

    internal static KindProof Derived(bool adds) => Whole(adds ? Change.Add : Change.Put, true, "");

    internal static bool Shipped(IAssemblySymbol assembly) => assembly.Name is "Tl.Core" or "Tl.Pack.Force" or "Tl.Pack.Influence" or "Tl.Pack.Inventory" or "Tl.Pack.Motion" or "Tl.Pack.Stats";

    internal static KindProof? ShippedKind(string id) => id switch
    {
        "Tl.Pack.Force.ForceKind" => Whole(Change.Put, true, ".@Value"),
        "Tl.Pack.Influence.InfluenceAura" => Whole(Change.Put, true, ".@AuraGain"),
        "Tl.Pack.Influence.InfluenceMark" => Whole(Change.Add, false, ".@MarkGainSum", ".@MarkTicksSum", ".@MarksLeft"),
        "Tl.Pack.Inventory.InventoryItems" => Whole(Change.Add, false, ".@Coin", ".@Gem", ".@Key", ".@Plank", ".@Potion", ".@Stone", ".@Sword", ".@Wood"),
        "Tl.Pack.Motion.MotionPosition" => Flagged(Change.Put, false, ".@Position", Change.Or),
        "Tl.Pack.Motion.MotionScale" => Flagged(Change.Put, false, ".@Scale", Change.Or),
        "Tl.Pack.Motion.MotionStep" => Flagged(Change.Add, true, ".@Position", Change.Or),
        "Tl.Pack.Motion.MotionTint" => Flagged(Change.Put, false, ".@Color", Change.Set),
        "Tl.Pack.Motion.MotionYaw" => Flagged(Change.Put, false, ".@Yaw", Change.Or),
        "Tl.Pack.Stats.StatsAttackBonus" => Whole(Change.Add, false, ".@Bonus"),
        "Tl.Pack.Stats.StatsDamage" => Whole(Change.Add, true, ".@Value"),
        _ => null,
    };

    static KindProof Flagged(Change change, bool sums, string path, Change flag) => new([new(0, path, change), new(0, ".@Has", flag)], [""], true, sums);
}

internal sealed class Purity(CSharpCompilation compilation)
{
    static readonly HashSet<OperationKind> Followed = [
        OperationKind.Block, OperationKind.VariableDeclarationGroup, OperationKind.VariableDeclaration, OperationKind.VariableDeclarator, OperationKind.VariableInitializer, OperationKind.FieldInitializer, OperationKind.PropertyInitializer,
        OperationKind.ParameterInitializer, OperationKind.MethodBody, OperationKind.ConstructorBody, OperationKind.ExpressionStatement, OperationKind.LocalFunction, OperationKind.Return, OperationKind.Empty, OperationKind.Conditional,
        OperationKind.Switch, OperationKind.SwitchCase, OperationKind.CaseClause, OperationKind.SwitchExpression, OperationKind.SwitchExpressionArm, OperationKind.Loop, OperationKind.Branch, OperationKind.Literal, OperationKind.DefaultValue,
        OperationKind.SizeOf, OperationKind.NameOf, OperationKind.LocalReference, OperationKind.ParameterReference, OperationKind.InstanceReference, OperationKind.FieldReference, OperationKind.PropertyReference, OperationKind.ArrayElementReference,
        OperationKind.ArrayCreation, OperationKind.ArrayInitializer, OperationKind.ObjectCreation, OperationKind.ObjectOrCollectionInitializer, OperationKind.MemberInitializer, OperationKind.With, OperationKind.SimpleAssignment,
        OperationKind.CompoundAssignment, OperationKind.Increment, OperationKind.Decrement, OperationKind.Unary, OperationKind.Binary, OperationKind.Conversion, OperationKind.Parenthesized, OperationKind.Coalesce, OperationKind.Tuple,
        OperationKind.Invocation, OperationKind.Argument, OperationKind.DeclarationExpression, OperationKind.Discard, OperationKind.IsPattern, OperationKind.ConstantPattern, OperationKind.DeclarationPattern, OperationKind.RecursivePattern,
        OperationKind.PropertySubpattern, OperationKind.DiscardPattern, OperationKind.NegatedPattern, OperationKind.BinaryPattern, OperationKind.TypePattern, OperationKind.RelationalPattern, OperationKind.OmittedArgument];

    readonly HashSet<ISymbol> _seen = new(SymbolEqualityComparer.Default);
    internal string? Why { get; private set; }
    internal SyntaxNode? Where { get; private set; }
    internal SyntaxNode? Throws { get; private set; }

    internal static bool Vector(ITypeSymbol? type, bool whole = true) => type is INamedTypeSymbol { IsValueType: true } named && (named.ContainingNamespace?.ToDisplayString(), named.Name) is
        ("Tl.Mathematics" or "Unity.Mathematics", "float2" or "float3" or "float4" or "double2" or "double3" or "double4") or ("System.Numerics" or "UnityEngine", "Vector2" or "Vector3" or "Vector4")
        || whole && type is INamedTypeSymbol { IsValueType: true, Name: "int2" or "int3" or "int4", ContainingNamespace: { } space } && space.ToDisplayString() is "Tl.Mathematics" or "Unity.Mathematics" && type is INamedTypeSymbol;

    static bool Trusted(INamedTypeSymbol? type) => type is not null && (KindProof.Shipped(type.ContainingAssembly) || Vector(type) || type.SpecialType is >= SpecialType.System_Boolean and <= SpecialType.System_Double
        || type.OriginalDefinition.ToDisplayString() is "System.Math" or "System.MathF" or "System.BitConverter" or "System.Numerics.BitOperations" or "System.ReadOnlySpan<T>" or "T?" or "Unity.Mathematics.math" or "UnityEngine.Mathf");

    internal static SyntaxNode? SourceOf(ISymbol symbol, Compilation compilation) => symbol.DeclaringSyntaxReferences.FirstOrDefault(r => compilation.ContainsSyntaxTree(r.SyntaxTree))?.GetSyntax();

    void Refuse(SyntaxNode at, string why)
    {
        if (Why is null) (Why, Where) = (why, at);
    }

    internal bool Check(IMethodSymbol method)
    {
        Visit(method, SourceOf(method, compilation)!);
        return Why is null;
    }

    void Visit(IMethodSymbol? method, SyntaxNode from)
    {
        if (method is null || Why is not null) return;
        method = (method.ReducedFrom ?? method).OriginalDefinition;
        if (Trusted(method.ContainingType) || !_seen.Add(method)) return;
        var syntax = SourceOf(method, compilation);
        if (method.MethodKind == MethodKind.Constructor && SourceOf(method.ContainingType, compilation) is not null)
        {
            foreach (var member in method.ContainingType.GetMembers())
                if (!member.IsStatic && SourceOf(member, compilation) is { } declared && declared switch { VariableDeclaratorSyntax v => v.Initializer, PropertyDeclarationSyntax p => p.Initializer, _ => null } is { } initializer) Walk(initializer);
            if (method.IsImplicitlyDeclared || syntax is TypeDeclarationSyntax) return;
        }
        if (syntax is AccessorDeclarationSyntax { Body: null, ExpressionBody: null, Parent.Parent: MemberDeclarationSyntax owner } && owner.Modifiers.Any(SyntaxKind.PartialKeyword)) Refuse(from, $"it uses '{method.AssociatedSymbol?.Name}', a partial property, which can't be checked from here");
        else if (syntax is null || method.IsVirtual || method.IsAbstract || method.IsOverride || method.IsImplicitlyDeclared) Refuse(from, $"it calls '{method.ContainingType?.Name}.{method.Name}', which can't be checked from here");
        else if (method.MethodKind != MethodKind.LocalFunction && syntax is not AccessorDeclarationSyntax { Body: null, ExpressionBody: null }) Walk(syntax);
    }

    void Walk(SyntaxNode syntax)
    {
        if (compilation.GetSemanticModel(syntax.SyntaxTree).GetOperation(syntax) is { } operation) Walk(operation);
        else Refuse(syntax, "it has no body that can be checked");
    }

    void Walk(IOperation operation)
    {
        if (Why is not null) return;
        if (operation is IThrowOperation)
        {
            Throws ??= operation.Syntax;
            return;
        }
        if (!Followed.Contains(operation.Kind) || operation is IBranchOperation { BranchKind: BranchKind.GoTo } or IForEachLoopOperation or ILoopOperation { LoopKind: not (LoopKind.For or LoopKind.While) })
        {
            Refuse(operation.Syntax, $"'{Brief(operation.Syntax)}' is code that can't be checked");
            return;
        }
        switch (operation)
        {
            case IInvocationOperation { IsVirtual: true } or IBinaryOperation { OperatorMethod: not null, OperatorKind: BinaryOperatorKind.ConditionalAnd or BinaryOperatorKind.ConditionalOr }: Refuse(operation.Syntax, $"'{Brief(operation.Syntax)}' is code that can't be checked"); break;
            case IInvocationOperation call: Visit(call.TargetMethod, call.Syntax); break;
            case IObjectCreationOperation { Type.IsReferenceType: true }: Refuse(operation.Syntax, $"'{Brief(operation.Syntax)}' is code that can't be checked"); break;
            case IVariableDeclaratorOperation { Symbol.RefKind: RefKind.Ref } alias when alias.GetVariableInitializer() is { } held: Target(held.Value); break;
            case IObjectCreationOperation made: Visit(made.Constructor, made.Syntax); break;
            case IBinaryOperation binary: Visit(binary.OperatorMethod, binary.Syntax); break;
            case IUnaryOperation unary: Visit(unary.OperatorMethod, unary.Syntax); break;
            case IConversionOperation cast: Visit(cast.OperatorMethod, cast.Syntax); break;
            case IRecursivePatternOperation pattern: Visit(pattern.DeconstructSymbol as IMethodSymbol, pattern.Syntax); break;
            case IIncrementOrDecrementOperation step: Visit(step.OperatorMethod, step.Syntax); Target(step.Target); break;
            case ISimpleAssignmentOperation set: Target(set.Target); break;
            case IArgumentOperation { Parameter.RefKind: RefKind.Ref or RefKind.Out } argument: Target(argument.Value); break;
            case ICompoundAssignmentOperation change:
                Visit(change.OperatorMethod, change.Syntax);
                Visit(change.InConversion.MethodSymbol, change.Syntax);
                Visit(change.OutConversion.MethodSymbol, change.Syntax);
                Target(change.Target);
                break;
            case IFieldReferenceOperation { Field: { IsConst: false, IsReadOnly: false } field } when (field.IsStatic || field.ContainingType.IsReferenceType) && !Trusted(field.ContainingType):
                Refuse(operation.Syntax, $"it uses '{Brief(operation.Syntax)}', which can change between ticks");
                break;
            case IPropertyReferenceOperation { Property: var property } when !Trusted(property.ContainingType) && !(property.ContainingType.SpecialType is SpecialType.System_String or SpecialType.System_Array && property.Name == "Length"):
                if (SourceOf(property, compilation) is null || (property.IsStatic || property.ContainingType.IsReferenceType) && property.SetMethod is not null || property.IsVirtual || property.IsAbstract || property.IsOverride)
                    Refuse(operation.Syntax, $"it uses '{Brief(operation.Syntax)}', which can change between ticks or can't be checked from here");
                if (SourceOf(property, compilation) is ParameterSyntax) break;
                Visit(property.GetMethod, operation.Syntax);
                Visit(property.SetMethod, operation.Syntax);
                break;
        }
        foreach (var inner in operation.ChildOperations) Walk(inner);
    }

    void Target(IOperation target)
    {
        while (target is IFieldReferenceOperation { Instance: { } instance }) target = instance;
        if (target is IConditionalOperation { IsRef: true } either)
        {
            Target(either.WhenTrue);
            Target(either.WhenFalse!);
        }
        else if (target is IInstanceReferenceOperation && target.SemanticModel!.GetEnclosingSymbol(target.Syntax.SpanStart) is IMethodSymbol { MethodKind: MethodKind.PropertyGet }) Refuse(target.Syntax, $"'{Brief(target.Syntax.Parent ?? target.Syntax)}' changes a value while it is read");
        else if (target is IInvocationOperation { TargetMethod.ReturnsByRef: true } picked && picked.Arguments.All(static a => a.Parameter?.RefKind == RefKind.Ref)) foreach (var argument in picked.Arguments) Target(argument.Value);
        else if (target is IPropertyReferenceOperation { Property.ReturnsByRef: false, Instance: { } owner }) Target(owner);
        else if (target is not (ILocalReferenceOperation or IParameterReferenceOperation or IInstanceReferenceOperation or IDiscardOperation or IDeclarationExpressionOperation)) Refuse(target.Syntax, $"it changes '{Brief(target.Syntax)}', which isn't one of its components");
    }

    internal static string Brief(SyntaxNode syntax)
    {
        var text = string.Join(" ", syntax.ToString().Split([' ', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries));
        return text.Length <= 80 ? text : text.Substring(0, 77) + "...";
    }
}

internal sealed class Prover(CSharpCompilation compilation)
{
    enum Reads : byte { Fixed, Scaled, Total }

    enum Often : byte { Always, Sometimes, ByTotal }

    sealed class Body
    {
        internal readonly Dictionary<ISymbol, string> Places = new(SymbolEqualityComparer.Default);
        internal readonly Dictionary<ISymbol, Reads> Values = new(SymbolEqualityComparer.Default);
        internal readonly HashSet<ISymbol> Written = new(SymbolEqualityComparer.Default);
        internal readonly HashSet<IOperation> Done = [];
        internal readonly List<HashSet<string>> Exits = [];
        internal ISymbol? Total;
        internal string? This;
        internal Reads Own;
        internal Often Guard;
    }

    readonly Dictionary<string, Change> _changes = new(StringComparer.Ordinal);
    readonly Dictionary<string, (Often Often, SyntaxNode At)> _open = new(StringComparer.Ordinal);
    HashSet<string> _settled = new(StringComparer.Ordinal);
    Body _body = new();
    Often _often;
    bool _linear = true, _dead, _sometimes;
    int _depth;
    internal string? Why { get; private set; }
    internal SyntaxNode? Where { get; private set; }

    void Refuse(SyntaxNode at, string why)
    {
        if (Why is null) (Why, Where) = (why, at);
    }

    static string Tail(string path) => path.IndexOf('.') is >= 0 and var at ? path.Substring(at) : "";
    static int Parameter(string path) => int.Parse(path.Substring(0, path.Length - Tail(path).Length));
    static string Plainly(string path) => Tail(path).TrimStart('.').Replace("@", "") is { Length: > 0 } name ? name : "the component";
    internal static bool Covers(string outer, string inner) => inner.StartsWith(outer, StringComparison.Ordinal) && (inner.Length == outer.Length || inner[outer.Length] == '.');
    bool Settled(string place) => _settled.Any(s => Covers(s, place));

    internal static IMethodSymbol? MethodOf(INamedTypeSymbol type, string name) => type.GetMembers(name).OfType<IMethodSymbol>().FirstOrDefault(static m => m.IsStatic && m.ReturnsVoid && m.Arity == 0);

    internal KindProof? Kind(INamedTypeSymbol type, bool each)
    {
        IMethodSymbol apply = MethodOf(type, "Apply")!;
        IMethodSymbol? idle = MethodOf(type, "Idle"), combine = each ? null : MethodOf(type, "Combine");
        var pure = new Purity(compilation);
        if (!pure.Check(apply) || idle is not null && !pure.Check(idle) || combine is not null && !pure.Check(combine))
        {
            (Why, Where) = (pure.Why, pure.Where);
            return null;
        }
        Run(apply, true);
        string Column(string path) => Symbols.Name(apply.Parameters[1 + Parameter(path)].Type) + Tail(path);
        var changes = _changes.ToList();
        foreach (var change in changes)
            foreach (var other in changes)
                if (change.Value == Change.Add && other.Value == Change.Put || change.Key != other.Key && change.Value != other.Value && Covers(change.Key, other.Key))
                    Refuse(SyntaxOf(apply), $"it adds to one field and replaces another, '{Plainly(change.Key)}' and '{Plainly(other.Key)}'; split it into two kinds");
        var adds = changes.Any(static c => c.Value == Change.Add);
        if (adds && pure.Throws is { } thrown) Refuse(thrown, "it throws, but what it adds is worked out before anyone reads it");
        if (idle is not null && Why is null)
        {
            var rest = new Prover(compilation);
            rest.Run(idle, false);
            (Why, Where) = (rest.Why, rest.Where);
            var left = rest._changes.Select(c => Symbols.Name(idle.Parameters[Parameter(c.Key)].Type) + Tail(c.Key)).OrderBy(static p => p, StringComparer.Ordinal);
            if (adds || _sometimes || rest._sometimes || changes.Any(static c => c.Value == Change.Or) || rest._changes.Any(static c => c.Value != Change.Set) || !left.SequenceEqual(changes.Select(c => Column(c.Key)).OrderBy(static p => p, StringComparer.Ordinal)))
                Refuse(SyntaxOf(idle), "its Apply and its Idle have to put a value in the same fields, every time");
        }
        if (Why is not null) return null;
        var effects = changes.Select(static c => new Effect(Parameter(c.Key), Tail(c.Key), c.Value)).OrderBy(static e => e.Parameter).ThenBy(static e => e.Path, StringComparer.Ordinal).ToList();
        var reads = ReadsOf(apply);
        return new(effects, reads, _linear, _linear && combine is not null && Sums(combine) is { } sums && reads.All(r => sums.Any(s => Covers(s, r))));
    }

    SyntaxNode SyntaxOf(IMethodSymbol method) => Purity.SourceOf(method, compilation)!;
    IOperation OperationOf(IMethodSymbol method) => compilation.GetSemanticModel(SyntaxOf(method).SyntaxTree).GetOperation(SyntaxOf(method))!;

    List<string> ReadsOf(IMethodSymbol apply)
    {
        var paths = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var operation in OperationOf(apply).DescendantsAndSelf())
        {
            if (operation is not IParameterReferenceOperation { Parameter: var parameter } || !Symbols.Same(parameter, apply.Parameters[0])) continue;
            var path = "";
            for (var outer = operation.Parent; outer is IFieldReferenceOperation field; outer = outer.Parent) path += ".@" + NameOf(field.Field);
            paths.Add(path);
        }
        return [.. paths];
    }

    List<string>? Sums(IMethodSymbol combine)
    {
        var paths = new List<string>();
        var body = (IMethodBodyOperation)OperationOf(combine);
        return Plain((body.BlockBody ?? body.ExpressionBody)!) ? paths : null;

        bool Plain(IOperation operation)
        {
            if (operation is IBlockOperation block) return block.Operations.All(Plain);
            if (operation is not IExpressionStatementOperation { Operation: ICompoundAssignmentOperation { OperatorKind: BinaryOperatorKind.Add } add } || !Usual(add.OperatorMethod, add.Type)) return false;
            if (ChainOf(add.Target, combine.Parameters[0]) is not { } path || ChainOf(add.Value, combine.Parameters[1]) != path || paths.Any(p => Covers(p, path) || Covers(path, p))) return false;
            paths.Add(path);
            return true;
        }
    }

    static string NameOf(IFieldSymbol field) => (field.CorrespondingTupleField ?? field).Name;

    static string? ChainOf(IOperation operation, ISymbol root) => operation switch
    {
        IParameterReferenceOperation parameter => Symbols.Same(parameter.Parameter, root) ? "" : null,
        IParenthesizedOperation inner => ChainOf(inner.Operand, root),
        IFieldReferenceOperation { Instance: { } instance } field => ChainOf(instance, root) is { } path ? path + ".@" + NameOf(field.Field) : null,
        _ => null,
    };

    void Run(IMethodSymbol method, bool total)
    {
        var first = total ? 1 : 0;
        if (total)
        {
            _body.Total = method.Parameters[0];
            _body.Values[method.Parameters[0]] = Reads.Scaled;
        }
        for (var i = first; i < method.Parameters.Length; i++)
        {
            var parameter = method.Parameters[i];
            if (parameter.RefKind == RefKind.Ref) _body.Places[parameter] = i - first + "";
            else _body.Values[parameter] = Reads.Fixed;
            if (method.Parameters.Skip(first).Any(p => !Symbols.Same(p, parameter) && (p.RefKind == RefKind.Ref || parameter.RefKind == RefKind.Ref) && Symbols.Same(p.Type, parameter.Type))) Refuse(SyntaxOf(method), $"it takes '{parameter.Type.Name}' both by in and by ref, or twice by ref");
        }
        Follow(method);
        foreach (var open in _open)
            if (Settled(open.Key)) continue;
            else if (open.Value.Often == Often.Sometimes) _sometimes = true;
            else Refuse(open.Value.At, $"it changes '{Plainly(open.Key)}' only for some of its totals, so the last tick alone doesn't decide the value");
    }

    void Follow(IMethodSymbol method)
    {
        var root = OperationOf(method);
        foreach (var operation in root.DescendantsAndSelf())
        {
            var target = operation switch
            {
                IAssignmentOperation set => set.Target,
                IIncrementOrDecrementOperation step => step.Target,
                IArgumentOperation { Parameter.RefKind: RefKind.Ref or RefKind.Out } argument => argument.Value,
                IInvocationOperation { Instance: { } instance, TargetMethod.IsReadOnly: false } => instance,
                IVariableDeclaratorOperation { Symbol.IsRef: true } alias => alias.GetVariableInitializer()?.Value,
                _ => null,
            };
            while (target is IFieldReferenceOperation or IPropertyReferenceOperation or IArrayElementReferenceOperation or IParenthesizedOperation)
                target = target switch { IFieldReferenceOperation field => field.Instance, IPropertyReferenceOperation property => property.Instance, IArrayElementReferenceOperation element => element.ArrayReference, _ => ((IParenthesizedOperation)target).Operand };
            if (target is ILocalReferenceOperation local) _body.Written.Add(local.Local);
            if (target is IParameterReferenceOperation parameter) _body.Written.Add(parameter.Parameter);
            if (target is IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance }) _body.Own = Reads.Total;
        }
        foreach (var written in _body.Written) if (_body.Values.ContainsKey(written)) _body.Values[written] = Reads.Total;
        Do(root);
        if (!_dead) _body.Exits.Add(_settled);
        if (_body.Exits.Count != 0) _settled = _body.Exits.Aggregate(Meet);
        _dead = false;
        foreach (var operation in root.DescendantsAndSelf())
            if (Rooted(operation) && !_body.Done.Contains(operation)) Looks(operation);
            else if (operation is IParameterReferenceOperation { Parameter: var p } && !_body.Places.ContainsKey(p) && !_body.Values.ContainsKey(p) && p.ContainingSymbol is not IMethodSymbol { MethodKind: MethodKind.LocalFunction }) Refuse(operation.Syntax, $"it uses '{p.Name}' in a way that can't be followed");
    }

    bool Rooted(IOperation operation) => operation switch
    {
        IParameterReferenceOperation parameter => _body.Places.ContainsKey(parameter.Parameter),
        ILocalReferenceOperation local => _body.Places.ContainsKey(local.Local),
        IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance } => _body.This is not null,
        _ => false,
    };

    void Looks(IOperation root)
    {
        while (root.Parent is IFieldReferenceOperation field) root = field;
        var whole = root;
        while (whole is IFieldReferenceOperation { Instance: { } instance }) whole = instance;
        Refuse(root.Syntax, whole is IParameterReferenceOperation { Parameter: var parameter } && !_body.Written.Contains(parameter)
            ? $"it takes '{parameter.Name}' by ref but only reads it; take it by in"
            : $"it looks at '{Purity.Brief(root.Syntax)}', a value that it changes itself, so every tick depends on the one before");
    }

    static HashSet<string> Meet(HashSet<string> left, HashSet<string> right)
        => new(left.Where(l => right.Any(r => Covers(r, l))).Concat(right.Where(r => left.Any(l => Covers(l, r)))), StringComparer.Ordinal);

    Often Now => (Often)Math.Max((byte)_often, (byte)_body.Guard);

    string? PlaceOf(IOperation? operation) => operation switch
    {
        IParameterReferenceOperation parameter => _body.Places.TryGetValue(parameter.Parameter, out var place) ? place : null,
        ILocalReferenceOperation local => _body.Places.TryGetValue(local.Local, out var place) ? place : null,
        IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance } => _body.This,
        IParenthesizedOperation inner => PlaceOf(inner.Operand),
        IFieldReferenceOperation { Instance: { } instance } field => PlaceOf(instance) is { } place ? place + ".@" + NameOf(field.Field) : null,
        _ => null,
    };

    void Use(IOperation? place)
    {
        while (place is IFieldReferenceOperation or IParenthesizedOperation) place = place is IFieldReferenceOperation field ? field.Instance : ((IParenthesizedOperation)place).Operand;
        if (place is not null) _body.Done.Add(place);
    }

    void Skip(IOperation? dead)
    {
        if (dead is not null) foreach (var operation in dead.DescendantsAndSelf()) _body.Done.Add(operation);
    }

    void Do(IOperation? operation)
    {
        if (operation is null || Why is not null) return;
        if (_dead)
        {
            Skip(operation);
            return;
        }
        switch (operation)
        {
            case IMethodBodyOperation body: Do(body.BlockBody ?? body.ExpressionBody); break;
            case IBlockOperation block: foreach (var inner in block.Operations) Do(inner); break;
            case IExpressionStatementOperation statement: Effect(statement.Operation); break;
            case IVariableDeclarationGroupOperation group: foreach (var inner in group.Declarations) Do(inner); break;
            case IVariableDeclarationOperation declaration: foreach (var inner in declaration.Declarators) Declare(inner); break;
            case IEmptyOperation or ILocalFunctionOperation: break;
            case IThrowOperation: _dead = true; break;
            case IReturnOperation result:
                if (result.ReturnedValue is { } value) Of(value);
                _body.Exits.Add(_settled);
                _body.Guard = Now;
                _dead = true;
                break;
            case IConditionalOperation { Condition.ConstantValue: { HasValue: true, Value: bool live } } known:
                Skip(live ? known.WhenFalse : known.WhenTrue);
                Do(live ? known.WhenTrue : known.WhenFalse);
                break;
            case IConditionalOperation choice: Fork(Of(choice.Condition), [() => Do(choice.WhenTrue), () => Do(choice.WhenFalse)]); break;
            case ISwitchOperation choice: Do(choice); break;
            case ILoopOperation loop when !loop.DescendantsAndSelf().Any(o => Rooted(o) || o is IReturnOperation): break;
            default: Refuse(operation.Syntax, operation is ILoopOperation ? "it changes a component, or returns, inside a loop, which can't be followed" : $"'{Purity.Brief(operation.Syntax)}' can't be followed"); break;
        }
    }

    void Do(ISwitchOperation choice)
    {
        var reads = Of(choice.Value);
        var branches = new List<Action>();
        var all = false;
        foreach (var section in choice.Cases)
        {
            foreach (var clause in section.Clauses)
            {
                all |= clause is IDefaultCaseClauseOperation;
                if (clause is IPatternCaseClauseOperation { Guard: { } guard } && Of(guard) != Reads.Fixed) reads = Reads.Total;
            }
            branches.Add(() =>
            {
                foreach (var inner in section.Body.SelectMany(static o => o is IBlockOperation block ? block.Operations : (IEnumerable<IOperation>)[o]))
                    if (inner is IBranchOperation { BranchKind: BranchKind.Break }) break;
                    else Do(inner);
            });
        }
        if (!all) branches.Add(static () => { });
        Fork(reads, branches);
    }

    void Fork(Reads condition, IReadOnlyList<Action> branches)
    {
        var (before, often) = (_settled, _often);
        HashSet<string>? after = null;
        _often = (Often)Math.Max((byte)often, (byte)(condition == Reads.Fixed ? Often.Sometimes : Often.ByTotal));
        foreach (var branch in branches)
        {
            (_settled, _dead) = (new(before, StringComparer.Ordinal), false);
            branch();
            if (!_dead) after = after is null ? _settled : Meet(after, _settled);
        }
        (_settled, _dead, _often) = (after ?? before, after is null, often);
    }

    void Declare(IVariableDeclaratorOperation local)
    {
        var value = local.GetVariableInitializer()?.Value;
        if (local.Symbol.IsRef)
        {
            if (PlaceOf(value) is { } place && local.Symbol.RefKind == RefKind.Ref) _body.Places[local.Symbol] = place;
            else Refuse(local.Syntax, $"'{Purity.Brief(local.Syntax)}' holds a reference that can't be followed");
            Use(value);
            return;
        }
        var reads = value is null ? Reads.Total : Of(value);
        _body.Values[local.Symbol] = _body.Written.Contains(local.Symbol) ? Reads.Total : reads;
    }

    void Effect(IOperation operation)
    {
        switch (operation)
        {
            case ISimpleAssignmentOperation set when PlaceOf(set.Target) is { } place && !set.IsRef:
            {
                Use(set.Target);
                if (!Settled(place) && Bare(set.Value, set.Target.Type) is IBinaryOperation { OperatorKind: BinaryOperatorKind.Add or BinaryOperatorKind.Subtract } sum && Usual(sum.OperatorMethod, sum.Type))
                {
                    var plus = sum.OperatorKind == BinaryOperatorKind.Add;
                    var (own, amount) = PlaceOf(Bare(sum.LeftOperand, set.Target.Type)) == place ? (sum.LeftOperand, sum.RightOperand) : plus ? (sum.RightOperand, sum.LeftOperand) : (null, null);
                    if (own is not null && PlaceOf(Bare(own, set.Target.Type)) == place)
                    {
                        Use(Bare(own, set.Target.Type));
                        Add(set, place, amount!);
                        break;
                    }
                }
                var reads = Of(set.Value);
                Write(set.Syntax, place, reads == Reads.Fixed && Now != Often.ByTotal ? Change.Set : Change.Put);
                break;
            }
            case ICompoundAssignmentOperation { IsChecked: true } or IIncrementOrDecrementOperation { IsChecked: true } when operation.Type?.SpecialType is SpecialType.System_Byte or SpecialType.System_UInt16 or SpecialType.System_UInt32 or SpecialType.System_UInt64 && PlaceOf(((operation as IAssignmentOperation)?.Target ?? (operation as IIncrementOrDecrementOperation)?.Target)!) is { } held && !Settled(held):
                Refuse(operation.Syntax, $"'{Purity.Brief(operation.Syntax)}' throws below zero, which depends on the value that it changes; make it unchecked");
                break;
            case ICompoundAssignmentOperation change when PlaceOf(change.Target) is { } place:
                Use(change.Target);
                if (Settled(place))
                {
                    Of(change.Value);
                    Write(change.Syntax, place, Change.Put);
                }
                else if (change.OperatorKind is BinaryOperatorKind.Add or BinaryOperatorKind.Subtract && Usual(change.OperatorMethod, change.Type)) Add(change, place, change.Value);
                else if (change.OperatorKind == BinaryOperatorKind.Or && change.OperatorMethod is null && Of(change.Value) == Reads.Fixed) Write(change.Syntax, place, Change.Or);
                else Refuse(change.Syntax, $"'{Purity.Brief(change.Syntax)}' depends on the value that it changes, so every tick depends on the one before");
                break;
            case IIncrementOrDecrementOperation step when PlaceOf(step.Target) is { } place:
                Use(step.Target);
                if (!Settled(place) && !Usual(step.OperatorMethod, step.Type)) Refuse(step.Syntax, $"'{Purity.Brief(step.Syntax)}' depends on the value that it changes, so every tick depends on the one before");
                _linear &= Settled(place);
                Write(step.Syntax, place, Settled(place) ? Change.Put : Change.Add);
                break;
            case IInvocationOperation call when PlaceOf(call.Instance) is not null || call.Arguments.Any(a => PlaceOf(a.Value) is not null): Call(call); break;
            default: Of(operation); break;
        }
    }

    static IOperation Bare(IOperation operation, ITypeSymbol? field)
    {
        while (operation is IParenthesizedOperation || operation is IConversionOperation { OperatorMethod: null } cast && (Integral(cast.Type) && Integral(cast.Operand.Type) || Floating(cast.Type) && Floating(cast.Operand.Type))
            && Bytes(cast.Type!) >= Bytes(field!) && Bytes(cast.Operand.Type!) >= Bytes(field!))
            operation = operation is IParenthesizedOperation inner ? inner.Operand : ((IConversionOperation)operation).Operand;
        return operation;
    }

    void Add(IOperation at, string place, IOperation amount)
    {
        _linear &= Of(amount) == Reads.Scaled && Now != Often.ByTotal;
        Write(at.Syntax, place, Change.Add);
    }

    void Write(SyntaxNode at, string place, Change change)
    {
        if (change is Change.Put or Change.Set)
        {
            if (Now == Often.Always) _settled.Add(place);
            else if (!Settled(place))
            {
                _settled.Add(place);
                if (!_open.TryGetValue(place, out var open) || open.Often < Now) _open[place] = (Now, at);
            }
        }
        else if (Now == Often.ByTotal && change == Change.Or) Refuse(at, $"it changes '{Plainly(place)}' only for some of its totals, so the last tick alone doesn't decide the value");
        else if (Now != Often.Always) _sometimes = true;
        if (!_changes.TryGetValue(place, out var was) && change != Change.Add && _changes.Keys.FirstOrDefault(k => Covers(k, place)) is { } whole && _changes[whole] is Change.Put or Change.Set)
        {
            if (change == Change.Put) _changes[whole] = Change.Put;
        }
        else if (was == change || !_changes.ContainsKey(place)) _changes[place] = change;
        else if (was is Change.Put or Change.Set && change is Change.Put or Change.Set) _changes[place] = Change.Put;
        else Refuse(at, $"it changes '{Plainly(place)}' in two different ways");
    }

    void Call(IInvocationOperation call)
    {
        var method = call.TargetMethod;
        if (method.GetAttributes().Any(static a => a.AttributeClass?.Name == "ConditionalAttribute") || Purity.SourceOf(method, compilation) is null || !Symbols.Same(method, method.OriginalDefinition) || method.IsGenericMethod || method.MethodKind == MethodKind.LocalFunction || _depth == 8)
        {
            Refuse(call.Syntax, $"it hands a component to '{method.Name}', which can't be followed");
            return;
        }
        var inner = new Body { Own = Reads.Fixed };
        if (call.Instance is { } instance)
        {
            inner.This = PlaceOf(instance);
            if (inner.This is null) inner.Own = Of(instance) == Reads.Fixed ? Reads.Fixed : Reads.Total;
            else Use(instance);
        }
        foreach (var argument in call.Arguments)
            if (argument.Parameter is not { } parameter) Refuse(call.Syntax, $"'{Purity.Brief(call.Syntax)}' can't be followed");
            else if (parameter.RefKind == RefKind.Ref && PlaceOf(argument.Value) is { } place)
            {
                inner.Places[parameter] = place;
                Use(argument.Value);
            }
            else inner.Values[parameter] = Of(argument.Value) == Reads.Fixed && parameter.RefKind is not (RefKind.Ref or RefKind.Out) ? Reads.Fixed : Reads.Total;
        inner.Guard = Now;
        var (outer, often) = (_body, _often);
        (_body, _often) = (inner, Often.Always);
        _depth++;
        Follow(method);
        _depth--;
        (_body, _often) = (outer, often);
    }

    static bool Integral(ITypeSymbol? type) => type?.SpecialType is >= SpecialType.System_SByte and <= SpecialType.System_UInt64;
    static bool Floating(ITypeSymbol? type) => type?.SpecialType is SpecialType.System_Single or SpecialType.System_Double;
    static int Bytes(ITypeSymbol type) => type.SpecialType switch { SpecialType.System_SByte or SpecialType.System_Byte => 1, SpecialType.System_Int16 or SpecialType.System_UInt16 => 2, SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_Single => 4, _ => 8 };
    static bool Keeps(ITypeSymbol? from, ITypeSymbol? to) => Symbols.Same(from, to) || Floating(from) && Floating(to) || Integral(from) && Integral(to) && Bytes(to!) <= Bytes(from!);
    static bool Usual(IMethodSymbol? overload, ITypeSymbol? type) => overload is null ? Integral(type) || Floating(type) : Purity.Vector(overload.ContainingType);

    Reads Of(IOperation operation)
    {
        if (Why is not null) return Reads.Total;
        foreach (var inner in operation.DescendantsAndSelf())
        {
            if (!Rooted(inner) || _body.Done.Contains(inner)) continue;
            var whole = inner;
            while (whole.Parent is IFieldReferenceOperation field) whole = field;
            if (PlaceOf(whole) is { } place && Settled(place))
            {
                _body.Done.Add(inner);
                if (Changes(whole)) Write(whole.Syntax, place, Change.Put);
            }
            else Looks(inner);
        }
        return Amount(operation);
    }

    static bool Changes(IOperation place)
    {
        while (place.Parent is IParenthesizedOperation || place.Parent is IPropertyReferenceOperation { Instance: { } instance } && instance == place) place = place.Parent;
        return place.Parent switch
        {
            IAssignmentOperation set => set.Target == place,
            IIncrementOrDecrementOperation => true,
            IArgumentOperation { Parameter.RefKind: RefKind.Ref or RefKind.Out } => true,
            IInvocationOperation { TargetMethod.IsReadOnly: false } call => call.Instance == place,
            _ => false,
        };
    }

    Reads Amount(IOperation operation)
    {
        if (operation.ConstantValue.HasValue) return Reads.Fixed;
        switch (operation)
        {
            case IParenthesizedOperation inner: return Amount(inner.Operand);
            case ILocalReferenceOperation or IParameterReferenceOperation: return Mentions(operation) == Reads.Fixed ? Reads.Fixed : Sized(operation, _body.Values.TryGetValue(operation is ILocalReferenceOperation l ? l.Local : ((IParameterReferenceOperation)operation).Parameter, out var held) ? held : Reads.Total);
            case IFieldReferenceOperation { Instance: { } } when _body.Total is { } total && ChainOf(operation, total) is not null: return Sized(operation, Reads.Scaled);
            case IConversionOperation { OperatorMethod: null } cast: return Amount(cast.Operand) is var from && from == Reads.Scaled && !Keeps(cast.Operand.Type, cast.Type) ? Reads.Total : from;
            case IUnaryOperation { OperatorKind: UnaryOperatorKind.Minus or UnaryOperatorKind.Plus } unary when Usual(unary.OperatorMethod, unary.Type): return Amount(unary.Operand);
            case IBinaryOperation binary when Usual(binary.OperatorMethod, binary.Type):
            {
                Reads left = Amount(binary.LeftOperand), right = Amount(binary.RightOperand);
                if (left == Reads.Fixed && right == Reads.Fixed) return Reads.Fixed;
                return binary.OperatorKind switch
                {
                    BinaryOperatorKind.Add or BinaryOperatorKind.Subtract => left == Reads.Scaled && right == Reads.Scaled,
                    BinaryOperatorKind.Multiply => left == Reads.Scaled && right == Reads.Fixed || left == Reads.Fixed && right == Reads.Scaled,
                    BinaryOperatorKind.Divide => (Floating(binary.Type) || Purity.Vector(binary.Type, false)) && left == Reads.Scaled && right == Reads.Fixed,
                    _ => false,
                } ? Reads.Scaled : Reads.Total;
            }
            case IObjectCreationOperation { Initializer: null } made when Purity.Vector(made.Type):
            {
                var element = Element(made.Type);
                var parts = made.Arguments.Select(a => (Reads: Amount(a.Value) is var part && part == Reads.Scaled && !Keeps(Element(a.Value.Type), element) ? Reads.Total : part, Zero: a.Value.ConstantValue is { HasValue: true, Value: 0 or 0f or 0d })).ToList();
                return parts.All(static p => p.Reads == Reads.Fixed) ? Reads.Fixed : parts.All(static p => p.Reads == Reads.Scaled || p.Zero) ? Reads.Scaled : Reads.Total;
            }
            default: return Mentions(operation);
        }
    }

    static ITypeSymbol? Element(ITypeSymbol? type) => Purity.Vector(type) ? type!.GetMembers().OfType<IFieldSymbol>().FirstOrDefault(static f => !f.IsStatic)?.Type : type;

    static Reads Sized(IOperation operation, Reads reads) => reads == Reads.Scaled && (operation.Type?.TypeKind == TypeKind.Enum || operation.Type?.SpecialType is SpecialType.System_Boolean or SpecialType.System_Char) ? Reads.Total : reads;

    Reads Mentions(IOperation operation)
    {
        foreach (var inner in operation.DescendantsAndSelf())
            if (inner switch
                {
                    ILocalReferenceOperation local => _body.Places.ContainsKey(local.Local) || !_body.Values.TryGetValue(local.Local, out var held) || held != Reads.Fixed,
                    IParameterReferenceOperation parameter => _body.Places.ContainsKey(parameter.Parameter) || !_body.Values.TryGetValue(parameter.Parameter, out var given) || given != Reads.Fixed,
                    IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance } => _body.This is not null || _body.Own != Reads.Fixed,
                    IInvocationOperation { TargetMethod: { MethodKind: MethodKind.LocalFunction, IsStatic: false } } => true,
                    _ => false,
                }) return Reads.Total;
        return Reads.Fixed;
    }
}
