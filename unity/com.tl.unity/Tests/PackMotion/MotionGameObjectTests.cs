using System;
using System.Collections;
using NUnit.Framework;
using Tl.Generated;
using Tl.Unity;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.Timeline;
using float3 = Tl.Mathematics.float3;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace TlPacks.Motion.Tests
{
    public class MotionGameObjectTests
    {
        sealed class Stage : IDisposable
        {
            public readonly GameObject Root = new GameObject("Moved parent");
            public readonly TimelineAsset Timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            public readonly PlayableDirector Player;
            public readonly TlDirector Host;

            public Stage(double seconds)
            {
                Root.transform.SetPositionAndRotation(new Vector3(5f, 2f, -4f), Quaternion.Euler(0f, 90f, 0f));
                Root.transform.localScale = Vector3.one * 2f;
                Timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
                Timeline.fixedDuration = seconds;
                var director = new GameObject("Director");
                director.transform.SetParent(Root.transform, false);
                Player = director.AddComponent<PlayableDirector>();
                Player.playOnAwake = false;
                Player.timeUpdateMode = DirectorUpdateMode.Manual;
                Player.playableAsset = Timeline;
                Host = director.AddComponent<TlDirector>();
            }

            public GameObject Actor(Vector3 place, params Type[] receivers)
            {
                var actor = new GameObject("Actor", receivers);
                actor.transform.SetParent(Root.transform, false);
                actor.transform.localPosition = place;
                return actor;
            }

            public T Clip<T>(GameObject actor, double start, double seconds, T data) where T : TlClipData, new()
            {
                var track = Timeline.CreateTrack<TlTrack>(null, typeof(T).Name);
                track.Template = new T();
                Player.SetGenericBinding(track, actor);
                var clip = track.CreateClip<TlClip>();
                clip.start = start;
                clip.duration = seconds;
                ((TlClip)clip.asset).Data = data;
                return data;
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
                Object.DestroyImmediate(Root);
                foreach (var output in Timeline.GetOutputTracks())
                {
                    foreach (var clip in output.GetClips())
                        Object.DestroyImmediate(clip.asset);
                    Object.DestroyImmediate(output);
                }
                Object.DestroyImmediate(Timeline);
            }
        }

        static readonly Vector3 Place = new Vector3(10f, 0f, 3f);

        static AnimationCurve Linear => AnimationCurve.Linear(0f, 0f, 1f, 1f);

        static Tl_Pack_Motion_StepClip_TlData StepBy(float x, float y, float z)
            => new Tl_Pack_Motion_StepClip_TlData { By = new float3(x, y, z), Ease = Linear };

        static Tl_Pack_Motion_MoveClip_TlData MoveTo(float x, int priority = 0)
            => new Tl_Pack_Motion_MoveClip_TlData { From = new float3(x, 0f, 0f), To = new float3(x, 0f, 0f), Ease = Linear, Priority = priority };

        static void Near(Vector3 expected, Vector3 actual, string message = null)
            => Assert.Less(Vector3.Distance(expected, actual), 0.0005f, message ?? "expected " + expected.ToString("F4") + ", was " + actual.ToString("F4"));

        [Test]
        public void StepStartsWhereTheObjectStandsAndStaysThereAfterStop()
        {
            using var stage = new Stage(1);
            var actor = stage.Actor(Place, typeof(TlStep));
            stage.Clip(actor, 0, 1, StepBy(0f, 0f, 3f));
            stage.At(0);
            Near(Place, actor.transform.localPosition);
            stage.At(59);
            Near(Place + Vector3.forward * 3f, actor.transform.localPosition);
            stage.Host.Stop();
            Near(Place + Vector3.forward * 3f, actor.transform.localPosition, "a finished timeline leaves the object where it brought it");
            stage.At(59);
            Near(Place + Vector3.forward * 6f, actor.transform.localPosition, "playing again starts from the new place");
        }

        [Test]
        public void RebuildingOrRebindingInTheMiddleReplaysThePassInsteadOfAddingItTwice([Values("rebuild", "bind", "edit", "host")] string change)
        {
            using var stage = new Stage(1);
            var actor = stage.Actor(Place, typeof(TlStep));
            var step = stage.Clip(actor, 0, 1, StepBy(0f, 0f, 59f));
            stage.At(30);
            Near(Place + Vector3.forward * 30f, actor.transform.localPosition);
            if (change == "bind")
            {
                stage.Host.Bind();
                Near(Place + Vector3.forward * 30f, actor.transform.localPosition);
            }
            else if (change == "host")
            {
                stage.Host.enabled = false;
                Near(Place + Vector3.forward * 30f, actor.transform.localPosition);
                stage.Host.enabled = true;
            }
            else
            {
                if (change == "edit")
                    step.By = new float3(59f, 0f, 0f);
                stage.Player.RebuildGraph();
            }
            stage.At(31);
            Near(Place + (change == "edit" ? Vector3.right : Vector3.forward) * 31f, actor.transform.localPosition);
            stage.Host.Stop();
            stage.At(59);
            Near(Place + (change == "edit" ? new Vector3(90f, 0f, 0f) : new Vector3(0f, 0f, 90f)), actor.transform.localPosition);
        }

        [UnityTest]
        public IEnumerator RebuildingAPlayingLoopNeverAddsAStepTwice([Values] bool keepTime)
        {
            using var stage = new Stage(1);
            var actor = stage.Actor(Place, typeof(TlStep));
            stage.Clip(actor, 0, 1, StepBy(0f, 0f, 59f));
            stage.Player.extrapolationMode = DirectorWrapMode.Loop;
            stage.Player.timeUpdateMode = DirectorUpdateMode.GameTime;
            var before = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 40f;
            try
            {
                stage.Host.Play();
                var passStart = Place;
                int passes = 0, last = -1, rebuilds = 0;
                for (var frame = 0; frame < 150; frame++)
                {
                    yield return null;
                    var tick = stage.Host.Tick;
                    if (tick < 0)
                        continue;
                    if (tick < last)
                    {
                        passes++;
                        passStart += Vector3.forward * 59f;
                    }
                    last = tick;
                    Near(passStart + Vector3.forward * tick, actor.transform.localPosition, "frame " + frame + " pass " + passes + " tick " + tick + " at " + actor.transform.localPosition.ToString("F3"));
                    if (frame % 55 != 20)
                        continue;
                    Assert.AreEqual(PlayState.Playing, stage.Player.state);
                    var time = stage.Player.time;
                    stage.Player.RebuildGraph();
                    rebuilds++;
                    if (keepTime)
                    {
                        stage.Player.time = time;
                        continue;
                    }
                    passStart = actor.transform.localPosition;
                    last = -1;
                }
                Assert.AreEqual(3, rebuilds);
                Assert.GreaterOrEqual(passes, 1);
            }
            finally
            {
                Time.captureDeltaTime = before;
            }
        }

        [UnityTest]
        public IEnumerator ATimelineThatEndsByItselfLeavesTheObjectThereAndTheNextPlayGoesOn()
        {
            using var stage = new Stage(0.5);
            var actor = stage.Actor(Place, typeof(TlStep), typeof(TlSpin));
            stage.Clip(actor, 0, 0.5, StepBy(0f, 0f, 3f));
            stage.Player.extrapolationMode = DirectorWrapMode.None;
            stage.Player.timeUpdateMode = DirectorUpdateMode.GameTime;
            var before = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 40f;
            try
            {
                for (var play = 1; play <= 3; play++)
                {
                    stage.Host.Play();
                    for (var frame = 0; frame < 60 && stage.Player.state == PlayState.Playing; frame++)
                        yield return null;
                    Assert.AreNotEqual(PlayState.Playing, stage.Player.state);
                    yield return null;
                    Near(Place + Vector3.forward * (3f * play), actor.transform.localPosition, "after play " + play + " he is at " + actor.transform.localPosition.ToString("F4"));
                }
            }
            finally
            {
                Time.captureDeltaTime = before;
            }
        }

        [Test]
        public void RewindReturnsToTheStartOfThePassInEitherTrackOrder([Values] bool moveFirst, [Values] bool moveLater)
        {
            using var stage = new Stage(2);
            var actor = stage.Actor(Place, typeof(TlStep), typeof(TlMove));
            var start = moveLater ? 0.5 : 0.0;
            if (moveFirst)
                stage.Clip(actor, start, 0.5, MoveTo(7f));
            stage.Clip(actor, 0, 1.5, StepBy(0f, 0f, 3f));
            if (!moveFirst)
                stage.Clip(actor, start, 0.5, MoveTo(7f));
            stage.At(100);
            var end = actor.transform.localPosition;
            Assert.Greater(Vector3.Distance(Place, end), 1f);
            stage.At(0);
            if (moveLater)
                Near(Place, actor.transform.localPosition);
            stage.At(100);
            Near(end, actor.transform.localPosition, "replaying gives the same place");
        }

        [Test]
        public void GameMovementBetweenTwoTicksIsKept()
        {
            using var stage = new Stage(1);
            var actor = stage.Actor(Place, typeof(TlStep));
            stage.Clip(actor, 0, 1, StepBy(0f, 0f, 3f));
            stage.At(20);
            actor.transform.localPosition += Vector3.right * 4f;
            stage.At(59);
            Near(Place + new Vector3(4f, 0f, 3f), actor.transform.localPosition);
        }

        [Test]
        public void TheHighestPriorityMoveWinsInEitherTrackOrder([Values] bool strongFirst)
        {
            using var stage = new Stage(1);
            var actor = stage.Actor(Place, typeof(TlMove));
            stage.Clip(actor, 0, strongFirst ? 0.5 : 1, strongFirst ? MoveTo(7f, 5) : MoveTo(2f, 1));
            stage.Clip(actor, 0, strongFirst ? 1 : 0.5, strongFirst ? MoveTo(2f, 1) : MoveTo(7f, 5));
            for (var tick = 0; tick < 60; tick++)
            {
                stage.At(tick);
                Near(Vector3.right * (tick < 30 ? 7f : 2f), actor.transform.localPosition);
            }
        }

        [Test]
        public void TwoObjectsOnOneTimelineMoveOnTheirOwn()
        {
            using var stage = new Stage(1);
            var first = stage.Actor(Place, typeof(TlStep));
            var second = stage.Actor(-Place, typeof(TlStep));
            stage.Clip(first, 0, 1, StepBy(0f, 0f, 3f));
            stage.Clip(second, 0, 1, StepBy(2f, 0f, 0f));
            stage.At(59);
            Near(Place + Vector3.forward * 3f, first.transform.localPosition);
            Near(-Place + Vector3.right * 2f, second.transform.localPosition);
        }

        [Test]
        public void ADisabledReceiverStaysWhereItIsAndGetsNoClips()
        {
            using var stage = new Stage(1);
            var actor = stage.Actor(Place, typeof(TlStep));
            stage.Clip(actor, 0, 1, StepBy(0f, 0f, 59f));
            stage.At(30);
            Near(Place + Vector3.forward * 30f, actor.transform.localPosition);
            actor.GetComponent<TlStep>().enabled = false;
            Near(Place + Vector3.forward * 30f, actor.transform.localPosition);
            stage.At(40);
            Near(Place + Vector3.forward * 30f, actor.transform.localPosition);
            actor.GetComponent<TlStep>().enabled = true;
            stage.At(41);
            Near(Place + Vector3.forward * 31f, actor.transform.localPosition);
        }

        [UnityTest]
        public IEnumerator ALoopingStepCarriesOnWhileSpinAndScaleKeepTheirRest()
        {
            using var stage = new Stage(0.5);
            var actor = stage.Actor(Place, typeof(TlStep), typeof(TlSpin), typeof(TlScale));
            var rest = Quaternion.Euler(0f, 0f, 30f);
            actor.transform.localRotation = rest;
            actor.transform.localScale = Vector3.one * 0.5f;
            stage.Clip(actor, 0, 0.5, StepBy(0f, 0f, 3f));
            stage.Clip(actor, 0, 0.5, new Tl_Pack_Motion_SpinClip_TlData { FromYaw = 0f, ToYaw = 90f, Ease = Linear });
            stage.Clip(actor, 0, 0.5, new Tl_Pack_Motion_ScaleClip_TlData { From = new float3(1f, 1f, 1f), To = new float3(2f, 4f, 2f), Ease = Linear });
            stage.Player.extrapolationMode = DirectorWrapMode.Loop;
            stage.Player.timeUpdateMode = DirectorUpdateMode.GameTime;
            var before = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 40f;
            try
            {
                stage.Host.Play();
                var passes = 0;
                var last = -1;
                for (var frame = 0; frame < 90; frame++)
                {
                    yield return null;
                    var tick = stage.Host.Tick;
                    if (tick < last)
                        passes++;
                    last = tick;
                    if (tick < 0)
                        continue;
                    Near(Place + Vector3.forward * (3f * (passes + tick / 29f)), actor.transform.localPosition);
                    var progress = tick / 30f;
                    Assert.Less(Quaternion.Angle(Quaternion.AngleAxis(90f * progress, Vector3.up) * rest, actor.transform.localRotation), 0.1f);
                    Near(0.5f * new Vector3(1f + progress, 1f + 3f * progress, 1f + progress), actor.transform.localScale);
                }
                Assert.GreaterOrEqual(passes, 3);
            }
            finally
            {
                Time.captureDeltaTime = before;
            }
        }

        [Test]
        public void TintColorsItsOwnRenderersThroughABlockAndRewindClearsIt()
        {
            using var stage = new Stage(1);
            var actor = stage.Actor(Place, typeof(TlTint), typeof(MeshRenderer));
            var child = stage.Actor(Place, typeof(MeshRenderer));
            child.transform.SetParent(actor.transform);
            var own = stage.Actor(Place, typeof(TlTint), typeof(MeshRenderer));
            own.transform.SetParent(actor.transform);
            var marked = new MaterialPropertyBlock();
            marked.SetFloat("_Mark", 3f);
            child.GetComponent<Renderer>().SetPropertyBlock(marked);
            stage.Clip(actor, 0.5, 0.5, new Tl_Pack_Motion_TintClip_TlData { From = new Tl.Pack.Motion.Rgba(1f, 0f, 0f, 1f), To = new Tl.Pack.Motion.Rgba(1f, 0f, 0f, 1f), Ease = Linear });
            stage.At(45);
            var shown = new MaterialPropertyBlock();
            foreach (var renderer in new[] { actor.GetComponent<Renderer>(), child.GetComponent<Renderer>() })
            {
                renderer.GetPropertyBlock(shown);
                Assert.AreEqual(Color.red, shown.GetColor("_BaseColor"));
            }
            Assert.AreEqual(3f, shown.GetFloat("_Mark"));
            Assert.IsFalse(own.GetComponent<Renderer>().HasPropertyBlock());
            stage.At(10);
            Assert.IsFalse(actor.GetComponent<Renderer>().HasPropertyBlock());
            child.GetComponent<Renderer>().GetPropertyBlock(shown);
            Assert.AreEqual(3f, shown.GetFloat("_Mark"));
            Assert.IsFalse(shown.HasColor("_BaseColor"));
        }

        [Test]
        public void WarmTicksAllocateNothing()
        {
            using var stage = new Stage(2);
            var actor = stage.Actor(Place, typeof(TlStep), typeof(TlMove), typeof(TlSpin), typeof(TlScale), typeof(TlTint), typeof(MeshRenderer));
            stage.Clip(actor, 0, 2, StepBy(0f, 0f, 3f));
            stage.Clip(actor, 0, 2, MoveTo(7f));
            stage.Clip(actor, 0, 2, new Tl_Pack_Motion_SpinClip_TlData { ToYaw = 90f, Ease = Linear });
            stage.Clip(actor, 0, 2, new Tl_Pack_Motion_ScaleClip_TlData { From = new float3(1f, 1f, 1f), To = new float3(2f, 2f, 2f), Ease = Linear });
            stage.Clip(actor, 0, 2, new Tl_Pack_Motion_TintClip_TlData { To = new Tl.Pack.Motion.Rgba(1f, 1f, 1f, 1f), Ease = Linear });
            stage.At(10);
            var tick = 10;
            TestDelegate advance = () =>
            {
                tick += 10;
                stage.Player.time = tick / 60.0;
                stage.Player.Evaluate();
            };
            advance();
            Assert.That(advance, Is.Not.AllocatingGCMemory());
            Assert.AreEqual(30, stage.Host.Tick);
        }
    }
}
