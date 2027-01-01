using System;
using System.Collections.Generic;
using System.Linq;
using PackGame;
using Tl.Systems.Tests;
using Tl.Unity;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;

public sealed unsafe class CrossUnityHost : ICrossHost
{
    readonly World _world;
    TlLibrary _library;
    readonly SystemHandle _tick, _kinds;
    readonly Entity[] _rows;
    readonly KindRegistry _registry = KindRegistry.Discover();
    readonly EntityQuery _step;
    EntityManager Entities => _world.EntityManager;

    public CrossUnityHost(byte[] library, int rows, bool handovers)
    {
        _world = new World("Cross");
        _library = TlLibrary.FromBytes(library);
        _library.Publish(Entities);
        _tick = _world.CreateSystem<TimelineKindTickSystem>();
        _kinds = _world.CreateSystem<TlKindSystem<global::Tl.Generated.TlAuto_Tl_Unity_PackedRows_Tests_Jobs>>();
        _step = Entities.CreateEntityQuery(typeof(TimelineStep));
        if (handovers) Entities.CreateEntity(typeof(TlKeepHandovers));
        var types = new List<ComponentType> { typeof(Tl.Unity.Playback), typeof(PlaybackSideState), typeof(PlaybackCrossing), typeof(DeferredKindPulse), typeof(KindEntryProvenance), typeof(TimelineRequest), typeof(TimelinePlaying), typeof(TimelineHorizon),
            typeof(Stat), typeof(Sums), typeof(Lanes), typeof(Floats), typeof(Pulsed), typeof(Both), typeof(Odd), typeof(Pulled), typeof(Rules), typeof(Ledger), typeof(Debt), typeof(Tuned), typeof(Chimed), typeof(Mixed), typeof(Purse), typeof(Heading), typeof(Armed),
            typeof(TimelineEvent<Hum>), typeof(TimelineEvent<Ding>), typeof(TimelineEvent<Tune>) };
        for (var k = 0; k < _registry.Count; k++)
        {
            var kind = _registry[k];
            if (!kind.Name.StartsWith("PackGame.") && !kind.Name.StartsWith("Tl.Derived.")) continue;
            types.Add(ComponentType.ReadWrite(kind.Entry));
            types.Add(ComponentType.ReadWrite(kind.Active));
            types.Add(ComponentType.ReadWrite(kind.Enabled));
        }
        _rows = new Entity[rows];
        for (var e = 0; e < rows; e++)
        {
            _rows[e] = Entities.CreateEntity(types.ToArray());
            Entities.SetComponentEnabled<TimelinePlaying>(_rows[e], false);
            for (var k = 0; k < _registry.Count; k++)
                if (types.Contains(ComponentType.ReadWrite(_registry[k].Active))) Entities.SetComponentEnabled(_rows[e], ComponentType.ReadWrite(_registry[k].Active), false);
            Entities.SetComponentData(_rows[e], new Rules { Scale = 1 + e % 3, Offset = e % 5 });
            Entities.SetComponentData(_rows[e], new Stat { Value = e & 7 });
        }
    }

    TimelineLibrary Library()
    {
        using var query = Entities.CreateEntityQuery(typeof(TimelineLibrary));
        return query.GetSingleton<TimelineLibrary>();
    }

    public void Send(in PackAct act)
    {
        var id = (ushort)act.A;
        var at = (ushort)act.B;
        var channel = (byte)act.A;
        if (act.Op == PackOp.Pulse)
        {
            Pulse(act.Entity, act.A, act.B, act.Key != 0);
            return;
        }
        if (act.Op == PackOp.Enable)
        {
            var index = Library().Kinds;
            if (act.A >= index.KindCount) return;
            for (var k = 0; k < _registry.Count; k++)
                if (!CrossRules.SharesATable(_registry[k].Name) && index.KindOf(KindIndex.IdOf(_registry[k].Name)) == act.A) Entities.SetComponentEnabled(_rows[act.Entity], ComponentType.ReadWrite(_registry[k].Enabled), act.B != 0);
            return;
        }
        var slot = act.Via ? act.B & 3 : -1;
        var request = act.Op switch
        {
            PackOp.Start => TimelineRequest.Start(slot, id, at, act.Key),
            PackOp.Stop => TimelineRequest.Stop(slot, id),
            PackOp.StopInstance => TimelineRequest.StopInstance(slot, act.Key),
            PackOp.StopChannel => TimelineRequest.StopChannel(slot, channel),
            PackOp.StopAll => TimelineRequest.StopAll(slot),
            PackOp.Pause => TimelineRequest.Pause(slot, id),
            PackOp.Resume => TimelineRequest.Resume(slot, id),
            PackOp.Seek => TimelineRequest.Seek(slot, id, at),
            PackOp.Reverse => TimelineRequest.Reverse(slot, id, at != 0),
            PackOp.PauseChannel => TimelineRequest.PauseChannel(slot, channel),
            PackOp.ResumeChannel => TimelineRequest.ResumeChannel(slot, channel),
            PackOp.SeekChannel => TimelineRequest.SeekChannel(slot, channel, at),
            PackOp.ReverseChannel => TimelineRequest.ReverseChannel(slot, channel, at != 0),
            PackOp.Speed => TimelineRequest.SetSpeed(slot, id, at),
            PackOp.SpeedChannel => TimelineRequest.SetChannelSpeed(slot, channel, at),
            PackOp.Reset => TimelineRequest.Reset(slot),
            _ => throw new InvalidOperationException(act.ToString()),
        };
        Entities.GetBuffer<TimelineRequest>(_rows[act.Entity]).Add(request);
    }

    void To<T>(int entity, string kind, T value) where T : unmanaged
    {
        var sender = Entities.GetComponentData<TimelineKindTick>(_tick).BeginPulses(1);
        var writer = sender.Writer;
        writer.Begin(0);
        new Tl.Unity.KindPulses<T>(writer, KindIndex.IdOf(kind)).To(_rows[entity], value);
        writer.End();
    }

    void Pulse(int entity, int kind, int value, bool folded)
    {
        var name = folded ? "PackGame.PulseSum" : CrossRules.PulseOf(kind);
        if (folded || kind < PackScript.IntPulses.Length) To(entity, name, value);
        else if (kind < PackScript.IntPulses.Length + PackScript.FloatPulses.Length) To(entity, name, value * 0.1f);
        else if (name.EndsWith("Pick", StringComparison.Ordinal)) To(entity, name, new Choice { Value = value, Priority = (short)(value & 3) });
        else if (name.EndsWith("Purse", StringComparison.Ordinal)) To(entity, name, new Purse { Gold = value, Weight = value * 0.3f });
        else To(entity, name, new Heading { Angle = value * 0.7f, Mode = value });
    }

    public void Tick(bool forward)
    {
        _step.SetSingleton(new TimelineStep { Forward = forward });
        _tick.Update(_world.Unmanaged);
        Entities.CompleteAllTrackedJobs();
    }

    public void Run(bool forward)
    {
        _kinds.Update(_world.Unmanaged);
        Entities.CompleteAllTrackedJobs();
    }

    byte[] Bytes<T>() where T : unmanaged, IComponentData
    {
        var bytes = new byte[_rows.Length * sizeof(T)];
        fixed (byte* to = bytes) for (var e = 0; e < _rows.Length; e++) ((T*)to)[e] = Entities.GetComponentData<T>(_rows[e]);
        return bytes;
    }

    public byte[] Column(int index) => index switch
    {
        0 => Bytes<Stat>(), 1 => Bytes<Sums>(), 2 => Bytes<Lanes>(), 3 => Bytes<Floats>(), 4 => Bytes<Pulsed>(), 5 => Bytes<Both>(), 6 => Bytes<Odd>(), 7 => Bytes<Pulled>(), 8 => Bytes<Ledger>(),
        9 => Bytes<Debt>(), 10 => Bytes<Tuned>(), 11 => Bytes<Chimed>(), 12 => Bytes<Mixed>(), 13 => Bytes<Purse>(), 14 => Bytes<Heading>(), 15 => Bytes<Armed>(), _ => null,
    };

    public int Slots(int row, ulong[] words)
    {
        fixed (ulong* to = words) return TimelineTicks.Read(Entities, _rows[row], (Tl.Playback*)to, words.Length);
    }

    public ulong SlotHash(int row)
    {
        var slots = stackalloc Tl.Playback[256];
        var n = TimelineTicks.Read(Entities, _rows[row], slots, 256);
        var hash = Tl.TlStateHash.Begin();
        TimelineSlots.Hash(ref hash, Entities, _rows[row], slots, n);
        return hash.Value;
    }

    void Hear<T>(List<Heard> all) where T : unmanaged
    {
        for (var e = 0; e < _rows.Length; e++)
        {
            var buffer = Entities.GetBuffer<TimelineEvent<T>>(_rows[e], true);
            for (var i = 0; i < buffer.Length; i++)
            {
                var value = buffer[i].Record.Value;
                all.Add(new Heard(e, buffer[i].Record.Slot, typeof(T).Name, Convert.ToHexString(new ReadOnlySpan<byte>(&value, sizeof(T)))));
            }
        }
    }

    public List<Heard> Events()
    {
        var all = new List<Heard>();
        Hear<Hum>(all);
        Hear<Ding>(all);
        Hear<Tune>(all);
        return all;
    }

    public (long Pulses, long Starts) Dropped
    {
        get
        {
            var tick = Entities.GetComponentData<TimelineKindTick>(_tick);
            return (tick.DroppedPulses, tick.DroppedStarts);
        }
    }

    public void Reload(byte[] library)
    {
        var next = TlLibrary.FromBytes(library);
        next.Publish(Entities);
        _library.Dispose();
        _library = next;
    }

    public void Dispose()
    {
        _world.Dispose();
        _library.Dispose();
    }
}
