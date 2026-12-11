using PeakPack;
using Tl;

namespace PeakGame
{
    [TlState]
    public partial struct Gain
    {
        public float Scale;
    }

    [TlClip("Dip")]
    public struct DipClip
    {
        public float Depth;
    }

    public struct DipTrack : ITlTrack<DipClip>
    {
        [Pulse(typeof(PeakKind), On = ClipEvent.Start)]
        public static float Start(in TlFrame<DipClip> frame, in Gain gain) => 777f + frame.Clip.Depth * gain.Scale;

    }
}
