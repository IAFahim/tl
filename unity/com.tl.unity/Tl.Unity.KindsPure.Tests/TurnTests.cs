using System.Collections.Generic;
using NUnit.Framework;
using Tl.Unity;

namespace KindPure
{
    [TestFixture]
    public unsafe class TurnTests
    {
        const ushort Lap = TurnLibrary.Lap, Opening = TurnLibrary.Opening, Tens = TurnLibrary.Tens;
        byte[] _library;

        [OneTimeSetUp]
        public void Bake() => _library = TurnLibrary.Bake();

        static int Stamina(PureWorld world, int row = 0)
        {
            world.Entities.CompleteAllTrackedJobs();
            return world.Entities.GetComponentData<Movement_StaminaData>(world.Rows[row]).Value.Value;
        }

        static string Slots(PureWorld world, int row)
        {
            var slots = stackalloc global::Tl.Playback[8];
            var count = TimelineTicks.Read(world.Entities, world.Rows[row], slots, 8);
            var text = "";
            for (var i = 0; i < count; i++) text += slots[i].Timeline + " " + slots[i].Tick + " " + slots[i].Flags + " " + slots[i].Rate + " " + slots[i].Phase + ";";
            return text;
        }

        static bool Plays(PureWorld world) => Slots(world, 0) is { Length: > 0 } text && text[0] != '0';

        [Test]
        public void StepsBackGoThroughTheRecordedHistory([Values] bool dense, [Values] bool wholeWorld, [Values(Lap, Opening)] ushort timeline, [Values(16, 5, 8, 27, 255)] int speed)
        {
            for (var steps = 1; steps < 30; steps++)
            {
                using var world = new PureWorld(1, _library, dense);
                var initial = Stamina(world);
                world.Start(0, timeline, 0);
                if (speed != 16) world.Request(0, global::Tl.RequestOp.Speed, timeline, (ushort)speed);
                var seen = new List<int> { initial };
                for (var step = 0; step < steps; step++)
                {
                    world.Step(true);
                    seen.Add(Stamina(world));
                }
                var plays = (ushort)(Slots(world, 0)[0] - '0');
                if (!wholeWorld && plays != timeline) continue;
                if (!wholeWorld) world.Request(0, global::Tl.RequestOp.Reverse, plays, 1);
                for (var step = steps - 1; step >= 0; step--)
                {
                    world.Step(!wholeWorld);
                    Assert.AreEqual(seen[step], Stamina(world), steps + " steps up, back at " + step);
                    if (dense && wholeWorld && speed == 16 && step > (timeline == Lap ? 1 : 0)) Assert.AreEqual(1, world.DenseRows());
                }
                if (!wholeWorld) world.Request(0, global::Tl.RequestOp.Reverse, timeline, 0);
                for (var step = 1; step <= steps; step++)
                {
                    world.Step(true);
                    Assert.AreEqual(seen[step], Stamina(world), steps + " steps up, again at " + step);
                }
            }
        }

        [Test]
        public void ASlowPlaybackTurnedBeforeItsFirstTickUndoesNothing([Values] bool dense, [Values] bool wholeWorld, [Values(1, 2, 3)] int waited)
        {
            foreach (var further in new[] { false, true })
            {
                using var world = new PureWorld(1, _library, dense);
                var initial = Stamina(world);
                world.Start(0, Tens, 0);
                world.Request(0, global::Tl.RequestOp.Speed, Tens, 4);
                for (var step = 0; step < waited; step++) world.Step(true);
                if (!wholeWorld) world.Request(0, global::Tl.RequestOp.Reverse, Tens, 1);
                for (var step = 0; step < (further ? 10 : waited); step++)
                {
                    world.Step(!wholeWorld);
                    Assert.AreEqual(initial, Stamina(world));
                }
                if (!wholeWorld) world.Request(0, global::Tl.RequestOp.Reverse, Tens, 0);
                var gone = wholeWorld && further;
                Assert.AreEqual(!gone, Plays(world));
                var values = new List<int> { 0 };
                for (var step = 0; step < 50; step++)
                {
                    world.Step(true);
                    if (Stamina(world) - initial != values[values.Count - 1]) values.Add(Stamina(world) - initial);
                }
                CollectionAssert.AreEqual(gone ? new[] { 0 } : new[] { 0, 1, 11, 111, 1111, 11111, 111111, 1111111, 11111111 }, values);
            }
        }

        [Test]
        public void AWorldThatGoesBackToAStartPlaysItAgainAndOneTickFurtherItIsGone([Values] bool dense, [Values(16, 5)] int speed, [Values] bool further)
        {
            using var world = new PureWorld(1, _library, dense);
            world.Start(0, Tens, 0);
            if (speed != 16) world.Request(0, global::Tl.RequestOp.Speed, Tens, (ushort)speed);
            var steps = speed == 16 ? 7 : 17;
            var seen = new List<int> { Stamina(world) };
            for (var step = 0; step < steps; step++)
            {
                world.Step(true);
                seen.Add(Stamina(world));
            }
            for (var step = steps - 1; step >= 0; step--)
            {
                world.Step(false);
                Assert.AreEqual(seen[step], Stamina(world));
            }
            for (var step = 0; further && step < 4; step++) world.Step(false);
            Assert.AreEqual(!further, Plays(world));
            for (var step = 1; step <= steps; step++)
            {
                world.Step(true);
                Assert.AreEqual(further ? seen[0] : seen[step], Stamina(world));
            }
        }

        [Test]
        public void ASeekBeforeTheFirstTickPlaysTheTickItWasSentToWhicheverWayItFaces([Values] bool dense, [Values(0, 1, 2, 3)] int turns)
        {
            using var world = new PureWorld(1, _library, dense);
            var initial = Stamina(world);
            world.Start(0, Tens, 1);
            world.Request(0, global::Tl.RequestOp.Speed, Tens, 4);
            world.Step(true);
            world.Step(true);
            if ((turns & 1) != 0) world.Request(0, global::Tl.RequestOp.Reverse, Tens, 1);
            world.Request(0, global::Tl.RequestOp.Seek, Tens, 3);
            if ((turns & 2) != 0) world.Request(0, global::Tl.RequestOp.Reverse, Tens, (ushort)((turns & 1) == 0 ? 1 : 0));
            var way = turns == 1 || turns == 2 ? -1 : 1;
            var values = new List<int> { 0 };
            for (var step = 0; values.Count < 3 && step < 20; step++)
            {
                world.Step(true);
                if (Stamina(world) - initial != values[values.Count - 1]) values.Add(Stamina(world) - initial);
            }
            CollectionAssert.AreEqual(new[] { 0, way * 1000, way > 0 ? 11000 : -1100 }, values);
        }

        [Test]
        public void APauseOnlyDelaysAPlaybackWhereverItIs([Values] PureRows rows, [Values] bool dense, [Values(16, 4, 8, 40)] int speed, [Values(0, 1, 2, 3)] int turn, [Values(0, 3)] int from, [Values(1, 101)] int count)
        {
            for (var at = 0; at <= (count == 1 ? 9 : 2); at++)
            {
                using var paused = new PureWorld(count, _library, null, false, rows, dense);
                using var straight = new PureWorld(count, _library, null, false, rows, dense);
                foreach (var world in new[] { paused, straight })
                {
                    for (var row = 1; row < count; row++) world.Start(row, Lap, (ushort)(row % 8));
                    world.Start(0, Tens, (ushort)from);
                    if (speed != 16) world.Request(0, global::Tl.RequestOp.Speed, Tens, (ushort)speed);
                    for (var step = 0; step < at; step++) world.Step(true);
                }
                if (turn == 1) paused.Request(0, global::Tl.RequestOp.Reverse, Tens, 1);
                paused.Request(0, global::Tl.RequestOp.Pause, Tens, 0);
                if (turn == 2) paused.Request(0, global::Tl.RequestOp.Reverse, Tens, 1);
                var before = Stamina(paused);
                for (var step = 0; step < 5; step++)
                {
                    paused.Step(true);
                    Assert.AreEqual(before, Stamina(paused), "paused at " + at);
                }
                if (turn == 3) paused.Request(0, global::Tl.RequestOp.Reverse, Tens, 1);
                paused.Request(0, global::Tl.RequestOp.Resume, Tens, 0);
                if (turn != 0) straight.Request(0, global::Tl.RequestOp.Reverse, Tens, 1);
                for (var step = 0; step < 40; step++)
                {
                    paused.Step(true);
                    straight.Step(true);
                    Assert.AreEqual(Stamina(straight), Stamina(paused), "paused at " + at + ", step " + step + " after resume");
                }
            }
        }

        [Test]
        public void ATurnAndANewSpeedInOneStepGiveTheSameResultInEitherOrder([Values] bool dense, [Values] bool seeks, [Values(5, 8, 16)] int from, [Values(3, 8, 16)] int to, [Values(1, 9)] int steps)
        {
            if (!seeks && steps == 1) return;
            using var world = new PureWorld(2, _library, dense);
            for (var row = 0; row < 2; row++)
            {
                world.Start(row, Tens, 0);
                world.Request(row, global::Tl.RequestOp.Speed, Tens, (ushort)from);
            }
            for (var step = 0; step < steps; step++) world.Step(true);
            for (var row = 0; row < 2; row++)
            {
                if (row == 0) world.Request(row, global::Tl.RequestOp.Reverse, Tens, 1);
                world.Request(row, seeks ? global::Tl.RequestOp.Seek : global::Tl.RequestOp.Speed, Tens, (ushort)(seeks ? 5 : to));
                if (row == 1) world.Request(row, global::Tl.RequestOp.Reverse, Tens, 1);
            }
            for (var step = 0; step < 30; step++)
            {
                world.Step(true);
                Assert.AreEqual(Stamina(world, 0), Stamina(world, 1));
                Assert.AreEqual(Slots(world, 0), Slots(world, 1));
            }
        }
    }
}
