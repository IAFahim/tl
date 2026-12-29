namespace Tl.Testing.Tests;

[TlState]
public partial struct Glow
{
    public float Strength;
    public int Tick;
}

[TlState]
public partial struct Shield
{
    public float Strength;
    public int Tick;
}

[TlKind(Sets = true)]
public struct Shielding
{
    public static void Combine(ref Shield total, in Shield next) => total = next.Strength > total.Strength ? next : total;
    public static void Apply(in Shield total, ref Shield shield) => shield = total;
    public static void Idle(ref Shield shield) => shield = default;
}

[TlClip("Test/Glow")]
public struct GlowClip
{
    public float Strength;
}

public struct GlowTrack : ITlTrack<GlowClip>
{
    [Feeds(typeof(While<Glow>))]
    public static Glow Shine(in TlFrame<GlowClip> frame) => new() { Strength = frame.Clip.Strength + frame.Progress, Tick = frame.Tick + 1 };

    [Feeds(typeof(Shielding))]
    public static Shield Protect(in TlFrame<GlowClip> frame) => new() { Strength = frame.Clip.Strength + frame.Progress, Tick = frame.Tick + 1 };
}
