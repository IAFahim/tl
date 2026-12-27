using Unity.Entities;
using Unity.Mathematics;

namespace TlPacks.Motion
{
    internal sealed class MotionRewind : Tl.Unity.IKindModule
    {
        public void Register(Tl.Unity.KindRegistry registry)
        {
            registry.RewindCompanions.Add((typeof(Tl.Pack.Motion.Pose), typeof(Unity.Transforms.LocalTransform)));
            registry.RewindCompanions.Add((typeof(Tl.Pack.Motion.Pose), typeof(SpinOnTopOfRest)));
        }
    }

    public struct SpinOnTopOfRest : IComponentData
    {
        public quaternion RestRotation;
        public float LastShownYaw;
        public byte RestTaken;
        internal float3 PreviousPosition;
        internal float3 LastShownPosition;
        internal float3 PositionOffset;
    }

    [InternalBufferCapacity(2)]
    public struct TintedChildRenderer : IBufferElementData
    {
        public Entity Renderer;
    }
}
