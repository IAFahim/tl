namespace Tl.Testing.Tests;

[TlState]
public partial struct Glow
{
    public float Strength;
    public int Tick;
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
}
