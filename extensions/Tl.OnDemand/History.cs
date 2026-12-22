namespace Tl;

internal unsafe interface IHistory
{
    int Ticks { get; }
    KindPlan* Plan(int kind);
    long Last<TKind, TValue, TDelta, TSum>(int kind, TKind code)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged;
    bool Rests<TKind, TValue, TDelta, TSum>(int kind, TKind code)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged;
    bool Fold<TKind, TValue, TDelta, TSum>(int kind, TKind code, long tick, out TValue total)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged;
    bool Sum<TKind, TValue, TDelta, TSum>(int kind, TKind code, long after, long until, out TSum sum)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged;
}

internal unsafe struct Straight<THistory> : IOnDemandVisitor where THistory : struct, IHistory
{
    public THistory History;
    public ulong Columns;
    public void* Row;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Visit<TKind, TValue, TDelta, TSum>(int kind, ulong columns, TKind code)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
    {
        if ((columns & Columns) == 0) return;
        var plan = History.Plan(kind);
        if (plan->Section < 0) return;
        if (plan->Class >= KindClass.Sum)
        {
            if (!History.Sum<TKind, TValue, TDelta, TSum>(kind, code, 0, History.Ticks, out var sum)) return;
            var delta = code.Total(in sum);
            code.Merge(in delta, Row);
            return;
        }
        var last = plan->Class == KindClass.Unused ? 0 : History.Last<TKind, TValue, TDelta, TSum>(kind, code);
        if (last != History.Ticks && (code.Traits & OnDemandTraits.Idle) != 0 && History.Rests<TKind, TValue, TDelta, TSum>(kind, code)) code.Idle(Row);
        else if (last != 0 && History.Fold<TKind, TValue, TDelta, TSum>(kind, code, last, out var total)) code.Apply(in total, Row);
    }
}

internal unsafe struct Woven<THistory> : IOnDemandVisitor where THistory : struct, IHistory
{
    enum Phase { Find, Between, At }

    public THistory History;
    public void* Row;
    long* _last;
    long _after, _until;
    Phase _phase;

    public void Run<TRow>(int kinds) where TRow : unmanaged, IOnDemandRow
    {
        var last = stackalloc long[kinds];
        _last = last;
        _phase = Phase.Find;
        default(TRow).Kinds(ref this);
        _after = 0;
        for (; ; )
        {
            var at = 0L;
            for (var k = 0; k < kinds; k++)
                if (last[k] > _after && (at == 0 || last[k] < at)) at = last[k];
            _until = at == 0 ? History.Ticks : at - 1;
            _phase = Phase.Between;
            if (_until > _after) default(TRow).Kinds(ref this);
            if (at == 0) return;
            _after = _until;
            _until = at;
            _phase = Phase.At;
            default(TRow).Kinds(ref this);
            _after = at;
        }
    }

    public void Visit<TKind, TValue, TDelta, TSum>(int kind, ulong columns, TKind code)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
    {
        var plan = History.Plan(kind);
        if (_phase == Phase.Find) _last[kind] = 0;
        if (plan->Section < 0) return;
        if (plan->Class >= KindClass.Sum)
        {
            if (_phase == Phase.Find || !History.Sum<TKind, TValue, TDelta, TSum>(kind, code, _after, _until, out var sum)) return;
            var delta = code.Total(in sum);
            code.Merge(in delta, Row);
            return;
        }
        if (_phase == Phase.Find)
        {
            _last[kind] = plan->Class == KindClass.Unused ? 0 : History.Last<TKind, TValue, TDelta, TSum>(kind, code);
            if (_last[kind] != History.Ticks && (code.Traits & OnDemandTraits.Idle) != 0 && History.Rests<TKind, TValue, TDelta, TSum>(kind, code)) _last[kind] = History.Ticks;
        }
        else if (_phase == Phase.At && _last[kind] == _until)
        {
            if (plan->Class != KindClass.Unused && History.Fold<TKind, TValue, TDelta, TSum>(kind, code, _until, out var total)) code.Apply(in total, Row);
            else code.Idle(Row);
        }
    }
}
