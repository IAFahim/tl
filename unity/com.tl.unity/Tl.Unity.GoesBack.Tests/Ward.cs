using GoesBackSample;
using Tl;

namespace GoesBackTests
{
    [TlClip("Sample/Ward")]
    public struct WardClip : IBlend<SummonClip>
    {
        public float Strength;
        public void Blend(in SummonClip a, in SummonClip b, float factor, out SummonClip result) => result = a;
    }

    public struct WardSummonTrack : ITrack<WardClip, SummonClip>
    {
        [Feeds(typeof(Summoning))]
        public static Summoned Heal(in Frame<WardClip, SummonClip> frame) => new Summoned { Health = frame.Direction * frame.Clip.Heals };
    }

    public struct WardTrack : ITlTrack<WardClip>
    {
        [Feeds(typeof(Shielding))]
        public static Shield Protect(in TlFrame<WardClip> frame) => new Shield { Strength = frame.Clip.Strength + frame.Progress, Tick = frame.Tick + 1 };
    }
}
