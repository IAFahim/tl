using Tl;
using Tl.Unity;
using Unity.Mathematics;
using UnityEngine;

[ExecuteAlways, DisallowMultipleComponent]
[AddComponentMenu("Tl/Samples/Force")]
public sealed class TlForce : TlBinding<ForceClip>
{
    Vector3 origin;
    Vector3 beforeTick;
    int lastTick = -1;
    float3 total;

    protected override void Apply(in ForceClip clip, int tick, int within, int length)
    {
        if (lastTick != tick)
        {
            beforeTick = transform.localPosition;
            if (lastTick < 0)
                origin = beforeTick;
            lastTick = tick;
            total = default;
        }
        var frame = new TlFrame<ForceClip>(new Frame<TlNoSettings<ForceClip>, ForceClip>(
            default, in clip, (ushort)tick, (ushort)length, (ushort)within, 0, FrameFlags.None));
        var next = ForceTrack.Evaluate(in frame);
        ForceKind.Combine(ref total, in next);
        var force = default(Force);
        ForceKind.Apply(in total, ref force);
        transform.localPosition = beforeTick + (Vector3)(force.Value * (1f / TickRate));
    }

    public override void ResetState()
    {
        if (lastTick < 0)
            return;
        transform.localPosition = origin;
        lastTick = -1;
    }

    void OnDisable() => ResetState();
}
