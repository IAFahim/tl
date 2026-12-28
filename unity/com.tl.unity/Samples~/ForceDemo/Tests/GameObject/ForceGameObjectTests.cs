using System;
using NUnit.Framework;
using Tl;
using Tl.Generated;
using Tl.Unity;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.TestTools.Constraints;
using UnityEngine.Timeline;
using float3 = Unity.Mathematics.float3;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace ForceDemo.Tests
{
    public sealed class ForceGameObjectTests
    {
        sealed class Stage : IDisposable
        {
            public readonly GameObject Parent = new GameObject("Force parent");
            public readonly TimelineAsset Timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            public readonly PlayableDirector Player;
            public readonly TlDirector Host;
            public readonly int Rate;

            public Stage(int rate)
            {
                Rate = rate;
                Parent.transform.SetPositionAndRotation(new Vector3(8, 1, -4), Quaternion.Euler(0, 90, 0));
                Parent.transform.localScale = Vector3.one * 2;
                Timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
                Timeline.fixedDuration = 180.0 / rate;
                Player = Parent.AddComponent<PlayableDirector>();
                Player.playOnAwake = false;
                Player.timeUpdateMode = DirectorUpdateMode.Manual;
                Player.playableAsset = Timeline;
                Host = Parent.AddComponent<TlDirector>();
            }

            public TlForce Actor()
            {
                var actor = new GameObject("Force target", typeof(TlForce));
                actor.transform.SetParent(Parent.transform, false);
                return actor.GetComponent<TlForce>();
            }

            public TlTrack Push(TlForce receiver, int start, int length, float3 direction, float strength, float from, float to)
            {
                var track = Timeline.CreateTrack<TlTrack>(null, "Force");
                track.Template = new ForceClip_TlData();
                Player.SetGenericBinding(track, receiver.gameObject);
                var clip = track.CreateClip<TlClip>();
                clip.start = start / (double)Rate;
                clip.duration = length / (double)Rate;
                var keys = new Keyframe[TlCurve.Samples];
                for (var i = 0; i < keys.Length; i++)
                    keys[i] = new Keyframe(i / (float)(keys.Length - 1), from + (to - from) * i / (keys.Length - 1));
                ((TlClip)clip.asset).Data = new ForceClip_TlData
                {
                    Direction = direction,
                    Strength = strength,
                    Falloff = new AnimationCurve(keys)
                };
#if UNITY_EDITOR
                using var serialized = new UnityEditor.SerializedObject(track);
                serialized.FindProperty("bakedRate").intValue = Rate;
                serialized.ApplyModifiedPropertiesWithoutUndo();
#endif
                return track;
            }

            public void At(int tick)
            {
                Host.Seek(tick / (double)Rate);
                Assert.IsNull(Host.BindingError);
                Assert.AreEqual(tick, Host.Tick);
            }

            public void Dispose()
            {
                Host.Stop();
                Object.DestroyImmediate(Parent);
                foreach (var track in Timeline.GetOutputTracks())
                {
                    foreach (var clip in track.GetClips())
                        Object.DestroyImmediate(clip.asset);
                    Object.DestroyImmediate(track);
                }
                Object.DestroyImmediate(Timeline);
            }
        }

        [Test]
        public void ForceMenuUsesTheOriginalClipAndSampleAssembly()
        {
            var mirror = new ForceClip_TlData();
            Assert.AreEqual("Force", mirror.MenuName);
            Assert.AreEqual(typeof(ForceClip), mirror.ClipType);
            Assert.AreEqual("Tl.Generated.ForceClip_TlData, Tl.Demo.ForceDemo",
                mirror.GetType().FullName + ", " + mirror.GetType().Assembly.GetName().Name);
            Assert.AreEqual("Tl.Demo.ForceDemo.GameObject", typeof(TlForce).Assembly.GetName().Name);
            Assert.IsFalse(Array.Exists(typeof(TlForce).Assembly.GetReferencedAssemblies(),
                assembly => assembly.Name.StartsWith("Unity.Entities", StringComparison.Ordinal)));
        }

#if UNITY_EDITOR
        [TestCase(37, 395502309100013639UL)]
        [TestCase(50, 605009252363917403UL)]
        [TestCase(120, 17954512972229600372UL)]
#endif
        [TestCase(60, 6950943403859469428UL)]
        public void TwoTracksIntegrateOncePerTickInParentSpace(int rate, ulong expected)
        {
            using var stage = new Stage(rate);
            var cube = stage.Actor();
            stage.Push(cube, 0, 120, new float3(1, 0, 0.5f), 2.5f, 1f, 0f);
            stage.Push(cube, 30, 120, new float3(0, 1, -0.25f), 1.25f, 0.2f, 1f);
            var hash = TlStateHash.Begin();
            Vector3 at60 = default;
            for (var tick = 0; tick < 180; tick++)
            {
                stage.At(tick);
                var position = cube.transform.localPosition;
                if (tick == 60)
                    at60 = position;
                hash.FloatLane(position.x);
                hash.FloatLane(position.y);
                hash.FloatLane(position.z);
            }
            Assert.AreEqual(expected, hash.Value);
            stage.At(60);
            Assert.AreEqual(at60, cube.transform.localPosition);
            stage.Host.Stop();
            Assert.AreEqual(Vector3.zero, cube.transform.localPosition);
        }

        [Test]
        public void FinalTickMovesOnceAndDisableAndRebindRestoreTheLocalOrigin()
        {
            using var stage = new Stage(60);
            var first = stage.Actor();
            var other = stage.Actor();
            var origin = new Vector3(1, 2, 3);
            first.transform.localPosition = origin;
            var track = stage.Push(first, 3, 1, new float3(1, 0, 0), 60f, 1f, 1f);
            stage.At(2);
            Assert.AreEqual(origin, first.transform.localPosition);
            stage.At(3);
            stage.At(3);
            stage.At(4);
            Assert.AreEqual(origin + Vector3.right, first.transform.localPosition);
            stage.Player.SetGenericBinding(track, other.gameObject);
            stage.Player.RebuildGraph();
            stage.At(4);
            Assert.AreEqual(origin, first.transform.localPosition);
            Assert.AreEqual(Vector3.right, other.transform.localPosition);
            other.enabled = false;
            Assert.AreEqual(Vector3.zero, other.transform.localPosition);
            stage.At(2);
            other.enabled = true;
            stage.At(3);
            Assert.AreEqual(Vector3.right, other.transform.localPosition);
            stage.Host.enabled = false;
            Assert.AreEqual(Vector3.zero, other.transform.localPosition);
        }

        [Test]
        public void WarmForceTicksAllocateNothing()
        {
            using var stage = new Stage(60);
            var cube = stage.Actor();
            stage.Push(cube, 0, 120, new float3(0, 1, 0), 60f, 1f, 1f);
            stage.At(10);
            TestDelegate run = () => stage.Host.Seek(100 / 60.0);
            Assert.That(run, Is.Not.AllocatingGCMemory());
            Assert.AreEqual(Vector3.up * 101, cube.transform.localPosition);
        }
    }
}
