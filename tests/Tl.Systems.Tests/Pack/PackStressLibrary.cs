using System.Reflection;
using System.Text;
using Tl.Gen.Tlb;

namespace Tl.Systems.Tests;

public struct PackRandom(ulong seed)
{
    ulong _state = seed;

    public static PackRandom Of(string name, int seed)
    {
        var hash = 14695981039346656037UL;
        foreach (var c in name) hash = (hash ^ c) * 1099511628211UL;
        return new PackRandom(hash ^ (ulong)(uint)seed * 0x9E3779B97F4A7C15UL);
    }

    public uint Next()
    {
        _state += 0x9E3779B97F4A7C15UL;
        var z = _state;
        z = (z ^ z >> 30) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ z >> 27) * 0x94D049BB133111EBUL;
        return (uint)((z ^ z >> 31) >> 32);
    }

    public int Below(int bound) => bound <= 1 ? 0 : (int)(Next() % (uint)bound);
    public int Between(int low, int high) => low + Below(high - low + 1);
    public bool Chance(int perMille) => Below(1000) < perMille;
    public T Pick<T>(IReadOnlyList<T> items) => items[Below(items.Count)];
}

public sealed class PackClip(int start, int end, object[] data)
{
    public readonly int Start = start, End = end;
    public readonly object[] Data = data;
}

public sealed class PackTrack(string clip)
{
    public readonly string Clip = clip;
    public readonly List<PackClip> Clips = new();
}

public sealed class PackTimeline(string name)
{
    public readonly string Name = name;
    public int Duration;
    public bool Loops, Hold, Tame;
    public string? Next, Channel;
    public readonly List<PackTrack> Tracks = new();
    public readonly List<(int Tick, int Delta)> Markers = new();
}

public sealed class PackLibrary
{
    static readonly string[] Tame = ["Coin", "Cargo", "Crate", "Peak", "Ridge", "Flag", "Choice", "Wind", "Gust", "Drift", "Mix", "Blend"];
    static readonly string[] Taps = ["Hit", "Combo", "Glow", "Prize", "Chime", "Gong", "Bell"];
    static readonly string[] Wild = ["Stir", "Line", "Each", "Big", "Fire", "Pull", "Debt", "Tuned", "Bent", "Stray", "Purse", "Turn"];
    static readonly string[] Everything = [.. Tame, .. Taps, .. Wild];
    static readonly int[] Short = [1, 2, 3, 5, 7, 9, 13, 20, 31];
    static readonly int[] Usual = [3, 9, 20, 40, 63, 64, 65, 90, 127, 128, 129, 300, 420, 700];
    static readonly float[] Coarse = [0.1f, 0.2f, 0.3f, 0.7f, -0.1f, -0.7f, 1.1f, 3.3f, -0f, 0f, 1e8f, -1e8f, 1e-7f, 0.333f];

    public readonly List<PackTimeline> Timelines = new();

    public static PackLibrary Make(string flavor, int seed, int variant, IReadOnlyCollection<(int Timeline, int Track)> without)
    {
        var plan = PackRandom.Of("plan " + flavor, seed);
        var fill = PackRandom.Of("fill " + flavor, seed * 4 + variant);
        var library = new PackLibrary();
        var palette = new List<string>();
        for (var n = plan.Between(1, 4); n > 0; n--) palette.Add(plan.Pick(Tame));
        for (var n = plan.Between(0, 2); n > 0; n--) palette.Add(plan.Pick(Taps));
        if (flavor == "chimes") palette.AddRange(["Chime", "Gong", "Bell"]);
        if (flavor == "taps") palette.AddRange(["Hit", "Combo", "Glow", "Prize"]);
        if (flavor == "alone") palette = [plan.Pick(Wild), plan.Pick(Everything)];
        if (flavor == "alone") palette.RemoveAt(plan.Below(3) == 0 && !Taps.Contains(palette[1]) ? 0 : 1);
        if (flavor == "waits") palette = ["Blend"];
        var count = plan.Between(5, 12);
        var silent = flavor == "alone" && plan.Chance(700);
        var wildest = flavor switch { "wild" => 700, "plain" or "long" => 150, "waits" => 0, _ => 300 };
        var size = plan.Below(8) switch { < 4 => 0, < 6 => 1, 6 => 2, _ => 3 };
        for (var t = 0; t < count; t++)
        {
            var timeline = new PackTimeline("t" + (t + 1).ToString("00")) { Tame = !plan.Chance(wildest) || t == 0 };
            var clips = timeline.Tame || flavor == "alone" ? palette : [plan.Pick(Wild), plan.Pick(Wild), plan.Pick(palette)];
            timeline.Duration = plan.Chance(flavor is "once" or "chains" ? 700 : 300) ? plan.Pick(Short) : plan.Pick(Usual);
            if (flavor == "long" && t < 2) timeline.Duration = plan.Between(20000, 40000);
            if (variant != 0 && fill.Chance(500)) timeline.Duration = Math.Max(1, timeline.Duration + fill.Between(-2, 2));
            var next = plan.Below(count) + 1;
            var ends = plan.Below(1000);
            var channel = plan.Below(8);
            timeline.Loops = ends < flavor switch { "once" => 100, "chains" => 250, _ => 750 };
            if (!timeline.Loops && ends % 1000 >= (flavor == "chains" ? 300 : 850)) timeline.Next = "t" + next.ToString("00");
            else if (!timeline.Loops && (ends & 1) != 0) timeline.Hold = true;
            if (channel < 2) timeline.Channel = channel == 0 ? "left" : "right";
            var tracks = plan.Between(1, timeline.Tame ? 4 : 3);
            for (var k = 0; k < tracks; k++)
            {
                var track = new PackTrack(plan.Pick(clips));
                Lay(ref fill, timeline.Duration, track, size, flavor == "waits" ? 800 : 300);
                if (!without.Contains((t, k))) timeline.Tracks.Add(track);
            }
            for (var m = silent ? 0 : plan.Below(8) - 5; m > 0; m--)
            {
                var marker = (fill.Chance(300) ? 0 : fill.Below(timeline.Duration), fill.Between(-5, 5));
                if (!without.Contains((t, -1))) timeline.Markers.Add(marker);
            }
            library.Timelines.Add(timeline);
        }
        return library;
    }

    static void Lay(ref PackRandom random, int duration, PackTrack track, int size, int overlaps)
    {
        var most = duration > 1000 ? 24 : random.Between(1, 6);
        int end = 0, before = 0;
        for (var n = 0; n < most && end < duration; n++)
        {
            var reach = Math.Max(1, duration > 1000 ? duration / 12 : random.Chance(400) ? duration : Math.Min(duration, 12));
            var start = random.Chance(500) ? end : end + random.Below(Math.Min(reach, duration - end));
            if (n > 0 && random.Chance(overlaps) && end - 1 > before) start = Math.Max(before + 1, end - random.Between(1, end - before));
            var last = n > 0 && start < end ? Math.Min(duration, end + random.Between(1, reach)) : Math.Min(duration, start + random.Between(1, reach));
            if (last <= start || n > 0 && last <= end) break;
            track.Clips.Add(new PackClip(start, last, Data(ref random, track.Clip, size)));
            before = Math.Max(end, start);
            end = last;
        }
        if (track.Clips.Count == 0) track.Clips.Add(new PackClip(0, duration, Data(ref random, track.Clip, size)));
    }

    static int Number(ref PackRandom random, int size) => size switch
    {
        0 => random.Between(-3, 3),
        1 => random.Between(-40, 60),
        2 => random.Between(-300000, 300000),
        _ => random.Below(5) switch { 0 => int.MaxValue, 1 => int.MinValue, 2 => 65536, 3 => -65537, _ => random.Between(-9, 9) },
    };

    static float Fine(ref PackRandom random) => random.Between(-40, 40) * 0.125f;

    static float Any(ref PackRandom random) => random.Chance(500) ? Fine(ref random) : random.Pick(Coarse);

    static object[] Data(ref PackRandom random, string clip, int size) => clip switch
    {
        "Coin" => [Number(ref random, size), Number(ref random, Math.Min(size, 1))],
        "Cargo" => [Number(ref random, Math.Min(3, size + 1)), Number(ref random, Math.Min(size, 1))],
        "Crate" => [Number(ref random, Math.Min(size, 1)), Number(ref random, size), random.Below(4)],
        "Peak" or "Ridge" => [Number(ref random, size), Number(ref random, size)],
        "Flag" => [size == 3 ? unchecked((int)random.Next()) : random.Below(32), random.Below(4)],
        "Choice" => [Number(ref random, Math.Min(size, 1)), random.Between(-1, 2), Any(ref random)],
        "Wind" => [Fine(ref random), 0f],
        "Gust" => [size != 0 ? Any(ref random) : random.Chance(200) ? 1e8f : Fine(ref random)],
        "Drift" => [Fine(ref random), Any(ref random), Number(ref random, size)],
        "Glow" => [Any(ref random), Any(ref random)],
        "Prize" => [Number(ref random, size), random.Between(-1, 2)],
        "Chime" or "Gong" or "Bell" or "Debt" or "Stray" => [Number(ref random, Math.Min(size, 1))],
        "Each" or "Big" => [Number(ref random, size), Any(ref random)],
        "Tuned" or "Bent" => [Number(ref random, Math.Min(size, 1)), Any(ref random), random.Chance(500)],
        "Purse" => [Number(ref random, size), Any(ref random)],
        "Turn" => [Any(ref random), random.Below(9)],
        _ => [Number(ref random, size), Number(ref random, Math.Min(size, 1))],
    };

    public byte[] Bake(Assembly domain, BakeKinds kinds)
    {
        var manifest = LibraryBake.Manifest(Timelines.Select(static t => t.Name).ToList(), ["left", "right"], 60);
        var parts = new List<LibraryPart>();
        foreach (var timeline in Timelines)
        {
            var typed = new TypedTimeline { Name = timeline.Name, Duration = (uint)timeline.Duration, Loops = timeline.Loops, Hold = timeline.Hold, Next = timeline.Next, Channel = timeline.Channel };
            var binds = new List<LibraryParam>();
            for (var k = 0; k < timeline.Tracks.Count; k++)
            {
                var track = timeline.Tracks[k];
                var clip = domain.GetType("PackGame." + track.Clip + "Clip", true)!;
                var own = track.Clip == "Drift";
                var laid = new TypedTrack { Type = own ? domain.GetType("PackGame.DriftTrack", true)! : typeof(TlNoSettings<>).MakeGenericType(clip), Data = own ? TestDomain.Pack(0.5f) : null };
                foreach (var c in track.Clips)
                {
                    laid.Clips.Add(new TypedClip { Type = clip, Start = (uint)c.Start, End = (uint)c.End, Data = TestDomain.Pack(c.Data) });
                    if (track.Clip is not ("Tuned" or "Bent")) continue;
                    binds.Add(new LibraryParam { Name = "amount", Track = (byte)k, ClipStart = (uint)c.Start, FieldOffset = 0, Width = 4 });
                    binds.Add(new LibraryParam { Name = "height", Track = (byte)k, ClipStart = (uint)c.Start, FieldOffset = 4, Width = 4 });
                    binds.Add(new LibraryParam { Name = "back", Track = (byte)k, ClipStart = (uint)c.Start, FieldOffset = 8, Width = 1 });
                }
                typed.Tracks.Add(laid);
            }
            var beat = domain.GetType("PackGame.BeatMarker", true)!;
            foreach (var (tick, delta) in timeline.Markers) typed.Markers.Add(new TypedMarker { Type = beat, Tick = (uint)tick, Data = BitConverter.GetBytes(delta) });
            var tlb = LibraryBake.BakeTyped(typed, manifest);
            binds.RemoveAll(b => TimelineRef.ParameterClipBytes(tlb, b.Track, b.ClipStart) == 0);
            parts.Add(new LibraryPart { Name = timeline.Name, Tlb = tlb, Kinds = LibraryBake.KindPayload(timeline.Name, tlb, kinds), Next = (ushort)LibraryAssembler.NextOf(tlb), Params = binds.Count == 0 ? null : binds.ToArray() });
        }
        var settings = LibrarySettings.Default;
        settings.ChannelCount = 2;
        settings.Params = [new() { Name = "amount", Type = ParamType.Int }, new() { Name = "height", Type = ParamType.Float }, new() { Name = "back", Type = ParamType.Bool }];
        return LibraryAssembler.Assemble(parts, 60, settings);
    }

    public string Describe(IEnumerable<int> used)
    {
        var text = new StringBuilder();
        var shown = new SortedSet<int>(used.Where(t => t >= 1 && t <= Timelines.Count));
        for (var again = true; again;)
        {
            again = false;
            foreach (var t in shown.ToArray())
                if (Timelines[t - 1].Next is { } next) again |= shown.Add(int.Parse(next[1..]));
        }
        foreach (var t in shown)
        {
            var timeline = Timelines[t - 1];
            text.Append($"  timeline {t}: {timeline.Duration} ticks{(timeline.Loops ? ", loops" : "")}{(timeline.Hold ? ", holds" : "")}{(timeline.Next == null ? "" : ", next " + int.Parse(timeline.Next[1..]))}{(timeline.Channel == null ? "" : ", channel " + timeline.Channel)}\n");
            foreach (var track in timeline.Tracks)
                text.Append($"    {track.Clip}: {string.Join(" ", track.Clips.Select(static c => $"[{c.Start},{c.End})({string.Join(", ", c.Data.Select(static d => d is float f ? f.ToString("R") : d.ToString()))})"))}\n");
            foreach (var (tick, delta) in timeline.Markers) text.Append($"    marker at {tick}: {delta}\n");
        }
        return text.ToString();
    }
}
