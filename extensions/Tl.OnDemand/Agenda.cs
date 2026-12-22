namespace Tl;

internal unsafe struct Agenda
{
    public ulong* Items;
    public int Count, Capacity;

    public readonly bool Full => Count == Capacity;
    public readonly bool Ready(int until) => Count != 0 && (int)(Items[0] >> 32) <= until;

    public void Renew(int kept)
    {
        Count = 0;
        var items = Items;
        if (kept * 2 >= Capacity)
        {
            Capacity = Math.Max(16, Capacity * 2);
            Items = KindStore.Zeroed<ulong>(Capacity);
        }
        for (var i = 0; i < kept; i++) Push((int)(items[i] >> 32), (int)(uint)items[i]);
        if (items != Items) NativeMemory.AlignedFree(items);
    }

    public void Push(int tick, int entity)
    {
        var item = (ulong)(uint)tick << 32 | (uint)entity;
        var at = Count++;
        for (; at > 0 && Items[(at - 1) >> 1] > item; at = (at - 1) >> 1) Items[at] = Items[(at - 1) >> 1];
        Items[at] = item;
    }

    public bool TryPop(int until, out int entity)
    {
        entity = 0;
        if (!Ready(until)) return false;
        entity = (int)(uint)Items[0];
        var last = Items[--Count];
        var at = 0;
        for (int child; (child = 2 * at + 1) < Count; at = child)
        {
            if (child + 1 < Count && Items[child + 1] < Items[child]) child++;
            if (Items[child] >= last) break;
            Items[at] = Items[child];
        }
        Items[at] = last;
        return true;
    }

    public void Free()
    {
        NativeMemory.AlignedFree(Items);
        this = default;
    }
}
