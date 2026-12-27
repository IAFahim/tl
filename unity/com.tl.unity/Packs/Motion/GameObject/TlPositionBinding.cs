using UnityEngine;

namespace TlPacks.Motion
{
    interface IPositioned
    {
        Vector3? Start { get; }
    }

    public abstract class TlPositionBinding<T> : TlMotionBinding<T>, IPositioned where T : unmanaged
    {
        Vector3? start;
        protected int LastTick { get; set; } = -1;

        Vector3? IPositioned.Start => start;

        protected void KeepStart()
        {
            if (start.HasValue)
                return;
            start = transform.localPosition;
            foreach (var other in GetComponents<IPositioned>())
                if (!ReferenceEquals(other, this) && other.Start.HasValue)
                    start = other.Start;
        }

        public override void ResetState()
        {
            if (start.HasValue)
                transform.localPosition = start.Value;
            LoopInPlay();
        }

        protected override void LoopInPlay()
        {
            start = null;
            LastTick = -1;
        }

        protected override void ReleaseInPlay() => LastTick = -1;

        internal override void EndState() => start = null;
    }
}
