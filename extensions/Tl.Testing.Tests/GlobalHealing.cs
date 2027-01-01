using Tl;
using Tl.Testing.Tests;

[TlKind(Accepts = KindEntries.Pulses, GamePulses = 2, Order = 6)]
public struct GlobalHealing
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Health health) => health.Value += total;
}
