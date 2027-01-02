using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace Unity.Entities
{
    [StructLayout(LayoutKind.Sequential, Size = 16)]
    public unsafe struct BufferHeader
    {
        public const int MinimumCapacity = 8;
        public byte* Pointer;
        public int Length;
        public int Capacity;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static byte* Data(BufferHeader* header) => header->Pointer != null ? header->Pointer : (byte*)(header + 1);

        public static void Initialize(BufferHeader* header, int capacity)
        {
            header->Pointer = null;
            header->Length = 0;
            header->Capacity = capacity;
        }

        public static void EnsureCapacity(BufferHeader* header, int count, int size, int align, int inline, bool keep = true)
        {
            if (count <= header->Capacity) return;
            SetCapacity(header, Math.Max(MinimumCapacity, Math.Max(2 * header->Capacity, count)), size, align, inline, keep);
        }

        public static void SetCapacity(BufferHeader* header, int count, int size, int align, int inline, bool keep = true)
        {
            if (count == header->Capacity) return;
            var before = Data(header);
            var after = count <= inline ? (byte*)(header + 1) : (byte*)StandIn.Heap.Alloc((long)count * size, align, (int)Allocator.Persistent);
            if (before != after)
            {
                if (keep) Buffer.MemoryCopy(before, after, (long)count * size, (long)Math.Min(header->Capacity, count) * size);
                if (header->Pointer != null) StandIn.Heap.Release(header->Pointer, (int)Allocator.Persistent);
            }
            header->Pointer = count <= inline ? null : after;
            header->Capacity = Math.Max(count, inline);
        }

        public static void Destroy(BufferHeader* header)
        {
            if (header->Pointer != null) StandIn.Heap.Release(header->Pointer, (int)Allocator.Persistent);
            header->Pointer = null;
        }
    }

    internal unsafe struct ArchetypeData
    {
        public int Id;
        public int StoreId;
        public int TypesCount;
        public int FirstShared;
        public int FirstChunk;
        public int Capacity;
        public int ChunkBytes;
        public int* Types;
        public int* Offsets;
        public int* Sizes;
        public int* Inline;
        public int* ChunkOffsets;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly int IndexOf(int type)
        {
            var types = Types;
            var low = 0;
            var high = TypesCount - 1;
            while (low <= high)
            {
                var mid = (low + high) >> 1;
                var at = types[mid];
                if (at == type) return mid;
                if (at < type) low = mid + 1;
                else high = mid - 1;
            }
            return -1;
        }
    }

    internal unsafe struct Chunk
    {
        public ArchetypeData* Arch;
        public byte* Buffer;
        public uint* Versions;
        public ulong* Enabled;
        public byte* Components;
        public int* Shared;
        public int Count;
        public int ListIndex;
        public int FreeIndex;
        public int StoreId;
        public ulong Sequence;
        public int Pooled;

        public readonly Entity* Entities => (Entity*)Buffer;
        public readonly uint OrderVersion => Versions[0];
    }

    internal static unsafe class ChunkPool
    {
        public const int ChunkSize = 16 * 1024;
        public const int HeaderSize = 64;
        public const int BufferSize = ChunkSize - HeaderSize;
        static readonly Stack<IntPtr> Free = new Stack<IntPtr>();
        static readonly object Gate = new object();
        static ulong sequence;

        public static Chunk* Take()
        {
            Chunk* chunk;
            lock (Gate)
            {
                if (Free.Count > 0) chunk = (Chunk*)Free.Pop();
                else
                {
                    chunk = (Chunk*)NativeMemory.AlignedAlloc((nuint)sizeof(Chunk), 64);
                    *chunk = default;
                    chunk->Buffer = (byte*)NativeMemory.AlignedAlloc(BufferSize + 64, 64);
                }
                sequence++;
                var buffer = chunk->Buffer;
                *chunk = default;
                chunk->Buffer = buffer;
                chunk->Sequence = sequence;
            }
            chunk->FreeIndex = -1;
            new Span<byte>(chunk->Buffer, BufferSize).Fill(0xCC);
            return chunk;
        }

        public static void Return(Chunk* chunk)
        {
            StandIn.Heap.Release(chunk->Versions, 4);
            new Span<byte>(chunk->Buffer, BufferSize).Fill(0xDD);
            chunk->Pooled = 1;
            chunk->Count = 0;
            chunk->Arch = null;
            lock (Gate) Free.Push((IntPtr)chunk);
        }
    }

    internal sealed unsafe class Archetype
    {
        public ArchetypeData* Data;
        public readonly List<IntPtr> Chunks = new List<IntPtr>();
        public readonly List<IntPtr> WithRoom = new List<IntPtr>();
        public int EntityCount;
        public readonly Dictionary<int, Archetype> Added = new Dictionary<int, Archetype>();
        public readonly Dictionary<int, Archetype> Removed = new Dictionary<int, Archetype>();
        public bool HasCleanup;
        public int ComponentsCount;

        public Chunk* At(int index) => (Chunk*)Chunks[index];
        public int SharedCount => Data->FirstChunk - Data->FirstShared;

        public void AddRoom(Chunk* chunk)
        {
            if (chunk->FreeIndex >= 0) return;
            chunk->FreeIndex = WithRoom.Count;
            WithRoom.Add((IntPtr)chunk);
        }

        public void RemoveRoom(Chunk* chunk)
        {
            var at = chunk->FreeIndex;
            if (at < 0) return;
            var last = WithRoom.Count - 1;
            WithRoom[at] = WithRoom[last];
            ((Chunk*)WithRoom[at])->FreeIndex = at;
            WithRoom.RemoveAt(last);
            chunk->FreeIndex = -1;
        }

        public void RemoveChunk(Chunk* chunk)
        {
            RemoveRoom(chunk);
            var at = chunk->ListIndex;
            var last = Chunks.Count - 1;
            Chunks[at] = Chunks[last];
            At(at)->ListIndex = at;
            Chunks.RemoveAt(last);
        }
    }

    sealed class TypesKey : IEqualityComparer<int[]>
    {
        public bool Equals(int[] a, int[] b) => a.AsSpan().SequenceEqual(b);
        public int GetHashCode(int[] a) { var hash = 17; foreach (var x in a) hash = hash * 31 + x; return hash; }
    }

    sealed class SharedValues
    {
        public readonly List<object> Values = new List<object> { null };
        readonly Dictionary<object, int> _known = new Dictionary<object, int>();
        public int IndexOf<T>(T value) where T : struct
        {
            if (EqualityComparer<T>.Default.Equals(value, default)) return 0;
            if (_known.TryGetValue(value, out var at)) return at;
            Values.Add(value);
            _known[value] = Values.Count - 1;
            return Values.Count - 1;
        }
    }

    internal static class Stores
    {
        public static EntityStore[] All = new EntityStore[16];
        static int count = 1;
        static readonly object Gate = new object();
        public static int Add(EntityStore store)
        {
            lock (Gate)
            {
                if (count == All.Length) Array.Resize(ref All, count * 2);
                All[count] = store;
                return count++;
            }
        }
    }

    internal sealed unsafe class EntityStore
    {
        public const uint FirstVersion = 2;
        public readonly int Id;
        public World World;
        public uint GlobalSystemVersion = FirstVersion;
        public readonly int* Structure;
        public readonly List<Archetype> Archetypes = new List<Archetype>();
        readonly Dictionary<int[], Archetype> _byTypes = new Dictionary<int[], Archetype>(new TypesKey());
        int[] _typeOrder = new int[256];
        public int[] Versions = new int[1024];
        public Chunk** Chunks;
        public int[] Rows = new int[1024];
        int _capacity = 1024;
        int _next = 1;
        readonly Stack<int> _free = new Stack<int>();
        HashSet<Entity> _cleanupResidues;
        public readonly List<QueryData> Queries = new List<QueryData>();
        readonly Dictionary<int, SharedValues> _shared = new Dictionary<int, SharedValues>();
        public int EntityCount;
        public bool Disposed;
        static readonly int EntityType = TypeManager.GetTypeIndex<Entity>().Value;

        public EntityStore()
        {
            Id = Stores.Add(this);
            Structure = (int*)NativeMemory.AllocZeroed(4);
            Chunks = (Chunk**)NativeMemory.AllocZeroed((nuint)(_capacity * sizeof(Chunk*)));
        }

        public void NextVersion()
        {
            GlobalSystemVersion++;
            if (GlobalSystemVersion == 0) GlobalSystemVersion = 1;
        }

        public StandIn.Safety Safe(bool readOnly) => new StandIn.Safety { Version = Structure, Value = *Structure, ReadOnly = readOnly };

        public void BeforeStructuralChange()
        {
            if (Disposed) throw new ObjectDisposedException("EntityManager", "The World of this EntityManager has been disposed");
            if (SystemState.InJob) throw new InvalidOperationException("Structural changes are not allowed inside a job");
            (*Structure)++;
        }

        public Archetype ArchetypeOf(int[] types, int count)
        {
            var key = new int[count];
            Array.Copy(types, key, count);
            Array.Sort(key);
            var unique = 0;
            for (var i = 0; i < count; i++)
                if (i == 0 || key[i] != key[i - 1]) key[unique++] = key[i];
            if (unique != count) Array.Resize(ref key, unique);
            if (_byTypes.TryGetValue(key, out var known)) return known;
            return Create(key);
        }

        Archetype Create(int[] types)
        {
            if (types.Length == 0 || types[0] != EntityType) throw new InvalidOperationException("An archetype has to start with Entity");
            var n = types.Length;
            var data = (ArchetypeData*)NativeMemory.AllocZeroed((nuint)sizeof(ArchetypeData));
            data->Id = Archetypes.Count;
            data->StoreId = Id;
            data->TypesCount = n;
            data->Types = (int*)NativeMemory.AllocZeroed((nuint)n * 4);
            data->Offsets = (int*)NativeMemory.AllocZeroed((nuint)n * 4);
            data->Sizes = (int*)NativeMemory.AllocZeroed((nuint)n * 4);
            data->Inline = (int*)NativeMemory.AllocZeroed((nuint)n * 4);
            data->ChunkOffsets = (int*)NativeMemory.AllocZeroed((nuint)n * 4);
            data->FirstShared = n;
            data->FirstChunk = n;
            var archetype = new Archetype { Data = data };
            var total = 0;
            var most = TypeManager.MaximumChunkCapacity;
            for (var i = 0; i < n; i++)
            {
                TypeIndex type = types[i];
                data->Types[i] = type;
                ref readonly var info = ref TypeManager.GetTypeInfo(type);
                archetype.HasCleanup |= type.IsCleanupComponent;
                if (type.IsChunkComponent)
                {
                    if (data->FirstChunk == n) data->FirstChunk = i;
                    if (data->FirstShared == n) data->FirstShared = i;
                    data->ChunkOffsets[i] = data->ChunkBytes;
                    data->ChunkBytes += Align(Math.Max(1, info.SizeInChunk), 16);
                    continue;
                }
                if (type.IsSharedComponentType)
                {
                    if (data->FirstShared == n) data->FirstShared = i;
                    continue;
                }
                data->Sizes[i] = info.SizeInChunk;
                data->Inline[i] = info.BufferCapacity;
                total += info.SizeInChunk;
                most = Math.Min(most, info.MaximumChunkCapacity);
            }
            var capacity = Math.Min(most, ChunkPool.BufferSize / total);
            while (capacity > 0 && Space(data, capacity) > ChunkPool.BufferSize) capacity--;
            if (capacity <= 0) throw new ArgumentException("Archetype too large to fit in a chunk: " + total + " bytes per entity");
            data->Capacity = capacity;
            var at = 0;
            for (var i = 0; i < n; i++)
            {
                data->Offsets[i] = at;
                at += Align(data->Sizes[i] * capacity, 64);
            }
            Archetypes.Add(archetype);
            _byTypes[types] = archetype;
            foreach (var query in Queries) query?.Consider(archetype);
            return archetype;
        }

        static int Align(int value, int to) => (value + to - 1) & ~(to - 1);
        static int Space(ArchetypeData* data, int capacity)
        {
            var bytes = 0;
            for (var i = 0; i < data->TypesCount; i++) bytes += Align(data->Sizes[i] * capacity, 64);
            return bytes;
        }

        public Archetype Of(ArchetypeData* data) => Archetypes[data->Id];

        public Archetype With(Archetype from, TypeIndex type)
        {
            if (from.Added.TryGetValue(type, out var known)) return known;
            var types = new int[from.Data->TypesCount + 1];
            for (var i = 0; i < from.Data->TypesCount; i++) types[i] = from.Data->Types[i];
            types[from.Data->TypesCount] = type;
            return from.Added[type] = from.Data->IndexOf(type) >= 0 ? from : ArchetypeOf(types, types.Length);
        }

        public Archetype Without(Archetype from, TypeIndex type)
        {
            if (from.Removed.TryGetValue(type, out var known)) return known;
            var types = new int[from.Data->TypesCount];
            var n = 0;
            for (var i = 0; i < from.Data->TypesCount; i++)
                if (from.Data->Types[i] != type) types[n++] = from.Data->Types[i];
            return from.Removed[type] = n == from.Data->TypesCount ? from : ArchetypeOf(types, n);
        }

        public void BumpTypeOrder(ArchetypeData* data)
        {
            for (var i = 0; i < data->TypesCount; i++)
            {
                var at = data->Types[i] & TypeIndex.IndexMask;
                if (at >= _typeOrder.Length) Array.Resize(ref _typeOrder, Math.Max(at + 1, _typeOrder.Length * 2));
                _typeOrder[at]++;
            }
        }

        public int TypeOrder(TypeIndex type) => type.Index < _typeOrder.Length ? _typeOrder[type.Index] : 0;

        public SharedValues SharedOf(TypeIndex type)
        {
            if (!_shared.TryGetValue(type.Index, out var values)) _shared[type.Index] = values = new SharedValues();
            return values;
        }

        public Chunk* NewChunk(Archetype archetype, int* shared)
        {
            var chunk = ChunkPool.Take();
            Attach(archetype, chunk, shared, GlobalSystemVersion);
            archetype.AddRoom(chunk);
            return chunk;
        }

        void Attach(Archetype archetype, Chunk* chunk, int* shared, uint version)
        {
            var data = archetype.Data;
            var n = data->TypesCount;
            var enabledAt = Align(n * 4, 16);
            var sharedAt = enabledAt + n * 16;
            var componentsAt = Align(sharedAt + archetype.SharedCount * 4, 16);
            var block = (byte*)StandIn.Heap.Alloc(componentsAt + data->ChunkBytes, 16, 4);
            UnsafeUtility.MemClear(block, componentsAt + data->ChunkBytes);
            chunk->Versions = (uint*)block;
            chunk->Enabled = (ulong*)(block + enabledAt);
            chunk->Shared = (int*)(block + sharedAt);
            chunk->Components = block + componentsAt;
            for (var i = 0; i < n; i++) chunk->Versions[i] = version;
            for (var i = 0; i < archetype.SharedCount; i++) chunk->Shared[i] = shared == null ? 0 : shared[i];
            chunk->Arch = data;
            chunk->StoreId = Id;
            chunk->ListIndex = archetype.Chunks.Count;
            archetype.Chunks.Add((IntPtr)chunk);
        }

        Chunk* Room(Archetype archetype, int* shared)
        {
            if (archetype.SharedCount == 0)
            {
                if (archetype.WithRoom.Count != 0) return (Chunk*)archetype.WithRoom[0];
            }
            else
                for (var i = 0; i < archetype.WithRoom.Count; i++)
                {
                    var chunk = (Chunk*)archetype.WithRoom[i];
                    var same = true;
                    for (var s = 0; s < archetype.SharedCount && same; s++) same = chunk->Shared[s] == (shared == null ? 0 : shared[s]);
                    if (same) return chunk;
                }
            return NewChunk(archetype, shared);
        }

        int Reserve(Archetype archetype, Chunk* chunk, int count)
        {
            var at = chunk->Count;
            chunk->Count += count;
            archetype.EntityCount += count;
            if (chunk->Count == archetype.Data->Capacity) archetype.RemoveRoom(chunk);
            return at;
        }

        Entity NewEntity()
        {
            int index;
            if (_free.Count > 0) index = _free.Pop();
            else
            {
                index = _next++;
                if (index >= _capacity)
                {
                    var before = _capacity;
                    _capacity *= 2;
                    Array.Resize(ref Versions, _capacity);
                    Array.Resize(ref Rows, _capacity);
                    Chunks = (Chunk**)NativeMemory.Realloc(Chunks, (nuint)(_capacity * sizeof(Chunk*)));
                    new Span<byte>(Chunks + before, before * sizeof(Chunk*)).Clear();
                }
                Versions[index] = 1;
            }
            EntityCount++;
            return new Entity { Index = index, Version = Versions[index] };
        }

        public bool HasCleanupResidues => _cleanupResidues != null && _cleanupResidues.Count != 0;

        public bool IsCleanupResidue(Entity entity) => _cleanupResidues?.Contains(entity) == true;

        public void MarkCleanupResidue(Entity entity, bool markOrder = false)
        {
            if (!(_cleanupResidues ??= new HashSet<Entity>()).Add(entity) || !markOrder) return;
            var chunk = ChunkOf(entity);
            chunk->Versions[0] = GlobalSystemVersion;
            BumpTypeOrder(chunk->Arch);
        }

        bool Forget(Entity entity)
        {
            var residue = _cleanupResidues != null && _cleanupResidues.Count != 0 && _cleanupResidues.Remove(entity);
            Versions[entity.Index]++;
            Chunks[entity.Index] = null;
            _free.Push(entity.Index);
            EntityCount--;
            return residue;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Exists(Entity entity) => (uint)entity.Index < (uint)_capacity && Versions[entity.Index] == entity.Version && Chunks[entity.Index] != null;

        public Chunk* ChunkOf(Entity entity)
        {
            if (Disposed) throw new ObjectDisposedException("EntityManager", "The World of this EntityManager has been disposed");
            if (!Exists(entity)) throw new ArgumentException("All entities passed to EntityManager must exist. " + entity + " does not exist or was destroyed.");
            return Chunks[entity.Index];
        }

        void Fresh(ArchetypeData* data, Chunk* chunk, int type, int at, int count)
        {
            var size = data->Sizes[type];
            var bytes = chunk->Buffer + data->Offsets[type] + (long)at * size;
            if (((TypeIndex)data->Types[type]).IsBuffer)
                for (var i = 0; i < count; i++) BufferHeader.Initialize((BufferHeader*)(bytes + (long)i * size), data->Inline[type]);
            else if (size != 0) UnsafeUtility.MemClear(bytes, (long)count * size);
            if (((TypeIndex)data->Types[type]).IsEnableable) SetBits(chunk->Enabled + type * 2, at, count, true);
        }

        static void SetBits(ulong* bits, int at, int count, bool value)
        {
            for (var i = at; i < at + count; i++)
                if (value) bits[i >> 6] |= 1ul << (i & 63);
                else bits[i >> 6] &= ~(1ul << (i & 63));
        }

        public Entity CreateEntity(Archetype archetype, int* shared = null)
        {
            Entity entity;
            Create(archetype, 1, &entity, shared);
            return entity;
        }

        public void Create(Archetype archetype, int count, Entity* output, int* shared = null)
        {
            while (count > 0)
            {
                var chunk = Room(archetype, shared);
                var take = Math.Min(count, archetype.Data->Capacity - chunk->Count);
                var at = Reserve(archetype, chunk, take);
                for (var i = 0; i < take; i++)
                {
                    var entity = NewEntity();
                    chunk->Entities[at + i] = entity;
                    Chunks[entity.Index] = chunk;
                    Rows[entity.Index] = at + i;
                    if (output != null) output[i] = entity;
                }
                for (var t = 1; t < archetype.Data->FirstShared; t++) Fresh(archetype.Data, chunk, t, at, take);
                TouchAll(chunk);
                BumpTypeOrder(archetype.Data);
                count -= take;
                output = output == null ? null : output + take;
            }
        }

        void TouchAll(Chunk* chunk)
        {
            for (var i = 0; i < chunk->Arch->TypesCount; i++)
                if (!((TypeIndex)chunk->Arch->Types[i]).IsChunkComponent) chunk->Versions[i] = GlobalSystemVersion;
        }

        public void Destroy(Entity entity)
        {
            var chunk = ChunkOf(entity);
            var archetype = Of(chunk->Arch);
            var at = Rows[entity.Index];
            for (var t = 1; t < archetype.Data->FirstShared; t++)
                if (((TypeIndex)archetype.Data->Types[t]).IsBuffer)
                    BufferHeader.Destroy((BufferHeader*)(chunk->Buffer + archetype.Data->Offsets[t] + (long)at * archetype.Data->Sizes[t]));
            Forget(entity);
            BumpTypeOrder(archetype.Data);
            Remove(chunk, at, 1);
        }

        void Remove(Chunk* chunk, int at, int count)
        {
            var data = chunk->Arch;
            var archetype = Of(data);
            var tail = chunk->Count - (at + count);
            var fill = Math.Min(count, tail);
            var from = chunk->Count - fill;
            if (fill > 0)
            {
                for (var t = 0; t < data->FirstShared; t++)
                {
                    var size = data->Sizes[t];
                    var bytes = chunk->Buffer + data->Offsets[t];
                    if (size != 0) Buffer.MemoryCopy(bytes + (long)from * size, bytes + (long)at * size, (long)fill * size, (long)fill * size);
                    var bits = chunk->Enabled + t * 2;
                    for (var i = 0; i < fill; i++) SetBits(bits, at + i, 1, (bits[(from + i) >> 6] >> ((from + i) & 63) & 1) != 0);
                }
                for (var i = 0; i < fill; i++) Rows[chunk->Entities[at + i].Index] = at + i;
            }
            for (var t = 0; t < data->FirstShared; t++)
            {
                SetBits(chunk->Enabled + t * 2, chunk->Count - count, count, false);
                var size = data->Sizes[t];
                if (size != 0) new Span<byte>(chunk->Buffer + data->Offsets[t] + (long)(chunk->Count - count) * size, count * size).Fill(0xDD);
            }
            chunk->Count -= count;
            archetype.EntityCount -= count;
            if (chunk->Count == 0)
            {
                archetype.RemoveChunk(chunk);
                ChunkPool.Return(chunk);
                return;
            }
            chunk->Versions[0] = GlobalSystemVersion;
            archetype.AddRoom(chunk);
        }

        static uint Newer(uint a, uint b, uint global) => global - a < global - b ? a : b;

        void Move(Chunk* from, int at, int count, Archetype archetype, int* shared)
        {
            while (count > 0)
            {
                var to = Room(archetype, shared);
                var had = to->Count != 0;
                var take = Math.Min(count, archetype.Data->Capacity - to->Count);
                var source = at + count - take;
                var row = Reserve(archetype, to, take);
                Convert(from, source, to, row, take, had);
                Remove(from, source, take);
                count -= take;
            }
        }

        void Convert(Chunk* from, int source, Chunk* to, int row, int count, bool had)
        {
            var a = from->Arch;
            var b = to->Arch;
            var i = 0;
            for (var j = 0; j < b->TypesCount; j++)
            {
                TypeIndex type = b->Types[j];
                if (type.IsChunkComponent) continue;
                for (; i < a->TypesCount && a->Types[i] < type.Value; i++) Leave(from, i, source, count);
                var match = i < a->TypesCount && a->Types[i] == type.Value;
                if (!match)
                {
                    if (j < b->FirstShared) Fresh(b, to, j, row, count);
                    to->Versions[j] = GlobalSystemVersion;
                    continue;
                }
                if (j < b->FirstShared)
                {
                    var size = b->Sizes[j];
                    if (size != 0) Buffer.MemoryCopy(from->Buffer + a->Offsets[i] + (long)source * size, to->Buffer + b->Offsets[j] + (long)row * size, (long)count * size, (long)count * size);
                    if (type.IsEnableable)
                        for (var k = 0; k < count; k++)
                            SetBits(to->Enabled + j * 2, row + k, 1, (from->Enabled[i * 2 + ((source + k) >> 6)] >> ((source + k) & 63) & 1) != 0);
                }
                to->Versions[j] = had ? Newer(from->Versions[i], to->Versions[j], GlobalSystemVersion) : from->Versions[i];
                i++;
            }
            for (; i < a->TypesCount; i++) Leave(from, i, source, count);
            for (var k = 0; k < count; k++)
            {
                var entity = to->Entities[row + k];
                Chunks[entity.Index] = to;
                Rows[entity.Index] = row + k;
            }
            to->Versions[0] = GlobalSystemVersion;
            BumpTypeOrder(b);
            BumpTypeOrder(a);
        }

        void Leave(Chunk* chunk, int type, int at, int count)
        {
            if (!((TypeIndex)chunk->Arch->Types[type]).IsBuffer || type >= chunk->Arch->FirstShared) return;
            var size = chunk->Arch->Sizes[type];
            for (var i = 0; i < count; i++) BufferHeader.Destroy((BufferHeader*)(chunk->Buffer + chunk->Arch->Offsets[type] + (long)(at + i) * size));
        }

        public static bool SameLayout(ArchetypeData* a, ArchetypeData* b)
        {
            if (a->Capacity != b->Capacity) return false;
            int i = 0, j = 0;
            while (true)
            {
                while (i < a->TypesCount && a->Sizes[i] == 0) i++;
                while (j < b->TypesCount && b->Sizes[j] == 0) j++;
                if (i == a->TypesCount || j == b->TypesCount) return i == a->TypesCount && j == b->TypesCount;
                if (a->Types[i] != b->Types[j] || a->Offsets[i] != b->Offsets[j]) return false;
                i++;
                j++;
            }
        }

        int[] SharedFor(Chunk* from, Archetype archetype, TypeIndex changed, int value)
        {
            var n = archetype.SharedCount;
            if (n == 0) return null;
            var shared = new int[n];
            for (var i = 0; i < n; i++)
            {
                TypeIndex type = archetype.Data->Types[archetype.Data->FirstShared + i];
                if (type == changed) shared[i] = value;
                else
                {
                    var at = from->Arch->IndexOf(type);
                    shared[i] = at < 0 ? 0 : from->Shared[at - from->Arch->FirstShared];
                }
            }
            return shared;
        }

        public void MoveEntity(Entity entity, Archetype archetype, TypeIndex changed = default, int value = 0)
        {
            var chunk = ChunkOf(entity);
            if (archetype.Data->TypesCount == 1 && _cleanupResidues != null && _cleanupResidues.Count != 0
                && _cleanupResidues.Contains(entity))
            {
                Destroy(entity);
                return;
            }
            var shared = SharedFor(chunk, archetype, changed, value);
            fixed (int* at = shared) Move(chunk, Rows[entity.Index], 1, archetype, at);
        }

        public void MoveChunk(Chunk* chunk, Archetype archetype, TypeIndex changed = default, int value = 0)
        {
            if (archetype.Data->TypesCount == 1 && _cleanupResidues != null && _cleanupResidues.Count != 0)
            {
                for (var row = chunk->Count - 1; row >= 0; row--)
                {
                    var entity = chunk->Entities[row];
                    if (!_cleanupResidues.Contains(entity)) continue;
                    var last = chunk->Count == 1;
                    Destroy(entity);
                    if (last) return;
                }
            }
            var shared = SharedFor(chunk, archetype, changed, value);
            fixed (int* at = shared)
            {
                if (SameLayout(chunk->Arch, archetype.Data)) ChangeInPlace(chunk, archetype, at);
                else Move(chunk, 0, chunk->Count, archetype, at);
            }
        }

        void ChangeInPlace(Chunk* chunk, Archetype archetype, int* shared)
        {
            var before = Of(chunk->Arch);
            var a = chunk->Arch;
            var versions = chunk->Versions;
            var enabled = chunk->Enabled;
            var components = chunk->Components;
            var keep = shared == null ? null : new int[archetype.SharedCount];
            for (var s = 0; keep != null && s < keep.Length; s++) keep[s] = shared[s];
            var full = chunk->Count == a->Capacity;
            before.RemoveChunk(chunk);
            fixed (int* at = keep) Attach(archetype, chunk, at, GlobalSystemVersion);
            if (!full) archetype.AddRoom(chunk);
            var b = chunk->Arch;
            for (var j = 0; j < b->TypesCount; j++)
            {
                TypeIndex type = b->Types[j];
                var i = a->IndexOf(type);
                if (i < 0)
                {
                    if (type.IsEnableable && !type.IsChunkComponent && j < b->FirstShared) SetBits(chunk->Enabled + j * 2, 0, chunk->Count, true);
                    continue;
                }
                chunk->Versions[j] = versions[i];
                chunk->Enabled[j * 2] = enabled[i * 2];
                chunk->Enabled[j * 2 + 1] = enabled[i * 2 + 1];
                if (type.IsChunkComponent)
                {
                    var size = TypeManager.GetTypeInfo(type).SizeInChunk;
                    Buffer.MemoryCopy(components + a->ChunkOffsets[i], chunk->Components + b->ChunkOffsets[j], size, size);
                }
            }
            before.EntityCount -= chunk->Count;
            archetype.EntityCount += chunk->Count;
            StandIn.Heap.Release(versions, 4);
            BumpTypeOrder(b);
        }

        public Entity CloneFrom(EntityStore source, Entity entity, bool dropPrefab)
        {
            var from = source.ChunkOf(entity);
            var types = new List<int>();
            for (var i = 0; i < from->Arch->TypesCount; i++)
            {
                TypeIndex type = from->Arch->Types[i];
                if (type.IsCleanupComponent && source == this) continue;
                if (dropPrefab && type == TypeManager.GetTypeIndex<Prefab>()) continue;
                types.Add(type);
            }
            var archetype = ArchetypeOf(types.ToArray(), types.Count);
            var shared = new int[archetype.SharedCount];
            for (var i = 0; i < shared.Length; i++)
            {
                TypeIndex type = archetype.Data->Types[archetype.Data->FirstShared + i];
                var value = from->Shared[from->Arch->IndexOf(type) - from->Arch->FirstShared];
                shared[i] = source == this ? value : Import(type, source.SharedOf(type).Values[value]);
            }
            var row = source.Rows[entity.Index];
            Entity made;
            fixed (int* at = shared) made = CreateEntity(archetype, at);
            var to = Chunks[made.Index];
            from = source.ChunkOf(entity);
            var target = Rows[made.Index];
            for (var j = 1; j < archetype.Data->FirstShared; j++)
            {
                TypeIndex type = archetype.Data->Types[j];
                var i = from->Arch->IndexOf(type);
                var size = archetype.Data->Sizes[j];
                var src = from->Buffer + from->Arch->Offsets[i] + (long)row * size;
                var dst = to->Buffer + archetype.Data->Offsets[j] + (long)target * size;
                if (type.IsBuffer)
                {
                    var a = (BufferHeader*)src;
                    var b = (BufferHeader*)dst;
                    ref readonly var info = ref TypeManager.GetTypeInfo(type);
                    if (a->Length > info.BufferCapacity) BufferHeader.SetCapacity(b, a->Length, info.ElementSize, 16, info.BufferCapacity, false);
                    Buffer.MemoryCopy(BufferHeader.Data(a), BufferHeader.Data(b), (long)b->Capacity * info.ElementSize, (long)a->Length * info.ElementSize);
                    b->Length = a->Length;
                }
                else if (size != 0) Buffer.MemoryCopy(src, dst, size, size);
                if (type.IsEnableable) SetBits(to->Enabled + j * 2, target, 1, (from->Enabled[i * 2 + (row >> 6)] >> (row & 63) & 1) != 0);
            }
            return made;
        }

        static readonly System.Reflection.MethodInfo ImportOf = typeof(SharedValues).GetMethod(nameof(SharedValues.IndexOf));
        int Import(TypeIndex type, object value) => value == null ? 0 : (int)ImportOf.MakeGenericMethod(TypeManager.GetType(type)).Invoke(SharedOf(type), new[] { value });

        public void Patch(Entity entity, Dictionary<Entity, Entity> map, bool nullMissing)
        {
            var chunk = ChunkOf(entity);
            var row = Rows[entity.Index];
            for (var t = 1; t < chunk->Arch->FirstShared; t++)
            {
                TypeIndex type = chunk->Arch->Types[t];
                ref readonly var info = ref TypeManager.GetTypeInfo(type);
                if (!info.HasEntities) continue;
                var at = chunk->Buffer + chunk->Arch->Offsets[t] + (long)row * chunk->Arch->Sizes[t];
                var count = 1;
                if (type.IsBuffer)
                {
                    count = ((BufferHeader*)at)->Length;
                    at = BufferHeader.Data((BufferHeader*)at);
                }
                for (var i = 0; i < count; i++)
                    foreach (var offset in info.EntityOffsets)
                    {
                        var field = (Entity*)(at + (long)i * info.ElementSize + offset);
                        if (map.TryGetValue(*field, out var mapped)) *field = mapped;
                        else if (nullMissing) *field = Entity.Null;
                    }
            }
        }

        public void TakeChunk(EntityStore source, Chunk* chunk, Dictionary<Entity, Entity> map)
        {
            var before = source.Of(chunk->Arch);
            var types = new int[chunk->Arch->TypesCount];
            for (var i = 0; i < types.Length; i++) types[i] = chunk->Arch->Types[i];
            var archetype = ArchetypeOf(types, types.Length);
            var shared = new int[archetype.SharedCount];
            for (var i = 0; i < shared.Length; i++)
            {
                TypeIndex type = archetype.Data->Types[archetype.Data->FirstShared + i];
                shared[i] = Import(type, source.SharedOf(type).Values[chunk->Shared[i]]);
            }
            source.BumpTypeOrder(chunk->Arch);
            before.RemoveChunk(chunk);
            before.EntityCount -= chunk->Count;
            archetype.EntityCount += chunk->Count;
            var versions = chunk->Versions;
            var enabled = chunk->Enabled;
            var components = chunk->Components;
            fixed (int* at = shared) Attach(archetype, chunk, at, GlobalSystemVersion);
            if (chunk->Count < archetype.Data->Capacity) archetype.AddRoom(chunk);
            for (var i = 0; i < types.Length * 2; i++) chunk->Enabled[i] = enabled[i];
            if (archetype.Data->ChunkBytes > 0) Buffer.MemoryCopy(components, chunk->Components, archetype.Data->ChunkBytes, archetype.Data->ChunkBytes);
            StandIn.Heap.Release(versions, 4);
            for (var row = 0; row < chunk->Count; row++)
            {
                var old = chunk->Entities[row];
                var residue = source.Forget(old);
                var entity = NewEntity();
                if (residue) MarkCleanupResidue(entity);
                chunk->Entities[row] = entity;
                Chunks[entity.Index] = chunk;
                Rows[entity.Index] = row;
                map[old] = entity;
            }
            BumpTypeOrder(archetype.Data);
        }

        public void Dispose()
        {
            if (Disposed) return;
            Disposed = true;
            (*Structure)++;
            foreach (var archetype in Archetypes)
            {
                var data = archetype.Data;
                foreach (Chunk* chunk in archetype.Chunks)
                {
                    for (var t = 1; t < data->FirstShared; t++) Leave(chunk, t, 0, chunk->Count);
                    ChunkPool.Return(chunk);
                }
                NativeMemory.Free(data->Types);
                NativeMemory.Free(data->Offsets);
                NativeMemory.Free(data->Sizes);
                NativeMemory.Free(data->Inline);
                NativeMemory.Free(data->ChunkOffsets);
                archetype.Chunks.Clear();
                archetype.WithRoom.Clear();
            }
            foreach (var query in Queries) query?.Drop();
            _cleanupResidues = null;
            new Span<byte>(Chunks, _capacity * sizeof(Chunk*)).Clear();
        }
    }
}
