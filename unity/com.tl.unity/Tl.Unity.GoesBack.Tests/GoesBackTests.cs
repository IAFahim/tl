using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GoesBackSample;
using NUnit.Framework;
using Tl.Testing;
using Tl.Unity;
using Unity.Entities;

namespace GoesBackTests
{
    public class GoesBackTests
    {
        static Assembly Here => typeof(GoesBackTests).Assembly;

        [GoesBack(typeof(SummonClip), typeof(Health), typeof(Wolf))]
        static void Summons(Stage stage) => Summon(stage, Fault.None);

        [GoesBack(typeof(Visible), typeof(VisibleSurfaces))]
        static void Shows(Stage stage) => stage.Play(new Visible());

        [GoesBack(typeof(GlowClip), typeof(Glow), typeof(Shield))]
        static void Glows(Stage stage) => Shine(stage);

        [GoesBack(typeof(WardClip), typeof(Shield))]
        static void WardsThroughAKindOfAnotherAssembly(Stage stage)
        {
            stage.Entities.AddComponent<Shield>(stage.Player);
            stage.Play(new WardClip { Strength = 2f });
        }

        static void Shine(Stage stage)
        {
            stage.Entities.AddComponent<Glow>(stage.Player);
            stage.Entities.AddComponent<Shield>(stage.Player);
            stage.Play(new GlowClip { Strength = 3f });
        }

        static void Summon(Stage stage, Fault fault)
        {
            stage.Entities.AddBuffer<Follower>(stage.Player);
            stage.Keep(buffer => buffer.Keep<Follower>().Keep<Wolf>());
            stage.Play(new SummonClip { Heals = 5, Wolves = 2, Fault = fault });
        }

        static IReadOnlyList<string> CheckWith(Fault fault)
            => GoesBack.Check(stage => Summon(stage, fault), new GoesBackAttribute(typeof(SummonClip), typeof(Health)));

        [Test]
        public void AClipThatUndoesItselfPasses()
        {
            var sample = GoesBack.Samples(Here).Single(one => one.Name == nameof(Summons));
            Assert.IsEmpty(GoesBack.Check(sample));
        }

        [Test]
        public void AValueThatIsSetWhileItsClipIsOnComesBackOnTheSameTick()
            => Assert.IsEmpty(GoesBack.Check(Shine, new GoesBackAttribute(typeof(GlowClip), typeof(Glow), typeof(Shield))));

        [TestCase(Fault.KeepsTheHealth, "Health.Value")]
        [TestCase(Fault.KeepsTheHealthOnTheFirstTick, "Health.Value")]
        [TestCase(Fault.KeepsTheHealthOnTheLastTick, "Health.Value")]
        [TestCase(Fault.ChangesAFieldNobodyLooksAt, "Pack.Seen")]
        public void AClipThatLeavesSomethingBehindFails(Fault fault, string expected)
        {
            var found = CheckWith(fault);

            StringAssert.Contains(expected, string.Join("\n", found.Where(one => one.Contains("played backward:"))));
        }

        [Test]
        public void SomethingSpawnedThatStaysFails()
        {
            var found = GoesBack.Check(stage =>
            {
                stage.Entities.AddComponent<LeavesWolvesBehind>(stage.Player);
                Summon(stage, Fault.None);
            }, new GoesBackAttribute(typeof(SummonClip), typeof(Wolf)));

            StringAssert.Contains("something that was spawned is still there", string.Join("\n", found.Where(one => one.Contains("played backward:"))));
        }

        [Test]
        public void AClipThatChangesNothingProvesNothing()
        {
            var found = GoesBack.Check(stage => stage.Play(new SummonClip()), new GoesBackAttribute(typeof(SummonClip), typeof(Health)));

            StringAssert.Contains("Health never changed", string.Join("\n", found));
        }

        [Test]
        public void SomethingTheBufferWasNotToldAboutFails()
        {
            var found = GoesBack.Check(stage =>
            {
                stage.Entities.AddBuffer<Follower>(stage.Player);
                stage.Play(new SummonClip { Heals = 5, Wolves = 2 });
            }, new GoesBackAttribute(typeof(SummonClip), typeof(Health)));

            Assert.AreEqual(1, found.Count);
            StringAssert.Contains("with the rewind buffer", found[0]);
            StringAssert.Contains("Follower", found[0]);
        }

        [Test]
        public void AClipWithoutAProofIsNamed()
        {
            var library = typeof(SummonClip).Assembly;

            Assert.IsEmpty(GoesBack.Missing(new[] { library }, GoesBack.Samples(Here)));
            var missing = GoesBack.Missing(new[] { library }, Array.Empty<MethodInfo>());
            Assert.AreEqual(2, missing.Count);
            StringAssert.Contains("GlowClip", string.Join("\n", missing));
            StringAssert.Contains("SummonClip", string.Join("\n", missing));
        }
    }
}
