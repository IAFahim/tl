#if TL_ENTITIES
using Tl;
using Unity.Entities;
using Unity.Mathematics;

[TlClip("Dash When Far")]
public struct DashWhenFarClip
{
    public TlTimeline Dash;
    public float AtX;
}

public struct DashWhenFarTrack : ITlTrack<DashWhenFarClip>
{
    [Feeds(typeof(ForceKind))]
    public static float3 Evaluate(in TlFrame<DashWhenFarClip> frame) => float3.zero;
}

public struct DashWhenFar : IComponentData
{
    public TlTimeline Dash;
    public float AtX;
    public bool Done;
}

public struct DashWhenFarBaking : ITlBaker<DashWhenFarClip>
{
    public void Bake(ref TlBaker baker, in DashWhenFarClip clip)
    {
        baker.AddComponent(new DashWhenFar { Dash = clip.Dash, AtX = clip.AtX });
    }
}
#endif
