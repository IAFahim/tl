using Tl;
using Unity.Entities;

[TlClip("Arena/Squash")]
public struct SquashClip
{
    public float Amount;
    public TlCurve Shape;
}

public struct Squash : IComponentData
{
    public float Value;
}

[TlKind]
public struct ArenaSquash
{
    public static void Combine(ref float total, in float next) => total += next;
    public static void Apply(in float total, ref Squash squash) => squash.Value += total;
}

public struct SquashTrack : ITlTrack<SquashClip>
{
    [Feeds(typeof(ArenaSquash))]
    public static float Evaluate(in TlFrame<SquashClip> frame) => frame.Clip.Amount * frame.Clip.Shape.Evaluate(frame.Progress);
}
