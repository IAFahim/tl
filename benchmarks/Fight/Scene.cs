using System.Globalization;

#if FIGHT_FUSED
namespace FightFused;
#else
namespace Fight;
#endif

sealed record Shape(string Name, string Game, int Fighters, int BrawlSize, int Heroes, int PassivesPerHero, int PassivesPerFoe, int Slots)
{
    public static readonly Shape[] All =
    [
        new("duel", "one against one", 2, 2, 1, 6, 6, 12),
        new("pack", "a hero against a pack", 24, 24, 1, 6, 0, 4),
        new("arena", "heroes and minions", 120, 24, 2, 6, 0, 4),
        new("horde", "heroes in a horde", 500, 50, 2, 8, 1, 4),
        new("raid", "ten against ten, many buffs", 2000, 20, 10, 12, 12, 16),
        new("battle", "five against five, everywhere", 10000, 10, 5, 1, 1, 6),
    ];

    public static Shape Of(string text) => All.FirstOrDefault(s => s.Name == text) ?? throw new ArgumentException($"No shape '{text}'. The shapes are {string.Join(", ", All.Select(static s => s.Name))}.");
}

sealed record Options
{
    public int Workers { get; init; } = 1;
    public bool Exact { get; init; }
    public bool WithoutHitStop { get; init; }
    public bool WithoutSpeed { get; init; }
    public bool WithoutHits { get; init; }
    public TrackKind[] Without { get; init; } = [];
    public TrackKind[] Twice { get; init; } = [];

    public static Options Of(string[] args)
    {
        string[] rules = ["hitstop", "speed", "hits"];
        var without = List("--without");
        return new()
        {
            Workers = int.Parse(Arg("--workers", "1"), CultureInfo.InvariantCulture), Exact = args.Contains("--exact"),
            WithoutHitStop = without.Contains("hitstop"), WithoutSpeed = without.Contains("speed"), WithoutHits = without.Contains("hits"),
            Without = Tracks.Of(without.Except(rules)), Twice = Tracks.Of(List("--twice")),
        };

        string[] List(string name) => Arg(name, "").Split(',', StringSplitOptions.RemoveEmptyEntries);

        string Arg(string name, string fallback)
        {
            var at = Array.IndexOf(args, name);
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : fallback;
        }
    }

    public string Left
    {
        get
        {
            var left = new List<string>();
            if (WithoutHitStop) left.Add("hit-stop");
            if (WithoutSpeed) left.Add("speed changes");
            if (WithoutHits) left.Add("hits");
            left.AddRange(Without.Select(static k => k.Name + " tracks"));
            return left.Count == 0 ? "nothing" : string.Join(" and ", left);
        }
    }

    public string Doubled => Twice.Length == 0 ? "nothing" : string.Join(" and ", Twice.Select(static k => k.Name + " tracks"));
}

static class Phase
{
    public const int Decide = 0, Send = 1, Tick = 2, Systems = 3, Move = 4, Count = 5;
    public static readonly string[] Names = ["decide", "send", "tick", "systems", "move"];
}
