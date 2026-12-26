using System;
using System.Collections;
using NUnit.Framework;
using Tl.Generated;
using Tl.Unity;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.TestTools;
using UnityEngine.Timeline;
using Object = UnityEngine.Object;

namespace DirectorExample
{
    public sealed class LiftScene : IDisposable
    {
        public readonly GameObject Root = new GameObject("Lift");
        public readonly TimelineAsset Timeline = ScriptableObject.CreateInstance<TimelineAsset>();
        public readonly PlayableDirector Player;
        public readonly TlDirector Host;
        public readonly TlLift Lift;
        public readonly TlBellCounter Bell;

        public LiftScene()
        {
            var track = Timeline.CreateTrack<TlTrack>(null, "Height");
            track.Template = new Tl_Unity_Lift_TlData();
            Add(30, 10);
            Add(45, 100);
            Timeline.CreateMarkerTrack();
            Timeline.markerTrack.CreateMarker<TlMarker>(0.75).Data = new DirectorExample_Bell_TlMarkerData { Rings = 3 };
            track.CreateMarker<TlMarker>(1).Data = new DirectorExample_Bell_TlMarkerData { Rings = 7 };
            Player = Root.AddComponent<PlayableDirector>();
            Player.playOnAwake = false;
            Player.timeUpdateMode = DirectorUpdateMode.Manual;
            Player.playableAsset = Timeline;
            Lift = Root.AddComponent<TlLift>();
            Bell = Root.AddComponent<TlBellCounter>();
            Host = Root.AddComponent<TlDirector>();
            Host.Bind(Lift, Bell);

            void Add(int start, float height)
            {
                var clip = track.CreateClip<TlClip>();
                clip.start = start / 60.0;
                clip.duration = 0.5;
                ((TlClip)clip.asset).Data = new Tl_Unity_Lift_TlData { Height = height };
            }
        }

        public void At(int tick)
        {
            Player.time = tick / 60.0;
            Player.Evaluate();
        }

        public void Dispose()
        {
            if (Root != null) Object.DestroyImmediate(Root);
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

    public class TlDirectorPlayTests
    {
        [UnityTest]
        public IEnumerator PauseSeekResumeDisableDestroyAndReplayBesideALiveDirector()
        {
            using var scene = new LiftScene();
            using var other = new LiftScene();
            other.At(60);
            scene.Host.Play();
            yield return null;
            scene.At(52);
            Assert.AreEqual(55, scene.Root.transform.localPosition.y);
            scene.Host.Pause();
            yield return null;
            Assert.AreEqual(52, scene.Host.Tick);
            scene.Host.Seek(0.5);
            Assert.AreEqual(10, scene.Root.transform.localPosition.y);
            Assert.AreEqual(0, scene.Bell.Rings);
            scene.Host.Resume();
            scene.At(60);
            Assert.AreEqual(10, scene.Bell.Rings);
            scene.Host.enabled = false;
            scene.At(50);
            Assert.AreEqual(0, scene.Bell.Rings);
            scene.Host.enabled = true;
            scene.At(50);
            Assert.AreEqual(3, scene.Bell.Rings);
            scene.Host.Stop();
            Assert.AreEqual(-1, scene.Host.Tick);
            Assert.AreEqual(0, scene.Root.transform.localPosition.y);
            scene.Host.Play();
            scene.At(60);
            Assert.AreEqual(10, scene.Bell.Rings);
            Object.Destroy(scene.Root);
            yield return null;
            Assert.IsTrue(scene.Bell == null);
            using var replacement = new LiftScene();
            replacement.At(30);
            Assert.AreEqual(0, replacement.Bell.Rings);
            Assert.AreEqual(10, other.Bell.Rings);
            Assert.AreEqual(100, other.Root.transform.localPosition.y);
        }
    }
}
