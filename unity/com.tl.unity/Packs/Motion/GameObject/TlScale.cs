using Tl.Pack.Motion;
using UnityEngine;

namespace TlPacks.Motion
{
    [ExecuteAlways, DisallowMultipleComponent, AddComponentMenu("Tl/Motion/Scale")]
    public sealed class TlScale : TlMotionBinding<ScaleClip>
    {
        Vector3? authored;

        protected override void Apply(in ScaleClip clip, int tick, int within, int length)
        {
            authored ??= transform.localScale;
            var own = authored.Value;
            var uniform = own.x == own.y && own.y == own.z ? own.x : 1f;
            transform.localScale = uniform * ToVector(ScaleTrack.Evaluate(FrameOf(in clip, tick, within, length)));
        }

        public override void ResetState()
        {
            if (authored.HasValue)
                transform.localScale = authored.Value;
            authored = null;
        }
    }
}
