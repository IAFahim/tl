#if FIGHT_FUSED
namespace FightFused;
#else
namespace Fight;
#endif

sealed record Shape(string Name, string Game, int Fighters, int BrawlSize, int Heroes, int PassivesPerHero, int PassivesPerFoe)
{
    public static readonly Shape[] All =
    [
        new("duel", "one against one", 2, 2, 1, 6, 6),
        new("pack", "a hero against a pack", 24, 24, 1, 6, 0),
        new("arena", "heroes and minions", 120, 24, 2, 6, 0),
        new("horde", "heroes in a horde", 500, 50, 2, 8, 1),
        new("raid", "ten against ten, many buffs", 2000, 20, 10, 12, 12),
        new("battle", "five against five, everywhere", 10000, 10, 5, 1, 1),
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
}

static class Phase
{
    public const int Decide = 0, Send = 1, Tick = 2, Systems = 3, Move = 4, Count = 5;
    public static readonly string[] Names = ["decide", "send", "tick", "systems", "move"];
}
