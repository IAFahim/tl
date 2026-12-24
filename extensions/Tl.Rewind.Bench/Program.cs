using System.Diagnostics;
using System.Globalization;
using KindPure;
using Tl;
using Tl.Gen.Tlb;

unsafe
{
    const int Timelines = 64;
    var rowsList = Arg("--rows", "10000");
    var movingList = Arg("--moving", "5,100");
    var active = int.Parse(Arg("--active", "4"), CultureInfo.InvariantCulture);
    var edits = double.Parse(Arg("--edits", "1"), CultureInfo.InvariantCulture);
    var ticks = int.Parse(Arg("--ticks", "2000"), CultureInfo.InvariantCulture);
    var limit = long.Parse(Arg("--megabytes", "0"), CultureInfo.InvariantCulture) << 20;
    var library = Library();
    Console.WriteLine($"env dotnet={Environment.Version} cpus={Environment.ProcessorCount} active={active} edits={edits}% ticks={ticks}");
    Cell(1000, 50, true);
    foreach (var rows in rowsList.Split(','))
        foreach (var moving in movingList.Split(','))
            Cell(int.Parse(rows, CultureInfo.InvariantCulture), int.Parse(moving, CultureInfo.InvariantCulture));

    string Arg(string name, string fallback)
    {
        var at = Array.IndexOf(args, name);
        return at >= 0 && at + 1 < args.Length ? args[at + 1] : fallback;
    }

    static byte[] Raw<T>(T value) where T : unmanaged
    {
        var bytes = new byte[sizeof(T)];
        fixed (byte* at = bytes) *(T*)at = value;
        return bytes;
    }

    static byte[] Library()
    {
        var names = new List<string>();
        for (var i = 0; i < Timelines; i++) names.Add("t" + (i + 1).ToString("D3", CultureInfo.InvariantCulture));
        var manifest = LibraryBake.Manifest(names, new List<string>(), 60);
        var kinds = LibraryBake.Kinds(new[] { typeof(WalkTrack).Assembly });
        var parts = new List<LibraryPart>();
        for (var i = 0; i < Timelines; i++)
        {
            var duration = (uint)(40 + i * 7 % 31);
            var timeline = new TypedTimeline { Name = names[i], Duration = duration, Loops = true };
            TypedTrack Track(Type type, byte[] data, Type clip, uint start, uint end, byte[] value)
            {
                var track = new TypedTrack { Name = "t" + timeline.Tracks.Count, Type = type, Data = data };
                track.Clips.Add(new TypedClip { Type = clip, Start = start, End = end, Data = value });
                return track;
            }
            if (i < Timelines / 2)
            {
                timeline.Tracks.Add(Track(typeof(WalkTrack), Raw(new WalkTrack { Scale = 1 }), typeof(WalkClip), 0, duration, Raw(new WalkClip { Speed = 1 + i % 3, Priority = (byte)(i % 3) })));
                timeline.Tracks.Add(Track(typeof(ArcTrack), Raw(new ArcTrack { Scale = 1 }), typeof(ArcClip), 0, duration, Raw(new ArcClip { Velocity = 1 + i % 5 })));
            }
            timeline.Tracks.Add(Track(typeof(HitTrack), Raw(new HitTrack { Scale = 1 }), typeof(HitClip), (uint)(i % 20), (uint)(i % 20) + 5, Raw(new HitClip { Amount = 1 + i % 5 })));
            timeline.Tracks.Add(Track(typeof(StatTrack), Raw(new StatTrack { Scale = 1 }), typeof(StatClip), (uint)(i % 30), (uint)(i % 30) + 5, Raw(new StatClip { Delta = 1 + i % 3 })));
            var tlb = LibraryBake.BakeTyped(timeline, manifest);
            parts.Add(new LibraryPart { Name = names[i], Tlb = tlb, Kinds = LibraryBake.KindPayload(names[i], tlb, kinds) });
        }
        return LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
    }

    static void Parts(RewindBuffer buffer)
    {
        const System.Reflection.BindingFlags Any = (System.Reflection.BindingFlags)(-1);
        object Get(object of, string name) => of.GetType().GetField(name, Any)?.GetValue(of) ?? of.GetType().GetProperty(name, Any)!.GetValue(of)!;
        var line = $"  parts: slots {Get(Get(buffer, "_slots"), "Bytes")}, rests {Get(Get(buffer, "_rests"), "Bytes")}";
        foreach (var column in (System.Collections.IEnumerable)Get(buffer, "_columns")) line += $", {Get(column, "Name")} {Get(column, "Bytes")}";
        Console.WriteLine(line);
    }

    void Cell(int rows, int moving, bool warm = false)
    {
        var off = new Game(library, rows, active, moving, edits);
        for (var i = 0; i < 200; i++) off.Tick(true);
        var plain = off.Median(200, () => off.Tick(true));
        off.Dispose();

        var game = new Game(library, rows, active, moving, edits);
        using var buffer = new RewindBuffer(game.Players, ticks, limit).Keep(game.Motion).Keep(game.Stamina).Keep(game.Health).Leave<WalkStat>().Leave<JumpPower>();
        for (var i = 0; i < 200; i++) { game.Tick(true); buffer.Record(); }
        var record = new List<double>();
        var tick = game.Median(ticks, () => game.Tick(true), () => { var watch = Stopwatch.GetTimestamp(); buffer.Record(); record.Add(Stopwatch.GetElapsedTime(watch).TotalMilliseconds); });
        record.Sort();
        if (!warm) Console.WriteLine($"rows={rows} moving={moving}% tick off {plain:0.000} ms, tick on {tick:0.000} ms, record {record[record.Count / 2]:0.0000} ms, memory {buffer.NativeBytes / 1048576.0:0.0} MB for {buffer.Latest - buffer.Oldest} ticks, {buffer.NativeBytes / (double)(buffer.Latest - buffer.Oldest):0} B a tick");
        if (!warm && args.Contains("--parts")) Parts(buffer);
        foreach (var back in new[] { 1, 40, 500, 1000, 2000 })
        {
            if (back > buffer.Latest - buffer.Oldest) break;
            var go = game.Median(21, () => { if (!buffer.GoTo(buffer.Latest - back)) throw new InvalidOperationException(); }, buffer.Return);
            var home = game.Median(21, buffer.Return, null, () => buffer.GoTo(buffer.Latest - back));
            buffer.Return();
            var again = game.Median(back <= 40 ? 11 : 3, () => { if (!buffer.Again(buffer.Latest - back, () => { game.Now = buffer.Latest; game.Tick(true); buffer.Record(); })) throw new InvalidOperationException(); });
            if (!warm) Console.WriteLine($"  back {back,4}: go back {go:0.000} ms, return {home:0.000} ms, go back and play all {back} again {again:0.00} ms");
        }
        buffer.GoTo(buffer.Latest);
        var step = game.Median((int)Math.Min(200, buffer.Latest - buffer.Oldest), () => { if (!buffer.Back()) throw new InvalidOperationException(); });
        buffer.Return();
        buffer.Dispose();
        for (var i = 0; i < 40; i++) game.Tick(true);
        var turn = game.Median(9, () => game.Tick(false), () => { for (var i = 0; i < 5; i++) game.Tick(true); });
        var backward = 0.0;
        game.Tick(false);
        backward = game.Median(40, () => game.Tick(false));
        if (!warm) Console.WriteLine($"  one tick back at a time {step:0.0000} ms; world turned around {turn:0.000} ms, played backward {backward:0.000} ms");
        game.Dispose();
    }
}

sealed unsafe class Game : IDisposable
{
    readonly TimelineWorld _world;
    readonly KindStore _store;
    readonly double _edits;
    readonly int _moving;
    const int Lasts = 30;
    public readonly PlaybackTable Players;
    public readonly Motion[] Motion;
    public readonly Stamina[] Stamina;
    public readonly Health[] Health;
    readonly WalkStat[] _walk;
    readonly JumpPower[] _jump;
    public long Now;

    public Game(byte[] library, int rows, int active, int moving, double edits)
    {
        _world = new(library);
        Players = new(rows, active + 2);
        _store = new(_world, Players);
        (_edits, _moving) = (edits, moving);
        (Motion, Stamina, Health, _walk, _jump) = (new Motion[rows], new Stamina[rows], new Health[rows], new WalkStat[rows], new JumpPower[rows]);
        Array.Fill(_walk, new WalkStat { Value = 1 });
        Array.Fill(_jump, new JumpPower { Value = 1 });
        for (var e = 0; e < rows; e++)
            for (var k = 0; k < active; k++) Players.Start(e, Pick(e, (uint)(e * 7 + k * 5)), (ushort)((e * 31 + k * 17) % 40));
    }

    ushort Pick(int entity, uint any) => (ushort)(1 + any % 32 + ((uint)(entity * 2654435761L >> 7) % 100 < _moving ? 0 : 32));

    (int Entity, ushort Timeline) Edit(long tick, int n)
    {
        var any = (ulong)(tick * 1_000_003 + n) * 0x9E3779B97F4A7C15;
        any ^= any >> 29;
        var entity = (int)(any % (ulong)Motion.Length);
        return (entity, Pick(entity, (uint)(any >> 40)));
    }

    public void Tick(bool forward)
    {
        for (var n = (int)(_edits / 100 * Motion.Length); n > 0; n--)
        {
            var (entity, timeline) = Edit(Now, n);
            Players.Start(entity, timeline);
            if (Now < Lasts) continue;
            (entity, timeline) = Edit(Now - Lasts, n);
            Players.Stop(entity, timeline);
        }
        _world.Tick(Players, forward);
        new Movement { Motion = Motion, WalkStat = _walk, JumpPower = _jump, Stamina = Stamina }.Run(_world, Players, forward);
        new Vitals { Health = Health }.Run(_world, Players, forward);
        Now++;
    }

    public double Median(int runs, Action body, Action? after = null, Action? before = null)
    {
        var times = new double[runs];
        for (var i = 0; i < runs; i++)
        {
            before?.Invoke();
            var watch = Stopwatch.GetTimestamp();
            body();
            times[i] = Stopwatch.GetElapsedTime(watch).TotalMilliseconds;
            after?.Invoke();
        }
        Array.Sort(times);
        return times[runs / 2];
    }

    public void Dispose()
    {
        _store.Dispose();
        Players.Dispose();
        _world.Dispose();
    }
}
