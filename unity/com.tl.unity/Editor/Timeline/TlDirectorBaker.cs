#if TL_ENTITIES || TL_STANDIN
using System;
using System.Collections.Generic;
using System.Linq;
using Tl.Gen.Tlb;
using Unity.Entities;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Tl.Unity.Editor
{
    [TemporaryBakingType]
    internal struct TlBoundPlayer : IComponentData
    {
        public Entity Target;
    }

    [TemporaryBakingType]
    internal struct TlBoundValue : IBufferElementData
    {
        public TypeIndex Type;
        public bool Copy;
    }

    [WorldSystemFilter(WorldSystemFilterFlags.BakingSystem)]
    [UpdateAfter(typeof(TimelineKindBakingSystem))]
    public partial struct TlBoundPlayerBakingSystem : ISystem
    {
        public void OnUpdate(ref SystemState state)
        {
            var manager = state.EntityManager;
            using var query = manager.CreateEntityQuery(new EntityQueryDesc
            {
                All = new[] { ComponentType.ReadOnly<TlBoundPlayer>() },
                Options = EntityQueryOptions.IncludeDisabledEntities | EntityQueryOptions.IncludePrefab
            });
            using var sources = query.ToEntityArray(global::Unity.Collections.Allocator.Temp);
            foreach (var source in sources)
            {
                var target = manager.GetComponentData<TlBoundPlayer>(source).Target;
                if (!manager.HasBuffer<TlTimelineSet>(source)) continue;
                if (manager.HasBuffer<TlTimelineSet>(target))
                    throw new InvalidOperationException("Tl: a bound actor already has a timeline player. Give the actor one director.");
                using var values = manager.GetBuffer<TlBoundValue>(source).ToNativeArray(global::Unity.Collections.Allocator.Temp);
                foreach (var value in values)
                {
                    var type = ComponentType.FromTypeIndex(value.Type);
                    if (!manager.HasComponent(target, type))
                        manager.AddComponent(target, type);
                    if (type.IsEnableable)
                        manager.SetComponentEnabled(target, type, manager.IsComponentEnabled(source, type));
                    if (value.Copy)
                        typeof(TlBoundPlayerBakingSystem).GetMethod(nameof(CopyValue), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                            .MakeGenericMethod(TypeManager.GetType(value.Type)).Invoke(null, new object[] { manager, source, target });
                }
                manager.GetBuffer<TlTimelineSet>(target).CopyFrom(manager.GetBuffer<TlTimelineSet>(source));
                if (manager.HasComponent<TlPlayOnAwake>(source))
                    manager.SetComponentData(target, manager.GetComponentData<TlPlayOnAwake>(source));
                if (manager.HasBuffer<TlAlsoPlayOnAwake>(source))
                    manager.GetBuffer<TlAlsoPlayOnAwake>(target).CopyFrom(manager.GetBuffer<TlAlsoPlayOnAwake>(source));
                manager.RemoveComponent<TlTimelineSet>(source);
            }
        }

        static void CopyValue<T>(EntityManager manager, Entity source, Entity target) where T : unmanaged, IComponentData
            => manager.SetComponentData(target, manager.GetComponentData<T>(source));
    }

    public sealed class TlDirectorBaker : Baker<PlayableDirector>
    {
        public override void Bake(PlayableDirector director)
        {
            if (GetComponent<TlDirector>() != null) return;
            var alsoPlays = GetComponent<TlAlsoPlays>();
            var timelines = TlDirectorTimelines.Collect(this, director, alsoPlays);
            if (timelines.Count == 0)
                return;
            var owner = GetEntity(TransformUsageFlags.Dynamic);
            var hasUnresolvedTarget = false;
            foreach (var timeline in timelines)
                foreach (var track in timeline.GetOutputTracks().OfType<TlTrack>())
                {
                    if (track.mutedInHierarchy) continue;
                    var actor = TlTrack.TargetOf(director, track);
                    hasUnresolvedTarget |= actor == null;
                    var problem = TlTargetTrackEditor.Problem(director, track, out _);
                    if (problem != null)
                        Debug.LogWarning("Tl: " + problem, director);
                    if (actor != null)
                        DependsOn(actor);
                }
            var actors = TlTrackRoute.Actors(director, timelines).ToArray();
#if TL_ENTITIES
            BakeVisibility(director, timelines, owner);
#endif
            if (actors.Length > 1 || hasUnresolvedTarget)
            {
                var assets = AddBuffer<TlBoundAsset>(owner);
                foreach (var timeline in timelines)
                    assets.Add(new TlBoundAsset { Original = TlTimelinePacker.AssetOf(timeline) });
                var links = AddBuffer<TlBoundActor>(owner);
                for (var i = 1; i < actors.Length; i++)
                    links.Add(new TlBoundActor { Target = GetEntity(actors[i], TransformUsageFlags.Dynamic) });
            }
            foreach (var actor in actors)
            {
                var target = GetEntity(actor, TransformUsageFlags.Dynamic);
                var entity = target == owner ? owner : CreateAdditionalEntity(TransformUsageFlags.None, true);
                if (entity != owner)
                    AddComponent(entity, new TlBoundPlayer { Target = target });
                BakeActor(director, alsoPlays, timelines, entity, new TlTrackRoute(director, actor), entity != owner);
            }
        }

#if TL_ENTITIES
        void BakeVisibility(PlayableDirector director, List<TimelineAsset> timelines, Entity owner)
        {
            DynamicBuffer<TlVisibilitySource> sources = default;
            for (var slot = 0; slot < timelines.Count; slot++)
            {
                foreach (var track in timelines[slot].GetOutputTracks().OfType<TlTrack>())
                {
                    if (track.mutedInHierarchy || !track.hasClips || track.Template?.ClipType != typeof(Visible)) continue;
                    var actor = TlTrack.TargetOf(director, track);
                    if (actor == null) continue;
                    var target = GetEntity(actor, TransformUsageFlags.Dynamic);
                    var children = track.GetClips().Any(clip => (clip.asset as TlClip)?.Data is global::Tl.Generated.Tl_Unity_Visible_TlData data && !data.TargetOnly);
                    foreach (var renderer in GetComponentsInChildren<Renderer>(actor))
                    {
                        DependsOn(renderer);
                        if (!renderer.enabled || renderer.forceRenderingOff || !children && renderer.gameObject != actor) continue;
                        var mesh = GetEntity(renderer.gameObject, TransformUsageFlags.Renderable);
                        if (!sources.IsCreated) sources = AddBuffer<TlVisibilitySource>(owner);
                        sources.Add(new TlVisibilitySource { Actor = target, Mesh = mesh, Slot = slot, Child = actor != renderer.gameObject });
                    }
                }
            }
        }
#endif

        void BakeActor(PlayableDirector director, TlAlsoPlays alsoPlays, List<TimelineAsset> timelines, Entity entity, TlTrackRoute route, bool external)
        {
            var added = new HashSet<ComponentType>
            {
                ComponentType.ReadWrite<TlTimelineSet>(),
                ComponentType.ReadWrite<Playback>(),
                ComponentType.ReadWrite<PlaybackSideState>(),
                ComponentType.ReadWrite<PlaybackCrossing>(),
                ComponentType.ReadWrite<DeferredKindPulse>(),
                ComponentType.ReadWrite<TimelineRequest>(),
                ComponentType.ReadWrite<TimelinePlaying>(),
                ComponentType.ReadWrite<TimelineHorizon>(),
                ComponentType.ReadWrite<TlUnregistered>(),
                ComponentType.ReadWrite<TlPlayOnAwake>(),
                ComponentType.ReadWrite<TlAlsoPlayOnAwake>(),
            };
            var reserved = external ? new HashSet<ComponentType>(added) : null;
            var baker = new TlBaker(this, entity, added, director);
            var rate = TlProjectSettings.instance.TicksPerSecond;
            BakeKinds catalog;
            try
            {
                catalog = TlTimelinePacker.Catalog;
            }
            catch (Exception error)
            {
                Debug.LogError("Tl could not prepare the timelines on " + director.name + ": " + error.Message, director);
                return;
            }
            var blobs = new List<BlobAssetReference<TlTimelineBlob>>();
            var packed = new List<TimelineAsset>();
            var mask = 0UL;
            foreach (var timeline in timelines)
            {
                try
                {
                    var blob = TlTimelinePacker.PackFor(timeline, rate, catalog, ref baker, director, out var reached, route);
                    AddBlobAsset(ref blob, out _);
                    blobs.Add(blob);
                    packed.Add(timeline);
                    mask |= reached;
                }
                catch (Exception error)
                {
                    Debug.LogError("Tl could not prepare " + timeline.name + " on " + director.name + ": " + error.Message, director);
                }
            }
            if (blobs.Count == 0)
                return;
            var settings = external ? new HashSet<ComponentType>(added.Where(type => !reserved.Contains(type) && !type.IsBuffer && !type.IsZeroSized)) : null;
            var set = AddBuffer<TlTimelineSet>(entity);
            foreach (var blob in blobs)
                set.Add(new TlTimelineSet { Blob = blob });
            AddBuffer<Playback>(entity);
            AddBuffer<PlaybackSideState>(entity);
            AddBuffer<PlaybackCrossing>(entity);
            AddBuffer<DeferredKindPulse>(entity);
            AddBuffer<TimelineRequest>(entity);
            AddComponent<TimelinePlaying>(entity);
            SetComponentEnabled<TimelinePlaying>(entity, false);
            AddComponent<TimelineHorizon>(entity);
            AddComponent<TlUnregistered>(entity);
            var playable = director.playableAsset as TimelineAsset;
            var playableOnAwake = !external && (director.playOnAwake || alsoPlays != null && playable != null && alsoPlays.PlayOnAwake.Contains(playable));
            var playableSlot = playableOnAwake ? packed.IndexOf(playable) : -1;
            var alsoSlots = new List<int>();
            if (!external && alsoPlays != null)
                foreach (var alsoTimeline in alsoPlays.Timelines.Concat(alsoPlays.PlayOnAwake))
                {
                    var slot = alsoTimeline == null || !alsoPlays.PlayOnAwake.Contains(alsoTimeline) ? -1 : packed.IndexOf(alsoTimeline);
                    if (slot >= 0 && slot != playableSlot && !alsoSlots.Contains(slot))
                        alsoSlots.Add(slot);
                }
            if (playableSlot >= 0 || alsoSlots.Count > 0)
                AddComponent(entity, new TlPlayOnAwake { Slot = playableSlot, At = playableSlot >= 0 ? (ushort)Math.Min(ushort.MaxValue, TlTimelinePacker.Ticks(director.initialTime, rate)) : (ushort)0 });
            if (alsoSlots.Count > 0)
            {
                var alsoOnAwakeSlots = AddBuffer<TlAlsoPlayOnAwake>(entity);
                foreach (var slot in alsoSlots)
                    alsoOnAwakeSlots.Add(new TlAlsoPlayOnAwake { Slot = slot });
            }
            TlKindBaking.AddReached(this, entity, mask, catalog.Names, added, director.name);
            if (!external) return;
            var names = catalog.Names;
            for (var k = 0; k < names.Count && k < 64; k++)
            {
                if ((mask & (1UL << k)) == 0) continue;
                var registry = TimelineKindSets.Registry;
                var kind = registry.IndexOf(names[k]);
                if (kind < 0) continue;
                foreach (var column in registry[kind].Columns)
                    added.Add(ComponentType.ReadWrite(column));
            }
            var values = AddBuffer<TlBoundValue>(entity);
            if (playableSlot < 0 && alsoSlots.Count == 0)
                added.Remove(ComponentType.ReadWrite<TlPlayOnAwake>());
            if (alsoSlots.Count == 0)
                added.Remove(ComponentType.ReadWrite<TlAlsoPlayOnAwake>());
            foreach (var type in added)
                values.Add(new TlBoundValue { Type = type.TypeIndex, Copy = settings.Contains(type) });
        }
    }
}
#endif
