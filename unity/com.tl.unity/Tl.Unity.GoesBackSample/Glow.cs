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

    public struct Shield : IComponentData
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

    [TlClip("Sample/Glow")]
    public struct GlowClip
    {
        public float Strength;
    }

    public struct GlowTrack : ITlTrack<GlowClip>
    {
        [Feeds(typeof(While<Glow>))]
        public static Glow Shine(in TlFrame<GlowClip> frame) => new Glow { Strength = frame.Clip.Strength + frame.Progress, Tick = frame.Tick + 1 };

        [Feeds(typeof(Shielding))]
        public static Shield Protect(in TlFrame<GlowClip> frame) => new Shield { Strength = frame.Clip.Strength + frame.Progress, Tick = frame.Tick + 1 };
    }
}
