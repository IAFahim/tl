using Tl;
using Tl.Pack.Stats;
using UnityEngine;

namespace TlPacks.Stats
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(TlStatsAuthoring))]
    [AddComponentMenu("Tl/Stats/Poison")]
    public sealed class TlPoison : TlStatsBinding<PoisonClip>
    {
        protected override int Change(in TlFrame<PoisonClip> frame)
            => PoisonTrack.Tick(in frame);
    }
}
