#pragma warning disable CS0618
using System;
using System.Runtime.InteropServices;
using NUnit.Framework;
using Unity.Entities;

namespace Tl.Unity.Tests
{
    [TestFixture]
    public unsafe class KindFreeStepTests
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

        [SetUp]
        public void SetUp()
        {
            _memory = Marshal.AllocHGlobal(2 * sizeof(global::Tl.LibraryTimeline));
            var timelines = (global::Tl.LibraryTimeline*)_memory;
            timelines[0] = new global::Tl.LibraryTimeline { Id = Loop, Loop = 1, Duration = 40 };
            timelines[1] = new global::Tl.LibraryTimeline { Id = Stomp, Channel = 1, Duration = 30 };
            var view = new global::Tl.LibraryView { Version = 1, TimelineCount = 2, Timelines = timelines };
            _world = new World("TlKindFreeSteps");
            _entities = _world.EntityManager;
            _library = _entities.CreateEntity();
            _entities.AddComponentData(_library, new TimelineLibrary { View = view });
            _entities.AddComponentData(_library, new TimelineStep { Forward = true });
            _entities.AddComponentData(_library, new TlKeepHandovers());
            _row = _entities.CreateEntity(typeof(Playback), typeof(TimelineRequest));
            _requests = _world.CreateSystem<TimelineRequestSystem>();
            _advance = _world.CreateSystem<TimelineAdvanceSystem>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_world != null && _world.IsCreated) _world.Dispose();
            _world = null;
            if (_memory != IntPtr.Zero) Marshal.FreeHGlobal(_memory);
            _memory = IntPtr.Zero;
        }

        void Steps(int count)
        {
            for (var i = 0; i < count; i++)
            {
                _requests.Update(_world.Unmanaged);
                _advance.Update(_world.Unmanaged);
                _entities.CompleteAllTrackedJobs();
            }
        }

        int TickOf(ushort timeline)
        {
            foreach (var playback in _entities.GetBuffer<Playback>(_row))
                if (playback.Timeline == timeline)
                    return playback.Tick;
            return -1;
        }

        [Test]
        public void AWorldRewindMovesKindFreePlaybacksBackward()
        {
            _entities.GetBuffer<TimelineRequest>(_row).Add(TimelineRequest.Start(-1, Loop));
            Steps(8);
            var forwardTick = TickOf(Loop);
            Assert.Greater(forwardTick, 3);
            _entities.SetComponentData(_library, new TimelineStep { Forward = false });
            Steps(3);
            Assert.AreEqual(forwardTick - 3, TickOf(Loop));
            _entities.SetComponentData(_library, new TimelineStep { Forward = true });
            Steps(2);
            Assert.AreEqual(forwardTick - 1, TickOf(Loop));
        }

        [TestCase(false, true, false)]
        [TestCase(true, true, false)]
        [TestCase(true, true, true)]
        [TestCase(true, false, false)]
        public void ResetPurgesEarlierClosureRecordsOfOnlyTheReusedKindFreeRow(bool stopBeforeReset, bool reset, bool closeNew)
        {
            _entities.AddBuffer<ClosedPlayback>(_library);
            var rows = new[]
            {
                _row,
                _entities.CreateEntity(typeof(Playback), typeof(TimelineRequest)),
                _entities.CreateEntity(typeof(Playback), typeof(TimelineRequest)),
            };
            Array.Sort(rows, (left, right) => left.Index.CompareTo(right.Index));
            var first = rows[0];
            var reused = rows[1];
            var last = rows[2];
            Assert.That(first.Index, Is.LessThan(reused.Index));
            Assert.That(reused.Index, Is.LessThan(last.Index));

            _entities.GetBuffer<TimelineRequest>(first).Start(Loop);
            _entities.GetBuffer<TimelineRequest>(first).Start(Stomp);
            _entities.GetBuffer<TimelineRequest>(reused).Start(Loop);
            _entities.GetBuffer<TimelineRequest>(last).Start(Loop);
            Steps(1);
            Assert.AreEqual(0, _entities.GetBuffer<ClosedPlayback>(_library).Length);
            Assert.AreEqual(2, _entities.GetBuffer<Playback>(first).Length);
            Assert.AreEqual(1, _entities.GetBuffer<Playback>(reused).Length);
            Assert.AreEqual(Loop, _entities.GetBuffer<Playback>(reused)[0].Timeline);
            Assert.AreEqual(1, _entities.GetBuffer<Playback>(reused)[0].Tick);

            _entities.GetBuffer<TimelineRequest>(last).StopAll();
            var requests = _entities.GetBuffer<TimelineRequest>(reused);
            if (stopBeforeReset) requests.StopAll();
            if (reset) requests.Reset();
            requests.Start(Stomp);
            if (closeNew) requests.StopAll();
            _entities.GetBuffer<TimelineRequest>(first).StopAll();
            Steps(1);

            var closed = _entities.GetBuffer<ClosedPlayback>(_library);
            var count = 3 + (stopBeforeReset && !reset ? 1 : 0) + (closeNew ? 1 : 0);
            Assert.AreEqual(count, closed.Length, "Reset drops the row's earlier closure records without dropping neighbors or a later stop");
            var at = 0;
            CheckClosure(first, 0, Loop, 1);
            CheckClosure(first, 1, Stomp, 1);
            if (stopBeforeReset && !reset) CheckClosure(reused, 0, Loop, 1);
            if (closeNew) CheckClosure(reused, 0, Stomp, 0);
            CheckClosure(last, 0, Loop, 1);
            Assert.AreEqual(count, at);

            Assert.AreEqual(0, _entities.GetBuffer<Playback>(first).Length);
            Assert.AreEqual(0, _entities.GetBuffer<Playback>(last).Length);
            var replacement = _entities.GetBuffer<Playback>(reused);
            Assert.AreEqual(closeNew ? 0 : 1, replacement.Length);
            if (!closeNew)
            {
                Assert.AreEqual(Stomp, replacement[0].Timeline);
                Assert.AreEqual(1, replacement[0].Tick);
            }

            var events = _world.CreateSystem<TimelineEventSystem>();
            events.Update(_world.Unmanaged);
            _entities.CompleteAllTrackedJobs();
            Assert.AreEqual(0, _entities.GetBuffer<ClosedPlayback>(_library).Length);

            void CheckClosure(Entity expectedEntity, int expectedSlot, ushort expectedTimeline, int expectedTick)
            {
                var entry = closed[at++];
                Assert.AreEqual(expectedEntity.Index, entry.Entity);
                Assert.AreEqual(expectedSlot, entry.Slot);
                Assert.AreEqual(expectedTimeline, entry.Value.Timeline);
                Assert.AreEqual(expectedTick, entry.Value.Tick);
            }
        }

        [Test]
        public void EveryVerbByIdAndResetReachTheKindFreeRules()
        {
            var requests = _entities.GetBuffer<TimelineRequest>(_row);
            requests.Start(Loop);
            requests.Start(Stomp, 4);
            Steps(1);
            Assert.AreEqual(1, TickOf(Loop));
            Assert.AreEqual(5, TickOf(Stomp));
            _entities.GetBuffer<TimelineRequest>(_row).Pause(Loop);
            Steps(2);
            Assert.AreEqual(1, TickOf(Loop));
            _entities.GetBuffer<TimelineRequest>(_row).Resume(Loop);
            Steps(1);
            Assert.AreEqual(2, TickOf(Loop));
            _entities.GetBuffer<TimelineRequest>(_row).Seek(Loop, 20);
            Steps(1);
            Assert.AreEqual(20, TickOf(Loop));
            _entities.GetBuffer<TimelineRequest>(_row).Reverse(Loop, true);
            Steps(1);
            Assert.AreEqual(20, TickOf(Loop));
            _entities.GetBuffer<TimelineRequest>(_row).Reverse(Loop, false);
            _entities.GetBuffer<TimelineRequest>(_row).SetSpeed(Loop, 32);
            Steps(1);
            Assert.AreEqual(21, TickOf(Loop));
            _entities.GetBuffer<TimelineRequest>(_row).Stop(Stomp);
            Steps(1);
            Assert.AreEqual(-1, TickOf(Stomp));
            _entities.GetBuffer<TimelineRequest>(_row).Reset();
            Steps(1);
            foreach (var playback in _entities.GetBuffer<Playback>(_row))
                Assert.AreEqual(0, playback.Timeline);
        }
    }

    [TestFixture]
    public unsafe class PickedRouteRestoreTests
    {
        const ushort Cue = 1;
        const uint OwnerKey = 17;

        IntPtr _memory;
        World _world;
        EntityManager _entities;
        Entity _library;
        Entity _actor;
        Entity _owner;
        SystemHandle _pick;
        SystemHandle _requests;
        SystemHandle _advance;
        bool _ownerPlays;

        [SetUp]
        public void SetUp()
        {
            _memory = Marshal.AllocHGlobal(sizeof(global::Tl.LibraryTimeline));
            var timeline = (global::Tl.LibraryTimeline*)_memory;
            *timeline = new global::Tl.LibraryTimeline { Id = Cue, Loop = 1, Duration = 60 };
            _world = new World("PickedRouteRestore");
            _entities = _world.EntityManager;
            _library = _entities.CreateEntity();
            _entities.AddComponentData(_library, new TimelineLibrary { View = new global::Tl.LibraryView { Version = 1, TimelineCount = 1, Timelines = timeline } });
            _entities.AddComponentData(_library, new TimelineStep { Forward = true });
            _actor = _entities.CreateEntity(typeof(Playback), typeof(TimelineRequest), typeof(PlaybackSideState), typeof(TimelinePlaying));
            _entities.SetComponentEnabled<TimelinePlaying>(_actor, false);
            _pick = _world.CreateSystem<TlPickRequestSystem>();
            _requests = _world.CreateSystem<TimelineRequestSystem>();
            _advance = _world.CreateSystem<TimelineAdvanceSystem>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_world != null && _world.IsCreated) _world.Dispose();
            _world = null;
            if (_memory != IntPtr.Zero) Marshal.FreeHGlobal(_memory);
            _memory = IntPtr.Zero;
        }

        void Owner(bool plays, bool marker)
        {
            _ownerPlays = plays;
            _owner = _entities.CreateEntity(typeof(TimelineRequest), typeof(TlPickedActor), typeof(TlTimelineSet));
            if (plays)
            {
                _entities.AddBuffer<Playback>(_owner);
                _entities.AddBuffer<PlaybackSideState>(_owner);
                _entities.AddComponent<TimelinePlaying>(_owner);
                _entities.SetComponentEnabled<TimelinePlaying>(_owner, false);
            }
            if (marker) _entities.AddBuffer<TlPickedRun>(_owner);
            _entities.GetBuffer<TlTimelineSet>(_owner).Add(new TlTimelineSet { Id = Cue });
            _entities.GetBuffer<TlPickedActor>(_owner).Add(new TlPickedActor { Found = _actor, Slot = 0, Set = 0 });
        }

        void ForwardPicks()
        {
            _pick.Update(_world.Unmanaged);
            _entities.CompleteAllTrackedJobs();
        }

        void Consume()
        {
            if (!_ownerPlays && _entities.Exists(_owner) && _entities.HasBuffer<TimelineRequest>(_owner))
                _entities.GetBuffer<TimelineRequest>(_owner).Clear();
            _requests.Update(_world.Unmanaged);
            _advance.Update(_world.Unmanaged);
            _entities.CompleteAllTrackedJobs();
        }

        int LiveTick(Entity entity, uint key)
        {
            if (!_entities.Exists(entity) || !_entities.HasBuffer<Playback>(entity) || !_entities.HasBuffer<PlaybackSideState>(entity))
                return -1;
            var slots = _entities.GetBuffer<Playback>(entity, true);
            foreach (var side in _entities.GetBuffer<PlaybackSideState>(entity, true))
                if (side.InstanceKey == key && side.Slot < slots.Length &&
                    slots[side.Slot].Timeline == Cue && (slots[side.Slot].Flags & global::Tl.PlaybackFlags.HasSideState) != 0 &&
                    (slots[side.Slot].Flags & global::Tl.PlaybackFlags.Stopping) == 0)
                    return slots[side.Slot].Tick;
            return -1;
        }

        bool Live(Entity entity, uint key) => LiveTick(entity, key) >= 0;

        static void SameRoute(TlPickedRun expected, TlPickedRun actual)
        {
            Assert.AreEqual(expected.Actor, actual.Actor);
            Assert.AreEqual(expected.Pick, actual.Pick);
            Assert.AreEqual(expected.Timeline, actual.Timeline);
            Assert.AreEqual(expected.OwnerKey, actual.OwnerKey);
            Assert.AreEqual(expected.Key, actual.Key);
        }

        void AssertRoute(TlPickedRun expected)
        {
            Assert.IsTrue(_entities.HasBuffer<TlPickedRun>(_owner), "The recorded cleanup marker must be restored");
            var routes = _entities.GetBuffer<TlPickedRun>(_owner, true);
            Assert.AreEqual(1, routes.Length);
            SameRoute(expected, routes[0]);
        }

        TlPickedRun StartPicked()
        {
            _entities.GetBuffer<TimelineRequest>(_owner).Add(TimelineRequest.Start(-1, Cue, 0, OwnerKey));
            ForwardPicks();
            var runs = _entities.GetBuffer<TlPickedRun>(_owner, true);
            Assert.AreEqual(1, runs.Length);
            var route = runs[0];
            Assert.AreEqual(_actor, route.Actor);
            Assert.AreEqual(0, route.Pick);
            Assert.AreEqual(Cue, route.Timeline);
            Assert.AreEqual(OwnerKey, route.OwnerKey);
            Assert.AreNotEqual(0u, route.Key);
            Consume();
            Assert.AreEqual(_ownerPlays, _entities.HasBuffer<Playback>(_owner));
            Assert.AreEqual(_ownerPlays, Live(_owner, OwnerKey));
            Assert.IsTrue(Live(_actor, route.Key));
            Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_owner, true).Length);
            Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_actor, true).Length);
            return route;
        }

        uint StartDirect(TlPickedRun route)
        {
            var directKey = route.Key == uint.MaxValue ? 1u : route.Key + 1u;
            _entities.GetBuffer<TimelineRequest>(_actor).Add(TimelineRequest.Start(-1, Cue, 0, directKey));
            Consume();
            Assert.IsTrue(Live(_actor, route.Key));
            Assert.IsTrue(Live(_actor, directKey));
            Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_actor, true).Length);
            return directKey;
        }

        int QueuedStop(uint childKey)
        {
            var queued = _entities.GetBuffer<TimelineRequest>(_actor, true);
            if (queued.Length == 1)
            {
                Assert.AreEqual(global::Tl.RequestOp.StopInstance, queued[0].Op);
                Assert.AreEqual(childKey, queued[0].InstanceKey);
            }
            return queued.Length;
        }

        int StopOwner(uint childKey)
        {
            _entities.GetBuffer<TimelineRequest>(_owner).Add(TimelineRequest.StopInstance(-1, OwnerKey));
            ForwardPicks();
            var count = QueuedStop(childKey);
            Consume();
            return count;
        }

        [TestCase("direct", true)]
        [TestCase("rewind-default", true)]
        [TestCase("rewind-kept", true)]
        [TestCase("rewind-left", true)]
        [TestCase("rewind-default", false)]
        [TestCase("rewind-kept", false)]
        public void RestoredOwnerStillStopsOnlyItsRoutedChild(string mode, bool ownerPlays)
        {
            Owner(ownerPlays, true);
            var route = StartPicked();
            var directKey = StartDirect(route);
            var history = default(TlRewindBuffer);
            try
            {
                long savedTick = -1;
                if (mode != "direct")
                {
                    history = TlRewindBuffer.Create(_entities, 8);
                    if (mode == "rewind-kept") history.Keep<TlPickedRun>();
                    if (mode == "rewind-left") history.Leave<TlPickedRun>();
                    history.Record(_entities);
                    savedTick = history.Now;
                }

                Assert.AreEqual(1, StopOwner(route.Key), "The original live route must forward one exact stop");
                Assert.IsFalse(Live(_owner, OwnerKey));
                Assert.IsFalse(Live(_actor, route.Key));
                Assert.IsTrue(Live(_actor, directKey));
                Assert.AreEqual(0, _entities.GetBuffer<TlPickedRun>(_owner, true).Length);
                if (mode == "direct") return;

                history.Record(_entities);
                Assert.Greater(history.Latest, savedTick);
                Assert.IsTrue(history.GoTo(_entities, savedTick));
                history.Resume(_entities);

                Assert.AreEqual(ownerPlays, _entities.HasBuffer<Playback>(_owner));
                Assert.AreEqual(ownerPlays, Live(_owner, OwnerKey));
                Assert.IsTrue(Live(_actor, route.Key), "Restore really reinstates the routed child");
                Assert.IsTrue(Live(_actor, directKey));
                Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_owner, true).Length);
                Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_actor, true).Length);
                var restored = _entities.GetBuffer<TlPickedRun>(_owner, true);
                var count = restored.Length;
                var saved = count == 1 ? restored[0] : default;

                var second = StopOwner(route.Key);
                var childRemains = Live(_actor, route.Key);
                Assert.IsFalse(Live(_owner, OwnerKey));
                Assert.IsTrue(Live(_actor, directKey), "Stopping a picked child may not stop an independent instance");
                if (mode == "rewind-left")
                {
                    Assert.AreEqual(0, count, "Explicit Leave opts out of the route");
                    Assert.AreEqual(0, second);
                    Assert.IsTrue(childRemains);
                }
                else
                {
                    Assert.IsTrue(second == 1 && !childRemains, $"Restored owner must still stop only its routed child: forwarded={second}, survivingChild={childRemains}");
                    Assert.AreEqual(1, count);
                    SameRoute(route, saved);
                }
                Assert.AreEqual(0, _entities.GetBuffer<TlPickedRun>(_owner, true).Length);
            }
            finally
            {
                if (history.IsCreated) history.Dispose(_entities);
            }
        }

        [TestCase(false, true, false)]
        [TestCase(true, true, false)]
        [TestCase(false, false, false)]
        [TestCase(true, false, false)]
        [TestCase(true, false, true)]
        public void RewindRestoresPickedRouteBirthAndDeferredOwnerDeletion(bool initiallyPresent, bool ownerPlays, bool keep)
        {
            Owner(ownerPlays, initiallyPresent);
            var history = TlRewindBuffer.Create(_entities, 8);
            try
            {
                if (keep) history.Keep<TlPickedRun>();
                history.Record(_entities);
                var beforeBirth = history.Now;
                Assert.AreEqual(initiallyPresent, _entities.HasBuffer<TlPickedRun>(_owner));
                if (initiallyPresent) Assert.AreEqual(0, _entities.GetBuffer<TlPickedRun>(_owner, true).Length);

                var route = StartPicked();
                var directKey = StartDirect(route);
                history.Record(_entities);
                var during = history.Now;

                _entities.TlDestroy(_owner);
                Assert.IsTrue(_entities.Exists(_owner), "Rewind keeps a deferred-destroyed owner");
                Assert.IsTrue(_entities.HasComponent<TlDestroyed>(_owner));
                Assert.IsTrue(_entities.HasComponent<Disabled>(_owner));
                ForwardPicks();
                Assert.IsFalse(_entities.HasBuffer<TlPickedRun>(_owner), "The actual cleanup removes the route marker");
                Assert.AreEqual(1, QueuedStop(route.Key));
                Consume();
                Assert.IsFalse(Live(_actor, route.Key));
                Assert.IsTrue(Live(_actor, directKey));
                history.Record(_entities);
                var deleted = history.Now;

                Assert.IsTrue(history.GoTo(_entities, during));
                Assert.IsFalse(_entities.HasComponent<TlDestroyed>(_owner));
                Assert.IsFalse(_entities.HasComponent<Disabled>(_owner));
                Assert.AreEqual(ownerPlays, _entities.HasBuffer<Playback>(_owner));
                Assert.AreEqual(ownerPlays, Live(_owner, OwnerKey));
                Assert.IsTrue(Live(_actor, route.Key));
                Assert.IsTrue(Live(_actor, directKey));
                AssertRoute(route);

                Assert.IsTrue(history.GoTo(_entities, beforeBirth));
                Assert.IsFalse(_entities.HasComponent<TlDestroyed>(_owner));
                Assert.IsFalse(_entities.HasComponent<Disabled>(_owner));
                Assert.IsFalse(Live(_actor, route.Key));
                Assert.IsFalse(Live(_actor, directKey));
                Assert.AreEqual(initiallyPresent, _entities.HasBuffer<TlPickedRun>(_owner), "An absent cleanup marker differs from an empty one");
                if (initiallyPresent) Assert.AreEqual(0, _entities.GetBuffer<TlPickedRun>(_owner, true).Length);
                Assert.AreEqual(ownerPlays, _entities.HasBuffer<Playback>(_owner));

                history.Return(_entities);
                Assert.AreEqual(deleted, history.Now);
                Assert.IsTrue(_entities.HasComponent<TlDestroyed>(_owner));
                Assert.IsTrue(_entities.HasComponent<Disabled>(_owner));
                Assert.IsFalse(_entities.HasBuffer<TlPickedRun>(_owner));
                Assert.IsFalse(Live(_actor, route.Key));
                Assert.IsTrue(Live(_actor, directKey));

                Assert.IsTrue(history.GoTo(_entities, during));
                history.Resume(_entities);
                AssertRoute(route);
                Assert.AreEqual(1, StopOwner(route.Key));
                Assert.IsFalse(Live(_owner, OwnerKey));
                Assert.IsFalse(Live(_actor, route.Key));
                Assert.IsTrue(Live(_actor, directKey));
                Assert.AreEqual(0, _entities.GetBuffer<TlPickedRun>(_owner, true).Length);
                Assert.AreEqual(ownerPlays, _entities.HasBuffer<Playback>(_owner));
            }
            finally
            {
                history.Dispose(_entities);
            }
        }
    }
}
