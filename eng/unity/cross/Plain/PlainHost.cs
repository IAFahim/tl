using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using PackGame;
using Tl;
using Tl.Systems.Tests;

public sealed unsafe class CrossPlainHost : ICrossHost
{
    readonly TimelineWorld _world;
    readonly PlaybackTable _players;
    readonly KindStore _kinds;
    readonly Events<Hum> _hums = new(16);
    readonly Events<Ding> _dings = new(16);
    readonly Events<Tune> _tunes = new(16);

    public CrossPlainHost(byte[] library, int rows, int slots, bool handovers)
    {
        _world = new TimelineWorld(library);
        _players = new PlaybackTable(rows, slots) { KeepHandovers = handovers };
        _kinds = new KindStore(_world, _players);
        var rules = _kinds.Column<Rules>();
        var stat = _kinds.Column<Stat>();
        for (var e = 0; e < rows; e++)
        {
            rules[e] = new Rules { Scale = 1 + e % 3, Offset = e % 5 };
            stat[e].Value = e & 7;
        }
    }

    public void Send(in PackAct act)
    {
        var e = act.Entity;
        var id = (ushort)act.A;
        var at = (ushort)act.B;
        var channel = (byte)act.A;
        if (act.Op == PackOp.Pulse)
        {
            Pulse(e, act.A, act.B, act.Key != 0);
            return;
        }
        if (act.Op == PackOp.Enable)
        {
            _kinds.Sync(_world);
            if (act.A < _kinds.KindCount && _kinds.Table(act.A) != null && !CrossRules.SharesATable(_kinds.NameOf(act.A))) _kinds.Table(act.A)->SetEnabled(e, act.B != 0);
            return;
        }
        if (act.Via)
        {
            var requests = _world.Requests(_players).For(e, act.B & 3);
            switch (act.Op)
            {
                case PackOp.Start: requests.Start(id, at, act.Key); return;
                case PackOp.Stop: requests.Stop(id); return;
                case PackOp.StopInstance: requests.StopInstance(act.Key); return;
                case PackOp.StopChannel: requests.StopChannel(channel); return;
                case PackOp.StopAll: requests.StopAll(); return;
                case PackOp.Pause: requests.Pause(id); return;
                case PackOp.Resume: requests.Resume(id); return;
                case PackOp.Seek: requests.Seek(id, at); return;
                case PackOp.Reverse: requests.Reverse(id, at != 0); return;
                case PackOp.PauseChannel: requests.PauseChannel(channel); return;
                case PackOp.ResumeChannel: requests.ResumeChannel(channel); return;
                case PackOp.SeekChannel: requests.SeekChannel(channel, at); return;
                case PackOp.ReverseChannel: requests.ReverseChannel(channel, at != 0); return;
                case PackOp.Speed: requests.SetSpeed(id, at); return;
                case PackOp.SpeedChannel: requests.SetChannelSpeed(channel, at); return;
                case PackOp.Reset: requests.Reset(); return;
            }
        }
        switch (act.Op)
        {
            case PackOp.Start: _players.Start(e, id, at, act.Key); return;
            case PackOp.Stop: _players.Stop(e, id); return;
            case PackOp.StopInstance: _players.StopInstance(e, act.Key); return;
            case PackOp.StopChannel: _players.StopChannel(e, channel); return;
            case PackOp.StopAll: _players.StopAll(e); return;
            case PackOp.Pause: _players.Pause(e, id); return;
            case PackOp.Resume: _players.Resume(e, id); return;
            case PackOp.Seek: _players.Seek(e, id, at); return;
            case PackOp.Reverse: _players.Reverse(e, id, at != 0); return;
            case PackOp.PauseChannel: _players.PauseChannel(e, channel); return;
            case PackOp.ResumeChannel: _players.ResumeChannel(e, channel); return;
            case PackOp.SeekChannel: _players.SeekChannel(e, channel, at); return;
            case PackOp.ReverseChannel: _players.ReverseChannel(e, channel, at != 0); return;
            case PackOp.Speed: _players.SetSpeed(e, id, at); return;
            case PackOp.SpeedChannel: _players.SetChannelSpeed(e, channel, at); return;
            case PackOp.Reset: _players.Reset(e); return;
            default: throw new InvalidOperationException(act.ToString());
        }
    }

    void Pulse(int entity, int kind, int value, bool folded)
    {
        _kinds.Sync(_world);
        var name = folded ? "PackGame.PulseSum" : CrossRules.PulseOf(kind);
        if (_kinds.IndexOf(name) < 0) return;
        if (folded) _kinds.Pulses<int, AddInts>(name).To(entity, value);
        else if (kind < PackScript.IntPulses.Length) _kinds.Pulses<int>(name).To(entity, value);
        else if (kind < PackScript.IntPulses.Length + PackScript.FloatPulses.Length) _kinds.Pulses<float>(name).To(entity, value * 0.1f);
        else if (name.EndsWith("Pick", StringComparison.Ordinal)) _kinds.Pulses<Choice>(name).To(entity, new Choice { Value = value, Priority = (short)(value & 3) });
        else if (name.EndsWith("Purse", StringComparison.Ordinal)) _kinds.Pulses<Purse>(name).To(entity, new Purse { Gold = value, Weight = value * 0.3f });
        else _kinds.Pulses<Heading>(name).To(entity, new Heading { Angle = value * 0.7f, Mode = value });
    }

    public void Tick(bool forward) => _world.Tick(_players, forward);

    public void Run(bool forward) => new Tl.Generated.TlAuto_CrossPlain { Hum = _hums.Writer, Ding = _dings.Writer, Tune = _tunes.Writer }.Run(_world, _players, forward);

    public void Reload(byte[] library) => _world.Reload(library);

    byte[] Bytes<T>() where T : unmanaged => MemoryMarshal.AsBytes(_kinds.Column<T>()).ToArray();

    public byte[] Column(int index) => index switch
    {
        0 => Bytes<Stat>(), 1 => Bytes<Sums>(), 2 => Bytes<Lanes>(), 3 => Bytes<Floats>(), 4 => Bytes<Pulsed>(), 5 => Bytes<Both>(), 6 => Bytes<Odd>(), 7 => Bytes<Pulled>(), 8 => Bytes<Ledger>(),
        9 => Bytes<Debt>(), 10 => Bytes<Tuned>(), 11 => Bytes<Chimed>(), 12 => Bytes<Mixed>(), 13 => Bytes<Purse>(), 14 => Bytes<Heading>(), 15 => Bytes<Armed>(), _ => null,
    };

    public int Slots(int row, ulong[] words)
    {
        var view = _players.View;
        var count = view.SlotCountOf(row);
        for (var i = 0; i < count; i++) words[i] = *(ulong*)view.SlotOf(row, i);
        return count;
    }

    public ulong SlotHash(int row)
    {
        var view = _players.View;
        var hash = TlStateHash.Begin();
        hash.Slots(in view, _players, row);
        return hash.Value;
    }

    static void Hear<T>(List<Heard> all, Events<T> events) where T : unmanaged
    {
        foreach (var record in events.Drain())
        {
            var value = record.Value;
            all.Add(new Heard(record.Entity.Index, record.Slot, typeof(T).Name, Convert.ToHexString(new ReadOnlySpan<byte>(&value, sizeof(T)))));
        }
    }

    public List<Heard> Events()
    {
        var all = new List<Heard>();
        Hear(all, _hums);
        Hear(all, _dings);
        Hear(all, _tunes);
        return all;
    }

    public (long Pulses, long Starts) Dropped => (_kinds.DroppedPulses, _players.DroppedStarts);

    public void Dispose()
    {
        _kinds.Dispose();
        _players.Dispose();
        _world.Dispose();
        _hums.Dispose();
        _dings.Dispose();
        _tunes.Dispose();
    }
}
