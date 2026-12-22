using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using DiffContract;
using Tl;
using Tl.Gen.Tlb;

namespace DiffGame;

public sealed unsafe class Arm : IArm
{
    public static readonly string[] SystemNames = ["Int", "Real", "Act", "Hit", "Pull", "Mob", "Ear", "Bent", "Auto"];

    sealed class Column(string name, byte* at, int stride, int count, Func<nint, string> show, Array keep)
    {
        public readonly string Name = name;
        public readonly byte* At = at;
        public readonly int Stride = stride, Count = count;
        public readonly Func<nint, string> Show = show;
        public readonly Array Keep = keep;
    }

    sealed class Image { public readonly PlaybackImage Playback = new(); public readonly List<byte[]> Columns = new(); public int Epoch; public bool Forward; }

    sealed class Table
    {
        public TablePlan Plan = null!;
        public PlaybackTable Players = null!;
        public KindStore Kinds = null!;
        public ParamTable? Params;
        public bool Forward = true;
        public readonly List<Column> Columns = new();
        public Events<Ping> Pings = new(16), Bents = new(16);
        public Events<Pong> Pongs = new(16);
        public Ints[] Ints = null!; public Power[] Power = null!; public Reals[] Reals = null!; public Pair8[] Pair = null!; public Deep64[] Deep = null!;
        public Acts[] Acts = null!; public Hits[] Hits = null!; public Pulls[] Pulls = null!; public Mob[] Mob = null!; public Heard[] Heard = null!; public Bent[] Bent = null!;
        public Gold[] Gold = null!; public Aim[] Aim = null!; public Lit[] Lit = null!;
        public Bank[] Bank = null!;
        public readonly List<(string Name, Action<int, int> Send)> Pulses = new();
        public readonly MemoryWriter Events = new();
    }

    sealed class MemoryWriter { public byte[] Bytes = new byte[4096]; public int Count; public void Add<T>(in T value) where T : unmanaged { var n = sizeof(T); if (Count + n > Bytes.Length) Array.Resize(ref Bytes, Math.Max(Count + n, Bytes.Length * 2)); MemoryMarshal.Write(Bytes.AsSpan(Count), in value); Count += n; } }

    Spec _spec = null!;
    TimelineWorld _world = null!;
    readonly List<byte[]> _libraries = new();
    readonly List<Table> _tables = new();
    readonly Dictionary<int, Image> _images = new();
    TlWorkers? _workers;
    static BakeKinds? s_kinds;
    static readonly Dictionary<LibraryPlan, byte[]> s_baked = new();
    bool _slow;

    public static bool Slow;
    public int Systems => SystemNames.Length;
    public int PulseKinds => _tables[0].Pulses.Count;
    public int Kinds(int table) => _tables[table].Kinds.KindCount;
    public byte[] Library(int index) => _libraries[index];

    static readonly PropertyInfo? PackedProperty = typeof(KindStore).GetProperty("PackedEntities", BindingFlags.Instance | BindingFlags.NonPublic);
    static readonly FieldInfo? LimitField = typeof(KindStore).GetField("PackLimit", BindingFlags.Instance | BindingFlags.NonPublic);
    public long PackedNow(int table) => PackedProperty == null ? 0 : (int)PackedProperty.GetValue(_tables[table].Kinds)!;

    public long PlayingNow(int table) { var k = _tables[table].Kinds; var n = 0L; for (var w = 0; w < _tables[table].Players.PlayingWords; w++) n += System.Numerics.BitOperations.PopCount(k.Playing[w]); return n; }

    public void Open(Spec spec)
    {
        _spec = spec;
        _slow = Slow;
        foreach (var plan in spec.Libraries) _libraries.Add(Bake(plan));
        _world = new TimelineWorld(_libraries[0]);
        if (spec.Workers > 0) _workers = new TlWorkers(spec.Workers);
        foreach (var plan in spec.Tables) { var t = new Table { Plan = plan }; Make(t); _tables.Add(t); }
    }

    static byte[] Bytes<T>(T value) where T : unmanaged { var b = new byte[sizeof(T)]; MemoryMarshal.Write(b, in value); return b; }

    static float Fl(int raw) => raw switch
    {
        int.MaxValue => float.PositiveInfinity, int.MinValue => float.NegativeInfinity, int.MaxValue - 1 => float.NaN, int.MinValue + 1 => -0f,
        int.MaxValue - 2 => 1e-40f, int.MaxValue - 3 => float.MaxValue, _ => raw * 0.1f,
    };

    static (Type Clip, byte[] Data) Clip(string type, int[] r) => type switch
    {
        "Num" => (typeof(NumClip), Bytes(new NumClip { A = r[0], B = r[1], C = r[2] })),
        "Tiny" => (typeof(TinyClip), Bytes(new TinyClip { A = r[0], B = r[1], C = r[2] })),
        "Long" => (typeof(LongClip), Bytes(new LongClip { A = r[0], B = r[1], C = r[2] })),
        "Vote" => (typeof(VoteClip), Bytes(new VoteClip { V = r[0], P = r[1] % 5, Q = r[2] })),
        "Real" => (typeof(RealClip), Bytes(new RealClip { F = Fl(r[0]), G = Fl(r[1]), N = r[2] })),
        "Force" => (typeof(ForceClip), Bytes(new ForceClip { X = Fl(r[0]), Y = Fl(r[1]), Z = Fl(r[2]), N = r[0] })),
        "Act" => (typeof(ActClip), Bytes(new ActClip { A = r[0], B = r[1], R = Fl(r[2]) })),
        "Idle" => (typeof(IdleClip), Bytes(new IdleClip { A = r[0], B = r[1] })),
        "Hit" => (typeof(HitClip), Bytes(new HitClip { A = r[0], B = r[1], R = Fl(r[2]) })),
        "Spark" => (typeof(SparkClip), Bytes(new SparkClip { A = r[0], B = r[1], R = Fl(r[2]) })),
        "Both" => (typeof(BothClip), Bytes(new BothClip { A = r[0], B = r[1] })),
        "Pull" => (typeof(PullClip), Bytes(new PullClip { A = r[0], B = r[1] })),
        "Fire" => (typeof(FireClip), Bytes(new FireClip { A = r[0], B = r[1] })),
        "Debt" => (typeof(DebtClip), Bytes(new DebtClip { A = r[0], B = r[1] })),
        "Ping" => (typeof(PingClip), Bytes(new PingClip { A = r[0], B = r[1] })),
        "Pong" => (typeof(PongClip), Bytes(new PongClip { A = r[0], B = r[1] })),
        "Stay" => (typeof(StayClip), Bytes(new StayClip { A = r[0], B = r[1] })),
        "Bent" => (typeof(BentClip), Bytes(new BentClip { Amount = r[0], Height = Fl(r[1]), Back = (r[2] & 1) != 0 })),
        "Gold" => (typeof(GoldClip), Bytes(new GoldClip { A = r[0], W = Fl(r[1]) })),
        "Aim" => (typeof(AimClip), Bytes(new AimClip { A = r[0], W = Fl(r[1]) })),
        _ => throw new ArgumentException(type),
    };

    static byte[] Bake(LibraryPlan plan)
    {
        if (s_baked.TryGetValue(plan, out var done)) return done;
        if (s_baked.Count > 64) s_baked.Clear();
        s_kinds ??= LibraryBake.Kinds([typeof(Arm).Assembly]);
        var manifest = LibraryBake.Manifest(plan.Timelines.Select(static t => t.Name).ToList(), ["left", "right"], 60);
        var parts = new List<LibraryPart>();
        foreach (var t in plan.Timelines)
        {
            var typed = new TypedTimeline { Name = t.Name, Duration = (uint)t.Duration, Loops = t.Loops, Hold = t.Hold, Next = t.Next, Channel = t.Channel };
            var binds = new List<LibraryParam>();
            for (var k = 0; k < t.Tracks.Count; k++)
            {
                TypedTrack? laid = null;
                foreach (var c in t.Tracks[k].Clips)
                {
                    var (type, data) = Clip(t.Tracks[k].Type, c.Raw);
                    laid ??= new TypedTrack { Type = typeof(TlNoSettings<>).MakeGenericType(type), Data = null };
                    laid.Clips.Add(new TypedClip { Type = type, Start = (uint)c.Start, End = (uint)c.End, Data = data });
                    if (t.Tracks[k].Type != "Bent") continue;
                    binds.Add(new LibraryParam { Name = "amount", Track = (byte)k, ClipStart = (uint)c.Start, FieldOffset = 0, Width = 4 });
                    binds.Add(new LibraryParam { Name = "height", Track = (byte)k, ClipStart = (uint)c.Start, FieldOffset = 4, Width = 4 });
                    binds.Add(new LibraryParam { Name = "back", Track = (byte)k, ClipStart = (uint)c.Start, FieldOffset = 8, Width = 1 });
                }
                typed.Tracks.Add(laid!);
            }
            foreach (var (tick, value) in t.Markers) typed.Markers.Add(new TypedMarker { Type = typeof(TapMarker), Tick = (uint)tick, Data = Bytes(new TapMarker { Value = value }) });
            var tlb = LibraryBake.BakeTyped(typed, manifest);
            parts.Add(new LibraryPart { Name = t.Name, Tlb = tlb, Kinds = LibraryBake.KindPayload(t.Name, tlb, s_kinds), Next = (ushort)LibraryAssembler.NextOf(tlb), Params = binds.Count == 0 ? null : binds.ToArray() });
        }
        var settings = LibrarySettings.Default;
        settings.ChannelCount = 2;
        settings.Params = [new() { Name = "amount", Type = ParamType.Int }, new() { Name = "height", Type = ParamType.Float }, new() { Name = "back", Type = ParamType.Bool }];
        return s_baked[plan] = LibraryAssembler.Assemble(parts, 60, settings);
    }

    static T[] Of<T>(Table t, int rows) where T : unmanaged
    {
        var values = GC.AllocateArray<T>(rows, true);
        var at = (byte*)Unsafe.AsPointer(ref values[0]);
        t.Columns.Add(new Column(typeof(T).Name, at, sizeof(T), rows, static p => string.Join(" ", typeof(T).GetFields().Select(f => f.Name + "=" + Show(f.GetValue(*(T*)p)!))), values));
        return values;
    }

    static string Show(object value) => value switch { float f => f.ToString("R") + "/" + BitConverter.SingleToInt32Bits(f).ToString("X8"), double d => d.ToString("R"), _ => value.ToString()! };

    void Make(Table t)
    {
        var rows = t.Plan.Entities;
        t.Columns.Clear();
        t.Pulses.Clear();
        t.Ints = Of<Ints>(t, rows); t.Power = Of<Power>(t, rows); t.Reals = Of<Reals>(t, rows); t.Pair = Of<Pair8>(t, rows); t.Deep = Of<Deep64>(t, rows);
        t.Acts = Of<Acts>(t, rows); t.Hits = Of<Hits>(t, rows); t.Pulls = Of<Pulls>(t, rows); t.Mob = Of<Mob>(t, rows); t.Heard = Of<Heard>(t, rows); t.Bent = Of<Bent>(t, rows);
        t.Gold = Of<Gold>(t, rows); t.Aim = Of<Aim>(t, rows); t.Lit = Of<Lit>(t, rows);
        t.Bank = Of<Bank>(t, 1);
        t.Players = new PlaybackTable(rows, t.Plan.Slots);
        Attach(t);
        if (_world.ParamCount > 0)
        {
            ushort amount = (ushort)_world.ParamOf("amount"), height = (ushort)_world.ParamOf("height"), back = (ushort)_world.ParamOf("back");
            t.Params = new ParamTable(_world.ParamCount, 3, rows);
            t.Params.AddLayout([amount, height, back]);
            t.Params.AddLayout([height]);
            t.Params.AddLayout([back, amount]);
            t.Players.Params = t.Params.Rows;
        }
    }

    void Attach(Table t)
    {
        if (t.Plan.Reach == 0) t.Kinds = new KindStore(_world, t.Players);
        else
        {
            string[] names;
            using (var players = new PlaybackTable(1, 1)) using (var kinds = new KindStore(_world, players)) names = Enumerable.Range(0, kinds.KindCount).Select(kinds.NameOf).ToArray();
            var reach = new ulong[t.Plan.Entities];
            var state = (uint)t.Plan.Reach * 0x9E3779B9u | 1;
            for (var e = 0; e < reach.Length; e++)
                for (var k = 0; k < names.Length; k++)
                {
                    state ^= state << 13; state ^= state >> 17; state ^= state << 5;
                    if (state % 24 != 0 || e % 3 == 0) reach[e] |= 1ul << k;
                }
            t.Kinds = new KindStore(_world, t.Players, names, reach);
        }
        LimitField?.SetValue(t.Kinds, _spec.PackLimit);
        if (_slow) foreach (var name in new[] { "DenseEnabled", "PulseHitsEnabled", "SpanValuesEnabled" }) typeof(KindStore).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(t.Kinds, false);
        t.Pulses.Clear();
        void I(string n) { if (t.Kinds.IndexOf("DiffGame." + n) < 0) { t.Pulses.Add((n, static (_, _) => { })); return; } var p = t.Kinds.Pulses<int>("DiffGame." + n); t.Pulses.Add((n, (e, v) => p.To(e, v))); }
        foreach (var n in new[] { "OpenSum", "ShutOrder", "PulsePlus", "PulseMinus", "PulseTrace", "BothSum", "BothFold", "BothLast", "PulseTap", "Blaze", "Chill", "HeardAdd", "BentRing" }) I(n);
        if (t.Kinds.IndexOf("DiffGame.PulseGlow") >= 0) { var p = t.Kinds.Pulses<float>("DiffGame.PulseGlow"); t.Pulses.Add(("PulseGlow", (e, v) => p.To(e, v * 0.1f))); }
        if (t.Kinds.IndexOf("DiffGame.PulseBest") >= 0) { var p = t.Kinds.Pulses<Vote>("DiffGame.PulseBest"); t.Pulses.Add(("PulseBest", (e, v) => p.To(e, new Vote { V = v, P = v & 3 }))); }
        if (t.Kinds.IndexOf("DiffGame.PulseShort") >= 0) { var p = t.Kinds.Pulses<short>("DiffGame.PulseShort"); t.Pulses.Add(("PulseShort", (e, v) => p.To(e, (short)v))); }
        if (t.Kinds.IndexOf("Tl.Derived.Sum_DiffGame_Gold") >= 0) { var p = t.Kinds.Pulses<Gold>("Tl.Derived.Sum_DiffGame_Gold"); t.Pulses.Add(("Gold", (e, v) => p.To(e, new Gold { Coins = v, Weight = v * 0.3f, Debt = v }))); }
        if (t.Kinds.IndexOf("Tl.Derived.Set_DiffGame_Aim") >= 0) { var p = t.Kinds.Pulses<Aim>("Tl.Derived.Set_DiffGame_Aim"); t.Pulses.Add(("Aim", (e, v) => p.To(e, new Aim { Angle = v * 0.3f, Mode = v }))); }
    }

    static readonly string? s_debug = Environment.GetEnvironmentVariable("DIFF_KIND");
    void Debug(in Act a, string when)
    {
        var k = _tables[a.T].Kinds; var i = k.IndexOf(s_debug!); var t = k.Table(i);
        Console.WriteLine($"      [{when} {a.Op}] kind {i} rows {(t == null ? -1 : t->Rows)} whole {k.RowsAreEntities(i)} active {(t == null ? 0 : t->Active[0]):X} enabled {(t == null ? 0 : t->Enabled[0]):X} packed {PackedNow(a.T)}");
    }

    public string Do(in Act a)
    {
        try { var r = Try(in a); if (s_debug != null) Debug(in a, "after"); return r; }
        catch (Exception e) when (e is not AccessViolationException) { return "threw " + e.GetType().Name + ": " + e.Message + (Environment.GetEnvironmentVariable("DIFF_TRACE") != null ? e.StackTrace : ""); }
    }

    string Try(in Act a)
    {
        var t = _tables[a.T];
        var p = t.Players;
        var id = (ushort)a.A;
        var at = (ushort)a.B;
        if (a.Op <= Op.Reset && a.C != 0)
        {
            var r = _world.Requests(p).For(a.E, a.C - 1);
            switch (a.Op)
            {
                case Op.Start: r.Start(id, at, a.Key); break;
                case Op.Stop: r.Stop(id); break;
                case Op.StopInstance: r.StopInstance(a.Key); break;
                case Op.StopChannel: r.StopChannel((byte)id); break;
                case Op.StopAll: r.StopAll(); break;
                case Op.Pause: r.Pause(id); break;
                case Op.Resume: r.Resume(id); break;
                case Op.Seek: r.Seek(id, at); break;
                case Op.Reverse: r.Reverse(id, at != 0); break;
                case Op.PauseChannel: r.PauseChannel((byte)id); break;
                case Op.ResumeChannel: r.ResumeChannel((byte)id); break;
                case Op.SeekChannel: r.SeekChannel((byte)id, at); break;
                case Op.ReverseChannel: r.ReverseChannel((byte)id, at != 0); break;
                case Op.Speed: r.SetSpeed(id, at); break;
                case Op.SpeedChannel: r.SetChannelSpeed((byte)id, at); break;
                case Op.Reset: r.Reset(); break;
            }
            return "";
        }
        switch (a.Op)
        {
            case Op.Start when a.Key != 0: p.Start(a.E, id, at, a.Key); return "";
            case Op.Start: p.Start(a.E, id, at); return "";
            case Op.Stop: p.Stop(a.E, id); return "";
            case Op.StopInstance: p.StopInstance(a.E, a.Key); return "";
            case Op.StopChannel: p.StopChannel(a.E, (byte)id); return "";
            case Op.StopAll: p.StopAll(a.E); return "";
            case Op.Pause: p.Pause(a.E, id); return "";
            case Op.Resume: p.Resume(a.E, id); return "";
            case Op.Seek: p.Seek(a.E, id, at); return "";
            case Op.Reverse: p.Reverse(a.E, id, at != 0); return "";
            case Op.PauseChannel: p.PauseChannel(a.E, (byte)id); return "";
            case Op.ResumeChannel: p.ResumeChannel(a.E, (byte)id); return "";
            case Op.SeekChannel: p.SeekChannel(a.E, (byte)id, at); return "";
            case Op.ReverseChannel: p.ReverseChannel(a.E, (byte)id, at != 0); return "";
            case Op.Speed: p.SetSpeed(a.E, id, at); return "";
            case Op.SpeedChannel: p.SetChannelSpeed(a.E, (byte)id, at); return "";
            case Op.Reset: p.Reset(a.E); return "";
            case Op.Tick:
                t.Forward = a.A != 0;
                if (a.B != 0 && _workers != null) _world.Tick(p, t.Forward, _workers); else _world.Tick(p, t.Forward);
                return "";
            case Op.Run: Run(t, a.A, Math.Clamp(a.B, 1, t.Plan.Entities), a.C != 0 ? _workers : null, a.Key != 0); return "";
            case Op.Pulse: if (a.A < t.Pulses.Count) t.Pulses[a.A].Send(a.E, a.B); return "";
            case Op.Enable: Enable(t, a.E, a.A, a.B != 0); return "";
            case Op.Save:
            {
                if (!_images.TryGetValue(a.A, out var image)) _images[a.A] = image = new Image();
                p.Save(image.Playback);
                image.Forward = t.Forward;
                image.Columns.Clear();
                foreach (var c in t.Columns) image.Columns.Add(new Span<byte>(c.At, c.Stride * c.Count).ToArray());
                return "";
            }
            case Op.Restore:
            {
                if (!_images.TryGetValue(a.A, out var image)) return "no image";
                p.Restore(image.Playback);
                t.Forward = image.Forward;
                for (var i = 0; i < t.Columns.Count; i++) image.Columns[i].CopyTo(new Span<byte>(t.Columns[i].At, image.Columns[i].Length));
                return "";
            }
            case Op.Reload: _world.Reload(_libraries[a.A]); return "";
            case Op.Apply: _world.ApplyRequests(p, a.A != 0); return "";
            case Op.Find: { var found = p.Find(a.E, (byte)a.A, out var play); return found + " " + Show(play); }
            case Op.View: return "";
            case Op.Hits: { if (a.A >= t.Kinds.KindCount) return ""; var h = t.Kinds.PulseHitsOf(a.A); if (h == null) return "none"; return ""; }
            case Op.Poke: { var c = t.Columns[a.A % (t.Columns.Count - 1)]; *(int*)(c.At + (nint)a.E * c.Stride) = a.B; return ""; }
            case Op.Layout: t.Params?.SetLayout(a.E, a.A); return "";
            case Op.Param: if (t.Params != null) t.Params.ValuesOf(a.E)[a.A] = a.B; return "";
            case Op.Column: { var c = t.Kinds.Column<Power>(); return c[a.E].Value.ToString(); }
            case Op.Remake:
                if (a.A == 0) { p.Dispose(); t.Params?.Dispose(); t.Params = null; Make(t); }
                return "";
            case Op.Hash:
            {
                var view = p.View;
                var h = TlStateHash.Begin();
                for (var e = 0; e < t.Plan.Entities; e++) h.Slots(in view, p, e);
                return h.Value.ToString("X");
            }
            case Op.Enters: return p.IsPlaying(a.E, id) + "";
            default: throw new ArgumentException(a.Op.ToString());
        }
    }

    void Enable(Table t, int entity, int kind, bool on)
    {
        t.Kinds.Sync(_world);
        if (kind >= t.Kinds.KindCount) return;
        var table = t.Kinds.Table(kind);
        if (table == null) return;
        int first = 0, end = table->Rows;
        while (first < end) { var middle = (first + end) / 2; if (table->Entity[middle] < entity) first = middle + 1; else end = middle; }
        if (first < table->Rows && table->Entity[first] == entity) table->SetEnabled(first, on);
    }

    void Run(Table t, int s, int n, TlWorkers? w, bool auto)
    {
        var p = t.Players;
        var f = t.Forward;
        switch (s)
        {
            case 0: { var r = new IntSystem { Ints = t.Ints.AsSpan(0, n), Power = t.Power.AsSpan(0, n) }; if (w == null) r.Run(_world, p, f); else r.Run(_world, p, f, w); break; }
            case 1: { var r = new RealSystem { Reals = t.Reals.AsSpan(0, n), Pair = t.Pair.AsSpan(0, n), Deep = t.Deep.AsSpan(0, n) }; if (w == null) r.Run(_world, p, f); else r.Run(_world, p, f, w); break; }
            case 2: { var r = new ActSystem { Acts = t.Acts.AsSpan(0, n), Power = t.Power.AsSpan(0, n) }; if (w == null) r.Run(_world, p, f); else r.Run(_world, p, f, w); break; }
            case 3: { var r = new HitSystem { Hits = t.Hits.AsSpan(0, n) }; if (w == null) r.Run(_world, p, f); else r.Run(_world, p, f, w); break; }
            case 4: { var r = new PullSystem { Pulls = t.Pulls.AsSpan(0, n), Power = t.Power.AsSpan(0, n), Rules = new Rules { Scale = 3, Offset = n % 5 } }; if (w == null) r.Run(_world, p, f); else r.Run(_world, p, f, w); break; }
            case 5: { var r = new MobSystem { Mob = t.Mob.AsSpan(0, n), Bank = t.Bank[0] }; r.Run(_world, p, f); t.Bank[0] = r.Bank; break; }
            case 6: { var r = new EarSystem { Heard = t.Heard.AsSpan(0, n), Pings = t.Pings.Writer, Pongs = t.Pongs.Writer }; if (w == null) r.Run(_world, p, f); else r.Run(_world, p, f, w); break; }
            case 7: { var r = new BentSystem { Bent = t.Bent.AsSpan(0, n), Bents = t.Bents.Writer }; if (w == null) r.Run(_world, p, f); else r.Run(_world, p, f, w); break; }
            case 8: { var r = new Tl.Generated.TlAuto_DiffGame { C0_Gold = t.Gold.AsSpan(0, n), C1_Aim = t.Aim.AsSpan(0, n), C2_Lit = t.Lit.AsSpan(0, n) }; if (w == null) r.Run(_world, p, f); else r.Run(_world, p, f, w); break; }
        }
        Drain(t, 1, t.Pings); Drain(t, 2, t.Pongs); Drain(t, 3, t.Bents);
    }

    static void Drain<T>(Table t, int tag, Events<T> events) where T : unmanaged
    {
        if (events.Count == 0) return;
        foreach (ref readonly var e in events.Drain()) { t.Events.Add(tag); t.Events.Add(e.Entity.Index); t.Events.Add(e.Slot); t.Events.Add(e.Value); if (sizeof(T) == 8) t.Events.Add(0); }
    }

    static string Show(Playback s) => $"timeline {s.Timeline} tick {s.Tick} channel {s.Channel} flags {s.Flags} rate {s.Rate} phase {s.Phase}";

    public int Look(int table, bool slots, List<Section> sections, ref byte[] into)
    {
        var t = _tables[table];
        sections.Clear();
        var used = 0;
        byte[] to = into;
        Span<byte> Room(int n) { if (used + n > to.Length) Array.Resize(ref to, Math.Max(used + n, to.Length * 2)); var s = to.AsSpan(used, n); used += n; return s; }
        foreach (var c in t.Columns)
        {
            sections.Add(new Section { Name = "column " + c.Name, At = used, Stride = c.Stride, Count = c.Count, Show = m => { fixed (byte* p = m.Span) return c.Show((nint)p); } });
            new Span<byte>(c.At, c.Stride * c.Count).CopyTo(Room(c.Stride * c.Count));
        }
        sections.Add(new Section { Name = "events", At = used, Stride = 24, Count = t.Events.Count / 24, Show = m => { var i = MemoryMarshal.Cast<byte, int>(m.Span); return $"list {i[0]} entity {i[1]} slot {i[2]} value {i[3]} {i[4]} {i[5]}"; } });
        t.Events.Bytes.AsSpan(0, t.Events.Count).CopyTo(Room(t.Events.Count));
        t.Events.Count = 0;
        if (slots)
        {
            var view = t.Players.View;
            var start = used;
            for (var e = 0; e < t.Plan.Entities; e++)
            {
                var n = view.CountOf(e);
                var run = view.RunOf(e);
                var h = TlStateHash.Begin();
                h.Slots(in view, t.Players, e);
                sections.Add(new Section { Name = $"slots of {e}", At = used, Stride = 8, Count = n + 1, Show = m => { fixed (byte* p = m.Span) return Show(*(Playback*)p); } });
                new Span<byte>(run, n * 8).CopyTo(Room(n * 8));
                var hash = h.Value;
                MemoryMarshal.Write(Room(8), in hash);
            }
            sections.Add(new Section { Name = "playing", At = used, Stride = 8, Count = t.Players.PlayingWords });
            new Span<byte>(t.Players.Playing, t.Players.PlayingWords * 8).CopyTo(Room(t.Players.PlayingWords * 8));
            sections.Add(new Section { Name = "dropped pulses, starts", At = used, Stride = 8, Count = 2 });
            long a = t.Kinds.DroppedPulses, b = t.Players.DroppedStarts;
            MemoryMarshal.Write(Room(8), in a);
            MemoryMarshal.Write(Room(8), in b);
        }
        into = to;
        return used;
    }

    public void Dispose()
    {
        foreach (var image in _images.Values) image.Playback.Dispose();
        foreach (var t in _tables) { t.Players.Dispose(); t.Params?.Dispose(); t.Pings.Dispose(); t.Pongs.Dispose(); t.Bents.Dispose(); }
        _workers?.Dispose();
        _world?.Dispose();
    }
}
