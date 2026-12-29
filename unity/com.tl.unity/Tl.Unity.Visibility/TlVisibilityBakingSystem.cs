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
            using var meshes = previous.ToEntityArray(Allocator.Temp);
            foreach (var mesh in meshes)
                manager.GetBuffer<TlVisibilityLink>(mesh).Clear();
            using var owners = sources.ToEntityArray(Allocator.Temp);
            foreach (var owner in owners)
            {
                using var entries = manager.GetBuffer<TlVisibilitySource>(owner, true).ToNativeArray(Allocator.Temp);
                foreach (var entry in entries)
                {
                    Attach(manager, entry.Mesh, entry);
                    if (!manager.HasBuffer<AdditionalEntitiesBakingData>(entry.Mesh)) continue;
                    using var extras = manager.GetBuffer<AdditionalEntitiesBakingData>(entry.Mesh, true).ToNativeArray(Allocator.Temp);
                    foreach (var extra in extras)
                        Attach(manager, extra.Value, entry);
                }
            }
            foreach (var mesh in meshes)
            {
                if (manager.GetBuffer<TlVisibilityLink>(mesh, true).Length != 0) continue;
                manager.RemoveComponent<TlVisibilityLink>(mesh);
                manager.RemoveComponent<TlVisibilityState>(mesh);
            }
        }

        static void Attach(EntityManager manager, Entity entity, TlVisibilitySource entry)
        {
            if (!manager.HasComponent<MaterialMeshInfo>(entity) || !manager.IsComponentEnabled<MaterialMeshInfo>(entity)) return;
            if (!manager.HasComponent<TlVisibilityState>(entity)) manager.AddComponent<TlVisibilityState>(entity);
            var links = manager.HasBuffer<TlVisibilityLink>(entity)
                ? manager.GetBuffer<TlVisibilityLink>(entity)
                : manager.AddBuffer<TlVisibilityLink>(entity);
            for (var i = 0; i < links.Length; i++)
                if (links[i].Actor == entry.Actor && links[i].Slot == entry.Slot) return;
            links.Add(new TlVisibilityLink { Actor = entry.Actor, Slot = entry.Slot, Mask = entry.Child ? VisibleSurfaces.Descendants : VisibleSurfaces.Root });
        }
    }
}
#endif
