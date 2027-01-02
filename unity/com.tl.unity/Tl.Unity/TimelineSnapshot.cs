#if TL_ENTITIES || TL_STANDIN
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Mathematics;

namespace Tl.Unity
{
    public unsafe struct TimelineSnapshot : IDisposable
    {
        public NativeList<byte> Data;
        private struct Origin
        {
            internal IntPtr List;
            internal ulong? World;
        }

        private NativeReference<Origin> _origin;

        internal bool OwnsStorage => Data.IsCreated && _origin.IsCreated &&
            _origin.Value.List == (IntPtr)Data.GetUnsafeList();

        internal ulong? CapturedWorld
        {
            get => OwnsStorage ? _origin.Value.World : null;
            set => _origin.Value = new Origin { List = (IntPtr)Data.GetUnsafeList(), World = value };
        }

        public bool IsCreated => Data.IsCreated;

        public int Length => Data.IsCreated ? Data.Length : 0;

        public static TimelineSnapshot Create(Allocator allocator = Allocator.Persistent, int initialCapacity = 4096)
        {
            var image = new TimelineSnapshot { Data = new NativeList<byte>(initialCapacity, allocator) };
            try
            {
                image._origin = new NativeReference<Origin>(new Origin { List = (IntPtr)image.Data.GetUnsafeList() }, allocator);
                return image;
            }
            finally
            {
                if (!image._origin.IsCreated)
                    image.Data.Dispose();
            }
        }

        public void Dispose()
        {
            if (_origin.IsCreated)
                _origin.Dispose();
            if (Data.IsCreated)
                Data.Dispose();
            this = default;
        }
    }

    public sealed class TimelineCompanionOwners
    {
        readonly World world;
        readonly HashSet<Entity> owners;

        public TimelineCompanionOwners(EntityManager manager, IEnumerable<Entity> entities)
        {
            world = manager.World;
            owners = new HashSet<Entity>(entities);
            foreach (var entity in owners)
                if (!manager.Exists(entity))
                    throw new ArgumentException("Tl: choose live companion owners from this world", nameof(entities));
        }

        internal bool Matches(EntityManager manager) => world.IsCreated && ReferenceEquals(world, manager.World);

        internal bool Contains(Entity entity) => owners.Contains(entity);
    }

    public unsafe struct TimelineSnapshotter : IDisposable
    {
        private const uint Magic = 0x544C534Eu;
        private const ushort RouteFormatVersion = 9, FormatVersion = 8, SideImageFormatVersion = 7, LaneMaskFormatVersion = 6, RawSideFormatVersion = 5, LegacyFormatVersion = 4;
        private const byte FlagZeroSized = 1;
        private const byte FlagEnableable = 2;
        private const ushort OriginFlag = 0x8000;

        [StructLayout(LayoutKind.Sequential)]
        private struct DenseChunkSnapshot
        {
            public const byte ExactTicks = 0x40;

            public ulong Dense0;
            public ulong Dense1;
            public uint WalkSequence;
            public byte State;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Header
        {
            public uint Magic;
            public ushort StoredVersion;
            public ushort Version { readonly get => (ushort)(StoredVersion & 0x7fff); set => StoredVersion = value; }
            public readonly bool HasOrigins => (StoredVersion & OriginFlag) != 0;
            public ushort KindCount;
            public ushort ColumnCount;
            public ushort EventCount;
            public uint Generation;
            public int EntityCount;
            public byte HasStep;
            public byte Forward;
            public byte HasClock;
            public byte HasKind;
            public ushort Now;
            public int GlideStepDir;
            public int GlideLimit;
            public byte HasDense;
            public sbyte DenseDirection;
            public ushort DenseClock;
            public uint DenseSequence;
            public int IndexKindCount;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct SideImage
        {
            private const int HistoryFlagsBytes = 2, RecordCount = 4, RecordBytes = 12;
            private const int FirstRecordOffset = 8, RecordStride = 16;

            public uint InstanceKey;
            public byte Slot;
            public uint Generation;
            public fixed byte History[HistoryFlagsBytes + RecordCount * RecordBytes];

            public static SideImage Encode(in PlaybackSideState entry, Entity owner, uint generation)
            {
                var history = entry.HistoryFor(owner);
                if (history.Generation != generation || history.Empty) history = default;
                var image = new SideImage { InstanceKey = entry.InstanceKey, Slot = entry.Slot, Generation = history.Generation };
                var source = (byte*)&history;
                UnsafeUtility.MemCpy(image.History, source, HistoryFlagsBytes);
                for (var i = 0; i < RecordCount; i++)
                    UnsafeUtility.MemCpy(image.History + HistoryFlagsBytes + i * RecordBytes, source + FirstRecordOffset + i * RecordStride, RecordBytes);
                return image;
            }

            public PlaybackSideState Decode()
            {
                var history = new global::Tl.MotionHistory { Generation = Generation };
                var target = (byte*)&history;
                fixed (byte* source = History)
                {
                    UnsafeUtility.MemCpy(target, source, HistoryFlagsBytes);
                    for (var i = 0; i < RecordCount; i++)
                        UnsafeUtility.MemCpy(target + FirstRecordOffset + i * RecordStride, source + HistoryFlagsBytes + i * RecordBytes, RecordBytes);
                }
                return new PlaybackSideState { History = history, InstanceKey = InstanceKey, Slot = Slot };
            }
        }

        private struct SnapshotType
        {
            public TypeIndex TypeIndex, RequiredColumn;
            public int ElementSize, LegacyElementSize;
            public byte Flags;

            public bool IsZeroSized => (Flags & FlagZeroSized) != 0;
            public bool IsEnableable => (Flags & FlagEnableable) != 0;
            public bool Valid => TypeIndex != TypeIndex.Null;
        }

        private World _queryWorld;
        private byte _schemaBuilt;
        private uint _builtGeneration;
        private EntityQuery _playbacks;
        private EntityQuery _library;
        private EntityQuery _step;
        private EntityQuery _dense;
        private EntityQuery _clock;
        private EntityQuery _closed;
        private EntityQuery _routes;
        private NativeList<SnapshotType> _entries;
        private NativeList<SnapshotType> _actives;
        private NativeList<SnapshotType> _enableds;
        private NativeList<SnapshotType> _columns;
        private NativeList<SnapshotType> _events;

        private bool Accepts(EntityManager manager) =>
            _queryWorld == null || (_queryWorld.IsCreated && ReferenceEquals(_queryWorld, manager.World));

        public bool Capture(EntityManager manager, ref TimelineSnapshot into)
            => Capture(manager, ref into, null);

        internal bool Capture(EntityManager manager, ref TimelineSnapshot into, KindRegistry registry)
        {
            if (!Accepts(manager))
                return false;
            manager.CompleteAllTrackedJobs();
            EnsureSchema(manager, registry);

            var routes = default(NativeList<byte>);
            var chunks = default(NativeArray<ArchetypeChunk>);
            try
            {
                if (!CaptureRoutes(manager, ref routes, ref chunks)) return false;
                return CaptureState(manager, ref into, routes, ref chunks);
            }
            finally
            {
                try
                {
                    if (chunks.IsCreated) chunks.Dispose();
                }
                finally
                {
                    if (routes.IsCreated) routes.Dispose();
                }
            }
        }

        private bool CaptureState(EntityManager manager, ref TimelineSnapshot into, NativeList<byte> routes, ref NativeArray<ArchetypeChunk> chunks)
        {
            if (!into.IsCreated)
                into = TimelineSnapshot.Create(Allocator.Persistent);

            if (!into.OwnsStorage)
                return false;
            into.CapturedWorld = null;
            var data = into.Data;
            data.Clear();

            var header = new Header
            {
                Magic = Magic,
                Version = routes.IsCreated ? RouteFormatVersion : FormatVersion,
                KindCount = (ushort)_entries.Length,
                ColumnCount = (ushort)_columns.Length,
                EventCount = (ushort)_events.Length,
                Generation = _builtGeneration,
            };

            if (!_step.IsEmptyIgnoreFilter)
            {
                header.HasStep = 1;
                header.Forward = _step.GetSingleton<TimelineStep>().Forward ? (byte)1 : (byte)0;
            }

            if (!_clock.IsEmptyIgnoreFilter)
            {
                var clockValue = _clock.GetSingleton<TimelineKindClock>();
                header.HasClock = 1;
                header.Now = clockValue.Now;
                header.GlideStepDir = clockValue.GlideStepDir;
                header.GlideLimit = clockValue.GlideLimit;
            }

            var hasDense = !_dense.IsEmptyIgnoreFilter;
            var dense = default(TimelineDense);
            if (hasDense)
            {
                dense = _dense.GetSingleton<TimelineDense>();
                header.HasDense = 1;
                header.DenseClock = (ushort)dense.Clock;
                header.DenseDirection = dense.Direction;
                header.DenseSequence = dense.Sequence;
            }

            var kindIndex = default(KindIndex);
            var hasKind = false;
            if (!_library.IsEmptyIgnoreFilter)
            {
                kindIndex = _library.GetSingleton<TimelineLibrary>().Kinds;
                hasKind = kindIndex.KindCount > 0 && kindIndex.HeldBufferKinds != null && kindIndex.SlowCount != null;
                if (hasKind)
                {
                    header.HasKind = 1;
                    header.IndexKindCount = kindIndex.KindCount;
                }
            }

            WriteStruct(ref data, in header);
            if (hasKind)
                WriteKindState(ref data, in kindIndex);

            var entityHandle = manager.GetEntityTypeHandle();
            var playbackHandle = manager.GetBufferTypeHandle<Playback>(true);
            var requestHandle = manager.GetBufferTypeHandle<TimelineRequest>(true);
            var playingHandle = manager.GetComponentTypeHandle<TimelinePlaying>(true);
            var horizonHandle = manager.GetComponentTypeHandle<TimelineHorizon>(true);
            var clockHandle = manager.GetComponentTypeHandle<TimelineClock>(true);
            var dueHandle = manager.GetBufferTypeHandle<PlaybackDue>(true);
            var sideHandle = manager.GetBufferTypeHandle<PlaybackSideState>(true);
            var crossingHandle = manager.GetBufferTypeHandle<PlaybackCrossing>(true);
            var deferredHandle = manager.GetBufferTypeHandle<DeferredKindPulse>(true);
            var denseChunkHandle = manager.GetComponentTypeHandle<TimelineDenseChunk>(true);

            var entityCount = 0;
            if (!routes.IsCreated) chunks = _playbacks.ToArchetypeChunkArray(Allocator.Temp);

            for (var c = 0; c < chunks.Length; c++)
            {
                var chunk = chunks[c];
                var entities = chunk.GetNativeArray(entityHandle);
                var playbacks = chunk.GetBufferAccessor(ref playbackHandle);
                var hasDenseChunk = chunk.HasChunkComponent(ref denseChunkHandle);
                var hasRequests = chunk.Has(ref requestHandle);
                var requests = hasRequests ? chunk.GetBufferAccessor(ref requestHandle) : default;
                var hasPlaying = chunk.Has(ref playingHandle);
                var playings = hasPlaying ? chunk.GetNativeArray(ref playingHandle) : default;
                var playingBits = hasPlaying ? chunk.GetEnableableBits(ref playingHandle) : default;
                var hasHorizon = chunk.Has(ref horizonHandle);
                var horizons = hasHorizon ? chunk.GetNativeArray(ref horizonHandle) : default;
                var hasClock = chunk.Has(ref clockHandle);
                var clocks = hasClock ? chunk.GetNativeArray(ref clockHandle) : default;
                var hasDue = chunk.Has(ref dueHandle);
                var dues = hasDue ? chunk.GetBufferAccessor(ref dueHandle) : default;

                for (var row = 0; row < chunk.Count; row++)
                {
                    entityCount++;
                    var entity = entities[row];
                    WriteStruct(ref data, in entity);

                    WriteByte(ref data, hasDenseChunk ? (byte)1 : (byte)0);
                    if (hasDenseChunk)
                    {
                        var chunkSnapshot = new DenseChunkSnapshot { State = DenseChunkSnapshot.ExactTicks };
                        WriteStruct(ref data, in chunkSnapshot);
                    }

                    var pb = playbacks[row];
                    WriteValue(ref data, pb.Length);
                    if (pb.Length > 0)
                        WritePlayback(ref data, (global::Tl.Playback*)pb.GetUnsafeReadOnlyPtr(), pb.Length, in dense, hasDenseChunk);

                    if (hasRequests)
                    {
                        WriteByte(ref data, 1);
                        var req = requests[row];
                        WriteValue(ref data, req.Length);
                        if (req.Length > 0)
                            WriteBytes(ref data, req.GetUnsafeReadOnlyPtr(), req.Length * sizeof(TimelineRequest));
                    }
                    else
                    {
                        WriteByte(ref data, 0);
                    }

                    if (hasPlaying)
                    {
                        WriteByte(ref data, 1);
                        WriteByte(ref data, BitAt(playingBits, row) ? (byte)1 : (byte)0);
                        var val = playings[row];
                        WriteStruct(ref data, in val);
                    }
                    else
                    {
                        WriteByte(ref data, 0);
                    }

                    if (hasHorizon)
                    {
                        WriteByte(ref data, 1);
                        var val = horizons[row];
                        WriteStruct(ref data, in val);
                    }
                    else
                    {
                        WriteByte(ref data, 0);
                    }

                    if (hasClock)
                    {
                        WriteByte(ref data, 1);
                        var val = clocks[row];
                        WriteStruct(ref data, in val);
                    }
                    else
                    {
                        WriteByte(ref data, 0);
                    }

                    if (hasDue)
                    {
                        WriteByte(ref data, 1);
                        var due = dues[row];
                        WriteValue(ref data, due.Length);
                        if (due.Length > 0)
                            WriteBytes(ref data, due.GetUnsafeReadOnlyPtr(), due.Length * sizeof(PlaybackDue));
                    }
                    else
                    {
                        WriteByte(ref data, 0);
                    }

                    CaptureSides(in chunk, row, entity, _builtGeneration, ref sideHandle, ref data);
                    var samples = CaptureOptionalBuffer(in chunk, row, ref crossingHandle, ref data);
                    if (samples.IsCreated && !header.HasOrigins)
                        for (var j = 0; j < samples.Length; j++)
                            if (samples[j].Value.Timeline == 0)
                            {
                                header.StoredVersion |= OriginFlag;
                                break;
                            }
                    CaptureOptionalBuffer(in chunk, row, ref deferredHandle, ref data);

                    for (var k = 0; k < _entries.Length; k++)
                        CaptureDynamicBuffer(manager, in chunk, row, _entries[k], ref data);

                    for (var k = 0; k < _actives.Length; k++)
                        CaptureDynamicComponent(manager, in chunk, row, _actives[k], ref data);

                    for (var k = 0; k < _enableds.Length; k++)
                        CaptureDynamicComponent(manager, in chunk, row, _enableds[k], ref data);

                    for (var i = 0; i < _columns.Length; i++)
                    {
                        if (_columns[i].TypeIndex.IsBuffer) CaptureDynamicBuffer(manager, in chunk, row, _columns[i], ref data);
                        else CaptureDynamicComponent(manager, in chunk, row, _columns[i], ref data);
                    }

                    for (var i = 0; i < _events.Length; i++)
                        CaptureDynamicBuffer(manager, in chunk, row, _events[i], ref data);
                }
            }

            ((Header*)data.GetUnsafePtr())->StoredVersion = header.StoredVersion;
            ((Header*)data.GetUnsafePtr())->EntityCount = entityCount;
            if (routes.IsCreated)
            {
                var offset = data.Length;
                WriteBytes(ref data, routes.AsArray().GetUnsafeReadOnlyPtr(), routes.Length);
                WriteValue(ref data, offset);
            }
            into.Data = data;
            into.CapturedWorld = manager.World.SequenceNumber;
            return true;
        }

        public bool Restore(EntityManager manager, in TimelineSnapshot from)
            => Restore(manager, in from, null, null);

        public bool Restore(EntityManager manager, in TimelineSnapshot from, TimelineCompanionOwners companions)
            => companions != null && Restore(manager, in from, null, companions);

        internal bool Restore(EntityManager manager, in TimelineSnapshot from, KindRegistry registry)
            => Restore(manager, in from, registry, null);

        internal bool Restore(EntityManager manager, in TimelineSnapshot from, KindRegistry registry, TimelineCompanionOwners companions)
        {
            if (!Accepts(manager))
                return false;
            if (companions != null && (!companions.Matches(manager) || from.CapturedWorld != manager.World.SequenceNumber))
                return false;
            if (!from.IsCreated || from.Length < sizeof(Header))
                return false;

            manager.CompleteAllTrackedJobs();
            EnsureSchema(manager, registry);

            var bytes = (byte*)from.Data.GetUnsafeReadOnlyPtr();
            var reader = new SnapshotReader(bytes, from.Length);
            if (!reader.TryRead(out Header header) || header.Magic != Magic ||
                header.Version is not (RouteFormatVersion or FormatVersion or SideImageFormatVersion or LaneMaskFormatVersion or RawSideFormatVersion or LegacyFormatVersion))
                return false;
            if (header.Generation != _builtGeneration || header.HasOrigins && header.Version < FormatVersion)
                return false;
            if (header.KindCount != _entries.Length || header.ColumnCount != _columns.Length || header.EventCount != _events.Length)
                return false;
            if (header.EntityCount < 0 || header.HasStep > 1 || header.Forward > 1 || header.HasClock > 1 || header.HasDense > 1 || header.HasKind > 1)
                return false;
            if ((header.HasStep != 0 && _step.CalculateEntityCount() != 1) ||
                (header.HasClock != 0 && _clock.CalculateEntityCount() != 1) ||
                (header.HasDense != 0 && _dense.CalculateEntityCount() != 1))
                return false;

            var writes = default(NativeList<RouteWrite>);
            var expected = default(NativeHashSet<RouteKey>);
            var seen = default(NativeHashSet<RouteKey>);
            var absent = default(NativeHashSet<RouteKey>);
            var current = default(NativeList<Entity>);
            try
            {
                if (header.Version == RouteFormatVersion)
                {
                    if (from.Length < sizeof(Header) + sizeof(RouteHeader) + sizeof(int)) return false;
                    var end = from.Length - sizeof(int);
                    int offset = 0;
                    UnsafeUtility.MemCpy(&offset, bytes + end, sizeof(int));
                    if (offset < sizeof(Header) || offset > end - sizeof(RouteHeader)) return false;
                    reader = new SnapshotReader(bytes, offset);
                    if (!reader.TryRead(out header)) return false;
                    writes = new NativeList<RouteWrite>(8, Allocator.Temp);
                    expected = new NativeHashSet<RouteKey>(16, Allocator.Temp);
                    seen = new NativeHashSet<RouteKey>(16, Allocator.Temp);
                    absent = new NativeHashSet<RouteKey>(16, Allocator.Temp);
                    current = new NativeList<Entity>(16, Allocator.Temp);
                    var trailer = new SnapshotReader(bytes + offset, end - offset);
                    if (!ReadRoutes(manager, trailer, ref writes, expected, absent, ref current)) return false;
                }
                return RestoreState(manager, reader, in header, companions, writes, expected, seen, absent, current);
            }
            finally
            {
                if (current.IsCreated) current.Dispose();
                if (absent.IsCreated) absent.Dispose();
                if (seen.IsCreated) seen.Dispose();
                if (expected.IsCreated) expected.Dispose();
                if (writes.IsCreated) writes.Dispose();
            }
        }

        private bool RestoreState(EntityManager manager, SnapshotReader reader, in Header header, TimelineCompanionOwners companions,
            NativeList<RouteWrite> writes, NativeHashSet<RouteKey> expected, NativeHashSet<RouteKey> seen,
            NativeHashSet<RouteKey> absent, NativeList<Entity> current)
        {
            var currentDense = _dense.CalculateEntityCount() == 1 ? _dense.GetSingleton<TimelineDense>() : default;
            var denseSpace = header.HasDense != 0 ? currentDense.Space : null;
            var carried = 0ul;
            var index = _library.IsEmptyIgnoreFilter ? default : _library.GetSingleton<TimelineLibrary>().Kinds;
            var kindReader = reader;
            using var known = new NativeHashSet<Entity>(math.min(header.EntityCount, reader.Left / sizeof(Entity)), Allocator.Temp);
            using var waiting = new NativeHashSet<HitKey>(16, Allocator.Temp);
            if (header.HasKind != 0 &&
                (index.KindCount <= 0 || index.KindCount != header.IndexKindCount ||
                 index.HeldBufferKinds == null || index.SlowCount == null || index.SpillCount == null || index.HeldSeen == null ||
                 !ReadKindState(ref reader, in index, header.Version, header.HasDense, header.DenseSequence, waiting, out carried, apply: false)))
                return false;
            if (!ReadEntities(manager, reader, in header, denseSpace, known, apply: false, expected: expected, seen: seen, absent: absent))
                return false;
            if (expected.IsCreated)
            {
                if (expected.Count != seen.Count) return false;
                foreach (var actor in current)
                    if (!known.Contains(actor)) return false;
            }
            else if (!LegacyRoutesDisjoint(manager, known)) return false;
            using var newer = Newer(known);
            using var kept = new NativeList<WaitingHit>(Allocator.Temp);
            var moved = false;
            if (header.HasKind != 0)
            {
                SettleNewer(manager, newer, in currentDense, ref index);
                if (header.HasClock == 0 || _clock.GetSingleton<TimelineKindClock>().Now != header.Now || header.HasDense != 0 && currentDense.Sequence != header.DenseSequence) waiting.Clear();
                moved = KeepHits(manager, known, waiting, carried, in index, kept);
                if (!ReadKindState(ref kindReader, in index, header.Version, header.HasDense, header.DenseSequence, waiting, out _, apply: true))
                    return false;
                foreach (var one in kept)
                {
                    var hit = one.Hit;
                    index.PulseLanes[one.Lane].Push(in hit.Chunk, hit.Entity, hit.Row, hit.Cell, hit.Timeline, hit.Slot, hit.Provenance);
                    *index.TickFastPulses |= 1ul << one.Lane / index.ThreadCount;
                    *index.TickOrderVersion = 0;
                }
            }

            if (header.HasStep != 0)
                _step.SetSingleton(new TimelineStep { Forward = header.Forward != 0 });

            if (header.HasClock != 0)
                _clock.SetSingleton(new TimelineKindClock { Now = header.Now, GlideStepDir = header.GlideStepDir, GlideLimit = header.GlideLimit });

            if (header.HasDense != 0)
            {
                currentDense.Clock = header.DenseClock;
                currentDense.Direction = header.DenseDirection;
                currentDense.Sequence = header.DenseSequence;
                if (currentDense.World != null) currentDense.World->Rebase(in index, in currentDense);
                _dense.SetSingleton(currentDense);
            }

            ClearKindTransients(ref index);
            if (moved || newer.Length != 0 || kept.Length != 0) index.HoldEveryKind();

            if (!_closed.IsEmptyIgnoreFilter)
            {
                using var closedEntities = _closed.ToEntityArray(Allocator.Temp);
                for (var i = 0; i < closedEntities.Length; i++)
                    manager.GetBuffer<ClosedPlayback>(closedEntities[i]).Clear();
            }

            if (!ReadEntities(manager, reader, in header, denseSpace, known, apply: true, companions)) return false;
            if (writes.IsCreated)
                foreach (var write in writes)
                {
                    var buffer = manager.GetBuffer<TlPickedRun>(write.Owner);
                    buffer.ResizeUninitialized(write.Count);
                    for (var i = 0; i < write.Count; i++) buffer[i] = write.Entries[i].Decode();
                }
            return true;
        }


        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct RouteHeader
        {
            public ulong World;
            public int Owners, PickOrder, SetOrder, RunOrder;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct RouteImage
        {
            public Entity Actor;
            public int Pick;
            public ushort Timeline;
            public uint OwnerKey, Key;
            public byte ActorState;

            public RouteImage(in TlPickedRun run, byte state)
                => (Actor, Pick, Timeline, OwnerKey, Key, ActorState) = (run.Actor, run.Pick, run.Timeline, run.OwnerKey, run.Key, state);

            public TlPickedRun Decode()
                => new TlPickedRun { Actor = Actor, Pick = Pick, Timeline = Timeline, OwnerKey = OwnerKey, Key = Key };
        }

        private readonly struct RouteKey : IEquatable<RouteKey>
        {
            readonly Entity _actor;
            readonly uint _key;

            public RouteKey(Entity actor, uint key) => (_actor, _key) = (actor, key);

            public bool Equals(RouteKey other) => _actor == other._actor && _key == other._key;
            public override int GetHashCode() => unchecked((_actor.Index * 397 ^ _actor.Version) * 397 ^ (int)_key);
        }

        private struct RouteWrite
        {
            public Entity Owner;
            public RouteImage* Entries;
            public int Count;
        }

        private const byte PickRole = 1, SetRole = 2, RequestRole = 4, PlaybackRole = 8,
            RunRole = 16, DisabledRole = 32, PrefabRole = 64, DestroyedRole = 128;
        private const byte NoPlayer = 0, NoKey = 1, Keyed = 2;

        private static byte RouteRole(EntityManager manager, Entity owner)
        {
            var role = 0;
            if (manager.HasBuffer<TlPickedActor>(owner)) role |= PickRole;
            if (manager.HasBuffer<TlTimelineSet>(owner)) role |= SetRole;
            if (manager.HasBuffer<TimelineRequest>(owner)) role |= RequestRole;
            if (manager.HasBuffer<Playback>(owner)) role |= PlaybackRole;
            if (manager.HasBuffer<TlPickedRun>(owner)) role |= RunRole;
            if (manager.HasComponent<Disabled>(owner)) role |= DisabledRole;
            if (manager.HasComponent<Prefab>(owner)) role |= PrefabRole;
            if (manager.HasComponent<TlDestroyed>(owner)) role |= DestroyedRole;
            return (byte)role;
        }

        private static bool RouteOwner(byte role)
            => (role & RunRole) != 0 ||
                (role & (PickRole | SetRole | RequestRole | DisabledRole | PrefabRole | DestroyedRole)) == (PickRole | SetRole | RequestRole);

        private static bool RouteQuiet(EntityManager manager, Entity entity)
            => !manager.HasBuffer<TimelineRequest>(entity) || manager.GetBuffer<TimelineRequest>(entity, true).Length == 0;

        private static bool RouteFields(in TlPickedRun run)
            => run.Pick >= 0 && run.Timeline != 0 && run.Key != 0 && run.Actor != Entity.Null;

        private static bool LiveSlot(global::Tl.Playback* slots, int count, int slot)
            => (uint)slot < (uint)count && slots[slot].Timeline != 0
                && (slots[slot].Flags & global::Tl.PlaybackFlags.HasSideState) != 0;

        private static bool RouteState(EntityManager manager, in TlPickedRun run, out byte state)
        {
            state = NoPlayer;
            if (!manager.Exists(run.Actor)) return true;
            if (!manager.HasBuffer<Playback>(run.Actor)) return RouteQuiet(manager, run.Actor);
            state = NoKey;
            if (!manager.HasBuffer<PlaybackSideState>(run.Actor)) return true;
            var slots = manager.GetBuffer<Playback>(run.Actor, true);
            var sides = manager.GetBuffer<PlaybackSideState>(run.Actor, true);
            var found = -1;
            for (var i = 0; i < sides.Length; i++)
            {
                var side = sides[i];
                if (side.InstanceKey != run.Key) continue;
                if (found >= 0 || !LiveSlot((global::Tl.Playback*)slots.GetUnsafeReadOnlyPtr(), slots.Length, side.Slot)) return false;
                found = i;
            }
            if (found < 0) return true;
            for (var i = 0; i < sides.Length; i++)
                if (i != found && sides[i].Slot == sides[found].Slot) return false;
            state = Keyed;
            return true;
        }

        private static bool LocalRoute(in TlPickedRun a, in TlPickedRun b)
            => a.Pick == b.Pick && a.OwnerKey == b.OwnerKey;

        private bool LegacyRoutesDisjoint(EntityManager manager, NativeHashSet<Entity> known)
        {
            if (_routes.IsEmptyIgnoreFilter) return true;
            using var owners = _routes.ToEntityArray(Allocator.Temp);
            foreach (var owner in owners)
            {
                if (!manager.HasBuffer<TlPickedRun>(owner)) continue;
                var runs = manager.GetBuffer<TlPickedRun>(owner, true);
                if (runs.Length != 0 && known.Contains(owner)) return false;
                for (var i = 0; i < runs.Length; i++)
                    if (known.Contains(runs[i].Actor)) return false;
            }
            return true;
        }

        private bool CaptureRoutes(EntityManager manager, ref NativeList<byte> data, ref NativeArray<ArchetypeChunk> chunks)
        {
            if (_routes.IsEmptyIgnoreFilter) return true;
            using var owners = _routes.ToEntityArray(Allocator.Temp);
            var count = 0;
            foreach (var owner in owners)
            {
                if (RouteOwner(RouteRole(manager, owner))) count++;
            }
            if (count == 0) return true;
            chunks = _playbacks.ToArchetypeChunkArray(Allocator.Temp);
            using var known = new NativeHashSet<ArchetypeChunk>(math.max(1, chunks.Length), Allocator.Temp);
            foreach (var chunk in chunks) known.Add(chunk);
            using var keys = new NativeHashSet<RouteKey>(16, Allocator.Temp);
            data = new NativeList<byte>(64, Allocator.Temp);
            var header = new RouteHeader
            {
                World = manager.World.SequenceNumber, Owners = count,
                PickOrder = manager.GetComponentOrderVersion<TlPickedActor>(),
                SetOrder = manager.GetComponentOrderVersion<TlTimelineSet>(),
                RunOrder = manager.GetComponentOrderVersion<TlPickedRun>(),
            };
            WriteStruct(ref data, in header);
            foreach (var owner in owners)
            {
                var role = RouteRole(manager, owner);
                if (!RouteOwner(role)) continue;
                if ((role & PlaybackRole) != 0 ? !known.Contains(manager.GetChunk(owner)) : !RouteQuiet(manager, owner)) return false;
                WriteStruct(ref data, in owner);
                WriteByte(ref data, role);
                if ((role & RunRole) == 0) continue;
                var runs = manager.GetBuffer<TlPickedRun>(owner, true);
                if (runs.Length > TlPickRequestSystem.MostRuns) return false;
                WriteValue(ref data, runs.Length);
                for (var i = 0; i < runs.Length; i++)
                {
                    var run = runs[i];
                    if (!RouteFields(run) || !keys.Add(new RouteKey(run.Actor, run.Key)) || !RouteState(manager, run, out var state)
                        || state != NoPlayer && !known.Contains(manager.GetChunk(run.Actor))) return false;
                    for (var j = 0; j < i; j++) if (LocalRoute(run, runs[j])) return false;
                    var image = new RouteImage(in run, state);
                    WriteStruct(ref data, in image);
                }
            }
            return true;
        }

        private bool ReadRoutes(EntityManager manager, SnapshotReader reader, ref NativeList<RouteWrite> writes,
            NativeHashSet<RouteKey> expected, NativeHashSet<RouteKey> absent, ref NativeList<Entity> current)
        {
            if (!reader.TryRead(out RouteHeader header) || header.World != manager.World.SequenceNumber
                || header.Owners <= 0 || header.Owners > reader.Left / (sizeof(Entity) + 1)
                || header.Owners > _routes.CalculateEntityCount()
                || header.PickOrder != manager.GetComponentOrderVersion<TlPickedActor>()
                || header.SetOrder != manager.GetComponentOrderVersion<TlTimelineSet>()
                || header.RunOrder != manager.GetComponentOrderVersion<TlPickedRun>()) return false;

            using var owners = new NativeHashSet<Entity>(header.Owners, Allocator.Temp);
            using var keys = new NativeHashSet<RouteKey>(16, Allocator.Temp);
            using var savedKeys = new NativeHashSet<RouteKey>(16, Allocator.Temp);
            for (var n = 0; n < header.Owners; n++)
            {
                if (!reader.TryRead(out Entity owner) || owner.Index < 0 || !manager.Exists(owner) || !owners.Add(owner)
                    || !reader.TryRead(out byte role) || !RouteOwner(role) || role != RouteRole(manager, owner)) return false;
                if ((role & PlaybackRole) != 0) current.Add(owner);
                else if (!RouteQuiet(manager, owner)) return false;
                if ((role & RunRole) == 0) continue;
                var buffer = manager.GetBuffer<TlPickedRun>(owner, true);
                if (!reader.TryRead(out int count) || count < 0 || count > TlPickRequestSystem.MostRuns || count > buffer.Capacity
                    || !reader.TryTake(count, sizeof(RouteImage), out var bytes) || buffer.Length > TlPickRequestSystem.MostRuns) return false;
                var entries = (RouteImage*)bytes;
                for (var i = 0; i < count; i++)
                {
                    var image = entries[i];
                    var run = image.Decode();
                    var key = new RouteKey(run.Actor, run.Key);
                    if (!RouteFields(run) || !savedKeys.Add(key) || !RouteState(manager, run, out var state)
                        || image.ActorState > Keyed || (image.ActorState == NoPlayer) != (state == NoPlayer)) return false;
                    if (image.ActorState != NoPlayer)
                    {
                        current.Add(run.Actor);
                        if (image.ActorState == Keyed) expected.Add(key);
                        else absent.Add(key);
                    }
                    for (var j = 0; j < i; j++) if (LocalRoute(run, entries[j].Decode())) return false;
                }
                for (var i = 0; i < buffer.Length; i++)
                {
                    var run = buffer[i];
                    if (!RouteFields(run) || !keys.Add(new RouteKey(run.Actor, run.Key)) || !RouteState(manager, run, out var state)) return false;
                    for (var j = 0; j < i; j++) if (LocalRoute(run, buffer[j])) return false;
                    if (state != NoPlayer) current.Add(run.Actor);
                }
                writes.Add(new RouteWrite { Owner = owner, Entries = entries, Count = count });
            }
            if (!reader.AtEnd) return false;
            using var live = _routes.ToEntityArray(Allocator.Temp);
            foreach (var owner in live)
            {
                if (RouteOwner(RouteRole(manager, owner)) && !owners.Contains(owner)) return false;
            }
            return true;
        }

        private NativeList<Entity> Newer(NativeHashSet<Entity> known)
        {
            var newer = new NativeList<Entity>(Allocator.Temp);
            if (_playbacks.CalculateEntityCount() == known.Count) return newer;
            using var entities = _playbacks.ToEntityArray(Allocator.Temp);
            foreach (var entity in entities)
                if (!known.Contains(entity)) newer.Add(entity);
            return newer;
        }

        private struct WaitingHit
        {
            public int Lane;
            public KindPulseHit Hit;
        }

        private readonly struct HitKey : IEquatable<HitKey>
        {
            private readonly Entity _entity;
            private readonly int _kind, _cell, _timeline, _tick;

            public HitKey(int kind, in KindPulseHit hit, bool carried)
                => (_entity, _kind, _cell, _timeline, _tick) = (hit.Entity, kind, carried ? ~hit.Cell : hit.Cell, hit.Timeline << 8 | hit.Slot, hit.Provenance.Tick);

            public bool Equals(HitKey other) => _entity == other._entity && _kind == other._kind && _cell == other._cell && _timeline == other._timeline && _tick == other._tick;

            public override int GetHashCode() => (_entity.Index * 397 ^ _cell) * 31 ^ _kind;
        }

        private static void SettleNewer(EntityManager manager, NativeList<Entity> newer, in TimelineDense dense, ref KindIndex index)
        {
            var context = DenseTransfer.Context.Of(in dense, in index);
            var entityHandle = manager.GetEntityTypeHandle();
            foreach (var entity in newer)
            {
                var playbacks = manager.GetBuffer<Playback>(entity, true);
                var slots = (global::Tl.Playback*)playbacks.GetUnsafeReadOnlyPtr();
                if (dense.Space != null && DenseSlots.IsDense(slots, playbacks.Length))
                {
                    var chunk = manager.GetChunk(entity);
                    DenseSlots.Push(dense.Space, ref index, context.Lanes, 0, in chunk, entity, FindRow(chunk.GetNativeArray(entityHandle), entity), slots, playbacks.Length, dense.Clock, dense.Direction < 0);
                }
                if (manager.HasComponent<TimelineHorizon>(entity)) manager.SetComponentData(entity, default(TimelineHorizon));
                if (manager.HasBuffer<PlaybackDue>(entity)) manager.GetBuffer<PlaybackDue>(entity).Clear();
            }
            context.Lanes = 0;
            DenseTransfer.Settle(manager, newer.AsArray(), in context);
        }

        private static bool KeepHits(EntityManager manager, NativeHashSet<Entity> known, NativeHashSet<HitKey> waiting, ulong carried, in KindIndex index, NativeList<WaitingHit> kept)
        {
            var moved = false;
            for (var i = 0; i < index.KindCount * index.ThreadCount; i++)
            {
                var kind = i / index.ThreadCount;
                var moves = index.DispatchesCarriedPulses(kind) != ((carried >> kind & 1) != 0);
                var lane = index.PulseLanes[i];
                for (var n = 0; n < lane.Count; n++)
                {
                    var hit = lane.Items[moves ? lane.Count - 1 - n : n];
                    if (known.Contains(hit.Entity) || waiting.Contains(new HitKey(kind, in hit, false)) || !manager.Exists(hit.Entity)) continue;
                    if (moves) moved |= DenseTransfer.AppendHit(manager, kind, in hit, in index);
                    else kept.Add(new WaitingHit { Lane = i, Hit = hit });
                }
            }
            return moved;
        }

        private bool ReadEntities(EntityManager manager, SnapshotReader reader, in Header header, DenseSpace* denseSpace, NativeHashSet<Entity> known, bool apply, TimelineCompanionOwners companions = null,
            NativeHashSet<RouteKey> expected = default, NativeHashSet<RouteKey> seen = default, NativeHashSet<RouteKey> absent = default)
        {
            var found = false;
            var timelines = header.HasOrigins && !_library.IsEmptyIgnoreFilter ? _library.GetSingleton<TimelineLibrary>().View.TimelineCount : 0;
            var legacy = header.Version == LegacyFormatVersion;
            var denseChunkHandle = manager.GetComponentTypeHandle<TimelineDenseChunk>(true);
            var entityHandle = manager.GetEntityTypeHandle();
            var playbackHandle = manager.GetBufferTypeHandle<Playback>(!apply);
            var requestHandle = manager.GetBufferTypeHandle<TimelineRequest>(!apply);
            var playingHandle = manager.GetComponentTypeHandle<TimelinePlaying>(!apply);
            var horizonHandle = manager.GetComponentTypeHandle<TimelineHorizon>(!apply);
            var clockHandle = manager.GetComponentTypeHandle<TimelineClock>(!apply);
            var dueHandle = manager.GetBufferTypeHandle<PlaybackDue>(!apply);
            var sideHandle = manager.GetBufferTypeHandle<PlaybackSideState>(!apply);
            var crossingHandle = manager.GetBufferTypeHandle<PlaybackCrossing>(!apply);
            var deferredHandle = manager.GetBufferTypeHandle<DeferredKindPulse>(!apply);

            var cachedChunk = default(ArchetypeChunk);
            var cachedEntities = default(NativeArray<Entity>);

            for (var e = 0; e < header.EntityCount; e++)
            {
                if (!reader.TryRead(out Entity entity) || entity.Index < 0 || !manager.Exists(entity))
                    return false;
                if (!apply && !known.Add(entity) && expected.IsCreated) return false;

                var chunk = manager.GetChunk(entity);
                if (!chunk.Equals(cachedChunk))
                {
                    cachedChunk = chunk;
                    cachedEntities = chunk.GetNativeArray(entityHandle);
                }

                var row = FindRow(cachedEntities, entity);
                if (row < 0)
                    return false;

                if (!reader.TryReadFlag(out var hasDenseChunk))
                    return false;
                var exactTicks = false;
                if (hasDenseChunk)
                {
                    if (!chunk.HasChunkComponent(ref denseChunkHandle) || !reader.TryRead(out DenseChunkSnapshot chunkSnapshot))
                        return false;
                    exactTicks = (chunkSnapshot.State & DenseChunkSnapshot.ExactTicks) != 0;
                    if (denseSpace == null && (chunkSnapshot.Dense0 | chunkSnapshot.Dense1) != 0)
                        return false;
                }

                if (!ReadPlayback(in chunk, row, ref playbackHandle, ref reader, denseSpace, header.DenseClock, exactTicks, apply, out var savedSlots, out var savedCount) ||
                    !ReadOptionalBuffer(in chunk, row, ref requestHandle, ref reader, apply))
                    return false;

                if (!reader.TryReadFlag(out var hasPlaying))
                    return false;
                if (hasPlaying)
                {
                    if (!chunk.Has(ref playingHandle) || !reader.TryReadFlag(out var enabled) || !reader.TryRead(out TimelinePlaying playing))
                        return false;
                    if (apply)
                    {
                        var column = chunk.GetNativeArray(ref playingHandle);
                        column[row] = playing;
                        chunk.SetComponentEnabled(ref playingHandle, row, enabled);
                    }
                }

                if (!ReadOptionalComponent(in chunk, row, ref horizonHandle, ref reader, apply) ||
                    !ReadOptionalComponent(in chunk, row, ref clockHandle, ref reader, apply) ||
                    !ReadOptionalBuffer(in chunk, row, ref dueHandle, ref reader, apply) ||
                    !ReadSides(in chunk, row, entity, ref sideHandle, ref reader, header.Version, apply, savedSlots, savedCount, expected, seen, absent) ||
                    !apply && !CheckOrigins(reader, timelines, ref found) ||
                    !ReadOptionalBuffer(in chunk, row, ref crossingHandle, ref reader, apply) ||
                    !ReadOptionalBuffer(in chunk, row, ref deferredHandle, ref reader, apply))
                    return false;

                for (var k = 0; k < _entries.Length; k++)
                    if (!ReadDynamicBuffer(manager, in chunk, row, _entries[k], ref reader, apply, legacy))
                        return false;
                for (var k = 0; k < _actives.Length; k++)
                    if (!ReadDynamicComponent(manager, in chunk, row, _actives[k], ref reader, apply, true))
                        return false;
                for (var k = 0; k < _enableds.Length; k++)
                    if (!ReadDynamicComponent(manager, in chunk, row, _enableds[k], ref reader, apply))
                        return false;
                var includeCompanions = !apply || companions == null || companions.Contains(entity);
                for (var i = 0; i < _columns.Length; i++)
                {
                    var column = _columns[i];
                    var write = apply && (includeCompanions || column.RequiredColumn == TypeIndex.Null);
                    if (!(column.TypeIndex.IsBuffer ? ReadDynamicBuffer(manager, in chunk, row, in column, ref reader, write) : ReadDynamicComponent(manager, in chunk, row, in column, ref reader, write)))
                        return false;
                }
                for (var i = 0; i < _events.Length; i++)
                    if (!ReadDynamicBuffer(manager, in chunk, row, _events[i], ref reader, apply))
                        return false;
            }

            return reader.AtEnd && (apply || found == header.HasOrigins);
        }

        // Inspect the saved buffer with a copy of the cursor, before installing any state.
        private static bool CheckOrigins(SnapshotReader reader, int timelines, ref bool found)
        {
            if (!reader.TryReadFlag(out var present)) return false;
            if (!present) return true;
            if (!reader.TryRead(out int count) || count < 0 || count > reader.Left / sizeof(PlaybackCrossing)) return false;
            for (var i = 0; i < count; i++)
            {
                if (!reader.TryRead(out PlaybackCrossing sample)) return false;
                if (sample.Value.Timeline != 0) continue;
                if (sample.Value.Tick == 0 || sample.Value.Tick > timelines) return false;
                found = true;
            }
            return true;
        }

        private static bool ReadOptionalComponent<T>(in ArchetypeChunk chunk, int row, ref ComponentTypeHandle<T> handle, ref SnapshotReader reader, bool apply)
            where T : unmanaged, IComponentData
        {
            if (!reader.TryReadFlag(out var present))
                return false;
            var value = default(T);
            if (present ? !chunk.Has(ref handle) || !reader.TryRead(out value) : !chunk.Has(ref handle))
                return !present;
            if (apply)
            {
                var column = chunk.GetNativeArray(ref handle);
                column[row] = value;
            }
            return true;
        }

        private static DynamicBuffer<T> CaptureOptionalBuffer<T>(in ArchetypeChunk chunk, int row, ref BufferTypeHandle<T> handle, ref NativeList<byte> data)
            where T : unmanaged, IBufferElementData
        {
            var present = chunk.Has(ref handle);
            WriteByte(ref data, present ? (byte)1 : (byte)0);
            if (!present) return default;
            var buffer = chunk.GetBufferAccessor(ref handle)[row];
            WriteValue(ref data, buffer.Length);
            if (buffer.Length != 0) WriteBytes(ref data, buffer.GetUnsafeReadOnlyPtr(), buffer.Length * sizeof(T));
            return buffer;
        }

        private static void CaptureSides(in ArchetypeChunk chunk, int row, Entity owner, uint generation, ref BufferTypeHandle<PlaybackSideState> handle, ref NativeList<byte> data)
        {
            var present = chunk.Has(ref handle);
            WriteByte(ref data, present ? (byte)1 : (byte)0);
            if (!present) return;
            var buffer = chunk.GetBufferAccessor(ref handle)[row];
            WriteValue(ref data, buffer.Length);
            for (var i = 0; i < buffer.Length; i++)
            {
                var image = SideImage.Encode(buffer[i], owner, generation);
                WriteStruct(ref data, in image);
            }
        }

        private static bool ReadSides(in ArchetypeChunk chunk, int row, Entity owner, ref BufferTypeHandle<PlaybackSideState> handle, ref SnapshotReader reader, ushort version, bool apply,
            global::Tl.Playback* savedSlots, int savedCount, NativeHashSet<RouteKey> expected, NativeHashSet<RouteKey> seen,
            NativeHashSet<RouteKey> absent)
        {
            if (!reader.TryReadFlag(out var present)) return false;
            if (!present)
            {
                if (apply && chunk.Has(ref handle)) chunk.GetBufferAccessor(ref handle)[row].Clear();
                return true;
            }
            var raw = version < SideImageFormatVersion;
            var stride = raw ? sizeof(PlaybackSideState) : sizeof(SideImage);
            if (!chunk.Has(ref handle) || !reader.TryRead(out int count) || !reader.TryTake(count, stride, out var bytes)) return false;
            if (!apply)
            {
                if (expected.IsCreated && !raw)
                {
                    var images = (SideImage*)bytes;
                    for (var i = 0; i < count; i++)
                    {
                        var key = new RouteKey(owner, images[i].InstanceKey);
                        if (absent.Contains(key)) return false;
                        if (!expected.Contains(key)) continue;
                        if (!seen.Add(key) || !LiveSlot(savedSlots, savedCount, images[i].Slot)) return false;
                        for (var n = 0; n < count; n++)
                            if (n != i && images[n].Slot == images[i].Slot) return false;
                    }
                }
                return true;
            }
            var buffer = chunk.GetBufferAccessor(ref handle)[row];
            buffer.ResizeUninitialized(count);
            for (var i = 0; i < count; i++)
            {
                var at = bytes + i * stride;
                var entry = raw ? *(PlaybackSideState*)at : ((SideImage*)at)->Decode();
                entry.Stamp(owner);
                buffer[i] = entry;
            }
            return true;
        }

        private static bool ReadOptionalBuffer<T>(in ArchetypeChunk chunk, int row, ref BufferTypeHandle<T> handle, ref SnapshotReader reader, bool apply)
            where T : unmanaged, IBufferElementData
        {
            if (!reader.TryReadFlag(out var present)) return false;
            if (present) return ReadBuffer(in chunk, row, ref handle, ref reader, apply);
            if (apply && chunk.Has(ref handle)) chunk.GetBufferAccessor(ref handle)[row].Clear();
            return true;
        }

        private static void WritePlayback(ref NativeList<byte> data, global::Tl.Playback* slots, int count, in TimelineDense dense, bool keep)
        {
            var at = data.Length;
            WriteBytes(ref data, slots, count * sizeof(global::Tl.Playback));
            if (dense.Space == null || !DenseSlots.IsDense(slots, count)) return;
            var copy = (global::Tl.Playback*)((byte*)data.GetUnsafePtr() + at);
            DenseSlots.Settle(dense.Space, copy, count, dense.Clock);
            if (keep) copy->Phase = slots->Phase;
        }

        private static bool ReadPlayback(in ArchetypeChunk chunk, int row, ref BufferTypeHandle<Playback> handle, ref SnapshotReader reader, DenseSpace* denseSpace, ushort denseClock, bool exactTicks, bool apply,
            out global::Tl.Playback* saved, out int savedCount)
        {
            saved = null;
            savedCount = 0;
            if (!chunk.Has(ref handle) || !reader.TryRead(out int count) || !reader.TryTake(count, sizeof(Playback), out var bytes))
                return false;
            saved = (global::Tl.Playback*)bytes;
            savedCount = count;
            if (denseSpace == null && count > 0 && DenseSlots.IsDense((global::Tl.Playback*)bytes, count))
                return false;
            if (apply)
            {
                var buffer = chunk.GetBufferAccessor(ref handle)[row];
                buffer.ResizeUninitialized(count);
                if (count > 0)
                    UnsafeUtility.MemCpy(buffer.GetUnsafePtr(), bytes, (long)count * sizeof(Playback));
                var slots = (global::Tl.Playback*)buffer.GetUnsafePtr();
                if (DenseSlots.IsDense(slots, count))
                    DenseSlots.Restore(denseSpace, slots, count, denseClock, exactTicks);
            }
            return true;
        }

        private static bool ReadBuffer<T>(in ArchetypeChunk chunk, int row, ref BufferTypeHandle<T> handle, ref SnapshotReader reader, bool apply)
            where T : unmanaged, IBufferElementData
        {
            if (!chunk.Has(ref handle) || !reader.TryRead(out int count) || !reader.TryTake(count, sizeof(T), out var bytes))
                return false;
            if (apply)
            {
                var buffer = chunk.GetBufferAccessor(ref handle)[row];
                buffer.ResizeUninitialized(count);
                if (count > 0)
                    UnsafeUtility.MemCpy(buffer.GetUnsafePtr(), bytes, (long)count * sizeof(T));
            }
            return true;
        }

        public void Dispose()
        {
            if (_queryWorld == null)
                return;

            if (_queryWorld.IsCreated)
            {
                _playbacks.Dispose();
                _library.Dispose();
                _step.Dispose();
                _dense.Dispose();
                _clock.Dispose();
                _closed.Dispose();
                _routes.Dispose();
            }

            if (_entries.IsCreated) _entries.Dispose();
            if (_actives.IsCreated) _actives.Dispose();
            if (_enableds.IsCreated) _enableds.Dispose();
            if (_columns.IsCreated) _columns.Dispose();
            if (_events.IsCreated) _events.Dispose();

            this = default;
        }

        private void EnsureSchema(EntityManager manager, KindRegistry registry = null)
        {
            if (_queryWorld == null)
            {
                _queryWorld = manager.World;
                const EntityQueryOptions every = EntityQueryOptions.IncludeDisabledEntities | EntityQueryOptions.IncludePrefab;
                _playbacks = new EntityQueryBuilder(Allocator.Temp).WithAll<Playback>().WithOptions(every).Build(manager);
                _library = new EntityQueryBuilder(Allocator.Temp).WithAll<TimelineLibrary>().Build(manager);
                _step = new EntityQueryBuilder(Allocator.Temp).WithAllRW<TimelineStep>().Build(manager);
                _dense = new EntityQueryBuilder(Allocator.Temp).WithAllRW<TimelineDense>().WithOptions(EntityQueryOptions.IncludeSystems).Build(manager);
                _clock = new EntityQueryBuilder(Allocator.Temp).WithAllRW<TimelineKindClock>().WithOptions(EntityQueryOptions.IncludeSystems).Build(manager);
                _closed = new EntityQueryBuilder(Allocator.Temp).WithAll<TimelineLibrary, ClosedPlayback>().Build(manager);
                _routes = new EntityQueryBuilder(Allocator.Temp).WithAll<TlPickedRun>()
                    .WithOptions(every | EntityQueryOptions.IncludeSystems)
                    .AddAdditionalQuery().WithAll<TlPickedActor, TlTimelineSet, TimelineRequest>()
                    .WithOptions(every).Build(manager);
                _entries = new NativeList<SnapshotType>(8, Allocator.Persistent);
                _actives = new NativeList<SnapshotType>(8, Allocator.Persistent);
                _enableds = new NativeList<SnapshotType>(8, Allocator.Persistent);
                _columns = new NativeList<SnapshotType>(16, Allocator.Persistent);
                _events = new NativeList<SnapshotType>(8, Allocator.Persistent);
            }

            var library = _library.IsEmptyIgnoreFilter ? default : _library.GetSingleton<TimelineLibrary>();
            library.Validate();
            var currentGen = library.Generation;
            if (registry == null && _schemaBuilt != 0 && currentGen == _builtGeneration)
                return;

            _schemaBuilt = registry == null ? (byte)1 : (byte)0;
            _builtGeneration = currentGen;

            _entries.Clear();
            _entries.Add(DescribeBuffer(typeof(KindEntryProvenance)));
            _actives.Clear();
            _enableds.Clear();
            _columns.Clear();
            _events.Clear();

            registry ??= KindRegistry.Discover();
            for (var k = 0; k < registry.Count; k++)
            {
                var d = registry[k];
                var entry = DescribeBuffer(d.Entry);
                if (d.FiringOffset > 8) entry.LegacyElementSize = entry.ElementSize - 4;
                _entries.Add(entry);
                _actives.Add(DescribeComponent(d.Active, true));
                _enableds.Add(d.Enabled != null ? DescribeComponent(d.Enabled, true) : default);

                for (var c = 0; c < d.Columns.Length; c++)
                {
                    var col = d.Columns[c];
                    var st = DescribeComponent(col, typeof(IEnableableComponent).IsAssignableFrom(col));
                    if (!ContainsType(_columns, st.TypeIndex))
                        _columns.Add(st);
                }
            }

            foreach (var pair in registry.RewindCompanions)
            {
                var column = ComponentType.ReadOnly(pair.Column).TypeIndex;
                if (!ContainsType(_columns, column)) continue;
                var companion = typeof(IBufferElementData).IsAssignableFrom(pair.Companion) ? DescribeBuffer(pair.Companion) : DescribeComponent(pair.Companion, typeof(IEnableableComponent).IsAssignableFrom(pair.Companion));
                if (ContainsType(_columns, companion.TypeIndex)) continue;
                companion.RequiredColumn = column;
                _columns.Add(companion);
            }

            for (var e = 0; e < registry.EventBuffers.Count; e++)
            {
                var st = DescribeBuffer(registry.EventBuffers[e]);
                if (!ContainsType(_events, st.TypeIndex))
                    _events.Add(st);
            }
        }

        private static SnapshotType DescribeBuffer(Type type)
        {
            var ct = ComponentType.ReadWrite(type);
            var info = TypeManager.GetTypeInfo(ct.TypeIndex);
            return new SnapshotType
            {
                TypeIndex = ct.TypeIndex,
                ElementSize = info.ElementSize,
                Flags = 0,
            };
        }

        private static SnapshotType DescribeComponent(Type type, bool enableable)
        {
            var ct = ComponentType.ReadWrite(type);
            var info = TypeManager.GetTypeInfo(ct.TypeIndex);
            byte flags = 0;
            if (info.IsZeroSized)
                flags |= FlagZeroSized;
            if (enableable)
                flags |= FlagEnableable;
            return new SnapshotType
            {
                TypeIndex = ct.TypeIndex,
                ElementSize = info.IsZeroSized ? 0 : info.TypeSize,
                Flags = flags,
            };
        }

        private static bool ContainsType(NativeList<SnapshotType> list, TypeIndex typeIndex)
        {
            for (var i = 0; i < list.Length; i++)
                if (list[i].TypeIndex == typeIndex)
                    return true;
            return false;
        }

        private static void WriteKindState(ref NativeList<byte> data, in KindIndex index)
        {
            var kinds = index.KindCount;
            WriteByte(ref data, index.Dense != null ? (byte)1 : (byte)0);
            WriteValue(ref data, index.Dense != null ? (int)index.Dense->WalkSequence : 0);
            WriteValue(ref data, index.Dense != null ? (int)index.Dense->WalkedLanes : 0);
            WriteValue(ref data, index.Dense != null ? (int)(index.Dense->WalkedLanes >> 32) : 0);
            WriteValue(ref data, index.TickFastPulses != null ? (int)*index.TickFastPulses : 0);
            WriteValue(ref data, index.TickFastPulses != null ? (int)(*index.TickFastPulses >> 32) : 0);
            WriteValue(ref data, index.TickOrderVersion != null ? *index.TickOrderVersion : 0);
            WriteValue(ref data, index.SampledCount != null ? *index.SampledCount : 0);
            WriteValue(ref data, index.PrevSampledCount != null ? *index.PrevSampledCount : 0);
            WriteBytes(ref data, index.HeldBufferKinds, kinds);
            WriteBytes(ref data, index.SlowCount, kinds * sizeof(int));
            WriteBytes(ref data, index.SpillCount, kinds * sizeof(int));
            WriteBytes(ref data, index.HeldSeen, kinds * sizeof(int));
            for (var i = 0; i < kinds * index.ThreadCount; i++)
            {
                var lane = index.PulseLanes[i];
                WriteValue(ref data, lane.Count);
                if (lane.Count == 0) continue;
                if (!index.DispatchesCarriedPulses(i / index.ThreadCount))
                {
                    WriteBytes(ref data, lane.Items, lane.Count * sizeof(KindPulseHit));
                    continue;
                }
                for (var h = 0; h < lane.Count; h++)
                {
                    var hit = lane.Items[h];
                    hit.Cell = ~hit.Cell;
                    WriteBytes(ref data, &hit, sizeof(KindPulseHit));
                }
            }
        }

        private static bool ReadKindState(ref SnapshotReader reader, in KindIndex index, ushort version, byte hasHeaderDense, uint headerDenseSequence, NativeHashSet<HitKey> waiting, out ulong carriedKinds, bool apply)
        {
            carriedKinds = 0;
            var kinds = index.KindCount;
            uint walkedLo = 0, walkedHi = 0;
            if (!reader.TryReadFlag(out var hasDense) || (hasDense && index.Dense == null) ||
                !reader.TryRead(out uint walk) ||
                (version >= LaneMaskFormatVersion && (!reader.TryRead(out walkedLo) || !reader.TryRead(out walkedHi))) ||
                !reader.TryRead(out uint fastLo) || !reader.TryRead(out uint fastHi) ||
                !reader.TryRead(out int orderVersion) || !reader.TryRead(out int sampled) || !reader.TryRead(out int prevSampled) ||
                !reader.TryTake(kinds, 1, out var heldKinds) ||
                !reader.TryTake(kinds, sizeof(int), out var slowCounts) ||
                !reader.TryTake(kinds, sizeof(int), out var spillCounts) ||
                !reader.TryTake(kinds, sizeof(int), out var heldSeen))
                return false;
            var dispatchingCarried = false;
            for (var i = 0; i < kinds * index.ThreadCount; i++)
            {
                if (!reader.TryRead(out int count) || !reader.TryTake(count, sizeof(KindPulseHit), out var bytes))
                    return false;
                var kind = i / index.ThreadCount;
                var items = (KindPulseHit*)bytes;
                var carried = count != 0 && items[0].Cell < 0;
                if (carried && index.CarriedPulseValues[kind].Start == null) return false;
                if (carried) carriedKinds |= 1ul << kind;
                for (var h = 0; !apply && h < count; h++) waiting.Add(new HitKey(kind, in items[h], carried));
                if (!apply) continue;
                var lane = index.PulseLanes + i;
                lane->Restore(bytes, count);
                if (i % index.ThreadCount == 0) index.DispatchPulseValues[kind] = index.NativePulseValues[kind];
                if (carried)
                {
                    index.DispatchPulseValues[kind] = index.CarriedPulseValues[kind];
                    dispatchingCarried = true;
                    for (var h = 0; h < count; h++) lane->Items[h].Cell = ~lane->Items[h].Cell;
                }
            }
            if (!apply) return true;

            if (hasDense)
            {
                index.Dense->WalkSequence = walk;
                index.Dense->WalkedLanes = version >= LaneMaskFormatVersion
                    ? ((ulong)walkedHi << 32) | walkedLo
                    : hasHeaderDense != 0 && walk == headerDenseSequence ? index.Dense->Pulses : 0ul;
                index.Dense->DispatchingCarriedPulses = dispatchingCarried;
            }
            if (index.TickFastPulses != null)
                *index.TickFastPulses = ((ulong)fastHi << 32) | fastLo;
            if (index.TickOrderVersion != null)
                *index.TickOrderVersion = orderVersion;
            if (index.SampledCount != null)
                *index.SampledCount = sampled;
            if (index.PrevSampledCount != null)
                *index.PrevSampledCount = prevSampled;

            UnsafeUtility.MemCpy(index.HeldBufferKinds, heldKinds, kinds);
            UnsafeUtility.MemCpy(index.SlowCount, slowCounts, (long)kinds * sizeof(int));
            UnsafeUtility.MemCpy(index.SpillCount, spillCounts, (long)kinds * sizeof(int));
            UnsafeUtility.MemCpy(index.HeldSeen, heldSeen, (long)kinds * sizeof(int));
            return true;
        }

        private static void ClearKindTransients(ref KindIndex index)
        {
            if (index.KindCount <= 0)
                return;

            if (index.WorkerCache != null)
                for (var t = 0; t < index.ThreadCount; t++)
                    index.WorkerCache[t].Flags = 0;
        }

        private static bool HasRequiredColumn(EntityManager manager, in ArchetypeChunk chunk, in SnapshotType st)
        {
            if (st.RequiredColumn == TypeIndex.Null) return true;
            var column = manager.GetDynamicComponentTypeHandle(ComponentType.ReadOnly(st.RequiredColumn));
            return chunk.Has(ref column);
        }

        private static void CaptureDynamicBuffer(EntityManager manager, in ArchetypeChunk chunk, int row, in SnapshotType st, ref NativeList<byte> data)
        {
            var handle = manager.GetDynamicComponentTypeHandle(ComponentType.ReadOnly(st.TypeIndex));
            if (!HasRequiredColumn(manager, in chunk, in st) || !chunk.Has(ref handle))
            {
                WriteByte(ref data, 0);
                return;
            }

            WriteByte(ref data, 1);
            var buffer = chunk.GetUntypedBufferAccessor(ref handle);
            var length = buffer.GetBufferLength(row);
            WriteValue(ref data, length);
            if (length > 0)
                WriteBytes(ref data, buffer.GetUnsafeReadOnlyPtr(row), length * buffer.ElementSize);
        }

        private static void CaptureDynamicComponent(EntityManager manager, in ArchetypeChunk chunk, int row, in SnapshotType st, ref NativeList<byte> data)
        {
            if (!st.Valid || !HasRequiredColumn(manager, in chunk, in st))
            {
                WriteByte(ref data, 0);
                return;
            }

            var handle = manager.GetDynamicComponentTypeHandle(ComponentType.ReadOnly(st.TypeIndex));
            if (!chunk.Has(ref handle))
            {
                WriteByte(ref data, 0);
                return;
            }

            WriteByte(ref data, 1);
            if (st.IsEnableable)
            {
                var bits = chunk.GetEnableableBits(ref handle);
                WriteByte(ref data, BitAt(bits, row) ? (byte)1 : (byte)0);
            }

            if (!st.IsZeroSized && st.ElementSize > 0)
            {
                var col = chunk.GetDynamicComponentDataArrayReinterpret<byte>(ref handle, st.ElementSize);
                var origin = (byte*)NativeArrayUnsafeUtility.GetUnsafeReadOnlyPtr(col);
                WriteBytes(ref data, origin + (long)row * st.ElementSize, st.ElementSize);
            }
        }

        private static bool ReadDynamicComponent(EntityManager manager, in ArchetypeChunk chunk, int row, in SnapshotType st, ref SnapshotReader reader, bool apply, bool active = false)
        {
            if (!reader.TryReadFlag(out var present))
                return false;
            if (!present && !(apply && active))
                return true;
            if (!st.Valid || !HasRequiredColumn(manager, in chunk, in st))
                return false;

            var type = apply ? ComponentType.ReadWrite(st.TypeIndex) : ComponentType.ReadOnly(st.TypeIndex);
            var handle = manager.GetDynamicComponentTypeHandle(type);
            if (!present)
            {
                if (chunk.Has(ref handle)) chunk.SetComponentEnabled(ref handle, row, false);
                return true;
            }
            var enabled = false;
            if (!chunk.Has(ref handle) || (st.IsEnableable && !reader.TryReadFlag(out enabled)) ||
                !reader.TryTake(1, st.ElementSize, out var bytes))
                return false;
            if (!apply)
                return true;

            if (st.IsEnableable)
                chunk.SetComponentEnabled(ref handle, row, enabled);
            if (!st.IsZeroSized && st.ElementSize > 0)
            {
                var col = chunk.GetDynamicComponentDataArrayReinterpret<byte>(ref handle, st.ElementSize);
                var origin = (byte*)NativeArrayUnsafeUtility.GetUnsafePtr(col);
                UnsafeUtility.MemCpy(origin + (long)row * st.ElementSize, bytes, st.ElementSize);
            }
            return true;
        }

        private static bool ReadDynamicBuffer(EntityManager manager, in ArchetypeChunk chunk, int row, in SnapshotType st, ref SnapshotReader reader, bool apply, bool legacy = false)
        {
            if (!reader.TryReadFlag(out var present))
                return false;
            if (!st.Valid || !HasRequiredColumn(manager, in chunk, in st))
                return !present;

            var type = apply ? ComponentType.ReadWrite(st.TypeIndex) : ComponentType.ReadOnly(st.TypeIndex);
            var handle = manager.GetDynamicComponentTypeHandle(type);
            if (!present)
            {
                if (apply && chunk.Has(ref handle)) chunk.GetUntypedBufferAccessor(ref handle).ResizeUninitialized(row, 0);
                return true;
            }
            var stride = legacy && st.LegacyElementSize != 0 ? st.LegacyElementSize : st.ElementSize;
            if (!chunk.Has(ref handle) || !reader.TryRead(out int count) || !reader.TryTake(count, stride, out var bytes))
                return false;
            if (apply)
            {
                var buffer = chunk.GetUntypedBufferAccessor(ref handle);
                buffer.ResizeUninitialized(row, count);
                if (count == 0) return true;
                var target = (byte*)buffer.GetUnsafePtr(row);
                if (stride == st.ElementSize)
                    UnsafeUtility.MemCpy(target, bytes, (long)count * stride);
                else
                    for (var i = 0; i < count; i++)
                    {
                        var entry = target + (long)i * st.ElementSize;
                        UnsafeUtility.MemClear(entry, st.ElementSize);
                        UnsafeUtility.MemCpy(entry, bytes + (long)i * stride, stride);
                    }
            }
            return true;
        }

        private static int FindRow(NativeArray<Entity> entities, Entity target)
        {
            for (var i = 0; i < entities.Length; i++)
                if (entities[i] == target)
                    return i;
            return -1;
        }

        private static bool BitAt(global::Unity.Burst.Intrinsics.v128 bits, int row)
        {
            return row < 64
                ? ((bits.ULong0 >> row) & 1ul) != 0ul
                : ((bits.ULong1 >> (row - 64)) & 1ul) != 0ul;
        }

        private static void WriteByte(ref NativeList<byte> dst, byte value)
        {
            dst.Add(value);
        }

        private static void WriteValue(ref NativeList<byte> dst, int value)
        {
            dst.AddRange(&value, sizeof(int));
        }

        private static void WriteStruct<T>(ref NativeList<byte> dst, in T value) where T : unmanaged
        {
            fixed (T* p = &value)
                dst.AddRange(p, sizeof(T));
        }

        private static void WriteBytes(ref NativeList<byte> dst, void* src, int bytes)
        {
            dst.AddRange(src, bytes);
        }

        private struct SnapshotReader
        {
            private byte* _next;
            private readonly byte* _end;

            public SnapshotReader(byte* start, int length)
            {
                _next = start;
                _end = start + length;
            }

            public bool AtEnd => _next == _end;

            public int Left => (int)math.min(_end - _next, int.MaxValue);

            public bool TryReadFlag(out bool value)
            {
                var read = TryRead(out byte flag);
                value = flag == 1;
                return read && flag <= 1;
            }

            public bool TryRead<T>(out T value) where T : unmanaged
            {
                if (!TryTake(1, sizeof(T), out var bytes))
                {
                    value = default;
                    return false;
                }

                value = *(T*)bytes;
                return true;
            }

            public bool TryTake(int count, int elementSize, out byte* bytes)
            {
                var size = (long)count * elementSize;
                if (count < 0 || elementSize < 0 || size > _end - _next)
                {
                    bytes = null;
                    return false;
                }

                bytes = _next;
                _next += size;
                return true;
            }
        }
    }
}
#endif
