namespace Tl.Testing.Tests;

public enum Fault : byte
{
    None,
    KeepsTheHealth,
    KeepsTheHealthOnTheFirstTick,
    KeepsTheHealthOnTheLastTick,
    ChangesAFieldNobodyLooksAt
}

[TlClip("Sample/Summon")]
public struct SummonClip
{
    public int Heals;
    public int Wolves;
    public Fault Fault;
}

public struct SummonTrack : ITlTrack<SummonClip>
{
    [Pulse(typeof(Summoning), On = ClipEvent.Start)]
    public static Summoned Start(in TlFrame<SummonClip> frame) => new()
    {
        Wolves = frame.Direction * frame.Clip.Wolves,
        Seen = frame.Clip.Fault == Fault.ChangesAFieldNobodyLooksAt ? 1 : 0
    };

    [Feeds(typeof(Summoning))]
    public static Summoned Heal(in TlFrame<SummonClip> frame) => new() { Health = Keeps(frame) ? frame.Clip.Heals : frame.Direction * frame.Clip.Heals };

    static bool Keeps(in TlFrame<SummonClip> frame) => frame.Clip.Fault == Fault.KeepsTheHealth
        || frame.Clip.Fault == Fault.KeepsTheHealthOnTheFirstTick && frame.WithinClip == 0
        || frame.Clip.Fault == Fault.KeepsTheHealthOnTheLastTick && frame.WithinClip == frame.ClipLength - 1;
}

public struct Summoned
{
    public int Health;
    public int Wolves;
    public int Seen;
}

[TlKind(Accepts = KindEntries.Both)]
public struct Summoning
{
    public static void Combine(ref Summoned total, in Summoned next)
    {
        total.Health += next.Health;
        total.Wolves += next.Wolves;
        total.Seen += next.Seen;
    }

    public static void Apply(in Summoned total, ref Health health, ref Pack pack)
    {
        health.Value += total.Health;
        pack.Wolves += total.Wolves;
        pack.Seen += total.Seen;
    }
}

[TlState]
public partial struct Health
{
    public int Value;
}

[TlState]
public partial struct Pack
{
    public int Wolves;
    public int Seen;
}

public struct Wolf
{
    public int Leader;
    public bool IsAlive;
}

public sealed class Wolves
{
    public readonly Wolf[] All = new Wolf[16];

    public bool LeavesThemBehind;

    public void Follow(ReadOnlySpan<Pack> packs)
    {
        for (var leader = 0; leader < packs.Length; leader++)
        {
            var living = 0;
            for (var i = 0; i < All.Length; i++)
            {
                if (!All[i].IsAlive || All[i].Leader != leader) continue;
                if (living < packs[leader].Wolves) living++;
                else if (!LeavesThemBehind) All[i] = default;
            }
            for (var i = 0; i < All.Length && living < packs[leader].Wolves; i++)
                if (!All[i].IsAlive)
                {
                    All[i] = new Wolf { Leader = leader, IsAlive = true };
                    living++;
                }
        }
    }
}
