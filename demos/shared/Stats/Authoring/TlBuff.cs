using Tl;
using Tl.Pack.Stats;
using UnityEngine;

namespace TlPacks.Stats
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(TlStatsAuthoring))]
    [AddComponentMenu("Tl/Stats/Buff")]
    public sealed class TlBuff : TlStatsBinding<BuffClip>
    {
        protected override int Change(in TlFrame<BuffClip> frame)
        {
            var gain = frame.Has(FrameFlags.ClipStart) ? BuffTrack.Gain(in frame) : 0;
            var loss = frame.Has(FrameFlags.ClipEnd) ? BuffTrack.Lose(in frame) : 0;
            return gain + loss;
        }

        protected override void Add(TlStatsAuthoring stats, int delta) => stats.Buff(delta);
    }
}
