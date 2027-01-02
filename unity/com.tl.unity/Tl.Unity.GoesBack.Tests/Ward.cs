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

    public struct OtherWard : IBlend<WardClip>
    {
        public int Value;
        public void Blend(in WardClip a, in WardClip b, float factor, out WardClip result) => result = a;
    }

    public struct OtherWardTrack : ITrack<OtherWard, WardClip>
    {
        [Feeds(typeof(Summoning))]
        public static Summoned Heal(in Frame<OtherWard, WardClip> frame) => new Summoned { Health = frame.Direction * (int)frame.Clip.Strength };
    }

    public struct WardMarker : IMarker<WardClip>
    {
        [Pulse(typeof(Summoning), On = ClipEvent.Marker)]
        public static Summoned Heal(in MarkerFrame<WardClip> frame) => new Summoned { Health = frame.Direction * (int)frame.Marker.Strength };
    }

    public struct WardTrack : ITlTrack<WardClip>
    {
        [Feeds(typeof(Shielding))]
        public static Shield Protect(in TlFrame<WardClip> frame) => new Shield { Strength = frame.Clip.Strength + frame.Progress, Tick = frame.Tick + 1 };
    }
}
