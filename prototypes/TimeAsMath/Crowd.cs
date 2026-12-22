using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace TimeAsMath;

[StructLayout(LayoutKind.Sequential, Size = 32)]
public struct Body
{
    public double Lift;
    public float X;
    public int Seen, Stamina, Health;
    public float Walk, Jump;
}

public struct Sums
{
    public double Lift;
    public int Stat, Damage;
}

public readonly record struct Outputs(float X, float Y, int Stamina, int Health);

public sealed unsafe class Crowd : IDisposable
{
    readonly Tables _tables;
    readonly Play* _plays;
    readonly Body* _bodies;
    readonly ushort* _counts;
    readonly int _capacity;
    readonly Journal? _journal;
    public readonly int Entities;
    public int Now { get; private set; }

    public Crowd(Tables tables, int entities, int capacity, Journal? journal = null)
    {
        _tables = tables;
        Entities = entities;
        _capacity = capacity;
        _journal = journal;
        _plays = Native.Zeroed<Play>((long)entities * capacity);
        _bodies = Native.Zeroed<Body>(entities);
        _counts = Native.Zeroed<ushort>(entities);
        for (var e = 0; e < entities; e++) _bodies[e].Walk = _bodies[e].Jump = 1f;
    }

    public long Bytes => (long)Entities * (_capacity * sizeof(Play) + sizeof(Body) + sizeof(ushort));

    public void Tick() => Now++;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    Play* PlaysOf(int entity) => _plays + (nint)entity * _capacity;

    public Outputs Read(int entity)
    {
        var plays = PlaysOf(entity);
        var body = _bodies + entity;
        var count = _counts[entity];
        Sums sums = default;
        Sum(plays, count, Now, ref sums);
        return new Outputs(
            body->X + (float)(body->Walk * Formula.Travel(_tables, plays, count, body->Seen, Now)),
            (float)(body->Lift + body->Jump * sums.Lift),
            body->Stamina + sums.Stat,
            body->Health - sums.Damage);
    }

    public float ReadY(int entity)
    {
        Sums sums = default;
        Sum(PlaysOf(entity), _counts[entity], Now, ref sums);
        return (float)(_bodies[entity].Lift + _bodies[entity].Jump * sums.Lift);
    }

    public Outputs Settle(int entity)
    {
        _journal?.Record(Now, entity, _bodies + entity, PlaysOf(entity), _counts[entity]);
        Anchor(_bodies + entity, PlaysOf(entity), _counts[entity]);
        return Read(entity);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    void Sum(Play* plays, int count, int now, ref Sums sums)
    {
        var tables = _tables;
        for (var i = 0; i < count; i++) Add(tables, plays[i].Row, (uint)plays[i].At(now), ref sums);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static void Add(Tables tables, int rowIndex, uint at, ref Sums sums, int sign = 1)
    {
        var row = tables.Rows + rowIndex;
        var laps = 0u;
        if (at >= (uint)row->Duration)
        {
            if (row->Loops != 0)
            {
                laps = at / (uint)row->Duration;
                at -= laps * (uint)row->Duration;
            }
            else at = (uint)row->Duration;
        }
        var segment = tables.Locate(row, at);
        sums.Lift += sign * ((int)laps * row->Lift + segment->Lift + segment->Slope * (double)((int)at - segment->Start));
        sums.Stat += sign * ((int)laps * row->Stat + segment->Stat);
        sums.Damage += sign * ((int)laps * row->Damage + segment->Damage);
    }

    void Anchor(Body* body, Play* plays, int count)
    {
        if (body->Seen == Now) return;
        body->X += (float)(body->Walk * Formula.Travel(_tables, plays, count, body->Seen, Now));
        body->Seen = Now;
    }

    Play* Open(int entity, out Body* body)
    {
        body = _bodies + entity;
        var plays = PlaysOf(entity);
        _journal?.Record(Now, entity, body, plays, _counts[entity]);
        Anchor(body, plays, _counts[entity]);
        return plays;
    }

    static void Keep(Body* body, in Sums sums)
    {
        body->Lift += body->Jump * sums.Lift;
        body->Stamina += sums.Stat;
        body->Health -= sums.Damage;
    }

    public bool Start(int entity, ushort timeline, int at)
    {
        var plays = Open(entity, out var body);
        var slot = Slots.Open(_tables, plays, _counts + entity, _capacity, Now);
        if (slot < 0) return false;
        Sums sums = default;
        if (plays[slot].Row != 0) Add(_tables, plays[slot].Row, (uint)plays[slot].At(Now), ref sums);
        plays[slot] = Slots.Begin(_tables, timeline, ref at, Now);
        Add(_tables, timeline, (uint)at, ref sums, -1);
        var entering = _tables.Locate(_tables.Rows + timeline, (uint)at);
        sums.Stat += entering->LateStat;
        sums.Damage += entering->LateDamage;
        Keep(body, in sums);
        return true;
    }

    public void Stop(int entity, ushort timeline)
    {
        var plays = Open(entity, out var body);
        for (var i = 0; i < _counts[entity]; i++)
        {
            if (!Slots.Is(_tables, in plays[i], timeline, Now)) continue;
            Sums sums = default;
            Add(_tables, plays[i].Row, (uint)plays[i].At(Now), ref sums);
            Keep(body, in sums);
            plays[i] = Slots.Ended(Now);
        }
    }

    public void SetSpeed(int entity, ushort timeline, int sixteenths)
    {
        var plays = Open(entity, out _);
        for (var i = 0; i < _counts[entity]; i++)
            if (Slots.Is(_tables, in plays[i], timeline, Now)) plays[i] = Slots.AtSpeed(in plays[i], sixteenths, Now);
    }

    public void Pause(int entity, ushort timeline, bool pause)
    {
        var plays = Open(entity, out _);
        for (var i = 0; i < _counts[entity]; i++)
            if (Slots.Is(_tables, in plays[i], timeline, Now)) plays[i] = Slots.Paused(in plays[i], pause, Now);
    }

    public void Reverse(int entity, ushort timeline, bool on)
    {
        var plays = Open(entity, out var body);
        for (var i = 0; i < _counts[entity]; i++)
            if (Slots.Is(_tables, in plays[i], timeline, Now) && on == (plays[i].Row == timeline)) Flip(body, plays + i);
    }

    public void ReverseAll()
    {
        for (var e = 0; e < Entities; e++)
        {
            var plays = Open(e, out var body);
            for (var i = 0; i < _counts[e]; i++)
                if (!Slots.Free(_tables, in plays[i], Now)) Flip(body, plays + i);
        }
    }

    void Flip(Body* body, Play* play)
    {
        Sums sums = default;
        Add(_tables, play->Row, (uint)play->At(Now), ref sums);
        *play = Slots.Mirrored(_tables, in *play, Now);
        Add(_tables, play->Row, (uint)play->At(Now), ref sums, -1);
        Keep(body, in sums);
    }

    public void SetWalk(int entity, float value)
    {
        Open(entity, out var body);
        body->Walk = value;
    }

    public void SetJump(int entity, float value)
    {
        var plays = Open(entity, out var body);
        Sums sums = default;
        Sum(plays, _counts[entity], Now, ref sums);
        body->Lift += ((double)body->Jump - value) * sums.Lift;
        body->Jump = value;
    }

    public void Heal(int entity, int amount)
    {
        Open(entity, out var body);
        body->Health += amount;
    }

    public int WhenHealthReaches(int entity, int limit, int horizon)
    {
        int low = 0, high = 1;
        while (HealthIn(entity, high) > limit)
        {
            if (high >= horizon) return -1;
            low = high;
            high = Math.Min(high * 2, horizon);
        }
        while (high - low > 1)
        {
            var middle = (low + high) >> 1;
            if (HealthIn(entity, middle) > limit) low = middle;
            else high = middle;
        }
        return Now + high;
    }

    int HealthIn(int entity, int ticks)
    {
        Sums sums = default;
        Sum(PlaysOf(entity), _counts[entity], Now + ticks, ref sums);
        return _bodies[entity].Health - sums.Damage;
    }

    public void ScrubTo(int tick)
    {
        _journal?.Undo(tick, _bodies, _plays, _counts, _capacity);
        Now = tick;
    }

    public void Dispose()
    {
        NativeMemory.AlignedFree(_plays);
        NativeMemory.AlignedFree(_bodies);
        NativeMemory.AlignedFree(_counts);
    }
}
