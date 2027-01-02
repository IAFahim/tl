using System.Diagnostics;
using System.Threading;
using Xunit;

namespace Tl.Core.Tests;

public sealed unsafe class WorkersCarryoverTests
{
    const int Chunks = 9;
    const int ExposureMilliseconds = 25;
    const int RendezvousMilliseconds = 5000;
    const int Turns = 16;

    sealed class Receipt : IDisposable
    {
        public readonly int Caller = Environment.CurrentManagedThreadId;
        public readonly int[] Visits;
        public readonly int[] Threads;
        public readonly ManualResetEventSlim CallerEntered = new(false);
        public readonly ManualResetEventSlim OtherEntered = new(false);
        public readonly bool Rendezvous;
        public readonly bool Expose;
        public int Calls, Running, Others, Invalid, TimedOut, Exposed;

        public Receipt(int chunks, bool rendezvous = false, bool expose = false)
        {
            Visits = new int[chunks];
            Threads = new int[chunks];
            Rendezvous = rendezvous;
            Expose = expose;
        }

        public void Dispose()
        {
            CallerEntered.Dispose();
            OtherEntered.Dispose();
        }

        public void AssertComplete()
        {
            Assert.Equal(0, Running);
            Assert.Equal(0, Invalid);
            Assert.Equal(0, TimedOut);
            Assert.Equal(Visits.Length, Calls);
            for (var i = 0; i < Visits.Length; i++)
            {
                Assert.Equal(1, Visits[i]);
                Assert.NotEqual(0, Threads[i]);
            }
        }
    }

    static void Visit(void* state, int first, int end, int chunk)
    {
        var receipt = (Receipt)TlWorkers.Target((IntPtr)state)!;
        Interlocked.Increment(ref receipt.Running);
        try
        {
            var thread = Environment.CurrentManagedThreadId;
            Interlocked.Increment(ref receipt.Calls);
            if ((uint)chunk >= (uint)receipt.Visits.Length)
            {
                Interlocked.Increment(ref receipt.Invalid);
                return;
            }

            if (first != chunk * 3 || end != (chunk + 1) * 3)
                Interlocked.Increment(ref receipt.Invalid);
            Interlocked.Increment(ref receipt.Visits[chunk]);
            Interlocked.Exchange(ref receipt.Threads[chunk], thread);

            if (thread == receipt.Caller)
            {
                receipt.CallerEntered.Set();
                if (receipt.Rendezvous && !receipt.OtherEntered.Wait(RendezvousMilliseconds))
                    Interlocked.Increment(ref receipt.TimedOut);
                if (receipt.Expose && Interlocked.Exchange(ref receipt.Exposed, 1) == 0)
                    receipt.OtherEntered.Wait(ExposureMilliseconds);
            }
            else
            {
                Interlocked.Increment(ref receipt.Others);
                receipt.OtherEntered.Set();
                if (receipt.Rendezvous && !receipt.CallerEntered.Wait(RendezvousMilliseconds))
                    Interlocked.Increment(ref receipt.TimedOut);
            }
        }
        finally
        {
            Interlocked.Decrement(ref receipt.Running);
        }
    }

    static void Invoke(TlWorkers pool, int* ends, Receipt receipt, bool wait)
    {
        var handle = TlWorkers.Pin(receipt);
        try
        {
            if (wait) pool.Sweep(&Visit, (void*)handle, ends, receipt.Visits.Length);
            else pool.Run(&Visit, (void*)handle, ends, receipt.Visits.Length);
        }
        finally
        {
            TlWorkers.Free(handle);
        }
        receipt.AssertComplete();
    }

    [Theory]
    [InlineData(2, 0)]
    [InlineData(2, 2)]
    [InlineData(4, 1)]
    public void WaitingSweepDoesNotInheritPriorRunWakeups(int workers, int priorChunks)
    {
        var ends = stackalloc int[Chunks];
        for (var i = 0; i < Chunks; i++) ends[i] = (i + 1) * 3;
        var turns = priorChunks == 0 ? 1 : Turns;

        for (var turn = 0; turn < turns; turn++)
        {
            using var pool = new TlWorkers(workers);
            var priorThreads = Array.Empty<int>();
            if (priorChunks != 0)
            {
                using var prior = new Receipt(priorChunks, rendezvous: priorChunks == 2);
                Invoke(pool, ends, prior, wait: false);
                priorThreads = prior.Threads;
                if (priorChunks == 2)
                    Assert.Equal(1, prior.Others);
            }

            pool.Worth = long.MaxValue / Chunks;
            using var waiting = new Receipt(Chunks, expose: true);
            var before = Stopwatch.GetTimestamp();
            Invoke(pool, ends, waiting, wait: true);
            var elapsed = Stopwatch.GetTimestamp() - before;
            Assert.True(elapsed >= 0 && elapsed <= Stopwatch.Frequency * 5 &&
                        elapsed < pool.Worth / (Chunks - 1));
            if (waiting.Others != 0)
                Assert.Fail($"Turn {turn}, caller {waiting.Caller}, elapsed ticks {elapsed}, " +
                    $"prior threads [{string.Join(",", priorThreads)}], waiting threads [{string.Join(",", waiting.Threads)}].");
            Assert.All(waiting.Threads, thread => Assert.Equal(waiting.Caller, thread));

            using var reuse = new Receipt(Chunks);
            Invoke(pool, ends, reuse, wait: false);
        }
    }
}
