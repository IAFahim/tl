using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

[module: SkipLocalsInit]

namespace SharedPlaybacks;

static unsafe class Memory
{
    public static T* Zeroed<T>(long count) where T : unmanaged
    {
        var bytes = (nuint)Math.Max(1, count) * (nuint)sizeof(T);
        var at = NativeMemory.AlignedAlloc(bytes, 64);
        NativeMemory.Clear(at, bytes);
        return (T*)at;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static uint Wide<T>(T value) where T : unmanaged => sizeof(T) == 2 ? *(ushort*)&value : *(uint*)&value;

    public static void Free(void* at) => NativeMemory.AlignedFree(at);
}
