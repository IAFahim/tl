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

[TlClip("Sample/Keep Maximum")]
public struct MaxClip
{
    public int Value;
}

public struct MaxTrack : ITlTrack<MaxClip>
{
    [Pulse(typeof(MaxKind), On = ClipEvent.Start)]
    public static MaxPulse Start(in TlFrame<MaxClip> frame) => new()
    {
        Value = frame.Direction > 0 ? frame.Clip.Value : 0
    };
}

public struct MaxPulse
{
    public int Value;
}

[TlKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
public struct MaxKind
{
    public static void Apply(in MaxPulse pulse, ref MaxLevel level)
        => level.Value = Math.Max(level.Value, pulse.Value);
}

[TlState]
public partial struct MaxLevel
{
    public int Value;
}

public enum BeepBehavior : byte
{
    Forward,
    Silent,
    OtherEvent,
    BothDirections
}

public struct Beep
{
    public int Code;
}

public struct OtherBeep
{
    public int Code;
}

[TlClip("Sample/Beep")]
public struct BeepClip
{
    public int Code;
    public BeepBehavior Behavior;
}

public struct BeepTrack : ITlTrack<BeepClip>
{
    public static void OnClipStart(in TlFrame<BeepClip> frame, ref Events<Beep> beeps, ref Events<OtherBeep> others)
    {
        var clip = frame.Clip;
        if (clip.Behavior == BeepBehavior.OtherEvent && frame.Direction > 0)
            others.Raise(new OtherBeep { Code = clip.Code });
        if (clip.Behavior == BeepBehavior.BothDirections || clip.Behavior == BeepBehavior.Forward && frame.Direction > 0)
            beeps.Raise(new Beep { Code = clip.Code });
    }
}

[TlClip("Sample/Beep with Maximum")]
public struct BeepWithMaximumClip
{
    public int Code;
    public bool OnlyOnSecondTrack;
    public bool RequiresCue;
    public int SeededCue;
    public int Maximum;
}

public struct BeepWithMaximumTrack : ITlTrack<BeepWithMaximumClip>
{
    public static void OnClipStart(in TlFrame<BeepWithMaximumClip> frame, ref Events<Beep> beeps, ref Events<OtherBeep> cues)
    {
        var clip = frame.Clip;
        if (frame.Direction <= 0 || clip.OnlyOnSecondTrack && frame.TrackIndex != 1) return;
        if (clip.RequiresCue && clip.SeededCue == 0 && cues.Count == 0) return;
        beeps.Raise(new Beep { Code = clip.Code });
    }

    [Pulse(typeof(MaxKind), On = ClipEvent.Start)]
    public static MaxPulse Maximum(in TlFrame<BeepWithMaximumClip> frame) => new MaxPulse
    {
        Value = frame.Direction > 0 ? frame.Clip.Maximum : 0
    };
}
