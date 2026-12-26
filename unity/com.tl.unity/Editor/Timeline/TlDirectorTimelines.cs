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
    public static class TlDirectorTimelines
    {
#if TL_ENTITIES
        public static List<TimelineAsset> Collect(IBaker baker, PlayableDirector director, TlAlsoPlays alsoPlays = null)
        {
            baker.DependsOn(director.playableAsset);
            return Closure(Roots(director, alsoPlays), baker).Where(HasTl).ToList();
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
