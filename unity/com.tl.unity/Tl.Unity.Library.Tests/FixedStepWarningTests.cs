using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Unity.Entities;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tl.Unity.Library.Tests
{
    public sealed class FixedStepWarningTests
    {
        KindGameBlobs _blobs;
        TlLibrary _library;
        GCHandle _handle;
        World _world;
        FixedStepSimulationSystemGroup _fixedStep;
        TlSimulationGroup _group;

        void Create(uint ticksPerSecond)
        {
            _blobs = new KindGameBlobs(ticksPerSecond);
            _library = new TlLibrary(_blobs.Settings);
            var errors = new List<string>();
            Assert.IsTrue(_library.Add(_blobs.Blobs, errors), string.Join("\n", errors));
            _handle = GCHandle.Alloc(_library);
            _world = new World("Fixed step");
            _fixedStep = _world.CreateSystemManaged<FixedStepSimulationSystemGroup>();
            _group = _world.CreateSystemManaged<TlSimulationGroup>();
            var holder = _world.EntityManager.CreateEntity();
            _world.EntityManager.AddComponentData(holder, new TlLibraryHandle { Value = _handle });
        }

        [TearDown]
        public void TearDown()
        {
            _world.Dispose();
            _handle.Free();
            _library.Dispose();
            _blobs.Dispose();
        }

        void Step(float seconds)
        {
            _fixedStep.Timestep = seconds;
            for (var i = 0; i < 3; i++)
                _group.Update();
        }

        [TestCase(60u)]
        [TestCase(50u)]
        [TestCase(120u)]
        public void AStepThatMatchesTheBakedRateGivesNoWarning(uint ticksPerSecond)
        {
            Create(ticksPerSecond);
            Step(1f / ticksPerSecond);
            LogAssert.NoUnexpectedReceived();
        }

        [TestCase(50u, 60u)]
        [TestCase(120u, 50u)]
        public void ProjectRateMismatchNamesBothClocks(uint ticks, uint steps)
        {
            Create(ticks);
            LogAssert.Expect(LogType.Warning, new Regex(steps + " steps a second.*" + ticks + " ticks a second.*Timestep to 1f / " + ticks));
            Step(1f / steps);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void AnotherStepWarnsOnceEvenWhenItKeepsChanging()
        {
            Create(60);
            Step(1f / 60f);
            LogAssert.NoUnexpectedReceived();
            LogAssert.Expect(LogType.Warning, new Regex("world 'Fixed step' is 0\\.02 s \\(50 steps a second\\).* 60 ticks a second, so they play at 0\\.83x speed"));
            Step(0.02f);
            Step(1f / 120f);
            LogAssert.NoUnexpectedReceived();
        }
    }
}
