using static System.Runtime.CompilerServices.MethodImplOptions;

namespace Tl;

internal static class Checked
{
#if TL_CHECKED
    internal static long VisitedEntities;

    [MethodImpl(AggressiveInlining)]
    internal static void Visited() => Interlocked.Increment(ref VisitedEntities);
#endif
}
