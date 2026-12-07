using System.ComponentModel;

namespace Tl;

public sealed unsafe class PlaybackImage : IDisposable
{
    byte* _data;
    long _capacity, _at;
    KindPulseValues* _pulseValues;
    int _pulseValueCount;
    ulong _pulseTables;
    internal bool Saving;
    internal uint HistoryGeneration;

    public long Length { get; private set; }

    internal void Begin(bool saving)
    {
        if (!saving && Length == 0) throw new InvalidOperationException("The image holds no saved table.");
        if (saving) FreePulseTables();
        Saving = saving;
        _at = 0;
    }

    internal ulong PulseTables(KindPulseValues* values, int count, ulong available, ulong tick)
    {
        if (Saving)
        {
            var needed = available | tick;
            if (needed != 0)
            {
                _pulseValues = KindStore.Zeroed<KindPulseValues>(count);
                _pulseValueCount = count;
            }
            for (var bits = needed; bits != 0; bits &= bits - 1)
            {
                var kind = KindStore.Tz(bits);
                _pulseValues[kind] = values[kind].Clone();
            }
            return _pulseTables = available;
        }

        var restored = _pulseTables | tick;
        for (var extra = available & ~restored; extra != 0; extra &= extra - 1)
            values[KindStore.Tz(extra)].Free();
        for (var bits = restored; bits != 0; bits &= bits - 1)
        {
            var kind = KindStore.Tz(bits);
            if (values[kind].Data == null) values[kind] = _pulseValues[kind].Clone();
        }
        return _pulseTables;
    }

    void FreePulseTables()
    {
        for (var k = 0; k < _pulseValueCount; k++) _pulseValues[k].Free();
        NativeMemory.AlignedFree(_pulseValues);
        _pulseValues = null;
        _pulseValueCount = 0;
        _pulseTables = 0;
    }

    internal void Io(void* p, long bytes)
    {
        if (bytes <= 0) return;
        if (Saving && _at + bytes > _capacity)
        {
            var capacity = Math.Max(_at + bytes, _capacity * 2);
            var data = (byte*)NativeMemory.AlignedAlloc((nuint)capacity, 64);
            if (_data != null) Buffer.MemoryCopy(_data, data, capacity, _at);
            NativeMemory.AlignedFree(_data);
            _data = data;
            _capacity = capacity;
        }
        if (Saving) Buffer.MemoryCopy(p, _data + _at, bytes, bytes);
        else Buffer.MemoryCopy(_data + _at, p, bytes, bytes);
        _at += bytes;
    }

    internal T Of<T>(T value) where T : unmanaged
    {
        Io(&value, sizeof(T));
        return value;
    }

    internal void Same(long value, bool valid = true)
    {
        if (Of(value) != value || !valid) Mismatch();
    }

    internal void Same(ulong* values, int count)
    {
        if (Saving) Io(values, count * 8L);
        else
        {
            var bytes = count * 8L;
            if (bytes > Length - _at || !new ReadOnlySpan<ulong>(values, count).SequenceEqual(new ReadOnlySpan<ulong>(_data + _at, count))) Mismatch();
            _at += bytes;
        }
    }

    static void Mismatch() => throw new InvalidOperationException("The image was saved from a table of another shape or library.");

    internal void End()
    {
        if (Saving) Length = _at;
    }

    public void Dispose()
    {
        FreePulseTables();
        NativeMemory.AlignedFree(_data);
        _data = null;
        _capacity = Length = 0;
        GC.SuppressFinalize(this);
    }

    ~PlaybackImage()
    {
        FreePulseTables();
        NativeMemory.AlignedFree(_data);
    }
}

[EditorBrowsable(EditorBrowsableState.Never)]
[StructLayout(LayoutKind.Explicit, Size = 72)]
public struct MotionHistory
{
    internal const int Depth = 4;
    [FieldOffset(0)] byte _count;
    [FieldOffset(1)] byte _truncated;
    [FieldOffset(4)] public uint Generation;
    [FieldOffset(8)] Record _first;
    [FieldOffset(24)] Record _second;
    [FieldOffset(40)] Record _third;
    [FieldOffset(56)] Record _fourth;

    [StructLayout(LayoutKind.Sequential)]
    struct Record
    {
        internal ulong Wraps;
        internal ushort Timeline, Tick;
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

    internal void Wrap(bool forward)
    {
        if (!forward)
        {
            if (_first.Wraps != 0 && --_first.Wraps == 0) Pop();
        }
        else if (_first.Wraps == 0) Push(new Record { Wraps = 1 });
        else if (_first.Wraps < ulong.MaxValue) _first.Wraps++;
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
        hash.Lane(record.Wraps);
    }
}
