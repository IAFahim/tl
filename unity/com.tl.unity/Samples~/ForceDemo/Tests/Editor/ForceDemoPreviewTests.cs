using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Tl.Unity;
using Tl.Unity.Editor;
using Unity.Collections;
using Unity.Entities;
using Unity.Scenes;
using Unity.Scenes.Editor;
using Unity.Transforms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.Timeline;

namespace ForceDemo.Tests
{
    public partial class ForceDemoPreviewTests
    {
        static readonly int[] Ticks = { 30, 60, 90 };
        const double Gap = 2.5;

        [UnityTest]
        public IEnumerator ScrubbingInEditModeShowsWhatPlayDoes()
        {
            var scene = Build();
            var timeline = AssetDatabase.LoadAssetAtPath<TimelineAsset>(Path.GetDirectoryName(scene).Replace('\\', '/') + "/Push.playable");
            var clip = timeline.GetOutputTracks().OfType<TlTrack>().First().GetClips().First();
            EditorSceneManager.OpenScene(scene);
            SubSceneUtility.EditScene(UnityEngine.Object.FindAnyObjectByType<SubScene>());
            yield return null;
            var director = UnityEngine.Object.FindAnyObjectByType<PlayableDirector>();
            Assert.IsNotNull(director, "the Cube with its Playable Director is loaded");
            var rest = director.transform.localPosition;
            var preview = new Dictionary<int, float>();
            float end, stronger, undone;
            string shot = null;
            AnimationMode.StartAnimationMode();
            try
            {
                foreach (var tick in Ticks)
                    preview[tick] = Scrub(director, tick / 60.0);
                end = Scrub(director, Gap);
                shot = Shot("ForceDemo-preview.png", director.gameObject.scene);
                Undo.IncrementCurrentGroup();
                var serialized = new SerializedObject(clip.asset);
                serialized.FindProperty("Data.Strength").floatValue = 8f;
                serialized.ApplyModifiedProperties();
                stronger = Scrub(director, Gap);
                Undo.PerformUndo();
                undone = Scrub(director, Gap);
            }
            finally
            {
                AnimationMode.StopAnimationMode();
            }
            var restored = director.transform.localPosition;
            var sceneDirty = director.gameObject.scene.isDirty;

            var play = new Dictionary<int, float>();
            yield return new EnterPlayMode();
            yield return ObservePush(play);
            yield return new ExitPlayMode();
            var playEnd = play[125];

            var line = string.Format(CultureInfo.InvariantCulture, "ForceDemo preview end={0:0.0000} play={1:0.0000} strength8={2:0.0000} undone={3:0.0000} rest={4} restored={5} sceneDirty={6} shot={7}", end, playEnd, stronger, undone, rest, restored, sceneDirty, shot ?? "none");
            foreach (var tick in Ticks)
                line += string.Format(CultureInfo.InvariantCulture, " tick{0}: preview={1:0.0000} play={2}", tick, preview[tick], play.TryGetValue(tick, out var p) ? p.ToString("0.0000", CultureInfo.InvariantCulture) : "missed");
            Debug.Log(line);
            Assert.AreEqual(4.0333f, end, 0.01f, "the end of Push in Edit mode");
            Assert.AreEqual(playEnd, end, 1e-3f, "Edit mode ends where Play ends");
            foreach (var tick in Ticks)
                Assert.AreEqual(play[tick], preview[tick], 1e-3f, "same x at tick " + tick);
            Assert.AreEqual(8.0667f, stronger, 0.02f, "Strength 8 previews twice as far");
            Assert.AreEqual(end, undone, 1e-4f, "Undo brings the preview back");
            Assert.AreEqual(rest, restored, "leaving the preview puts the cube back");
            Assert.IsFalse(sceneDirty, "the preview leaves no change in the scene");
        }

        [UnityTest]
        public IEnumerator ScrubbingAtTheEndOfPushShowsWhatPlayDoes()
        {
            var scene = Build();
            EditorSceneManager.OpenScene(scene);
            SubSceneUtility.EditScene(UnityEngine.Object.FindAnyObjectByType<SubScene>());
            yield return null;
            var director = UnityEngine.Object.FindAnyObjectByType<PlayableDirector>();
            Assert.IsNotNull(director, "the Cube with its Playable Director is loaded");
            var rest = director.transform.localPosition;
            var preview = new Dictionary<double, float>();
            AnimationMode.StartAnimationMode();
            try
            {
                foreach (var time in EndTimes)
                    preview[time] = Scrub(director, time);
                foreach (var time in EndTimes.Reverse())
                    Assert.AreEqual(preview[time], Scrub(director, time), 1e-5f, "a second scrub to " + time + " gives the same x");
            }
            finally
            {
                AnimationMode.StopAnimationMode();
            }
            Assert.AreEqual(rest, director.transform.localPosition, "leaving the preview puts the cube back");

            var play = new Dictionary<int, float>();
            yield return new EnterPlayMode();
            yield return ObservePush(play);
            yield return new ExitPlayMode();

            Assert.IsNotEmpty(play, "No fixed-step Push samples arrived within 60 seconds");
            var last = play.Keys.Max();
            var line = "ForceDemo end of Push: play last tick=" + last + " x=" + play[last].ToString("0.0000", CultureInfo.InvariantCulture);
            foreach (var time in EndTimes)
            {
                var tick = Tick(time);
                var sample = tick > last ? "held at " + last : play[tick].ToString("0.0000", CultureInfo.InvariantCulture);
                line += string.Format(CultureInfo.InvariantCulture, " t{0}: preview={1:0.0000} play={2}", time, preview[time], sample);
            }
            Debug.Log(line);
            Assert.AreEqual(179, last, "Push plays through its final tick");
            Assert.Greater(play[119], play[118], "the last force tick still moves the cube");
            Assert.AreEqual(play[119], play[120], "the first empty tick keeps the push");
            Assert.AreEqual(play[120], play[179], "the gap holds through the last playable tick");
            foreach (var time in EndTimes)
            {
                var tick = Tick(time);
                var expected = tick >= 180 ? play[last] : play[tick];
                Assert.AreEqual(expected, preview[time], 1e-3f, "same x as Play at " + time + " s (tick " + tick + ")");
                Assert.AreEqual(4.0333f, preview[time], 0.01f, "Push has settled at " + time + " s");
            }
        }

        static readonly double[] EndTimes = { 2.0, 2.5, 2.999, 3.0, 3.001 };

        static int Tick(double time) => (int)Math.Round(time * 60.0);

        [DisableAutoCreation]
        [UpdateInGroup(typeof(FixedStepSimulationSystemGroup))]
        [UpdateAfter(typeof(global::Tl.TlSimulationGroup))]
        partial struct PushObserver : ISystem
        {
            public struct Sample
            {
                public int Tick;
                public float X;
            }

            EntityQuery cubes;
            public FixedList4096Bytes<Sample> Samples;
            public bool Finished;

            public void OnCreate(ref SystemState state)
            {
                cubes = state.GetEntityQuery(ComponentType.ReadOnly<TlTimelineSet>(), ComponentType.ReadOnly<Playback>(),
                    ComponentType.ReadOnly<LocalTransform>());
            }

            public void OnUpdate(ref SystemState state)
            {
                if (Finished || cubes.IsEmpty)
                    return;
                var entities = state.EntityManager;
                var cube = cubes.GetSingletonEntity();
                var playbacks = entities.GetBuffer<Playback>(cube, true);
                var push = entities.GetBuffer<TlTimelineSet>(cube, true)[0].Id;
                if (playbacks.Length == 0 || playbacks[0].Timeline == 0 || playbacks[0].Timeline != push)
                {
                    Finished = Samples.Length != 0;
                    return;
                }
                if ((playbacks[0].Flags & global::Tl.PlaybackFlags.StartPending) != 0)
                    return;
                var at = TimelineTicks.Dense(entities).TickAt(playbacks, 0);
                Samples.Add(new Sample { Tick = at, X = entities.GetComponentData<LocalTransform>(cube).Position.x });
            }
        }

        static IEnumerator ObservePush(Dictionary<int, float> play)
        {
            var world = World.DefaultGameObjectInjectionWorld;
            var group = world.GetExistingSystemManaged<FixedStepSimulationSystemGroup>();
            var observer = world.CreateSystem<PushObserver>();
            try
            {
                group.AddSystemToUpdateList(observer);
                var deadline = Time.realtimeSinceStartup + 60f;
                while (!world.Unmanaged.GetUnsafeSystemRef<PushObserver>(observer).Finished && Time.realtimeSinceStartup < deadline)
                    yield return null;
                foreach (var sample in world.Unmanaged.GetUnsafeSystemRef<PushObserver>(observer).Samples)
                    play[sample.Tick] = sample.X;
            }
            finally
            {
                if (world.IsCreated)
                {
                    group.RemoveSystemFromUpdateList(observer);
                    group.SortSystems();
                    world.DestroySystem(observer);
                }
            }
        }

        static float Scrub(PlayableDirector director, double time)
        {
            director.time = time;
            director.Evaluate();
            return director.transform.localPosition.x;
        }

        static string Shot(string file, UnityEngine.SceneManagement.Scene subScene)
        {
            var camera = Camera.main;
            if (camera == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                return null;
            var target = RenderTexture.GetTemporary(640, 360, 24);
            var previous = RenderTexture.active;
            camera.targetTexture = target;
            var mask = EditorSceneManager.GetSceneCullingMask(subScene);
            EditorSceneManager.SetSceneCullingMask(subScene, EditorSceneManager.DefaultSceneCullingMask);
            camera.Render();
            EditorSceneManager.SetSceneCullingMask(subScene, mask);
            RenderTexture.active = target;
            var texture = new Texture2D(640, 360, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, 640, 360), 0, 0);
            texture.Apply();
            camera.targetTexture = null;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            var path = Path.GetFullPath(Path.Combine("Logs", file));
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            return path;
        }

        static string Build()
        {
            var builder = Type.GetType("ForceDemoBuilder, Tl.Demo.ForceDemo.Editor");
            Assert.IsNotNull(builder, "ForceDemoBuilder is compiled into Tl.Demo.ForceDemo.Editor");
            return (string)builder.GetMethod("Build").Invoke(null, null);
        }
    }
}
