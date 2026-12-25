using System.Diagnostics;
using System.Runtime.InteropServices;
using Tl;

#if FIGHT_FUSED
namespace FightFused;
#else
namespace Fight;
#endif

unsafe struct Columns : IRows
{
    public Animated* Animations;
    public Body* Bodies;
    public Weapon* Weapons;
    public Combo* Combos;
    public Guarded* Guards;
    public Health* Healths;
    public Boons* Blessings;
    public Purse* Purses;
    public Glow* Glows;
    public Heard* Sounds;

    public readonly ref Animated Animated(int fighter) => ref Animations[fighter];
    public readonly ref Body Body(int fighter) => ref Bodies[fighter];
    public readonly ref Weapon Weapon(int fighter) => ref Weapons[fighter];
    public readonly ref Combo Combo(int fighter) => ref Combos[fighter];
    public readonly ref Guarded Guarded(int fighter) => ref Guards[fighter];
    public readonly ref Health Health(int fighter) => ref Healths[fighter];
    public readonly ref Boons Boons(int fighter) => ref Blessings[fighter];
    public readonly ref Purse Purse(int fighter) => ref Purses[fighter];
    public readonly ref Glow Glow(int fighter) => ref Glows[fighter];
    public readonly ref Heard Heard(int fighter) => ref Sounds[fighter];
}

sealed unsafe class FightWorld : IDisposable
{
    const int OrdersPerFighter = 32;

    public readonly int Fighters;
    public readonly TimelineWorld World;
    public readonly PlaybackTable Players;
    public readonly KindStore Kinds;
    public readonly (nint At, int Stride, string Name)[] ColumnList;
    readonly TlWorkers? _workers;
    readonly KindPulses<int> _harm;
    readonly List<nint> _blocks = [];
    Columns _rows;
    Brain _brain;
    Orders _orders;
#if !FIGHT_FUSED
    Events<Cue> _cues;
    Events<Openings> _windows;
#endif

    public int Step { get; set; }
    public IReadOnlyList<nint> Blocks => _blocks;
    public ReadOnlySpan<Order> LastOrders => new(_orders.Items, _orders.Count);
    public ref readonly Tally Tally => ref _brain.Tally;
    public long Dropped => Players.DroppedStarts + Kinds.DroppedPulses;
    public bool Full => _orders.Full;

    public FightWorld(Library library, Shape shape, Options options)
    {
        Fighters = shape.Fighters;
        World = new(library.Bytes);
        Players = new(Fighters, shape.Slots);
        Kinds = new(World, Players) { DenseEnabled = !options.Exact };
        _harm = HarmKind.Pulses(Kinds);
        _workers = options.Workers > 1 ? new(options.Workers) : null;
        _rows = new()
        {
            Animations = Block<Animated>(Fighters), Bodies = Block<Body>(Fighters), Weapons = Block<Weapon>(Fighters), Combos = Block<Combo>(Fighters), Guards = Block<Guarded>(Fighters),
            Healths = Block<Health>(Fighters), Blessings = Block<Boons>(Fighters), Purses = Block<Purse>(Fighters), Glows = Block<Glow>(Fighters), Sounds = Block<Heard>(Fighters),
        };
        _brain = new()
        {
            Fighters = Block<Fighter>(Fighters), Classes = Block<Moves>(library.Classes.Length), ClassCount = library.Classes.Length, Effects = library.Effects,
            Arena = new()
            {
                Fighters = Fighters, BrawlSize = shape.BrawlSize, Heroes = shape.Heroes, PassivesPerHero = shape.PassivesPerHero, PassivesPerFoe = shape.PassivesPerFoe,
                WithoutHitStop = options.WithoutHitStop ? 1 : 0, WithoutSpeed = options.WithoutSpeed ? 1 : 0, WithoutHits = options.WithoutHits ? 1 : 0,
            },
        };
        library.Classes.CopyTo(new Span<Moves>(_brain.Classes, library.Classes.Length));
        _orders = new() { Capacity = Fighters * OrdersPerFighter };
        _orders.Items = Block<Order>(_orders.Capacity);
        ColumnList =
        [
            ((nint)_rows.Animations, sizeof(Animated), "Animated"), ((nint)_rows.Bodies, sizeof(Body), "Body"), ((nint)_rows.Weapons, sizeof(Weapon), "Weapon"), ((nint)_rows.Combos, sizeof(Combo), "Combo"),
            ((nint)_rows.Guards, sizeof(Guarded), "Guarded"), ((nint)_rows.Healths, sizeof(Health), "Health"), ((nint)_rows.Blessings, sizeof(Boons), "Boons"), ((nint)_rows.Purses, sizeof(Purse), "Purse"),
            ((nint)_rows.Glows, sizeof(Glow), "Glow"), ((nint)_rows.Sounds, sizeof(Heard), "Heard"), ((nint)_brain.Fighters, sizeof(Fighter), "Fighter"),
        ];
#if !FIGHT_FUSED
        _cues = new(Fighters);
        _windows = new(Fighters);
#endif
        _brain.Enter(ref _rows, ref _orders);
        Send();
        _orders.Count = 0;
    }

    T* Block<T>(int count) where T : unmanaged
    {
        var bytes = (nuint)Math.Max(64, (long)count * sizeof(T));
        var block = (T*)NativeMemory.AlignedAlloc(bytes, 64);
        NativeMemory.Clear(block, bytes);
        _blocks.Add((nint)block);
        return block;
    }

    public void Run(Span<long> at)
    {
        at[0] = Stopwatch.GetTimestamp();
        _orders.Count = 0;
        _brain.Decide(ref _rows, ref _orders, Step);
        _brain.Resolve(ref _rows, ref _orders);
#if FIGHT_FUSED
        _brain.Clear(ref _rows);
#endif
        at[1] = Stopwatch.GetTimestamp();
        Send();
        at[2] = Stopwatch.GetTimestamp();
        World.Tick(Players, true, _workers);
        at[3] = Stopwatch.GetTimestamp();
        Systems();
#if !FIGHT_FUSED
        var cues = _cues.Drain();
        var windows = _windows.Drain();
#endif
        at[4] = Stopwatch.GetTimestamp();
#if !FIGHT_FUSED
        Listen(cues, windows);
#endif
        _brain.Move(ref _rows);
        at[5] = Stopwatch.GetTimestamp();
        Step++;
    }

    void Send()
    {
        for (var i = 0; i < _orders.Count; i++)
        {
            ref var order = ref _orders.Items[i];
            switch (order.Kind)
            {
                case OrderKind.Start: Players.Start(order.Fighter, (ushort)order.Value, order.At); break;
                case OrderKind.StopAll: Players.StopAll(order.Fighter); break;
                case OrderKind.Reset: Players.Reset(order.Fighter); break;
                case OrderKind.Freeze: Players.PauseChannel(order.Fighter, Brain.Action); break;
                case OrderKind.Unfreeze: Players.ResumeChannel(order.Fighter, Brain.Action); break;
                case OrderKind.Hurry: Players.SetChannelSpeed(order.Fighter, Brain.Action, (ushort)order.Value); break;
                case OrderKind.Harm: _harm.To(order.Fighter, order.Value); break;
            }
        }
    }

#if FIGHT_FUSED
    void Systems()
    {
        var movement = new Movement { Body = new(_rows.Bodies, Fighters) };
        var combat = new Combat { Weapon = new(_rows.Weapons, Fighters), Guarded = new(_rows.Guards, Fighters), Combo = new(_rows.Combos, Fighters) };
        var vitals = new Vitals { Health = new(_rows.Healths, Fighters), Boons = new(_rows.Blessings, Fighters), Purse = new(_rows.Purses, Fighters) };
        var presentation = new Presentation { Animated = new(_rows.Animations, Fighters), Glow = new(_rows.Glows, Fighters), Heard = new(_rows.Sounds, Fighters) };
        if (_workers == null)
        {
            movement.Run(World, Players, true);
            combat.Run(World, Players, true);
            vitals.Run(World, Players, true);
            presentation.Run(World, Players, true);
            return;
        }
        movement.Run(World, Players, true, _workers);
        combat.Run(World, Players, true, _workers);
        vitals.Run(World, Players, true, _workers);
        presentation.Run(World, Players, true, _workers);
    }
#else
    void Systems()
    {
        var all = new Tl.Generated.TlAuto_Kinds
        {
            Animated = new(_rows.Animations, Fighters), Body = new(_rows.Bodies, Fighters), Boons = new(_rows.Blessings, Fighters), Purse = new(_rows.Purses, Fighters),
            Weapon = new(_rows.Weapons, Fighters), Guarded = new(_rows.Guards, Fighters), Glow = new(_rows.Glows, Fighters), Health = new(_rows.Healths, Fighters),
            Heard = new(_rows.Sounds, Fighters), Cue = _cues.Writer, Openings = _windows.Writer,
        };
        if (_workers == null) all.Run(World, Players, true);
        else all.Run(World, Players, true, _workers);
    }

    void Listen(ReadOnlySpan<EventRecord<Cue>> cues, ReadOnlySpan<EventRecord<Openings>> windows)
    {
        for (var e = 0; e < Fighters; e++)
            if (_brain.Fighters[e].Frozen == 0) _rows.Combos[e] = default;
        foreach (ref readonly var window in windows) _rows.Combos[window.Entity.Index].Open = window.Value;
        foreach (ref readonly var cue in cues)
        {
            ref var heard = ref _rows.Sounds[cue.Entity.Index];
            heard.Count++;
            heard.Sum += cue.Value.Sound * 31 + cue.Value.Effect * 7 + cue.Value.Socket;
            heard.Shake += cue.Value.Shake;
        }
    }
#endif

    public bool SameOrders(FightWorld other)
    {
        if (_orders.Count != other._orders.Count) return false;
        for (var i = 0; i < _orders.Count; i++)
        {
            Order mine = _orders.Items[i], its = other._orders.Items[i];
            if (mine.Fighter != its.Fighter || mine.Value != its.Value || mine.At != its.At || mine.Kind != its.Kind) return false;
        }
        return true;
    }

    public ulong Hash()
    {
        var hash = 14695981039346656037ul;
        foreach (var (at, stride, _) in ColumnList)
            for (var i = 0L; i < (long)stride * Fighters; i++) hash = (hash ^ ((byte*)at)[i]) * 1099511628211;
        return hash;
    }

    public string Show(int column, int fighter)
    {
        var (at, stride, _) = ColumnList[column];
        return string.Join(',', new ReadOnlySpan<int>((byte*)at + (nint)stride * fighter, stride / 4).ToArray());
    }

    public uint HashOf(int column)
    {
        var (at, stride, _) = ColumnList[column];
        var hash = 2166136261u;
        for (var i = 0L; i < (long)stride * Fighters; i++) hash = (hash ^ ((byte*)at)[i]) * 16777619;
        return hash;
    }

    public string? Differs(FightWorld other)
    {
        for (var c = 0; c < ColumnList.Length; c++)
        {
            var (at, stride, name) = ColumnList[c];
            var mine = new ReadOnlySpan<byte>((void*)at, stride * Fighters);
            var its = new ReadOnlySpan<byte>((void*)other.ColumnList[c].At, stride * Fighters);
            var same = mine.CommonPrefixLength(its);
            if (same != mine.Length) return $"{name} of fighter {same / stride}, byte {same % stride}, after step {Step}";
        }
        return null;
    }

    public void Dispose()
    {
#if !FIGHT_FUSED
        _cues.Dispose();
        _windows.Dispose();
#endif
        _workers?.Dispose();
        Kinds.Dispose();
        Players.Dispose();
        World.Dispose();
        foreach (var block in _blocks) NativeMemory.AlignedFree((void*)block);
    }
}
