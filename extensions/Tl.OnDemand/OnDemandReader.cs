namespace Tl;

internal unsafe struct View
{
    public const int Rooms = 64;

    public KindPlan* Kinds;
    public Motion Motion;
    public SparseRows<Side> Side;
    public ulong Tangled;
    public byte* Records, Memos;
    public int KindCount, MemoBytes, Stride, Entities, Now;
    public bool Idles;

    [MethodImpl(AggressiveInlining)]
    public readonly Head* At(int entity) => (Head*)(Records + (nuint)(uint)entity * (nuint)Stride);

    [MethodImpl(AggressiveInlining)]
    public static Playback* SlotsOf(Head* head) => head->Spill == 0 ? (Playback*)(head + 1) : *(Playback**)(head + 1);

    public readonly TRow* RowOf<TRow>(Head* head) where TRow : unmanaged => (TRow*)((byte*)head + Stride - (sizeof(TRow) + 7 & ~7));

    public readonly byte* MemoOf(int entity) => Memos == null ? null : Memos + (nuint)(uint)entity * (nuint)MemoBytes;

    [MethodImpl(AggressiveInlining)]
    public readonly T Read<TRow, T>(int entity, int until, ulong columns, int offset, bool keep) where TRow : unmanaged, IOnDemandRow where T : unmanaged
    {
        var head = At(entity);
        var row = *RowOf<TRow>(head);
        if (until != head->Anchor && (head->Count != 0 || Idles)) Evaluate(entity, head, until - head->Anchor, columns, &row, keep);
        return *(T*)((byte*)&row + offset);
    }

    public readonly void Evaluate<TRow>(int entity, Head* head, int ticks, ulong columns, TRow* row, bool keep) where TRow : unmanaged, IOnDemandRow
    {
        var room = head->Count > Rooms ? 512 : Rooms;
        var items = stackalloc Piece[room];
        var history = new Elapsed { Plans = Kinds, Motion = Motion, Slots = SlotsOf(head), Count = head->Count, Ticks = ticks, Memos = MemoOf(entity), Keep = keep, Side = Side, Entity = entity };
        for (var i = 0; i < history.Count; i++) history.Rated |= history.Slots[i].Rate != 0 || KindRules.Halted(history.Slots[i].Flags);
        history.Open(items, room, ticks, out history.Pieces);
        var straight = new Straight { History = &history, Columns = columns, Row = row };
        default(TRow).Kinds(ref straight);
        columns &= Tangled;
        for (var k = 0; columns != 0; k++)
        {
            var group = Kinds[k].Group;
            if ((group & columns) == 0) continue;
            columns &= ~group;
            new Woven { History = &history, Group = group, Row = row }.Run<TRow>(KindCount);
        }
    }
}

public readonly unsafe struct OnDemandReader<TRow, T> where TRow : unmanaged, IOnDemandRow where T : unmanaged
{
    readonly View _view;
    readonly ulong _columns;
    readonly int _offset;

    internal OnDemandReader(in View view, ulong columns, int offset) => (_view, _columns, _offset) = (view, columns, offset);

    public int EntityCapacity => _view.Entities;

    public T this[int entity] => (uint)entity < (uint)_view.Entities ? _view.Read<TRow, T>(entity, _view.Now, _columns, _offset, true) : throw new ArgumentOutOfRangeException(nameof(entity));
}
