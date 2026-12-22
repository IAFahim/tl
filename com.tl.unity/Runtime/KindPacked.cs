using System.Runtime.CompilerServices;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;

namespace Tl.Unity
{
    internal unsafe struct PackWordPlan
    {
        internal ushort Sums, Rank;
        internal byte Second, Third, Key, SumCount;
        internal bool HasTop;
        internal global::Tl.PackTop Top;
        internal byte Slot;
    }

    internal unsafe struct PackFieldPlan
    {
        internal const int Refs = 9;
        internal global::Tl.PackOp Op;
        internal int At, Size, Count, Lane, Back;
        internal uint Minus;
        internal bool Flip;
        internal float Scale;
        [NativeDisableUnsafePtrRestriction] internal byte* Table;
        internal fixed byte Ref[Refs];
        internal fixed byte Up[Refs];
    }

    internal unsafe struct PackKindPlan
    {
        internal const int Refs = 24;
        internal int First, Count, Bytes, Marks;
        internal short Listed, Walked;
        internal fixed byte Mark[Refs];
    }

    internal unsafe struct PackTables
    {
        internal const int Ahead = 32, AheadLoad = 12, Never = ushort.MaxValue, Empty = 1, Unflagged = -1;
        internal int Timelines, Words, Slots, Floats, Cells, SpanCells, FlagSlot;
        internal bool Wide, Mixed;
        internal ulong Kinds, Pulses, WalkSpans, WalkPulses;
        [NativeDisableUnsafePtrRestriction] internal int* First;
        [NativeDisableUnsafePtrRestriction] internal int* Duration;
        [NativeDisableUnsafePtrRestriction] internal int* Span;
        [NativeDisableUnsafePtrRestriction] internal ushort* Calm;
        [NativeDisableUnsafePtrRestriction] internal int* CalmAt;
        [NativeDisableUnsafePtrRestriction] internal ushort* Rows;
        [NativeDisableUnsafePtrRestriction] internal float* Lifts;
        [NativeDisableUnsafePtrRestriction] internal PackWordPlan* Word;
        [NativeDisableUnsafePtrRestriction] internal PackFieldPlan* Fields;
        [NativeDisableUnsafePtrRestriction] internal PackKindPlan* Kind;
        [NativeDisableUnsafePtrRestriction] internal global::Tl.KindPack* Source;
        internal long Bytes;

        internal readonly ulong Lanes => Pulses | WalkPulses;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal readonly int Record(int lanes) => lanes * (2 * Slots + 4 * Floats);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal readonly bool Fits(int timeline, bool reverse) => (uint)timeline < (uint)Timelines && First[reverse ? timeline + Timelines : timeline] != 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal readonly int CellOf(global::Tl.Playback* slot)
            => First[(slot->Flags & global::Tl.PlaybackFlags.Reverse) != 0 ? slot->Timeline - 1 + Timelines : slot->Timeline - 1] + slot->Tick;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal readonly int StartOf(global::Tl.Playback* slot, int* now, bool back, int lead)
        {
            var t = slot->Timeline - 1;
            var duration = Duration[t];
            var at = slot->Tick + now[t] + lead;
            if (at >= duration) at -= duration;
            var half = (slot->Flags & global::Tl.PlaybackFlags.Reverse) != 0 != back;
            return Span[half ? t + Timelines : t] + (back ? duration - 1 - at : at);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal readonly int CalmOf(int timeline, bool reverse, int tick, bool back)
        {
            var half = reverse != back;
            return Calm[CalmAt[half ? timeline + Timelines : timeline] + (half ? Duration[timeline] - 1 - tick : tick)];
        }
    }

    internal unsafe struct PackBlock
    {
        internal ArchetypeChunk Chunk;
        internal ulong Rows0, Rows1, Exact0, Exact1;
        internal uint Epoch, OrderVersion, Seen, From, Due;
        internal int Lanes, Load, Columns, Capacity;
        internal bool Live, Finite;
        [NativeDisableUnsafePtrRestriction] internal uint* Dues;
        [NativeDisableUnsafePtrRestriction] internal byte* Cells;
        [NativeDisableUnsafePtrRestriction] internal byte* Window;
    }

    internal unsafe struct PackWorld
    {
        internal int Pool, Timelines, BlockCount, BlockCapacity, FreeCount, Gathers, WantsMixed;
        internal uint Epoch;
        internal bool Back;
        [NativeDisableUnsafePtrRestriction] internal PackTables* Tables;
        [NativeDisableUnsafePtrRestriction] internal int* Now;
        [NativeDisableUnsafePtrRestriction] internal byte* Used;
        [NativeDisableUnsafePtrRestriction] internal ushort* Frame;
        [NativeDisableUnsafePtrRestriction] internal float* Rise;
        [NativeDisableUnsafePtrRestriction] internal PackBlock* Blocks;
        [NativeDisableUnsafePtrRestriction] internal int* Freed;
    }

    public unsafe struct KindPackView
    {
        [NativeDisableUnsafePtrRestriction] internal PackWorld* World;
        [NativeDisableUnsafePtrRestriction] internal DenseSpace* Space;
        internal long Clock;
        internal uint Sequence;
        internal bool Back;
        public ulong Lanes;

        public bool Settles => World == null && Space != null;

        public static KindPackView Of(in EntityQuery dense, in KindIndex index, bool forward, ulong pulses) => throw new global::System.NotImplementedException();

        public bool Begin(in ArchetypeChunk chunk, ref ComponentTypeHandle<TimelineDenseChunk> handle, ref BufferTypeHandle<Playback> playbacks, out KindPackRows rows) => throw new global::System.NotImplementedException();

        public int Settle(global::Tl.Playback* slots, int count, global::Tl.Playback* into) => throw new global::System.NotImplementedException();

        public int PulseCell(in KindIndex index, global::Tl.Playback* slot) => throw new global::System.NotImplementedException();
    }

    public unsafe struct KindPackRows
    {
        public ulong Rows0, Rows1;
        internal ulong Exact0, Exact1;
        [NativeDisableUnsafePtrRestriction] internal PackTables* Tables;
        [NativeDisableUnsafePtrRestriction] internal PackWorld* World;
        [NativeDisableUnsafePtrRestriction] internal PackBlock* Block;
        [NativeDisableUnsafePtrRestriction] internal byte* Record;
        internal ulong Pulses;
        internal int Lanes;
        internal bool Back;

        public int Room => throw new global::System.NotImplementedException();

        public void Load(in ArchetypeChunk chunk, ref BufferTypeHandle<Playback> playbacks, byte* room) => throw new global::System.NotImplementedException();

        public bool Packs(int kind) => throw new global::System.NotImplementedException();

        public bool Walks(int kind) => throw new global::System.NotImplementedException();

        public v128 Hits(int kind, v128 rows) => throw new global::System.NotImplementedException();

        public v128 Listed(int kind, v128 rows) => throw new global::System.NotImplementedException();

        public void Read<T>(int kind, v128 hits, T* into) where T : unmanaged => throw new global::System.NotImplementedException();

        public static void Spread(v128 hits, int count, int* on) => throw new global::System.NotImplementedException();

        public void Owe(int kind, v128 hits, ref KindIndex index, int thread, in ArchetypeChunk chunk, EntityTypeHandle entities, ref BufferTypeHandle<Playback> playbacks) => throw new global::System.NotImplementedException();
    }
}
