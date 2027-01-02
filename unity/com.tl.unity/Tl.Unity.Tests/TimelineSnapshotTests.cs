#pragma warning disable CS0618
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using NUnit.Framework;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;

namespace Tl.Unity.Tests
{
    [TestFixture]
    public unsafe class TimelineSnapshotTests
    {
        const ushort Loop = 1;
        const ushort Stomp = 2;

        IntPtr _memory;
        World _world;
        EntityManager _entities;
        Entity _library;
        Entity _row;
        SystemHandle _requests;
        SystemHandle _advance;
        TimelineSnapshotter _snapshotter;
        TimelineSnapshot _snapshot;

        [SetUp]
        public void SetUp()
        {
            _memory = Marshal.AllocHGlobal(2 * sizeof(global::Tl.LibraryTimeline));
            var timelines = (global::Tl.LibraryTimeline*)_memory;
            timelines[0] = new global::Tl.LibraryTimeline { Id = Loop, Loop = 1, Duration = 40 };
            timelines[1] = new global::Tl.LibraryTimeline { Id = Stomp, Channel = 1, Duration = 30 };
            var view = new global::Tl.LibraryView { Version = 1, TimelineCount = 2, Timelines = timelines };
            _world = new World("TlSnapshotTests");
            _entities = _world.EntityManager;
            _library = _entities.CreateEntity();
            _entities.AddComponentData(_library, new TimelineLibrary { View = view });
            _entities.AddComponentData(_library, new TimelineStep { Forward = true });
            _entities.AddComponentData(_library, new TlKeepHandovers());
            _row = _entities.CreateEntity(typeof(Playback), typeof(TimelineRequest));
            _requests = _world.CreateSystem<TimelineRequestSystem>();
            _advance = _world.CreateSystem<TimelineAdvanceSystem>();
            _snapshot = TimelineSnapshot.Create(Allocator.Persistent, 1024);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SnapshotterReleasesStorageOnceInEitherDisposalOrder(bool worldFirst)
        {
            Assert.IsTrue(_snapshotter.Capture(_entities, ref _snapshot));
            if (worldFirst) _world.Dispose();
            _snapshotter.Dispose();
            _snapshotter.Dispose();
            Assert.IsTrue(_snapshot.IsCreated);
            if (!worldFirst) Assert.IsTrue(_snapshotter.Restore(_entities, in _snapshot));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CompanionRestoreRejectsAnotherWorldEvenAfterReaderAndWorldDisposal(bool retire)
        {
            var libraryData = _entities.GetComponentData<TimelineLibrary>(_library);
            _entities.DestroyEntity(_row);
            Assert.IsTrue(_snapshotter.Capture(_entities, ref _snapshot));
            if (retire)
            {
                _snapshotter.Dispose();
                _world.Dispose();
            }
            using var replacement = new World("new owners");
            var manager = replacement.EntityManager;
            var library = manager.CreateEntity();
            manager.AddComponentData(library, libraryData);
            manager.AddComponentData(library, new TimelineStep { Forward = false });
            manager.AddComponentData(library, new TlKeepHandovers());
            var actor = manager.CreateEntity(typeof(Playback), typeof(TimelineRequest));
            var different = new TimelineCompanionOwners(manager, new[] { actor });
            var reader = default(TimelineSnapshotter);
            try
            {
                var changed = retire
                    ? _snapshotter.Restore(manager, in _snapshot, different)
                    : reader.Restore(manager, in _snapshot, different);
                Assert.IsFalse(manager.GetComponentData<TimelineStep>(library).Forward, "new manager clock overwritten");
                Assert.IsFalse(changed);
            }
            finally
            {
                reader.Dispose();
                _snapshotter.Dispose();
            }
        }

        [Test]
        public void ARecorderStaysBoundUntilDisposedAndRecaptureRebindsTheImage()
        {
            Assert.IsTrue(_snapshotter.Capture(_entities, ref _snapshot));
            using var next = new World("reuse");
            var manager = next.EntityManager;
            var library = manager.CreateEntity();
            manager.AddComponentData(library, _entities.GetComponentData<TimelineLibrary>(_library));
            manager.AddComponentData(library, new TimelineStep { Forward = false });
            var owners = new TimelineCompanionOwners(manager, Array.Empty<Entity>());
            Assert.IsFalse(_snapshotter.Capture(manager, ref _snapshot));
            Assert.IsFalse(_snapshotter.Restore(manager, in _snapshot));
            Assert.IsFalse(manager.GetComponentData<TimelineStep>(library).Forward);
            Assert.IsTrue(_snapshotter.Restore(_entities, in _snapshot, new TimelineCompanionOwners(_entities, new[] { _row })));
            _snapshotter.Dispose();
            try
            {
                Assert.IsTrue(_snapshotter.Capture(manager, ref _snapshot));
                manager.SetComponentData(library, new TimelineStep { Forward = true });
                Assert.IsTrue(_snapshotter.Restore(manager, in _snapshot, owners));
                Assert.IsFalse(manager.GetComponentData<TimelineStep>(library).Forward);
            }
            finally { _snapshotter.Dispose(); }
        }

        [Test]
        public void RawImportsStillReplayButCannotCaptureThroughAnotherImagesList()
        {
            var owners = new TimelineCompanionOwners(_entities, new[] { _row });
            Assert.IsTrue(_snapshotter.Capture(_entities, ref _snapshot));
            var detached = new TimelineSnapshot { Data = new NativeList<byte>(_snapshot.Length, Allocator.Persistent) };
            try
            {
                detached.Data.AddRange(_snapshot.Data.GetUnsafeReadOnlyPtr(), _snapshot.Length);
                _entities.SetComponentData(_library, new TimelineStep { Forward = false });
                var untracked = new TimelineSnapshot { Data = _snapshot.Data };
                Assert.IsFalse(_snapshotter.Capture(_entities, ref untracked));
                Assert.IsFalse(_snapshotter.Restore(_entities, in untracked, owners));
                Assert.IsFalse(_snapshotter.Restore(_entities, in detached, owners));
                Assert.IsFalse(_entities.GetComponentData<TimelineStep>(_library).Forward);
                Assert.IsTrue(_snapshotter.Restore(_entities, in detached));
                Assert.IsTrue(_entities.GetComponentData<TimelineStep>(_library).Forward);
                Assert.IsTrue(_snapshotter.Restore(_entities, in _snapshot, owners));
            }
            finally { detached.Dispose(); }
        }

        [Test]
        public void RewindWindowReusesItsReceiptEachFrame()
        {
            const int slots = 64;
            var ring = new TimelineSnapshot[slots];
            var owners = new TimelineCompanionOwners(_entities, new[] { _row });
            try
            {
                for (var frame = 0; frame < slots; ++frame)
                {
                    Assert.IsTrue(_snapshotter.Capture(_entities, ref ring[frame]));
                    Assert.IsTrue(_snapshotter.Restore(_entities, in ring[frame], owners));
                }
                long managed = 0;
                var success = true;
                for (int frame = 0; frame < slots * 8; frame++)
                {
                    int at = frame % slots;
                    long before = GC.GetAllocatedBytesForCurrentThread();
                    success &= _snapshotter.Capture(_entities, ref ring[at]);
                    success &= _snapshotter.Restore(_entities, in ring[at], owners);
                    managed += GC.GetAllocatedBytesForCurrentThread() - before;
                }
                Assert.IsTrue(success);
                Assert.AreEqual(0L, managed);
            }
            finally
            {
                for (int i = 0; i < ring.Length; i++) ring[i].Dispose();
            }
        }

        [Test]
        public void CopiedStorageNeedsItsOwnCaptureAndCannotGrantAuthorityToAnotherList()
        {
            var owners = new TimelineCompanionOwners(_entities, new[] { _row });
            Assert.IsTrue(_snapshotter.Capture(_entities, ref _snapshot));
            var copy = TimelineSnapshot.Create();
            try
            {
                copy.Data.AddRange(_snapshot.Data.GetUnsafeReadOnlyPtr(), _snapshot.Length);
                var swapped = _snapshot;
                swapped.Data = copy.Data;
                _entities.SetComponentData(_library, new TimelineStep { Forward = false });
                Assert.IsFalse(_snapshotter.Restore(_entities, in swapped, owners));
                Assert.IsFalse(_snapshotter.Capture(_entities, ref swapped));
                Assert.IsFalse(_entities.GetComponentData<TimelineStep>(_library).Forward);
                Assert.IsTrue(_snapshotter.Restore(_entities, in copy));
                Assert.IsTrue(_entities.GetComponentData<TimelineStep>(_library).Forward);
                Assert.IsTrue(_snapshotter.Capture(_entities, ref copy));
                Assert.IsTrue(_snapshotter.Restore(_entities, in copy, owners));
                Assert.IsTrue(_snapshotter.Restore(_entities, in _snapshot, owners));
            }
            finally { copy.Dispose(); }
        }

        [Test]
        public void RetireSnapshotThenAllocateAgainDoesNotReviveCaptureAuthority()
        {
            var owners = new TimelineCompanionOwners(_entities, new[] { _row });
            Assert.IsTrue(_snapshotter.Capture(_entities, ref _snapshot));
            var bytes = new byte[_snapshot.Length];
            for (int i = 0; i < bytes.Length; ++i) bytes[i] = _snapshot.Data[i];
            _snapshot.Dispose();
            _snapshot.Dispose();
            Assert.IsFalse(_snapshotter.Restore(_entities, in _snapshot, owners));
            _snapshot = TimelineSnapshot.Create();
            foreach (var value in bytes) _snapshot.Data.Add(value);
            _entities.SetComponentData(_library, new TimelineStep { Forward = false });
            Assert.IsFalse(_snapshotter.Restore(_entities, in _snapshot, owners));
            Assert.IsFalse(_entities.GetComponentData<TimelineStep>(_library).Forward);
            Assert.IsTrue(_snapshotter.Capture(_entities, ref _snapshot));
            _entities.SetComponentData(_library, new TimelineStep { Forward = true });
            Assert.IsTrue(_snapshotter.Restore(_entities, in _snapshot, owners));
            Assert.IsFalse(_entities.GetComponentData<TimelineStep>(_library).Forward);
        }

        [Test]
        public void CompanionAuthorityRequiresALocalCaptureWhileUnscopedRestoreAcceptsRawBytes()
        {
            var owners = new TimelineCompanionOwners(_entities, new[] { _row });
            Assert.IsTrue(_snapshotter.Capture(_entities, ref _snapshot));
            var reader = default(TimelineSnapshotter);
            var bytes = TimelineSnapshot.Create();
            try
            {
                bytes.Data.AddRange(_snapshot.Data.GetUnsafeReadOnlyPtr(), _snapshot.Length);
                _entities.SetComponentData(_library, new TimelineStep { Forward = false });
                Assert.IsFalse(reader.Restore(_entities, in bytes, owners));
                Assert.IsFalse(_entities.GetComponentData<TimelineStep>(_library).Forward);
                Assert.IsTrue(reader.Restore(_entities, in _snapshot, owners));
                Assert.IsTrue(_entities.GetComponentData<TimelineStep>(_library).Forward);
                _entities.SetComponentData(_library, new TimelineStep { Forward = false });
                Assert.IsTrue(reader.Restore(_entities, in bytes));
                Assert.IsTrue(_entities.GetComponentData<TimelineStep>(_library).Forward);
            }
            finally
            {
                bytes.Dispose();
                reader.Dispose();
            }
        }

        [Test]
        public void CompanionAuthorityExpiresWithTheWorldAndRejectsOtherManagers()
        {
            var owners = new TimelineCompanionOwners(_entities, new[] { _row });
            Assert.IsTrue(_snapshotter.Capture(_entities, ref _snapshot));
            Assert.IsTrue(_snapshotter.Restore(_entities, in _snapshot, owners));
            Assert.IsFalse(_snapshotter.Restore(_entities, in _snapshot, (TimelineCompanionOwners)null));
            using var replacement = new World("new owners");
            var manager = replacement.EntityManager;
            var actor = manager.CreateEntity(typeof(Playback), typeof(TimelineRequest));
            var different = new TimelineCompanionOwners(manager, new[] { actor });
            Assert.IsFalse(_snapshotter.Restore(_entities, in _snapshot, different));
            Assert.IsFalse(_snapshotter.Restore(manager, in _snapshot, different));
            _world.Dispose();
            Assert.IsFalse(_snapshotter.Restore(_entities, in _snapshot, owners));
            _snapshotter.Dispose();
            Assert.IsFalse(_snapshotter.Restore(manager, in _snapshot, owners));
            Assert.IsTrue(manager.Exists(actor));
        }

        [TearDown]
        public void TearDown()
        {
            _snapshotter.Dispose();
            _snapshot.Dispose();
            if (_world != null && _world.IsCreated) _world.Dispose();
            _world = null;
            if (_memory != IntPtr.Zero) Marshal.FreeHGlobal(_memory);
            _memory = IntPtr.Zero;
        }

        void StepOnce()
        {
            _requests.Update(_world.Unmanaged);
            _advance.Update(_world.Unmanaged);
            _entities.CompleteAllTrackedJobs();
        }

        List<Playback[]> RunTicks(int count)
        {
            var trace = new List<Playback[]>(count);
            for (var i = 0; i < count; i++)
            {
                StepOnce();
                trace.Add(_entities.GetBuffer<Playback>(_row).AsNativeArray().ToArray());
            }
            return trace;
        }

        [Test]
        public void EveryTruncatedSnapshotLeavesLiveStateUntouched()
        {
            _entities.AddComponentData(_library, new TimelineKindClock { Now = 11 });
            _entities.AddComponentData(_library, new TimelineDense { Clock = 12 });
            _entities.AddBuffer<ClosedPlayback>(_library);
            _entities.GetBuffer<Playback>(_row).Add(new Playback { Timeline = Loop, Tick = 13 });
            Assert.IsTrue(_snapshotter.Capture(_entities, ref _snapshot));

            _entities.SetComponentData(_library, new TimelineStep { Forward = false });
            _entities.SetComponentData(_library, new TimelineKindClock { Now = 21 });
            _entities.SetComponentData(_library, new TimelineDense { Clock = 22 });
            _entities.GetBuffer<ClosedPlayback>(_library).Add(new ClosedPlayback { Slot = 3 });
            var livePlaybacks = _entities.GetBuffer<Playback>(_row);
            livePlaybacks[0] = new Playback { Timeline = Stomp, Tick = 23 };

            for (var length = _snapshot.Length - 1; length >= 0; length--)
            {
                _snapshot.Data.ResizeUninitialized(length);
                Assert.IsFalse(_snapshotter.Restore(_entities, in _snapshot), "Length " + length);
                Assert.IsFalse(_entities.GetComponentData<TimelineStep>(_library).Forward);
                Assert.AreEqual(21, _entities.GetComponentData<TimelineKindClock>(_library).Now);
                Assert.AreEqual(22, _entities.GetComponentData<TimelineDense>(_library).Clock);
                Assert.AreEqual(3, _entities.GetBuffer<ClosedPlayback>(_library)[0].Slot);
                Assert.AreEqual(23, _entities.GetBuffer<Playback>(_row)[0].Tick);
            }
        }

        [Test]
        public void SnapshotWithTrailingBytesLeavesLiveStateUntouched()
        {
            Assert.IsTrue(_snapshotter.Capture(_entities, ref _snapshot));
            _entities.SetComponentData(_library, new TimelineStep { Forward = false });
            _snapshot.Data.Add(0);

            Assert.IsFalse(_snapshotter.Restore(_entities, in _snapshot));
            Assert.IsFalse(_entities.GetComponentData<TimelineStep>(_library).Forward);
        }

        [TestCase(typeof(Playback))]
        [TestCase(typeof(TimelineRequest))]
        public void SnapshotWithMissingDestinationComponentLeavesLiveStateUntouched(Type component)
        {
            Assert.IsTrue(_snapshotter.Capture(_entities, ref _snapshot));
            _entities.SetComponentData(_library, new TimelineStep { Forward = false });
            _entities.RemoveComponent(_row, ComponentType.ReadWrite(component));

            Assert.IsFalse(_snapshotter.Restore(_entities, in _snapshot));
            Assert.IsFalse(_entities.GetComponentData<TimelineStep>(_library).Forward);
        }

        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        [TestCase(8)]
        public void SnapshotRestoresTheKeyAndPredecessorAfterAKeyedStop(int format)
        {
            var timelines = (global::Tl.LibraryTimeline*)_memory;
            timelines[1].Duration = 4;
            timelines[1].Next = Loop;
            var library = _entities.GetComponentData<TimelineLibrary>(_library);
            library.Generation = 7;
            _entities.SetComponentData(_library, library);
            _entities.GetBuffer<TimelineRequest>(_row).Start(Stomp, 0, 512);
            RunTicks(4);
            Assert.AreEqual(Loop, _entities.GetBuffer<Playback>(_row)[0].Timeline);
            Assert.AreEqual(0, _entities.GetBuffer<Playback>(_row)[0].Tick);
            Assert.IsTrue(_snapshotter.Capture(_entities, ref _snapshot));
            var data = (byte*)_snapshot.Data.GetUnsafePtr();
            Assert.AreEqual(8, *(ushort*)(data + sizeof(uint)));
            if (format < 7) WriteRawSideState(format);
            else *(ushort*)(data + sizeof(uint)) = (ushort)format;

            _entities.SetComponentData(_library, new TimelineStep { Forward = false });
            var expected = RunTicks(5);
            Assert.AreEqual(Stomp, expected[0][0].Timeline);
            Assert.AreEqual(3, expected[0][0].Tick);

            _entities.GetBuffer<TimelineRequest>(_row).StopInstance(512);
            StepOnce();
            Assert.AreEqual(0, _entities.GetBuffer<Playback>(_row).Length);
            Assert.IsTrue(_snapshotter.Restore(_entities, in _snapshot));

            var state = _entities.GetBuffer<PlaybackSideState>(_row);
            Assert.AreEqual(1, state.Length);
            Assert.AreEqual(512u, state[0].InstanceKey);
            _entities.SetComponentData(_library, new TimelineStep { Forward = false });
            var actual = RunTicks(5);
            for (var tick = 0; tick < expected.Count; tick++) CollectionAssert.AreEqual(expected[tick], actual[tick]);
        }

        [Test]
        public void AFormatSixHeaderWithFormatSevenSidesIsRejectedWithoutMutation()
        {
            var timelines = (global::Tl.LibraryTimeline*)_memory;
            timelines[1].Duration = 4;
            timelines[1].Next = Loop;
            _entities.GetBuffer<TimelineRequest>(_row).Start(Stomp, 0, 512);
            RunTicks(4);
            Assert.IsTrue(_snapshotter.Capture(_entities, ref _snapshot));
            *(ushort*)((byte*)_snapshot.Data.GetUnsafePtr() + sizeof(uint)) = 6;
            _entities.SetComponentData(_library, new TimelineStep { Forward = false });
            var before = _entities.GetBuffer<Playback>(_row).AsNativeArray().ToArray();
            Assert.IsFalse(_snapshotter.Restore(_entities, in _snapshot));
            Assert.IsFalse(_entities.GetComponentData<TimelineStep>(_library).Forward);
            Assert.AreEqual(512u, _entities.GetBuffer<PlaybackSideState>(_row, true)[0].InstanceKey);
            CollectionAssert.AreEqual(before, _entities.GetBuffer<Playback>(_row).AsNativeArray().ToArray());
        }

        [Test]
        public void AFormatFiveRestoreOfACloneBindsTheCopiedReturnPointToTheCloneRow()
        {
            var timelines = (global::Tl.LibraryTimeline*)_memory;
            timelines[1].Duration = 4;
            timelines[1].Next = Loop;
            var library = _entities.GetComponentData<TimelineLibrary>(_library);
            library.Generation = 7;
            _entities.SetComponentData(_library, library);
            _entities.GetBuffer<TimelineRequest>(_row).Start(Stomp, 0, 512);
            RunTicks(4);
            var clone = _entities.Instantiate(_row);
            _entities.DestroyEntity(_row);
            _row = clone;
            Assert.AreEqual(Stomp, _entities.GetBuffer<PlaybackSideState>(_row, true)[0].History.Predecessor);
            Assert.IsTrue(_snapshotter.Capture(_entities, ref _snapshot));
            WriteRawSideState(5);

            _entities.SetComponentData(_library, new TimelineStep { Forward = false });
            StepOnce();
            Assert.AreEqual(Loop, _entities.GetBuffer<Playback>(_row)[0].Timeline);
            Assert.AreEqual(39, _entities.GetBuffer<Playback>(_row)[0].Tick);

            Assert.IsTrue(_snapshotter.Restore(_entities, in _snapshot));
            _entities.SetComponentData(_library, new TimelineStep { Forward = false });
            StepOnce();
            Assert.AreEqual(Stomp, _entities.GetBuffer<Playback>(_row)[0].Timeline);
            Assert.AreEqual(3, _entities.GetBuffer<Playback>(_row)[0].Tick);
            Assert.AreEqual(512u, _entities.GetBuffer<PlaybackSideState>(_row, true)[0].InstanceKey);
        }

        void WriteRawSideState(int format)
        {
            const int headerBytes = 48, sideImageBytes = 59;
            const int rowFlags = 7, lengths = 3;
            var sideOffset = headerBytes + sizeof(Entity) + rowFlags + lengths * sizeof(int) + sizeof(Playback);
            var current = (byte*)_snapshot.Data.GetUnsafeReadOnlyPtr();
            Assert.AreEqual(512u, *(uint*)(current + sideOffset));
            var state = _entities.GetBuffer<PlaybackSideState>(_row, true)[0];
            var raw = (byte*)&state;
            *(int*)(raw + 20) = 0;
            *(int*)(raw + 36) = 0;
            var legacy = TimelineSnapshot.Create(Allocator.Persistent, _snapshot.Length + sizeof(PlaybackSideState) - sideImageBytes);
            legacy.Data.AddRange(current, sideOffset);
            legacy.Data.AddRange(raw, sizeof(PlaybackSideState));
            var tail = sideOffset + sideImageBytes;
            legacy.Data.AddRange(current + tail, _snapshot.Length - tail);
            *(ushort*)((byte*)legacy.Data.GetUnsafePtr() + sizeof(uint)) = (ushort)format;
            _snapshot.Dispose();
            _snapshot = legacy;
        }

        [Test]
        public void ADirectAdvanceInitializerWithAGenerationMatchesTheScheduledPath()
        {
            var timelines = (global::Tl.LibraryTimeline*)_memory;
            timelines[1].Duration = 4;
            timelines[1].Next = Loop;
            var library = _entities.GetComponentData<TimelineLibrary>(_library);
            library.Generation = 7;
            _entities.SetComponentData(_library, library);
            _entities.AddBuffer<PlaybackSideState>(_row);
            var direct = _entities.CreateEntity(typeof(Playback), typeof(PlaybackSideState), typeof(Disabled));
            var initial = new Playback { Timeline = Stomp, Tick = 3, Channel = 1 };
            _entities.GetBuffer<Playback>(_row).Add(initial);
            _entities.GetBuffer<Playback>(direct).Add(initial);
            using var builder = new EntityQueryBuilder(Allocator.Temp).WithAll<Playback, Disabled>()
                .WithOptions(EntityQueryOptions.IncludeDisabledEntities);
            using var query = builder.Build(_entities);
            for (var step = 0; step < 3; step++)
            {
                var backward = step != 0;
                _entities.SetComponentData(_library, new TimelineStep { Forward = !backward });
                _advance.Update(_world.Unmanaged);
                _entities.CompleteAllTrackedJobs();
                new TimelineAdvanceJob
                {
                    View = library.View,
                    PlaybackHandle = _entities.GetBufferTypeHandle<Playback>(false),
                    SideHandle = _entities.GetBufferTypeHandle<PlaybackSideState>(false),
                    Generation = library.Generation,
                    Backward = backward,
                    Handovers = true,
                }.Run(query);
                var playback = _entities.GetBuffer<Playback>(direct, true)[0];
                Assert.AreEqual(_entities.GetBuffer<Playback>(_row, true)[0], playback);
                Assert.AreEqual(backward ? Stomp : Loop, playback.Timeline);
                Assert.AreEqual(backward ? 4 - step : 0, playback.Tick);
            }
        }

        [Test]
        public void KindFreeSnapshotAndRestoreMatchFirstRunBitForBitWithZeroWarmAllocations()
        {
            var requests = _entities.GetBuffer<TimelineRequest>(_row);
            requests.Start(Loop);
            requests.Start(Stomp, 4);

            RunTicks(12);
            Assert.IsTrue(_snapshotter.Capture(_entities, ref _snapshot));
            var expected = RunTicks(25);

            Assert.IsTrue(_snapshotter.Restore(_entities, in _snapshot));
            var actual = RunTicks(25);

            Assert.AreEqual(expected.Count, actual.Count);
            for (var i = 0; i < expected.Count; i++)
            {
                Assert.AreEqual(expected[i].Length, actual[i].Length, "Tick " + i + " slot count");
                for (var s = 0; s < expected[i].Length; s++)
                    Assert.AreEqual(expected[i][s], actual[i][s], "Tick " + i + " slot " + s);
            }

            long warmAllocated = 0;
            var allOk = true;
            for (var i = 0; i < 10; i++)
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                var capOk = _snapshotter.Capture(_entities, ref _snapshot);
                StepOnce();
                var resOk = _snapshotter.Restore(_entities, in _snapshot);
                StepOnce();
                warmAllocated += GC.GetAllocatedBytesForCurrentThread() - before;
                allOk &= capOk && resOk;
            }
            Assert.IsTrue(allOk);
            Assert.AreEqual(0L, warmAllocated, "Warm Capture, Restore, and step allocate zero managed bytes");
        }
    }

    [TestFixture]
    public class CleanupResidueTests
    {
        public struct Live : IComponentData
        {
            public int Value;
        }

        public struct OtherCleanup : ICleanupComponentData
        {
            public int Value;
        }

        public struct CleanupGroup : ICleanupSharedComponentData, IEquatable<CleanupGroup>
        {
            public int Value;
            public bool Equals(CleanupGroup other) => Value == other.Value;
            public override bool Equals(object obj) => obj is CleanupGroup other && Equals(other);
            public override int GetHashCode() => Value;
        }

        public struct Gate : IComponentData, IEnableableComponent
        {
            public int Value;
        }

        static void Fill(EntityManager manager, Entity entity, int seed)
        {
            var runs = manager.GetBuffer<TlPickedRun>(entity);
            for (var i = 0; i < 3; i++)
                runs.Add(new TlPickedRun { Actor = entity, Pick = seed + i, Timeline = (ushort)(seed + i + 1),
                    OwnerKey = (uint)(seed * 10 + i), Key = (uint)(seed * 100 + i) });
        }

        static void HasRuns(EntityManager manager, Entity entity, int seed)
        {
            Assert.IsTrue(manager.Exists(entity));
            Assert.IsTrue(manager.HasBuffer<TlPickedRun>(entity));
            var runs = manager.GetBuffer<TlPickedRun>(entity, true);
            Assert.AreEqual(3, runs.Length);
            for (var i = 0; i < 3; i++)
            {
                Assert.AreEqual(entity, runs[i].Actor);
                Assert.AreEqual(seed + i, runs[i].Pick);
                Assert.AreEqual((ushort)(seed + i + 1), runs[i].Timeline);
                Assert.AreEqual((uint)(seed * 10 + i), runs[i].OwnerKey);
                Assert.AreEqual((uint)(seed * 100 + i), runs[i].Key);
            }
        }

        static void AssertReplacement(EntityManager manager, Entity previous, Entity replacement)
        {
            Assert.IsFalse(manager.Exists(previous));
            Assert.IsTrue(manager.Exists(replacement));
            Assert.AreNotEqual(previous, replacement);
            Assert.IsFalse(manager.HasBuffer<TlPickedRun>(replacement));
            Assert.IsFalse(manager.HasComponent<OtherCleanup>(replacement));
            Assert.IsFalse(manager.HasComponent<CleanupGroup>(replacement));
#if TL_STANDIN
            Assert.AreEqual(previous.Index, replacement.Index);
            Assert.AreEqual(unchecked(previous.Version + 1), replacement.Version);
#else
            if (previous.Index == replacement.Index) Assert.AreNotEqual(previous.Version, replacement.Version);
#endif
            manager.AddBuffer<TlPickedRun>(replacement);
            Fill(manager, replacement, 81);
            HasRuns(manager, replacement, 81);
            Assert.IsTrue(manager.RemoveComponent<TlPickedRun>(replacement));
            Assert.IsTrue(manager.Exists(replacement), "the recycled generation must not inherit the previous grave");
            Assert.IsFalse(manager.HasBuffer<TlPickedRun>(replacement));
            Assert.IsFalse(manager.Exists(previous));
        }

        static void Recycled(EntityManager manager, Entity previous)
        {
            Assert.IsFalse(manager.Exists(previous));
            AssertReplacement(manager, previous, manager.CreateEntity());
        }

        static void RecycledPair(EntityManager manager, Entity a, Entity b)
        {
            Assert.IsFalse(manager.Exists(a));
            Assert.IsFalse(manager.Exists(b));
            var one = manager.CreateEntity();
            var two = manager.CreateEntity();
            Assert.AreNotEqual(one, two);
#if TL_STANDIN
            if (one.Index == a.Index)
            {
                AssertReplacement(manager, a, one);
                AssertReplacement(manager, b, two);
            }
            else
            {
                AssertReplacement(manager, b, one);
                AssertReplacement(manager, a, two);
            }
#else
            Assert.IsTrue(manager.Exists(one));
            Assert.IsTrue(manager.Exists(two));
            Assert.IsFalse(manager.Exists(a));
            Assert.IsFalse(manager.Exists(b));
#endif
        }

        [Test]
        public void DestroyedPickedRunOwnerDiesWhenLastCleanupBufferIsRemoved()
        {
            using var world = new World("Picked route residue");
            var manager = world.EntityManager;
            var owner = manager.CreateEntity(typeof(Live), typeof(TlPickedRun));
            manager.SetComponentData(owner, new Live { Value = 42 });
            Fill(manager, owner, 11);

            manager.DestroyEntity(owner);
            Assert.IsFalse(manager.HasComponent<Live>(owner));
            HasRuns(manager, owner, 11);
            manager.DestroyEntity(owner);
            HasRuns(manager, owner, 11);

            Assert.IsTrue(manager.RemoveComponent<TlPickedRun>(owner));
            Assert.IsFalse(manager.Exists(owner), "last cleanup must finalize the previously destroyed owner");
            Recycled(manager, owner);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DestroyedEntityWaitsForBothCleanupKinds(bool bufferFirst)
        {
            using var world = new World("Two cleanup kinds");
            var manager = world.EntityManager;
            var owner = manager.CreateEntity(typeof(Live), typeof(TlPickedRun), typeof(OtherCleanup));
            Fill(manager, owner, 17);
            manager.SetComponentData(owner, new OtherCleanup { Value = 23 });

            manager.DestroyEntity(owner);
            Assert.IsFalse(manager.HasComponent<Live>(owner));
            HasRuns(manager, owner, 17);
            Assert.AreEqual(23, manager.GetComponentData<OtherCleanup>(owner).Value);

            if (bufferFirst)
            {
                Assert.IsTrue(manager.RemoveComponent<TlPickedRun>(owner));
                Assert.IsTrue(manager.Exists(owner));
                Assert.IsFalse(manager.HasBuffer<TlPickedRun>(owner));
                Assert.AreEqual(23, manager.GetComponentData<OtherCleanup>(owner).Value);
                manager.DestroyEntity(owner);
                Assert.IsTrue(manager.Exists(owner));
                Assert.AreEqual(23, manager.GetComponentData<OtherCleanup>(owner).Value);
                Assert.IsTrue(manager.RemoveComponent<OtherCleanup>(owner));
            }
            else
            {
                Assert.IsTrue(manager.RemoveComponent<OtherCleanup>(owner));
                Assert.IsFalse(manager.HasComponent<OtherCleanup>(owner));
                HasRuns(manager, owner, 17);
                manager.DestroyEntity(owner);
                HasRuns(manager, owner, 17);
                Assert.IsTrue(manager.RemoveComponent<TlPickedRun>(owner));
            }

            Assert.IsFalse(manager.Exists(owner), "only the final cleanup removal completes destruction");
            Recycled(manager, owner);
        }

        [Test]
        public void WholeCleanupQueryFinalizesOnlyDestroyedRows()
        {
            using var world = new World("Mixed cleanup rows");
            var manager = world.EntityManager;
            var a = manager.CreateEntity(typeof(TlPickedRun));
            var liveA = manager.CreateEntity(typeof(TlPickedRun));
            var b = manager.CreateEntity(typeof(TlPickedRun));
            var liveB = manager.CreateEntity(typeof(TlPickedRun));
            Fill(manager, a, 31);
            Fill(manager, liveA, 32);
            Fill(manager, b, 33);
            Fill(manager, liveB, 34);

            manager.DestroyEntity(a);
            manager.DestroyEntity(b);
            HasRuns(manager, a, 31);
            HasRuns(manager, liveA, 32);
            HasRuns(manager, b, 33);
            HasRuns(manager, liveB, 34);
#if TL_STANDIN
            var chunk = manager.GetChunk(a);
            Assert.AreEqual(4, chunk.Count);
            Assert.AreEqual(chunk, manager.GetChunk(liveA));
            Assert.AreEqual(chunk, manager.GetChunk(b));
            Assert.AreEqual(chunk, manager.GetChunk(liveB));
#endif
            using var query = manager.CreateEntityQuery(ComponentType.ReadOnly<TlPickedRun>());
            Assert.AreEqual(4, query.CalculateEntityCount());
            Assert.AreEqual(4, query.CalculateEntityCountWithoutFiltering());
            manager.RemoveComponent<TlPickedRun>(query);
            Assert.AreEqual(0, query.CalculateEntityCount());

            Assert.IsTrue(manager.Exists(liveA));
            Assert.IsTrue(manager.Exists(liveB));
            Assert.IsFalse(manager.HasBuffer<TlPickedRun>(liveA));
            Assert.IsFalse(manager.HasBuffer<TlPickedRun>(liveB));
            Assert.IsFalse(manager.Exists(a), "first destroyed row in whole-chunk removal");
            Assert.IsFalse(manager.Exists(b), "second destroyed row in whole-chunk removal");
            RecycledPair(manager, a, b);
        }

        static Entity Grouped(EntityManager manager, int group, int seed)
        {
            var entity = manager.CreateEntity(typeof(CleanupGroup), typeof(TlPickedRun), typeof(Live));
            manager.SetSharedComponent(entity, new CleanupGroup { Value = group });
            manager.SetComponentData(entity, new Live { Value = seed });
            Fill(manager, entity, seed);
            return entity;
        }

        [Test]
        public void SharedFilteredCleanupQueryFinalizesOnlySelectedResidues()
        {
            using var world = new World("Filtered cleanup groups");
            var manager = world.EntityManager;
            var a = Grouped(manager, 7, 41);
            var live = Grouped(manager, 7, 42);
            var b = Grouped(manager, 7, 43);
            var other = Grouped(manager, 9, 44);
            Assert.IsTrue(manager.RemoveComponent<Live>(live));

            manager.DestroyEntity(a);
            manager.DestroyEntity(b);
            manager.DestroyEntity(other);
            HasRuns(manager, a, 41);
            HasRuns(manager, live, 42);
            HasRuns(manager, b, 43);
            HasRuns(manager, other, 44);
            Assert.AreEqual(7, manager.GetSharedComponent<CleanupGroup>(a).Value);
            Assert.AreEqual(7, manager.GetSharedComponent<CleanupGroup>(live).Value);
            Assert.AreEqual(7, manager.GetSharedComponent<CleanupGroup>(b).Value);
            Assert.AreEqual(9, manager.GetSharedComponent<CleanupGroup>(other).Value);
#if TL_STANDIN
            Assert.AreEqual(3, manager.GetChunk(a).Count);
            Assert.AreEqual(manager.GetChunk(a), manager.GetChunk(live));
            Assert.AreEqual(manager.GetChunk(a), manager.GetChunk(b));
            Assert.AreNotEqual(manager.GetChunk(a), manager.GetChunk(other));
#endif

            using (var bufferQuery = manager.CreateEntityQuery(ComponentType.ReadOnly<CleanupGroup>(), ComponentType.ReadOnly<TlPickedRun>()))
            {
                bufferQuery.SetSharedComponentFilter(new CleanupGroup { Value = 7 });
                Assert.IsTrue(bufferQuery.HasFilter());
                Assert.AreEqual(4, bufferQuery.CalculateEntityCountWithoutFiltering());
                Assert.AreEqual(3, bufferQuery.CalculateEntityCount());
                manager.RemoveComponent<TlPickedRun>(bufferQuery);
                Assert.AreEqual(0, bufferQuery.CalculateEntityCount());
                Assert.AreEqual(1, bufferQuery.CalculateEntityCountWithoutFiltering());
            }

            foreach (var entity in new[] { a, live, b })
            {
                Assert.IsTrue(manager.Exists(entity));
                Assert.IsFalse(manager.HasBuffer<TlPickedRun>(entity));
                Assert.AreEqual(7, manager.GetSharedComponent<CleanupGroup>(entity).Value);
            }
            HasRuns(manager, other, 44);

            using (var lastQuery = manager.CreateEntityQuery(ComponentType.ReadOnly<CleanupGroup>()))
            {
                lastQuery.SetSharedComponentFilter(new CleanupGroup { Value = 7 });
                Assert.IsTrue(lastQuery.HasFilter());
                Assert.AreEqual(4, lastQuery.CalculateEntityCountWithoutFiltering());
                Assert.AreEqual(3, lastQuery.CalculateEntityCount());
                manager.RemoveComponent<CleanupGroup>(lastQuery);
                Assert.AreEqual(0, lastQuery.CalculateEntityCount());
                Assert.AreEqual(1, lastQuery.CalculateEntityCountWithoutFiltering());
            }

            Assert.IsTrue(manager.Exists(live));
            Assert.IsFalse(manager.HasComponent<CleanupGroup>(live));
            HasRuns(manager, other, 44);
            Assert.AreEqual(9, manager.GetSharedComponent<CleanupGroup>(other).Value);
            Assert.IsFalse(manager.Exists(a), "selected destroyed row");
            Assert.IsFalse(manager.Exists(b), "second selected destroyed row");
            RecycledPair(manager, a, b);

            Assert.IsTrue(manager.RemoveComponent<CleanupGroup>(other));
            HasRuns(manager, other, 44);
            Assert.IsTrue(manager.RemoveComponent<TlPickedRun>(other));
            Recycled(manager, other);
        }

        [Test]
        public void CleanupSharedOnlyResidueSurvivesDestroyUntilRemoval()
        {
            using var world = new World("Shared-only cleanup");
            var manager = world.EntityManager;
            var entity = manager.CreateEntity(typeof(Live), typeof(CleanupGroup));
            manager.SetSharedComponent(entity, new CleanupGroup { Value = 51 });
            manager.SetComponentData(entity, new Live { Value = 52 });

            manager.DestroyEntity(entity);
            Assert.IsTrue(manager.Exists(entity), "cleanup shared data must retain the destroyed entity");
            Assert.IsFalse(manager.HasComponent<Live>(entity));
            Assert.AreEqual(51, manager.GetSharedComponent<CleanupGroup>(entity).Value);
            manager.DestroyEntity(entity);
            Assert.IsTrue(manager.Exists(entity));
            Assert.AreEqual(51, manager.GetSharedComponent<CleanupGroup>(entity).Value);
            Assert.IsTrue(manager.RemoveComponent<CleanupGroup>(entity));
            Recycled(manager, entity);
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void AddingAComponentSetUsesTheOriginalQuery(bool filtered, bool bufferFirst)
        {
            using var world = new World("Add a set to the matching rows");
            var manager = world.EntityManager;
            var absent = manager.CreateEntity();
            var excluded = manager.CreateEntity(typeof(Gate), typeof(Live));
            manager.SetComponentData(excluded, new Live { Value = 17 });
            var kept = manager.CreateEntity(typeof(Gate), typeof(TlPickedRun));
            Fill(manager, kept, 61);
            var rows = new Entity[130];
            for (var i = 0; i < rows.Length; i++)
            {
                rows[i] = manager.CreateEntity(typeof(Gate));
                manager.SetComponentData(rows[i], new Gate { Value = i + 1 });
                if (filtered && (i & 1) != 0) manager.SetComponentEnabled<Gate>(rows[i], false);
            }

            using var builder = new EntityQueryBuilder(Allocator.Temp).WithAll<Gate>().WithNone<Live>();
            using var query = builder.Build(manager);
            Assert.AreEqual(1 + (filtered ? rows.Length / 2 : rows.Length), query.CalculateEntityCount());
            var live = ComponentType.ReadWrite<Live>();
            var runs = ComponentType.ReadWrite<TlPickedRun>();
            var types = bufferFirst ? new ComponentTypeSet(runs, live) : new ComponentTypeSet(live, runs);
            manager.AddComponent(query, types);
            Assert.AreEqual(0, query.CalculateEntityCount());
            manager.AddComponent(query, types);

            Assert.IsFalse(manager.HasComponent<Live>(absent));
            Assert.IsFalse(manager.HasBuffer<TlPickedRun>(absent));
            Assert.AreEqual(17, manager.GetComponentData<Live>(excluded).Value);
            Assert.IsFalse(manager.HasBuffer<TlPickedRun>(excluded));
            Assert.IsTrue(manager.HasComponent<Live>(kept));
            HasRuns(manager, kept, 61);
            for (var i = 0; i < rows.Length; i++)
            {
                var selected = !filtered || (i & 1) == 0;
                var row = rows[i];
                Assert.AreEqual(i + 1, manager.GetComponentData<Gate>(row).Value);
                Assert.AreEqual(selected, manager.IsComponentEnabled<Gate>(row));
                Assert.AreEqual(selected, manager.HasComponent<Live>(row));
                Assert.AreEqual(selected, manager.HasBuffer<TlPickedRun>(row));
                if (!selected) continue;
                Assert.AreEqual(0, manager.GetComponentData<Live>(row).Value);
                Assert.AreEqual(0, manager.GetBuffer<TlPickedRun>(row, true).Length);
            }
        }

        [Test]
        public void EnabledFilteredCleanupRemovalLeavesLiveRowsAndUnselectedBuffer()
        {
            using var world = new World("Partial live cleanup query");
            var manager = world.EntityManager;
            var selected = manager.CreateEntity(typeof(TlPickedRun), typeof(Gate));
            var excluded = manager.CreateEntity(typeof(TlPickedRun), typeof(Gate));
            Fill(manager, selected, 61);
            Fill(manager, excluded, 62);
            manager.SetComponentData(selected, new Gate { Value = 63 });
            manager.SetComponentData(excluded, new Gate { Value = 64 });
            manager.SetComponentEnabled<Gate>(excluded, false);
#if TL_STANDIN
            Assert.AreEqual(2, manager.GetChunk(selected).Count);
            Assert.AreEqual(manager.GetChunk(selected), manager.GetChunk(excluded));
#endif
            using var query = manager.CreateEntityQuery(ComponentType.ReadOnly<TlPickedRun>(), ComponentType.ReadOnly<Gate>());
            Assert.AreEqual(2, query.CalculateEntityCountWithoutFiltering());
            Assert.AreEqual(1, query.CalculateEntityCount());
            manager.RemoveComponent<TlPickedRun>(query);
            Assert.AreEqual(0, query.CalculateEntityCount());
            Assert.AreEqual(1, query.CalculateEntityCountWithoutFiltering());

            Assert.IsTrue(manager.Exists(selected));
            Assert.IsFalse(manager.HasBuffer<TlPickedRun>(selected));
            Assert.IsTrue(manager.IsComponentEnabled<Gate>(selected));
            Assert.AreEqual(63, manager.GetComponentData<Gate>(selected).Value);
            HasRuns(manager, excluded, 62);
            Assert.IsFalse(manager.IsComponentEnabled<Gate>(excluded));
            Assert.AreEqual(64, manager.GetComponentData<Gate>(excluded).Value);
            manager.DestroyEntity(selected);
            Recycled(manager, selected);
        }

        [Test]
        public void RemovingLastCleanupBeforeDestroyLeavesLiveEntityAndOrdinaryDestroyRecycles()
        {
            using var world = new World("Live cleanup is not a grave");
            var manager = world.EntityManager;
            var entity = manager.CreateEntity(typeof(TlPickedRun));
            Fill(manager, entity, 71);
            Assert.IsTrue(manager.RemoveComponent<TlPickedRun>(entity));
            Assert.IsTrue(manager.Exists(entity));
            Assert.IsFalse(manager.HasBuffer<TlPickedRun>(entity));
            manager.DestroyEntity(entity);
            Recycled(manager, entity);

            var ordinary = manager.CreateEntity(typeof(Live));
            manager.SetComponentData(ordinary, new Live { Value = 72 });
            manager.DestroyEntity(ordinary);
            Recycled(manager, ordinary);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ReattachedComponentDelaysFinalCleanupUntilRemoved(bool bulk)
        {
            using var world = new World("Reattached component on cleanup residue");
            var manager = world.EntityManager;
            var owner = manager.CreateEntity(typeof(Live), typeof(TlPickedRun));
            Fill(manager, owner, 12);
            manager.DestroyEntity(owner);
            Assert.IsFalse(manager.HasComponent<Live>(owner));
            HasRuns(manager, owner, 12);

            Assert.IsTrue(manager.AddComponentData(owner, new Live { Value = 43 }));
            Assert.IsTrue(manager.RemoveComponent<TlPickedRun>(owner));
            Assert.IsTrue(manager.Exists(owner), "An explicit component still remains on the destroyed row");
            Assert.AreEqual(43, manager.GetComponentData<Live>(owner).Value);
            var ordinary = manager.CreateEntity(typeof(Live));
            manager.SetComponentData(ordinary, new Live { Value = 44 });

            if (bulk)
            {
                using var query = manager.CreateEntityQuery(ComponentType.ReadOnly<Live>());
                Assert.AreEqual(2, query.CalculateEntityCount());
                manager.RemoveComponent<Live>(query);
                Assert.AreEqual(0, query.CalculateEntityCount());
            }
            else
            {
                Assert.IsTrue(manager.RemoveComponent<Live>(owner));
                Assert.IsTrue(manager.RemoveComponent<Live>(ordinary));
            }

            Assert.IsFalse(manager.Exists(owner), "The last explicit type left the destroyed row");
            Assert.IsTrue(manager.Exists(ordinary), "An ordinary row must survive the same removal");
            Assert.IsFalse(manager.HasComponent<Live>(ordinary));
            Recycled(manager, owner);
        }
    }

#if TL_STANDIN || ENABLE_UNITY_COLLECTIONS_CHECKS || UNITY_DOTS_DEBUG
    [TestFixture]
    public class CleanupResidueCloneTests
    {
        public struct CloneProbe : IComponentData
        {
            public int Value;
        }

        static Entity[] Rows(EntityManager manager)
        {
            using var rows = manager.GetAllEntities(Allocator.Temp);
            var result = new Entity[rows.Length];
            for (var i = 0; i < rows.Length; i++) result[i] = rows[i];
            return result;
        }

        static void SameRows(EntityManager manager, Entity[] previous)
        {
            using var rows = manager.GetAllEntities(Allocator.Temp);
            Assert.AreEqual(previous.Length, rows.Length, "No entity may have been created or removed by the rejected clone");
            foreach (var entity in previous)
            {
                var matches = 0;
                for (var i = 0; i < rows.Length; i++) if (rows[i] == entity) matches++;
                Assert.AreEqual(1, matches);
            }
        }

        static Entity CleanupOnly(EntityManager manager, int seed)
        {
            var entity = manager.CreateEntity(typeof(TlPickedRun));
            manager.GetBuffer<TlPickedRun>(entity).Add(new TlPickedRun
            {
                Actor = entity, Pick = seed, Timeline = (ushort)(seed + 1),
                OwnerKey = (uint)(seed + 2), Key = (uint)(seed + 3)
            });
            return entity;
        }

        static void CheckCleanupOnly(EntityManager manager, Entity entity, int seed)
        {
            Assert.IsTrue(manager.Exists(entity));
            Assert.IsFalse(manager.HasComponent<CloneProbe>(entity));
            Assert.IsTrue(manager.HasBuffer<TlPickedRun>(entity));
            var runs = manager.GetBuffer<TlPickedRun>(entity, true);
            Assert.AreEqual(1, runs.Length);
            Assert.AreEqual(entity, runs[0].Actor);
            Assert.AreEqual(seed, runs[0].Pick);
            Assert.AreEqual((ushort)(seed + 1), runs[0].Timeline);
            Assert.AreEqual((uint)(seed + 2), runs[0].OwnerKey);
            Assert.AreEqual((uint)(seed + 3), runs[0].Key);
        }

        static Entity Marked(EntityManager manager, bool ordinaryOnly, int seed)
        {
            var entity = CleanupOnly(manager, seed);
            manager.DestroyEntity(entity);
            CheckCleanupOnly(manager, entity, seed);
            if (ordinaryOnly)
            {
                Assert.IsTrue(manager.AddComponentData(entity, new CloneProbe { Value = seed }));
                Assert.IsTrue(manager.RemoveComponent<TlPickedRun>(entity));
            }
            CheckMarked(manager, entity, ordinaryOnly, seed);
            return entity;
        }

        static void CheckMarked(EntityManager manager, Entity entity, bool ordinaryOnly, int seed)
        {
            if (!ordinaryOnly)
            {
                CheckCleanupOnly(manager, entity, seed);
                return;
            }

            Assert.IsTrue(manager.Exists(entity));
            Assert.IsFalse(manager.HasBuffer<TlPickedRun>(entity));
            Assert.IsTrue(manager.HasComponent<CloneProbe>(entity));
            Assert.AreEqual(seed, manager.GetComponentData<CloneProbe>(entity).Value);
        }

        static void Reject(TestDelegate action)
        {
            Assert.Throws<ArgumentException>(action);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MarkedResidueCannotBeInstantiated(bool ordinaryOnly)
        {
            using var world = new World("Rejected residue instantiate");
            var manager = world.EntityManager;
            var marked = Marked(manager, ordinaryOnly, 11);
            var before = Rows(manager);

            Reject(() => manager.Instantiate(marked));

            SameRows(manager, before);
            CheckMarked(manager, marked, ordinaryOnly, 11);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MarkedResidueCannotBeCopiedAcrossWorlds(bool ordinaryOnly)
        {
            using var source = new World("Rejected residue source");
            using var destination = new World("Rejected residue destination");
            var from = source.EntityManager;
            var to = destination.EntityManager;
            var marked = Marked(from, ordinaryOnly, 21);
            var sentinel = to.CreateEntity(typeof(CloneProbe));
            to.SetComponentData(sentinel, new CloneProbe { Value = 91 });
            using var input = new NativeArray<Entity>(new[] { marked }, Allocator.Temp);
            using var output = new NativeArray<Entity>(new[] { sentinel }, Allocator.Temp);
            var sourceBefore = Rows(from);
            var destinationBefore = Rows(to);

            Reject(() => to.CopyEntitiesFrom(from, input, output));

            SameRows(from, sourceBefore);
            SameRows(to, destinationBefore);
            Assert.AreEqual(sentinel, output[0]);
            Assert.AreEqual(91, to.GetComponentData<CloneProbe>(sentinel).Value);
            CheckMarked(from, marked, ordinaryOnly, 21);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LinkedInstantiateRejectsLaterMarkedMemberBeforeCloningEarlierMembers(bool callerOutput)
        {
            using var world = new World("Rejected linked clone");
            var manager = world.EntityManager;
            var root = manager.CreateEntity(typeof(LinkedEntityGroup), typeof(CloneProbe));
            manager.SetComponentData(root, new CloneProbe { Value = 31 });
            var live = CleanupOnly(manager, 32);
            var marked = Marked(manager, false, 33);
            var group = manager.GetBuffer<LinkedEntityGroup>(root);
            group.Add(new LinkedEntityGroup { Value = root });
            group.Add(new LinkedEntityGroup { Value = live });
            group.Add(new LinkedEntityGroup { Value = marked });
            using var output = new NativeArray<Entity>(new[] { root, live }, Allocator.Temp);
            var before = Rows(manager);

            if (callerOutput) Reject(() => manager.Instantiate(root, output));
            else Reject(() => manager.Instantiate(root));

            SameRows(manager, before);
            Assert.AreEqual(root, output[0]);
            Assert.AreEqual(live, output[1]);
            Assert.AreEqual(31, manager.GetComponentData<CloneProbe>(root).Value);
            var restoredGroup = manager.GetBuffer<LinkedEntityGroup>(root, true);
            Assert.AreEqual(3, restoredGroup.Length);
            Assert.AreEqual(root, restoredGroup[0].Value);
            Assert.AreEqual(live, restoredGroup[1].Value);
            Assert.AreEqual(marked, restoredGroup[2].Value);
            CheckCleanupOnly(manager, live, 32);
            CheckMarked(manager, marked, false, 33);
        }

        [Test]
        public void MultiSourceCopyRejectsLaterMarkedSourceBeforeCopyingEarlierSources()
        {
            using var source = new World("Rejected copy batch source");
            using var destination = new World("Rejected copy batch destination");
            var from = source.EntityManager;
            var to = destination.EntityManager;
            var live = CleanupOnly(from, 41);
            var marked = Marked(from, true, 42);
            var first = to.CreateEntity(typeof(CloneProbe));
            var second = to.CreateEntity(typeof(CloneProbe));
            to.SetComponentData(first, new CloneProbe { Value = 81 });
            to.SetComponentData(second, new CloneProbe { Value = 82 });
            using var input = new NativeArray<Entity>(new[] { live, marked }, Allocator.Temp);
            using var output = new NativeArray<Entity>(new[] { first, second }, Allocator.Temp);
            var sourceBefore = Rows(from);
            var destinationBefore = Rows(to);

            Reject(() => to.CopyEntitiesFrom(from, input, output));

            SameRows(from, sourceBefore);
            SameRows(to, destinationBefore);
            Assert.AreEqual(first, output[0]);
            Assert.AreEqual(second, output[1]);
            Assert.AreEqual(81, to.GetComponentData<CloneProbe>(first).Value);
            Assert.AreEqual(82, to.GetComponentData<CloneProbe>(second).Value);
            CheckCleanupOnly(from, live, 41);
            CheckMarked(from, marked, true, 42);
        }

        [Test]
        public void LiveCleanupOnlySourceCanStillBeInstantiatedAndCopied()
        {
            using var source = new World("Live cleanup clone source");
            using var destination = new World("Live cleanup clone destination");
            var from = source.EntityManager;
            var to = destination.EntityManager;
            var live = CleanupOnly(from, 51);
            var marked = Marked(from, false, 52);
            var peer = CleanupOnly(from, 53);
            var before = Rows(from);

            var instance = from.Instantiate(live);
            Assert.IsTrue(from.Exists(instance));
            Assert.AreNotEqual(live, instance);
            Assert.AreEqual(before.Length + 1, Rows(from).Length);
            Assert.IsFalse(from.HasBuffer<TlPickedRun>(instance));
            CheckCleanupOnly(from, live, 51);
            CheckMarked(from, marked, false, 52);
            CheckCleanupOnly(from, peer, 53);

            var sentinel = to.CreateEntity(typeof(CloneProbe));
            to.SetComponentData(sentinel, new CloneProbe { Value = 61 });
            using var input = new NativeArray<Entity>(new[] { live, peer }, Allocator.Temp);
            using var output = new NativeArray<Entity>(new[] { sentinel, sentinel }, Allocator.Temp);
            var sourceBefore = Rows(from);
            var destinationBefore = Rows(to);
            to.CopyEntitiesFrom(from, input, output);

            var copy = output[0];
            var copyPeer = output[1];
            SameRows(from, sourceBefore);
            Assert.IsTrue(to.Exists(copy));
            Assert.IsTrue(to.Exists(copyPeer));
            Assert.AreNotEqual(sentinel, copy);
            Assert.AreNotEqual(sentinel, copyPeer);
            Assert.AreNotEqual(copy, copyPeer);
            Assert.AreEqual(destinationBefore.Length + 2, Rows(to).Length);
            Assert.AreEqual(61, to.GetComponentData<CloneProbe>(sentinel).Value);
            CheckCleanupOnly(from, live, 51);
            CheckMarked(from, marked, false, 52);
            CheckCleanupOnly(from, peer, 53);

            foreach (var made in new[] { copy, copyPeer })
            {
                Assert.IsTrue(to.AddComponentData(made, new CloneProbe { Value = 62 }));
                to.RemoveComponent<TlPickedRun>(made);
                Assert.IsTrue(to.RemoveComponent<CloneProbe>(made));
                Assert.IsTrue(to.Exists(made), "A clone of a live source must not inherit a destroyed marker");
            }
        }

        [Test]
        public void LinkedLiveGroupCanStillInstantiateBesideUnrelatedResidue()
        {
            using var world = new World("Live linked clone beside residue");
            var manager = world.EntityManager;
            var marked = Marked(manager, true, 71);
            var root = manager.CreateEntity(typeof(LinkedEntityGroup), typeof(CloneProbe));
            manager.SetComponentData(root, new CloneProbe { Value = 72 });
            var live = CleanupOnly(manager, 73);
            var original = manager.GetBuffer<LinkedEntityGroup>(root);
            original.Add(new LinkedEntityGroup { Value = root });
            original.Add(new LinkedEntityGroup { Value = live });
            var before = Rows(manager);

            var instance = manager.Instantiate(root);

            Assert.IsTrue(manager.Exists(instance));
            Assert.AreNotEqual(root, instance);
            Assert.AreEqual(before.Length + 2, Rows(manager).Length);
            Assert.AreEqual(72, manager.GetComponentData<CloneProbe>(instance).Value);
            var cloned = manager.GetBuffer<LinkedEntityGroup>(instance, true);
            Assert.AreEqual(2, cloned.Length);
            Assert.AreEqual(instance, cloned[0].Value);
            var child = cloned[1].Value;
            Assert.IsTrue(manager.Exists(child));
            Assert.AreNotEqual(live, child);
            Assert.AreNotEqual(instance, child);
            Assert.AreNotEqual(marked, child);
            Assert.IsFalse(manager.HasBuffer<TlPickedRun>(child));
            var originalAfter = manager.GetBuffer<LinkedEntityGroup>(root, true);
            Assert.AreEqual(2, originalAfter.Length);
            Assert.AreEqual(root, originalAfter[0].Value);
            Assert.AreEqual(live, originalAfter[1].Value);
            CheckCleanupOnly(manager, live, 73);
            CheckMarked(manager, marked, true, 71);
        }
    }
#endif
}
