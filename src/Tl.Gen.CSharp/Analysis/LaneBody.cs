using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Tl.Gen.CSharp.Model;

namespace Tl.Gen.CSharp.Analysis;

internal sealed class LaneBody
{
    const string V = "System.Runtime.Intrinsics.Vector256";
    readonly IMethodSymbol _method;
    readonly SemanticModel _model;
    readonly List<LaneRead> _reads = [];
    string _code = "";

    LaneBody(IMethodSymbol method, SemanticModel model) => (_method, _model) = (method, model);

    internal static LaneCode? Of(IMethodSymbol method, Compilation compilation)
    {
        if (compilation.Options is CSharpCompilationOptions { CheckOverflow: true } || compilation.GetTypeByMetadataName("Tl.KindSimd") is null || method.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is not MethodDeclarationSyntax syntax || !compilation.ContainsSyntaxTree(syntax.SyntaxTree)) return null;
        var body = new LaneBody(method, compilation.GetSemanticModel(syntax.SyntaxTree));
        if (syntax.ExpressionBody is { } arrow) return body.Set(arrow.Expression) ? body.Done() : null;
        return syntax.Body is { Statements.Count: > 0 } block && block.Statements.All(s => s is ExpressionStatementSyntax only && body.Set(only.Expression)) ? body.Done() : null;
    }

    LaneCode? Done() => _reads.Count <= 12 && _reads.Any(static r => r.Write) ? new(_reads, _code) : null;

    bool Set(ExpressionSyntax expression)
    {
        if (expression is not AssignmentExpressionSyntax set || Read(set.Left, true) is not { } left || Value(set.Right) is not { } right) return false;
        var op = set.Kind() switch
        {
            SyntaxKind.SimpleAssignmentExpression => "", SyntaxKind.AddAssignmentExpression => "+", SyntaxKind.SubtractAssignmentExpression => "-",
            SyntaxKind.MultiplyAssignmentExpression => "*", SyntaxKind.DivideAssignmentExpression => "/", _ => null,
        };
        var next = op is null ? null : op.Length == 0 ? As(right, left.Type) : Join(left, op, right);
        if (next is not { } value || value.Type != left.Type) return false;
        _code += $"{left.Text} = {value.Text}; ";
        return true;
    }

    static (string Text, string Type)? As((string Text, string Type) value, string type)
        => value.Type == type ? value : (value.Type, type) == ("int", "float") ? ($"{V}.ConvertToSingle({value.Text})", type) : null;

    static (string Text, string Type)? Join((string Text, string Type) a, string op, (string Text, string Type) b)
    {
        var type = a.Type == "float" ? a.Type : b.Type;
        if (op == "/" && type != "float" || As(a, type) is not { } left || As(b, type) is not { } right) return null;
        return ($"({left.Text} {op} {right.Text})", type);
    }

    (string Text, string Type)? Read(ExpressionSyntax expression, bool write)
    {
        var path = "";
        ITypeSymbol? last = null;
        for (; expression is MemberAccessExpressionSyntax access; expression = access.Expression)
        {
            if (_model.GetSymbolInfo(access).Symbol is not IFieldSymbol { IsStatic: false, IsVolatile: false, IsFixedSizeBuffer: false, DeclaredAccessibility: Accessibility.Public or Accessibility.Internal } field) return null;
            last ??= field.Type;
            path = "@" + field.Name + (path.Length == 0 ? "" : "." + path);
        }
        if (_model.GetSymbolInfo(expression).Symbol is not IParameterSymbol p || !Symbols.Same(p.ContainingSymbol, _method) || write && p.RefKind != RefKind.Ref) return null;
        var type = TypeOf(last ?? p.Type);
        if (type is null) return null;
        var at = _reads.FindIndex(r => r.Param == p.Ordinal && r.Path == path);
        if (at < 0)
        {
            at = _reads.Count;
            _reads.Add(new LaneRead(p.Ordinal, path, type, false));
        }
        if (write) _reads[at] = _reads[at] with { Write = true };
        return ($"__v{at}", type);
    }

    static string? TypeOf(ITypeSymbol? type) => type?.SpecialType switch { SpecialType.System_Single => "float", SpecialType.System_Int32 => "int", SpecialType.System_UInt32 => "uint", _ => null };

    (string Text, string Type)? Value(ExpressionSyntax expression)
    {
        if (_model.GetConstantValue(expression) is { HasValue: true } constant)
        {
            var text = (constant.Value, TypeOf(_model.GetTypeInfo(expression).ConvertedType)) switch
            {
                (float f, "float") when !float.IsNaN(f) && !float.IsInfinity(f) && 1 / f != float.NegativeInfinity => f.ToString("G9", CultureInfo.InvariantCulture) + "f",
                (int i, "float") => $"(float){i.ToString(CultureInfo.InvariantCulture)}",
                (int i, "int") => i.ToString(CultureInfo.InvariantCulture),
                (int and >= 0 and var i, "uint") => i.ToString(CultureInfo.InvariantCulture) + "u",
                (uint u, "uint") => u.ToString(CultureInfo.InvariantCulture) + "u",
                _ => null,
            };
            return text is null ? null : ($"{V}.Create({text})", TypeOf(_model.GetTypeInfo(expression).ConvertedType)!);
        }
        switch (expression)
        {
            case ParenthesizedExpressionSyntax inner: return Value(inner.Expression);
            case IdentifierNameSyntax or MemberAccessExpressionSyntax: return Read(expression, false);
            case PrefixUnaryExpressionSyntax minus when minus.IsKind(SyntaxKind.UnaryMinusExpression) && Value(minus.Operand) is { Type: not "uint" } x:
                return x.Type == "int" ? ($"(-{x.Text})", x.Type) : ($"({x.Text} ^ {V}.Create(-0f))", x.Type);
            case BinaryExpressionSyntax both when both.Kind() is SyntaxKind.AddExpression or SyntaxKind.SubtractExpression or SyntaxKind.MultiplyExpression or SyntaxKind.DivideExpression:
                return Value(both.Left) is { } left && Value(both.Right) is { } right ? Join(left, both.OperatorToken.Text, right) : null;
            case InvocationExpressionSyntax { ArgumentList.Arguments.Count: 2 } call when _model.GetSymbolInfo(call).Symbol is IMethodSymbol { Name: "Max" or "Min" } most && most.ContainingType.ToDisplayString() == "System.Math" && TypeOf(most.ReturnType) is "int" or "uint":
                return Value(call.ArgumentList.Arguments[0].Expression) is { } a && Value(call.ArgumentList.Arguments[1].Expression) is { } b && a.Type == b.Type ? ($"{V}.{((IMethodSymbol)_model.GetSymbolInfo(call).Symbol!).Name}({a.Text}, {b.Text})", a.Type) : null;
            default: return null;
        }
    }
}
