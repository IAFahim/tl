using System.Runtime.InteropServices;
using Tl;

namespace KindFeatures;

readonly struct Request(int entity, RequestOp op, ushort timeline, ushort at = 0, uint key = 0)
{
    public readonly int Entity = entity;
    public readonly ushort Timeline = timeline;
    public readonly ushort At = at;
    public readonly uint Key = key;
    public readonly RequestOp Op = op;
}

sealed class Script
{
    public const int Window = 64;
    const int Wheel = 8192, Held = 30, PauseFor = 16;

    readonly Scenario _scenario;
    readonly Timeline[] _timelines;
    readonly int _rows, _active, _count, _shortest, _runs;
    readonly ushort[]? _first;
    readonly ushort[] _now;
    readonly ushort[]? _firstAt;
    readonly byte[] _run;
    readonly int[] _end;
    readonly List<int>[] _wheel;
    readonly int[]? _keyed, _paused, _sought, _channelled;
    readonly int[][] _starts = new int[4][];
    readonly Request[][] _requests = [[], []];
    readonly int[][] _offsets = [new int[Window + 1], new int[Window + 1]];
    int _length, _progress = -1, _high = -1;
    uint _state = 0x2545F491u;

    public long Planned { get; private set; }
    public int Filled { get; private set; }

    public Script(Scenario scenario, Library library, Shape shape)
    {
        _scenario = scenario;
        _timelines = library.Timelines;
        (_rows, _active, _count, _shortest) = (shape.Rows, shape.Active, shape.Rows * shape.Active, scenario.Library.Shortest);
        _runs = Math.Min(255, _timelines.Length / _active);
        _now = new ushort[_count];
        _run = scenario.Churn > 0 || scenario.Keys > 0 ? new byte[_count] : [];
        if (scenario.Random) (_first, _firstAt) = Shuffle();
        for (var p = 0; p < _count; p++) _now[p] = First(p);
        _end = scenario.Restarts ? new int[_count] : [];
        _wheel = scenario.Restarts ? new List<int>[Wheel] : [];
        for (var i = 0; i < _wheel.Length; i++) _wheel[i] = [];
        for (var p = 0; p < _end.Length; p++) Expect(p, FirstAt(p), 0);
        if (scenario.Keys > 0) _keyed = Buckets(0, p => Keyed(p));
        if (scenario.Pause > 0) _paused = Buckets(1, p => Picked(p, 0x5BD1E995, scenario.Pause));
        if (scenario.Seek > 0) _sought = Buckets(2, p => Picked(p, 0x1B873593, scenario.Seek));
        if (scenario.Library.Channels > 0) _channelled = Buckets(3, p => _timelines[_now[p] - 1].Channel != 0);
    }

    static uint Mix(uint value, uint salt)
    {
        value = (value ^ salt) * 0x9E3779B1u;
        value ^= value >> 15;
        value *= 0x85EBCA77u;
        return value ^ value >> 13;
    }

    public static bool Picked(int at, uint salt, double share) => share > 0 && Mix((uint)at, salt) < share * uint.MaxValue || share >= 1;

    uint Next()
    {
        _state ^= _state << 13;
        _state ^= _state >> 17;
        _state ^= _state << 5;
        return _state;
    }

    bool Keyed(int p) => Picked(p, 0x38495AB5, _scenario.Keys);

    bool Reversed(int p) => Picked(p, 0x6C8E9CF5, _scenario.Reverse);

    ushort Rate(int p) => Picked(p, 0x71C9BFA1, _scenario.Rated) ? _scenario.Rates[Mix((uint)p, 0x52DCE729) % (uint)_scenario.Rates.Length] : (ushort)16;

    uint Key(int p) => Keyed(p) ? (uint)(1 + p % _active + _active * _run[p]) : 0;

    ushort Pick(int p, int run)
    {
        int e = p / _active, k = p % _active;
        return (ushort)(1 + (int)((e * 7L + (k + (long)_active * (run % _runs)) * 13) % _timelines.Length));
    }

    ushort First(int p) => _first != null ? _first[p] : Pick(p, 0);

    ushort FirstAt(int p) => _firstAt != null ? _firstAt[p] : (ushort)((p / _active * 31L + p % _active * 17) % _shortest);

    (ushort[], ushort[]) Shuffle()
    {
        var first = new ushort[_count];
        var at = new ushort[_count];
        var ids = new ushort[_timelines.Length];
        for (var i = 0; i < ids.Length; i++) ids[i] = (ushort)(i + 1);
        for (var p = 0; p < _count; p++)
        {
            var k = p % _active;
            var j = k + (int)(Next() % (uint)(ids.Length - k));
            (ids[k], ids[j]) = (ids[j], ids[k]);
            first[p] = ids[k];
            at[p] = (ushort)(Next() % (uint)_timelines[ids[k] - 1].Duration);
        }
        return (first, at);
    }

    int[] Buckets(int verb, Func<int, bool> picked)
    {
        var starts = _starts[verb] = new int[Window + 1];
        for (var p = 0; p < _count; p++)
            if (picked(p)) starts[1 + (int)(Mix((uint)p, (uint)verb) & 63)]++;
        for (var i = 0; i < Window; i++) starts[i + 1] += starts[i];
        var items = new int[starts[Window]];
        var at = starts.AsSpan(0, Window).ToArray();
        for (var p = 0; p < _count; p++)
            if (picked(p)) items[at[Mix((uint)p, (uint)verb) & 63]++] = p;
        return items;
    }

    ReadOnlySpan<int> Due(int[]? items, int verb, int step)
        => items == null || step < 0 ? default : items.AsSpan(_starts[verb][step & 63].._starts[verb][(step & 63) + 1]);

    public bool Forward(int step) => _scenario.Period == 0 || step % _scenario.Period < _scenario.Period - _scenario.Back;

    void Expect(int p, int at, int now)
    {
        var info = _timelines[_now[p] - 1];
        if (!info.OneShot) { _end[p] = 0; return; }
        _end[p] = now + Steps(p, info.Duration - at - 1);
        _wheel[_end[p] & Wheel - 1].Add(p);
    }

    int Steps(int p, int ticks) => (ticks * 16 + Rate(p) - 1) / Rate(p) + 2 + (_timelines[_now[p] - 1].Holds ? Held : 0);

    public void Open(PlaybackTable players)
    {
        for (var p = 0; p < _count; p++)
        {
            var (e, id, at) = (p / _active, First(p), FirstAt(p));
            if (Reversed(p)) at = (ushort)(_timelines[id - 1].Duration - 1 - at);
            if (Keyed(p)) players.Start(e, id, at, (uint)(1 + p % _active));
            else players.Start(e, id, at);
            if (Rate(p) != 16) players.SetSpeed(e, id, Rate(p));
            if (Reversed(p)) players.Reverse(e, id, true);
        }
    }

    void Add(int window, in Request request)
    {
        ref var requests = ref _requests[window];
        if (_length == requests.Length) Array.Resize(ref requests, Math.Max(1024, _length * 2));
        requests[_length++] = request;
    }

    void Start(int window, int p, ushort at)
    {
        var (e, id) = (p / _active, _now[p]);
        if (_end.Length != 0) Expect(p, at, _high);
        if (Reversed(p)) at = (ushort)(_timelines[id - 1].Duration - 1 - at);
        Add(window, new(e, RequestOp.Start, id, at, Key(p)));
        if (Rate(p) != 16) Add(window, new(e, RequestOp.Speed, id, Rate(p)));
        if (Reversed(p)) Add(window, new(e, RequestOp.Reverse, id, 1));
    }

    void Restart(int window)
    {
        var due = _wheel[_high & Wheel - 1];
        if (due.Count == 0) return;
        CollectionsMarshal.AsSpan(due).Sort();
        var last = -1;
        foreach (var p in CollectionsMarshal.AsSpan(due))
        {
            if (p == last || _end[p] != _high) continue;
            last = p;
            if (_timelines[_now[p] - 1].Holds) Add(window, new(p / _active, RequestOp.Stop, _now[p]));
            Start(window, p, 0);
        }
        due.Clear();
    }

    void Delay(int p, int until)
    {
        if (_end.Length == 0 || _end[p] <= _high) return;
        _end[p] = until;
        _wheel[until & Wheel - 1].Add(p);
    }

    public void Fill(int step)
    {
        if (step % Window != 0) throw new ArgumentOutOfRangeException(nameof(step));
        var window = step / Window & 1;
        var offsets = _offsets[window];
        _length = 0;
        for (var i = 0; i < Window; i++)
        {
            offsets[i] = _length;
            Plan(window, step + i);
        }
        offsets[Window] = _length;
        Planned += _length;
        Filled += Window;
    }

    void Plan(int window, int step)
    {
        if (!Forward(step)) _progress--;
        else if (++_progress > _high)
        {
            _high = _progress;
            if (_end.Length != 0) Restart(window);
        }
        if (step == 0) return;
        foreach (var p in Due(_keyed, 0, step))
        {
            Add(window, new(p / _active, RequestOp.StopInstance, 0, 0, Key(p)));
            _run[p]++;
            _now[p] = Pick(p, _run[p]);
            Start(window, p, (ushort)(Next() % (uint)_shortest));
        }
        foreach (var p in Due(_channelled, 3, step))
        {
            _now[p] = _timelines[_now[p] - 1].Partner;
            Start(window, p, 0);
        }
        foreach (var p in Due(_paused, 1, step - PauseFor)) Add(window, new(p / _active, RequestOp.Resume, _now[p]));
        foreach (var p in Due(_paused, 1, step))
        {
            Add(window, new(p / _active, RequestOp.Pause, _now[p]));
            if (_end.Length != 0) Delay(p, _end[p] + PauseFor);
        }
        foreach (var p in Due(_sought, 2, step))
        {
            var duration = _timelines[_now[p] - 1].Duration;
            var to = (ushort)(Next() % (uint)duration);
            Add(window, new(p / _active, RequestOp.Seek, _now[p], to));
            Delay(p, _high + Steps(p, Reversed(p) ? to : duration - to - 1));
        }
        if (_scenario.Churn > 0) Churn(window);
    }

    void Churn(int window)
    {
        var picks = Math.Max(1, (int)(_scenario.Churn * _count));
        for (var i = 0; i < picks; i++)
        {
            var from = (int)((long)_count * i / picks);
            var to = (int)((long)_count * (i + 1) / picks);
            var p = from + (int)(Next() % (uint)(to - from));
            Add(window, new(p / _active, RequestOp.Stop, _now[p]));
            _run[p]++;
            _now[p] = Pick(p, _run[p]);
            Start(window, p, (ushort)(Next() % (uint)_shortest));
        }
    }

    public ReadOnlySpan<Request> At(int step)
    {
        var window = step / Window & 1;
        var offsets = _offsets[window];
        return _requests[window].AsSpan(offsets[step % Window]..offsets[step % Window + 1]);
    }
}
