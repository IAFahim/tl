using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Tl.Testing;

sealed class WorldState(IReadOnlyList<(Type Type, object[] Rows)> columns, int keptCount)
{
    public bool Differs(WorldState other, Type type) => Difference(other, type, false) != null;

    public bool AttributionDiffers(WorldState other, Type type)
        => Difference(other, type, true) != null || other.Difference(this, type, true) != null;

    public string? WhatDiffers(WorldState other) => columns.Count < other.Count ? other.WhatDiffers(this) : Difference(other, null, false);

    string? Difference(WorldState other, Type? filter, bool attributed)
    {
        for (var i = 0; i < columns.Count; i++)
        {
            var (type, rows) = columns[i];
            if (filter != null && type != filter) continue;
            var right = attributed ? other.Matching(i, type, i < keptCount) : other.At(i, type, rows.Length);
            if (right == null)
            {
                if (i < keptCount) return type.Name;
                right = [.. Enumerable.Repeat(Array.CreateInstance(type, 1).GetValue(0)!, rows.Length)];
            }
            if (attributed && rows.Length != right.Length) return type.Name;
            if (FirstDifference(rows, right) is { } found) return type.Name + found;
        }
        return null;
    }

    object[]? Matching(int index, Type type, bool kept) => kept
        ? index < keptCount && columns[index].Type == type ? columns[index].Rows : null
        : columns.Skip(keptCount).FirstOrDefault(column => column.Type == type).Rows;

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
