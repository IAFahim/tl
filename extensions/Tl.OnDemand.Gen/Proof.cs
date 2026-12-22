using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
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

internal sealed class Prover(CSharpCompilation compilation)
{
    enum Reads : byte { Fixed, Scaled, Total }

    enum Often : byte { Always, Sometimes, ByTotal }

    sealed class Scope
    {
        internal readonly Dictionary<ISymbol, Reads> Values = new(SymbolEqualityComparer.Default);
        internal readonly Dictionary<ISymbol, string> Places = new(SymbolEqualityComparer.Default);
        internal readonly Dictionary<ISymbol, string> Totals = new(SymbolEqualityComparer.Default);
        internal string? This;
        internal Reads ThisValue;
        internal Reads? Result;
        internal Often Often, Guard;
        internal int Loops;
    }

    readonly Dictionary<string, Change> _changes = new(StringComparer.Ordinal);
    readonly HashSet<string> _settled = new(StringComparer.Ordinal);
    readonly HashSet<string> _reads = new(StringComparer.Ordinal);
    readonly HashSet<string> _pairs = new(StringComparer.Ordinal);
    bool _blind, _linear = true, _sometimes;
    int _depth;
    Scope _scope = new();
    internal string? Why { get; private set; }
    internal SyntaxNode? Where { get; private set; }

    Reads Refuse(IOperation at, string why)
    {
        if (Why is null) (Why, Where) = (why, at.Syntax);
        return Reads.Total;
    }

    static string Tail(string path) => path.Substring(path.IndexOf('.') < 0 ? path.Length : path.IndexOf('.'));
    internal static bool Covers(string outer, string inner) => inner.StartsWith(outer, StringComparison.Ordinal) && (inner.Length == outer.Length || inner[outer.Length] == '.');
    static string Text(IOperation operation) => operation.Syntax.ToString();

    internal static IMethodSymbol? MethodOf(INamedTypeSymbol type, string name) => type.GetMembers(name).OfType<IMethodSymbol>().FirstOrDefault(static m => m.IsStatic && m.Arity == 0);

    internal KindProof? Kind(INamedTypeSymbol type, bool each)
    {
        var apply = MethodOf(type, "Apply")!;
        Run(apply, static (scope, method) =>
        {
            scope.Values[method.Parameters[0]] = Reads.Scaled;
            scope.Totals[method.Parameters[0]] = "";
            for (var i = 1; i < method.Parameters.Length; i++)
                if (method.Parameters[i].RefKind == RefKind.Ref) scope.Places[method.Parameters[i]] = i - 1 + "";
        });
        if (Why is null) Agree(apply);
        if (Why is not null) return null;
        var effects = _changes.Select(static c => new Effect(int.Parse(c.Key.Substring(0, c.Key.Length - Tail(c.Key).Length)), Tail(c.Key), c.Value)).OrderBy(static e => e.Parameter).ThenBy(static e => e.Path, StringComparer.Ordinal).ToList();
        var proof = new KindProof(effects, _reads.OrderBy(static r => r, StringComparer.Ordinal).ToList(), _linear, false);
        var sometimes = _sometimes;
        if (MethodOf(type, "Idle") is { } idle)
        {
            var resting = new Prover(compilation);
            resting.Run(idle, static (scope, method) => { foreach (var p in method.Parameters) if (p.RefKind == RefKind.Ref) scope.Places[p] = Symbols.Name(p.Type); });
            var written = resting._changes.Select(static c => c.Key).OrderBy(static p => p, StringComparer.Ordinal);
            var applied = _changes.Select(c => Symbols.Name(apply.Parameters[1 + int.Parse(c.Key.Substring(0, c.Key.Length - Tail(c.Key).Length))].Type) + Tail(c.Key)).OrderBy(static p => p, StringComparer.Ordinal);
            if (resting.Why is not null) (Why, Where) = (resting.Why, resting.Where);
            else if (sometimes || resting._sometimes || resting._changes.Any(static c => c.Value != Change.Set) || proof.Adds || !written.SequenceEqual(applied))
                (Why, Where) = ("its Idle has to put a fixed value in every field that its Apply replaces, and its Apply has to replace them every time", idle.DeclaringSyntaxReferences[0].GetSyntax());
            if (Why is not null) return null;
        }
        if (each) return proof;
        if (MethodOf(type, "Combine") is not { } combine) return proof;
        var folding = new Prover(compilation) { _blind = true };
        folding.Run(combine, static (scope, method) =>
        {
            scope.Places[method.Parameters[0]] = "0";
            scope.Values[method.Parameters[1]] = Reads.Scaled;
            scope.Totals[method.Parameters[1]] = "";
        });
        if (folding.Why is not null)
        {
            (Why, Where) = (folding.Why, folding.Where);
            return null;
        }
        var plain = folding._linear && folding._changes.Count != 0 && folding._changes.All(c => c.Value == Change.Add && folding._pairs.Contains(c.Key));
        return proof with { SumsUp = plain && proof.Linear && proof.Reads.All(r => folding._changes.Keys.Any(c => Covers(Tail(c), r))) };
    }

    internal bool Feeder(IMethodSymbol method)
    {
        _blind = true;
        Run(method, static (scope, m) => { foreach (var p in m.Parameters) scope.Values[p] = Reads.Total; scope.ThisValue = Reads.Total; });
        return Why is null;
    }

    void Agree(IMethodSymbol apply)
    {
        string? added = null, put = null;
        foreach (var change in _changes)
        {
            if (change.Value == Change.Add) added ??= change.Key;
            if (change.Value == Change.Put) put ??= change.Key;
            foreach (var other in _changes)
                if (other.Key != change.Key && other.Value != change.Value && Covers(change.Key, other.Key)) Mixed(change.Key, other.Key);
        }
        if (added is not null && put is not null) Mixed(added, put);

        void Mixed(string left, string right)
        {
            if (Why is null) (Why, Where) = ($"it adds to '{Name(left)}' and replaces '{Name(right)}'; split it into two kinds", apply.DeclaringSyntaxReferences[0].GetSyntax());
        }

        string Name(string path) => apply.Parameters[1 + int.Parse(path.Substring(0, path.Length - Tail(path).Length))].Name + Tail(path).Replace("@", "");
    }

    void Run(IMethodSymbol method, Action<Scope, IMethodSymbol> bind)
    {
        bind(_scope, method);
        Enter(method, method.DeclaringSyntaxReferences[0].GetSyntax());
    }

    void Enter(IMethodSymbol method, SyntaxNode syntax)
    {
        if (compilation.GetSemanticModel(syntax.SyntaxTree).GetOperation(syntax) is { } body) Do(body);
        else if (Why is null) (Why, Where) = ($"'{method.Name}' has no body that can be checked", syntax);
    }

    Often Now => (Often)Math.Max((byte)_scope.Often, (byte)_scope.Guard);

    void When(IOperation? condition, Action run)
    {
        var before = _scope.Often;
        if (condition is not null)
        {
            var reads = Of(condition);
            _scope.Often = (Often)Math.Max((byte)before, (byte)(condition.ConstantValue.HasValue ? Often.Always : reads == Reads.Fixed ? Often.Sometimes : Often.ByTotal));
        }
        run();
        _scope.Often = before;
    }

    T When<T>(IOperation condition, Func<T> run)
    {
        T result = default!;
        When(condition, () => { result = run(); });
        return result;
    }

    void Do(IOperation? operation)
    {
        if (operation is null || Why is not null) return;
        switch (operation)
        {
            case IMethodBodyOperation body: Do(body.BlockBody ?? body.ExpressionBody); break;
            case IConstructorBodyOperation made: Do(made.Initializer); Do(made.BlockBody ?? made.ExpressionBody); break;
            case IBlockOperation block: foreach (var inner in block.Operations) Do(inner); break;
            case IExpressionStatementOperation statement: Do(statement.Operation); break;
            case IVariableDeclarationGroupOperation group: foreach (var inner in group.Declarations) Do(inner); break;
            case IVariableDeclarationOperation declaration: foreach (var inner in declaration.Declarators) Declare(inner, inner.Initializer ?? declaration.Initializer); break;
            case IVariableInitializerOperation initializer: Of(initializer.Value); break;
            case IEmptyOperation: break;
            case IReturnOperation result:
                if (result.ReturnedValue is { } value) 
                {
                    var given = Conditional(value.Type?.SpecialType == SpecialType.System_Void ? Void(value) : Of(value));
                    _scope.Result = _scope.Result is { } before ? Join(before, given) : given;
                }
                Guard();
                break;
            case IConditionalOperation choice: When(choice.Condition, () => { Do(choice.WhenTrue); Do(choice.WhenFalse); }); break;
            case ISwitchOperation choice:
                When(choice.Value, () =>
                {
                    foreach (var section in choice.Cases)
                    {
                        foreach (var clause in section.Clauses)
                            if (clause is ISingleValueCaseClauseOperation single) Of(single.Value);
                            else if (clause is IPatternCaseClauseOperation { Guard: { } guard } && Of(guard) != Reads.Fixed) _scope.Often = Often.ByTotal;
                        foreach (var inner in section.Body)
                            if (inner is not IBranchOperation { BranchKind: BranchKind.Break }) Do(inner);
                    }
                });
                break;
            case IForLoopOperation or IWhileLoopOperation: Loop((ILoopOperation)operation); break;
            case IBranchOperation { BranchKind: BranchKind.Break or BranchKind.Continue }: Guard(); break;
            default: Void(operation); break;
        }
    }

    void Guard() => _scope.Guard = Now;

    void Loop(ILoopOperation loop)
    {
        var guard = _scope.Guard;
        _scope.Loops++;
        if (loop is IForLoopOperation start) foreach (var inner in start.Before) Do(inner);
        int known;
        do
        {
            known = Known();
            When(loop is IForLoopOperation counted ? counted.Condition : ((IWhileLoopOperation)loop).Condition, () =>
            {
                Do(loop.Body);
                if (loop is IForLoopOperation next) foreach (var inner in next.AtLoopBottom) Do(inner);
            });
        } while (Why is null && Known() != known);
        _scope.Loops--;
        _scope.Guard = guard;

        int Known() => _scope.Values.Values.Sum(static v => 1 + (int)v) + 1000 * (int)_scope.Guard;
    }

    void Declare(IVariableDeclaratorOperation local, IVariableInitializerOperation? initializer)
    {
        if (initializer is null) { _scope.Values[local.Symbol] = Reads.Fixed; return; }
        if (local.Symbol.IsRef && PlaceOf(initializer.Value) is { } place) _scope.Places[local.Symbol] = place;
        else if (local.Symbol.IsRef && !_blind) Refuse(local, $"'{Text(local)}' holds a reference that can't be followed");
        else _scope.Values[local.Symbol] = Conditional(Of(initializer.Value));
    }

    static Reads Join(Reads left, Reads right) => left == right ? left : Reads.Total;
    Reads Conditional(Reads value) => Now == Often.ByTotal ? Reads.Total : value;

    Reads Void(IOperation operation)
    {
        switch (operation)
        {
            case ISimpleAssignmentOperation set: return Assign(set);
            case ICompoundAssignmentOperation change:
            {
                var value = Of(change.Value);
                if (PlaceOf(change.Target) is not { } place) return Local(change.Target, Reads.Total);
                var add = change.OperatorKind is BinaryOperatorKind.Add or BinaryOperatorKind.Subtract && Plain(change.OperatorMethod, change.Type);
                if (add) Add(change, place, value, change.Value, change.OperatorKind == BinaryOperatorKind.Add);
                else if (change.OperatorKind == BinaryOperatorKind.Or && value == Reads.Fixed && change.OperatorMethod is null) Write(change, place, Change.Or);
                else if (!_blind) Refuse(change, $"'{Text(change)}' depends on the value that it changes");
                else Write(change, place, Change.Put);
                return Reads.Total;
            }
            case IIncrementOrDecrementOperation step:
                if (PlaceOf(step.Target) is not { } stepped) return Local(step.Target, Reads.Total);
                Add(step, stepped, Reads.Fixed, null, true);
                return Reads.Total;
            default: return Of(operation);
        }
    }

    Reads Assign(ISimpleAssignmentOperation set)
    {
        if (set.IsRef) return Refuse(set, $"'{Text(set)}' holds a reference that can't be followed");
        if (set.Target is IDiscardOperation) return Of(set.Value);
        if (PlaceOf(set.Target) is not { } place) return Local(set.Target, Conditional(Of(set.Value)));
        if (Whole(set.Value) is IBinaryOperation { OperatorKind: BinaryOperatorKind.Add or BinaryOperatorKind.Subtract } sum && Plain(sum.OperatorMethod, sum.Type))
        {
            if (PlaceOf(Whole(sum.LeftOperand)) == place)
            {
                Add(set, place, Of(sum.RightOperand), sum.RightOperand, sum.OperatorKind == BinaryOperatorKind.Add);
                return Reads.Total;
            }
            if (sum.OperatorKind == BinaryOperatorKind.Add && PlaceOf(Whole(sum.RightOperand)) == place)
            {
                Add(set, place, Of(sum.LeftOperand), sum.LeftOperand, true);
                return Reads.Total;
            }
        }
        var value = Of(set.Value);
        Write(set, place, value == Reads.Fixed ? Change.Set : Change.Put);
        return value;
    }

    static IOperation Whole(IOperation operation)
    {
        while (operation is IParenthesizedOperation or IConversionOperation { OperatorMethod: null })
        {
            if (operation is IConversionOperation cast && !(Integral(cast.Type) && Integral(cast.Operand.Type) || Symbols.Same(cast.Type, cast.Operand.Type))) break;
            operation = operation is IParenthesizedOperation inner ? inner.Operand : ((IConversionOperation)operation).Operand;
        }
        return operation;
    }

    Reads Local(IOperation target, Reads value)
    {
        ISymbol? symbol = target switch { ILocalReferenceOperation local => local.Local, IParameterReferenceOperation parameter => parameter.Parameter, _ => null };
        if (symbol is null)
        {
            var root = target;
            while (root is IFieldReferenceOperation { Instance: { } instance }) root = instance;
            if (root is ILocalReferenceOperation or IParameterReferenceOperation or IInstanceReferenceOperation) return Local(root is IInstanceReferenceOperation ? target : root, Reads.Total, root);
            return Refuse(target, $"it writes '{Text(target)}', which isn't one of its components");
        }
        _scope.Totals.Remove(symbol);
        _scope.Values[symbol] = _scope.Loops == 0 && Now == Often.Always ? value : _scope.Values.TryGetValue(symbol, out var was) ? Join(was, value) : value;
        return value;
    }

    Reads Local(IOperation target, Reads value, IOperation root)
    {
        if (root is IInstanceReferenceOperation) _scope.ThisValue = Reads.Total;
        else Local(target, value);
        return value;
    }

    void Add(IOperation at, string place, Reads value, IOperation? amount, bool plus)
    {
        if (plus && amount is not null && TotalOf(Same(amount)) == Tail(place) && Now == Often.Always && _scope.Loops == 0 && !_changes.ContainsKey(place)) _pairs.Add(place);
        else _pairs.Remove(place);
        if (_settled.Any(s => Covers(s, place)))
        {
            Write(at, place, Change.Put);
            return;
        }
        if (value != Reads.Scaled || Now == Often.ByTotal || amount is not null && !Keeps(amount.Type, at.Type)) _linear = false;
        if (_scope.Loops != 0) _linear = false;
        Write(at, place, Change.Add);
    }

    static IOperation Same(IOperation operation)
    {
        while (operation is IParenthesizedOperation or IConversionOperation { OperatorMethod: null, Conversion.IsIdentity: true })
            operation = operation is IParenthesizedOperation inner ? inner.Operand : ((IConversionOperation)operation).Operand;
        return operation;
    }

    void Write(IOperation at, string place, Change change)
    {
        var settled = _settled.Any(s => Covers(s, place));
        if (change != Change.Add && !settled)
        {
            if (Now == Often.ByTotal && !_blind) Refuse(at, $"'{Text(at)}' runs only for some of its totals, so the last tick alone doesn't decide the value");
            if (Now == Often.Sometimes) _sometimes = true;
            if (Now == Often.Always && change != Change.Or) _settled.Add(place);
        }
        if (settled && !_changes.ContainsKey(place))
        {
            if (change != Change.Set) _changes[_changes.Keys.First(k => Covers(k, place))] = Change.Put;
            return;
        }
        if (!_changes.TryGetValue(place, out var was)) _changes[place] = change;
        else if (was != change)
        {
            if (was is Change.Put or Change.Set && settled) _changes[place] = Change.Put;
            else if (_blind) _changes[place] = Change.Put;
            else Refuse(at, $"it changes '{Tail(place).TrimStart('.').Replace("@", "")}' in two different ways");
        }
    }

    string? PlaceOf(IOperation? operation) => operation switch
    {
        IParameterReferenceOperation parameter => _scope.Places.TryGetValue(parameter.Parameter, out var place) ? place : null,
        ILocalReferenceOperation local => _scope.Places.TryGetValue(local.Local, out var place) ? place : null,
        IInstanceReferenceOperation => _scope.This,
        IParenthesizedOperation inner => PlaceOf(inner.Operand),
        IConversionOperation { Conversion.IsIdentity: true } same => PlaceOf(same.Operand),
        IFieldReferenceOperation { Instance: { } instance } field => PlaceOf(instance) is { } place ? place + ".@" + field.Field.Name : null,
        _ => null,
    };

    string? TotalOf(IOperation? operation) => operation switch
    {
        IParameterReferenceOperation parameter => _scope.Totals.TryGetValue(parameter.Parameter, out var path) ? path : null,
        IParenthesizedOperation inner => TotalOf(inner.Operand),
        IFieldReferenceOperation { Instance: { } instance } field => TotalOf(instance) is { } path ? path + ".@" + field.Field.Name : null,
        _ => null,
    };

    static bool Integral(ITypeSymbol? type) => type?.SpecialType is >= SpecialType.System_SByte and <= SpecialType.System_UInt64;
    static bool Floating(ITypeSymbol? type) => type?.SpecialType is SpecialType.System_Single or SpecialType.System_Double;
    static int Bytes(ITypeSymbol type) => type.SpecialType switch { SpecialType.System_SByte or SpecialType.System_Byte => 1, SpecialType.System_Int16 or SpecialType.System_UInt16 => 2, SpecialType.System_Int32 or SpecialType.System_UInt32 => 4, _ => 8 };
    static bool Keeps(ITypeSymbol? from, ITypeSymbol? to) => Symbols.Same(from, to) || Floating(from) && Floating(to) || Integral(from) && Integral(to) && Bytes(to!) <= Bytes(from!);

    static bool Vector(ITypeSymbol? type) => type is INamedTypeSymbol { IsValueType: true } named && (named.ContainingNamespace?.ToDisplayString(), named.Name) is
        ("Tl.Mathematics" or "Unity.Mathematics", "float2" or "float3" or "float4" or "double2" or "double3" or "double4" or "int2" or "int3" or "int4")
        or ("System.Numerics" or "UnityEngine", "Vector2" or "Vector3" or "Vector4");

    static bool Plain(IMethodSymbol? overload, ITypeSymbol? type) => overload is null ? Integral(type) || Floating(type) : Vector(overload.ContainingType);

    static bool Trusted(INamedTypeSymbol? type) => type is not null && (KindProof.Shipped(type.ContainingAssembly) || Vector(type) || type.ToDisplayString() is "System.Math" or "System.MathF" or "System.BitConverter" or "System.Numerics.BitOperations" or "Unity.Mathematics.math" or "UnityEngine.Mathf"
        || type.SpecialType is >= SpecialType.System_Boolean and <= SpecialType.System_Double);

    Reads Most(IEnumerable<IOperation?> operations)
    {
        var most = Reads.Fixed;
        foreach (var operation in operations) if (operation is not null && Of(operation) != Reads.Fixed) most = Reads.Total;
        return most;
    }

    Reads Of(IOperation operation)
    {
        if (Why is not null) return Reads.Total;
        if (operation.ConstantValue.HasValue) return Reads.Fixed;
        if (PlaceOf(operation) is { } place)
            return _blind || _settled.Any(s => Covers(s, place)) ? Reads.Total : Refuse(operation, $"it looks at '{Text(operation)}', a value that it changes itself, so every tick depends on the one before");
        if (TotalOf(operation) is { } path)
        {
            _reads.Add(path);
            return operation.Type?.SpecialType == SpecialType.System_Boolean || operation.Type?.TypeKind == TypeKind.Enum ? Reads.Total : Reads.Scaled;
        }
        switch (operation)
        {
            case IParenthesizedOperation inner: return Of(inner.Operand);
            case IArgumentOperation argument: return Of(argument.Value);
            case ILiteralOperation or IDefaultValueOperation or ISizeOfOperation or ITypeOfOperation or INameOfOperation or IOmittedArgumentOperation: return Reads.Fixed;
            case ILocalReferenceOperation local: return _scope.Values.TryGetValue(local.Local, out var held) ? held : Reads.Total;
            case IParameterReferenceOperation parameter: return _scope.Values.TryGetValue(parameter.Parameter, out var given) ? given : Reads.Fixed;
            case IInstanceReferenceOperation: return _scope.ThisValue;
            case IFieldReferenceOperation { Instance: null } fixedField:
                return fixedField.Field.IsReadOnly || Trusted(fixedField.Field.ContainingType) ? Reads.Fixed : Refuse(operation, $"it reads '{Text(operation)}', a static field that can change between ticks");
            case IFieldReferenceOperation field:
                if (field.Field.ContainingType.IsReferenceType && !field.Field.IsReadOnly) return Refuse(operation, $"it reads '{Text(operation)}', which can change between ticks");
                return Of(field.Instance!) == Reads.Fixed ? Reads.Fixed : Reads.Total;
            case IArrayElementReferenceOperation element: return Most([element.ArrayReference, .. element.Indices]);
            case IPropertyReferenceOperation property: return Property(property);
            case IConversionOperation cast:
            {
                var from = Of(cast.Operand);
                if (cast.OperatorMethod is { } convert && !Trusted(convert.ContainingType) && !Vector(cast.Type) && !Vector(cast.Operand.Type)) return Call(cast, convert, null, [cast.Operand]);
                return from == Reads.Scaled && !Keeps(cast.Operand.Type, cast.Type) ? Reads.Total : from;
            }
            case IUnaryOperation unary:
            {
                var value = Of(unary.Operand);
                if (unary.OperatorMethod is { } sign && !Trusted(sign.ContainingType)) return Call(unary, sign, null, [unary.Operand]);
                return value == Reads.Fixed || unary.OperatorKind is UnaryOperatorKind.Minus or UnaryOperatorKind.Plus ? value : Reads.Total;
            }
            case IBinaryOperation binary: return Binary(binary);
            case IConditionalOperation choice:
            {
                var (yes, no) = When(choice.Condition, () => (Of(choice.WhenTrue), choice.WhenFalse is { } other ? Of(other) : Reads.Fixed));
                return Of(choice.Condition) == Reads.Fixed ? Join(yes, no) : Reads.Total;
            }
            case ISwitchExpressionOperation choice:
            {
                var value = Of(choice.Value);
                foreach (var arm in choice.Arms) if (arm.Guard is { } guard && Of(guard) != Reads.Fixed) value = Reads.Total;
                var arms = When(choice.Value, () => choice.Arms.Select(a => Of(a.Value)).ToList());
                return value == Reads.Fixed && arms.Distinct().Count() == 1 ? arms[0] : value == Reads.Fixed && arms.All(static a => a == Reads.Fixed) ? Reads.Fixed : Reads.Total;
            }
            case IIsPatternOperation test: return Of(test.Value);
            case ITupleOperation tuple: return Most(tuple.Elements);
            case IInvocationOperation call: return Call(call, call.TargetMethod, call.Instance, call.Arguments.OrderBy(static a => a.Parameter!.Ordinal).Select(static a => a.Value).ToList());
            case IObjectCreationOperation made: return Make(made);
            case ISimpleAssignmentOperation or ICompoundAssignmentOperation or IIncrementOrDecrementOperation: return Void(operation);
            case IThrowOperation when _blind: return Reads.Total;
            default: return Refuse(operation, $"'{Text(operation)}' is code that can't be checked");
        }
    }

    Reads Binary(IBinaryOperation binary)
    {
        var left = Of(binary.LeftOperand);
        var right = binary.OperatorKind is BinaryOperatorKind.ConditionalAnd or BinaryOperatorKind.ConditionalOr ? When(binary.LeftOperand, () => Of(binary.RightOperand)) : Of(binary.RightOperand);
        if (binary.OperatorMethod is { } overload && !Trusted(overload.ContainingType)) return Call(binary, overload, null, [binary.LeftOperand, binary.RightOperand]);
        if (left == Reads.Fixed && right == Reads.Fixed) return Reads.Fixed;
        var whole = Integral(binary.Type);
        switch (binary.OperatorKind)
        {
            case BinaryOperatorKind.Add or BinaryOperatorKind.Subtract: return left == Reads.Scaled && right == Reads.Scaled ? Reads.Scaled : Reads.Total;
            case BinaryOperatorKind.Multiply: return left == Reads.Scaled && right == Reads.Fixed || left == Reads.Fixed && right == Reads.Scaled ? Reads.Scaled : Reads.Total;
            case BinaryOperatorKind.Divide or BinaryOperatorKind.Remainder when whole && right != Reads.Fixed && !_blind: return Refuse(binary, $"'{Text(binary)}' divides by its total, which can be zero");
            case BinaryOperatorKind.Divide: return !whole && left == Reads.Scaled && right == Reads.Fixed ? Reads.Scaled : Reads.Total;
            default: return Reads.Total;
        }
    }

    Reads Property(IPropertyReferenceOperation property)
    {
        var from = property.Instance is null ? Reads.Fixed : Of(property.Instance);
        var most = Most(property.Arguments) == Reads.Fixed ? from : Reads.Total;
        if (Trusted(property.Property.ContainingType)) return most == Reads.Fixed ? Reads.Fixed : Reads.Total;
        var getter = property.Property.GetMethod;
        if (getter?.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is { } syntax && (syntax is not Microsoft.CodeAnalysis.CSharp.Syntax.AccessorDeclarationSyntax accessor || accessor.Body is not null || accessor.ExpressionBody is not null))
            return Body(property, getter, syntax, property.Instance, property.Arguments.Select(static a => a.Value).ToList());
        if (property.Property.DeclaringSyntaxReferences.Length != 0 && (property.Property.IsReadOnly || property.Instance is not null && property.Property.ContainingType.IsValueType)) return most;
        return Refuse(property, $"it reads '{Text(property)}', which can change between ticks or can't be checked from here");
    }

    Reads Make(IObjectCreationOperation made)
    {
        var parts = made.Arguments.Select(static a => a.Value).ToList();
        var straight = made.Constructor is null || made.Constructor.IsImplicitlyDeclared || Vector(made.Type);
        var all = straight ? Reads.Fixed : Call(made, made.Constructor!, null, parts);
        if (made.Initializer is { } initializer)
            foreach (var inner in initializer.Initializers)
                if (inner is ISimpleAssignmentOperation set) parts.Add(set.Value);
                else return Refuse(inner, $"'{Text(inner)}' is code that can't be checked");
        if (all != Reads.Fixed) return Reads.Total;
        var scaled = false;
        var others = false;
        foreach (var part in parts)
        {
            var value = Of(part);
            scaled |= value != Reads.Fixed;
            others |= value == Reads.Total || value == Reads.Fixed && !(part.ConstantValue is { HasValue: true, Value: { } constant } && Convert.ToDouble(constant is bool or char ? 1 : constant) == 0);
        }
        return !scaled ? Reads.Fixed : others ? Reads.Total : Reads.Scaled;
    }

    Reads Call(IOperation at, IMethodSymbol method, IOperation? instance, IReadOnlyList<IOperation> arguments)
    {
        if (Trusted(method.ContainingType) && method.DeclaringSyntaxReferences.Length == 0)
        {
            var most = instance is null ? Reads.Fixed : Of(instance);
            for (var i = 0; i < arguments.Count; i++)
                if (method.Parameters[i].RefKind is RefKind.Ref or RefKind.Out)
                {
                    if (PlaceOf(arguments[i]) is not null) return Refuse(at, $"'{Text(at)}' changes a component where it can't be checked");
                    if (arguments[i] is ILocalReferenceOperation local) _scope.Values[local.Local] = Reads.Total;
                }
                else if (Of(arguments[i]) != Reads.Fixed) most = Reads.Total;
            return most == Reads.Fixed ? Reads.Fixed : Reads.Total;
        }
        if (method.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is not { } syntax || method.IsVirtual || method.IsAbstract || method.IsOverride || method.MethodKind == MethodKind.LocalFunction)
            return Refuse(at, $"it calls '{method.ContainingType?.Name}.{method.Name}', which can't be checked from here");
        return Body(at, method, syntax, instance, arguments);
    }

    Reads Body(IOperation at, IMethodSymbol method, SyntaxNode syntax, IOperation? instance, IReadOnlyList<IOperation> arguments)
    {
        if (_depth == 8) return Refuse(at, $"it calls '{method.Name}' too deeply to be checked");
        var inner = new Scope { Often = Now, Loops = _scope.Loops };
        if (instance is not null)
        {
            inner.This = PlaceOf(instance);
            if (inner.This is null) inner.ThisValue = Of(instance) == Reads.Fixed ? Reads.Fixed : Reads.Total;
        }
        for (var i = 0; i < method.Parameters.Length && i < arguments.Count; i++)
            if (method.Parameters[i].RefKind is not RefKind.None && PlaceOf(arguments[i]) is { } place) inner.Places[method.Parameters[i]] = place;
            else if (method.Parameters[i].RefKind == RefKind.Out) { }
            else
            {
                inner.Values[method.Parameters[i]] = Of(arguments[i]);
                if (method.Parameters[i].RefKind == RefKind.Ref && arguments[i] is not ILocalReferenceOperation) return Refuse(at, $"'{Text(at)}' passes a reference that can't be followed");
            }
        var outer = _scope;
        _scope = inner;
        _depth++;
        Enter(method, syntax);
        _depth--;
        _scope = outer;
        for (var i = 0; i < method.Parameters.Length && i < arguments.Count; i++)
            if (method.Parameters[i].RefKind is RefKind.Ref or RefKind.Out)
            {
                var target = arguments[i] is IDeclarationExpressionOperation declared ? declared.Expression : arguments[i];
                if (target is ILocalReferenceOperation local && !_scope.Places.ContainsKey(local.Local)) _scope.Values[local.Local] = Reads.Total;
            }
        return inner.Result ?? Reads.Fixed;
    }
}
