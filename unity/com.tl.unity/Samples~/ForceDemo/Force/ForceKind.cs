using Tl;
using Unity.Mathematics;

#if TL_ENTITIES
[TlKind]
#endif
public struct ForceKind
{
    public static void Combine(ref float3 total, in float3 next) => total += next;
    public static void Apply(in float3 total, ref Force force) => force.Value += total;
}

public struct ForceTrack
#if TL_ENTITIES
    : ITlTrack<ForceClip>
#endif
{
#if TL_ENTITIES
    [Feeds(typeof(ForceKind))]
#endif
    public static float3 Evaluate(in TlFrame<ForceClip> frame)
        => frame.Clip.Direction * frame.Clip.Strength * frame.Clip.Falloff.Evaluate(frame.Progress) * frame.Direction;
}
