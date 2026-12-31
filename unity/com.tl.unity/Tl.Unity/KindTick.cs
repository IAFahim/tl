#if TL_ENTITIES || TL_STANDIN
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
    unsafe struct KindPulseClearFewJob : IJob
    {
        internal KindPulseClear Clear;
        [NativeDisableContainerSafetyRestriction] internal KindHandlesOf8 Handles;

        public void Execute() => Clear.Execute((KindHandleSet*)UnsafeUtility.AddressOf(ref Handles));
    }

    [BurstCompile(FloatMode = FloatMode.Strict, FloatPrecision = FloatPrecision.Standard)]
    unsafe struct KindPulseClearJob : IJob
    {
        internal KindPulseClear Clear;
        [NativeDisableContainerSafetyRestriction] internal KindHandleSet Handles;

        public void Execute() => Clear.Execute((KindHandleSet*)UnsafeUtility.AddressOf(ref Handles));
    }

    public unsafe struct KindPulseClear
    {
        [NativeDisableUnsafePtrRestriction] public KindIndex Index;
        public bool AllowFastPulses;
        [ReadOnly] public BufferLookup<TimelineRequest> Requests;
        public BufferLookup<DeferredKindPulse> Deferred;
        public BufferLookup<KindEntryProvenance> Provenance;
        public int OrderVersion;
        public uint Generation;
        [ReadOnly] public EntityStorageInfoLookup Storage;
        [NativeDisableUnsafePtrRestriction] internal PackWorld* Pack;
        internal int Step;
        internal long Clock;
        internal uint Sequence;
        internal bool Moved, Trim, Stays, Handovers;

        internal void Execute(KindHandleSet* handles)
        {
            if (Pack != null) Pack->Begin(in Index, Handovers, Step, Stays, Clock, Sequence, Moved);
            if (Index.WorkerCache != null)
                for (var t = 0; t < Index.ThreadCount; t++)
                    Index.WorkerCache[t].Flags = 0;
            if (Index.TickOrderVersion != null) *Index.TickOrderVersion = OrderVersion;
            if (Index.Work != null) (Index.Work->Playbacks, Index.Work->Handovers) = (0, Handovers);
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
                Index.PulsesDone[k] = 0;
                var baseLane = Index.PulseLanes + k * Index.ThreadCount;
                var anyPending = false;
                for (var t = 0; t < Index.ThreadCount; t++)
                    if (baseLane[t].Count > 0) { anyPending = true; break; }
                if (anyPending)
                {
                    FlushKind(k, baseLane, handles);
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

        void FlushKind(int kind, KindPulseLane* baseLane, KindHandleSet* handleSet)
        {
            var mapped = KindHandleSet.IsMapped(handleSet, kind);
            var pv = Index.DispatchPulseValues + kind;
            var canWrite = mapped && pv->Data != null;
            if (canWrite)
            {
                var entryHandle = KindHandleSet.Entry(handleSet, kind);
                var activeHandle = KindHandleSet.Active(handleSet, kind);
                ref var enabled = ref *KindHandleSet.Enabled(handleSet, kind);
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
                        provenance.Batch = global::Tl.KindBatch.First;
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
    unsafe struct KindTickFewJob : IJobChunk
    {
        internal KindTick Tick;
        [NativeDisableContainerSafetyRestriction] internal KindHandlesOf8 Handles;

        public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            => Tick.Execute(in chunk, (KindHandleSet*)UnsafeUtility.AddressOf(ref Handles));
    }

    [BurstCompile(FloatMode = FloatMode.Strict, FloatPrecision = FloatPrecision.Standard)]
    unsafe struct KindTickJob : IJobChunk
    {
        internal KindTick Tick;
        [NativeDisableContainerSafetyRestriction] internal KindHandleSet Handles;

        public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            => Tick.Execute(in chunk, (KindHandleSet*)UnsafeUtility.AddressOf(ref Handles));
    }

    public unsafe partial struct KindTick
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
        [NativeDisableUnsafePtrRestriction] KindHandleSet* _handles;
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
        internal bool Handovers, Turning, Few;

        readonly long ClockTo => Turning ? DenseFrom : DenseFrom + StepDir;

        internal void Execute(in ArchetypeChunk chunk, KindHandleSet* handles)
        {
            _handles = handles;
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
            tables.FastPulseMask = Index.LatePulses;
            tables.Handovers = Handovers;
            var paramChunk = Params.Header != null && Index.ChainedKinds != 0 && chunk.Has(ref ParamRowHandle);
            var playbacks = chunk.GetBufferAccessor(ref PlaybackHandle);
            if (Few) System.Threading.Interlocked.Add(ref Index.Work->Playbacks, Live(playbacks, count));
            var hasDenseChunk = Space != null && clocks == null && chunk.HasChunkComponent(ref DenseChunkHandle);
            var enableMasks = stackalloc v128[Index.KindCount];
            var ctx = new KindCursor
            {
                Index = (KindIndex*)UnsafeUtility.AddressOf(ref Index),
                Tables = &tables,
                Handles = handles,
                EnableMasks = enableMasks,
                Buffers = buffers,
                Masks = masks,
                Counters = Counters,
                FastPulses = Index.TickFastPulses != null ? *Index.TickFastPulses : 0ul,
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
            if (paramChunk) tables.FastPulseMask = ctx.FastPulses = 0;
            ctx.HadSampled = HadSampled(in chunk);
            if (ctx.HadSampled) ctx.CopiesRO = (TimelinePlaying*)chunk.GetRequiredComponentDataPtrRO(ref PlayingHandle);
            for (var row = 0; ctx.CopiesRO != null && row < count; row++)
                if (ctx.CopiesRO[row].Copies != 0 && ((row < 64 ? playing.ULong0 : playing.ULong1) >> (row & 63) & 1) == 0) ctx.Sampled(row, 0);
            var info = hasDenseChunk ? chunk.GetChunkComponentData(ref DenseChunkHandle) : default;
            var seat = Pack != null ? Pack->Find(in chunk, in info) : -1;
            var known = seat >= 0 && !playbackChanged && Pack->Seats[seat].Holds(in chunk);
            if (playing.ULong0 == 0 && (count <= 64 || playing.ULong1 == 0) && (seat < 0 || (Pack->Blocks.Packed[2 * seat] | Pack->Blocks.Packed[2 * seat + 1]) == 0))
            {
                var lost = seat < 0 && info.Pool != 0;
                if (lost || joined) Unpack(in chunk);
                if (lost) chunk.GetChunkComponentDataRW(ref DenseChunkHandle) = default;
                if (!requested) return;
            }
            ctx.ReadEnablement(ctx.Reach & PulseKinds);
            if (requested)
            {
                var writable = !Sweep;
                var requests = writable ? chunk.GetBufferAccessorRW(ref RequestHandle) : chunk.GetBufferAccessorRO(ref RequestHandle);
                for (var row = 0; row < count; row++)
                {
                    var queue = requests[row];
                    if (queue.Length == 0 && ((Now & 63) != 0 || queue.Capacity == 0)) continue;
                    if (!writable)
                    {
                        requests = chunk.GetBufferAccessorRW(ref RequestHandle);
                        writable = true;
                        queue = requests[row];
                    }
                    if (queue.Length == 0)
                    {
                        queue.TrimExcess();
                        continue;
                    }
                    if (horizons != null) horizons[row] = 0;
                    if (clocks != null) TimelineTicks.Decode((global::Tl.Playback*)playbacks[row].GetUnsafePtr(), playbacks[row].Length, clocks[row]);
                    else if (Space != null && DenseSlots.IsDense((global::Tl.Playback*)playbacks[row].GetUnsafePtr(), playbacks[row].Length))
                    {
                        if (known) Leave(ref ctx, seat, row);
                        Loosen((global::Tl.Playback*)playbacks[row].GetUnsafePtr(), playbacks[row].Length);
                    }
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
            if (hasPlaying || seat >= 0)
            {
                var reverse = global::Tl.SlotWord.WorldReverse(StepDir > 0);
                var copiesRo = ctx.CopiesRO;
                var anyClosed = (ctx.Closed0 | ctx.Closed1) != 0;
                var sink = new UnityPulseSink { Cursor = (KindCursor*)UnsafeUtility.AddressOf(ref ctx), EntityHandle = EntityHandle, Entities = null, ThreadIndex = ThreadIndex, IsActive = true };
                var settleParamRows = paramChunk && Space != null && clocks == null;
                if (settleParamRows && seat >= 0) Pack->Forget(seat);
                if (Space != null && clocks == null && !paramChunk)
                {
                    TickPacked(in chunk, in tables, ref ctx, ref sink, playing, anyClosed, horizons, reverse, seat, known, hasDenseChunk);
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

    public unsafe partial struct KindTick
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

        static int Live(BufferAccessor<Playback> playbacks, int count)
        {
            var live = 0;
            for (var row = 0; row < count && live <= KindStep.SmallStep; row++)
            {
                var slots = (global::Tl.Playback*)playbacks[row].GetUnsafeReadOnlyPtr();
                for (var slot = playbacks[row].Length - 1; slot >= 0; slot--)
                    if (slots[slot].Timeline != 0) live++;
            }
            return live;
        }

        bool Calm(in ArchetypeChunk chunk)
        {
            if (Turning || Pack->Blocks.Turned == Pack->Blocks.Step || !chunk.HasChunkComponent(ref DenseChunkHandle)) return false;
            var at = Pack->Find(in chunk, chunk.GetChunkComponentData(ref DenseChunkHandle));
            if (at < 0) return false;
            var seat = Pack->Seats + at;
            var word = 2 * at;
            ulong rows0 = Pack->Blocks.Packed[word], rows1 = Pack->Blocks.Packed[word + 1];
            if ((rows0 | rows1) == 0 || (seat->Exact0 | seat->Exact1 | seat->Close0 | seat->Close1) != 0) return false;
            if (Index.TickFastPulses == null) return false;
            var slow = seat->Reach & Dense->Pulses & ~*Index.TickFastPulses;
            if (slow != 0 && StepDir < 0) return false;
            if (!seat->Holds(in chunk) || seat->PlaybackVersion != chunk.GetChangeVersion(ref PlaybackHandle)) return false;
            if (chunk.Has(ref RequestHandle) && (Sweep || chunk.DidChange(ref RequestHandle, LastSystemVersion))) return false;
            var count = chunk.Count;
            var playing = chunk.GetEnableableBits(ref PlayingHandle);
            var all0 = count >= 64 ? ~0ul : (1ul << count) - 1;
            var all1 = count <= 64 ? 0ul : count == 128 ? ~0ul : (1ul << (count - 64)) - 1;
            if ((playing.ULong0 & all0) != rows0 || (playing.ULong1 & all1) != rows1) return false;
            var rests = Pack->Blocks.Step < seat->Rest;
            if (!rests && (Due(word, rows0) || Due(word + 1, rows1))) return false;
            if (Params.Header != null && Index.ChainedKinds != 0 && chunk.Has(ref ParamRowHandle)) return false;
            if (((all0 ^ rows0) | (all1 ^ rows1)) != 0 && HadSampled(in chunk))
            {
                var copies = (TimelinePlaying*)chunk.GetRequiredComponentDataPtrRO(ref PlayingHandle);
                for (var row = 0; row < count; row++)
                    if (copies[row].Copies != 0) return false;
            }
            for (var kinds = seat->Reach & ~Dense->SpanKinds; kinds != 0; kinds &= kinds - 1)
            {
                var active = chunk.GetEnableableBits(ref *KindHandleSet.Active(_handles, global::Unity.Mathematics.math.tzcnt(kinds)));
                if (((active.ULong0 & all0) | (active.ULong1 & all1)) != 0) return false;
            }
            for (var kinds = seat->Reach & PulseKinds & Dense->SpanKinds; kinds != 0; kinds &= kinds - 1)
            {
                var kind = global::Unity.Mathematics.math.tzcnt(kinds);
                if (Index.HeldBufferKinds[kind] == 0) continue;
                var active = chunk.GetEnableableBits(ref *KindHandleSet.Active(_handles, kind));
                if (((active.ULong0 & all0) | (active.ULong1 & all1)) == 0) continue;
                var entries = chunk.GetUntypedBufferAccessor(ref *KindHandleSet.Entry(_handles, kind));
                for (var row = 0; row < count; row++)
                    if (entries.GetBufferLength(row) != 0) return false;
            }
            for (var kinds = seat->Reach & Dense->Pulses; kinds != 0; kinds &= kinds - 1)
            {
                var enabled = chunk.GetEnableableBits(ref *KindHandleSet.Enabled(_handles, global::Unity.Mathematics.math.tzcnt(kinds)));
                if (((rows0 & ~enabled.ULong0) | (rows1 & ~enabled.ULong1)) != 0) return false;
            }
            if (Pack->Sweep) seat->Seen = DenseTo;
            if (!rests)
            {
                var slots = chunk.GetBufferAccessorRO(ref PlaybackHandle);
                Pack->Refill(at, new ChunkHost { Playbacks = &slots, First = at << 7 }, (ushort)ClockTo);
            }
            return slow == 0 || !Fires(at, new v128(rows0, rows1), slow);
        }

        [global::Unity.Burst.CompilerServices.SkipLocalsInit]
        bool Fires(int seat, v128 rows, ulong kinds)
        {
            var room = stackalloc byte[2 * Pack->Pack.Record + 64];
            var fires = Pack->Fires(seat, rows, kinds, (byte*)((ulong)(room + 63) & ~63ul));
            return (fires.ULong0 | fires.ULong1) != 0;
        }

        bool Due(int word, ulong rows)
        {
            var block = Pack->Blocks.Chunks + word;
            return (block->Finite & rows) != 0 && (global::Tl.PackKernels.Equal(block->Due, (ushort)ClockTo) & block->Finite & rows) != 0;
        }

        bool HadSampled(in ArchetypeChunk chunk) => Index.PrevSampledCount == null || *Index.PrevSampledCount != 0 || chunk.DidOrderChange(LastSystemVersion);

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

        [global::Unity.Burst.CompilerServices.SkipLocalsInit]
        void TickPacked(in ArchetypeChunk chunk, in global::Tl.KindTables tables, ref KindCursor ctx, ref UnityPulseSink sink, v128 playing, bool anyClosed, byte* horizons, ulong reverse, int seat, bool known, bool hasDenseChunk)
        {
            var count = chunk.Count;
            var playbacks = ctx.Playbacks;
            var ready = Pack != null && hasDenseChunk;
            if (!known)
            {
                for (var row = 0; row < count; row++) Unpack(playbacks[row], horizons, row);
                if (seat >= 0) Pack->Forget(seat);
            }
            var plays = new v128(playing.ULong0 & (count >= 64 ? ~0ul : (1ul << count) - 1), count <= 64 ? 0ul : playing.ULong1 & (count == 128 ? ~0ul : (1ul << (count - 64)) - 1));
            v128 pending = default, held = default, tries = default, done = default;
            ulong holds = 0, pulses = 0;
            if (ready)
            {
                ctx.EnsureReach();
                pulses = Dense->Pulses;
                holds = pulses & ctx.Reach & ~ctx.FastPulses;
                if (holds != 0) held = new v128(~0ul, ~0ul);
                for (var kinds = pulses & ctx.DisabledKinds; kinds != 0; kinds &= kinds - 1)
                {
                    var enabled = ctx.EnableMasks[global::Unity.Mathematics.math.tzcnt(kinds)];
                    holds |= kinds & (0ul - kinds);
                    held = new v128(held.ULong0 | ~enabled.ULong0, held.ULong1 | ~enabled.ULong1);
                }
                for (var kinds = ctx.Reach & ~Dense->SpanKinds; kinds != 0; kinds &= kinds - 1)
                {
                    var active = chunk.GetEnableableBits(ref *KindHandleSet.Active(ctx.Handles, global::Unity.Mathematics.math.tzcnt(kinds)));
                    pending = new v128(pending.ULong0 | active.ULong0, pending.ULong1 | active.ULong1);
                }
            }
            for (var word = 0; word < 2; word++)
            {
                var rows = word == 0 ? plays.ULong0 : plays.ULong1;
                var packed = seat >= 0 ? Pack->Blocks.Packed[2 * seat + word] : 0ul;
                for (var bits = packed & ~rows; bits != 0; bits &= bits - 1)
                {
                    var row = (word << 6) + global::Unity.Mathematics.math.tzcnt(bits);
                    Leave(ref ctx, seat, row);
                    Unpack(playbacks[row], horizons, row);
                }
                var fits = 0ul;
                for (var bits = rows & ~packed; bits != 0; bits &= bits - 1)
                {
                    var row = (word << 6) + global::Unity.Mathematics.math.tzcnt(bits);
                    if (ctx.CopiesRO != null && ctx.CopiesRO[row].Copies != 0) ctx.Sampled(row, 0);
                    if (ready && Fits((global::Tl.Playback*)playbacks[row].GetUnsafeReadOnlyPtr(), playbacks[row].Length)) fits |= bits & (0ul - bits);
                }
                tries = word == 0 ? new v128(fits, 0ul) : new v128(tries.ULong0, fits);
            }
            if (ready && seat < 0 && (tries.ULong0 | tries.ULong1) != 0) seat = Pack->Take(in chunk, out chunk.GetChunkComponentDataRW(ref DenseChunkHandle));
            if (seat >= 0)
            {
                if (!known) Pack->Fit(seat, count);
                ref var blocks = ref Pack->Blocks;
                var at = 2 * seat;
                for (var word = 0; word < 2; word++)
                {
                    blocks.Playing[at + word] = word == 0 ? plays.ULong0 : plays.ULong1;
                    blocks.Tries[at + word] = word == 0 ? tries.ULong0 : tries.ULong1;
                    blocks.Stirred[at + word] = 0;
                }
                blocks.Repack(Host(ref ctx, seat), StepDir, at, at + 2);
                var marked = holds != 0 && !anyClosed && StepDir > 0;
                ulong later0 = marked ? held.ULong0 : 0ul, later1 = marked ? held.ULong1 : 0ul;
                done = new v128(Finish(in tables, ref ctx, ref sink, seat, 0, held.ULong0, ref later0, pending.ULong0, holds, pulses, anyClosed, horizons), Finish(in tables, ref ctx, ref sink, seat, 1, held.ULong1, ref later1, pending.ULong1, holds, pulses, anyClosed, horizons));
                var kept = Pack->Seats + seat;
                kept->Known = true;
                kept->Seen = DenseTo;
                kept->Reach = ctx.Reach;
                kept->OrderVersion = chunk.GetOrderVersion();
                kept->PlaybackVersion = chunk.GetChangeVersion(ref PlaybackHandle);
                Pack->Refill(seat, Host(ref ctx, seat), (ushort)ClockTo);
                if ((later0 | later1) != 0) Fire(in tables, ref ctx, ref sink, seat, new v128(later0, later1), holds, pulses);
            }
            for (var word = 0; word < 2; word++)
                for (var bits = word == 0 ? plays.ULong0 & ~done.ULong0 : plays.ULong1 & ~done.ULong1; bits != 0; bits &= bits - 1)
                {
                    var row = (word << 6) + global::Unity.Mathematics.math.tzcnt(bits);
                    sink.IsActive = !anyClosed || !ctx.IsClosed(row);
                    StepExplicit(in tables, ref ctx, ref sink, playbacks[row], default, null, horizons, row, reverse);
                }
        }

        [global::Unity.Burst.CompilerServices.SkipLocalsInit]
        ulong Finish(in global::Tl.KindTables tables, ref KindCursor ctx, ref UnityPulseSink sink, int seat, int word, ulong held, ref ulong later, ulong waits, ulong holds, ulong pulses, bool anyClosed, byte* horizons)
        {
            ref var blocks = ref Pack->Blocks;
            var host = Host(ref ctx, seat);
            var at = 2 * seat + word;
            ulong packed = blocks.Packed[at], stirred = blocks.Stirred[at], tells = blocks.Tells[at], ended = 0, exact = 0, closing = 0;
            blocks.Tells[at] = 0;
            var before = word == 0 ? Pack->Seats[seat].Exact0 : Pack->Seats[seat].Exact1;
            if (blocks.Turned == blocks.Step) stirred |= packed;
            var copy = stackalloc global::Tl.Playback[KindDense.MaxSlots];
            var visits = stirred | packed & (tells | held & ~later | waits | before);
            later &= packed & ~visits;
            for (var bits = visits; bits != 0; bits &= bits - 1)
            {
                var bit = bits & (0ul - bits);
                var row = (word << 6) + global::Unity.Mathematics.math.tzcnt(bits);
                var slots = host.SlotsOf(host.First + row, out var n);
                bool fits = true, cold = anyClosed && ctx.IsClosed(row);
                for (var i = 0; i < n; i++)
                {
                    if (slots[i].Rate == 0) slots[i].Phase = 0;
                    fits &= Stays(slots + i);
                    if ((slots[i].Flags & global::Tl.PlaybackFlags.Stopping) != 0) closing |= bit;
                    cold |= slots[i].Timeline != 0 && (slots[i].Flags & (global::Tl.PlaybackFlags.Began | global::Tl.PlaybackFlags.ReenterPending)) == global::Tl.PlaybackFlags.Began;
                }
                if ((packed & bit) == 0)
                {
                    if ((blocks.Playing[at] & bit) != 0) continue;
                    ended |= bit;
                    ctx.SetPlaying(ref PlayingHandle, row, false);
                    continue;
                }
                if (horizons != null) horizons[row] = 0;
                var fresh = (stirred & bit) != 0;
                if (fresh && !fits)
                {
                    Leave(ref ctx, seat, row);
                    Speak(in tables, ref ctx, ref sink, row, slots, n, cold);
                    continue;
                }
                for (var i = 0; fresh && i < n; i++)
                    if (global::Tl.KindBlocks.Shows(slots + i)) slots[i].Tick = Pack->PhaseOf(host.First + row, i, slots + i);
                slots->Phase = DenseSlots.Marker;
                var speaks = (tells & bit) != 0 || (held & bit) != 0 && Meets(slots, n, holds, ClockTo) || (cold || (waits & bit) != 0) && Meets(slots, n, pulses, ClockTo);
                if ((speaks || (waits & bit) != 0) && Deliver(in tables, ref ctx, ref sink, seat, row, slots, n, copy, speaks, cold, pulses)) exact |= bit;
            }
            if (word == 0) (Pack->Seats[seat].Exact0, Pack->Seats[seat].Close0) = (exact, closing);
            else (Pack->Seats[seat].Exact1, Pack->Seats[seat].Close1) = (exact, closing);
            return packed | ended;
        }

        [global::Unity.Burst.CompilerServices.SkipLocalsInit]
        void Fire(in global::Tl.KindTables tables, ref KindCursor ctx, ref UnityPulseSink sink, int seat, v128 rows, ulong holds, ulong pulses)
        {
            var host = Host(ref ctx, seat);
            var room = stackalloc byte[2 * Pack->Pack.Record + 64];
            var copy = stackalloc global::Tl.Playback[KindDense.MaxSlots];
            var fires = Pack->Fires(seat, rows, holds, (byte*)((ulong)(room + 63) & ~63ul));
            for (var word = 0; word < 2; word++)
            {
                var exact = 0ul;
                for (var bits = word == 0 ? fires.ULong0 : fires.ULong1; bits != 0; bits &= bits - 1)
                {
                    var row = (word << 6) + global::Unity.Mathematics.math.tzcnt(bits);
                    var slots = host.SlotsOf(host.First + row, out var n);
                    if (Meets(slots, n, holds, ClockTo) && Deliver(in tables, ref ctx, ref sink, seat, row, slots, n, copy, true, false, pulses)) exact |= bits & (0ul - bits);
                }
                if (word == 0) Pack->Seats[seat].Exact0 |= exact;
                else Pack->Seats[seat].Exact1 |= exact;
            }
        }

        bool Deliver(in global::Tl.KindTables tables, ref KindCursor ctx, ref UnityPulseSink sink, int seat, int row, global::Tl.Playback* slots, int n, global::Tl.Playback* copy, bool speaks, bool cold, ulong pulses)
        {
            if (speaks)
            {
                DenseSlots.Read(Space, ClockTo, slots, n, copy);
                Speak(in tables, ref ctx, ref sink, row, copy, n, cold);
            }
            if (ctx.HasEntries(row, ~pulses))
            {
                Leave(ref ctx, seat, row);
                DenseSlots.Settle(Space, slots, n, ClockTo);
                return false;
            }
            if (!speaks || !Meets(slots, n, pulses, ClockTo)) return false;
            slots->Phase |= DenseSlots.ExactPulses;
            return true;
        }

        void Speak(in global::Tl.KindTables tables, ref KindCursor ctx, ref UnityPulseSink sink, int row, global::Tl.Playback* slots, int n, bool cold)
        {
            for (var i = 0; i < n; i++)
                if (global::Tl.KindBlocks.Shows(slots + i) && (slots[i].Flags & global::Tl.PlaybackFlags.ReenterPending) == 0)
                    global::Tl.KindRules.Speak(in tables, ref ctx, row, i, ref slots[i], StepDir, 0, ~0ul, cold ? 0ul : tables.FastPulseMask, ref sink);
        }

        ChunkHost Host(ref KindCursor ctx, int seat) => new ChunkHost { Cursor = (KindCursor*)UnsafeUtility.AddressOf(ref ctx), Playbacks = (BufferAccessor<Playback>*)UnsafeUtility.AddressOf(ref ctx.Playbacks), First = seat << 7 };

        void Leave(ref KindCursor ctx, int seat, int row)
        {
            if ((Pack->Blocks.Packed[2 * seat + (row >> 6)] >> (row & 63) & 1) != 0) Pack->Blocks.Leave(Host(ref ctx, seat), (seat << 7) + row);
        }

        bool Fits(global::Tl.Playback* slots, int n)
        {
            if (n == 0 || n > KindDense.MaxSlots) return false;
            ref var pack = ref Pack->Pack;
            for (var i = 0; i < n; i++)
                if (slots[i].Timeline != 0 && (!Stays(slots + i) || slots[i].Timeline > pack.Timelines || slots[i].Tick >= pack.Duration[slots[i].Timeline - 1])) return false;
            return true;
        }

        static bool Stays(global::Tl.Playback* s) => s->Timeline == 0 || s->Rate == 0 && ((s->Flags & global::Tl.PlaybackFlags.Paused) == 0 || !global::Tl.KindScore.Listed(s->Flags));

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
        internal ulong DisabledKinds, FastPulses;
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

        internal void ReadEnablement(ulong kinds)
        {
            if (kinds == 0) return;
            var count = Chunk.Count;
            var all0 = count >= 64 ? ulong.MaxValue : (1ul << count) - 1;
            var all1 = count <= 64 ? 0ul : count == 128 ? ulong.MaxValue : (1ul << (count - 64)) - 1;
            for (; kinds != 0; kinds &= kinds - 1)
            {
                var kind = (int)global::Unity.Mathematics.math.tzcnt(kinds);
                ref var handle = ref *KindHandleSet.Enabled(Handles, kind);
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
                hit.Provenance.Batch = global::Tl.KindBatch.First;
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
                if ((FastPulses & bit) != 0)
                {
                    FastPulses &= ~bit;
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
#endif
