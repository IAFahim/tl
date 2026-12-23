using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Tl;

public sealed unsafe class RewindBuffer : IDisposable
{
    struct Frame
    {
        internal RewindClock At;
        internal ulong Rest;
    }

    readonly PlaybackTable _players;
    readonly int _ring;
    readonly long _limit;
    readonly Frame* _frames;
    readonly RewindSlots _slots;
    readonly List<RewindColumn> _columns = [];
    readonly HashSet<Type> _left = [];
    readonly PlaybackImage _image = new();
    readonly RewindColumn?[] _params = new RewindColumn?[3];
    RewindLog _rests;
    KindStore? _kinds;
    ulong _epoch;
    int _store;
    readonly bool _handovers;
    bool _disposed;

    public RewindBuffer(PlaybackTable players, int rewindTicks, long maxBytes = 0)
    {
        _players = players ?? throw new ArgumentNullException(nameof(players));
        if (rewindTicks < 1) throw new ArgumentOutOfRangeException(nameof(rewindTicks), "Keep at least one tick.");
        if (maxBytes < 0) throw new ArgumentOutOfRangeException(nameof(maxBytes));
        if (players.Stirred != null) throw new InvalidOperationException("This PlaybackTable already has a rewind buffer.");
        players.Stirred = KindStore.Zeroed<ulong>(players.PlayingWords);
        _handovers = players.KeepHandovers;
        players.KeepHandovers = true;
        _ring = rewindTicks + 2;
        _limit = maxBytes;
        _frames = (Frame*)NativeMemory.AllocZeroed((nuint)_ring, (nuint)sizeof(Frame));
        _slots = new(players, _ring, maxBytes);
        if (maxBytes != 0) _rests.Within(maxBytes);
        RewindTicks = rewindTicks;
        Restart();
    }

    public int RewindTicks { get; }
    public long Now { get; private set; }
    public long Latest { get; private set; }
    public long Oldest { get; private set; }
    public bool Looking { get; private set; }
    public bool Repeating { get; private set; }

    public long NativeBytes
    {
        get
        {
            var bytes = _rests.Bytes + _slots.Bytes + (long)_ring * sizeof(Frame);
            foreach (var column in _columns) bytes += column.Bytes;
            foreach (var column in _params) bytes += column?.Bytes ?? 0;
            return bytes;
        }
    }

    internal IEnumerable<long> LogBytes
    {
        get
        {
            yield return _rests.Bytes;
            yield return _slots.LogBytes;
            foreach (var column in _columns) yield return column.LogBytes;
            foreach (var column in _params) if (column != null) yield return column.LogBytes;
        }
    }

    public IEnumerable<string> Kept
    {
        get
        {
            foreach (var column in _columns) if (column.Type != null) yield return column.Name;
        }
    }

    public RewindBuffer Keep<T>(T[] column) where T : unmanaged
    {
        ArgumentNullException.ThrowIfNull(column);
        Open();
        _columns.Add(RewindColumn.Of(column, _ring).Within(_limit));
        return this;
    }

    public RewindBuffer Keep<T>(T* column, int count) where T : unmanaged
    {
        if (column == null) throw new ArgumentNullException(nameof(column));
        Open();
        _columns.Add(new RewindColumn(typeof(T).Name, typeof(T), (byte*)column, (long)count * sizeof(T), _ring).Within(_limit));
        return this;
    }

    public RewindBuffer Leave<T>() where T : unmanaged
    {
        Open();
        _left.Add(typeof(T));
        for (var i = _columns.Count - 1; i >= 0; i--)
        {
            if (_columns[i].Type != typeof(T)) continue;
            _columns[i].Dispose();
            _columns.RemoveAt(i);
        }
        return this;
    }

    void Open()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (Looking) throw new InvalidOperationException("The world is showing the past. Call Return to come back to the present, or Resume to play on from here.");
    }

    RewindClock Clock => new() { Time = _players.Time, Steps = _players.Steps };

    void Restart()
    {
        _players.Thaw();
        _kinds = _players.Kinds;
        _epoch = _players.LibraryEpoch;
        Oldest = Now = Latest;
        Looking = false;
        for (var i = _columns.Count - 1; i >= 0; i--)
            if (_columns[i].Type == null)
            {
                _columns[i].Dispose();
                _columns.RemoveAt(i);
            }
        for (var i = 0; i < _params.Length; i++)
        {
            _params[i]?.Dispose();
            _params[i] = null;
        }
        _slots.Rebase(Clock);
        foreach (var column in _columns) column.Rebase();
        _rests.Clear();
        Gather(false);
        Rest();
    }

    bool Stale => _epoch != _players.LibraryEpoch || _kinds != _players.Kinds || _kinds is { } kinds && kinds.IsStale;

    void Gather(bool zero)
    {
        if (_kinds is { } kinds)
        {
            if (_store != kinds._columns.Count)
            {
                foreach (var (type, at) in kinds._columns)
                    if (!_left.Contains(type) && !_columns.Exists(column => column.Type == type))
                        _columns.Add(new RewindColumn(type.Name, type, (byte*)at, (long)_players.EntityCapacity * RuntimeHelpers.SizeOf(type.TypeHandle), _ring, zero).Within(_limit));
                _store = kinds._columns.Count;
            }
            if (!_columns.Exists(column => column.Type == null))
                for (var k = 0; k < kinds.KindCount; k++)
                {
                    var table = kinds.Table(k);
                    if (table == null) continue;
                    if (table->Kind == k) _columns.Add(new RewindColumn("enabled", null, (byte*)table->Enabled, table->Words * 8L, _ring).Within(_limit));
                    _columns.Add(new RewindColumn("listed", null, (byte*)kinds.ListedOf(k), table->Words * 8L, _ring).Within(_limit));
                }
        }
        var h = _players.Params.Header;
        if (h == null) return;
        Param(0, (byte*)h->Values, (long)h->Count * h->Stride * 4);
        Param(1, (byte*)h->Layouts, h->Count * 4L);
        Param(2, (byte*)h->Words, (h->Count + 63L >> 6) * 8);
    }

    void Param(int i, byte* live, long length)
    {
        if (_params[i] is { } kept)
        {
            if (kept.Same(live, length)) return;
            if (length == kept.Length)
            {
                kept.Move(live);
                return;
            }
            kept.Dispose();
            _params[i] = null;
        }
        if (length == 0) return;
        if (Latest != Oldest) Shorten(Latest);
        _params[i] = new RewindColumn("params", null, live, length, _ring).Within(_limit);
    }

    public void Record()
    {
        Open();
        _players.Thaw();
        if (Stale)
        {
            Latest++;
            Restart();
            return;
        }
        Gather(true);
        Latest++;
        Now = Latest;
        _slots.Mark(Latest);
        foreach (var column in _columns) column.Mark(Latest);
        foreach (var column in _params) column?.Mark(Latest);
        Compare(true);
        if (Latest - Oldest > RewindTicks) Shorten(Latest - RewindTicks);
        while (_limit != 0 && Oldest < Latest && NativeBytes > _limit) Shorten(Oldest + Math.Max(1, (Latest - Oldest) / 16));
    }

    void Compare(bool keep)
    {
        _slots.Record(Clock, keep, KeyCopies);
        foreach (var column in _columns) column.Record(keep, KeyCopies);
        foreach (var column in _params) column?.Record(keep, KeyCopies);
        Rest();
    }

    internal bool KeyCopies = true;

    void Rest()
    {
        _image.Begin(true);
        _players.Rest(_image);
        _image.End();
        var length = checked((int)_image.Length);
        ref var frame = ref _frames[Latest % _ring];
        frame.At = Clock;
        _image.Begin(false, true);
        var from = _image.Read(length);
        var at = _rests.Room(length + 8);
        frame.Rest = _rests.End;
        *(long*)at = length;
        Buffer.MemoryCopy(from, at + 8, length, length);
        _rests.Take(length + 8);
    }

    void Shorten(long oldest)
    {
        Oldest = oldest;
        _slots.Drop(oldest, Latest);
        foreach (var column in _columns) column.Drop(oldest, Latest);
        foreach (var column in _params) column?.Drop(oldest, Latest);
        _rests.Drop(_frames[oldest % _ring].Rest);
    }

    public bool GoTo(long tick)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (tick < Oldest || tick > Latest) return false;
        if (Stale) return tick == Latest && !Looking;
        if (!Looking)
        {
            _players.Thaw();
            Gather(true);
            Compare(Latest != Oldest);
        }
        Land(tick);
        return true;
    }

    void Land(long tick)
    {
        var at = _frames[tick % _ring].At;
        _players.Move(at.Time, at.Steps);
        _slots.Land(at, tick, Latest);
        foreach (var column in _columns) column.Land(tick, Latest);
        foreach (var column in _params) column?.Land(tick, Latest);
        var rest = _rests.Record(_frames[tick % _ring].Rest);
        _image.Begin(true);
        _image.Io(rest + 8, *(long*)rest);
        _image.End();
        try
        {
            _image.Begin(false, true);
            _players.Rest(_image);
            _image.End();
            _image.Begin(false);
            _players.Rest(_image);
            _image.End();
        }
        finally { _image.ReleaseReservations(); }
        for (var k = 0; _kinds != null && k < _kinds.KindCount; k++)
        {
            var table = _kinds.Table(k);
            if (table == null || table->Kind != k) continue;
            table->Disabled = table->Rows;
            for (var w = 0; w < table->Words; w++) table->Disabled -= KindStore.Pop(table->Enabled[w]);
        }
        var h = _players.Params.Header;
        if (h != null)
        {
            h->Bound = 0;
            for (var w = 0; w < h->Count + 63 >> 6; w++) h->Bound += KindStore.Pop(h->Words[w]);
        }
        if (_players.Viewed) _players.SettleAll();
        Now = tick;
        Looking = tick != Latest;
    }

    public bool Back(long ticks = 1) => GoTo(Now - ticks);

    public bool Forward(long ticks = 1) => Looking && GoTo(Math.Min(Now + ticks, Latest));

    public void Return() => GoTo(Latest);

    public void Resume()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!Looking) return;
        _slots.Resume(Now, Latest);
        foreach (var column in _columns) column.Resume(Now, Latest);
        foreach (var column in _params) column?.Resume(Now, Latest);
        _rests.Cut(_frames[Now % _ring].Rest);
        Latest = Now;
        Looking = false;
        Compare(Latest != Oldest);
    }

    public void Rewind(long tick)
    {
        if (!GoTo(tick)) throw new ArgumentOutOfRangeException(nameof(tick), $"Tick {tick} can't be reached from tick {Latest}: this buffer can go back {Latest - Oldest} ticks now and keeps up to {RewindTicks}. Pass a larger rewindTicks to keep more.");
        Resume();
    }

    public bool Again(long tick, Action step)
    {
        ArgumentNullException.ThrowIfNull(step);
        var latest = Latest;
        if (!GoTo(tick)) return false;
        Resume();
        Repeating = true;
        try
        {
            while (Latest < latest)
            {
                var before = Latest;
                step();
                if (Latest == before) throw new InvalidOperationException("The step must call Record once.");
            }
        }
        finally { Repeating = false; }
        return true;
    }

    public T Read<T>(int entity, long tick) where T : unmanaged
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (tick < Oldest || tick > Latest) throw new ArgumentOutOfRangeException(nameof(tick), $"Tick {tick} is outside {Oldest} to {Latest}.");
        foreach (var column in _columns)
        {
            if (column.Type != typeof(T)) continue;
            if ((uint)entity >= (ulong)(column.Length / sizeof(T))) throw new ArgumentOutOfRangeException(nameof(entity));
            T value;
            column.Read((long)entity * sizeof(T), (byte*)&value, sizeof(T), tick, Latest);
            return value;
        }
        throw new ArgumentException($"The buffer keeps no {typeof(T).Name}. Add it with Keep.");
    }

    public void Dispose()
    {
        if (_disposed) return;
        if (Looking) Return();
        _disposed = true;
        NativeMemory.AlignedFree(_players.Stirred);
        _players.Stirred = null;
        _players.KeepHandovers = _handovers;
        foreach (var column in _columns) column.Dispose();
        foreach (var column in _params) column?.Dispose();
        _slots.Dispose();
        _rests.Dispose();
        _image.Dispose();
        NativeMemory.Free(_frames);
    }
}
