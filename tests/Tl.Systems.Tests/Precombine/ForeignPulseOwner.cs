using Tl;

namespace PeakPack
{
    [TlState]
    public partial struct Peak
    {
        public float Top;
        public int Applied; public int Sibling;
    }

    [TlClip("Peak")]
    public struct PeakClip
    {
        public float Height;
    }

    [TlKind(Accepts = KindEntries.Both, Associative = true)]
    public struct PeakKind
    {
        public static void Combine(ref float total, in float next)
        {
            if (next > total) total = next;
        }

        public static void Apply(in float total, ref Peak peak)
        {
            peak.Top = total;
            peak.Applied++;
        }
    }

    [TlKind(Associative = true)] public struct QuiltKind {
        public static void Combine(ref float total, in float next) => total += next;
        public static void Apply(in float total, ref Peak peak) => peak.Sibling++;
    }
    public struct PeakTrack : ITlTrack<PeakClip>
    {
        [Feeds(typeof(QuiltKind))] public static float Quilt(in TlFrame<PeakClip> frame) => frame.Clip.Height;
        [Feeds(typeof(PeakKind))]
        public static float Evaluate(in TlFrame<PeakClip> frame) => (-1f - frame.Clip.Height - frame.WithinClip) * (frame.IsBackward ? 2f : 1f);
    }
}
