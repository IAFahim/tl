using System.Runtime.CompilerServices;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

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
        internal fixed byte Mark[Refs];
        internal fixed ushort Bits[Refs];
    }

    internal unsafe struct PackTables
    {
        internal const int Ahead = 32, AheadLoad = 12, AheadStay = 8, AheadRows = 8, Copied = 16, Never = ushort.MaxValue, Pad = 16, Empty = 1;
        internal int Timelines, Words, Slots, Floats, Cells, SpanCells;
        internal bool Wide, Mixed;
        internal ulong Kinds, Pulses, Walked, Spans;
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

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal readonly int Record(int lanes) => lanes * (2 * Slots + 4 * Floats);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal readonly bool Fits(int timeline, bool reverse) => (uint)timeline < (uint)Timelines && First[reverse ? timeline + Timelines : timeline] != 0;

        internal readonly bool Reads(global::Tl.Playback* slots, int count)
        {
            for (var i = 0; i < count; i++)
                if (slots[i].Timeline != 0 && (slots[i].Timeline > Timelines || slots[i].Tick >= Duration[slots[i].Timeline - 1])) return false;
            return true;
        }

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
        internal ulong Rows0, Rows1, Exact0, Exact1, Finite0, Finite1, Reach;
        internal uint Epoch, OrderVersion, PlaybackVersion, Seen, From, Due, GatherFrom, Marks;
        internal int Lanes, Columns, Capacity;
        internal bool Live;
        [NativeDisableUnsafePtrRestriction] internal uint* Dues;
        [NativeDisableUnsafePtrRestriction] internal byte* Cells;
        [NativeDisableUnsafePtrRestriction] internal byte* Window;

        internal readonly bool Finite => (Finite0 | Finite1) != 0;

        internal readonly bool Holds(in ArchetypeChunk chunk) => OrderVersion == chunk.GetOrderVersion() && chunk.Count <= Lanes;

        internal void Fit(int rows)
        {
            var lanes = math.min(128, rows + 15 & ~15);
            if (lanes <= Lanes && 2 * lanes > Lanes) return;
            KindDense.Free(Dues);
            KindDense.Free(Cells);
            KindDense.Free(Window);
            Dues = null;
            Cells = Window = null;
            Columns = Capacity = 0;
            Live = false;
            Lanes = lanes;
        }

        internal void Free()
        {
            KindDense.Free(Dues);
            KindDense.Free(Cells);
            KindDense.Free(Window);
            this = default;
        }
    }

    internal unsafe struct PackWorld
    {
        const int Stamped = 2;

        internal int Pool, BlockCount, BlockCapacity, FreeCount, Gathers, Enough, WantsMixed;
        internal uint Epoch, Step, Spread, Publication, Marks;
        internal int Built;
        internal bool Back, Sweep;
        [NativeDisableUnsafePtrRestriction] internal PackTables* Tables;
        [NativeDisableUnsafePtrRestriction] internal int* Now;
        [NativeDisableUnsafePtrRestriction] internal byte* Used;
        [NativeDisableUnsafePtrRestriction] internal ushort* Frame;
        [NativeDisableUnsafePtrRestriction] internal float* Rise;
        [NativeDisableUnsafePtrRestriction] internal PackBlock* Blocks;
        [NativeDisableUnsafePtrRestriction] internal int* Freed;

        static readonly global::Unity.Burst.SharedStatic<int> Pools = global::Unity.Burst.SharedStatic<int>.GetOrCreate<PackWorld>();

        internal static PackWorld* Create()
        {
            var world = (PackWorld*)KindDense.Zeroed(UnsafeUtility.SizeOf<PackWorld>());
            world->Pool = global::System.Threading.Interlocked.Increment(ref Pools.Data);
            return world;
        }

        internal static void Release(PackWorld* world)
        {
            if (world == null) return;
            for (var i = 0; i < world->Held; i++) world->Blocks[i].Free();
            KindDense.Free(world->Blocks);
            KindDense.Free(world->Freed);
            world->Unbind();
            KindDense.Free(world);
        }

        internal void Unbind()
        {
            KindDense.Free(Now);
            KindDense.Free(Used);
            if (Frame != null) KindDense.Free(Frame - PackTables.Pad);
            KindDense.Free(Rise);
            Tables = null;
            Now = null;
            Used = null;
            Frame = null;
            Rise = null;
        }

        internal readonly bool Binds(in KindIndex index)
            => index.Dense != null && index.Dense->Ready && Tables == index.Dense->Tables && Built == index.Dense->BuiltEpoch && Publication == index.Publication;

        internal void Bind(in KindIndex index, long clock)
        {
            Unbind();
            Tables = index.Dense->Tables;
            Built = index.Dense->BuiltEpoch;
            Publication = index.Publication;
            Now = (int*)KindDense.Zeroed((long)Tables->Timelines * 4);
            Used = (byte*)KindDense.Zeroed((long)Tables->Timelines * 2);
            WantsMixed = 0;
            Set(clock);
        }

        internal void Rebase(in KindIndex index, in TimelineDense dense)
        {
            if (!Binds(in index))
            {
                Unbind();
                return;
            }
            Back = dense.Direction < 0;
            Set(dense.Clock);
        }

        void Set(long clock)
        {
            for (var t = 0; t < Tables->Timelines; t++)
                if (Tables->Duration[t] > 0) Now[t] = DenseSpace.Wrap(clock, Tables->Duration[t]);
            for (var i = 0; i < Held; i++) Blocks[i].Free();
            BlockCount = FreeCount = Gathers = Enough = 0;
            UnsafeUtility.MemClear(Used, 2L * Tables->Timelines);
            Epoch++;
        }

        readonly int Held => math.min(BlockCount, BlockCapacity);

        internal void Reserve(int capacity)
        {
            BlockCount = Held;
            var next = (PackBlock*)KindDense.Zeroed((long)capacity * UnsafeUtility.SizeOf<PackBlock>());
            var freed = (int*)KindDense.Zeroed((long)capacity * 4);
            UnsafeUtility.MemCpy(next, Blocks, (long)BlockCount * UnsafeUtility.SizeOf<PackBlock>());
            UnsafeUtility.MemCpy(freed, Freed, (long)math.max(0, FreeCount) * 4);
            KindDense.Free(Blocks);
            KindDense.Free(Freed);
            Blocks = next;
            Freed = freed;
            BlockCapacity = capacity;
        }

        internal void Turn(int step, bool stays, uint to, bool moved)
        {
            FreeCount = math.max(0, FreeCount);
            BlockCount = Held;
            if (Sweep)
                for (var i = 0; i < BlockCount; i++)
                {
                    if (Blocks[i].Lanes == 0 || Blocks[i].Seen == Step) continue;
                    Blocks[i].Free();
                    Freed[FreeCount++] = i;
                }
            Sweep = moved;
            Step = to;
            Spread = to - 1u;
            if (Tables == null) return;
            if (Back != step < 0) Epoch++;
            Back = step < 0;
            for (var t = 0; !stays && t < Tables->Timelines; t++)
            {
                var duration = Tables->Duration[t];
                if (duration == 0) continue;
                var now = Now[t] + step;
                Now[t] = now < 0 ? duration - 1 : now == duration ? 0 : now;
            }
            if (Gathers == 0) return;
            var used = 0L;
            for (var v = 0; v < 2 * Tables->Timelines; v++)
                if (Used[v] != 0) used += Tables->Duration[v < Tables->Timelines ? v : v - Tables->Timelines];
            var few = (long)PackTables.Copied * Gathers < used;
            Enough = (int)math.min(used / PackTables.Copied + 1, int.MaxValue / 2);
            Gathers = 0;
            if (few)
            {
                if (to % 256 != 0) return;
                UnsafeUtility.MemClear(Used, 2L * Tables->Timelines);
                Marks++;
                return;
            }
            if (Frame == null)
            {
                Frame = (ushort*)KindDense.Zeroed(2L * Tables->Words * Tables->Cells + 4 * PackTables.Pad) + PackTables.Pad;
                if (Tables->Floats != 0) Rise = (float*)KindDense.Zeroed(4L * Tables->Floats * Tables->Cells + 128);
                for (var i = 0; i < Tables->Floats * Tables->Cells; i++) Rise[i] = -0f;
            }
            KindPackKernels.Spread(Tables, Now, Used, Back, Frame, Rise);
            for (var v = 0; v < 2 * Tables->Timelines; v++)
                if (Used[v] != 0) Used[v] = Stamped;
            Spread = to;
        }

        internal bool Use(int timeline, bool reverse)
        {
            var at = Used + (reverse ? timeline + Tables->Timelines : timeline);
            if (*at == Stamped) return true;
            *at = 1;
            return false;
        }

        internal void Ask(int slots)
        {
            if (Gathers <= Enough) global::System.Threading.Interlocked.Add(ref Gathers, slots);
        }

        internal PackBlock* Find(in ArchetypeChunk chunk, in TimelineDenseChunk info)
        {
            if (info.Pool != Pool || info.Block >= BlockCapacity) return null;
            var block = Blocks + info.Block;
            return block->Lanes != 0 && block->Chunk.Equals(chunk) ? block : null;
        }

        internal void Drop(in ArchetypeChunk chunk, in TimelineDenseChunk info)
        {
            var block = Find(in chunk, in info);
            if (block != null) block->Epoch = 0;
        }

        internal PackBlock* Take(in ArchetypeChunk chunk, out TimelineDenseChunk info)
        {
            var free = global::System.Threading.Interlocked.Decrement(ref FreeCount);
            var at = free >= 0 ? Freed[free] : global::System.Threading.Interlocked.Increment(ref BlockCount) - 1;
            info = new TimelineDenseChunk { Pool = Pool, Block = at };
            if (at >= BlockCapacity) return null;
            var block = Blocks + at;
            *block = default;
            block->Chunk = chunk;
            block->Fit(chunk.Count);
            return block;
        }
    }

    public unsafe struct KindPackView
    {
        [NativeDisableUnsafePtrRestriction] internal PackWorld* World;
        [NativeDisableUnsafePtrRestriction] internal DenseSpace* Space;
        internal long Clock;
        internal uint Sequence;
        internal bool Back, Walks;
        public ulong Lanes;

        public bool Settles => World == null && Space != null;

        public static KindPackView Of(in EntityQuery dense, in KindIndex index, bool forward, ulong pulses)
        {
            if (dense.IsEmptyIgnoreFilter) return default;
            var clock = dense.GetSingleton<TimelineDense>();
            if (clock.Space == null) return default;
            var view = new KindPackView { Space = clock.Space, Clock = clock.Clock, Sequence = clock.Sequence, Back = clock.Direction < 0, Walks = clock.Direction < 0 == forward };
            var library = index.Dense;
            if (library == null || library->DispatchingCarriedPulses || clock.World == null || !clock.World->Binds(in index)) return view;
            view.World = clock.World;
            if (library->WalkSequence != clock.Sequence)
            {
                library->WalkSequence = clock.Sequence;
                library->WalkedLanes = 0;
            }
            view.Lanes = pulses & library->Pulses & ~library->WalkedLanes;
            library->WalkedLanes |= pulses;
            return view;
        }

        public bool Begin(in ArchetypeChunk chunk, ref ComponentTypeHandle<TimelineDenseChunk> handle, ref BufferTypeHandle<Playback> playbacks, out KindPackRows rows)
        {
            rows = default;
            if (World == null || !chunk.HasChunkComponent(ref handle)) return false;
            rows.Tables = World->Tables;
            rows.World = World;
            rows.Space = Space;
            rows.Clock = Clock;
            rows.Sequence = Sequence;
            rows.Back = Back;
            rows.Walks = Walks;
            var block = World->Find(in chunk, chunk.GetChunkComponentData(ref handle));
            if (block != null && block->Epoch == World->Epoch && block->Holds(in chunk) && block->PlaybackVersion == chunk.GetChangeVersion(ref playbacks) && (!block->Live || Sequence - block->From < PackTables.Ahead))
            {
                rows.Block = block;
                rows.Lanes = block->Lanes;
                rows.Rows0 = block->Rows0;
                rows.Rows1 = block->Rows1;
                rows.Exact0 = block->Exact0;
                rows.Exact1 = block->Exact1;
                if (block->Live) rows.Record = block->Window + (long)(Sequence - block->From) * World->Tables->Record(block->Lanes);
                return (rows.Rows0 | rows.Rows1) != 0;
            }
            rows.Lanes = chunk.Count + 15 & ~15;
            var slots = chunk.GetBufferAccessorRO(ref playbacks);
            for (var row = 0; row < chunk.Count; row++)
            {
                var buffer = slots[row];
                var raw = (global::Tl.Playback*)buffer.GetUnsafeReadOnlyPtr();
                if (!DenseSlots.IsDense(raw, buffer.Length) || !rows.Tables->Reads(raw, buffer.Length)) continue;
                var bit = 1ul << row;
                var exact = DenseSlots.HasExactPulses(raw) ? bit : 0ul;
                if (row < 64)
                {
                    rows.Rows0 |= bit;
                    rows.Exact0 |= exact;
                }
                else
                {
                    rows.Rows1 |= bit;
                    rows.Exact1 |= exact;
                }
            }
            return (rows.Rows0 | rows.Rows1) != 0;
        }

        public int Settle(global::Tl.Playback* slots, int count, global::Tl.Playback* into)
        {
            if (Space == null) return -1;
            count = math.min(count, KindDense.MaxSlots);
            DenseSlots.Read(Space, Clock, slots, count, into);
            return count;
        }

        public int PulseCell(in KindIndex index, global::Tl.Playback* slot) => DenseSlots.PulseCell(Space, in index, slot, Clock, Back);

        public static EntityQuery AwayRows(ref SystemState state)
        {
            var query = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<Playback>()
                .WithAny<Disabled, Prefab>()
                .WithOptions(EntityQueryOptions.IncludeDisabledEntities | EntityQueryOptions.IncludePrefab)
                .Build(ref state);
            query.AddOrderVersionFilter();
            return query;
        }

        public readonly JobHandle Away(EntityQuery rows, BufferTypeHandle<Playback> playbacks, EntityTypeHandle entities, in KindIndex index, JobHandle dependsOn)
            => Lanes == 0 || rows.IsEmpty ? dependsOn : new KindAwayJob { Index = index, Space = Space, PlaybackHandle = playbacks, EntityHandle = entities, Clock = Clock, Back = Back, Lanes = Lanes }.ScheduleParallel(rows, dependsOn);
    }

    [global::Unity.Burst.BurstCompile]
    unsafe struct KindAwayJob : IJobChunk
    {
        [NativeDisableUnsafePtrRestriction] internal KindIndex Index;
        [NativeDisableUnsafePtrRestriction] internal DenseSpace* Space;
        [ReadOnly] internal BufferTypeHandle<Playback> PlaybackHandle;
        [ReadOnly] internal EntityTypeHandle EntityHandle;
        [NativeSetThreadIndex] internal int ThreadIndex;
        internal long Clock;
        internal bool Back;
        internal ulong Lanes;

        public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
        {
            var entities = chunk.GetNativeArray(EntityHandle);
            var playbacks = chunk.GetBufferAccessorRO(ref PlaybackHandle);
            for (var row = 0; row < chunk.Count; row++)
            {
                var buffer = playbacks[row];
                var slots = (global::Tl.Playback*)buffer.GetUnsafeReadOnlyPtr();
                if (DenseSlots.IsDense(slots, buffer.Length)) DenseSlots.Push(Space, ref Index, Lanes, ThreadIndex, in chunk, entities[row], row, slots, buffer.Length, Clock, Back);
            }
        }
    }

    public unsafe struct KindPackRows
    {
        public ulong Rows0, Rows1;
        internal ulong Exact0, Exact1;
        [NativeDisableUnsafePtrRestriction] internal PackTables* Tables;
        [NativeDisableUnsafePtrRestriction] internal PackWorld* World;
        [NativeDisableUnsafePtrRestriction] internal PackBlock* Block;
        [NativeDisableUnsafePtrRestriction] internal DenseSpace* Space;
        [NativeDisableUnsafePtrRestriction] internal byte* Record;
        internal long Clock;
        internal uint Sequence;
        internal int Lanes;
        internal bool Back, Walks;

        public int Room => Record != null ? 0 : Tables->Record(Lanes) + 64;

        [global::Unity.Burst.CompilerServices.SkipLocalsInit]
        public void Load(in ArchetypeChunk chunk, ref BufferTypeHandle<Playback> playbacks, byte* room)
        {
            if (Record != null) return;
            Record = (byte*)((ulong)(room + 63) & ~63ul);
            if (Block != null && Block->Columns != 0 && Block->Marks == World->Marks && World->Spread == Sequence && (int)(Sequence - Block->GatherFrom) >= 0)
            {
                KindPackKernels.Gather(Tables, World->Frame, World->Rise, Block->Cells, Block->Columns, Lanes, Record);
                return;
            }
            var slots = stackalloc global::Tl.Playback*[128];
            var counts = stackalloc int[128];
            var buffers = chunk.GetBufferAccessorRO(ref playbacks);
            for (var row = 0; row < chunk.Count; row++)
            {
                var buffer = buffers[row];
                slots[row] = (global::Tl.Playback*)buffer.GetUnsafeReadOnlyPtr();
                counts[row] = buffer.Length;
            }
            KindPackKernels.Straight(Tables, World->Now, Back, slots, counts, Rows0, Rows1, Lanes, Record);
        }

        public void Walk() => Walks = true;

        public bool Packs(int kind) => (uint)kind < 64u && ((Walks ? Tables->Pulses : Tables->Kinds) >> kind & 1) != 0;

        public v128 Hits(int kind, v128 rows)
        {
            if ((uint)kind >= 64u) return default;
            if (!Packs(kind) && (Tables->Walked >> kind & 1) == 0) return default;
            var marks = KindPackKernels.Marks(Tables, kind, Record, Lanes);
            var exact = (Tables->Pulses >> kind & 1) != 0;
            return new v128(marks.ULong0 & rows.ULong0 & Rows0 & (exact ? ~Exact0 : ~0ul), marks.ULong1 & rows.ULong1 & Rows1 & (exact ? ~Exact1 : ~0ul));
        }

        public v128 Listed(int kind, v128 rows)
        {
            var marks = KindPackKernels.Marks(Tables, kind, Record, Lanes);
            return new v128(marks.ULong0 & rows.ULong0 & Rows0, marks.ULong1 & rows.ULong1 & Rows1);
        }

        public void Read<T>(int kind, v128 hits, T* into) where T : unmanaged => KindPackKernels.Read(Tables, kind, Back, Record, Lanes, hits, (byte*)into);

        public static void Spread(v128 hits, int count, int* on) => KindPackKernels.Mask(hits, count, on);

        public void Owe(int kind, v128 rows, ref KindIndex index, int thread, in ArchetypeChunk chunk, EntityTypeHandle entities, ref BufferTypeHandle<Playback> playbacks)
        {
            var ids = chunk.GetNativeArray(entities);
            var buffers = chunk.GetBufferAccessorRO(ref playbacks);
            for (var word = 0; word < 2; word++)
                for (var bits = word == 0 ? rows.ULong0 & Rows0 & ~Exact0 : rows.ULong1 & Rows1 & ~Exact1; bits != 0; bits &= bits - 1)
                {
                    var row = (word << 6) + math.tzcnt(bits);
                    var buffer = buffers[row];
                    DenseSlots.Push(Space, ref index, 1ul << kind, thread, in chunk, ids[row], row, (global::Tl.Playback*)buffer.GetUnsafeReadOnlyPtr(), buffer.Length, Clock, Back);
                }
        }
    }
}
