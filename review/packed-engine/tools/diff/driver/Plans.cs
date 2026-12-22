using DiffContract;
namespace DiffDriver;

public static class Plans
{
    public static readonly string[] Tracks = ["Num", "Tiny", "Long", "Vote", "Real", "Force", "Act", "Idle", "Hit", "Spark", "Both", "Pull", "Fire", "Debt", "Ping", "Pong", "Stay", "Bent", "Gold", "Aim"];
    static readonly string[][] Palettes =
    [
        ["Num"], ["Num", "Tiny"], ["Num", "Tiny", "Long", "Vote"], ["Real"], ["Force"], ["Real", "Force"], ["Act"], ["Act", "Idle"], ["Idle"], ["Hit"], ["Hit", "Spark"], ["Both"], ["Hit", "Both"],
        ["Pull", "Num"], ["Fire", "Debt"], ["Ping", "Pong", "Stay"], ["Ping"], ["Pong"], ["Bent"], ["Bent", "Num"], ["Gold", "Aim"], ["Gold"], ["Aim"], ["Vote"], ["Long"], ["Tiny"], Tracks, Tracks, Tracks,
    ];

    static int Number(Rand r, int size) => size switch
    {
        0 => r.In(-3, 3), 1 => r.In(-100, 100), 2 => r.In(-200000, 200000), 3 => r.In(0, 7),
        _ => r.Below(8) switch { 0 => int.MaxValue, 1 => int.MinValue, 2 => int.MaxValue - 1, 3 => int.MinValue + 1, 4 => int.MaxValue - r.Below(4), 5 => 65535 * r.In(-2, 2), _ => r.In(-9, 9) },
    };

    static ClipPlan Clip(Rand r, int start, int end, int size) => new() { Start = start, End = end, Raw = [Number(r, size), Number(r, size), Number(r, size)] };

    public static LibraryPlan Library(Rand r, string flavor)
    {
        var lib = new LibraryPlan();
        var count = flavor switch { "wide" => r.In(60, 90), "vast" => r.In(2, 4), _ => r.In(2, 12) };
        var palette = Palettes[r.Below(Palettes.Length)];
        if (flavor == "mixed") palette = Tracks;
        var size = r.Pick(0, 0, 1, 1, 2, 3, 4);
        for (var i = 0; i < count; i++)
        {
            var t = new TimelinePlan { Name = "t" + (i + 1).ToString("000") };
            t.Duration = flavor switch
            {
                "short" => r.Pick(1, 1, 2, 2, 3, 4, 5, 6),
                "vast" => r.Pick(1, 7, 100, 60000, 65534, 65535, 65533, 32768, 32767, 40000),
                "wide" => r.In(400, 1200),
                "medium" => r.Pick(30, 31, 32, 33, 34, 62, 63, 64, 65, 66, 95, 96, 97, 127, 128, 129),
                _ => r.Pick(1, 2, 3, 5, 8, 13, 21, 32, 33, 47, 64, 65, 90, 120, 200),
            };
            var end = r.Below(100);
            if (flavor == "chains" ? end < 30 : end < 60) t.Loops = true;
            else if (end < (flavor == "chains" ? 85 : 72)) t.Next = "t" + (r.Below(count) + 1).ToString("000");
            else if (end < 90) t.Hold = true;
            if (r.Chance(0.25)) t.Channel = r.Pick("left", "right");
            var tracks = r.In(1, flavor == "vast" ? 2 : 4);
            for (var k = 0; k < tracks; k++)
            {
                var track = new TrackPlan { Type = palette[r.Below(palette.Length)] };
                Fill(r, t.Duration, track, size);
                t.Tracks.Add(track);
            }
            if (r.Chance(0.2)) for (var m = r.In(1, 4); m > 0; m--) t.Markers.Add((r.Pick(0, t.Duration - 1, r.Below(t.Duration)), r.In(-9, 9)));
            lib.Timelines.Add(t);
        }
        return lib;
    }

    static void Fill(Rand r, int duration, TrackPlan track, int size)
    {
        if (r.Chance(0.25)) { track.Clips.Add(Clip(r, 0, duration, size)); return; }
        int most = r.In(1, 5), at = r.Chance(0.5) ? 0 : r.Below(duration), before = -1, end = -1;
        for (var n = 0; n < most && at < duration; n++)
        {
            var length = r.Pick(1, 1, 2, 3, 5, 9, 17, 33, Math.Max(1, duration / 3), Math.Max(1, duration / 2));
            if (duration > 1000) length *= r.Pick(1, 50, 700);
            var last = Math.Min(duration, at + length);
            if (last <= end) break;
            track.Clips.Add(Clip(r, at, last, size));
            before = Math.Max(end, at); end = last;
            var gap = r.Below(4);
            at = gap == 0 && end - before > 1 ? r.In(before + 1, end - 1) : gap == 1 ? end : end + r.Below(Math.Max(1, Math.Min(12 + (duration > 1000 ? duration / 4 : 0), duration - end + 1)));
        }
        if (track.Clips.Count == 0) track.Clips.Add(Clip(r, 0, duration, size));
    }

    public static LibraryPlan Changed(Rand r, LibraryPlan from)
    {
        var to = new LibraryPlan();
        foreach (var t in from.Timelines)
        {
            var c = new TimelinePlan { Name = t.Name, Duration = t.Duration, Loops = t.Loops, Hold = t.Hold, Next = t.Next, Channel = t.Channel };
            if (r.Chance(0.3)) c.Duration = Math.Clamp(t.Duration + r.In(-3, 3), 1, 65535);
            var size = r.Pick(0, 1, 2, 4);
            foreach (var k in t.Tracks) { var n = new TrackPlan { Type = k.Type }; if (c.Duration == t.Duration && r.Chance(0.5)) n.Clips.AddRange(k.Clips); else Fill(r, c.Duration, n, size); c.Tracks.Add(n); }
            foreach (var m in t.Markers) c.Markers.Add((Math.Min(m.Tick, c.Duration - 1), m.Value));
            to.Timelines.Add(c);
        }
        return to;
    }

    public static string Describe(LibraryPlan lib, IEnumerable<int> used)
    {
        var show = new SortedSet<int>(used.Where(u => u >= 1 && u <= lib.Timelines.Count));
        for (var again = true; again;) { again = false; foreach (var u in show.ToArray()) if (lib.Timelines[u - 1].Next is { } n) again |= show.Add(int.Parse(n[1..])); }
        var s = "";
        foreach (var u in show)
        {
            var t = lib.Timelines[u - 1];
            s += $"  timeline {u}: {t.Duration} ticks{(t.Loops ? ", loops" : "")}{(t.Hold ? ", holds" : "")}{(t.Next != null ? ", next " + int.Parse(t.Next[1..]) : "")}{(t.Channel != null ? ", channel " + t.Channel : "")}{(t.Markers.Count > 0 ? ", markers " + string.Join(" ", t.Markers) : "")}\n";
            foreach (var k in t.Tracks) s += $"    {k.Type}: {string.Join(" ", k.Clips.Select(c => $"[{c.Start},{c.End})({string.Join(",", c.Raw)})"))}\n";
        }
        return s;
    }
}
