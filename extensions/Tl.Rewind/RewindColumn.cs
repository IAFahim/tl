using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace Tl;

internal sealed unsafe class RewindColumn : IDisposable
{
    internal const int Block = 256, Head = 12, Whole = 48, KeyAfter = 4;

    readonly int _ring;
    readonly ulong* _marks;
    GCHandle _pin;
    byte* _live;
    byte* _shadow;
    byte* _shown;
    ulong* _done;
    RewindLog _log;
    long _since;
    bool _stepped;

    internal readonly string Name;
    internal readonly Type? Type;
    internal readonly long Length;
    readonly int _blocks;
    readonly int _tail;

    internal RewindColumn(string name, Type? type, byte* live, long length, int ring, bool zero = false)
    {
        Name = name;
        Type = type;
        Length = length;
        _live = live;
        _ring = ring;
        _marks = (ulong*)NativeMemory.AllocZeroed((nuint)ring, 8);
        _blocks = checked((int)((length + Block - 1) / Block));
        _tail = (int)(length % Block);
        _shadow = (byte*)KindStore.Zeroed((nuint)_blocks * Block);
        _done = KindStore.Zeroed<ulong>(_blocks);
        if (!zero) Buffer.MemoryCopy(live, _shadow, length, length);
    }

    internal static RewindColumn Of<T>(T[] column, int ring) where T : unmanaged
    {
        var pin = GCHandle.Alloc(column, GCHandleType.Pinned);
        return new(typeof(T).Name, typeof(T), (byte*)pin.AddrOfPinnedObject(), (long)column.Length * sizeof(T), ring) { _pin = pin };
    }

    internal bool Looking { get; private set; }

    internal bool Own { get; init; }

    internal RewindColumn Within(long limit)
    {
        if (limit != 0) _log.Within(limit);
        return this;
    }

    internal long LogBytes => _log.Bytes;

    internal long Bytes => _log.Bytes + (long)_blocks * (Block + 8 + (_shown == null ? 0 : Block)) + _ring * 8L;

    internal long Missing => _shown == null ? (long)_blocks * Block : 0;

    internal void Spare()
    {
        NativeMemory.AlignedFree(_shown);
        _shown = null;
        _stepped = false;
    }

    internal byte* Present => _shadow;

    internal void Move(byte* live) => _live = live;

    internal bool Same(byte* live, long length) => live == _live && length == Length;

    internal bool Same<T>(T[] column) where T : unmanaged => Type == typeof(T) && _pin.IsAllocated && ReferenceEquals(_pin.Target, column);

    internal bool Same<T>(T* column, long length) where T : unmanaged => Type == typeof(T) && !_pin.IsAllocated && !Own && Same((byte*)column, length);

    internal void Rebase()
    {
        _log.Clear();
        Buffer.MemoryCopy(_live, _shadow, Length, Length);
        Looking = false;
        _since = 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static ulong Differs(byte* a, byte* b)
    {
        var mask = 0ul;
        if (Vector512.IsHardwareAccelerated)
            for (var i = 0; i < 4; i++)
                mask |= (ulong)(~Vector512.Equals(Vector512.Load((uint*)a + i * 16), Vector512.Load((uint*)b + i * 16)).ExtractMostSignificantBits() & 0xFFFF) << i * 16;
        else if (Vector256.IsHardwareAccelerated)
            for (var i = 0; i < 8; i++)
                mask |= (ulong)(~Vector256.Equals(Vector256.Load((uint*)a + i * 8), Vector256.Load((uint*)b + i * 8)).ExtractMostSignificantBits() & 0xFF) << i * 8;
        else
            for (var i = 0; i < 64; i++)
                if (((uint*)a)[i] != ((uint*)b)[i]) mask |= 1ul << i;
        return mask;
    }

    internal void Mark(long frame) => _marks[frame % _ring] = _log.End;

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    internal void Record(bool keep, bool keys)
    {
        var whole = keep && keys && _since > KeyAfter * (long)_blocks * Block;
        if (whole) _since = 0;
        var room = stackalloc byte[Block];
        long added = 0;
        for (var b = 0; b < _blocks; b++)
        {
            var from = _live + (long)b * Block;
            var to = _shadow + (long)b * Block;
            if (_tail != 0 && b == _blocks - 1)
            {
                new Span<byte>(room, Block).Clear();
                Buffer.MemoryCopy(from, room, Block, _tail);
                from = room;
            }
            var mask = Differs(from, to);
            if (mask == 0 && !whole) continue;
            if (keep)
            {
                var count = BitOperations.PopCount(mask);
                var all = whole || count > Whole;
                var record = _log.Room(Head + Block);
                *(int*)record = b;
                *(ulong*)(record + 4) = all ? ~0ul : mask;
                var at = (uint*)(record + Head);
                if (all)
                {
                    Unsafe.CopyBlockUnaligned(at, to, Block);
                    at += 64;
                }
                else for (; mask != 0; mask &= mask - 1) *at++ = ((uint*)to)[BitOperations.TrailingZeroCount(mask)];
                var size = (int)((byte*)at - record);
                _log.Take(size);
                added += size;
            }
            Unsafe.CopyBlockUnaligned(to, from, Block);
        }
        if (!whole) _since += added;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    void Show(byte* from)
    {
        for (var b = 0; b < _blocks; b++)
        {
            var at = (long)b * Block;
            if (_tail != 0 && b == _blocks - 1) Buffer.MemoryCopy(from + at, _live + at, _tail, _tail);
            else if (Differs(from + at, _live + at) != 0) Unsafe.CopyBlockUnaligned(_live + at, from + at, Block);
        }
    }

    internal void Land(long frame, long now, long latest, bool room)
    {
        var looked = Looking;
        var step = _stepped && frame < now && now < latest;
        Looking = frame != latest;
        _stepped = false;
        var from = _marks[(frame + 1) % _ring];
        if (!Looking || !looked || !room)
        {
            if (looked) Show(_shadow);
            if (Looking) Walk(_live, from, _log.End, true);
            return;
        }
        if (_shown == null) _shown = (byte*)KindStore.Zeroed((nuint)_blocks * Block);
        if (!step) Buffer.MemoryCopy(_shadow, _shown, (long)_blocks * Block, (long)_blocks * Block);
        Walk(_shown, from, step ? _marks[(now + 1) % _ring] : _log.End, false);
        Show(_shown);
        _stepped = true;
    }

    internal void Resume(long frame, long latest)
    {
        if (frame == latest) return;
        var from = _marks[(frame + 1) % _ring];
        Walk(_shadow, from, _log.End, false);
        _log.Cut(from);
        Looking = false;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    void Walk(byte* target, ulong at, ulong end, bool partial)
    {
        new Span<ulong>(_done, _blocks).Clear();
        var left = _blocks;
        while (left != 0 && _log.Next(ref at, end, out var record))
        {
            var b = *(int*)record;
            var mask = *(ulong*)(record + 4);
            var values = (uint*)(record + Head);
            var count = BitOperations.PopCount(mask);
            at += (uint)(Head + count * 4);
            var done = _done[b];
            var take = mask & ~done;
            if (take == 0) continue;
            _done[b] = done | mask;
            if (_done[b] == ~0ul) left--;
            var to = (uint*)(target + (long)b * Block);
            if (partial && _tail != 0 && b == _blocks - 1) Tail((byte*)to, values, mask, take);
            else if (take == ~0ul) Unsafe.CopyBlockUnaligned(to, values, Block);
            else Put(to, values, mask, take);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static void Put(uint* to, uint* values, ulong mask, ulong take)
    {
        if (take == mask)
            for (; mask != 0; mask &= mask - 1) to[BitOperations.TrailingZeroCount(mask)] = *values++;
        else
            for (; take != 0; take &= take - 1)
            {
                var i = BitOperations.TrailingZeroCount(take);
                to[i] = values[BitOperations.PopCount(mask & (1ul << i) - 1)];
            }
    }

    void Tail(byte* to, uint* values, ulong mask, ulong take)
    {
        var room = stackalloc byte[Block];
        Buffer.MemoryCopy(to, room, Block, _tail);
        Put((uint*)room, values, mask, take);
        Buffer.MemoryCopy(room, to, _tail, _tail);
    }

    internal void Read(long at, byte* into, int bytes, long frame, long latest)
    {
        Buffer.MemoryCopy(_shadow + at, into, bytes, bytes);
        if (frame >= latest) return;
        var first = (int)(at / Block);
        var last = (int)((at + bytes - 1) / Block);
        var found = stackalloc ulong[last - first + 1];
        new Span<ulong>(found, last - first + 1).Clear();
        var cursor = _marks[(frame + 1) % _ring];
        var end = _log.End;
        while (_log.Next(ref cursor, end, out var record))
        {
            var b = *(int*)record;
            var mask = *(ulong*)(record + 4);
            cursor += (uint)(Head + BitOperations.PopCount(mask) * 4);
            if (b < first || b > last) continue;
            var take = mask & ~found[b - first];
            found[b - first] |= mask;
            for (; take != 0; take &= take - 1)
            {
                var i = BitOperations.TrailingZeroCount(take);
                var word = (long)b * Block + i * 4 - at;
                var value = (byte*)((uint*)(record + Head) + BitOperations.PopCount(mask & (1ul << i) - 1));
                for (var n = 0; n < 4; n++) if (word + n >= 0 && word + n < bytes) into[word + n] = value[n];
            }
        }
    }

    internal void Drop(long oldest, long latest)
    {
        if (oldest == latest) _log.DropCompleteHistory();
        else _log.Drop(_marks[(oldest + 1) % _ring]);
    }

    public void Dispose()
    {
        if (_pin.IsAllocated) _pin.Free();
        _log.Dispose();
        NativeMemory.Free(_marks);
        KindStore.Free4(_shadow, _shown, _done);
        _shadow = _shown = null;
        _done = null;
    }
}
