using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using PackGame;
using Tl;
using Tl.Systems.Tests;

public static unsafe partial class PackStressHost
{
    sealed class Column(string name, byte* at, int stride, Type type, Array values)
    {
        public readonly Array Values = values;
        public readonly string Name = name;
        public readonly byte* At = at;
        public readonly int Stride = stride;
        public readonly Type Type = type;
    }

    sealed class Arm : IDisposable
    {
        public readonly string Name;
        public readonly TimelineWorld World;
        public readonly PlaybackTable Players;
        public readonly KindStore Kinds;
        public readonly ParamTable? Params;
        public readonly TlWorkers? Workers;
        public readonly List<Column> Columns = new();
        public readonly PlaybackImage Image = new();
        public readonly PlaybackImage Glance = new();
        public readonly Events<Hum> Hums = new(16);
        public readonly Events<Ding> Dings = new(16);
        public readonly Events<Tune> Tunes = new(16);
        readonly List<byte[]> _saved = new();
        readonly int _rows;
        readonly Sums[] _sums;
        readonly Stat[] _stat;
        readonly Lanes[] _lanes;
        readonly Floats[] _floats;
        readonly Pulsed[] _pulsed;
        readonly Both[] _both;
        readonly Odd[] _odd;
        readonly Pulled[] _pulled;
        readonly Debt[] _debt;
        readonly Tuned[] _tuned;
        readonly Chimed[] _chimed;
        readonly Mixed[] _mixed;
        readonly Purse[] _purse;
        readonly Heading[] _heading;
        readonly Armed[] _armed;
        readonly Ledger[] _ledger;
        readonly KindPulses<int>[] _ints;
        readonly KindPulses<float>[] _rises;
        readonly KindPulses<Choice> _prize;
        readonly KindPulses<Purse> _gift;
        readonly KindPulses<Heading> _turn;
        readonly KindPulses<int, AddInts> _folded;

        public Arm(string name, byte[] library, PackScript script, int workers, Action<KindStore> set)
        {
            Name = name;
            var rows = _rows = script.Rows;
            World = new TimelineWorld(library);
            Players = new PlaybackTable(rows, script.Slots) { KeepHandovers = (script.Seed & 2) == 0 };
            Kinds = script.Reach == 0 ? new KindStore(World, Players) : Reaching(script);
            set(Kinds);
            Workers = workers > 0 ? new TlWorkers(workers) : null;
            if (World.ParamCount > 0)
            {
                ushort amount = (ushort)World.ParamOf("amount"), height = (ushort)World.ParamOf("height"), back = (ushort)World.ParamOf("back");
                Params = new ParamTable(World.ParamCount, 3, rows);
                Params.AddLayout([amount, height, back]);
                Params.AddLayout([height]);
                Params.AddLayout([back, amount]);
                Players.Params = Params.Rows;
            }
            _sums = Make<Sums>(rows);
            _stat = Make<Stat>(rows);
            _lanes = Make<Lanes>(rows);
            _floats = Make<Floats>(rows);
            _pulsed = Make<Pulsed>(rows);
            _both = Make<Both>(rows);
            _odd = Make<Odd>(rows);
            _pulled = Make<Pulled>(rows);
            _debt = Make<Debt>(rows);
            _tuned = Make<Tuned>(rows);
            _chimed = Make<Chimed>(rows);
            _mixed = Make<Mixed>(rows);
            _purse = Make<Purse>(rows);
            _heading = Make<Heading>(rows);
            _armed = Make<Armed>(rows);
            _ledger = Make<Ledger>(1);
            _ints = new KindPulses<int>[PackScript.IntPulses.Length];
            for (var i = 0; i < _ints.Length; i++) _ints[i] = Kinds.Pulses<int>("PackGame." + PackScript.IntPulses[i]);
            _rises = new KindPulses<float>[PackScript.FloatPulses.Length];
            for (var i = 0; i < _rises.Length; i++) _rises[i] = Kinds.Pulses<float>("PackGame." + PackScript.FloatPulses[i]);
            _prize = Kinds.Pulses<Choice>("PackGame.PulsePick");
            _gift = Kinds.Pulses<Purse>("Tl.Derived.Sum_PackGame_Purse");
            _turn = Kinds.Pulses<Heading>("Tl.Derived.Set_PackGame_Heading");
            _folded = Kinds.Pulses<int, AddInts>("PackGame.PulseSum");
        }

        KindStore Reaching(PackScript script)
        {
            string[] names;
            using (var players = new PlaybackTable(1, 1))
            using (var kinds = new KindStore(World, players))
            {
                names = new string[kinds.KindCount];
                for (var k = 0; k < names.Length; k++) names[k] = kinds.NameOf(k);
            }
            var reach = new ulong[script.Rows];
            var state = (uint)script.Reach * 0x9E3779B9u | 1;
            for (var e = 0; e < reach.Length; e++)
                for (var k = 0; k < names.Length; k++)
                {
                    state ^= state << 13;
                    state ^= state >> 17;
                    state ^= state << 5;
                    if (state % 16 != 0 || e % 3 == 0) reach[e] |= 1ul << k;
                }
            return new KindStore(World, Players, names, reach);
        }

        T[] Make<T>(int rows) where T : unmanaged
        {
            var values = GC.AllocateArray<T>(rows, true);
            Columns.Add(new Column(typeof(T).Name, (byte*)Unsafe.AsPointer(ref values[0]), sizeof(T), typeof(T), values));
            return values;
        }

        int Length(Column column) => column.Stride * (column.Type == typeof(Ledger) ? 1 : _rows);

        public void Save()
        {
            Players.Save(Image);
            for (var i = 0; i < Columns.Count; i++)
            {
                if (_saved.Count == i) _saved.Add(new byte[Length(Columns[i])]);
                new ReadOnlySpan<byte>(Columns[i].At, _saved[i].Length).CopyTo(_saved[i]);
            }
        }

        public void Restore()
        {
            Players.Restore(Image);
            for (var i = 0; i < Columns.Count; i++) _saved[i].CopyTo(new Span<byte>(Columns[i].At, _saved[i].Length));
        }

        public void Enable(int entity, int kind, bool value)
        {
            Kinds.Sync(World);
            var table = Kinds.Table(kind);
            if (table == null) return;
            int first = 0, end = table->Rows;
            while (first < end)
            {
                var middle = (first + end) / 2;
                if (table->EntityOf(middle) < entity) first = middle + 1;
                else end = middle;
            }
            if (first < table->Rows && table->EntityOf(first) == entity) table->SetEnabled(first, value);
        }

        public void Pulse(int entity, int kind, int value, bool folded)
        {
            if (folded) { _folded.To(entity, value); return; }
            if (kind < _ints.Length) { _ints[kind].To(entity, value); return; }
            kind -= _ints.Length;
            if (kind < _rises.Length) { _rises[kind].To(entity, value * 0.1f); return; }
            kind -= _rises.Length;
            if (kind == 0) _prize.To(entity, new Choice { Value = value, Priority = (short)(value & 3) });
            else if (kind == 1) _gift.To(entity, new Purse { Gold = value, Weight = value * 0.3f });
            else _turn.To(entity, new Heading { Angle = value * 0.7f, Mode = value });
        }

        public void Discard()
        {
            Hums.Drain();
            Dings.Drain();
            Tunes.Drain();
        }

        public void Run(int system, bool forward, int rows, int step)
        {
            switch (system)
            {
                case 0:
                {
                    var run = new SumSystem { Sums = _sums.AsSpan(0, rows), Stat = _stat.AsSpan(0, rows) };
                    if (Workers == null) run.Run(World, Players, forward);
                    else run.Run(World, Players, forward, Workers);
                    return;
                }
                case 1:
                {
                    var run = new LaneSystem { Lanes = _lanes.AsSpan(0, rows), Stat = _stat.AsSpan(0, rows) };
                    if (Workers == null) run.Run(World, Players, forward);
                    else run.Run(World, Players, forward, Workers);
                    return;
                }
                case 2:
                {
                    var run = new FloatSystem { Floats = _floats.AsSpan(0, rows) };
                    if (Workers == null) run.Run(World, Players, forward);
                    else run.Run(World, Players, forward, Workers);
                    return;
                }
                case 3:
                {
                    var run = new PulseSystem { Pulsed = _pulsed.AsSpan(0, rows) };
                    if (Workers == null) run.Run(World, Players, forward);
                    else run.Run(World, Players, forward, Workers);
                    return;
                }
                case 4:
                {
                    var run = new BothSystem { Both = _both.AsSpan(0, rows) };
                    if (Workers == null) run.Run(World, Players, forward);
                    else run.Run(World, Players, forward, Workers);
                    return;
                }
                case 5:
                {
                    var run = new OddSystem { Odd = _odd.AsSpan(0, rows) };
                    if (Workers == null) run.Run(World, Players, forward);
                    else run.Run(World, Players, forward, Workers);
                    return;
                }
                case 6:
                {
                    var run = new PullSystem { Pulled = _pulled.AsSpan(0, rows), Stat = _stat.AsSpan(0, rows), Rules = new Rules { Scale = 1 + step % 3, Offset = step % 5 } };
                    if (Workers == null) run.Run(World, Players, forward);
                    else run.Run(World, Players, forward, Workers);
                    return;
                }
                case 7:
                {
                    var run = new DebtSystem { Debt = _debt.AsSpan(0, rows), Ledger = _ledger[0] };
                    run.Run(World, Players, forward);
                    _ledger[0] = run.Ledger;
                    return;
                }
                case 8:
                {
                    var run = new TunedSystem { Tuned = _tuned.AsSpan(0, rows), Tunes = Tunes.Writer };
                    if (Workers == null) run.Run(World, Players, forward);
                    else run.Run(World, Players, forward, Workers);
                    return;
                }
                case 9:
                {
                    var run = new ChimeSystem { Chimed = _chimed.AsSpan(0, rows), Hums = Hums.Writer, Dings = Dings.Writer };
                    if (Workers == null) run.Run(World, Players, forward);
                    else run.Run(World, Players, forward, Workers);
                    return;
                }
                case 10:
                {
                    var run = new MixSystem { Mixed = _mixed.AsSpan(0, rows) };
                    if (Workers == null) run.Run(World, Players, forward);
                    else run.Run(World, Players, forward, Workers);
                    return;
                }
                default:
                {
                    var run = new Tl.Generated.TlAuto_PackGame { Purse = _purse.AsSpan(0, rows), Heading = _heading.AsSpan(0, rows), Armed = _armed.AsSpan(0, rows) };
                    if (Workers == null) run.Run(World, Players, forward);
                    else run.Run(World, Players, forward, Workers);
                    return;
                }
            }
        }

        public void Dispose()
        {
            Image.Dispose();
            Glance.Dispose();
            Kinds.Dispose();
            Players.Dispose();
            Params?.Dispose();
            World.Dispose();
            Workers?.Dispose();
            Hums.Dispose();
            Dings.Dispose();
            Tunes.Dispose();
        }
    }

    sealed partial class Game(PackScript script, byte[][] libraries, Arm[] arms, PackAct[] acts, int[] first, PackTally tally)
    {
        public string Doing = "";
        bool _full;
        public int Step;
        readonly int[] _runs = new int[PackScript.Systems];
        readonly int[] _spans = new int[PackScript.Systems];

        public PackFault? Play()
        {
            var forward = true;
            for (Step = 0; Step < script.Steps; Step++)
            {
                if (Advance(arms, 0, ref forward) is { } fault) return fault;
                if (_full) return null;
                if (Columns() is { } column) return column;
                if ((Step % script.Watch == 0 || Step == script.Steps - 1) && Slots() is { } slot) return slot;
                Count(forward);
            }
            foreach (var column in arms[0].Columns)
            {
                var offset = 0;
                foreach (var field in column.Type.GetFields())
                {
                    var size = Size(field.FieldType);
                    offset = (offset + size - 1) / size * size;
                    var written = false;
                    for (var e = 0; e < (column.Type == typeof(Ledger) ? 1 : script.Rows) && !written; e++) written = new ReadOnlySpan<byte>(column.At + e * column.Stride + offset, size).ContainsAnyExcept((byte)0);
                    tally.Saw(column.Name + "." + field.Name, written);
                    offset += size;
                }
            }
            return null;
        }

        static int Size(Type type) => type == typeof(long) || type == typeof(double) ? 8 : type == typeof(short) ? 2 : type == typeof(bool) || type == typeof(byte) ? 1 : 4;

        PackFault? Advance(Arm[] lead, int frame, ref bool forward)
        {
            int i = first[Step], end = first[Step + 1];
            while (i < end && acts[i].Frame < frame) i++;
            while (end > i && acts[end - 1].Frame > frame) end--;
            var runs = frame == 0 ? _runs : new int[PackScript.Systems];
            var spans = frame == 0 ? _spans : new int[PackScript.Systems];
            for (var s = 0; s < runs.Length; s++) (runs[s], spans[s]) = (1 - (script.Mute >> s & 1), script.Rows);
            for (var a = i; a < end; a++)
            {
                if (acts[a].Op == PackOp.Skip) runs[acts[a].A] = 0;
                if (acts[a].Op == PackOp.Twice) runs[acts[a].A] *= 2;
                if (acts[a].Op == PackOp.Short) spans[acts[a].A] = Math.Clamp(acts[a].B, 1, script.Rows);
            }
            if (Do(lead, ref i, end, 0, frame, ref forward) is { } early) return early;
            var full = 0;
            foreach (var arm in lead)
            {
                Doing = arm.Name + " tick";
                script.Dirty();
                try { arm.World.Tick(arm.Players, forward, arm.Workers); }
                catch (Exception error) when (error.ToString().Contains("more than 65,535 entries", StringComparison.Ordinal)) { full++; }
            }
            if (full != 0)
            {
                _full = true;
                return full == lead.Length ? null : new PackFault(Step, -1, "only " + full + " of " + lead.Length + " engines ran out of room for pending entries", "", "");
            }
            if (Do(lead, ref i, end, 1, frame, ref forward) is { } late) return late;
            for (var s = 0; s < runs.Length; s++)
            {
                for (var n = 0; n < runs[s]; n++)
                {
                    foreach (var arm in lead)
                    {
                        Doing = arm.Name + " system " + PackScript.SystemNames[s];
                        script.Dirty();
                        arm.Run(s, forward, spans[s], Step + frame);
                    }
                    if (frame != 0) lead[0].Discard();
                    else if (Raised() is { } raised) return raised;
                }
                if (Do(lead, ref i, end, s + 2, frame, ref forward) is { } between) return between;
            }
            return null;
        }

        PackFault? Do(Arm[] lead, ref int i, int end, int at, int frame, ref bool forward)
        {
            for (; i < end && acts[i].At == at; i++)
            {
                ref readonly var act = ref acts[i];
                tally.Ops[(int)act.Op]++;
                Doing = act.ToString();
                switch (act.Op)
                {
                    case PackOp.Skip: case PackOp.Twice: case PackOp.Short: continue;
                    case PackOp.Flip:
                        forward = !forward;
                        continue;
                    case PackOp.Crowd:
                        foreach (var arm in lead) PackScript.Crowds(arm.Kinds, act.A, act.B);
                        continue;
                    case PackOp.Peek:
                        if (frame == 0 && (Slots() ?? Found(act.Entity)) is { } seen) return seen;
                        continue;
                    case PackOp.Detour:
                        Detour(lead[0], act.A, at, forward);
                        continue;
                    case PackOp.Snap:
                        foreach (var arm in lead) arm.Kinds.Sync(arm.World);
                        if (act.A == 0) { lead[0].Players.Save(lead[0].Glance); continue; }
                        lead[0].Players.Save(lead[0].Glance);
                        lead[0].Players.Restore(lead[0].Glance);
                        continue;
                    case PackOp.Reload:
                        foreach (var arm in lead) arm.World.Reload(libraries[act.A]);
                        continue;
                }
                if (act.Entity >= script.Rows) continue;
                foreach (var arm in lead) Send(arm, in act, forward);
            }
            return null;
        }

        void Detour(Arm arm, int frames, int at, bool forward)
        {
            tally.Frames += frames;
            arm.Save();
            if (at > 0)
                for (var s = at - 1; s < PackScript.Systems; s++)
                    if ((script.Mute >> s & 1) == 0) arm.Run(s, forward, script.Rows, Step);
            arm.Discard();
            for (var frame = 1; frame <= frames; frame++) Advance([arm], frame, ref forward);
            arm.Restore();
        }

        static void Poke(Arm arm, int entity, int slot, ushort tick)
        {
            var view = arm.Players.View;
            if (slot >= view.SlotCountOf(entity)) return;
            var at = view.SlotOf(entity, slot);
            if (at->Timeline != 0 && at->Rate == 0 && tick < arm.World.SystemView.Timelines[at->Timeline - 1].Duration) at->Tick = tick;
        }

        static void Send(Arm arm, in PackAct act, bool forward)
        {
            var e = act.Entity;
            var id = (ushort)act.A;
            var at = (ushort)act.B;
            var channel = (byte)act.A;
            if (act.Via)
            {
                var requests = arm.World.Requests(arm.Players).For(e, act.B & 3);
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
            var players = arm.Players;
            switch (act.Op)
            {
                case PackOp.Start when act.Key != 0: players.Start(e, id, at, act.Key); return;
                case PackOp.Start: players.Start(e, id, at); return;
                case PackOp.Stop: players.Stop(e, id); return;
                case PackOp.StopInstance: players.StopInstance(e, act.Key); return;
                case PackOp.StopChannel: players.StopChannel(e, channel); return;
                case PackOp.StopAll: players.StopAll(e); return;
                case PackOp.Pause: players.Pause(e, id); return;
                case PackOp.Resume: players.Resume(e, id); return;
                case PackOp.Seek: players.Seek(e, id, at); return;
                case PackOp.Reverse: players.Reverse(e, id, at != 0); return;
                case PackOp.PauseChannel: players.PauseChannel(e, channel); return;
                case PackOp.ResumeChannel: players.ResumeChannel(e, channel); return;
                case PackOp.SeekChannel: players.SeekChannel(e, channel, at); return;
                case PackOp.ReverseChannel: players.ReverseChannel(e, channel, at != 0); return;
                case PackOp.Speed: players.SetSpeed(e, id, at); return;
                case PackOp.SpeedChannel: players.SetChannelSpeed(e, channel, at); return;
                case PackOp.Reset: players.Reset(e); return;
                case PackOp.Poke: Poke(arm, e, act.A, at); return;
                case PackOp.Apply: arm.World.ApplyRequests(players, forward); return;
                case PackOp.Pulse: arm.Pulse(e, act.A, act.B, act.Key != 0); return;
                case PackOp.Enable: arm.Enable(e, act.A, act.B != 0); return;
                case PackOp.Bind: arm.Params?.SetLayout(e, act.A); return;
                case PackOp.Tune when arm.Params != null: arm.Params.ValuesOf(e)[act.A] = act.B; return;
            }
        }

        PackFault? Raised()
        {
            var a = arms[0];
            PackFault? fault = null;
            for (var b = 1; b < arms.Length; b++)
            {
                var last = b == arms.Length - 1;
                fault ??= Lists("Hum", a, arms[b], a.Hums, arms[b].Hums, last)
                    ?? Lists("Ding", a, arms[b], a.Dings, arms[b].Dings, last)
                    ?? Lists("Tune", a, arms[b], a.Tunes, arms[b].Tunes, last);
            }
            return fault;
        }

        PackFault? Lists<T>(string name, Arm a, Arm b, Events<T> mine, Events<T> theirs, bool last) where T : unmanaged
        {
            if (mine.Count == 0 && theirs.Count == 0) return null;
            if (mine.Count != theirs.Count)
            {
                int m = mine.Count, t = theirs.Count;
                return new PackFault(Step, -1, $"{a.Name} against {b.Name}: Events<{name}> count", m.ToString(), t.ToString());
            }
            if (last) tally.Events += mine.Count;
            var left = last ? mine.Drain() : Copy(mine);
            var right = theirs.Drain();
            for (var i = 0; i < left.Length; i++)
            {
                T x = left[i].Value, y = right[i].Value;
                if (left[i].Entity.Index == right[i].Entity.Index && left[i].Slot == right[i].Slot && new ReadOnlySpan<byte>(&x, sizeof(T)).SequenceEqual(new ReadOnlySpan<byte>(&y, sizeof(T)))) continue;
                return new PackFault(Step, right[i].Entity.Index, $"{a.Name} against {b.Name}: Events<{name}> item {i}", Show(left[i]), Show(right[i]));
            }
            return null;
        }

        static Span<EventRecord<T>> Copy<T>(Events<T> events) where T : unmanaged
        {
            var items = new EventRecord<T>[events.Count];
            for (var i = 0; i < items.Length; i++) items[i] = events.Item(i);
            Array.Sort(items, static (a, b) => (a.Entity.Index, a.Slot, a.Sequence).CompareTo((b.Entity.Index, b.Slot, b.Sequence)));
            return items;
        }

        static string Show<T>(EventRecord<T> record) where T : unmanaged
        {
            var value = record.Value;
            return $"entity {record.Entity.Index} slot {record.Slot} value {Convert.ToHexString(new ReadOnlySpan<byte>(&value, sizeof(T)))}";
        }

        PackFault? Columns()
        {
            var a = arms[0];
            for (var b = 1; b < arms.Length; b++)
                for (var c = 0; c < a.Columns.Count; c++)
                {
                    Column x = a.Columns[c], y = arms[b].Columns[c];
                    var length = x.Type == typeof(Ledger) ? x.Stride : x.Stride * script.Rows;
                    var at = new ReadOnlySpan<byte>(x.At, length).CommonPrefixLength(new ReadOnlySpan<byte>(y.At, length));
                    if (at == length) continue;
                    var entity = at / x.Stride;
                    var (name, left, right) = Field(x.Type, x.At + entity * x.Stride, y.At + entity * x.Stride, at % x.Stride);
                    return new PackFault(Step, x.Type == typeof(Ledger) ? -1 : entity, $"{a.Name} against {arms[b].Name}: column {x.Name}.{name}", left, right);
                }
            return null;
        }

        static (string Name, string Left, string Right) Field(Type type, byte* left, byte* right, int at)
        {
            var offset = 0;
            var pack = type.StructLayoutAttribute is { Pack: > 0 } layout ? layout.Pack : 8;
            foreach (var field in type.GetFields())
            {
                var kind = field.FieldType;
                var size = Size(kind);
                var align = Math.Min(size, pack);
                offset = (offset + align - 1) / align * align;
                if (at < offset + size)
                    return (field.Name, Value(kind, left + offset), Value(kind, right + offset));
                offset += size;
            }
            return ("byte " + at, left[at].ToString(), right[at].ToString());
        }

        static string Value(Type type, byte* at)
            => type == typeof(float) ? (*(float*)at).ToString("R") : type == typeof(double) ? (*(double*)at).ToString("R")
            : type == typeof(long) ? (*(long*)at).ToString() : type == typeof(short) ? (*(short*)at).ToString()
            : type == typeof(bool) || type == typeof(byte) ? (*at).ToString() : (*(int*)at).ToString();

        PlaybackView Reads(Arm arm)
        {
            if ((script.Seed & 1) != 0) return arm.Players.View;
            _ = arm.Players.SystemPlaying;
            return arm.Players.SystemView;
        }

        PackFault? Slots()
        {
            var a = arms[0];
            var va = Reads(a);
            for (var b = 1; b < arms.Length; b++)
            {
                var other = arms[b];
                var names = a.Name + " against " + other.Name + ": ";
                var vb = Reads(other);
                for (var e = 0; e < script.Rows; e++)
                {
                    int n = va.SlotCountOf(e), m = vb.SlotCountOf(e);
                    if (n != m) return new PackFault(Step, e, names + "slot count", n.ToString(), m.ToString());
                    Playback* x = va.RunOf(e), y = vb.RunOf(e);
                    var at = new ReadOnlySpan<ulong>(x, n).CommonPrefixLength(new ReadOnlySpan<ulong>(y, n));
                    if (at != n) return new PackFault(Step, e, names + "slot " + at, Show(x[at]), Show(y[at]));
                    if (n == 0) continue;
                    TlStateHash p = TlStateHash.Begin(), q = TlStateHash.Begin();
                    p.Slots(in va, a.Players, e);
                    q.Slots(in vb, other.Players, e);
                    if (p.Value != q.Value) return new PackFault(Step, e, names + "instance keys or motion history", p.Value.ToString("X"), q.Value.ToString("X"));
                }
                ulong* pa = a.Players.Playing, pb = other.Players.Playing;
                for (var w = 0; w < a.Players.PlayingWords; w++)
                    if (pa[w] != pb[w]) return new PackFault(Step, w * 64 + System.Numerics.BitOperations.TrailingZeroCount(pa[w] ^ pb[w]), names + "playing word " + w, pa[w].ToString("X16"), pb[w].ToString("X16"));
                if (a.Kinds.DroppedPulses != other.Kinds.DroppedPulses) return new PackFault(Step, -1, names + "dropped pulses", a.Kinds.DroppedPulses.ToString(), other.Kinds.DroppedPulses.ToString());
                if (a.Players.DroppedStarts != other.Players.DroppedStarts) return new PackFault(Step, -1, names + "dropped starts", a.Players.DroppedStarts.ToString(), other.Players.DroppedStarts.ToString());
            }
            return null;
        }

        static string Show(Playback slot) => $"timeline {slot.Timeline} tick {slot.Tick} channel {slot.Channel} flags {slot.Flags} rate {slot.Rate} phase {slot.Phase}";

        PackFault? Found(int entity)
        {
            if (entity >= script.Rows) return null;
            for (var b = 1; b < arms.Length; b++)
                for (var channel = 0; channel < 3; channel++)
                {
                    var one = arms[0].Players.Find(entity, (byte)channel, out var x);
                    var two = arms[b].Players.Find(entity, (byte)channel, out var y);
                    if (one != two || *(ulong*)&x != *(ulong*)&y) return new PackFault(Step, entity, $"{arms[0].Name} against {arms[b].Name}: Find on channel {channel}", Show(x), Show(y));
                }
            return null;
        }

        void Count(bool forward)
        {
            var players = arms[0].Players;
            tally.Steps++;
            tally.EntitySteps += script.Rows;
            if (!forward) tally.Back++;
            tally.Packed += script.Packed(arms[0].Kinds);
            tally.Work = script.Work(arms[0].Kinds);
            for (var k = 0; k < arms[0].Kinds.KindCount; k++)
            {
                tally.Shape = tally.Shape * 31 + (arms[0].Kinds.IsPacking(k) ? 1 : 2);
                if (arms[0].Kinds.IsPacking(k)) tally.Worded++;
                if (arms[0].Kinds.HasLists(k)) tally.Listed++;
            }
            var view = players.SystemView;
            for (var w = 0; w < players.PlayingWords; w++)
            {
                if (view.Dense != null) tally.Dense += System.Numerics.BitOperations.PopCount(view.Dense[w]);
                tally.Spilled += System.Numerics.BitOperations.PopCount(view.Spilled[w]);
            }
            for (var w = 0; w < players.PlayingWords; w++) tally.Playing += System.Numerics.BitOperations.PopCount(players.Playing[w]);
        }
    }

    public static PackFault? Run(PackScript script, byte[][] libraries, PackTally tally)
    {
        var acts = script.Sorted();
        var first = new int[script.Steps + 2];
        foreach (var act in acts)
            if (act.Step < script.Steps) first[act.Step + 1]++;
        for (var step = 0; step <= script.Steps; step++) first[step + 1] += first[step];
        var arms = new Arm[1 + script.References.Length];
        Game? game = null;
        try
        {
            arms[0] = new Arm("new", libraries[0], script, script.Workers, script.New);
            for (var i = 0; i < script.References.Length; i++) arms[i + 1] = new Arm(script.References[i].Name, libraries[0], script, 0, script.References[i].Set);
            game = new Game(script, libraries, arms, acts, first, tally);
            return game.Play();
        }
        catch (Exception error) when (game != null)
        {
            return new PackFault(game.Step, -1, "exception during " + game.Doing, error.GetType().Name + ": " + error.Message, error.StackTrace ?? "");
        }
        finally
        {
            foreach (var arm in arms) arm?.Dispose();
        }
    }
}
