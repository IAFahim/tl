using Tl.Pack.Motion;
using UnityEngine;

namespace TlPacks.Motion
{
    [ExecuteAlways, DisallowMultipleComponent, AddComponentMenu("Tl/Motion/Step")]
    public sealed class TlStep : TlPositionBinding<StepClip>
    {
        Vector3 added;

        internal Vector3 AddedAt(int tick) => tick == LastTick ? added : Vector3.zero;

        protected override void Apply(in StepClip clip, int tick, int within, int length)
        {
            KeepStart();
            var step = ToVector(StepTrack.Evaluate(FrameOf(in clip, tick, within, length)));
            added = AddedAt(tick) + step;
            LastTick = tick;
            transform.localPosition += step;
        }
    }
}
