using Tl.Pack.Motion;
using Tl.Unity.Editor;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
#if TL_URP
using Tl.Unity;
using Unity.Rendering;
#endif
using Unity.Transforms;

namespace TlPacks.Motion.Editor
{
#if TL_URP
    [WorldSystemFilter(WorldSystemFilterFlags.BakingSystem)]
    [UpdateInGroup(typeof(PreBakingSystemGroup))]
    public partial struct MotionTintCleanupSystem : ISystem
    {
        EntityQuery _addedBaseColor;
        EntityQuery _addedChildren;

        public void OnCreate(ref SystemState state)
        {
            _addedBaseColor = new EntityQueryBuilder(Allocator.Temp).WithAll<MotionTintBaseColorAdded>()
                .WithOptions(EntityQueryOptions.IncludePrefab | EntityQueryOptions.IncludeDisabledEntities).Build(ref state);
            _addedChildren = new EntityQueryBuilder(Allocator.Temp).WithAll<MotionTintChildrenAdded>()
                .WithOptions(EntityQueryOptions.IncludePrefab | EntityQueryOptions.IncludeDisabledEntities).Build(ref state);
        }

        public void OnUpdate(ref SystemState state)
        {
            var manager = state.EntityManager;
            if (!_addedBaseColor.IsEmpty)
            {
                using var entities = _addedBaseColor.ToEntityArray(Allocator.Temp);
                manager.RemoveComponent<URPMaterialPropertyBaseColor>(entities);
                manager.RemoveComponent<MotionTintBaseColorAdded>(entities);
            }
            if (!_addedChildren.IsEmpty)
            {
                using var entities = _addedChildren.ToEntityArray(Allocator.Temp);
                manager.RemoveComponent<TintedChildRenderer>(entities);
                manager.RemoveComponent<MotionTintChildrenAdded>(entities);
            }
        }
    }
#endif

    [WorldSystemFilter(WorldSystemFilterFlags.BakingSystem)]
    [UpdateAfter(typeof(TimelineKindBakingSystem))]
    [UpdateAfter(typeof(TlBoundPlayerBakingSystem))]
    public partial struct MotionBakingSystem : ISystem
    {
#if TL_URP
        struct OwnerCandidate
        {
            public Entity Actor;
            public int Depth;
        }
#endif

        EntityQuery _scaled;
#if TL_URP
        EntityQuery _tinted;
        EntityQuery _tintedWithChildRenderers;
        EntityQuery _boundRenderers;
#endif

        public void OnCreate(ref SystemState state)
        {
            _scaled = new EntityQueryBuilder(Allocator.Temp).WithAll<Pose>().WithAbsent<PostTransformMatrix>()
                .WithOptions(EntityQueryOptions.IncludePrefab | EntityQueryOptions.IncludeDisabledEntities).Build(ref state);
#if TL_URP
            _tinted = new EntityQueryBuilder(Allocator.Temp).WithAll<Tint>().WithAbsent<URPMaterialPropertyBaseColor>()
                .WithOptions(EntityQueryOptions.IncludePrefab | EntityQueryOptions.IncludeDisabledEntities).Build(ref state);
            _tintedWithChildRenderers = new EntityQueryBuilder(Allocator.Temp).WithAll<Tint, ChildRendererToTint>().WithAbsent<BoundRendererToTint>()
                .WithOptions(EntityQueryOptions.IncludePrefab | EntityQueryOptions.IncludeDisabledEntities).Build(ref state);
            _boundRenderers = new EntityQueryBuilder(Allocator.Temp).WithAll<BoundRendererToTint>()
                .WithOptions(EntityQueryOptions.IncludePrefab | EntityQueryOptions.IncludeDisabledEntities).Build(ref state);
#endif
        }

        public void OnUpdate(ref SystemState state)
        {
            var manager = state.EntityManager;
            if (!_scaled.IsEmpty)
            {
                using var entities = _scaled.ToEntityArray(Allocator.Temp);
                manager.AddComponent<PostTransformMatrix>(entities);
                foreach (var entity in entities)
                    manager.SetComponentData(entity, new PostTransformMatrix { Value = float4x4.identity });
            }
#if TL_URP
            if (!_tinted.IsEmpty)
            {
                using var entities = _tinted.ToEntityArray(Allocator.Temp);
                manager.AddComponent<URPMaterialPropertyBaseColor>(entities);
                manager.AddComponent<MotionTintBaseColorAdded>(entities);
                foreach (var entity in entities)
                    manager.SetComponentData(entity, new URPMaterialPropertyBaseColor { Value = new float4(1f, 1f, 1f, 1f) });
            }
            if (_boundRenderers.IsEmpty && _tintedWithChildRenderers.IsEmpty)
                return;
            using var candidates = new NativeList<BoundRendererToTint>(Allocator.Temp);
            if (!_boundRenderers.IsEmpty)
            {
                using var sources = _boundRenderers.ToEntityArray(Allocator.Temp);
                foreach (var source in sources)
                {
                    var buffer = manager.GetBuffer<BoundRendererToTint>(source, true);
                    for (var i = 0; i < buffer.Length; i++)
                    {
                        var entry = buffer[i];
                        if (manager.Exists(entry.Actor) && manager.HasComponent<Tint>(entry.Actor) && manager.Exists(entry.Renderer) && entry.Renderer != entry.Actor)
                            candidates.Add(entry);
                    }
                }
            }
            if (!_tintedWithChildRenderers.IsEmpty)
            {
                using var directors = _tintedWithChildRenderers.ToEntityArray(Allocator.Temp);
                foreach (var director in directors)
                {
                    var buffer = manager.GetBuffer<ChildRendererToTint>(director, true);
                    for (var i = 0; i < buffer.Length; i++)
                    {
                        var renderer = buffer[i].Renderer;
                        if (manager.Exists(renderer) && renderer != director)
                            candidates.Add(new BoundRendererToTint { Actor = director, Renderer = renderer, Depth = DepthInParentChain(manager, renderer, director) });
                    }
                }
            }
            if (candidates.Length == 0)
                return;
            var bestOwner = new NativeHashMap<Entity, OwnerCandidate>(candidates.Length, Allocator.Temp);
            using var emitted = new NativeHashSet<Entity>(candidates.Length, Allocator.Temp);
            using var winners = new NativeList<BoundRendererToTint>(candidates.Length, Allocator.Temp);
            try
            {
                for (var i = 0; i < candidates.Length; i++)
                {
                    var candidate = candidates[i];
                    if (HasCloserActorBoundary(manager, candidate.Renderer, candidate.Actor))
                        continue;
                    if (!bestOwner.TryGetValue(candidate.Renderer, out var existing) || candidate.Depth < existing.Depth || (candidate.Depth == existing.Depth && candidate.Actor.Index < existing.Actor.Index))
                        bestOwner[candidate.Renderer] = new OwnerCandidate { Actor = candidate.Actor, Depth = candidate.Depth };
                }
                for (var i = 0; i < candidates.Length; i++)
                {
                    var candidate = candidates[i];
                    if (!bestOwner.TryGetValue(candidate.Renderer, out var owner) || owner.Actor != candidate.Actor)
                        continue;
                    if (emitted.Add(candidate.Renderer))
                        winners.Add(candidate);
                }
            }
            finally
            {
                bestOwner.Dispose();
            }
            if (winners.Length == 0)
                return;
            for (var i = 0; i < winners.Length; i++)
            {
                var renderer = winners[i].Renderer;
                if (!manager.HasComponent<URPMaterialPropertyBaseColor>(renderer))
                {
                    manager.AddComponentData(renderer, new URPMaterialPropertyBaseColor { Value = new float4(1f, 1f, 1f, 1f) });
                    manager.AddComponent<MotionTintBaseColorAdded>(renderer);
                }
            }
            using var seenActors = new NativeHashSet<Entity>(winners.Length, Allocator.Temp);
            using var actors = new NativeList<Entity>(winners.Length, Allocator.Temp);
            for (var i = 0; i < winners.Length; i++)
                if (seenActors.Add(winners[i].Actor))
                    actors.Add(winners[i].Actor);
            for (var i = 0; i < actors.Length; i++)
            {
                var actor = actors[i];
                if (!manager.HasBuffer<TintedChildRenderer>(actor))
                {
                    manager.AddBuffer<TintedChildRenderer>(actor);
                    manager.AddComponent<MotionTintChildrenAdded>(actor);
                }
                else
                    manager.GetBuffer<TintedChildRenderer>(actor).Clear();
            }
            for (var i = 0; i < winners.Length; i++)
                manager.GetBuffer<TintedChildRenderer>(winners[i].Actor).Add(new TintedChildRenderer { Renderer = winners[i].Renderer });
#endif
        }

#if TL_URP
        static int DepthInParentChain(EntityManager manager, Entity renderer, Entity actor)
        {
            var depth = 0;
            var current = renderer;
            while (depth < 256 && current != Entity.Null && current != actor)
            {
                if (!manager.HasComponent<Parent>(current))
                    return int.MaxValue - 1;
                current = manager.GetComponentData<Parent>(current).Value;
                depth++;
            }
            return current == actor && depth > 0 ? depth : int.MaxValue - 1;
        }

        static bool HasCloserActorBoundary(EntityManager manager, Entity renderer, Entity actor)
        {
            if (manager.HasComponent<Tint>(renderer) || manager.HasComponent<TlTimelineSet>(renderer))
                return true;
            var current = renderer;
            for (var step = 0; step < 256; step++)
            {
                if (!manager.HasComponent<Parent>(current))
                    return false;
                current = manager.GetComponentData<Parent>(current).Value;
                if (current == Entity.Null || current == actor)
                    return false;
                if (manager.HasComponent<Tint>(current) || manager.HasComponent<TlTimelineSet>(current))
                    return true;
            }
            return false;
        }
#endif
    }
}
