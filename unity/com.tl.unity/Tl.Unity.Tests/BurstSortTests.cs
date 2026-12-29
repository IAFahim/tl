using System;
using NUnit.Framework;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Jobs;

namespace Tl.Unity.Tests
{
    [TestFixture]
    public unsafe class BurstSortTests
    {
        [BurstCompile(CompileSynchronously = true, FloatMode = FloatMode.Strict, FloatPrecision = FloatPrecision.Standard)]
        struct CurveBlobSampleJob : IJob
        {
            public BlobAssetReference<global::TlCurveBlob> Curve;
            [ReadOnly] public NativeArray<float> Progress;
            public NativeArray<float> Samples;
            public NativeArray<int> Proof;

            public void Execute()
            {
                Proof[0] = Probe.RanManaged();
                for (var i = 0; i < Progress.Length; i++)
                    Samples[i] = Curve.Value.Evaluate(Progress[i]);
            }
        }

        [TestCase(float.MaxValue, -float.MaxValue, false)]
        [TestCase(-float.MaxValue, float.MaxValue, true)]
        [TestCase(3e38f, -2e38f, false)]
        [TestCase(-2e38f, 3e38f, true)]
        public void TlCurveBlobExtremeFiniteSamplesAndKnotsUnderBurst(float a, float b, bool reverse)
        {
            var curve = default(TlCurve);
            for (var i = 0; i < TlCurve.Samples; i++)
                curve[i] = (i & 1) == 0 ? a : b;

            var cells = (TlCurve.Samples - 1) * 4;
            var progress = new float[cells + 3];
            progress[0] = -1f;
            for (var i = 0; i < cells; i++)
                progress[i + 1] = i / (float)cells;
            progress[cells + 1] = 1f;
            progress[cells + 2] = 2f;
            if (reverse) Array.Reverse(progress);

            var actual = EvaluateTlCurveBlob(curve, progress);
            var knots = 0;
            var nonfinite = 0;
            var mismatches = 0;
            var firstMismatch = -1;
            for (var i = 0; i < progress.Length; i++)
            {
                var expected = TlCurveBlobReference(curve, progress[i], true, out var knot);
                if (knot) knots++;
                if (!float.IsFinite(actual[i])) nonfinite++;
                if (BitConverter.SingleToInt32Bits(expected) == BitConverter.SingleToInt32Bits(actual[i])) continue;
                if (firstMismatch < 0) firstMismatch = i;
                mismatches++;
            }

            Assert.AreEqual(TlCurve.Samples + 2, knots);
            TestContext.WriteLine($"TL885_BLOB samples={progress.Length} knots={knots} nonfinite={nonfinite} bit_mismatches={mismatches}");
            var detail = firstMismatch < 0
                ? string.Empty
                : $"progress {progress[firstMismatch]:R}, expected {TlCurveBlobReference(curve, progress[firstMismatch], true, out _):R}, actual {actual[firstMismatch]:R}";
            Assert.AreEqual(0, nonfinite, detail);
            Assert.AreEqual(0, mismatches, detail);
        }

        [Test]
        public void TlCurveBlobOrdinarySamplesKeepStockBitsUnderBurst()
        {
            var progress = new float[1025];
            for (var i = 0; i < progress.Length; i++)
                progress[i] = i / 1024f;

            for (var seed = 0; seed < 8; seed++)
            {
                var random = new Random(seed);
                var curve = default(TlCurve);
                for (var i = 0; i < TlCurve.Samples; i++)
                    curve[i] = (float)(random.NextDouble() * 2000 - 1000);

                var actual = EvaluateTlCurveBlob(curve, progress);
                for (var i = 0; i < progress.Length; i++)
                {
                    var expected = TlCurveBlobReference(curve, progress[i], false, out _);
                    Assert.AreEqual(BitConverter.SingleToInt32Bits(expected), BitConverter.SingleToInt32Bits(actual[i]),
                        $"seed {seed}, progress {progress[i]:R}");
                }
            }
            TestContext.WriteLine("TL885_BLOB ordinary_stock_bits=8200");
        }

        static float[] EvaluateTlCurveBlob(TlCurve curve, float[] progress)
        {
            Assert.IsTrue(BurstCompiler.IsEnabled);
            using var blob = global::TlCurveBlob.Create(curve);
            using var input = new NativeArray<float>(progress, Allocator.TempJob);
            using var actual = new NativeArray<float>(progress.Length, Allocator.TempJob);
            using var proof = new NativeArray<int>(1, Allocator.TempJob);
            new CurveBlobSampleJob { Curve = blob, Progress = input, Samples = actual, Proof = proof }.Schedule().Complete();
            Assert.AreEqual(0, proof[0], "CurveBlobSampleJob ran managed code.");
            return actual.ToArray();
        }

        static float TlCurveBlobReference(TlCurve curve, float progress, bool extreme, out bool knot)
        {
            var x = (progress < 0f ? 0f : progress > 1f ? 1f : progress) * (TlCurve.Samples - 1);
            var i = (int)x;
            var j = i < TlCurve.Samples - 1 ? i + 1 : i;
            var a = curve[i];
            var b = curve[j];
            var t = x - i;
            knot = t == 0f;
            if (!extreme)
                return a + (b - a) * t;
            return knot ? a : (float)((double)a + ((double)b - a) * t);
        }

        static class Probe
        {
            [BurstDiscard]
            static void MarkManaged(ref int value) => value = 1;

            public static int RanManaged()
            {
                var managed = 0;
                MarkManaged(ref managed);
                return managed;
            }
        }

        [BurstCompile(CompileSynchronously = true)]
        struct SortQueueJob : IJob
        {
            [NativeDisableUnsafePtrRestriction] public global::Tl.RequestQueue* Queue;
            public NativeArray<int> Managed;

            public void Execute()
            {
                Managed[0] = Probe.RanManaged();
                global::Tl.RequestQueue.SortStable(Queue);
            }
        }

        [BurstCompile(CompileSynchronously = true)]
        struct SortWithScratchJob : IJob
        {
            [NativeDisableUnsafePtrRestriction] public global::Tl.RequestRecord* Items;
            [NativeDisableUnsafePtrRestriction] public global::Tl.RequestRecord* Scratch;
            public int Count;
            public NativeArray<int> Managed;

            public void Execute()
            {
                Managed[0] = Probe.RanManaged();
                global::Tl.RequestQueue.Sort(Items, Count, Scratch);
            }
        }

        [BurstCompile(CompileSynchronously = true)]
        struct DrainJob : IJob
        {
            [NativeDisableUnsafePtrRestriction] public global::Tl.Events<int> Events;
            public int Count;
            public NativeArray<int> Managed;
            public NativeArray<int> Entities;
            public NativeArray<int> Slots;
            public NativeArray<int> Values;

            public void Execute()
            {
                Managed[0] = Probe.RanManaged();
                for (var i = 0; i < Count; i++)
                {
                    Events.Bind((i * 7919) % 53, (i * 31) % 5 - 2);
                    Events.Raise(i);
                }
                var drained = Events.Drain();
                Managed[1] = drained.Length;
                for (var i = 0; i < drained.Length; i++)
                {
                    Entities[i] = drained[i].Entity.Index;
                    Slots[i] = drained[i].Slot;
                    Values[i] = drained[i].Value;
                }
            }
        }

        static void Fill(global::Tl.RequestQueue* queue, int count)
        {
            for (var i = 0; i < count; i++)
                global::Tl.RequestQueue.Add(queue, (i * 7919) % 53, (i * 31) % 5 - 2, (ushort)i, 0, global::Tl.RequestOp.Start);
        }

        static void AssertOrdered(global::Tl.RequestRecord* items, int count)
        {
            for (var i = 1; i < count; i++)
            {
                var a = items[i - 1];
                var b = items[i];
                var ordered = a.Entity < b.Entity || (a.Entity == b.Entity && (a.Slot < b.Slot || (a.Slot == b.Slot && a.Sequence < b.Sequence)));
                Assert.IsTrue(ordered, "records " + (i - 1) + " and " + i + " are out of order");
            }
        }

        [Test]
        public void SortStable_RunsUnderBurstAndOrdersByEntitySlotSequence()
        {
            Assert.IsTrue(BurstCompiler.IsEnabled);
            var queue = global::Tl.RequestQueue.Create();
            var managed = new NativeArray<int>(1, Allocator.TempJob);
            try
            {
                var clock = System.Diagnostics.Stopwatch.StartNew();
                do
                {
                    global::Tl.RequestQueue.Clear(queue);
                    Fill(queue, 500);
                    new SortQueueJob { Queue = queue, Managed = managed }.Run();
                    if (managed[0] != 0) System.Threading.Thread.Sleep(20);
                }
                while (managed[0] != 0 && clock.Elapsed.TotalSeconds < 10);
                Assert.AreEqual(0, managed[0], "SortStable ran as managed code, Burst did not compile the job");
                Assert.AreEqual(500, queue->Count);
                var copy = new global::Tl.RequestRecord[500];
                for (var i = 0; i < copy.Length; i++)
                    copy[i] = queue->Item(i);
                fixed (global::Tl.RequestRecord* ptr = copy)
                    AssertOrdered(ptr, copy.Length);
            }
            finally
            {
                managed.Dispose();
                global::Tl.RequestQueue.Free(queue);
            }
        }

        [Test]
        public void SortWithScratch_RunsUnderBurstAndOrdersByEntitySlotSequence()
        {
            Assert.IsTrue(BurstCompiler.IsEnabled);
            var queue = global::Tl.RequestQueue.Create();
            var managed = new NativeArray<int>(1, Allocator.TempJob);
            var items = new NativeArray<global::Tl.RequestRecord>(500, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
            var scratch = new NativeArray<global::Tl.RequestRecord>(500, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
            try
            {
                var clock = System.Diagnostics.Stopwatch.StartNew();
                do
                {
                    global::Tl.RequestQueue.Clear(queue);
                    Fill(queue, 500);
                    for (var i = 0; i < 500; i++)
                        items[i] = queue->Item(i);
                    new SortWithScratchJob
                    {
                        Items = (global::Tl.RequestRecord*)items.GetUnsafePtr(),
                        Scratch = (global::Tl.RequestRecord*)scratch.GetUnsafePtr(),
                        Count = 500,
                        Managed = managed,
                    }.Run();
                    if (managed[0] != 0) System.Threading.Thread.Sleep(20);
                }
                while (managed[0] != 0 && clock.Elapsed.TotalSeconds < 10);
                Assert.AreEqual(0, managed[0], "Sort ran as managed code, Burst did not compile the job");
                AssertOrdered((global::Tl.RequestRecord*)items.GetUnsafePtr(), 500);
            }
            finally
            {
                items.Dispose();
                scratch.Dispose();
                managed.Dispose();
                global::Tl.RequestQueue.Free(queue);
            }
        }

        [Test]
        public void Drain_RunsUnderBurstAndOrdersByEntitySlotSequence()
        {
            Assert.IsTrue(BurstCompiler.IsEnabled);
            const int count = 500;
            var events = new global::Tl.Events<int>(count);
            var managed = new NativeArray<int>(2, Allocator.TempJob);
            var entities = new NativeArray<int>(count, Allocator.TempJob);
            var slots = new NativeArray<int>(count, Allocator.TempJob);
            var values = new NativeArray<int>(count, Allocator.TempJob);
            try
            {
                var clock = System.Diagnostics.Stopwatch.StartNew();
                do
                {
                    new DrainJob { Events = events, Count = count, Managed = managed, Entities = entities, Slots = slots, Values = values }.Run();
                    if (managed[0] != 0) System.Threading.Thread.Sleep(20);
                }
                while (managed[0] != 0 && clock.Elapsed.TotalSeconds < 10);
                Assert.AreEqual(0, managed[0], "Drain ran as managed code, Burst did not compile the job");
                Assert.AreEqual(count, managed[1]);
                for (var i = 1; i < count; i++)
                {
                    var ordered = entities[i - 1] < entities[i]
                        || (entities[i - 1] == entities[i] && (slots[i - 1] < slots[i] || (slots[i - 1] == slots[i] && values[i - 1] < values[i])));
                    Assert.IsTrue(ordered, "events " + (i - 1) + " and " + i + " are out of order");
                }
            }
            finally
            {
                values.Dispose();
                slots.Dispose();
                entities.Dispose();
                managed.Dispose();
                events.Dispose();
            }
        }
    }
}
