#if UNITY_EDITOR
using System.Collections;
using System.Globalization;
using System.IO;
using NUnit.Framework;
using Tl.Unity;
using Unity.Entities;
using Unity.Transforms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EventsDemo.Tests
{
    public class EventsDemoTests
    {
        const int Steps = 600;
        const int ExpectedStrikes = 15;

        [UnityTest]
        public IEnumerator FifteenCuesRequestReactionsAndSpawnAuthoredEffects()
        {
            var scene = ScenePath("Events Demo");
            Assert.IsNotNull(scene, "Build the demo first: Tl > Samples > Build Events Demo.");
            var warnings = 0;
            var errors = 0;
            var firstProblem = "";
            void Count(string message, string stack, LogType type)
            {
                if (type == LogType.Warning)
                    warnings++;
                else if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                    errors++;
                else
                    return;
                if (firstProblem.Length == 0)
                    firstProblem = message;
            }
            Application.logMessageReceived += Count;
            try
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new LoadSceneParameters(LoadSceneMode.Single));
                var entities = World.DefaultGameObjectInjectionWorld.EntityManager;
                using var knights = entities.CreateEntityQuery(ComponentType.ReadOnly<Score>(), ComponentType.ReadOnly<Attacker>());
                using var dummies = entities.CreateEntityQuery(ComponentType.ReadOnly<Squash>(), ComponentType.ReadOnly<Playback>(), ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<PostTransformMatrix>());
                using var sparks = entities.CreateEntityQuery(ComponentType.ReadOnly<Spark>(), ComponentType.ReadOnly<LocalTransform>());
                var deadline = Time.realtimeSinceStartup + 120f;
                while ((knights.IsEmpty || dummies.IsEmpty) && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Assert.IsFalse(knights.IsEmpty, "the Knight with Arena Attacker appears after the SubScene loads");
                Assert.IsFalse(dummies.IsEmpty, "the independently baked Dummy has a Hurt playback, Squash and nonuniform transform");
                var knight = knights.GetSingletonEntity();
                var dummy = dummies.GetSingletonEntity();
                Assert.AreEqual(dummy, entities.GetComponentData<Attacker>(knight).Target, "the cue targets the independently baked Dummy, not another entity");
                var sawSpark = false;
                var sawHurt = false;
                var mismatch = -1;
                var heightMask = 0;
                var shot = "none";
                deadline = Time.realtimeSinceStartup + 60f;
                while (Time.realtimeSinceStartup < deadline)
                {
                    yield return null;
                    var score = entities.GetComponentData<Score>(knight);
                    if (!sawSpark && !sparks.IsEmpty)
                        shot = Shot("EventsDemo.png");
                    sawSpark |= !sparks.IsEmpty;
                    foreach (var playback in entities.GetBuffer<Playback>(dummy))
                        sawHurt |= playback.Timeline != 0;
                    if (mismatch < 0 && (score.Strikes != score.Hurts || score.Strikes != score.Sparks))
                        mismatch = score.Ticks;

                    // FadeSparks changes scale and lifetime, not position. Read the real spawned
                    // transforms so an ignored/corrupt event payload cannot pass via counters alone.
                    var targetY = entities.GetComponentData<LocalTransform>(dummy).Position.y;
                    using var positions = sparks.ToComponentDataArray<LocalTransform>(Unity.Collections.Allocator.Temp);
                    foreach (var position in positions)
                    {
                        var height = position.Position.y - targetY;
                        if (Mathf.Abs(height - 0.5f) < 0.0001f)
                            heightMask |= 1;
                        else if (Mathf.Abs(height - 1.1f) < 0.0001f)
                            heightMask |= 2;
                        else if (Mathf.Abs(height - 1.7f) < 0.0001f)
                            heightMask |= 4;
                        else if (mismatch < 0)
                            mismatch = score.Ticks;
                    }
                    if (score.Ticks >= Steps)
                        break;
                }
                var final = entities.GetComponentData<Score>(knight);
                Debug.Log(string.Format(CultureInfo.InvariantCulture, "TL-DEMO events strikes={0} hurt={1} sparks={2} heightMask={3} ticks={4} sawSpark={5} sawHurt={6} mismatchAt={7} warnings={8} errors={9} shot={10}",
                    final.Strikes, final.Hurts, final.Sparks, heightMask, final.Ticks, sawSpark, sawHurt, mismatch, warnings, errors, shot));
                Assert.That(final.Ticks, Is.InRange(Steps, Steps + 19), "the test read the numbers within the first 20 ticks after step 600");
                Assert.AreEqual(ExpectedStrikes, final.Strikes, "Combo loops every 120 ticks with strikes at 20, 50 and 80: 5 loops, 15 strikes");
                Assert.AreEqual(ExpectedStrikes, final.Hurts, "every cue requests Hurt on the dummy");
                Assert.AreEqual(ExpectedStrikes, final.Sparks, "every strike spawns a spark");
                Assert.IsTrue(sawSpark, "spark entities were alive at some frame");
                Assert.IsTrue(sawHurt, "the dummy played Hurt at some frame");
                Assert.AreEqual(7, heightMask, "all three authored heights were visible on real spark entities");
                Assert.AreEqual(-1, mismatch, "each cue requested one reaction and one spark; all observed sparks had authored heights");
                Assert.AreEqual(0, warnings, "no warnings while the demo plays: " + firstProblem);
                Assert.AreEqual(0, errors, "no errors while the demo plays: " + firstProblem);
            }
            finally
            {
                Application.logMessageReceived -= Count;
            }
        }

        static string Shot(string file)
        {
            var camera = Camera.main;
            if (camera == null || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                return "none";
            var target = RenderTexture.GetTemporary(960, 540, 24);
            var previous = RenderTexture.active;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(960, 540, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
            image.Apply();
            camera.targetTexture = null;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            var path = Path.GetFullPath(Path.Combine("Logs", file));
            File.WriteAllBytes(path, image.EncodeToPNG());
            UnityEngine.Object.Destroy(image);
            return path;
        }

        static string ScenePath(string name)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:SceneAsset " + name))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == name)
                    return path;
            }
            return null;
        }
    }
}
#endif
