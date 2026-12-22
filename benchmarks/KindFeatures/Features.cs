using System.Globalization;

namespace KindFeatures;

readonly record struct Shape(int Rows, int Active, bool Long)
{
    public static Shape Parse(string text)
    {
        var at = text.IndexOf('x');
        var isLong = text.EndsWith('L');
        return new(int.Parse(text[..at], CultureInfo.InvariantCulture), int.Parse(text[(at + 1)..^(isLong ? 1 : 0)], CultureInfo.InvariantCulture), isLong);
    }

    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Rows}x{Active}{(Long ? "L" : "")}");
}

sealed record Scenario
{
    public LibraryPlan Library { get; init; } = new();
    public bool Random { get; init; }
    public double Keys { get; init; }
    public double Churn { get; init; }
    public double Pause { get; init; }
    public double Seek { get; init; }
    public double Reverse { get; init; }
    public double Rated { get; init; }
    public ushort[] Rates { get; init; } = [];
    public int Period { get; init; }
    public int Back { get; init; }
    public double Pulses { get; init; }
    public double Disabled { get; init; }
    public double Bound { get; init; }
    public int Rollback { get; init; }
    public bool Reload { get; init; }
    public int Workers { get; init; } = 1;

    public bool Patterned => Reload || Period == Script.Window;
    public bool Restarts => Library.OneShots > 0 || Library.Holds > 0;
    public bool Starts => Restarts || Library.Channels > 0 || Keys > 0 || Churn > 0;
}

sealed record Feature(string Name, string What, double[] Mixes, double Quick, Func<Scenario, double, Scenario> With, bool Loops = false)
{
    public Scenario On(Shape shape, double mix)
    {
        var library = new LibraryPlan();
        if (shape.Long) library = library with { Timelines = 64, Shortest = 120, Spread = 480, OneShots = Loops ? 0 : 1 };
        return With(new Scenario { Library = library }, mix);
    }
}

static class Features
{
    static readonly double[] All = [1, 10, 100], Whole = [100], Half = [10, 100];

    static Feature Kind(string extra, string what)
        => new("kind-" + extra, what, Half, 100, (s, m) => s with { Library = s.Library with { Extra = extra, ExtraShare = m / 100 } });

    static Feature Speed(string name, string what, params ushort[] rates)
        => new(name, what, All, 10, (s, m) => s with { Rated = m / 100, Rates = rates });

    public static readonly Feature[] List =
    [
        new("calm", "loops only, starts as in KindShape", Whole, 100, static (s, m) => s, true),
        new("random", "loops only, random timelines and start ticks", Whole, 100, static (s, m) => s with { Random = true }, true),
        new("oneshots", "share of timelines that end; the game starts them again a step later", All, 100, static (s, m) => s with { Library = s.Library with { OneShots = m / 100 } }),
        new("chains", "share of timelines that end into a next timeline", All, 100, static (s, m) => s with { Library = s.Library with { Chains = m / 100 } }),
        new("hold", "share of timelines that hold at the end, 30 steps, then stop and start again", All, 100, static (s, m) => s with { Library = s.Library with { Holds = m / 100 } }),
        new("channels", "share of timelines on channels, each replaced by a start every 64 steps", All, 100, static (s, m) => s with { Library = s.Library with { Channels = m / 100 } }),
        new("keys", "share of playbacks with an instance key, each stopped by key and started again every 64 steps", All, 100, static (s, m) => s with { Keys = m / 100 }),
        new("churn", "share of playbacks stopped and replaced each step", [0.1, 1], 1, static (s, m) => s with { Churn = m / 100 }),
        new("pause", "share of playbacks that pause 16 of every 64 steps", All, 10, static (s, m) => s with { Pause = m / 100 }),
        new("seek", "share of playbacks that seek every 64 steps", All, 10, static (s, m) => s with { Seek = m / 100 }),
        new("reverse", "share of playbacks that play backwards", All, 10, static (s, m) => s with { Reverse = m / 100 }),
        Speed("speed-half", "share of playbacks at 0.5x", 8),
        Speed("speed-1.5", "share of playbacks at 1.5x", 24),
        Speed("speed-2", "share of playbacks at 2x", 32),
        Speed("speed-mixed", "share of playbacks at 0.25x to 4x", 4, 12, 20, 24, 40, 64),
        new("rewind", "the world runs backwards 16 of every 64 steps", Whole, 100, static (s, m) => s with { Period = 64, Back = 16 }),
        new("flips", "the world runs 5 steps forward, 3 back", Whole, 100, static (s, m) => s with { Period = 8, Back = 3 }),
        Kind("events", "share of timelines with an OnClipStart and OnClipEnd consumer") with { Name = "events", Mixes = All, Quick = 10 },
        Kind("active", "share of timelines with an ExecuteActive consumer") with { Name = "active", Mixes = All, Quick = 10 },
        Kind("markers", "share of timelines with two marker pulses") with { Name = "markers", Mixes = All, Quick = 10 },
        new("pulses", "share of entities the game sends one pulse each step", All, 1, static (s, m) => s with { Pulses = m / 100 }),
        new("disabled", "share of entities with one kind disabled", [10], 10, static (s, m) => s with { Disabled = m / 100 }),
        new("params", "share of entities with a clip value of their own", [0, 1, 100], 1, static (s, m) => s with { Bound = m / 100, Library = s.Library with { Params = true } }),
        new("entity", "KindShape's entity domain: clips read entity columns", Whole, 100, static (s, m) => s with { Library = s.Library with { Entity = true } }),
        Kind("sum", "one more Sum kind, small integers"),
        Kind("max", "one more Max kind"),
        Kind("min", "one more Min kind"),
        Kind("or", "one more Or kind"),
        Kind("pick", "one more Pick kind with a short priority and ties"),
        Kind("wide", "one more Sum kind, values up to 45,005"),
        Kind("signed", "one more pulse kind with positive and negative values"),
        Kind("tenth", "one more float Sum kind in steps of 0.1"),
        Kind("long", "one more Sum kind over 8-byte integers"),
        Kind("each", "one more Each pulse kind whose Apply depends on order"),
        Kind("both", "one more kind that takes spans and pulses"),
        Kind("custom", "a system with a custom Combine between a Sum and a Max kind"),
        Kind("idle", "one more kind with Idle"),
        Kind("reader", "one more kind whose clip reads an entity column"),
        Kind("group", "one more kind in a group"),
        Kind("context", "one more kind whose Apply takes context"),
        new("rollback-1", "every step restores the last frame and plays it again", Whole, 100, static (s, m) => s with { Rollback = 1, Churn = 0.0001 }),
        new("rollback-8", "every step restores 8 frames back and plays them again", Whole, 100, static (s, m) => s with { Rollback = 8, Churn = 0.0001 }),
        new("reload", "the library is replaced once every 64 steps", Whole, 100, static (s, m) => s with { Reload = true }),
        new("workers", "calm loops on 4 workers", Whole, 100, static (s, m) => s with { Workers = 4 }, true),
        new("long", "loops of 300 to 599 ticks, 500 timelines", Whole, 100, static (s, m) => s with { Library = new() { Shortest = 300, Spread = 300 } }, true),
        new("long-100", "loops of 300 to 599 ticks, 100 timelines", Whole, 100, static (s, m) => s with { Library = new() { Timelines = 100, Shortest = 300, Spread = 300 } }, true),
        new("everything", "1 percent of ends, holds, chains, keys, pauses, seeks, reverse, speeds and pulses, 0.1 percent churn", Whole, 100, static (s, m) => s with
        {
            Library = s.Library with { OneShots = Math.Max(s.Library.OneShots, 0.01), Holds = 0.01, Chains = 0.01 },
            Keys = 0.01, Churn = 0.001, Pause = 0.01, Seek = 0.01, Reverse = 0.01, Rated = 0.01, Rates = [8, 24, 32], Pulses = 0.01,
        }),
    ];
}
