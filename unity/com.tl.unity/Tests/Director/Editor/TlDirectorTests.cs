using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace DirectorExample
{
    public class TlDirectorTests
    {
        [Test]
        public void NativeScrubMatchesTheEcsFadeFixtureAtEveryBoundaryAndAfterRewind()
        {
            using var scene = new LiftScene();
            foreach (var tick in new[] { 0, 29, 30, 44, 45, 46, 52, 58, 59, 60, 74, 45, 29, 74 })
            {
                scene.At(tick);
                var expected = tick < 30 ? 0f : tick < 45 ? 10f : tick < 60 ? 10f + 90f * ((tick - 45) / 14f) : 100f;
                Assert.AreEqual(tick, scene.Host.Tick);
                Assert.AreEqual(expected, scene.Root.transform.localPosition.y);
                Assert.AreEqual(tick < 45 ? 0 : tick < 60 ? 3 : 10, scene.Bell.Rings);
            }
        }

        [Test]
        public void RebindingAndDestroyingTheOldTargetLeavesOneReceiver()
        {
            using var scene = new LiftScene();
            scene.At(52);
            var replacement = scene.Root.AddComponent<TlBellCounter>();
            scene.Host.Bind(scene.Lift, replacement);
            Assert.AreEqual(0, scene.Bell.Rings);
            Assert.AreEqual(3, replacement.Rings);
            Object.DestroyImmediate(scene.Bell);
            scene.At(60);
            scene.At(60);
            Assert.AreEqual(10, replacement.Rings);
            Object.DestroyImmediate(replacement);
            scene.At(62);
            Assert.AreEqual(62, scene.Host.Tick);
        }

        [Test]
        public void MissingBindingNamesTheTypeAndHostAndCanBeRepaired()
        {
            using var scene = new LiftScene();
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("TlBinding<Bell>.*Entities"));
            scene.Host.Bind(scene.Lift);
            Assert.That(scene.Host.BindingError, Does.Contain("Bell"));
            scene.Host.Bind(scene.Lift, scene.Bell);
            scene.At(60);
            Assert.IsNull(scene.Host.BindingError);
            Assert.AreEqual(10, scene.Bell.Rings);
        }

        [Test]
        public void WarmDirector()
        {
            using var scene = new LiftScene();
            const int runs = 200;
            var timer = new System.Diagnostics.Stopwatch();
            for (var i = 0; i < 20; i++)
                Run(scene);
            var checksum = 0f;
            var before = GC.GetAllocatedBytesForCurrentThread();
            timer.Start();
            for (var i = 0; i < runs; i++)
                checksum += Run(scene);
            timer.Stop();
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(165f * runs, checksum);
            TestContext.WriteLine($"One director, one track, two clips, two markers, {runs} runs: {timer.Elapsed.TotalMilliseconds} ms, {allocated} managed bytes");
            Assert.AreEqual(0, allocated);
        }

        static float Run(LiftScene scene)
        {
            scene.At(0);
            scene.At(52);
            var middle = scene.Root.transform.localPosition.y;
            scene.At(74);
            return middle + scene.Root.transform.localPosition.y + scene.Bell.Rings;
        }
    }
}
