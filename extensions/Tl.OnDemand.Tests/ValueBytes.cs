using System.Reflection;
using System.Runtime.CompilerServices;

namespace Tl.OnDemand.Tests;

static unsafe class ValueBytes
{
    const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    static class Held<T> where T : unmanaged
    {
        internal static readonly byte[] Bytes = Raw((T)Filled(typeof(T)));
    }

    static object Filled(Type type)
    {
        if (type.IsPrimitive || type.IsEnum || type.GetCustomAttribute<UnsafeValueTypeAttribute>() != null)
            return typeof(ValueBytes).GetMethod(nameof(Ones), BindingFlags.NonPublic | BindingFlags.Static)!.MakeGenericMethod(type).Invoke(null, null)!;
        var value = RuntimeHelpers.GetUninitializedObject(type);
        foreach (var field in type.GetFields(Fields)) field.SetValue(value, Filled(field.FieldType));
        return value;
    }

    static T Ones<T>() where T : unmanaged
    {
        T value;
        new Span<byte>(&value, sizeof(T)).Fill(0xFF);
        return value;
    }

    static byte[] Raw<T>(T value) where T : unmanaged => new ReadOnlySpan<byte>(&value, sizeof(T)).ToArray();

    internal static byte[] Of<T>(T value) where T : unmanaged
    {
        var bytes = Raw(value);
        var held = Held<T>.Bytes;
        for (var i = 0; i < bytes.Length; i++) if (held[i] == 0) bytes[i] = 0;
        return bytes;
    }
}
