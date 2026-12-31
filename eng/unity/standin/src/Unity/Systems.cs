using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Unity.Collections;
using Unity.Core;
using Unity.Jobs;

namespace Unity.Core
{
    public readonly struct TimeData
    {
        public readonly double ElapsedTime;
        public readonly float DeltaTime;
        public TimeData(double elapsedTime, float deltaTime) { ElapsedTime = elapsedTime; DeltaTime = deltaTime; }
    }
}

namespace Unity.Entities
{
    public interface ISystem
    {
        void OnCreate(ref SystemState state) { }
        void OnDestroy(ref SystemState state) { }
        void OnUpdate(ref SystemState state) { }
    }

    public interface ISystemStartStop
    {
        void OnStartRunning(ref SystemState state);
        void OnStopRunning(ref SystemState state);
    }

    [Flags]
    public enum WorldFlags { None = 0, Live = 1, Editor = 1 << 1, Game = 1 << 2, Simulation = 1 << 3, Presentation = 1 << 4, Staging = 1 << 5, Shadow = 1 << 6, Streaming = 1 << 7, Conversion = 1 << 9 }

    public struct SystemHandle : IEquatable<SystemHandle>
    {
        internal Entity m_Entity;
        internal int m_World;
        internal int m_Id;
        public static SystemHandle Null => default;
        public readonly bool Equals(SystemHandle other) => m_World == other.m_World && m_Id == other.m_Id;
        public override readonly bool Equals(object obj) => obj is SystemHandle other && Equals(other);
        public override readonly int GetHashCode() => m_World * 397 ^ m_Id;
        public static bool operator ==(SystemHandle a, SystemHandle b) => a.Equals(b);
        public static bool operator !=(SystemHandle a, SystemHandle b) => !a.Equals(b);
        public readonly void Update(WorldUnmanaged world) => world.World.Find(this).Update();
    }

    internal abstract unsafe class SystemRecord
    {
        public World World;
        public EntityStore Store;
        public SystemState* State;
        public Type Type;
        public SystemHandle Handle;
        public readonly List<EntityQuery> Queries = new List<EntityQuery>();
        public readonly List<EntityQuery> Required = new List<EntityQuery>();
        readonly Dictionary<string, EntityQuery> _byKey = new Dictionary<string, EntityQuery>();
        readonly Dictionary<Type, EntityQuery> _singletons = new Dictionary<Type, EntityQuery>();
        bool _running;
        public bool NeedsMatch;
        public abstract void Create();
        public abstract void OnUpdate();
        public abstract void OnDestroy();
        public virtual void OnStart() { }
        public virtual void OnStop() { }
        public abstract void* Memory { get; }
        public virtual void Free() { }

        public EntityQuery Query(QueryPart[] parts)
        {
            var key = QueryMaking.KeyOf(parts);
            if (_byKey.TryGetValue(key, out var known) && !known.Data.Filtered) return known;
            var query = Store.NewQuery(parts, false);
            query.SetRequiredVersion(State->m_Last);
            _byKey[key] = query;
            Queries.Add(query);
            return query;
        }

        static class Slot<T> { public static readonly Type Type = typeof(T); }

        public EntityQuery Singleton<T>()
        {
            if (_singletons.TryGetValue(Slot<T>.Type, out var known)) return known;
            var query = Query(new EntityQueryBuilder(Allocator.Temp).WithAll<T>().WithOptions(EntityQueryOptions.IncludeSystems).Parts());
            _singletons[Slot<T>.Type] = query;
            return query;
        }

        public bool ShouldRun()
        {
            if (!State->m_Enabled) return false;
            for (var i = 0; i < Required.Count; i++) if (Required[i].IsEmptyIgnoreFilter) return false;
            if (!NeedsMatch || Queries.Count == 0) return true;
            for (var i = 0; i < Queries.Count; i++) if (!Queries[i].IsEmptyIgnoreFilter) return true;
            return false;
        }

        public void Update()
        {
            if (Handle == default) throw new ObjectDisposedException("SystemHandle", "The system was destroyed");
            var before = SystemState.Current;
            SystemState.Current = State;
            try
            {
                if (!ShouldRun())
                {
                    Stop();
                    return;
                }
                if (!_running)
                {
                    _running = true;
                    OnStart();
                }
                Store.NextVersion();
                for (var i = 0; i < Queries.Count; i++) Queries[i].SetRequiredVersion(State->m_Last);
                try { OnUpdate(); }
                finally
                {
                    State->m_Last = Store.GlobalSystemVersion;
                    Store.NextVersion();
                }
            }
            finally { SystemState.Current = before; }
        }

        public void Stop()
        {
            if (!_running) return;
            _running = false;
            OnStop();
        }

        public void Destroy()
        {
            var before = SystemState.Current;
            SystemState.Current = State;
            try
            {
                Stop();
                OnDestroy();
            }
            finally { SystemState.Current = before; }
        }

        public void Remove()
        {
            Store.BeforeStructuralChange();
            if (Store.Exists(Handle.m_Entity)) Store.Destroy(Handle.m_Entity);
            foreach (var query in Queries)
            {
                var data = QueryTable.All[query.m_Id];
                Store.Queries[Store.Queries.IndexOf(data)] = null;
                data.Drop();
                QueryTable.All[query.m_Id] = null;
            }
        }
    }

    internal sealed unsafe class SystemRecord<T> : SystemRecord where T : unmanaged, ISystem
    {
        T* _system;
        public override void* Memory => _system;

        public override void Create()
        {
            _system = (T*)NativeMemory.AlignedAlloc((nuint)sizeof(T), 64);
            *_system = default;
            try { _system->OnCreate(ref *State); }
            catch (Exception e) when (!CreateThrows) { UnityEngine.Debug.LogException(e); }
        }
        static bool Bursted(string method) => typeof(T).IsDefined(typeof(Unity.Burst.BurstCompileAttribute), false) && typeof(T).GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) is { } found && found.IsDefined(typeof(Unity.Burst.BurstCompileAttribute), false);
        static readonly bool CreateThrows = Bursted("OnCreate"), UpdateThrows = Bursted("OnUpdate"), DestroyThrows = Bursted("OnDestroy");
        public override void OnUpdate()
        {
            try { _system->OnUpdate(ref *State); }
            catch (Exception e) when (!UpdateThrows) { UnityEngine.Debug.LogException(e); }
        }
        public override void OnDestroy()
        {
            try { _system->OnDestroy(ref *State); }
            catch (Exception e) when (!DestroyThrows) { UnityEngine.Debug.LogException(e); }
        }
        public override void OnStart() { if (typeof(ISystemStartStop).IsAssignableFrom(typeof(T))) Boxed(true); }
        public override void OnStop() { if (typeof(ISystemStartStop).IsAssignableFrom(typeof(T))) Boxed(false); }
        void Boxed(bool start)
        {
            object box = *_system;
            if (start) ((ISystemStartStop)box).OnStartRunning(ref *State);
            else ((ISystemStartStop)box).OnStopRunning(ref *State);
            *_system = (T)box;
        }
    }

    internal sealed unsafe class ManagedRecord : SystemRecord
    {
        public ComponentSystemBase System;
        public override void* Memory => throw new InvalidOperationException(Type + " is a managed system");
        public override void Create()
        {
            System = (ComponentSystemBase)Activator.CreateInstance(Type);
            System.Record = this;
            System.Create();
        }
        public override void OnUpdate() => System.Go();
        public override void OnDestroy() => System.Destroy();
        public override void OnStart() => System.Start();
        public override void OnStop() => System.Stop();
    }

    public unsafe struct SystemState
    {
        [ThreadStatic] internal static SystemState* Current;
        [ThreadStatic] internal static bool InJob;
        internal int m_World;
        internal int m_Id;
        internal uint m_Last;
        internal bool m_Enabled;
        internal JobHandle m_Job;
        internal SystemRecord Record => Worlds.All[m_World].Records[m_Id];
        internal EntityStore Store => Worlds.All[m_World].Store;
        public World World => Worlds.All[m_World];
        public WorldUnmanaged WorldUnmanaged => World.Unmanaged;
        public EntityManager EntityManager => World.EntityManager;
        public SystemHandle SystemHandle => Record.Handle;
        public uint GlobalSystemVersion => Store.GlobalSystemVersion;
        public uint LastSystemVersion => m_Last;
        public bool Enabled { get => m_Enabled; set => m_Enabled = value; }
        public ref readonly TimeData Time => ref World.TimeRef;
        public JobHandle Dependency { get => m_Job; set => m_Job = value; }
        public FixedString64Bytes DebugName => Record.Type.Name.Length > 60 ? Record.Type.Name.Substring(0, 60) : Record.Type.Name;
        public void CompleteDependency() => m_Job = default;
        public void RequireForUpdate(EntityQuery query) => Record.Required.Add(query);
        public void RequireForUpdate<T>() => Record.Required.Add(Record.Singleton<T>());
        public void RequireAnyForUpdate(params EntityQuery[] queries) => throw new NotSupportedException();
        public bool ShouldRunSystem() => Record.ShouldRun();
        public ComponentTypeHandle<T> GetComponentTypeHandle<T>(bool isReadOnly = false) where T : unmanaged, IComponentData => new ComponentTypeHandle<T>(Store, isReadOnly, GlobalSystemVersion);
        public BufferTypeHandle<T> GetBufferTypeHandle<T>(bool isReadOnly = false) where T : unmanaged, IBufferElementData => new BufferTypeHandle<T>(Store, isReadOnly, GlobalSystemVersion);
        public DynamicComponentTypeHandle GetDynamicComponentTypeHandle(ComponentType type) => new DynamicComponentTypeHandle(Store, type, GlobalSystemVersion);
        public SharedComponentTypeHandle<T> GetSharedComponentTypeHandle<T>() where T : struct, ISharedComponentData => EntityManager.GetSharedComponentTypeHandle<T>();
        public EntityTypeHandle GetEntityTypeHandle() => EntityManager.GetEntityTypeHandle();
        public ComponentLookup<T> GetComponentLookup<T>(bool isReadOnly = false) where T : unmanaged, IComponentData => new ComponentLookup<T>(Store, isReadOnly);
        public BufferLookup<T> GetBufferLookup<T>(bool isReadOnly = false) where T : unmanaged, IBufferElementData => new BufferLookup<T>(Store, isReadOnly);
        public EntityStorageInfoLookup GetEntityStorageInfoLookup() => EntityManager.GetEntityStorageInfoLookup();
        public EntityQuery GetEntityQuery(params ComponentType[] types) => Record.Query(EntityQueryBuilder.Of(types).Parts());
        public EntityQuery GetEntityQuery(NativeArray<ComponentType> types) => GetEntityQuery(types.ToArray());
        public EntityQuery GetEntityQuery(params EntityQueryDesc[] descs) => Record.Query(EntityQueryBuilder.Of(descs).Parts());
        public EntityQuery GetEntityQuery(in EntityQueryBuilder builder) => Record.Query(builder.Parts());
    }

    public static unsafe partial class SystemAPI
    {
        static ref SystemState State
        {
            get
            {
                if (SystemState.Current == null) throw new InvalidOperationException("SystemAPI can only be used inside a system's OnCreate, OnUpdate or OnDestroy");
                return ref *SystemState.Current;
            }
        }
        static EntityQuery Q<T>() => State.Record.Singleton<T>();
        public static ref readonly TimeData Time => ref State.World.TimeRef;
        public static T GetSingleton<T>() where T : unmanaged, IComponentData => Q<T>().GetSingleton<T>();
        public static bool TryGetSingleton<T>(out T value) where T : unmanaged, IComponentData => Q<T>().TryGetSingleton(out value);
        public static void SetSingleton<T>(T value) where T : unmanaged, IComponentData => Q<T>().SetSingleton(value);
        public static RefRW<T> GetSingletonRW<T>() where T : unmanaged, IComponentData => Q<T>().GetSingletonRW<T>();
        public static bool HasSingleton<T>() => Q<T>().HasSingleton<T>();
        public static Entity GetSingletonEntity<T>() => Q<T>().GetSingletonEntity();
        public static bool TryGetSingletonEntity<T>(out Entity entity) => Q<T>().TryGetSingletonEntity<T>(out entity);
        public static DynamicBuffer<T> GetSingletonBuffer<T>(bool isReadOnly = false) where T : unmanaged, IBufferElementData => Q<T>().GetSingletonBuffer<T>(isReadOnly);
        public static T GetComponent<T>(Entity entity) where T : unmanaged, IComponentData => State.EntityManager.GetComponentData<T>(entity);
        public static void SetComponent<T>(Entity entity, T value) where T : unmanaged, IComponentData => State.EntityManager.SetComponentData(entity, value);
        public static bool HasComponent<T>(Entity entity) where T : unmanaged, IComponentData => State.EntityManager.HasComponent<T>(entity);
        public static DynamicBuffer<T> GetBuffer<T>(Entity entity) where T : unmanaged, IBufferElementData => State.EntityManager.GetBuffer<T>(entity);
        public static bool HasBuffer<T>(Entity entity) where T : unmanaged, IBufferElementData => State.EntityManager.HasBuffer<T>(entity);
        public static bool Exists(Entity entity) => State.EntityManager.Exists(entity);
        public static ComponentTypeHandle<T> GetComponentTypeHandle<T>(bool isReadOnly = false) where T : unmanaged, IComponentData => State.GetComponentTypeHandle<T>(isReadOnly);
        public static BufferTypeHandle<T> GetBufferTypeHandle<T>(bool isReadOnly = false) where T : unmanaged, IBufferElementData => State.GetBufferTypeHandle<T>(isReadOnly);
        public static EntityTypeHandle GetEntityTypeHandle() => State.GetEntityTypeHandle();
        public static ComponentLookup<T> GetComponentLookup<T>(bool isReadOnly = false) where T : unmanaged, IComponentData => State.GetComponentLookup<T>(isReadOnly);
        public static BufferLookup<T> GetBufferLookup<T>(bool isReadOnly = false) where T : unmanaged, IBufferElementData => State.GetBufferLookup<T>(isReadOnly);
        public static EntityStorageInfoLookup GetEntityStorageInfoLookup() => State.GetEntityStorageInfoLookup();
        public static EntityQueryBuilder QueryBuilder() => new EntityQueryBuilder(Allocator.Temp);
    }

    internal static class Worlds
    {
        public static World[] All = new World[16];
        static int count = 1;
        static readonly object Gate = new object();
        public static int Add(World world)
        {
            lock (Gate)
            {
                if (count == All.Length) Array.Resize(ref All, count * 2);
                All[count] = world;
                return count++;
            }
        }
    }

    public struct WorldUnmanaged : IEquatable<WorldUnmanaged>
    {
        internal int m_World;
        internal readonly World World => Worlds.All[m_World];
        public readonly bool IsCreated => m_World != 0 && World.IsCreated;
        public readonly EntityManager EntityManager => World.EntityManager;
        public readonly WorldFlags Flags => World.Flags;
        public readonly FixedString128Bytes Name => World.Name;
        public readonly ref readonly TimeData Time => ref World.TimeRef;
        public readonly unsafe ref T GetUnsafeSystemRef<T>(SystemHandle handle) where T : unmanaged, ISystem => ref *(T*)World.Find(handle).Memory;
        public readonly unsafe ref SystemState ResolveSystemStateRef(SystemHandle handle) => ref *World.Find(handle).State;
        public readonly unsafe SystemState* ResolveSystemState(SystemHandle handle) => World.Find(handle).State;
        public readonly bool IsSystemValid(SystemHandle handle) => World.IsSystemValid(handle);
        public readonly SystemHandle GetExistingUnmanagedSystem<T>() where T : unmanaged, ISystem => World.GetExistingSystem(typeof(T));
        public readonly SystemHandle GetExistingUnmanagedSystem(Type type) => World.GetExistingSystem(type);
        public readonly bool Equals(WorldUnmanaged other) => m_World == other.m_World;
        public override readonly bool Equals(object obj) => obj is WorldUnmanaged other && Equals(other);
        public override readonly int GetHashCode() => m_World;
    }

    public unsafe class World : IDisposable
    {
        public static World DefaultGameObjectInjectionWorld { get; set; }
        static readonly List<World> Living = new List<World>();
        public static World[] All => Living.ToArray();
        internal readonly int Id;
        internal readonly EntityStore Store;
        internal readonly Dictionary<int, SystemRecord> Records = new Dictionary<int, SystemRecord>();
        readonly List<SystemRecord> _order = new List<SystemRecord>();
        int _next = 1;
        TimeData _time;
        readonly Stack<TimeData> _times = new Stack<TimeData>();
        public string Name { get; }
        public WorldFlags Flags { get; }
        public bool IsCreated { get; private set; } = true;
        public ulong SequenceNumber => (ulong)Id;
        public EntityManager EntityManager => new EntityManager { m_Store = Store.Id };
        public WorldUnmanaged Unmanaged => new WorldUnmanaged { m_World = Id };
        public ref TimeData Time => ref _time;
        internal ref TimeData TimeRef => ref _time;
        public int Version => _next;
        public IReadOnlyList<ComponentSystemBase> Systems => _order.OfType<ManagedRecord>().Select(static r => r.System).ToList();

        public World(string name) : this(name, WorldFlags.Simulation) { }
        public World(string name, WorldFlags flags)
        {
            Name = name;
            Flags = flags;
            Store = new EntityStore { World = this };
            Id = Worlds.Add(this);
            lock (Living) Living.Add(this);
        }
        public World(string name, WorldFlags flags, AllocatorManager.AllocatorHandle allocator) : this(name, flags) { }

        public void SetTime(TimeData time) => _time = time;
        public void PushTime(TimeData time) { _times.Push(_time); _time = time; }
        public void PopTime() => _time = _times.Pop();

        internal SystemRecord Find(SystemHandle handle)
        {
            if (handle == default) throw new NullReferenceException("The SystemHandle is null");
            if (handle.m_World != Id || !Records.TryGetValue(handle.m_Id, out var record)) throw new InvalidOperationException("The system does not exist in world " + Name + " or was destroyed");
            return record;
        }

        public bool IsSystemValid(SystemHandle handle) => handle.m_World == Id && Records.ContainsKey(handle.m_Id);

        SystemRecord Make(Type type)
        {
            SystemRecord record;
            if (type.IsValueType)
            {
                if (!typeof(ISystem).IsAssignableFrom(type)) throw new ArgumentException(type + " is not an ISystem");
                record = (SystemRecord)Activator.CreateInstance(typeof(SystemRecord<>).MakeGenericType(type));
            }
            else record = new ManagedRecord();
            var id = _next++;
            record.World = this;
            record.Store = Store;
            record.Type = type;
            record.NeedsMatch = type.GetCustomAttribute<RequireMatchingQueriesForUpdateAttribute>() != null;
            record.State = (SystemState*)NativeMemory.AlignedAlloc((nuint)sizeof(SystemState), 64);
            *record.State = new SystemState { m_World = Id, m_Id = id, m_Enabled = true };
            Store.BeforeStructuralChange();
            var entity = EntityManager.CreateEntity(ComponentType.ReadWrite<SystemInstance>());
            EntityManager.SetComponentData(entity, new SystemInstance { Id = id });
            record.Handle = new SystemHandle { m_World = Id, m_Id = id, m_Entity = entity };
            Records[id] = record;
            _order.Add(record);
            var before = SystemState.Current;
            SystemState.Current = record.State;
            try { record.Create(); }
            catch
            {
                Records.Remove(id);
                _order.Remove(record);
                throw;
            }
            finally { SystemState.Current = before; }
            return record;
        }

        SystemRecord Existing(Type type)
        {
            for (var i = 0; i < _order.Count; i++) if (_order[i].Type == type) return _order[i];
            return null;
        }

        public SystemHandle CreateSystem<T>() => Make(typeof(T)).Handle;
        public SystemHandle CreateSystem(Type type) => Make(type).Handle;
        public SystemHandle CreateSystem(SystemTypeIndex type) => Make(TypeManager.GetSystemType(type)).Handle;
        public SystemHandle GetExistingSystem<T>() => GetExistingSystem(typeof(T));
        public SystemHandle GetExistingSystem(Type type) => Existing(type)?.Handle ?? default;
        public SystemHandle GetOrCreateSystem<T>() => GetOrCreateSystem(typeof(T));
        public SystemHandle GetOrCreateSystem(Type type) => (Existing(type) ?? Make(type)).Handle;
        public SystemHandle GetOrCreateSystem(SystemTypeIndex type) => GetOrCreateSystem(TypeManager.GetSystemType(type));
        public T CreateSystemManaged<T>() where T : ComponentSystemBase, new() => (T)((ManagedRecord)Make(typeof(T))).System;
        public ComponentSystemBase CreateSystemManaged(Type type) => ((ManagedRecord)Make(type)).System;
        public T GetOrCreateSystemManaged<T>() where T : ComponentSystemBase => (T)((ManagedRecord)(Existing(typeof(T)) ?? Make(typeof(T)))).System;
        public ComponentSystemBase GetOrCreateSystemManaged(Type type) => ((ManagedRecord)(Existing(type) ?? Make(type))).System;
        public T GetExistingSystemManaged<T>() where T : ComponentSystemBase => (T)((ManagedRecord)Existing(typeof(T)))?.System;
        public ComponentSystemBase GetExistingSystemManaged(Type type) => ((ManagedRecord)Existing(type))?.System;

        public NativeList<SystemHandle> GetOrCreateSystemsAndLogException(NativeList<SystemTypeIndex> types, AllocatorManager.AllocatorHandle allocator)
        {
            var result = new NativeList<SystemHandle>(types.Length, allocator);
            foreach (var type in types) result.Add(GetOrCreateSystem(type));
            return result;
        }

        public void DestroySystem(SystemHandle handle)
        {
            var record = Find(handle);
            record.Destroy();
            Drop(record);
        }
        public void DestroySystemManaged(ComponentSystemBase system) => DestroySystem(system.SystemHandle);

        void Drop(SystemRecord record)
        {
            record.Remove();
            Records.Remove(record.Handle.m_Id);
            _order.Remove(record);
        }

        public void DestroyAllSystemsAndLogException(out bool errors)
        {
            errors = false;
            var all = _order.ToArray();
            for (var i = all.Length - 1; i >= 0; i--)
            {
                var before = SystemState.Current;
                SystemState.Current = all[i].State;
                try { all[i].Stop(); }
                catch (Exception e) { UnityEngine.Debug.LogException(e); errors = true; }
                finally { SystemState.Current = before; }
            }
            for (var i = all.Length - 1; i >= 0; i--)
            {
                try { all[i].Destroy(); }
                catch (Exception e) { UnityEngine.Debug.LogException(e); errors = true; }
            }
            for (var i = all.Length - 1; i >= 0; i--) Drop(all[i]);
        }

        public void Update()
        {
            GetExistingSystemManaged<InitializationSystemGroup>()?.Update();
            GetExistingSystemManaged<SimulationSystemGroup>()?.Update();
            GetExistingSystemManaged<PresentationSystemGroup>()?.Update();
        }

        public void Dispose()
        {
            if (!IsCreated) throw new ArgumentException("The World has already been Disposed.");
            DestroyAllSystemsAndLogException(out _);
            Store.Dispose();
            IsCreated = false;
            lock (Living) Living.Remove(this);
            if (DefaultGameObjectInjectionWorld == this) DefaultGameObjectInjectionWorld = null;
        }

        public static void DisposeAllWorlds() { foreach (var world in All) world.Dispose(); }
        public override string ToString() => Name;
    }

    public abstract unsafe class ComponentSystemBase
    {
        internal ManagedRecord Record;
        public ref SystemState CheckedStateRef => ref *Record.State;
        public World World => Record.World;
        public WorldUnmanaged WorldUnmanaged => World.Unmanaged;
        public EntityManager EntityManager => World.EntityManager;
        public SystemHandle SystemHandle => Record.Handle;
        public bool Enabled { get => Record.State->m_Enabled; set => Record.State->m_Enabled = value; }
        public uint GlobalSystemVersion => Record.Store.GlobalSystemVersion;
        public uint LastSystemVersion => Record.State->m_Last;
        protected virtual void OnCreate() { }
        protected virtual void OnStartRunning() { }
        protected virtual void OnStopRunning() { }
        protected virtual void OnDestroy() { }
        internal void Create() => OnCreate();
        internal void Start() => OnStartRunning();
        internal void Stop() => OnStopRunning();
        internal void Destroy() => OnDestroy();
        internal abstract void Go();
        public void Update() => Record.Update();
        public void RequireForUpdate(EntityQuery query) => CheckedStateRef.RequireForUpdate(query);
        public void RequireForUpdate<T>() => CheckedStateRef.RequireForUpdate<T>();
        protected EntityQuery GetEntityQuery(params ComponentType[] types) => CheckedStateRef.GetEntityQuery(types);
        protected EntityQuery GetEntityQuery(in EntityQueryBuilder builder) => CheckedStateRef.GetEntityQuery(in builder);
        public ComponentTypeHandle<T> GetComponentTypeHandle<T>(bool isReadOnly = false) where T : unmanaged, IComponentData => CheckedStateRef.GetComponentTypeHandle<T>(isReadOnly);
        public BufferTypeHandle<T> GetBufferTypeHandle<T>(bool isReadOnly = false) where T : unmanaged, IBufferElementData => CheckedStateRef.GetBufferTypeHandle<T>(isReadOnly);
        public EntityTypeHandle GetEntityTypeHandle() => CheckedStateRef.GetEntityTypeHandle();
    }

    public abstract unsafe class SystemBase : ComponentSystemBase
    {
        protected JobHandle Dependency { get => CheckedStateRef.Dependency; set => CheckedStateRef.Dependency = value; }
        protected void CompleteDependency() => CheckedStateRef.CompleteDependency();
        protected abstract void OnUpdate();
        internal override void Go() => OnUpdate();
    }

    public interface IRateManager { bool ShouldGroupUpdate(ComponentSystemGroup group); float Timestep { get; set; } }

    public static class RateUtils
    {
        public class FixedRateSimpleManager : IRateManager
        {
            bool _pushed;
            public float Timestep { get; set; }
            public FixedRateSimpleManager(float step) => Timestep = step;
            public bool ShouldGroupUpdate(ComponentSystemGroup group)
            {
                if (_pushed) { group.World.PopTime(); _pushed = false; return false; }
                group.World.PushTime(new TimeData(group.World.Time.ElapsedTime, Timestep));
                return _pushed = true;
            }
        }
    }

    public abstract class ComponentSystemGroup : ComponentSystemBase
    {
        readonly List<SystemHandle> _systems = new List<SystemHandle>();
        bool _dirty;
        public bool EnableSystemSorting { get; set; } = true;
        public IRateManager RateManager { get; set; }
        public void SetRateManagerCreateAllocator(IRateManager manager) => RateManager = manager;

        public void AddSystemToUpdateList(SystemHandle system)
        {
            if (_systems.Contains(system)) return;
            _systems.Add(system);
            _dirty = true;
        }
        public void AddSystemToUpdateList(ComponentSystemBase system) => AddSystemToUpdateList(system.SystemHandle);
        public void RemoveSystemFromUpdateList(SystemHandle system) => _systems.Remove(system);
        public NativeList<SystemHandle> GetAllSystems(AllocatorManager.AllocatorHandle allocator)
        {
            var result = new NativeList<SystemHandle>(16, allocator);
            foreach (var system in _systems) result.Add(system);
            return result;
        }

        public void SortSystems()
        {
            _dirty = false;
            foreach (var handle in _systems)
                if (World.Find(handle) is ManagedRecord { System: ComponentSystemGroup inner }) inner.SortSystems();
            if (!EnableSystemSorting) return;
            var records = _systems.ConvertAll(World.Find);
            int Bucket(Type type)
            {
                foreach (var attribute in type.GetCustomAttributes<UpdateInGroupAttribute>())
                    if (attribute.GroupType == GetType()) return attribute.OrderFirst ? 0 : attribute.OrderLast ? 2 : 1;
                return 1;
            }
            records.Sort((a, b) => Bucket(a.Type) != Bucket(b.Type) ? Bucket(a.Type).CompareTo(Bucket(b.Type)) : string.CompareOrdinal(a.Type.FullName, b.Type.FullName));
            var after = records.ConvertAll(static _ => new HashSet<int>());
            for (var i = 0; i < records.Count; i++)
            {
                foreach (var attribute in records[i].Type.GetCustomAttributes<UpdateAfterAttribute>())
                {
                    var at = records.FindIndex(r => r.Type == attribute.SystemType);
                    if (at >= 0 && Bucket(records[at].Type) == Bucket(records[i].Type)) after[i].Add(at);
                }
                foreach (var attribute in records[i].Type.GetCustomAttributes<UpdateBeforeAttribute>())
                {
                    var at = records.FindIndex(r => r.Type == attribute.SystemType);
                    if (at >= 0 && Bucket(records[at].Type) == Bucket(records[i].Type)) after[at].Add(i);
                }
            }
            var done = new HashSet<int>();
            _systems.Clear();
            while (done.Count < records.Count)
            {
                var next = -1;
                for (var i = 0; i < records.Count && next < 0; i++)
                    if (!done.Contains(i) && after[i].IsSubsetOf(done)) next = i;
                if (next < 0) throw new InvalidOperationException("The UpdateBefore / UpdateAfter attributes in " + GetType() + " make a cycle");
                done.Add(next);
                _systems.Add(records[next].Handle);
            }
        }

        protected virtual void OnUpdate()
        {
            if (_dirty) SortSystems();
            if (RateManager == null)
            {
                All();
                return;
            }
            while (RateManager.ShouldGroupUpdate(this)) All();
        }

        void All()
        {
            foreach (var system in _systems.ToArray())
            {
                if (!World.IsSystemValid(system)) continue;
                try { World.Find(system).Update(); }
                catch (Exception e) { UnityEngine.Debug.LogException(e); }
            }
        }
        internal override void Go() => OnUpdate();
    }

    public class InitializationSystemGroup : ComponentSystemGroup { }
    public class SimulationSystemGroup : ComponentSystemGroup { }
    public class PresentationSystemGroup : ComponentSystemGroup { }
    [UpdateInGroup(typeof(SimulationSystemGroup), OrderFirst = true)]
    public class FixedStepSimulationSystemGroup : ComponentSystemGroup { public float Timestep { get; set; } = 1f / 60f; }
    [UpdateInGroup(typeof(FixedStepSimulationSystemGroup), OrderFirst = true)]
    public class BeginFixedStepSimulationEntityCommandBufferSystem : ComponentSystemGroup { }
    [UpdateInGroup(typeof(FixedStepSimulationSystemGroup), OrderLast = true)]
    public class EndFixedStepSimulationEntityCommandBufferSystem : ComponentSystemGroup { }
    [UpdateInGroup(typeof(SimulationSystemGroup), OrderFirst = true)]
    public class VariableRateSimulationSystemGroup : ComponentSystemGroup { }
    [UpdateInGroup(typeof(SimulationSystemGroup), OrderLast = true)]
    public class LateSimulationSystemGroup : ComponentSystemGroup { }

    public static class DefaultWorldInitialization
    {
        public static World Initialize(string name, bool editorWorld = false)
        {
            var world = new World(name, WorldFlags.Game);
            World.DefaultGameObjectInjectionWorld = world;
            AddSystemsToRootLevelSystemGroups(world, GetAllSystems(WorldSystemFilterFlags.Default));
            return world;
        }

        static bool IsSystem(Type type) => !type.IsAbstract && !type.ContainsGenericParameters && (typeof(ComponentSystemBase).IsAssignableFrom(type) || type.IsValueType && typeof(ISystem).IsAssignableFrom(type));

        public static IReadOnlyList<Type> GetAllSystems(WorldSystemFilterFlags flags, bool requireExecuteInEditor = false)
        {
            var result = new List<Type>();
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.IsDynamic || assembly.GetName().Name.StartsWith("System.", StringComparison.Ordinal)) continue;
                Type[] types;
                try { types = assembly.GetTypes(); }
                catch (ReflectionTypeLoadException) { continue; }
                foreach (var type in types)
                    if (IsSystem(type) && !type.IsDefined(typeof(DisableAutoCreationAttribute), true)) result.Add(type);
                foreach (var attribute in assembly.GetCustomAttributes<RegisterGenericSystemTypeAttribute>()) result.Add(attribute.ConcreteType);
            }
            return result;
        }

        public static NativeList<SystemTypeIndex> GetAllSystemTypeIndices(WorldSystemFilterFlags flags = WorldSystemFilterFlags.Default, bool requireExecuteInEditor = false)
        {
            var result = new NativeList<SystemTypeIndex>(16, Allocator.Temp);
            foreach (var type in GetAllSystems(flags)) result.Add(TypeManager.GetSystemTypeIndex(type));
            return result;
        }

        public static void AddSystemsToRootLevelSystemGroups(World world, NativeList<SystemTypeIndex> types)
        {
            var list = new List<Type>();
            foreach (var type in types) list.Add(TypeManager.GetSystemType(type));
            AddSystemsToRootLevelSystemGroups(world, list);
        }
        public static void AddSystemsToRootLevelSystemGroups(World world, params Type[] types) => AddSystemsToRootLevelSystemGroups(world, (IReadOnlyList<Type>)types);
        public static void AddSystemsToRootLevelSystemGroups(World world, IReadOnlyList<Type> types)
        {
            var roots = new[] { typeof(InitializationSystemGroup), typeof(SimulationSystemGroup), typeof(PresentationSystemGroup) };
            foreach (var root in roots) world.GetOrCreateSystemManaged(root);
            foreach (var type in types) if (!roots.Contains(type)) world.GetOrCreateSystem(type);
            foreach (var type in types)
            {
                if (roots.Contains(type)) continue;
                var groups = type.GetCustomAttributes<UpdateInGroupAttribute>().Select(static a => a.GroupType).ToArray();
                if (groups.Length == 0) groups = new[] { typeof(SimulationSystemGroup) };
                foreach (var group in groups)
                    if (typeof(ComponentSystemGroup).IsAssignableFrom(group)) ((ComponentSystemGroup)world.GetOrCreateSystemManaged(group)).AddSystemToUpdateList(world.GetExistingSystem(type));
            }
            foreach (var root in roots) ((ComponentSystemGroup)world.GetExistingSystemManaged(root)).SortSystems();
        }
    }

    public struct EntityCommandBuffer : IDisposable
    {
        List<Action<EntityManager>> _commands;
        public EntityCommandBuffer(AllocatorManager.AllocatorHandle allocator) => _commands = new List<Action<EntityManager>>();
        public bool IsCreated => _commands != null;
        public void DestroyEntity(Entity entity) => _commands.Add(m => m.DestroyEntity(entity));
        public ParallelWriter AsParallelWriter() => new ParallelWriter { Buffer = this };
        public struct ParallelWriter
        {
            internal EntityCommandBuffer Buffer;
            public void AddComponent<T>(int sortKey, Entity entity) => Buffer.AddComponent<T>(entity);
        }
        public void AddComponent<T>(Entity entity, T value) where T : unmanaged, IComponentData => _commands.Add(m => m.AddComponentData(entity, value));
        public void AddComponent<T>(Entity entity) => _commands.Add(m => m.AddComponent<T>(entity));
        public void AddComponent(Entity entity, ComponentType type) => _commands.Add(m => m.AddComponent(entity, type));
        public void RemoveComponent<T>(Entity entity) => _commands.Add(m => m.RemoveComponent<T>(entity));
        public void SetComponent<T>(Entity entity, T value) where T : unmanaged, IComponentData => _commands.Add(m => m.SetComponentData(entity, value));
        public void SetComponentEnabled<T>(Entity entity, bool value) where T : unmanaged, IEnableableComponent => _commands.Add(m => m.SetComponentEnabled<T>(entity, value));
        public void AppendToBuffer<T>(Entity entity, T value) where T : unmanaged, IBufferElementData => _commands.Add(m => m.GetBuffer<T>(entity).Add(value));
        public void Playback(EntityManager manager) { foreach (var command in _commands) command(manager); _commands.Clear(); }
        public void Dispose() => _commands = null;
    }
}
