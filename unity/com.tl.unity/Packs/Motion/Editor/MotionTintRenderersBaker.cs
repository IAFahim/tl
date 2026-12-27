using System.Collections.Generic;
using Tl.Pack.Motion;
using Tl.Unity.Editor;
using Unity.Entities;
using UnityEngine;
using UnityEngine.Playables;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Tl.Unity.Packs.Tests")]

namespace TlPacks.Motion.Editor
{
    [BakingType]
    public struct ChildRendererToTint : IBufferElementData
    {
        public Entity Renderer;
    }

    [BakingType]
    internal struct BoundRendererToTint : IBufferElementData
    {
        public Entity Actor;
        public Entity Renderer;
        public int Depth;
    }

    [BakingType]
    internal struct MotionTintBaseColorAdded : IComponentData
    {
    }

    [BakingType]
    internal struct MotionTintChildrenAdded : IComponentData
    {
    }

    public sealed class MotionTintRenderersBaker : Baker<PlayableDirector>
    {
        public override void Bake(PlayableDirector director)
        {
            var actors = new List<GameObject>();
            var explicitBoundaries = new HashSet<GameObject>();
            if (!TlDirectorTimelines.CollectActors(this, director, typeof(TintClip), actors, explicitBoundaries))
                return;
            var owner = Entity.Null;
            var renderers = new List<Renderer>();
            var seen = new HashSet<Entity>();
            var ownChildren = new List<Entity>();
            var boundChildren = new List<BoundRendererToTint>();
            foreach (var actor in actors)
            {
                if (actor == null)
                    continue;
                if (actor != director.gameObject)
                    DependsOn(actor);
                var actorEntity = Entity.Null;
                renderers.Clear();
                seen.Clear();
                GetComponentsInChildren(actor, renderers);
                foreach (var renderer in renderers)
                {
                    if (renderer == null || renderer.gameObject == actor)
                        continue;
                    if (!TryOwnedDepth(renderer.gameObject, actor, director.gameObject, explicitBoundaries, out var depth))
                        continue;
                    var rendererEntity = GetEntity(renderer.gameObject, TransformUsageFlags.Renderable);
                    if (!seen.Add(rendererEntity))
                        continue;
                    if (owner == Entity.Null)
                        owner = GetEntity(TransformUsageFlags.Dynamic);
                    if (actorEntity == Entity.Null)
                        actorEntity = actor == director.gameObject ? owner : GetEntity(actor, TransformUsageFlags.Dynamic);
                    if (actor == director.gameObject)
                        ownChildren.Add(rendererEntity);
                    boundChildren.Add(new BoundRendererToTint { Actor = actorEntity, Renderer = rendererEntity, Depth = depth });
                }
            }
            if (ownChildren.Count > 0)
            {
                var children = AddBuffer<ChildRendererToTint>(owner);
                foreach (var rendererEntity in ownChildren)
                    children.Add(new ChildRendererToTint { Renderer = rendererEntity });
            }
            if (boundChildren.Count > 0)
            {
                var bound = AddBuffer<BoundRendererToTint>(owner);
                foreach (var entry in boundChildren)
                    bound.Add(entry);
            }
        }

        bool TryOwnedDepth(GameObject rendererObject, GameObject actor, GameObject directorObject, HashSet<GameObject> explicitBoundaries, out int depth)
        {
            depth = 0;
            var current = rendererObject;
            while (current != null && current != actor)
            {
                if (current == directorObject || GetComponent<PlayableDirector>(current) != null || explicitBoundaries.Contains(current))
                    return false;
                depth++;
                current = GetParent(current);
            }
            return current == actor && depth > 0;
        }
    }
}
