using System.ComponentModel;

namespace Tl;

public sealed unsafe class PlaybackImage : IDisposable
{
    byte* _data;
    long _capacity, _at, _end;
    nint* _allocations;
    int _allocation, _reserved, _room;
    internal bool Saving { get; private set; }
    internal bool Reserving { get; private set; }

    internal bool Installing => !Saving && !Reserving;

    public long Length { get; private set; }

    internal void Begin(bool saving, bool reserving = false)
    {
        if (saving) Length = 0;
        else if (Length == 0) throw new InvalidOperationException("The image holds no saved table.");
        Saving = saving;
        Reserving = reserving;
        _at = 0;
        _allocation = 0;
    }

    internal void* Acquire(nuint bytes)
    {
        if (Reserving)
        {
            KindStore.Reserve(ref _allocations, ref _room, _reserved + 1, _reserved, 4);
            _allocations[_reserved] = (nint)KindStore.Zeroed(bytes);
            _reserved++;
            return null;
        }
        if (_allocation >= _reserved) Mismatch();
        var data = _allocations[_allocation];
        _allocations[_allocation++] = 0;
        return (void*)data;
    }

    internal void ReleaseReservations()
    {
        while (_reserved > 0) NativeMemory.AlignedFree((void*)_allocations[--_reserved]);
    }

    internal byte* Read(long bytes)
    {
        if (bytes < 0 || bytes > _end - _at) Mismatch();
        var data = _data + _at;
        _at += bytes;
        return data;
    }

    internal void Io(void* p, long bytes)
    {
        if (bytes <= 0) return;
        if (!Saving)
        {
            var data = Read(bytes);
            if (!Reserving) Buffer.MemoryCopy(data, p, bytes, bytes);
            return;
        }
        if (_at + bytes > _capacity)
        {
            var capacity = Math.Max(_at + bytes, _capacity * 2);
            var data = (byte*)NativeMemory.AlignedAlloc((nuint)capacity, 64);
            if (_data != null) Buffer.MemoryCopy(_data, data, capacity, _at);
            NativeMemory.AlignedFree(_data);
            _data = data;
            _capacity = capacity;
        }
        Buffer.MemoryCopy(p, _data + _at, bytes, bytes);
        _at += bytes;
    }

    internal T Of<T>(T value) where T : unmanaged
    {
        if (!Saving) return Unsafe.ReadUnaligned<T>(Read(sizeof(T)));
        Io(&value, sizeof(T));
        return value;
    }

    internal void Io<T>(ref T value) where T : unmanaged
    {
        fixed (T* p = &value) Io(p, sizeof(T));
    }

    internal void Same(long value, bool valid = true)
    {
        if (Of(value) != value || !valid) Mismatch();
    }

    internal void Same(ulong* values, int count)
    {
        if (Saving) Io(values, count * 8L);
        else if (!new ReadOnlySpan<ulong>(values, count).SequenceEqual(new ReadOnlySpan<ulong>(Read(count * 8L), count))) Mismatch();
    }

    internal static void Mismatch() => throw new InvalidOperationException("The image version, table shape, or library does not match.");

    internal void End()
    {
        if (Saving) Length = _end = _at;
        else if (Reserving && _at != Length) Mismatch();
    }

    internal void Close()
    {
        if (Saving) _end = _at;
    }

    public void Dispose()
    {
        Release();
        GC.SuppressFinalize(this);
    }

    ~PlaybackImage() => Release();

    void Release()
    {
        ReleaseReservations();
        NativeMemory.AlignedFree(_allocations);
        NativeMemory.AlignedFree(_data);
        _allocations = null;
        _data = null;
        _room = 0;
        _capacity = Length = 0;
    }
}

[EditorBrowsable(EditorBrowsableState.Never)]
[StructLayout(LayoutKind.Explicit, Size = 72)]
public struct MotionHistory
{
    internal const int Depth = 4;
    [FieldOffset(0)] byte _count;
    [FieldOffset(1)] byte _truncated;
    [FieldOffset(2)] internal bool Runs;
    [FieldOffset(4)] public uint Generation;
    [FieldOffset(8)] Record _first;
    [FieldOffset(24)] Record _second;
    [FieldOffset(40)] Record _third;
    [FieldOffset(56)] Record _fourth;

    [StructLayout(LayoutKind.Sequential)]
    struct Record
    {
        internal long Wraps;
        internal ushort Timeline, Tick;
        internal int Since;
    }

    public bool Empty => (_count | _truncated) == 0;
    internal bool AtLimit => _count == 0 && _truncated != 0;
    public ushort Predecessor => _first.Timeline;

    internal void Hand(in Playback slot) => Push(new Record { Timeline = slot.Timeline, Tick = slot.Tick });

    internal unsafe bool Return(ref Playback slot, LibraryTimeline* timelines, int count)
    {
        if (_first.Timeline == 0) return false;
        if (_first.Timeline > count || _first.Tick >= timelines[_first.Timeline - 1].Duration)
        {
            this = default;
            return false;
        }
        slot.Timeline = _first.Timeline;
        slot.Tick = _first.Tick;
        Pop();
        return true;
    }

    internal readonly int Before(ushort timeline, long laps) => _first.Wraps + laps != 0 ? timeline : _first.Timeline;

    internal void Wrap(long laps)
    {
        laps += _first.Wraps;
        if (_first.Wraps != 0 && laps != 0) _first.Wraps = laps;
        else if (laps != 0) Push(new Record { Wraps = laps });
        else if (_first.Wraps != 0) Pop();
    }

    internal bool Run(int since, int duration, int time)
    {
        if (Runs && (since - _first.Since) % duration != 0) this = At(time);
        if (!Runs) (Runs, _first.Since, _second.Since) = (true, since, duration);
        return _first.Wraps > 0 || _first.Wraps == 0 && _count < Depth;
    }

    internal void Shift(int time) => _first.Since += Runs ? time : 0;

    internal readonly MotionHistory At(int time)
    {
        var now = this;
        long duration = Math.Abs(_second.Since), at = _second.Since < 0 ? _first.Since - time : time - _first.Since;
        (now.Runs, now._first.Since, now._second.Since) = (false, 0, 0);
        now.Wrap((at < 0 ? at - duration + 1 : at) / duration);
        return now;
    }

    void Push(Record record)
    {
        _fourth = _third;
        _third = _second;
        _second = _first;
        _first = record;
        if (_count == Depth) _truncated = 1;
        else _count++;
    }

    void Pop()
    {
        _first = _second;
        _second = _third;
        _third = _fourth;
        _fourth = default;
        _count--;
    }

    internal readonly MotionHistory Hashed(uint key) => key == 0 && _count == 1 && _first.Timeline == 0 ? default : this;

    internal readonly void Hash(ref TlStateHash hash)
    {
        hash.Word(_count | (uint)_truncated << 8);
        Hash(ref hash, _first);
        Hash(ref hash, _second);
        Hash(ref hash, _third);
        Hash(ref hash, _fourth);
    }

    static void Hash(ref TlStateHash hash, Record record)
    {
        hash.Word((uint)record.Tick << 16 | record.Timeline);
        hash.Lane((ulong)record.Wraps);
    }
}
