#if TL_ENTITIES || TL_STANDIN
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Tl.Unity.Tracks.Editor")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Tl.Unity.Tracks.Tests")]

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

    internal struct TlBoundOwner : IComponentData
    {
        public Entity Value;
    }

    internal struct TlBoundLifetime : ICleanupComponentData
    {
    }

    [BurstCompile]
    [UpdateInGroup(typeof(TimelineSimulationGroup), OrderFirst = true)]
    [UpdateBefore(typeof(TlPickRequestSystem))]
    [UpdateBefore(typeof(TlRequestResolveSystem))]
    public partial struct TlBoundRequestSystem : ISystem
    {
        EntityQuery _owners;
        EntityQuery _newOwners;
        EntityQuery _destroyed;
        EntityQuery _disabled;
        EntityQuery _inactiveRequests;
        EntityQuery _receivers;
        RouteCommands _route;
        StopReceivers _stop;
        DiscardRequests _discard;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _owners = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<TlBoundActor, TlBoundAsset, TimelineRequest>().Build(ref state);
            _owners.SetChangedVersionFilter(ComponentType.ReadOnly<TimelineRequest>());
            _newOwners = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<TlBoundActor>().WithAbsent<TlBoundLifetime>().Build(ref state);
            _destroyed = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<TlBoundLifetime>().WithAbsent<TlBoundActor>().Build(ref state);
            _disabled = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<TlBoundLifetime, Disabled>().WithOptions(EntityQueryOptions.IncludeDisabledEntities).Build(ref state);
            _inactiveRequests = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<TlBoundActor, Disabled>().WithAllRW<TimelineRequest>()
                .WithOptions(EntityQueryOptions.IncludeDisabledEntities).Build(ref state);
            _inactiveRequests.SetChangedVersionFilter(ComponentType.ReadWrite<TimelineRequest>());
            _receivers = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<TlBoundOwner, Playback>().WithAllRW<TimelineRequest>()
                .WithOptions(EntityQueryOptions.IncludeDisabledEntities).Build(ref state);
            _route = new RouteCommands
            {
                Entities = state.GetEntityTypeHandle(),
                Storage = state.GetEntityStorageInfoLookup(),
                Actors = state.GetBufferTypeHandle<TlBoundActor>(true),
                Originals = state.GetBufferTypeHandle<TlBoundAsset>(true),
                Commands = state.GetBufferTypeHandle<TimelineRequest>(false),
                Sets = state.GetBufferLookup<TlTimelineSet>(true),
                DisabledActors = state.GetComponentLookup<Disabled>(true)
            };
            _stop = new StopReceivers
            {
                Owners = state.GetComponentTypeHandle<TlBoundOwner>(true),
                Lifetimes = state.GetComponentLookup<TlBoundLifetime>(true),
                Slots = state.GetBufferTypeHandle<Playback>(true),
                Links = state.GetBufferLookup<TlBoundActor>(true),
                DisabledOwners = _route.DisabledActors,
                Commands = _route.Commands
            };
            _discard = new DiscardRequests { Commands = _route.Commands };
            state.RequireForUpdate(new EntityQueryBuilder(Allocator.Temp)
                .WithAny<TlBoundActor, TlBoundLifetime>().WithOptions(EntityQueryOptions.IncludeDisabledEntities).Build(ref state));
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var manager = state.EntityManager;
            if (!_destroyed.IsEmptyIgnoreFilter || !_disabled.IsEmptyIgnoreFilter)
            {
                state.CompleteDependency();
                _stop.Owners.Update(ref state);
                _stop.Lifetimes.Update(ref state);
                _stop.Slots.Update(ref state);
                _stop.Links.Update(ref state);
                _stop.DisabledOwners.Update(ref state);
                _stop.Commands.Update(ref state);
                _stop.Run(_receivers);
                manager.RemoveComponent<TlBoundLifetime>(_destroyed);
                manager.RemoveComponent<TlBoundLifetime>(_disabled);
            }
            if (!_inactiveRequests.IsEmptyIgnoreFilter && !_inactiveRequests.IsEmpty)
            {
                state.CompleteDependency();
                _discard.Commands.Update(ref state);
                _discard.Run(_inactiveRequests);
            }
            if (!_newOwners.IsEmptyIgnoreFilter)
                manager.AddComponent<TlBoundLifetime>(_newOwners);
            if (_owners.IsEmpty) return;
            _route.Entities.Update(ref state);
            _route.Storage.Update(ref state);
            _route.Actors.Update(ref state);
            _route.Originals.Update(ref state);
            _route.Commands.Update(ref state);
            _route.Sets.Update(ref state);
            _route.DisabledActors.Update(ref state);
            state.CompleteDependency();
            _route.Run(_owners);
        }

        [BurstCompile]
        struct DiscardRequests : IJobChunk
        {
            public BufferTypeHandle<TimelineRequest> Commands;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in global::Unity.Burst.Intrinsics.v128 chunkEnabledMask)
            {
                var pending = chunk.GetBufferAccessorRO(ref Commands);
                var buffers = default(BufferAccessor<TimelineRequest>);
                for (var row = 0; row < chunk.Count; row++)
                {
                    if (pending[row].Length == 0) continue;
                    if (buffers.Length == 0) buffers = chunk.GetBufferAccessorRW(ref Commands);
                    buffers[row].Clear();
                }
            }
        }

        [BurstCompile]
        struct StopReceivers : IJobChunk
        {
            [ReadOnly] public ComponentTypeHandle<TlBoundOwner> Owners;
            [ReadOnly] public ComponentLookup<TlBoundLifetime> Lifetimes;
            [ReadOnly] public BufferTypeHandle<Playback> Slots;
            [ReadOnly] public BufferLookup<TlBoundActor> Links;
            [ReadOnly] public ComponentLookup<Disabled> DisabledOwners;
            public BufferTypeHandle<TimelineRequest> Commands;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in global::Unity.Burst.Intrinsics.v128 chunkEnabledMask)
            {
                var owners = chunk.GetNativeArray(ref Owners);
                var slots = chunk.GetBufferAccessorRO(ref Slots);
                var pending = chunk.GetBufferAccessorRO(ref Commands);
                var buffers = default(BufferAccessor<TimelineRequest>);
                for (var row = 0; row < chunk.Count; row++)
                {
                    var owner = owners[row].Value;
                    if (!Lifetimes.HasComponent(owner)) continue;
                    if (Links.HasBuffer(owner) && !DisabledOwners.HasComponent(owner)) continue;
                    var playing = HasPlayback(slots[row]);
                    if (!playing && pending[row].Length == 0) continue;
                    if (buffers.Length == 0) buffers = chunk.GetBufferAccessorRW(ref Commands);
                    var queue = buffers[row];
                    queue.Clear();
                    if (playing) queue.Add(TimelineRequest.StopAll(-1));
                }
            }

            static bool HasPlayback(DynamicBuffer<Playback> slots)
            {
                for (var i = 0; i < slots.Length; i++)
                    if (slots[i].Timeline != 0) return true;
                return false;
            }
        }

        [BurstCompile]
        struct RouteCommands : IJobChunk
        {
            [ReadOnly] public EntityTypeHandle Entities;
            [ReadOnly] public EntityStorageInfoLookup Storage;
            [ReadOnly] public BufferTypeHandle<TlBoundActor> Actors;
            [ReadOnly] public BufferTypeHandle<TlBoundAsset> Originals;
            public BufferTypeHandle<TimelineRequest> Commands;
            [ReadOnly] public BufferLookup<TlTimelineSet> Sets;
            [ReadOnly] public ComponentLookup<Disabled> DisabledActors;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in global::Unity.Burst.Intrinsics.v128 chunkEnabledMask)
            {
                var owners = chunk.GetNativeArray(Entities);
                var buffers = default(BufferAccessor<TimelineRequest>);
                var pending = chunk.GetBufferAccessorRO(ref Commands);
                var actors = chunk.GetBufferAccessorRO(ref Actors);
                var originals = chunk.GetBufferAccessorRO(ref Originals);
                for (var row = 0; row < chunk.Count; row++)
                {
                    if (pending[row].Length == 0) continue;
                    if (buffers.Length == 0) buffers = chunk.GetBufferAccessorRW(ref Commands);
                    Forward(buffers[row], actors[row], originals[row], owners[row]);
                }
            }

            void Forward(DynamicBuffer<TimelineRequest> commands, DynamicBuffer<TlBoundActor> actors, DynamicBuffer<TlBoundAsset> originals, Entity owner)
            {
                var sets = Sets;
                var disabled = DisabledActors;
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
                        if (!sets.HasBuffer(target) || disabled.HasComponent(target)) continue;
                        if (slot >= 0)
                        {
                            var remote = sets[target];
                            if (slot >= remote.Length || remote[slot].Id == 0) continue;
                            request.Timeline = remote[slot].Id;
                        }
                        var receiver = Storage[target];
                        if (!receiver.Chunk.Has(ref Commands)) continue;
                        var queues = receiver.Chunk.GetBufferAccessorRW(ref Commands);
                        queues[receiver.IndexInChunk].Add(request);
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
