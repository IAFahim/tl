using System.Collections.Generic;
using System.Linq;
using System.Reflection;
#if TL_ENTITIES
using Unity.Entities;
#endif
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Tl.Unity.Editor
{
#if TL_ENTITIES
    internal readonly struct TlTrackRoute
    {
        readonly PlayableDirector director;
        readonly bool baking;
        internal readonly global::UnityEngine.GameObject Actor;

        internal TlTrackRoute(PlayableDirector owner, global::UnityEngine.GameObject actor, bool baking = false)
        {
            director = owner;
            this.baking = baking;
            Actor = actor;
        }

        internal static global::UnityEngine.GameObject Target(PlayableDirector owner, TrackAsset track, bool baking = false)
        {
            if (!(track is TlTrack tl)) return owner.gameObject;
            if (!baking || !UnityEditor.PrefabUtility.IsPartOfPrefabAsset(owner))
                return TlTrack.TargetOf(owner, tl);
            var binding = owner.GetGenericBinding(tl);
            if (binding == null) return TlTrack.TargetOf(owner, tl);
            if (binding is UnityEngine.Behaviour behaviour && !behaviour.enabled) return null;
            var actor = binding is UnityEngine.Component component ? component.gameObject : binding as UnityEngine.GameObject;
            if (actor == null || !UnityEditor.PrefabUtility.IsPartOfPrefabAsset(actor)) return null;
            for (var parent = actor.transform; parent != null; parent = parent.parent)
                if (!parent.gameObject.activeSelf) return null;
            return actor;
        }

        internal static IEnumerable<global::UnityEngine.GameObject> Actors(PlayableDirector owner, IEnumerable<TimelineAsset> timelines, bool baking = false)
        {
            yield return owner.gameObject;
            var seen = new HashSet<global::UnityEngine.GameObject> { owner.gameObject };
            foreach (var timeline in timelines)
                foreach (var track in timeline.GetOutputTracks().OfType<TlTrack>())
                    if (!track.mutedInHierarchy && (track.hasClips || track.GetMarkers().Any()))
                    {
                        var actor = Target(owner, track, baking);
                        if (actor != null && seen.Add(actor))
                            yield return actor;
                    }
        }

        internal static void FillExplicitBoundActors(PlayableDirector owner, IEnumerable<TimelineAsset> timelines, HashSet<global::UnityEngine.GameObject> result)
        {
            foreach (var timeline in timelines)
                foreach (var track in timeline.GetOutputTracks().OfType<TlTrack>())
                {
                    if (track.mutedInHierarchy || (!track.hasClips && !track.GetMarkers().Any()))
                        continue;
                    var binding = owner.GetGenericBinding(track);
                    if (binding == null)
                        continue;
                    var actor = binding is global::UnityEngine.Component component ? component.gameObject : binding as global::UnityEngine.GameObject;
                    if (actor != null)
                        result.Add(actor);
                }
        }

        internal bool Includes(TrackAsset track) => director == null || Target(director, track, baking) == Actor;

        string Suffix(TimelineAsset timeline)
        {
            if (director == null) return "";
            var tracks = timeline.GetOutputTracks().OfType<TlTrack>().Where(t => !t.mutedInHierarchy).ToArray();
            var owner = director;
            var actor = Actor;
            var forBake = baking;
            var selected = tracks.Select(t => Target(owner, t, forBake) == actor).ToArray();
            if (Actor == director.gameObject && selected.All(value => value)) return "";
            return "__tl_" + (Actor == director.gameObject ? "root" : "actor") + string.Concat(selected.Select(value => value ? "1" : "0"));
        }

        internal string Name(TimelineAsset timeline) => timeline.name + Suffix(timeline);

        internal global::Unity.Entities.Hash128 Asset(TimelineAsset timeline)
        {
            var suffix = Suffix(timeline);
            var asset = TlTimelinePacker.AssetOf(timeline);
            return suffix.Length == 0 ? asset : new global::Unity.Entities.Hash128(UnityEngine.Hash128.Compute(asset.ToString() + suffix).ToString());
        }
    }
#endif

    public static class TlDirectorTimelines
    {
#if TL_ENTITIES
        public static List<TimelineAsset> Collect(IBaker baker, PlayableDirector director, TlAlsoPlays alsoPlays = null)
        {
            baker.DependsOn(director.playableAsset);
            return Closure(Roots(director, alsoPlays), baker).Where(HasTl).ToList();
        }

        internal static bool CollectActors(IBaker baker, PlayableDirector director, List<global::UnityEngine.GameObject> actors, HashSet<global::UnityEngine.GameObject> explicitBoundaries)
        {
            actors.Clear();
            explicitBoundaries.Clear();
            if (baker.GetComponent<TlDirector>() != null)
                return false;
            var timelines = Collect(baker, director, baker.GetComponent<TlAlsoPlays>());
            if (timelines.Count == 0)
                return false;
            foreach (var actor in TlTrackRoute.Actors(director, timelines, true))
                actors.Add(actor);
            TlTrackRoute.FillExplicitBoundActors(director, timelines, explicitBoundaries);
            return true;
        }

        internal static void AddOtherActors(PlayableDirector director, HashSet<global::UnityEngine.GameObject> boundaries)
        {
            var scene = director.gameObject.scene;
            if (!scene.IsValid() || !scene.isLoaded)
                return;
            var directors = new List<PlayableDirector>();
            foreach (var root in scene.GetRootGameObjects())
            {
                root.GetComponentsInChildren(true, directors);
                foreach (var other in directors)
                {
                    if (other == director || other.GetComponent<TlDirector>() != null)
                        continue;
                    var timelines = Closure(Roots(other, other.GetComponent<TlAlsoPlays>())).Where(HasTl);
                    TlTrackRoute.FillExplicitBoundActors(other, timelines, boundaries);
                }
            }
        }

        internal static bool CollectPreviewActors(PlayableDirector director, System.Type clipType, List<global::UnityEngine.GameObject> clipActors, HashSet<global::UnityEngine.GameObject> explicitBoundaries, out bool hasClipTracks)
        {
            hasClipTracks = false;
            clipActors.Clear();
            explicitBoundaries.Clear();
            if (director == null || director.GetComponent<TlDirector>() != null)
                return false;
            var timelines = Closure(Roots(director, director.GetComponent<TlAlsoPlays>())).Where(HasTl).ToList();
            TlTrackRoute.FillExplicitBoundActors(director, timelines, explicitBoundaries);
            var seen = new HashSet<global::UnityEngine.GameObject>();
            foreach (var timeline in timelines)
                foreach (var track in timeline.GetOutputTracks().OfType<TlTrack>())
                {
                    if (track.mutedInHierarchy || !track.hasClips || track.Template == null || track.Template.ClipType != clipType)
                        continue;
                    hasClipTracks = true;
                    var actor = TlTrack.TargetOf(director, track);
                    if (actor != null && seen.Add(actor))
                        clipActors.Add(actor);
                }
            return true;
        }
#endif

        internal static IEnumerable<TimelineAsset> Roots(PlayableDirector director, TlAlsoPlays alsoPlays)
        {
            if (director.playableAsset is TimelineAsset first)
                yield return first;
            if (alsoPlays != null)
                foreach (var other in alsoPlays.Timelines.Concat(alsoPlays.PlayOnAwake))
                    if (other != null)
                        yield return other;
        }

#if TL_ENTITIES
        internal static IEnumerable<TimelineAsset> Closure(IEnumerable<TimelineAsset> roots, IBaker baker = null)
            => ClosureWithDependencies(roots, baker == null ? null : item => baker.DependsOn(item));
#else
        internal static IEnumerable<TimelineAsset> Closure(IEnumerable<TimelineAsset> roots)
            => ClosureWithDependencies(roots, null);
#endif

        static IEnumerable<TimelineAsset> ClosureWithDependencies(IEnumerable<TimelineAsset> roots, System.Action<UnityEngine.Object> dependsOn)
        {
            var visited = new HashSet<TimelineAsset>();
            var queue = new Queue<TimelineAsset>(roots);
            while (queue.Count > 0)
            {
                var timeline = queue.Dequeue();
                if (timeline == null || !visited.Add(timeline))
                    continue;
                dependsOn?.Invoke(timeline);
                if (timeline.markerTrack != null)
                    dependsOn?.Invoke(timeline.markerTrack);
                var settings = Settings(timeline);
                if (settings != null)
                {
                    dependsOn?.Invoke(settings);
                    if (settings.Next != null)
                        dependsOn?.Invoke(settings.Next);
                    if (settings.End == TlEnd.Next && settings.Next != null)
                        queue.Enqueue(settings.Next);
                }
                foreach (var track in timeline.GetOutputTracks().OfType<TlTrack>())
                {
                    dependsOn?.Invoke(track);
                    for (var parent = track.parent as TrackAsset; parent != null; parent = parent.parent as TrackAsset)
                        dependsOn?.Invoke(parent);
                    foreach (var clip in track.GetClips())
                    {
                        dependsOn?.Invoke(clip.asset);
                        foreach (var target in Targets((clip.asset as TlClip)?.Data))
                        {
                            dependsOn?.Invoke(target);
                            queue.Enqueue(target);
                        }
                    }
                }
                foreach (var marker in Markers(timeline))
                {
                    dependsOn?.Invoke(marker);
                    if (marker.parent != null)
                        dependsOn?.Invoke(marker.parent);
                    foreach (var target in Targets(marker.Data))
                    {
                        dependsOn?.Invoke(target);
                        queue.Enqueue(target);
                    }
                }
                yield return timeline;
            }
        }

        internal static bool HasTl(TimelineAsset timeline) => timeline != null && (timeline.GetOutputTracks().OfType<TlTrack>().Any() || Markers(timeline).Any());

        public static IEnumerable<TlMarker> Markers(TimelineAsset timeline) => AllMarkers(timeline).Where(marker => marker.Data != null);

        public static IEnumerable<TlMarker> AllMarkers(TimelineAsset timeline)
        {
            if (timeline == null)
                yield break;
            if (timeline.markerTrack != null)
                foreach (var marker in timeline.markerTrack.GetMarkers())
                    if (marker is TlMarker tl)
                        yield return tl;
            foreach (var track in timeline.GetOutputTracks())
            {
                if (track == timeline.markerTrack || track.mutedInHierarchy)
                    continue;
                foreach (var marker in track.GetMarkers())
                    if (marker is TlMarker tl)
                        yield return tl;
            }
        }

        public static IEnumerable<TimelineAsset> Targets(TlClipData data)
        {
            if (data == null)
                yield break;
            foreach (var field in data.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
                if (field.FieldType == typeof(TimelineAsset) && field.GetValue(data) is TimelineAsset target && target != null)
                    yield return target;
        }

        public static IEnumerable<TimelineAsset> IdFields(TlClipData data)
        {
            if (data == null)
                yield break;
            foreach (var field in data.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
            {
                if (field.FieldType != typeof(TimelineAsset) || !(field.GetValue(data) is TimelineAsset target) || target == null)
                    continue;
                var clipField = data.ClipType.GetField(field.Name, BindingFlags.Instance | BindingFlags.Public);
                if (clipField != null && clipField.FieldType == typeof(global::Tl.TimelineId))
                    yield return target;
            }
        }

        public static TlTimelineSettings Settings(TimelineAsset timeline)
        {
            if (timeline == null || timeline.markerTrack == null)
                return null;
            foreach (var marker in timeline.markerTrack.GetMarkers())
                if (marker is TlTimelineSettings settings)
                    return settings;
            return null;
        }
    }
}
