using System;
using NUnit.Framework;
using Tl.Generated;
using Tl.Pack.Inventory;
using Tl.Unity;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.TestTools.Constraints;
using UnityEngine.Timeline;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace TlPacks.Inventory.Tests
{
    public sealed class InventoryGameObjectTests
    {
        const ulong Pinned = 4305616236187878948UL;

        sealed class Stage : IDisposable
        {
            public readonly TimelineAsset Timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            public readonly PlayableDirector Player;
            public readonly TlDirector Host;
            readonly GameObject director = new GameObject("Loot Run");

            public Stage()
            {
                Timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
                Timeline.fixedDuration = 10;
                Player = director.AddComponent<PlayableDirector>();
                Player.playOnAwake = false;
                Player.timeUpdateMode = DirectorUpdateMode.Manual;
                Player.playableAsset = Timeline;
                Host = director.AddComponent<TlDirector>();
                Timeline.CreateMarkerTrack();
            }

            public GameObject Actor(params Type[] receivers)
            {
                var actor = new GameObject("Backpack", receivers);
                actor.transform.SetParent(director.transform, false);
                Assert.IsNotNull(actor.GetComponent<TlBagAuthoring>());
                return actor;
            }

            public TlTrack Track<T>(GameObject receiver) where T : TlClipData, new()
            {
                var track = Timeline.CreateTrack<TlTrack>(null, typeof(T).Name);
                track.Template = new T();
                Player.SetGenericBinding(track, receiver);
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
                foreach (var output in Timeline.GetOutputTracks())
                {
                    foreach (var clip in output.GetClips())
                        Object.DestroyImmediate(clip.asset);
                    foreach (var marker in output.GetMarkers())
                        Object.DestroyImmediate((Object)marker);
                    Object.DestroyImmediate(output);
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

        static void Give(TlTrack track, int start, Item item, int count)
            => Clip(track, start, start + 1, new Tl_Pack_Inventory_GiveClip_TlData { Item = item, Count = count });

        static void Pickup(TrackAsset track, int tick, Item item, int count)
            => track.CreateMarker<TlMarker>(tick / 60.0).Data =
                new Tl_Pack_Inventory_PickupMarker_TlMarkerData { Item = item, Count = count };

        static void Check(ref global::Tl.TlStateHash hash, in Bag actual, int tick)
        {
            var expected = new Bag
            {
                Wood = tick < 0 ? 0 : tick < 180 ? 5 : 1,
                Stone = tick < 60 ? 0 : 3,
                Plank = tick < 299 ? 0 : 2,
                Potion = tick < 120 ? 0 : tick < 360 ? 2 : 1,
                Sword = tick < 540 ? 0 : 1,
                Coin = tick < 420 ? 0 : 10,
                Gem = tick < 480 ? 0 : 1,
            };
            Assert.AreEqual(expected, actual, $"bag at tick {tick}");
            hash.Int(actual.Wood);
            hash.Int(actual.Stone);
            hash.Int(actual.Plank);
            hash.Int(actual.Potion);
            hash.Int(actual.Sword);
            hash.Int(actual.Coin);
            hash.Int(actual.Key);
            hash.Int(actual.Gem);
        }

        [Test]
        public void LootRunReplaysThePortableAndEntityBagAtEveryStep()
        {
            using var stage = new Stage();
            var actor = stage.Actor(typeof(TlGive), typeof(TlCraft), typeof(TlPickup));
            var author = actor.GetComponent<TlBagAuthoring>();
            var give = stage.Track<Tl_Pack_Inventory_GiveClip_TlData>(actor);
            Give(give, 0, Item.Wood, 5);
            Give(give, 60, Item.Stone, 3);
            Give(give, 120, Item.Potion, 2);
            Give(give, 540, Item.Sword, 1);
            Give(stage.Track<Tl_Pack_Inventory_GiveClip_TlData>(actor), 360, Item.Potion, -1);
            Clip(stage.Track<Tl_Pack_Inventory_CraftClip_TlData>(actor), 180, 300,
                new Tl_Pack_Inventory_CraftClip_TlData { Input = Item.Wood, InputCount = 4, Output = Item.Plank, OutputCount = 2 });
            Pickup(stage.Timeline.markerTrack, 420, Item.Coin, 10);
            Pickup(stage.Timeline.markerTrack, 480, Item.Gem, 1);
            stage.Host.Bind(actor.GetComponent<TlPickup>());
            var hash = global::Tl.TlStateHash.Begin();
            for (var tick = 0; tick < 450; tick++)
            {
                stage.At(tick);
                Check(ref hash, author.CurrentBag, tick);
            }
            for (var tick = 448; tick >= 0; tick--)
            {
                stage.At(tick);
                Check(ref hash, author.CurrentBag, tick);
            }
            stage.Host.Stop();
            Check(ref hash, author.CurrentBag, -1);
            for (var tick = 0; tick < 600; tick++)
            {
                stage.At(tick);
                Check(ref hash, author.CurrentBag, tick);
            }
            Assert.AreEqual(Pinned, hash.Value);
            Assert.AreEqual(0, author.Wood);
            Assert.AreEqual(0, author.Gem);
            stage.Host.Stop();
            Assert.AreEqual(default(Bag), author.CurrentBag);
        }

        [Test]
        public void CraftConsumesOnceAndProducesOnTheLastTickIncludingASingleTickClip()
        {
            using var stage = new Stage();
            var actor = stage.Actor(typeof(TlCraft));
            var author = actor.GetComponent<TlBagAuthoring>();
            author.Wood = 5;
            author.Stone = 2;
            var track = stage.Track<Tl_Pack_Inventory_CraftClip_TlData>(actor);
            Clip(track, 1, 5, new Tl_Pack_Inventory_CraftClip_TlData
            {
                Input = Item.Wood, InputCount = 4, Output = Item.Plank, OutputCount = 2
            });
            Clip(track, 5, 6, new Tl_Pack_Inventory_CraftClip_TlData
            {
                Input = Item.Stone, InputCount = 3, Output = Item.Sword, OutputCount = 1
            });
            stage.At(0);
            Assert.AreEqual(5, author.CurrentBag.Wood);
            stage.At(1);
            Assert.AreEqual(1, author.CurrentBag.Wood);
            stage.At(3);
            Assert.AreEqual(0, author.CurrentBag.Plank);
            stage.At(4);
            Assert.AreEqual(2, author.CurrentBag.Plank);
            Assert.AreEqual(0, author.CurrentBag.Sword);
            stage.At(5);
            Assert.AreEqual(-1, author.CurrentBag.Stone);
            Assert.AreEqual(1, author.CurrentBag.Sword);
            stage.At(8);
            Assert.AreEqual(2, author.CurrentBag.Plank);
            stage.At(3);
            Assert.AreEqual(0, author.CurrentBag.Plank);
            Assert.AreEqual(2, author.CurrentBag.Stone);
            stage.Host.Stop();
            Assert.AreEqual(new Bag { Wood = 5, Stone = 2 }, author.CurrentBag);
        }

        [Test]
        public void FirstAndLastPickupsReachAMarkerOnlyReceiverExactlyOnce()
        {
            using var stage = new Stage();
            var driver = stage.Actor(typeof(TlGive));
            Give(stage.Track<Tl_Pack_Inventory_GiveClip_TlData>(driver), 500, Item.Stone, 2);
            var actor = stage.Actor(typeof(TlPickup));
            var author = actor.GetComponent<TlBagAuthoring>();
            author.Key = 3;
            var target = actor.GetComponent<TlPickup>();
            Pickup(stage.Timeline.markerTrack, 0, Item.Key, 1);
            Pickup(stage.Timeline.markerTrack, 0, Item.Coin, 2);
            Pickup(stage.Timeline.markerTrack, 599, Item.Gem, 3);
            Pickup(stage.Timeline.markerTrack, 600, Item.Gem, 5);
            stage.Host.Bind(target);
            stage.At(0);
            stage.At(0);
            Assert.AreEqual(4, author.CurrentBag.Key);
            Assert.AreEqual(2, author.CurrentBag.Coin);
            stage.At(598);
            Assert.AreEqual(0, author.CurrentBag.Gem);
            stage.At(599);
            stage.At(599);
            Assert.AreEqual(3, author.CurrentBag.Gem);
            stage.At(10);
            Assert.AreEqual(0, author.CurrentBag.Gem);
            Assert.AreEqual(4, author.CurrentBag.Key);
            stage.Host.Stop();
            Assert.AreEqual(new Bag { Key = 3 }, author.CurrentBag);
        }

        [Test]
        public void RebindingAGlobalMarkerLeavesNoItemsOnItsPreviousOwner()
        {
            using var stage = new Stage();
            var signed = stage.Actor(typeof(TlGive));
            Give(stage.Track<Tl_Pack_Inventory_GiveClip_TlData>(signed), 5, Item.Potion, -2);
            var original = stage.Actor(typeof(TlPickup));
            var replacement = stage.Actor(typeof(TlPickup));
            var first = original.GetComponent<TlBagAuthoring>();
            var second = replacement.GetComponent<TlBagAuthoring>();
            first.Gem = 2;
            second.Gem = 7;
            Pickup(stage.Timeline.markerTrack, 0, Item.Gem, 1);
            Pickup(stage.Timeline.markerTrack, 300, Item.Gem, 4);
            stage.Host.Bind(original.GetComponent<TlPickup>());
            stage.At(5);
            Assert.AreEqual(3, first.CurrentBag.Gem);
            Assert.AreEqual(7, second.CurrentBag.Gem);
            stage.Host.Bind(replacement.GetComponent<TlPickup>());
            stage.At(5);
            Assert.AreEqual(2, first.CurrentBag.Gem);
            Assert.AreEqual(8, second.CurrentBag.Gem);
            Assert.AreEqual(-2, signed.GetComponent<TlBagAuthoring>().CurrentBag.Potion);
            stage.At(300);
            Assert.AreEqual(12, second.CurrentBag.Gem);
            stage.Host.enabled = false;
            Assert.AreEqual(7, second.CurrentBag.Gem);
            Assert.AreEqual(0, signed.GetComponent<TlBagAuthoring>().CurrentBag.Potion);
        }

        [Test]
        public void ATrackMarkerAndCraftFollowTheirNewBindingAfterARebuild()
        {
            using var stage = new Stage();
            var hero = stage.Actor(typeof(TlCraft), typeof(TlPickup));
            var other = stage.Actor(typeof(TlCraft), typeof(TlPickup));
            var a = hero.GetComponent<TlBagAuthoring>();
            var b = other.GetComponent<TlBagAuthoring>();
            a.Wood = 10;
            b.Wood = 30;
            var track = stage.Track<Tl_Pack_Inventory_CraftClip_TlData>(hero);
            Clip(track, 1, 6, new Tl_Pack_Inventory_CraftClip_TlData
            {
                Input = Item.Wood, InputCount = 3, Output = Item.Coin, OutputCount = 9
            });
            Pickup(track, 2, Item.Key, 1);
            stage.At(3);
            Assert.AreEqual(7, a.CurrentBag.Wood);
            Assert.AreEqual(1, a.CurrentBag.Key);
            stage.Player.SetGenericBinding(track, other);
            stage.Host.Bind();
            stage.At(4);
            Assert.AreEqual(new Bag { Wood = 10 }, a.CurrentBag);
            Assert.AreEqual(new Bag { Wood = 27, Key = 1 }, b.CurrentBag);
            stage.At(5);
            Assert.AreEqual(new Bag { Wood = 27, Key = 1, Coin = 9 }, b.CurrentBag);
            other.GetComponent<TlPickup>().enabled = false;
            Assert.AreEqual(new Bag { Wood = 27, Coin = 9 }, b.CurrentBag);
            stage.Host.Stop();
            Assert.AreEqual(new Bag { Wood = 30 }, b.CurrentBag);
        }

        [Test]
        public void StoppingOneDirectorDoesNotClearAnotherReceiversItems()
        {
            using var gifts = new Stage();
            using var crafts = new Stage();
            var actor = gifts.Actor(typeof(TlGive), typeof(TlCraft));
            var current = actor.GetComponent<TlBagAuthoring>();
            current.Wood = 8;
            Give(gifts.Track<Tl_Pack_Inventory_GiveClip_TlData>(actor), 1, Item.Wood, 5);
            Clip(crafts.Track<Tl_Pack_Inventory_CraftClip_TlData>(actor), 0, 3,
                new Tl_Pack_Inventory_CraftClip_TlData { Input = Item.Wood, InputCount = 1, Output = Item.Plank, OutputCount = 2 });
            gifts.At(9);
            crafts.At(9);
            Assert.AreEqual(new Bag { Wood = 12, Plank = 2 }, current.CurrentBag);
            gifts.Host.Stop();
            Assert.AreEqual(new Bag { Wood = 7, Plank = 2 }, current.CurrentBag);
            crafts.Host.Stop();
            Assert.AreEqual(new Bag { Wood = 8 }, current.CurrentBag);
        }

        [Test]
        public void ARowOfPickupsAloneExplainsTheMissingPlaybackTrack()
        {
            using var stage = new Stage();
            var actor = stage.Actor(typeof(TlPickup));
            Pickup(stage.Timeline.markerTrack, 5, Item.Gem, 1);
            stage.Host.Bind(actor.GetComponent<TlPickup>());
            StringAssert.Contains("unmuted Tl Track", stage.Host.BindingError);
            Assert.AreEqual(default(Bag), actor.GetComponent<TlBagAuthoring>().CurrentBag);
        }

        [Test]
        public void WarmCraftTicksAllocateNothing()
        {
            using var stage = new Stage();
            var actor = stage.Actor(typeof(TlCraft));
            var track = stage.Track<Tl_Pack_Inventory_CraftClip_TlData>(actor);
            for (var tick = 0; tick < 30; tick++)
                Clip(track, tick, tick + 1, new Tl_Pack_Inventory_CraftClip_TlData
                {
                    Input = Item.Stone, InputCount = 2, Output = Item.Plank, OutputCount = 1
                });
            stage.At(6);
            var step = 6;
            TestDelegate advance = () =>
            {
                stage.Player.time = ++step / 60.0;
                stage.Player.Evaluate();
            };
            advance();
            Assert.That(advance, Is.Not.AllocatingGCMemory());
            Assert.AreEqual(8, stage.Host.Tick);
            Assert.AreEqual(new Bag { Stone = -18, Plank = 9 }, actor.GetComponent<TlBagAuthoring>().CurrentBag);
        }
    }
}
