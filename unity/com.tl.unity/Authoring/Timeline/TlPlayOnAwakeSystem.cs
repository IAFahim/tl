#if TL_ENTITIES || TL_STANDIN
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;

namespace Tl.Unity
{
#if TL_ENTITIES
    [InternalBufferCapacity(1)]
    public struct TlBoundActor : IBufferElementData
    {
        public Entity Target;
    }

    [InternalBufferCapacity(1)]
    public struct TlBoundAsset : IBufferElementData
    {
        public global::Unity.Entities.Hash128 Original;
    }

    [BurstCompile]
    [UpdateInGroup(typeof(TimelineSimulationGroup), OrderFirst = true)]
    [UpdateBefore(typeof(TlRequestResolveSystem))]
    public partial struct TlBoundRequestSystem : ISystem
    {
        EntityQuery _owners;
        RouteCommands _route;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _owners = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<TlBoundActor, TlBoundAsset, TimelineRequest>().Build(ref state);
            _owners.SetChangedVersionFilter(ComponentType.ReadOnly<TimelineRequest>());
            _route = new RouteCommands
            {
                Entities = state.GetEntityTypeHandle(),
                Actors = state.GetBufferTypeHandle<TlBoundActor>(true),
                Originals = state.GetBufferTypeHandle<TlBoundAsset>(true),
                Commands = state.GetBufferLookup<TimelineRequest>(),
                Sets = state.GetBufferLookup<TlTimelineSet>(true),
                DisabledActors = state.GetComponentLookup<Disabled>(true)
            };
            state.RequireForUpdate(_owners);
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            if (_owners.IsEmpty) return;
            _route.Entities.Update(ref state);
            _route.Actors.Update(ref state);
            _route.Originals.Update(ref state);
            _route.Commands.Update(ref state);
            _route.Sets.Update(ref state);
            _route.DisabledActors.Update(ref state);
            state.CompleteDependency();
            _route.Run(_owners);
        }

        [BurstCompile]
        struct RouteCommands : IJobChunk
        {
            [ReadOnly] public EntityTypeHandle Entities;
            [ReadOnly] public BufferTypeHandle<TlBoundActor> Actors;
            [ReadOnly] public BufferTypeHandle<TlBoundAsset> Originals;
            public BufferLookup<TimelineRequest> Commands;
            [ReadOnly] public BufferLookup<TlTimelineSet> Sets;
            [ReadOnly] public ComponentLookup<Disabled> DisabledActors;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in global::Unity.Burst.Intrinsics.v128 chunkEnabledMask)
            {
                var owners = chunk.GetNativeArray(Entities);
                var actors = chunk.GetBufferAccessorRO(ref Actors);
                var originals = chunk.GetBufferAccessorRO(ref Originals);
                for (var row = 0; row < chunk.Count; row++)
                    Forward(owners[row], actors[row], originals[row]);
            }

            void Forward(Entity owner, DynamicBuffer<TlBoundActor> actors, DynamicBuffer<TlBoundAsset> originals)
            {
                var requests = Commands;
                var sets = Sets;
                var disabled = DisabledActors;
                var commands = requests[owner];
                if (commands.Length == 0) return;
                var slots = sets[owner];
                for (var i = 0; i < commands.Length; i++)
                {
                    var request = commands[i];
                    var slot = -1;
                    if (UsesTimeline(request.Op))
                    {
                        for (var s = 0; s < slots.Length && s < originals.Length; s++)
                        {
                            if (request.Asset.IsValid ? request.Asset != originals[s].Original && request.Asset != slots[s].Blob.Value.Asset :
                                request.Timeline == 0 || request.Timeline != slots[s].Id) continue;
                            slot = s;
                            request.Asset = default;
                            request.Timeline = slots[s].Id;
                            commands[i] = request;
                            break;
                        }
                        if (slot < 0) continue;
                    }
                    for (var j = 0; j < actors.Length; j++)
                    {
                        var target = actors[j].Target;
                        if (!requests.HasBuffer(target) || !sets.HasBuffer(target) || disabled.HasComponent(target)) continue;
                        if (slot >= 0)
                        {
                            var remote = sets[target];
                            if (slot >= remote.Length || remote[slot].Id == 0) continue;
                            request.Timeline = remote[slot].Id;
                        }
                        requests[target].Add(request);
                    }
                }
            }

            static bool UsesTimeline(global::Tl.RequestOp op)
            {
                return op == global::Tl.RequestOp.Start || op == global::Tl.RequestOp.Stop || op == global::Tl.RequestOp.Pause ||
                    op == global::Tl.RequestOp.Resume || op == global::Tl.RequestOp.Seek || op == global::Tl.RequestOp.Reverse ||
                    op == global::Tl.RequestOp.Speed;
            }
        }
    }
#endif

    [BurstCompile]
    [UpdateInGroup(typeof(InitializationSystemGroup))]
    [UpdateAfter(typeof(TlTimelineRegisterSystem))]
    public partial struct TlPlayOnAwakeSystem : ISystem
    {
        EntityQuery _ready;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _ready = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<TlPlayOnAwake, TlTimelineSet, TimelineRequest>()
                .WithDisabled<TlUnregistered>()
                .Build(ref state);
            state.RequireForUpdate(_ready);
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            if (_ready.IsEmpty)
                return;
            var manager = state.EntityManager;
            var entities = _ready.ToEntityArray(Allocator.Temp);
            for (var i = 0; i < entities.Length; i++)
            {
                var entity = entities[i];
                var start = manager.GetComponentData<TlPlayOnAwake>(entity);
                var set = manager.GetBuffer<TlTimelineSet>(entity, true);
                var id = start.Slot >= 0 && start.Slot < set.Length ? set[start.Slot].Id : (ushort)0;
                if (id != 0)
                    manager.GetBuffer<TimelineRequest>(entity).Add(TimelineRequest.Start(0, id, start.At));
                if (manager.HasBuffer<TlAlsoPlayOnAwake>(entity))
                {
                    var alsoOnAwake = manager.GetBuffer<TlAlsoPlayOnAwake>(entity, true);
                    for (var k = 0; k < alsoOnAwake.Length; k++)
                    {
                        var slot = alsoOnAwake[k].Slot;
                        var alsoId = slot >= 0 && slot < set.Length ? set[slot].Id : (ushort)0;
                        if (alsoId != 0)
                            manager.GetBuffer<TimelineRequest>(entity).Add(TimelineRequest.Start(0, alsoId));
                    }
                }
                manager.SetComponentEnabled<TlPlayOnAwake>(entity, false);
            }
        }
    }
}
#endif
