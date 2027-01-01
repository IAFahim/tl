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
        public DynamicComponentTypeHandle Picked;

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
        static void Copy(byte* to, byte* from, int size)
        {
            if ((size & 3) != 0 || size > 64)
            {
                UnsafeUtility.MemCpy(to, from, size);
                return;
            }
            for (var i = 0; i < size; i += 4) *(uint*)(to + i) = *(uint*)(from + i);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool Same(byte* a, byte* b, long bytes)
        {
            var i = 0L;
            if (X86.Sse2.IsSse2Supported && bytes <= 256)
            {
                for (; i + 16 <= bytes; i += 16)
                    if (X86.Sse2.movemask_epi8(X86.Sse2.cmpeq_epi8(X86.Sse2.loadu_si128(a + i), X86.Sse2.loadu_si128(b + i))) != 0xFFFF) return false;
                for (; i + 4 <= bytes; i += 4)
                    if (*(uint*)(a + i) != *(uint*)(b + i)) return false;
            }
            return i == bytes || UnsafeUtility.MemCmp(a + i, b + i, bytes - i) == 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static ulong Differ(byte* a, byte* b, int count, int shift, int bytes)
        {
            var differs = 0ul;
            var i = 0;
            if (shift == 2)
            {
                if (X86.Sse2.IsSse2Supported)
                    for (; i + 4 <= count; i += 4)
                        differs |= (ulong)(uint)(X86.Sse.movemask_ps(X86.Sse2.cmpeq_epi32(X86.Sse2.loadu_si128(a + i * 4), X86.Sse2.loadu_si128(b + i * 4))) ^ 15) << i;
                for (; i < count; i++) differs |= (*(uint*)(a + i * 4) != *(uint*)(b + i * 4) ? 1ul : 0ul) << i;
            }
            else if (shift == 1) for (; i < count; i++) differs |= *(ushort*)(a + i * 2) != *(ushort*)(b + i * 2) ? 1ul << i : 0ul;
            else if (shift == 0) for (; i < count; i++) differs |= a[i] != b[i] ? 1ul << i : 0ul;
            else for (; i < count; i++) differs |= UnsafeUtility.MemCmp(a + ((long)i << shift), b + ((long)i << shift), math.min(1 << shift, bytes - (i << shift))) != 0 ? 1ul << i : 0ul;
            return differs;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static byte* Pack(byte* to, byte* from, ulong units, int shift, int bytes)
        {
            if (shift == 2)
            {
                for (; units != 0; units &= units - 1, to += 4) *(uint*)to = ((uint*)from)[math.tzcnt(units)];
                return to;
            }
            if (shift == 1)
            {
                for (; units != 0; units &= units - 1, to += 2) *(ushort*)to = ((ushort*)from)[math.tzcnt(units)];
                return to;
            }
            if (shift == 0)
            {
                for (; units != 0; units &= units - 1, to++) *to = from[math.tzcnt(units)];
                return to;
            }
            for (; units != 0; units &= units - 1, to += 1 << shift)
            {
                var at = math.tzcnt(units) << shift;
                UnsafeUtility.MemCpy(to, from + at, math.min(1 << shift, bytes - at));
            }
            return to;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static void Unpack(byte* to, byte* from, ulong units, ulong take, int shift, int bytes)
        {
            if (shift == 2)
            {
                if (take == units) for (; units != 0; units &= units - 1, from += 4) ((uint*)to)[math.tzcnt(units)] = *(uint*)from;
                else
                    for (; take != 0; take &= take - 1)
                    {
                        var unit = math.tzcnt(take);
                        ((uint*)to)[unit] = ((uint*)from)[math.countbits(units & (1ul << unit) - 1ul)];
                    }
                return;
            }
            for (; take != 0; take &= take - 1)
            {
                var unit = math.tzcnt(take);
                var held = math.countbits(units & (1ul << unit) - 1ul);
                if (shift == 1) ((ushort*)to)[unit] = ((ushort*)from)[held];
                else if (shift == 0) to[unit] = from[held];
                else UnsafeUtility.MemCpy(to + (unit << shift), from + (held << shift), math.min(1 << shift, bytes - (unit << shift)));
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static void SetMask(byte* masks, int at, int bytes, ulong mask)
        {
            if (bytes == 1) masks[at] = (byte)mask;
            else if (bytes == 2) ((ushort*)masks)[at] = (ushort)mask;
            else if (bytes >= 4) ((uint*)masks)[at * bytes >> 2] = (uint)mask;
            if (bytes == 8) ((uint*)masks)[at * 2 + 1] = (uint)(mask >> 32);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static ulong MaskAt(byte* masks, int at, int bytes)
            => bytes == 0 ? 1ul : bytes == 1 ? masks[at] : bytes == 2 ? ((ushort*)masks)[at] : bytes == 4 ? ((uint*)masks)[at] : ((uint*)masks)[at * 2] | (ulong)((uint*)masks)[at * 2 + 1] << 32;

        internal static void Record(RewindWorld* world, RewindBlock* block, RewindTrack* track, in RewindUnits units, byte* live, int* index, RewindRows rows, RewindRows fresh, int tick, bool keeps, bool only, ulong* differs)
        {
            var size = units.Size;
            if (index == null && UnsafeUtility.MemCmp(live, track->Shadow, (long)rows.Length * size) == 0) return;
            var changed = default(RewindRows);
            var rest = rows;
            var count = 0;
            while (rest.Next(out var row))
            {
                differs[row] = Differ(live + (long)(index == null ? row : index[row]) * size, track->Shadow + (long)row * size, units.Count, units.Shift, size);
                if (differs[row] == 0) continue;
                changed |= RewindRows.One(row);
                count += math.countbits(differs[row]);
            }
            if (changed.None) return;
            var record = changed.Without(fresh);
            if (keeps && !record.None)
            {
                var whole = only && track->Since > (long)RewindWorld.KeyAfter * rows.Count * size;
                if (whole || record != changed)
                {
                    if (whole) (record, track->Since) = (rows.Without(fresh), 0);
                    count = 0;
                    rest = record;
                    while (rest.Next(out var row))
                    {
                        if (whole) differs[row] = units.All;
                        count += math.countbits(differs[row]);
                    }
                }
                int head = RewindRows.BytesOf(block->Rows), heads = head + units.MasksOf(record.Count);
                var masks = world->Write(block, track, tick, heads + (count << units.Shift));
                record.Save(masks, block->Rows);
                var values = masks + heads;
                masks += head;
                for (var i = 0; record.Next(out var row); i++)
                {
                    SetMask(masks, i, units.MaskBytes, differs[row]);
                    values = Pack(values, track->Shadow + (long)row * size, differs[row], units.Shift, size);
                }
            }
            if (index == null && rows.Count == rows.Length && changed.Count > rows.Length >> 2) UnsafeUtility.MemCpy(track->Shadow, live, (long)rows.Length * size);
            else while (changed.Next(out var row)) Copy(track->Shadow + (long)row * size, live + (long)(index == null ? row : index[row]) * size, size);
        }

        internal static bool Touched(RewindBlock* block, RewindTrack* track, RewindPage* page, int from, int to, RewindRows rows, int* index)
        {
            ref var marks = ref track->Values;
            int first = marks.After(math.min(from, to)), end = marks.After(math.max(from, to));
            if (index == null) return first < end;
            for (; first < end; first++)
                if (!(RewindRows.Load(RewindPage.Find(ref page, marks.At(first)->Place), block->Rows) & rows).None) return true;
            return false;
        }

        static RewindRows Between(in RewindMarks<RewindOldValues> marks, int from, int to, RewindPage* page, int held, RewindRows rows, RewindRows all)
        {
            var at = marks.After(from);
            if (to - at > RewindWorld.Scan) return rows;
            for (; at < to && all != rows; at++) all |= RewindRows.Load(RewindPage.Find(ref page, marks.At(at)->Place), held) & rows;
            return all;
        }

        internal static void Columns(RewindBlock* block, RewindTrack* track, RewindPage* page, in RewindUnits units, int from, int to, RewindRows rows, RewindRows all, byte* into, int* index, ulong* done)
        {
            ref var marks = ref track->Values;
            int at = marks.After(to), end = marks.Count, size = units.Size, head = RewindRows.BytesOf(block->Rows);
            if (from < to) all = Between(in marks, from, at, page, block->Rows, rows, all);
            else if (all.None) end = marks.After(from);
            if (at == end && all.None) return;
            UnsafeUtility.MemClear(done, (long)rows.Length * sizeof(ulong));
            for (var left = rows; at < end && !left.None; at++)
            {
                var masks = RewindPage.Find(ref page, marks.At(at)->Place);
                var held = RewindRows.Load(masks, block->Rows);
                if ((held & left).None) continue;
                masks += head;
                var values = masks + units.MasksOf(held.Count);
                for (var i = 0; held.Next(out var row); i++)
                {
                    var mask = MaskAt(masks, i, units.MaskBytes);
                    var take = left.Has(row) ? mask & ~done[row] : 0ul;
                    if (take != 0)
                    {
                        var shown = into + (long)(index == null ? row : index[row]) * size;
                        if (take == units.All) Copy(shown, values, size);
                        else Unpack(shown, values, mask, take, units.Shift, size);
                        done[row] |= take;
                        if (done[row] == units.All) left = left.Without(RewindRows.One(row));
                    }
                    values += (long)math.countbits(mask) << units.Shift;
                }
            }
            if (into == track->Shadow) return;
            while (all.Next(out var row))
            {
                byte* shown = into + (long)(index == null ? row : index[row]) * size, now = track->Shadow + (long)row * size;
                if (done[row] == 0) Copy(shown, now, size);
                else Unpack(shown, now, ~0ul, units.All & ~done[row], units.Shift, size);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static uint Bits(int from, int to) => from >= 32 || to <= from ? 0u : (to >= 32 ? ~0u : (1u << to) - 1u) & ~0u << from;

        static uint Changed(byte* old, byte* now, int word, int length, int alike, int shift)
        {
            int first = word << 5, same = math.clamp(alike - first, 0, 32);
            var at = (long)first << shift;
            return Bits(same, length - first) | (uint)Differ(old + at, now + at, same, shift, int.MaxValue);
        }

        internal static int Scan(in RewindUnits units, byte* old, int length, byte* now, int count, bool whole, uint* masks, int room, out RewindOld head)
        {
            int shift = units.ItemShift, parts = units.Size >> shift, held = length * parts, alike = math.min(length, count) * parts;
            head = new RewindOld { Length = length };
            if (!whole)
            {
                int first = 0, used = 0, words = 0, kept = 0;
                for (var word = 0; word << 5 < held; word++)
                {
                    var mask = Changed(old, now, word, held, alike, shift);
                    if ((used | (int)mask) == 0) continue;
                    if (used == 0) first = word;
                    if (used < room) masks[used] = mask;
                    used++;
                    if (mask == 0) continue;
                    words = used;
                    kept += math.countbits(mask);
                }
                whole = first >= RewindOld.All || words >= RewindOld.All;
                if (!whole)
                {
                    (head.First, head.Words) = ((ushort)first, (ushort)words);
                    return sizeof(RewindOld) + words * sizeof(uint) + (kept << shift) + 3 & ~3;
                }
            }
            head.Words = RewindOld.All;
            return sizeof(RewindOld) + (held << shift) + 3 & ~3;
        }

        internal static byte* Write(byte* into, in RewindUnits units, byte* old, byte* now, int count, in RewindOld head, uint* masks)
        {
            int shift = units.ItemShift, parts = units.Size >> shift, held = head.Length * parts, alike = math.min(head.Length, count) * parts;
            *(RewindOld*)into = head;
            var values = into + sizeof(RewindOld);
            if (head.Words == RewindOld.All)
            {
                UnsafeUtility.MemCpy(values, old, (long)held << shift);
                values += (long)held << shift;
            }
            else
            {
                var kept = (uint*)values;
                values += (long)head.Words * sizeof(uint);
                for (var i = 0; i < head.Words; i++)
                {
                    var word = head.First + i;
                    kept[i] = masks == null ? Changed(old, now, word, held, alike, shift) : masks[i];
                    values = Pack(values, old + ((long)word << 5 + shift), kept[i], shift, int.MaxValue);
                }
            }
            return into + (values - into + 3 & ~3L);
        }

        [global::Unity.Burst.CompilerServices.SkipLocalsInit]
        internal static void Buffers<T>(RewindBlock* block, RewindTrack* track, RewindPage* page, in RewindUnits units, int from, int to, RewindRows rows, RewindRows all, ref T into) where T : unmanaged, IRewindBuffers
        {
            ref var marks = ref track->Values;
            int at = marks.After(to), end = marks.Count, shift = units.ItemShift, parts = units.Size >> shift, head = RewindRows.BytesOf(block->Rows);
            if (from < to) all = Between(in marks, from, at, page, block->Rows, rows, all);
            else if (all.None) end = marks.After(from);
            if (at == end && all.None) return;
            var missing = stackalloc int[RewindWorld.Room];
            var done = stackalloc uint*[RewindWorld.Room];
            var near = stackalloc uint[RewindOld.Near];
            RewindRows left = rows, untouched = rows, far = default;
            var taken = 0;
            for (; at < end && !left.None; at++)
            {
                var data = RewindPage.Find(ref page, marks.At(at)->Place);
                var held = RewindRows.Load(data, block->Rows);
                if ((held & left).None) continue;
                data += head;
                while (held.Next(out var row))
                {
                    var old = (RewindOld*)data;
                    data += sizeof(RewindOld);
                    var bit = RewindRows.One(row);
                    var wanted = left.Has(row);
                    if (wanted && untouched.Has(row))
                    {
                        untouched = untouched.Without(bit);
                        into.Resize(row, old->Length);
                        missing[row] = old->Length * parts;
                        var parted = missing[row] + 31 >> 5;
                        if (parted <= RewindOld.Near - taken)
                        {
                            done[row] = near + taken;
                            taken += parted;
                        }
                        else
                        {
                            done[row] = (uint*)UnsafeUtility.Malloc((long)parted * sizeof(uint), 4, Allocator.Temp);
                            far |= bit;
                        }
                        UnsafeUtility.MemClear(done[row], (long)parted * sizeof(uint));
                    }
                    var whole = old->Words == RewindOld.All;
                    int first = whole ? 0 : old->First, words = whole ? old->Length * parts + 31 >> 5 : old->Words, length = wanted ? into.Length(row) * parts : 0;
                    var masks = (uint*)data;
                    if (!whole) data += (long)words * sizeof(uint);
                    var start = data;
                    for (var i = 0; i < words; i++)
                    {
                        var mask = whole ? Bits(0, old->Length * parts - (i << 5)) : masks[i];
                        var word = first + i;
                        if (word << 5 < length)
                        {
                            var take = mask & ~done[row][word] & Bits(0, length - (word << 5));
                            if (take != 0)
                            {
                                Unpack(into.At(row) + ((long)word << 5 + shift), data, mask, take, shift, int.MaxValue);
                                done[row][word] |= take;
                                missing[row] -= math.countbits(take);
                            }
                        }
                        data += (long)math.countbits(mask) << shift;
                    }
                    data = start + (data - start + 3 & ~3L);
                    if (wanted && missing[row] == 0) left = left.Without(bit);
                }
            }
            if (into.Shadow) all = default;
            all &= left;
            while (all.Next(out var row))
            {
                var now = track->Shadow + (long)row * track->Room * units.Size;
                if (untouched.Has(row))
                {
                    var length = track->Lengths == null ? 0 : track->Lengths[row];
                    into.Resize(row, length);
                    if (length != 0) UnsafeUtility.MemCpy(into.At(row), now, (long)length * units.Size);
                    continue;
                }
                var held = into.Length(row) * parts;
                for (var word = 0; word << 5 < held; word++)
                {
                    var place = (long)word << 5 + shift;
                    Unpack(into.At(row) + place, now + place, ~0ul, Bits(0, held - (word << 5)) & ~done[row][word], shift, int.MaxValue);
                }
            }
            while (far.Next(out var row)) UnsafeUtility.Free(done[row], Allocator.Temp);
        }

        internal static RewindRows Spread(v128 bits, RewindRows rows, int* index)
        {
            var chunk = new RewindRows(bits.ULong0, bits.ULong1);
            if (index == null) return chunk & rows;
            var on = default(RewindRows);
            while (rows.Next(out var row)) if (chunk.Has(index[row])) on |= RewindRows.One(row);
            return on;
        }

        internal static RewindRows Then(in RewindMarks<RewindOldRows> marks, int tick, RewindRows now)
        {
            var at = marks.After(tick);
            return at < marks.Count ? marks.At(at)->Rows : now;
        }
    }

    internal struct RewindOld
    {
        internal const ushort All = ushort.MaxValue;
        internal const int Near = 256;

        internal int Length;
        internal ushort First, Words;
    }

    internal unsafe interface IRewindBuffers
    {
        bool Shadow { get; }
        int Length(int row);
        void Resize(int row, int length);
        byte* At(int row);
    }

    internal unsafe struct RewindChunkBuffers : IRewindBuffers
    {
        internal UnsafeUntypedBufferAccessor Into;
        internal int* Index;

        public readonly bool Shadow => false;

        public int Length(int row) => Into.GetBufferLength(Index == null ? row : Index[row]);

        public void Resize(int row, int length) => Into.ResizeUninitialized(Index == null ? row : Index[row], length);

        public byte* At(int row) => (byte*)Into.GetUnsafePtr(Index == null ? row : Index[row]);
    }

    internal unsafe struct RewindShadowBuffers : IRewindBuffers
    {
        [NativeDisableUnsafePtrRestriction] internal RewindTrack* Track;
        internal int Size;

        public readonly bool Shadow => true;

        public int Length(int row) => Track->Lengths[row];

        public void Resize(int row, int length) => Track->Lengths[row] = length;

        public byte* At(int row) => Track->Shadow + (long)row * Track->Room * Size;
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

        [global::Unity.Burst.CompilerServices.SkipLocalsInit]
        public void Execute(int at)
        {
            var block = World->Blocks[at];
            if (block == null || block->Used.None) return;
            World->Age(block);
            var differs = stackalloc ulong[RewindWorld.Room];
            if (RewindGroups.Stands(block, in Storage))
            {
                Record(block, block->Chunk, block->Live, null, true, differs);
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
                Record(block, groups.Chunk, groups.Rows, groups.Straight ? null : index, single == groups.Live, differs, true);
            }
            groups.Keep(block, Version);
            block->Live = groups.Live;
            off = block->Off.Without(alive) | off & alive;
            if (Keeps)
            {
                if (alive != block->Is) block->Lived.Add(World, new RewindOldRows { Tick = Tick, Rows = block->Is });
                if (off != block->Off) block->Hidden.Add(World, new RewindOldRows { Tick = Tick, Rows = block->Off });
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

        void Record(RewindBlock* block, ArchetypeChunk chunk, RewindRows rows, int* index, bool only, ulong* differs, bool always = false)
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
                        if (Keeps) track->Owned.Add(World, new RewindOldRows { Tick = Tick, Rows = track->Has });
                        track->Has = owned;
                    }
                    if (!has)
                    {
                        if (type.Shape == RewindShape.Buffer && track->Lengths != null) Lose(block, track, rows, fresh, in type.Units);
                        continue;
                    }
                }
                else if ((track->Has & rows).None || !chunk.DidChange(ref *handle, block->Seen)) continue;
                if (type.Switches)
                {
                    var on = track->On.Without(rows) | RewindBytes.Spread(chunk.GetEnableableBits(ref *handle), rows, index);
                    if (on != track->On)
                    {
                        if (Keeps) track->Switched.Add(World, new RewindOldRows { Tick = Tick, Rows = track->On });
                        track->On = on;
                    }
                }
                if (type.Size == 0) continue;
                if (type.Shape == RewindShape.Buffer)
                {
                    var buffers = chunk.GetUntypedBufferAccessor(ref *handle);
                    Buffers(block, track, ref buffers, rows, fresh, index, in type.Units, only);
                    continue;
                }
                var live = (byte*)NativeArrayUnsafeUtility.GetUnsafeReadOnlyPtr(chunk.GetDynamicComponentDataArrayReinterpret<byte>(ref *handle, type.Size));
                RewindBytes.Record(World, block, track, in type.Units, live, index, rows, fresh, Tick, Keeps, only, differs);
            }
        }

        void Lose(RewindBlock* block, RewindTrack* track, RewindRows rows, RewindRows fresh, in RewindUnits units)
        {
            var changed = default(RewindRows);
            while (rows.Next(out var row)) if (track->Lengths[row] != 0) changed |= RewindRows.One(row);
            if (changed.None) return;
            var nothing = default(UnsafeUntypedBufferAccessor);
            Old(block, track, changed.Without(fresh), in units, ref nothing, null, true);
            while (changed.Next(out var row)) track->Lengths[row] = 0;
        }

        [global::Unity.Burst.CompilerServices.SkipLocalsInit]
        void Old(RewindBlock* block, RewindTrack* track, RewindRows record, in RewindUnits units, ref UnsafeUntypedBufferAccessor live, int* index, bool whole)
        {
            if (!Keeps || record.None) return;
            var heads = stackalloc RewindOld[RewindWorld.Room];
            var near = stackalloc uint[RewindOld.Near];
            int head = RewindRows.BytesOf(block->Rows), bytes = head, taken = 0;
            var into = (byte*)null;
            for (var pass = 0; pass < 2; pass++)
            {
                var rows = record;
                while (rows.Next(out var row))
                {
                    var at = index == null ? row : index[row];
                    var count = whole ? 0 : live.GetBufferLength(at);
                    byte* old = track->Shadow + (long)row * track->Room * units.Size, now = count == 0 ? null : (byte*)live.GetUnsafeReadOnlyPtr(at);
                    if (pass == 0) bytes += RewindBytes.Scan(in units, old, track->Lengths == null ? 0 : track->Lengths[row], now, count, whole, near + taken, RewindOld.Near - taken, out heads[row]);
                    var masks = heads[row].Words <= RewindOld.Near - taken ? near + taken : null;
                    if (masks != null) taken += heads[row].Words;
                    if (pass != 0) into = RewindBytes.Write(into, in units, old, now, count, in heads[row], masks);
                }
                if (pass != 0) return;
                taken = 0;
                into = World->Write(block, track, Tick, bytes);
                record.Save(into, block->Rows);
                into += head;
            }
        }

        void Buffers(RewindBlock* block, RewindTrack* track, ref UnsafeUntypedBufferAccessor live, RewindRows rows, RewindRows fresh, int* index, in RewindUnits units, bool only)
        {
            var changed = default(RewindRows);
            var size = units.Size;
            int most = 0, held = 0;
            var rest = rows;
            while (rest.Next(out var row))
            {
                var at = index == null ? row : index[row];
                var length = live.GetBufferLength(at);
                var old = track->Lengths == null ? 0 : track->Lengths[row];
                held += old;
                if (length == old && (length == 0 || RewindBytes.Same((byte*)live.GetUnsafeReadOnlyPtr(at), track->Shadow + (long)row * track->Room * size, (long)length * size))) continue;
                changed |= RewindRows.One(row);
                most = math.max(most, length);
            }
            if (changed.None) return;
            var record = changed.Without(fresh);
            var whole = only && !record.None && track->Since > RewindWorld.KeyAfter * ((long)held * size + rows.Count * sizeof(RewindOld));
            if (whole) (record, track->Since) = (rows.Without(fresh), 0);
            Old(block, track, record, in units, ref live, index, whole);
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
                if (length != 0) UnsafeUtility.MemCpy(track->Shadow + (long)row * track->Room * size, live.GetUnsafeReadOnlyPtr(at), (long)length * size);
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

        [global::Unity.Burst.CompilerServices.SkipLocalsInit]
        public void Execute(int at)
        {
            var block = World->Blocks[at];
            if (block == null || block->Used.None) return;
            var done = stackalloc ulong[RewindWorld.Room];
            if (RewindGroups.Stands(block, in Storage))
            {
                if (Last && block->Alone) return;
                Land(block, block->Chunk, block->Live, null, block->Alone, done);
                return;
            }
            var chunks = stackalloc ArchetypeChunk[RewindWorld.Room];
            var index = stackalloc int[RewindWorld.Room];
            var groups = new RewindGroups(block, in Storage, chunks, index);
            while (groups.Next()) Land(block, groups.Chunk, groups.Rows, groups.Straight ? null : index, false, done);
        }

        void Land(RewindBlock* block, ArchetypeChunk chunk, RewindRows rows, int* index, bool alone, ulong* done)
        {
            var page = block->PageAfter(math.min(From, To));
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
                var all = World->Looking && chunk.DidChange(ref *handle, World->Landed) ? rows : RewindBytes.Then(in track->Owned, To, track->Has).Without(RewindBytes.Then(in track->Owned, From, track->Has)) & rows;
                if (all.None && !RewindBytes.Touched(block, track, page, From, To, rows, index)) continue;
                if (type.Shape == RewindShape.Buffer)
                {
                    var into = new RewindChunkBuffers { Into = chunk.GetUntypedBufferAccessor(ref *handle), Index = index };
                    RewindBytes.Buffers(block, track, page, in type.Units, From, To, rows, all, ref into);
                    continue;
                }
                RewindBytes.Columns(block, track, page, in type.Units, From, To, rows, all, (byte*)NativeArrayUnsafeUtility.GetUnsafePtr(chunk.GetDynamicComponentDataArrayReinterpret<byte>(ref *handle, type.Size)), index, done);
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

        [global::Unity.Burst.CompilerServices.SkipLocalsInit]
        public void Execute(int at)
        {
            var block = World->Blocks[at];
            if (block == null) return;
            var done = stackalloc ulong[RewindWorld.Room];
            var page = block->PageAfter(Tick);
            for (var i = 0; i < block->Tracks; i++)
            {
                var track = block->Track + i;
                ref var type = ref World->Types.ElementAt(track->Type);
                if (type.Shape == RewindShape.Column) RewindBytes.Columns(block, track, page, in type.Units, World->Latest, Tick, block->Used, default, track->Shadow, null, done);
                else
                {
                    var into = new RewindShadowBuffers { Track = track, Size = type.Size };
                    RewindBytes.Buffers(block, track, page, in type.Units, World->Latest, Tick, block->Used, default, ref into);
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
