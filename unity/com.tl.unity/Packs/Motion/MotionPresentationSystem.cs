using Tl.Pack.Motion;
using Tl.Unity;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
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
        EntityQuery _posed;
        EntityQuery _libraries;
        EntityQuery _denses;
        ComponentTypeHandle<LocalTransform> _transforms;
        ComponentTypeHandle<SpinOnTopOfRest> _spins;
        ComponentTypeHandle<Pose> _poses;
        ComponentTypeHandle<MotionPositionEnabled> _moveEnabled;
        ComponentTypeHandle<MotionPositionActive> _moveActive;
        ComponentTypeHandle<TimelinePlaying> _playing;
        ComponentTypeHandle<TimelineClock> _clocks;
        BufferTypeHandle<Playback> _playbacks;
        BufferTypeHandle<PlaybackCrossing> _crossings;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _posedWithoutRest = new EntityQueryBuilder(Allocator.Temp).WithAll<Pose, LocalTransform>().WithNone<SpinOnTopOfRest>().Build(ref state);
            _posed = new EntityQueryBuilder(Allocator.Temp).WithAllRW<LocalTransform, SpinOnTopOfRest>().WithAll<Pose>().Build(ref state);
            _libraries = new EntityQueryBuilder(Allocator.Temp).WithAll<TimelineLibrary>().Build(ref state);
            _denses = new EntityQueryBuilder(Allocator.Temp).WithAll<TimelineDense>().WithOptions(EntityQueryOptions.IncludeSystems).Build(ref state);
            _transforms = state.GetComponentTypeHandle<LocalTransform>(false);
            _spins = state.GetComponentTypeHandle<SpinOnTopOfRest>(false);
            _poses = state.GetComponentTypeHandle<Pose>(true);
            _moveEnabled = state.GetComponentTypeHandle<MotionPositionEnabled>(true);
            _moveActive = state.GetComponentTypeHandle<MotionPositionActive>(true);
            _playing = state.GetComponentTypeHandle<TimelinePlaying>(true);
            _clocks = state.GetComponentTypeHandle<TimelineClock>(true);
            _playbacks = state.GetBufferTypeHandle<Playback>(true);
            _crossings = state.GetBufferTypeHandle<PlaybackCrossing>(true);
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            if (!_posedWithoutRest.IsEmptyIgnoreFilter)
                state.EntityManager.AddComponent<SpinOnTopOfRest>(_posedWithoutRest);
            _transforms.Update(ref state);
            _spins.Update(ref state);
            _poses.Update(ref state);
            _moveEnabled.Update(ref state);
            _moveActive.Update(ref state);
            _playing.Update(ref state);
            _clocks.Update(ref state);
            _playbacks.Update(ref state);
            _crossings.Update(ref state);
            KindIndex kinds = default;
            int moveKind = -1;
            if (_libraries.CalculateEntityCount() == 1)
            {
                kinds = _libraries.GetSingleton<TimelineLibrary>().Kinds;
                moveKind = kinds.KindOf(MotionPositionKind.Id);
            }
            var dense = _denses.CalculateEntityCount() == 1 ? _denses.GetSingleton<TimelineDense>() : default;
            state.Dependency = new PresentMotion
            {
                Transforms = _transforms,
                Spins = _spins,
                Poses = _poses,
                MoveEnabled = _moveEnabled,
                MoveActive = _moveActive,
                Playing = _playing,
                Clocks = _clocks,
                Playbacks = _playbacks,
                Crossings = _crossings,
                Kinds = kinds,
                Dense = dense,
                MoveKind = moveKind,
            }.ScheduleParallel(_posed, state.Dependency);
            state.Dependency = new PoseToScale().ScheduleParallel(state.Dependency);
#if TL_URP
            state.Dependency = new TintToColor().ScheduleParallel(state.Dependency);
            state.Dependency = new TintToChildRenderers { Colors = SystemAPI.GetComponentLookup<URPMaterialPropertyBaseColor>() }.ScheduleParallel(state.Dependency);
#endif
        }
    }

    [BurstCompile]
    internal struct PresentMotion : IJobChunk
    {
        public ComponentTypeHandle<LocalTransform> Transforms;
        public ComponentTypeHandle<SpinOnTopOfRest> Spins;
        [ReadOnly] public ComponentTypeHandle<Pose> Poses;
        [ReadOnly] public ComponentTypeHandle<MotionPositionEnabled> MoveEnabled;
        [ReadOnly] public ComponentTypeHandle<MotionPositionActive> MoveActive;
        [ReadOnly] public ComponentTypeHandle<TimelinePlaying> Playing;
        [ReadOnly] public ComponentTypeHandle<TimelineClock> Clocks;
        [ReadOnly] public BufferTypeHandle<Playback> Playbacks;
        [ReadOnly] public BufferTypeHandle<PlaybackCrossing> Crossings;
        [NativeDisableUnsafePtrRestriction] public KindIndex Kinds;
        [NativeDisableUnsafePtrRestriction] public TimelineDense Dense;
        public int MoveKind;

        public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
        {
            var transforms = chunk.GetNativeArray(ref Transforms);
            var spins = chunk.GetNativeArray(ref Spins);
            var poses = chunk.GetNativeArray(ref Poses);
            var canMove = MoveKind >= 0 && chunk.Has(ref MoveEnabled) && chunk.Has(ref MoveActive) && chunk.Has(ref Playbacks);
            v128 moveCheck = default;
            BufferAccessor<Playback> playbacks = default;
            NativeArray<TimelineClock> clocks = default;
            NativeArray<TimelinePlaying> playing = default;
            BufferAccessor<PlaybackCrossing> crossings = default;
            var hasClocks = false;
            var hasPlaying = false;
            var hasCrossings = false;
            if (canMove)
            {
                var enabled = chunk.GetEnableableBits(ref MoveEnabled);
                var active = chunk.GetEnableableBits(ref MoveActive);
                hasPlaying = chunk.Has(ref Playing);
                var playingBits = hasPlaying ? chunk.GetEnableableBits(ref Playing) : default;
                moveCheck = new v128((active.ULong0 | playingBits.ULong0) & enabled.ULong0, (active.ULong1 | playingBits.ULong1) & enabled.ULong1);
                if ((moveCheck.ULong0 | moveCheck.ULong1) != 0)
                {
                    playbacks = chunk.GetBufferAccessorRO(ref Playbacks);
                    hasClocks = chunk.Has(ref Clocks);
                    if (hasClocks)
                        clocks = chunk.GetNativeArray(ref Clocks);
                    if (hasPlaying)
                    {
                        playing = chunk.GetNativeArray(ref Playing);
                        hasCrossings = chunk.Has(ref Crossings);
                        if (hasCrossings)
                            crossings = chunk.GetBufferAccessorRO(ref Crossings);
                    }
                }
            }
            for (var row = 0; row < chunk.Count; row++)
            {
                var pose = poses[row];
                var transform = transforms[row];
                var spin = spins[row];
                var moveApplied = false;
                if ((pose.Has & 1) != 0 && canMove && (row < 64 ? (moveCheck.ULong0 >> row & 1UL) != 0 : (moveCheck.ULong1 >> (row - 64) & 1UL) != 0))
                {
                    var slots = playbacks[row];
                    var clock = hasClocks ? clocks[row].Value : (ushort)0;
                    for (var i = 0; i < slots.Length; i++)
                    {
                        var slot = slots[i];
                        if (slot.Rate != 0 || !global::Tl.KindScore.Listed(slot.Flags) || (slot.Flags & global::Tl.PlaybackFlags.Paused) != 0 || !Kinds.ContainsKind(slot.Timeline, MoveKind))
                            continue;
                        var tick = Dense.TickAt(slots, i, clock);
                        if (Kinds.SpanCount(slot.Timeline, tick, MoveKind) > 0)
                        {
                            moveApplied = true;
                            break;
                        }
                    }
                    if (!moveApplied && hasCrossings)
                    {
                        var copies = playing[row].Copies;
                        if (copies != 0)
                        {
                            var samples = crossings[row];
                            var limit = math.min((int)copies, samples.Length);
                            for (var i = 0; i < limit; i++)
                            {
                                var sample = samples[i].Value;
                                if (sample.Timeline == 0 || !global::Tl.KindScore.Listed(sample.Flags) || (sample.Flags & global::Tl.PlaybackFlags.Paused) != 0)
                                    continue;
                                if (Kinds.SpanCount(sample.Timeline, sample.Tick, MoveKind) > 0)
                                {
                                    moveApplied = true;
                                    break;
                                }
                            }
                        }
                    }
                }
                PoseToTransform.Present(ref transform, ref spin, in pose, moveApplied);
                transforms[row] = transform;
                spins[row] = spin;
            }
        }
    }

    [BurstCompile]
    public partial struct PoseToTransform : IJobEntity
    {
        void Execute(ref LocalTransform transform, ref SpinOnTopOfRest spin, in Pose pose)
            => Present(ref transform, ref spin, in pose, true);

        internal static void Present(ref LocalTransform transform, ref SpinOnTopOfRest spin, in Pose pose, bool moveApplied)
        {
            if ((pose.Has & 1) != 0)
            {
                var position = new float3(pose.Position.x, pose.Position.y, pose.Position.z);
                if (moveApplied)
                {
                    spin.PositionOffset = default;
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
            else
            {
                spin.PreviousPosition = new float3(pose.Position.x, pose.Position.y, pose.Position.z);
                spin.PositionOffset = transform.Position - spin.PreviousPosition;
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