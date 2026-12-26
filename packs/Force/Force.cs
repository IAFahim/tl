using Tl.Mathematics;

namespace Tl.Pack.Force
{
    [TlState]
    public partial struct Force
    {
        public float3 Value;
    }

    [TlClip("Force/Force")]
    public struct ForceClip
    {
        [System.ComponentModel.DefaultValue(1f), System.ComponentModel.Description("Force vector multiplied by Strength and Falloff. Set unwanted axes to zero.")]
        public float3 Direction;
        [System.ComponentModel.DefaultValue(1f), System.ComponentModel.Description("Force multiplier before falloff. Zero disables force.")]
        public float Strength;
        public TlCurve Falloff;
    }

    [TlKind]
    public struct ForceKind
    {
        public static void Combine(ref float3 total, in float3 next) => total += next;
        public static void Apply(in float3 total, ref Force force) => force.Value = total;
        public static void Idle(ref Force force) => force.Value = default;
    }

    public struct ForceTrack : ITlTrack<ForceClip>
    {
        [Feeds(typeof(ForceKind))]
        public static float3 Evaluate(in TlFrame<ForceClip> frame)
            => frame.Clip.Direction * frame.Clip.Strength * frame.Clip.Falloff.Evaluate(frame.Progress) * frame.Direction;
    }
}
