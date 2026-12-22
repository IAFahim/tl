using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Tl.Gen.CSharp.Model;
using static Microsoft.CodeAnalysis.OperationKind;
using static Microsoft.CodeAnalysis.Operations.BinaryOperatorKind;

namespace Tl.Gen.CSharp.Analysis;

internal static partial class SystemReader
{
    internal const int Sum = 1, Max = 2, Min = 3, Bits = 4, Highest = 5, Last = 6, Edge = 7;

    static KindDecl Infer(KindDecl kind, INamedTypeSymbol type, Compilation compilation)
    {
        var apply = ApplyLike(type, "Apply")!;
        if (Body(ApplyLike(type, "Combine")!, compilation) is not IMethodBodyOperation body || !IsPure(apply, compilation)) return kind;
        var steps = (body.BlockBody ?? body.ExpressionBody)!.Operations.Select(Step).ToList();
        return steps.Count > 0 && steps.All(s => s.Op == steps[0].Op && (steps.Count == 1 || s.At != "")) ? Shaped(kind, apply.Parameters[0].Type, steps[0].Op, steps[0].By, steps.ConvertAll(static s => s.At)) : kind;
    }

    internal static KindDecl Shaped(KindDecl kind, ITypeSymbol value, int op, string by = "", List<string>? steps = null)
    {
        var lanes = new List<LaneField>();
        if (op == Last) lanes.Add(new("", "ulong"));
        if (kind.ValueTypeName.EndsWith("?") || op < Highest && value.GetMembers().OfType<IFieldSymbol>().Any(Placed)) return kind;
        var known = op == Last ? Flatten(value, "", lanes) : op is > 0 and < Edge && LaneFieldsOf(value, op, by.TrimStart('@'), lanes).Length == 0;
        if (!known && (op < Highest || steps?[0] is not (null or "")) || steps?[0].Length > 0 && lanes.Skip(op / Last).Any(lane => steps.Count(s => lane.Path == s || lane.Path.StartsWith(s + ".", StringComparison.Ordinal)) != 1)) return kind;
        var ordered = op == Sum && lanes.Any(static l => l.Type is "float" or "double");
        known &= kind.Group == "";
        return kind with { Inferred = true, Ordered = ordered, Monoid = known ? Math.Min(op, Highest) : 0, LaneFields = known ? lanes : [] };
    }

    static bool Placed(IFieldSymbol field) => field.GetAttributes().Any(static a => a.AttributeClass?.Name == "FieldOffsetAttribute");

    static string? At(IOperation op, int side) => op switch
    {
        IConversionOperation { IsImplicit: true, OperatorMethod: null } c => At(c.Operand, side),
        IParameterReferenceOperation p when p.Parameter.Ordinal == side => "",
        IFieldReferenceOperation { Instance: { } from, Field: var f } when At(from, side) is { } root && !Placed(f) => root + (root == "" ? "@" : ".@") + f.Name,
        _ => null,
    };

    static (string At, int Op, string By) Step(IOperation op)
    {
        while (op is IBlockOperation { Operations.Length: 1 } or IExpressionStatementOperation) op = op is IBlockOperation b ? b.Operations[0] : ((IExpressionStatementOperation)op).Operation;
        if (op is IConditionalOperation { WhenFalse: null } test && Step(test.WhenTrue) is { Op: Last } set) return Rank(test.Condition, set.At, 0);
        if (op is not IAssignmentOperation { Target: var to, Value: var from } || At(to, 0) is not { } at) return default;
        bool Both(IOperation a, IOperation b) => At(a, 0) == at && At(b, 1) == at || At(a, 1) == at && At(b, 0) == at;
        (string, int, string) Join(BinaryOperatorKind kind, IMethodSymbol? method) => method is null || IsMath(method) ? (at, kind == Add ? Sum : kind is Or or ConditionalOr ? Bits : 0, "") : default;
        return (op, from) switch
        {
            (ICompoundAssignmentOperation { IsChecked: false } c, _) when At(from, 1) == at => Join(c.OperatorKind, c.OperatorMethod),
            (not ISimpleAssignmentOperation, _) => default,
            _ when At(from, 1) == at => (at, Last, ""),
            (_, IBinaryOperation { IsChecked: false } b) when Both(b.LeftOperand, b.RightOperand) => Join(b.OperatorKind, b.OperatorMethod),
            (_, IInvocationOperation { Arguments: { Length: 2 } a, TargetMethod: { Name: "Max" or "max" or "Min" or "min" } m }) when IsMath(m) && Both(a[0].Value, a[1].Value) => (at, m.Name[1] == 'a' ? Max : Min, ""),
            (_, IConditionalOperation { WhenFalse: { } no } c) when Both(c.WhenTrue, no) => Rank(c.Condition, at, At(no, 1) == at ? 3 : 0),
            _ => default,
        };
    }

    static (string At, int Op, string By) Rank(IOperation test, string at, int turn)
    {
        if (test is not IBinaryOperation { OperatorMethod: null, LeftOperand: { Type.SpecialType: >= SpecialType.System_Int32 and <= SpecialType.System_UInt64 } left } b) return default;
        var next = At(left, 1) is null ? 0 : 1;
        var wins = b.OperatorKind switch { LessThan => 0, LessThanOrEqual => 1, GreaterThan => 2, GreaterThanOrEqual => 3, _ => 4 } ^ turn ^ 2 - 2 * next;
        return wins > 3 || At(left, next) is not { } by || At(b.RightOperand, 1 - next) != by ? default : by == at ? (at, wins > 1 ? Max : Min, "") : at == "" ? (at, wins == 3 ? Highest : Edge, by) : default;
    }

    static bool IsMath(IMethodSymbol method)
        => method.ContainingType is var type && type.ContainingNamespace.ToDisplayString() is var name && (name is "Tl.Mathematics" or "Unity.Mathematics" || name == "System" && type.Name is "Math" or "MathF");

    static bool IsPureFeeder(INamedTypeSymbol type, IMethodSymbol method, ContractSet contracts, Compilation compilation)
        => type.GetMembers("Fold").Append(method).All(member => IsPure(member, compilation))
            && type.AllInterfaces.Where(face => Symbols.Same(face.OriginalDefinition, contracts.Track)).SelectMany(static face => face.TypeArguments).All(side => side.AllInterfaces
                .Where(face => Symbols.Same(face.OriginalDefinition, contracts.Blend)).All(face => IsPure(side.FindImplementationForInterfaceMember(face.GetMembers("Blend")[0]), compilation)));

    static IOperation? Body(ISymbol method, Compilation compilation)
        => Symbols.Site(method, null!) is { } syntax && compilation.ContainsSyntaxTree(syntax.SyntaxTree) ? compilation.GetSemanticModel(syntax.SyntaxTree).GetOperation(syntax) : null;

    static bool IsPure(ISymbol? member, Compilation compilation, HashSet<ISymbol>? seen = null)
    {
        if (member?.OriginalDefinition is not IMethodSymbol { ContainingType: var type } method) return false;
        if (type.TypeKind == TypeKind.Interface || !type.IsValueType && (method.IsVirtual || method.IsAbstract || method.IsOverride)) return false;
        if (!(seen ??= new(SymbolEqualityComparer.Default)).Add(method)) return true;
        bool Calls(IMethodSymbol? called) => called is null || IsPure(called, compilation, seen);
        var site = Symbols.Site(method, null!);
        if (method.MethodKind == MethodKind.Constructor && (method.IsImplicitlyDeclared || type.GetMembers().Any(static m => !m.IsStatic && Symbols.Site(m, null!) is VariableDeclaratorSyntax { Initializer: { } } or PropertyDeclarationSyntax { Initializer: { } }))) return method.IsImplicitlyDeclared;
        if (site is ParameterSyntax or TypeDeclarationSyntax or AccessorDeclarationSyntax { Body: null, ExpressionBody: null }) return method is { IsStatic: false, IsExtern: false };
        if (Body(method, compilation) is not { } body) return IsMath(method) || method.IsStatic && (type.SpecialType is >= SpecialType.System_Boolean and <= SpecialType.System_Double || type is { Name: "BitConverter", ContainingNamespace.Name: "System" }) && method.Parameters.All(static p => p.Type.IsUnmanagedType) || type is { Name: "Frame" or "TlFrame" or "MarkerFrame" or "TlCurve" or "TlNoSettings", ContainingNamespace: { Name: "Tl", ContainingNamespace.IsGlobalNamespace: true } };
        return body.DescendantsAndSelf().All(op => op switch
        {
            IInvocationOperation o => Calls(o.TargetMethod),
            IPropertyReferenceOperation o => Calls(o.Property.GetMethod) && Calls(o.Property.SetMethod),
            IFieldReferenceOperation { Field: var f } => !f.IsStatic || f.IsConst || f.IsReadOnly && f.Type.IsUnmanagedType,
            IObjectCreationOperation o => o.Type!.IsValueType && Calls(o.Constructor),
            IBinaryOperation o => Calls(o.OperatorMethod),
            IUnaryOperation o => Calls(o.OperatorMethod),
            IConversionOperation o => Calls(o.OperatorMethod),
            IIncrementOrDecrementOperation o => Calls(o.OperatorMethod),
            ICompoundAssignmentOperation o => Calls(o.OperatorMethod) && Calls(o.InConversion.MethodSymbol) && Calls(o.OutConversion.MethodSymbol),
            ILoopOperation o => o.LoopKind != LoopKind.ForEach,
            { Kind: var kind } => kind is MethodBody or ConstructorBody or LocalFunction or Block or ExpressionStatement or Return or Empty or Branch or VariableDeclarationGroup or VariableDeclaration or VariableDeclarator or VariableInitializer
                or DeclarationExpression or Literal or DefaultValue or SizeOf or ParameterReference or LocalReference or InstanceReference or Argument or SimpleAssignment or Conditional or Parenthesized or ObjectOrCollectionInitializer
                or MemberInitializer or Switch or SwitchCase or CaseClause or SwitchExpression or SwitchExpressionArm or IsPattern or ConstantPattern or DiscardPattern or RelationalPattern or BinaryPattern or NegatedPattern,
        });
    }
}
