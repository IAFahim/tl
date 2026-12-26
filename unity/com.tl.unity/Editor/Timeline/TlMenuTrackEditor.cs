using UnityEditor.Timeline;
using UnityEngine.Timeline;

namespace Tl.Unity.Editor
{
    [CustomTimelineEditor(typeof(TlTrack))]
    public sealed class TlTargetTrackEditor : TrackEditor
    {
        public override TrackDrawOptions GetTrackOptions(TrackAsset track, UnityEngine.Object binding)
        {
            var options = base.GetTrackOptions(track, binding);
            var director = TimelineEditor.inspectedDirector;
            if (director != null && director.playableAsset == track.timelineAsset && TlTrack.TargetOf(director, (TlTrack)track) == null)
                options.errorText = "Assign an active Target. This track is skipped.";
            return options;
        }
    }

    [CustomTimelineEditor(typeof(TlMenuTrack))]
    public sealed class TlMenuTrackEditor : TrackEditor
    {
        public override void OnCreate(TrackAsset track, TrackAsset copiedFrom)
        {
            if (track is TlMenuTrack stub)
                TlTrackSwap.Replace(stub);
        }
    }
}
