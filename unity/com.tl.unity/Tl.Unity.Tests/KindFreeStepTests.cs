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
    public unsafe class PickedPartTests
    {
        const ushort Grab = 1, Stagger = 2, Hug = 3, Windup = 4, Squeeze = 5, Bolt = 6, Rush = 7, Pose = 8, Lift = 9, Flinch = 10, Buff = 11, Aura = 12;
        const ushort Originals = 12;
        const ushort Action = 1, Reaction = 2, Gear = 3;

        static ushort Part(ushort timeline) => (ushort)(Originals + timeline);

        static bool HasPart(ushort timeline) => timeline != 0 && timeline <= Lift && timeline != Stagger && timeline != Pose;

        IntPtr _memory;
        World _world;
        EntityManager _entities;
        Entity _hero;
        SystemHandle _pick;
        SystemHandle _requests;
        SystemHandle _advance;

        [SetUp]
        public void SetUp()
        {
            const int count = 2 * Originals;
            _memory = Marshal.AllocHGlobal(count * sizeof(global::Tl.LibraryTimeline));
            var timelines = (global::Tl.LibraryTimeline*)_memory;
            for (var i = 0; i < count; i++) timelines[i] = new global::Tl.LibraryTimeline { Id = (ushort)(i + 1), Duration = 40 };
            Shape(timelines, Grab, 40, Action, loop: true);
            Shape(timelines, Stagger, 30, Action);
            Shape(timelines, Hug, 40, 0, loop: true);
            Shape(timelines, Windup, 10, 0, next: Squeeze);
            Shape(timelines, Squeeze, 40, 0, loop: true);
            Shape(timelines, Bolt, 100, 0);
            Shape(timelines, Rush, 12, Action, next: Pose);
            Shape(timelines, Pose, 20, Action);
            Shape(timelines, Lift, 25, Reaction);
            Shape(timelines, Flinch, 15, Reaction);
            Shape(timelines, Buff, 40, Gear, loop: true);
            Shape(timelines, Aura, 30, 0, loop: true);
            _world = new World("PickedParts");
            _entities = _world.EntityManager;
            var library = _entities.CreateEntity();
            _entities.AddComponentData(library, new TimelineLibrary { View = new global::Tl.LibraryView { Version = 1, TimelineCount = count, Timelines = timelines } });
            _entities.AddComponentData(library, new TimelineStep { Forward = true });
            _pick = _world.CreateSystem<TlPickRequestSystem>();
            _requests = _world.CreateSystem<TimelineRequestSystem>();
            _advance = _world.CreateSystem<TimelineAdvanceSystem>();
            _hero = Player();
        }

        [TearDown]
        public void TearDown()
        {
            if (_world != null && _world.IsCreated) _world.Dispose();
            _world = null;
            if (_memory != IntPtr.Zero) Marshal.FreeHGlobal(_memory);
            _memory = IntPtr.Zero;
        }

        static void Shape(global::Tl.LibraryTimeline* timelines, ushort id, uint duration, ushort channel, bool loop = false, ushort next = 0)
        {
            var timeline = new global::Tl.LibraryTimeline { Id = id, Duration = duration, Channel = channel, Loop = loop ? (byte)1 : (byte)0, Next = next };
            timelines[id - 1] = timeline;
            timeline.Id = Part(id);
            timeline.Next = HasPart(next) ? Part(next) : (ushort)0;
            timelines[timeline.Id - 1] = timeline;
        }

        Entity Player()
        {
            var entity = _entities.CreateEntity(typeof(Playback), typeof(TimelineRequest), typeof(PlaybackSideState), typeof(TimelinePlaying));
            _entities.SetComponentEnabled<TimelinePlaying>(entity, false);
            return entity;
        }

        Entity Boss(Entity target)
        {
            var boss = Player();
            Aim(boss, target);
            return boss;
        }

        static Hash128 AssetOf(ushort timeline) => new Hash128(timeline, 1, 2, 3);

        void Aim(Entity player, Entity target)
        {
            _entities.AddBuffer<TlTimelineSet>(player);
            _entities.AddBuffer<TlPickedActor>(player);
            var set = _entities.GetBuffer<TlTimelineSet>(player);
            for (ushort id = 1; id <= 2 * Originals; id++) set.Add(new TlTimelineSet { Id = id });
            var picks = _entities.GetBuffer<TlPickedActor>(player);
            for (ushort id = 1; id <= Originals; id++)
                if (HasPart(id)) picks.Add(new TlPickedActor { Original = AssetOf(id), Found = target, Slot = id - 1, Set = Part(id) - 1 });
        }

        void Ask(Entity entity, params TimelineRequest[] requests)
        {
            foreach (var request in requests) _entities.GetBuffer<TimelineRequest>(entity).Add(request);
        }

        void Step(int count = 1)
        {
            for (var i = 0; i < count; i++)
            {
                _pick.Update(_world.Unmanaged);
                _requests.Update(_world.Unmanaged);
                _advance.Update(_world.Unmanaged);
                _entities.CompleteAllTrackedJobs();
            }
        }

        static bool IsPart(ushort timeline) => timeline > Originals;

        List<string> Live(Entity entity, Func<ushort, bool> which, Func<ushort, ushort> name = null)
        {
            var found = new List<string>();
            foreach (var slot in _entities.GetBuffer<Playback>(entity, true))
            {
                if (slot.Timeline == 0 || !which(slot.Timeline)) continue;
                var timeline = name == null ? slot.Timeline : name(slot.Timeline);
                found.Add(timeline + "@" + slot.Tick + " " + (slot.Flags & ~global::Tl.PlaybackFlags.HasSideState) + " " + slot.Rate + "/" + slot.Phase);
            }
            found.Sort(StringComparer.Ordinal);
            return found;
        }

        string Parts(Entity entity) => string.Join(", ", Live(entity, IsPart));

        string Own(Entity entity) => string.Join(", ", Live(entity, id => !IsPart(id)));

        string Mirrored(params Entity[] bosses)
        {
            var found = new List<string>();
            foreach (var boss in bosses) found.AddRange(Live(boss, HasPart, Part));
            found.Sort(StringComparer.Ordinal);
            return string.Join(", ", found);
        }

        [TestCase(0u, 0u)]
        [TestCase(7u, 0u)]
        [TestCase(0u, 7u)]
        [TestCase(7u, 7u)]
        [TestCase(7u, 9u)]
        public void ATimelineReplacedOnItsChannelLetsItsTargetGo(uint grabbed, uint staggered)
        {
            var boss = Boss(_hero);
            Ask(boss, TimelineRequest.Start(-1, Grab, 0, grabbed));
            Step(5);
            StringAssert.StartsWith(Part(Grab) + "@", Parts(_hero));
            Ask(boss, TimelineRequest.Start(-1, Stagger, 0, staggered));
            Step();
            StringAssert.StartsWith(Stagger + "@", Own(boss));
            Assert.AreEqual("", Parts(_hero), "Stagger took the channel, so the grab is over");
            Ask(boss, TimelineRequest.Start(-1, Grab, 0, grabbed), TimelineRequest.Start(-1, Stagger, 0, staggered));
            Step();
            Assert.AreEqual("", Parts(_hero), "Both starts came in one step");
            Ask(boss, TimelineRequest.Start(-1, Stagger, 0, staggered), TimelineRequest.Start(-1, Grab, 0, grabbed));
            Step();
            Assert.AreEqual(Mirrored(boss), Parts(_hero));
            Assert.AreNotEqual("", Parts(_hero));
        }

        [TestCase(0u)]
        [TestCase(7u)]
        public void AStopNamesTheTimelineThatPlaysNow(uint key)
        {
            var boss = Boss(_hero);
            Ask(boss, TimelineRequest.Start(-1, Windup, 0, key));
            Step(15);
            StringAssert.StartsWith(Squeeze + "@", Own(boss));
            StringAssert.StartsWith(Part(Squeeze) + "@", Parts(_hero));
            Ask(boss, TimelineRequest.Stop(-1, Windup));
            Step();
            Assert.AreEqual(Mirrored(boss), Parts(_hero), "Windup is over, so its stop changes nothing");
            Assert.AreNotEqual("", Parts(_hero));
            Ask(boss, TimelineRequest.Pause(-1, Squeeze));
            Step(3);
            Assert.AreEqual(Mirrored(boss), Parts(_hero));
            Ask(boss, TimelineRequest.Resume(-1, Squeeze));
            Step(3);
            Assert.AreEqual(Mirrored(boss), Parts(_hero));
            Ask(boss, TimelineRequest.Stop(-1, Squeeze));
            Step();
            Assert.AreEqual("", Own(boss));
            Assert.AreEqual("", Parts(_hero));
        }

        static readonly global::Tl.RequestOp[] Verbs =
        {
            global::Tl.RequestOp.Stop, global::Tl.RequestOp.Pause, global::Tl.RequestOp.Resume, global::Tl.RequestOp.Seek, global::Tl.RequestOp.Reverse, global::Tl.RequestOp.Speed,
            global::Tl.RequestOp.StopChannel, global::Tl.RequestOp.PauseChannel, global::Tl.RequestOp.ResumeChannel, global::Tl.RequestOp.SeekChannel,
            global::Tl.RequestOp.ReverseChannel, global::Tl.RequestOp.SpeedChannel, global::Tl.RequestOp.StopAll, global::Tl.RequestOp.Reset, global::Tl.RequestOp.StopInstance
        };

        static bool UsesChannel(global::Tl.RequestOp op)
            => op == global::Tl.RequestOp.StopChannel || op >= global::Tl.RequestOp.PauseChannel && op <= global::Tl.RequestOp.ReverseChannel || op == global::Tl.RequestOp.SpeedChannel;

        [Test]
        public void AVerbOfOneBossReachesOnlyItsOwnPart([ValueSource(nameof(Verbs))] global::Tl.RequestOp op, [Values(Hug, Grab, Lift)] ushort held, [Values(0u, 7u)] uint key)
        {
            var channel = held == Hug ? (ushort)0 : held == Grab ? Action : Reaction;
            var boss = Boss(_hero);
            var other = Boss(_hero);
            var quiet = Boss(_hero);
            foreach (var mine in new[] { Aura, Buff, held == Grab ? Flinch : Stagger }) Ask(_hero, TimelineRequest.Start(-1, mine));
            Ask(quiet, TimelineRequest.Start(-1, Squeeze, 0, key));
            Ask(boss, TimelineRequest.Start(-1, held, 0, key));
            if (channel == 0) Ask(other, TimelineRequest.Start(-1, held, 3, key));
            Step(4);
            if (op == global::Tl.RequestOp.Resume || op == global::Tl.RequestOp.ResumeChannel)
            {
                Ask(boss, TimelineRequest.Pause(-1, held));
                Step(2);
            }
            var request = new TimelineRequest { Slot = -1, Op = op, At = 8, InstanceKey = op == global::Tl.RequestOp.StopInstance ? key : 0 };
            var targets = UsesChannel(op) ? new[] { Action, Reaction, Gear } : op == global::Tl.RequestOp.StopInstance || op == global::Tl.RequestOp.StopAll || op == global::Tl.RequestOp.Reset
                ? new ushort[] { 0 } : new[] { Hug, Grab, Lift, Aura, Buff, Stagger };
            foreach (var target in targets)
            {
                request.Timeline = target;
                var own = Own(_hero);
                Ask(boss, request);
                var copy = Player();
                foreach (var slot in _entities.GetBuffer<Playback>(_hero, true).ToNativeArray(Allocator.Temp))
                    if (!IsPart(slot.Timeline)) _entities.GetBuffer<Playback>(copy).Add(slot);
                Step(3);
                Assert.AreEqual(Own(copy), Own(_hero), op + " " + target + " of a boss changed the hero's own timelines " + own);
                Assert.AreEqual(Mirrored(boss, other, quiet), Parts(_hero), op + " " + target);
                _entities.DestroyEntity(copy);
            }
        }

        [TestCase(70, 40)]
        [TestCase(300, 40)]
        [TestCase(160, 1)]
        public void EveryBoltPlaysToItsEnd(int bolts, int every)
        {
            var boss = Boss(_hero);
            for (var bolt = 1; bolt <= bolts; bolt++)
            {
                Ask(boss, TimelineRequest.Start(-1, Bolt, 0, (uint)bolt));
                Step(every);
                Assert.AreEqual(Math.Min(bolt, 99 / every), Live(boss, id => id == Bolt).Count, "Bolts on the boss after " + bolt);
                Assert.AreEqual(Mirrored(boss), Parts(_hero), "Parts on the hero after bolt " + bolt);
            }
            Assert.LessOrEqual(_entities.GetBuffer<TlPickedRun>(boss, true).Length, 101, "Only the parts that still play are kept");
        }

        [Test]
        public void AtTheLimitTheOldestPartGoesAndNoneIsLeftBehind()
        {
            var boss = Boss(_hero);
            var second = Player();
            _entities.GetBuffer<TlPickedActor>(boss).Add(new TlPickedActor { Found = second, Slot = Bolt - 1, Set = Part(Bolt) - 1 });
            for (var bolt = 1; bolt <= 150; bolt++) Ask(boss, TimelineRequest.Start(-1, Bolt, (ushort)(10 + bolt / 2), (uint)bolt));
            Step();
            Assert.AreEqual(150, Live(boss, id => id == Bolt).Count);
            Assert.AreEqual(256, _entities.GetBuffer<TlPickedRun>(boss, true).Length);
            var newest = string.Join(", ", Live(boss, id => id == Bolt, Part).GetRange(22, 128));
            Assert.AreEqual(newest, Parts(_hero));
            Assert.AreEqual(newest, Parts(second));
            Ask(boss, TimelineRequest.StopAll(-1));
            Step();
            Assert.AreEqual("", Parts(_hero) + Parts(second));
        }

        [Test]
        public void ATimelineNamedByItsAssetCountsToo([Values] bool known)
        {
            using var ids = new NativeHashMap<Hash128, ushort>(Originals, Allocator.Persistent);
            using var names = new NativeHashMap<FixedString64Bytes, ushort>(1, Allocator.Persistent);
            for (ushort id = 1; id <= Originals; id++)
                if (known || HasPart(id)) ids.Add(AssetOf(id), id);
            _entities.AddComponentData(_entities.CreateEntity(), new TlLibraryIndex { Ids = ids, Names = names });
            var resolve = _world.CreateSystem<TlRequestResolveSystem>();
            var boss = Boss(_hero);
            void Play(params TimelineRequest[] requests)
            {
                Ask(boss, requests);
                _pick.Update(_world.Unmanaged);
                resolve.Update(_world.Unmanaged);
                _requests.Update(_world.Unmanaged);
                _advance.Update(_world.Unmanaged);
                _entities.CompleteAllTrackedJobs();
                Assert.AreEqual(Mirrored(boss), Parts(_hero));
            }
            Play(new TimelineRequest { Slot = -1, Asset = AssetOf(Grab) }, new TimelineRequest { Slot = -1, Asset = AssetOf(Windup) });
            Assert.AreEqual(2, Live(_hero, IsPart).Count);
            if (known) Play(new TimelineRequest { Slot = -1, Asset = AssetOf(Stagger) });
            else Play(TimelineRequest.Start(-1, Stagger));
            Assert.AreEqual(1, Live(_hero, IsPart).Count);
            for (var i = 0; i < 12; i++) Play();
            Play(new TimelineRequest { Slot = -1, Op = global::Tl.RequestOp.Pause, Asset = AssetOf(Squeeze) });
            StringAssert.Contains("Paused", Parts(_hero));
            Play(new TimelineRequest { Slot = -1, Op = global::Tl.RequestOp.Stop, Asset = AssetOf(Squeeze) });
            Assert.AreEqual("", Parts(_hero));
        }

        [Test]
        public void ARefusedStartChangesNothing()
        {
            var boss = Boss(_hero);
            Ask(boss, TimelineRequest.Start(-1, Hug, 0, 7), TimelineRequest.Start(-1, Grab));
            Step(5);
            var parts = Parts(_hero);
            StringAssert.Contains("@5", parts.Replace("@4", "@5"));
            Ask(boss, TimelineRequest.Start(-1, Hug, 0, 7), TimelineRequest.Start(-1, Stagger, 0, 7), TimelineRequest.Start(-1, Lift, 0, 7));
            Step();
            Assert.AreEqual(2, Live(boss, id => true).Count, "The key is taken, so the boss starts nothing");
            Assert.AreEqual(Mirrored(boss), Parts(_hero));
        }

        [Test]
        public void WhoeverIsGrabbedLetsGoOfTheOneTheyHeld([Values] bool heldFirst, [Values] bool sameStep)
        {
            var early = Player();
            var late = Player();
            var (boss, rival) = heldFirst ? (early, late) : (late, early);
            Aim(boss, _hero);
            Aim(rival, boss);
            Ask(boss, TimelineRequest.Start(-1, Grab), TimelineRequest.Start(-1, Hug));
            if (!sameStep) Step(3);
            Ask(rival, TimelineRequest.Start(-1, Grab));
            Step(2);
            StringAssert.StartsWith(Hug + "@", Own(boss), "The part of the rival took the channel of the boss's grab");
            Assert.AreEqual(Mirrored(rival), Parts(boss));
            Assert.AreEqual(Mirrored(boss), Parts(_hero), "The hug goes on and the grab is over");
        }

        [Test]
        public void PartsFollowTheirOwnerThroughAnyGame([Range(1, 40)] int seed, [Values] bool turns)
        {
            var random = new Random(seed);
            var bosses = new[] { Boss(_hero), Boss(_hero), Boss(_hero) };
            var channels = new[] { Action, Reaction, (ushort)0 };
            var choices = new[] { new[] { Grab, Stagger, Rush, Pose, Hug, Windup, Squeeze, Bolt }, new[] { Lift, Flinch, Hug, Windup, Squeeze, Bolt }, new[] { Hug, Windup, Squeeze, Bolt } };
            var log = new List<string>();
            Ask(_hero, TimelineRequest.Start(-1, Aura), TimelineRequest.Start(-1, Buff));
            for (var step = 0; step < 400; step++)
            {
                for (var b = 0; b < bosses.Length; b++)
                {
                    for (var asks = random.Next(3) == 0 ? random.Next(1, 4) : 0; asks > 0; asks--)
                    {
                        var request = Next(random, choices[b], channels[b]);
                        if (request.Op == global::Tl.RequestOp.Start && request.InstanceKey == 0 && Loose(bosses[b], request.Timeline)) continue;
                        log.Add(step + ": boss " + b + " " + request.Op + " " + request.Timeline + " at " + request.At + " key " + request.InstanceKey);
                        Ask(bosses[b], request);
                    }
                }
                if (turns && random.Next(20) == 0)
                {
                    var world = _entities.CreateEntityQuery(typeof(TimelineStep)).GetSingletonEntity();
                    _entities.SetComponentData(world, new TimelineStep { Forward = !_entities.GetComponentData<TimelineStep>(world).Forward });
                }
                Step();
                var context = string.Join("\n", log.GetRange(Math.Max(0, log.Count - 12), Math.Min(12, log.Count)));
                Assert.AreEqual(Mirrored(bosses), Parts(_hero), "step " + step + "\n" + context);
                if (!turns) Assert.AreEqual(Buff + "@" + (step + 1) % 40 + " None 0/0, " + Aura + "@" + (step + 1) % 30 + " None 0/0", Own(_hero), "The hero's own timelines go on");
                Assert.AreEqual(2, Live(_hero, id => !IsPart(id)).Count);
            }
        }

        static TimelineRequest Next(Random random, ushort[] timelines, ushort channel)
        {
            var timeline = timelines[random.Next(timelines.Length)];
            var key = random.Next(3) == 0 ? 0u : (uint)random.Next(1, 7);
            if (random.Next(2) == 0) return TimelineRequest.Start(-1, timeline, (ushort)(random.Next(3) == 0 ? random.Next(0, 9) : 0), key);
            var op = Verbs[random.Next(Verbs.Length)];
            if ((op == global::Tl.RequestOp.StopAll || op == global::Tl.RequestOp.Reset) && random.Next(4) != 0) op = global::Tl.RequestOp.Stop;
            var at = op == global::Tl.RequestOp.Reverse || op == global::Tl.RequestOp.ReverseChannel ? random.Next(2)
                : op == global::Tl.RequestOp.Speed || op == global::Tl.RequestOp.SpeedChannel ? random.Next(1, 33) : random.Next(0, 10);
            return new TimelineRequest { Slot = -1, Op = op, At = (ushort)at, Timeline = UsesChannel(op) ? channel : timeline, InstanceKey = op == global::Tl.RequestOp.StopInstance ? key : 0 };
        }

        bool Loose(Entity boss, ushort timeline)
        {
            if (timeline != Hug && timeline != Windup && timeline != Squeeze && timeline != Bolt) return false;
            foreach (var request in _entities.GetBuffer<TimelineRequest>(boss, true))
                if (request.Op == global::Tl.RequestOp.Start && request.InstanceKey == 0 && request.Timeline >= Hug && request.Timeline <= Bolt) return true;
            var slots = _entities.GetBuffer<Playback>(boss, true);
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i].Timeline < Hug || slots[i].Timeline > Bolt) continue;
                var keyed = false;
                foreach (var side in _entities.GetBuffer<PlaybackSideState>(boss, true)) keyed |= side.Slot == i && side.InstanceKey != 0;
                if (!keyed && (slots[i].Timeline == timeline || timeline == Windup && slots[i].Timeline == Squeeze)) return true;
            }
            return false;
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

        TimelineSnapshot DetachedSnapshot()
        {
            var writer = default(TimelineSnapshotter);
            var captured = default(TimelineSnapshot);
            var copy = default(TimelineSnapshot);
            try
            {
                Assert.IsTrue(writer.Capture(_entities, ref captured));
                copy = TimelineSnapshot.Create(global::Unity.Collections.Allocator.Persistent);
                copy.Data.AddRange(captured.Data.GetUnsafeReadOnlyPtr(), captured.Length);
                return copy;
            }
            catch
            {
                if (copy.IsCreated) copy.Dispose();
                throw;
            }
            finally
            {
                if (captured.IsCreated) captured.Dispose();
                writer.Dispose();
            }
        }

        [TestCase("direct", true)]
        [TestCase("snapshot", true)]
        [TestCase("rewind-default", true)]
        [TestCase("rewind-kept", true)]
        [TestCase("rewind-left", true)]
        [TestCase("snapshot", false)]
        [TestCase("rewind-default", false)]
        [TestCase("rewind-kept", false)]
        public void RestoredOwnerStillStopsOnlyItsRoutedChild(string mode, bool ownerPlays)
        {
            Owner(ownerPlays, true);
            var route = StartPicked();
            var directKey = StartDirect(route);
            var reader = default(TimelineSnapshotter);
            var image = default(TimelineSnapshot);
            var history = default(TlRewindBuffer);
            try
            {
                long savedTick = -1;
                if (mode == "snapshot")
                {
                    image = DetachedSnapshot();
                }
                else if (mode != "direct")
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

                if (mode == "snapshot")
                    Assert.IsTrue(reader.Restore(_entities, in image));
                else
                {
                    history.Record(_entities);
                    Assert.Greater(history.Latest, savedTick);
                    Assert.IsTrue(history.GoTo(_entities, savedTick));
                    history.Resume(_entities);
                }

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
                if (image.IsCreated) image.Dispose();
                reader.Dispose();
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SelectedSnapshotRestoresTheRouteAndStopsOnlyTheRoutedChild(bool ownerPlays)
        {
            Owner(ownerPlays, true);
            var route = StartPicked();
            var directKey = StartDirect(route);
            var selected = new TimelineCompanionOwners(_entities, new[] { _owner, _actor });
            var savedChildTick = LiveTick(_actor, route.Key);
            var savedDirectTick = LiveTick(_actor, directKey);
            var savedOwnerTick = LiveTick(_owner, OwnerKey);
            var reader = default(TimelineSnapshotter);
            var image = default(TimelineSnapshot);
            try
            {
                Assert.IsTrue(reader.Capture(_entities, ref image));
                Assert.AreEqual(1, StopOwner(route.Key));
                Assert.IsFalse(Live(_owner, OwnerKey));
                Assert.IsFalse(Live(_actor, route.Key));
                Assert.Greater(LiveTick(_actor, directKey), savedDirectTick);
                Assert.AreEqual(0, _entities.GetBuffer<TlPickedRun>(_owner, true).Length);

                Assert.IsTrue(reader.Restore(_entities, in image, selected), "The selected-owner restore must accept the original same-world image");
                Assert.AreEqual(ownerPlays, _entities.HasBuffer<Playback>(_owner));
                Assert.AreEqual(ownerPlays, Live(_owner, OwnerKey));
                Assert.AreEqual(savedOwnerTick, LiveTick(_owner, OwnerKey));
                Assert.AreEqual(savedChildTick, LiveTick(_actor, route.Key));
                Assert.AreEqual(savedDirectTick, LiveTick(_actor, directKey));
                Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_owner, true).Length);
                Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_actor, true).Length);

                var restoredCount = _entities.GetBuffer<TlPickedRun>(_owner, true).Length;
                var restoredRoute = restoredCount == 1 ? _entities.GetBuffer<TlPickedRun>(_owner, true)[0] : default;
                var second = StopOwner(route.Key);
                Assert.IsFalse(Live(_owner, OwnerKey));
                Assert.IsTrue(Live(_actor, directKey), "An independent direct play survives the selected restore and stop");
                Assert.IsTrue(second == 1 && !Live(_actor, route.Key),
                    $"Selected restore must stop its routed child: forwarded={second}, restoredRoutes={restoredCount}");
                Assert.AreEqual(1, restoredCount);
                SameRoute(route, restoredRoute);
                Assert.AreEqual(0, _entities.GetBuffer<TlPickedRun>(_owner, true).Length);
            }
            finally
            {
                if (image.IsCreated) image.Dispose();
                reader.Dispose();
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

        [Test]
        public void SnapshotRestoresAnEmptyPickedRouteWithoutStoppingTheDirectPlayback()
        {
            Owner(false, true);
            var prior = StartPicked();
            var directKey = StartDirect(prior);
            Assert.AreEqual(1, StopOwner(prior.Key));
            Consume();
            Assert.IsTrue(_entities.HasBuffer<TlPickedRun>(_owner));
            Assert.AreEqual(0, _entities.GetBuffer<TlPickedRun>(_owner, true).Length);
            Assert.IsFalse(Live(_actor, prior.Key));
            var savedTick = LiveTick(_actor, directKey);
            Assert.GreaterOrEqual(savedTick, 0);
            Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_owner, true).Length);
            Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_actor, true).Length);

            var reader = default(TimelineSnapshotter);
            var image = default(TimelineSnapshot);
            try
            {
                image = DetachedSnapshot();
                var later = StartPicked();
                SameRoute(prior, later);
                Assert.AreNotEqual(directKey, later.Key);
                AssertRoute(later);
                Assert.IsTrue(Live(_actor, later.Key));
                Assert.Greater(LiveTick(_actor, directKey), savedTick);

                Assert.IsTrue(reader.Restore(_entities, in image));
                Assert.IsTrue(_entities.HasBuffer<TlPickedRun>(_owner));
                Assert.AreEqual(0, _entities.GetBuffer<TlPickedRun>(_owner, true).Length);
                Assert.IsFalse(_entities.HasBuffer<Playback>(_owner));
                Assert.AreEqual(_actor, _entities.GetBuffer<TlPickedActor>(_owner, true)[0].Found);
                Assert.AreEqual(Cue, _entities.GetBuffer<TlTimelineSet>(_owner, true)[0].Id);
                Assert.IsFalse(Live(_actor, later.Key));
                Assert.AreEqual(savedTick, LiveTick(_actor, directKey));
                Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_owner, true).Length);
                Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_actor, true).Length);

                Assert.AreEqual(0, StopOwner(later.Key), "An empty restored route must not forward a fresh stop");
                Assert.IsFalse(Live(_actor, later.Key));
                Assert.IsTrue(Live(_actor, directKey));
                Assert.AreEqual(0, _entities.GetBuffer<TlPickedRun>(_owner, true).Length);
            }
            finally
            {
                if (image.IsCreated) image.Dispose();
                reader.Dispose();
            }
        }

        [Test]
        public void SnapshotRestoresAReservationAfterItsChildNaturallyExpires()
        {
            var timeline = (global::Tl.LibraryTimeline*)_memory;
            timeline->Loop = 0;
            timeline->Duration = 8;
            Owner(false, true);
            var route = StartPicked();
            for (var i = 0; i < 10; i++)
            {
                ForwardPicks();
                Consume();
            }
            Assert.AreEqual(0, _entities.GetBuffer<Playback>(_actor, true).Length);
            Assert.AreEqual(0, _entities.GetBuffer<PlaybackSideState>(_actor, true).Length);
            AssertRoute(route);

            var directKey = route.Key == uint.MaxValue ? 1u : route.Key + 1u;
            _entities.GetBuffer<TimelineRequest>(_actor).Add(TimelineRequest.Start(-1, Cue, 0, directKey));
            Consume();
            var savedTick = LiveTick(_actor, directKey);
            Assert.GreaterOrEqual(savedTick, 0);
            Assert.IsFalse(Live(_actor, route.Key));
            Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_owner, true).Length);
            Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_actor, true).Length);

            var reader = default(TimelineSnapshotter);
            var image = default(TimelineSnapshot);
            try
            {
                image = DetachedSnapshot();
                Assert.AreEqual(1, StopOwner(route.Key));
                Assert.AreEqual(0, _entities.GetBuffer<TlPickedRun>(_owner, true).Length);
                Assert.IsFalse(Live(_actor, route.Key));
                Assert.Greater(LiveTick(_actor, directKey), savedTick);

                Assert.IsTrue(reader.Restore(_entities, in image));
                AssertRoute(route);
                Assert.IsFalse(Live(_actor, route.Key));
                var sides = _entities.GetBuffer<PlaybackSideState>(_actor, true);
                Assert.AreEqual(1, sides.Length);
                Assert.AreEqual(directKey, sides[0].InstanceKey);
                Assert.AreEqual(savedTick, LiveTick(_actor, directKey));
                Assert.AreEqual(1, StopOwner(route.Key), "The expired reservation still forwards its exact stop");
                Assert.IsFalse(Live(_actor, route.Key));
                Assert.IsTrue(Live(_actor, directKey));
                Assert.AreEqual(0, _entities.GetBuffer<TlPickedRun>(_owner, true).Length);
            }
            finally
            {
                if (image.IsCreated) image.Dispose();
                reader.Dispose();
            }
        }

        [Test]
        public void SnapshotRestoresTheAlreadyForwardedStartAndBothPendingQueues()
        {
            Owner(true, true);
            var prior = StartPicked();
            var directKey = StartDirect(prior);
            Assert.AreEqual(1, StopOwner(prior.Key));
            Assert.IsFalse(Live(_owner, OwnerKey));
            Assert.IsFalse(Live(_actor, prior.Key));
            Assert.IsTrue(Live(_actor, directKey));
            var savedTick = LiveTick(_actor, directKey);

            _entities.GetBuffer<TimelineRequest>(_owner).Add(TimelineRequest.Start(-1, Cue, 0, OwnerKey));
            ForwardPicks();
            AssertRoute(prior);

            void PendingStart(Entity entity, uint key)
            {
                var requests = _entities.GetBuffer<TimelineRequest>(entity, true);
                Assert.AreEqual(1, requests.Length);
                Assert.AreEqual(global::Tl.RequestOp.Start, requests[0].Op);
                Assert.AreEqual(-1, requests[0].Slot);
                Assert.AreEqual(Cue, requests[0].Timeline);
                Assert.AreEqual(0, requests[0].At);
                Assert.AreEqual(key, requests[0].InstanceKey);
                Assert.IsFalse(requests[0].Asset.IsValid);
            }

            PendingStart(_owner, OwnerKey);
            PendingStart(_actor, prior.Key);
            Assert.IsFalse(Live(_owner, OwnerKey));
            Assert.IsFalse(Live(_actor, prior.Key));

            var reader = default(TimelineSnapshotter);
            var image = default(TimelineSnapshot);
            try
            {
                image = DetachedSnapshot();
                Consume();
                AssertRoute(prior);
                var ownerTick = LiveTick(_owner, OwnerKey);
                var childTick = LiveTick(_actor, prior.Key);
                var directTick = LiveTick(_actor, directKey);
                Assert.GreaterOrEqual(ownerTick, 0);
                Assert.GreaterOrEqual(childTick, 0);
                Assert.Greater(directTick, savedTick);
                Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_owner, true).Length);
                Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_actor, true).Length);
                Assert.AreEqual(1, StopOwner(prior.Key));
                Assert.AreEqual(0, _entities.GetBuffer<TlPickedRun>(_owner, true).Length);
                Assert.IsFalse(Live(_owner, OwnerKey));
                Assert.IsFalse(Live(_actor, prior.Key));
                Assert.Greater(LiveTick(_actor, directKey), directTick);

                Assert.IsTrue(reader.Restore(_entities, in image));
                AssertRoute(prior);
                Assert.IsFalse(Live(_owner, OwnerKey));
                Assert.IsFalse(Live(_actor, prior.Key));
                Assert.AreEqual(savedTick, LiveTick(_actor, directKey));
                PendingStart(_owner, OwnerKey);
                PendingStart(_actor, prior.Key);
                Consume();
                Assert.AreEqual(ownerTick, LiveTick(_owner, OwnerKey));
                Assert.AreEqual(childTick, LiveTick(_actor, prior.Key));
                Assert.AreEqual(directTick, LiveTick(_actor, directKey));
                Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_owner, true).Length);
                Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_actor, true).Length);
                AssertRoute(prior);

                Assert.AreEqual(1, StopOwner(prior.Key));
                Assert.IsFalse(Live(_owner, OwnerKey));
                Assert.IsFalse(Live(_actor, prior.Key));
                Assert.IsTrue(Live(_actor, directKey));
            }
            finally
            {
                if (image.IsCreated) image.Dispose();
                reader.Dispose();
            }
        }

        int CaptureImageLength(ref TimelineSnapshotter writer, ref TimelineSnapshot image, ushort expectedVersion)
        {
            Assert.IsTrue(writer.Capture(_entities, ref image));
            Assert.GreaterOrEqual(image.Length, sizeof(uint) + sizeof(ushort));
            ushort version = 0;
            UnsafeUtility.MemCpy(&version, (byte*)image.Data.GetUnsafeReadOnlyPtr() + sizeof(uint), sizeof(ushort));
            Assert.AreEqual(expectedVersion, version);
            return image.Length;
        }

        [TestCase(1)]
        [TestCase(3)]
        public void FullImageAddsOnlyTheRouteTrailerAndEachIdleOwnerRecord(int count)
        {
            const int ownerBytes = 9;
            const int trailerBytes = 28;
            var writer = default(TimelineSnapshotter);
            var image = default(TimelineSnapshot);
            try
            {
                Assert.AreEqual(0, _entities.GetBuffer<Playback>(_actor, true).Length);
                Assert.AreEqual(0, _entities.GetBuffer<PlaybackSideState>(_actor, true).Length);
                var empty = CaptureImageLength(ref writer, ref image, 8);
                _entities.GetBuffer<TimelineRequest>(_actor).Add(TimelineRequest.Start(-1, Cue));
                _requests.Update(_world.Unmanaged);
                _advance.Update(_world.Unmanaged);
                _entities.CompleteAllTrackedJobs();
                {
                    var slots = _entities.GetBuffer<Playback>(_actor, true);
                    Assert.AreEqual(1, slots.Length);
                    Assert.AreEqual(Cue, slots[0].Timeline);
                    Assert.AreEqual(0, (int)(slots[0].Flags & global::Tl.PlaybackFlags.HasSideState));
                }
                Assert.AreEqual(0, _entities.GetBuffer<PlaybackSideState>(_actor, true).Length);
                Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_actor, true).Length);
                var core = CaptureImageLength(ref writer, ref image, 8);
                Assert.AreEqual(empty + sizeof(global::Tl.Playback), core, "An unkeyed ordinary playback adds just its payload");

                var ignored = _entities.CreateEntity(typeof(TlPickedActor));
                Assert.IsFalse(_entities.HasBuffer<TlPickedRun>(ignored));
                Assert.IsFalse(_entities.HasBuffer<TlTimelineSet>(ignored));
                Assert.AreEqual(core, CaptureImageLength(ref writer, ref image, 8), "A pick buffer alone does not make an eligible route owner");

                var owners = new Entity[count];
                for (var i = 0; i < count; i++)
                {
                    Owner(false, false);
                    owners[i] = _owner;
                    Assert.IsFalse(_entities.HasBuffer<Playback>(_owner));
                    Assert.IsFalse(_entities.HasBuffer<TlPickedRun>(_owner));
                    Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_owner, true).Length);
                }

                var absent = core + trailerBytes + count * ownerBytes;
                Assert.AreEqual(absent, CaptureImageLength(ref writer, ref image, 9));
                Assert.AreEqual(core, RouteTrailer(in image));

                for (var i = 0; i < count; i++)
                {
                    _entities.AddBuffer<TlPickedRun>(owners[i]);
                    Assert.AreEqual(0, _entities.GetBuffer<TlPickedRun>(owners[i], true).Length);
                    Assert.AreEqual(absent + (i + 1) * sizeof(int), CaptureImageLength(ref writer, ref image, 9));
                    Assert.AreEqual(core, RouteTrailer(in image));
                }
                Assert.AreEqual(1, _entities.GetBuffer<Playback>(_actor, true).Length);
                Assert.AreEqual(0, _entities.GetBuffer<PlaybackSideState>(_actor, true).Length);
            }
            finally
            {
                if (image.IsCreated) image.Dispose();
                writer.Dispose();
            }
        }

        struct SystemProbe : IComponentData { public int Id; }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void ASystemWithPickBuffersIsNotAnOwnerUnlessItHasARouteBuffer(bool plays, bool marked)
        {
            _entities.AddComponentData(_advance, new SystemProbe { Id = 1 });
            using var systems = new EntityQueryBuilder(global::Unity.Collections.Allocator.Temp).WithAll<SystemProbe>()
                .WithOptions(EntityQueryOptions.IncludeSystems).Build(_entities);
            var system = systems.GetSingletonEntity();
            using var baseline = DetachedSnapshot();
            _entities.AddBuffer<TlPickedActor>(system);
            _entities.AddBuffer<TlTimelineSet>(system);
            _entities.AddBuffer<TimelineRequest>(system);
            if (plays) _entities.AddBuffer<Playback>(system);
            if (marked) _entities.AddBuffer<TlPickedRun>(system);
            ForwardPicks();
            Assert.AreEqual(marked, _entities.HasBuffer<TlPickedRun>(system));

            var writer = default(TimelineSnapshotter);
            var image = default(TimelineSnapshot);
            try
            {
                if (marked && plays)
                {
                    Assert.IsFalse(writer.Capture(_entities, ref image));
                    return;
                }
                var length = CaptureImageLength(ref writer, ref image, marked ? (ushort)9 : (ushort)8);
                if (marked) Assert.AreEqual(baseline.Length, RouteTrailer(in image));
                else
                {
                    Assert.AreEqual(baseline.Length, length);
                    Assert.AreEqual(0, UnsafeUtility.MemCmp(baseline.Data.GetUnsafeReadOnlyPtr(), image.Data.GetUnsafeReadOnlyPtr(), length));
                }
                Assert.IsTrue(writer.Restore(_entities, in image));
            }
            finally
            {
                if (image.IsCreated) image.Dispose();
                writer.Dispose();
            }
        }

        [Test]
        public void FullSnapshotsChangeFormatOnlyForEligibleOwnersOrRouteBuffers()
        {
            var writer = default(TimelineSnapshotter);
            var image = default(TimelineSnapshot);
            try
            {
                using var ordinary = DetachedSnapshot();
                var core = ordinary.Length;
                var original = (byte*)ordinary.Data.GetUnsafeReadOnlyPtr();
                for (var state = 0; state < 8; state++)
                for (var buffers = 0; buffers < 8; buffers++)
                {
                    var owner = _entities.CreateEntity();
                    if ((buffers & 1) != 0) _entities.AddBuffer<TlPickedActor>(owner);
                    if ((buffers & 2) != 0) _entities.AddBuffer<TlTimelineSet>(owner);
                    if ((buffers & 4) != 0) _entities.AddBuffer<TimelineRequest>(owner);
                    if ((state & 1) != 0) _entities.AddComponent<Disabled>(owner);
                    if ((state & 2) != 0) _entities.AddComponent<Prefab>(owner);
                    if ((state & 4) != 0) _entities.AddComponent<TlDestroyed>(owner);
                    for (var marker = 0; marker <= 1; marker++)
                    {
                        if (marker != 0) _entities.AddBuffer<TlPickedRun>(owner);
                        var affected = marker != 0 || (buffers == 7 && state == 0);
                        var length = CaptureImageLength(ref writer, ref image, affected ? (ushort)9 : (ushort)8);
                        var data = (byte*)image.Data.GetUnsafeReadOnlyPtr();
                        Assert.AreEqual(core + (affected ? 28 + 9 + marker * sizeof(int) : 0), length);
                        if (affected) Assert.AreEqual(core, RouteTrailer(in image));
                        const int afterVersion = sizeof(uint) + sizeof(ushort);
                        Assert.AreEqual(0, UnsafeUtility.MemCmp(original, data, sizeof(uint)));
                        Assert.AreEqual(0, UnsafeUtility.MemCmp(original + afterVersion, data + afterVersion, core - afterVersion));
                        Assert.IsTrue(writer.Restore(_entities, in image));
                    }
                    _entities.RemoveComponent<TlPickedRun>(owner);
                    _entities.DestroyEntity(owner);
                }
                Assert.AreEqual(core, CaptureImageLength(ref writer, ref image, 8));
                Assert.AreEqual(0, UnsafeUtility.MemCmp(original, image.Data.GetUnsafeReadOnlyPtr(), core));
            }
            finally
            {
                if (image.IsCreated) image.Dispose();
                writer.Dispose();
            }
        }

        [Test]
        public void FullImageCountsTheDisabledOwnerUntilItsRouteCleanup()
        {
            const int routedOwnerBytes = 28 + 9 + sizeof(int) + 23;
            Owner(false, true);
            var route = StartPicked();
            var writer = default(TimelineSnapshotter);
            var image = default(TimelineSnapshot);
            try
            {
                var enabled = CaptureImageLength(ref writer, ref image, 9);
                var core = RouteTrailer(in image);
                Assert.AreEqual(core + routedOwnerBytes, enabled);
                Assert.IsTrue(Live(_actor, route.Key));

                _entities.AddComponent<Disabled>(_owner);
                Assert.IsTrue(_entities.HasComponent<Disabled>(_owner));
                AssertRoute(route);
                Assert.IsTrue(Live(_actor, route.Key));
                Assert.AreEqual(enabled, CaptureImageLength(ref writer, ref image, 9));
                Assert.AreEqual(core, RouteTrailer(in image));

                ForwardPicks();
                Assert.AreEqual(1, QueuedStop(route.Key));
                Assert.IsFalse(_entities.HasBuffer<TlPickedRun>(_owner));
                Assert.IsTrue(_entities.HasComponent<Disabled>(_owner));
                Assert.IsTrue(_entities.HasBuffer<TlPickedActor>(_owner));
                Assert.IsTrue(_entities.HasBuffer<TlTimelineSet>(_owner));
                Assert.IsTrue(_entities.HasBuffer<TimelineRequest>(_owner));
                Consume();
                Assert.IsFalse(Live(_actor, route.Key));
                Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_actor, true).Length);
                CaptureImageLength(ref writer, ref image, 8);
            }
            finally
            {
                if (image.IsCreated) image.Dispose();
                writer.Dispose();
            }
        }

        [Test]
        public void FullImageCountsAReservedRouteAfterNaturalCompletionWithoutAnyLivePlaybackKey()
        {
            const int entryBytes = 23;
            var timeline = (global::Tl.LibraryTimeline*)_memory;
            timeline->Loop = 0;
            timeline->Duration = 8;
            Owner(false, true);
            var writer = default(TimelineSnapshotter);
            var image = default(TimelineSnapshot);
            try
            {
                Assert.AreEqual(0, _entities.GetBuffer<Playback>(_actor, true).Length);
                Assert.AreEqual(0, _entities.GetBuffer<PlaybackSideState>(_actor, true).Length);
                Assert.AreEqual(0, _entities.GetBuffer<TlPickedRun>(_owner, true).Length);
                var empty = CaptureImageLength(ref writer, ref image, 9);
                var core = RouteTrailer(in image);
                Assert.AreEqual(core + 41, empty);

                var route = StartPicked();
                for (var i = 0; i < 10; i++)
                {
                    ForwardPicks();
                    Consume();
                }

                Assert.AreEqual(0, _entities.GetBuffer<Playback>(_actor, true).Length);
                Assert.AreEqual(0, _entities.GetBuffer<PlaybackSideState>(_actor, true).Length);
                Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_actor, true).Length);
                Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_owner, true).Length);
                AssertRoute(route);
                Assert.AreEqual(empty + entryBytes, CaptureImageLength(ref writer, ref image, 9));
                Assert.AreEqual(core, RouteTrailer(in image), "The retained reservation does not add a playback or a side record");

                Assert.AreEqual(1, StopOwner(route.Key));
                Assert.AreEqual(0, _entities.GetBuffer<TlPickedRun>(_owner, true).Length);
                Assert.AreEqual(0, _entities.GetBuffer<Playback>(_actor, true).Length);
                Assert.AreEqual(0, _entities.GetBuffer<PlaybackSideState>(_actor, true).Length);
                Assert.AreEqual(empty, CaptureImageLength(ref writer, ref image, 9));
                Assert.AreEqual(core, RouteTrailer(in image));
            }
            finally
            {
                if (image.IsCreated) image.Dispose();
                writer.Dispose();
            }
        }

        const int RouteHeaderBytes = sizeof(ulong) + 4 * sizeof(int);

        static int RouteTrailer(in TimelineSnapshot image)
        {
            Assert.GreaterOrEqual(image.Length, sizeof(uint) + sizeof(ushort) + RouteHeaderBytes + sizeof(int));
            var bytes = (byte*)image.Data.GetUnsafeReadOnlyPtr();
            ushort format = 0;
            int offset = 0;
            UnsafeUtility.MemCpy(&format, bytes + sizeof(uint), sizeof(ushort));
            UnsafeUtility.MemCpy(&offset, bytes + image.Length - sizeof(int), sizeof(int));
            Assert.AreEqual((ushort)9, format);
            Assert.GreaterOrEqual(offset, sizeof(uint) + sizeof(ushort));
            Assert.LessOrEqual(offset, image.Length - sizeof(int) - RouteHeaderBytes);
            return offset;
        }

        static void SetRouteFooter(ref TimelineSnapshot image, int offset)
        {
            Assert.GreaterOrEqual(image.Length, sizeof(int));
            UnsafeUtility.MemCpy((byte*)image.Data.GetUnsafePtr() + image.Length - sizeof(int), &offset, sizeof(int));
        }

        static byte[] BufferWords<T>(DynamicBuffer<T> buffer) where T : unmanaged, IBufferElementData
        {
            var length = buffer.Length;
            var capacity = buffer.Capacity;
            var bytes = checked(length * sizeof(T));
            var result = new byte[checked(2 * sizeof(int) + bytes)];
            fixed (byte* p = result)
            {
                UnsafeUtility.MemCpy(p, &length, sizeof(int));
                UnsafeUtility.MemCpy(p + sizeof(int), &capacity, sizeof(int));
                if (bytes != 0)
                    UnsafeUtility.MemCpy(p + 2 * sizeof(int), buffer.GetUnsafeReadOnlyPtr(), bytes);
            }
            return result;
        }

        byte[][] RouteWords() => new[]
        {
            BufferWords(_entities.GetBuffer<TlPickedRun>(_owner, true)),
            BufferWords(_entities.GetBuffer<TlPickedActor>(_owner, true)),
            BufferWords(_entities.GetBuffer<TlTimelineSet>(_owner, true)),
            BufferWords(_entities.GetBuffer<TimelineRequest>(_owner, true)),
            BufferWords(_entities.GetBuffer<Playback>(_actor, true)),
            BufferWords(_entities.GetBuffer<PlaybackSideState>(_actor, true)),
            BufferWords(_entities.GetBuffer<TimelineRequest>(_actor, true)),
        };

        void SameRouteWords(byte[][] expected)
        {
            var actual = RouteWords();
            Assert.AreEqual(expected.Length, actual.Length);
            for (var i = 0; i < expected.Length; i++)
                CollectionAssert.AreEqual(expected[i], actual[i], $"Owner or player buffer {i} changed on refusal");
        }

        void RefusesDamagedRouteImage(string damage)
        {
            Owner(false, true);
            var route = StartPicked();
            var directKey = StartDirect(route);
            var reader = default(TimelineSnapshotter);
            var valid = default(TimelineSnapshot);
            var bad = default(TimelineSnapshot);
            World foreign = null;
            try
            {
                valid = DetachedSnapshot();
                var offset = RouteTrailer(in valid);
                var entryBytes = sizeof(Entity) + sizeof(int) + sizeof(ushort) + 2 * sizeof(uint) + sizeof(byte);
                Assert.AreEqual(RouteHeaderBytes + sizeof(Entity) + sizeof(byte) + sizeof(int) + entryBytes,
                    valid.Length - offset - sizeof(int));
                var savedTick = LiveTick(_actor, directKey);
                bad = TimelineSnapshot.Create(global::Unity.Collections.Allocator.Persistent);
                bad.Data.AddRange(valid.Data.GetUnsafeReadOnlyPtr(), valid.Length);
                switch (damage)
                {
                    case "negative":
                        SetRouteFooter(ref bad, int.MinValue);
                        break;
                    case "header":
                        SetRouteFooter(ref bad, 0);
                        break;
                    case "huge":
                        SetRouteFooter(ref bad, int.MaxValue);
                        break;
                    case "empty-trailer":
                        SetRouteFooter(ref bad, bad.Length - sizeof(int));
                        break;
                    case "short-route":
                        Assert.Greater(bad.Length - sizeof(int) - offset, RouteHeaderBytes);
                        bad.Data.ResizeUninitialized(bad.Length - 1);
                        SetRouteFooter(ref bad, offset);
                        break;
                    case "extra-trailer":
                        bad.Data.ResizeUninitialized(bad.Length + 1);
                        bad.Data[bad.Length - sizeof(int) - 1] = 0;
                        SetRouteFooter(ref bad, offset);
                        break;
                    case "foreign-world":
                    {
                        foreign = new World("DifferentSnapshotWorld");
                        ulong original = 0;
                        UnsafeUtility.MemCpy(&original, (byte*)bad.Data.GetUnsafeReadOnlyPtr() + offset, sizeof(ulong));
                        Assert.AreEqual(_world.SequenceNumber, original);
                        var sequence = foreign.SequenceNumber;
                        Assert.AreNotEqual(original, sequence);
                        UnsafeUtility.MemCpy((byte*)bad.Data.GetUnsafePtr() + offset, &sequence, sizeof(ulong));
                        break;
                    }
                    default:
                        Assert.Fail("Unknown damaged route image");
                        break;
                }

                Assert.AreEqual(1, StopOwner(route.Key));
                Assert.IsFalse(Live(_actor, route.Key));
                var directTick = LiveTick(_actor, directKey);
                Assert.Greater(directTick, savedTick);
                var pending = directKey == uint.MaxValue ? 1u : directKey + 1u;
                if (pending == route.Key) pending = pending == uint.MaxValue ? 1u : pending + 1u;
                _entities.GetBuffer<TimelineRequest>(_actor).Add(TimelineRequest.Start(-1, Cue, 0, pending));
                Assert.AreEqual(1, _entities.GetBuffer<TimelineRequest>(_actor, true).Length);
                _entities.SetComponentData(_library, new TimelineStep { Forward = false });
                var playing = _entities.IsComponentEnabled<TimelinePlaying>(_actor);
                var before = RouteWords();

                Assert.IsFalse(reader.Restore(_entities, in bad), damage);
                SameRouteWords(before);
                Assert.AreEqual(playing, _entities.IsComponentEnabled<TimelinePlaying>(_actor));
                Assert.IsFalse(_entities.GetComponentData<TimelineStep>(_library).Forward);
                Assert.IsFalse(Live(_actor, route.Key));
                Assert.AreEqual(directTick, LiveTick(_actor, directKey));

                Assert.IsTrue(reader.Restore(_entities, in valid), "The identical unmodified image remains restorable");
                Assert.IsTrue(_entities.GetComponentData<TimelineStep>(_library).Forward);
                AssertRoute(route);
                Assert.IsTrue(Live(_actor, route.Key));
                Assert.AreEqual(savedTick, LiveTick(_actor, directKey));
                Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_actor, true).Length);
            }
            finally
            {
                if (bad.IsCreated) bad.Dispose();
                if (valid.IsCreated) valid.Dispose();
                reader.Dispose();
                if (foreign != null && foreign.IsCreated) foreign.Dispose();
            }
        }

        [Test]
        public void SnapshotRefusesRouteKeyMissingFromSavedSides()
        {
            Owner(false, true);
            var route = StartPicked();
            var directKey = StartDirect(route);
            _entities.AddComponentData(_library, new TimelineKindClock { Now = 11 });
            var reader = default(TimelineSnapshotter);
            var valid = default(TimelineSnapshot);
            var bad = default(TimelineSnapshot);
            try
            {
                valid = DetachedSnapshot();
                var offset = RouteTrailer(in valid);
                var keyOffset = offset + RouteHeaderBytes + sizeof(Entity) + sizeof(byte) + sizeof(int)
                    + sizeof(Entity) + sizeof(int) + sizeof(ushort) + sizeof(uint);
                Assert.AreEqual(valid.Length - sizeof(int), keyOffset + sizeof(uint) + sizeof(byte));
                uint storedKey = 0;
                var bytes = (byte*)valid.Data.GetUnsafeReadOnlyPtr();
                UnsafeUtility.MemCpy(&storedKey, bytes + keyOffset, sizeof(uint));
                Assert.AreEqual(route.Key, storedKey);
                Assert.AreEqual((byte)2, bytes[keyOffset + sizeof(uint)]);
                var wrongKey = directKey == uint.MaxValue ? 1u : directKey + 1u;
                if (wrongKey == route.Key) wrongKey = wrongKey == uint.MaxValue ? 1u : wrongKey + 1u;
                Assert.AreNotEqual(0u, wrongKey);
                Assert.AreNotEqual(route.Key, wrongKey);
                Assert.AreNotEqual(directKey, wrongKey);
                Assert.IsFalse(Live(_actor, wrongKey));
                bad = TimelineSnapshot.Create(global::Unity.Collections.Allocator.Persistent);
                bad.Data.AddRange(valid.Data.GetUnsafeReadOnlyPtr(), valid.Length);
                UnsafeUtility.MemCpy((byte*)bad.Data.GetUnsafePtr() + keyOffset, &wrongKey, sizeof(uint));

                var savedChildTick = LiveTick(_actor, route.Key);
                var savedDirectTick = LiveTick(_actor, directKey);
                Consume();
                var childTick = LiveTick(_actor, route.Key);
                var directTick = LiveTick(_actor, directKey);
                Assert.Greater(childTick, savedChildTick);
                Assert.Greater(directTick, savedDirectTick);
                AssertRoute(route);
                _entities.SetComponentData(_library, new TimelineStep { Forward = false });
                _entities.SetComponentData(_library, new TimelineKindClock { Now = 21 });
                var playing = _entities.IsComponentEnabled<TimelinePlaying>(_actor);
                var before = RouteWords();

                Assert.IsFalse(reader.Restore(_entities, in bad), "A keyed route must have its own side in the saved playback image");
                SameRouteWords(before);
                AssertRoute(route);
                Assert.AreEqual(playing, _entities.IsComponentEnabled<TimelinePlaying>(_actor));
                Assert.IsFalse(_entities.GetComponentData<TimelineStep>(_library).Forward);
                Assert.AreEqual(21, _entities.GetComponentData<TimelineKindClock>(_library).Now);
                Assert.AreEqual(childTick, LiveTick(_actor, route.Key));
                Assert.AreEqual(directTick, LiveTick(_actor, directKey));

                _entities.SetComponentData(_library, new TimelineStep { Forward = true });
                Assert.AreEqual(1, StopOwner(route.Key));
                Assert.IsFalse(Live(_actor, route.Key));
                Assert.IsTrue(Live(_actor, directKey));
                Assert.IsTrue(reader.Restore(_entities, in valid));
                AssertRoute(route);
                Assert.AreEqual(savedChildTick, LiveTick(_actor, route.Key));
                Assert.AreEqual(savedDirectTick, LiveTick(_actor, directKey));
                Assert.AreEqual(11, _entities.GetComponentData<TimelineKindClock>(_library).Now);
                Assert.IsTrue(_entities.GetComponentData<TimelineStep>(_library).Forward);
            }
            finally
            {
                if (bad.IsCreated) bad.Dispose();
                if (valid.IsCreated) valid.Dispose();
                reader.Dispose();
            }
        }


        [TestCase("negative")]
        [TestCase("header")]
        [TestCase("huge")]
        [TestCase("empty-trailer")]
        [TestCase("short-route")]
        [TestCase("extra-trailer")]
        public void SnapshotRefusesMalformedRouteFooterAndTrailerBeforeChangingPlayback(string damage)
            => RefusesDamagedRouteImage(damage);

        [Test]
        public void SnapshotRefusesForeignRouteWorldBeforeChangingPlayback()
            => RefusesDamagedRouteImage("foreign-world");

        [Test]
        public void SnapshotRefusesUnrelatedOrdinaryPlayerSetOrderChangeBeforeChangingPlayback()
        {
            Owner(false, true);
            var route = StartPicked();
            var directKey = StartDirect(route);
            var other = _entities.CreateEntity(typeof(Playback), typeof(TimelineRequest), typeof(PlaybackSideState),
                typeof(TimelinePlaying), typeof(TlTimelineSet));
            _entities.SetComponentEnabled<TimelinePlaying>(other, false);
            _entities.GetBuffer<TlTimelineSet>(other).Add(new TlTimelineSet { Id = Cue });
            _entities.GetBuffer<TimelineRequest>(other).Add(TimelineRequest.Start(-1, Cue, 0, 99u));
            Consume();
            Assert.IsTrue(Live(other, 99u));
            Assert.IsFalse(_entities.HasBuffer<TlPickedActor>(other));
            Assert.IsFalse(_entities.HasBuffer<TlPickedRun>(other));

            var reader = default(TimelineSnapshotter);
            var image = default(TimelineSnapshot);
            try
            {
                image = DetachedSnapshot();
                RouteTrailer(in image);
                var savedTick = LiveTick(_actor, directKey);
                var setOrder = _entities.GetComponentOrderVersion<TlTimelineSet>();
                var pickOrder = _entities.GetComponentOrderVersion<TlPickedActor>();
                var runOrder = _entities.GetComponentOrderVersion<TlPickedRun>();
                Consume();
                Assert.Greater(LiveTick(_actor, directKey), savedTick);
                _entities.AddComponent<Disabled>(other);
                Assert.IsTrue(_entities.HasComponent<Disabled>(other));
                Assert.AreNotEqual(setOrder, _entities.GetComponentOrderVersion<TlTimelineSet>());
                Assert.AreEqual(pickOrder, _entities.GetComponentOrderVersion<TlPickedActor>());
                Assert.AreEqual(runOrder, _entities.GetComponentOrderVersion<TlPickedRun>());

                _entities.SetComponentData(_library, new TimelineStep { Forward = false });
                var playing = _entities.IsComponentEnabled<TimelinePlaying>(_actor);
                var otherPlaying = _entities.IsComponentEnabled<TimelinePlaying>(other);
                var before = RouteWords();
                var otherSlots = BufferWords(_entities.GetBuffer<Playback>(other, true));
                var otherSides = BufferWords(_entities.GetBuffer<PlaybackSideState>(other, true));
                var otherRequests = BufferWords(_entities.GetBuffer<TimelineRequest>(other, true));
                var otherSet = BufferWords(_entities.GetBuffer<TlTimelineSet>(other, true));

                Assert.IsFalse(reader.Restore(_entities, in image), "Even an unrelated player's set order is a format-nine admission guard");
                SameRouteWords(before);
                Assert.AreEqual(playing, _entities.IsComponentEnabled<TimelinePlaying>(_actor));
                Assert.AreEqual(otherPlaying, _entities.IsComponentEnabled<TimelinePlaying>(other));
                Assert.IsFalse(_entities.GetComponentData<TimelineStep>(_library).Forward);
                Assert.IsTrue(_entities.HasComponent<Disabled>(other));
                CollectionAssert.AreEqual(otherSlots, BufferWords(_entities.GetBuffer<Playback>(other, true)));
                CollectionAssert.AreEqual(otherSides, BufferWords(_entities.GetBuffer<PlaybackSideState>(other, true)));
                CollectionAssert.AreEqual(otherRequests, BufferWords(_entities.GetBuffer<TimelineRequest>(other, true)));
                CollectionAssert.AreEqual(otherSet, BufferWords(_entities.GetBuffer<TlTimelineSet>(other, true)));
                AssertRoute(route);

                using var current = DetachedSnapshot();
                RouteTrailer(in current);
                Assert.IsTrue(reader.Restore(_entities, in current), "A new image after the unrelated change remains usable");
                Assert.IsTrue(_entities.HasComponent<Disabled>(other));
                AssertRoute(route);
            }
            finally
            {
                if (image.IsCreated) image.Dispose();
                reader.Dispose();
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LegacySnapshotRefusesOnlyALaterRouteThatTouchesItsPlayers(bool disjoint)
        {
            var savedActor = _actor;
            _entities.GetBuffer<TimelineRequest>(savedActor).Add(TimelineRequest.Start(-1, Cue));
            _requests.Update(_world.Unmanaged);
            _advance.Update(_world.Unmanaged);
            _entities.CompleteAllTrackedJobs();

            int DirectTick()
            {
                var slots = _entities.GetBuffer<Playback>(savedActor, true);
                Assert.GreaterOrEqual(slots.Length, 1);
                Assert.AreEqual(Cue, slots[0].Timeline);
                Assert.AreEqual(0, (int)(slots[0].Flags & (global::Tl.PlaybackFlags.HasSideState | global::Tl.PlaybackFlags.Stopping)));
                return slots[0].Tick;
            }

            var savedTick = DirectTick();
            var reader = default(TimelineSnapshotter);
            var image = default(TimelineSnapshot);
            try
            {
                image = DetachedSnapshot();
                Assert.AreEqual((ushort)8, *(ushort*)((byte*)image.Data.GetUnsafeReadOnlyPtr() + sizeof(uint)));
                if (disjoint)
                {
                    _actor = _entities.CreateEntity(typeof(Playback), typeof(TimelineRequest), typeof(PlaybackSideState), typeof(TimelinePlaying));
                    _entities.SetComponentEnabled<TimelinePlaying>(_actor, false);
                }
                Owner(false, true);
                var later = StartPicked();
                Assert.AreEqual(disjoint, later.Actor != savedActor);
                AssertRoute(later);
                var directTick = DirectTick();
                var childTick = LiveTick(_actor, later.Key);
                Assert.Greater(directTick, savedTick);
                Assert.GreaterOrEqual(childTick, 0);
                _entities.SetComponentData(_library, new TimelineStep { Forward = false });

                Assert.AreEqual(disjoint, reader.Restore(_entities, in image), "A legacy image cannot overwrite a player used by a later route");
                Assert.AreEqual(disjoint, _entities.GetComponentData<TimelineStep>(_library).Forward);
                Assert.AreEqual(disjoint ? savedTick : directTick, DirectTick());
                Assert.AreEqual(childTick, LiveTick(_actor, later.Key));
                AssertRoute(later);
                Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_owner, true).Length);
                Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_actor, true).Length);
                Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(savedActor, true).Length);

                Assert.AreEqual(1, StopOwner(later.Key));
                Assert.IsFalse(Live(_actor, later.Key));
                Assert.GreaterOrEqual(DirectTick(), 0);
                Assert.AreEqual(0, _entities.GetBuffer<TlPickedRun>(_owner, true).Length);
            }
            finally
            {
                if (image.IsCreated) image.Dispose();
                reader.Dispose();
            }
        }

        [TestCase(false, false, false)]
        [TestCase(false, true, false)]
        [TestCase(false, false, true)]
        [TestCase(false, true, true)]
        [TestCase(true, false, false)]
        [TestCase(true, true, false)]
        [TestCase(true, false, true)]
        [TestCase(true, true, true)]
        public void LegacySnapshotChecksPendingPickedStartBeforeConsumption(bool disjoint, bool disableOwner, bool disableTarget)
        {
            var savedActor = _actor;
            _entities.GetBuffer<TimelineRequest>(savedActor).Add(TimelineRequest.Start(-1, Cue));
            _requests.Update(_world.Unmanaged);
            _advance.Update(_world.Unmanaged);
            _entities.CompleteAllTrackedJobs();
            _entities.AddComponentData(_library, new TimelineKindClock { Now = 11 });

            int DirectTick()
            {
                var slots = _entities.GetBuffer<Playback>(savedActor, true);
                Assert.GreaterOrEqual(slots.Length, 1);
                Assert.AreEqual(Cue, slots[0].Timeline);
                Assert.AreEqual(0, (int)(slots[0].Flags & (global::Tl.PlaybackFlags.HasSideState | global::Tl.PlaybackFlags.Stopping)));
                return slots[0].Tick;
            }

            var savedTick = DirectTick();
            var reader = default(TimelineSnapshotter);
            var image = default(TimelineSnapshot);
            try
            {
                image = DetachedSnapshot();
                Assert.AreEqual((ushort)8, *(ushort*)((byte*)image.Data.GetUnsafeReadOnlyPtr() + sizeof(uint)));
                _requests.Update(_world.Unmanaged);
                _advance.Update(_world.Unmanaged);
                _entities.CompleteAllTrackedJobs();
                var directTick = DirectTick();
                Assert.Greater(directTick, savedTick);

                if (disjoint)
                {
                    _actor = _entities.CreateEntity(typeof(Playback), typeof(TimelineRequest), typeof(PlaybackSideState), typeof(TimelinePlaying));
                    _entities.SetComponentEnabled<TimelinePlaying>(_actor, false);
                }
                Owner(false, true);
                Assert.IsFalse(_entities.HasBuffer<Playback>(_owner), "The owner is outside the saved playback set");
                Assert.AreEqual(disjoint, _actor != savedActor);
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
                Assert.IsFalse(Live(_actor, route.Key), "Forwarding alone must not consume the pending child start");
                foreach (var entity in new[] { _owner, _actor })
                {
                    var pending = _entities.GetBuffer<TimelineRequest>(entity, true);
                    Assert.AreEqual(1, pending.Length);
                    Assert.AreEqual(global::Tl.RequestOp.Start, pending[0].Op);
                    Assert.AreEqual(Cue, pending[0].Timeline);
                    Assert.AreEqual(-1, pending[0].Slot);
                    Assert.AreEqual(0, pending[0].At);
                    Assert.AreEqual(entity == _owner ? OwnerKey : route.Key, pending[0].InstanceKey);
                    Assert.IsFalse(pending[0].Asset.IsValid);
                }

                if (disableOwner) _entities.AddComponent<Disabled>(_owner);
                if (disableTarget) _entities.AddComponent<Disabled>(_actor);
                _entities.SetComponentData(_library, new TimelineStep { Forward = false });
                _entities.SetComponentData(_library, new TimelineKindClock { Now = 21 });
                var before = RouteWords();
                var actorPlaying = _entities.IsComponentEnabled<TimelinePlaying>(_actor);
                var savedPlaying = _entities.IsComponentEnabled<TimelinePlaying>(savedActor);

                Assert.AreEqual(disjoint, reader.Restore(_entities, in image),
                    "A started route touches the legacy image even before the child's request is consumed");
                SameRouteWords(before);
                AssertRoute(route);
                Assert.IsFalse(Live(_actor, route.Key));
                Assert.AreEqual(disjoint ? savedTick : directTick, DirectTick());
                Assert.AreEqual(disjoint, _entities.GetComponentData<TimelineStep>(_library).Forward);
                Assert.AreEqual(disjoint ? 11 : 21, _entities.GetComponentData<TimelineKindClock>(_library).Now);
                Assert.AreEqual(disableOwner, _entities.HasComponent<Disabled>(_owner));
                Assert.AreEqual(disableTarget, _entities.HasComponent<Disabled>(_actor));
                Assert.AreEqual(actorPlaying, _entities.IsComponentEnabled<TimelinePlaying>(_actor));
                Assert.AreEqual(savedPlaying, _entities.IsComponentEnabled<TimelinePlaying>(savedActor));

                if (disableOwner) _entities.RemoveComponent<Disabled>(_owner);
                if (disableTarget) _entities.RemoveComponent<Disabled>(_actor);
                _entities.SetComponentData(_library, new TimelineStep { Forward = true });
                Consume();
                Assert.IsTrue(Live(_actor, route.Key), "The preserved pending child still starts normally");
                AssertRoute(route);
                Assert.AreEqual(1, StopOwner(route.Key));
                Assert.IsFalse(Live(_actor, route.Key));
                Assert.AreEqual(0, _entities.GetBuffer<TlPickedRun>(_owner, true).Length);
                Assert.GreaterOrEqual(DirectTick(), 0);
            }
            finally
            {
                if (image.IsCreated) image.Dispose();
                reader.Dispose();
            }
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void LegacySnapshotLeavesUnforwardedPickedStartForTheCaller(bool marker, bool disabled)
        {
            _entities.GetBuffer<TimelineRequest>(_actor).Add(TimelineRequest.Start(-1, Cue));
            _requests.Update(_world.Unmanaged);
            _advance.Update(_world.Unmanaged);
            _entities.CompleteAllTrackedJobs();

            int DirectTick()
            {
                var slots = _entities.GetBuffer<Playback>(_actor, true);
                Assert.GreaterOrEqual(slots.Length, 1);
                Assert.AreEqual(Cue, slots[0].Timeline);
                Assert.AreEqual(0, (int)(slots[0].Flags & (global::Tl.PlaybackFlags.HasSideState | global::Tl.PlaybackFlags.Stopping)));
                return slots[0].Tick;
            }

            var saved = DirectTick();
            var reader = default(TimelineSnapshotter);
            var image = default(TimelineSnapshot);
            try
            {
                image = DetachedSnapshot();
                Assert.AreEqual((ushort)8, *(ushort*)((byte*)image.Data.GetUnsafeReadOnlyPtr() + sizeof(uint)));
                _requests.Update(_world.Unmanaged);
                _advance.Update(_world.Unmanaged);
                _entities.CompleteAllTrackedJobs();
                Assert.Greater(DirectTick(), saved);

                Owner(false, marker);
                Assert.IsFalse(_entities.HasBuffer<Playback>(_owner));
                _entities.GetBuffer<TimelineRequest>(_owner).Add(TimelineRequest.Start(-1, Cue, 0, OwnerKey));
                if (disabled) _entities.AddComponent<Disabled>(_owner);
                var pending = BufferWords(_entities.GetBuffer<TimelineRequest>(_owner, true));
                var picks = BufferWords(_entities.GetBuffer<TlPickedActor>(_owner, true));
                var set = BufferWords(_entities.GetBuffer<TlTimelineSet>(_owner, true));
                var empty = marker ? BufferWords(_entities.GetBuffer<TlPickedRun>(_owner, true)) : Array.Empty<byte>();
                if (marker) Assert.AreEqual(0, _entities.GetBuffer<TlPickedRun>(_owner, true).Length);
                Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_actor, true).Length);
                Assert.AreEqual(0, _entities.GetBuffer<PlaybackSideState>(_actor, true).Length);
                _entities.SetComponentData(_library, new TimelineStep { Forward = false });

                Assert.IsTrue(reader.Restore(_entities, in image), "The unforwarded request is outside the legacy image");
                Assert.AreEqual(saved, DirectTick());
                Assert.IsTrue(_entities.GetComponentData<TimelineStep>(_library).Forward);
                Assert.AreEqual(disabled, _entities.HasComponent<Disabled>(_owner));
                Assert.IsFalse(_entities.HasBuffer<Playback>(_owner));
                Assert.AreEqual(marker, _entities.HasBuffer<TlPickedRun>(_owner));
                if (marker) CollectionAssert.AreEqual(empty, BufferWords(_entities.GetBuffer<TlPickedRun>(_owner, true)));
                CollectionAssert.AreEqual(pending, BufferWords(_entities.GetBuffer<TimelineRequest>(_owner, true)));
                CollectionAssert.AreEqual(picks, BufferWords(_entities.GetBuffer<TlPickedActor>(_owner, true)));
                CollectionAssert.AreEqual(set, BufferWords(_entities.GetBuffer<TlTimelineSet>(_owner, true)));
                Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_actor, true).Length);
                Assert.AreEqual(0, _entities.GetBuffer<PlaybackSideState>(_actor, true).Length);

                if (disabled) _entities.RemoveComponent<Disabled>(_owner);
                ForwardPicks();
                var runs = _entities.GetBuffer<TlPickedRun>(_owner, true);
                Assert.AreEqual(1, runs.Length);
                var route = runs[0];
                Assert.AreEqual(_actor, route.Actor);
                Assert.AreEqual(0, route.Pick);
                Assert.AreEqual(Cue, route.Timeline);
                Assert.AreEqual(OwnerKey, route.OwnerKey);
                Assert.AreNotEqual(0u, route.Key);
                Assert.IsFalse(Live(_actor, route.Key));
                var forwarded = _entities.GetBuffer<TimelineRequest>(_actor, true);
                Assert.AreEqual(1, forwarded.Length);
                Assert.AreEqual(global::Tl.RequestOp.Start, forwarded[0].Op);
                Assert.AreEqual(route.Key, forwarded[0].InstanceKey);
                Assert.AreEqual(Cue, forwarded[0].Timeline);

                Consume();
                Assert.IsTrue(Live(_actor, route.Key), "The caller's retained request can still start the child");
                AssertRoute(route);
                Assert.AreEqual(1, StopOwner(route.Key));
                Assert.IsFalse(Live(_actor, route.Key));
                Assert.AreEqual(0, _entities.GetBuffer<TlPickedRun>(_owner, true).Length);
                Assert.GreaterOrEqual(DirectTick(), 0);
            }
            finally
            {
                if (image.IsCreated) image.Dispose();
                reader.Dispose();
            }
        }

        [Test]
        public void LegacySnapshotRefusesALaterOwnerThatWasAlreadyAPlayer()
        {
            var savedOwner = _actor;
            Assert.AreEqual(0, _entities.GetBuffer<Playback>(savedOwner, true).Length);
            Assert.AreEqual(0, _entities.GetBuffer<PlaybackSideState>(savedOwner, true).Length);
            Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(savedOwner, true).Length);
            _entities.AddComponentData(_library, new TimelineKindClock { Now = 11 });

            var reader = default(TimelineSnapshotter);
            var image = default(TimelineSnapshot);
            try
            {
                image = DetachedSnapshot();
                Assert.AreEqual((ushort)8, *(ushort*)((byte*)image.Data.GetUnsafeReadOnlyPtr() + sizeof(uint)));
                _actor = _entities.CreateEntity(typeof(Playback), typeof(TimelineRequest), typeof(PlaybackSideState), typeof(TimelinePlaying));
                _entities.SetComponentEnabled<TimelinePlaying>(_actor, false);
                _owner = savedOwner;
                _ownerPlays = true;
                _entities.AddBuffer<TlPickedRun>(_owner);
                _entities.AddBuffer<TlTimelineSet>(_owner).Add(new TlTimelineSet { Id = Cue });
                _entities.AddBuffer<TlPickedActor>(_owner).Add(new TlPickedActor { Found = _actor, Slot = 0, Set = 0 });

                var route = StartPicked();
                var directKey = StartDirect(route);
                Assert.AreNotEqual(savedOwner, route.Actor);
                AssertRoute(route);
                var ownerTick = LiveTick(_owner, OwnerKey);
                var childTick = LiveTick(_actor, route.Key);
                var directTick = LiveTick(_actor, directKey);
                Assert.GreaterOrEqual(ownerTick, 0);
                Assert.GreaterOrEqual(childTick, 0);
                Assert.GreaterOrEqual(directTick, 0);
                _entities.GetBuffer<TimelineRequest>(_owner).Add(TimelineRequest.StopInstance(-1, OwnerKey));
                _entities.SetComponentData(_library, new TimelineStep { Forward = false });
                _entities.SetComponentData(_library, new TimelineKindClock { Now = 21 });

                Assert.IsFalse(reader.Restore(_entities, in image), "A legacy image cannot overwrite the playback of a later route owner");
                Assert.IsFalse(_entities.GetComponentData<TimelineStep>(_library).Forward);
                Assert.AreEqual(21, _entities.GetComponentData<TimelineKindClock>(_library).Now);
                Assert.AreEqual(ownerTick, LiveTick(_owner, OwnerKey));
                Assert.AreEqual(childTick, LiveTick(_actor, route.Key));
                Assert.AreEqual(directTick, LiveTick(_actor, directKey));
                Assert.AreEqual(1, _entities.GetBuffer<Playback>(_owner, true).Length);
                Assert.AreEqual(1, _entities.GetBuffer<PlaybackSideState>(_owner, true).Length);
                Assert.AreEqual(2, _entities.GetBuffer<Playback>(_actor, true).Length);
                Assert.AreEqual(2, _entities.GetBuffer<PlaybackSideState>(_actor, true).Length);
                AssertRoute(route);
                Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_actor, true).Length);
                var pending = _entities.GetBuffer<TimelineRequest>(_owner, true);
                Assert.AreEqual(1, pending.Length);
                Assert.AreEqual(global::Tl.RequestOp.StopInstance, pending[0].Op);
                Assert.AreEqual(-1, pending[0].Slot);
                Assert.AreEqual(OwnerKey, pending[0].InstanceKey);
            }
            finally
            {
                if (image.IsCreated) image.Dispose();
                reader.Dispose();
            }
        }

        [Test]
        public void SnapshotRestoresAReservationForADeletedActorWithoutStoppingAnotherActor()
        {
            Owner(false, true);
            var route = StartPicked();
            _entities.DestroyEntity(route.Actor);
            Assert.IsFalse(_entities.Exists(route.Actor));
            AssertRoute(route);
            var independent = _entities.CreateEntity(typeof(Playback), typeof(TimelineRequest), typeof(PlaybackSideState), typeof(TimelinePlaying));
            _entities.SetComponentEnabled<TimelinePlaying>(independent, false);
            Assert.AreNotEqual(route.Actor, independent);
            Assert.IsFalse(_entities.Exists(route.Actor));
            _entities.GetBuffer<TimelineRequest>(independent).Add(TimelineRequest.Start(-1, Cue, 0, route.Key));
            Consume();
            var savedTick = LiveTick(independent, route.Key);
            Assert.GreaterOrEqual(savedTick, 0);

            void StopDeletedReservation()
            {
                _entities.GetBuffer<TimelineRequest>(_owner).Add(TimelineRequest.StopInstance(-1, OwnerKey));
                ForwardPicks();
                Assert.AreEqual(0, _entities.GetBuffer<TlPickedRun>(_owner, true).Length);
                Assert.IsFalse(_entities.Exists(route.Actor));
                Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(independent, true).Length);
                Consume();
                Assert.IsTrue(Live(independent, route.Key));
                Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_owner, true).Length);
            }

            var reader = default(TimelineSnapshotter);
            var image = default(TimelineSnapshot);
            try
            {
                image = DetachedSnapshot();
                StopDeletedReservation();
                Assert.Greater(LiveTick(independent, route.Key), savedTick);
                Assert.IsTrue(reader.Restore(_entities, in image));
                AssertRoute(route);
                Assert.IsFalse(_entities.Exists(route.Actor));
                Assert.AreEqual(savedTick, LiveTick(independent, route.Key));
                StopDeletedReservation();
            }
            finally
            {
                if (image.IsCreated) image.Dispose();
                reader.Dispose();
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SnapshotRefusesStaleRouteOnlyOwnerBeforeChangingPlayback(bool deleted)
        {
            Owner(false, true);
            var route = StartPicked();
            var directKey = StartDirect(route);
            var reader = default(TimelineSnapshotter);
            var image = default(TimelineSnapshot);
            try
            {
                image = DetachedSnapshot();
                if (deleted)
                {
                    _entities.DestroyEntity(_owner);
                    Assert.IsTrue(_entities.Exists(_owner));
                    Assert.IsFalse(_entities.HasBuffer<TlPickedActor>(_owner));
                    Assert.IsTrue(_entities.HasBuffer<TlPickedRun>(_owner));
                }
                else _entities.AddComponent<Disabled>(_owner);
                ForwardPicks();
                Assert.AreEqual(1, QueuedStop(route.Key));
                if (deleted)
                {
                    if (_entities.Exists(_owner))
                    {
                        Assert.IsFalse(_entities.HasBuffer<TlPickedRun>(_owner));
                        _entities.DestroyEntity(_owner);
                    }
                    Assert.IsFalse(_entities.Exists(_owner));
                }
                else
                {
                    Assert.IsFalse(_entities.HasBuffer<TlPickedRun>(_owner));
                    _entities.RemoveComponent<Disabled>(_owner);
                }

                Consume();
                Assert.IsFalse(Live(_actor, route.Key));
                var tick = LiveTick(_actor, directKey);
                Assert.GreaterOrEqual(tick, 0);
                Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_actor, true).Length);
                _entities.SetComponentData(_library, new TimelineStep { Forward = false });

                Assert.IsFalse(reader.Restore(_entities, in image), "A stale route owner must fail snapshot preflight");
                Assert.IsFalse(Live(_actor, route.Key));
                Assert.AreEqual(tick, LiveTick(_actor, directKey));
                Assert.AreEqual(0, _entities.GetBuffer<TimelineRequest>(_actor, true).Length);
                Assert.IsFalse(_entities.GetComponentData<TimelineStep>(_library).Forward);
                Assert.AreEqual(!deleted, _entities.Exists(_owner));
                if (!deleted) Assert.IsFalse(_entities.HasBuffer<TlPickedRun>(_owner));
            }
            finally
            {
                if (image.IsCreated) image.Dispose();
                reader.Dispose();
            }
        }
    }
}
