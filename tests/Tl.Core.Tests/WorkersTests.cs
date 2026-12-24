using System.Diagnostics;
using System.Threading;
using Xunit;

namespace Tl.Core.Tests;

public sealed unsafe class WorkersTests
{
    struct Receipt
    {
        public int* Visits;
        public int Running;
        public int InvalidRange;
    }

    static void Visit(void* state, int first, int end, int chunk)
    {
        var receipt = (Receipt*)state;
        Interlocked.Increment(ref receipt->Running);
        if (first != chunk * 3 || end != (chunk + 1) * 3) Interlocked.Increment(ref receipt->InvalidRange);
        Thread.SpinWait((chunk % 7 + 1) * 32);
        Interlocked.Increment(ref receipt->Visits[chunk]);
        Interlocked.Decrement(ref receipt->Running);
    }

    static void VisitAndFail(void* state, int first, int end, int chunk)
    {
        Visit(state,first,end,chunk);
        if (chunk == 17) throw new InvalidOperationException("worker callback");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(8)]
    [InlineData(11)]
    public void EveryRunCompletesEveryChunkBeforeReturning(int workers)
    {
        const int chunks = 37;
        var ends = stackalloc int[chunks];
        var visits = stackalloc int[chunks];
        for (var i = 0; i < chunks; i++) { ends[i] = (i + 1) * 3; visits[i] = 0; }
        var receipt = new Receipt { Visits = visits };
        using var pool = new TlWorkers(workers);
        for (var round = 1; round <= 128; round++)
        {
            pool.Run(&Visit, &receipt, ends, chunks);
            Assert.Equal(0, Volatile.Read(ref receipt.Running));
            Assert.Equal(0, receipt.InvalidRange);
            for (var i = 0; i < chunks; i++) Assert.Equal(round, Volatile.Read(ref visits[i]));
        }
    }

    [Theory]
    [InlineData(3)]
    [InlineData(11)]
    public void ACallbackFailureCompletesTheRunAndAllowsReuse(int workers)
    {
        const int chunks = 37;
        var ends = stackalloc int[chunks];
        var visits = stackalloc int[chunks];
        for (var i = 0; i < chunks; i++) { ends[i] = (i + 1) * 3; visits[i] = 0; }
        var receipt = new Receipt { Visits = visits };
        using var pool = new TlWorkers(workers);
        var failed = false;
        try { pool.Run(&VisitAndFail,&receipt,ends,chunks); }
        catch (InvalidOperationException error) { Assert.Equal("worker callback",error.Message); failed = true; }
        Assert.True(failed);
        Assert.Equal(0,Volatile.Read(ref receipt.Running));
        for (var i = 0; i < chunks; i++) Assert.Equal(1,Volatile.Read(ref visits[i]));
        pool.Run(&Visit,&receipt,ends,chunks);
        Assert.Equal(0,Volatile.Read(ref receipt.Running));
        for (var i = 0; i < chunks; i++) Assert.Equal(2,Volatile.Read(ref visits[i]));
    }

    struct Swept
    {
        public int* Threads;
        public int Calls, Caller, Others, Cheap, Alone;
        public bool Waits, Fails;
    }

    static void Sweep(void* state, int first, int end, int chunk)
    {
        var swept = (Swept*)state;
        var thread = Environment.CurrentManagedThreadId;
        Interlocked.Increment(ref swept->Calls);
        for (var i = first; i < end; i++) Interlocked.Add(ref swept->Threads[i], thread);
        if (thread != swept->Caller) Interlocked.Increment(ref swept->Others);
        else if (swept->Waits && chunk > swept->Cheap) swept->Alone += SpinWait.SpinUntil(() => Volatile.Read(ref swept->Others) != 0, 10000) ? 0 : 1;
        else if (swept->Cheap != 0 && chunk == swept->Cheap) Thread.Sleep(5);
        if (swept->Fails && chunk == 1) throw new InvalidOperationException("sweep");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    public void ASweepWithLittleWorkStaysOnTheCallingThread(int workers)
    {
        const int chunks = 9;
        var ends = stackalloc int[chunks];
        var threads = stackalloc int[chunks * 3];
        for (var i = 0; i < chunks; i++) ends[i] = (i + 1) * 3;
        using var pool = new TlWorkers(workers) { Worth = long.MaxValue / chunks };
        for (var count = 1; count <= chunks; count++)
        {
            new Span<int>(threads, chunks * 3).Clear();
            var swept = new Swept { Threads = threads, Caller = Environment.CurrentManagedThreadId };
            pool.Sweep(&Sweep, &swept, ends, count);
            Assert.Equal(count, swept.Calls);
            for (var i = 0; i < chunks * 3; i++) Assert.Equal(i < count * 3 ? swept.Caller : 0, threads[i]);
        }
    }

    [Theory]
    [InlineData(2)]
    [InlineData(4)]
    public void ASweepWithALotOfWorkWakesTheOtherThreads(int workers)
    {
        const int chunks = 9;
        var ends = stackalloc int[chunks];
        var threads = stackalloc int[chunks * 3];
        for (var i = 0; i < chunks; i++) ends[i] = (i + 1) * 3;
        using var pool = new TlWorkers(workers) { Worth = 0 };
        for (var round = 0; round < 64; round++)
        {
            new Span<int>(threads, chunks * 3).Clear();
            var swept = new Swept { Threads = threads, Caller = Environment.CurrentManagedThreadId, Waits = true };
            pool.Sweep(&Sweep, &swept, ends, chunks);
            Assert.Equal(chunks, swept.Calls);
            Assert.InRange(swept.Others, 1, chunks);
            for (var i = 0; i < chunks * 3; i++) Assert.NotEqual(0, threads[i]);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public void ASweepThatStartsCheapWakesTheOtherThreadsOnceItCosts(int cheap)
    {
        const int chunks = 9;
        var ends = stackalloc int[chunks];
        var threads = stackalloc int[chunks * 3];
        for (var i = 0; i < chunks; i++) ends[i] = (i + 1) * 3;
        using var pool = new TlWorkers(4) { Worth = Stopwatch.Frequency / 1000 };
        var swept = new Swept { Threads = threads, Caller = Environment.CurrentManagedThreadId, Waits = true, Cheap = cheap };
        pool.Sweep(&Sweep, &swept, ends, chunks);
        Assert.Equal(chunks, swept.Calls);
        Assert.InRange(swept.Others, 1, chunks - 1);
    }

    [Fact]
    public void ASweepThatHadALotOfWorkWakesTheOtherThreadsAtOnceTheNextTime()
    {
        const int chunks = 9;
        var ends = stackalloc int[chunks];
        var threads = stackalloc int[chunks * 3];
        for (var i = 0; i < chunks; i++) ends[i] = (i + 1) * 3;
        using var pool = new TlWorkers(4) { Worth = Stopwatch.Frequency / 1000 };
        var swept = new Swept { Threads = threads, Caller = Environment.CurrentManagedThreadId, Waits = true, Cheap = 1 };
        pool.Sweep(&Sweep, &swept, ends, chunks);
        (swept.Others, swept.Cheap) = (0, -1);
        pool.Sweep(&Sweep, &swept, ends, chunks);
        Assert.Equal(0, swept.Alone);
        Assert.Equal(2 * chunks, swept.Calls);
    }

    static void Crowd(void* state, int first, int end, int chunk)
    {
        var swept = (Swept*)state;
        if (Environment.CurrentManagedThreadId != swept->Caller) Interlocked.Increment(ref swept->Others);
        if (swept->Waits) Thread.Sleep(20);
        else for (var from = Stopwatch.GetTimestamp(); Stopwatch.GetTimestamp() - from < Stopwatch.Frequency / 10000;) { }
    }

    [Fact]
    public void ASmallWorldStaysOnTheCallingThreadWhenItTakesTurnsWithALargeOne()
    {
        const int chunks = 8, turns = 10;
        var ends = stackalloc int[chunks];
        for (var i = 0; i < chunks; i++) ends[i] = i + 1;
        using var pool = new TlWorkers(4) { Worth = Stopwatch.Frequency / 100 };
        object large = new(), small = new();
        int alone = 0, quiet = 0;
        for (var turn = 0; turn < turns; turn++)
        {
            if (Turn(large, true) == 0) alone++;
            if (Turn(small, false) == 0) quiet++;
        }
        Assert.Equal(0, alone);
        Assert.InRange(quiet, turns - 2, turns);

        int Turn(object world, bool busy)
        {
            var swept = new Swept { Caller = Environment.CurrentManagedThreadId, Waits = busy };
            var pinned = TlWorkers.Pin(world);
            pool.Sweep(&Crowd, &swept, ends, chunks);
            TlWorkers.Free(pinned);
            return swept.Others;
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(long.MaxValue / 9)]
    public void ASweepThatFailsThrowsAndCanRunAgain(long worth)
    {
        const int chunks = 9;
        var ends = stackalloc int[chunks];
        var threads = stackalloc int[chunks * 3];
        for (var i = 0; i < chunks; i++) ends[i] = (i + 1) * 3;
        using var pool = new TlWorkers(3) { Worth = worth };
        var swept = new Swept { Threads = threads, Caller = Environment.CurrentManagedThreadId, Fails = true };
        var failed = "";
        try { pool.Sweep(&Sweep, &swept, ends, chunks); }
        catch (InvalidOperationException error) { failed = error.Message; }
        Assert.Equal("sweep", failed);
        for (var i = 0; i < chunks * 3; i++) Assert.NotEqual(0, threads[i]);
        swept.Fails = false;
        swept.Calls = 0;
        pool.Sweep(&Sweep, &swept, ends, chunks);
        Assert.Equal(chunks, swept.Calls);
    }

    const int Cells = 192;

    struct Relay
    {
        public long* From, To;
        public int* Threads;
        public int Round;
    }

    static void Pass(void* state, int first, int end, int chunk)
    {
        var relay = (Relay*)state;
        for (var i = first; i < end; i++) relay->To[i] = relay->From[(i * 7 + relay->Round) % Cells] + 1;
        relay->Threads[chunk] = Environment.CurrentManagedThreadId;
        Thread.SpinWait(20);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(7)]
    public void EveryRunReadsWhatTheOtherThreadsWroteInTheRunBefore(int workers)
    {
        var cells = stackalloc long[Cells * 2];
        var ends = stackalloc int[24];
        var threads = stackalloc int[24];
        new Span<long>(cells, Cells * 2).Clear();
        using var pool = new TlWorkers(workers) { Worth = 0 };
        var relay = new Relay { Threads = threads };
        int wrong = 0, others = 0;
        for (var round = 1; round <= 20000; round++)
        {
            var chunks = 1 + round % 24;
            for (var i = 0; i < chunks; i++) ends[i] = Cells * (i + 1) / chunks;
            relay.Round = round;
            relay.From = cells + (round + 1) % 2 * Cells;
            relay.To = cells + round % 2 * Cells;
            if ((round & 1) == 0) pool.Run(&Pass, &relay, ends, chunks);
            else pool.Sweep(&Pass, &relay, ends, chunks);
            for (var i = 0; i < Cells; i++) if (relay.To[i] != round) wrong++;
            for (var i = 0; i < chunks; i++) if (threads[i] != Environment.CurrentManagedThreadId) others++;
        }
        Assert.Equal(0, wrong);
        Assert.NotEqual(0, others);
    }
}
