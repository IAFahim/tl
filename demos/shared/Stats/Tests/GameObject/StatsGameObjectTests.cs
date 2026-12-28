using System;
using NUnit.Framework;
using Tl.Generated;
using Tl.Unity;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.TestTools.Constraints;
using UnityEngine.Timeline;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace TlPacks.Stats.Tests
{
    public class StatsGameObjectTests
    {
        const ulong Pinned = 12183504288633381751UL;

        sealed class Stage : IDisposable
        {
            public readonly TimelineAsset Timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            public readonly PlayableDirector Player;
            public readonly TlDirector Host;
            readonly GameObject director = new GameObject("Duel");

            public Stage()
            {
                Timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
                Timeline.fixedDuration = 10;
                Player = director.AddComponent<PlayableDirector>();
                Player.playOnAwake = false;
                Player.timeUpdateMode = DirectorUpdateMode.Manual;
                Player.playableAsset = Timeline;
                Host = director.AddComponent<TlDirector>();
            }

            public GameObject Actor(params Type[] receivers)
            {
                var actor = new GameObject("Hero", receivers);
                actor.transform.SetParent(director.transform, false);
                return actor;
            }

            public TlTrack Track<T>(GameObject actor) where T : TlClipData, new()
            {
                var track = Timeline.CreateTrack<TlTrack>(null, typeof(T).Name);
                track.Template = new T();
                Player.SetGenericBinding(track, actor);
                return track;
            }

            public void At(int tick)
            {
                Player.time = tick / 60.0;
                Player.Evaluate();
                Assert.IsNull(Host.BindingError);
                Assert.AreEqual(tick, Host.Tick);
            }

            public void Dispose()
            {
                Object.DestroyImmediate(director);
                foreach (var track in Timeline.GetOutputTracks())
                {
                    foreach (var clip in track.GetClips())
                        Object.DestroyImmediate(clip.asset);
                    Object.DestroyImmediate(track);
                }
                Object.DestroyImmediate(Timeline);
            }
        }

        static void Clip(TlTrack track, int start, int end, TlClipData data)
        {
            var clip = track.CreateClip<TlClip>();
            clip.start = start / 60.0;
            clip.duration = (end - start) / 60.0;
            ((TlClip)clip.asset).Data = data;
        }

        [Test]
        public void OneLiteralBuffMatchesAllSixHundredDotNetTicks()
        {
            using var stage = new Stage();
            var actor = stage.Actor(typeof(TlHit), typeof(TlHeal), typeof(TlPoison), typeof(TlBuff));
            var stats = actor.GetComponent<TlStatsAuthoring>();
            Assert.IsNotNull(stats);
            var hits = stage.Track<Tl_Pack_Stats_HitClip_TlData>(actor);
            foreach (var tick in new[] { 60, 120, 180 })
                Clip(hits, tick, tick + 1, new Tl_Pack_Stats_HitClip_TlData { Amount = 12 });
            Clip(stage.Track<Tl_Pack_Stats_PoisonClip_TlData>(actor), 240, 480,
                new Tl_Pack_Stats_PoisonClip_TlData { Amount = 1, Every = 20 });
            Clip(stage.Track<Tl_Pack_Stats_HealClip_TlData>(actor), 500, 501, new Tl_Pack_Stats_HealClip_TlData { Amount = 20 });
            Clip(stage.Track<Tl_Pack_Stats_BuffClip_TlData>(actor), 100, 550, new Tl_Pack_Stats_BuffClip_TlData { AttackBonus = 10 });
            var hash = global::Tl.TlStateHash.Begin();
            var expected = 100;
            for (var tick = 0; tick < 600; tick++)
            {
                stage.At(tick);
                if (tick == 60 || tick == 120 || tick == 180) expected -= 12;
                if (tick >= 240 && tick < 480 && tick % 20 == 0) expected--;
                if (tick == 500) expected += 20;
                Assert.AreEqual(expected, stats.CurrentHealth, $"health at tick {tick}");
                Assert.AreEqual(tick >= 100 && tick < 549 ? 20 : 10, stats.CurrentAttack, $"attack at tick {tick}");
                hash.Int(stats.CurrentHealth);
                hash.Int(stats.Attack);
                hash.Int(stats.CurrentAttack - stats.Attack);
            }
            Assert.AreEqual(Pinned, hash.Value);
            Assert.AreEqual(100, stats.Health);
            Assert.AreEqual(100, stats.MaxHealth);
            Assert.AreEqual(10, stats.Attack);
            stage.Host.Stop();
            Assert.AreEqual(100, stats.CurrentHealth);
        }

        [Test]
        public void AJumpOverAllFourTracksAndARewindRebuildOnlyTheCurrentPass()
        {
            using var stage = new Stage();
            var actor = stage.Actor(typeof(TlHit), typeof(TlHeal), typeof(TlPoison), typeof(TlBuff));
            var stats = actor.GetComponent<TlStatsAuthoring>();
            stats.Health = 7;
            stats.Attack = 3;
            Clip(stage.Track<Tl_Pack_Stats_HitClip_TlData>(actor), 2, 6, new Tl_Pack_Stats_HitClip_TlData { Amount = 8 });
            Clip(stage.Track<Tl_Pack_Stats_HealClip_TlData>(actor), 8, 11, new Tl_Pack_Stats_HealClip_TlData { Amount = 5 });
            Clip(stage.Track<Tl_Pack_Stats_PoisonClip_TlData>(actor), 1, 9,
                new Tl_Pack_Stats_PoisonClip_TlData { Amount = 2, Every = 3 });
            Clip(stage.Track<Tl_Pack_Stats_BuffClip_TlData>(actor), 0, 8, new Tl_Pack_Stats_BuffClip_TlData { AttackBonus = 7 });
            stage.At(30);
            Assert.AreEqual(-2, stats.CurrentHealth);
            Assert.AreEqual(3, stats.CurrentAttack);
            stage.At(2);
            Assert.AreEqual(-3, stats.CurrentHealth);
            Assert.AreEqual(10, stats.CurrentAttack);
            stage.At(2);
            Assert.AreEqual(-3, stats.CurrentHealth);
            stage.At(6);
            Assert.AreEqual(-5, stats.CurrentHealth);
            Assert.AreEqual(10, stats.CurrentAttack);
            stage.At(7);
            Assert.AreEqual(-7, stats.CurrentHealth);
            Assert.AreEqual(3, stats.CurrentAttack);
            stage.At(30);
            Assert.AreEqual(-2, stats.CurrentHealth);
            stage.Host.Stop();
            Assert.AreEqual(7, stats.CurrentHealth);
            Assert.AreEqual(3, stats.CurrentAttack);
        }

        [Test]
        public void ConsecutiveAndOneTickBuffsReleaseOnTheLastActiveTick()
        {
            using var stage = new Stage();
            var actor = stage.Actor(typeof(TlBuff));
            var stats = actor.GetComponent<TlStatsAuthoring>();
            var track = stage.Track<Tl_Pack_Stats_BuffClip_TlData>(actor);
            Clip(track, 0, 1, new Tl_Pack_Stats_BuffClip_TlData { AttackBonus = 24 });
            Clip(track, 1, 6, new Tl_Pack_Stats_BuffClip_TlData { AttackBonus = 7 });
            Clip(track, 6, 10, new Tl_Pack_Stats_BuffClip_TlData { AttackBonus = 3 });
            foreach (var tick in new[] { 0, 1, 4, 5, 6, 8, 9, 10 })
            {
                stage.At(tick);
                var expected = tick > 0 && tick < 5 ? 17 : tick >= 6 && tick < 9 ? 13 : 10;
                Assert.AreEqual(expected, stats.CurrentAttack, $"tick {tick}");
            }
        }

        [Test]
        public void OneOverlapOnATrackMakesOneWindowAndAnotherTrackAddsItsOwnBuff()
        {
            using var stage = new Stage();
            var actor = stage.Actor(typeof(TlBuff));
            var stats = actor.GetComponent<TlStatsAuthoring>();
            var track = stage.Track<Tl_Pack_Stats_BuffClip_TlData>(actor);
            Clip(track, 3, 12, new Tl_Pack_Stats_BuffClip_TlData { AttackBonus = 4 });
            Clip(track, 7, 16, new Tl_Pack_Stats_BuffClip_TlData { AttackBonus = 4 });
            Clip(stage.Track<Tl_Pack_Stats_BuffClip_TlData>(actor), 7, 20, new Tl_Pack_Stats_BuffClip_TlData { AttackBonus = 3 });
            stage.At(4);
            Assert.AreEqual(14, stats.CurrentAttack);
            stage.At(7);
            Assert.AreEqual(17, stats.CurrentAttack);
            stage.At(14);
            Assert.AreEqual(17, stats.CurrentAttack);
            stage.At(15);
            Assert.AreEqual(13, stats.CurrentAttack);
            stage.At(19);
            Assert.AreEqual(10, stats.CurrentAttack);
        }

        [Test]
        public void StopAndDisableClearOnlyTheBoundContributions()
        {
            using var stage = new Stage();
            var actor = stage.Actor(typeof(TlPoison), typeof(TlBuff));
            var stats = actor.GetComponent<TlStatsAuthoring>();
            var poison = actor.GetComponent<TlPoison>();
            Clip(stage.Track<Tl_Pack_Stats_PoisonClip_TlData>(actor), 0, 22,
                new Tl_Pack_Stats_PoisonClip_TlData { Amount = 2, Every = 5 });
            Clip(stage.Track<Tl_Pack_Stats_BuffClip_TlData>(actor), 0, 50, new Tl_Pack_Stats_BuffClip_TlData { AttackBonus = 5 });
            stage.At(12);
            Assert.AreEqual(94, stats.CurrentHealth);
            Assert.AreEqual(15, stats.CurrentAttack);
            poison.enabled = false;
            Assert.AreEqual(100, stats.CurrentHealth);
            Assert.AreEqual(15, stats.CurrentAttack);
            stage.Host.enabled = false;
            Assert.AreEqual(10, stats.CurrentAttack);
            poison.enabled = true;
            stage.Host.enabled = true;
            stage.At(15);
            Assert.AreEqual(92, stats.CurrentHealth);
            Assert.AreEqual(15, stats.CurrentAttack);
            stage.Host.Stop();
            Assert.AreEqual(100, stats.CurrentHealth);
            Assert.AreEqual(10, stats.CurrentAttack);
        }

        [Test]
        public void ChangingTargetMidClipLeavesTheSecondDirectorOnItsOwnTrack()
        {
            using var first = new Stage();
            using var other = new Stage();
            var alice = first.Actor(typeof(TlHit), typeof(TlHeal));
            var bob = first.Actor(typeof(TlHit));
            var a = alice.GetComponent<TlStatsAuthoring>();
            var b = bob.GetComponent<TlStatsAuthoring>();
            a.Health = 70;
            var hits = first.Track<Tl_Pack_Stats_HitClip_TlData>(alice);
            Clip(hits, 2, 20, new Tl_Pack_Stats_HitClip_TlData { Amount = 9 });
            Clip(other.Track<Tl_Pack_Stats_HealClip_TlData>(alice), 1, 17, new Tl_Pack_Stats_HealClip_TlData { Amount = 4 });
            first.At(8);
            other.At(8);
            Assert.AreEqual(65, a.CurrentHealth);
            Assert.AreEqual(100, b.CurrentHealth);
            first.Player.SetGenericBinding(hits, bob);
            first.Host.Bind();
            first.At(8);
            Assert.AreEqual(74, a.CurrentHealth);
            Assert.AreEqual(91, b.CurrentHealth);
            other.Host.Stop();
            Assert.AreEqual(70, a.CurrentHealth);
            Assert.AreEqual(91, b.CurrentHealth);
            first.Host.Stop();
            Assert.AreEqual(100, b.CurrentHealth);
        }

        [Test]
        public void WarmPoisonTicksAllocateNothing()
        {
            using var stage = new Stage();
            var actor = stage.Actor(typeof(TlPoison));
            Clip(stage.Track<Tl_Pack_Stats_PoisonClip_TlData>(actor), 0, 120,
                new Tl_Pack_Stats_PoisonClip_TlData { Amount = 2, Every = 1 });
            stage.At(10);
            var tick = 10;
            TestDelegate advance = () =>
            {
                stage.Player.time = ++tick / 60.0;
                stage.Player.Evaluate();
            };
            advance();
            Assert.That(advance, Is.Not.AllocatingGCMemory());
            Assert.AreEqual(12, stage.Host.Tick);
            Assert.AreEqual(74, actor.GetComponent<TlStatsAuthoring>().CurrentHealth);
        }
    }
}
