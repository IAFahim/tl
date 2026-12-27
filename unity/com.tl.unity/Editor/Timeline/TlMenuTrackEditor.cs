using System;
using UnityEditor;
using UnityEditor.Timeline;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Tl.Unity.Editor
{
    [CustomTimelineEditor(typeof(TlTrack))]
#if UNITY_7000_0_OR_NEWER
    [global::Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class TlTargetTrackEditor : TrackEditor
    {
        public static event Func<TlTrack, GameObject, Type> MissingComponent;
        internal static event Func<PlayableDirector, string, Type, GameObject, bool, string> TrackProblem;

        public static string Problem(PlayableDirector director, TlTrack track, out Type missing)
            => Problem(director, track, TlTrack.TargetOf(director, track), false, out missing);

        internal static string Problem(PlayableDirector director, TlTrack track, GameObject actor, out Type missing)
            => Problem(director, track, actor, false, out missing);

        internal static string Problem(PlayableDirector director, TlTrack track, GameObject actor, bool baking, out Type missing)
        {
            missing = null;
            if (track == null || track.Template == null || !track.hasClips || track.mutedInHierarchy) return null;
            var clip = track.Template.ClipType;
            if (actor == null)
            {
                var assigned = director != null ? director.GetGenericBinding(track) : null;
                return assigned != null
                    ? "Enable " + assigned.name + " for " + track.name + " (" + clip.Name + "). This track is skipped."
                    : "Assign an active Target for " + track.name + " (" + clip.Name + "). This track is skipped.";
            }
            if (clip == typeof(Visible))
            {
#if TL_ENTITIES && !TL_GRAPHICS
                if (director != null && !director.TryGetComponent<TlDirector>(out _))
                    return track.name + " needs Entities Graphics (com.unity.entities.graphics) for Visible in a SubScene.";
#endif
                foreach (var window in track.GetClips())
                    if ((window.asset as TlClip)?.Data is global::Tl.Generated.Tl_Unity_Visible_TlData data && data.TargetOnly && actor.GetComponent<Renderer>() == null)
                        return track.name + " needs a Renderer on " + actor.name + ". Clear Target Only to include its children.";
                return actor.GetComponentInChildren<Renderer>(true) == null ? track.name + " needs a Renderer on " + actor.name + " or its children." : null;
            }
            if (director != null && director.TryGetComponent<TlDirector>(out _))
            {
                if (director.GetGenericBinding(track) == null) return null;
                foreach (var receiver in actor.GetComponents<TlBinding>())
                    if (receiver != null && receiver.ValueType == clip)
                        return receiver.enabled ? null : "Enable " + receiver.GetType().Name + " on " + actor.name + " for " + track.name + ".";
                foreach (var candidate in TypeCache.GetTypesDerivedFrom<TlBinding>())
                    if (!candidate.IsAbstract && !candidate.ContainsGenericParameters && typeof(TlBinding<>).MakeGenericType(clip).IsAssignableFrom(candidate))
                    {
                        missing = candidate;
                        break;
                    }
                if (missing == null)
                    return track.name + " (" + clip.Name + ") needs a TlBinding<" + clip.Name + "> on " + actor.name + ".";
            }
            else
            {
                if (MissingComponent != null)
                {
                    foreach (Func<TlTrack, GameObject, Type> check in MissingComponent.GetInvocationList())
                    {
                        missing = check(track, actor);
                        if (missing != null) break;
                    }
                }
                if (missing == null && TrackProblem != null)
                {
                    foreach (Func<PlayableDirector, string, Type, GameObject, bool, string> check in TrackProblem.GetInvocationList())
                    {
                        var problem = check(director, track.name, clip, actor, baking);
                        if (problem != null) return problem;
                    }
                }
            }
            return missing == null ? null : track.name + " (" + clip.Name + ") needs " + missing.Name + " on " + actor.name + ".";
        }

        internal static void DrawProblem(PlayableDirector director, TlTrack track)
        {
            var message = Problem(director, track, out var missing);
            if (message == null) return;
            EditorGUILayout.HelpBox(message, MessageType.Warning);
            if (missing == null || !typeof(Component).IsAssignableFrom(missing) || missing.IsAbstract) return;
            var actor = TlTrack.TargetOf(director, track);
            if (actor == null || actor.GetComponent(missing) != null) return;
            if (GUILayout.Button("Add " + missing.Name + " to " + actor.name))
            {
                Undo.AddComponent(actor, missing);
                director.RebuildGraph();
                TimelineEditor.Refresh(RefreshReason.ContentsModified);
            }
        }

        public override TrackDrawOptions GetTrackOptions(TrackAsset track, UnityEngine.Object binding)
        {
            var options = base.GetTrackOptions(track, binding);
            var director = TimelineEditor.inspectedDirector;
            if (director != null && director.playableAsset == track.timelineAsset)
            {
                var message = Problem(director, (TlTrack)track, out var missing);
                if (missing != null && typeof(Component).IsAssignableFrom(missing) && !missing.IsAbstract)
                {
                    var actor = TlTrack.TargetOf(director, (TlTrack)track);
                    if (actor != null && actor.GetComponent(missing) == null)
                        message += " Select " + director.name + " and click 'Add " + missing.Name + " to " + actor.name + "' in the Playable Director Inspector. Use Edit > Undo to remove it.";
                }
                if (message != null) options.errorText = message;
            }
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
