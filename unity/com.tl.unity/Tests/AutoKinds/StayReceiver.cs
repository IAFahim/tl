namespace Tl.Unity.Tracks.Tests
{
    public sealed class StayReceiver : TlBinding<AutoKinds.StayClip>
    {
        public float Brightness { get; private set; }
        protected override void Apply(in AutoKinds.StayClip value, int tick, int within, int length) => Brightness = value.Brightness;
        public override void ResetState() => Brightness = 0;
    }
}
