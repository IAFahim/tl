using System;
using System.Collections.Generic;
using NUnit.Framework;
using Tl.Unity;
using Unity.Entities;

namespace KindGame
{
    [TestFixture]
    public class KindRewindTests
    {
        const int Rows = 8, Steps = 160;

        static void Play(KindWorld game, int seed, int step, bool turns)
        {
            var random = new Random(seed * 1000 + step);
            for (var row = 0; row < Rows; row++)
            {
                if (step != 0 && random.Next(12) != 0) continue;
                switch (random.Next(9))
                {
                    case 0: game.Stop(row, (ushort)(1 + random.Next(8))); break;
                    case 1: game.Damage(row, random.Next(1, 9)); break;
                    case 2: game.Stat(row, random.Next(1, 9)); break;
                    case 3: game.StopAll(row); break;
                    case 4: game.Start(row, Timelines.Whistle); break;
                    case 5:
                        game.Start(row, Timelines.ZTerminalCues);
                        game.Entities.GetBuffer<TimelineRequest>(game.Rows[row]).Add(TimelineRequest.SetSpeed(0, Timelines.ZTerminalCues, (ushort)(16 * random.Next(1, 5))));
                        break;
                    default: game.Start(row, (ushort)(1 + random.Next(8)), (ushort)random.Next(6)); break;
                }
            }
            var forward = !turns || step / 23 % 2 == 0;
            using var direction = game.Entities.CreateEntityQuery(typeof(TimelineStep));
            direction.SetSingleton(new TimelineStep { Forward = forward });
            game.Step(forward);
        }

        static unsafe string Look(KindWorld game, bool cues)
        {
            game.Entities.CompleteAllTrackedJobs();
            var text = "";
            var slots = stackalloc global::Tl.Playback[KindSlots.MaxSlots];
            for (var row = 0; row < Rows; row++)
            {
                var motion = game.Motion(row);
                var hash = global::Tl.TlStateHash.Begin();
                var count = TimelineTicks.Read(game.Entities, game.Rows[row], slots, KindSlots.MaxSlots);
                TimelineSlots.Hash(ref hash, game.Entities, game.Rows[row], slots, count);
                for (var i = 0; i < count; i++) text += "[" + slots[i].Timeline + " " + slots[i].Tick + " " + slots[i].Flags + " " + slots[i].Rate + " " + slots[i].Phase + "]";
                text += "\n" + row + ": " + *(int*)&motion.X + " " + *(int*)&motion.Y + " " + game.Stamina(row) + " " + game.Health(row) + " " + hash.Value;
                if (!cues) continue;
                foreach (var cue in game.Cues(row)) text += " cue " + cue.Record.Slot + " " + cue.Record.Sequence + " " + cue.Record.Value.Voice;
            }
            return text;
        }

        [Test]
        public void EventsAreRaisedAgainWhenTheGamePlaysOnButNotWhenItLooksBack([Values(1, 2, 3, 4, 5, 6)] int part)
        {
            for (var seed = part; seed < part + 6 * Seeds; seed += 6) Journey(seed);
        }

        static int Seeds => int.TryParse(Environment.GetEnvironmentVariable("TL_REWIND_SEEDS"), out var many) ? many : 3;

        static void Journey(int seed)
        {
            var turns = seed % 2 == 0;
            var right = new List<string>();
            var state = new List<string>();
            var raised = 0;
            using (var straight = new KindWorld(Rows, true))
            {
                straight.AimEachRowAtTheNext();
                straight.Entities.CreateEntity(typeof(TlKeepHandovers));
                state.Add(Look(straight, false));
                for (var step = 0; step < Steps; step++)
                {
                    Play(straight, seed, step, turns);
                    right.Add(Look(straight, true));
                    state.Add(Look(straight, false));
                    for (var row = 0; row < Rows; row++) raised += straight.Cues(row).Length;
                }
            }
            Assert.Greater(raised, 0);
            var random = new Random(seed);
            using var game = new KindWorld(Rows, true);
            game.AimEachRowAtTheNext();
            var buffer = TlRewindBuffer.Create(game.Entities, 100);
            for (var step = 0; step < Steps; step++)
            {
                Play(game, seed, step, turns);
                Assert.AreEqual(right[step], Look(game, true), "seed " + seed + " step " + step);
                buffer.Record(game.Entities);
                if (random.Next(5) != 0) continue;
                var back = step + 1 - random.Next(1, Math.Min(step + 1, 60) + 1);
                Assert.IsTrue(buffer.GoTo(game.Entities, back));
                Assert.AreEqual(state[back], Look(game, false), "seed " + seed + " from " + (step + 1) + " to " + back);
                for (var row = 0; row < Rows; row++) Assert.AreEqual(0, game.Cues(row).Length);
                if (random.Next(2) == 0)
                {
                    buffer.Return(game.Entities);
                    Assert.AreEqual(state[step + 1], Look(game, false));
                    continue;
                }
                buffer.Resume(game.Entities);
                for (var again = back; again <= step; again++)
                {
                    Play(game, seed, again, turns);
                    Assert.AreEqual(right[again], Look(game, true), "seed " + seed + " again from " + back + " at " + again);
                    buffer.Record(game.Entities);
                }
            }
            buffer.Dispose(game.Entities);
        }
    }
}
