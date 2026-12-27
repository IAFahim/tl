using Tl.Pack.Motion;
using UnityEngine;

namespace TlPacks.Motion
{
    [ExecuteAlways, DisallowMultipleComponent, AddComponentMenu("Tl/Motion/Spin")]
    public sealed class TlSpin : TlMotionBinding<SpinClip>
    {
        Quaternion? rest;

        protected override void Apply(in SpinClip clip, int tick, int within, int length)
        {
            rest ??= transform.localRotation;
            transform.localRotation = Quaternion.AngleAxis(SpinTrack.Evaluate(FrameOf(in clip, tick, within, length)), Vector3.up) * rest.Value;
        }

        public override void ResetState()
        {
            if (rest.HasValue)
                transform.localRotation = rest.Value;
            rest = null;
        }
    }
}
