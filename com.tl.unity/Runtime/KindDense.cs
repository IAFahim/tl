using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;

namespace Tl.Unity
{
    public unsafe struct TimelineDense : IComponentData
    {
        public long Clock;
        public sbyte Direction;
        internal bool Retired;
        public uint Sequence;
        [NativeDisableUnsafePtrRestriction] public DenseSpace* Space;
        [NativeDisableUnsafePtrRestriction] internal PackWorld* World;
    }

    public struct TimelineDenseChunk : IComponentData
    {
        internal int Pool, Block;
    }

    public unsafe struct DenseSpace
    {
        public ushort* Duration;
        public byte* Channel;
        public int Timelines;

        internal static DenseSpace* Of(global::Tl.LibraryTimeline* timelines, int count)
        {
            var space = (DenseSpace*)KindDense.Zeroed(UnsafeUtility.SizeOf<DenseSpace>());
            space->Duration = (ushort*)KindDense.Zeroed((long)count * 2);
            space->Channel = (byte*)KindDense.Zeroed(count);
            space->Timelines = count;
            for (var t = 0; t < count; t++)
            {
                space->Duration[t] = (ushort)timelines[t].Duration;
                space->Channel[t] = (byte)timelines[t].Channel;
            }
            return space;
        }

        internal static void Release(DenseSpace* space)
        {
            if (space == null) return;
            KindDense.Free(space->Duration);
            KindDense.Free(space->Channel);
            KindDense.Free(space);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static int Wrap(long clock, int duration)
        {
            var now = (int)(clock % duration);
            return now < 0 ? now + duration : now;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal ushort TickAt(global::Tl.Playback* slot, long clock)
        {
            var duration = Duration[slot->Timeline - 1];
            if (duration == 0) return 0;
            var at = slot->Tick + Wrap(clock, duration);
            at %= duration;
            return (ushort)((slot->Flags & global::Tl.PlaybackFlags.Reverse) != 0 ? duration - 1 - at : at);
        }
    }

    public static unsafe class DenseSlots
    {
        internal const byte ExactPulses = 0x20;
        public const byte Marker = 0x80;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsDense(global::Tl.Playback* slots, int count) => count != 0 && (slots->Phase & Marker) != 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool HasExactPulses(global::Tl.Playback* slots) => (slots->Phase & ExactPulses) != 0;

        internal static void Settle(DenseSpace* space, global::Tl.Playback* slots, int count, long clock)
        {
            for (var i = 0; i < count; i++)
                if (slots[i].Timeline != 0) slots[i].Tick = space->TickAt(slots + i, clock);
            slots->Phase = 0;
        }

        internal static void Read(DenseSpace* space, long clock, global::Tl.Playback* slots, int count, global::Tl.Playback* into)
        {
            UnsafeUtility.MemCpy(into, slots, (long)count * sizeof(global::Tl.Playback));
            if (space != null && IsDense(into, count)) Settle(space, into, count, clock);
        }

        internal static int PulseCell(DenseSpace* space, in KindIndex index, global::Tl.Playback* slot, long clock, bool back)
        {
            if (slot->Timeline == 0 || slot->Timeline > index.TimelineCount) return -1;
            var first = index.PulseBase[slot->Timeline - 1];
            if (first < 0) return -1;
            var at = first + space->TickAt(slot, clock);
            var d = (slot->Flags & global::Tl.PlaybackFlags.Reverse) != 0 != back ? 1 : 0;
            return (index.PulseBits[at] >> d & 1) != 0 ? (at << 1) + d : -1;
        }

        internal static void Push(DenseSpace* space, ref KindIndex index, ulong lanes, int thread, in ArchetypeChunk chunk, Entity entity, int row, global::Tl.Playback* slots, int count, long clock, bool back)
        {
            if (lanes == 0 || HasExactPulses(slots)) return;
            for (var i = 0; i < count; i++)
            {
                var cell = PulseCell(space, in index, slots + i, clock, back);
                if (cell < 0) continue;
                for (var kinds = lanes & index.PulseMasks[cell]; kinds != 0; kinds &= kinds - 1)
                    index.PushDensePulse(global::Unity.Mathematics.math.tzcnt(kinds), thread, in chunk, entity, row, cell, slots[i].Timeline, (byte)i);
            }
        }

        internal static void Restore(DenseSpace* space, global::Tl.Playback* slots, int count, ushort clock, bool exactTicks)
        {
            var phase = (byte)(Marker | slots->Phase & ExactPulses);
            if (!exactTicks) SettleRowSpace(space, slots, count, clock);
            for (var i = 0; i < count; i++)
            {
                var slot = slots + i;
                if (slot->Timeline == 0) continue;
                int duration = space->Duration[slot->Timeline - 1];
                if (duration == 0) continue;
                var at = ((slot->Flags & global::Tl.PlaybackFlags.Reverse) != 0 ? duration - 1 - slot->Tick : slot->Tick) - DenseSpace.Wrap(clock, duration);
                slot->Tick = (ushort)(at < 0 ? at + duration : at);
            }
            slots->Phase = phase;
        }

        static void SettleRowSpace(DenseSpace* space, global::Tl.Playback* slots, int count, ushort clock)
        {
            var half = 0;
            for (var t = 0; t < space->Timelines; t++) half += space->Duration[t];
            for (var i = 0; i < count; i++)
            {
                var s = slots + i;
                if (s->Timeline == 0)
                {
                    *(ulong*)s = 0;
                    continue;
                }
                var first = 1;
                for (var t = 0; t < s->Timeline - 1; t++) first += space->Duration[t];
                int duration = space->Duration[s->Timeline - 1];
                var reverse = (s->Flags & global::Tl.PlaybackFlags.Reverse) != 0;
                var j = (ushort)(s->Tick + clock) - first - (reverse ? half : 0);
                var tick = reverse ? duration - 1 - j : j;
                s->Tick = (ushort)(tick == duration ? 0 : tick == -1 ? duration - 1 : Math.Max(0, Math.Min(tick, duration - 1)));
                s->Channel = space->Channel[s->Timeline - 1];
                s->Rate = 0;
                s->Phase = 0;
            }
        }
    }

    [DisableAutoCreation]
    [BurstCompile]
    internal unsafe partial struct TimelineDenseStateSystem : ISystem
    {
        internal DenseSpace* Space;
        internal PackWorld* World;
        internal ulong Index;
        internal uint Generation;
        internal int Chunks;
        internal bool Stale;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.EntityManager.AddComponentData(state.SystemHandle, new TimelineDense());
        }

        [BurstCompile]
        public void OnDestroy(ref SystemState state)
        {
            if (Space == null && World == null) return;
            state.EntityManager.CompleteAllTrackedJobs();
            var dense = state.EntityManager.GetComponentData<TimelineDense>(state.SystemHandle);
            dense.Space = null;
            dense.World = null;
            dense.Retired = true;
            state.EntityManager.SetComponentData(state.SystemHandle, dense);
            DenseSpace.Release(Space);
            PackWorld.Release(World);
            Space = null;
            World = null;
        }
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal unsafe delegate void KindPackCall(KindIndex* index);

    internal static unsafe class KindPackHook
    {
        static readonly KindPackCall Call = Build;

        internal static FunctionPointer<KindPackCall> Pointer => new FunctionPointer<KindPackCall>(Marshal.GetFunctionPointerForDelegate(Call));

        [global::AOT.MonoPInvokeCallback(typeof(KindPackCall))]
        static void Build(KindIndex* index)
        {
            var dense = index->Dense;
            try
            {
                KindPackPlan.Release(dense->Tables);
                dense->Tables = null;
                if ((dense->RegisteredSpans | dense->RegisteredPulses) != 0)
                    dense->Tables = KindPackPlan.Build(in *index, dense->Shapes, dense->Shaped, dense->RegisteredSpans, dense->RegisteredPulses, dense->Mixed);
            }
            catch (Exception e)
            {
                global::UnityEngine.Debug.LogException(e);
            }
        }
    }

    public unsafe struct KindDense
    {
        public const int MaxSlots = 256;

        internal ulong RegisteredSpans, RegisteredPulses, Shaped;
        [NativeDisableUnsafePtrRestriction] internal global::Tl.KindLanes* Shapes;
        [NativeDisableUnsafePtrRestriction] internal PackTables* Tables;
        internal FunctionPointer<KindPackCall> Builder;
        internal ulong SpanKinds, Pulses, WalkedLanes;
        internal uint WalkSequence;
        internal int TableEpoch, BuiltEpoch;
        internal bool Mixed;
        internal volatile bool DispatchingCarriedPulses;

        internal bool Ready => Tables != null;

        internal static KindDense* Create()
        {
            var dense = (KindDense*)Zeroed(UnsafeUtility.SizeOf<KindDense>());
            dense->Builder = KindPackHook.Pointer;
            return dense;
        }

        public static bool NeedsLanes(KindDense* dense, int kind) => dense != null && (uint)kind < 64u && (dense->Shaped >> kind & 1) == 0;

        public static void Lanes(KindDense* dense, int kind, global::Tl.KindLanes lanes, bool pulses)
        {
            if (!NeedsLanes(dense, kind)) return;
            if (dense->Shapes == null) dense->Shapes = (global::Tl.KindLanes*)Zeroed(64L * sizeof(global::Tl.KindLanes));
            lanes.Pulses = pulses;
            dense->Shapes[kind] = lanes;
            dense->Shaped |= 1ul << kind;
            dense->TableEpoch++;
        }

        public static void Register(KindDense* dense, ulong spanKinds, ulong pulseKinds)
        {
            if (dense == null) return;
            var none = (spanKinds | pulseKinds) == 0;
            var spans = none ? 0ul : dense->RegisteredSpans | spanKinds;
            var pulses = none ? 0ul : dense->RegisteredPulses | pulseKinds;
            if (dense->RegisteredSpans == spans && dense->RegisteredPulses == pulses) return;
            dense->RegisteredSpans = spans;
            dense->RegisteredPulses = pulses;
            dense->TableEpoch++;
        }

        internal static ulong Owed(KindDense* dense, uint sequence)
        {
            if (dense == null || !dense->Ready || dense->DispatchingCarriedPulses) return 0;
            return dense->WalkSequence == sequence ? dense->Pulses & ~dense->WalkedLanes : dense->Pulses;
        }

        internal static void Refresh(KindIndex* index)
        {
            var dense = index->Dense;
            dense->BuiltEpoch = dense->TableEpoch;
            dense->SpanKinds = dense->Pulses = dense->WalkedLanes = 0;
            if (dense->Tables != null || (dense->RegisteredSpans | dense->RegisteredPulses) != 0) dense->Builder.Invoke(index);
            var tables = dense->Tables;
            if (tables == null) return;
            dense->SpanKinds = dense->RegisteredSpans & (tables->Kinds | tables->WalkSpans);
            dense->Pulses = dense->RegisteredPulses & (tables->Pulses | tables->WalkPulses);
        }

        internal static void* Zeroed(long bytes)
        {
            bytes = Math.Max(1L, bytes);
            var p = UnsafeUtility.Malloc(bytes, 64, Allocator.Persistent);
            UnsafeUtility.MemClear(p, bytes);
            return p;
        }

        internal static void Free(void* p)
        {
            if (p != null) UnsafeUtility.Free(p, Allocator.Persistent);
        }

        internal static void Release(KindDense* dense)
        {
            if (dense == null) return;
            KindPackPlan.Release(dense->Tables);
            Free(dense->Shapes);
            Free(dense);
        }
    }
}
