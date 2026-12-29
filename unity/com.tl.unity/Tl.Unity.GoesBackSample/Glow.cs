using Tl;
using Tl.Unity;
using Unity.Entities;

namespace GoesBackSample
{
    public struct Glow : IComponentData
    {
        public float Strength;
        public int Tick;
    }

    [TlClip("Sample/Glow")]
    public struct GlowClip
    {
        public float Strength;
    }

    public struct GlowTrack : ITlTrack<GlowClip>
    {
        [Feeds(typeof(While<Glow>))]
        public static Glow Shine(in TlFrame<GlowClip> frame) => new Glow { Strength = frame.Clip.Strength + frame.Progress, Tick = frame.Tick + 1 };
    }
}
