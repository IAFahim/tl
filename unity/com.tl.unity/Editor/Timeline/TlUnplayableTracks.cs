#if TL_ENTITIES || TL_STANDIN
using System.Collections.Generic;
using Unity.Entities;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Tl.Unity.Editor
{
    static class TlUnplayableTracks
    {
        internal static void Warn(IBaker baker, PlayableDirector director, List<TimelineAsset> timelines)
        {
            foreach (var timeline in timelines)
            {
                var names = Names(baker, timeline);
                if (names.Count == 0) continue;
                var one = names.Count == 1;
                Debug.LogWarning("Tl: timeline '" + timeline.name + "' on " + director.name + " has " + (one ? "a track that doesn't" : "tracks that don't") +
                    " run in a SubScene: " + string.Join(", ", names) + ". Only Tl tracks play there. Mute " + (one ? "it" : "them") +
                    ", or play the timeline on a GameObject in a normal scene with Tl Director.", director);
            }
        }

        static List<string> Names(IBaker baker, TimelineAsset timeline)
        {
            var names = new List<string>();
            foreach (var track in timeline.GetOutputTracks())
            {
                if (track is TlTrack || track == timeline.markerTrack) continue;
                baker.DependsOn(track);
                for (var parent = track.parent as TrackAsset; parent != null; parent = parent.parent as TrackAsset)
                    baker.DependsOn(parent);
                if (track.mutedInHierarchy || IsEmpty(track)) continue;
                names.Add("'" + track.name + "' (" + ObjectNames.NicifyVariableName(track.GetType().Name) + ")");
            }
            return names;
        }

        static bool IsEmpty(TrackAsset track) => track.isEmpty && !(track is AnimationTrack animation && animation.infiniteClip != null);
    }
}
#endif
