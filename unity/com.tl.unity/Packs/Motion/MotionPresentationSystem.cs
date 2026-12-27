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
        ComponentTypeHandle<TimelineDenseChunk> _denseChunk;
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
            _denseChunk = state.GetComponentTypeHandle<TimelineDenseChunk>(true);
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
            _denseChunk.Update(ref state);
            _playbacks.Update(ref state);
            _crossings.Update(ref state);
            KindIndex kinds = default;
            int moveKind = -1;
            if (_libraries.CalculateEntityCount() == 1)
            {
                kinds = _libraries.GetSingleton<TimelineLibrary>().Kinds;
                var candidate = kinds.KindOf(MotionPositionKind.Id);
                if ((uint)candidate < 64u && (kinds.SpanKinds >> candidate & 1ul) != 0)
                    moveKind = candidate;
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
                DenseChunk = _denseChunk,
                Playbacks = _playbacks,
                Crossings = _crossings,
                Kinds = kinds,
                Dense = dense,
                MoveKind = moveKind,
                LastSystemVersion = state.LastSystemVersion,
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
        [ReadOnly] public ComponentTypeHandle<TimelineDenseChunk> DenseChunk;
        [ReadOnly] public BufferTypeHandle<Playback> Playbacks;
        [ReadOnly] public BufferTypeHandle<PlaybackCrossing> Crossings;
        [NativeDisableUnsafePtrRestriction] public KindIndex Kinds;
        [NativeDisableUnsafePtrRestriction] public TimelineDense Dense;
        public int MoveKind;
        public uint LastSystemVersion;

        public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
        {
            var unchanged = LastSystemVersion != 0 && !chunk.DidChange(ref Poses, LastSystemVersion)
                && !chunk.DidChange(ref Transforms, LastSystemVersion) && !chunk.DidChange(ref Spins, LastSystemVersion)
                && !chunk.DidOrderChange(LastSystemVersion);
            v128 listed = default;
            v128 playingBits = default;
            if (MoveKind >= 0 && chunk.Has(ref MoveActive))
            {
                listed = chunk.GetEnableableBits(ref MoveActive);
                if (Kinds.AnySampled && chunk.Has(ref Playing))
                    playingBits = chunk.GetEnableableBits(ref Playing);
            }
            var mayApplyMove = (listed.ULong0 | listed.ULong1 | playingBits.ULong0 | playingBits.ULong1) != 0;
            if (unchanged && !mayApplyMove) return;
            var transforms = chunk.GetNativeArray(ref Transforms).AsSpan();
            var spins = chunk.GetNativeArray(ref Spins).AsSpan();
            var first = 0;
            if (unchanged)
            {
                for (; first < chunk.Count; first++)
                {
                    ref readonly var spin = ref spins[first];
                    if (spin.OffsetTaken != 0 || !math.all(math.asint(transforms[first].Position) == math.asint(spin.PreviousPosition)))
                        break;
                }
                if (first == chunk.Count) return;
            }
            var poses = chunk.GetNativeArray(ref Poses).AsReadOnlySpan();
            v128 active = default;
            v128 sampled = default;
            if (mayApplyMove)
            {
                for (; first < chunk.Count; first++)
                {
                    if (!PoseToTransform.SamePositionEitherWay(in transforms[first], in spins[first], in poses[first]))
                        break;
                    PoseToTransform.Present(ref transforms[first], ref spins[first], in poses[first], true);
                }
                if (first == chunk.Count) return;
                if (chunk.Has(ref MoveEnabled) && chunk.Has(ref Playbacks))
                {
                    var enabled = chunk.GetEnableableBits(ref MoveEnabled);
                    active = new v128(listed.ULong0 & enabled.ULong0, listed.ULong1 & enabled.ULong1);
                    sampled = new v128(playingBits.ULong0 & enabled.ULong0, playingBits.ULong1 & enabled.ULong1);
                }
            }
            if ((active.ULong0 | active.ULong1 | sampled.ULong0 | sampled.ULong1) == 0)
            {
                if (unchanged) return;
                for (var row = first; row < chunk.Count; row++)
                    PoseToTransform.Present(ref transforms[row], ref spins[row], in poses[row], false);
                return;
            }
            var packed = Dense.PackedRows(in Kinds, MoveKind, in chunk, ref DenseChunk, ref Playbacks);
            var search = new v128(active.ULong0 & ~packed.ULong0, active.ULong1 & ~packed.ULong1);
            if ((search.ULong0 | search.ULong1 | sampled.ULong0 | sampled.ULong1) == 0)
            {
                if (math.countbits(active.ULong0) + math.countbits(active.ULong1) == chunk.Count)
                {
                    for (var row = first; row < chunk.Count; row++)
                        PoseToTransform.Present(ref transforms[row], ref spins[row], in poses[row], true);
                    return;
                }
                for (var row = first; row < chunk.Count; row++)
                    PoseToTransform.Present(ref transforms[row], ref spins[row], in poses[row], Contains(active, row));
                return;
            }
            var playbacks = chunk.GetBufferAccessorRO(ref Playbacks);
            var clocks = chunk.Has(ref Clocks) ? chunk.GetNativeArray(ref Clocks) : default;
            var hasCrossings = (sampled.ULong0 | sampled.ULong1) != 0 && chunk.Has(ref Crossings);
            var playing = hasCrossings ? chunk.GetNativeArray(ref Playing) : default;
            var crossings = hasCrossings ? chunk.GetBufferAccessorRO(ref Crossings) : default;
            for (var row = first; row < chunk.Count; row++)
            {
                ref readonly var pose = ref poses[row];
                var moveApplied = Contains(active, row) && Contains(packed, row);
                if ((pose.Has & 1) != 0 && Contains(search, row))
                {
                    var slots = playbacks[row];
                    var clock = clocks.Length != 0 ? clocks[row].Value : (ushort)0;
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
                }
                if (!moveApplied && hasCrossings && Contains(sampled, row) && (pose.Has & 1) != 0)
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
                PoseToTransform.Present(ref transforms[row], ref spins[row], in pose, moveApplied);
            }
        }

        static bool Contains(v128 bits, int row)
            => ((row < 64 ? bits.ULong0 : bits.ULong1) >> (row & 63) & 1ul) != 0;
    }

    [BurstCompile]
    public partial struct PoseToTransform : IJobEntity
    {
        void Execute(ref LocalTransform transform, ref SpinOnTopOfRest spin, in Pose pose)
            => Present(ref transform, ref spin, in pose, true);

        internal static bool SamePositionEitherWay(in LocalTransform transform, in SpinOnTopOfRest spin, in Pose pose)
        {
            if (spin.OffsetTaken != 0 || math.any(transform.Position != spin.PreviousPosition)) return false;
            var raw = new float3(pose.Position.x, pose.Position.y, pose.Position.z);
            var relative = math.any(raw != spin.PreviousPosition) ? (transform.Position - spin.PreviousPosition) + raw : transform.Position;
            return math.all(math.asint(relative) == math.asint(raw));
        }

        internal static void Present(ref LocalTransform transform, ref SpinOnTopOfRest spin, in Pose pose, bool moveApplied)
        {
            var position = new float3(pose.Position.x, pose.Position.y, pose.Position.z);
            if ((pose.Has & 1) == 0)
                spin.OffsetTaken = 0;
            else if (moveApplied)
            {
                spin.OffsetTaken = 0;
                transform.Position = position;
            }
            else if (math.any(position != spin.PreviousPosition))
            {
                if (spin.OffsetTaken == 0 || math.any(transform.Position != spin.PositionOffset + spin.PreviousPosition))
                {
                    spin.PositionOffset = transform.Position - spin.PreviousPosition;
                    spin.OffsetTaken = 1;
                }
                transform.Position = spin.PositionOffset + position;
            }
            spin.PreviousPosition = position;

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