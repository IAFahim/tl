using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using Tl;
using static SharedPlaybacks.Memory;
using static SharedPlaybacks.Row;

namespace SharedPlaybacks;

public abstract unsafe class SharedTable : IDisposable
{
    public int Rows { get; protected set; }
    public abstract long Evaluated { get; }
    public abstract long NativeBytes { get; }
    public abstract long TableBytes { get; }
    public abstract bool Start(int entity, int timeline, int at);
    public abstract bool Stop(int entity, int timeline);
    public abstract bool IsPlaying(int entity, int timeline);
    public abstract string Describe(int entity);
    public abstract int ShareRows();
    public abstract void Step(in PureColumns columns, TlWorkers? workers = null);
    public abstract void Dispose();

    public static SharedTable Create(BakedTimeline[] library, int entities, int slotsPerEntity, bool shareRows)
        => FitsShort(library) ? new SharedTable<ushort>(library, entities, slotsPerEntity, shareRows) : new SharedTable<uint>(library, entities, slotsPerEntity, shareRows);
}

public sealed unsafe class SharedTable<T> : SharedTable where T : unmanaged, IBinaryInteger<T>
{
    const int Block = 16;

    struct Late
    {
        public int Entity, Slot, Damage, Stamina;
        public T Id;
    }

    readonly Moments<T> _moments;
    readonly int _entities, _slots, _blocks;
    readonly bool _direct;
    readonly T* _ids;
    readonly float* _totals;
    readonly ulong* _dirty;
    ulong* _now;
    int* _rowOf;
    float* _current;
    int* _sharers;
    int* _freeRows;
    int _freeCount;
    Late* _late;
    int _lateCount, _lateCapacity;
    PureColumns _columns;
    long _evaluated;

    public SharedTable(BakedTimeline[] library, int entities, int slotsPerEntity, bool shareRows)
    {
        _moments = new Moments<T>(library);
        _entities = Rows = entities;
        _slots = slotsPerEntity == 3 ? 4 : slotsPerEntity;
        _direct = _slots <= 4 && !shareRows;
        _blocks = (entities + Block - 1) / Block;
        _ids = Zeroed<T>((long)_blocks * Block * _slots + 64);
        _dirty = Zeroed<ulong>((_blocks * Block + 63) / 64);
        if (_direct) _now = Zeroed<ulong>(_moments.Ids);
        else
        {
            _totals = Zeroed<float>((long)_blocks * Block * Ahead * 3);
            for (var w = 0; w < (entities + 63) / 64; w++) _dirty[w] = ~0ul;
            if ((entities & 63) != 0) _dirty[entities / 64] = (1ul << (entities & 63)) - 1;
        }
        if (!shareRows) return;
        _rowOf = Zeroed<int>((long)_blocks * Block);
        _current = Zeroed<float>((long)_blocks * Block * 3);
        _sharers = Zeroed<int>((long)_blocks * Block);
        _freeRows = Zeroed<int>(entities);
        for (var e = 0; e < entities; e++) _sharers[_rowOf[e] = e] = 1;
    }

    public override long Evaluated => _evaluated;

    public override long TableBytes => _moments.Bytes;

    public override long NativeBytes => (long)_blocks * Block * _slots * sizeof(T) + (_blocks * Block + 63) / 64 * 8
        + (_direct ? _moments.Ids * 8L : (long)_blocks * Block * Ahead * 12)
        + (_rowOf == null ? 0 : (long)_blocks * Block * 24);

    int RowOf(int entity) => _rowOf == null ? entity : _rowOf[entity];

    void Touch(int row)
    {
        if (!_direct) _dirty[row >> 6] |= 1ul << (row & 63);
    }

    int Own(int entity)
    {
        if (_rowOf == null || _sharers[_rowOf[entity]] == 1) return RowOf(entity);
        var from = _rowOf[entity];
        var row = _freeRows[--_freeCount];
        _sharers[from]--;
        _sharers[row] = 1;
        _rowOf[entity] = row;
        Rows++;
        Move(from, row);
        return row;
    }

    void Move(int from, int to)
    {
        var source = _ids + (long)from * _slots;
        var target = _ids + (long)to * _slots;
        for (var s = 0; s < _slots; s++) target[s] = _moments.IsFree(source[s]) ? T.Zero : source[s];
    }

    public override bool Start(int entity, int timeline, int at)
    {
        var tick = _moments.Clamp(timeline, at);
        var row = Own(entity);
        var ids = _ids + (long)row * _slots;
        var limit = Vector512.Create(T.CreateTruncating(_moments.Mortal - 1));
        for (var from = 0; from < _slots; from += Vector512<T>.Count)
            for (var maybe = Found(Vector512.GreaterThanOrEqual(Vector512.Load(ids + from) - Vector512<T>.One, limit), from); maybe != 0; maybe &= maybe - 1)
            {
                var s = from + BitOperations.TrailingZeroCount(maybe);
                if (!_moments.IsFree(ids[s])) continue;
                ids[s] = _moments.At(timeline, tick, _moments.Clock + 1);
                Touch(row);
                var delta = _moments.EntryDelta(timeline, tick);
                if (delta != 0) Later(new Late { Entity = entity, Slot = s, Id = ids[s], Damage = (int)delta, Stamina = (int)(delta >> 32) });
                return true;
            }
        return false;
    }

    ulong Found(Vector512<T> hits, int from)
    {
        var bits = hits.ExtractMostSignificantBits();
        var left = _slots - from;
        return left < Vector512<T>.Count ? bits & ((1ul << left) - 1) : bits;
    }

    ulong Playing(T* ids, int from, int timeline)
    {
        var (first, count) = _moments.RangeOf(timeline);
        var bits = Found(Vector512.LessThan(Vector512.Load(ids + from) - Vector512.Create(T.CreateTruncating(first)), Vector512.Create(T.CreateTruncating(count))), from);
        if (first < _moments.Mortal) return bits;
        for (var held = bits; held != 0; held &= held - 1)
            if (_moments.IsFree(ids[from + BitOperations.TrailingZeroCount(held)])) bits &= ~(held & (0 - held));
        return bits;
    }

    public override bool Stop(int entity, int timeline)
    {
        var row = Own(entity);
        var ids = _ids + (long)row * _slots;
        var found = false;
        for (var from = 0; from < _slots; from += Vector512<T>.Count)
            for (var held = Playing(ids, from, timeline); held != 0; held &= held - 1)
            {
                ids[from + BitOperations.TrailingZeroCount(held)] = _moments.Closing;
                found = true;
            }
        if (found) Touch(row);
        return found;
    }

    public override bool IsPlaying(int entity, int timeline)
    {
        var ids = _ids + (long)RowOf(entity) * _slots;
        for (var from = 0; from < _slots; from += Vector512<T>.Count)
            if (Playing(ids, from, timeline) != 0) return true;
        return false;
    }

    public override string Describe(int entity)
    {
        var ids = _ids + (long)RowOf(entity) * _slots;
        var text = "";
        for (var s = 0; s < _slots; s++) text += _moments.Describe(ids[s]) + " ";
        return text;
    }

    void Later(in Late late)
    {
        if (_lateCount == _lateCapacity)
        {
            var grown = Zeroed<Late>(_lateCapacity = Math.Max(1024, _lateCapacity * 2));
            Unsafe.CopyBlock(grown, _late, (uint)(_lateCount * sizeof(Late)));
            Free(_late);
            _late = grown;
        }
        _late[_lateCount++] = late;
    }

    public override int ShareRows()
    {
        var size = (int)BitOperations.RoundUpToPowerOf2((uint)_entities * 2);
        var buckets = Zeroed<int>(size);
        var bytes = _slots * sizeof(T);
        Rows = 0;
        for (var r = 0; r < _entities; r++)
        {
            if (_sharers[r] != 0) Move(r, r);
            _sharers[r] = 0;
        }
        for (var e = 0; e < _entities; e++)
        {
            var ids = _ids + (long)_rowOf[e] * _slots;
            var hash = 14695981039346656037ul;
            for (var s = 0; s < _slots; s++) hash = (hash ^ Wide(ids[s])) * 1099511628211ul;
            for (var b = (int)(hash >> 20) & (size - 1); ; b = (b + 1) & (size - 1))
            {
                var row = buckets[b] - 1;
                if (row < 0) buckets[b] = (row = _rowOf[e]) + 1;
                else if (!new Span<byte>(ids, bytes).SequenceEqual(new Span<byte>(_ids + (long)row * _slots, bytes))) continue;
                _rowOf[e] = row;
                if (_sharers[row]++ == 0) Rows++;
                break;
            }
        }
        Free(buckets);
        Pack();
        return Rows;
    }

    void Pack()
    {
        var map = Zeroed<int>(_entities);
        var next = 0;
        for (var r = 0; r < _entities; r++)
        {
            if (_sharers[r] == 0) continue;
            Move(r, next);
            _sharers[next] = _sharers[r];
            map[r] = next++;
        }
        for (var e = 0; e < _entities; e++) _rowOf[e] = map[_rowOf[e]];
        _freeCount = 0;
        for (var r = _entities - 1; r >= next; r--)
        {
            _sharers[r] = 0;
            _freeRows[_freeCount++] = r;
        }
        for (var r = 0; r < next; r++) Touch(r);
        Free(map);
    }

    public override void Step(in PureColumns columns, TlWorkers? workers = null)
    {
        _moments.Turn();
        _columns = columns;
        if (_direct) Refresh();
        else Run(&EvaluateLane, workers);
        if (_rowOf != null) Run(&CollectLane, workers);
        Run(&ApplyLane, workers);
        for (var i = 0; i < _lateCount; i++)
        {
            ref var late = ref _late[i];
            if (_ids[(long)RowOf(late.Entity) * _slots + late.Slot] == late.Id) columns.Pulse(late.Entity, late.Damage, late.Stamina);
        }
        if (_lateCapacity > 1024 && _lateCount < _lateCapacity / 8)
        {
            Free(_late);
            _late = null;
            _lateCapacity = 0;
        }
        _lateCount = 0;
    }

    void Run(delegate*<void*, int, int, int, void> body, TlWorkers? workers)
    {
        var words = (_blocks + 3) / 4;
        var chunks = workers == null ? 1 : Math.Min(workers.WorkerCount * 4, words);
        var ends = stackalloc int[chunks];
        for (var c = 0; c < chunks; c++) ends[c] = (int)((long)words * (c + 1) / chunks);
        var self = TlWorkers.Pin(this);
        try
        {
            if (workers == null) body(&self, 0, words, 0);
            else workers.Run(body, &self, ends, chunks);
        }
        finally { TlWorkers.Free(self); }
    }

    static SharedTable<T> Self(void* state) => (SharedTable<T>)TlWorkers.Target(*(IntPtr*)state)!;

    static void EvaluateLane(void* state, int first, int end, int chunk) => Self(state).Evaluate(first, end);

    static void CollectLane(void* state, int first, int end, int chunk) => Self(state).Collect(first * 4, Math.Min(end * 4, Self(state)._blocks));

    static void ApplyLane(void* state, int first, int end, int chunk) => Self(state).Apply(first * 4, Math.Min(end * 4, Self(state)._blocks));

    void Refresh() => _moments.CopyNow(_now);

    float* TotalsOf(int block, int lane) => _totals + ((long)block * Ahead + lane) * Block * 3;

    int LaneOf(int block) => (_moments.Clock + block) & (Ahead - 1);

    void Evaluate(int first, int end)
    {
        var clock = _moments.Clock;
        var evaluated = 0L;
        for (var w = first; w < end; w++)
        {
            for (var b = w * 4; b < Math.Min(w * 4 + 4, _blocks); b++)
            {
                if (LaneOf(b) != 0 || (long)b * Block >= _entities - _freeCount) continue;
                PureKernel.EvaluateBlock(_moments, _ids + (long)b * Block * _slots, _slots, clock, TotalsOf(b, 0));
                _dirty[w] &= ~(0xFFFFul << ((b & 3) * 16));
                evaluated += Block;
            }
            for (var bits = _dirty[w]; bits != 0; bits &= bits - 1)
            {
                var row = (w << 6) + BitOperations.TrailingZeroCount(bits);
                PureKernel.EvaluateRow(_moments, _ids + (long)row * _slots, _slots, clock - LaneOf(row / Block), TotalsOf(row / Block, 0) + row % Block);
                evaluated++;
            }
            _dirty[w] = 0;
        }
        Interlocked.Add(ref _evaluated, evaluated);
    }

    void Apply(int from, int end)
    {
        var lanes = stackalloc float[Block * 3];
        for (var b = from; b < end; b++)
        {
            float* totals;
            if (_rowOf != null) PureKernel.Spread(_current, _blocks * Block, _rowOf + b * Block, totals = lanes);
            else if (_direct) PureKernel.Gather(_moments, _now, _ids + (long)b * Block * _slots, _slots, totals = lanes);
            else totals = TotalsOf(b, LaneOf(b));
            var first = b * Block;
            if (first + Block <= _entities) PureKernel.Apply(in _columns, first, totals);
            else for (var e = first; e < _entities; e++) _columns.Apply(e, totals[e - first], totals[e - first + Block], ((uint*)totals)[e - first + 2 * Block]);
        }
    }

    void Collect(int from, int end)
    {
        var used = _entities - _freeCount;
        var stride = _blocks * Block;
        for (var b = from; b < end && b * Block < used; b++)
        {
            var totals = TotalsOf(b, LaneOf(b));
            for (var part = 0; part < 3; part++) Vector512.Load(totals + part * Block).Store(_current + part * stride + b * Block);
        }
    }

    public override void Dispose()
    {
        _moments.Dispose();
        foreach (var at in new nint[] { (nint)_ids, (nint)_totals, (nint)_dirty, (nint)_now, (nint)_rowOf, (nint)_current, (nint)_sharers, (nint)_freeRows, (nint)_late }) Free((void*)at);
    }
}
