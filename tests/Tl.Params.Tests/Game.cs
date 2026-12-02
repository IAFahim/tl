using Tl;

namespace ParamGame
{
    [TlClip("Params/Jump")]
    public struct JumpClip : IBlend<JumpClip>
    {
        public float Height;
        public void Blend(in JumpClip first, in JumpClip second, float factor, out JumpClip result) => result = new JumpClip { Height = first.Height + (second.Height - first.Height) * factor };
    }

    public struct JumpTrack : ITlTrack<JumpClip>
    {
        [Feeds(typeof(Lift))]
        public static float HeightAlongTheArc(in TlFrame<JumpClip> frame) => 4f * frame.Clip.Height * frame.Progress * (1f - frame.Progress);
    }

    [TlKind(Associative = true, Combine = KindCombine.Sum)]
    public struct Lift
    {
        public static void Combine(ref float total, in float next) => total += next;
        public static void Apply(in float liftThisTick, ref Body body) => body.Y = liftThisTick;
    }

    [TlClip("Params/Sway")]
    public struct SwayClip
    {
        public float Width;
    }

    public struct SwayTrack : ITlTrack<SwayClip>
    {
        [Feeds(typeof(Sway))]
        public static float SideStep(in TlFrame<SwayClip> frame) => frame.Clip.Width * frame.Progress;
    }

    [TlKind(Associative = true, Combine = KindCombine.Sum)]
    public struct Sway
    {
        public static void Combine(ref float total, in float next) => total += next;
        public static void Apply(in float swayThisTick, ref Body body) => body.Z = swayThisTick;
    }

    [TlClip("Params/Teleport")]
    public struct TeleportClip
    {
        public float Distance;
        public bool ComeBack;
    }

    public struct TeleportTrack : ITlTrack<TeleportClip>
    {
        [Pulse(typeof(Hop), On = ClipEvent.Start)]
        public static float JumpAtClipStart(in TlFrame<TeleportClip> frame) => frame.Direction * frame.Clip.Distance;

        [Pulse(typeof(Hop), On = ClipEvent.End)]
        public static float ReturnAtClipEnd(in TlFrame<TeleportClip> frame) => frame.Clip.ComeBack ? -frame.Direction * frame.Clip.Distance : 0f;
    }

    [TlKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
    public struct Hop
    {
        public static void Apply(in float jumpDistance, ref Body body) { body.X += jumpDistance; body.Hops = body.Hops * 31 + System.BitConverter.SingleToInt32Bits(jumpDistance); }
    }

    public enum Tone { Low, Mid, High }

    [TlClip("Params/Chime")]
    public struct ChimeClip
    {
        public int Count;
        public Tone Tone;
    }

    public struct ChimeTrack : ITlTrack<ChimeClip>
    {
        [Pulse(typeof(Ring), On = ClipEvent.Start)]
        public static int RingAtStart(in TlFrame<ChimeClip> frame) => frame.Clip.Count * 10 + (int)frame.Clip.Tone;

        [Pulse(typeof(Hop), On = ClipEvent.Start)]
        public static float NudgeAtStart(in TlFrame<ChimeClip> frame) => 0.25f * frame.Direction;
    }

    [TlKind(Accepts = KindEntries.Pulses, Combine = KindCombine.Sum)]
    public struct Ring
    {
        public static void Combine(ref int total, in int next) => total += next;
        public static void Apply(in int rings, ref Body body) => body.Rings = body.Rings * 7 + rings;
    }

    [TlClip("Params/Bell")]
    public struct BellClip
    {
        public int Strength;
    }

    public struct BellTrack : ITlTrack<BellClip>
    {
        [Pulse(typeof(Toll), On = ClipEvent.Start)]
        public static int TollAtStart(in TlFrame<BellClip> frame) => frame.Clip.Strength;
    }

    [TlKind(Accepts = KindEntries.Pulses, Combine = KindCombine.Sum)]
    public struct Toll
    {
        public static void Combine(ref int total, in int next) => total += next;
        public static void Apply(in int tolls, ref Body body) => body.Tolls = body.Tolls * 5 + tolls;
    }

    [TlState]
    public partial struct Body
    {
        public float X;
        public float Y;
        public float Z;
        public int Hops;
        public int Rings;
        public int Tolls;
    }
}
