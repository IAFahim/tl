using Unity.Entities;
using UnityEngine;

public sealed class ArenaDummyAuthoring : MonoBehaviour
{
}

public sealed class ArenaDummyBaker : Baker<ArenaDummyAuthoring>
{
    public override void Bake(ArenaDummyAuthoring authoring)
    {
        // The squash presentation job writes PostTransformMatrix.
        GetEntity(TransformUsageFlags.Dynamic | TransformUsageFlags.NonUniformScale);
    }
}
