using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Tl.Unity.Tracks.Editor")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Tl.Unity.Visibility")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Tl.Unity.Visibility.Tests")]

namespace Tl.Unity
{
    [TlClip("Object/Visible")]
    public struct Visible : IBlend<Visible>
    {
        public bool TargetOnly;

        public void Blend(in Visible first, in Visible second, float factor, out Visible result)
            => result = new Visible { TargetOnly = first.TargetOnly && second.TargetOnly };
    }

#if TL_ENTITIES
    [TlState]
    public partial struct VisibleSurfaces
    {
        public const int Root = 1;
        public const int Descendants = 2;
        public int Mask;
    }

    [TlKind(Accepts = KindEntries.Both)]
    public struct VisibilityKind
    {
        public static void Combine(ref int mask, in int next) => mask |= next;
        public static void Apply(in int mask, ref VisibleSurfaces surfaces) => surfaces.Mask = mask;
        public static void Idle(ref VisibleSurfaces surfaces) => surfaces.Mask = 0;
    }

    public struct VisibilityTrack : ITlTrack<Visible>
    {
        [Feeds(typeof(VisibilityKind))]
        public static int Evaluate(in TlFrame<Visible> frame) => frame.Clip.TargetOnly
            ? VisibleSurfaces.Root
            : VisibleSurfaces.Root | VisibleSurfaces.Descendants;
    }

    [global::Unity.Entities.BakingType]
    internal struct TlVisibilitySource : global::Unity.Entities.IBufferElementData
    {
        public global::Unity.Entities.Entity Actor;
        public global::Unity.Entities.Entity Mesh;
        public int Slot;
        public bool Child;
    }
#endif

    internal sealed class TlVisibility
    {
        sealed class Surface
        {
            public readonly Renderer Renderer;
            public readonly List<(GameObject Actor, int Start, int End)> Windows = new List<(GameObject, int, int)>();
            bool hidden;

            public Surface(Renderer renderer) => Renderer = renderer;

            public void Sample(int tick)
            {
                if (Renderer == null) return;
                var controlled = false;
                foreach (var window in Windows)
                {
                    if (window.Actor == null || !window.Actor.activeInHierarchy) continue;
                    controlled = true;
                    if (tick >= window.Start && tick < window.End)
                    {
                        Hide(false);
                        return;
                    }
                }
                Hide(controlled);
            }

            public void Hide(bool value)
            {
                if (hidden == value || Renderer == null) return;
                if (value && Renderer.forceRenderingOff) return;
                Renderer.forceRenderingOff = value;
                hidden = value;
            }
        }

        readonly Dictionary<Renderer, Surface> surfaces = new Dictionary<Renderer, Surface>();

        public static TlVisibility Preview(PlayableDirector director, uint rate)
        {
            if (!(director.playableAsset is TimelineAsset asset)) return null;
            TlVisibility visibility = null;
            foreach (var output in asset.GetOutputTracks())
            {
                if (!(output is TlTrack track) || track.mutedInHierarchy || track.Template?.ClipType != typeof(Visible)) continue;
                var actor = TlTrack.TargetOf(director, track);
                if (actor == null) continue;
                foreach (var clip in track.GetClips())
                {
                    if (!((clip.asset as TlClip)?.Data is global::Tl.Generated.Tl_Unity_Visible_TlData data)) continue;
                    var start = (int)System.Math.Round(clip.start * rate);
                    var end = System.Math.Max(start + 1, (int)System.Math.Round(clip.end * rate));
                    visibility ??= new TlVisibility();
                    visibility.Add(actor, data.TargetOnly, start, end);
                }
            }
            return visibility;
        }

        public void Add(GameObject actor, bool targetOnly, int start, int end)
        {
            var renderers = targetOnly ? actor.GetComponents<Renderer>() : actor.GetComponentsInChildren<Renderer>(true);
            foreach (var renderer in renderers)
            {
                if (!surfaces.TryGetValue(renderer, out var surface))
                    surfaces.Add(renderer, surface = new Surface(renderer));
                surface.Windows.Add((actor, start, end));
            }
        }

        public void Sample(int tick)
        {
            foreach (var pair in surfaces)
                pair.Value.Sample(tick);
        }

        public void Restore()
        {
            foreach (var pair in surfaces)
                pair.Value.Hide(false);
        }
    }
}
