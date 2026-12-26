using Tl.Pack.Motion;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
#if TL_URP
using Unity.Rendering;
#endif
using Unity.Transforms;

namespace TlPacks.Motion
{
    [BurstCompile]
    [UpdateInGroup(typeof(global::Tl.TlSimulationGroup), OrderLast = true)]
    public partial struct MotionPresentationSystem : ISystem
    {
        EntityQuery _posedWithoutRest;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _posedWithoutRest = new EntityQueryBuilder(Allocator.Temp).WithAll<Pose, LocalTransform>().WithNone<SpinOnTopOfRest>().Build(ref state);
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            if (!_posedWithoutRest.IsEmpty)
                state.EntityManager.AddComponent<SpinOnTopOfRest>(_posedWithoutRest);
            state.Dependency = new PoseToTransform().ScheduleParallel(state.Dependency);
            state.Dependency = new PoseToScale().ScheduleParallel(state.Dependency);
#if TL_URP
            state.Dependency = new TintToColor().ScheduleParallel(state.Dependency);
            state.Dependency = new TintToChildRenderers { Colors = SystemAPI.GetComponentLookup<URPMaterialPropertyBaseColor>() }.ScheduleParallel(state.Dependency);
#endif
        }
    }

    [BurstCompile]
    public partial struct PoseToTransform : IJobEntity
    {
        void Execute(ref LocalTransform transform, ref SpinOnTopOfRest spin, ref Pose pose)
        {
            if ((pose.Has & 1) != 0)
            {
                var position = new float3(pose.Position.x, pose.Position.y, pose.Position.z);
                if (pose.AbsolutePosition != 0)
                {
                    spin.PositionOffset = default;
                    pose.AbsolutePosition = 0;
                    transform.Position = position;
                }
                else
                {
                    if (math.any(transform.Position != spin.LastShownPosition))
                        spin.PositionOffset = transform.Position - spin.PreviousPosition;
                    if (math.any(position != spin.PreviousPosition))
                        transform.Position = spin.PositionOffset + position;
                }
                spin.PreviousPosition = position;
                spin.LastShownPosition = transform.Position;
            }
            var yawMoved = spin.RestTaken == 0 || pose.Yaw != spin.LastShownYaw;
            if (spin.RestTaken == 0)
            {
                spin.RestRotation = transform.Rotation;
                spin.RestTaken = 1;
            }
            if ((pose.Has & 4) != 0 && yawMoved)
            {
                transform.Rotation = math.mul(quaternion.RotateY(math.radians(pose.Yaw)), spin.RestRotation);
                spin.LastShownYaw = pose.Yaw;
            }
        }
    }

    [BurstCompile]
    public partial struct PoseToScale : IJobEntity
    {
        void Execute(ref PostTransformMatrix scale, in Pose pose)
        {
            if ((pose.Has & 2) != 0)
                scale.Value = float4x4.Scale(pose.Scale.x, pose.Scale.y, pose.Scale.z);
        }
    }

#if TL_URP
    [BurstCompile]
    public partial struct TintToColor : IJobEntity
    {
        void Execute(ref URPMaterialPropertyBaseColor color, in Tint tint)
        {
            if (tint.Has != 0)
                color.Value = new float4(tint.Color.R, tint.Color.G, tint.Color.B, tint.Color.A);
        }
    }

    [BurstCompile]
    public partial struct TintToChildRenderers : IJobEntity
    {
        [NativeDisableParallelForRestriction] public ComponentLookup<URPMaterialPropertyBaseColor> Colors;

        void Execute(in Tint tint, in DynamicBuffer<TintedChildRenderer> renderers)
        {
            if (tint.Has == 0)
                return;
            var color = new URPMaterialPropertyBaseColor { Value = new float4(tint.Color.R, tint.Color.G, tint.Color.B, tint.Color.A) };
            for (var i = 0; i < renderers.Length; i++)
                if (Colors.HasComponent(renderers[i].Renderer))
                    Colors[renderers[i].Renderer] = color;
        }
    }
#endif
}
