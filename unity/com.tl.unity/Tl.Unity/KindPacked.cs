#if TL_ENTITIES || TL_STANDIN
using System.Runtime.CompilerServices;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

namespace Tl.Unity
{
    internal unsafe struct PackTables
    {
        internal ulong Kinds, Pulses, Walked, Marked, Spans;
        [NativeDisableUnsafePtrRestriction] internal global::Tl.KindPack* Source;
    }

    internal unsafe struct ChunkHost : global::Tl.IPackHost
    {
        [NativeDisableUnsafePtrRestriction] internal KindCursor* Cursor;
        [NativeDisableUnsafePtrRestriction] internal BufferAccessor<Playback>* Playbacks;
        internal int First, Early;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public global::Tl.Playback* SlotsOf(int row, out int count)
        {
            row -= First;
            if (Early != 0 && row + Early < Playbacks->Length)
            {
                var next = (*Playbacks)[row + Early];
                PackWorld.Fetch((byte*)next.GetUnsafeReadOnlyPtr(), math.min(next.Length * sizeof(Playback), 256));
            }
            var buffer = (*Playbacks)[row];
            count = buffer.Length;
            return (global::Tl.Playback*)buffer.GetUnsafeReadOnlyPtr();
        }

        public bool Phases => true;

        public bool Speaks(int row, ulong kinds) => kinds != 0 && Cursor->IsClosed(row - First);
        public bool Bounds(int row) => false;
        public global::Tl.MotionHistory HistoryOf(int row, int slot) => Cursor->HistoryOf(row - First, slot);
        public void SetHistory(int row, int slot, in global::Tl.MotionHistory history) => Cursor->SetHistory(row - First, slot, history);
        public bool Runs(int row, int slot, int by) => false;
        public void Count(int row) { }
        public void ClearSlot(int row, int slot) => Cursor->ClearSlot(row - First, slot);

        public void Turn(int row)
        {
            var slots = SlotsOf(row, out var count);
            for (var i = 0; i < count; i++) global::Tl.PlaybackRules.Turn(ref slots[i], true);
        }

        public global::Tl.KindCrossing* Copies(int row, out int samples)
        {
            samples = 0;
            return null;
        }

        public global::Tl.KindCrossing* ReserveCrossings(int row, ushort length) => Cursor->ReserveCrossings(row - First, length);
        public void Sampled(int row, ushort samples) => Cursor->Sampled(row - First, samples);
        public void* Take(nuint bytes) => UnsafeUtility.Malloc((long)bytes, 64, Allocator.Persistent);
        public void Give(void* block) => KindDense.Free(block);
    }

    internal unsafe struct PackSeat
    {
        internal ArchetypeChunk Chunk;
        internal ulong Exact0, Exact1, Close0, Close1, Reach;
        internal uint OrderVersion, PlaybackVersion, Seen;
        internal int Rest;
        internal bool Taken, Known;

        internal readonly bool Holds(in ArchetypeChunk chunk) => Known && OrderVersion == chunk.GetOrderVersion();
    }

    internal unsafe struct PackLine
    {
        [NativeDisableUnsafePtrRestriction] internal byte* At;
        [NativeDisableUnsafePtrRestriction] internal byte* Room;
        internal ulong Copied;
        internal int Width;
    }

    internal unsafe struct PackWorld
    {
        internal int Pool, Built;
        int _count, _capacity, _free;
        internal uint Sequence, Publication;
        internal bool Sweep;
        [NativeDisableUnsafePtrRestriction] internal PackTables* Tables;
        [NativeDisableUnsafePtrRestriction] internal PackSeat* Seats;
        [NativeDisableUnsafePtrRestriction] int* _freed;
        internal global::Tl.KindPack Pack;
        internal global::Tl.KindBlocks Blocks;

        static readonly global::Unity.Burst.SharedStatic<int> Pools = global::Unity.Burst.SharedStatic<int>.GetOrCreate<PackWorld>();

        internal readonly int Capacity => _capacity;

        internal readonly int Moved
        {
            get
            {
                var moved = 0;
                for (var line = 1; line <= Pack.Timelines; line++)
                    if (Pack.Laps[line].Time == (int)Pack.Clock) moved++;
                return moved;
            }
        }

        internal static PackWorld* Create()
        {
            var world = (PackWorld*)KindDense.Zeroed(UnsafeUtility.SizeOf<PackWorld>());
            world->Pool = global::System.Threading.Interlocked.Increment(ref Pools.Data);
            (world->Blocks.FewRows, world->Blocks.CrowdRows) = (1, 1);
            return world;
        }

        internal static void Release(PackWorld* world)
        {
            if (world == null) return;
            world->Unbind();
            KindDense.Free(world->Seats);
            KindDense.Free(world->_freed);
            KindDense.Free(world);
        }

        internal void Unbind()
        {
            Clear();
            KindDense.Free(Blocks.Packed);
            Blocks.Release(default(ChunkHost));
            KindDense.Free(Pack.Laps);
            Pack = default;
            Tables = null;
        }

        internal readonly bool Binds(in KindIndex index)
            => index.Dense != null && index.Dense->Ready && Tables == index.Dense->Tables && Built == index.Dense->BuiltEpoch && Publication == index.Publication;

        internal void Bind(in KindIndex index, in TimelineDense dense)
        {
            Unbind();
            Tables = index.Dense->Tables;
            Built = index.Dense->BuiltEpoch;
            Publication = index.Publication;
            Pack = *Tables->Source;
            Pack.Start(UnsafeUtility.Malloc(Pack.Room, 64, Allocator.Persistent));
            Pack.Return(dense.Clock, dense.Direction < 0);
            Blocks.Mixes = false;
            if (_capacity != 0) Open(_capacity);
        }

        internal void Rebase(in KindIndex index, in TimelineDense dense)
        {
            if (!Binds(in index))
            {
                Unbind();
                return;
            }
            Clear();
            Pack.Return(dense.Clock, dense.Direction < 0);
        }

        void Clear()
        {
            for (var i = 0; i < Held; i++) Vacate(i);
            _count = _free = 0;
        }

        void Vacate(int seat)
        {
            Seats[seat] = default;
            for (var w = 2 * seat; Blocks.Chunks != null && w < 2 * seat + 2; w++) Empty(w);
        }

        void Empty(int word)
        {
            KindDense.Free(Blocks.Chunks[word].Due);
            KindDense.Free(Blocks.Chunks[word].Window);
            KindDense.Free(Blocks.Sides[word].Below);
            Blocks.Chunks[word] = default;
            Blocks.Sides[word] = default;
            Blocks.Forget(word);
        }

        readonly int Held => math.min(_count, _capacity);

        internal void Reserve(int capacity)
        {
            _count = Held;
            _free = math.max(0, _free);
            Seats = Grown(Seats, _capacity, capacity);
            _freed = Grown(_freed, _capacity, capacity);
            _capacity = capacity;
            Open(capacity);
        }

        static T* Grown<T>(T* from, int had, int count) where T : unmanaged
        {
            var to = (T*)KindDense.Zeroed((long)count * sizeof(T));
            if (from != null) UnsafeUtility.MemCpy(to, from, (long)had * sizeof(T));
            KindDense.Free(from);
            return to;
        }

        void Open(int seats)
        {
            var old = Blocks;
            var had = old.Chunks == null ? 0 : old.Words;
            var words = 2 * seats;
            var bits = (ulong*)KindDense.Zeroed(3L * words * sizeof(ulong));
            Blocks.Open(default(ChunkHost), (global::Tl.KindPack*)UnsafeUtility.AddressOf(ref Pack), bits, words);
            Blocks.Playing = bits + words;
            Blocks.Stirred = bits + 2 * words;
            if (had == 0) return;
            UnsafeUtility.MemCpy(Blocks.Chunks, old.Chunks, (long)had * sizeof(global::Tl.PackChunk));
            UnsafeUtility.MemCpy(Blocks.Sides, old.Sides, (long)had * sizeof(global::Tl.PackSide));
            UnsafeUtility.MemCpy(bits, old.Packed, (long)had * sizeof(ulong));
            KindDense.Free(old.Chunks);
            KindDense.Free(old.Packed);
        }

        internal void Begin(in KindIndex index, bool handovers, int step, bool stays, long clock, uint sequence, bool moved)
        {
            _free = math.max(0, _free);
            _count = Held;
            for (var i = 0; Sweep && i < _count; i++)
            {
                if (!Seats[i].Taken || Seats[i].Seen == Sequence) continue;
                Vacate(i);
                _freed[_free++] = i;
            }
            Sweep = moved;
            Sequence = sequence;
            if (Tables == null) return;
            if (Blocks.Chunks == null)
            {
                Pack.Return(clock + (stays ? 0 : step), step < 0);
                return;
            }
            Blocks.Still = index.Tables;
            Blocks.Still.Handovers = handovers;
            Blocks.Tls = index.Timelines;
            Blocks.Clock = (ushort)clock;
            Blocks.Crowded = true;
            Blocks.Begin(default(ChunkHost), step, stays ? 0 : step);
        }

        internal readonly ushort PhaseOf(int row, int slot, global::Tl.Playback* s)
            => (ushort)(Blocks.CellOf(row, slot) - Pack.First[(s->Flags & global::Tl.PlaybackFlags.Reverse) != 0 ? s->Timeline - 1 + Pack.Timelines : s->Timeline - 1]);

        internal void Refill(int seat, ChunkHost host, ushort clock)
        {
            host.Early = 8;
            Blocks.Refill(host, 2 * seat, 2 * seat + 2);
            Seats[seat].Rest = math.min(RestOf(2 * seat, clock), RestOf(2 * seat + 1, clock));
        }

        readonly int RestOf(int word, ushort clock)
        {
            var rows = Blocks.Packed[word];
            if (rows == 0) return int.MaxValue;
            var chunk = Blocks.Chunks + word;
            if ((chunk->Dirty | chunk->Near) != 0) return 0;
            var rest = chunk->From + global::Tl.KindPack.Ahead;
            for (var bits = chunk->Finite & rows; bits != 0; bits &= bits - 1)
            {
                int ahead = (ushort)(chunk->Due[math.tzcnt(bits)] - clock), behind = (ushort)-ahead;
                rest = math.min(rest, Blocks.Step + math.min(ahead, behind));
            }
            return rest;
        }

        internal readonly void Lend(int word, ref PackLine line)
        {
            var chunk = Blocks.Chunks + word;
            if (!chunk->Live) return;
            int lanes = chunk->Lanes, stride = lanes * Pack.Size;
            line.At = chunk->Window + (long)(Blocks.Step - chunk->From) * stride;
            line.Width = stride == Pack.Record ? 0 : lanes;
            Fetch(line.At, stride);
        }

        internal v128 Fires(int seat, v128 rows, ulong kinds, byte* room)
        {
            var on = new KindPackRows { World = (PackWorld*)UnsafeUtility.AddressOf(ref this), Tables = Tables, Word = 2 * seat, Rows0 = rows.ULong0, Rows1 = rows.ULong1 };
            on.Line0.Room = room;
            on.Line1.Room = room + Pack.Record;
            if (rows.ULong0 != 0) Lend(on.Word, ref on.Line0);
            if (rows.ULong1 != 0) Lend(on.Word + 1, ref on.Line1);
            var lanes = 0ul;
            for (var rest = kinds; rest != 0; rest &= rest - 1) lanes |= Pack.Kind[math.tzcnt(rest)].Lanes;
            if (on.Line0.At == null && rows.ULong0 != 0) on.Line0.At = Blocks.Totals(on.Word, lanes, on.Line0.Room);
            if (on.Line1.At == null && rows.ULong1 != 0) on.Line1.At = Blocks.Totals(on.Word + 1, lanes, on.Line1.Room);
            return on.Fires(kinds);
        }

        internal static void Fetch(byte* at, int bytes)
        {
            var end = at + bytes;
            for (at = (byte*)((ulong)at & ~63ul); at < end; at += 64) Common.Prefetch(at, Common.ReadWrite.Read);
        }

        internal void Fit(int seat, int count)
        {
            for (var word = 2 * seat; word < 2 * seat + 2; word++, count -= 64)
            {
                var lanes = math.clamp(count, 0, 64) + 7 & ~7;
                if (Blocks.Chunks[word].Lanes == lanes) continue;
                Empty(word);
                Blocks.Chunks[word].Lanes = (ushort)lanes;
            }
        }

        internal readonly int ReadableSeat(in ArchetypeChunk chunk, ref ComponentTypeHandle<TimelineDenseChunk> handle, ref BufferTypeHandle<Playback> playbacks)
        {
            var seat = Find(in chunk, chunk.GetChunkComponentData(ref handle));
            if (seat < 0 || !Seats[seat].Holds(in chunk) || Seats[seat].PlaybackVersion != chunk.GetChangeVersion(ref playbacks)) return -1;
            return Blocks.Reads(2 * seat) && Blocks.Reads(2 * seat + 1) ? seat : -1;
        }

        internal readonly int Find(in ArchetypeChunk chunk, in TimelineDenseChunk info)
            => info.Pool == Pool && info.Block < _capacity && Seats[info.Block].Taken && Seats[info.Block].Chunk.Equals(chunk) ? info.Block : -1;

        internal readonly void Drop(in ArchetypeChunk chunk, in TimelineDenseChunk info)
        {
            var seat = Find(in chunk, in info);
            if (seat >= 0) Seats[seat].Known = false;
        }

        internal void Forget(int seat)
        {
            Seats[seat].Known = false;
            (Seats[seat].Exact0, Seats[seat].Exact1, Seats[seat].Close0, Seats[seat].Close1) = (0, 0, 0, 0);
            Blocks.Forget(2 * seat);
            Blocks.Forget(2 * seat + 1);
        }

        internal int Take(in ArchetypeChunk chunk, out TimelineDenseChunk info)
        {
            var free = global::System.Threading.Interlocked.Decrement(ref _free);
            var at = free >= 0 ? _freed[free] : global::System.Threading.Interlocked.Increment(ref _count) - 1;
            info = new TimelineDenseChunk { Pool = Pool, Block = at };
            if (at >= _capacity) return -1;
            Seats[at] = new PackSeat { Chunk = chunk, Taken = true };
            return at;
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

        public bool Reads => Space != null;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ushort TickOf(global::Tl.Playback* slot) => DenseSlots.TickOf(Space, slot, Clock);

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
            rows.Back = Back;
            rows.Walks = Walks;
            var seat = World->ReadableSeat(in chunk, ref handle, ref playbacks);
            if (seat >= 0)
            {
                rows.Word = 2 * seat;
                rows.Rows0 = World->Blocks.Packed[rows.Word];
                rows.Rows1 = World->Blocks.Packed[rows.Word + 1];
                rows.Exact0 = World->Seats[seat].Exact0;
                rows.Exact1 = World->Seats[seat].Exact1;
                rows.Close0 = World->Seats[seat].Close0;
                rows.Close1 = World->Seats[seat].Close1;
                World->Lend(rows.Word, ref rows.Line0);
                World->Lend(rows.Word + 1, ref rows.Line1);
                return (rows.Rows0 | rows.Rows1) != 0;
            }
            rows.Word = -1;
            var slots = chunk.GetBufferAccessorRO(ref playbacks);
            for (var row = 0; row < chunk.Count; row++)
            {
                var buffer = slots[row];
                var raw = (global::Tl.Playback*)buffer.GetUnsafeReadOnlyPtr();
                if (!DenseSlots.IsDense(raw, buffer.Length) || !rows.Places(raw, buffer.Length)) continue;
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
        internal ulong Exact0, Exact1, Close0, Close1;
        [NativeDisableUnsafePtrRestriction] internal PackTables* Tables;
        [NativeDisableUnsafePtrRestriction] internal PackWorld* World;
        [NativeDisableUnsafePtrRestriction] internal DenseSpace* Space;
        internal PackLine Line0, Line1;
        internal long Clock;
        internal int Word;
        internal bool Back, Walks;

        internal readonly bool Places(global::Tl.Playback* slots, int count)
        {
            ref var pack = ref World->Pack;
            for (var i = 0; i < count; i++)
                if (global::Tl.KindBlocks.Shows(slots + i) && (slots[i].Timeline > pack.Timelines || slots[i].Tick >= pack.Duration[slots[i].Timeline - 1])) return false;
            return true;
        }

        public readonly int Room => 2 * World->Pack.Record + 64;

        [global::Unity.Burst.CompilerServices.SkipLocalsInit]
        public void Load(in ArchetypeChunk chunk, ref BufferTypeHandle<Playback> playbacks, byte* room)
        {
            room = (byte*)((ulong)(room + 63) & ~63ul);
            Line0.Room = room;
            Line1.Room = room + World->Pack.Record;
            if (Word >= 0)
            {
                if (Line0.At == null && Rows0 != 0) Line0.At = World->Blocks.Totals(Word, ~0ul, Line0.Room);
                if (Line1.At == null && Rows1 != 0) Line1.At = World->Blocks.Totals(Word + 1, ~0ul, Line1.Room);
                return;
            }
            var buffers = chunk.GetBufferAccessorRO(ref playbacks);
            var widest = 0;
            for (var row = 0; row < chunk.Count; row++) widest = math.max(widest, buffers[row].Length);
            var starts = stackalloc int[64 * widest];
            for (var word = 0; word < 2; word++)
            {
                var rows = word == 0 ? Rows0 : Rows1;
                if (rows == 0) continue;
                UnsafeUtility.MemClear(starts, 256L * widest);
                for (var bits = rows; bits != 0; bits &= bits - 1)
                {
                    var row = math.tzcnt(bits);
                    var buffer = buffers[(word << 6) + row];
                    var slots = (global::Tl.Playback*)buffer.GetUnsafeReadOnlyPtr();
                    for (var i = 0; i < buffer.Length; i++)
                        if (global::Tl.KindBlocks.Shows(slots + i))
                            starts[64 * i + row] = World->Pack.PlaceOf(slots[i].Timeline - 1, (slots[i].Flags & global::Tl.PlaybackFlags.Reverse) != 0, Space->TickAt(slots + i, Clock));
                }
                ref var line = ref word == 0 ? ref Line0 : ref Line1;
                World->Pack.Gather(starts, widest, 64, line.At = line.Room, rows, ~0ul, 0);
            }
        }

        readonly byte* Record(ref PackLine line, int kind) => Record(ref line, World->Pack.Kind[kind].Lanes);

        readonly byte* Record(ref PackLine line, ulong lanes)
        {
            if (line.Width == 0) return line.At;
            ref var pack = ref World->Pack;
            if ((lanes & lanes - 1) == 0 && lanes >> 4 * pack.Words == 0) return line.At + 2 * (math.countbits(pack.Held & lanes - 1) * line.Width - 64 * math.tzcnt(lanes));
            if ((lanes & ~line.Copied) != 0) pack.Spell(line.At, line.Width, lanes & ~line.Copied, line.Room);
            line.Copied |= lanes;
            return line.Room;
        }

        public v128 Heard(int ear, bool forward)
        {
            var all = new v128(~0ul, ~0ul);
            if (Word < 0 || ear == 0 || ear > World->Pack.Hears || World->Pack.Backward == forward) return all;
            var mark = World->Pack.Ear[ear - 1];
            if (mark == 0) return all;
            return new v128(~Rows0 | Close0 | World->Blocks.Sides[Word].Fixed | Marks(mark, ref Line0, Rows0), ~Rows1 | Close1 | World->Blocks.Sides[Word + 1].Fixed | Marks(mark, ref Line1, Rows1));
        }

        readonly ulong Marks(uint mark, ref PackLine line, ulong rows)
            => rows == 0 ? 0 : global::Tl.PackKernels.Marks(Record(ref line, 1ul << (ushort)mark / 64), mark, global::Tl.PackKernels.Used(rows)) & rows;

        public void Walk() => Walks = true;

        public bool Packs(int kind) => (uint)kind < 64u && ((Walks ? Tables->Pulses : Tables->Kinds) >> kind & 1) != 0;

        public bool Marks(int kind) => (uint)kind < 64u && (Tables->Marked >> kind & 1) != 0;

        public v128 Hits(int kind, v128 rows)
        {
            if ((uint)kind >= 64u) return default;
            if (!Packs(kind) && (Tables->Walked >> kind & 1) == 0) return default;
            var exact = (Tables->Pulses >> kind & 1) != 0;
            return new v128(Marks(kind, ref Line0, Rows0 & rows.ULong0 & (exact ? ~Exact0 : ~0ul)), Marks(kind, ref Line1, Rows1 & rows.ULong1 & (exact ? ~Exact1 : ~0ul)));
        }

        internal v128 Fires(ulong kinds)
        {
            ulong on0 = 0, on1 = 0;
            for (; kinds != 0; kinds &= kinds - 1)
            {
                var kind = math.tzcnt(kinds);
                on0 |= Marks(kind, ref Line0, Rows0 & ~on0);
                on1 |= Marks(kind, ref Line1, Rows1 & ~on1);
            }
            return new v128(on0, on1);
        }

        public v128 Listed(int kind, v128 rows) => new v128(Marks(kind, ref Line0, Rows0 & rows.ULong0), Marks(kind, ref Line1, Rows1 & rows.ULong1));

        public v128 Listed(int kind, v128 rows, v128 hits) => (Tables->Pulses >> kind & 1) == 0 ? hits : Listed(kind, rows);

        readonly ulong Marks(int kind, ref PackLine line, ulong rows)
        {
            if (rows == 0) return 0;
            var record = Record(ref line, kind);
            ref var pack = ref World->Pack;
            if ((pack.Listed >> kind & 1) == 0) return pack.Has(kind, record, rows);
            var side = pack.Kind[kind].Side[(pack.Pulses >> kind & 1) != 0 ? 1 : 0];
            return side == 0 ? 0 : global::Tl.PackKernels.Marks(record, side, global::Tl.PackKernels.Used(rows)) & rows;
        }

        public void Read<T>(int kind, v128 hits, T* into) where T : unmanaged
        {
            ref var pack = ref World->Pack;
            var field = pack.Fields + pack.Kind[kind].First;
            if (pack.Kind[kind].Count == 1 && field->Op == global::Tl.PackOp.Table && field->Size == sizeof(T))
            {
                var table = field->Table + (pack.Backward && !pack.Mixed ? field->Back : 0);
                if (hits.ULong0 != 0) global::Tl.PackKernels.Look((ushort*)Record(ref Line0, kind) + field->Ref[0], table, sizeof(T), hits.ULong0, (byte*)into, sizeof(T));
                if (hits.ULong1 != 0) global::Tl.PackKernels.Look((ushort*)Record(ref Line1, kind) + field->Ref[0], table, sizeof(T), hits.ULong1, (byte*)(into + 64), sizeof(T));
                return;
            }
            if (pack.Kind[kind].Bytes == 4 && field->Op == global::Tl.PackOp.Int && field->Size == 4) hits = new v128(Rows0, Rows1);
            if (hits.ULong0 != 0) pack.Read(kind, Record(ref Line0, kind), hits.ULong0, into);
            if (hits.ULong1 != 0) pack.Read(kind, Record(ref Line1, kind), hits.ULong1, into + 64);
        }

        public static void Spread(v128 hits, int count, int* on)
        {
            if (X86.Avx2.IsAvx2Supported)
            {
                var lanes = new v256(1, 2, 4, 8, 16, 32, 64, 128);
                for (var at = 0; at < count; at += 8)
                {
                    var bits = (int)((at < 64 ? hits.ULong0 : hits.ULong1) >> (at & 63));
                    X86.Avx.mm256_storeu_si256(on + at, X86.Avx2.mm256_cmpeq_epi32(X86.Avx2.mm256_and_si256(X86.Avx.mm256_set1_epi32(bits), lanes), lanes));
                }
                return;
            }
            for (var at = 0; at < count; at += 8)
            {
                var bits = (int)((at < 64 ? hits.ULong0 : hits.ULong1) >> (at & 63));
                for (var i = 0; i < 8; i++) on[at + i] = bits << 31 - i >> 31;
            }
        }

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
#endif
