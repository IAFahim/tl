using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Tl.Testing;

sealed class WorldState(Dictionary<(Type, int), object[]> columns)
{
    Dictionary<(Type, int), object[]> Data => columns;

    public bool Differs(WorldState other, Type type) => Difference(other, type) != null;

    public bool AttributionDiffers(WorldState other, Type type) => Differs(other, type) || other.Differs(this, type);

    public string? WhatDiffers(WorldState other)
        => columns.Count < other.Data.Count ? other.WhatDiffers(this) : Difference(other, null) ?? other.Difference(this, null);

    string? Difference(WorldState other, Type? filter)
    {
        foreach (var ((type, kept), rows) in columns)
        {
            if (filter != null && type != filter) continue;
            other.Data.TryGetValue((type, kept), out var right);
            if (right == null && kept >= 0) return $"{type.Name} was not kept";
            if (right != null && rows.Length != right.Length) return $"{type.Name} has another row count";
            if (FirstDifference(rows, right, type) is { } found) return type.Name + found;
        }
        return null;
    }

    static string? FirstDifference(object[] mine, object[]? right, Type type)
    {
        var zero = right == null ? Array.CreateInstance(type, 1).GetValue(0) : null;
        for (var row = 0; row < mine.Length; row++)
            if (FirstDifference(mine[row], right == null ? zero! : right[row], "") is { } found)
                return $"{found} on {(row == 0 ? "Player" : $"entity {row}")}";
        return null;
    }

    static string? FirstDifference(object mine, object right, string path)
    {
        var type = mine.GetType();
        if (type.IsPrimitive || type.IsEnum) return SameBits(mine, right) ? null : $"{path} is {Text(mine)} instead of {Text(right)}";
        if (type.IsExplicitLayout || type.IsDefined(typeof(UnsafeValueTypeAttribute)) || type.IsDefined(typeof(InlineArrayAttribute)))
            return Bytes(mine).AsSpan().SequenceEqual(Bytes(right)) ? null : $"{path} is {Convert.ToHexString(Bytes(mine))} instead of {Convert.ToHexString(Bytes(right))}";
        foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
        {
            if (field.FieldType.IsPointer) continue;
            if (FirstDifference(field.GetValue(mine)!, field.GetValue(right)!, path + "." + field.Name) is { } found) return found;
        }
        return null;
    }

    static bool SameBits(object mine, object right) => (mine, right) switch
    {
        (float a, float b) => BitConverter.SingleToInt32Bits(a) == BitConverter.SingleToInt32Bits(b),
        (double a, double b) => BitConverter.DoubleToInt64Bits(a) == BitConverter.DoubleToInt64Bits(b),
        _ => mine.Equals(right)
    };

    static string Text(object value) => value is float or double ? ((IFormattable)value).ToString("R", CultureInfo.InvariantCulture) : value.ToString()!;

    static readonly MethodInfo Raw = typeof(Stage).GetMethod(nameof(Stage.Bytes), BindingFlags.Static | BindingFlags.NonPublic)!;

    static byte[] Bytes(object value) => (byte[])Raw.MakeGenericMethod(value.GetType()).Invoke(null, [value])!;

}
