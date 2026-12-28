using Unity.Mathematics;
#if TL_ENTITIES
using Unity.Entities;
#endif

public struct Force
#if TL_ENTITIES
    : IComponentData
#endif
{
    public float3 Value;
}

#if TL_ENTITIES
public struct ForceLog : IBufferElementData
{
    public float3 Value;
    public int Tick;
}

public struct ForceFalloff : IComponentData
{
    public BlobAssetReference<TlCurveBlob> Curve;
}
#endif
