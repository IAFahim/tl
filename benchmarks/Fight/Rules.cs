using System;

#if FIGHT_FUSED
namespace FightFused
#else
namespace Fight
#endif
{

public struct Moves
{
    public ushort Idle, Run, Light, Heavy, Dodge, Skill, Bless, Ultimate, Flinch, Stagger, Knockdown, Death, Spawn, Blessing;
    public int Range;
    public int Health;
    public int Poise;
    public int BlessesAlly;
}

public struct Effects
{
    public ushort Bleed, Burn, Poison, Slow, LifeSteal, SkillCooldown, BlessCooldown, UltimateCooldown, FirstPassive;
    public int Passives;
}

public struct Arena
{
    public int Fighters;
    public int BrawlSize;
    public int Heroes;
    public int PassivesPerHero;
    public int PassivesPerFoe;
    public int WithoutHitStop;
    public int WithoutSpeed;
    public int WithoutHits;
}

public struct Fighter
{
    public int X, Z, FaceX, FaceZ, SlideX, SlideZ;
    public uint Random;
    public int Target;
    public int Poise;
    public short Class;
    public short Think;
    public short Respawn;
    public byte Hero;
    public byte HitStop;
    public byte Frozen;
    public byte LastBlow;
    public byte Gait;
    public byte Passives;
    public int Camera;
    public int Clock;
}

public struct Tally
{
    public long Attacks, Combos, Dodges, Hits, Dodged, Reactions, HitStops, SpeedChanges, StatusEffects, LifeSteals, Deaths;
}

public interface IRows
{
    ref Animated Animated(int fighter);
    ref Body Body(int fighter);
    ref Weapon Weapon(int fighter);
    ref Combo Combo(int fighter);
    ref Guarded Guarded(int fighter);
    ref Health Health(int fighter);
    ref Boons Boons(int fighter);
    ref Purse Purse(int fighter);
    ref Glow Glow(int fighter);
    ref Heard Heard(int fighter);
}

public enum OrderKind : byte
{
    Start, StopAll, Reset, Freeze, Unfreeze, Hurry, Harm
}

public struct Order
{
    public int Fighter;
    public int Value;
    public ushort At;
    public OrderKind Kind;
}

public unsafe struct Orders
{
    public Order* Items;
    public int Count;
    public int Capacity;
    public bool Full;

    void Add(OrderKind kind, int fighter, int value, ushort at)
    {
        if (Count == Capacity)
        {
            Full = true;
            return;
        }
        Items[Count++] = new Order { Kind = kind, Fighter = fighter, Value = value, At = at };
    }

    public void Start(int fighter, ushort timeline, ushort at) => Add(OrderKind.Start, fighter, timeline, at);
    public void StopAll(int fighter) => Add(OrderKind.StopAll, fighter, 0, 0);
    public void Reset(int fighter) => Add(OrderKind.Reset, fighter, 0, 0);
    public void Freeze(int fighter) => Add(OrderKind.Freeze, fighter, 0, 0);
    public void Unfreeze(int fighter) => Add(OrderKind.Unfreeze, fighter, 0, 0);
    public void Hurry(int fighter, ushort sixteenths) => Add(OrderKind.Hurry, fighter, sixteenths, 0);
    public void Harm(int fighter, int amount) => Add(OrderKind.Harm, fighter, amount, 0);
}

public unsafe struct Brain
{
    public const byte Locomotion = 1, Action = 2;
    const int Metre = 256, Stamina = 100, Mana = 100, ArenaEdge = 14 * Metre;
    const byte Standing = 1, Running = 2;

    public Fighter* Fighters;
    public Moves* Classes;
    public int ClassCount;
    public Effects Effects;
    public Arena Arena;
    public Tally Tally;

    static uint Next(ref Fighter fighter)
    {
        var r = fighter.Random;
        r ^= r << 13;
        r ^= r >> 17;
        r ^= r << 5;
        return fighter.Random = r;
    }

    public void Enter<TRows>(ref TRows rows, ref Orders orders) where TRows : struct, IRows
    {
        for (var e = 0; e < Arena.Fighters; e++)
        {
            ref var me = ref Fighters[e];
            var seat = e % Arena.BrawlSize;
            me = default;
            me.Random = (uint)(e + 1) * 2654435761u | 1u;
            me.Hero = (byte)(seat < Arena.Heroes ? 1 : 0);
            me.Class = (short)(me.Hero != 0 ? (e / Arena.BrawlSize + seat) % (ClassCount - 2) : ClassCount - 2 + (seat & 1));
            if (Arena.Heroes * 2 == Arena.BrawlSize) me.Class = (short)((e / Arena.BrawlSize + seat) % ClassCount);
            me.Passives = (byte)(me.Hero != 0 || Arena.Heroes * 2 == Arena.BrawlSize ? Arena.PassivesPerHero : Arena.PassivesPerFoe);
            me.Target = -1;
            Spawn(e, ref rows, ref orders);
        }
    }

    void Spawn<TRows>(int e, ref TRows rows, ref Orders orders) where TRows : struct, IRows
    {
        ref var me = ref Fighters[e];
        ref var moves = ref Classes[me.Class];
        orders.Reset(e);
        rows.Health(e).Max = moves.Health;
        rows.Health(e).Value = moves.Health;
        rows.Purse(e) = new Purse { Stamina = Stamina, Mana = Mana };
        rows.Boons(e) = default;
        rows.Guarded(e).Flags = Flags.Invulnerable;
        me.X = (int)(Next(ref me) % (16 * Metre)) - 8 * Metre;
        me.Z = (me.Hero != 0 ? -1 : 1) * (int)(Next(ref me) % (6 * Metre));
        (me.SlideX, me.SlideZ, me.FaceX, me.FaceZ) = (0, 0, Metre, 0);
        me.Poise = moves.Poise;
        me.Think = (short)(Next(ref me) % 40);
        (me.HitStop, me.Frozen, me.LastBlow, me.Target) = (0, 0, 0, -1);
        me.Gait = Standing;
        orders.Start(e, moves.Idle, (ushort)(Next(ref me) % 100));
        for (var i = 0; i < me.Passives; i++) orders.Start(e, (ushort)(Effects.FirstPassive + (e + i) % Effects.Passives), (ushort)(Next(ref me) % 80));
        orders.Start(e, moves.Spawn, 0);
    }

    public void Decide<TRows>(ref TRows rows, ref Orders orders, int step) where TRows : struct, IRows
    {
        for (var e = 0; e < Arena.Fighters; e++)
        {
            ref var me = ref Fighters[e];
            if (me.Respawn > 0)
            {
                if (--me.Respawn == 0) Spawn(e, ref rows, ref orders);
                continue;
            }
            ref var moves = ref Classes[me.Class];
            ref var health = ref rows.Health(e);
            if (health.Value <= 0)
            {
                orders.StopAll(e);
                orders.Start(e, moves.Death, 0);
                (me.Respawn, me.HitStop, me.Frozen, me.Gait) = (150, 0, 0, 0);
                Tally.Deaths++;
                continue;
            }
            if (health.Value > health.Max) health.Value = health.Max;
            ref var purse = ref rows.Purse(e);
            if (((step + e) & 3) == 0) (purse.Stamina, purse.Mana) = (Math.Min(Stamina, purse.Stamina + 2), Math.Min(Mana, purse.Mana + 1));
            if (me.HitStop > 0)
            {
                if (me.Frozen == 0)
                {
                    orders.Freeze(e);
                    me.Frozen = 1;
                }
                else if (--me.HitStop == 0)
                {
                    orders.Unfreeze(e);
                    me.Frozen = 0;
                }
                continue;
            }
            var flags = rows.Guarded(e).Flags;
            if ((flags & Flags.Acting) != 0)
            {
                Follow(e, ref me, in rows.Combo(e).Open, in purse, rows.Boons(e).Now.Haste, ref orders);
                continue;
            }
            if (!Aim(e, ref me, step)) continue;
            ref var foe = ref Fighters[me.Target];
            int dx = foe.X - me.X, dz = foe.Z - me.Z;
            if (dx * dx + dz * dz > moves.Range * moves.Range)
            {
                Face(ref me, dx, dz);
                if (me.Gait == Running) continue;
                orders.Start(e, moves.Run, 0);
                me.Gait = Running;
                continue;
            }
            if (me.Gait != Standing)
            {
                orders.Start(e, moves.Idle, 0);
                me.Gait = Standing;
            }
            if (me.Think > 0)
            {
                me.Think--;
                continue;
            }
            Face(ref me, dx, dz);
            Act(e, ref me, in moves, flags, in purse, rows.Boons(e).Now.Haste, ref orders);
        }
    }

    void Follow(int e, ref Fighter me, in Openings open, in Purse purse, int haste, ref Orders orders)
    {
        if ((open.OnLight | open.OnHeavy | open.OnDodge) == 0 || purse.Stamina < 10) return;
        var roll = Next(ref me);
        if ((roll & 1023) > 90) return;
        var pick = roll >> 10 & 7;
        var next = pick < 5 ? open.OnLight : pick < 7 ? open.OnHeavy : open.OnDodge;
        if (next == 0) return;
        Begin(e, next, haste, ref orders);
        Tally.Combos++;
    }

    void Begin(int e, ushort timeline, int haste, ref Orders orders)
    {
        orders.Start(e, timeline, 0);
        if (haste == 0 || Arena.WithoutSpeed != 0) return;
        orders.Hurry(e, (ushort)Math.Max(4, Math.Min(64, 16 + haste * 16 / 100)));
        Tally.SpeedChanges++;
    }

    void Act(int e, ref Fighter me, in Moves moves, int flags, in Purse purse, int haste, ref Orders orders)
    {
        var roll = Next(ref me) % 100;
        me.Think = (short)((me.Hero != 0 ? 6 : 30) + Next(ref me) % (me.Hero != 0 ? 24u : 90u));
        me.LastBlow = 0;
        if (roll < 4 && (flags & Flags.UltimateLocked) == 0 && purse.Mana >= 60)
        {
            Begin(e, moves.Ultimate, haste, ref orders);
            orders.Start(e, Effects.UltimateCooldown, 0);
        }
        else if (roll < 18 && (flags & Flags.SkillLocked) == 0 && purse.Mana >= 25)
        {
            Begin(e, moves.Skill, haste, ref orders);
            orders.Start(e, Effects.SkillCooldown, 0);
        }
        else if (roll < 28 && (flags & Flags.BlessLocked) == 0 && purse.Mana >= 15)
        {
            Begin(e, moves.Bless, haste, ref orders);
            orders.Start(e, Effects.BlessCooldown, 0);
            orders.Start(moves.BlessesAlly != 0 ? Ally(e) : e, (Next(ref me) & 1) != 0 ? moves.Blessing : Effects.LifeSteal, 0);
        }
        else if (roll < 38 && purse.Stamina >= 20)
        {
            Begin(e, moves.Dodge, haste, ref orders);
            Tally.Dodges++;
            return;
        }
        else Begin(e, roll < 55 && purse.Stamina >= 25 ? moves.Heavy : moves.Light, haste, ref orders);
        Tally.Attacks++;
    }

    int Ally(int e)
    {
        var first = e - e % Arena.BrawlSize;
        for (var i = 1; i < Arena.BrawlSize; i++)
        {
            var ally = first + (e - first + i) % Arena.BrawlSize;
            if (ally < Arena.Fighters && Fighters[ally].Hero == Fighters[e].Hero && Fighters[ally].Respawn == 0) return ally;
        }
        return e;
    }

    bool Aim(int e, ref Fighter me, int step)
    {
        if (me.Target >= 0 && Fighters[me.Target].Respawn == 0 && (step + e & 31) != 0) return true;
        int first = e - e % Arena.BrawlSize, end = Math.Min(Arena.Fighters, first + Arena.BrawlSize), best = int.MaxValue;
        me.Target = -1;
        for (var i = first; i < end; i++)
        {
            ref var other = ref Fighters[i];
            if (other.Hero == me.Hero || other.Respawn != 0) continue;
            int dx = other.X - me.X, dz = other.Z - me.Z, far = dx * dx + dz * dz;
            if (far >= best) continue;
            (best, me.Target) = (far, i);
        }
        return me.Target >= 0;
    }

    static void Face(ref Fighter me, int dx, int dz)
    {
        int ax = Math.Abs(dx), az = Math.Abs(dz);
        me.FaceX = ax * 2 < az ? 0 : dx < 0 ? -1 : 1;
        me.FaceZ = az * 2 < ax ? 0 : dz < 0 ? -1 : 1;
        var pace = me.FaceX != 0 && me.FaceZ != 0 ? 181 : Metre;
        me.FaceX *= pace;
        me.FaceZ *= pace;
    }

    public void Resolve<TRows>(ref TRows rows, ref Orders orders) where TRows : struct, IRows
    {
        for (var e = 0; e < Arena.Fighters; e++)
        {
            ref var me = ref Fighters[e];
            var blow = rows.Weapon(e).Blow;
            if (blow.Id == 0) me.LastBlow = 0;
            if (blow.Id == me.LastBlow || me.Respawn != 0 || me.HitStop != 0) continue;
            me.LastBlow = blow.Id;
            if (Arena.WithoutHits != 0) continue;
            int first = e - e % Arena.BrawlSize, end = Math.Min(Arena.Fighters, first + Arena.BrawlSize), left = blow.Targets;
            var reach = (int)(blow.Reach * Metre);
            for (var i = first; i < end && left > 0; i++)
            {
                ref var foe = ref Fighters[i];
                if (foe.Hero == me.Hero || foe.Respawn != 0) continue;
                int dx = foe.X - me.X, dz = foe.Z - me.Z;
                if (dx * dx + dz * dz > reach * reach) continue;
                left--;
                var guard = rows.Guarded(i).Flags;
                if ((guard & Flags.Invulnerable) != 0)
                {
                    Tally.Dodged++;
                    continue;
                }
                Land(e, ref me, i, ref foe, in blow, guard, ref rows, ref orders);
            }
        }
    }

    void Land<TRows>(int e, ref Fighter me, int i, ref Fighter foe, in Blow blow, int guard, ref TRows rows, ref Orders orders) where TRows : struct, IRows
    {
        Tally.Hits++;
        var mine = rows.Boons(e).Now;
        var harm = Math.Max(1, blow.Damage + mine.Attack - rows.Boons(i).Now.Armor);
        if ((guard & Flags.Shielded) != 0) harm = (harm + 1) / 2;
        orders.Harm(i, harm);
        if (mine.LifeSteal > 0)
        {
            orders.Harm(e, -Math.Max(1, harm * mine.LifeSteal / 100));
            Tally.LifeSteals++;
        }
        if (blow.Inflicts != 0 && (Next(ref me) & 3) == 0)
        {
            orders.Start(i, blow.Inflicts == 1 ? Effects.Bleed : blow.Inflicts == 2 ? Effects.Burn : blow.Inflicts == 3 ? Effects.Poison : Effects.Slow, 0);
            Tally.StatusEffects++;
        }
        if (Arena.WithoutHitStop == 0 && me.HitStop == 0)
        {
            me.HitStop = blow.HitStop;
            Tally.HitStops++;
        }
        if ((guard & Flags.Armored) != 0) return;
        foe.Poise -= 1 + 2 * blow.Reaction;
        if (foe.Poise > 0) return;
        ref var moves = ref Classes[foe.Class];
        foe.Poise = moves.Poise;
        foe.LastBlow = 0;
        (foe.SlideX, foe.SlideZ) = (me.FaceX, me.FaceZ);
        orders.Start(i, blow.Reaction >= 3 ? moves.Knockdown : blow.Reaction == 2 ? moves.Stagger : moves.Flinch, 0);
        foe.Frozen = 0;
        foe.HitStop = Arena.WithoutHitStop != 0 ? (byte)0 : blow.HitStop;
        Tally.Reactions++;
    }

    public void Clear<TRows>(ref TRows rows) where TRows : struct, IRows
    {
        for (var e = 0; e < Arena.Fighters; e++)
        {
            if (Fighters[e].Frozen != 0) continue;
            rows.Weapon(e) = default;
            rows.Combo(e) = default;
            rows.Guarded(e) = default;
            rows.Glow(e) = default;
            rows.Body(e).Drive = default;
        }
    }

    public void Move<TRows>(ref TRows rows) where TRows : struct, IRows
    {
        for (var e = 0; e < Arena.Fighters; e++)
        {
            ref var me = ref Fighters[e];
            ref var body = ref rows.Body(e);
            var pace = me.Frozen != 0 ? 0 : (int)(body.Drive.z * 4f);
            var kick = (int)(body.Impulse.z * 4f);
            body.Impulse = default;
            me.X = Math.Max(-ArenaEdge, Math.Min(ArenaEdge, me.X + pace * me.FaceX / Metre + kick * me.SlideX / Metre));
            me.Z = Math.Max(-ArenaEdge, Math.Min(ArenaEdge, me.Z + pace * me.FaceZ / Metre + kick * me.SlideZ / Metre));
            ref var heard = ref rows.Heard(e);
            me.Camera = me.Camera / 2 + heard.Shake;
            heard.Shake = 0;
            ref var animated = ref rows.Animated(e);
            if (me.Frozen == 0) me.Clock += animated.Action.Stopped != 0 ? 1 : 2;
        }
    }
}

}
