using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Tl.Gen.CSharp.Analysis;

internal static class NewStyle
{
    static readonly SymbolDisplayFormat Full = SymbolDisplayFormat.FullyQualifiedFormat;

    internal static string AutoNameOf(string id) => "TlAuto_" + id;

    internal static bool IsPlainState(ITypeSymbol type)
        => type is { TypeKind: TypeKind.Struct, IsUnmanagedType: true, SpecialType: SpecialType.None }
        && type.ContainingNamespace?.ToDisplayString() != "Tl";

    internal static int FeedKey(string assembly)
    {
        var hash = 2166136261u;
        foreach (var c in assembly)
        {
            hash ^= c;
            hash *= 16777619u;
        }
        var key = unchecked((int)(hash & 0x7fffffff));
        return key == 0 ? 1 : key;
    }

    internal static bool IsKindAttribute(INamedTypeSymbol? attribute)
        => attribute is { Name: "TlKindAttribute" or "TimelineKindAttribute", ContainingNamespace: { Name: "Tl", ContainingNamespace.IsGlobalNamespace: true } };

    internal static List<string> EventElements(INamedTypeSymbol type, INamedTypeSymbol events)
    {
        var elements = new List<string>();
        foreach (var method in type.GetMembers().OfType<IMethodSymbol>())
        {
            if (!method.IsStatic || method.Name is not ("OnClipStart" or "OnClipEnd" or "ExecuteActive"))
                continue;
            for (var i = 1; i < method.Parameters.Length; i++)
                if (method.Parameters[i].Type is INamedTypeSymbol { IsGenericType: true } evented && Same(evented.OriginalDefinition, events))
                {
                    var element = evented.TypeArguments[0].ToDisplayString(Full);
                    if (!elements.Contains(element))
                        elements.Add(element);
                }
        }
        return elements;
    }

    internal static bool IsForeignKind(INamedTypeSymbol type, IAssemblySymbol assembly)
    {
        if (Same(type.ContainingAssembly, assembly))
            return false;
        foreach (var attribute in type.GetAttributes())
            if (IsKindAttribute(attribute.AttributeClass))
                return true;
        return false;
    }

    internal static void AddColumn(List<(string type, bool writable)> columns, string type, bool writable)
    {
        for (var i = 0; i < columns.Count; i++)
            if (columns[i].type == type)
            {
                if (writable && !columns[i].writable)
                    columns[i] = (type, true);
                return;
            }
        columns.Add((type, writable));
    }

    internal static List<string> FieldNames(List<string> types)
    {
        var names = types.ConvertAll(Simple);
        var used = new HashSet<string>(StringComparer.Ordinal) { "Run", "Tl", "TlSystems", "System" };
        var clashes = new HashSet<string>(used, StringComparer.Ordinal); var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var name in names) if (!seen.Add(name)) clashes.Add(name);
        used.UnionWith(seen);
        for (var i = 0; i < names.Count; i++)
        {
            if (!clashes.Contains(names[i])) continue;
            var full = Identifier(types[i]); var name = full;
            for (var n = 2; !used.Add(name); n++) name = full + "_" + n;
            names[i] = name;
        }
        return names;
    }

    static string Simple(string type)
    {
        var bare = new StringBuilder(); var depth = 0;
        foreach (var c in type)
            if (c == '<') depth++;
            else if (c == '>') depth--;
            else if (depth == 0 && c is '.' or ':') bare.Clear();
            else if (depth == 0) bare.Append(c);
        return Identifier(bare.ToString());
    }

    static string Identifier(string type)
    {
        var builder = new StringBuilder();
        foreach (var c in type.Replace("global::", "").Replace("@", ""))
            builder.Append(char.IsLetterOrDigit(c) || c == '_' ? c : '_');
        var name = type.EndsWith(">", StringComparison.Ordinal) ? builder.ToString().TrimEnd('_') : builder.ToString();
        return SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None ? name : char.ToUpperInvariant(name[0]) + name.Substring(1);
    }

    static bool Same(ISymbol? a, ISymbol? b) => a is not null && b is not null && SymbolEqualityComparer.Default.Equals(a, b);
}
