using GoesBackSample;
using Tl;

namespace GoesBackTests
{
    [TlClip("Sample/Ward")]
    public struct WardClip
    {
        public float Strength;
    }

    public struct WardTrack : ITlTrack<WardClip>
    {
        [Feeds(typeof(Shielding))]
        public static Shield Protect(in TlFrame<WardClip> frame) => new Shield { Strength = frame.Clip.Strength + frame.Progress, Tick = frame.Tick + 1 };
    }
}
