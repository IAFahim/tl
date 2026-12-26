using Tl;

namespace DirectorExample
{
    public struct Bell
    {
        public int Rings;
    }

    public struct BellMarker : IMarker<Bell>
    {
    }

    public sealed class TlBellCounter : Tl.Unity.TlBinding<Bell>
    {
        public int Rings { get; private set; }

        protected override void Apply(in Bell value, int tick, int within, int length) => Rings += value.Rings;
        public override void ResetState() => Rings = 0;
    }
}
