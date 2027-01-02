using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GoesBackSample;
using NUnit.Framework;
using Tl;
using Tl.Gen.Tlb;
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

        [TestCase(0u, false)]
        [TestCase(71u, false)]
        [TestCase(0u, true)]
        [TestCase(71u, true)]
        public void AForeignSetterReadsThePredecessorOnlyWithHandoverHistory(uint key, bool scheduled)
        {
            const uint rate = 60;
            var manifest = LibraryBake.Manifest(new[] { "first", "second" }, Array.Empty<string>(), rate);
            var kinds = LibraryBake.Kinds(new[] { Here, typeof(Shielding).Assembly });
            using var library = TlLibrary.FromBytes(LibraryAssembler.Assemble(new[]
            {
                Part("first", 3, 2f, "second", 2),
                Part("second", 4, 7f, null, 0)
            }, rate, LibrarySettings.Default));
            using var world = new World("Foreign setter handovers");
            var entities = world.EntityManager;
            library.Publish(entities);
            var tick = world.CreateSystem<TimelineKindTickSystem>();
            var feed = world.CreateSystem<TlFeedSystem<global::Tl.Generated.TlAuto_Tl_Unity_GoesBack_Tests_Feeds>>();
            var apply = world.CreateSystem<TlKindSystem<global::Tl.Generated.TlAuto_Tl_Unity_GoesBackSample_Jobs>>();
            var direction = entities.CreateEntityQuery(typeof(TimelineStep));
            entities.CreateEntity(typeof(TlKeepHandovers));
            var types = new List<ComponentType> { typeof(Tl.Unity.Playback), typeof(TimelineRequest), typeof(TimelinePlaying), typeof(PlaybackSideState), typeof(Shield) };
            types.AddRange(ShieldingKind.Types);
            var handover = Player();
            var direct = Player();
            if (scheduled)
                for (var row = 2; row < 161; row++) Player();
            entities.GetBuffer<TimelineRequest>(handover).Add(TimelineRequest.Start(0, 1, 0, key));
            for (var i = 0; i < 3; i++) Step(true);
            var before = entities.GetComponentData<Shield>(handover);
            Assert.AreEqual(3, before.Tick);
            Assert.Greater(before.Strength, 2f);

            entities.GetBuffer<TimelineRequest>(direct).Add(TimelineRequest.Start(0, 2, 0, key));
            Step(true);
            Assert.AreEqual((7f, 1), Current(handover));
            Assert.AreEqual((7f, 1), Current(direct));
            var remembered = entities.GetBuffer<PlaybackSideState>(handover, true)[0];
            Assert.AreEqual(1, remembered.History.Predecessor);
            Assert.AreEqual(key, remembered.InstanceKey);
            var directSides = entities.GetBuffer<PlaybackSideState>(direct, true);
            Assert.AreEqual(key == 0 ? 0 : 1, directSides.Length);
            if (key != 0)
            {
                Assert.AreEqual(key, directSides[0].InstanceKey);
                Assert.IsTrue(directSides[0].History.Empty);
            }

            Step(false);
            Assert.AreEqual((before.Strength, before.Tick), Current(handover));
            Assert.AreEqual((0f, 0), Current(direct));

            LibraryPart Part(string name, uint duration, float strength, string next, ushort nextId)
            {
                var timeline = new TypedTimeline { Name = name, Duration = duration, Next = next };
                var track = new TypedTrack { Type = typeof(TlNoSettings<WardClip>) };
                track.Clips.Add(new TypedClip { Type = typeof(WardClip), Start = 0, End = duration, Data = BitConverter.GetBytes(strength) });
                timeline.Tracks.Add(track);
                var bytes = LibraryBake.BakeTyped(timeline, manifest);
                return new LibraryPart { Name = name, Tlb = bytes, Next = nextId, Kinds = LibraryBake.KindPayload(name, bytes, kinds) };
            }

            Entity Player()
            {
                var row = entities.CreateEntity(types.ToArray());
                entities.SetComponentEnabled<TimelinePlaying>(row, false);
                ShieldingKind.Init(entities, row);
                return row;
            }

            (float Strength, int Tick) Current(Entity player)
            {
                var shield = entities.GetComponentData<Shield>(player);
                return (shield.Strength, shield.Tick);
            }

            void Step(bool forward)
            {
                direction.SetSingleton(new TimelineStep { Forward = forward });
                tick.Update(world.Unmanaged);
                feed.Update(world.Unmanaged);
                apply.Update(world.Unmanaged);
                entities.CompleteAllTrackedJobs();
            }
        }

        static void Shine(Stage stage)
        {
            stage.Entities.AddComponent<Glow>(stage.Player);
            stage.Entities.AddComponent<Shield>(stage.Player);
            stage.Play(new GlowClip { Strength = 3f });
        }

        [GoesBack(typeof(MaxClip), typeof(MaxLevel), Mode = GoesBackMode.Recorded)]
        static void RecordsMax(Stage stage) => Max(stage, 2);

        [GoesBack(typeof(BeepClip), typeof(TimelineEvent<Beep>))]
        static void Beeps(Stage stage) => stage.Play(new BeepClip { Code = 3 });

        [GoesBack(typeof(BeepWithMaximumClip), typeof(TimelineEvent<Beep>))]
        static void BeepsWithMaximum(Stage stage) => stage.Play(new BeepWithMaximumClip { Code = 3, RequiresCue = true, SeededCue = 1 });

        [Test]
        public void AMaskedWardCannotBorrowGlowsShieldChange()
        {
            static void Seed(Stage stage)
            {
                stage.Entities.AddComponent<Glow>(stage.Player);
                stage.Entities.AddComponent<Shield>(stage.Player);
            }

            var proof = new GoesBackAttribute(typeof(WardClip), typeof(Shield));
            Assert.IsEmpty(GoesBack.Check(stage =>
            {
                Seed(stage);
                stage.Play(new WardClip { Strength = -100 });
            }, proof));
            Assert.IsEmpty(GoesBack.Check(stage =>
            {
                Seed(stage);
                stage.Play(new WardClip { Strength = 2 });
            }, proof));
            Assert.IsEmpty(GoesBack.Check(stage =>
            {
                Seed(stage);
                stage.Play(new GlowClip { Strength = 3 });
            }, new GoesBackAttribute(typeof(GlowClip), typeof(Shield))));
            var borrowed = GoesBack.Check(stage =>
            {
                Seed(stage);
                stage.Play(new WardClip { Strength = -100 }).Play(new GlowClip { Strength = 3 });
            }, proof);
            StringAssert.Contains("Shield changed equally without the named clip", string.Join("\n", borrowed));
        }

        [Test]
        public void ANoOpRecordedMaxCannotBorrowAnotherClipsMaximum()
        {
            static void Seed(Stage stage)
            {
                stage.Entities.AddComponentData(stage.Player, new MaxLevel { Value = 2 });
                stage.Entities.AddBuffer<TimelineEvent<Beep>>(stage.Player);
                stage.Entities.AddBuffer<TimelineEvent<OtherBeep>>(stage.Player);
                stage.Keep(buffer => buffer.Keep<MaxLevel>());
            }

            var proof = Recorded(typeof(MaxClip), typeof(MaxLevel));
            StringAssert.Contains("MaxLevel never changed", string.Join("\n", GoesBack.Check(stage =>
            {
                Seed(stage);
                stage.Play(new MaxClip { Value = 1 });
            }, proof)));
            Assert.IsEmpty(GoesBack.Check(stage =>
            {
                Seed(stage);
                stage.Play(new MaxClip { Value = 5 });
            }, proof));
            Assert.IsEmpty(GoesBack.Check(stage =>
            {
                Seed(stage);
                stage.Play(new BeepWithMaximumClip { Maximum = 5, RequiresCue = true });
            }, Recorded(typeof(BeepWithMaximumClip), typeof(MaxLevel))));
            var borrowed = GoesBack.Check(stage =>
            {
                Seed(stage);
                stage.Play(new MaxClip { Value = 1 }).Play(new BeepWithMaximumClip { Maximum = 5, RequiresCue = true });
            }, proof);
            StringAssert.Contains("MaxLevel changed equally without the named clip", string.Join("\n", borrowed));
        }

        [Test]
        public void AttributionKeepsDuplicateNamesAndSpawnedOwners()
        {
            var proof = new GoesBackAttribute(typeof(SummonClip), typeof(Health), typeof(Wolf));
            Assert.IsEmpty(GoesBack.Check(stage =>
            {
                var left = stage.Spawn("Neighbor", typeof(Health));
                var right = stage.Spawn("Neighbor", typeof(Health));
                stage.Entities.SetComponentData(left, new Health { Value = 1 });
                stage.Entities.SetComponentData(right, new Health { Value = 2 });
                var one = stage.Spawn("Follower", typeof(Wolf));
                var two = stage.Spawn("Follower", typeof(Wolf));
                stage.Entities.SetComponentData(one, new Wolf { Leader = left, Rank = 1 });
                stage.Entities.SetComponentData(two, new Wolf { Leader = right, Rank = 2 });
                Summon(stage, Fault.None);
            }, proof));
        }

        [Test]
        public void AnEventOnlyClipHasAProof()
        {
            var sample = GoesBack.Samples(Here).Single(one => one.Name == nameof(Beeps));
            Assert.IsEmpty(GoesBack.Check(sample));
            CollectionAssert.Contains(GoesBack.Cases(Here), "BeepClip in GoesBackTests.Beeps");
        }

        [TestCase(BeepBehavior.Silent)]
        [TestCase(BeepBehavior.OtherEvent)]
        public void TheDeclaredEventMustActuallyBeRaised(BeepBehavior behavior)
        {
            var found = GoesBack.Check(stage => stage.Play(new BeepClip { Code = 3, Behavior = behavior }),
                new GoesBackAttribute(typeof(BeepClip), typeof(TimelineEvent<Beep>)));
            StringAssert.Contains("additional forward event", string.Join("\n", found));
        }

        [Test]
        public void AnOverlappingClipCannotSupplyTheNamedClipsEvent()
        {
            static void Play(Stage stage) => stage
                .Play(new BeepClip { Code = 3, Behavior = BeepBehavior.Silent })
                .Play(new BeepWithMaximumClip { Code = 3, OnlyOnSecondTrack = true });
            var found = GoesBack.Check(Play, new GoesBackAttribute(typeof(BeepClip), typeof(TimelineEvent<Beep>)));
            StringAssert.Contains("additional forward event", string.Join("\n", found));
            CollectionAssert.IsEmpty(GoesBack.Check(Play, new GoesBackAttribute(typeof(BeepWithMaximumClip), typeof(TimelineEvent<Beep>))));
        }

        [Test]
        public void AnEventDependentOnTheNamedClipCannotSupplyItsProof()
        {
            static void Play(Stage stage) => stage
                .Play(new BeepClip { Code = 3, Behavior = BeepBehavior.OtherEvent })
                .Play(new BeepWithMaximumClip { Code = 3, OnlyOnSecondTrack = true, RequiresCue = true });
            var proof = new GoesBackAttribute(typeof(BeepClip), typeof(TimelineEvent<OtherBeep>), typeof(TimelineEvent<Beep>))
            {
                Mode = GoesBackMode.Recorded
            };
            var found = GoesBack.Check(Play, proof);
            var expected = new[]
            {
                "BeepClip with recorded rewind at 60 ticks a second:\n  Beep was raised only alongside other timeline types",
                "BeepClip with recorded rewind at 30 ticks a second:\n  Beep was raised only alongside other timeline types"
            };
            CollectionAssert.AreEqual(expected, found);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ASeedOrANeighborCannotSupplyAPlayerEvent(bool neighbor)
        {
            var found = GoesBack.Check(stage =>
            {
                if (neighbor) stage.Spawn("Neighbor", typeof(BeepingNeighbor), typeof(TimelineEvent<Beep>));
                else stage.Entities.AddBuffer<TimelineEvent<Beep>>(stage.Player).Add(new TimelineEvent<Beep>
                {
                    Record = new global::Tl.EventRecord<Beep>(default, 0, 0, new Beep { Code = 3 })
                });
                stage.Play(new BeepClip { Code = 3, Behavior = BeepBehavior.Silent });
            }, new GoesBackAttribute(typeof(BeepClip), typeof(TimelineEvent<Beep>)));
            StringAssert.Contains("additional forward event", string.Join("\n", found));
        }

        [Test]
        public void AnEventRaisedWhilePlayingBackwardFailsTheProof()
        {
            var found = GoesBack.Check(stage => stage.Play(new BeepClip { Code = 3, Behavior = BeepBehavior.BothDirections }),
                new GoesBackAttribute(typeof(BeepClip), typeof(TimelineEvent<Beep>)));
            var reported = string.Join("\n", found);
            StringAssert.Contains("raised while playing backward", reported);
            StringAssert.DoesNotContain("additional forward event", reported);
        }

        [Test]
        public void AnEventProofStillDetectsAnUndeclaredValueLeftBehind()
        {
            var found = GoesBack.Check(stage =>
            {
                stage.Entities.AddComponentData(stage.Player, new MaxLevel { Value = 2 });
                stage.Keep(buffer => buffer.Keep<MaxLevel>());
                stage.Play(new BeepWithMaximumClip { Code = 3, Maximum = 5 });
            }, new GoesBackAttribute(typeof(BeepWithMaximumClip), typeof(TimelineEvent<Beep>)));
            var reported = string.Join("\n", found);
            StringAssert.Contains("MaxLevel.Value", reported);
            StringAssert.Contains("back from tick", reported);
            StringAssert.DoesNotContain("additional forward event", reported);
        }

        static void Max(Stage stage, int initial)
        {
            stage.Entities.AddComponentData(stage.Player, new MaxLevel { Value = initial });
            stage.Keep(buffer => buffer.Keep<MaxLevel>())
                .Play(new MaxClip { Value = 5 })
                .Play(new MaxClip { Value = 7 }, start: 5);
        }

        static GoesBackAttribute Recorded(Type clip, Type changes)
            => new GoesBackAttribute(clip, changes) { Mode = GoesBackMode.Recorded };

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

        [TestCase(typeof(MaxKind))]
        [TestCase(typeof(Shielding))]
        public void AKindThatNothingRunsCannotBorrowAClipsChange(Type kind)
        {
            var found = GoesBack.Check(stage => Summon(stage, Fault.None), new GoesBackAttribute(kind, typeof(Health)));

            StringAssert.Contains($"the sample never plays {kind.Name}, so nothing was proven", string.Join("\n", found));
        }

        [Test]
        public void AKindFedOnlyByAnUnplayedSettingsTypeGetsNoProof()
        {
            static void Heal(Stage stage)
            {
                stage.Entities.AddBuffer<Follower>(stage.Player);
                stage.Keep(buffer => buffer.Keep<Follower>().Keep<Wolf>());
                stage.Play(new WardClip(), new SummonClip { Heals = 5 });
            }
            var found = GoesBack.Check(Heal, new GoesBackAttribute(typeof(Shielding), typeof(Health)));
            StringAssert.Contains("the sample never plays Shielding, so nothing was proven", string.Join("\n", found));
            Assert.IsEmpty(GoesBack.Check(Heal, new GoesBackAttribute(typeof(SummonClip), typeof(Health))));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OnlyTheActualTrackOrMarkerCanProveItsKind(bool mark)
        {
            void Heal(Stage stage)
            {
                stage.Entities.AddBuffer<Follower>(stage.Player);
                stage.Keep(buffer => buffer.Keep<Follower>().Keep<Wolf>());
                var ward = new WardClip { Strength = 5 };
                if (mark) stage.Mark(ward);
                else stage.Play(new OtherWard(), ward);
            }
            var proof = new GoesBackAttribute(typeof(Shielding), typeof(Health));
            StringAssert.Contains("the sample never plays Shielding, so nothing was proven", string.Join("\n", GoesBack.Check(Heal, proof)));
            Assert.IsEmpty(GoesBack.Check(Heal, new GoesBackAttribute(typeof(Summoning), typeof(Health))));
        }

        [TestCase(nameof(Glows))]
        [TestCase(nameof(WardsThroughAKindOfAnotherAssembly))]
        public void AKindThatThePlayedClipFeedsHasAProof(string name)
        {
            var sample = GoesBack.Samples(Here).Single(one => one.Name == name);

            Assert.IsEmpty(GoesBack.Check((Action<Stage>)Delegate.CreateDelegate(typeof(Action<Stage>), sample), new GoesBackAttribute(typeof(Shielding), typeof(Shield))));
        }

        [Test]
        public void AKindThatASystemOfTheProjectCallsHasAProof()
        {
            var found = GoesBack.Check(stage =>
            {
                stage.Entities.AddComponentData(stage.Player, new Health { Value = 100 });
                stage.Entities.AddComponent<Pack>(stage.Player);
                stage.Entities.AddComponentData(stage.Player, new HealsFromTheHost { Heals = 5 });
                stage.Keep(buffer => buffer.Keep<Health>());
                Shine(stage);
            }, new GoesBackAttribute(typeof(Summoning), typeof(Health)));

            Assert.IsEmpty(found);
        }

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
        public void TheSameMaxCommandPassesRecordedAndFailsDirectionalProof()
        {
            var sample = GoesBack.Samples(Here).Single(one => one.Name == nameof(RecordsMax));
            Assert.IsEmpty(GoesBack.Check(sample));
            Assert.IsEmpty(GoesBack.Check(stage => Max(stage, 1), Recorded(typeof(MaxClip), typeof(MaxLevel))));
            var directional = GoesBack.Check(RecordsMax, new GoesBackAttribute(typeof(MaxClip), typeof(MaxLevel)));
            StringAssert.Contains("MaxClip played backward:", string.Join("\n", directional));
            CollectionAssert.Contains(GoesBack.Cases(Here), "MaxClip in GoesBackTests.RecordsMax [recorded]");
        }

        [Test]
        public void RecordedProofMustChangeTheDeclaredState()
        {
            var found = GoesBack.Check(stage => Max(stage, 7), Recorded(typeof(MaxClip), typeof(MaxLevel)));
            StringAssert.Contains("MaxLevel never changed", string.Join("\n", found));
        }

        [TestCase(GoesBackMode.Directional)]
        [TestCase(GoesBackMode.Recorded)]
        public void TrackSettingsDoNotCountAsAPlayedClip(GoesBackMode mode)
        {
            var settings = typeof(TlNoSettings<SummonClip>);
            var proof = new GoesBackAttribute(settings, typeof(Health)) { Mode = mode };
            var found = GoesBack.Check(stage => stage.Play(new SummonClip { Heals = 5 }), proof);
            StringAssert.Contains($"never plays {settings.Name}", string.Join("\n", found));
        }

        [TestCase(typeof(MaxClip))]
        [TestCase(typeof(MaxKind))]
        public void RecordedProofRequiresTheNamedClipToPlay(Type name)
        {
            var found = GoesBack.Check(stage => stage.Play(new SummonClip { Heals = 5 }), Recorded(name, typeof(Health)));
            StringAssert.Contains($"never plays {name.Name}", string.Join("\n", found));
        }

        [TestCase(false, "at tick")]
        [TestCase(true, "played again from tick")]
        public void RecordedProofDetectsAnUndeclaredNeighborChanging(bool keep, string where)
        {
            var found = GoesBack.Check(stage =>
            {
                Max(stage, 2);
                stage.Spawn("Neighbor", typeof(MaxWitness));
                if (keep) stage.Keep(buffer => buffer.Keep<MaxWitness>());
            }, Recorded(typeof(MaxClip), typeof(MaxLevel)));
            var reported = string.Join("\n", found);
            StringAssert.Contains(where, reported);
            StringAssert.Contains("MaxWitness.Value", reported);
            StringAssert.Contains("on Neighbor", reported);
        }

        [Test]
        public void RecordedProofDetectsASpawnOutsideTheRecording()
        {
            var found = GoesBack.Check(stage =>
            {
                stage.Entities.AddBuffer<Follower>(stage.Player);
                stage.Keep(buffer => buffer.Keep<Follower>());
                stage.Play(new SummonClip { Heals = 5, Wolves = 2 });
            }, Recorded(typeof(SummonClip), typeof(Health)));
            StringAssert.Contains("something that was spawned is still there", string.Join("\n", found));
        }

        [Test]
        public void AnUnknownModeFailsBeforeCreatingTheStage()
        {
            var proof = new GoesBackAttribute(typeof(MaxClip), typeof(MaxLevel));
            Assert.AreEqual(GoesBackMode.Directional, proof.Mode);
            proof.Mode = (GoesBackMode)37;
            var found = GoesBack.Check(_ => throw new InvalidOperationException("The sample started."), proof);
            StringAssert.Contains("unknown GoesBack mode 37", found.Single());
        }

        [Test]
        public void AClipWithoutAProofIsNamed()
        {
            var library = typeof(SummonClip).Assembly;

            Assert.IsEmpty(GoesBack.Missing(new[] { library }, GoesBack.Samples(Here)));
            var missing = GoesBack.Missing(new[] { library }, Array.Empty<MethodInfo>());
            Assert.AreEqual(5, missing.Count);
            Assert.IsTrue(missing.Any(one => one.Contains("SummonClip")));
            Assert.IsTrue(missing.Any(one => one.Contains("GlowClip")));
            Assert.IsTrue(missing.Any(one => one.Contains("MaxClip")));
            Assert.IsTrue(missing.Any(one => one.Contains("BeepClip")));
            Assert.IsTrue(missing.Any(one => one.Contains("BeepWithMaximumClip")));
        }
    }
}
