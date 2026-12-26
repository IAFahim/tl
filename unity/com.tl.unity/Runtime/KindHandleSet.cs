#if TL_ENTITIES || TL_STANDIN
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;

namespace Tl.Unity
{
    public struct HandlesOf8
    {
        public DynamicComponentTypeHandle A, B, C, D, E, F, G, H;
    }

    public struct HandlesOf64
    {
        public HandlesOf8 A, B, C, D, E, F, G, H;
    }

    public struct KindHandlesOf8
    {
        public const int Capacity = 8;
        public ulong Mapped;
        public HandlesOf8 First, Second, Third;
    }

    public unsafe struct KindHandleSet
    {
        public const int Capacity = 64;
        const int Each = 3;
        public ulong Mapped;
        public HandlesOf64 First, Second, Third;

        static DynamicComponentTypeHandle* Of(KindHandleSet* set, int kind) => (DynamicComponentTypeHandle*)&set->First + Each * kind;

        public static DynamicComponentTypeHandle* Entry(KindHandleSet* set, int kind) => Of(set, kind);

        public static DynamicComponentTypeHandle* Active(KindHandleSet* set, int kind) => Of(set, kind) + 1;

        internal static DynamicComponentTypeHandle* Enabled(KindHandleSet* set, int kind) => Of(set, kind) + 2;

        public static bool IsMapped(KindHandleSet* set, int kind) => (set->Mapped & (1ul << kind)) != 0;

        public static void Put(ref KindHandleSet set, int kind, DynamicComponentTypeHandle entry, DynamicComponentTypeHandle active)
        {
            var pointer = (KindHandleSet*)UnsafeUtility.AddressOf(ref set);
            *Entry(pointer, kind) = entry;
            *Active(pointer, kind) = active;
            pointer->Mapped |= 1ul << kind;
        }

        internal static void Update(ref KindHandleSet set, ref SystemState state, ulong pulseKinds)
        {
            var pointer = (KindHandleSet*)UnsafeUtility.AddressOf(ref set);
            for (var kinds = pointer->Mapped; kinds != 0; kinds &= kinds - 1)
            {
                var kind = global::Unity.Mathematics.math.tzcnt(kinds);
                Entry(pointer, kind)->Update(ref state);
                Active(pointer, kind)->Update(ref state);
                if ((pulseKinds >> kind & 1) != 0) Enabled(pointer, kind)->Update(ref state);
            }
        }
    }
}
#endif
