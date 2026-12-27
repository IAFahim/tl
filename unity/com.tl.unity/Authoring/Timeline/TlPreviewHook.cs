using System;
using System.Runtime.CompilerServices;
using UnityEngine.Playables;

[assembly: InternalsVisibleTo("Tl.Unity.Director.Editor.Tests")]
#if !TL_ENTITIES && !TL_STANDIN
[assembly: InternalsVisibleTo("Tl.Unity.Tracks.Editor")]
#endif

namespace Tl.Unity
{
#if UNITY_7000_0_OR_NEWER
    [global::Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class TlPreviewHook
    {
#if UNITY_EDITOR
        internal static uint AuthoringRate = 60;
#endif
        public static Action<PlayableDirector> Evaluate;
        public static Action<PlayableDirector> MixerDestroyed;
        static Playable previousRoot;
        static ulong previousFrame;

        internal static void Dispatch(PlayableGraph graph, ulong frame, ref PlayableDirector owner)
        {
            var root = graph.GetRootPlayable(0);
            if (previousFrame == frame && previousRoot.Equals(root)) return;
            if (!(graph.GetResolver() is PlayableDirector director)) return;
            previousRoot = root;
            previousFrame = frame;
            owner = director;
            Evaluate(director);
        }
    }

    public sealed class TlPreviewMixer : PlayableBehaviour
    {
        PlayableDirector owner;
        internal TlDirector Host;
        internal UnityEngine.Object Binding;
        Playable root;

        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            if (Host != null)
            {
                if (!root.IsValid())
                    root = playable.GetGraph().GetRootPlayable(0);
                if (!ReferenceEquals(Binding, playerData))
                {
                    Binding = playerData as UnityEngine.Object;
                    Host.Release();
                }
                Host.Process(root, info);
                return;
            }
            if (UnityEngine.Application.isPlaying || TlPreviewHook.Evaluate == null)
                return;
            TlPreviewHook.Dispatch(playable.GetGraph(), info.frameId, ref owner);
        }

        public override void OnPlayableDestroy(Playable playable)
        {
            if (Host != null) Host.Drop(root);
            Host = null;
            if (!ReferenceEquals(owner, null)) TlPreviewHook.MixerDestroyed?.Invoke(owner);
            owner = null;
        }
    }
}

namespace Tl.Unity
{
#if UNITY_7000_0_OR_NEWER
    [global::Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class TlPreviewProperties
    {
        public static readonly string[] Transform =
        {
            "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z",
            "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w",
            "m_LocalScale.x", "m_LocalScale.y", "m_LocalScale.z",
        };
    }
}
