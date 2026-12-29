#if TL_ENTITIES
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;

namespace Tl.Unity
{
    struct VisibleMemory : IComponentData
    {
        public int Step;
        public int Mask;
        public int Forgot;
    }

    [InternalBufferCapacity(0)]
    struct VisibleBefore : IBufferElementData
    {
        public const int Most = 1024;
        public const int DroppedAtOnce = 256;

        public int Step;
        public int Mask;
    }

    [UnityEngine.Scripting.Preserve]
    sealed class VisibleRewind : IKindModule
    {
        public void Register(KindRegistry registry)
        {
            registry.RewindCompanions.Add((typeof(VisibleSurfaces), typeof(VisibleMemory)));
            registry.RewindCompanions.Add((typeof(VisibleSurfaces), typeof(VisibleBefore)));
        }
    }

    [BurstCompile]
    [UpdateInGroup(typeof(TlSimulationGroup), OrderLast = true)]
    partial struct VisibleMemorySystem : ISystem
    {
        EntityQuery without;
        EntityQuery actors;
        EntityQuery direction;
        PutBack job;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            without = new EntityQueryBuilder(Allocator.Temp).WithAll<VisibleSurfaces>().WithNone<VisibleMemory>().Build(ref state);
            actors = new EntityQueryBuilder(Allocator.Temp).WithAllRW<VisibleSurfaces, VisibleMemory>().WithAllRW<VisibleBefore>().Build(ref state);
            direction = new EntityQueryBuilder(Allocator.Temp).WithAll<TimelineStep>().Build(ref state);
            job = new PutBack
            {
                Surfaces = state.GetComponentTypeHandle<VisibleSurfaces>(),
                Memories = state.GetComponentTypeHandle<VisibleMemory>(),
                Befores = state.GetBufferTypeHandle<VisibleBefore>()
            };
            state.RequireForUpdate<VisibleSurfaces>();
            state.RequireForUpdate(direction);
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            if (!without.IsEmptyIgnoreFilter)
                state.EntityManager.AddComponent(without, new ComponentTypeSet(ComponentType.ReadWrite<VisibleMemory>(), ComponentType.ReadWrite<VisibleBefore>()));
            job.Surfaces.Update(ref state);
            job.Memories.Update(ref state);
            job.Befores.Update(ref state);
            job.IsForward = direction.CalculateEntityCount() != 1 || direction.GetSingleton<TimelineStep>().Forward;
            state.Dependency = job.ScheduleParallel(actors, state.Dependency);
        }

        [BurstCompile]
        struct PutBack : IJobChunk
        {
            public ComponentTypeHandle<VisibleSurfaces> Surfaces;
            public ComponentTypeHandle<VisibleMemory> Memories;
            public BufferTypeHandle<VisibleBefore> Befores;
            public bool IsForward;

            public unsafe void Execute(in ArchetypeChunk chunk, int index, bool useEnabledMask, in v128 enabledMask)
            {
                var memories = chunk.GetNativeArray(ref Memories);
                var befores = chunk.GetBufferAccessor(ref Befores);
                if (IsForward)
                {
                    var shown = chunk.GetComponentDataPtrRO(ref Surfaces);
                    for (var row = 0; row < chunk.Count; row++) memories[row] = Remembered(memories[row], befores[row], shown[row].Mask);
                    return;
                }
                var surfaces = chunk.GetNativeArray(ref Surfaces);
                for (var row = 0; row < chunk.Count; row++)
                {
                    var memory = WentBack(memories[row], befores[row], surfaces[row].Mask);
                    surfaces[row] = new VisibleSurfaces { Mask = memory.Mask };
                    memories[row] = memory;
                }
            }

            static VisibleMemory Remembered(VisibleMemory memory, DynamicBuffer<VisibleBefore> before, int mask)
            {
                memory.Step++;
                if (mask == memory.Mask) return memory;
                if (before.Length == VisibleBefore.Most)
                {
                    memory.Forgot = before[VisibleBefore.DroppedAtOnce - 1].Step;
                    before.RemoveRange(0, VisibleBefore.DroppedAtOnce);
                }
                before.Add(new VisibleBefore { Step = memory.Step, Mask = memory.Mask });
                memory.Mask = mask;
                return memory;
            }

            static VisibleMemory WentBack(VisibleMemory memory, DynamicBuffer<VisibleBefore> before, int mask)
            {
                if (memory.Step <= memory.Forgot)
                {
                    memory.Step--;
                    return new VisibleMemory { Step = memory.Step, Mask = mask, Forgot = memory.Step };
                }
                var last = before.Length - 1;
                if (last >= 0 && before[last].Step == memory.Step)
                {
                    memory.Mask = before[last].Mask;
                    before.RemoveAt(last);
                }
                memory.Step--;
                return memory;
            }
        }
    }
}
#endif
