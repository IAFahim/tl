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
        [System.NonSerialized] public Tl.Unity.ITlTickEnd Clock;
        [System.NonSerialized] public System.Action Resetting;
        public override Tl.Unity.ITlTickEnd TickEnd => Clock;
        [System.NonSerialized] public Tl.Unity.TlDirector SeekOnSample;
        [System.NonSerialized] public System.Action ObservePresentation;
        [System.NonSerialized] public System.Action<int, uint> ObserveApply;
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
            ObserveApply?.Invoke(tick, TickRate);
        }

        public void SamplePresentation(in PresentationSample sample, System.ReadOnlySpan<byte> payload)
        {
            Samples++;
            ObservePresentation?.Invoke();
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
            Resetting?.Invoke();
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
        [System.NonSerialized] public System.Action Resetting;
        [System.NonSerialized] public Tl.Unity.ITlTickEnd Clock;
        [System.NonSerialized] public System.Action<int, int, uint> ObserveApply;
        public override Tl.Unity.ITlTickEnd TickEnd => Clock;
        public int Rings { get; private set; }

        public int Delivered { get; private set; }

        public int ReturnedTo { get; private set; } = -1;

        public int ReplayedTo { get; private set; } = -1;

        internal override void ReturnTo(int tick)
        {
            ReturnedTo = tick;
            base.ReturnTo(tick);
        }

        internal override void ReplayTo(int tick)
        {
            ReplayedTo = tick;
            base.ReplayTo(tick);
        }

        protected override void Apply(in Bell value, int tick, int within, int length)
        {
            Rings += value.Rings;
            Delivered += value.Rings;
            ObserveApply?.Invoke(tick, value.Rings, TickRate);
        }

        public override void ResetState()
        {
            Rings = 0;
            Resetting?.Invoke();
        }
    }

    public sealed class TickTrace : Tl.Unity.ITlTickEnd
    {
        public Tl.Unity.TlDirector Owner;
        public int Starts, Ends, Resets, Releases, Next, Errors;
        public uint Rate;
        public bool AllowSameOwner;
        public System.Action<int> Observe;
        public System.Action ObserveRelease;

        public bool TryBeginTicks(Tl.Unity.TlDirector director, uint rate)
        {
            if (Owner != null && (!AllowSameOwner || Owner != director)) return false;
            Owner = director;
            Starts++;
            Next = 0;
            Rate = rate;
            return true;
        }

        public void EndTick(Tl.Unity.TlDirector director, int tick, uint rate)
        {
            if (Owner != director || tick != Next || rate != Rate || director.Tick != tick) Errors++;
            Ends++;
            Next++;
            Observe?.Invoke(tick);
        }

        public void ResetTicks(Tl.Unity.TlDirector director)
        {
            if (director != Owner) Errors++;
            Next = 0;
            Resets++;
        }

        public void ReleaseTicks(Tl.Unity.TlDirector director)
        {
            if (director != Owner) Errors++;
            Releases++;
            Owner = null;
            ObserveRelease?.Invoke();
        }
    }
}
