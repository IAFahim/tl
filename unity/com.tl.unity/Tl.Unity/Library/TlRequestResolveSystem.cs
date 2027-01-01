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
        const int MostRuns = 64;

        EntityQuery _asking;
        EntityQuery _fresh;
        EntityQuery _gone;
        EntityQuery _routed;
        BufferTypeHandle<TlPickedRun> _routedRuns;
        BufferLookup<TimelineRequest> _askingRequests;
        BufferLookup<TlPickedRun> _askingRuns;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _asking = new EntityQueryBuilder(Allocator.Temp).WithAll<TlPickedActor, TlTimelineSet, TimelineRequest>().Build(ref state);
            _asking.SetChangedVersionFilter(ComponentType.ReadOnly<TimelineRequest>());
            _fresh = new EntityQueryBuilder(Allocator.Temp).WithAll<TlPickedActor>().WithAbsent<TlPickedRun>().Build(ref state);
            _gone = new EntityQueryBuilder(Allocator.Temp).WithAll<TlPickedRun>().WithAbsent<TlPickedActor>()
                .AddAdditionalQuery().WithAll<TlPickedRun, Disabled>().WithOptions(EntityQueryOptions.IncludeDisabledEntities).Build(ref state);
            _routed = new global::Unity.Entities.EntityQueryBuilder(Allocator.Temp).WithAll<TlPickedRun>()
                .WithOptions(EntityQueryOptions.IncludeDisabledEntities | EntityQueryOptions.IncludePrefab).Build(ref state);
            _routedRuns = state.GetBufferTypeHandle<TlPickedRun>(true);
            _askingRequests = state.GetBufferLookup<TimelineRequest>(true);
            _askingRuns = state.GetBufferLookup<TlPickedRun>(true);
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
            var routed = _routed;
            var askingOwners = _asking.ToEntityArray(Allocator.Temp);
            var reservations = new RouteReservations { AskingOwners = askingOwners, RunsHandle = _routedRuns, AskingRequests = _askingRequests, AskingRuns = _askingRuns };
            try
            {
                for (var row = 0; row < askingOwners.Length; row++)
                {
                    var owner = askingOwners[row];
                    reservations.NextOwner = row + 1;
                    var pending = manager.GetBuffer<TimelineRequest>(owner, true);
                    if (pending.Length == 1)
                    {
                        var request = pending[0];
                        Forward(ref state, manager, routed, ref reservations, owner, request);
                    }
                    else if (pending.Length != 0)
                        foreach (var request in pending.ToNativeArray(Allocator.Temp))
                            Forward(ref state, manager, routed, ref reservations, owner, request);
                }
            }
            finally { reservations.Dispose(); }
        }

        static void Forward(ref SystemState state, EntityManager manager, EntityQuery routed, ref RouteReservations reservations, Entity owner, TimelineRequest request)
        {
            if (request.Op == global::Tl.RequestOp.Start)
            {
                var buffer = manager.GetBuffer<TlPickedActor>(owner, true);
                if (buffer.Length == 1)
                {
                    var pick = buffer[0];
                    if (Names(manager, owner, pick, request)) Start(ref state, manager, routed, ref reservations, owner, 0, pick, request);
                    return;
                }
                if (buffer.Length == 0) return;
                var picks = buffer.ToNativeArray(Allocator.Temp);
                for (var i = 0; i < picks.Length; i++)
                    if (Names(manager, owner, picks[i], request)) Start(ref state, manager, routed, ref reservations, owner, i, picks[i], request);
                return;
            }
            var runs = manager.GetBuffer<TlPickedRun>(owner, true).ToNativeArray(Allocator.Temp);
            var known = manager.GetBuffer<TlPickedActor>(owner, true).ToNativeArray(Allocator.Temp);
            for (var i = runs.Length - 1; i >= 0; i--)
            {
                var run = runs[i];
                var all = request.Op == global::Tl.RequestOp.StopAll || request.Op == global::Tl.RequestOp.Reset;
                var one = request.Op == global::Tl.RequestOp.StopInstance && request.InstanceKey == run.OwnerKey;
                var named = UsesTimeline(request.Op) && run.Pick < known.Length && Names(manager, owner, known[run.Pick], request);
                if (all || one || named && request.Op == global::Tl.RequestOp.Stop)
                {
                    Ask(manager, run.Actor, TimelineRequest.StopInstance(-1, run.Key));
                    reservations.Remove(run);
                    manager.GetBuffer<TlPickedRun>(owner).RemoveAt(i);
                    continue;
                }
                if (request.Op == global::Tl.RequestOp.StopInstance || UsesTimeline(request.Op) && !named) continue;
                var passed = request;
                passed.Asset = default;
                if (named) passed.Timeline = run.Timeline;
                Ask(manager, run.Actor, passed);
            }
        }

        static void Start(ref SystemState state, EntityManager manager, EntityQuery routed, ref RouteReservations reservations, Entity owner, int index, in TlPickedActor pick, in TimelineRequest request)
        {
            var runs = manager.GetBuffer<TlPickedRun>(owner);
            for (var i = runs.Length - 1; i >= 0; i--)
            {
                var old = runs[i];
                if ((old.Pick != index || old.OwnerKey != request.InstanceKey) && runs.Length < MostRuns) continue;
                reservations.Remove(old);
                runs.RemoveAt(i);
                Ask(manager, old.Actor, TimelineRequest.StopInstance(-1, old.Key));
            }
            var set = manager.GetBuffer<TlTimelineSet>(owner, true);
            var timeline = pick.Set < set.Length ? set[pick.Set].Id : (ushort)0;
            if (timeline == 0 || pick.Found == Entity.Null || !manager.Exists(pick.Found)) return;
            var preferred = Preferred(owner, index, request.InstanceKey);
            reservations.Consider(ref state, routed, pick.Found, preferred);
            var key = FreeKey(ref state, manager, routed, ref reservations, pick.Found, preferred);
            if (key == 0) return;
            var added = new TlPickedRun { Actor = pick.Found, Pick = index, Timeline = timeline, OwnerKey = request.InstanceKey, Key = key };
            runs.Add(added);
            reservations.Add();
            if (!manager.HasBuffer<Playback>(pick.Found)) manager.AddBuffer<Playback>(pick.Found);
            if (!manager.HasBuffer<TimelineRequest>(pick.Found)) manager.AddBuffer<TimelineRequest>(pick.Found);
            if (!manager.HasComponent<TimelinePlaying>(pick.Found))
            {
                manager.AddComponent<TimelinePlaying>(pick.Found);
                manager.SetComponentEnabled<TimelinePlaying>(pick.Found, false);
            }
            Ask(manager, pick.Found, TimelineRequest.Start(-1, timeline, request.At, key));
        }

        static uint Preferred(Entity owner, int index, uint key) =>
            math.max(1u, math.hash(new uint4((uint)owner.Index, (uint)owner.Version, (uint)index, key)));

        static uint AdvanceKey(uint first, uint offset)
        {
            var room = uint.MaxValue - first;
            return offset <= room ? first + offset : offset - room;
        }

        static ulong Occupy(ulong bits, uint first, uint key)
        {
            if (key == 0) return bits;
            var distance = key >= first ? key - first : uint.MaxValue - first + key;
            return distance < 64 ? bits | (1ul << (int)distance) : bits;
        }

        static uint FreeKey(ref SystemState state, EntityManager manager, EntityQuery routed, ref RouteReservations reservations, Entity actor, uint first)
        {
            var remaining = uint.MaxValue;
            while (remaining != 0)
            {
                var count = remaining < 64 ? remaining : 64u;
                var busy = 0ul;
                if (manager.HasBuffer<PlaybackSideState>(actor))
                    foreach (var side in manager.GetBuffer<PlaybackSideState>(actor, true))
                        busy = Occupy(busy, first, side.InstanceKey);
                if (manager.HasBuffer<TimelineRequest>(actor))
                    foreach (var pending in manager.GetBuffer<TimelineRequest>(actor, true))
                        busy = Occupy(busy, first, pending.InstanceKey);
                if (reservations.IncomingOnly)
                {
                    if ((busy & 1ul) == 0 && reservations.IncomingFree(actor, first)) return first;
                    reservations.PromoteFull(ref state, routed);
                }
                if (busy != ulong.MaxValue)
                {
                    if (reservations.Indexed)
                    {
                        var free = ~busy;
                        while (free != 0)
                        {
                            var offset = (uint)math.tzcnt(free);
                            if (offset >= count) break;
                            var key = AdvanceKey(first, offset);
                            if (!reservations.Contains(actor, key)) return key;
                            free &= free - 1ul;
                        }
                    }
                    else
                    {
                        if (reservations.SmallIndexed)
                            busy = reservations.OccupySmall(actor, first, busy);
                        else if (!reservations.PendingCoversRoutes)
                        {
                            var capture = reservations.WantsRunCount;
                            if (!capture || !reservations.TryCaptureAsking(ref state, routed, actor, first, ref busy))
                            {
                                var result = reservations.Result(busy);
                                if (capture) result[1] = 0;
                                var scan = new PickedKeys { Runs = reservations.RefreshRuns(ref state), Actor = actor, First = first, Result = result, CountRuns = capture };
                                scan.RunByRef(routed);
                                if (capture) reservations.RememberRunCount(result[1]);
                                busy = result[0];
                            }
                        }
                        if (busy != ulong.MaxValue)
                        {
                            var offset = (uint)math.tzcnt(~busy);
                            if (offset < count) return AdvanceKey(first, offset);
                        }
                    }
                }
                remaining -= count;
                if (remaining != 0) first = AdvanceKey(first, count);
            }
            return 0;
        }

        const int IndexAfterStarts = 8;
        const int MinIndexedOwners = 32;
        const int MaxIndexedKeys = 16384;
        const int MaxIncomingKeys = 32;
        const int MaxIncomingOwners = 1024;

        struct RouteKey : System.IEquatable<RouteKey>
        {
            public int ActorIndex, ActorVersion;
            public uint Key;
            public RouteKey(Entity actor, uint key) { ActorIndex = actor.Index; ActorVersion = actor.Version; Key = key; }
            public bool Equals(RouteKey other) => ActorIndex == other.ActorIndex && ActorVersion == other.ActorVersion && Key == other.Key;
            public override int GetHashCode()
            {
                unchecked
                {
                    var h = (uint)ActorIndex * 0x9E3779B9u ^ (uint)ActorVersion * 0x85EBCA6Bu ^ Key;
                    h ^= h >> 16; h *= 0x7FEB352Du; h ^= h >> 15; h *= 0x846CA68Bu; h ^= h >> 16;
                    return (int)h;
                }
            }
        }

        struct RouteReservations
        {
            const int CoveredByPending = -2;
            NativeHashMap<RouteKey, int> _counts;
            NativeArray<ulong> _result;
            FixedList128Bytes<RouteKey> _small;
            int _starts, _knownRuns;
            bool _attempted, _countObserved, _smallIndexed, _incomingOnly;
            public NativeArray<Entity> AskingOwners;
            public BufferTypeHandle<TlPickedRun> RunsHandle;
            public BufferLookup<TimelineRequest> AskingRequests;
            public BufferLookup<TlPickedRun> AskingRuns;
            public int NextOwner;
            public bool Indexed => _counts.IsCreated;
            public bool SmallIndexed => _smallIndexed;
            public bool IncomingOnly => _incomingOnly;
            public bool PendingCoversRoutes => _knownRuns == CoveredByPending;
            bool CanReuseCount => AskingOwners.Length >= MinIndexedOwners;
            public bool WantsRunCount => CanReuseCount && !_attempted && !_countObserved;

            public void RememberRunCount(ulong count)
            {
                _countObserved = true;
                _knownRuns = count == 0 ? CoveredByPending : count < MaxIndexedKeys ? (int)count : -1;
                if (count == 0) _attempted = true;
            }

            public bool TryCaptureAsking(ref SystemState state, EntityQuery routed, Entity actor, uint first, ref ulong busy)
            {
                if (routed.CalculateEntityCountWithoutFiltering() != AskingOwners.Length) return false;
                state.EntityManager.CompleteDependencyBeforeRO<TlPickedRun>();
                AskingRuns.Update(ref state);
                var count = 0;
                var occupied = busy;
                var capacity = _small.Capacity;
                _small.Clear();
                for (var i = 0; i < AskingOwners.Length; i++)
                {
                    if (!AskingRuns.TryGetBuffer(AskingOwners[i], out var runs))
                    {
                        _small.Clear();
                        return false;
                    }
                    if (count < MaxIndexedKeys) count += math.min(runs.Length, MaxIndexedKeys - count);
                    if (count <= capacity)
                    {
                        foreach (var run in runs)
                        {
                            if (run.Key != 0) _small.Add(new RouteKey(run.Actor, run.Key));
                            if (run.Actor == actor) occupied = Occupy(occupied, first, run.Key);
                        }
                    }
                    else if (occupied != ulong.MaxValue)
                        foreach (var run in runs)
                        {
                            if (run.Actor == actor) occupied = Occupy(occupied, first, run.Key);
                            if (occupied == ulong.MaxValue) break;
                        }
                    if (occupied == ulong.MaxValue && count >= MaxIndexedKeys) break;
                }
                busy = occupied;
                RememberRunCount((ulong)count);
                if (count != 0 && count <= capacity)
                {
                    _smallIndexed = true;
                    _attempted = true;
                }
                else _small.Clear();
                return true;
            }

            public BufferTypeHandle<TlPickedRun> RefreshRuns(ref SystemState state)
            {
                RunsHandle.Update(ref state);
                return RunsHandle;
            }

            public NativeArray<ulong> Result(ulong seed)
            {
                if (!_result.IsCreated) _result = new NativeArray<ulong>(CanReuseCount ? 2 : 1, Allocator.TempJob);
                _result[0] = seed;
                return _result;
            }

            public void Consider(ref SystemState state, EntityQuery routed, Entity actor, uint first)
            {
                if (_attempted) return;
                var starts = ++_starts;
                if (starts < IndexAfterStarts && (starts != 2 || !LikelyBatch(ref state))) return;
                _attempted = true;
                var owners = routed.CalculateEntityCountWithoutFiltering();
                if (owners < MinIndexedOwners) return;
                var result = Result(0);
                var count = _countObserved ? _knownRuns : -1;
                if (count < 0) count = CountRoutedRows(ref state, routed, result);
                if (count == 0) { _knownRuns = CoveredByPending; return; }
                if (count >= MaxIndexedKeys) return;
                if (count > MaxIncomingKeys && count < MaxIndexedKeys - MaxIncomingKeys &&
                    TryIncoming(ref state, routed, actor, first)) return;
                BuildIndex(ref state, routed, count, result);
            }

            int CountRoutedRows(ref SystemState state, EntityQuery routed, NativeArray<ulong> result)
            {
                var scan = new CountRouted { Runs = RefreshRuns(ref state), Result = result };
                scan.RunByRef(routed);
                return (int)result[0];
            }

            void BuildIndex(ref SystemState state, EntityQuery routed, int count, NativeArray<ulong> result)
            {
                _counts = new NativeHashMap<RouteKey, int>(count, Allocator.TempJob);
                result[0] = 0;
                var fill = new FillRouted { Runs = RefreshRuns(ref state), Counts = _counts, Budget = count, Result = result };
                fill.RunByRef(routed);
                if (result[0] == ulong.MaxValue) DisposeIndex();
            }

            public bool IncomingFree(Entity actor, uint first) =>
                _counts.TryGetValue(new RouteKey(actor, first), out var count) && count == 0;

            public void PromoteFull(ref SystemState state, EntityQuery routed)
            {
                _incomingOnly = false;
                DisposeIndex();
                var result = Result(0);
                var count = CountRoutedRows(ref state, routed, result);
                if (count == 0) { _knownRuns = CoveredByPending; return; }
                if (count < MaxIndexedKeys) BuildIndex(ref state, routed, count, result);
            }

            static bool AddInterest(ref FixedList512Bytes<RouteKey> keys, RouteKey key)
            {
                for (var i = 0; i < keys.Length; i++)
                    if (keys.ElementAt(i).Equals(key)) return true;
                if (keys.Length >= MaxIncomingKeys || keys.Length == keys.Capacity) return false;
                keys.Add(key);
                return true;
            }

            bool TryIncoming(ref SystemState state, EntityQuery routed, Entity actor, uint first)
            {
                if (AskingOwners.Length - NextOwner > MaxIncomingOwners) return false;
                var manager = state.EntityManager;
                var current = AskingOwners[NextOwner - 1];
                if (manager.GetBuffer<TimelineRequest>(current, true).Length != 1 ||
                    manager.GetBuffer<TlPickedActor>(current, true).Length != 1) return false;
                FixedList512Bytes<RouteKey> keys = default;
                if (!AddInterest(ref keys, new RouteKey(actor, first))) return false;
                AskingRequests.Update(ref state);
                for (var i = NextOwner; i < AskingOwners.Length; i++)
                {
                    var owner = AskingOwners[i];
                    if (!AskingRequests.TryGetBuffer(owner, out var pending)) return false;
                    if (pending.Length == 0) continue;
                    if (pending.Length != 1) return false;
                    var request = pending[0];
                    if (request.Op != global::Tl.RequestOp.Start) continue;
                    if (!manager.HasBuffer<TlPickedActor>(owner)) return false;
                    var picks = manager.GetBuffer<TlPickedActor>(owner, true);
                    if (picks.Length != 1) return false;
                    var pick = picks[0];
                    if (pick.Found == Entity.Null) continue;
                    if (!AddInterest(ref keys, new RouteKey(pick.Found, Preferred(owner, 0, request.InstanceKey)))) return false;
                }
                _counts = new NativeHashMap<RouteKey, int>(keys.Length, Allocator.TempJob);
                for (var i = 0; i < keys.Length; i++)
                    if (!_counts.TryAdd(keys.ElementAt(i), 0))
                    {
                        DisposeIndex();
                        return false;
                    }
                var scan = new CountInterested { Runs = RefreshRuns(ref state), Counts = _counts };
                scan.RunByRef(routed);
                _incomingOnly = true;
                return true;
            }

            bool LikelyBatch(ref SystemState state)
            {
                var count = math.min(8, AskingOwners.Length - NextOwner);
                if (count < 6) return false;
                AskingRequests.Update(ref state);
                var starts = 0;
                for (var i = 0; i < count; i++)
                {
                    if (!AskingRequests.TryGetBuffer(AskingOwners[NextOwner + i], out var pending)) continue;
                    var limit = math.min(4, pending.Length);
                    for (var j = 0; j < limit; j++)
                        if (pending[j].Op == global::Tl.RequestOp.Start)
                        {
                            if (++starts >= 6) return true;
                            break;
                        }
                }
                return false;
            }

            public bool Contains(Entity actor, uint key) =>
                _counts.TryGetValue(new RouteKey(actor, key), out var count) && count != 0;

            public ulong OccupySmall(Entity actor, uint first, ulong busy)
            {
                for (var i = 0; i < _small.Length; i++)
                {
                    var key = _small.ElementAt(i);
                    if (key.ActorIndex == actor.Index && key.ActorVersion == actor.Version)
                        busy = Occupy(busy, first, key.Key);
                    if (busy == ulong.MaxValue) break;
                }
                return busy;
            }

            public void Add()
            {
                if (!_attempted && _countObserved && _knownRuns >= 0)
                    _knownRuns = _knownRuns == MaxIndexedKeys - 1 ? -1 : _knownRuns + 1;
            }

            public void Remove(in TlPickedRun run)
            {
                if (!_attempted && _countObserved && _knownRuns >= 0)
                    _knownRuns = _knownRuns == 0 ? -1 : _knownRuns - 1;
                if ((!_smallIndexed && !_counts.IsCreated) || run.Key == 0) return;
                var key = new RouteKey(run.Actor, run.Key);
                if (_smallIndexed)
                {
                    for (var i = 0; i < _small.Length; i++)
                        if (_small.ElementAt(i).Equals(key))
                        {
                            _small.RemoveAtSwapBack(i);
                            break;
                        }
                    return;
                }
                if (_counts.TryGetValue(key, out var count) && count > 0) _counts[key] = count - 1;
            }

            void DisposeIndex()
            {
                if (!_counts.IsCreated) return;
                var counts = _counts;
                _counts = default;
                counts.Dispose();
            }

            public void Dispose()
            {
                try { DisposeIndex(); }
                finally { if (_result.IsCreated) _result.Dispose(); }
            }
        }

        [BurstCompile]
        struct CountRouted : IJobChunk
        {
            [ReadOnly] public BufferTypeHandle<TlPickedRun> Runs;
            public NativeArray<ulong> Result;
            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                var count = (int)Result[0];
                if (count >= MaxIndexedKeys) return;
                var buffers = chunk.GetBufferAccessor(ref Runs);
                var rows = new ChunkEntityEnumerator(useEnabledMask, chunkEnabledMask, chunk.Count);
                while (rows.NextEntityIndex(out var row))
                {
                    var length = buffers[row].Length;
                    if (length >= MaxIndexedKeys - count) { Result[0] = MaxIndexedKeys; return; }
                    count += length;
                }
                Result[0] = (ulong)count;
            }
        }

        [BurstCompile]
        struct CountInterested : IJobChunk
        {
            [ReadOnly] public BufferTypeHandle<TlPickedRun> Runs;
            public NativeHashMap<RouteKey, int> Counts;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                var buffers = chunk.GetBufferAccessor(ref Runs);
                var rows = new ChunkEntityEnumerator(useEnabledMask, chunkEnabledMask, chunk.Count);
                while (rows.NextEntityIndex(out var row))
                    foreach (var run in buffers[row])
                    {
                        if (run.Key == 0) continue;
                        var key = new RouteKey(run.Actor, run.Key);
                        if (Counts.TryGetValue(key, out var count)) Counts[key] = count + 1;
                    }
            }
        }

        [BurstCompile]
        struct FillRouted : IJobChunk
        {
            [ReadOnly] public BufferTypeHandle<TlPickedRun> Runs;
            public NativeHashMap<RouteKey, int> Counts;
            public NativeArray<ulong> Result;
            public int Budget;
            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                var value = Result[0];
                if (value == ulong.MaxValue) return;
                var distinct = (int)value;
                var buffers = chunk.GetBufferAccessor(ref Runs);
                var rows = new ChunkEntityEnumerator(useEnabledMask, chunkEnabledMask, chunk.Count);
                while (rows.NextEntityIndex(out var row))
                {
                    foreach (var run in buffers[row])
                    {
                        if (run.Key == 0) continue;
                        var key = new RouteKey(run.Actor, run.Key);
                        if (Counts.TryGetValue(key, out var count)) Counts[key] = count + 1;
                        else if (distinct < Budget && Counts.TryAdd(key, 1)) distinct++;
                        else { Result[0] = ulong.MaxValue; return; }
                    }
                }
                Result[0] = (ulong)distinct;
            }
        }

        [BurstCompile]
        struct PickedKeys : IJobChunk
        {
            [ReadOnly] public BufferTypeHandle<TlPickedRun> Runs;
            public Entity Actor;
            public uint First;
            public NativeArray<ulong> Result;
            public bool CountRuns;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                if (CountRuns)
                {
                    CountAndOccupy(in chunk, useEnabledMask, in chunkEnabledMask);
                    return;
                }
                var busy = Result[0];
                if (busy == ulong.MaxValue) return;
                var buffers = chunk.GetBufferAccessor(ref Runs);
                var rows = new ChunkEntityEnumerator(useEnabledMask, chunkEnabledMask, chunk.Count);
                while (rows.NextEntityIndex(out var row))
                {
                    foreach (var run in buffers[row])
                    {
                        if (run.Actor == Actor) busy = Occupy(busy, First, run.Key);
                        if (busy == ulong.MaxValue) { Result[0] = busy; return; }
                    }
                }
                Result[0] = busy;
            }

            void CountAndOccupy(in ArchetypeChunk chunk, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                var busy = Result[0];
                var count = (int)Result[1];
                if (busy == ulong.MaxValue && count >= MaxIndexedKeys) return;
                var buffers = chunk.GetBufferAccessor(ref Runs);
                var rows = new ChunkEntityEnumerator(useEnabledMask, chunkEnabledMask, chunk.Count);
                while (rows.NextEntityIndex(out var row))
                {
                    var runs = buffers[row];
                    if (count < MaxIndexedKeys)
                        count += math.min(runs.Length, MaxIndexedKeys - count);
                    if (busy != ulong.MaxValue)
                        foreach (var run in runs)
                        {
                            if (run.Actor == Actor) busy = Occupy(busy, First, run.Key);
                            if (busy == ulong.MaxValue) break;
                        }
                    if (busy == ulong.MaxValue && count >= MaxIndexedKeys) break;
                }
                Result[0] = busy;
                Result[1] = (ulong)count;
            }
        }

        static bool Names(EntityManager manager, Entity owner, in TlPickedActor pick, in TimelineRequest request)
        {
            var set = manager.GetBuffer<TlTimelineSet>(owner, true);
            if (pick.Slot >= set.Length) return false;
            var slot = set[pick.Slot];
            return request.Asset.IsValid ? request.Asset == pick.Original || slot.Blob.IsCreated && request.Asset == slot.Blob.Value.Asset
                : request.Timeline != 0 && request.Timeline == slot.Id;
        }

        static void Ask(EntityManager manager, Entity actor, TimelineRequest request)
        {
            if (manager.Exists(actor) && manager.HasBuffer<TimelineRequest>(actor)) manager.GetBuffer<TimelineRequest>(actor).Add(request);
        }

        static bool UsesTimeline(global::Tl.RequestOp op)
            => op == global::Tl.RequestOp.Stop || op == global::Tl.RequestOp.Pause || op == global::Tl.RequestOp.Resume || op == global::Tl.RequestOp.Seek ||
                op == global::Tl.RequestOp.Reverse || op == global::Tl.RequestOp.Speed;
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
