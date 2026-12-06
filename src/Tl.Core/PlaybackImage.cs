namespace Tl;

public sealed unsafe class PlaybackImage : IDisposable
{
    byte* _data;
    long _capacity, _at;
    internal bool Saving;

    public long Length { get; private set; }

    internal void Begin(bool saving)
    {
        if (!saving && Length == 0) throw new InvalidOperationException("The image holds no saved table.");
        Saving = saving;
        _at = 0;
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
        NativeMemory.AlignedFree(_data);
        _data = null;
        _capacity = Length = 0;
        GC.SuppressFinalize(this);
    }

    ~PlaybackImage() => NativeMemory.AlignedFree(_data);
}

internal unsafe struct MotionHistory
{
    struct Predecessor
    {
        public int Link;
        public ushort Timeline, LastTick;
        public ulong Wraps;
    }

    Predecessor* _items;
    int _used, _capacity, _free;

    internal void Push(ref Playback slot)
    {
        var at = _free;
        if (at != 0) _free = _items[at].Link;
        else
        {
            Reserve(_used + 2);
            at = ++_used;
        }
        _items[at] = new Predecessor { Link = slot.Motion, Timeline = slot.Timeline, LastTick = slot.Tick };
        slot.Motion = at;
    }

    internal void Pop(ref Playback slot)
    {
        ref var at = ref _items[slot.Predecessor];
        slot.Timeline = at.Timeline;
        slot.Tick = at.LastTick;
        Release(ref slot);
    }

    internal ref ulong Wraps(int predecessor) => ref _items[predecessor].Wraps;

    internal void Clear(ref Playback slot)
    {
        while (slot.Predecessor != 0) Release(ref slot);
        slot.Motion = 0;
    }

    void Release(ref Playback slot)
    {
        var at = slot.Predecessor;
        slot.Motion = _items[at].Link;
        _items[at].Link = _free;
        _free = at;
    }

    void Reserve(int size)
    {
        if (size <= _capacity) return;
        var capacity = Math.Max(size, Math.Max(16, _capacity * 2));
        _items = KindStore.Resize(_items, _items == null ? 0 : _used + 1, capacity);
        _capacity = capacity;
    }

    internal void Image(PlaybackImage image)
    {
        var used = image.Of(_used);
        _free = image.Of(_free);
        if (used != 0)
        {
            Reserve(used + 1);
            image.Io(_items + 1, (long)used * sizeof(Predecessor));
        }
        _used = used;
    }

    internal void Dispose() => NativeMemory.AlignedFree(_items);
}
