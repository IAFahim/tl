namespace Tl;

[AttributeUsage(AttributeTargets.Struct)]
public sealed class TlClipAttribute(string menu) : Attribute
{
    public string Menu { get; } = menu;
}

[AttributeUsage(AttributeTargets.Struct)]
public sealed class TlKindAttribute : Attribute
{
    public KindEntries Accepts { get; set; }
    public KindMode Mode { get; set; }
    public int Order { get; set; }
    public string? Group { get; set; }
    public bool FoldsPulses { get; set; }
    public int Inline { get; set; }
    public int GamePulses { get; set; }
    public bool Associative { get; set; }
    public KindCombine Combine { get; set; }
    public string? Priority { get; set; }
    public bool Sets { get; set; }
}

[AttributeUsage(AttributeTargets.Struct)]
public sealed class TlStateAttribute : Attribute
{
}

public interface ITlTrack<TClip> : ITrack<TlNoSettings<TClip>, TClip>
    where TClip : unmanaged
{
}

public struct TlNoSettings<TClip> : IBlend<TClip>
    where TClip : unmanaged
{
    public void Blend(in TClip first, in TClip second, float factor, out TClip result)
    {
        result = first;
    }
}

public readonly struct TlFrame<TClip>(in Frame<TlNoSettings<TClip>, TClip> frame)
    where TClip : unmanaged
{
    public readonly TClip Clip = frame.Clip;
    public readonly ushort Tick = frame.TimelineTick, ClipLength = frame.ClipLength, WithinClip = frame.WithinClip, TrackIndex = frame.TrackIndex;
    public readonly FrameFlags Flags = frame.Flags;
    public float Progress => ClipLength == 0 ? 0f : WithinClip / (float)ClipLength;
    public int Direction => Has(FrameFlags.Reverse) ? -1 : 1;
    public bool IsBackward => Has(FrameFlags.Reverse);
    public bool Has(FrameFlags flags) => (Flags & flags) == flags;
}

public unsafe struct TlCurve
{
    public const int Samples = 16;

    fixed float _values[Samples];

    public float this[int index]
    {
        get => _values[index];
        set => _values[index] = value;
    }

    public float Evaluate(float progress)
    {
        var x = (progress < 0f ? 0f : progress > 1f ? 1f : progress) * (Samples - 1);
        var i = (int)x;
        var j = i < Samples - 1 ? i + 1 : i;
        var a = _values[i];
        var b = _values[j];
        var delta = b - a;
        var t = x - i;
        if (float.IsInfinity(delta) && !float.IsInfinity(a) && !float.IsInfinity(b))
            return (float)((double)a + ((double)b - a) * t);
        return a + delta * t;
    }

    public static TlCurve Constant(float value)
    {
        var curve = default(TlCurve);
        for (var i = 0; i < Samples; i++)
            curve._values[i] = value;
        return curve;
    }
}

[Serializable]
public struct TlAssetId(uint x, uint y, uint z, uint w) : IEquatable<TlAssetId>
{
    public uint X = x;
    public uint Y = y;
    public uint Z = z;
    public uint W = w;


    public bool IsValid => (X | Y | Z | W) != 0;

    public bool Equals(TlAssetId other) => X == other.X && Y == other.Y && Z == other.Z && W == other.W;

    public override bool Equals(object? obj) => obj is TlAssetId other && Equals(other);

    public override int GetHashCode() => (int)(X ^ (Y * 16777619u) ^ (Z * 2166136261u) ^ (W * 486187739u));

    public static bool operator ==(TlAssetId a, TlAssetId b) => a.Equals(b);

    public static bool operator !=(TlAssetId a, TlAssetId b) => !a.Equals(b);

    public override string ToString() => X.ToString("x8") + Y.ToString("x8") + Z.ToString("x8") + W.ToString("x8");
}

[Serializable]
public struct TlTimeline : IEquatable<TlTimeline>
{
    public TlAssetId Asset;

    public bool IsValid => Asset.IsValid;

    public bool Equals(TlTimeline other) => Asset.Equals(other.Asset);

    public override bool Equals(object? obj) => obj is TlTimeline other && Equals(other);

    public override int GetHashCode() => Asset.GetHashCode();
}

[AttributeUsage(AttributeTargets.Struct)]
public sealed class TlPresentationAttribute : Attribute
{
}

public enum PresentationClock : byte
{
    Logical,
    Interpolated,
    UnityScaled,
    UnityUnscaled
}

public readonly struct PresentationSample(PresentationClock clock, double localTicks, uint rate, int start, int length, int track, int clip, float weight)
{
    public readonly PresentationClock Clock = clock;
    public readonly double LocalTicks = localTicks;
    public readonly uint Rate = rate;
    public readonly int Start = start;
    public readonly int Length = length;
    public readonly int Track = track;
    public readonly int Clip = clip;
    public readonly float Weight = weight;
    public double Seconds => LocalTicks / Rate;
}

public struct PresentationTime
{
    internal static int ClockLabel(int track, PresentationClock clock) => -4 - (track << 2) - (int)clock;

    public static PresentationClock ClockAt(ReadOnlySpan<byte> tlb, int track, uint start) => ClockAt(tlb, track, start, 0);

    public static PresentationClock ClockAt(ReadOnlySpan<byte> tlb, int track, uint start, ulong pairKey)
    {
        if (tlb.Length < 64 || (uint)track > 255 || Word(tlb, 0) != 0x31424C54 || Word(tlb, 48) != tlb.Length)
            return PresentationClock.Logical;
        var offset = Word(tlb, 44);
        if (offset < 64 || offset > tlb.Length - 64) return PresentationClock.Logical;
        var tail = tlb.Slice(offset);
        if (Word(tail, 0) != 0x4D42544C) return PresentationClock.Logical;
        var count = Word(tail, 40);
        var table = Word(tail, 44);
        if (table < 64 || table > tail.Length || count < 1 || count > (tail.Length - table) / 12)
            return PresentationClock.Logical;
        var low = 0;
        var high = count;
        while (low < high)
        {
            var mid = low + (high - low) / 2;
            var row = table + mid * 12;
            var key = unchecked((uint)(-4 - Word(tail, row)));
            if (key >= 0x80000000u)
            {
                low = mid + 1;
                continue;
            }
            var lane = (int)(key >> 2) & 255;
            var tick = unchecked((uint)Word(tail, row + 4));
            if (lane == track && tick == start)
            {
                var pair = (int)(key >> 10) - 1;
                if (pair < 0) return (PresentationClock)(key & 3);
                var at = Word(tlb, 28);
                if (at < 64 || at > offset || pair >= Word(tlb, 24) || pair >= (offset - at) / 48)
                    return PresentationClock.Logical;
                at += pair * 48;
                var stored = unchecked((uint)Word(tlb, at) | (ulong)(uint)Word(tlb, at + 4) << 32);
                if (stored == pairKey) return (PresentationClock)(key & 3);
                if (stored < pairKey) low = mid + 1;
                else high = mid;
                continue;
            }
            if (lane < track || lane == track && tick < start)
                low = mid + 1;
            else
                high = mid;
        }
        return PresentationClock.Logical;
    }

    static int Word(ReadOnlySpan<byte> bytes, int at) =>
        bytes[at] | bytes[at + 1] << 8 | bytes[at + 2] << 16 | bytes[at + 3] << 24;

    double position;
    bool initialized;

    public double Sample(PresentationClock clock, double localTicks, uint rate, double scaledDelta, double unscaledDelta, bool rebase)
    {
        if (clock == PresentationClock.Logical)
            return Math.Floor(localTicks);
        if (!initialized || rebase || clock == PresentationClock.Interpolated)
            position = localTicks;
        else if (clock == PresentationClock.UnityScaled)
            position += scaledDelta * rate;
        else if (clock == PresentationClock.UnityUnscaled)
            position += unscaledDelta * rate;

        initialized = true;
        return position;
    }
}
