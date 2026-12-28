using Tl;
using Tl.Pack.Stats;
using UnityEngine;

namespace TlPacks.Stats
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(TlStatsAuthoring))]
    [AddComponentMenu("Tl/Stats/Hit")]
    public sealed class TlHit : TlStatsBinding<HitClip>
    {
        protected override int Change(in TlFrame<HitClip> frame)
            => frame.Has(FrameFlags.ClipStart) ? HitTrack.Hit(in frame) : 0;
    }
}
