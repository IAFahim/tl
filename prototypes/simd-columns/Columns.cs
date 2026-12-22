using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using Tl;

namespace SimdColumns;

public sealed unsafe class Columns : IDisposable
{
    enum Verb : byte { Start, Stop, Pause, Resume, Seek }

    const int Near = 4;

    readonly record struct Request(int Entity, ushort Timeline, ushort Tick, Verb Verb);

    readonly record struct Fresh(int Row, int Slot, ushort Cell, bool Begins);

    readonly record struct Extra(int Row, int Damage, int Stat);

    struct Chunk
    {
        public byte* Data;
        public ushort* Tags;
        public byte* Free;
        public int Count, Capacity, Bytes, Packed;
        public Totals* Window;
        public float* Sums;
        public ulong Dirty;
        public int From;
    }

    readonly Tables _tables;
    readonly Chunk* _chunks;
    readonly int _count;
    readonly List<Request> _requests = new();
    readonly List<Fresh> _fresh = new();
    readonly List<Extra> _extras = new();
    readonly Dictionary<long, (ushort Timeline, ushort Tick)> _paused = new();
    List<(int Row, int Slot)> _closing = new(), _closed = new();
    bool _user;
    int _step;
    int _turned = int.MinValue;
    bool _forward = true;
    long _bytes;

    public int AheadFrom = 16;
    public readonly int Entities;
    public long Bytes => _bytes;
    public long PlaybackBytes { get; private set; }

    public Columns(Tables tables, int entities, int slots)
    {
        _tables = tables;
        Entities = entities;
        _count = (entities + 63) >> 6;
        _chunks = (Chunk*)Alloc((long)_count * sizeof(Chunk));
        for (var c = 0; c < _count; c++) Resize(_chunks + c, slots, slots * 128);
    }

    void* Alloc(long bytes)
    {
        var size = (nuint)(bytes + 63) & ~(nuint)63;
        var at = NativeMemory.AlignedAlloc(size, 64);
        NativeMemory.Clear(at, size);
        Interlocked.Add(ref _bytes, (long)size);
        return at;
    }

    void Resize(Chunk* c, int capacity, int bytes)
    {
        var header = (capacity * 2 + 64 + 63) & ~63;
        var data = (byte*)Alloc(header + bytes);
        var next = new Chunk { Data = data + header, Tags = (ushort*)(data + 64), Free = data, Count = c->Count, Capacity = capacity, Bytes = bytes, Packed = c->Packed, Window = c->Window, Sums = c->Sums, Dirty = c->Dirty, From = c->From };
        if (c->Free != null)
        {
            Unsafe.CopyBlock(next.Free, c->Free, 64);
            Unsafe.CopyBlock(next.Tags, c->Tags, (uint)(2 * c->Count));
            Unsafe.CopyBlock(next.Data, c->Data, (uint)Math.Min(bytes, Offset(c, c->Count)));
            Release(c);
        }
        *c = next;
        PlaybackBytes += bytes;
    }

    void Release(Chunk* c)
    {
        _bytes -= ((c->Capacity * 2 + 64 + 63) & ~63) + c->Bytes;
        PlaybackBytes -= c->Bytes;
        NativeMemory.AlignedFree(c->Free);
    }

    void Forget(Chunk* c)
    {
        if (c->Window != null) _bytes -= (long)(Tables.Ahead + 8) * sizeof(Totals) + (c->Sums == null ? 0 : Tables.Ahead * 256);
        NativeMemory.AlignedFree(c->Window);
        NativeMemory.AlignedFree(c->Sums);
        c->Window = null;
        c->Sums = null;
    }

    static int Offset(Chunk* c, int slot)
    {
        if (c->Packed == 0) return slot * 128;
        var at = 0;
        for (var k = 0; k < slot; k++) at += c->Tags[k] == 0 ? 128 : 64;
        return at;
    }

    ushort Get(Chunk* c, int slot, int lane)
    {
        var at = c->Data + Offset(c, slot);
        if (c->Tags[slot] == 0) return ((ushort*)at)[lane];
        var phase = at[lane];
        return phase >= Tables.PackedClosing ? (ushort)(Tables.PackedEmpty - phase) : (ushort)(_tables.First[c->Tags[slot] - 1] + phase);
    }

    void Set(Chunk* c, int slot, int lane, ushort cell)
    {
        var tag = c->Tags[slot];
        if (tag != 0 && cell >= Tables.Reserved && _tables.Owner[cell] != tag)
        {
            Unpack(c, slot);
            tag = 0;
        }
        var at = c->Data + Offset(c, slot);
        if (tag == 0) ((ushort*)at)[lane] = cell;
        else at[lane] = Pack(tag, cell);
        if (cell == Tables.Empty && slot < c->Free[lane]) c->Free[lane] = (byte)slot;
    }

    void Change(Chunk* c, int slot, int lane, ushort cell)
    {
        Set(c, slot, lane, cell);
        c->Dirty |= 1ul << lane;
    }

    byte Pack(ushort tag, ushort cell)
        => cell < Tables.Reserved ? (byte)(Tables.PackedEmpty - cell) : (byte)(cell - _tables.First[tag - 1]);

    void Unpack(Chunk* c, int slot)
    {
        var used = Offset(c, c->Count);
        if (used + 64 > c->Bytes) Resize(c, c->Capacity, c->Bytes + c->Bytes / 2 + 128);
        var at = c->Data + Offset(c, slot);
        var cells = stackalloc ushort[64];
        for (var e = 0; e < 64; e++) cells[e] = Get(c, slot, e);
        Buffer.MemoryCopy(at + 64, at + 128, used, used - (at - c->Data) - 64);
        Unsafe.CopyBlock(at, cells, 128);
        c->Tags[slot] = 0;
        c->Packed--;
    }

    int Open(Chunk* c, int lane)
    {
        int slot = c->Free[lane];
        while (slot < c->Count && Get(c, slot, lane) != Tables.Empty) slot++;
        if (slot == c->Count)
        {
            var used = Offset(c, c->Count);
            if (c->Count == c->Capacity || used + 128 > c->Bytes)
            {
                if (c->Count == 255) throw new InvalidOperationException("An entity holds more than 255 playbacks.");
                Resize(c, Math.Max(c->Capacity, c->Count + 1 + c->Count / 2), Math.Max(c->Bytes, used + used / 2 + 128));
            }
            c->Tags[c->Count++] = 0;
        }
        c->Free[lane] = (byte)Math.Min(255, slot + 1);
        return slot;
    }

    public void Start(int entity, ushort timeline, ushort tick = 0) => _requests.Add(new(entity, timeline, tick, Verb.Start));
    public void Stop(int entity, ushort timeline) => _requests.Add(new(entity, timeline, 0, Verb.Stop));
    public void Pause(int entity, ushort timeline) => _requests.Add(new(entity, timeline, 0, Verb.Pause));
    public void Resume(int entity, ushort timeline) => _requests.Add(new(entity, timeline, 0, Verb.Resume));
    public void Seek(int entity, ushort timeline, ushort tick) => _requests.Add(new(entity, timeline, tick, Verb.Seek));

    public (ushort Timeline, ushort Tick, bool Live) Read(int entity, int slot)
    {
        var c = _chunks + (entity >> 6);
        if (slot >= c->Count) return default;
        var cell = Get(c, slot, entity & 63);
        if (cell == Tables.Paused)
        {
            var (id, at) = _paused[(long)entity << 8 | (uint)slot];
            return (id, at, false);
        }
        if (cell < Tables.Reserved) return default;
        var timeline = _tables.Owner[cell];
        return (timeline, (ushort)_tables.TickOf(timeline, cell - _tables.First[timeline - 1]), true);
    }

    ushort CellOf(ushort timeline, int tick) => (ushort)(_tables.First[timeline - 1] + _tables.PhaseOf(timeline, tick));

    void Drain(bool forward)
    {
        foreach (var r in _requests)
        {
            if (r.Timeline == 0) continue;
            var row = r.Entity;
            var c = _chunks + (row >> 6);
            var lane = row & 63;
            var ring = _tables.Ring[r.Timeline - 1];
            var loops = _tables.Loops(r.Timeline);
            var tick = loops ? r.Tick % ring : Math.Min(r.Tick, ring - 2);
            if (r.Verb == Verb.Start)
            {
                var cell = CellOf(r.Timeline, tick);
                var slot = Open(c, lane);
                Change(c, slot, lane, cell);
                _fresh.Add(new(row, slot, cell, true));
                continue;
            }
            for (var k = 0; k < c->Count; k++)
            {
                var cell = Get(c, k, lane);
                var key = (long)row << 8 | (uint)k;
                var held = cell == Tables.Paused;
                if (held ? _paused[key].Timeline != r.Timeline : cell < Tables.Reserved || _tables.Owner[cell] != r.Timeline) continue;
                switch (r.Verb)
                {
                    case Verb.Stop:
                        if (held) _paused.Remove(key);
                        Change(c, k, lane, Tables.Closing);
                        _closing.Add((row, k));
                        break;
                    case Verb.Pause when !held:
                        var last = _tables.TickOf(r.Timeline, cell - _tables.First[r.Timeline - 1]) + (FreshAt(row, k) >= 0 ? 0 : forward ? -1 : 1);
                        _paused[key] = (r.Timeline, (ushort)(last < 0 ? last + ring : last >= ring ? last - ring : last));
                        Change(c, k, lane, Tables.Paused);
                        break;
                    case Verb.Resume when held:
                        _paused.Remove(key, out var at);
                        var fresh = FreshAt(row, k);
                        if (fresh >= 0)
                        {
                            var again = CellOf(r.Timeline, at.Tick);
                            Change(c, k, lane, again);
                            _fresh[fresh] = _fresh[fresh] with { Cell = again };
                            break;
                        }
                        var next = at.Tick + (forward ? 1 : -1);
                        Change(c, k, lane, CellOf(r.Timeline, next < 0 ? next + ring : next >= ring ? next - ring : next));
                        break;
                    case Verb.Seek when held:
                        _paused[key] = (r.Timeline, (ushort)tick);
                        if (FreshAt(row, k) < 0) _fresh.Add(new(row, k, Tables.Paused, false));
                        break;
                    case Verb.Seek:
                        var to = CellOf(r.Timeline, tick);
                        Change(c, k, lane, to);
                        var pending = FreshAt(row, k);
                        if (pending >= 0) _fresh[pending] = _fresh[pending] with { Cell = to };
                        else _fresh.Add(new(row, k, to, false));
                        break;
                }
            }
        }
        Empty(_requests);
        foreach (var f in _fresh)
        {
            var cell = Get(_chunks + (f.Row >> 6), f.Slot, f.Row & 63);
            if (cell != f.Cell && cell != Tables.Paused) continue;
            int word = _tables.Frame[cell];
            var begin = f.Begins ? _tables.BeginOf(f.Cell) : 0;
            var extra = new Extra(f.Row, (begin >> 16) - _tables.Damage.Of(word), (begin & 0xFFFF) - _tables.Stat.Of(word));
            if ((extra.Damage | extra.Stat) != 0) _extras.Add(extra);
        }
        Empty(_fresh);
        if (_extras.Count > 1) _extras.Sort(static (a, b) => a.Row.CompareTo(b.Row));
    }

    static void Empty<T>(List<T> list)
    {
        var burst = list.Capacity > 4096 && list.Count < list.Capacity / 16;
        list.Clear();
        if (burst) list.TrimExcess();
    }

    int FreshAt(int row, int slot) => _fresh.FindIndex(f => f.Row == row && f.Slot == slot);

    public void Step(bool forward, in Bodies bodies, bool user = false, TlWorkers? workers = null)
    {
        _tables.Turn(forward);
        Drain(forward);
        _user = user || !Kernels.Simd;
        _step++;
        if (forward != _forward) _turned = _step;
        _forward = forward;
        Split(workers, _count, &Part, in bodies);
        Empty(_extras);
        foreach (var (row, slot) in _closed) Set(_chunks + (row >> 6), slot, row & 63, Tables.Empty);
        _closed.Clear();
        (_closing, _closed) = (_closed, _closing);
    }

    void Split(TlWorkers? workers, int count, delegate*<void*, int, int, int, void> body, in Bodies bodies)
    {
        var parts = workers == null ? 1 : Math.Min(count, workers.WorkerCount * 4);
        var ends = stackalloc int[parts];
        for (var i = 0; i < parts; i++) ends[i] = (int)((long)count * (i + 1) / parts);
        fixed (Bodies* at = &bodies)
        {
            var state = stackalloc nint[] { TlWorkers.Pin(this), (nint)at };
            try
            {
                if (workers == null) body(state, 0, count, 0);
                else workers.Run(body, state, ends, parts);
            }
            finally { TlWorkers.Free(state[0]); }
        }
    }

    static void Part(void* state, int first, int end, int part)
        => ((Columns)TlWorkers.Target(((nint*)state)[0])!).Run(first, end, in *(Bodies*)((nint*)state)[1]);

    void Apply(Totals* o, float* sum, int block, in Bodies bodies)
    {
        var row = block << 6;
        if (_user || row + 64 > Entities) Kernels.ApplyUser(o, sum, row, Math.Min(64, Entities - row), _tables, in bodies);
        else Kernels.Apply(o, sum, row, _tables, in bodies);
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    void Run(int first, int end, in Bodies bodies)
    {
        var t = _tables;
        var memory = stackalloc byte[sizeof(Totals) + 256 + 64];
        var totals = (Totals*)(((nint)memory + 63) & ~63);
        var sums = (float*)(totals + 1);
        var extra = _extras.Count == 0 ? 0 : LowerBound(first << 6);
        for (var i = first; i < end; i++)
        {
            var c = _chunks + i;
            if (i + Near < end && c[Near].Window != null) Kernels.Fetch(c[Near].Window + (_step - i - Near & 63), sizeof(Totals));
            if (c->Count == 0) continue;
            var o = totals;
            var sum = sums;
            var tick = Ready(c, i);
            if (tick >= 0)
            {
                o = c->Window + tick;
                sum = c->Sums + tick * 64;
            }
            else Direct(c, o, sum);
            for (; extra < _extras.Count && _extras[extra].Row >> 6 == i; extra++)
            {
                var x = _extras[extra];
                o->Damage[x.Row & 63] += (ushort)x.Damage;
                o->Stat[x.Row & 63] += (ushort)x.Stat;
            }
            if (t.Finite) Retire(c, o);
            Apply(o, sum, i, in bodies);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    void Direct(Chunk* c, Totals* o, float* sum)
    {
        var t = _tables;
        Unsafe.InitBlock(o, 0, (uint)sizeof(Totals));
        if (t.Floats) new Span<float>(sum, 64).Fill(-0f);
        var p = c->Data;
        for (int k = 0, n; k < c->Count; k += n)
        {
            var mixed = c->Tags[k] == 0;
            for (n = 1; k + n < c->Count && c->Tags[k + n] == 0 == mixed; n++) { }
            if (mixed)
            {
                Kernels.Mixed((ushort*)p, n, t, o);
                if (t.Floats) Kernels.MixedLift((ushort*)p, n, t.Lifts, sum);
            }
            else
            {
                Kernels.Packed(p, c->Tags + k, n, t, o);
                if (t.Floats) Kernels.PackedLift(p, c->Tags + k, n, t, sum);
            }
            p += n * (mixed ? 128 : 64);
        }
    }

    int Ready(Chunk* c, int index)
    {
        var dirty = c->Dirty;
        c->Dirty = 0;
        if (c->Count < AheadFrom || c->Packed != 0) return -1;
        var tick = _step - index & 63;
        var valid = c->Window != null && c->From == _step - tick && c->From >= _turned;
        if (!valid && tick != 0 && ulong.PopCount(dirty) < 16) return -1;
        if (!valid || tick == 0) dirty = ~0ul;
        if (dirty == 0) return tick;
        if (c->Window == null)
        {
            c->Window = (Totals*)Alloc((long)(Tables.Ahead + 8) * sizeof(Totals));
            if (_tables.Floats) c->Sums = (float*)Alloc((long)Tables.Ahead * 256);
        }
        c->From = _step - tick;
        Fill(c, tick, dirty);
        return tick;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    void Fill(Chunk* c, int tick, ulong lanes)
    {
        var count = Tables.Ahead - tick;
        var cells = (ushort*)c->Data;
        var rows = stackalloc ushort[64 * 256];
        var sums = stackalloc float[_tables.Floats ? 64 * 64 : 0];
        if (!_tables.Floats) sums = null;
        for (var m = lanes; m != 0; m &= m - 1)
        {
            var e = (int)ulong.TrailingZeroCount(m);
            Kernels.Look(cells + e, c->Count, _tables, rows + e * 256, sums == null ? null : sums + e * 64);
        }
        if (lanes == ~0ul)
        {
            Kernels.Transpose(rows, sums, c->Window + tick, c->Sums + tick * 64, count);
            return;
        }
        for (; lanes != 0; lanes &= lanes - 1)
        {
            var e = (int)ulong.TrailingZeroCount(lanes);
            for (var j = 0; j < count; j++)
            {
                var o = (ushort*)(c->Window + tick + j) + e;
                var row = rows + e * 256 + j;
                o[0] = row[0];
                o[64] = row[64];
                o[128] = row[128];
                o[192] = row[192];
                if (sums != null) c->Sums[(tick + j) * 64 + e] = sums[e * 64 + j];
            }
        }
    }

    int LowerBound(int row)
    {
        int low = 0, high = _extras.Count;
        while (low < high)
        {
            var mid = (low + high) >> 1;
            if (_extras[mid].Row < row) low = mid + 1;
            else high = mid;
        }
        return low;
    }

    void Retire(Chunk* c, Totals* o)
    {
        var end = (ushort)(Tables.End >> _tables.Key);
        var any = Vector256<ushort>.Zero;
        for (var e = 0; e < 64; e += 16) any |= Vector256.Load(o->Key + e);
        if (Vector256.EqualsAll(any & Vector256.Create(end), default)) return;
        for (var e = 0; e < 64; e++)
        {
            if ((o->Key[e] & end) == 0) continue;
            var key = 0;
            for (var k = 0; k < c->Count; k++)
            {
                int word = _tables.Frame[Get(c, k, e)];
                if ((word & Tables.End) != 0) Set(c, k, e, Tables.Empty);
                else key = Math.Max(key, word >> _tables.Key);
            }
            o->Key[e] = (ushort)key;
        }
    }

    public int Pack()
    {
        var packed = 0;
        var tags = stackalloc ushort[256];
        for (var i = 0; i < _count; i++)
        {
            var c = _chunks + i;
            if (c->Count >= AheadFrom) continue;
            var any = false;
            var bytes = 0;
            for (var k = 0; k < c->Count; k++)
            {
                tags[k] = TagOf(c, k);
                any |= tags[k] != c->Tags[k];
                bytes += tags[k] == 0 ? 128 : 64;
                if (tags[k] == 0) continue;
                packed++;
                _tables.Uses[tags[k] - 1] = 1;
            }
            if (!any && bytes == c->Bytes) continue;
            var next = default(Chunk);
            Resize(&next, Math.Max(1, c->Count), Math.Max(64, bytes));
            next.Count = c->Count;
            Unsafe.CopyBlock(next.Free, c->Free, 64);
            Unsafe.CopyBlock(next.Tags, tags, (uint)(2 * c->Count));
            var to = next.Data;
            for (var k = 0; k < c->Count; k++)
            {
                for (var e = 0; e < 64; e++)
                {
                    var cell = Get(c, k, e);
                    if (tags[k] == 0) ((ushort*)to)[e] = cell;
                    else to[e] = Pack(tags[k], cell);
                }
                to += tags[k] == 0 ? 128 : 64;
            }
            for (var k = 0; k < next.Count; k++) if (tags[k] != 0) next.Packed++;
            Forget(c);
            Release(c);
            *c = next;
        }
        return packed;
    }

    ushort TagOf(Chunk* c, int slot)
    {
        ushort tag = 0;
        for (var e = 0; e < 64; e++)
        {
            var cell = Get(c, slot, e);
            if (cell < Tables.Reserved) continue;
            var owner = _tables.Owner[cell];
            if (tag != 0 && owner != tag || _tables.Ring[owner - 1] > Tables.PackedRing) return 0;
            tag = owner;
        }
        return tag;
    }

    public void Dispose()
    {
        for (var c = 0; c < _count; c++)
        {
            Forget(_chunks + c);
            NativeMemory.AlignedFree(_chunks[c].Free);
        }
        NativeMemory.AlignedFree(_chunks);
    }
}
