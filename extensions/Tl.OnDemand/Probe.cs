using static Tl.OnDemandLanes;

namespace Tl;

internal sealed unsafe class Probe<TRow> where TRow : unmanaged, IOnDemandRow
{
    const int Ticks = 6, Most = 3, Rounds = 600;
    readonly Plan<TRow> _plan;
    readonly OnDemandLanes _lanes = new() { Items = new() };
    readonly int[] _count, _pick;
    readonly double[] _peak;
    ulong _seed = 0x9E3779B97F4A7C15;

    internal Probe(Plan<TRow> plan)
    {
        _plan = plan;
        default(TRow).Lanes(ref _lanes);
        _peak = new double[_lanes.Items.Count];
        _count = new int[plan.KindCount * Ticks];
        _pick = new int[plan.KindCount * Ticks * Most];
    }

    int Next(int limit)
    {
        _seed ^= _seed << 13;
        _seed ^= _seed >> 7;
        _seed ^= _seed << 17;
        return (int)((_seed >> 33) % (uint)limit);
    }

    internal void Classify<TKind, TValue, TDelta, TSum>(int kind, TKind code, List<TValue> values)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
    {
        var plan = _plan.Kinds + kind;
        if (values.Count == 0) return;
        Exception? thrown = null;
        bool Holds(KindClass candidate, bool marks = false)
        {
            plan->Class = candidate;
            plan->Marks = marks;
            return Only(1ul << kind, () => Agrees(false, ref thrown));
        }
        if (Holds(KindClass.Last)) return;
        if ((code.Traits & OnDemandTraits.Adds) != 0)
        {
            if ((Holds(KindClass.Sum) || Holds(KindClass.Sum, true)) && Steady<TKind, TValue, TDelta, TSum>(code, values)) return;
            if ((code.Traits & OnDemandTraits.Each) == 0 && (Holds(KindClass.Fold) || Holds(KindClass.Fold, true)) && Steady<TKind, TValue, TDelta, TSum>(code, values)) return;
        }
        throw new NotSupportedException($"Kind '{code.Id}' can't be read on demand: {(thrown != null ? $"its code throws '{thrown.Message}' on ordinary values" : "its Apply neither replaces the value nor adds to it the same way on every tick, for example because it clamps or looks at the value it changes")}. Play the timelines that feed it on a PlaybackTable.", thrown);
    }

    bool Steady<TKind, TValue, TDelta, TSum>(TKind code, List<TValue> values)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
    {
        for (var i = 0; i < values.Count; i++)
        {
            var value = values[i];
            var applied = Row();
            var merged = applied;
            Watch(&applied, true);
            code.Delta(in value, out var delta);
            code.Apply(in value, &applied);
            code.Merge(in delta, &merged);
            Watch(&applied, false);
            if (!Same(&applied, &merged)) return false;
        }
        return true;
    }

    internal bool Relate(List<string> names)
    {
        Exception? thrown = null;
        if (names.Count < 2 || Agrees(false, ref thrown)) return false;
        if (Agrees(true, ref thrown)) return true;
        for (var a = 0; a < names.Count; a++)
            for (var b = a + 1; b < names.Count; b++)
                if (!Only(1ul << a | 1ul << b, () => Agrees(false, ref thrown) || Agrees(true, ref thrown)))
                    throw new NotSupportedException($"Kinds '{names[a]}' and '{names[b]}' can't be read on demand together: the value one adds or sets depends on what the other changed on an earlier tick. Give them separate [OnDemand] structs, or play the timelines that feed them on a PlaybackTable.");
        throw new NotSupportedException($"The kinds of {typeof(TRow).Name} can't be read on demand together: they change each other's values. Split the [OnDemand] struct, or play the timelines that feed them on a PlaybackTable.");
    }

    bool Only(ulong kinds, Func<bool> check)
    {
        var sections = new int[_plan.KindCount];
        for (var k = 0; k < sections.Length; k++)
        {
            sections[k] = _plan.Kinds[k].Section;
            if ((kinds >> k & 1) == 0) _plan.Kinds[k].Section = -1;
        }
        try { return check(); }
        finally { for (var k = 0; k < sections.Length; k++) _plan.Kinds[k].Section = sections[k]; }
    }

    bool Agrees(bool woven, ref Exception? thrown)
    {
        var settled = 0;
        for (var round = 0; round < Rounds; round++)
        {
            for (var i = 0; i < _count.Length; i++)
                _count[i] = _plan.Kinds[i / Ticks].Samples == 0 ? 0 : Math.Max(0, Next(Most + 3) - 2);
            for (var k = 0; k < _plan.KindCount; k++)
                if (Next(4) == 0) new Span<int>(_count, k * Ticks, Ticks).Clear();
            for (var i = 0; i < _pick.Length; i++) _pick[i] = Next(Math.Max(1, _plan.Kinds[i / (Ticks * Most)].Samples));
            var ticked = Row();
            var read = ticked;
            Watch(&ticked, true);
            try
            {
                var step = new Step { Probe = this, Row = &ticked };
                for (; step.Tick < Ticks; step.Tick++)
                {
                    default(TRow).Kinds(ref step);
                    Watch(&ticked, false);
                }
                var script = new Script { Probe = this };
                if (woven) new Woven<Script> { History = script, Row = &read }.Run<TRow>(_plan.KindCount);
                else
                {
                    var straight = new Straight<Script> { History = script, Columns = ulong.MaxValue, Row = &read };
                    default(TRow).Kinds(ref straight);
                }
            }
            catch (Exception e)
            {
                thrown = e;
                continue;
            }
            settled++;
            if (!Same(&ticked, &read)) { thrown = null; return false; }
        }
        return settled > Rounds / 4;
    }

    TValue Value<TValue>(int kind, int tick, int index) where TValue : unmanaged
        => ((TValue*)_plan.Kinds[kind].Sample)[_pick[(kind * Ticks + tick) * Most + index]];

    bool Fold<TKind, TValue, TDelta, TSum>(int kind, TKind code, int tick, out TValue total)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
    {
        total = default;
        for (var i = 0; i < _count[kind * Ticks + tick]; i++)
        {
            var value = Value<TValue>(kind, tick, i);
            if (i == 0 || (code.Traits & OnDemandTraits.Each) != 0) total = value;
            else code.Combine(ref total, in value);
        }
        return _count[kind * Ticks + tick] != 0;
    }

    struct Step : IOnDemandVisitor
    {
        public Probe<TRow> Probe;
        public void* Row;
        public int Tick;

        public void Visit<TKind, TValue, TDelta, TSum>(int kind, ulong columns, TKind code)
            where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
        {
            if (Probe._plan.Kinds[kind].Section < 0) return;
            if ((code.Traits & OnDemandTraits.Each) != 0)
                for (var i = 0; i < Probe._count[kind * Ticks + Tick]; i++) code.Apply(Probe.Value<TValue>(kind, Tick, i), Row);
            else if (Probe.Fold<TKind, TValue, TDelta, TSum>(kind, code, Tick, out var total)) code.Apply(in total, Row);
            if (Probe._count[kind * Ticks + Tick] == 0 && (code.Traits & OnDemandTraits.Idle) != 0) code.Idle(Row);
        }
    }

    struct Script : IHistory
    {
        public Probe<TRow> Probe;

        public readonly int Ticks => Probe<TRow>.Ticks;
        public readonly KindPlan* Plan(int kind) => Probe._plan.Kinds + kind;

        public readonly long Last<TKind, TValue, TDelta, TSum>(int kind, TKind code)
            where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
        {
            var tick = Ticks;
            while (tick > 0 && Probe._count[kind * Ticks + tick - 1] == 0) tick--;
            return tick;
        }

        public readonly bool Rests<TKind, TValue, TDelta, TSum>(int kind, TKind code)
            where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
            => Probe._count[(kind + 1) * Ticks - 1] == 0;

        public readonly bool Fold<TKind, TValue, TDelta, TSum>(int kind, TKind code, long tick, out TValue total)
            where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
            => Probe.Fold<TKind, TValue, TDelta, TSum>(kind, code, (int)tick - 1, out total);

        public readonly bool Sum<TKind, TValue, TDelta, TSum>(int kind, TKind code, long after, long until, out TSum sum)
            where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
        {
            sum = default;
            var plan = Plan(kind);
            var any = !plan->Marks;
            for (var tick = (int)after; tick < until; tick++)
            {
                var count = Probe._count[kind * Ticks + tick];
                any |= count != 0;
                for (var i = 0; i < count; i++)
                {
                    var value = Probe.Value<TValue>(kind, tick, i);
                    if (plan->Class == KindClass.Fold)
                    {
                        Probe.Fold<TKind, TValue, TDelta, TSum>(kind, code, tick, out value);
                        i = count;
                    }
                    code.Delta(in value, out var delta);
                    code.Add(ref sum, in delta, 1);
                }
            }
            return any;
        }
    }

    TRow Row()
    {
        TRow row = default;
        foreach (var (offset, shape) in _lanes.Items)
        {
            var at = (byte*)&row + offset;
            var wide = Next(6);
            long whole = wide < 2 ? Next(9) - 4 : wide < 4 ? Next(401) - 200 : Next(1 << 29) - (1 << 28);
            switch (shape)
            {
                case Shape.I8 or Shape.U8: *at = (byte)whole; break;
                case Shape.I16 or Shape.U16: *(short*)at = (short)whole; break;
                case Shape.I32 or Shape.U32: *(int*)at = (int)whole; break;
                case Shape.I64 or Shape.U64: *(long*)at = whole; break;
                case Shape.F32: *(float*)at = wide < 4 ? whole * 0.25f : wide < 5 ? whole >> 12 : whole; break;
                case Shape.F64: *(double*)at = wide < 4 ? whole * 0.25 : wide < 5 ? whole >> 12 : whole; break;
                case Shape.Bool: *at = (byte)(whole & 1); break;
                case Shape.Enum8: *at = (byte)Next(3); break;
                case Shape.Enum16: *(short*)at = (short)Next(3); break;
                case Shape.Enum32: *(int*)at = Next(3); break;
                case Shape.Enum64: *(long*)at = Next(3); break;
            }
        }
        return row;
    }

    void Watch(TRow* row, bool first)
    {
        for (var i = 0; i < _peak.Length; i++)
        {
            var (offset, shape) = _lanes.Items[i];
            var at = (byte*)row + offset;
            var value = Math.Abs(shape == Shape.F32 ? *(float*)at : shape == Shape.F64 ? *(double*)at : 0);
            _peak[i] = first ? value : Math.Max(_peak[i], value);
        }
    }

    bool Same(TRow* left, TRow* right)
    {
        for (var i = 0; i < _peak.Length; i++)
        {
            var (offset, shape) = _lanes.Items[i];
            byte* a = (byte*)left + offset, b = (byte*)right + offset;
            var same = shape switch
            {
                Shape.I8 or Shape.U8 or Shape.Bool or Shape.Enum8 => *a == *b,
                Shape.I16 or Shape.U16 or Shape.Enum16 => *(short*)a == *(short*)b,
                Shape.I32 or Shape.U32 or Shape.Enum32 => *(int*)a == *(int*)b,
                Shape.F32 => Close(*(float*)a, *(float*)b, _peak[i]),
                Shape.F64 => Close(*(double*)a, *(double*)b, _peak[i]),
                _ => *(long*)a == *(long*)b,
            };
            if (!same) return false;
        }
        return true;
    }

    static bool Close(double a, double b, double peak)
        => double.IsNaN(a) || double.IsInfinity(a) || double.IsNaN(b) || double.IsInfinity(b) || Math.Abs(a - b) <= 1e-5 * (1 + peak);
}
