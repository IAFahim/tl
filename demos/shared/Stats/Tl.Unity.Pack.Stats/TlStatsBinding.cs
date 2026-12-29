using Tl;
using Tl.Unity;
using UnityEngine;

namespace TlPacks.Stats
{
    public abstract class TlStatsBinding<T> : TlBinding<T> where T : unmanaged
    {
        TlStatsAuthoring target;
        int applied;

        protected sealed override void Apply(in T clip, int tick, int within, int length)
        {
            var flags = within == 0 ? FrameFlags.ClipStart : FrameFlags.None;
            if (within + 1 == length)
                flags |= FrameFlags.ClipEnd;
            var frame = new TlFrame<T>(new Frame<TlNoSettings<T>, T>(default, in clip, (ushort)tick,
                (ushort)length, (ushort)within, 0, flags));
            var delta = Change(in frame);
            if (delta == 0)
                return;
            if (target == null)
            {
                target = GetComponent<TlStatsAuthoring>();
                applied = 0;
            }
            if (target == null)
                return;
            Add(target, delta);
            applied += delta;
        }

        protected abstract int Change(in TlFrame<T> frame);
        protected virtual void Add(TlStatsAuthoring stats, int delta) => stats.Damage(delta);

        public sealed override void ResetState()
        {
            if (target != null)
                Add(target, -applied);
            applied = 0;
            target = null;
        }

        protected void OnDisable() => ResetState();
    }
}
