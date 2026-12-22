using System.Runtime.InteropServices;

namespace TimeAsMath;

public sealed unsafe class Journal : IDisposable
{
    struct Entry
    {
        public int Tick, Entity, Count;
        public long Previous;
        public Body Body;
    }

    byte* _data;
    long _capacity = 1 << 16;
    long _used;
    long _last = -1;

    public Journal() { _data = (byte*)Native.Zeroed((nuint)_capacity); }

    public long Bytes => _used;

    public void Clear()
    {
        _used = 0;
        _last = -1;
    }

    public void Record(int tick, int entity, Body* body, Play* plays, int count)
    {
        var size = sizeof(Entry) + (long)count * sizeof(Play);
        if (_used + size > _capacity)
        {
            _capacity = Math.Max(_capacity * 2, _used + size);
            var grown = (byte*)Native.Zeroed((nuint)_capacity);
            NativeMemory.Copy(_data, grown, (nuint)_used);
            NativeMemory.AlignedFree(_data);
            _data = grown;
        }
        var entry = (Entry*)(_data + _used);
        *entry = new Entry { Tick = tick, Entity = entity, Count = count, Previous = _last, Body = *body };
        NativeMemory.Copy(plays, entry + 1, (nuint)count * (nuint)sizeof(Play));
        _last = _used;
        _used += size;
    }

    internal void Undo(int tick, byte* records, nint stride, ushort* counts)
    {
        while (_last >= 0)
        {
            var entry = (Entry*)(_data + _last);
            if (entry->Tick < tick) return;
            var body = (Body*)(records + entry->Entity * stride);
            *body = entry->Body;
            counts[entry->Entity] = (ushort)entry->Count;
            NativeMemory.Copy(entry + 1, body + 1, (nuint)entry->Count * (nuint)sizeof(Play));
            _used = _last;
            _last = entry->Previous;
        }
    }

    public void Dispose() => NativeMemory.AlignedFree(_data);
}
