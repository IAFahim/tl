using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Tl.Testing;

sealed class WorldState(IReadOnlyList<(Type Type, object[] Rows)> columns)
{
    public bool Differs(WorldState other, Type type)
        => columns.Where((column, i) => column.Type == type && FirstDifference(column.Rows, other.At(i, column.Type, column.Rows.Length)) != null).Any();

    public string? WhatDiffers(WorldState right)
    {
        if (columns.Count < right.Count) return right.WhatDiffers(this);
        for (var i = 0; i < columns.Count; i++)
            if (FirstDifference(columns[i].Rows, right.At(i, columns[i].Type, columns[i].Rows.Length)) is { } found)
                return $"{columns[i].Type.Name}{found}";
        return null;
    }

    int Count => columns.Count;

    object[] At(int column, Type type, int rows) => column < columns.Count ? columns[column].Rows : [.. Enumerable.Repeat(Activator.CreateInstance(type)!, rows)];

    static string? FirstDifference(object[] mine, object[] right)
    {
        for (var row = 0; row < mine.Length; row++)
            if (FirstDifference(mine[row], right[row], "") is { } found)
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

    static readonly MethodInfo Raw = typeof(WorldState).GetMethod(nameof(RawBytes), BindingFlags.Static | BindingFlags.NonPublic)!;

    static byte[] Bytes(object value) => (byte[])Raw.MakeGenericMethod(value.GetType()).Invoke(null, [value])!;

    static byte[] RawBytes<T>(T value) where T : unmanaged => System.Runtime.InteropServices.MemoryMarshal.AsBytes([value]).ToArray();
}
