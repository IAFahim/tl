#if TL_GRAPHICS && UNITY_EDITOR
using Unity.Collections;
using Unity.Entities;
using Unity.Entities.Hybrid.Baking;
using Unity.Rendering;

namespace Tl.Unity.Visibility
{
    [WorldSystemFilter(WorldSystemFilterFlags.BakingSystem)]
    [UpdateInGroup(typeof(PostBakingSystemGroup))]
    public partial struct TlVisibilityBakingSystem : ISystem
    {
        EntityQuery sources;
        EntityQuery previous;

        public void OnCreate(ref SystemState state)
        {
            const EntityQueryOptions options = EntityQueryOptions.IncludeDisabledEntities | EntityQueryOptions.IncludePrefab;
            sources = new EntityQueryBuilder(Allocator.Temp).WithAll<TlVisibilitySource>().WithOptions(options).Build(ref state);
            previous = new EntityQueryBuilder(Allocator.Temp).WithAll<TlVisibilityLink>().WithOptions(options).Build(ref state);
        }

        public void OnUpdate(ref SystemState state)
        {
            var manager = state.EntityManager;
            if (!previous.IsEmptyIgnoreFilter)
                manager.RemoveComponent<TlVisibilityLink>(previous);
            using var owners = sources.ToEntityArray(Allocator.Temp);
            foreach (var owner in owners)
            {
                using var entries = manager.GetBuffer<TlVisibilitySource>(owner, true).ToNativeArray(Allocator.Temp);
                foreach (var entry in entries)
                {
                    Attach(manager, owner, entry.Mesh, entry);
                    if (!manager.HasBuffer<AdditionalEntitiesBakingData>(entry.Mesh)) continue;
                    using var extras = manager.GetBuffer<AdditionalEntitiesBakingData>(entry.Mesh, true).ToNativeArray(Allocator.Temp);
                    foreach (var extra in extras)
                        Attach(manager, owner, extra.Value, entry);
                }
            }
        }

        static void Attach(EntityManager manager, Entity owner, Entity entity, TlVisibilitySource entry)
        {
            if (!manager.HasComponent<MaterialMeshInfo>(entity) || !manager.IsComponentEnabled<MaterialMeshInfo>(entity)) return;
            var links = manager.HasBuffer<TlVisibilityLink>(entity)
                ? manager.GetBuffer<TlVisibilityLink>(entity)
                : manager.AddBuffer<TlVisibilityLink>(entity);
            for (var i = 0; i < links.Length; i++)
                if (links[i].Actor == entry.Actor && links[i].Slot == entry.Slot) return;
            links.Add(new TlVisibilityLink { Owner = owner, Actor = entry.Actor, Slot = entry.Slot, Mask = entry.Child ? VisibleSurfaces.Descendants : VisibleSurfaces.Root });
        }
    }
}
#endif
