using System.Runtime.InteropServices;

namespace Tl.Testing;

interface IKept
{
    Type Type { get; }

    object[] Copy();

    void Keep(RewindBuffer buffer);
}

sealed class Kept<T>(T[] values) : IKept where T : unmanaged
{
    public Type Type => typeof(T);

    public object[] Copy() => Column.Copy<T>(values);

    public void Keep(RewindBuffer buffer) => buffer.Keep(values);
}

static class Column
{
    static readonly System.Reflection.MethodInfo Reading = typeof(Column).GetMethod(nameof(Read), System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;

    public static object[] Of(Type type, nint at, int count) => (object[])Reading.MakeGenericMethod(type).Invoke(null, [at, count])!;

    public static object[] Copy<T>(ReadOnlySpan<T> values) where T : unmanaged
    {
        var copied = new object[values.Length];
        for (var i = 0; i < copied.Length; i++) copied[i] = values[i];
        return copied;
    }

    static unsafe object[] Read<T>(nint at, int count) where T : unmanaged => Copy(new ReadOnlySpan<T>((void*)at, count));
}
