using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Tl.Unity
{
    public sealed class TlClip : PlayableAsset, ITimelineClipAsset
    {
        [SerializeReference] public TlClipData Data;

        [SerializeField] PresentationClock clock;

        public bool SupportsPresentation => Data?.ClipType?.IsDefined(typeof(TlPresentationAttribute), false) == true;

        public PresentationClock Clock
        {
            get => clock == PresentationClock.Logical || clock > PresentationClock.UnityUnscaled || !SupportsPresentation
                ? PresentationClock.Logical : clock;
            set
            {
                if (value > PresentationClock.UnityUnscaled || value != PresentationClock.Logical && !SupportsPresentation)
                    throw new System.ArgumentException("Tl: choose Logical or bind a clip declared with [TlPresentation].", nameof(value));
                clock = value;
            }
        }

        public ClipCaps clipCaps => ClipCaps.Blending;

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner) => Playable.Create(graph);
    }
}
