using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;

namespace Tl.Gen.Tlb;

internal static class TlbLayouting
{
    internal static ulong Of(Type track, Type clip) => Of(track) | (ulong)Of(clip) << 32;

    internal static uint Of(Type type)
    {
        var hash = Keying.Of(Fields(type));
        return (uint)(hash ^ hash >> 32) | 1;
    }

    static string Fields(Type type)
    {
        var name = Keying.StableName(type);
        if (type.IsEnum) return name + ":" + Keying.StableName(Enum.GetUnderlyingType(type));
        if (name.StartsWith("System.", StringComparison.Ordinal)) return name;
        var text = new StringBuilder("{");
        foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).OrderBy(static f => f.MetadataToken))
            text.Append(field.Name).Append(' ').Append(Fields(field.FieldType)).Append(' ').Append(field.GetCustomAttribute<FixedBufferAttribute>()?.Length ?? 0).Append(';');
        return text.Append('}').ToString();
    }
}
