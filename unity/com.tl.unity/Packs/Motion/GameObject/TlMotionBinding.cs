using Tl;
using Tl.Mathematics;
using Tl.Unity;
using UnityEngine;

namespace TlPacks.Motion
{
    public abstract class TlMotionBinding<T> : TlBinding<T> where T : unmanaged
    {
        protected static TlFrame<T> FrameOf(in T clip, int tick, int within, int length)
            => new TlFrame<T>(new Frame<TlNoSettings<T>, T>(default, in clip, (ushort)tick, (ushort)length, (ushort)within, 0, default));

        protected static Vector3 ToVector(float3 value) => new Vector3(value.x, value.y, value.z);

        protected virtual void LoopInPlay() { }

        protected virtual void ReleaseInPlay() { }

        internal sealed override void LoopState()
        {
            if (Application.isPlaying)
                LoopInPlay();
            else
                ResetState();
        }

        internal sealed override void ReleaseState()
        {
            if (Application.isPlaying)
                ReleaseInPlay();
            else
                ResetState();
        }

        internal sealed override void ReplayState() => ResetState();

        void OnDisable()
        {
            ReleaseState();
            EndState();
        }
    }
}
