#if TL_ENTITIES || TL_STANDIN
using System;
using System.Collections.Generic;
using System.Linq;
using Tl.Gen.Tlb;
using Unity.Entities;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

#if TL_ENTITIES && !TL_GRAPHICS
[assembly: RegisterUnityEngineComponentType(typeof(Renderer))]
#endif

namespace Tl.Unity.Editor
{
    [BakingType]
    internal struct TlBoundPlayer : IComponentData
    {
        public Entity Target;
        public Entity Owner;
    }

    [BakingType]
    internal struct TlBoundSlot : IBufferElementData
    {
        public TlTimelineSet Slot;
    }

    [BakingType]
    internal struct TlBoundValue : IBufferElementData
    {
        public TypeIndex Type;
        public bool Copy;
    }

    [BakingType]
    internal struct TlBoundAddition : IBufferElementData
    {
        public TypeIndex Type;
    }

    [WorldSystemFilter(WorldSystemFilterFlags.BakingSystem)]
#if TL_ENTITIES
    [UpdateInGroup(typeof(PreBakingSystemGroup))]
#endif
    public partial struct TlBoundCleanupSystem : ISystem
    {
        public void OnUpdate(ref SystemState state)
        {
            var manager = state.EntityManager;
            using var query = manager.CreateEntityQuery(new EntityQueryDesc
            {
                All = new[] { ComponentType.ReadOnly<TlBoundAddition>() },
                Options = EntityQueryOptions.IncludeDisabledEntities | EntityQueryOptions.IncludePrefab
            });
            using var targets = query.ToEntityArray(global::Unity.Collections.Allocator.Temp);
            foreach (var target in targets)
            {
                using var additions = manager.GetBuffer<TlBoundAddition>(target).ToNativeArray(global::Unity.Collections.Allocator.Temp);
                foreach (var addition in additions)
                    manager.RemoveComponent(target, ComponentType.FromTypeIndex(addition.Type));
                manager.RemoveComponent<TlBoundAddition>(target);
            }
        }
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
                if (!manager.HasBuffer<TlBoundSlot>(source) || !manager.Exists(target)) continue;
                if (manager.HasBuffer<TlTimelineSet>(target))
                    throw new InvalidOperationException("Tl: a bound actor already has a timeline player. Give the actor one director.");
                using var values = manager.GetBuffer<TlBoundValue>(source).ToNativeArray(global::Unity.Collections.Allocator.Temp);
#if TL_ENTITIES
                var owner = manager.GetComponentData<TlBoundPlayer>(source).Owner;
                manager.AddComponentData(target, new TlBoundOwner { Value = owner });
#endif
                manager.AddBuffer<TlBoundAddition>(target);
#if TL_ENTITIES
                manager.GetBuffer<TlBoundAddition>(target).Add(new TlBoundAddition { Type = TypeManager.GetTypeIndex<TlBoundOwner>() });
#endif
                foreach (var value in values)
                {
                    var type = ComponentType.FromTypeIndex(value.Type);
                    if (!manager.HasComponent(target, type))
                    {
                        manager.AddComponent(target, type);
                        manager.GetBuffer<TlBoundAddition>(target).Add(new TlBoundAddition { Type = value.Type });
                    }
                    if (type.IsEnableable)
                        manager.SetComponentEnabled(target, type, manager.IsComponentEnabled(source, type));
                    if (value.Copy)
                        typeof(TlBoundPlayerBakingSystem).GetMethod(nameof(CopyValue), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                            .MakeGenericMethod(TypeManager.GetType(value.Type)).Invoke(null, new object[] { manager, source, target });
                }
                var set = manager.GetBuffer<TlTimelineSet>(target);
                foreach (var slot in manager.GetBuffer<TlBoundSlot>(source, true))
                    set.Add(slot.Slot);
                if (manager.HasComponent<TlPlayOnAwake>(source))
                    manager.SetComponentData(target, manager.GetComponentData<TlPlayOnAwake>(source));
                if (manager.HasBuffer<TlAlsoPlayOnAwake>(source))
                    manager.GetBuffer<TlAlsoPlayOnAwake>(target).CopyFrom(manager.GetBuffer<TlAlsoPlayOnAwake>(source));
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
            TlUnplayableTracks.Warn(this, director, timelines);
            if (timelines.Count == 0)
                return;
            var owner = GetEntity(TransformUsageFlags.Dynamic);
            var hasUnresolvedTarget = false;
            foreach (var timeline in timelines)
                foreach (var track in timeline.GetOutputTracks().OfType<TlTrack>())
                {
                    if (track.mutedInHierarchy) continue;
                    var actor = TlTrackRoute.Target(director, track, true);
                    hasUnresolvedTarget |= actor == null;
                    var problem = TlTargetTrackEditor.Problem(director, track, actor, true, out _);
                    if (problem != null)
                        Debug.LogWarning("Tl: " + problem, director);
                    if (actor != null)
                        DependsOn(actor);
                }
            var actors = TlTrackRoute.Actors(director, timelines, true).ToArray();
            var routed = actors.Length > 1 || hasUnresolvedTarget;
            foreach (var track in timelines.SelectMany(timeline => timeline.GetOutputTracks()).OfType<TlTrack>())
                if (!track.mutedInHierarchy && track.hasClips && TlTrackRoute.PicksLater(track, true) && track.Template?.ClipType == typeof(Visible))
                    Debug.LogWarning("Tl: " + track.name + " shows and hides an object that is picked while the game runs. In a SubScene, Visible needs an object in the track's header. This track is skipped.", director);
            var picks = TlTrackRoute.Picks(timelines, true);
            var packed = BakeActor(director, alsoPlays, timelines, owner, new TlTrackRoute(director, director.gameObject, true), false, routed, picks);
            if (packed == null)
                return;
#if TL_ENTITIES
            BakeVisibility(director, packed, owner);
#endif
            if (routed)
            {
                var assets = AddBuffer<TlBoundAsset>(owner);
                foreach (var timeline in timelines)
                    assets.Add(new TlBoundAsset { Original = TlTimelinePacker.AssetOf(timeline) });
                var links = AddBuffer<TlBoundActor>(owner);
                for (var i = 1; i < actors.Length; i++)
                    links.Add(new TlBoundActor { Target = GetEntity(actors[i], TransformUsageFlags.Dynamic) });
            }
            foreach (var actor in actors.Skip(1))
            {
                var target = GetEntity(actor, TransformUsageFlags.Dynamic);
                var entity = CreateAdditionalEntity(TransformUsageFlags.None, true);
                if (BakeActor(director, alsoPlays, timelines, entity, new TlTrackRoute(director, actor, true), true, true) != null)
                    AddComponent(entity, new TlBoundPlayer { Target = target, Owner = owner });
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
                    var actor = TlTrackRoute.Target(director, track, true);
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

        List<TimelineAsset> BakeActor(PlayableDirector director, TlAlsoPlays alsoPlays, List<TimelineAsset> timelines, Entity entity, TlTrackRoute route, bool external, bool routed, List<ulong> picks = null)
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
                return null;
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
                    var reason = routed ? " Playback on " + route.Actor.name + " was skipped to keep bound timeline slots aligned." : "";
                    Debug.LogError("Tl could not prepare " + timeline.name + " on " + director.name + ": " + error.Message + reason, director);
                    if (routed) return null;
                }
            }
            if (blobs.Count == 0)
                return null;
            var picked = new List<TlPickedActor>();
            if (picks != null)
                foreach (var who in picks)
                    for (var slot = 0; slot < packed.Count; slot++)
                    {
                        var part = new TlTrackRoute(director, who);
                        if (!packed[slot].GetOutputTracks().Any(track => !track.mutedInHierarchy && part.Includes(track)))
                            continue;
                        try
                        {
                            var ignored = default(TlBaker);
                            var blob = TlTimelinePacker.PackFor(packed[slot], rate, catalog, ref ignored, director, out _, part);
                            AddBlobAsset(ref blob, out _);
                            picked.Add(new TlPickedActor { Who = who, Original = TlTimelinePacker.AssetOf(packed[slot]), Slot = slot, Set = blobs.Count });
                            blobs.Add(blob);
                        }
                        catch (Exception error)
                        {
                            Debug.LogError("Tl could not prepare " + packed[slot].name + " on " + director.name + " for the object it picks: " + error.Message, director);
                        }
                    }
            if (picked.Count != 0)
            {
                var actors = AddBuffer<TlPickedActor>(entity);
                foreach (var pick in picked) actors.Add(pick);
            }
            var settings = external ? new HashSet<ComponentType>(added.Where(type => !reserved.Contains(type) && !type.IsBuffer && !type.IsZeroSized)) : null;
            if (external)
            {
                var slots = AddBuffer<TlBoundSlot>(entity);
                foreach (var blob in blobs)
                    slots.Add(new TlBoundSlot { Slot = new TlTimelineSet { Blob = blob } });
            }
            else
            {
                var set = AddBuffer<TlTimelineSet>(entity);
                foreach (var blob in blobs)
                    set.Add(new TlTimelineSet { Blob = blob });
            }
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
            if (!external) return packed;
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
            return packed;
        }
    }
}
#endif
