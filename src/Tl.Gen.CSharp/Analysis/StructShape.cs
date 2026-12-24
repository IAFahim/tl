using System.Text;
using Microsoft.CodeAnalysis;

namespace Tl.Gen.CSharp.Analysis;

internal static class StructShape
{
    internal static ulong Of(ITypeSymbol first, ITypeSymbol? second) => Of(first) | (second is null ? 0ul : (ulong)Of(second) << 32);

    static uint Of(ITypeSymbol type)
    {
        var hash = SystemReader.StableKey(Fields(type));
        return (uint)(hash ^ hash >> 32) | 1;
    }

    static string Fields(ITypeSymbol type)
    {
        if (type is not INamedTypeSymbol named) return "";
        var name = SystemReader.StableName(named);
        if (named.EnumUnderlyingType is { } number) return name + ":" + SystemReader.StableName(number);
        if (name.StartsWith("System.", StringComparison.Ordinal)) return name;
        var text = new StringBuilder("{");
        foreach (var member in named.GetMembers())
            if (member is IFieldSymbol { IsStatic: false } field)
                text.Append(field.Name).Append(' ').Append(field.IsFixedSizeBuffer ? $"{{FixedElementField {Fields(((IPointerTypeSymbol)field.Type).PointedAtType)} 0;}}" : Fields(field.Type)).Append(' ').Append(field.FixedSize).Append(';');
        return text.Append('}').ToString();
    }
}
