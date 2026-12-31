using Tl;

namespace PlayedGame
{
    [TlClip("Fight/Strike")]
    public struct StrikeClip
    {
        public int Damage;
        public float Push;
    }

    public struct StrikeTrack : ITlTrack<StrikeClip>
    {
        [Pulse(typeof(Harm), On = ClipEvent.Start)]
        public static int Hit(in TlFrame<StrikeClip> frame) => frame.Direction * frame.Clip.Damage;

        [Feeds(typeof(Shove))]
        public static float Lean(in TlFrame<StrikeClip> frame) => frame.Direction * frame.Clip.Push;
    }

    [TlKind(Accepts = KindEntries.Pulses, Combine = KindCombine.Sum)]
    public struct Harm
    {
        public static void Combine(ref int total, in int next) => total += next;
        public static void Apply(in int total, ref Fighter fighter) => fighter.Health -= total;
    }

    [TlKind(Combine = KindCombine.Sum)]
    public struct Shove
    {
        public static void Combine(ref float total, in float next) => total += next;
        public static void Apply(in float total, ref Fighter fighter) => fighter.Place += total;
    }

    [TlState]
    public partial struct Fighter
    {
        public int Health;
        public float Place;
    }
}
