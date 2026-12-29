#if TL_ENTITIES || TL_STANDIN
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;

namespace Tl.Unity
{
    [UpdateInGroup(typeof(FixedStepSimulationSystemGroup), OrderFirst = true)]
    [UpdateBefore(typeof(BeginFixedStepSimulationEntityCommandBufferSystem))]
    public unsafe partial struct TlRewindSystem : ISystem
    {
        EntityQuery _asked, _open;

        public void OnCreate(ref SystemState state)
        {
            _asked = state.GetEntityQuery(ComponentType.ReadOnly<TlRewind>());
            _open = state.GetEntityQuery(ComponentType.ReadWrite<TlRewindBuffer>());
            state.RequireForUpdate(new EntityQueryBuilder(Allocator.Temp).WithAny<TlRewind, TlRewindBuffer>().Build(ref state));
        }

        public void OnDestroy(ref SystemState state)
        {
            if (_open.IsEmptyIgnoreFilter) return;
            state.EntityManager.CompleteAllTrackedJobs();
            RewindWorld.Release(_open.GetSingleton<TlRewindBuffer>().World);
            state.EntityManager.RemoveComponent<TlRewindBuffer>(_open);
        }

        public void OnUpdate(ref SystemState state)
        {
            var manager = state.EntityManager;
            if (_open.IsEmptyIgnoreFilter)
            {
                if (_asked.IsEmptyIgnoreFilter) return;
                RewindRun.Open(manager, _asked.GetSingletonEntity());
            }
            var buffer = _open.GetSingleton<TlRewindBuffer>();
            if (_asked.IsEmptyIgnoreFilter)
            {
                buffer.Dispose(manager);
                return;
            }
            if (!buffer.Looking && RewindRun.IsStale(buffer.World)) RewindRun.Restart(manager, buffer.World);
            using var requests = manager.GetBuffer<TlRewindRequest>(_asked.GetSingletonEntity()).ToNativeArray(Allocator.Temp);
            if (requests.Length == 0) return;
            manager.GetBuffer<TlRewindRequest>(_asked.GetSingletonEntity()).Clear();
            foreach (var request in requests)
                switch (request.Op)
                {
                    case TlRewindOp.GoTo: buffer.GoTo(manager, request.Tick); break;
                    case TlRewindOp.Back: buffer.Back(manager, request.Tick); break;
                    case TlRewindOp.Forward: buffer.Forward(manager, request.Tick); break;
                    case TlRewindOp.Return: buffer.Return(manager); break;
                    case TlRewindOp.Resume: buffer.Resume(manager); break;
                    case TlRewindOp.Rewind: if (buffer.GoTo(manager, request.Tick)) buffer.Resume(manager); break;
                }
        }
    }

    [UpdateInGroup(typeof(FixedStepSimulationSystemGroup), OrderLast = true)]
    [UpdateAfter(typeof(EndFixedStepSimulationEntityCommandBufferSystem))]
    public unsafe partial struct TlRewindRecordSystem : ISystem
    {
        EntityQuery _open, _dead, _tick;
        EntityTypeHandle _entities;
        EntityStorageInfoLookup _storage;
        ComponentTypeHandle<TlDestroyed> _destroyed;
        ComponentTypeHandle<Disabled> _disabled;

        public void OnCreate(ref SystemState state)
        {
            _entities = state.GetEntityTypeHandle();
            _storage = state.GetEntityStorageInfoLookup();
            _destroyed = state.GetComponentTypeHandle<TlDestroyed>(true);
            _disabled = state.GetComponentTypeHandle<Disabled>(true);
            _open = state.GetEntityQuery(ComponentType.ReadOnly<TlRewindBuffer>());
            state.GetEntityQuery(ComponentType.ReadOnly<TimelineParams>());
            _tick = new EntityQueryBuilder(Allocator.Temp).WithAll<TimelineKindTick>().WithOptions(EntityQueryOptions.IncludeSystems).Build(ref state);
            _dead = new EntityQueryBuilder(Allocator.Temp).WithAll<TlDestroyed>().Build(ref state);
            state.RequireForUpdate(new EntityQueryBuilder(Allocator.Temp).WithAny<TlRewindBuffer, TlDestroyed>().Build(ref state));
        }

        public void OnUpdate(ref SystemState state)
        {
            var manager = state.EntityManager;
            var buffer = _open.IsEmptyIgnoreFilter ? default : _open.GetSingleton<TlRewindBuffer>();
            if (!_dead.IsEmptyIgnoreFilter)
            {
                using var dead = _dead.ToEntityArray(Allocator.Temp);
                foreach (var entity in dead)
                {
                    if (!buffer.IsCreated) manager.DestroyEntity(entity);
                    else RewindRun.Bury(manager, buffer, entity);
                }
            }
            if (!buffer.IsCreated || buffer.Looking) return;
            var world = buffer.World;
            world->Job.Complete();
            if (RewindRun.IsStale(world))
            {
                RewindRun.Record(manager, world);
                return;
            }
            RewindRun.Advance(world);
            RewindRun.Dig(manager, world, world->Oldest);
            var handles = default(RewindHandles);
            for (var i = 0; i < world->Types.Length; i++) *RewindHandles.At(&handles, i) = state.GetDynamicComponentTypeHandle(ComponentType.ReadOnly(world->Types[i].Type.TypeIndex));
            _entities.Update(ref state);
            _storage.Update(ref state);
            _destroyed.Update(ref state);
            _disabled.Update(ref state);
            var dependency = _tick.IsEmptyIgnoreFilter ? state.Dependency : JobHandle.CombineDependencies(state.Dependency, *_tick.GetSingleton<TimelineKindTick>().Last);
            state.Dependency = RewindRun.Schedule(world, ref handles, _entities, _storage, _destroyed, _disabled, state.GlobalSystemVersion, true, dependency);
        }
    }

    [DisableAutoCreation]
    internal partial struct RewindAccessSystem : ISystem
    {
    }
}
#endif
