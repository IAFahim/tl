using System.ComponentModel;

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

[EditorBrowsable(EditorBrowsableState.Never)]
public unsafe struct MotionHistory
{
    struct Head
    {
        internal ulong Mask;
        internal int Link, Handovers;
    }

    struct Predecessor
    {
        internal ulong Mask, Wraps;
        internal int Link;
        internal ushort Timeline, LastTick;
    }

    SparseRows<Head> _rows;
    Predecessor* _items;
    int _used, _capacity, _free;

    internal ulong PulseMask(int entity, int slot) => _rows.Get(SparseRows.Key(entity, slot)).Mask;

    internal bool HasState(int entity, int slot)
    {
        var head = _rows.Get(SparseRows.Key(entity, slot));
        return head.Link != 0 || head.Mask != 0;
    }

    internal bool HasPredecessor(int entity, int slot) => _rows.Get(SparseRows.Key(entity, slot)).Handovers != 0;

    internal void PulseMask(int entity, int slot, ulong mask)
    {
        var key = SparseRows.Key(entity, slot);
        var head = _rows.Get(key);
        head.Mask = mask;
        Store(key, head);
    }

    internal void Hand(int entity, int slot, in Playback playback)
    {
        ref var head = ref _rows.GetOrAdd(SparseRows.Key(entity, slot));
        Push(ref head, new Predecessor { Timeline = playback.Timeline, LastTick = playback.Tick });
        head.Handovers++;
        head.Mask = 0;
    }

    internal bool Return(int entity, int slot, ref Playback playback)
    {
        var key = SparseRows.Key(entity, slot);
        var head = _rows.Get(key);
        if (head.Link == 0 || _items[head.Link].Timeline == 0) return false;
        var previous = _items[head.Link];
        playback.Timeline = previous.Timeline;
        playback.Tick = previous.LastTick;
        Pop(ref head);
        head.Handovers--;
        Store(key, head);
        return true;
    }

    internal void Wrap(int entity, int slot, bool forward)
    {
        var key = SparseRows.Key(entity, slot);
        var head = _rows.Get(key);
        if (forward)
        {
            if (head.Link == 0 && head.Mask == 0) return;
            if (head.Link != 0 && _items[head.Link].Timeline == 0 && _items[head.Link].Mask == head.Mask)
                _items[head.Link].Wraps++;
            else Push(ref head, new Predecessor { Wraps = 1 });
            head.Mask = 0;
        }
        else
        {
            head.Mask = 0;
            if (head.Link != 0 && _items[head.Link].Timeline == 0)
            {
                ref var previous = ref _items[head.Link];
                if (--previous.Wraps == 0) Pop(ref head);
                else head.Mask = previous.Mask;
            }
        }
        Store(key, head);
    }

    void Store(ulong key, Head head)
    {
        if (head.Link == 0 && head.Mask == 0) _rows.Remove(key);
        else _rows.Set(key, head);
    }

    void Push(ref Head head, Predecessor previous)
    {
        var at = _free;
        if (at != 0) _free = _items[at].Link;
        else { Reserve(_used + 2); at = ++_used; }
        previous.Link = head.Link;
        previous.Mask = head.Mask;
        _items[at] = previous;
        head.Link = at;
    }

    void Pop(ref Head head)
    {
        var at = head.Link;
        head.Link = _items[at].Link;
        head.Mask = _items[at].Mask;
        _items[at].Link = _free;
        _free = at;
    }

    public void Clear(int entity, int slot)
    {
        var key = SparseRows.Key(entity, slot);
        var head = _rows.Get(key);
        while (head.Link != 0) Pop(ref head);
        _rows.Remove(key);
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
        _rows.Image(image);
        var used = image.Of(_used);
        _free = image.Of(_free);
        if (used != 0)
        {
            Reserve(used + 1);
            image.Io(_items + 1, (long)used * sizeof(Predecessor));
        }
        _used = used;
    }

    public void Dispose()
    {
        _rows.Dispose();
        NativeMemory.AlignedFree(_items);
        this = default;
    }
}
