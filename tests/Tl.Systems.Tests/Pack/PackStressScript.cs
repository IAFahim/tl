using System.Runtime.CompilerServices;
using System.Text;

namespace Tl.Systems.Tests;

public enum PackOp : byte
{
    Start, Stop, StopInstance, StopChannel, StopAll, Pause, Resume, Seek, Reverse,
    PauseChannel, ResumeChannel, SeekChannel, ReverseChannel, Speed, SpeedChannel, Reset,
    Pulse, Enable, Bind, Tune, Apply, Peek, Flip, Skip, Twice, Short, Snap, Detour, Reload, Poke, Crowd,
}

public readonly record struct PackAct(PackOp Op)
{
    public int Step { get; init; }
    public int Frame { get; init; }
    public int At { get; init; }
    public int Entity { get; init; }
    public int A { get; init; }
    public int B { get; init; }
    public uint Key { get; init; }
    public bool Via { get; init; }

    public override string ToString()
    {
        var text = new StringBuilder($"new(PackOp.{Op}) {{ Step = {Step}");
        void Add(string name, long value) { if (value != 0) text.Append(", ").Append(name).Append(" = ").Append(value); }
        Add("Frame", Frame);
        Add("At", At);
        Add("Entity", Entity);
        Add("A", A);
        Add("B", B);
        Add("Key", Key);
        if (Via) text.Append(", Via = true");
        return text.Append(" }").ToString();
    }
}

public sealed record PackFault(int Step, int Entity, string Where, string New, string Old);

public sealed record PackReference(string Name, Action<KindStore> Set);

public sealed class PackTally
{
    public long Steps, EntitySteps, Playing, Packed, Dense, Spilled, Back, Events, Frames, Work, Worded, Listed, Shape;
    public readonly long[] Ops = new long[Enum.GetValues<PackOp>().Length];
    public readonly SortedSet<string> Unwritten = new(StringComparer.Ordinal), Written = new(StringComparer.Ordinal);

    public void Saw(string field, bool written)
    {
        if (written) { Written.Add(field); Unwritten.Remove(field); }
        else if (!Written.Contains(field)) Unwritten.Add(field);
    }

    public IEnumerable<string> Missing => Unwritten.Concat(Enum.GetValues<PackOp>().Where(op => Ops[(int)op] == 0).Select(static op => op.ToString()));

    public override string ToString()
        => $"steps {Steps}, backward {Back}, entity-steps {EntitySteps}, playing {Share(Playing)}, packed {Share(Packed)}, dense {Share(Dense)}, spilled {Share(Spilled)}, events {Events}, detour frames {Frames}, {string.Join(" ", Enum.GetValues<PackOp>().Select(op => $"{op} {Ops[(int)op]}"))}, fields never written: {(Unwritten.Count == 0 ? "none" : string.Join(" ", Unwritten))}";

    string Share(long part) => $"{100.0 * part / Math.Max(1, EntitySteps):0.0}%";
}

public sealed class PackScript
{
    public const int Systems = 12;
    public static readonly string[] SystemNames = ["Sum", "Lane", "Float", "Pulse", "Both", "Odd", "Pull", "Debt", "Tuned", "Chime", "Mix", "Auto"];
    public static readonly string[] IntPulses = ["PulseSum", "PulseAdd", "PulseTake", "PulseOrder", "PulseTrace", "PulseBest", "PulseBeat", "BothSum", "BothBest", "BothMixed", "BothShown", "Blaze", "Chill", "MixD", "ChimeAdd", "TunedRing"];
    public static readonly string[] FloatPulses = ["PulseGlow", "PulseHeat", "TunedHop"];

    public string Profile { get; init; } = "";
    public int Seed { get; init; }
    public string Flavor { get; init; } = "plain";
    public int Library { get; init; }
    public PackLibrary? Own { get; init; }
    public int Rows { get; init; } = 1;
    public int Slots { get; init; } = 4;
    public int Steps { get; init; } = 1;
    public int Workers { get; init; }
    public int Limit { get; init; } = 65536;
    public int Place { get; init; } = 4;
    public int Few { get; init; } = 1;
    public int Crowd { get; init; } = 1;
    public int Watch { get; init; } = 1;
    public int Reach { get; init; }
    public int Mute { get; init; }
    public bool Slow { get; init; }
    public byte Soil { get; init; } = 0xA5;
    public IReadOnlyList<PackAct> Acts { get; init; } = [];
    public IReadOnlyList<(int Timeline, int Track)> Without { get; init; } = [];

    internal PackScript With(int? rows = null, int? slots = null, int? steps = null, int? workers = null, int? limit = null, int? watch = null, int? reach = null, int? mute = null, bool? slow = null, byte? soil = null, IReadOnlyList<PackAct>? acts = null, IReadOnlyList<(int Timeline, int Track)>? without = null) => new()
    {
        Profile = Profile, Seed = Seed, Flavor = Flavor, Library = Library, Own = Own, Rows = rows ?? Rows, Slots = slots ?? Slots, Steps = steps ?? Steps, Workers = workers ?? Workers,
        Limit = limit ?? Limit, Place = Place, Few = Few, Crowd = Crowd, Watch = watch ?? Watch, Reach = reach ?? Reach, Mute = mute ?? Mute, Slow = slow ?? Slow, Soil = soil ?? Soil, Acts = acts ?? Acts, Without = without ?? Without,
    };

    static readonly PackReference Plain = new("reference", static kinds => { kinds.DenseEnabled = false; });
    static readonly PackReference Slowest = new("slow reference", static kinds => { kinds.DenseEnabled = false; kinds.PulseHitsEnabled = false; });

    public PackReference[] References => Slow && !BindsWithinAStep ? [Plain, Slowest] : [Plain];
    bool BindsWithinAStep => Acts.Any(static act => act.Op == PackOp.Bind && act.At > 0);
    public Action<KindStore> New => kinds => { kinds.DenseEnabled = true; kinds.PackLimit = Limit; kinds.PlaceCells = Place; Crowds(kinds, Few, Crowd); };
    public static void Crowds(KindStore kinds, int few, int crowd) => (kinds.Blocks.FewRows, kinds.Blocks.CrowdRows) = (few, crowd);
    public int Packed(KindStore kinds)
    {
        LanesStartInsideTheTables(ref kinds.Blocks);
        return kinds.PackedEntities;
    }

    static unsafe void LanesStartInsideTheTables(ref KindBlocks blocks)
    {
        for (var w = 0; blocks.Pack != null && w < blocks.Words; w++)
        {
            ref var chunk = ref blocks.Chunks[w];
            if (blocks.Packed[w] == 0 || chunk.Live) continue;
            for (var i = 0; i < chunk.Laid * chunk.Lanes; i++)
            {
                var start = blocks.Pack->Base + (blocks.Pack->Narrow ? ((ushort*)chunk.Window)[i] : ((int*)chunk.Window)[i]);
                if ((uint)(start + blocks.Step - chunk.From) >= (uint)blocks.Pack->SpanCells)
                    throw new InvalidOperationException($"block {w} lane {i % chunk.Lanes} column {i / chunk.Lanes} starts at {start} in step {blocks.Step}, laid in step {chunk.From}");
            }
        }
    }

    public unsafe long Work(KindStore kinds)
    {
        var pack = kinds.Blocks.Pack;
        var work = 0;
        for (var line = 1; pack != null && line <= (pack->Mixed ? 2 : 1) * pack->Timelines; line++)
            if (pack->Laps[line].Time == (int)pack->Clock) work++;
        return work;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public unsafe void Dirty()
    {
        var bytes = stackalloc byte[1 << 16];
        new Span<byte>(bytes, 1 << 16).Fill(Soil);
        if (bytes[Seed & 1023] != Soil) throw new InvalidOperationException();
    }

    public PackAct[] Sorted() => Acts.OrderBy(static a => a.Step).ThenBy(static a => a.Frame).ThenBy(static a => a.At).ToArray();

    public string Print(PackFault fault, PackLibrary library)
    {
        var text = new StringBuilder();
        text.Append($"seed {Seed} profile {Profile} step {fault.Step} entity {fault.Entity}: {fault.Where}\n  new {fault.New}\n  old {fault.Old}\n");
        text.Append($"library {Flavor} {Library}:\n").Append(library.Describe(Acts.Where(static a => a.Op == PackOp.Start).Select(static a => a.A)));
        text.Append($"Same(new PackScript\n{{\n    Flavor = \"{Flavor}\", Library = {Library}, Rows = {Rows}, Slots = {Slots}, Steps = {Steps},");
        if (Workers != 0) text.Append($" Workers = {Workers},");
        if (Limit != 65536) text.Append($" Limit = {Limit},");
        if (Place != 4) text.Append($" Place = {Place},");
        if (Few != 1) text.Append($" Few = {Few},");
        if (Crowd != 1) text.Append($" Crowd = {Crowd},");
        if (Watch != 1) text.Append($" Watch = {Watch},");
        if (Reach != 0) text.Append($" Reach = {Reach},");
        if (Mute != 0) text.Append($" Mute = {Mute},");
        if (Slow) text.Append(" Slow = true,");
        if (Soil != 0xA5) text.Append($" Soil = {Soil},");
        if (Without.Count != 0) text.Append($"\n    Without = [{string.Join(", ", Without.Select(static w => $"({w.Timeline}, {w.Track})"))}],");
        text.Append("\n    Acts =\n    [\n");
        foreach (var act in Sorted()) text.Append("        ").Append(act).Append(",\n");
        return text.Append("    ],\n});").ToString();
    }

    public static PackScript Make(string profile, int seed)
    {
        var shape = PackProfile.Named(profile);
        var random = PackRandom.Of("script " + profile, seed);
        var rows = random.Pick(shape.Rows);
        var slots = random.Pick(shape.Slots);
        if (rows * slots > 1200) rows = slots > 18 ? random.Pick([1, 5]) : slots > 9 ? 65 : 130;
        var reach = random.Chance(100) ? random.Between(1, 9) : 0;
        var script = new PackScript
        {
            Profile = profile,
            Seed = seed,
            Flavor = random.Pick(shape.Flavors),
            Library = random.Below(shape.Libraries),
            Rows = rows,
            Slots = slots,
            Steps = shape.Steps + random.Below(shape.Steps / 4),
            Workers = reach != 0 ? 0 : rows > 64 ? random.Pick([0, 0, 2, 3, 4]) : random.Pick([0, 0, 0, 2]),
            Limit = random.Pick([65536, 65536, 1024, 1]),
            Place = (seed >> 3 & 1) == 0 ? 4 : 65536,
            Few = rows < 32 ? 1 : (seed & 3) switch { 0 => 16, 3 => 40, _ => 1 },
            Crowd = rows < 32 ? 1 : (seed & 7) switch { 1 or 4 => 24, 5 => 48, _ => 1 },
            Watch = random.Pick([1, 1, 3, 17]),
            Reach = reach,
            Mute = shape.Steps < 5000 && random.Chance(300) ? random.Below(1 << Systems) | random.Below(1 << Systems) : 0,
            Slow = random.Chance(shape.Slow),
            Soil = random.Pick<byte>([0xA5, 0xFF, 0x7F, 1]),
        };
        return script.With(acts: new PackWriter(script, shape, random).Write());
    }
}

public sealed record PackProfile(string Name, string[] Flavors, int Libraries, int[] Rows, int[] Slots, int Steps, int Busy, int Quiet, int Load, int Slow, (PackOp Op, int Weight)[] Sends, (PackOp Op, int PerMille)[] Events)
{
    static readonly int[] AnyRows = [1, 7, 63, 64, 65, 130, 200, 300];
    static readonly int[] AnySlots = [1, 2, 3, 4, 5, 8, 24, 128];

    static readonly (PackOp, int)[] Every =
    [
        (PackOp.Start, 30), (PackOp.Stop, 8), (PackOp.StopInstance, 2), (PackOp.StopChannel, 2), (PackOp.StopAll, 2), (PackOp.Pause, 5), (PackOp.Resume, 5), (PackOp.Seek, 7), (PackOp.Reverse, 6),
        (PackOp.PauseChannel, 2), (PackOp.ResumeChannel, 2), (PackOp.SeekChannel, 2), (PackOp.ReverseChannel, 2), (PackOp.Speed, 6), (PackOp.SpeedChannel, 2), (PackOp.Reset, 1),
    ];

    static readonly (PackOp, int)[] Starts = [(PackOp.Start, 40), (PackOp.Stop, 6), (PackOp.StopAll, 1), (PackOp.StopInstance, 1)];

    static readonly (PackOp, int)[] Rates =
    [
        (PackOp.Start, 16), (PackOp.Speed, 40), (PackOp.SpeedChannel, 10), (PackOp.Stop, 5), (PackOp.Pause, 4), (PackOp.Resume, 4), (PackOp.Seek, 5), (PackOp.Reverse, 5),
    ];

    static readonly (PackOp, int)[] Even =
    [
        (PackOp.Start, 30), (PackOp.Stop, 8), (PackOp.StopInstance, 4), (PackOp.StopChannel, 4), (PackOp.StopAll, 4), (PackOp.Pause, 8), (PackOp.Resume, 8), (PackOp.Seek, 10), (PackOp.Reverse, 8),
        (PackOp.PauseChannel, 3), (PackOp.ResumeChannel, 3), (PackOp.SeekChannel, 4), (PackOp.ReverseChannel, 4), (PackOp.Speed, 10), (PackOp.SpeedChannel, 4), (PackOp.Reset, 12),
    ];

    static readonly (PackOp, int)[] Few = [(PackOp.Flip, 4), (PackOp.Peek, 20), (PackOp.Poke, 20)];

    static readonly (PackOp, int)[] World =
    [
        (PackOp.Flip, 15), (PackOp.Peek, 30), (PackOp.Skip, 40), (PackOp.Twice, 15), (PackOp.Short, 15), (PackOp.Pulse, 120), (PackOp.Enable, 60),
        (PackOp.Snap, 25), (PackOp.Detour, 30), (PackOp.Reload, 5), (PackOp.Apply, 80), (PackOp.Bind, 25), (PackOp.Tune, 40), (PackOp.Poke, 40),
    ];

    public static readonly PackProfile[] All =
    [
        new("calm", ["plain", "taps"], 60, [1, 63, 64, 65, 130, 300], [1, 2, 4, 8, 16, 24], 420, 6, 0, 900, 200, Every, Few),
        new("churn", ["plain", "taps", "wild", "once"], 60, AnyRows, AnySlots, 220, 120, 2, 700, 250, Every, Few),
        new("shots", ["once"], 60, AnyRows, [1, 2, 4, 6], 320, 60, 20, 700, 250, Starts, Few),
        new("chains", ["chains"], 60, AnyRows, [1, 2, 4, 6], 320, 40, 4, 800, 250, [(PackOp.Start, 30), (PackOp.Stop, 5), (PackOp.Reverse, 12), (PackOp.Seek, 5), (PackOp.Pause, 3), (PackOp.Resume, 3), (PackOp.Reset, 1), (PackOp.Speed, 3)], [(PackOp.Flip, 40), (PackOp.Peek, 20), (PackOp.Snap, 20), (PackOp.Detour, 15)]),
        new("rated", ["plain", "taps", "once", "wild"], 60, AnyRows, AnySlots, 260, 60, 3, 800, 250, Rates, [(PackOp.Flip, 10), (PackOp.Peek, 20), (PackOp.Detour, 15), (PackOp.Apply, 30)]),
        new("rewinds", ["plain", "taps", "chains", "once"], 60, AnyRows, [1, 2, 4, 5, 24], 320, 20, 2, 900, 250, Every, [(PackOp.Flip, 120), (PackOp.Peek, 20), (PackOp.Snap, 10)]),
        new("events", ["chimes"], 60, AnyRows, [1, 2, 4, 8], 260, 40, 3, 800, 250, Every, [(PackOp.Flip, 20), (PackOp.Peek, 20), (PackOp.Skip, 20), (PackOp.Detour, 15), (PackOp.Apply, 60), (PackOp.Bind, 30), (PackOp.Tune, 40)]),
        new("pulses", ["taps"], 60, AnyRows, [1, 3, 4, 8, 24], 320, 20, 1, 900, 300, Every, [(PackOp.Flip, 12), (PackOp.Skip, 150), (PackOp.Twice, 40), (PackOp.Short, 60), (PackOp.Pulse, 300), (PackOp.Enable, 200), (PackOp.Snap, 60), (PackOp.Detour, 20), (PackOp.Apply, 100)]),
        new("alone", ["alone"], 200, AnyRows, [1, 2, 4, 8, 16], 160, 30, 2, 800, 250, Every, World),
        new("again", ["taps", "wild", "alone"], 60, AnyRows, [1, 2, 4, 8], 260, 30, 3, 900, 250, Rates, [(PackOp.Flip, 10), (PackOp.Twice, 600), (PackOp.Short, 200), (PackOp.Skip, 60), (PackOp.Pulse, 200), (PackOp.Enable, 150), (PackOp.Bind, 60), (PackOp.Tune, 40)]),
        new("returns", ["plain", "taps", "wild", "chains"], 60, AnyRows, [1, 2, 4, 5, 24], 220, 40, 3, 800, 250, Every, [(PackOp.Flip, 15), (PackOp.Detour, 220), (PackOp.Snap, 120), (PackOp.Pulse, 100), (PackOp.Enable, 60), (PackOp.Skip, 40)]),
        new("waits", ["waits"], 60, AnyRows, [1, 2, 3], 260, 60, 20, 600, 200, Rates, [(PackOp.Flip, 60), (PackOp.Skip, 400), (PackOp.Detour, 15), (PackOp.Peek, 20)]),
        new("everything", ["plain", "taps", "wild", "once", "chains", "chimes"], 60, AnyRows, AnySlots, 300, 60, 3, 800, 300, Every, World),
        new("full", ["plain", "taps", "once"], 60, [1, 3, 65], [16, 200, 256], 160, 60, 4, 1100, 200, Every, World),
        new("long", ["long"], 6, [1, 64, 130], [2, 4, 16], 300, 20, 1, 900, 200, Every, World),
        new("tight", ["plain", "taps", "wild", "once", "chains", "chimes", "alone"], 200, [1, 2, 3], [1, 2, 4, 8], 24, 1500, 700, 700, 250, Even, [(PackOp.Flip, 150), (PackOp.Twice, 80), (PackOp.Pulse, 900), (PackOp.Enable, 400)]),
        new("gaps", ["plain", "taps", "wild", "once", "chains", "chimes", "alone"], 200, [1, 2, 3], [1, 2, 4, 8], 24, 1500, 700, 700, 250, Even, [(PackOp.Flip, 150), (PackOp.Twice, 80), (PackOp.Skip, 250), (PackOp.Pulse, 900), (PackOp.Enable, 400)]),
        new("wrap", ["plain", "taps", "plain", "chains"], 60, [1, 2, 3], [2, 4], 66600, 10, 2, 1000, 0, Every, [(PackOp.Flip, 1), (PackOp.Skip, 1), (PackOp.Pulse, 1), (PackOp.Detour, 1), (PackOp.Snap, 1), (PackOp.Enable, 1)]),
    ];

    public static PackProfile Named(string name) => All.First(p => p.Name == name);
}

sealed class PackWriter(PackScript script, PackProfile shape, PackRandom random)
{
    const int Memory = 6;
    readonly List<PackAct> _acts = new();
    readonly PriorityQueue<PackAct, long> _later = new();
    readonly PackLibrary _library = PackLibrary.Make(script.Flavor, script.Library, 0, []);
    readonly int[][] _diet = new int[script.Rows][];
    readonly int[] _recent = new int[script.Rows * Memory];
    readonly PackRandom _crowds = PackRandom.Of("crowds " + shape.Name, script.Seed);
    int _step, _frame, _variant;
    long _order;

    internal List<PackAct> Write()
    {
        Seed();
        var phase = 0;
        var busy = false;
        for (_step = 0; _step < script.Steps; _step++)
        {
            if (phase-- == 0)
            {
                busy = random.Chance(400);
                phase = script.Steps > 5000 ? random.Between(50, busy ? 200 : 6000) : random.Between(10, busy ? 50 : 160);
            }
            while (_later.TryPeek(out var next, out _) && next.Step <= _step) _acts.Add(_later.Dequeue() with { Step = _step });
            Sends(busy ? shape.Busy : shape.Quiet);
            foreach (var (op, chance) in shape.Events)
                if (random.Chance(busy || script.Steps > 5000 ? chance : (chance + 3) / 4)) Event(op);
            Crowds(script.Steps > 5000 ? 1 : 20);
        }
        return _acts;
    }

    void Crowds(int chance)
    {
        var turns = false;
        for (var i = _acts.Count - 1; i >= 0 && _acts[i].Step == _step && !turns; i--) turns = _acts[i].Op == PackOp.Flip && _acts[i].Frame == _frame;
        if (!_crowds.Chance(turns ? 300 : chance)) return;
        var few = _crowds.Pick([1, 1, 16, 60, 130, 1000]);
        Add(new(PackOp.Crowd) { A = few, B = _crowds.Pick([1, 1, 24, few, 1000]) });
        if (_frame == 0) Later(new(PackOp.Crowd) { A = script.Few, B = script.Crowd }, _crowds.Between(1, 12));
    }

    void Seed()
    {
        var tame = new List<int>();
        for (var t = 0; t < _library.Timelines.Count; t++)
            if (_library.Timelines[t].Tame) tame.Add(t + 1);
        var alike = random.Chance(300);
        for (var e = 0; e < script.Rows; e++)
        {
            if (alike && (e & 63) != 0) { _diet[e] = _diet[e - 1]; continue; }
            var picks = new int[random.Between(1, 4)];
            var wild = random.Chance(250);
            for (var i = 0; i < picks.Length; i++) picks[i] = wild ? random.Between(1, _library.Timelines.Count) : random.Pick(tame);
            _diet[e] = picks;
        }
        for (var e = 0; e < script.Rows; e++)
            for (var n = random.Between(script.Slots > 8 ? script.Slots / 2 : 0, Math.Max(1, script.Slots * shape.Load / 700)); n > 0; n--)
                _acts.Add(Send(PackOp.Start, e));
    }

    void Sends(int rate)
    {
        var total = (long)script.Rows * rate;
        var n = (int)(total / 1000) + (random.Below(1000) < total % 1000 ? 1 : 0);
        for (; n > 0; n--)
        {
            var e = random.Below(script.Rows);
            var act = Send(Weighted(), e);
            var middle = random.Chance(60);
            _acts.Add(act with { At = middle ? random.Between(1, PackScript.Systems + 1) : 0, Via = middle && random.Chance(500) });
            if (random.Chance(150)) _acts.Add(Send(Weighted(), e) with { At = _acts[^1].At });
        }
    }

    PackOp Weighted()
    {
        var sum = 0;
        foreach (var (_, weight) in shape.Sends) sum += weight;
        var roll = random.Below(sum);
        foreach (var (op, weight) in shape.Sends)
            if ((roll -= weight) < 0) return op;
        return PackOp.Start;
    }

    PackAct Send(PackOp op, int e)
    {
        var known = _recent[e * Memory + random.Below(Memory)];
        var timeline = known != 0 && random.Chance(op == PackOp.Start ? 200 : 900) ? known : random.Pick(_diet[e]);
        var duration = _library.Timelines[timeline - 1].Duration;
        var tick = random.Below(6) switch { < 3 => op == PackOp.Start ? 0 : random.Below(duration), 3 => duration - 1 - random.Below(Math.Min(3, duration)), 4 => random.Below(65536), _ => random.Below(duration) };
        var channel = random.Below(8) switch { < 4 => 1, < 7 => 2, _ => random.Below(4) };
        var key = random.Chance(150) ? (uint)random.Between(1, 3) : 0;
        var act = new PackAct(op) { Step = _step, Frame = _frame, Entity = e };
        switch (op)
        {
            case PackOp.Start:
                if (_frame == 0) _recent[e * Memory + random.Below(Memory)] = timeline;
                return act with { A = timeline, B = tick, Key = key };
            case PackOp.StopInstance: return act with { Key = (uint)random.Between(1, 3) };
            case PackOp.StopAll or PackOp.Reset: return act;
            case PackOp.StopChannel: return act with { A = channel };
            case PackOp.Seek: return act with { A = timeline, B = tick };
            case PackOp.SeekChannel: return act with { A = channel, B = tick };
            case PackOp.Reverse: return After(act with { A = timeline, B = random.Below(2) }, 600, act with { Op = PackOp.Reverse, A = timeline });
            case PackOp.ReverseChannel: return After(act with { A = channel, B = random.Below(2) }, 600, act with { Op = PackOp.ReverseChannel, A = channel });
            case PackOp.Speed: return After(act with { A = timeline, B = Speed() }, 700, act with { A = timeline, B = 16 });
            case PackOp.SpeedChannel: return After(act with { A = channel, B = Speed() }, 700, act with { A = channel, B = 16 });
            case PackOp.Pause: return After(act with { A = timeline }, 700, act with { Op = PackOp.Resume, A = timeline });
            case PackOp.PauseChannel: return After(act with { A = channel }, 700, act with { Op = PackOp.ResumeChannel, A = channel });
            case PackOp.Resume: return act with { A = timeline };
            default: return act with { A = channel };
        }
    }

    int Speed() => random.Chance(700) ? random.Pick([1, 8, 15, 16, 17, 32, 48, 255, 0, 24]) : random.Below(256);

    PackAct After(PackAct act, int chance, PackAct undo)
    {
        if (_frame == 0 && random.Chance(chance)) Later(undo, random.Between(1, 60));
        return act;
    }

    void Later(PackAct act, int steps)
    {
        var at = _step + steps;
        if (at < script.Steps) _later.Enqueue(act with { Step = at, At = 0 }, ((long)at << 32) + _order++);
    }

    void Add(PackAct act) => _acts.Add(act with { Step = _step, Frame = _frame });

    void Event(PackOp op)
    {
        var e = random.Below(script.Rows);
        var system = shape.Name == "waits" ? Array.IndexOf(PackScript.SystemNames, "Both") : random.Below(PackScript.Systems);
        var at = random.Chance(600) ? 0 : random.Between(1, PackScript.Systems + 1);
        switch (op)
        {
            case PackOp.Flip:
                Add(new(op));
                if (_frame == 0) Later(new(op), random.Chance(300) ? random.Between(40, 200) : random.Between(1, 20));
                return;
            case PackOp.Peek: Add(new(op) { Entity = e, At = at }); return;
            case PackOp.Poke: Add(new(op) { Entity = e, A = random.Below(script.Slots), B = random.Below(100) }); return;
            case PackOp.Skip:
                Add(new(op) { A = system });
                for (var n = _frame == 0 ? random.Below(6) : 0; n > 0; n--) Later(new(op) { A = system }, n);
                return;
            case PackOp.Twice: Add(new(op) { A = system }); return;
            case PackOp.Short:
                for (var n = random.Between(1, 4); n > 0; n--) Add(new(op) { A = random.Below(PackScript.Systems), B = random.Between(1, script.Rows) });
                return;
            case PackOp.Pulse:
                for (var n = random.Between(1, 6); n > 0; n--)
                    Add(new(op) { Entity = random.Below(script.Rows), At = at, A = random.Below(PackScript.IntPulses.Length + PackScript.FloatPulses.Length + 3), B = random.Between(-4, 9), Key = random.Chance(100) ? 1u : 0 });
                return;
            case PackOp.Enable:
                var kind = random.Below(64);
                Add(new(op) { Entity = e, At = at, A = kind });
                if (_frame == 0 && random.Chance(850)) Later(new(op) { Entity = e, A = kind, B = 1 }, random.Between(1, 40));
                return;
            case PackOp.Bind:
                Add(new(op) { Entity = e, At = at, A = random.Below(4) });
                if (random.Chance(500)) Later(new(op) { Entity = e }, random.Between(1, 60));
                return;
            case PackOp.Tune:
                Add(new(op) { Entity = e, At = at, A = random.Below(3), B = random.Chance(500) ? random.Between(-9, 9) : BitConverter.SingleToInt32Bits(random.Between(-20, 20) * 0.3f) });
                return;
            case PackOp.Apply: Add(new(op) { Entity = e, At = at }); return;
            case PackOp.Snap: Add(new(op) { At = at, A = random.Below(4) }); return;
            case PackOp.Reload when script.Slow: return;
            case PackOp.Reload: Add(new(op) { At = at, A = _variant ^= random.Below(4) == 0 ? 0 : 1 }); return;
            case PackOp.Detour: Detour(at); return;
        }
    }

    void Detour(int at)
    {
        var frames = random.Below(7);
        Add(new(PackOp.Detour) { At = at, A = frames });
        for (_frame = 1; _frame <= frames; _frame++)
        {
            Sends(random.Pick([0, shape.Quiet, shape.Busy, 200]));
            foreach (var (op, _) in shape.Events)
                if (op is not (PackOp.Detour or PackOp.Reload or PackOp.Peek or PackOp.Bind or PackOp.Tune) && random.Chance(150)) Event(op);
            Crowds(100);
        }
        _frame = 0;
    }
}
