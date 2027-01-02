#if TL_ENTITIES || TL_STANDIN
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Mathematics;

namespace Tl.Unity
{
    [BurstCompile]
    [UpdateInGroup(typeof(TimelineSimulationGroup), OrderFirst = true)]
    public partial struct TlRequestResolveSystem : ISystem
    {
        EntityQuery _requests;
        BufferTypeHandle<TimelineRequest> _handle;
        int _runs;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _requests = new EntityQueryBuilder(Allocator.Temp).WithAllRW<TimelineRequest>().WithOptions(EntityQueryOptions.IgnoreComponentEnabledState).Build(ref state);
            _requests.SetChangedVersionFilter(ComponentType.ReadWrite<TimelineRequest>());
            _handle = state.GetBufferTypeHandle<TimelineRequest>(false);
            state.RequireForUpdate<TlLibraryIndex>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            if (_requests.IsEmpty)
                return;
            _handle.Update(ref state);
            var resolve = new TlRequestResolveJob { Ids = SystemAPI.GetSingleton<TlLibraryIndex>().Ids, Requests = _handle };
            var here = KindStep.Few(_requests) && !KindStep.SafetyListsNeedAScheduledJob(ref _runs) && KindStep.Free(state.Dependency);
            state.Dependency = KindStep.Chunks(here, ref resolve, _requests, state.Dependency);
        }
    }

    [InternalBufferCapacity(0)]
    public struct TlPickedActor : IBufferElementData
    {
        public ulong Who;
        public Entity Found;
        public Hash128 Original;
        public int Slot;
        public int Set;
    }

    [InternalBufferCapacity(0)]
    public struct TlPickedRun : ICleanupBufferElementData
    {
        public Entity Actor;
        public int Pick;
        public ushort Timeline;
        public uint OwnerKey;
        public uint Key;
    }

    [BurstCompile]
    [UpdateInGroup(typeof(TimelineSimulationGroup), OrderFirst = true)]
    [UpdateBefore(typeof(TlRequestResolveSystem))]
    public partial struct TlPickRequestSystem : ISystem
    {
        internal const int MostRuns = TimelineKernel.MaxSlotsPerEntity;

        EntityQuery _asking;
        EntityQuery _fresh;
        EntityQuery _gone;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _asking = new EntityQueryBuilder(Allocator.Temp).WithAll<TlPickedActor, TlTimelineSet, TimelineRequest>().Build(ref state);
            _asking.SetChangedVersionFilter(ComponentType.ReadOnly<TimelineRequest>());
            _fresh = new EntityQueryBuilder(Allocator.Temp).WithAll<TlPickedActor>().WithAbsent<TlPickedRun>().Build(ref state);
            _gone = new EntityQueryBuilder(Allocator.Temp).WithAll<TlPickedRun>().WithAbsent<TlPickedActor>()
                .AddAdditionalQuery().WithAll<TlPickedRun, Disabled>().WithOptions(EntityQueryOptions.IncludeDisabledEntities).Build(ref state);
            state.RequireForUpdate(new EntityQueryBuilder(Allocator.Temp).WithAny<TlPickedActor, TlPickedRun>()
                .WithOptions(EntityQueryOptions.IncludeDisabledEntities).Build(ref state));
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var manager = state.EntityManager;
            if (!_gone.IsEmptyIgnoreFilter)
            {
                foreach (var owner in _gone.ToEntityArray(Allocator.Temp))
                    foreach (var run in manager.GetBuffer<TlPickedRun>(owner, true).ToNativeArray(Allocator.Temp))
                        Ask(manager, run.Actor, TimelineRequest.StopInstance(-1, run.Key));
                manager.RemoveComponent<TlPickedRun>(_gone);
            }
            if (!_fresh.IsEmptyIgnoreFilter) manager.AddComponent<TlPickedRun>(_fresh);
            if (_asking.IsEmpty) return;
            SystemAPI.TryGetSingleton<TimelineLibrary>(out var library);
            var ids = SystemAPI.TryGetSingleton<TlLibraryIndex>(out var index) ? index.Ids : default;
            var picked = new PickedOwner(manager, in library.View, ids, library.Kinds.KindCount != 0);
            foreach (var owner in _asking.ToEntityArray(Allocator.Temp)) picked.Forward(owner);
        }

        internal static void Ask(EntityManager manager, Entity actor, TimelineRequest request)
        {
            if (manager.Exists(actor) && manager.HasBuffer<TimelineRequest>(actor)) manager.GetBuffer<TimelineRequest>(actor).Add(request);
        }
    }

    unsafe struct PickedOwner
    {
        EntityManager _manager;
        readonly global::Tl.LibraryView _library;
        readonly NativeHashMap<Hash128, ushort> _ids;
        NativeList<TimelineRequest> _requests;
        OwnerSlots _slots;
        Entity _owner;
        DynamicBuffer<TlPickedActor> _picks;
        DynamicBuffer<TlTimelineSet> _set;
        DynamicBuffer<TlPickedRun> _runs;
        bool _plays;

        public PickedOwner(EntityManager manager, in global::Tl.LibraryView library, NativeHashMap<Hash128, ushort> ids, bool kinds)
        {
            this = default;
            _manager = manager;
            _library = library;
            _ids = ids;
            _requests = new NativeList<TimelineRequest>(8, Allocator.Temp);
            _slots = new OwnerSlots(Allocator.Temp, kinds);
        }

        public void Forward(Entity owner)
        {
            if (!Open(owner) || _runs.Length == 0 && !Begins()) return;
            _plays = _slots.Copy(_manager, owner);
            for (var i = 0; i < _requests.Length; i++)
            {
                var request = _requests[i];
                if (request.Op == global::Tl.RequestOp.Start) Start(in request);
                else
                {
                    Pass(in request);
                    if (OfInstance(request.Op) == global::Tl.RequestOp.StopInstance) Apply(in request);
                }
            }
            EndFinished();
        }

        void Settle(Entity actor)
        {
            if (!Open(actor) || _runs.Length == 0) return;
            _plays = _slots.Copy(_manager, actor);
            for (var i = 0; i < _requests.Length; i++) Apply(_requests[i]);
            EndFinished();
        }

        bool Open(Entity owner)
        {
            var requests = _manager.GetBuffer<TimelineRequest>(owner, true);
            if (requests.Length == 0) return false;
            _requests.Clear();
            _requests.AddRange(requests.AsNativeArray());
            _owner = owner;
            Refresh();
            for (var i = 0; i < _requests.Length; i++)
            {
                ref var request = ref _requests.ElementAt(i);
                if (request.Timeline == 0 && request.Asset.IsValid) request.Timeline = IdOf(request.Asset);
            }
            if (_requests.Length > 1) KindTick.BySlot((TimelineRequest*)_requests.GetUnsafePtr(), _requests.Length);
            return true;
        }

        void Refresh()
        {
            _picks = _manager.GetBuffer<TlPickedActor>(_owner, true);
            _set = _manager.GetBuffer<TlTimelineSet>(_owner, true);
            _runs = _manager.GetBuffer<TlPickedRun>(_owner);
        }

        bool Begins()
        {
            for (var i = 0; i < _requests.Length; i++)
                for (var p = 0; _requests[i].Op == global::Tl.RequestOp.Start && _requests[i].Timeline != 0 && p < _picks.Length; p++)
                    if (First(p) == _requests[i].Timeline) return true;
            return false;
        }

        void Apply(in TimelineRequest request)
            => global::Tl.PlaybackRules.Apply(ref _slots, _library.Timelines, _library.TimelineCount, request.Op, request.Timeline, request.At, request.InstanceKey);

        void Start(in TimelineRequest request)
        {
            if (!global::Tl.PlaybackRules.Start(ref _slots, _library.Timelines, _library.TimelineCount, request.Timeline, request.At, out _, request.InstanceKey, out _)) return;
            var channel = ChannelOf(request.Timeline);
            for (var i = _runs.Length - 1; i >= 0; i--)
            {
                var first = First(_runs[i].Pick);
                if (channel != 0 && ChannelOf(first) == channel || request.InstanceKey == _runs[i].OwnerKey && (request.InstanceKey != 0 || first == request.Timeline)) End(i);
            }
            for (var i = 0; i < _picks.Length; i++)
                if (First(i) == request.Timeline) Begin(i, channel, in request);
        }

        void Begin(int index, byte channel, in TimelineRequest request)
        {
            var actor = _picks[index].Found;
            var timeline = _picks[index].Set < _set.Length ? _set[_picks[index].Set].Id : (ushort)0;
            if (timeline == 0 || actor == Entity.Null || !_manager.Exists(actor)) return;
            if (_runs.Length >= TlPickRequestSystem.MostRuns) EndFinished();
            if (_runs.Length >= TlPickRequestSystem.MostRuns) End(0);
            var key = math.max(1u, math.hash(new uint4((uint)_owner.Index, (uint)_owner.Version, (uint)index, request.InstanceKey)));
            _runs.Add(new TlPickedRun { Actor = actor, Pick = index, Timeline = timeline, OwnerKey = request.InstanceKey, Key = key });
            var playing = _manager.HasComponent<TimelinePlaying>(actor);
            if (!playing || !_manager.HasBuffer<Playback>(actor) || !_manager.HasBuffer<TimelineRequest>(actor))
            {
                _manager.AddComponent(actor, new ComponentTypeSet(ComponentType.ReadWrite<Playback>(), ComponentType.ReadWrite<TimelineRequest>(), ComponentType.ReadWrite<TimelinePlaying>()));
                if (!playing) _manager.SetComponentEnabled<TimelinePlaying>(actor, false);
                Refresh();
            }
            _manager.GetBuffer<TimelineRequest>(actor).Add(TimelineRequest.Start(-1, timeline, request.At, key));
            if (channel != 0 && actor != _owner && _manager.HasBuffer<TlPickedRun>(actor) && _manager.HasBuffer<TlPickedActor>(actor) && _manager.HasBuffer<TlTimelineSet>(actor))
                new PickedOwner(_manager, in _library, _ids, _slots.StartsPending).Settle(actor);
        }

        void Pass(in TimelineRequest request)
        {
            var op = OfInstance(request.Op);
            for (var i = _runs.Length - 1; i >= 0; i--)
            {
                var run = _runs[i];
                if (!Reaches(in request, in run)) continue;
                if (op == global::Tl.RequestOp.StopInstance) End(i);
                else TlPickRequestSystem.Ask(_manager, run.Actor, new TimelineRequest { Slot = -1, Op = op, At = request.At, InstanceKey = run.Key });
            }
        }

        bool Reaches(in TimelineRequest request, in TlPickedRun run)
        {
            if (request.Op == global::Tl.RequestOp.StopAll || request.Op == global::Tl.RequestOp.Reset) return true;
            if (request.Op == global::Tl.RequestOp.StopInstance || request.InstanceKey != 0 && UsesTimeline(request.Op) && request.Op != global::Tl.RequestOp.Stop)
                return request.InstanceKey != 0 && request.InstanceKey == run.OwnerKey;
            if (UsesTimeline(request.Op)) return request.Timeline != 0 && request.Timeline == Now(in run);
            return (byte)request.Timeline != 0 && (byte)request.Timeline == ChannelOf(First(run.Pick));
        }

        void End(int index)
        {
            var run = _runs[index];
            _runs.RemoveAt(index);
            TlPickRequestSystem.Ask(_manager, run.Actor, TimelineRequest.StopInstance(-1, run.Key));
        }

        void EndFinished()
        {
            for (var i = _runs.Length - 1; i >= 0; i--)
                if (Tells(_runs[i], out var channel) && _slots.Find(channel, _runs[i].OwnerKey) == 0) End(i);
        }

        bool Tells(in TlPickedRun run, out byte channel)
        {
            channel = ChannelOf(First(run.Pick));
            return _plays && (channel | run.OwnerKey) != 0;
        }

        ushort Now(in TlPickedRun run)
        {
            if (Tells(in run, out var channel)) return _slots.Find(channel, run.OwnerKey);
            var part = PartOf(in run);
            for (var i = 0; part != run.Timeline && i < _picks.Length; i++)
                if (part != 0 && _picks[i].Set < _set.Length && _set[_picks[i].Set].Id == part) return First(i);
            return First(run.Pick);
        }

        ushort PartOf(in TlPickedRun run)
        {
            if (!_manager.Exists(run.Actor) || !_manager.HasBuffer<Playback>(run.Actor) || !_manager.HasBuffer<PlaybackSideState>(run.Actor)) return 0;
            var slots = _manager.GetBuffer<Playback>(run.Actor, true);
            foreach (var side in _manager.GetBuffer<PlaybackSideState>(run.Actor, true))
                if (side.InstanceKey == run.Key && side.Slot < slots.Length && (slots[side.Slot].Flags & global::Tl.PlaybackFlags.Stopping) == 0) return slots[side.Slot].Timeline;
            return 0;
        }

        ushort First(int pick) => pick < _picks.Length && _picks[pick].Slot < _set.Length ? _set[_picks[pick].Slot].Id : (ushort)0;

        byte ChannelOf(ushort timeline) => timeline != 0 && timeline <= _library.TimelineCount ? (byte)_library.Timelines[timeline - 1].Channel : (byte)0;

        ushort IdOf(Hash128 asset)
        {
            for (var i = 0; i < _picks.Length; i++)
                if (First(i) != 0 && (asset == _picks[i].Original || _set[_picks[i].Slot].Blob.IsCreated && asset == _set[_picks[i].Slot].Blob.Value.Asset)) return First(i);
            return _ids.IsCreated && _ids.TryGetValue(asset, out var id) ? id : (ushort)0;
        }

        static global::Tl.RequestOp OfInstance(global::Tl.RequestOp op) => op switch
        {
            global::Tl.RequestOp.PauseChannel => global::Tl.RequestOp.Pause,
            global::Tl.RequestOp.ResumeChannel => global::Tl.RequestOp.Resume,
            global::Tl.RequestOp.SeekChannel => global::Tl.RequestOp.Seek,
            global::Tl.RequestOp.ReverseChannel => global::Tl.RequestOp.Reverse,
            global::Tl.RequestOp.SpeedChannel => global::Tl.RequestOp.Speed,
            _ => UsesTimeline(op) && op != global::Tl.RequestOp.Stop ? op : global::Tl.RequestOp.StopInstance
        };

        static bool UsesTimeline(global::Tl.RequestOp op)
            => op == global::Tl.RequestOp.Stop || op == global::Tl.RequestOp.Pause || op == global::Tl.RequestOp.Resume || op == global::Tl.RequestOp.Seek ||
                op == global::Tl.RequestOp.Reverse || op == global::Tl.RequestOp.Speed;
    }

    unsafe struct OwnerSlots : global::Tl.IPlaybackSlots
    {
        readonly global::Tl.Playback* _slots;
        readonly uint* _keys;

        public OwnerSlots(Allocator allocator, bool kinds)
        {
            StartsPending = kinds;
            _slots = (global::Tl.Playback*)new NativeArray<global::Tl.Playback>(TimelineKernel.MaxSlotsPerEntity, allocator, NativeArrayOptions.UninitializedMemory).GetUnsafePtr();
            _keys = (uint*)new NativeArray<uint>(TimelineKernel.MaxSlotsPerEntity, allocator, NativeArrayOptions.UninitializedMemory).GetUnsafePtr();
            Length = 0;
        }

        public int Length { get; private set; }

        public ref global::Tl.Playback this[int index] => ref _slots[index];

        public bool StartsPending { get; }

        public bool Copy(EntityManager manager, Entity owner)
        {
            Length = 0;
            if (!manager.HasBuffer<Playback>(owner)) return false;
            var plays = manager.GetBuffer<Playback>(owner, true);
            var items = (global::Tl.Playback*)plays.GetUnsafeReadOnlyPtr();
            var keyed = false;
            for (; Length < plays.Length && Length < TimelineKernel.MaxSlotsPerEntity; Length++)
            {
                _slots[Length] = items[Length];
                _keys[Length] = 0;
                keyed |= (items[Length].Flags & global::Tl.PlaybackFlags.HasSideState) != 0;
            }
            if (!keyed || !manager.HasBuffer<PlaybackSideState>(owner)) return true;
            foreach (var side in manager.GetBuffer<PlaybackSideState>(owner, true))
                if (side.Slot < Length) _keys[side.Slot] = side.InstanceKey;
            return true;
        }

        public ushort Find(byte channel, uint key)
        {
            for (var i = 0; i < Length; i++)
                if (_keys[i] == key && _slots[i].Channel == channel && global::Tl.PlaybackRules.IsLive(in _slots[i])) return _slots[i].Timeline;
            return 0;
        }

        public bool TryAdd(in global::Tl.Playback playback)
        {
            if (Length >= TimelineKernel.MaxSlotsPerEntity) return false;
            _keys[Length] = 0;
            _slots[Length++] = playback;
            return true;
        }

        public bool Admit(ushort timeline) => true;

        public void Close(int index)
        {
            if (StartsPending) _slots[index].Flags |= global::Tl.PlaybackFlags.Stopping;
            else _slots[index] = default;
            _keys[index] = 0;
        }

        public void Purge(int index)
        {
        }

        public global::Tl.MotionHistory HistoryOf(int slot) => default;

        public void SetHistory(int slot, in global::Tl.MotionHistory history)
        {
        }

        public uint InstanceKeyOf(int slot) => _keys[slot];

        public void SetInstanceKey(int slot, uint key) => _keys[slot] = key;
    }

#if !TL_CHECKED
    [DisableAutoCreation]
#endif
    [UpdateInGroup(typeof(TlSimulationGroup), OrderLast = true)]
    public partial struct TlCheckedStartsSystem : ISystem
    {
        EntityQuery _tick;
        int _seen;

        public void OnCreate(ref SystemState state)
        {
            _tick = new EntityQueryBuilder(Allocator.Temp).WithAll<TimelineKindTick>().WithOptions(EntityQueryOptions.IncludeSystems).Build(ref state);
            state.RequireForUpdate(_tick);
        }

        public void OnUpdate(ref SystemState state)
        {
            var dropped = _tick.GetSingleton<TimelineKindTick>().DroppedStarts;
            if (dropped == _seen)
                return;
            _seen = dropped;
            throw new System.InvalidOperationException("Tl: " + dropped + " start(s) dropped so far (TimelineKindTick.DroppedStarts). Check the timeline ID, which systems run its kinds, and the limit of 256 concurrent playback slots per entity.");
        }
    }

    [BurstCompile]
    public struct TlRequestResolveJob : IJobChunk
    {
        [ReadOnly] public NativeHashMap<Hash128, ushort> Ids;
        public BufferTypeHandle<TimelineRequest> Requests;

        public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
        {
            var pending = chunk.GetBufferAccessorRO(ref Requests);
            var buffers = default(BufferAccessor<TimelineRequest>);
            for (var row = 0; row < chunk.Count; row++)
            {
                var requests = pending[row];
                for (var i = 0; i < requests.Length; i++)
                {
                    var request = requests[i];
                    if (request.Timeline != 0 || !request.Asset.IsValid)
                        continue;
                    if (Ids.TryGetValue(request.Asset, out var id))
                        request.Timeline = id;
                    else
                        Missing();
                    request.Asset = default;
                    if (buffers.Length == 0) buffers = chunk.GetBufferAccessor(ref Requests);
                    var resolved = buffers[row];
                    resolved[i] = request;
                }
            }
        }

        static void Missing()
        {
            UnityEngine.Debug.LogWarning("Tl: code asked an object to play a timeline that is not in the loaded library. Get it in a baker with TlBaking.GetTimeline, drag it into Also Plays on any object (or into a clip field of one of its timelines), or load a library that has it.");
        }
    }

    public struct TlKindGrow
    {
        public Entity Entity;
        public ulong Kinds;
    }

    [BurstCompile]
    [UpdateInGroup(typeof(TimelineSimulationGroup))]
    [UpdateBefore(typeof(TimelineKindTickSystem))]
    public unsafe partial struct TlKindReachSystem : ISystem
    {
        EntityQuery _requesting;
        BufferTypeHandle<TimelineRequest> _requests;
        EntityTypeHandle _entities;
        NativeList<DynamicComponentTypeHandle> _entries;
        ulong _identity;
        uint _generation;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _requesting = new EntityQueryBuilder(Allocator.Temp).WithAll<Playback, TimelineRequest>().WithOptions(EntityQueryOptions.IgnoreComponentEnabledState).Build(ref state);
            _requesting.SetChangedVersionFilter(ComponentType.ReadOnly<TimelineRequest>());
            _requests = state.GetBufferTypeHandle<TimelineRequest>(true);
            _entities = state.GetEntityTypeHandle();
            _entries = new NativeList<DynamicComponentTypeHandle>(Allocator.Persistent);
            state.RequireForUpdate<TimelineLibrary>();
        }

        public void OnDestroy(ref SystemState state)
        {
            _entries.Dispose();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var library = SystemAPI.GetSingleton<TimelineLibrary>();
            library.Validate();
            var index = library.Kinds;
            if (index.KindCount == 0 || index.GrowStart == null || index.Bound == 0)
                return;
            var identity = (ulong)index.GrowStart;
            if (identity != _identity || library.Generation != _generation)
            {
                _identity = identity;
                _generation = library.Generation;
                _entries.Clear();
                for (var k = 0; k < index.KindCount; k++)
                    _entries.Add(state.GetDynamicComponentTypeHandle(ComponentType.ReadOnly(index.EntryTypes[k].TypeIndex)));
            }
            if (_requesting.IsEmpty)
                return;
            _requesting.CompleteDependency();
            for (var k = 0; k < _entries.Length; k++)
            {
                var handle = _entries[k];
                handle.Update(ref state);
                _entries[k] = handle;
            }
            _requests.Update(ref state);
            _entities.Update(ref state);
            var grow = new NativeList<TlKindGrow>(Allocator.Temp);
            var chunks = _requesting.ToArchetypeChunkArray(Allocator.Temp);
            for (var c = 0; c < chunks.Length; c++)
            {
                var chunk = chunks[c];
                var missing = index.Bound;
                for (var bits = index.Bound; bits != 0; bits &= bits - 1)
                {
                    var k = math.tzcnt(bits);
                    var handle = _entries[k];
                    if (chunk.Has(ref handle))
                        missing &= ~(1ul << k);
                }
                if (missing == 0)
                    continue;
                var buffers = chunk.GetBufferAccessor(ref _requests);
                var entities = chunk.GetNativeArray(_entities);
                for (var row = 0; row < chunk.Count; row++)
                {
                    var requests = buffers[row];
                    var needed = 0ul;
                    for (var i = 0; i < requests.Length; i++)
                    {
                        var request = requests[i];
                        if (request.Op == global::Tl.RequestOp.Start && request.Timeline != 0 && request.Timeline <= index.TimelineCount)
                            needed |= index.Closure[request.Timeline - 1];
                    }
                    if ((needed & missing) != 0)
                        grow.Add(new TlKindGrow { Entity = entities[row], Kinds = needed & missing });
                }
            }
            var manager = state.EntityManager;
            for (var i = 0; i < grow.Length; i++)
                Add(manager, in index, grow[i].Entity, grow[i].Kinds);
        }

        internal static void Add(EntityManager manager, in KindIndex index, Entity entity, ulong kinds)
        {
            if (!manager.Exists(entity))
                return;
            var missing = 0ul;
            for (var bits = kinds; bits != 0; bits &= bits - 1)
            {
                var k = math.tzcnt(bits);
                if (!manager.HasComponent(entity, index.EntryTypes[k]))
                    missing |= 1ul << k;
            }
            if (missing == 0)
                return;
            var types = new FixedList128Bytes<ComponentType>();
            for (var bits = missing; bits != 0; bits &= bits - 1)
                Collect(manager, entity, index.GrowTypes, index.GrowStart[math.tzcnt(bits)], index.GrowStart[math.tzcnt(bits) + 1], ref types);
            Collect(manager, entity, index.GrowTypes, index.GrowStart[index.KindCount], index.GrowStart[index.KindCount + 1], ref types);
            if (types.Length > 0)
                manager.AddComponent(entity, new ComponentTypeSet(in types));
            for (var bits = missing; bits != 0; bits &= bits - 1)
                manager.SetComponentEnabled(entity, index.ActiveTypes[math.tzcnt(bits)], false);
        }

        static void Collect(EntityManager manager, Entity entity, ComponentType* grow, int from, int to, ref FixedList128Bytes<ComponentType> types)
        {
            for (var i = from; i < to; i++)
            {
                var type = grow[i];
                if (manager.HasComponent(entity, type) || types.Contains(type))
                    continue;
                if (types.Length == types.Capacity)
                {
                    manager.AddComponent(entity, new ComponentTypeSet(in types));
                    types.Clear();
                }
                types.Add(type);
            }
        }
    }
}
#endif
