using System.Reflection;
using System.Runtime.InteropServices;
using Tl;
using Tl.Gen.Tlb;

namespace Rv;

public abstract class Game(string name, Type[] clips, Type track)
{
    public readonly string Name = name;
    public readonly Type[] Clips = clips;
    public readonly Type Track = track;
    public abstract void Open(int n, int seed);
    public abstract void Run(TimelineWorld world, PlaybackTable players, bool forward, TlWorkers? workers);
    public abstract byte[] State();
    public abstract string Show(int e);
    public virtual (uint Duration, (uint Start, uint End, object Data)[] Tracks)[]? Fixed(int seed) => null;
    public virtual bool Quiet => false;
}

public delegate void RunSystem<TO, TA>(TO[] o, TA[] a, TimelineWorld world, PlaybackTable players, bool forward, TlWorkers? workers);

public sealed class Game<TO, TA>(string name, Type[] clips, Type track, RunSystem<TO, TA> run) : Game(name, clips, track) where TO : unmanaged where TA : unmanaged
{
    TO[] _o = [];
    TA[] _a = [];
    public override void Open(int n, int seed)
    {
        _o = new TO[n];
        _a = new TA[n];
        var r = new Random(seed * 31 + 7);
        for (var i = 0; i < n; i++)
        {
            _o[i] = (TO)Library.Value(typeof(TO), r, 1);
            _a[i] = (TA)Library.Value(typeof(TA), r, 1);
        }
    }
    public override void Run(TimelineWorld world, PlaybackTable players, bool forward, TlWorkers? workers) => run(_o, _a, world, players, forward, workers);
    public override byte[] State() => [.. MemoryMarshal.AsBytes(_o.AsSpan()), .. MemoryMarshal.AsBytes(_a.AsSpan())];
    public override string Show(int e) => Library.Text(_o[e]) + " | " + Library.Text(_a[e]);
}

sealed class Slice(Type[] types) : Assembly
{
    public override Type[] GetTypes() => types;
}

public static class Library
{
    static readonly float[] Coarse = [0.1f, 0.2f, 0.3f, 0.7f, -0.1f, -0.7f, 1.1f, 3.3f, -0f, 0f, 1e8f, -1e8f, 1e-7f, 0.333f];
    static readonly float[] Special = [float.PositiveInfinity, float.NegativeInfinity, -0f, 0f, float.MaxValue, float.Epsilon, 1f, -1f, 0.5f, 3f];
    static readonly float[] Weights = [0.3f, 0.7f, 0.1f, 0.9f, 0.2f, 0.8f, 0.6f, 0.4f, 1f, 2f, 5f, 3f];

    public static string Text(object v)
    {
        var t = v.GetType();
        if (v is float f) return f.ToString("R") + "#" + BitConverter.SingleToInt32Bits(f).ToString("x8");
        if (v is double d) return d.ToString("R") + "#" + BitConverter.DoubleToInt64Bits(d).ToString("x16");
        if (t.IsPrimitive || t.IsEnum) return v.ToString()!;
        return "{" + string.Join(" ", t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).Select(x => x.Name + "=" + Text(x.GetValue(v)!))) + "}";
    }

    public static object Value(Type type, Random r, int palette)
    {
        if (type == typeof(float)) return palette switch
        {
            0 => r.Next(-8, 9) * 0.25f,
            1 => r.Next(3) == 0 ? r.NextSingle() * 7f - 3f : Coarse[r.Next(Coarse.Length)],
            2 => Weights[r.Next(Weights.Length)],
            3 => Special[r.Next(Special.Length)],
            _ => r.NextSingle() * 2f - 1f,
        };
        if (type == typeof(double)) return (double)(float)Value(typeof(float), r, palette) * (palette == 1 ? 1.1 : 1);
        if (type == typeof(Half)) return (Half)(float)Value(typeof(float), r, palette);
        if (type == typeof(decimal)) return (decimal)(r.Next(-40, 41)) / 8;
        if (type == typeof(bool)) return r.Next(2) == 0;
        if (type == typeof(char)) return (char)r.Next(65536);
        if (type.IsEnum) return Enum.ToObject(type, r.Next(4));
        long n = palette switch { 0 => r.Next(-3, 4), 1 => r.Next(-40, 61), 2 => r.Next(-300000, 300001), 3 => r.Next(5) switch { 0 => int.MaxValue, 1 => int.MinValue, 2 => 65536, 3 => -65537, _ => r.Next(-9, 10) }, _ => r.Next(0, 5) };
        if (type == typeof(int)) return (int)n;
        if (type == typeof(uint)) return (uint)n;
        if (type == typeof(long)) return palette > 1 ? n * 0x1_0000_0003L : n;
        if (type == typeof(ulong)) return (ulong)n;
        if (type == typeof(short)) return (short)n;
        if (type == typeof(ushort)) return (ushort)n;
        if (type == typeof(sbyte)) return (sbyte)n;
        if (type == typeof(byte)) return (byte)n;
        if (type == typeof(nint)) return (nint)n;
        if (type == typeof(nuint)) return (nuint)(ulong)n;
        if (type == typeof(Int128)) return (Int128)n;
        var value = Activator.CreateInstance(type)!;
        foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)) field.SetValue(value, Value(field.FieldType, r, palette));
        return value;
    }

    static object Complement(object v)
    {
        if (v is float f) return 1f - f;
        if (v is double d) return 1.0 - d;
        var t = v.GetType();
        if (t.IsPrimitive || t.IsEnum || t.Namespace == "System") return v;
        foreach (var field in t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)) field.SetValue(v, Complement(field.GetValue(v)!));
        return v;
    }

    static byte[] Raw<T>(T value) where T : unmanaged => MemoryMarshal.AsBytes(new Span<T>(ref value)).ToArray();
    public static byte[] Bytes(object value) => (byte[])typeof(Library).GetMethod(nameof(Raw), BindingFlags.NonPublic | BindingFlags.Static)!.MakeGenericMethod(value.GetType()).Invoke(null, [value])!;

    public static byte[] Make(Game game, int seed, int timelines, out string text)
    {
        var r = new Random(seed * 977 + 13);
        var palette = seed % 5;
        var names = Enumerable.Range(0, timelines).Select(static i => "t" + i).ToList();
        var manifest = LibraryBake.Manifest(names, [], 60);
        var space = game.Clips[0].Namespace!;
        var all = game.Clips[0].Assembly.GetTypes();
        var mine = all.Where(t => t.Namespace == space || t.Namespace == "Tl.Derived" && t.Name.Contains(space.Replace('.', '_'))).ToArray();
        var kinds = LibraryBake.Kinds([new Slice(mine)]);
        var parts = new List<LibraryPart>();
        var log = new List<string>();
        if (game.Fixed(seed) is { } given)
        {
            for (var t = 0; t < timelines; t++)
            {
                var (length, tracks) = given[t % given.Length];
                var timeline = new TypedTimeline { Name = names[t], Duration = length, Loops = true };
                foreach (var (from, to, data) in tracks)
                {
                    var type = data.GetType();
                    var trackType = type.Assembly.GetType(type.Namespace + ".Tr" + type.Name[4..])!;
                    var track = new TypedTrack { Type = trackType, Data = Bytes(Activator.CreateInstance(trackType)!) };
                    track.Clips.Add(new TypedClip { Type = type, Start = from, End = to, Data = Bytes(data) });
                    timeline.Tracks.Add(track);
                }
                var tlb = LibraryBake.BakeTyped(timeline, manifest);
                parts.Add(new LibraryPart { Name = names[t], Tlb = tlb, Kinds = LibraryBake.KindPayload(names[t], tlb, kinds), Next = (ushort)LibraryAssembler.NextOf(tlb) });
            }
            text = "fixed";
            return LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
        }
        for (var t = 0; t < timelines; t++)
        {
            var duration = (uint)(t == 0 ? r.Next(1, 4) : t == 1 ? r.Next(60, 200) : r.Next(5, 70));
            var timeline = new TypedTimeline { Name = names[t], Duration = duration };
            switch (t == 1 ? 9 : r.Next(5))
            {
                case 0: timeline.Hold = true; break;
                case 1: timeline.Next = names[r.Next(timelines)]; break;
                default: timeline.Loops = true; break;
            }
            for (var n = r.Next(1, 4); n > 0; n--)
            {
                var clip = game.Clips[r.Next(game.Clips.Length)];
                var trackType = clip.Assembly.GetType(clip.Namespace + ".Tr" + clip.Name[4..])!;
                var track = new TypedTrack { Type = trackType };
                var twin = new TypedTrack { Type = track.Type };
                track.Data = Bytes(Value(trackType, r, palette)); twin.Data = track.Data;
                uint end = 0;
                for (var at = palette == 2 || r.Next(2) == 0 ? 0 : (uint)r.Next((int)duration); at < duration;)
                {
                    end = Math.Min(duration, at + 1 + (uint)r.Next(r.Next(3) == 0 ? 60 : 12));
                    var data = Value(clip, r, palette);
                    track.Clips.Add(new TypedClip { Type = clip, Start = at, End = end, Data = Bytes(data) });
                    log.Add($"{names[t]} {(timeline.Loops ? "loops" : timeline.Hold ? "holds" : timeline.Next)} d{duration} [{at},{end}) {Text(data)}");
                    if (palette == 2)
                    {
                        data = Complement(data);
                        twin.Clips.Add(new TypedClip { Type = clip, Start = at, End = end, Data = Bytes(data) });
                        log.Add($"{names[t]} twin [{at},{end}) {Text(data)}");
                    }
                    at = end + (uint)(palette == 2 ? 0 : r.Next(4));
                    if (palette != 2 && end - (track.Clips[^1].Start) > 3 && end < duration && r.Next(3) == 0 && (track.Clips.Count < 2 || track.Clips[^2].End < end - 2)) at = end - 2;
                    if (at < end && duration - at < 5) at = end;
                }
                timeline.Tracks.Add(track);
                if (twin.Clips.Count > 0) timeline.Tracks.Add(twin);
            }
            byte[] tlb;
            try { tlb = LibraryBake.BakeTyped(timeline, manifest); }
            catch (Exception ex) { throw new Exception(game.Name + ": " + ex.Message + "\n" + string.Join("\n", log), ex); }
            parts.Add(new LibraryPart { Name = names[t], Tlb = tlb, Kinds = LibraryBake.KindPayload(names[t], tlb, kinds), Next = (ushort)LibraryAssembler.NextOf(tlb) });
        }
        text = string.Join("\n", log);
        return LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
    }
}

public static unsafe class Program
{
    const int Timelines = 7;

    static ulong Hash(byte[] bytes)
    {
        var h = 14695981039346656037ul;
        foreach (var b in bytes) h = (h ^ b) * 1099511628211ul;
        return h;
    }

    static void Control(PlaybackTable players, KindStore kinds, Random r, int n, int calm, bool toggles)
    {
        for (var e = 0; e < n; e++)
        {
            var timeline = (ushort)(1 + r.Next(Timelines));
            switch (r.Next(calm))
            {
                case 0: players.Start(e, timeline, (ushort)r.Next(5)); break;
                case 1: case 10: players.Start(e, timeline); break;
                case 2: if (r.Next(4) == 0) players.Stop(e, timeline); break;
                case 3: players.SetSpeed(e, timeline, (ushort)(8 * r.Next(1, 6))); break;
                case 4: players.SetSpeed(e, timeline, 16); break;
                case 5: players.Reverse(e, timeline, r.Next(2) == 0); break;
                case 6: players.Seek(e, timeline, (ushort)r.Next(5)); break;
                case 7: if (r.Next(3) == 0) players.Pause(e, timeline); break;
                case 8: players.Resume(e, timeline); break;
                case 9: if (r.Next(9) == 0) players.StopAll(e); break;
                case 11:
                    if (!toggles) break;
                    var k = r.Next(8);
                    var on = r.Next(2) == 0;
                    var table = kinds.Table(k);
                    if (table != null && kinds.RowsAreEntities(k)) table->SetEnabled(e, on);
                    break;
            }
        }
    }

    public static int Main(string[] args)
    {
        var filter = args.Length > 1 ? args[1] : "";
        var seeds = args.Length > 2 ? args[2].Split(',').Select(int.Parse).ToArray() : [0, 1, 2, 3, 4, 5, 6];
        var dump = args.Length > 3 ? int.Parse(args[3]) : -1;
        var one = args.Length > 4 ? args[4] : "";
        using var output = new StreamWriter(args[0]);
        var packedField = typeof(KindStore).GetProperty("PackedEntities", BindingFlags.NonPublic | BindingFlags.Instance);
        long packed = 0, seen = 0;
        foreach (var game in Games.All.Where(g => g.Name.Contains(filter)))
        {
            long mine = 0, had = 0;
            var fail = "";
            foreach (var seed in seeds)
            {
                byte[] library;
                string text;
                try { library = Library.Make(game, seed, Timelines, out text); }
                catch (Exception ex) { output.WriteLine($"{game.Name} s{seed} LIBRARY {ex.GetType().Name} {ex.Message.ReplaceLineEndings(" ")}"); fail = ex.Message; continue; }
                foreach (var (n, workers, steps) in new[] { (8, 0, 260), (17, 0, 200), (64, 0, 260), (72, 0, 200), (200, 4, 160) })
                {
                    var name = $"{game.Name} s{seed} n{n} w{workers}";
                    if (one != "" && one != $"n{n}") continue;
                    using var world = new TimelineWorld(library);
                    using var players = new PlaybackTable(n, seed == 5 ? 3 : 8);
                    using var kinds = new KindStore(world, players);
                    using var pool = workers > 0 ? new TlWorkers(workers) : null;
                    game.Open(n, seed);
                    var start = new Random(seed * 131 + n);
                    for (var e = 0; e < n; e++)
                        for (var c = start.Next(1, 5); c > 0; c--) { var tl = (ushort)(1 + start.Next(Timelines)); players.Start(e, tl, (ushort)start.Next(3)); }
                    var forward = true;
                    var hashes = new List<string>();
                    var error = "";
                    for (var step = 0; step < steps && error == ""; step++)
                    {
                        if (!game.Quiet) Control(players, kinds, new Random(seed * 100_003 + step * 7 + n), n, step % 100 < 30 ? 30 : 2500, seed >= 4);
                        var turn = new Random(seed * 7_000_003 + step);
                        if (!game.Quiet && turn.Next(45) == 0) forward = !forward;
                        try
                        {
                            world.Tick(players, forward);
                            game.Run(world, players, forward, pool);
                        }
                        catch (Exception ex) { error = ex.GetType().Name + " " + ex.Message.ReplaceLineEndings(" "); }
                        if (packedField != null) mine += (int)packedField.GetValue(kinds)!;
                        had += n;
                        hashes.Add(Hash(game.State()).ToString("x16"));
                        if (dump == step)
                        {
                            Console.WriteLine(text);
                            Console.WriteLine($"== {name} step {step} forward {forward}");
                            for (var e = 0; e < n; e++)
                            {
                                Console.Write($"e{e}: {game.Show(e)}   plays");
                                var v = players.View;
                                for (var s = 0; s < v.CountOf(e); s++) { var p = v.SlotOf(e, s); Console.Write($" t{p->Timeline - 1}@{p->Tick}/{p->Flags}"); }
                                Console.WriteLine();
                            }
                        }
                    }
                    if (error != "") fail = error;
                    output.WriteLine($"{name} {error}|{string.Join(' ', hashes)}");
                }
            }
            packed += mine; seen += had;
            Console.WriteLine($"{game.Name}: packed {(had == 0 ? 0 : 100.0 * mine / had):0}% {fail}");
        }
        return 0;
    }
}
