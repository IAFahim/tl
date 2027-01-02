#pragma warning disable CS0618
using System.Collections.Generic;
using NUnit.Framework;
using Tl.Unity;
using Unity.Entities;

namespace KindGame
{
    [TestFixture]
    public class ControlTests
    {
        const byte Locomotion = 1;

        KindWorld _game;

        [SetUp]
        public void SetUp()
        {
            _game = new KindWorld(2);
        }

        [TearDown]
        public void TearDown()
        {
            _game.Dispose();
        }

        void Send(int row, TimelineRequest request) => _game.Entities.GetBuffer<TimelineRequest>(_game.Rows[row]).Add(request);

        void Steps(int count, bool forward = true)
        {
            for (var i = 0; i < count; i++)
                _game.Step(forward);
        }

        void Expect(int tick, float x, float y, int stamina)
        {
            Assert.AreEqual(tick, _game.Slots(0)[0].Tick);
            Assert.AreEqual(x, _game.Motion(0).X);
            Assert.AreEqual(y, _game.Motion(0).Y);
            Assert.AreEqual(stamina, _game.Stamina(0));
        }

        [Test]
        public void SeekLandsWithoutCrossingThenPlaysThroughTheMarkerAgain()
        {
            _game.Start(0, KindWorld.Jump);
            Steps(8);
            Expect(7, 8f, 48f, 9);
            Send(0, TimelineRequest.Seek(0, KindWorld.Jump, 2));
            Steps(1);
            Expect(2, 9f, 54f, 9);
            Steps(3);
            Expect(5, 12f, 72f, 9);
            Steps(1);
            Expect(6, 13f, 78f, 19);
        }

        [Test]
        public void SeekForwardSkipsTheMarkerAndClampsPastTheEnd()
        {
            _game.Start(0, KindWorld.Jump);
            Steps(1);
            Send(0, TimelineRequest.Seek(0, KindWorld.Jump, 9));
            Steps(1);
            Expect(9, 2f, 12f, -1);
            Send(0, TimelineRequest.Seek(0, KindWorld.Jump, 500));
            Steps(1);
            Expect(11, 3f, 18f, -1);
            Steps(1);
            var slots = _game.Slots(0);
            Assert.IsTrue(slots.Length == 0 || slots[0].Timeline == 0);
            Assert.AreEqual(18f, _game.Motion(0).Y);
        }

        [Test]
        public void ASoughtPausedPlaybackLandsAndStaysPausedUntilResumed()
        {
            _game.Start(0, KindWorld.Jump);
            Steps(3);
            Send(0, TimelineRequest.Pause(0, KindWorld.Jump));
            Steps(1);
            Expect(2, 3f, 18f, -1);
            Send(0, TimelineRequest.Seek(0, KindWorld.Jump, 7));
            Steps(1);
            Steps(1, false);
            Expect(7, 3f, 18f, -1);
            Send(0, TimelineRequest.Resume(0, KindWorld.Jump));
            Steps(1);
            Expect(8, 4f, 24f, -1);
        }

        [Test]
        public void ReversingOnePlaybackUndoesItsTicksExactlyParksAtTheStartAndPlaysAgain()
        {
            _game.Start(0, KindWorld.Jump);
            _game.Start(1, KindWorld.Jump);
            Steps(7);
            Expect(6, 7f, 42f, 9);
            Send(0, TimelineRequest.Reverse(0, KindWorld.Jump, true));
            Steps(1);
            Expect(6, 6f, 36f, 19);
            Assert.AreEqual(7, _game.Slots(1)[0].Tick);
            Steps(6);
            Expect(0, 0f, 0f, 20);
            _game.StopAll(1);
            Steps(3);
            Assert.AreEqual(KindWorld.Jump, _game.Slots(0)[0].Timeline);
            Assert.AreEqual(global::Tl.PlaybackRules.Parked | global::Tl.PlaybackFlags.Reverse, _game.Slots(0)[0].Flags);
            Expect(0, 0f, 0f, 20);
            var other = _game.Slots(1);
            Assert.IsTrue(other.Length == 0 || other[0].Timeline == 0);
            _game.Entities.SetComponentData(_game.Rows[1], _game.Entities.GetComponentData<Movement_MotionData>(_game.Rows[0]));
            _game.Entities.SetComponentData(_game.Rows[1], _game.Entities.GetComponentData<Movement_StaminaData>(_game.Rows[0]));
            _game.Start(1, KindWorld.Jump);
            Send(0, TimelineRequest.Reverse(0, KindWorld.Jump, false));
            for (var s = 0; s < 7; s++)
            {
                Steps(1);
                Assert.AreEqual(_game.Slots(1)[0].Tick, _game.Slots(0)[0].Tick);
                Assert.AreEqual(_game.Motion(1).X, _game.Motion(0).X);
                Assert.AreEqual(_game.Motion(1).Y, _game.Motion(0).Y);
                Assert.AreEqual(_game.Stamina(1), _game.Stamina(0));
            }
            Expect(6, 7f, 42f, 29);
        }

        [Test]
        public void ChannelVerbsActOnTheChannelsPlaybackAndChannelZeroDoesNothing()
        {
            _game.Start(0, KindWorld.Jump);
            Steps(3);
            Send(0, TimelineRequest.PauseChannel(0, 0));
            Send(0, TimelineRequest.SeekChannel(0, 0, 9));
            Send(0, TimelineRequest.ReverseChannel(0, 0, true));
            Steps(1);
            Expect(3, 4f, 24f, -1);
            Send(0, TimelineRequest.PauseChannel(0, Locomotion));
            Steps(1);
            Expect(3, 4f, 24f, -1);
            Send(0, TimelineRequest.ResumeChannel(0, Locomotion));
            Steps(1);
            Expect(4, 5f, 30f, -1);
            Send(0, TimelineRequest.SeekChannel(0, Locomotion, 8));
            Steps(1);
            Expect(8, 6f, 36f, -1);
            Send(0, TimelineRequest.ReverseChannel(0, Locomotion, true));
            Steps(1);
            Expect(8, 5f, 30f, -1);
        }
    }

    [TestFixture]
    public class PickedEffectTests
    {
        static readonly ushort[] Timelines = { KindWorld.Jump, KindWorld.PotionHop, KindWorld.Run, KindWorld.RunLegacy, KindWorld.SpeedBoost, KindWorld.Stomp, KindWorld.Vault, KindWorld.Waltz };
        const byte Locomotion = 1;
        const int Boss = 0, Hero = 1;

        KindWorld _game;
        SystemHandle _pick;

        void Play(bool packs)
        {
            _game = new KindWorld(2) { Packs = packs };
            _pick = _game.World.CreateSystem<TlPickRequestSystem>();
            var boss = _game.Rows[Boss];
            _game.Entities.AddBuffer<TlTimelineSet>(boss);
            _game.Entities.AddBuffer<TlPickedActor>(boss);
            for (var i = 0; i < Timelines.Length; i++)
            {
                _game.Entities.GetBuffer<TlTimelineSet>(boss).Add(new TlTimelineSet { Id = Timelines[i] });
                _game.Entities.GetBuffer<TlPickedActor>(boss).Add(new TlPickedActor { Found = _game.Rows[Hero], Slot = i, Set = i });
            }
        }

        [TearDown]
        public void TearDown() => _game.Dispose();

        void Ask(int row, TimelineRequest request) => _game.Entities.GetBuffer<TimelineRequest>(_game.Rows[row]).Add(request);

        void Steps(int count, bool forward = true)
        {
            for (var i = 0; i < count; i++)
            {
                _pick.Update(_game.World.Unmanaged);
                _game.Step(forward);
            }
        }

        string State(int row)
        {
            var slots = new List<string>();
            foreach (var slot in _game.Slots(row))
                if (slot.Timeline != 0 && (slot.Flags & global::Tl.PlaybackFlags.Stopping) == 0) slots.Add(slot.Timeline + " " + (slot.Flags & ~global::Tl.PlaybackFlags.HasSideState) + " " + slot.Rate);
            slots.Sort(System.StringComparer.Ordinal);
            return _game.Motion(row).X + " " + _game.Motion(row).Y + " " + _game.Stamina(row) + " " + _game.Health(row) + ": " + string.Join(", ", slots);
        }

        [Test]
        public void AReplacedRunStopsMovingTheHero([Values] bool packs)
        {
            Play(packs);
            Ask(Boss, TimelineRequest.Start(-1, KindWorld.Run));
            Steps(5);
            var moved = _game.Motion(Hero).X;
            Assert.Greater(moved, 0f);
            _game.Entities.GetBuffer<TlPickedActor>(_game.Rows[Boss]).ElementAt(0).Found = Entity.Null;
            Ask(Boss, TimelineRequest.Start(-1, KindWorld.Jump));
            Steps(30);
            Assert.AreEqual(moved, _game.Motion(Hero).X, "Jump took the channel and has nobody to act on");
        }

        [Test]
        public void AVerbOnTheBossesChannelLeavesTheHerosRunAlone([Values] bool packs)
        {
            Play(packs);
            Ask(Hero, TimelineRequest.Start(-1, KindWorld.Run));
            Ask(Boss, TimelineRequest.Start(-1, KindWorld.PotionHop));
            Steps(3);
            var moved = _game.Motion(Hero).X;
            Ask(Boss, TimelineRequest.PauseChannel(-1, Locomotion));
            Steps(1);
            Ask(Boss, TimelineRequest.StopChannel(-1, Locomotion));
            Steps(2);
            Assert.AreEqual(moved * 2, _game.Motion(Hero).X);
        }

        [Test]
        public void AReplacementRefusedByAFullBossKeepsThePart([Values] bool packs, [Values] bool stopsOneFirst)
        {
            Play(packs);
            for (var i = 0; i < Timelines.Length; i++)
                if (Timelines[i] != KindWorld.Run) _game.Entities.GetBuffer<TlPickedActor>(_game.Rows[Boss]).ElementAt(i).Found = Entity.Null;
            Ask(Boss, TimelineRequest.Start(-1, KindWorld.Run));
            for (var key = 1u; key <= 255; key++) Ask(Boss, TimelineRequest.Start(-1, KindWorld.RunLegacy, 0, key));
            Steps(2);
            Assert.AreEqual(256, _game.Slots(Boss).Length);
            Assert.IsTrue(Plays(Boss, KindWorld.Run) && Plays(Hero, KindWorld.Run));
            if (stopsOneFirst) Ask(Boss, TimelineRequest.StopInstance(-1, 5));
            Ask(Boss, TimelineRequest.Start(-1, KindWorld.Jump));
            Steps(2);
            Assert.AreEqual(Plays(Boss, KindWorld.Run), Plays(Hero, KindWorld.Run), "The part goes on exactly as long as the boss's run");
            if (!stopsOneFirst) Assert.IsTrue(Plays(Hero, KindWorld.Run), "The boss is full, so Jump never started");
        }

        bool Plays(int row, ushort timeline)
        {
            foreach (var slot in _game.Slots(row))
                if (slot.Timeline == timeline && (slot.Flags & global::Tl.PlaybackFlags.Stopping) == 0) return true;
            return false;
        }

        [Test]
        public void TheHeroFeelsExactlyWhatTheBossPlays([Range(1, 24)] int seed, [Values] bool packs, [Values] bool turns)
        {
            Play(packs);
            var random = new System.Random(seed);
            var verbs = new[]
            {
                global::Tl.RequestOp.Stop, global::Tl.RequestOp.Pause, global::Tl.RequestOp.Resume, global::Tl.RequestOp.Seek, global::Tl.RequestOp.Reverse, global::Tl.RequestOp.Speed,
                global::Tl.RequestOp.StopChannel, global::Tl.RequestOp.PauseChannel, global::Tl.RequestOp.ResumeChannel, global::Tl.RequestOp.SeekChannel,
                global::Tl.RequestOp.ReverseChannel, global::Tl.RequestOp.SpeedChannel, global::Tl.RequestOp.StopAll, global::Tl.RequestOp.StopInstance
            };
            var log = new List<string>();
            var forward = true;
            for (var step = 0; step < 300; step++)
            {
                for (var asks = random.Next(3) == 0 ? random.Next(1, 4) : 0; asks > 0; asks--)
                {
                    var request = new TimelineRequest { Slot = -1, Op = random.Next(2) == 0 ? global::Tl.RequestOp.Start : verbs[random.Next(verbs.Length)], At = (ushort)(random.Next(3) == 0 ? random.Next(12) : 0), Timeline = Timelines[random.Next(Timelines.Length)] };
                    if (request.Op == global::Tl.RequestOp.Start && (Loose(request.Timeline) || random.Next(3) != 0) || request.Op == global::Tl.RequestOp.StopInstance) request.InstanceKey = (uint)random.Next(1, 9);
                    if (request.Op == global::Tl.RequestOp.StopChannel || request.Op >= global::Tl.RequestOp.PauseChannel && request.Op <= global::Tl.RequestOp.ReverseChannel || request.Op == global::Tl.RequestOp.SpeedChannel) request.Timeline = (ushort)random.Next(3);
                    if (request.Op == global::Tl.RequestOp.Speed || request.Op == global::Tl.RequestOp.SpeedChannel) request.At = (ushort)random.Next(1, 40);
                    log.Add(step + ": " + request.Op + " " + request.Timeline + " at " + request.At + " key " + request.InstanceKey);
                    Ask(Boss, request);
                }
                if (turns && random.Next(20) == 0) log.Add(step + ": " + (forward = !forward));
                Steps(1, forward);
                Assert.AreEqual(State(Boss), State(Hero), "step " + step + "\n" + string.Join("\n", log.GetRange(System.Math.Max(0, log.Count - 12), System.Math.Min(12, log.Count))));
            }
        }

        static bool Loose(ushort timeline) => timeline == KindWorld.PotionHop || timeline == KindWorld.RunLegacy || timeline == KindWorld.SpeedBoost;
    }
}
