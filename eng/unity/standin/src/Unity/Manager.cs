using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;

namespace Unity.Entities
{
    public unsafe struct EntityManager : IEquatable<EntityManager>
    {
        internal int m_Store;
        internal readonly EntityStore Store
        {
            get
            {
                var store = Stores.All[m_Store];
                if (store == null || store.Disposed) throw new ObjectDisposedException("EntityManager", "The EntityManager is not valid: it was never made or its World was disposed");
                return store;
            }
        }
        public readonly World World => Store.World;
        public readonly WorldUnmanaged WorldUnmanaged => Store.World.Unmanaged;
        public readonly uint GlobalSystemVersion => Store.GlobalSystemVersion;
        public readonly bool Equals(EntityManager other) => m_Store == other.m_Store;
        public override readonly bool Equals(object obj) => obj is EntityManager other && Equals(other);
        public override readonly int GetHashCode() => m_Store;
        public static bool operator ==(EntityManager a, EntityManager b) => a.m_Store == b.m_Store;
        public static bool operator !=(EntityManager a, EntityManager b) => a.m_Store != b.m_Store;

        public readonly void CompleteAllTrackedJobs()
        {
            _ = Store;
            global::Unity.Jobs.JobHandle.Finish();
        }
        public readonly void CompleteDependencyBeforeRO<T>() => _ = Store;
        public readonly void CompleteDependencyBeforeRW<T>() => _ = Store;
        public readonly bool Exists(Entity entity) => Store.Exists(entity);
        public readonly int GetComponentOrderVersion<T>() => Store.TypeOrder(TypeManager.GetTypeIndex<T>());
        public readonly int EntityCapacity => Store.Versions.Length;
        public readonly int UniversalEntityCount => Store.EntityCount;

        static int[] Types(ReadOnlySpan<ComponentType> types)
        {
            var result = new int[types.Length + 1];
            result[0] = TypeManager.GetTypeIndex<Entity>();
            for (var i = 0; i < types.Length; i++) result[i + 1] = types[i].TypeIndex;
            return result;
        }

        public readonly EntityArchetype CreateArchetype(params ComponentType[] types) { var all = Types(types); return new EntityArchetype { m_Data = Store.ArchetypeOf(all, all.Length).Data }; }
        public readonly Entity CreateEntity() { Store.BeforeStructuralChange(); return Store.CreateEntity(Store.Of(CreateArchetype().m_Data)); }
        public readonly Entity CreateEntity(params ComponentType[] types) { Store.BeforeStructuralChange(); return Store.CreateEntity(Store.Of(CreateArchetype(types).m_Data)); }
        public readonly Entity CreateEntity(EntityArchetype archetype) { Store.BeforeStructuralChange(); return Store.CreateEntity(Store.Of(archetype.m_Data)); }
        public readonly void CreateEntity(EntityArchetype archetype, NativeArray<Entity> entities) { Store.BeforeStructuralChange(); Store.Create(Store.Of(archetype.m_Data), entities.Length, (Entity*)entities.GetUnsafePtr()); }
        public readonly NativeArray<Entity> CreateEntity(EntityArchetype archetype, int count, AllocatorManager.AllocatorHandle allocator) { var result = new NativeArray<Entity>(count, allocator.ToAllocator); CreateEntity(archetype, result); return result; }
        public readonly void SetName(Entity entity, string name) { }
        public readonly void SetName(Entity entity, FixedString64Bytes name) { }
        public readonly string GetName(Entity entity) => entity.ToString();

        public readonly void DestroyEntity(Entity entity) { Store.BeforeStructuralChange(); BuryAll(entity); }
        readonly void BuryAll(Entity entity)
        {
            var group = Exists(entity) && HasComponent<LinkedEntityGroup>(entity) ? GetBuffer<LinkedEntityGroup>(entity, true).AsNativeArray().Reinterpret<Entity>().ToArray() : null;
            Bury(entity);
            if (group != null) foreach (var other in group) if (Exists(other)) Bury(other);
        }
        public readonly void DestroyEntity(NativeArray<Entity> entities) { var copy = entities.ToArray(); Store.BeforeStructuralChange(); foreach (var entity in copy) if (Exists(entity)) BuryAll(entity); }
        public readonly void DestroyEntity(EntityQuery query) { using var entities = query.ToEntityArray(Allocator.Temp); DestroyEntity(entities); }
        readonly void Bury(Entity entity)
        {
            if (!Store.Exists(entity)) return;
            var archetype = Store.Of(Store.ChunkOf(entity)->Arch);
            if (archetype.HasCleanup)
            {
                var types = new List<int>();
                for (var i = 0; i < archetype.Data->TypesCount; i++) if (i == 0 || ((TypeIndex)archetype.Data->Types[i]).IsCleanupComponent) types.Add(archetype.Data->Types[i]);
                var cleanup = types.Count != archetype.Data->TypesCount ? Store.ArchetypeOf(types.ToArray(), types.Count) : archetype;
                Store.MarkCleanupResidue(entity, cleanup == archetype);
                if (cleanup != archetype) Store.MoveEntity(entity, cleanup);
                return;
            }
            Store.Destroy(entity);
        }

        readonly int Slot(Entity entity, TypeIndex type, out Chunk* chunk)
        {
            chunk = Store.ChunkOf(entity);
            var at = chunk->Arch->IndexOf(type);
            if (at < 0) throw new ArgumentException("A component with type:" + TypeManager.GetType(type).Name + " has not been added to the entity " + entity + ".");
            return at;
        }

        readonly byte* Address(Entity entity, TypeIndex type, bool write)
        {
            var at = Slot(entity, type, out var chunk);
            if (write)
            {
                if (SystemState.InJob) throw new InvalidOperationException("EntityManager writes are not allowed inside a job");
                chunk->Versions[at] = Store.GlobalSystemVersion;
            }
            return chunk->Buffer + chunk->Arch->Offsets[at] + (long)Store.Rows[entity.Index] * chunk->Arch->Sizes[at];
        }

        public readonly bool HasComponent<T>(Entity entity) => HasComponent(entity, ComponentType.ReadWrite<T>());
        public readonly bool HasComponent(Entity entity, ComponentType type) => Store.Exists(entity) && Store.ChunkOf(entity)->Arch->IndexOf(type.TypeIndex) >= 0;
        public readonly bool HasBuffer<T>(Entity entity) where T : unmanaged, IBufferElementData => HasComponent<T>(entity);
        public readonly bool HasChunkComponent<T>(Entity entity) => HasComponent(entity, ComponentType.ChunkComponent<T>());

        public readonly T GetComponentData<T>(Entity entity) where T : unmanaged, IComponentData
        {
            var type = TypeManager.GetTypeIndex<T>();
            if (type.IsZeroSized) { Slot(entity, type, out _); return default; }
            return *(T*)Address(entity, type, false);
        }
        public readonly void SetComponentData<T>(Entity entity, T data) where T : unmanaged, IComponentData
        {
            var type = TypeManager.GetTypeIndex<T>();
            if (type.IsZeroSized) throw new ArgumentException("SetComponentData<" + typeof(T).Name + "> can not be called with a zero sized component.");
            *(T*)Address(entity, type, true) = data;
        }
        public readonly T GetComponentData<T>(SystemHandle system) where T : unmanaged, IComponentData => GetComponentData<T>(system.m_Entity);
        public readonly void SetComponentData<T>(SystemHandle system, T data) where T : unmanaged, IComponentData => SetComponentData(system.m_Entity, data);
        public readonly RefRW<T> GetComponentDataRW<T>(SystemHandle system) where T : unmanaged, IComponentData => new RefRW<T>((T*)Address(system.m_Entity, TypeManager.GetTypeIndex<T>(), true));
        public readonly bool AddComponentData<T>(SystemHandle system, T data) where T : unmanaged, IComponentData => AddComponentData(system.m_Entity, data);
        public readonly bool AddComponent<T>(SystemHandle system) => AddComponent<T>(system.m_Entity);
        public readonly bool HasComponent<T>(SystemHandle system) => HasComponent<T>(system.m_Entity);
        public readonly bool RemoveComponent<T>(SystemHandle system) => RemoveComponent<T>(system.m_Entity);
        public readonly DynamicBuffer<T> GetBuffer<T>(SystemHandle system, bool isReadOnly = false) where T : unmanaged, IBufferElementData => GetBuffer<T>(system.m_Entity, isReadOnly);

        public readonly DynamicBuffer<T> GetBuffer<T>(Entity entity, bool isReadOnly = false) where T : unmanaged, IBufferElementData
        {
            var type = TypeManager.GetTypeIndex<T>();
            return new DynamicBuffer<T> { m_Header = (BufferHeader*)Address(entity, type, !isReadOnly), m_Inline = TypeManager.GetTypeInfo(type).BufferCapacity, m_Safety = Store.Safe(isReadOnly) };
        }

        public readonly bool AddComponent(Entity entity, ComponentType type)
        {
            if (HasComponent(entity, type)) return false;
            Store.BeforeStructuralChange();
            Store.MoveEntity(entity, Store.With(Store.Of(Store.ChunkOf(entity)->Arch), type.TypeIndex));
            return true;
        }
        public readonly bool AddComponent<T>(Entity entity) => AddComponent(entity, ComponentType.ReadWrite<T>());
        public readonly void AddComponent(Entity entity, in ComponentTypeSet types)
        {
            var from = Store.Of(Store.ChunkOf(entity)->Arch);
            var to = from;
            var copy = types;
            for (var i = 0; i < copy.Length; i++) to = Store.With(to, copy.GetTypeIndex(i));
            if (to == from) return;
            Store.BeforeStructuralChange();
            Store.MoveEntity(entity, to);
        }
        public readonly void AddComponent<T>(NativeArray<Entity> entities) { foreach (var entity in entities.ToArray()) AddComponent<T>(entity); }
        public readonly void AddComponent<T>(EntityQuery query) => AddComponent(query, ComponentType.ReadWrite<T>());
        public readonly void AddComponent(EntityQuery query, ComponentType type) => Each(query, [type.TypeIndex], true);
        public readonly void AddComponent(EntityQuery query, in ComponentTypeSet types)
        {
            var copy = types;
            if (copy.Length == 0) return;
            Span<TypeIndex> set = stackalloc TypeIndex[copy.Length];
            for (var i = 0; i < set.Length; i++) set[i] = copy.GetTypeIndex(i);
            Each(query, set, true);
        }
        public readonly void RemoveComponent(EntityQuery query, ComponentType type) => Each(query, [type.TypeIndex], false);
        public readonly void RemoveComponent<T>(EntityQuery query) => RemoveComponent(query, ComponentType.ReadWrite<T>());
        readonly void Each(EntityQuery query, ReadOnlySpan<TypeIndex> types, bool add)
        {
            var data = query.Data;
            var whole = new List<IntPtr>();
            var single = new List<Entity>();
            var walk = new ChunkWalk(data);
            while (walk.Next())
            {
                var i = 0;
                while (i < types.Length && (walk.Chunk->Arch->IndexOf(types[i]) >= 0) == add) i++;
                if (i == types.Length) continue;
                if (walk.Enabled == walk.Chunk->Count) { whole.Add((IntPtr)walk.Chunk); continue; }
                for (var row = 0; row < walk.Chunk->Count; row++) if (walk.Has(row)) single.Add(walk.Chunk->Entities[row]);
            }
            if (whole.Count == 0 && single.Count == 0) return;
            var store = Store;
            store.BeforeStructuralChange();
            Archetype Target(Archetype from, ReadOnlySpan<TypeIndex> set)
            {
                foreach (var type in set) from = add ? store.With(from, type) : store.Without(from, type);
                return from;
            }
            foreach (Chunk* chunk in whole) store.MoveChunk(chunk, Target(store.Of(chunk->Arch), types));
            foreach (var entity in single) store.MoveEntity(entity, Target(store.Of(store.ChunkOf(entity)->Arch), types));
        }

        public readonly bool AddComponentData<T>(Entity entity, T data) where T : unmanaged, IComponentData
        {
            var added = AddComponent<T>(entity);
            if (!TypeManager.GetTypeIndex<T>().IsZeroSized) SetComponentData(entity, data);
            return added;
        }
        public readonly DynamicBuffer<T> AddBuffer<T>(Entity entity) where T : unmanaged, IBufferElementData { AddComponent<T>(entity); return GetBuffer<T>(entity); }
        public readonly bool RemoveComponent(Entity entity, ComponentType type)
        {
            if (!HasComponent(entity, type)) return false;
            Store.BeforeStructuralChange();
            Store.MoveEntity(entity, Store.Without(Store.Of(Store.ChunkOf(entity)->Arch), type.TypeIndex));
            return true;
        }
        public readonly bool RemoveComponent<T>(Entity entity) => RemoveComponent(entity, ComponentType.ReadWrite<T>());
        public readonly void RemoveComponent(Entity entity, in ComponentTypeSet types) { var copy = types; for (var i = 0; i < copy.Length; i++) RemoveComponent(entity, copy.GetComponentType(i)); }

        public readonly bool AddSharedComponent<T>(Entity entity, T value) where T : unmanaged, ISharedComponentData
        {
            var type = TypeManager.GetTypeIndex<T>();
            var had = HasComponent<T>(entity);
            if (had) { SetSharedComponent(entity, value); return false; }
            Store.BeforeStructuralChange();
            Store.MoveEntity(entity, Store.With(Store.Of(Store.ChunkOf(entity)->Arch), type), type, Store.SharedOf(type).IndexOf(value));
            return true;
        }
        public readonly bool AddSharedComponentManaged<T>(Entity entity, T value) where T : struct, ISharedComponentData => throw new NotSupportedException();
        public readonly void SetSharedComponent<T>(Entity entity, T value) where T : unmanaged, ISharedComponentData
        {
            var type = TypeManager.GetTypeIndex<T>();
            var at = Slot(entity, type, out var chunk);
            var index = Store.SharedOf(type).IndexOf(value);
            if (chunk->Shared[at - chunk->Arch->FirstShared] == index) return;
            Store.BeforeStructuralChange();
            Store.MoveEntity(entity, Store.Of(chunk->Arch), type, index);
        }
        public readonly T GetSharedComponent<T>(Entity entity) where T : unmanaged, ISharedComponentData => new ArchetypeChunk { m_Chunk = Store.ChunkOf(entity) }.GetSharedComponent<T>();

        public readonly bool IsComponentEnabled<T>(Entity entity) where T : unmanaged, IEnableableComponent => IsComponentEnabled(entity, ComponentType.ReadWrite<T>());
        public readonly bool IsComponentEnabled(Entity entity, ComponentType type)
        {
            var at = Slot(entity, type.TypeIndex, out var chunk);
            var row = Store.Rows[entity.Index];
            return (chunk->Enabled[at * 2 + (row >> 6)] >> (row & 63) & 1) != 0;
        }
        public readonly void SetComponentEnabled<T>(Entity entity, bool value) where T : unmanaged, IEnableableComponent => SetComponentEnabled(entity, ComponentType.ReadWrite<T>(), value);
        public readonly void SetComponentEnabled(Entity entity, ComponentType type, bool value)
        {
            if (!type.IsEnableable) throw new ArgumentException(type + " is not enableable");
            var at = Slot(entity, type.TypeIndex, out var chunk);
            chunk->Versions[at] = Store.GlobalSystemVersion;
            new EnabledMask { m_Bits = chunk->Enabled + at * 2 }.GetEnabled(Store.Rows[entity.Index], value);
        }
        public readonly void SetEnabled(Entity entity, bool enabled) { if (enabled) RemoveComponent<Disabled>(entity); else AddComponent<Disabled>(entity); }
        public readonly bool IsEnabled(Entity entity) => !HasComponent<Disabled>(entity);

        public readonly ArchetypeChunk GetChunk(Entity entity) => new ArchetypeChunk { m_Chunk = Store.ChunkOf(entity) };
        public readonly EntityStorageInfo GetStorageInfo(Entity entity) => new EntityStorageInfo { Chunk = GetChunk(entity), IndexInChunk = Store.Rows[entity.Index] };
        public readonly T GetChunkComponentData<T>(ArchetypeChunk chunk) where T : unmanaged, IComponentData { var handle = GetComponentTypeHandle<T>(true); return chunk.GetChunkComponentData(ref handle); }
        public readonly T GetChunkComponentData<T>(Entity entity) where T : unmanaged, IComponentData => GetChunkComponentData<T>(GetChunk(entity));
        public readonly void SetChunkComponentData<T>(ArchetypeChunk chunk, T value) where T : unmanaged, IComponentData { var handle = GetComponentTypeHandle<T>(false); chunk.SetChunkComponentData(ref handle, value); }
        public readonly bool AddChunkComponentData<T>(Entity entity) where T : unmanaged, IComponentData => AddComponent(entity, ComponentType.ChunkComponent<T>());
        public readonly void AddChunkComponentData<T>(EntityQuery query, T value) where T : unmanaged, IComponentData
        {
            AddComponent(query, ComponentType.ChunkComponent<T>());
            using var chunks = query.ToArchetypeChunkArray(Allocator.Temp);
            foreach (var chunk in chunks) SetChunkComponentData(chunk, value);
        }
        public readonly bool RemoveChunkComponent<T>(Entity entity) => RemoveComponent(entity, ComponentType.ChunkComponent<T>());
        public readonly NativeArray<ArchetypeChunk> GetAllChunks(AllocatorManager.AllocatorHandle allocator)
        {
            var list = new List<ArchetypeChunk>();
            foreach (var archetype in Store.Archetypes) foreach (Chunk* chunk in archetype.Chunks) list.Add(new ArchetypeChunk { m_Chunk = chunk });
            return new NativeArray<ArchetypeChunk>(list.ToArray(), allocator.ToAllocator);
        }
        public readonly NativeArray<ArchetypeChunk> GetAllChunks() => GetAllChunks(Allocator.TempJob);
        public readonly NativeArray<Entity> GetAllEntities(Allocator allocator = Allocator.Temp)
        {
            var list = new List<Entity>();
            var system = TypeManager.GetTypeIndex<SystemInstance>();
            foreach (var archetype in Store.Archetypes)
                if (archetype.Data->IndexOf(system) < 0)
                    foreach (Chunk* chunk in archetype.Chunks) for (var i = 0; i < chunk->Count; i++) list.Add(chunk->Entities[i]);
            return new NativeArray<Entity>(list.ToArray(), allocator);
        }
        public readonly NativeArray<ComponentType> GetComponentTypes(Entity entity, Allocator allocator = Allocator.Temp) => GetChunk(entity).Archetype.GetComponentTypes(allocator);
        public readonly int GetComponentCount(Entity entity) => GetChunk(entity).Archetype.TypesCount;

        public readonly EntityQuery CreateEntityQuery(params ComponentType[] types) => Store.NewQuery(EntityQueryBuilder.Of(types).Parts(), true);
        public readonly EntityQuery CreateEntityQuery(params EntityQueryDesc[] descs) => Store.NewQuery(EntityQueryBuilder.Of(descs).Parts(), true);
        public readonly EntityQuery CreateEntityQuery(in EntityQueryBuilder builder) => Store.NewQuery(builder.Parts(), true);
        public readonly EntityQuery UniversalQuery => Store.NewQuery(EntityQueryBuilder.Of(Array.Empty<ComponentType>()).WithOptions(EntityQueryOptions.IncludeDisabledEntities | EntityQueryOptions.IncludePrefab).Parts(), true);

        public readonly ComponentTypeHandle<T> GetComponentTypeHandle<T>(bool isReadOnly) => new ComponentTypeHandle<T>(Store, isReadOnly, Store.GlobalSystemVersion);
        public readonly BufferTypeHandle<T> GetBufferTypeHandle<T>(bool isReadOnly) where T : unmanaged, IBufferElementData => new BufferTypeHandle<T>(Store, isReadOnly, Store.GlobalSystemVersion);
        public readonly DynamicComponentTypeHandle GetDynamicComponentTypeHandle(ComponentType type) => new DynamicComponentTypeHandle(Store, type, Store.GlobalSystemVersion);
        public readonly EntityTypeHandle GetEntityTypeHandle() => new EntityTypeHandle { m_Safety = Store.Safe(true), Made = true };
        public readonly SharedComponentTypeHandle<T> GetSharedComponentTypeHandle<T>() where T : struct, ISharedComponentData => new SharedComponentTypeHandle<T> { m_Type = TypeManager.GetTypeIndex<T>() };
        public readonly ComponentLookup<T> GetComponentLookup<T>(bool isReadOnly = false) where T : unmanaged, IComponentData => new ComponentLookup<T>(Store, isReadOnly);
        public readonly BufferLookup<T> GetBufferLookup<T>(bool isReadOnly = false) where T : unmanaged, IBufferElementData => new BufferLookup<T>(Store, isReadOnly);
        internal readonly EntityStorageInfoLookup GetEntityStorageInfoLookup() => new EntityStorageInfoLookup { m_Store = m_Store };

        readonly void AssertCanCloneResidueSources(Entity source)
        {
            var store = Store;
            if (!store.HasCleanupResidues) return;
            if (HasComponent<LinkedEntityGroup>(source))
            {
                var group = GetBuffer<LinkedEntityGroup>(source, true);
                for (var i = 0; i < group.Length; i++)
                    if (store.IsCleanupResidue(group[i].Value))
                        throw new ArgumentException($"The srcEntity's LinkedEntityGroup references an entity that has already been destroyed. (Entity at index {i} on the LinkedEntityGroup. Only cleanup components are left on the entity)");
            }
            if (store.IsCleanupResidue(source))
                throw new ArgumentException("srcEntity is not instantiable because it has already been destroyed. (Only cleanup components are left on it)");
        }

        public readonly Entity Instantiate(Entity source)
        {
            AssertCanCloneResidueSources(source);
            return InstantiateCore(source);
        }

        readonly Entity InstantiateCore(Entity source)
        {
            Store.BeforeStructuralChange();
            if (HasComponent<LinkedEntityGroup>(source))
            {
                var group = GetBuffer<LinkedEntityGroup>(source, true).AsNativeArray().Reinterpret<Entity>().ToArray();
                var map = new Dictionary<Entity, Entity>();
                foreach (var member in group) map[member] = Store.CloneFrom(Store, member, true);
                foreach (var made in map.Values) Store.Patch(made, map, false);
                return map[source];
            }
            return Store.CloneFrom(Store, source, true);
        }
        public readonly void Instantiate(Entity source, NativeArray<Entity> output)
        {
            AssertCanCloneResidueSources(source);
            InstantiateCore(source, output);
        }

        public readonly NativeArray<Entity> Instantiate(Entity source, int count, AllocatorManager.AllocatorHandle allocator)
        {
            AssertCanCloneResidueSources(source);
            var result = new NativeArray<Entity>(count, allocator.ToAllocator);
            InstantiateCore(source, result);
            return result;
        }

        readonly void InstantiateCore(Entity source, NativeArray<Entity> output)
        {
            for (var i = 0; i < output.Length; i++) output[i] = InstantiateCore(source);
        }

        public readonly void CopyEntitiesFrom(EntityManager source, NativeArray<Entity> entities, NativeArray<Entity> output = default)
        {
            if (source.m_Store == m_Store) throw new ArgumentException("srcEntityManager must not be the same as this EntityManager.");
            if (entities.Length != 0)
            {
                var store = source.Store;
                if (store.HasCleanupResidues)
                    for (var i = 0; i < entities.Length; i++)
                        if (store.IsCleanupResidue(entities[i]))
                            throw new ArgumentException($"The srcEntity[{i}] references an entity that has already been destroyed. (Only cleanup components are left on the entity)");
            }
            Store.BeforeStructuralChange();
            var map = new Dictionary<Entity, Entity>();
            for (var i = 0; i < entities.Length; i++)
            {
                var made = Store.CloneFrom(source.Store, entities[i], false);
                map[entities[i]] = made;
                if (output.IsCreated) output[i] = made;
            }
            foreach (var made in map.Values) Store.Patch(made, map, true);
        }

        public readonly void MoveEntitiesFrom(out NativeArray<Entity> output, EntityManager source, EntityQuery query) => output = Take(source, query);
        public readonly void MoveEntitiesFrom(EntityManager source, EntityQuery query) => Take(source, query).Dispose();
        public readonly void MoveEntitiesFrom(EntityManager source) { using var all = source.UniversalQuery; Take(source, all).Dispose(); }
        public readonly void MoveEntitiesFrom(out NativeArray<Entity> output, EntityManager source) { using var all = source.UniversalQuery; output = Take(source, all); }
        readonly NativeArray<Entity> Take(EntityManager source, EntityQuery query)
        {
            if (source.m_Store == m_Store) throw new ArgumentException("srcEntities must not be the same as this EntityManager.");
            if (query.Data.Store != source.Store) throw new ArgumentException("EntityManager.MoveEntitiesFrom failed - srcEntities and filter must belong to the same World)");
            var chunks = new List<IntPtr>();
            var walk = new ChunkWalk(query.Data);
            while (walk.Next()) chunks.Add((IntPtr)walk.Chunk);
            Store.BeforeStructuralChange();
            source.Store.BeforeStructuralChange();
            var map = new Dictionary<Entity, Entity>();
            foreach (Chunk* chunk in chunks) Store.TakeChunk(source.Store, chunk, map);
            var moved = new List<Entity>(map.Values);
            foreach (var entity in moved) Store.Patch(entity, map, true);
            return new NativeArray<Entity>(moved.ToArray(), Allocator.Temp);
        }

        public readonly void SwapComponents(ArchetypeChunk leftChunk, int leftIndex, ArchetypeChunk rightChunk, int rightIndex) => throw new NotSupportedException();
        public readonly EntityManagerDebug Debug => default;
    }

    public struct EntityManagerDebug
    {
        public void CheckInternalConsistency() { }
        public void SetGlobalSystemVersion(uint version) { }
    }

    public interface IBaker
    {
        void AddComponent<T>(Entity entity) where T : unmanaged, IComponentData;
        void AddComponent<T>(Entity entity, in T component) where T : unmanaged, IComponentData;
        DynamicBuffer<T> AddBuffer<T>(Entity entity) where T : unmanaged, IBufferElementData;
        void AddBlobAsset<T>(ref BlobAssetReference<T> blob, out Hash128 hash) where T : unmanaged;
        T DependsOn<T>(T dependency) where T : UnityEngine.Object;
    }
}
