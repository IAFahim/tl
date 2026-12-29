using Tl;
using Tl.Pack.Stats;
using UnityEngine;

namespace TlPacks.Stats
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(TlStatsAuthoring))]
    [AddComponentMenu("Tl/Stats/Heal")]
    public sealed class TlHeal : TlStatsBinding<HealClip>
    {
        protected override int Change(in TlFrame<HealClip> frame)
            => frame.Has(FrameFlags.ClipStart) ? HealTrack.Heal(in frame) : 0;
    }
}
