using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Tl;

internal unsafe struct RewindLog
{
    internal const int AtBits = 32, FirstPage = 4096, LastPage = 1 << 18, Spares = 64;

    struct Page
    {
        internal byte* Data;
        internal int Room, Used;
    }

    Page* _pages;
    Page* _spares;
    int _slots, _spare, _largest;
    long _first, _next;

    internal long Bytes { get; private set; }

    internal void Within(long limit) => _largest = (int)Math.Clamp(limit / 256, FirstPage, LastPage);

    internal readonly ulong End => _next == _first ? (ulong)_first << AtBits : (ulong)(_next - 1) << AtBits | (uint)At(_next - 1)->Used;

    readonly Page* At(long page) => _pages + (page & _slots - 1);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal byte* Room(int bytes)
    {
        if (_next != _first)
        {
            var page = At(_next - 1);
            if (page->Room - page->Used >= bytes) return page->Data + page->Used;
        }
        return Grow(bytes);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal readonly void Take(int bytes) => At(_next - 1)->Used += bytes;

    [MethodImpl(MethodImplOptions.NoInlining)]
    byte* Grow(int bytes)
    {
        if (_next - _first == _slots)
        {
            var slots = Math.Max(16, _slots * 2);
            var pages = (Page*)NativeMemory.AllocZeroed((nuint)slots, (nuint)sizeof(Page));
            for (var p = _first; p < _next; p++) pages[p & slots - 1] = *At(p);
            NativeMemory.Free(_pages);
            _pages = pages;
            _slots = slots;
        }
        if (_spares == null) _spares = (Page*)NativeMemory.AllocZeroed(Spares, (nuint)sizeof(Page));
        var page = default(Page);
        if (_spare != 0 && _spares[_spare - 1].Room >= bytes) page = _spares[--_spare];
        else
        {
            page.Room = Math.Max(bytes, _next == _first ? FirstPage : Math.Min(_largest == 0 ? LastPage : _largest, At(_next - 1)->Room * 2));
            page.Data = (byte*)NativeMemory.AlignedAlloc((nuint)page.Room, 64);
            Bytes += page.Room;
        }
        page.Used = 0;
        *At(_next++) = page;
        return page.Data;
    }

    void Free(Page page)
    {
        if (_largest == 0 && _spare < Spares && page.Room == LastPage) { _spares[_spare++] = page; return; }
        Bytes -= page.Room;
        NativeMemory.AlignedFree(page.Data);
    }

    internal readonly bool Next(ref ulong at, ulong end, out byte* record)
    {
        record = null;
        if (at >= end) return false;
        var page = At((long)(at >> AtBits));
        if ((int)(uint)at == page->Used)
        {
            at = (at >> AtBits) + 1 << AtBits;
            if (at >= end) return false;
            page = At((long)(at >> AtBits));
        }
        record = page->Data + (uint)at;
        return true;
    }

    internal readonly byte* Record(ulong at)
    {
        var page = At((long)(at >> AtBits));
        return page->Data + (uint)at;
    }

    internal void Drop(ulong before)
    {
        for (var page = (long)(before >> AtBits); _first < page && _first < _next - 1; _first++) Free(*At(_first));
    }

    internal void DropCompleteHistory()
    {
        if (_largest == 0) Drop(End);
        else for (; _first < _next; _first++) Free(*At(_first));
    }

    internal void Cut(ulong end)
    {
        if (_next == _first) return;
        var last = (long)(end >> AtBits);
        for (; _next - 1 > last && _next > _first; _next--) Free(*At(_next - 1));
        if (_next != _first && _next - 1 == last) At(last)->Used = (int)(uint)end;
    }

    internal void Clear() => Cut((ulong)_first << AtBits);

    internal void Dispose()
    {
        for (; _first < _next; _first++) NativeMemory.AlignedFree(At(_first)->Data);
        for (var i = 0; i < _spare; i++) NativeMemory.AlignedFree(_spares[i].Data);
        NativeMemory.Free(_pages);
        NativeMemory.Free(_spares);
        this = default;
    }
}
