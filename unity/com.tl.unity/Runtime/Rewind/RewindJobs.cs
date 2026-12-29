#if TL_ENTITIES || TL_STANDIN
using System.Runtime.CompilerServices;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Entities.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Mathematics;

namespace Tl.Unity
{
    internal unsafe struct RewindHandles
    {
        internal const int Capacity = 264;
        public HandlesOf64 A, B, C, D;
        public HandlesOf8 Tail;

        internal static DynamicComponentTypeHandle* At(RewindHandles* set, int type) => (DynamicComponentTypeHandle*)set + type;
    }

    internal unsafe struct RewindGroups
    {
        ArchetypeChunk* _chunks;
        internal int* Index;
        internal RewindRows Live, Rows;
        internal ArchetypeChunk Chunk;
        internal int Found;
        internal bool Straight;
        RewindRows _todo;

        internal static bool Stands(RewindBlock* block, in EntityStorageInfoLookup storage)
        {
            if (!block->Straight || !block->New.None || block->Live.None) return false;
            var entity = block->Entities[block->Live.Lowest];
            if (!storage.Exists(entity)) return false;
            var chunk = storage[entity].Chunk;
            return chunk == block->Chunk && chunk.GetOrderVersion() == block->Order && ChangeVersionUtility.DidChange(block->Checked, block->Order);
        }

        internal RewindGroups(RewindBlock* block, in EntityStorageInfoLookup storage, ArchetypeChunk* chunks, int* index)
        {
            this = default;
            _chunks = chunks;
            Index = index;
            var rows = block->Used;
            while (rows.Next(out var row))
            {
                var entity = block->Entities[row];
                if (!storage.Exists(entity)) continue;
                var info = storage[entity];
                (chunks[row], index[row]) = (info.Chunk, info.IndexInChunk);
                Live |= RewindRows.One(row);
            }
            _todo = Live;
        }

        internal bool Next()
        {
            if (_todo.None) return false;
            Chunk = _chunks[_todo.Lowest];
            Rows = default;
            Straight = true;
            var rest = _todo;
            while (rest.Next(out var row))
            {
                if (_chunks[row] != Chunk) continue;
                Rows |= RewindRows.One(row);
                Straight &= Index[row] == row;
            }
            _todo = _todo.Without(Rows);
            Found++;
            return true;
        }

        internal void Keep(RewindBlock* block, uint version)
        {
            block->Straight = Found == 1 && Straight;
            if (!block->Straight) return;
            block->Chunk = Chunk;
            block->Order = Chunk.GetOrderVersion();
            block->Checked = version;
            block->Alone = Rows.Count == Chunk.Count;
        }
    }

    internal static unsafe class RewindBytes
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool Same(byte* a, byte* b, int size)
        {
            if ((size & 3) != 0 || size > 64) return UnsafeUtility.MemCmp(a, b, size) == 0;
            var differs = 0u;
            for (var i = 0; i < size; i += 4) differs |= *(uint*)(a + i) ^ *(uint*)(b + i);
            return differs == 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void Copy(byte* to, byte* from, int size)
        {
            if ((size & 3) != 0 || size > 64)
            {
                UnsafeUtility.MemCpy(to, from, size);
                return;
            }
            for (var i = 0; i < size; i += 4) *(uint*)(to + i) = *(uint*)(from + i);
        }

        internal static RewindRows Differ(byte* live, byte* shadow, int size, RewindRows rows, int* index)
        {
            if (index == null && UnsafeUtility.MemCmp(live, shadow, (long)rows.Length * size) == 0) return default;
            var differs = default(RewindRows);
            while (rows.Next(out var row))
                if (!Same(live + (long)(index == null ? row : index[row]) * size, shadow + (long)row * size, size)) differs |= RewindRows.One(row);
            return differs;
        }

        internal static int Alike(byte* a, byte* b, int count, int size)
        {
            long at = 0, end = (long)count * size;
            while (at + 8 <= end && *(ulong*)(a + at) == *(ulong*)(b + at)) at += 8;
            while (at < end && a[at] == b[at]) at++;
            return (int)(at / size);
        }

        internal static RewindRows Spread(v128 bits, RewindRows rows, int* index)
        {
            var chunk = new RewindRows(bits.ULong0, bits.ULong1);
            if (index == null) return chunk & rows;
            var on = default(RewindRows);
            while (rows.Next(out var row)) if (chunk.Has(index[row])) on |= RewindRows.One(row);
            return on;
        }

        internal static RewindRows Found(in RewindMarks marks, int tick, RewindRows rows)
        {
            var found = default(RewindRows);
            for (var i = marks.After(tick); i < marks.Count; i++)
            {
                found |= marks.At(i)->Rows & rows;
                if (found == rows) break;
            }
            return found;
        }

        internal static RewindRows Then(in RewindMarks marks, int tick, RewindRows now)
        {
            var at = marks.After(tick);
            return at < marks.Count ? marks.At(at)->Rows : now;
        }

        internal static void Columns(RewindTrack* track, int tick, RewindRows rows, int size, byte* to, int* index)
        {
            ref var marks = ref track->Values;
            for (var i = marks.After(tick); i < marks.Count && !rows.None; i++)
            {
                var mark = marks.At(i);
                var take = mark->Rows & rows;
                if (take.None) continue;
                rows = rows.Without(take);
                var whole = take == mark->Rows;
                for (var n = 0; take.Next(out var row); n++)
                    Copy(to + (long)(index == null ? row : index[row]) * size, mark->Data + (long)(whole ? n : mark->Rows.Before(row)) * size, size);
            }
            if (to == track->Shadow) return;
            while (rows.Next(out var row)) Copy(to + (long)(index == null ? row : index[row]) * size, track->Shadow + (long)row * size, size);
        }

        internal static void Buffers<T>(RewindTrack* track, int tick, RewindRows rows, int size, ref T to) where T : unmanaged, IRewindBuffers
        {
            ref var marks = ref track->Values;
            var missing = stackalloc int[RewindWorld.Room];
            var untouched = rows;
            for (var i = marks.After(tick); i < marks.Count && !rows.None; i++)
            {
                var mark = marks.At(i);
                if ((mark->Rows & rows).None) continue;
                var olds = (RewindOld*)mark->Data;
                var from = mark->Data + (long)mark->Rows.Count * sizeof(RewindOld);
                var all = mark->Rows;
                for (; all.Next(out var row); from += (long)(olds->Length - olds->Kept) * size, olds++)
                {
                    if (!rows.Has(row)) continue;
                    if (untouched.Has(row))
                    {
                        untouched = untouched.Without(RewindRows.One(row));
                        to.Resize(row, missing[row] = olds->Length);
                    }
                    if (missing[row] > olds->Kept)
                    {
                        to.Write(row, olds->Kept, missing[row] - olds->Kept, from, size);
                        missing[row] = olds->Kept;
                    }
                    if (missing[row] == 0) rows = rows.Without(RewindRows.One(row));
                }
            }
            if (to.Shadow) return;
            while (rows.Next(out var row))
            {
                if (untouched.Has(row)) to.Resize(row, missing[row] = track->Lengths == null ? 0 : track->Lengths[row]);
                if (missing[row] != 0) to.Write(row, 0, missing[row], track->Shadow + (long)row * track->Room * size, size);
            }
        }
    }

    internal struct RewindOld
    {
        internal int Length, Kept;
    }

    internal unsafe interface IRewindBuffers
    {
        bool Shadow { get; }
        void Resize(int row, int length);
        void Write(int row, int first, int count, byte* from, int size);
    }

    internal unsafe struct RewindChunkBuffers : IRewindBuffers
    {
        internal UnsafeUntypedBufferAccessor Into;
        internal int* Index;

        public readonly bool Shadow => false;

        public void Resize(int row, int length) => Into.ResizeUninitialized(Index == null ? row : Index[row], length);

        public void Write(int row, int first, int count, byte* from, int size)
            => UnsafeUtility.MemCpy((byte*)Into.GetUnsafePtr(Index == null ? row : Index[row]) + (long)first * size, from, (long)count * size);
    }

    internal unsafe struct RewindShadowBuffers : IRewindBuffers
    {
        [NativeDisableUnsafePtrRestriction] internal RewindTrack* Track;

        public readonly bool Shadow => true;

        public void Resize(int row, int length) => Track->Lengths[row] = length;

        public void Write(int row, int first, int count, byte* from, int size)
            => UnsafeUtility.MemCpy(Track->Shadow + ((long)row * Track->Room + first) * size, from, (long)count * size);
    }

    [BurstCompile]
    internal unsafe struct RewindSurveyJob : IJobChunk
    {
        [NativeDisableUnsafePtrRestriction] internal RewindWorld* World;
        [ReadOnly] internal EntityTypeHandle EntityHandle;
        internal int Tick;

        public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
        {
            if (!chunk.DidOrderChange(World->Surveyed)) return;
            var entities = chunk.GetEntityDataPtrRO(EntityHandle);
            var home = -1;
            for (var row = 0; row < chunk.Count && home < 0; row++)
            {
                var id = World->IdOf(entities[row]);
                if (id >= 0 && (id & 127) == row) home = id >> 7;
            }
            for (var row = 0; row < chunk.Count; row++)
            {
                if (World->IdOf(entities[row]) >= 0) continue;
                if (home < 0) home = World->Open(chunk.Capacity);
                var block = World->Blocks[home];
                if (row < block->Rows && !block->Used.Has(row))
                {
                    Place(home, row, entities[row]);
                    continue;
                }
                if (World->Loose < 0 || World->Blocks[World->Loose]->Used.Count == RewindWorld.Room) World->Loose = World->Open(RewindWorld.Room);
                var used = World->Blocks[World->Loose]->Used;
                Place(World->Loose, new RewindRows(~used.A, ~used.B).Lowest, entities[row]);
            }
        }

        void Place(int at, int row, Entity entity)
        {
            var block = World->Blocks[at];
            var bit = RewindRows.One(row);
            block->Used |= bit;
            block->New |= bit;
            block->Entities[row] = entity;
            (block->Born[row], block->Ended[row]) = (Tick, 0);
            World->SetId(entity, at << 7 | row);
        }
    }

    [BurstCompile]
    internal unsafe struct RewindTidyJob : IJob
    {
        [NativeDisableUnsafePtrRestriction] internal RewindWorld* World;
        internal uint Version;

        public void Execute()
        {
            World->Surveyed = Version - 1;
            for (var i = 0; i < World->BlockCount; i++)
                if (World->Blocks[i] != null && World->Blocks[i]->Used.None) World->Release(i);
        }
    }

    [BurstCompile]
    internal unsafe struct RewindRecordJob : IJobParallelForDefer
    {
        [NativeDisableUnsafePtrRestriction] internal RewindWorld* World;
        [NativeDisableContainerSafetyRestriction] internal RewindHandles Handles;
        [ReadOnly] internal EntityStorageInfoLookup Storage;
        [ReadOnly] internal ComponentTypeHandle<TlDestroyed> DestroyedHandle;
        [ReadOnly] internal ComponentTypeHandle<Disabled> DisabledHandle;
        internal int Tick;
        internal uint Version;
        internal bool Keeps;

        public void Execute(int at)
        {
            var block = World->Blocks[at];
            if (block == null || block->Used.None) return;
            World->Age(block);
            if (RewindGroups.Stands(block, in Storage))
            {
                Record(block, block->Chunk, block->Live, null, true);
                block->Seen = Version - 1;
                return;
            }
            var chunks = stackalloc ArchetypeChunk[RewindWorld.Room];
            var index = stackalloc int[RewindWorld.Room];
            var groups = new RewindGroups(block, in Storage, chunks, index);
            var single = default(RewindRows);
            RewindRows alive = default, off = default;
            while (groups.Next())
            {
                for (var type = 0; type < World->Types.Length; type++)
                    if (Holds(groups.Chunk, type)) World->TrackOf(block, type);
                if (!groups.Chunk.Has(ref DestroyedHandle)) alive |= groups.Rows;
                if (groups.Chunk.Has(ref DisabledHandle)) off |= groups.Rows;
                single = groups.Rows;
                Record(block, groups.Chunk, groups.Rows, groups.Straight ? null : index, single == groups.Live, true);
            }
            groups.Keep(block, Version);
            block->Live = groups.Live;
            off = block->Off.Without(alive) | off & alive;
            if (Keeps)
            {
                if (alive != block->Is) block->Lived.Add(World, new RewindMark { Tick = Tick, Rows = block->Is });
                if (off != block->Off) block->Hidden.Add(World, new RewindMark { Tick = Tick, Rows = block->Off });
            }
            var ended = block->Is.Without(alive);
            while (ended.Next(out var row)) block->Ended[row] = Tick;
            (block->Is, block->Off, block->New) = (alive, off, default);
            var gone = block->Used.Without(groups.Live).Without(alive);
            while (gone.Next(out var row))
            {
                if (Keeps && block->Ended[row] > World->Oldest) continue;
                block->Used = block->Used.Without(RewindRows.One(row));
                if (World->IdOf(block->Entities[row]) == (at << 7 | row)) World->SetId(block->Entities[row], -1);
            }
            block->Seen = Version - 1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        DynamicComponentTypeHandle* Handle(int type) => RewindHandles.At((RewindHandles*)UnsafeUtility.AddressOf(ref Handles), type);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        bool Holds(ArchetypeChunk chunk, int type) => chunk.Has(ref *Handle(type));

        void Record(RewindBlock* block, ArchetypeChunk chunk, RewindRows rows, int* index, bool only, bool always = false)
        {
            var fresh = block->New & rows;
            for (var i = 0; i < block->Tracks; i++)
            {
                var track = block->Track + i;
                ref var type = ref World->Types.ElementAt(track->Type);
                if (type.Shape == RewindShape.Event) continue;
                var handle = Handle(track->Type);
                var has = !always || chunk.Has(ref *handle);
                if (always)
                {
                    var owned = track->Has.With(rows, has);
                    if (owned != track->Has)
                    {
                        if (Keeps) track->Owned.Add(World, new RewindMark { Tick = Tick, Rows = track->Has });
                        track->Has = owned;
                    }
                    if (!has)
                    {
                        if (type.Shape == RewindShape.Buffer && track->Lengths != null) Lose(block, track, rows, fresh, type.Size);
                        continue;
                    }
                }
                else if ((track->Has & rows).None || !chunk.DidChange(ref *handle, block->Seen)) continue;
                if (type.Switches)
                {
                    var on = track->On.Without(rows) | RewindBytes.Spread(chunk.GetEnableableBits(ref *handle), rows, index);
                    if (on != track->On)
                    {
                        if (Keeps) track->Switched.Add(World, new RewindMark { Tick = Tick, Rows = track->On });
                        track->On = on;
                    }
                }
                if (type.Size == 0) continue;
                if (type.Shape == RewindShape.Buffer)
                {
                    var buffers = chunk.GetUntypedBufferAccessor(ref *handle);
                    Buffers(block, track, ref buffers, rows, fresh, index, type.Size, only);
                    continue;
                }
                var live = (byte*)NativeArrayUnsafeUtility.GetUnsafeReadOnlyPtr(chunk.GetDynamicComponentDataArrayReinterpret<byte>(ref *handle, type.Size));
                var changed = RewindBytes.Differ(live, track->Shadow, type.Size, rows, index);
                if (changed.None) continue;
                var record = changed.Without(fresh);
                if (Keeps && !record.None)
                {
                    if (only && track->Since > RewindWorld.KeyAfter * rows.Count * type.Size) (record, track->Since) = (rows.Without(fresh), 0);
                    var count = record.Count;
                    var data = World->Write(block, Tick, count * type.Size);
                    track->Since += count * type.Size + sizeof(RewindMark);
                    track->Values.Add(World, new RewindMark { Tick = Tick, Rows = record, Data = data });
                    for (; record.Next(out var row); data += type.Size) RewindBytes.Copy(data, track->Shadow + (long)row * type.Size, type.Size);
                }
                while (changed.Next(out var row)) RewindBytes.Copy(track->Shadow + (long)row * type.Size, live + (long)(index == null ? row : index[row]) * type.Size, type.Size);
            }
        }

        void Lose(RewindBlock* block, RewindTrack* track, RewindRows rows, RewindRows fresh, int size)
        {
            var changed = default(RewindRows);
            while (rows.Next(out var row)) if (track->Lengths[row] != 0) changed |= RewindRows.One(row);
            if (changed.None) return;
            Old(block, track, changed.Without(fresh), size, null);
            while (changed.Next(out var row)) track->Lengths[row] = 0;
        }

        void Old(RewindBlock* block, RewindTrack* track, RewindRows record, int size, int* kept)
        {
            if (!Keeps || record.None) return;
            var bytes = record.Count * sizeof(RewindOld);
            var rows = record;
            while (rows.Next(out var row)) bytes += ((track->Lengths == null ? 0 : track->Lengths[row]) - (kept == null ? 0 : kept[row])) * size;
            var data = World->Write(block, Tick, bytes);
            track->Since += bytes + sizeof(RewindMark);
            track->Values.Add(World, new RewindMark { Tick = Tick, Rows = record, Data = data });
            var olds = (RewindOld*)data;
            data += record.Count * sizeof(RewindOld);
            for (; record.Next(out var row); olds++)
            {
                *olds = new RewindOld { Length = track->Lengths == null ? 0 : track->Lengths[row], Kept = kept == null ? 0 : kept[row] };
                var tail = (long)(olds->Length - olds->Kept) * size;
                if (tail == 0) continue;
                UnsafeUtility.MemCpy(data, track->Shadow + ((long)row * track->Room + olds->Kept) * size, tail);
                data += tail;
            }
        }

        void Buffers(RewindBlock* block, RewindTrack* track, ref UnsafeUntypedBufferAccessor live, RewindRows rows, RewindRows fresh, int* index, int size, bool only)
        {
            var changed = default(RewindRows);
            var kept = stackalloc int[RewindWorld.Room];
            int most = 0, held = 0;
            var rest = rows;
            while (rest.Next(out var row))
            {
                var at = index == null ? row : index[row];
                var length = live.GetBufferLength(at);
                var old = track->Lengths == null ? 0 : track->Lengths[row];
                held += old;
                var now = length == 0 ? null : (byte*)live.GetUnsafeReadOnlyPtr(at);
                var then = track->Shadow + (long)row * track->Room * size;
                if (length == old && (length == 0 || UnsafeUtility.MemCmp(now, then, (long)length * size) == 0)) continue;
                kept[row] = RewindBytes.Alike(now, then, math.min(length, old), size);
                changed |= RewindRows.One(row);
                most = math.max(most, length);
            }
            if (changed.None) return;
            var record = changed.Without(fresh);
            var whole = only && !record.None && track->Since > RewindWorld.KeyAfter * (held * size + rows.Count * sizeof(RewindOld));
            if (whole) (record, track->Since) = (rows.Without(fresh), 0);
            Old(block, track, record, size, whole ? null : kept);
            if (track->Lengths == null) track->Lengths = (int*)World->Take((long)block->Rows * sizeof(int));
            if (most > track->Room)
            {
                var room = math.ceilpow2(most);
                var shadow = (byte*)World->Take((long)block->Rows * room * size);
                for (var row = 0; row < block->Rows; row++)
                    if (track->Lengths[row] != 0) UnsafeUtility.MemCpy(shadow + (long)row * room * size, track->Shadow + (long)row * track->Room * size, (long)track->Lengths[row] * size);
                World->Give(track->Shadow, (long)block->Rows * track->Room * size);
                track->Shadow = shadow;
                track->Room = room;
            }
            while (changed.Next(out var row))
            {
                var at = index == null ? row : index[row];
                var length = track->Lengths[row] = live.GetBufferLength(at);
                var same = kept[row];
                if (length != same) UnsafeUtility.MemCpy(track->Shadow + ((long)row * track->Room + same) * size, (byte*)live.GetUnsafeReadOnlyPtr(at) + (long)same * size, (long)(length - same) * size);
            }
        }
    }
    [BurstCompile]
    internal unsafe struct RewindFrameJob : IJob
    {
        [NativeDisableUnsafePtrRestriction] internal RewindWorld* World;
        [NativeDisableUnsafePtrRestriction] internal KindIndex Index;
        [NativeDisableUnsafePtrRestriction] internal int* Counters;
        internal RewindFrame Frame;
        internal ulong Walked;
        internal uint Walk;
        internal int Tick;

        public void Execute()
        {
            var frame = World->FrameOf(Tick);
            World->Drop(frame);
            *frame = Frame;
            for (var i = 0; Counters != null && i < KindCounter.Count; i++) frame->Counters[i] = Counters[i];
            if (Index.KindCount == 0 || Index.HeldBufferKinds == null) return;
            var bytes = new UnsafeList<byte>(256, Allocator.Temp);
            RewindKinds.Save(in Index, Walked, Walk, ref bytes);
            frame->Bytes = bytes.Length;
            frame->Kinds = (byte*)World->Take(bytes.Length);
            UnsafeUtility.MemCpy(frame->Kinds, bytes.Ptr, bytes.Length);
            bytes.Dispose();
        }
    }

    internal static unsafe class RewindKinds
    {
        struct Head
        {
            internal ulong Walked, Fast;
            internal uint Walk;
            internal int Order, Sampled, SampledBefore, Lanes;
            internal byte Carried;
        }

        static void Add(ref UnsafeList<byte> to, void* from, int bytes) => to.AddRange(from, bytes);

        internal static void Save(in KindIndex index, ulong walked, uint walk, ref UnsafeList<byte> to)
        {
            var kinds = index.KindCount;
            var head = new Head
            {
                Walked = walked,
                Walk = walk,
                Fast = index.TickFastPulses != null ? *index.TickFastPulses : 0,
                Order = index.TickOrderVersion != null ? *index.TickOrderVersion : 0,
                Sampled = index.SampledCount != null ? *index.SampledCount : 0,
                SampledBefore = index.PrevSampledCount != null ? *index.PrevSampledCount : 0,
                Carried = index.Dense != null && index.Dense->DispatchingCarriedPulses ? (byte)1 : (byte)0,
            };
            for (var i = 0; i < kinds * index.ThreadCount; i++) if (index.PulseLanes[i].Count != 0) head.Lanes++;
            Add(ref to, &head, sizeof(Head));
            Add(ref to, index.HeldBufferKinds, kinds);
            Add(ref to, index.SlowCount, kinds * sizeof(int));
            Add(ref to, index.SpillCount, kinds * sizeof(int));
            Add(ref to, index.HeldSeen, kinds * sizeof(int));
            for (var i = 0; head.Lanes != 0 && i < kinds * index.ThreadCount; i++)
            {
                var lane = index.PulseLanes[i];
                if (lane.Count == 0) continue;
                var carried = index.DispatchesCarriedPulses(i / index.ThreadCount) ? 1 : 0;
                Add(ref to, &i, sizeof(int));
                Add(ref to, &lane.Count, sizeof(int));
                Add(ref to, &carried, sizeof(int));
                Add(ref to, lane.Items, lane.Count * sizeof(KindPulseHit));
            }
        }

        internal static void Load(in KindIndex index, byte* from)
        {
            var kinds = index.KindCount;
            var head = *(Head*)from;
            from += sizeof(Head);
            if (index.Dense != null)
            {
                index.Dense->WalkedLanes = head.Walked;
                index.Dense->WalkSequence = head.Walk;
                index.Dense->DispatchingCarriedPulses = head.Carried != 0;
            }
            if (index.TickFastPulses != null) *index.TickFastPulses = head.Fast;
            if (index.TickOrderVersion != null) *index.TickOrderVersion = head.Order;
            if (index.SampledCount != null) *index.SampledCount = head.Sampled;
            if (index.PrevSampledCount != null) *index.PrevSampledCount = head.SampledBefore;
            UnsafeUtility.MemCpy(index.HeldBufferKinds, from, kinds);
            from += kinds;
            UnsafeUtility.MemCpy(index.SlowCount, from, (long)kinds * sizeof(int));
            from += kinds * sizeof(int);
            UnsafeUtility.MemCpy(index.SpillCount, from, (long)kinds * sizeof(int));
            from += kinds * sizeof(int);
            UnsafeUtility.MemCpy(index.HeldSeen, from, (long)kinds * sizeof(int));
            from += kinds * sizeof(int);
            for (var i = 0; i < kinds * index.ThreadCount; i++) index.PulseLanes[i].Clear();
            for (var kind = 0; kind < kinds; kind++) index.DispatchPulseValues[kind] = index.NativePulseValues[kind];
            for (; head.Lanes != 0; head.Lanes--)
            {
                int lane = ((int*)from)[0], count = ((int*)from)[1], carried = ((int*)from)[2];
                from += 3 * sizeof(int);
                index.PulseLanes[lane].Restore(from, count);
                if (carried != 0) index.DispatchPulseValues[lane / index.ThreadCount] = index.CarriedPulseValues[lane / index.ThreadCount];
                from += (long)count * sizeof(KindPulseHit);
            }
            for (var thread = 0; index.WorkerCache != null && thread < index.ThreadCount; thread++) index.WorkerCache[thread].Flags = 0;
        }
    }

    internal struct RewindPart
    {
        internal Entity Entity;
        internal int Type;
        internal bool Add;
    }

    [BurstCompile]
    internal unsafe struct RewindLifeJob : IJob
    {
        [NativeDisableUnsafePtrRestriction] internal RewindWorld* World;
        internal NativeList<Entity> Lives, Dies, Hides, Shows;
        internal NativeList<RewindPart> Parts;
        internal int From, To;

        public void Execute()
        {
            for (var i = 0; i < World->BlockCount; i++)
            {
                var block = World->Blocks[i];
                if (block == null) continue;
                RewindRows was = RewindBytes.Then(in block->Lived, From, block->Is), alive = RewindBytes.Then(in block->Lived, To, block->Is);
                RewindRows hid = RewindBytes.Then(in block->Hidden, From, block->Off), hidden = RewindBytes.Then(in block->Hidden, To, block->Off);
                Add(ref Dies, block, was.Without(alive));
                Add(ref Lives, block, alive.Without(was));
                Add(ref Hides, block, (hidden.Without(hid) | hidden.Without(was)) & alive);
                Add(ref Shows, block, hid.Without(hidden) & alive & was);
                for (var t = 0; t < block->Tracks; t++)
                {
                    var track = block->Track + t;
                    if (track->Owned.Count == 0 && !World->Looking) continue;
                    RewindRows had = RewindBytes.Then(in track->Owned, From, track->Has), has = RewindBytes.Then(in track->Owned, To, track->Has);
                    if (had == has) continue;
                    Change(block, has.Without(had), track->Type, true);
                    if (!World->Types[track->Type].Grows) Change(block, had.Without(has), track->Type, false);
                }
            }
        }

        static void Add(ref NativeList<Entity> to, RewindBlock* block, RewindRows rows)
        {
            while (rows.Next(out var row)) to.Add(block->Entities[row]);
        }

        void Change(RewindBlock* block, RewindRows rows, int type, bool add)
        {
            while (rows.Next(out var row)) Parts.Add(new RewindPart { Entity = block->Entities[row], Type = type, Add = add });
        }
    }

    [BurstCompile]
    internal unsafe struct RewindLandJob : IJobParallelFor
    {
        [NativeDisableUnsafePtrRestriction] internal RewindWorld* World;
        [NativeDisableContainerSafetyRestriction] internal RewindHandles Handles;
        [ReadOnly] internal EntityStorageInfoLookup Storage;
        internal int From, To;
        internal uint Version;
        internal bool Last;

        public void Execute(int at)
        {
            var block = World->Blocks[at];
            if (block == null || block->Used.None) return;
            if (RewindGroups.Stands(block, in Storage))
            {
                if (Last && block->Alone) return;
                Land(block, block->Chunk, block->Live, null, block->Alone);
                return;
            }
            var chunks = stackalloc ArchetypeChunk[RewindWorld.Room];
            var index = stackalloc int[RewindWorld.Room];
            var groups = new RewindGroups(block, in Storage, chunks, index);
            while (groups.Next()) Land(block, groups.Chunk, groups.Rows, groups.Straight ? null : index, false);
        }

        void Land(RewindBlock* block, ArchetypeChunk chunk, RewindRows rows, int* index, bool alone)
        {
            for (var i = 0; i < block->Tracks; i++)
            {
                var track = block->Track + i;
                ref var type = ref World->Types.ElementAt(track->Type);
                var handle = RewindHandles.At((RewindHandles*)UnsafeUtility.AddressOf(ref Handles), track->Type);
                if (!chunk.Has(ref *handle)) continue;
                if (type.Shape == RewindShape.Event)
                {
                    if (!Last) Clear(chunk.GetUntypedBufferAccessor(ref *handle), rows, index);
                    continue;
                }
                if (type.Switches && (alone || Last))
                {
                    var on = RewindBytes.Then(in track->Switched, To, track->On) & rows;
                    var now = RewindBytes.Spread(chunk.GetEnableableBits(ref *handle), rows, index);
                    var turn = on.Without(now) | now.Without(on);
                    while (turn.Next(out var row)) chunk.SetComponentEnabled(ref *handle, index == null ? row : index[row], on.Has(row));
                }
                if (type.Size == 0 || Last) continue;
                var found = World->Looking && chunk.DidChange(ref *handle, World->Landed) ? rows : RewindBytes.Found(in track->Values, math.min(From, To), rows) | RewindBytes.Then(in track->Owned, To, track->Has).Without(RewindBytes.Then(in track->Owned, From, track->Has)) & rows;
                if (found.None) continue;
                if (type.Shape == RewindShape.Buffer)
                {
                    var into = new RewindChunkBuffers { Into = chunk.GetUntypedBufferAccessor(ref *handle), Index = index };
                    RewindBytes.Buffers(track, To, found, type.Size, ref into);
                    continue;
                }
                RewindBytes.Columns(track, To, found, type.Size, (byte*)NativeArrayUnsafeUtility.GetUnsafePtr(chunk.GetDynamicComponentDataArrayReinterpret<byte>(ref *handle, type.Size)), index);
            }
        }

        static void Clear(UnsafeUntypedBufferAccessor buffers, RewindRows rows, int* index)
        {
            while (rows.Next(out var row))
            {
                var at = index == null ? row : index[row];
                if (buffers.GetBufferLength(at) != 0) buffers.ResizeUninitialized(at, 0);
            }
        }
    }

    [BurstCompile]
    internal unsafe struct RewindCutJob : IJobParallelFor
    {
        [NativeDisableUnsafePtrRestriction] internal RewindWorld* World;
        internal int Tick;

        public void Execute(int at)
        {
            var block = World->Blocks[at];
            if (block == null) return;
            for (var i = 0; i < block->Tracks; i++)
            {
                var track = block->Track + i;
                ref var type = ref World->Types.ElementAt(track->Type);
                var found = RewindBytes.Found(in track->Values, Tick, block->Used);
                if (!found.None && type.Shape == RewindShape.Column) RewindBytes.Columns(track, Tick, found, type.Size, track->Shadow, null);
                else if (!found.None)
                {
                    var into = new RewindShadowBuffers { Track = track };
                    RewindBytes.Buffers(track, Tick, found, type.Size, ref into);
                }
                track->On = RewindBytes.Then(in track->Switched, Tick, track->On);
                var has = RewindBytes.Then(in track->Owned, Tick, track->Has);
                if (has == track->Has) continue;
                track->Has = has;
                block->Straight = false;
            }
            block->Is = RewindBytes.Then(in block->Lived, Tick, block->Is);
            block->Off = RewindBytes.Then(in block->Hidden, Tick, block->Off);
            var rows = block->Used;
            while (rows.Next(out var row)) if (block->Born[row] > Tick) block->Ended[row] = 0;
            World->Cut(block, Tick);
        }
    }
}
#endif
