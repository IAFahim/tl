#if TL_GRAPHICS
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Rendering;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Tl.Unity.Visibility.Tests")]

namespace Tl.Unity.Visibility
{
    [InternalBufferCapacity(1)]
    internal struct TlVisibilityLink : IBufferElementData
    {
        public Entity Owner;
        public Entity Actor;
        public int Slot;
        public int Mask;
    }

    [BurstCompile]
    [UpdateInGroup(typeof(TlSimulationGroup), OrderLast = true)]
    public partial struct TlVisibilitySystem : ISystem
    {
        EntityQuery meshes;
        Render job;

        public void OnCreate(ref SystemState state)
        {
            meshes = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<TlVisibilityLink>().WithAllRW<MaterialMeshInfo>()
                .WithOptions(EntityQueryOptions.IgnoreComponentEnabledState | EntityQueryOptions.IncludeDisabledEntities)
                .Build(ref state);
            state.RequireForUpdate(meshes);
            job = new Render
            {
                Links = state.GetBufferTypeHandle<TlVisibilityLink>(true),
                Graphics = state.GetComponentTypeHandle<MaterialMeshInfo>(),
                Actors = state.GetComponentLookup<VisibleSurfaces>(true),
                DisabledActors = state.GetComponentLookup<Disabled>(true),
                Sets = state.GetBufferLookup<TlTimelineSet>(true),
                Slots = state.GetBufferLookup<Playback>(true)
            };
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            job.Links.Update(ref state);
            job.Graphics.Update(ref state);
            job.Actors.Update(ref state);
            job.DisabledActors.Update(ref state);
            job.Sets.Update(ref state);
            job.Slots.Update(ref state);
            state.Dependency = job.ScheduleParallel(meshes, state.Dependency);
        }

        [BurstCompile]
        struct Render : IJobChunk
        {
            [ReadOnly] public BufferTypeHandle<TlVisibilityLink> Links;
            public ComponentTypeHandle<MaterialMeshInfo> Graphics;
            [ReadOnly] public ComponentLookup<VisibleSurfaces> Actors;
            [ReadOnly] public ComponentLookup<Disabled> DisabledActors;
            [ReadOnly] public BufferLookup<TlTimelineSet> Sets;
            [ReadOnly] public BufferLookup<Playback> Slots;

            public void Execute(in ArchetypeChunk chunk, int index, bool useEnabledMask, in v128 enabledMask)
            {
                var links = chunk.GetBufferAccessorRO(ref Links);
                for (var row = 0; row < chunk.Count; row++)
                {
                    var show = Show(links[row]);
                    if (chunk.IsComponentEnabled(ref Graphics, row) != show)
                        chunk.SetComponentEnabled(ref Graphics, row, show);
                }
            }

            static bool Playing(DynamicBuffer<Playback> slots, ushort id)
            {
                for (var i = 0; i < slots.Length; i++)
                    if (slots[i].Timeline == id && (slots[i].Flags & global::Tl.PlaybackFlags.Stopping) == 0)
                        return true;
                return false;
            }

            bool Show(DynamicBuffer<TlVisibilityLink> links)
            {
                var controlled = false;
                for (var i = 0; i < links.Length; i++)
                {
                    var link = links[i];
                    var actor = link.Actor;
                    if (!Sets.HasBuffer(link.Owner) || DisabledActors.HasComponent(link.Owner) ||
                        !Actors.HasComponent(actor) || DisabledActors.HasComponent(actor) ||
                        !Sets.TryGetBuffer(actor, out var set) || link.Slot >= set.Length ||
                        !Slots.TryGetBuffer(actor, out var slots)) continue;
                    var id = set[link.Slot].Id;
                    if (id == 0 || !Playing(slots, id)) continue;
                    controlled = true;
                    if ((Actors[actor].Mask & link.Mask) != 0) return true;
                }
                return !controlled;
            }
        }
    }
}
#endif
