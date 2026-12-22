using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Tl;
using Tl.Gen.Tlb;
using Tl.Mathematics;
using Siege;

static class Lib
{
    static byte[] Raw<T>(T v) where T : unmanaged => MemoryMarshal.AsBytes(new Span<T>(ref v)).ToArray();
    static TypedTrack Track<T>(Random r, int duration, bool blends, Func<T> clip) where T : unmanaged
    {
        var track = new TypedTrack { Type = typeof(TlNoSettings<T>), Data = Raw(default(TlNoSettings<T>)) };
        for (var at = r.Next(1 + duration / 3); at < duration && track.Clips.Count < 6;)
        {
            var end = Math.Min(duration, at + 1 + r.Next(1 + duration / 2));
            track.Clips.Add(new TypedClip { Type = typeof(T), Start = (uint)at, End = (uint)end, Data = Raw(clip()) });
            var wide = track.Clips.Count > 1 ? (int)track.Clips[^2].End : at;
            at = blends && end - Math.Max(at, wide) > 3 && r.Next(2) == 0 ? end - 2 : end + r.Next(1 + duration / 5);
        }
        return track;
    }
    public static byte[] Make(int seed, int timelines, int longest, bool fractions, bool wild)
    {
        var r = new Random(seed);
        float N(int limit) => fractions ? (float)(r.NextDouble() * 2 - 1) * limit : r.Next(-limit, limit + 1);
        float3 V(int limit) => new(N(limit), N(limit), N(limit));
        var names = Enumerable.Range(1, timelines).Select(i => $"t{i:D3}").ToList();
        var channels = new List<string> { "body", "voice" };
        var manifest = LibraryBake.Manifest(names, channels, 60);
        var kinds = LibraryBake.Kinds([typeof(Unit).Assembly]);
        var parts = new List<LibraryPart>();
        for (var i = 0; i < timelines; i++)
        {
            var duration = r.Next(6) switch { 0 => 1 + r.Next(3), 1 => 64 * (1 + r.Next(2)) + r.Next(-1, 2), _ => 3 + r.Next(longest) };
            var line = new TypedTimeline { Name = names[i], Duration = (uint)duration };
            switch (r.Next(6)) { case 0: line.Loops = true; break; case 1: line.Hold = true; break; case 2 or 3: line.Next = names[r.Next(3) == 0 ? i : r.Next(timelines)]; break; }
            if (r.Next(3) == 0) line.Channel = channels[r.Next(2)];
            for (var n = 1 + r.Next(5); n > 0; n--)
                line.Tracks.Add(r.Next(13) switch
                {
                    0 => Track<WoundClip>(r, duration, false, () => new() { Raw = wild ? r.Next(int.MinValue, int.MaxValue) : r.Next(1, 9), Burn = r.Next(4) }),
                    1 => Track<GuardClip>(r, duration, false, () => new() { Strength = r.Next(1, wild ? 40000 : 9) }),
                    2 => Track<LootClip>(r, duration, false, () => new() { Gold = r.Next(-5, 99), Dust = N(6), Fine = N(5) }),
                    3 => Track<LookClip>(r, duration, true, () => new() { At = V(8), Weight = fractions ? (float)r.NextDouble() + .1f : r.Next(1, 3), Kind = r.Next(5) }),
                    4 or 5 => Track<ChainClip>(r, duration, false, () => new() { Hits = r.Next(8), Rank = (byte)r.Next(3) }),
                    6 => Track<MixClip>(r, duration, false, () => new() { By = r.Next(-9, 30) }),
                    7 => Track<ClearClip>(r, duration, false, () => new() { Low = r.Next(9) }),
                    8 => Track<FillClip>(r, duration, false, () => new() { By = r.Next(-3, 9) }),
                    9 => Track<ShowClip>(r, duration, false, () => new() { What = r.Next(9) }),
                    10 => Track<EachClip>(r, duration, false, () => new() { By = r.Next(5) }),
                    11 => r.Next(2) == 0 ? Track<AuraClip>(r, duration, false, () => new() { Rank = r.Next(9), Glow = N(4) }) : Track<BadgeClip>(r, duration, false, () => new() { A = r.Next(1, 9), B = N(4) }),
                    _ => Track<TallyClip>(r, duration, false, () => new() { N = r.Next(-9, 9), F = N(3) }),
                });
            var tlb = LibraryBake.BakeTyped(line, manifest);
            parts.Add(new LibraryPart { Name = names[i], Tlb = tlb, Kinds = LibraryBake.KindPayload(names[i], tlb, kinds), Next = (ushort)LibraryAssembler.NextOf(tlb) });
        }
        var settings = LibrarySettings.Default;
        settings.ChannelCount = 2;
        settings.StackDepth = 8;
        return LibraryAssembler.Assemble(parts, 60, settings);
    }
}

sealed unsafe class Usual : IDisposable
{
    public TimelineWorld World;
    public PlaybackTable Players;
    KindStore _store;
    public Vital[] Vital; public Purse[] Purse; public Aim[] Aim; public Gear[] Gear; public Combo[] Combo; public Mix[] Mix; public Meter[] Meter; public Aura[] Aura; public Badge[] Badge; public Tally[] Tally;
    public Usual(byte[] library, int n, int slots)
    {
        World = new(library); Players = new(n, slots); _store = new(World, Players);
        Vital = new Vital[n]; Purse = new Purse[n]; Aim = new Aim[n]; Gear = new Gear[n]; Combo = new Combo[n]; Mix = new Mix[n]; Meter = new Meter[n]; Aura = new Aura[n]; Badge = new Badge[n]; Tally = new Tally[n];
    }
    public void Tick()
    {
        World.Tick(Players);
        new Tl.Generated.TlAuto_Game { C0_Gear = Gear, C1_Vital = Vital, C2_Purse = Purse, C3_Aim = Aim, C4_Combo = Combo, C5_Mix = Mix, C6_Meter = Meter, C7_Aura = Aura, C8_Badge = Badge, C9_Tally = Tally }.Run(World, Players);
    }
    public Unit this[int e]
    {
        get => new() { Vital = Vital[e], Purse = Purse[e], Aim = Aim[e], Gear = Gear[e], Combo = Combo[e], Mix = Mix[e], Meter = Meter[e], Aura = Aura[e], Badge = Badge[e], Tally = Tally[e] };
        set => (Vital[e], Purse[e], Aim[e], Gear[e], Combo[e], Mix[e], Meter[e], Aura[e], Badge[e], Tally[e]) = (value.Vital, value.Purse, value.Aim, value.Gear, value.Combo, value.Mix, value.Meter, value.Aura, value.Badge, value.Tally);
    }
    public string Slots(int e)
    {
        var view = Players.View;
        return Text.Show(new Span<Playback>(view.RunOf(e), view.CountOf(e)).ToArray());
    }
    public void Dispose() { _store.Dispose(); Players.Dispose(); World.Dispose(); }
}

static class Text
{
    public static bool Alive(in Playback s) => s.Timeline != 0 && (s.Flags & PlaybackFlags.Stopping) == 0;
    public static string Show(IEnumerable<Playback> slots) => string.Join("; ", slots.Where(static s => Alive(in s)).Select(static s => $"t{s.Timeline}@{s.Tick} {s.Flags & ~(PlaybackFlags.StartPending)} r{s.Rate} p{s.Phase} c{s.Channel}"));
    public static string Slots(OnDemandTable<Unit> table, int e) { var s = new Playback[256]; var n = table.Slots(e, s); return Show(s.Take(n)); }
    public static string Of(object v)
    {
        var t = v.GetType();
        if (t.IsPrimitive) return v is float f ? f.ToString("R") : v is double d ? d.ToString("R") : v.ToString();
        return "{" + string.Join(" ", t.GetFields(BindingFlags.Instance | BindingFlags.Public).Select(f => f.Name + "=" + Of(f.GetValue(v)))) + "}";
    }
}

abstract record Event(int E);
sealed record Send(int Entity, string Name, Action<Requests> Do) : Event(Entity) { public override string ToString() => $"{E}: {Name}"; }
sealed record Put(int Entity, int Column, Unit Value) : Event(Entity) { public override string ToString() => $"{E}: write column {Column}"; }
sealed record Swap(byte[] Library) : Event(-1) { public override string ToString() => "reload"; }

sealed class Peaks { public double[] V = new double[20]; }

sealed unsafe class Run : IDisposable
{
    readonly Random _r;
    readonly int _seed, _n, _slots, _depth, _timelines, _longest;
    readonly bool _fractions, _wild, _reloads;
    byte[] _library;
    readonly byte[] _start;
    Usual _today;
    readonly TimelineWorld _world;
    readonly OnDemandTable<Unit> _table;
    readonly List<List<Event>> _log = [[]];
    readonly List<Unit[]> _past = [];
    readonly List<string[]> _slotsPast = [];
    int _oldest, _kept;
    void TickHere() { _table.Tick(); _kept = Math.Min(_kept + 1, _depth); }
    void Back(int to) { _kept -= _table.Now - to; _table.Rewind(to); Rewinds++; }
    readonly List<(int E, int At, Unit Value)> _ahead = [];
    public long Steps, Compared, Rewinds, Replays, Aheads, Reloads, Most;
    public double Worst;
    readonly double[,] _peak;

    public Run(int seed, bool fractions, bool wild, bool reloads)
    {
        _seed = seed; _r = new(seed * 7919 + 13); _fractions = fractions; _wild = wild; _reloads = reloads;
        _n = 8 + _r.Next(9); _slots = 1 + _r.Next(4); _depth = new[] { 1, 2, 7, 40, 200 }[_r.Next(5)]; _timelines = 6 + _r.Next(20); _longest = new[] { 6, 20, 80, 200 }[_r.Next(4)];
        _start = _library = Lib.Make(seed, _timelines, _longest, fractions, wild);
        _today = new(_library, _n, _slots);
        _world = new(_library);
        _table = new(_world, _n, _slots, _depth);
        _peak = new double[_n, 20];
        Record();
        for (var e = 0; e < _n; e++) { var u = new Unit { Gear = new() { Power = 1 + e % 3, Scale = fractions ? 0.7f : 2 } }; Do(new Put(e, 3, u)); }

    }

    int Now => _table.Now;

    void Record(bool again = false)
    {
        if (again) { _past.RemoveAt(_past.Count - 1); _slotsPast.RemoveAt(_slotsPast.Count - 1); }
        _past.Add(Enumerable.Range(0, _n).Select(e => _today[e]).ToArray());
        _slotsPast.Add(Enumerable.Range(0, _n).Select(e => _today.Slots(e)).ToArray());
        for (var e = 0; e < _n; e++) Watch(e);
    }

    static double[] Fractions(in Unit u) => [u.Purse.Dust, u.Aim.At.x, u.Aim.At.y, u.Aim.At.z, u.Aura.Glow, u.Badge.B, u.Tally.F, u.Purse.Fine];
    static Unit Whole(Unit u) { u.Purse.Dust = 0; u.Purse.Fine = 0; u.Aim.At = default; u.Aura.Glow = 0; u.Badge.B = 0; u.Tally.F = 0; return u; }
    void Watch(int e) { var u = _today[e]; var f = Fractions(in u); for (var i = 0; i < f.Length; i++) _peak[e, i] = Math.Max(_peak[e, i], Math.Abs(f[i])); }

    static void Apply(Usual today, Event e)
    {
        if (e is Send s) s.Do(today.World.Requests(today.Players).For(s.E, -1));
        else if (e is Put p) { var u = today[p.E]; Set(ref u, p.Column, p.Value); today[p.E] = u; }
        else today.World.Reload(((Swap)e).Library);
    }
    static void Set(ref Unit u, int column, in Unit v)
    {
        switch (column) { case 0: u.Vital = v.Vital; break; case 1: u.Purse = v.Purse; break; case 2: u.Aim = v.Aim; break; case 3: u.Gear = v.Gear; break; case 4: u.Combo = v.Combo; break; case 5: u.Mix = v.Mix; break; case 6: u.Meter = v.Meter; break; case 7: u.Aura = v.Aura; break; case 8: u.Badge = v.Badge; break; case 9: u.Tally = v.Tally; break; default: u = v; break; }
    }
    void Here(Event e)
    {
        if (e is Send s) s.Do(_table[s.E]);
        else if (e is Swap w) _world.Reload(w.Library);
        else if (e is Put p)
            switch (p.Column) { case 0: _table.Write(p.E, p.Value.Vital); break; case 1: _table.Write(p.E, p.Value.Purse); break; case 2: _table.Write(p.E, p.Value.Aim); break; case 3: _table.Write(p.E, p.Value.Gear); break; case 4: _table.Write(p.E, p.Value.Combo); break; case 5: _table.Write(p.E, p.Value.Mix); break; case 6: _table.Write(p.E, p.Value.Meter); break; case 7: _table.Write(p.E, p.Value.Aura); break; case 8: _table.Write(p.E, p.Value.Badge); break; case 9: _table.Write(p.E, p.Value.Tally); break; default: _table.Write(p.E, p.Value); break; }
    }
    void Do(Event e)
    {
        _log[Now].Add(e);
        Apply(_today, e);
        Here(e);
        _ahead.RemoveAll(a => a.E == e.E || e.E < 0);
    }

    Event Pick()
    {
        var e = _r.Next(_n);
        var t = (ushort)_r.Next(1, _timelines + 1);
        var playing = new Playback[256];
        var n = _table.Slots(e, playing);
        if (n != 0 && _r.Next(4) != 0) t = playing[_r.Next(Math.Min(n, 256))].Timeline;
        var c = (byte)_r.Next(1, 4);
        var at = (ushort)(_r.Next(3) == 0 ? _r.Next(_longest + 4) : 0);
        var key = _r.Next(4) == 0 ? (uint)_r.Next(1, 4) : 0u;
        var on = _r.Next(2) == 0;
        var speed = (ushort)(_r.Next(4) switch { 0 => 16, 1 => 0, 2 => _r.Next(1, 16), _ => _r.Next(17, 200) });
        switch (_r.Next(30))
        {
            case < 9: t = (ushort)_r.Next(1, _timelines + 1); return new Send(e, $"start {t} at {at} key {key}", r => r.Start(t, at, key));
            case 9 or 10: return new Send(e, $"stop {t}", r => r.Stop(t));
            case 11: return new Send(e, $"stop channel {c}", r => r.StopChannel(c));
            case 12: return new Send(e, "stop all", r => r.StopAll());
            case 13: return new Send(e, $"pause {t}", r => r.Pause(t));
            case 14 or 15: return new Send(e, $"resume {t}", r => r.Resume(t));
            case 16: return new Send(e, $"seek {t} {at}", r => r.Seek(t, at));
            case 17 or 18: return new Send(e, $"reverse {t} {on}", r => r.Reverse(t, on));
            case 19 or 20: return new Send(e, $"speed {t} {speed}", r => r.SetSpeed(t, speed));
            case 21: return new Send(e, $"channel speed {c} {speed}", r => r.SetChannelSpeed(c, speed));
            case 22: return new Send(e, $"stop key {key}", r => r.StopInstance(key));
            case 23: return new Send(e, $"seek channel {c} {at}", r => r.SeekChannel(c, at));
            case 24: return new Send(e, $"reverse channel {c} {on}", r => r.ReverseChannel(c, on));
            case 25: return new Send(e, $"pause channel {c} {on}", r => { if (on) r.PauseChannel(c); else r.ResumeChannel(c); });
            case 26: return _r.Next(3) == 0 ? new Send(e, "reset", r => r.Reset()) : new Send(e, $"resume channel {c}", r => r.ResumeChannel(c));
            default:
                var v = new Unit { Vital = new() { Hp = _r.Next(1000), Shield = (short)_r.Next(99), Marks = (byte)(4 * _r.Next(9)) }, Purse = new() { Gold = _r.Next(99), Dust = _r.Next(9), Fine = _r.Next(9) }, Aim = new() { Kind = _r.Next(9), At = new(_r.Next(9), 1, 2) }, Gear = new() { Power = _r.Next(-3, 9), Scale = _fractions ? (float)_r.NextDouble() : _r.Next(4) }, Combo = new() { Best = _r.Next(9), Count = (ushort)_r.Next(65536), Last = _r.Next(9) }, Mix = new() { Odd = _r.Next(9), Even = _r.Next(9) }, Meter = new() { Level = _r.Next(9), Low = _r.Next(9), Shown = _r.Next(9) }, Aura = new() { Rank = _r.Next(9), Glow = 1 }, Badge = new() { A = 77, B = 2 }, Tally = new() { N = 1, F = 2 } };
                var col = _r.Next(11);
                return new Put(e, col, v);
        }
    }

    string Differs(int e, in Unit want, in Unit got, int tick)
    {
        Unit a = Whole(want), b = Whole(got);
        var wrong = Text.Of(a) != Text.Of(b);
        double[] x = Fractions(in want), y = Fractions(in got);
        for (var i = 0; i < x.Length && !wrong; i++)
        {
            if (x[i].Equals(y[i])) continue;
            if (double.IsNaN(x[i]) || double.IsNaN(y[i])) { wrong = true; break; }
            var used = Math.Abs(x[i] - y[i]) / (_peak[e, i] * Math.Pow(2, i == 7 ? -53 : -24) * Math.Max(1, tick));
            if (used > Worst) Worst = used;
            wrong = used > (i == 7 ? 2 : 1);
        }
        Compared++;
        return wrong ? $"\nwant {Text.Of(want)}\ngot  {Text.Of(got)}" : null;
    }

    public string Fault;
    void Check(string when, int tick, int e, bool columns)
    {
        if (Fault != null) return;
        var got = _table.Read<Unit>(e);
        if (columns)
        {
            var one = new Unit { Vital = _table.Read<Vital>(e), Purse = _table.Read<Purse>(e), Aim = _table.Read<Aim>(e), Gear = _table.Read<Gear>(e), Combo = _table.Read<Combo>(e), Mix = _table.Read<Mix>(e), Meter = _table.Read<Meter>(e), Aura = _table.Read<Aura>(e), Badge = _table.Read<Badge>(e), Tally = _table.Read<Tally>(e) };
            if (Text.Of(one) != Text.Of(got)) { Fail(when + " (one column at a time)", tick, e, $"\nwhole {Text.Of(got)}\nparts {Text.Of(one)}"); return; }
        }
        if (Differs(e, in _past[tick][e], in got, tick) is { } wrong) Fail(when, tick, e, wrong);
        else if (Text.Slots(_table, e) != _slotsPast[tick][e]) Fail(when + " (playbacks)", tick, e, $"\nwant {_slotsPast[tick][e]}\ngot  {Text.Slots(_table, e)}");
    }
    void Fail(string when, int tick, int e, string what)
        => Fault = $"seed {_seed} fractions {_fractions} wild {_wild} slots {_slots} rewind {_depth} {when}, tick {tick}, entity {e}:{what}\n" + string.Join("\n", _log.SelectMany((l, i) => l.Where(v => v.E == e || v.E < 0).Select(v => $"  t{i} {v}")).TakeLast(14));

    void Tick()
    {
        _today.Tick();
        TickHere();
        _log.Add([]);
        Record();
        Steps += _n;
        for (var e = 0; e < _n; e++) Most = Math.Max(Most, _today.Players.CountOf(e));
    }

    public void Go(int ticks, int oneIn, int readOneIn)
    {
        for (var i = 0; i < ticks && Fault == null; i++)
        {
            for (var n = _r.Next(oneIn) == 0 ? 1 + _r.Next(6) : 0; n > 0; n--) Do(Pick());
            if (_reloads && _r.Next(90) == 0) Swap();
            if (_r.Next(5) == 0) for (var e = 0; e < _n && Fault == null; e++) { Watch(e); if (!_log[Now].Any(v => v is Swap)) { var g = _table.Read<Unit>(e); if (Differs(e, _today[e], g, Now) is { } w) Fail("before the tick", Now, e, w); } }
            Tick();
            for (var e = 0; e < _n; e++) if (_r.Next(readOneIn) == 0) Check("after the tick", Now, e, _r.Next(4) == 0);
            foreach (var (e, at, value) in _ahead.ToArray()) if (at == Now && Fault == null) { Aheads++; if (Differs(e, _today[e], value, Now) is { } wrong) Fail("read ahead", Now, e, wrong); }
            _ahead.RemoveAll(a => a.At <= Now);
            if (_r.Next(3) == 0) { int e = _r.Next(_n), far = 1 + _r.Next(_r.Next(3) == 0 ? 150 : 9); _ahead.Add((e, Now + far, _table.Read<Unit>(e, far))); }
            if (_r.Next(12) == 0) Rewind();
            if (_table.DroppedStarts != _today.Players.DroppedStarts && Fault == null) Fail("dropped starts", Now, 0, $" {_today.Players.DroppedStarts} {_table.DroppedStarts}");
        }
    }

    void Swap()
    {
        Reloads++;
        _library = _r.Next(3) == 0 ? _start : Lib.Make(_seed + _r.Next(1000), _timelines, _longest, _fractions, _wild);
        Do(new Swap(_library));
        Tick();
        _oldest = Now; _kept = 0;
        for (var e = 0; e < _n; e++) Check("after the reload", Now, e, true);
        if (_r.Next(2) == 0) Tick();
        for (var e = 0; e < _n; e++) Check("after the reload and a tick", Now, e, true);
        if (_r.Next(2) == 0) { for (var n = 0; n < 4; n++) Do(Pick()); Rewind(); }
    }

    void Rewind()
    {
        if (Fault != null) return;
        var least = Math.Max(_oldest, Now - _kept);
        var to = _r.Next(4) switch { 0 => least, 1 => Now, _ => _r.Next(least, Now + 1) };
        if (_r.Next(3) == 0) { var e = _r.Next(_n); Do(new Put(e, _r.Next(11), new Unit { Vital = new() { Hp = 1 } })); if (_r.Next(2) == 0) Do(new Put(e, 0, new Unit { Vital = new() { Hp = 2 } })); }
        var from = Now;
        Back(to);
        for (var e = 0; e < _n; e++) Check($"rewind from {from}", to, e, _r.Next(4) == 0);
        if (_r.Next(3) == 0 && to > least)
        {
            for (var k = to; k < from && _r.Next(3) != 0; k++) { foreach (var v in _log[k]) Here(v); TickHere(); }
            var again = _r.Next(least, Math.Min(to, _table.Now) + 1);
            Back(again);
            to = again;
            for (var e = 0; e < _n; e++) Check("second rewind", to, e, false);
        }
        if (_r.Next(2) == 0)
        {
            Replays++;
            for (; _table.Now < from;)
            {
                foreach (var v in _log[_table.Now]) Here(v);
                TickHere();
                for (var e = 0; e < _n; e++) if (_r.Next(3) == 0) Check("replay after a rewind", _table.Now, e, false);
            }
            foreach (var v in _log[from].Where(static v => v is not Put || true)) { Here(v); }
            for (var e = 0; e < _n && Fault == null; e++) if (Differs(e, _today[e], _table.Read<Unit>(e), from) is { } wrong) Fail("replayed to the present", from, e, wrong);
            return;
        }
        _log.RemoveRange(to + 1, _log.Count - to - 1);
        _log[to] = [];
        _past.RemoveRange(to + 1, _past.Count - to - 1);
        _slotsPast.RemoveRange(to + 1, _slotsPast.Count - to - 1);
        _ahead.Clear();
        _today.Dispose();
        _today = new(_start, _n, _slots);
        for (var k = 0; k <= to; k++) { foreach (var v in _log[k]) Apply(_today, v); if (k < to) _today.Tick(); }
        for (var e = 0; e < _n && Fault == null; e++) { if (to > 0 && Differs(e, _past[to][e], _today[e], 1) is { } wrong) Fail("HARNESS replay of today's engine", to, e, wrong); }
    }

    public void Dispose() { _today.Dispose(); _table.Dispose(); _world.Dispose(); }
}

static class Program
{
    static int Main(string[] args)
    {
        if (args[0] == "extra") return Extra.Go(args);
        if (args[0] == "time") return Timing.Go(args);
        int first = int.Parse(args[0]), count = int.Parse(args[1]), ticks = int.Parse(args[2]), faults = 0;
        long steps = 0, compared = 0, rewinds = 0, replays = 0, aheads = 0, reloads = 0, most = 0;
        double worst = 0;
        var clock = Stopwatch.StartNew();
        for (var seed = first; seed < first + count; seed++)
        {
            using var run = new Run(seed, seed % 3 == 1, seed % 5 == 4, seed % 2 == 0);
            try { run.Go(ticks, 1 + seed % 7, seed % 4 == 3 ? 40 : 2); }
            catch (Exception x) { run.Fault = $"seed {seed}: {x}"; }
            steps += run.Steps; compared += run.Compared; rewinds += run.Rewinds; replays += run.Replays; aheads += run.Aheads; reloads += run.Reloads; most = Math.Max(most, run.Most); worst = Math.Max(worst, run.Worst);
            if (run.Fault == null) continue;
            if (faults++ < 6) Console.WriteLine(run.Fault);
        }
        Console.WriteLine($"{count} runs, {steps} entity-steps, {compared} whole-row comparisons, {rewinds} rewinds, {replays} replays, {aheads} reads ahead, {reloads} reloads, most playbacks {most}, worst fraction use {worst:F3} of the bound, {faults} faults, {clock.Elapsed.TotalSeconds:F0} s");
        return faults == 0 ? 0 : 1;
    }
}
