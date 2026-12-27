using Tl;

namespace DirectorExample
{
    [TlPresentation]
    public struct Pose
    {
        public int Id;
    }

    [System.Serializable]
    public sealed class PoseData : Tl.Unity.TlClipData
    {
        public int Id;
        public override string MenuName => "Test/Pose";
        public override System.Type ClipType => typeof(Pose);
        public override int ClipSize => sizeof(int);
        public override Tl.Unity.TlClipData CreateDefault() => new PoseData();
        public override void WriteClip(byte[] destination, int offset) => System.BitConverter.GetBytes(Id).CopyTo(destination, offset);
        public override void Bake(ref TlBaker baker) { }
    }

    public sealed class PoseReceiver : Tl.Unity.TlBinding<Pose>, Tl.Unity.ITlPresentationSampler
    {
        [System.NonSerialized] public Tl.Unity.TlDirector SeekOnSample;
        public int Applies;
        public int Samples;
        [System.NonSerialized] public PresentationSample First;
        [System.NonSerialized] public PresentationSample Second;
        public uint AppliedRate { get; private set; }
        public double AppliedSeconds { get; private set; }
        public int FirstId;
        public int SecondId;

        protected override void Apply(in Pose value, int tick, int within, int length)
        {
            Applies++;
            AppliedRate = TickRate;
            AppliedSeconds = within / (double)TickRate;
        }

        public void SamplePresentation(in PresentationSample sample, System.ReadOnlySpan<byte> payload)
        {
            Samples++;
            SeekOnSample?.Seek(0);
            var id = System.Runtime.InteropServices.MemoryMarshal.Read<Pose>(payload).Id;
            if (sample.Clip == 0)
            {
                First = sample;
                FirstId = id;
            }
            else
            {
                Second = sample;
                SecondId = id;
            }
        }

        public override void ResetState()
        {
            Samples = Applies = FirstId = SecondId = 0;
            First = Second = default;
            AppliedRate = 0;
            AppliedSeconds = 0;
        }
    }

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

        public int Delivered { get; private set; }

        protected override void Apply(in Bell value, int tick, int within, int length)
        {
            Rings += value.Rings;
            Delivered += value.Rings;
        }

        public override void ResetState() => Rings = 0;
    }
}
