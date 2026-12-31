#if TL_ENTITIES || TL_STANDIN
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Jobs;

namespace Tl.Unity
{
    public unsafe struct TimelineKindTick : IComponentData
    {
        [NativeDisableUnsafePtrRestriction] internal UnsafeList<KindPulseSender>* Senders;
        [NativeDisableUnsafePtrRestriction] internal UnsafeList<JobHandle>* Writers;
        [NativeDisableUnsafePtrRestriction] internal int* Counters;
        [NativeDisableUnsafePtrRestriction] internal JobHandle* Last;

        public bool IsCreated => Counters != null;

        public int DroppedPulses => Counter(KindCounter.DroppedPulses);

        public int DroppedStarts => Counter(KindCounter.DroppedStarts);

        public int ManagedRuns => Counter(KindCounter.ManagedRuns);

        int Counter(int index)
        {
            Last->Complete();
            return Counters[index];
        }

        public KindPulseSender BeginPulses(int foreachCount)
        {
            var sender = new KindPulseSender(foreachCount, Allocator.Persistent);
            Senders->Add(sender);
            return sender;
        }

        public void AddPulseWriter(JobHandle writer)
        {
            Writers->Add(writer);
        }

        internal static TimelineKindTick Create()
        {
            var tick = default(TimelineKindTick);
            tick.Senders = UnsafeList<KindPulseSender>.Create(4, Allocator.Persistent);
            tick.Writers = UnsafeList<JobHandle>.Create(4, Allocator.Persistent);
            var bytes = KindCounter.Count * sizeof(int);
            tick.Counters = (int*)UnsafeUtility.Malloc(bytes, 16, Allocator.Persistent);
            UnsafeUtility.MemClear(tick.Counters, bytes);
            tick.Last = (JobHandle*)UnsafeUtility.Malloc(sizeof(JobHandle), 16, Allocator.Persistent);
            *tick.Last = default;
            return tick;
        }

        internal void Dispose()
        {
            if (!IsCreated)
                return;
            for (var i = 0; i < Senders->Length; i++)
                Senders->ElementAt(i).Dispose();
            UnsafeList<KindPulseSender>.Destroy(Senders);
            UnsafeList<JobHandle>.Destroy(Writers);
            UnsafeUtility.Free(Counters, Allocator.Persistent);
            UnsafeUtility.Free(Last, Allocator.Persistent);
            this = default;
        }
    }

    internal struct KindWork
    {
        public int Playbacks, Runs;
        public bool Here, AlwaysOnWorkers, Handovers;
        public KindHandleSet ReachHandles;
    }

    public static unsafe class KindStep
    {
        internal const int PlaybacksPerRow = 12;
        internal const int SmallStep = 160 * PlaybacksPerRow;

        internal static bool Few(int rows, int playbacks) => (long)rows * PlaybacksPerRow + playbacks <= SmallStep;

        internal static bool Few(EntityQuery rows) => Few(rows.CalculateEntityCountWithoutFiltering(), 0);

        internal static bool SafetyListsNeedAScheduledJob(ref int runs)
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            return ++runs % 61 == 0;
#else
            return false;
#endif
        }

        internal static bool Free(JobHandle dependsOn)
        {
            if (!dependsOn.IsCompleted) return false;
            dependsOn.Complete();
            return true;
        }

        internal static JobHandle Chunks<TJob>(bool here, ref TJob job, EntityQuery rows, JobHandle dependsOn) where TJob : unmanaged, IJobChunk
        {
            if (!here) return job.ScheduleParallelByRef(rows, dependsOn);
            job.RunByRef(rows);
            return default;
        }

        internal static JobHandle One<TJob>(bool here, ref TJob job, JobHandle dependsOn) where TJob : unmanaged, IJob
        {
            if (!here) return job.ScheduleByRef(dependsOn);
            job.RunByRef();
            return default;
        }

        static bool Here(in KindIndex index, JobHandle dependsOn) => index.Work != null && index.Work->Here && !SafetyListsNeedAScheduledJob(ref index.Work->Runs) && Free(dependsOn);

        public static JobHandle Schedule<TJob>(ref TJob job, EntityQuery rows, in KindIndex index, JobHandle dependsOn) where TJob : unmanaged, IJobChunk
            => Chunks(Here(in index, dependsOn), ref job, rows, dependsOn);

        public static JobHandle ScheduleOne<TJob>(ref TJob job, in KindIndex index, JobHandle dependsOn) where TJob : unmanaged, IJob
            => One(Here(in index, dependsOn), ref job, dependsOn);

        public static JobHandle ScheduleThreads<TJob>(ref TJob job, in KindIndex index, JobHandle dependsOn) where TJob : unmanaged, IJobParallelFor
        {
            if (!Here(in index, dependsOn)) return job.ScheduleByRef(index.ThreadCount, 1, dependsOn);
            job.RunByRef(index.ThreadCount);
            return default;
        }
    }

    public struct TimelineKindClock : IComponentData
    {
        public ushort Now;
        public int GlideStepDir;
        public int GlideLimit;
    }

    [BurstCompile]
    [UpdateInGroup(typeof(TimelineSimulationGroup))]
    [UpdateAfter(typeof(TimelineRequestSystem))]
    [UpdateAfter(typeof(TimelineAdvanceSystem))]
    public unsafe partial struct TimelineKindTickSystem : ISystem
    {
        EntityQuery _query;
        BufferTypeHandle<Playback> _playbackHandle;
        BufferTypeHandle<TimelineRequest> _requestHandle;
        ComponentTypeHandle<TimelinePlaying> _playingHandle;
        ComponentTypeHandle<TimelineHorizon> _horizonHandle;
        ComponentTypeHandle<TimelineClock> _clockHandle;
        BufferTypeHandle<PlaybackDue> _dueHandle;
        BufferTypeHandle<PlaybackSideState> _sideHandle;
        BufferTypeHandle<PlaybackCrossing> _crossingHandle;
        BufferTypeHandle<DeferredKindPulse> _deferredHandle;
        BufferTypeHandle<KindEntryProvenance> _provenanceHandle;
        BufferLookup<TimelineRequest> _requests;
        BufferLookup<DeferredKindPulse> _deferred;
        BufferLookup<KindEntryProvenance> _provenance;
        EntityTypeHandle _entityHandle;
        EntityStorageInfoLookup _storage;
        KindHandleSet _handles;
        ulong _pulseKinds;
        TimelineKindTick _tick;
        uint _bound;
        bool _isBound;
        int _requestOrderVersion, _runs;
        uint _glideGeneration;
        ulong _glideIndex;
        SystemHandle _denseHandle;
        TimelineDenseStateSystem* _denseState;
        EntityQuery _turning, _keeps, _sides;
        ComponentTypeHandle<Disabled> _disabledHandle;
        ComponentTypeHandle<Prefab> _prefabHandle;
        bool _kept, _ready;
        EntityQuery _leaving, _bare, _noSide, _noCrossings, _noDeferred, _noProvenance;
        ComponentTypeHandle<TimelineDenseChunk> _denseChunkHandle;
        ComponentTypeHandle<TimelineParamRow> _paramRowHandle;
        EntityQuery _params;
        NativeQueue<Entity> _resets;
        NativeHashSet<Entity> _resetSet;

        public void OnCreate(ref SystemState state)
        {
            _tick = TimelineKindTick.Create();
            _resets = new NativeQueue<Entity>(Allocator.Persistent);
            _resetSet = new NativeHashSet<Entity>(16, Allocator.Persistent);
            state.EntityManager.AddComponentData(state.SystemHandle, _tick);
            state.EntityManager.AddComponentData(state.SystemHandle, new TimelineKindClock());
            state.EntityManager.AddComponentData(state.SystemHandle, TimelineGlide.Default);
            _denseHandle = state.World.GetOrCreateSystem<TimelineDenseStateSystem>();
            _denseState = (TimelineDenseStateSystem*)UnsafeUtility.AddressOf(ref state.WorldUnmanaged.GetUnsafeSystemRef<TimelineDenseStateSystem>(_denseHandle));
            _query = new EntityQueryBuilder(Allocator.Temp)
                .WithAllRW<Playback>()
                .WithAllRW<TimelineRequest>()
                .WithAllRW<TimelinePlaying>()
                .WithOptions(EntityQueryOptions.IgnoreComponentEnabledState)
                .Build(ref state);
            _leaving = new EntityQueryBuilder(Allocator.Temp)
                .WithAllRW<Playback>()
                .WithAny<Disabled, Prefab>()
                .WithOptions(EntityQueryOptions.IncludeDisabledEntities | EntityQueryOptions.IncludePrefab | EntityQueryOptions.IgnoreComponentEnabledState)
                .AddAdditionalQuery()
                .WithAllRW<Playback>()
                .WithAbsent<TimelinePlaying>()
                .WithOptions(EntityQueryOptions.IgnoreComponentEnabledState)
                .AddAdditionalQuery()
                .WithAllRW<Playback>()
                .WithAbsent<TimelineRequest>()
                .WithOptions(EntityQueryOptions.IgnoreComponentEnabledState)
                .Build(ref state);
            _leaving.SetChangedVersionFilter(ComponentType.ReadOnly<Playback>());
            _leaving.AddOrderVersionFilter();
            _turning = new EntityQueryBuilder(Allocator.Temp)
                .WithAllRW<Playback>()
                .WithOptions(EntityQueryOptions.IncludeDisabledEntities | EntityQueryOptions.IgnoreComponentEnabledState)
                .Build(ref state);
            _sides = new EntityQueryBuilder(Allocator.Temp)
                .WithAllRW<Playback, PlaybackSideState>()
                .WithOptions(EntityQueryOptions.IncludeDisabledEntities | EntityQueryOptions.IgnoreComponentEnabledState)
                .Build(ref state);
            _disabledHandle = state.GetComponentTypeHandle<Disabled>(true);
            _prefabHandle = state.GetComponentTypeHandle<Prefab>(true);
            _keeps = state.GetEntityQuery(ComponentType.ReadOnly<TlKeepHandovers>());
            _bare = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<Playback, TimelineRequest, TimelinePlaying>()
                .WithNoneChunkComponent<TimelineDenseChunk>()
                .WithOptions(EntityQueryOptions.IgnoreComponentEnabledState)
                .Build(ref state);
            _noSide = Missing<PlaybackSideState>(ref state);
            _noCrossings = Missing<PlaybackCrossing>(ref state);
            _noDeferred = Missing<DeferredKindPulse>(ref state);
            _noProvenance = Missing<KindEntryProvenance>(ref state);
            _denseChunkHandle = state.GetComponentTypeHandle<TimelineDenseChunk>(false);
            _paramRowHandle = state.GetComponentTypeHandle<TimelineParamRow>(true);
            _params = state.GetEntityQuery(ComponentType.ReadOnly<TimelineParams>());
            _playbackHandle = state.GetBufferTypeHandle<Playback>(false);
            _requestHandle = state.GetBufferTypeHandle<TimelineRequest>(false);
            _playingHandle = state.GetComponentTypeHandle<TimelinePlaying>(false);
            _horizonHandle = state.GetComponentTypeHandle<TimelineHorizon>(false);
            _clockHandle = state.GetComponentTypeHandle<TimelineClock>(false);
            _dueHandle = state.GetBufferTypeHandle<PlaybackDue>(false);
            _entityHandle = state.GetEntityTypeHandle();
            _sideHandle = state.GetBufferTypeHandle<PlaybackSideState>(false);
            _crossingHandle = state.GetBufferTypeHandle<PlaybackCrossing>(false);
            _deferredHandle = state.GetBufferTypeHandle<DeferredKindPulse>(false);
            _provenanceHandle = state.GetBufferTypeHandle<KindEntryProvenance>(false);
            _requests = state.GetBufferLookup<TimelineRequest>(true);
            _deferred = state.GetBufferLookup<DeferredKindPulse>(false);
            _provenance = state.GetBufferLookup<KindEntryProvenance>(false);
            _storage = state.GetEntityStorageInfoLookup();
            state.RequireForUpdate<TimelineLibrary>();
            state.RequireForUpdate<TimelineStep>();
        }

        static EntityQuery Missing<T>(ref SystemState state) where T : unmanaged, IBufferElementData
            => new EntityQueryBuilder(Allocator.Temp).WithAll<Playback, TimelinePlaying, TimelineRequest>().WithAbsent<T>()
                .WithOptions(EntityQueryOptions.IgnoreComponentEnabledState).Build(ref state);

        public void OnDestroy(ref SystemState state)
        {
            state.CompleteDependency();
            _tick.Dispose();
            _resets.Dispose();
            _resetSet.Dispose();
        }

        void Bind(ref SystemState state, in KindIndex index)
        {
            var set = default(KindHandleSet);
            _pulseKinds = 0;
            for (var k = 0; k < index.KindCount; k++)
            {
                if ((index.Bound & (1ul << k)) == 0) continue;
                KindHandleSet.Put(ref set, k, state.GetDynamicComponentTypeHandle(index.EntryTypes[k]), state.GetDynamicComponentTypeHandle(index.ActiveTypes[k]));
                if (index.Sec.Kinds[k].Accepts == 0) continue;
                *KindHandleSet.Enabled(&set, k) = state.GetDynamicComponentTypeHandle(index.EnabledTypes[k]);
                _pulseKinds |= 1ul << k;
            }
            _handles = set;
            index.Work->ReachHandles = set;
            _isBound = true;
        }

        bool Here(ref SystemState state, in KindIndex index, int rows)
        {
            if (!KindStep.Few(rows, index.Work->Playbacks) || index.Work->AlwaysOnWorkers || KindStep.SafetyListsNeedAScheduledJob(ref _runs) || !KindStep.Free(state.Dependency)) return false;
            var writers = _tick.Writers;
            for (var i = 0; i < writers->Length; i++)
                if (!KindStep.Free((*writers)[i])) return false;
            return true;
        }

        PackWorld* Pack(ref SystemState state, in KindIndex index, in TimelineDense dense)
        {
            var world = _denseState->World;
            if (index.Dense == null || !index.Dense->Ready || _denseState->Space == null || _denseState->Stale)
            {
                if (world == null || world->Tables == null) return null;
                state.CompleteDependency();
                world->Unbind();
                return null;
            }
            if (world == null) world = _denseState->World = PackWorld.Create();
            if (!world->Binds(in index))
            {
                state.CompleteDependency();
                world->Bind(in index, in dense);
            }
            var chunks = _query.CalculateChunkCountWithoutFiltering();
            if (chunks > world->Capacity)
            {
                state.CompleteDependency();
                world->Reserve(chunks + chunks / 8 + 8);
            }
            return world;
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var library = SystemAPI.GetSingleton<TimelineLibrary>();
            library.Validate();
            if (library.Kinds.KindCount == 0)
                return;
            var index = library.Kinds;
            var identity = (ulong)index.WindowStep;
            if (!_isBound || _bound != library.Generation)
            {
                state.CompleteDependency();
                Bind(ref state, in index);
                _bound = library.Generation;
            }
            if (!_noSide.IsEmptyIgnoreFilter) state.EntityManager.AddComponent<PlaybackSideState>(_noSide);
            if (!_noCrossings.IsEmptyIgnoreFilter) state.EntityManager.AddComponent<PlaybackCrossing>(_noCrossings);
            if (!_noDeferred.IsEmptyIgnoreFilter) state.EntityManager.AddComponent<DeferredKindPulse>(_noDeferred);
            if (!_noProvenance.IsEmptyIgnoreFilter) state.EntityManager.AddComponent<KindEntryProvenance>(_noProvenance);
            if (!_bare.IsEmptyIgnoreFilter)
                state.EntityManager.AddComponent(_bare, ComponentType.ChunkComponent<TimelineDenseChunk>());
            var rows = _query.CalculateEntityCountWithoutFiltering();
            var here = index.Work->Here = Here(ref state, in index, rows);
            KindHandleSet.Update(ref _handles, ref state, _pulseKinds);
            _denseChunkHandle.Update(ref state);
            _paramRowHandle.Update(ref state);
            _playbackHandle.Update(ref state);
            _requestHandle.Update(ref state);
            _playingHandle.Update(ref state);
            _horizonHandle.Update(ref state);
            _clockHandle.Update(ref state);
            _dueHandle.Update(ref state);
            _entityHandle.Update(ref state);
            var clock = state.EntityManager.GetComponentData<TimelineKindClock>(state.SystemHandle);
            var now = (ushort)((clock.Now + 1) & TimelineTicks.Mask);
            var dense = state.EntityManager.GetComponentData<TimelineDense>(_denseHandle);
            var same = dense.Space != null && _denseState->Index == identity && _denseState->Generation == library.Generation;
            var owed = same ? KindDense.Owed(index.Dense, dense.Sequence) : 0ul;
            var left = dense.Space != null && !_leaving.IsEmptyIgnoreFilter;
            if (left || owed != 0)
            {
                var leave = new KindDenseLeaveJob
                {
                    Index = index,
                    Space = dense.Space,
                    PlaybackHandle = _playbackHandle,
                    HorizonHandle = _horizonHandle,
                    EntityHandle = _entityHandle,
                    Clock = dense.Clock,
                    Back = dense.Direction < 0,
                    Lanes = owed,
                };
                if (left) state.Dependency = KindStep.Chunks(here, ref leave, _leaving, state.Dependency);
                leave.Stay = true;
                if (owed != 0) state.Dependency = KindStep.Chunks(here, ref leave, _query, state.Dependency);
            }
            if (_denseState->Stale)
            {
                state.CompleteDependency();
                dense.Space = null;
                state.EntityManager.SetComponentData(_denseHandle, dense);
                DenseSpace.Release(_denseState->Space);
                _denseState->Space = null;
                _denseState->Stale = false;
            }
            if (index.Dense != null)
            {
                if (_denseState->World != null && _denseState->World->Blocks.Mixes && _denseState->World->Tables == index.Dense->Tables && !index.Dense->Mixed)
                {
                    index.Dense->Mixed = true;
                    index.Dense->TableEpoch++;
                }
                if (KindDense.Refresh(&index))
                {
                    state.CompleteDependency();
                    KindDense.Take(&index);
                }
            }
            if (_denseState->Space != null && (_denseState->Index != identity || _denseState->Generation != library.Generation))
                _denseState->Stale = true;
            else if (_denseState->Space == null && index.Dense != null && index.Dense->Ready)
            {
                _denseState->Space = DenseSpace.Of(index.Timelines, index.TimelineCount);
                _denseState->Index = identity;
                _denseState->Generation = library.Generation;
            }
            var pack = Pack(ref state, in index, in dense);
            var stepDir = SystemAPI.GetSingleton<TimelineStep>().Forward ? 1 : -1;
            _sideHandle.Update(ref state);
            var keeps = !_keeps.IsEmptyIgnoreFilter;
            if (_kept && !keeps)
            {
                var forgets = new KindForgetJob { PlaybackHandle = _playbackHandle, SideHandle = _sideHandle };
                state.Dependency = KindStep.Chunks(here, ref forgets, _sides, state.Dependency);
            }
            _kept = keeps;
            var turns = stepDir < 0 != dense.Direction < 0;
            if (turns || !_ready)
            {
                _ready = true;
                _disabledHandle.Update(ref state);
                _prefabHandle.Update(ref state);
                var turn = new KindTurnJob
                {
                    Turns = turns,
                    Packs = pack != null,
                    RequestHandle = _requestHandle,
                    PlayingHandle = _playingHandle,
                    DisabledHandle = _disabledHandle,
                    PrefabHandle = _prefabHandle,
                    Space = _denseState->Space,
                    PlaybackHandle = _playbackHandle,
                    HorizonHandle = _horizonHandle,
                    ClockHandle = _clockHandle,
                    DueHandle = _dueHandle,
                    Clock = dense.Clock,
                    Now = now,
                };
                state.Dependency = KindStep.Chunks(here, ref turn, _turning, state.Dependency);
            }
            var limit = (int)state.EntityManager.GetComponentData<TimelineGlide>(state.SystemHandle).Limit;
            var forget = _glideIndex != identity || _glideGeneration != library.Generation || clock.GlideStepDir != stepDir || clock.GlideLimit != limit;
            _glideIndex = identity;
            _glideGeneration = library.Generation;
            state.EntityManager.SetComponentData(state.SystemHandle, new TimelineKindClock { Now = now, GlideStepDir = stepDir, GlideLimit = limit });
            var counters = _tick.Counters;
            var dependency = state.Dependency;
            var writers = _tick.Writers;
            for (var i = 0; i < writers->Length; i++)
                dependency = JobHandle.CombineDependencies(dependency, (*writers)[i]);
            writers->Clear();
            var senders = _tick.Senders;
            _crossingHandle.Update(ref state);
            _deferredHandle.Update(ref state);
            _provenanceHandle.Update(ref state);
            _requests.Update(ref state);
            _deferred.Update(ref state);
            _provenance.Update(ref state);
            _storage.Update(ref state);
            var orderVer = state.EntityManager.GetComponentOrderVersion<Playback>();
            var moved = orderVer != _requestOrderVersion;
            var sweep = (now & 63) == 0 || moved;
            _requestOrderVersion = orderVer;
            var clear = new KindPulseClear { Index = index, AllowFastPulses = senders->Length == 0, OrderVersion = orderVer, Storage = _storage,
                Requests = _requests, Deferred = _deferred, Provenance = _provenance, Generation = library.Generation,
                Pack = pack, Step = stepDir, Stays = turns, Clock = dense.Clock, Handovers = keeps, Sequence = dense.Sequence + 1u, Moved = moved, Trim = (now & 31) == 0 };
            var tick = new KindTick
            {
                Index = index,
                EntityHandle = _entityHandle,
                PlaybackHandle = _playbackHandle,
                RequestHandle = _requestHandle,
                SideHandle = _sideHandle,
                CrossingHandle = _crossingHandle,
                DeferredHandle = _deferredHandle,
                ProvenanceHandle = _provenanceHandle,
                PlayingHandle = _playingHandle,
                HorizonHandle = _horizonHandle,
                ClockHandle = _clockHandle,
                DueHandle = _dueHandle,
                Now = now,
                Sweep = sweep,
                PulseKinds = _pulseKinds,
                Tables = index.Tables,
                Counters = counters,
                StepDir = stepDir,
                LastSystemVersion = state.LastSystemVersion,
                HorizonLimit = limit,
                ForgetHorizons = forget,
                Dense = index.Dense,
                Space = _denseState->Space,
                Pack = pack,
                DenseFrom = dense.Clock,
                DenseTo = dense.Sequence + 1u,
                DenseChunkHandle = _denseChunkHandle,
                ParamRowHandle = _paramRowHandle,
                Params = TimelineParams.Of(_params, index),
                Generation = library.Generation,
                Resets = _resets.AsParallelWriter(),
                TrackResets = senders->Length != 0,
                Handovers = keeps,
                Turning = turns,
                Few = KindStep.Few(rows, 0),
            };
            if (index.KindCount <= KindHandlesOf8.Capacity)
            {
                ref var handles = ref UnsafeUtility.As<KindHandleSet, KindHandlesOf8>(ref _handles);
                var clears = new KindPulseClearFewJob { Clear = clear, Handles = handles };
                var ticks = new KindTickFewJob { Tick = tick, Handles = handles };
                dependency = KindStep.One(here, ref clears, dependency);
                dependency = KindStep.Chunks(here, ref ticks, _query, dependency);
            }
            else
            {
                var clears = new KindPulseClearJob { Clear = clear, Handles = _handles };
                var ticks = new KindTickJob { Tick = tick, Handles = _handles };
                dependency = KindStep.One(here, ref clears, dependency);
                dependency = KindStep.Chunks(here, ref ticks, _query, dependency);
            }
            if (senders->Length != 0)
            {
                var resets = new KindResetsJob { Queue = _resets, Set = _resetSet };
                dependency = KindStep.One(here, ref resets, dependency);
                var storage = _storage;
                for (var i = 0; i < senders->Length; i++)
                {
                    ref var sender = ref senders->ElementAt(i);
                    var stream = sender.Stream;
                    var merge = new KindMergeJob
                    {
                        Reader = stream.AsReader(),
                        ForEachCount = stream.ForEachCount,
                        Storage = storage,
                        Handles = _handles,
                        Counters = counters,
                        Index = index,
                        Resets = _resetSet,
                    };
                    dependency = KindStep.One(here, ref merge, dependency);
                    if (here) sender.Dispose();
                    else dependency = sender.Dispose(dependency);
                }
                senders->Clear();
            }
            if (!turns) dense.Clock += stepDir;
            dense.Direction = (sbyte)stepDir;
            dense.Sequence++;
            dense.Space = _denseState->Space;
            dense.World = _denseState->World;
            state.EntityManager.SetComponentData(_denseHandle, dense);
            *_tick.Last = dependency;
            state.Dependency = dependency;
        }
    }
}
#endif
