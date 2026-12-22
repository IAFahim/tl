using System.Runtime.InteropServices;
using KindPure;
using Tl;

namespace EventDriven;

public interface IArm : IDisposable
{
    void Start(int entity, ushort timeline, int at);
    void Stop(int entity, ushort timeline);
    void Pause(int entity, ushort timeline);
    void Resume(int entity, ushort timeline);
    void Seek(int entity, ushort timeline, int tick);
    void Reverse(int entity, ushort timeline, bool reverse);
    void Step(TlWorkers? workers, bool forward = true);
    int TickOf(int entity, int slot, out ushort timeline);
    bool HasRoom(int entity);
    PureColumns Columns { get; }
}

public sealed unsafe class Columns : IDisposable
{
    public readonly PureColumns View;

    public Columns(int entities, bool varied)
    {
        View = new PureColumns
        {
            Motion = Native.Zeroed<Motion>(entities + 63), WalkStat = Native.Zeroed<WalkStat>(entities + 63), JumpPower = Native.Zeroed<JumpPower>(entities + 63),
            Stamina = Native.Zeroed<Stamina>(entities + 63), Health = Native.Zeroed<Health>(entities + 63),
        };
        for (var e = 0; e < entities; e++)
        {
            View.WalkStat[e].Value = varied ? 0.5f + e % 7 * 0.13f : 1f;
            View.JumpPower[e].Value = varied ? 0.7f + e % 11 * 0.09f : 1f;
            View.Health[e].Value = 1_000_000;
        }
    }

    public void Dispose()
    {
        NativeMemory.Free(View.Motion);
        NativeMemory.Free(View.WalkStat);
        NativeMemory.Free(View.JumpPower);
        NativeMemory.Free(View.Stamina);
        NativeMemory.Free(View.Health);
    }
}

public sealed unsafe class TodayArm : IArm
{
    readonly TimelineWorld _world;
    readonly PlaybackTable _players;
    readonly KindStore _store;
    readonly Columns _columns;
    readonly int _entities;
    static readonly string[] Kinds = [typeof(Damage).FullName!, typeof(Lift).FullName!, typeof(Locomotion).FullName!, typeof(StatChange).FullName!];

    public TodayArm(byte[] library, int entities, int slots, bool varied)
    {
        _entities = entities;
        _world = new TimelineWorld(library);
        _players = new PlaybackTable(entities, slots);
        var reach = new ulong[entities];
        Array.Fill(reach, (1ul << Kinds.Length) - 1);
        _store = new KindStore(_world, _players, Kinds, reach);
        _columns = new Columns(entities, varied);
    }

    public PureColumns Columns => _columns.View;
    public void Start(int entity, ushort timeline, int at) => _players.Start(entity, timeline, (ushort)at);
    public bool HasRoom(int entity) => true;
    public void Stop(int entity, ushort timeline) => _players.Stop(entity, timeline);
    public void Pause(int entity, ushort timeline) => _players.Pause(entity, timeline);
    public void Resume(int entity, ushort timeline) => _players.Resume(entity, timeline);
    public void Seek(int entity, ushort timeline, int tick) => _players.Seek(entity, timeline, (ushort)tick);
    public void Reverse(int entity, ushort timeline, bool reverse) => _players.Reverse(entity, timeline, reverse);

    public void Step(TlWorkers? workers, bool forward = true)
    {
        _world.Tick(_players, forward, workers);
        var c = _columns.View;
        var movement = new Movement
        {
            Motion = new Span<Motion>(c.Motion, _entities), WalkStat = new ReadOnlySpan<WalkStat>(c.WalkStat, _entities),
            JumpPower = new ReadOnlySpan<JumpPower>(c.JumpPower, _entities), Stamina = new Span<Stamina>(c.Stamina, _entities),
        };
        var vitals = new Vitals { Health = new Span<Health>(c.Health, _entities) };
        if (workers is null) { movement.Run(_world, _players, forward); vitals.Run(_world, _players, forward); }
        else { movement.Run(_world, _players, forward, workers); vitals.Run(_world, _players, forward, workers); }
    }

    public int TickOf(int entity, int slot, out ushort timeline)
    {
        var view = _players.View;
        timeline = 0;
        if (slot >= view.CountOf(entity)) return -1;
        var playback = *view.SlotOf(entity, slot);
        if (playback.Timeline == 0 || (playback.Flags & PlaybackFlags.Stopping) != 0) return -1;
        timeline = playback.Timeline;
        return playback.Tick;
    }

    public void Dispose()
    {
        _store.Dispose();
        _players.Dispose();
        _world.Dispose();
        _columns.Dispose();
    }
}

public sealed class EdgeArm<TSum> : IArm where TSum : unmanaged, System.Numerics.INumber<TSum>
{
    public readonly EdgeSchedule<PureHeld<TSum>> Schedule;
    readonly Columns _columns;

    public EdgeArm(PureTables<TSum> tables, int entities, int slots, int tileShift, bool varied)
    {
        _columns = new Columns(entities, varied);
        Schedule = new EdgeSchedule<PureHeld<TSum>>(entities, slots, tileShift, tables.Lanes, tables.EdgeSets, new PureHeld<TSum>(entities, tables, _columns.View));
    }

    public PureColumns Columns => _columns.View;
    public void Start(int entity, ushort timeline, int at) => Schedule.Start(entity, timeline, at);
    public bool HasRoom(int entity) => Schedule.HasRoom(entity);
    public void Stop(int entity, ushort timeline) => Schedule.Stop(entity, timeline);
    public void Pause(int entity, ushort timeline) => Schedule.Pause(entity, timeline);
    public void Resume(int entity, ushort timeline) => Schedule.Resume(entity, timeline);
    public void Seek(int entity, ushort timeline, int tick) => Schedule.Seek(entity, timeline, tick);
    public void Reverse(int entity, ushort timeline, bool reverse) => Schedule.Reverse(entity, timeline, reverse);
    public void Step(TlWorkers? workers, bool forward = true) => Schedule.Step(workers, forward);
    public int TickOf(int entity, int slot, out ushort timeline) => Schedule.TickOf(entity, slot, out timeline);

    public void Dispose()
    {
        Schedule.Held.Dispose();
        Schedule.Dispose();
        _columns.Dispose();
    }
}
