using System.ComponentModel;

using static Tl.KindEntryFlags;
using static Tl.KindStore;

namespace Tl;

[Flags]
public enum KindEntryFlags : byte
{
    Span = 1,
    Pulse = 2,
    Synthetic = 4,
    Interrupted = 8,
    Ready = 16,
    Deferred = 32,
    HasProvenance = 64,
}

[StructLayout(LayoutKind.Sequential, Size = 8)]
public struct KindEntry
{
    public ushort Timeline, Step;
    public byte Slot, Feeder;
    public KindEntryFlags Flags;
    public byte Owner;
    internal const int Bytes = 8, GroupBytes = 12;
}

[EditorBrowsable(EditorBrowsableState.Never)]
public struct KindProvenance(ushort tick, sbyte direction, byte substep)
{
    public readonly ushort Tick = tick;
    public readonly sbyte Direction = direction;
    public readonly byte Substep = substep;
    public int Batch;
}

internal unsafe interface IKindBatches
{
    KindProvenance Read(int index, KindEntry* entry, int location);
    void Set(int index, KindEntry* entry, int location, KindProvenance value);
}

[EditorBrowsable(EditorBrowsableState.Never)]
public struct KindBatch(int entries)
{
    internal const int First = 1;
    int _batch = entries == 0 ? 0 : First;
    int _next;
    public readonly int Substep => Math.Max(-1, -_batch);

    [MethodImpl(KindStore.Inline)]
    internal static int After(int first, int previous) => Math.Max(first, previous + 1);

    [MethodImpl(KindStore.Inline)]
    internal static unsafe void Defer<T>(ref T storage, byte* data, int length, int stride, int location, int first) where T : struct, IKindBatches
    {
        for (var i = 0; i < length; i++)
        {
            var entry = (KindEntry*)(data + (long)i * stride);
            if ((entry->Flags & (Pulse | Deferred)) != Pulse) continue;
            var value = storage.Read(i, entry, location);
            value.Batch = first + value.Substep;
            storage.Set(i, entry, location, value);
        }
    }

    [MethodImpl(KindStore.Inline)]
    internal static unsafe int Fire<T>(ref T storage, byte* data, int at, int room, int length, int stride, int location, int valueAt, int group,
        KindEntry entry, KindProvenance provenance, KindPulseValues* values, int cell) where T : struct, IKindBatches
    {
        data += (long)at * stride;
        var rest = (long)(length - at) * stride;
        if (room != 0 && rest != 0) Buffer.MemoryCopy(data, data + (long)room * stride, rest, rest);
        entry.Flags = Pulse | Ready;
        var end = values->Start[cell + 1];
        for (var i = values->Start[cell]; i < end; i++, at++, data += stride)
        {
#if !TL_JIT
            NativeMemory.Clear(data, (nuint)stride);
#endif
            *(KindEntry*)data = entry;
            if (valueAt == KindEntry.GroupBytes) *(int*)(data + KindEntry.Bytes) = group;
            CopyValue(data + valueAt, values->Data + (long)i * values->Stride, values->Stride);
            storage.Set(at, (KindEntry*)data, location, provenance);
        }
        return at;
    }

    public bool Includes(KindProvenance value)
    {
        if (_batch <= 0) return value.Batch == 0 && value.Substep == -_batch;
        if (value.Batch > _batch && (_next == 0 || value.Batch < _next)) _next = value.Batch;
        return value.Batch == _batch;
    }

    public void Advance()
    {
        _batch = _batch > 0 ? _next : _batch - 1;
        _next = 0;
    }
}

public unsafe struct KindTable : IKindBatches
{
    [StructLayout(LayoutKind.Sequential)]
    struct Page
    {
        internal int Room, Used;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Head
    {
        internal int Start;
        internal ushort Length, Deferred;
    }

    internal const int Visits = 64, Rounds = 2;
    const int First = 8 + 64 * 8;

    public int Kind, ValueAt;
    public bool Grouped;
    public int Rows, Stride, Words;
    int* _entity;
    Page** _pages, _spare;
    int _spares, _idle;
    public ulong* Active, Enabled;
    internal int Disabled;

    internal static KindTable* Create(int kind, int rows, int* entities, int entryBytes, bool grouped = false)
    {
        var t = Zeroed<KindTable>(1);
        t->Kind = kind;
        t->Grouped = grouped;
        t->ValueAt = grouped ? KindEntry.GroupBytes : KindEntry.Bytes;
        t->Rows = rows;
        t->Stride = entryBytes + sizeof(KindProvenance);
        t->Words = (rows + 63) >> 6;
        t->_entity = entities;
        t->_pages = (Page**)Zeroed((nuint)t->Words * (nuint)sizeof(nint));
        t->_spare = (Page**)Zeroed((nuint)t->Words * (nuint)sizeof(nint));
        t->Active = Zeroed<ulong>(t->Words);
        t->Enabled = Zeroed<ulong>(t->Words);
        for (var w = 0; w < t->Words; w++) t->Enabled[w] = ~0ul;
        if ((rows & 63) != 0) t->Enabled[t->Words - 1] = (1ul << (rows & 63)) - 1;
        return t;
    }

    internal static void Free(KindTable* t)
    {
        if (t == null) return;
        for (var w = 0; w < t->Words; w++) NativeMemory.AlignedFree(t->_pages[w]);
        for (var i = 0; i < t->_spares; i++) NativeMemory.AlignedFree(t->_spare[i]);
        Free4(t->_entity, t->_pages, t->Active, t->Enabled);
        NativeMemory.AlignedFree(t->_spare);
        NativeMemory.AlignedFree(t);
    }

    internal long Bytes
    {
        get
        {
            var bytes = Words * 32L + (_entity == null ? 0 : Rows * 4L);
            for (var w = 0; w < Words; w++) if (_pages[w] != null) bytes += _pages[w]->Room;
            for (var i = 0; i < _spares; i++) bytes += _spare[i]->Room;
            return bytes;
        }
    }

    public int EntityOf(int row) => _entity == null ? row : _entity[row];

    public bool IsActive(int row) => (Active[row >> 6] >> row & 1) != 0;

    internal bool IsEnabled(int row) => (Enabled[row >> 6] >> row & 1) != 0;

    [MethodImpl(KindStore.Inline)]
    Head* HeadOf(int row) => (Head*)(_pages[row >> 6] + 1) + (row & 63);

    [MethodImpl(KindStore.Inline)]
    byte* Data(int row) => (byte*)_pages[row >> 6] + HeadOf(row)->Start;

    [MethodImpl(KindStore.Inline)]
    public int LengthOf(int row) => IsActive(row) ? HeadOf(row)->Length : 0;

    [MethodImpl(KindStore.Inline)]
    internal int DeferredOf(int row) => IsActive(row) ? HeadOf(row)->Deferred : 0;

    [MethodImpl(KindStore.Inline), EditorBrowsable(EditorBrowsableState.Never)]
    public int Read(int row, out byte* data, out int deferred)
    {
        data = null;
        deferred = 0;
        if (!IsActive(row)) return 0;
        data = Data(row);
        deferred = HeadOf(row)->Deferred;
        return HeadOf(row)->Length;
    }

    public KindEntry* At(int row, int index) => (KindEntry*)(Data(row) + (nuint)index * (nuint)Stride);

    static int RoomFor(int length)
    {
        var room = 1;
        while (room < length) room = 2 * room + 1;
        return room;
    }

    public KindEntry* Append(int row)
    {
        var length = LengthOf(row);
        if ((length & length + 1) == 0) Widen(row, length);
        var head = HeadOf(row);
        if (length == 0) head->Deferred = 0;
        head->Length = (ushort)(length + 1);
        Active[row >> 6] |= 1ul << row;
        var entry = At(row, length);
        entry->Flags = default;
        return entry;
    }

    void Widen(int row, int length)
    {
        if (length == ushort.MaxValue) throw new InvalidOperationException($"kind {Kind} row {row} holds more than 65,535 entries.");
        var page = _pages[row >> 6];
        var bytes = (long)length * Stride;
        if (length != 0 && HeadOf(row)->Start + bytes == page->Used && page->Used + bytes + Stride <= page->Room)
        {
            page->Used += (int)bytes + Stride;
            return;
        }
        Place(row, length, 2 * length + 1);
    }

    void Place(int row, int length, int room)
    {
        var word = row >> 6;
        var bytes = (long)room * Stride;
        var page = PageOf(word);
        if (page != null && Active[word] == 0) page->Used = First;
        if (page == null || page->Used + bytes > page->Room) page = Grow(word, bytes);
        if (length != 0) Copy(Data(row), (byte*)page + page->Used, length * Stride);
        HeadOf(row)->Start = page->Used;
        page->Used += (int)bytes;
    }

    Page* Grow(int word, long bytes)
    {
        var old = _pages[word];
        for (var rows = Active[word]; rows != 0; rows &= rows - 1) bytes += (long)RoomFor(LengthOf((word << 6) + Tz(rows))) * Stride;
        var room = checked((int)(First + Math.Max(2 * bytes, 4L * Stride)));
        var page = (Page*)Zeroed((nuint)room);
        (page->Room, page->Used) = (room, First);
        for (var rows = old == null ? 0 : Active[word]; rows != 0; rows &= rows - 1)
        {
            var bit = Tz(rows);
            var head = (Head*)(old + 1) + bit;
            Copy((byte*)old + head->Start, (byte*)page + page->Used, head->Length * Stride);
            ((Head*)(page + 1))[bit] = *head with { Start = page->Used };
            page->Used += RoomFor(head->Length) * Stride;
        }
        NativeMemory.AlignedFree(old);
        return _pages[word] = page;
    }

    Page* PageOf(int word)
    {
        if (_pages[word] != null || _spares <= 0) return _pages[word];
        var i = Interlocked.Decrement(ref _spares);
        if (i >= 0) return _pages[word] = _spare[i];
        Interlocked.Increment(ref _spares);
        return null;
    }

    internal void Trim(int step)
    {
        _idle = Math.Min(_idle, _spares);
        if (step % (Visits * Rounds) == 0)
        {
            for (; _idle > 0; _idle--) NativeMemory.AlignedFree(_spare[--_spares]);
            _idle = _spares;
        }
        long part = step & Visits - 1;
        for (var w = (int)(part * Words / Visits); w < (int)((part + 1) * Words / Visits); w++)
        {
            var page = _pages[w];
            if (Active[w] != 0 || page == null) continue;
            if (page->Room > 3L * page->Used) NativeMemory.AlignedFree(page);
            else _spare[_spares++] = page;
            _pages[w] = null;
        }
    }

    KindProvenance* ProvenanceAt(KindEntry* entry) => (KindProvenance*)((byte*)entry + Stride) - 1;

    [EditorBrowsable(EditorBrowsableState.Never)]
    public KindProvenance Provenance(int row, int index)
    {
        var entry = At(row, index);
        return (entry->Flags & HasProvenance) == 0 ? default : *ProvenanceAt(entry);
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public void SetProvenance(int row, int index, KindProvenance value)
    {
        var entry = At(row, index);
        entry->Flags |= HasProvenance;
        if (value.Batch != 0 != ((entry->Flags & Deferred) != 0))
        {
            entry->Flags ^= Deferred;
            HeadOf(row)->Deferred = (ushort)(HeadOf(row)->Deferred + (value.Batch != 0 ? 1 : -1));
        }
        *ProvenanceAt(entry) = value;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public void CopyEntry(int row, int from, int to) => Copy((byte*)At(row, from), (byte*)At(row, to), Stride);

    [EditorBrowsable(EditorBrowsableState.Never)]
    public void Keep(int row, int length)
    {
        if (length == 0)
        {
            Clear(row);
            return;
        }
        var head = HeadOf(row);
        head->Length = (ushort)length;
        if (head->Deferred == 0) return;
        head->Deferred = 0;
        for (var i = 0; i < length; i++) if ((At(row, i)->Flags & Deferred) != 0) head->Deferred++;
    }

    internal void Image(PlaybackImage m)
    {
        m.Io(Enabled, Words * 8L);
        if (m.Installing)
        {
            Disabled = Rows;
            for (var w = 0; w < Words; w++) Disabled -= Pop(Enabled[w]);
        }
        Rest(m);
    }

    internal void Rest(PlaybackImage m)
    {
        var word = -1;
        for (var w = 0; w < Words; w++)
            if (m.Saving && Active[w] != 0) Rest(m, w);
            else if (m.Installing) Active[w] = 0;
        if (m.Saving) m.Io(ref word);
        else while ((word = m.Of(0)) >= 0) Rest(m, word);
    }

    void Rest(PlaybackImage m, int word)
    {
        if (m.Saving) m.Io(ref word);
        var bytes = 0L;
        for (var rows = m.Of(Active[word]); rows != 0; rows &= rows - 1)
        {
            var row = (word << 6) + Tz(rows);
            var length = m.Of((ushort)(m.Saving ? LengthOf(row) : 0));
            var deferred = m.Of((ushort)(m.Saving ? DeferredOf(row) : 0));
            bytes += (long)RoomFor(length) * Stride;
            if (m.Installing)
            {
                Place(row, 0, RoomFor(length));
                (HeadOf(row)->Length, HeadOf(row)->Deferred) = (length, deferred);
                Active[word] |= 1ul << row;
            }
            m.Io(m.Reserving ? null : Data(row), (long)length * Stride);
        }
        if (m.Reserving && (PageOf(word) == null || _pages[word]->Room - First < bytes)) Grow(word, bytes);
    }

    internal KindStats Stats()
    {
        var max = 0;
        for (var r = 0; r < Rows; r++) max = Math.Max(max, LengthOf(r));
        return new(Rows, max, Bytes);
    }

    public ushort KindOf(KindEntry* entry) => Grouped ? *(ushort*)((byte*)entry + KindEntry.Bytes) : (ushort)Kind;

    public void Purge(int row, byte slot, ushort timeline)
    {
        int length = LengthOf(row), kept = 0;
        for (var i = 0; i < length; i++)
        {
            var entry = At(row, i);
            if (entry->Slot == slot && entry->Timeline != 0 && (timeline == 0 || entry->Timeline == timeline)) continue;
            if (kept != i) CopyEntry(row, i, kept);
            kept++;
        }
        if (kept != length) Keep(row, kept);
    }

    internal void Defer()
    {
        for (var w = 0; w < Words; w++)
            for (var active = Active[w]; active != 0; active &= active - 1)
                Defer((w << 6) + Tz(active));
    }

    [MethodImpl(KindStore.Inline)]
    internal void Defer(int row)
    {
        var len = LengthOf(row);
        if (len == 0) return;
        var first = KindBatch.First;
        if (DeferredOf(row) != 0)
            for (var j = 0; j < len; j++)
                if ((At(row, j)->Flags & Deferred) != 0) first = KindBatch.After(first, Provenance(row, j).Batch);
        KindBatch.Defer(ref this, Data(row), len, Stride, row, first);
    }

    KindProvenance IKindBatches.Read(int index, KindEntry* entry, int row) => Provenance(row, index);

    void IKindBatches.Set(int index, KindEntry* entry, int row, KindProvenance value) => SetProvenance(row, index, value);

    public void Clear(int row) => Active[row >> 6] &= ~(1ul << row);

    public void SetEnabled(int row, bool value)
    {
        if (IsEnabled(row) == value) return;
        SetBit(Enabled, row, value);
        Interlocked.Add(ref Disabled, value ? -1 : 1);
    }
}
