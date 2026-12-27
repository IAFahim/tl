using Tl.Pack.Motion;
using UnityEngine;

namespace TlPacks.Motion
{
    [ExecuteAlways, DisallowMultipleComponent, AddComponentMenu("Tl/Motion/Move")]
    public sealed class TlMove : TlPositionBinding<MoveClip>
    {
        int lastPriority;

        protected override void Apply(in MoveClip clip, int tick, int within, int length)
        {
            var next = MoveTrack.Evaluate(FrameOf(in clip, tick, within, length));
            if (tick == LastTick && next.Priority < lastPriority)
                return;
            KeepStart();
            LastTick = tick;
            lastPriority = next.Priority;
            var place = ToVector(next.Value);
            if (TryGetComponent<TlStep>(out var step))
                place += step.AddedAt(tick);
            transform.localPosition = place;
        }
    }
}
