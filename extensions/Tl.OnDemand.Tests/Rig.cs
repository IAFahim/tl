using System.Runtime.InteropServices;
using Arena;
using Tl;
using Tl.Gen.Tlb;
using Tl.Mathematics;

namespace Tl.OnDemand.Tests;

public readonly record struct Shape(int Seed, bool Whole = true, int Timelines = 24, int Longest = 60, int Channels = 3, bool Alone = false);

public static class Libraries
{
    static byte[] Raw<T>(T value) where T : unmanaged => MemoryMarshal.AsBytes(new Span<T>(ref value)).ToArray();

    static TypedTrack Track<TTrack, T>(Random random, int duration, bool blends, Func<T> clip) where TTrack : unmanaged where T : unmanaged
    {
        var track = new TypedTrack { Type = typeof(TTrack), Data = Raw(default(TTrack)) };
        if (typeof(TTrack).GetField("Scale") != null) { var one = 1f; track.Data = Raw(one); }
        var at = random.Next(Math.Max(1, duration / 2));
        while (at < duration && track.Clips.Count < 5)
        {
            var end = Math.Min(duration, at + 1 + random.Next(random.Next(3) == 0 ? 2 : Math.Max(1, duration / 2)));
            track.Clips.Add(new TypedClip { Type = typeof(T), Start = (uint)at, End = (uint)end, Data = Raw(clip()) });
            var wide = track.Clips.Count > 1 ? (int)track.Clips[^2].End : at;
            at = blends && end - Math.Max(at, wide) > 3 && random.Next(2) == 0 ? end - 1 - random.Next(2) : end + random.Next(1 + duration / 6);
        }
        return track;
    }

    public static byte[] Single<T>(int duration, bool loops, params (int Start, int End, T Clip)[] clips) where T : unmanaged
    {
        var line = new TypedTimeline { Name = "only", Duration = (uint)duration, Loops = loops };
        var track = new TypedTrack { Type = typeof(TlNoSettings<T>), Data = Raw(default(TlNoSettings<T>)) };
        foreach (var (start, end, clip) in clips) track.Clips.Add(new TypedClip { Type = typeof(T), Start = (uint)start, End = (uint)end, Data = Raw(clip) });
        line.Tracks.Add(track);
        var tlb = LibraryBake.BakeTyped(line, LibraryBake.Manifest(["only"], [], 60));
        var kinds = LibraryBake.Kinds([typeof(T).Assembly]);
        return LibraryAssembler.Assemble([new LibraryPart { Name = "only", Tlb = tlb, Kinds = LibraryBake.KindPayload("only", tlb, kinds) }], 60, LibrarySettings.Default);
    }

    public static byte[] Random(Shape shape)
    {
        var random = new Random(shape.Seed);
        float Number(int limit) => shape.Whole ? random.Next(-limit, limit + 1) : (float)(random.NextDouble() * 2 - 1) * limit;
        float3 Triple(int limit) => new(Number(limit), Number(limit), Number(limit));
        var names = Enumerable.Range(1, shape.Timelines).Select(static i => $"line{i:D3}").ToList();
        var channels = Enumerable.Range(1, shape.Channels).Select(static i => $"channel{i}").ToList();
        var manifest = LibraryBake.Manifest(names, channels, 60);
        var kinds = LibraryBake.Kinds([typeof(ArenaView).Assembly, typeof(Pack.Force.Force).Assembly, typeof(Pack.Stats.Health).Assembly, typeof(Pack.Inventory.Bag).Assembly, typeof(Pack.Motion.Pose).Assembly, typeof(Pack.Influence.Emission).Assembly]);
        var parts = new List<LibraryPart>();
        for (var i = 0; i < names.Count; i++)
        {
            var duration = random.Next(8) == 0 ? 1 + random.Next(3) : 2 + random.Next(shape.Longest);
            var line = new TypedTimeline { Name = names[i], Duration = (uint)duration };
            switch (random.Next(6))
            {
                case 0 or 1: line.Loops = true; break;
                case 2: line.Hold = true; break;
                case 3 or 4: line.Next = names[random.Next(names.Count)]; break;
            }
            if (channels.Count != 0 && random.Next(4) == 0) line.Channel = channels[random.Next(channels.Count)];
            var tracks = 1 + random.Next(6);
            for (var n = 0; n < tracks; n++)
                line.Tracks.Add(random.Next(21) switch
                {
                    0 => Track<TlNoSettings<RageClip>, RageClip>(random, duration, false, () => new() { Gain = random.Next(1, 9) }),
                    1 => Track<TlNoSettings<ScoreClip>, ScoreClip>(random, duration, false, () => new() { Points = random.Next(1, 9), Bonus = Number(4) }),
                    2 => Track<TlNoSettings<StanceClip>, StanceClip>(random, duration, false, () => new() { Kind = random.Next(1, 9), Lean = Number(4) }),
                    3 => Track<TlNoSettings<ShieldClip>, ShieldClip>(random, duration, false, () => new() { Strength = random.Next(1, 9), Glow = Number(4) }),
                    4 => Track<TlNoSettings<TrailClip>, TrailClip>(random, duration, false, () => new() { By = random.Next(-4, 5) }),
                    5 => Track<TlNoSettings<HeatClip>, HeatClip>(random, duration, false, () => new() { Rate = Number(3) }),
                    6 => Track<KindPure.WalkTrack, KindPure.WalkClip>(random, duration, true, () => new() { Speed = Number(5), Priority = (byte)random.Next(3) }),
                    7 => Track<KindPure.ArcTrack, KindPure.ArcClip>(random, duration, true, () => new() { Velocity = Number(5) }),
                    8 => Track<KindPure.HitTrack, KindPure.HitClip>(random, duration, true, () => new() { Amount = random.Next(1, 9) }),
                    9 => Track<KindPure.StatTrack, KindPure.StatClip>(random, duration, true, () => new() { Delta = random.Next(-4, 5) }),
                    10 => Track<TlNoSettings<Pack.Force.ForceClip>, Pack.Force.ForceClip>(random, duration, false, () => new() { Direction = Triple(3), Strength = Number(3) }),
                    11 => Track<TlNoSettings<Pack.Stats.HitClip>, Pack.Stats.HitClip>(random, duration, false, () => new() { Amount = random.Next(1, 9) }),
                    12 => Track<TlNoSettings<Pack.Stats.PoisonClip>, Pack.Stats.PoisonClip>(random, duration, false, () => new() { Amount = random.Next(1, 9), Every = random.Next(0, 5) }),
                    13 => Track<TlNoSettings<Pack.Stats.BuffClip>, Pack.Stats.BuffClip>(random, duration, false, () => new() { AttackBonus = random.Next(1, 9) }),
                    14 => Track<TlNoSettings<Pack.Inventory.CraftClip>, Pack.Inventory.CraftClip>(random, duration, false, () => new() { Input = (Pack.Inventory.Item)random.Next(8), InputCount = random.Next(4), Output = (Pack.Inventory.Item)random.Next(8), OutputCount = random.Next(4) }),
                    15 => Track<TlNoSettings<Pack.Motion.MoveClip>, Pack.Motion.MoveClip>(random, duration, false, () => new() { From = Triple(9), To = Triple(9), Priority = random.Next(3) }),
                    16 => Track<TlNoSettings<Pack.Motion.StepClip>, Pack.Motion.StepClip>(random, duration, false, () => new() { By = Triple(9) }),
                    17 => Track<TlNoSettings<Pack.Influence.AuraClip>, Pack.Influence.AuraClip>(random, duration, false, () => new() { Gain = random.Next(1, 9) }),
                    18 => Track<TlNoSettings<LiftClip>, LiftClip>(random, duration, false, () => new() { To = random.Next(-40, 40) }),
                    19 => Track<TlNoSettings<ClimbClip>, ClimbClip>(random, duration, false, () => new() { By = random.Next(-4, 5) }),
                    _ => Track<TlNoSettings<Pack.Motion.SpinClip>, Pack.Motion.SpinClip>(random, duration, false, () => new() { FromYaw = Number(9), ToYaw = Number(9) }),
                });
            for (var n = random.Next(3); n > 0; n--)
                line.Markers.Add(new TypedMarker { Type = typeof(Pack.Inventory.PickupMarker), Tick = (uint)random.Next(duration), Data = Raw(new Pack.Inventory.PickupMarker { Item = (Pack.Inventory.Item)random.Next(8), Count = random.Next(1, 9) }) });
            var tlb = LibraryBake.BakeTyped(line, manifest);
            parts.Add(new LibraryPart { Name = names[i], Tlb = tlb, Kinds = LibraryBake.KindPayload(names[i], tlb, kinds), Next = (ushort)LibraryAssembler.NextOf(tlb) });
        }
        var settings = LibrarySettings.Default;
        settings.ChannelCount = channels.Count;
        settings.StackDepth = 8;
        return LibraryAssembler.Assemble(parts, 60, settings);
    }
}

public sealed class Today : IDisposable
{
    public readonly TimelineWorld World;
    public readonly PlaybackTable Players;
    readonly KindStore _kinds;
    public readonly ArenaView[] Arena;
    public readonly PureView[] Pure;
    public readonly PackView[] Pack;
    public readonly PoseView[] Pose;
    readonly Rage[] _rage;
    readonly Score[] _score;
    readonly Stance[] _stance;
    readonly Shield[] _shield;
    readonly Trail[] _trail;
    readonly Heat[] _heat;
    readonly KindPure.Motion[] _motion;
    readonly KindPure.Health[] _health;
    readonly KindPure.Stamina[] _stamina;
    readonly KindPure.WalkStat[] _walk;
    readonly KindPure.JumpPower[] _jump;
    readonly Pack.Force.Force[] _force;
    readonly Pack.Influence.Emission[] _emission;
    readonly Pack.Inventory.Bag[] _bag;
    readonly Pack.Stats.Health[] _life;
    readonly Pack.Stats.Attack[] _attack;
    readonly Pack.Motion.Tint[] _tint;
    readonly Pack.Motion.Pose[] _pose;
    readonly Height[] _height;

    public Today(byte[] library, int entities, int slots)
    {
        World = new TimelineWorld(library);
        Players = new PlaybackTable(entities, slots);
        _kinds = new KindStore(World, Players);
        Arena = new ArenaView[entities];
        Pure = new PureView[entities];
        Pack = new PackView[entities];
        Pose = new PoseView[entities];
        (_rage, _score, _stance, _shield, _trail, _heat) = (new Rage[entities], new Score[entities], new Stance[entities], new Shield[entities], new Trail[entities], new Heat[entities]);
        (_motion, _health, _stamina, _walk, _jump) = (new KindPure.Motion[entities], new KindPure.Health[entities], new KindPure.Stamina[entities], new KindPure.WalkStat[entities], new KindPure.JumpPower[entities]);
        (_force, _emission, _bag, _life, _attack, _tint, _pose, _height) = (new Pack.Force.Force[entities], new Pack.Influence.Emission[entities], new Pack.Inventory.Bag[entities], new Pack.Stats.Health[entities], new Pack.Stats.Attack[entities], new Pack.Motion.Tint[entities], new Pack.Motion.Pose[entities], new Height[entities]);
    }

    public void Push(int e)
    {
        (_rage[e], _score[e], _stance[e], _shield[e], _trail[e], _heat[e]) = (Arena[e].Rage, Arena[e].Score, Arena[e].Stance, Arena[e].Shield, Arena[e].Trail, Arena[e].Heat);
        (_motion[e], _health[e], _stamina[e], _walk[e], _jump[e]) = (Pure[e].Motion, Pure[e].Health, Pure[e].Stamina, Pure[e].Walk, Pure[e].Jump);
        (_force[e], _emission[e], _bag[e], _life[e], _attack[e], _tint[e], _pose[e], _height[e]) = (Pack[e].Force, Pack[e].Emission, Pack[e].Bag, Pack[e].Health, Pack[e].Attack, Pack[e].Tint, Pose[e].Pose, Pose[e].Height);
    }

    public void Tick()
    {
        World.Tick(Players);
        new Tl.Generated.TlAuto_Tl_OnDemand_Tests { C0_Rage = _rage, C1_Trail = _trail, C2_Heat = _heat, C6_Height = _height, C7_Score = _score, C8_Stance = _stance, C9_Shield = _shield }.Run(World, Players);
        new KindPure.Movement { Motion = _motion, WalkStat = _walk, JumpPower = _jump, Stamina = _stamina }.Run(World, Players);
        new KindPure.Vitals { Health = _health }.Run(World, Players);
        new Tl.Generated.TlAuto_Tl_Pack_Force { C0_Force = _force }.Run(World, Players);
        new Tl.Generated.TlAuto_Tl_Pack_Influence { C0_Emission = _emission }.Run(World, Players);
        new Tl.Generated.TlAuto_Tl_Pack_Inventory { C0_Bag = _bag }.Run(World, Players);
        new Tl.Generated.TlAuto_Tl_Pack_Stats { C0_Health = _life, C1_Attack = _attack }.Run(World, Players);
        new Tl.Generated.TlAuto_Tl_Pack_Motion { C0_Pose = _pose, C1_Tint = _tint }.Run(World, Players);
        for (var e = 0; e < Arena.Length; e++)
        {
            Arena[e] = new() { Rage = _rage[e], Score = _score[e], Stance = _stance[e], Shield = _shield[e], Trail = _trail[e], Heat = _heat[e] };
            Pure[e] = new() { Motion = _motion[e], Health = _health[e], Stamina = _stamina[e], Walk = _walk[e], Jump = _jump[e] };
            Pack[e] = new() { Force = _force[e], Emission = _emission[e], Bag = _bag[e], Health = _life[e], Attack = _attack[e], Tint = _tint[e] };
            Pose[e] = new() { Pose = _pose[e], Height = _height[e] };
        }
    }

    public void Dispose()
    {
        _kinds.Dispose();
        Players.Dispose();
        World.Dispose();
    }
}

public sealed unsafe class Rows<TRow> : IDisposable where TRow : unmanaged, IOnDemandRow
{
    public readonly OnDemandTable<TRow> Table;
    readonly TimelineWorld _world;
    readonly OnDemandLanes _lanes = new() { Items = new() };
    readonly double[] _peak;
    public double Worst;

    public Rows(byte[] library, int entities, int slots, int rewind)
    {
        _world = new TimelineWorld(library);
        Table = new OnDemandTable<TRow>(_world, entities, slots, rewind);
        default(TRow).Lanes(ref _lanes);
        _peak = new double[entities * _lanes.Items.Count];
    }

    public void Reload(byte[] library) => _world.Reload(library);

    public void Watch(int entity, TRow row)
    {
        for (var i = 0; i < _lanes.Items.Count; i++)
        {
            var at = (byte*)&row + _lanes.Items[i].Offset;
            var value = _lanes.Items[i].Shape == OnDemandLanes.Shape.F32 ? *(float*)at : _lanes.Items[i].Shape == OnDemandLanes.Shape.F64 ? *(double*)at : 0;
            ref var peak = ref _peak[entity * _lanes.Items.Count + i];
            peak = Math.Max(peak, Math.Abs(value));
        }
    }

    public string? Differs(int entity, TRow want, TRow got, double roundings)
    {
        for (var i = 0; i < _lanes.Items.Count; i++)
        {
            var (offset, shape) = _lanes.Items[i];
            byte* a = (byte*)&want + offset, b = (byte*)&got + offset;
            double x, y;
            switch (shape)
            {
                case OnDemandLanes.Shape.F32: (x, y) = (*(float*)a, *(float*)b); break;
                case OnDemandLanes.Shape.F64: (x, y) = (*(double*)a, *(double*)b); break;
                case OnDemandLanes.Shape.I32 or OnDemandLanes.Shape.U32 or OnDemandLanes.Shape.Enum32: (x, y) = (*(int*)a, *(int*)b); break;
                case OnDemandLanes.Shape.I16 or OnDemandLanes.Shape.U16 or OnDemandLanes.Shape.Enum16: (x, y) = (*(short*)a, *(short*)b); break;
                case OnDemandLanes.Shape.I64 or OnDemandLanes.Shape.U64 or OnDemandLanes.Shape.Enum64: (x, y) = (*(long*)a, *(long*)b); break;
                default: (x, y) = (*a, *b); break;
            }
            if (x == y) continue;
            if (shape == OnDemandLanes.Shape.F32)
            {
                var used = Math.Abs(x - y) / (_peak[entity * _lanes.Items.Count + i] * Math.Pow(2, -24) * roundings);
                Worst = Math.Max(Worst, used);
                if (used <= 1) continue;
            }
            return $"{typeof(TRow).Name} byte {offset} ({shape}): today {x}, on demand {y}";
        }
        return null;
    }

    public void Dispose()
    {
        Table.Dispose();
        _world.Dispose();
    }
}
