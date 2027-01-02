using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.ExceptionServices;
using System.Threading;
namespace Tl;
public sealed unsafe class TlWorkers : IDisposable
{
    readonly int _w;
    readonly Thread[]? _threads;
    readonly SemaphoreSlim _gate = new(0);
    readonly SemaphoreSlim _done = new(0);
    delegate*<void*, int, int, int, void> _body;
    void* _state;
    int* _ends;
    int _chunks, _open, _left;
    internal static long Patience = Stopwatch.Frequency / 10000;
    internal long Worth = Patience;
    readonly (long Sweep, long Work)[] _last = new (long, long)[64];
    [ThreadStatic] static int _pinned;
    Exception? _error;
    bool _disposed;
    public TlWorkers(int workers)
    {
        if (workers < 1) throw new ArgumentOutOfRangeException(nameof(workers));
        _w = workers;
        if (workers > 1)
        {
            _threads = new Thread[workers - 1];
            for (var i = 0; i < _threads.Length; i++) { var t = new Thread(WorkerLoop) { IsBackground = true, Name = "TlWorkers-" + i }; _threads[i] = t; t.Start(); }
        }
    }
    public int WorkerCount => _w;
    public static IntPtr Pin(object o)
    {
        _pinned = RuntimeHelpers.GetHashCode(o);
        return GCHandle.ToIntPtr(GCHandle.Alloc(o));
    }
    public static object? Target(IntPtr h) => GCHandle.FromIntPtr(h).Target;
    public static void Free(IntPtr h) => GCHandle.FromIntPtr(h).Free();
    public static void ClampRange(int n, int first, int last, out int firstEntity, out int endEntity)
    {
        var words = (n + 63) >> 6;
        firstEntity = first <= 0 ? 0 : first >= words ? n : first * 64;
        endEntity = last >= words ? n : last <= 0 ? 0 : last * 64;
        if (endEntity < firstEntity) endEntity = firstEntity;
    }
    public static void Split(ulong* bits, int words, int* ends, int chunks)
    {
        if (bits == null) throw new ArgumentNullException(nameof(bits));
        if (ends == null) throw new ArgumentNullException(nameof(ends));
        if (words < 0) throw new ArgumentOutOfRangeException(nameof(words));
        if (chunks <= 0) throw new ArgumentOutOfRangeException(nameof(chunks));
        var total = 0;
        for (var w = 0; w < words; w++) total += KindStore.Pop(bits[w]);
        var target = Math.Max(1, (total + chunks - 1) / chunks);
        var have = 0;
        var chunk = 0;
        for (var w = 0; w < words && chunk < chunks - 1; w++)
        {
            have += KindStore.Pop(bits[w]);
            if (have >= target) { ends[chunk++] = w + 1; have = 0; }
        }
        for (; chunk < chunks - 1; chunk++) ends[chunk] = words;
        ends[chunks - 1] = words;
    }
    public void Run(delegate*<void*, int, int, int, void> body, void* state, int* ends, int chunks) => Run(body, state, ends, chunks, false);
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void Sweep(delegate*<void*, int, int, int, void> body, void* state, int* ends, int chunks) => Run(body, state, ends, chunks, true);
    void Run(delegate*<void*, int, int, int, void> body, void* state, int* ends, int chunks, bool waits)
    {
        if (_disposed) throw new ObjectDisposedException(nameof(TlWorkers));
        if (body == null) throw new ArgumentNullException(nameof(body));
        if (chunks < 0) throw new ArgumentOutOfRangeException(nameof(chunks));
        if (chunks > 0 && ends == null) throw new ArgumentNullException(nameof(ends));
        if (chunks == 0) return;
        _error = null; _body = body; _state = state; _ends = ends; _chunks = chunks;
        Volatile.Write(ref _left, chunks + 1);
        var sweep = (long)body ^ (long)ends[chunks - 1] << 40 ^ chunks ^ (long)_pinned << 32;
        ref var last = ref _last[(ulong)(sweep * -7046029254386353131) >> 58];
        var sweeps = waits && _w > 1;
        waits &= last.Sweep != sweep || last.Work / 4 < Worth;
        if (!waits) { Volatile.Write(ref _open, chunks); Wake(chunks); }
        var ran = 0;
        var from = Stopwatch.GetTimestamp();
        while (waits && ran < chunks)
        {
            Do(ran++);
            var open = chunks - ran;
            if (open == 0 || _w == 1 || (Stopwatch.GetTimestamp() - from) * open < Worth * ran) continue;
            waits = false;
            Volatile.Write(ref _open, open);
            Wake(open);
        }
        while (Claim()) ran++;
        if (sweeps && ran != 0) last = (sweep, (Stopwatch.GetTimestamp() - from) / ran * chunks);
        if (Interlocked.Add(ref _left, -ran - 1) != 0) _done.Wait();
        if (_error != null) ExceptionDispatchInfo.Capture(_error).Throw();
    }
    void Wake(int chunks)
    {
        var count = Math.Min(_w - 1, chunks) - _gate.CurrentCount;
        if (count > 0) _gate.Release(count);
    }
    bool Claim()
    {
        for (var open = Volatile.Read(ref _open); open > 0;)
        {
            var seen = Interlocked.CompareExchange(ref _open, open - 1, open);
            if (seen == open)
            {
                Do(_chunks - open);
                return true;
            }
            open = seen;
        }
        return false;
    }
    void Do(int chunk)
    {
        try { _body(_state, chunk == 0 ? 0 : _ends[chunk - 1], _ends[chunk], chunk); }
        catch (Exception ex) { Interlocked.CompareExchange(ref _error, ex, null); }
    }
    void WorkerLoop()
    {
        while (true)
        {
            try { _gate.Wait(); } catch (ObjectDisposedException) { return; }
            if (_disposed) return;
            while (Claim()) if (Interlocked.Decrement(ref _left) == 0) _done.Release();
        }
    }
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_w > 1 && _threads != null) { try { _gate.Release(_w - 1); } catch (SemaphoreFullException) { } foreach (var t in _threads) t.Join(); }
        _gate.Dispose();
        _done.Dispose();
    }
}
