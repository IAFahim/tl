namespace Tl.Unity.Tracks.Tests
{
    public sealed class FadeReceiver : TlBinding<AutoKinds.FadeClip>
    {
        public float Brightness { get; private set; }
        public int Starts { get; private set; }
        public int Ends { get; private set; }

        public int Within { get; private set; }
        public int Length { get; private set; }

        protected override void Apply(in AutoKinds.FadeClip value, int tick, int within, int length)
        {
            Within = within;
            Length = length;
            if (within == 0) Starts++;
            if (within == length - 1) Ends++;
            Brightness = value.Brightness;
        }

        public override void ResetState()
        {
            Brightness = 0;
            Starts = 0;
            Ends = 0;
        }
    }
}
