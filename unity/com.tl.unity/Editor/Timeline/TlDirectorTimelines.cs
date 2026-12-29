using System.Collections.Generic;
using System.Linq;
using System.Reflection;
#if TL_ENTITIES
using Unity.Entities;
#endif
#if TL_ENTITIES || TL_STANDIN
using TimelineHash = Unity.Entities.Hash128;
#else
using TimelineHash = UnityEngine.GUID;
#endif
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Tl.Unity.Editor
{
    [global::Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal readonly struct TlTrackRoute
    {
        readonly PlayableDirector director;
        readonly bool baking;
        readonly ulong pick;
        internal readonly global::UnityEngine.GameObject Actor;
        internal static bool FindsPicksNow;

        internal TlTrackRoute(PlayableDirector owner, global::UnityEngine.GameObject actor, bool baking = false)
        {
            director = owner;
            this.baking = baking;
            pick = 0;
            Actor = actor;
        }

        internal TlTrackRoute(PlayableDirector owner, ulong who)
        {
            director = owner;
            baking = true;
            pick = who;
            Actor = null;
        }

        internal static bool PicksLater(TrackAsset track, bool baking) => baking && !FindsPicksNow && track is TlTrack tl && tl.Pick != null;

        internal static List<ulong> Picks(IEnumerable<TimelineAsset> timelines, bool baking)
            => timelines.SelectMany(timeline => timeline.GetOutputTracks()).OfType<TlTrack>()
                .Where(track => !track.mutedInHierarchy && PicksLater(track, baking) && (track.hasClips || track.GetMarkers().Any()))
                .Select(track => track.Pick.Who).Distinct().ToList();

        internal static global::UnityEngine.GameObject Target(PlayableDirector owner, TrackAsset track, bool baking = false)
        {
            if (!(track is TlTrack tl)) return owner.gameObject;
            if (PicksLater(track, baking)) return null;
            if (tl.Pick != null) return TlTrack.TargetOf(owner, tl);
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

        internal static bool CollectClipTargets(PlayableDirector owner, IEnumerable<TimelineAsset> timelines, System.Type clipType, HashSet<global::UnityEngine.GameObject> targets, bool baking = false, List<global::UnityEngine.GameObject> ordered = null)
        {
            var hasClipTracks = false;
            foreach (var timeline in timelines)
                foreach (var track in timeline.GetOutputTracks().OfType<TlTrack>())
                {
                    if (track.mutedInHierarchy || !track.hasClips || track.Template == null || track.Template.ClipType != clipType)
                        continue;
                    hasClipTracks = true;
                    var actor = Target(owner, track, baking);
                    if (actor != null && targets.Add(actor))
                        ordered?.Add(actor);
                }
            return hasClipTracks;
        }

        internal bool Includes(TrackAsset track) => director == null || Selects(track);

        bool Selects(TrackAsset track)
            => Actor == null ? PicksLater(track, baking) && ((TlTrack)track).Pick.Who == pick : Target(director, track, baking) == Actor;

        string Suffix(TimelineAsset timeline)
        {
            if (director == null) return "";
            var tracks = timeline.GetOutputTracks().OfType<TlTrack>().Where(t => !t.mutedInHierarchy).ToArray();
            var selected = new bool[tracks.Length];
            for (var i = 0; i < tracks.Length; i++) selected[i] = Selects(tracks[i]);
            if (Actor == director.gameObject && selected.All(value => value)) return "";
            return "__tl_" + (Actor == null ? "pick" : Actor == director.gameObject ? "root" : "actor") + string.Concat(selected.Select(value => value ? "1" : "0"));
        }

        internal string Name(TimelineAsset timeline) => timeline.name + Suffix(timeline);

        internal TimelineHash Asset(TimelineAsset timeline)
        {
            var suffix = Suffix(timeline);
            var asset = TlTimelinePacker.AssetOf(timeline);
            return suffix.Length == 0 ? asset : new TimelineHash(UnityEngine.Hash128.Compute(asset.ToString() + suffix).ToString());
        }
    }

    public static class TlDirectorTimelines
    {
#if TL_ENTITIES
        public static List<TimelineAsset> Collect(IBaker baker, PlayableDirector director, TlAlsoPlays alsoPlays = null)
        {
            baker.DependsOn(director.playableAsset);
            return Closure(Roots(director, alsoPlays), baker).Where(HasTl).ToList();
        }

        internal static bool CollectActors(IBaker baker, PlayableDirector director, System.Type clipType, List<global::UnityEngine.GameObject> actors, HashSet<global::UnityEngine.GameObject> explicitBoundaries)
        {
            actors.Clear();
            explicitBoundaries.Clear();
            if (baker.GetComponent<TlDirector>() != null)
                return false;
            var timelines = Collect(baker, director, baker.GetComponent<TlAlsoPlays>());
            foreach (var actor in TlTrackRoute.Actors(director, timelines, true))
                actors.Add(actor);
            TlTrackRoute.CollectClipTargets(director, timelines, clipType, explicitBoundaries, true);
            return true;
        }

        internal static void AddOtherActors(PlayableDirector director, System.Type clipType, HashSet<global::UnityEngine.GameObject> boundaries)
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
                    TlTrackRoute.CollectClipTargets(other, timelines, clipType, boundaries);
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
            var timelines = Closure(Roots(director, director.GetComponent<TlAlsoPlays>())).Where(HasTl);
            hasClipTracks = TlTrackRoute.CollectClipTargets(director, timelines, clipType, explicitBoundaries, ordered: clipActors);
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
                var markerTrack = timeline.markerTrack;
                if (dependsOn != null && markerTrack != null)
                {
                    dependsOn(markerTrack);
                    if (markerTrack.mutedInHierarchy && timeline.durationMode == TimelineAsset.DurationMode.BasedOnClips)
                        foreach (var marker in markerTrack.GetMarkers())
                            if (marker is TlMarker tl)
                                dependsOn(tl);
                }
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

        internal static bool HasTl(TimelineAsset timeline) => timeline != null &&
            (timeline.GetOutputTracks().OfType<TlTrack>().Any() || AllMarkers(timeline, includeMutedGlobal: true).Any(marker => marker.Data != null));

        public static IEnumerable<TlMarker> Markers(TimelineAsset timeline) => AllMarkers(timeline).Where(marker => marker.Data != null);

        public static IEnumerable<TlMarker> AllMarkers(TimelineAsset timeline) => AllMarkers(timeline, includeMutedGlobal: false);

        static IEnumerable<TlMarker> AllMarkers(TimelineAsset timeline, bool includeMutedGlobal)
        {
            if (timeline == null)
                yield break;
            var markerTrack = timeline.markerTrack;
            if (markerTrack != null && (includeMutedGlobal || !markerTrack.mutedInHierarchy))
                foreach (var marker in markerTrack.GetMarkers())
                    if (marker is TlMarker tl)
                        yield return tl;
            foreach (var track in timeline.GetOutputTracks())
            {
                if (track == markerTrack || track.mutedInHierarchy)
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
