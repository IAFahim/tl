using System.Runtime.CompilerServices;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Entities.LowLevel.Unsafe;
using Unity.Jobs;

namespace Tl.Unity
{
    public static class KindCounter
    {
        public const int DroppedPulses = 0;
        public const int DroppedStarts = 1;
        public const int ManagedRuns = 2;
        public const int Count = 3;
    }

    [BurstCompile(FloatMode = FloatMode.Strict, FloatPrecision = FloatPrecision.Standard)]
    internal unsafe struct KindDenseLeaveJob : IJobChunk
    {
        [NativeDisableUnsafePtrRestriction] public KindIndex Index;
        [NativeDisableUnsafePtrRestriction] public DenseSpace* Space;
        public BufferTypeHandle<Playback> PlaybackHandle;
        public ComponentTypeHandle<TimelineHorizon> HorizonHandle;
        [ReadOnly] public EntityTypeHandle EntityHandle;
        [NativeSetThreadIndex] internal int ThreadIndex;
        public long Clock;
        public bool Back, Stay;
        internal ulong Lanes;

        public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
        {
            var readOnly = chunk.GetBufferAccessorRO(ref PlaybackHandle);
            var any = false;
            for (var row = 0; row < chunk.Count && !any; row++)
            {
                var buffer = readOnly[row];
                any = DenseSlots.IsDense((global::Tl.Playback*)buffer.GetUnsafeReadOnlyPtr(), buffer.Length);
            }
            if (!any) return;
            var entities = chunk.GetNativeArray(EntityHandle);
            var playbacks = Stay ? readOnly : chunk.GetBufferAccessor(ref PlaybackHandle);
            var horizons = !Stay && chunk.Has(ref HorizonHandle) ? (byte*)chunk.GetComponentDataPtrRW(ref HorizonHandle) : null;
            for (var row = 0; row < chunk.Count; row++)
            {
                var buffer = playbacks[row];
                var slots = (global::Tl.Playback*)buffer.GetUnsafeReadOnlyPtr();
                if (!DenseSlots.IsDense(slots, buffer.Length)) continue;
                DenseSlots.Push(Space, ref Index, Lanes, ThreadIndex, in chunk, entities[row], row, slots, buffer.Length, Clock, Back);
                if (Stay) continue;
                DenseSlots.Settle(Space, slots, buffer.Length, Clock);
                if (horizons != null) horizons[row] = 0;
            }
        }
    }

    [BurstCompile(FloatMode = FloatMode.Strict, FloatPrecision = FloatPrecision.Standard)]
    internal unsafe struct KindTurnJob : IJobChunk
    {
        [NativeDisableUnsafePtrRestriction] public DenseSpace* Space;
        public BufferTypeHandle<Playback> PlaybackHandle;
        public ComponentTypeHandle<TimelineHorizon> HorizonHandle;
        public ComponentTypeHandle<TimelineClock> ClockHandle;
        public BufferTypeHandle<PlaybackDue> DueHandle;
        public long Clock;
        public ushort Now;
        public bool Turns, Packs;
        [ReadOnly] public BufferTypeHandle<TimelineRequest> RequestHandle;
        [ReadOnly] public ComponentTypeHandle<TimelinePlaying> PlayingHandle;
        [ReadOnly] public ComponentTypeHandle<Disabled> DisabledHandle;
        [ReadOnly] public ComponentTypeHandle<Prefab> PrefabHandle;

        public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
        {
            if (!Turns) return;
            var ticks = Packs && chunk.Has(ref RequestHandle) && chunk.Has(ref PlayingHandle) && !chunk.Has(ref DisabledHandle) && !chunk.Has(ref PrefabHandle);
            var loose = !ticks;
            var read = chunk.GetBufferAccessorRO(ref PlaybackHandle);
            for (var row = 0; row < chunk.Count && !loose; row++)
                loose = read[row].Length != 0 && !DenseSlots.IsDense((global::Tl.Playback*)read[row].GetUnsafeReadOnlyPtr(), read[row].Length);
            if (!loose) return;
            var packs = ticks && !chunk.Has(ref ClockHandle);
            var playbacks = packs ? read : chunk.GetBufferAccessor(ref PlaybackHandle);
            var horizons = chunk.Has(ref HorizonHandle) ? (byte*)chunk.GetComponentDataPtrRW(ref HorizonHandle) : null;
            var clocks = chunk.Has(ref ClockHandle) ? (ushort*)chunk.GetComponentDataPtrRW(ref ClockHandle) : null;
            var dues = clocks != null && chunk.Has(ref DueHandle) ? chunk.GetBufferAccessor(ref DueHandle) : default;
            for (var row = 0; row < chunk.Count; row++)
            {
                var n = playbacks[row].Length;
                if (n == 0) continue;
                var slots = (global::Tl.Playback*)(packs ? playbacks[row].GetUnsafeReadOnlyPtr() : playbacks[row].GetUnsafePtr());
                if (DenseSlots.IsDense(slots, n))
                {
                    if (ticks) continue;
                    DenseSlots.Settle(Space, slots, n, Clock);
                }
                else if (clocks != null) TimelineTicks.Decode(slots, n, clocks[row]);
                if (clocks != null) clocks[row] = 0;
                if (dues.Length != 0)
                {
                    dues[row].ResizeUninitialized(n);
                    var due = (ushort*)dues[row].GetUnsafePtr();
                    for (var i = 0; i < n; i++) due[i] = (ushort)(Now & TimelineTicks.Mask);
                }
                if (horizons != null) horizons[row] = 0;
                for (var i = 0; i < n; i++) global::Tl.PlaybackRules.Turn(ref slots[i], true);
            }
        }
    }

    [BurstCompile(FloatMode = FloatMode.Strict, FloatPrecision = FloatPrecision.Standard)]
    internal struct KindForgetJob : IJobChunk
    {
        public BufferTypeHandle<Playback> PlaybackHandle;
        public BufferTypeHandle<PlaybackSideState> SideHandle;

        public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
        {
            var sides = chunk.GetBufferAccessor(ref SideHandle);
            var playbacks = chunk.GetBufferAccessor(ref PlaybackHandle);
            for (var row = 0; row < chunk.Count; row++)
            {
                var side = new PlaybackSideRows { Buffer = sides[row] };
                var slots = playbacks[row].Reinterpret<global::Tl.Playback>();
                for (var i = sides[row].Length - 1; i >= 0; i--)
                {
                    var slot = sides[row][i].Slot;
                    if (sides[row][i].History.Empty) continue;
                    if (slot < slots.Length) side.SetHistory(slot, ref slots.ElementAt(slot), default);
                    else side.Clear(slot);
                }
            }
        }
    }

    [BurstCompile(FloatMode = FloatMode.Strict, FloatPrecision = FloatPrecision.Standard)]
    public unsafe struct KindPulseClearJob : IJob
    {
        [NativeDisableUnsafePtrRestriction] public KindIndex Index;
        public bool AllowFastPulses;
        [ReadOnly] public BufferLookup<TimelineRequest> Requests;
        public BufferLookup<DeferredKindPulse> Deferred;
        public BufferLookup<KindEntryProvenance> Provenance;
        public int OrderVersion;
        public uint Generation;
        [ReadOnly] public EntityStorageInfoLookup Storage;
        [NativeDisableContainerSafetyRestriction] public KindHandleSet Handles;
        [ReadOnly] internal KindEnableHandles EnableHandles;
        [NativeDisableUnsafePtrRestriction] internal PackWorld* Pack;
        internal int Step;
        internal uint Sequence;
        internal bool Moved, Trim, Stays;

        public void Execute()
        {
            if (Pack != null) Pack->Turn(Step, Stays, Sequence, Moved);
            if (Index.WorkerCache != null)
                for (var t = 0; t < Index.ThreadCount; t++)
                    Index.WorkerCache[t].Flags = 0;
            if (Index.TickOrderVersion != null) *Index.TickOrderVersion = OrderVersion;
            if (Index.PrevSampledCount != null && Index.SampledCount != null)
            {
                *Index.PrevSampledCount = *Index.SampledCount;
                *Index.SampledCount = 0;
            }
            ulong fast = 0;
            for (var k = 0; k < Index.KindCount; k++)
            {
                if (Index.SlowCount[k] != 0)
                {
                    Index.HeldBufferKinds[k] = 1;
                    Index.SlowCount[k] = 0;
                }
                Index.SpillCount[k] = 0;
                Index.HeldSeen[k] = 0;
                var baseLane = Index.PulseLanes + k * Index.ThreadCount;
                var anyPending = false;
                for (var t = 0; t < Index.ThreadCount; t++)
                    if (baseLane[t].Count > 0) { anyPending = true; break; }
                if (anyPending)
                {
                    FlushKind(k, baseLane);
                    Index.HeldBufferKinds[k] = 1;
                }
                if (Trim)
                    for (var t = 0; t < Index.ThreadCount; t++) baseLane[t].Trim();
                if (Index.DispatchesCarriedPulses(k)) Index.DispatchPulseValues[k] = Index.NativePulseValues[k];
                if (AllowFastPulses && Index.HasPulseTable(k) && Index.HeldBufferKinds[k] == 0)
                    fast |= 1ul << k;
            }
            if (Index.TickFastPulses != null) *Index.TickFastPulses = fast;
            if (Index.Dense != null && Index.Dense->DispatchingCarriedPulses) Index.Dense->DispatchingCarriedPulses = false;
        }

        void FlushKind(int kind, KindPulseLane* baseLane)
        {
            var handleSet = (KindHandleSet*)UnsafeUtility.AddressOf(ref Handles);
            var mapped = KindHandleSet.IsMapped(handleSet, kind);
            var pv = Index.DispatchPulseValues + kind;
            var canWrite = mapped && pv->Data != null;
            if (canWrite)
            {
                var entryHandle = KindHandleSet.Entry(handleSet, kind);
                var activeHandle = KindHandleSet.Active(handleSet, kind);
                ref var enabled = ref KindEnableHandles.At(ref EnableHandles, kind);
                var starts = pv->Start;
                var carried = Index.DispatchesCarriedPulses(kind);
                var vbytes = pv->Stride;
                var stride = Index.EntryStride[kind];
                for (var th = 0; th < Index.ThreadCount; th++)
                {
                    var lane = baseLane + th;
                    var n = lane->Count;
                    if (n == 0) continue;
                    var items = lane->Items;
                    var flushing = Entity.Null;
                    var insertAt = 0;
                    for (var i = 0; i < n; i++)
                    {
                        var e = items[i].Entity;
                        if (!Storage.Exists(e)) continue;
                        var info = Storage[e];
                        if (!info.Chunk.Has(ref *entryHandle) || !info.Chunk.Has(ref *activeHandle)) continue;
                        if (!info.Chunk.Has(ref enabled) || !info.Chunk.IsComponentEnabled(ref enabled, info.IndexInChunk)) continue;
                        ref var hit = ref items[i];
                        var c = hit.Cell;
                        if (starts == null || (uint)c >= (uint)pv->Cells || hit.Timeline == 0) continue;
                        var provenance = hit.Provenance;
                        provenance.Batch = 1;
                        if (Requests.HasBuffer(e) && Requests[e].Length != 0 && Deferred.HasBuffer(e))
                        {
                            provenance.Batch = (int)Generation;
                            Deferred[e].Add(new DeferredKindPulse { Kind = (byte)kind, Slot = hit.Slot, Cell = carried ? ~c : c, Timeline = hit.Timeline, Provenance = provenance });
                            continue;
                        }
                        var s = starts[c];
                        var cnt = starts[c + 1] - s;
                        if (cnt <= 0) continue;
                        if (e != flushing)
                        {
                            flushing = e;
                            insertAt = 0;
                        }
                        var acc = info.Chunk.GetUntypedBufferAccessor(ref *entryHandle);
                        var len = acc.GetBufferLength(info.IndexInChunk);
                        acc.ResizeUninitialized(info.IndexInChunk, len + cnt);
                        var rowBase = (byte*)acc.GetUnsafePtr(info.IndexInChunk);
                        UnsafeUtility.MemMove(rowBase + (long)(insertAt + cnt) * stride, rowBase + (long)insertAt * stride, (long)(len - insertAt) * stride);
                        var sides = new KindEntrySides(Provenance[e], kind);
                        sides.Insert(insertAt, cnt);
                        var dstBase = rowBase + (long)insertAt * stride;
                        var src = pv->Data + (long)s * vbytes;
                        for (var p = 0; p < cnt; p++)
                        {
                            var dst = dstBase + (long)p * stride;
                            UnsafeUtility.MemClear(dst, stride);
                            *(global::Tl.KindEntry*)dst = new global::Tl.KindEntry { Slot = hit.Slot, Timeline = hit.Timeline,
                                Flags = global::Tl.KindEntryFlags.Pulse | global::Tl.KindEntryFlags.Ready };
                            sides.Set(insertAt + p, (global::Tl.KindEntry*)dst, Index.FiringOffset(kind), provenance);
                            UnsafeUtility.MemCpy(dst + Index.ValueOffset(kind), src + (long)p * vbytes, vbytes);
                        }
                        insertAt += cnt;
                        if (len == 0) info.Chunk.SetComponentEnabled(ref *activeHandle, info.IndexInChunk, true);
                    }
                    lane->Clear();
                }
            }
            else
            {
                for (var th = 0; th < Index.ThreadCount; th++) baseLane[th].Clear();
            }
        }
    }

    [BurstCompile(FloatMode = FloatMode.Strict, FloatPrecision = FloatPrecision.Standard)]
    public unsafe partial struct KindTickJob : IJobChunk
    {
        [NativeDisableUnsafePtrRestriction] public KindIndex Index;
        [NativeDisableUnsafePtrRestriction] public global::Tl.KindTables Tables;
        [ReadOnly] public EntityTypeHandle EntityHandle;
        [NativeSetThreadIndex] internal int ThreadIndex;
        public BufferTypeHandle<Playback> PlaybackHandle;
        public BufferTypeHandle<PlaybackSideState> SideHandle;
        public BufferTypeHandle<PlaybackCrossing> CrossingHandle;
        public BufferTypeHandle<DeferredKindPulse> DeferredHandle;
        public BufferTypeHandle<KindEntryProvenance> ProvenanceHandle;
        public BufferTypeHandle<TimelineRequest> RequestHandle;
        public ComponentTypeHandle<TimelinePlaying> PlayingHandle;
        public ComponentTypeHandle<TimelineHorizon> HorizonHandle;
        public ComponentTypeHandle<TimelineClock> ClockHandle;
        public BufferTypeHandle<PlaybackDue> DueHandle;
        [NativeDisableContainerSafetyRestriction] public KindHandleSet Handles;
        [ReadOnly] internal KindEnableHandles EnableHandles;
        internal ulong PulseKinds;
        [NativeDisableUnsafePtrRestriction] public int* Counters;
        public int StepDir;
        public uint LastSystemVersion;
        public bool Sweep;
        public int HorizonLimit;
        public bool ForgetHorizons;
        public ushort Now;
        public uint Generation;
        [NativeDisableUnsafePtrRestriction] public KindDense* Dense;
        [NativeDisableUnsafePtrRestriction] public DenseSpace* Space;
        [NativeDisableUnsafePtrRestriction] internal PackWorld* Pack;
        public long DenseFrom;
        public uint DenseTo;
        public ComponentTypeHandle<TimelineDenseChunk> DenseChunkHandle;
        [ReadOnly] public ComponentTypeHandle<TimelineParamRow> ParamRowHandle;
        [NativeDisableUnsafePtrRestriction] public global::Tl.ParamRows Params;
        public NativeQueue<Entity>.ParallelWriter Resets;
        public bool TrackResets;
        internal bool Handovers, Turning;

        readonly long ClockTo => Turning ? DenseFrom : DenseFrom + StepDir;

        public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
        {
            global::Tl.KindRules.CountManagedRun(ref Counters[KindCounter.ManagedRuns]);
            if (Pack != null && Calm(in chunk)) return;
            var count = chunk.Count;
            var changed = chunk.DidChange(ref PlaybackHandle, LastSystemVersion);
            var playbackChanged = Space != null && changed;
            var joined = Space != null && (playbackChanged || chunk.DidOrderChange(LastSystemVersion));
            var cache = Index.WorkerCache != null && (uint)ThreadIndex < (uint)Index.ThreadCount ? Index.WorkerCache + ThreadIndex : null;
            var arch = chunk.Archetype;
            bool hasClock, hasDue, hasHorizon, hasRequest;
            if (cache != null && (cache->Flags & 1) != 0 && cache->Archetype.Equals(arch))
            {
                var cf = cache->Flags;
                hasClock = (cf & 2) != 0;
                hasDue = (cf & 4) != 0;
                hasHorizon = (cf & 8) != 0;
                hasRequest = (cf & 16) != 0;
            }
            else
            {
                hasClock = chunk.Has(ref ClockHandle);
                hasDue = hasClock && chunk.Has(ref DueHandle);
                hasHorizon = chunk.Has(ref HorizonHandle);
                hasRequest = chunk.Has(ref RequestHandle);
                if (cache != null)
                {
                    cache->Archetype = arch;
                    cache->Reach = 0;
                    cache->Flags = (byte)(1 | (hasClock ? 2 : 0) | (hasDue ? 4 : 0) | (hasHorizon ? 8 : 0) | (hasRequest ? 16 : 0));
                }
            }
            byte* horizons = null;
            ushort* clocks = null;
            var dues = default(BufferAccessor<PlaybackDue>);
            if (hasClock)
            {
                if (hasDue)
                {
                    clocks = (ushort*)chunk.GetNativeArray(ref ClockHandle).GetUnsafePtr();
                    dues = chunk.GetBufferAccessor(ref DueHandle);
                    if (joined) Encode(in chunk, dues, clocks, hasHorizon ? (byte*)chunk.GetNativeArray(ref HorizonHandle).GetUnsafePtr() : null);
                }
                else
                {
                    Unclock(in chunk, count);
                    changed = chunk.DidChange(ref PlaybackHandle, LastSystemVersion);
                }
            }
            if (HorizonLimit > 0 && hasHorizon)
            {
                horizons = (byte*)chunk.GetNativeArray(ref HorizonHandle).GetUnsafePtr();
                if (ForgetHorizons || changed || clocks == null && chunk.DidOrderChange(LastSystemVersion))
                {
                    UnsafeUtility.MemClear(horizons, count);
                    if (clocks != null)
                    {
                        var all = chunk.GetBufferAccessor(ref PlaybackHandle);
                        for (var row = 0; row < count; row++)
                            DueNow(dues[row], all[row].Length);
                    }
                }
            }
            else if (clocks != null)
            {
                var all = chunk.GetBufferAccessor(ref PlaybackHandle);
                for (var row = 0; row < count; row++)
                {
                    if (dues[row].Length != 0) dues[row].Clear();
                    if (clocks[row] == 0) continue;
                    TimelineTicks.Decode((global::Tl.Playback*)all[row].GetUnsafePtr(), all[row].Length, clocks[row]);
                    clocks[row] = 0;
                }
                clocks = null;
            }
            var requested = hasRequest && (Sweep || chunk.DidChange(ref RequestHandle, LastSystemVersion));
            var playing = chunk.GetEnableableBits(ref PlayingHandle);
            var buffers = Index.WorkerBuffers != null && (uint)ThreadIndex < (uint)Index.ThreadCount && Index.KindCount > 0 ? Index.WorkerBuffers + ThreadIndex * Index.KindCount : null;
            var masks = Index.WorkerMasks != null && (uint)ThreadIndex < (uint)Index.ThreadCount && Index.KindCount > 0 ? Index.WorkerMasks + ThreadIndex * Index.KindCount : null;
            var tables = Tables.Timelines != null || Tables.Closure != null ? Tables : Index.Tables;
            tables.FastPulseMask = Index.TickFastPulses != null ? *Index.TickFastPulses : 0ul;
            tables.Handovers = Handovers;
            var paramChunk = Params.Header != null && Index.ChainedKinds != 0 && chunk.Has(ref ParamRowHandle);
            var playbacks = chunk.GetBufferAccessor(ref PlaybackHandle);
            var hasDenseChunk = Space != null && clocks == null && chunk.HasChunkComponent(ref DenseChunkHandle);
            ulong requested0 = 0, requested1 = 0;
            var enableMasks = stackalloc v128[Index.KindCount];
            var ctx = new KindCursor
            {
                Index = (KindIndex*)UnsafeUtility.AddressOf(ref Index),
                Tables = &tables,
                Handles = (KindHandleSet*)UnsafeUtility.AddressOf(ref Handles),
                EnableMasks = enableMasks,
                Buffers = buffers,
                Masks = masks,
                Counters = Counters,
                PlayingHandlePtr = (ComponentTypeHandle<TimelinePlaying>*)UnsafeUtility.AddressOf(ref PlayingHandle),
                Playbacks = playbacks,
                Sides = chunk.GetBufferAccessor(ref SideHandle),
                Crossings = chunk.GetBufferAccessor(ref CrossingHandle),
                Deferred = chunk.GetBufferAccessor(ref DeferredHandle),
                Provenance = chunk.GetBufferAccessor(ref ProvenanceHandle),
                StepDir = StepDir,
                Generation = Generation,
                EntityHandle = EntityHandle,
            };
            ctx.Bind(in chunk);
            if (cache != null)
            {
                ctx.Cache = cache;
                if ((cache->Flags & 32) != 0)
                {
                    ctx.Reach = cache->Reach;
                    ctx.HasReach = true;
                }
            }
            ctx.Defer();
            if (paramChunk) tables.FastPulseMask = 0;
            ctx.HadSampled = HadSampled(in chunk);
            if (ctx.HadSampled) ctx.CopiesRO = (TimelinePlaying*)chunk.GetRequiredComponentDataPtrRO(ref PlayingHandle);
            for (var row = 0; ctx.CopiesRO != null && row < count; row++)
                if (ctx.CopiesRO[row].Copies != 0 && ((row < 64 ? playing.ULong0 : playing.ULong1) >> (row & 63) & 1) == 0) ctx.Sampled(row, 0);
            var info = hasDenseChunk ? chunk.GetChunkComponentData(ref DenseChunkHandle) : default;
            var block = Pack != null ? Pack->Find(in chunk, in info) : null;
            if (playing.ULong0 == 0 && (count <= 64 || playing.ULong1 == 0) && (block == null || (block->Rows0 | block->Rows1) == 0))
            {
                var lost = block == null && info.Pool != 0;
                if (lost || joined) Unpack(in chunk);
                if (lost) chunk.GetChunkComponentDataRW(ref DenseChunkHandle) = default;
                if (!requested) return;
            }
            ctx.ReadEnablement(ref EnableHandles, ctx.Reach & PulseKinds);
            if (requested)
            {
                var requests = chunk.GetBufferAccessor(ref RequestHandle);
                for (var row = 0; row < count; row++)
                {
                    var queue = requests[row];
                    if (queue.Length == 0)
                    {
                        if ((Now & 63) == 0 && queue.Capacity != 0) queue.TrimExcess();
                        continue;
                    }
                    if (row < 64) requested0 |= 1ul << row;
                    else requested1 |= 1ul << (row - 64);
                    if (horizons != null) horizons[row] = 0;
                    if (clocks != null) TimelineTicks.Decode((global::Tl.Playback*)playbacks[row].GetUnsafePtr(), playbacks[row].Length, clocks[row]);
                    else if (Space != null && DenseSlots.IsDense((global::Tl.Playback*)playbacks[row].GetUnsafePtr(), playbacks[row].Length))
                        Loosen((global::Tl.Playback*)playbacks[row].GetUnsafePtr(), playbacks[row].Length);
                    if (Turning) Turn((global::Tl.Playback*)playbacks[row].GetUnsafePtr(), playbacks[row].Length);
                    Reserve(playbacks[row], (TimelineRequest*)queue.GetUnsafeReadOnlyPtr(), queue.Length);
                    var slots = new KindSlots(playbacks[row], &ctx, row);
                    BySlot((TimelineRequest*)queue.GetUnsafePtr(), queue.Length);
                    for (var r = 0; r < queue.Length; r++)
                    {
                        var request = queue[r];
                        if (request.Op == global::Tl.RequestOp.Reset)
                        {
                            if (TrackResets) Resets.Enqueue(chunk.GetNativeArray(EntityHandle)[row]);
                            ctx.Reset(row);
                        }
                        global::Tl.PlaybackRules.Apply(ref slots, Index.Timelines, Index.TimelineCount, request.Op, request.Timeline, request.At, request.InstanceKey, out var full);
                        if (full || request.Op == global::Tl.RequestOp.Start && request.Timeline > Index.TimelineCount)
                            System.Threading.Interlocked.Increment(ref Counters[KindCounter.DroppedStarts]);
                        if (request.Op == global::Tl.RequestOp.Reset)
                        {
                            playbacks[row].Clear();
                            slots = new KindSlots(playbacks[row], &ctx, row);
                        }
                    }
                    if (Turning) Turn((global::Tl.Playback*)playbacks[row].GetUnsafePtr(), playbacks[row].Length);
                    ctx.FlushDeferred(row);
                    queue.Clear();
                    if (clocks != null)
                    {
                        TimelineTicks.Encode((global::Tl.Playback*)playbacks[row].GetUnsafePtr(), playbacks[row].Length, clocks[row]);
                        DueNow(dues[row], playbacks[row].Length);
                    }
                    ctx.SetPlaying(ref PlayingHandle, row, true);
                }
                playing = chunk.GetEnableableBits(ref PlayingHandle);
            }
            var hasPlaying = playing.ULong0 != 0 || count > 64 && playing.ULong1 != 0;
            if (hasPlaying || block != null)
            {
                var reverse = global::Tl.SlotWord.WorldReverse(StepDir > 0);
                var copiesRo = ctx.CopiesRO;
                var anyClosed = (ctx.Closed0 | ctx.Closed1) != 0;
                var sink = new UnityPulseSink { Cursor = (KindCursor*)UnsafeUtility.AddressOf(ref ctx), EntityHandle = EntityHandle, Entities = null, ThreadIndex = ThreadIndex, IsActive = true };
                var settleParamRows = paramChunk && Space != null && clocks == null;
                if (settleParamRows && block != null) block->Epoch = 0;
                if (Space != null && clocks == null && !paramChunk)
                {
                    TickPacked(in chunk, in tables, ref ctx, ref sink, playbacks, playing, copiesRo, anyClosed, horizons, reverse, playbackChanged, block, hasDenseChunk, requested0, requested1);
                    return;
                }
                if (settleParamRows)
                    for (var row = 0; row < count; row++) Unpack(playbacks[row], horizons, row);
                if (clocks == null && horizons == null)
                {
                    var allPlaying = count <= 64
                        ? playing.ULong0 == (count == 64 ? ~0ul : (1ul << count) - 1)
                        : playing.ULong0 == ~0ul && playing.ULong1 == (count == 128 ? ~0ul : (1ul << (count - 64)) - 1);
                    if (allPlaying)
                    {
                        if (copiesRo == null && !anyClosed)
                        {
                            for (var row = 0; row < count; row++)
                            {
                                var slots = playbacks[row];
                                if (!global::Tl.KindRules.TickEntity(in tables, (global::Tl.Playback*)slots.GetUnsafePtr(), slots.Length, ref ctx, row, StepDir, ref sink))
                                    ctx.SetPlaying(ref PlayingHandle, row, false);
                            }
                        }
                        else
                        {
                            for (var row = 0; row < count; row++)
                            {
                                if (copiesRo != null && copiesRo[row].Copies != 0) ctx.Sampled(row, 0);
                                sink.IsActive = !anyClosed || !ctx.IsClosed(row);
                                var slots = playbacks[row];
                                if (!global::Tl.KindRules.TickEntity(in tables, (global::Tl.Playback*)slots.GetUnsafePtr(), slots.Length, ref ctx, row, StepDir, ref sink))
                                    ctx.SetPlaying(ref PlayingHandle, row, false);
                            }
                        }
                    }
                    else
                    {
                        for (var kw = 0; kw < 2; kw++)
                        {
                            if (kw == 1 && count <= 64) break;
                            var kb = kw == 0 ? playing.ULong0 : playing.ULong1;
                            while (kb != 0)
                            {
                                var row = (kw << 6) + (int)global::Unity.Mathematics.math.tzcnt(kb);
                                kb &= kb - 1;
                                if (row >= count) break;
                                if (copiesRo != null && copiesRo[row].Copies != 0) ctx.Sampled(row, 0);
                                sink.IsActive = !anyClosed || !ctx.IsClosed(row);
                                var slots = playbacks[row];
                                if (!global::Tl.KindRules.TickEntity(in tables, (global::Tl.Playback*)slots.GetUnsafePtr(), slots.Length, ref ctx, row, StepDir, ref sink))
                                    ctx.SetPlaying(ref PlayingHandle, row, false);
                            }
                        }
                    }
                    return;
                }
                for (var kw = 0; kw < 2; kw++)
                {
                    if (kw == 1 && count <= 64) break;
                    var kb = kw == 0 ? playing.ULong0 : playing.ULong1;
                    while (kb != 0)
                    {
                        var row = (kw << 6) + (int)global::Unity.Mathematics.math.tzcnt(kb);
                        kb &= kb - 1;
                        if (row >= count) break;
                        if (copiesRo != null && copiesRo[row].Copies != 0) ctx.Sampled(row, 0);
                        sink.IsActive = !anyClosed || !ctx.IsClosed(row);
                        StepExplicit(in tables, ref ctx, ref sink, playbacks[row], dues, clocks, horizons, row, reverse);
                    }
                }
            }
        }
    }

    public unsafe partial struct KindTickJob
    {
        static void BySlot(TimelineRequest* items, int count)
        {
            for (var i = 1; i < count; i++)
            {
                var item = items[i];
                var j = i - 1;
                while (j >= 0 && items[j].Slot > item.Slot)
                {
                    items[j + 1] = items[j];
                    j--;
                }
                items[j + 1] = item;
            }
        }

        void Encode(in ArchetypeChunk chunk, BufferAccessor<PlaybackDue> dues, ushort* clocks, byte* horizons)
        {
            var playbacks = chunk.GetBufferAccessorRO(ref PlaybackHandle);
            for (var row = 0; row < chunk.Count; row++)
            {
                if (!DenseSlots.IsDense((global::Tl.Playback*)playbacks[row].GetUnsafeReadOnlyPtr(), playbacks[row].Length)) continue;
                var buffer = chunk.GetBufferAccessor(ref PlaybackHandle)[row];
                Unpack(buffer, horizons, row);
                TimelineTicks.Encode((global::Tl.Playback*)buffer.GetUnsafePtr(), buffer.Length, clocks[row]);
                DueNow(dues[row], buffer.Length);
            }
        }

        bool Calm(in ArchetypeChunk chunk)
        {
            if (!chunk.HasChunkComponent(ref DenseChunkHandle)) return false;
            var block = Pack->Find(in chunk, chunk.GetChunkComponentData(ref DenseChunkHandle));
            if (block == null || block->Epoch != Pack->Epoch || (block->Exact0 | block->Exact1) != 0 || (block->Rows0 | block->Rows1) == 0) return false;
            if (block->Finite && (int)(DenseTo - block->Due) >= 0) return false;
            if (Index.TickFastPulses == null || (block->Reach & Dense->Pulses & ~*Index.TickFastPulses) != 0) return false;
            if (!block->Holds(in chunk) || block->PlaybackVersion != chunk.GetChangeVersion(ref PlaybackHandle)) return false;
            if (chunk.Has(ref RequestHandle) && (Sweep || chunk.DidChange(ref RequestHandle, LastSystemVersion))) return false;
            var count = chunk.Count;
            var playing = chunk.GetEnableableBits(ref PlayingHandle);
            var all0 = count >= 64 ? ~0ul : (1ul << count) - 1;
            var all1 = count <= 64 ? 0ul : count == 128 ? ~0ul : (1ul << (count - 64)) - 1;
            if ((playing.ULong0 & all0) != block->Rows0 || (playing.ULong1 & all1) != block->Rows1) return false;
            if (Params.Header != null && Index.ChainedKinds != 0 && chunk.Has(ref ParamRowHandle)) return false;
            if (((all0 ^ block->Rows0) | (all1 ^ block->Rows1)) != 0 && HadSampled(in chunk))
            {
                var copies = (TimelinePlaying*)chunk.GetRequiredComponentDataPtrRO(ref PlayingHandle);
                for (var row = 0; row < count; row++)
                    if (copies[row].Copies != 0) return false;
            }
            var handles = (KindHandleSet*)UnsafeUtility.AddressOf(ref Handles);
            for (var kinds = block->Reach & ~Dense->SpanKinds; kinds != 0; kinds &= kinds - 1)
            {
                var active = chunk.GetEnableableBits(ref *KindHandleSet.Active(handles, global::Unity.Mathematics.math.tzcnt(kinds)));
                if (((active.ULong0 & all0) | (active.ULong1 & all1)) != 0) return false;
            }
            for (var kinds = block->Reach & Dense->Pulses; kinds != 0; kinds &= kinds - 1)
            {
                var enabled = chunk.GetEnableableBits(ref KindEnableHandles.At(ref EnableHandles, global::Unity.Mathematics.math.tzcnt(kinds)));
                if (((block->Rows0 & ~enabled.ULong0) | (block->Rows1 & ~enabled.ULong1)) != 0) return false;
            }
            if (Pack->Sweep) block->Seen = DenseTo;
            Keep(in chunk, block, chunk.GetBufferAccessorRO(ref PlaybackHandle));
            return true;
        }

        bool HadSampled(in ArchetypeChunk chunk) => Index.PrevSampledCount == null || *Index.PrevSampledCount != 0 || chunk.DidOrderChange(LastSystemVersion);

        void Keep(in ArchetypeChunk chunk, PackBlock* block, BufferAccessor<Playback> buffers)
        {
            if (block->Live ? DenseTo - block->From >= PackTables.Ahead : block->Columns == 0) Advance(in chunk, block, buffers);
            else if (!block->Live)
            {
                if (block->Marks != Pack->Marks) Mark(in chunk, block, buffers);
                Pack->Ask(block->Columns * RowsOf(block));
            }
        }

        static int RowsOf(PackBlock* block) => global::Unity.Mathematics.math.countbits(block->Rows0) + global::Unity.Mathematics.math.countbits(block->Rows1);

        void Mark(in ArchetypeChunk chunk, PackBlock* block, BufferAccessor<Playback> buffers)
        {
            block->Marks = Pack->Marks;
            block->GatherFrom = DenseTo + 1u;
            for (var row = 0; row < chunk.Count; row++)
            {
                if (((row < 64 ? block->Rows0 : block->Rows1) >> (row & 63) & 1) == 0) continue;
                var slots = (global::Tl.Playback*)buffers[row].GetUnsafeReadOnlyPtr();
                for (var i = 0; i < buffers[row].Length; i++)
                    if (slots[i].Timeline != 0) Pack->Use(slots[i].Timeline - 1, (slots[i].Flags & global::Tl.PlaybackFlags.Reverse) != 0);
            }
        }

        static void Reserve(DynamicBuffer<Playback> buffer, TimelineRequest* requests, int count)
        {
            var need = buffer.Length;
            for (var r = 0; r < count; r++)
                if (requests[r].Op == global::Tl.RequestOp.Start) need++;
            if (need <= buffer.Capacity) return;
            var slots = (Playback*)buffer.GetUnsafeReadOnlyPtr();
            for (var i = 0; i < buffer.Length; i++)
                if (slots[i].Timeline == 0) need--;
            need = global::Unity.Mathematics.math.min(need, TimelineKernel.MaxSlotsPerEntity);
            if (need > buffer.Capacity) buffer.Capacity = need + 7 & ~7;
        }

        struct PackRows
        {
            internal ulong Rows0, Rows1, Dirty0, Dirty1, Exact0, Exact1, Finite0, Finite1;
            internal fixed uint Dues[128];

            internal void Put(int row, bool dirty, bool exact, bool finite, uint due)
            {
                var bit = 1ul << row;
                Dues[row] = due;
                if (row < 64)
                {
                    Rows0 |= bit;
                    if (dirty) Dirty0 |= bit;
                    if (exact) Exact0 |= bit;
                    if (finite) Finite0 |= bit;
                    return;
                }
                Rows1 |= bit;
                if (dirty) Dirty1 |= bit;
                if (exact) Exact1 |= bit;
                if (finite) Finite1 |= bit;
            }
        }

        void TickPacked(in ArchetypeChunk chunk, in global::Tl.KindTables tables, ref KindCursor ctx, ref UnityPulseSink sink, BufferAccessor<Playback> playbacks, v128 playing, TimelinePlaying* copiesRo, bool anyClosed, byte* horizons, ulong reverse, bool playbackChanged, PackBlock* block, bool hasDenseChunk, ulong requested0, ulong requested1)
        {
            var count = chunk.Count;
            var ready = Pack != null && hasDenseChunk;
            var settleAll = !ready || playbackChanged;
            var known = !settleAll && block != null && block->Epoch == Pack->Epoch && block->Holds(in chunk);
            var spans = ready ? Dense->SpanKinds : 0ul;
            var pulses = ready ? Dense->Pulses : 0ul;
            ulong pending0 = 0, pending1 = 0, held0 = 0, held1 = 0, holds = 0;
            if (!settleAll)
            {
                ctx.EnsureReach();
                holds = pulses & ctx.Reach & ~tables.FastPulseMask;
                if (holds != 0) held0 = held1 = ~0ul;
                for (var kinds = pulses & ctx.DisabledKinds; kinds != 0; kinds &= kinds - 1)
                {
                    var enabled = ctx.EnableMasks[global::Unity.Mathematics.math.tzcnt(kinds)];
                    holds |= kinds & (0ul - kinds);
                    held0 |= ~enabled.ULong0;
                    held1 |= ~enabled.ULong1;
                }
                for (var kinds = ctx.Reach & ~spans; kinds != 0; kinds &= kinds - 1)
                {
                    var active = chunk.GetEnableableBits(ref *KindHandleSet.Active(ctx.Handles, global::Unity.Mathematics.math.tzcnt(kinds)));
                    pending0 |= active.ULong0;
                    pending1 |= active.ULong1;
                }
            }
            var next = default(PackRows);
            for (var row = 0; row < count; row++)
            {
                var low = row < 64;
                var bit = 1ul << row;
                var plays = ((low ? playing.ULong0 : playing.ULong1) & bit) != 0;
                var requested = ((low ? requested0 : requested1) & bit) != 0;
                var pending = ((low ? pending0 : pending1) & bit) != 0;
                var held = ((low ? held0 : held1) & bit) != 0;
                var stays = known && plays && !requested && ((low ? block->Rows0 : block->Rows1) & bit) != 0;
                var finite = stays && ((low ? block->Finite0 : block->Finite1) & bit) != 0;
                var due = finite ? block->Dues[row] : 0u;
                stays &= !finite || (int)(DenseTo - due) < 0;
                var wasExact = stays && ((low ? block->Exact0 : block->Exact1) & bit) != 0;
                if (stays && !pending && !held && !wasExact)
                {
                    next.Put(row, false, false, finite, due);
                    continue;
                }
                var buffer = playbacks[row];
                var raw = (global::Tl.Playback*)buffer.GetUnsafePtr();
                var n = buffer.Length;
                if (DenseSlots.IsDense(raw, n))
                {
                    if (stays && !pending && !(held && Meets(raw, n, holds, ClockTo)))
                    {
                        raw->Phase = DenseSlots.Marker;
                        next.Put(row, false, false, finite, due);
                        continue;
                    }
                    if (Turning && !settleAll && plays && !pending && !(held && Meets(raw, n, holds, ClockTo)))
                    {
                        DenseSlots.Settle(Space, raw, n, DenseFrom);
                        if (TryPack(raw, n, 0, 1, out var after))
                        {
                            next.Put(row, true, false, after != PackTables.Never, DenseTo + (uint)after);
                            if (horizons != null) horizons[row] = 0;
                            continue;
                        }
                        Turn(raw, n);
                    }
                    else Loosen(raw, n);
                    if (horizons != null) horizons[row] = 0;
                }
                if (!plays) continue;
                if (copiesRo != null && copiesRo[row].Copies != 0) ctx.Sampled(row, 0);
                sink.IsActive = !anyClosed || !ctx.IsClosed(row);
                if (!settleAll && !pending && (copiesRo == null || copiesRo[row].Copies == 0) && TryPack(raw, n, -StepDir, 2, out var calm))
                {
                    if (!held || !Meets(raw, n, holds, ClockTo))
                    {
                        next.Put(row, true, false, calm != PackTables.Never, DenseTo - 1u + (uint)calm);
                        if (horizons != null) horizons[row] = 0;
                        continue;
                    }
                    DenseSlots.Settle(Space, raw, n, ClockTo - StepDir);
                }
                if (horizons != null)
                {
                    var steps = horizons[row];
                    if (steps != 0)
                    {
                        horizons[row] = (byte)(steps - 1);
                        global::Tl.GlideKernel.RunScalar((ulong*)raw, n, reverse);
                        continue;
                    }
                }
                if (!global::Tl.KindRules.TickEntity(in tables, raw, n, ref ctx, row, StepDir, ref sink))
                {
                    ctx.SetPlaying(ref PlayingHandle, row, false);
                    continue;
                }
                buffer = playbacks[row];
                raw = (global::Tl.Playback*)buffer.GetUnsafePtr();
                n = buffer.Length;
                if (ready && (ctx.Copies == null || ctx.Copies[row].Copies == 0) && !ctx.HasEntries(row, ~pulses) && TryPack(raw, n, 0, 1, out calm))
                {
                    var exact = Meets(raw, n, pulses, ClockTo);
                    if (exact) raw->Phase |= DenseSlots.ExactPulses;
                    next.Put(row, true, exact, calm != PackTables.Never, DenseTo + (uint)calm);
                    if (horizons != null) horizons[row] = 0;
                }
                else if (horizons != null)
                    horizons[row] = global::Tl.Horizon.OfKindRun(raw, n, in tables, in Index.Calm, reverse, HorizonLimit);
            }
            if (ready) Commit(in chunk, ref ctx, block, known, ref next);
        }

        void Loosen(global::Tl.Playback* raw, int n)
        {
            DenseSlots.Settle(Space, raw, n, DenseFrom);
            if (Turning) Turn(raw, n);
        }

        static void Turn(global::Tl.Playback* raw, int n)
        {
            for (var i = 0; i < n; i++) global::Tl.PlaybackRules.Turn(ref raw[i], true);
        }

        bool Meets(global::Tl.Playback* raw, int n, ulong kinds, long clock)
        {
            for (var i = 0; i < n; i++)
            {
                var cell = DenseSlots.PulseCell(Space, in Index, raw + i, clock, StepDir < 0);
                if (cell >= 0 && (Index.PulseMasks[cell] & kinds) != 0) return true;
            }
            return false;
        }

        bool TryPack(global::Tl.Playback* raw, int n, int lead, int least, out int calm)
        {
            calm = PackTables.Never;
            if (n == 0 || n > KindDense.MaxSlots) return false;
            var tables = Pack->Tables;
            var back = StepDir < 0;
            var live = false;
            for (var i = 0; i < n; i++)
            {
                var s = raw + i;
                if (s->Timeline == 0)
                {
                    if (*(ulong*)s != 0) return false;
                    continue;
                }
                var t = s->Timeline - 1;
                if ((uint)t >= (uint)Space->Timelines || (s->Flags & ~(global::Tl.PlaybackFlags.Reverse | global::Tl.PlaybackFlags.HasSideState)) != 0 || (s->Rate | s->Phase) != 0) return false;
                if (s->Tick >= Space->Duration[t] || s->Channel != Space->Channel[t]) return false;
                var reverse = (s->Flags & global::Tl.PlaybackFlags.Reverse) != 0;
                if (!tables->Fits(t, reverse))
                {
                    if (reverse && !tables->Mixed && tables->Fits(t, false)) Pack->WantsMixed = 1;
                    return false;
                }
                var steps = tables->CalmOf(t, reverse, s->Tick, back);
                if ((s->Flags & global::Tl.PlaybackFlags.HasSideState) != 0)
                    steps = global::Unity.Mathematics.math.min(steps, reverse != back ? s->Tick + 1 : Space->Duration[t] - s->Tick);
                if (steps < least) return false;
                calm = global::Unity.Mathematics.math.min(calm, steps);
                live = true;
            }
            if (!live) return false;
            for (var i = 0; i < n; i++)
            {
                var s = raw + i;
                if (s->Timeline == 0) continue;
                int t = s->Timeline - 1, duration = Space->Duration[t];
                var phase = ((s->Flags & global::Tl.PlaybackFlags.Reverse) != 0 ? duration - 1 - s->Tick : s->Tick) - Pack->Now[t] - lead;
                s->Tick = (ushort)(phase < 0 ? phase + duration : phase >= duration ? phase - duration : phase);
            }
            raw->Phase = DenseSlots.Marker;
            return true;
        }

        void Commit(in ArchetypeChunk chunk, ref KindCursor ctx, PackBlock* block, bool known, ref PackRows next)
        {
            if ((next.Rows0 | next.Rows1) == 0)
            {
                if (block == null) return;
                block->Rows0 = block->Rows1 = 0;
                block->Epoch = 0;
                block->Seen = DenseTo;
                return;
            }
            if (block == null) block = Pack->Take(in chunk, out chunk.GetChunkComponentDataRW(ref DenseChunkHandle));
            if (block == null) return;
            if (!known)
            {
                next.Dirty0 = next.Rows0;
                next.Dirty1 = next.Rows1;
                ctx.EnsureReach();
                block->Reach = ctx.Reach;
                block->Epoch = Pack->Epoch;
                block->OrderVersion = chunk.GetOrderVersion();
                block->Fit(chunk.Count);
            }
            block->Rows0 = next.Rows0;
            block->Rows1 = next.Rows1;
            block->Exact0 = next.Exact0;
            block->Exact1 = next.Exact1;
            block->Finite0 = next.Finite0;
            block->Finite1 = next.Finite1;
            block->Seen = DenseTo;
            block->PlaybackVersion = chunk.GetChangeVersion(ref PlaybackHandle);
            if (block->Finite)
            {
                if (block->Dues == null) block->Dues = (uint*)KindDense.Zeroed((long)block->Lanes * 4);
                var nearest = int.MaxValue;
                for (var word = 0; word < 2; word++)
                    for (var bits = word == 0 ? next.Finite0 : next.Finite1; bits != 0; bits &= bits - 1)
                    {
                        var row = (word << 6) + global::Unity.Mathematics.math.tzcnt(bits);
                        block->Dues[row] = next.Dues[row];
                        nearest = global::Unity.Mathematics.math.min(nearest, (int)(next.Dues[row] - DenseTo));
                    }
                block->Due = DenseTo + (uint)nearest;
            }
            var buffers = chunk.GetBufferAccessorRO(ref PlaybackHandle);
            if ((next.Dirty0 | next.Dirty1) != 0)
            {
                int load = 0, widest = 0;
                for (var row = 0; row < chunk.Count; row++)
                {
                    if (((row < 64 ? next.Rows0 : next.Rows1) >> (row & 63) & 1) == 0) continue;
                    var n = buffers[row].Length;
                    load += n;
                    widest = global::Unity.Mathematics.math.max(widest, n);
                }
                var rows = global::Unity.Mathematics.math.max(PackTables.AheadRows, RowsOf(block));
                if (load < (known && block->Live ? PackTables.AheadStay : PackTables.AheadLoad) * rows)
                {
                    Column(in chunk, block, known && !block->Live && block->Columns != 0 && block->Marks == Pack->Marks, widest, ref next, buffers);
                    Pack->Ask(block->Columns * RowsOf(block));
                    return;
                }
                if (!known || !block->Live) block->Columns = 0;
                if (!known)
                {
                    block->Live = false;
                    return;
                }
                if (block->Live && DenseTo - block->From < PackTables.Ahead) Look(in chunk, block, next.Dirty0, next.Dirty1, buffers);
            }
            Keep(in chunk, block, buffers);
        }

        void Column(in ArchetypeChunk chunk, PackBlock* block, bool keep, int widest, ref PackRows next, BufferAccessor<Playback> buffers)
        {
            var tables = Pack->Tables;
            var lanes = block->Lanes;
            var stride = (tables->Wide ? 4 : 2) * lanes;
            KindDense.Free(block->Window);
            block->Window = null;
            block->Live = false;
            if (!keep)
            {
                block->Columns = 0;
                block->GatherFrom = DenseTo;
                block->Marks = Pack->Marks;
                next.Dirty0 = next.Rows0;
                next.Dirty1 = next.Rows1;
            }
            if (widest > block->Capacity)
            {
                var cells = (byte*)KindDense.Zeroed((long)widest * stride);
                UnsafeUtility.MemCpy(cells, block->Cells, (long)block->Columns * stride);
                KindDense.Free(block->Cells);
                block->Cells = cells;
                block->Capacity = widest;
            }
            if (widest > block->Columns)
            {
                for (var i = block->Columns * lanes; i < widest * lanes; i++)
                    if (tables->Wide) ((int*)block->Cells)[i] = PackTables.Empty;
                    else ((ushort*)block->Cells)[i] = PackTables.Empty;
                block->Columns = widest;
            }
            for (var row = 0; row < chunk.Count; row++)
            {
                if (((row < 64 ? next.Dirty0 : next.Dirty1) >> (row & 63) & 1) == 0) continue;
                var buffer = buffers[row];
                var slots = (global::Tl.Playback*)buffer.GetUnsafeReadOnlyPtr();
                for (var i = 0; i < block->Columns; i++)
                {
                    var cell = PackTables.Empty;
                    if (i < buffer.Length && slots[i].Timeline != 0)
                    {
                        cell = tables->CellOf(slots + i);
                        if (!Pack->Use(slots[i].Timeline - 1, (slots[i].Flags & global::Tl.PlaybackFlags.Reverse) != 0)) block->GatherFrom = DenseTo + 1u;
                    }
                    if (tables->Wide) ((int*)block->Cells)[i * lanes + row] = cell;
                    else ((ushort*)block->Cells)[i * lanes + row] = (ushort)cell;
                }
            }
        }

        void Advance(in ArchetypeChunk chunk, PackBlock* block, BufferAccessor<Playback> buffers)
        {
            KindDense.Free(block->Cells);
            block->Cells = null;
            block->Capacity = block->Columns = 0;
            if (block->Window == null) block->Window = (byte*)KindDense.Zeroed((long)PackTables.Ahead * Pack->Tables->Record(block->Lanes));
            block->Live = true;
            block->From = DenseTo - (DenseTo - (uint)(block - Pack->Blocks)) % PackTables.Ahead;
            Look(in chunk, block, block->Rows0, block->Rows1, buffers);
        }

        [global::Unity.Burst.CompilerServices.SkipLocalsInit]
        void Look(in ArchetypeChunk chunk, PackBlock* block, ulong rows0, ulong rows1, BufferAccessor<Playback> buffers)
        {
            var slots = stackalloc global::Tl.Playback*[128];
            var counts = stackalloc int[128];
            for (var row = 0; row < chunk.Count; row++)
            {
                var buffer = buffers[row];
                slots[row] = (global::Tl.Playback*)buffer.GetUnsafeReadOnlyPtr();
                counts[row] = buffer.Length;
            }
            KindPackKernels.Look(Pack->Tables, Pack->Now, StepDir < 0, slots, counts, rows0, rows1, block->Lanes, (int)(DenseTo - block->From), block->Window);
        }

        void Unpack(in ArchetypeChunk chunk)
        {
            var playbacks = chunk.GetBufferAccessorRO(ref PlaybackHandle);
            for (var row = 0; row < chunk.Count; row++)
                if (DenseSlots.IsDense((global::Tl.Playback*)playbacks[row].GetUnsafeReadOnlyPtr(), playbacks[row].Length))
                    Unpack(chunk.GetBufferAccessor(ref PlaybackHandle)[row], null, row);
        }

        void Unpack(DynamicBuffer<Playback> buffer, byte* horizons, int row)
        {
            var slots = (global::Tl.Playback*)buffer.GetUnsafePtr();
            if (!DenseSlots.IsDense(slots, buffer.Length)) return;
            Loosen(slots, buffer.Length);
            if (horizons != null) horizons[row] = 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void StepExplicit(in global::Tl.KindTables tables, ref KindCursor ctx, ref UnityPulseSink sink,
            DynamicBuffer<Playback> slots, BufferAccessor<PlaybackDue> dues, ushort* clocks, byte* horizons, int row, ulong reverse)
        {
            if (clocks != null)
            {
                if (horizons[row] != 0)
                {
                    horizons[row]--;
                    clocks[row] = (ushort)(clocks[row] + StepDir);
                }
                else if (!TickLazy(in tables, ref ctx, slots, dues[row], ref clocks[row], ref horizons[row], row, reverse, ref sink))
                    ctx.SetPlaying(ref PlayingHandle, row, false);
                return;
            }
            if (horizons != null && horizons[row] != 0)
            {
                horizons[row]--;
                global::Tl.GlideKernel.RunScalar((ulong*)slots.GetUnsafePtr(), slots.Length, reverse);
                return;
            }
            var raw = (global::Tl.Playback*)slots.GetUnsafePtr();
            if (!global::Tl.KindRules.TickEntity(in tables, raw, slots.Length, ref ctx, row, StepDir, ref sink))
                ctx.SetPlaying(ref PlayingHandle, row, false);
            else if (horizons != null)
                horizons[row] = global::Tl.Horizon.OfKindRun(raw, slots.Length, in tables, in Index.Calm, reverse, HorizonLimit);
        }

        void Unclock(in ArchetypeChunk chunk, int count)
        {
            var clocks = (ushort*)chunk.GetComponentDataPtrRO(ref ClockHandle);
            var ticking = false;
            for (var row = 0; row < count && !ticking; row++)
                ticking = clocks[row] != 0;
            if (ticking)
            {
                clocks = (ushort*)chunk.GetNativeArray(ref ClockHandle).GetUnsafePtr();
                var all = chunk.GetBufferAccessor(ref PlaybackHandle);
                for (var row = 0; row < count; row++)
                {
                    if (clocks[row] == 0) continue;
                    TimelineTicks.Decode((global::Tl.Playback*)all[row].GetUnsafePtr(), all[row].Length, clocks[row]);
                    clocks[row] = 0;
                }
            }
        }

        void DueNow(DynamicBuffer<PlaybackDue> dues, int length)
        {
            dues.ResizeUninitialized(length);
            var d = (ushort*)dues.GetUnsafePtr();
            for (var i = 0; i < length; i++) d[i] = (ushort)(Now & TimelineTicks.Mask);
        }

        static void Bound(in global::Tl.KindTables tables, global::Tl.Playback* slots, int count)
        {
            for (var i = 0; i < count; i++)
            {
                var timeline = slots[i].Timeline;
                if (timeline == 0 || timeline > tables.TimelineCount) continue;
                var duration = (int)tables.Timelines[timeline - 1].Duration;
                if (slots[i].Tick >= duration) slots[i].Tick = (ushort)global::Unity.Mathematics.math.max(0, duration - 1);
            }
        }

        [global::Unity.Burst.CompilerServices.SkipLocalsInit]
        bool TickLazy(in global::Tl.KindTables tables, ref KindCursor ctx, DynamicBuffer<Playback> buffer, DynamicBuffer<PlaybackDue> dueBuffer, ref ushort clock, ref byte horizon, int row, ulong reverse, ref UnityPulseSink sink)
        {
            var before = clock;
            var after = (ushort)(clock + StepDir);
            clock = after;
            var n = buffer.Length;
            if (dueBuffer.Length != n) DueNow(dueBuffer, n);
            var d = (ushort*)dueBuffer.GetUnsafePtr();
            var pb = (global::Tl.Playback*)buffer.GetUnsafePtr();
            var now = (ushort)(Now & TimelineTicks.Mask);
            var hits = stackalloc byte[KindSlots.MaxSlots];
            var live = false;
            var near = TimelineTicks.MaxCalm + 1;
            var held = DueScan.Collect(d, n, now, hits, ref near, ref live);
            var rated = false;
            for (var k = 0; k < held; k++)
                rated |= pb[hits[k]].Rate != 0;
            if (rated)
            {
                TimelineTicks.Decode(pb, n, before);
                Bound(in tables, pb, n);
                live = global::Tl.KindRules.TickEntity(in tables, pb, n, ref ctx, row, StepDir, ref sink);
                pb = (global::Tl.Playback*)buffer.GetUnsafePtr();
                for (var i = 0; i < n; i++)
                {
                    d[i] = TimelineTicks.Due(pb + i, in tables, in Index.Calm, reverse, now);
                    TimelineTicks.Encode(pb + i, after);
                }
                horizon = 0;
                return live;
            }
            for (var k = 0; k < held; k++)
            {
                var i = hits[k];
                var s = pb + i;
                TimelineTicks.Decode(s, before);
                Bound(in tables, s, 1);
                live |= global::Tl.KindRules.TickSlot(in tables, ref ctx, row, i, s, StepDir);
                var due = TimelineTicks.Due(s, in tables, in Index.Calm, reverse, now);
                TimelineTicks.Encode(s, after);
                d[i] = due;
                if ((due & TimelineTicks.Inert) != 0) continue;
                live = true;
                var distance = (due - now) & TimelineTicks.Mask;
                if (distance < near) near = distance;
            }
            var limit = HorizonLimit < global::Tl.Horizon.Max ? HorizonLimit : global::Tl.Horizon.Max;
            horizon = (byte)(near - 1 < limit ? near - 1 : limit);
            return live;
        }
    }

    public unsafe struct KindSlots : global::Tl.IPlaybackSlots
    {
        DynamicBuffer<Playback> _buffer;
        global::Tl.Playback* _items;
        int _length;
        readonly KindCursor* _cursor;
        readonly int _row;

        public const int MaxSlots = 256;

        public KindSlots(DynamicBuffer<Playback> buffer, KindCursor* cursor, int row)
        {
            _buffer = buffer;
            _items = (global::Tl.Playback*)buffer.GetUnsafePtr();
            _length = buffer.Length;
            _cursor = cursor;
            _row = row;
        }

        public int Length
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => _length;
        }

        public ref global::Tl.Playback this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => ref _items[index];
        }

        public bool StartsPending => true;

        public bool TryAdd(in global::Tl.Playback playback)
        {
            if (_length >= MaxSlots) return false;
            var copy = playback;
            _buffer.Add(*(Playback*)&copy);
            _items = (global::Tl.Playback*)_buffer.GetUnsafePtr();
            _length++;
            return true;
        }

        public bool Admit(ushort timeline)
        {
            _cursor->EnsureReach();
            if (_cursor->Tables->Reaches(timeline, _cursor->Reach)) return true;
            System.Threading.Interlocked.Increment(ref _cursor->Counters[KindCounter.DroppedStarts]);
            return false;
        }

        public void Close(int index)
        {
            _cursor->MarkClosed(_row);
            global::Tl.KindRules.Close(in *_cursor->Tables, ref *_cursor, _row, ref _items[index], index, _cursor->StepDir);
        }

        public uint InstanceKeyOf(int slot) => _cursor->Side(_row).Read(slot).InstanceKey;
        public void SetInstanceKey(int slot, uint key)
        {
            if (key != 0 || HasSide(slot)) _cursor->Side(_row).SetKey(slot, key);
        }
        public global::Tl.MotionHistory HistoryOf(int slot) => _cursor->HistoryOf(_row, slot);
        public void SetHistory(int slot, in global::Tl.MotionHistory history)
        {
            if (HasSide(slot) || !history.Empty) _cursor->SetHistory(_row, slot, history);
        }

        bool HasSide(int slot) => (_items[slot].Flags & global::Tl.PlaybackFlags.HasSideState) != 0;
        public void Purge(int index) => _cursor->Purge(_row, (byte)index);
    }

    public unsafe struct KindCursor : global::Tl.IKindRows
    {
        public KindIndex* Index;
        public global::Tl.KindTables* Tables;
        public ArchetypeChunk Chunk;
        public KindHandleSet* Handles;
        internal v128* EnableMasks;
        internal ulong DisabledKinds;
        public UnsafeUntypedBufferAccessor* Buffers;
        public int* Counters;
        public int StepDir;
        public ulong Reach;
        public bool HasReach;
        public ulong Taken;
        public EnabledMask* Masks;
        public ulong Masked;
        public ulong SlowMarked;
        public ulong Closed0;
        public ulong Closed1;
        public bool SampledMarked;
        public ComponentTypeHandle<TimelinePlaying>* PlayingHandlePtr;
        public EnabledMask Playing;
        public bool HasPlaying;
        public BufferAccessor<Playback> Playbacks;
        public BufferAccessor<PlaybackSideState> Sides;
        public BufferAccessor<PlaybackCrossing> Crossings;
        public BufferAccessor<DeferredKindPulse> Deferred;
        public BufferAccessor<KindEntryProvenance> Provenance;
        internal bool KeepPendingPulses;

        internal PlaybackSideRows Side(int row) => new PlaybackSideRows { Buffer = Sides.Length == 0 ? default : Sides[row] };

        public uint Generation;
        void global::Tl.IKindRows.SetHistory(int row, int slot, in global::Tl.MotionHistory history) => SetHistory(row, slot, history);

        public global::Tl.MotionHistory HistoryOf(int row, int slot)
        {
            var history = Side(row).HistoryOf(slot, Generation, in Chunk, EntityHandle, row);
            var id = history.Predecessor;
            if (id == 0) return history;
            EnsureReach();
            return id <= Index->TimelineCount && Tables->Reaches(id, Reach) ? history : default;
        }
        public void SetHistory(int row, int slot, global::Tl.MotionHistory history)
        {
            var cells = (global::Tl.Playback*)Playbacks[row].GetUnsafePtr();
            Side(row).SetOwnedHistory(slot, ref cells[slot], history, Generation, in Chunk, EntityHandle, row);
        }
        public void ClearSlot(int row, int slot) => Side(row).Clear(slot);

        public KindWorkerCache* Cache;
        public bool HadSampled;

        public void Bind(in ArchetypeChunk chunk)
        {
            Chunk = chunk;
            Reach = 0;
            HasReach = false;
            Taken = 0;
            Masked = 0;
            DisabledKinds = 0;
            SlowMarked = 0;
            Closed0 = 0;
            Closed1 = 0;
            SampledMarked = false;
            HasPlaying = false;
            Copies = null;
            CopiesRO = null;
            Cache = null;
            HadSampled = true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void MarkClosed(int row)
        {
            if (row < 64) Closed0 |= 1ul << row;
            else Closed1 |= 1ul << (row - 64);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsClosed(int row) => (((row < 64 ? Closed0 : Closed1) >> (row & 63)) & 1) != 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void EnsureReach()
        {
            if (HasReach) return;
            HasReach = true;
            ulong r = 0;
            for (var k = 0; k < Index->KindCount; k++)
                if (KindHandleSet.IsMapped(Handles, k) && Chunk.Has(ref *KindHandleSet.Entry(Handles, k)) && Chunk.Has(ref *KindHandleSet.Active(Handles, k)))
                    r |= 1ul << k;
            Reach = r;
            if (Cache != null)
            {
                Cache->Reach = r;
                Cache->Flags |= 32;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void SetActive(int row, int kind, bool value)
        {
            if (Masks == null)
            {
                Chunk.SetComponentEnabled(ref *KindHandleSet.Active(Handles, kind), row, value);
                return;
            }
            if ((Masked & (1ul << kind)) == 0)
            {
                Masks[kind] = Chunk.GetEnabledMask(ref *KindHandleSet.Active(Handles, kind));
                Masked |= 1ul << kind;
            }
            Masks[kind][row] = value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetPlaying(ref ComponentTypeHandle<TimelinePlaying> handle, int row, bool value)
        {
            if (!HasPlaying)
            {
                Playing = Chunk.GetEnabledMask(ref handle);
                HasPlaying = true;
            }
            Playing[row] = value;
        }

        internal UnsafeUntypedBufferAccessor* Buffer(int kind)
        {
            if ((Taken & (1ul << kind)) == 0)
            {
                Buffers[kind] = Chunk.GetUntypedBufferAccessor(ref *KindHandleSet.Entry(Handles, kind));
                Taken |= 1ul << kind;
            }
            return Buffers + kind;
        }

        internal void ReadEnablement(ref KindEnableHandles handles, ulong kinds)
        {
            if (kinds == 0) return;
            var count = Chunk.Count;
            var all0 = count >= 64 ? ulong.MaxValue : (1ul << count) - 1;
            var all1 = count <= 64 ? 0ul : count == 128 ? ulong.MaxValue : (1ul << (count - 64)) - 1;
            for (; kinds != 0; kinds &= kinds - 1)
            {
                var kind = (int)global::Unity.Mathematics.math.tzcnt(kinds);
                ref var handle = ref KindEnableHandles.At(ref handles, kind);
                if (!Chunk.Has(ref handle))
                {
                    Reach &= ~(1ul << kind);
                    continue;
                }
                var enabled = Chunk.GetEnableableBits(ref handle);
                if ((enabled.ULong0 & all0) == all0 && (enabled.ULong1 & all1) == all1) continue;
                EnableMasks[kind] = enabled;
                DisabledKinds |= 1ul << kind;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool IsEnabled(int row, int kind)
        {
            if ((DisabledKinds >> kind & 1) == 0) return true;
            var bits = EnableMasks[kind];
            return ((row < 64 ? bits.ULong0 : bits.ULong1) >> (row & 63) & 1) != 0;
        }

        internal bool HasEntries(int row, ulong kinds)
        {
            for (kinds &= Reach; kinds != 0; kinds &= kinds - 1)
                if (Buffer((int)global::Unity.Mathematics.math.tzcnt(kinds))->GetBufferLength(row) != 0)
                    return true;
            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public global::Tl.KindEntry* Append(int row, global::Tl.LibraryFeeder* feeder, global::Tl.KindProvenance provenance)
        {
            EnsureReach();
            if ((Reach & (1ul << feeder->Kind)) == 0 || !IsEnabled(row, feeder->Kind)) return null;
            var entry = AppendEntry(row, feeder->Kind);
            if (entry == null) return null;
            var route = Index->Routes[feeder - Index->Sec.Feeders];
            entry->Feeder = (byte)route;
            entry->Owner = (byte)(route >> 8);
            KindEntrySides.SetFiring(entry, Index->FiringOffset(feeder->Kind), provenance);
            return entry;
        }

        public global::Tl.KindEntry* AppendEntry(int row, int kind)
        {
            EnsureReach();
            if ((Reach & (1ul << kind)) == 0) return null;
            var stride = Index->EntryStride[kind];
            var buffer = Buffer(kind);
            var length = buffer->GetBufferLength(row);
            buffer->ResizeUninitialized(row, length + 1);
            var entry = (byte*)buffer->GetUnsafePtr(row) + (long)length * stride;
            UnsafeUtility.MemClear(entry, stride);
            if (length == 0) SetActive(row, kind, true);
            MarkSlow(kind);
            return (global::Tl.KindEntry*)entry;
        }

        internal void MarkSlow(int kind)
        {
            if ((SlowMarked & (1ul << kind)) == 0 && Index->SlowCount != null)
            {
                System.Threading.Interlocked.Increment(ref Index->SlowCount[kind]);
                SlowMarked |= 1ul << kind;
            }
        }

        public void Purge(int row, byte slot)
        {
            if (!KeepPendingPulses && Deferred.Length != 0)
            {
                var pending = Deferred[row];
                var kept = 0;
                for (var i = 0; i < pending.Length; i++)
                    if (pending[i].Slot != slot) pending[kept++] = pending[i];
                pending.ResizeUninitialized(kept);
            }
            if (Crossings.Length != 0)
            {
                var crossings = Crossings[row];
                ushort kept = 0;
                for (var i = 0; i < crossings.Length; i++)
                    if (crossings[i].Value.Slot != slot) crossings[kept++] = crossings[i];
                if (kept != crossings.Length) Sampled(row, kept);
            }
            EnsureReach();
            for (var kind = 0; kind < Index->KindCount; kind++)
            {
                if ((Reach & (1ul << kind)) == 0) continue;
                var stride = Index->EntryStride[kind];
                var buffer = Buffer(kind);
                var length = buffer->GetBufferLength(row);
                if (length == 0) continue;
                var data = (byte*)buffer->GetUnsafePtr(row);
                var sides = SidesOf(row, kind);
                var kept = 0;
                for (var i = 0; i < length; i++)
                {
                    var e = (global::Tl.KindEntry*)(data + (long)i * stride);
                    if (e->Slot == slot && e->Timeline != 0 && !(KeepPendingPulses && IsPendingPulse(e->Flags)))
                    {
                        sides.Drop(i, e->Flags);
                        continue;
                    }
                    if (kept != i)
                    {
                        sides.Move(i, kept, e->Flags);
                        UnsafeUtility.MemCpy(data + (long)kept * stride, e, stride);
                    }
                    kept++;
                }
                if (kept == length) continue;
                buffer->ResizeUninitialized(row, kept);
                if (kept == 0) SetActive(row, kind, false);
            }
        }

        static bool IsPendingPulse(global::Tl.KindEntryFlags flags)
            => (flags & (global::Tl.KindEntryFlags.Pulse | global::Tl.KindEntryFlags.Span)) == global::Tl.KindEntryFlags.Pulse &&
                (flags & (global::Tl.KindEntryFlags.Ready | KindEntrySides.CapturedFrame)) != 0;

        internal void FlushDeferred(int row)
        {
            var pending = Deferred[row];
            for (var h = pending.Length - 1; h >= 0; h--)
            {
                var hit = pending[h];
                if ((uint)hit.Provenance.Batch != Generation || hit.Timeline == 0 ||
                    hit.Kind >= Index->KindCount || Index->PulseValuesTable == null) continue;
                EnsureReach();
                if ((Reach & (1ul << hit.Kind)) == 0 || !IsEnabled(row, hit.Kind)) continue;
                var carried = hit.Cell < 0;
                var values = (carried ? Index->CarriedPulseValues : Index->NativePulseValues) + hit.Kind;
                var cell = carried ? ~hit.Cell : hit.Cell;
                if (values->Start == null || (uint)cell >= (uint)values->Cells) continue;
                hit.Provenance.Batch = 1;
                var first = values->Start[cell];
                var count = values->Start[cell + 1] - first;
                if (count == 0) continue;
                var buffer = Buffer(hit.Kind);
                var stride = Index->EntryStride[hit.Kind];
                var old = buffer->GetBufferLength(row);
                buffer->ResizeUninitialized(row, old + count);
                var target = (byte*)buffer->GetUnsafePtr(row);
                var sides = SidesOf(row, hit.Kind);
                sides.Insert(0, count);
                UnsafeUtility.MemMove(target + (long)count * stride, target, (long)old * stride);
                for (var i = 0; i < count; i++)
                {
                    var dst = target + (long)i * stride;
                    UnsafeUtility.MemClear(dst, stride);
                    *(global::Tl.KindEntry*)dst = new global::Tl.KindEntry { Timeline = hit.Timeline, Slot = hit.Slot,
                        Flags = global::Tl.KindEntryFlags.Pulse | global::Tl.KindEntryFlags.Ready };
                    sides.Set(i, (global::Tl.KindEntry*)dst, Index->FiringOffset(hit.Kind), hit.Provenance);
                    UnsafeUtility.MemCpy(dst + Index->ValueOffset(hit.Kind), values->Data + (long)(first + i) * values->Stride, values->Stride);
                }
                if (old == 0) SetActive(row, hit.Kind, true);
                MarkSlow(hit.Kind);
            }
            pending.Clear();
        }

        internal void Reset(int row)
        {
            Deferred[row].Clear();
            if (Provenance.Length != 0) Provenance[row].Clear();
            Sampled(row, 0);
            var crossings = Crossings[row];
            crossings.Clear();
            crossings.TrimExcess();
            EnsureReach();
            for (var kinds = Reach; kinds != 0; kinds &= kinds - 1)
            {
                var kind = (int)global::Unity.Mathematics.math.tzcnt(kinds);
                Buffer(kind)->ResizeUninitialized(row, 0);
                SetActive(row, kind, false);
            }
        }

        internal void Defer()
        {
            EnsureReach();
            for (var kinds = Reach; kinds != 0; kinds &= kinds - 1)
            {
                var kind = (int)global::Unity.Mathematics.math.tzcnt(kinds);
                var active = Chunk.GetEnableableBits(ref *KindHandleSet.Active(Handles, kind));
                if ((active.ULong0 | active.ULong1) == 0) continue;
                var bit = 1ul << kind;
                if ((Tables->FastPulseMask & bit) != 0)
                {
                    Tables->FastPulseMask &= ~bit;
                    MarkSlow(kind);
                }
                var buffer = Buffer(kind);
                var stride = Index->EntryStride[kind];
                var firingAt = Index->FiringOffset(kind);
                for (var word = 0; word < 2; word++)
                    for (var bits = word == 0 ? active.ULong0 : active.ULong1; bits != 0; bits &= bits - 1)
                    {
                        var row = (word << 6) + (int)global::Unity.Mathematics.math.tzcnt(bits);
                        if (row >= Chunk.Count) break;
                        SidesOf(row, kind).Defer((byte*)buffer->GetUnsafePtr(row), buffer->GetBufferLength(row), stride, firingAt);
                    }
            }
        }

        internal KindEntrySides SidesOf(int row, int kind) => new KindEntrySides(Provenance.Length == 0 ? default : Provenance[row], kind);

        public global::Tl.KindCrossing* ReserveCrossings(int row, ushort length)
        {
            var buffer = Crossings[row];
            buffer.ResizeUninitialized(length);
            return (global::Tl.KindCrossing*)buffer.GetUnsafePtr();
        }

        public TimelinePlaying* Copies;
        public TimelinePlaying* CopiesRO;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Sampled(int row, ushort samples)
        {
            if (Crossings.Length != 0) Crossings[row].ResizeUninitialized(samples);
            if (PlayingHandlePtr == null || samples == 0 && !HadSampled) return;
            if (samples != 0 && !SampledMarked && Index->SampledCount != null)
            {
                System.Threading.Interlocked.Increment(ref *Index->SampledCount);
                SampledMarked = true;
            }
            if (Copies == null)
            {
                if (samples == 0)
                {
                    if (CopiesRO == null) CopiesRO = (TimelinePlaying*)Chunk.GetRequiredComponentDataPtrRO(ref *PlayingHandlePtr);
                    if (CopiesRO[row].Copies == 0) return;
                }
                Copies = (TimelinePlaying*)Chunk.GetRequiredComponentDataPtrRW(ref *PlayingHandlePtr);
            }
            if (Copies[row].Copies != samples) Copies[row].Copies = samples;
        }

        internal EntityTypeHandle EntityHandle;
    }

    internal unsafe struct UnityPulseSink : global::Tl.IKindPulseSink
    {
        public KindCursor* Cursor;
        public EntityTypeHandle EntityHandle;
        public Entity* Entities;
        public int ThreadIndex;
        public bool IsActive;

        public bool Active => IsActive;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Push(in global::Tl.KindTables t, int kind, int row, int cell, int slot, global::Tl.KindProvenance provenance)
        {
            Cursor->EnsureReach();
            if ((Cursor->Reach & (1ul << kind)) == 0 || !Cursor->IsEnabled(row, kind)) return false;
            if (Entities == null) Entities = (Entity*)Cursor->Chunk.GetNativeArray(EntityHandle).GetUnsafeReadOnlyPtr();
            var timeline = ((global::Tl.Playback*)Cursor->Playbacks[row].GetUnsafeReadOnlyPtr())[slot].Timeline;
            return Cursor->Index->PushPulse(kind, ThreadIndex, in Cursor->Chunk, Entities[row], row, cell, timeline, (byte)slot, provenance);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Rewind(in global::Tl.KindTables t, int kind, int row)
        {
            if (Entities == null) return;
            Cursor->Index->RewindPulse(kind, ThreadIndex, Entities[row]);
        }
    }
}
