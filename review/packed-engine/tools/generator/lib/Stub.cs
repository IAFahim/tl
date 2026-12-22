#if !NET
namespace System.Runtime.CompilerServices
{
    public static unsafe class Unsafe
    {
        public static void* AsPointer<T>(ref T value) => throw null!;
        public static ref TTo As<TFrom, TTo>(ref TFrom source) => throw null!;
        public static ref T AsRef<T>(in T source) => throw null!;
        public static T ReadUnaligned<T>(void* p) => throw null!; public static T ReadUnaligned<T>(ref byte p) => throw null!;
        public static void SkipInit<T>(out T value) => throw null!;
    }
}
#endif
