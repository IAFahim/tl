using System;
using Tl;

namespace KindExtra
{

public struct Gauge { public int Value; public int Other; public int Third; public float Rise; }
public struct Vault { public long Value; }
public struct Pace { public float Value; }
public struct Rank { public int Value; public short Priority; }
public struct Note { public int Amount; public int Tick; }
public struct Hum { public int Amount; public int Tick; }
public struct FootMarker { public int Amount; }

public struct DoseClip { public int Amount; public float Tenth; }

public struct TallyTrack : IBlend<DoseClip> { public float Scale; public void Blend(in DoseClip first, in DoseClip second, float factor, out DoseClip result) => result = first; }
public struct PeakTrack : IBlend<DoseClip> { public float Scale; public void Blend(in DoseClip first, in DoseClip second, float factor, out DoseClip result) => result = first; }
public struct TroughTrack : IBlend<DoseClip> { public float Scale; public void Blend(in DoseClip first, in DoseClip second, float factor, out DoseClip result) => result = first; }
public struct BitsTrack : IBlend<DoseClip> { public float Scale; public void Blend(in DoseClip first, in DoseClip second, float factor, out DoseClip result) => result = first; }
public struct RankTrack : IBlend<DoseClip> { public float Scale; public void Blend(in DoseClip first, in DoseClip second, float factor, out DoseClip result) => result = first; }
public struct WideTrack : IBlend<DoseClip> { public float Scale; public void Blend(in DoseClip first, in DoseClip second, float factor, out DoseClip result) => result = first; }
public struct SignedTrack : IBlend<DoseClip> { public float Scale; public void Blend(in DoseClip first, in DoseClip second, float factor, out DoseClip result) => result = first; }
public struct TenthTrack : IBlend<DoseClip> { public float Scale; public void Blend(in DoseClip first, in DoseClip second, float factor, out DoseClip result) => result = first; }
public struct VaultTrack : IBlend<DoseClip> { public float Scale; public void Blend(in DoseClip first, in DoseClip second, float factor, out DoseClip result) => result = first; }
public struct EchoTrack : IBlend<DoseClip> { public float Scale; public void Blend(in DoseClip first, in DoseClip second, float factor, out DoseClip result) => result = first; }
public struct BothTrack : IBlend<DoseClip> { public float Scale; public void Blend(in DoseClip first, in DoseClip second, float factor, out DoseClip result) => result = first; }
public struct MixTrack : IBlend<DoseClip> { public float Scale; public void Blend(in DoseClip first, in DoseClip second, float factor, out DoseClip result) => result = first; }
public struct CaptionTrack : IBlend<DoseClip> { public float Scale; public void Blend(in DoseClip first, in DoseClip second, float factor, out DoseClip result) => result = first; }
public struct ReaderTrack : IBlend<DoseClip> { public float Scale; public void Blend(in DoseClip first, in DoseClip second, float factor, out DoseClip result) => result = first; }
public struct EmberTrack : IBlend<DoseClip> { public float Scale; public void Blend(in DoseClip first, in DoseClip second, float factor, out DoseClip result) => result = first; }
public struct PacedTrack : IBlend<DoseClip> { public float Scale; public void Blend(in DoseClip first, in DoseClip second, float factor, out DoseClip result) => result = first; }
public struct NoteTrack : IBlend<DoseClip> { public float Scale; public void Blend(in DoseClip first, in DoseClip second, float factor, out DoseClip result) => result = first; }
public struct HumTrack : IBlend<DoseClip> { public float Scale; public void Blend(in DoseClip first, in DoseClip second, float factor, out DoseClip result) => result = first; }

[TimelineKind(Combine = KindCombine.Sum)]
public struct Tally
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Gauge gauge) => gauge.Value += total;
}

[TimelineKind(Combine = KindCombine.Max)]
public struct Peak
{
    public static void Combine(ref int total, in int next) => total = Math.Max(total, next);
    public static void Apply(in int total, ref Gauge gauge) => gauge.Value += total;
}

[TimelineKind(Combine = KindCombine.Min)]
public struct Trough
{
    public static void Combine(ref int total, in int next) => total = Math.Min(total, next);
    public static void Apply(in int total, ref Gauge gauge) => gauge.Value += total;
}

[TimelineKind(Combine = KindCombine.Or)]
public struct Bits
{
    public static void Combine(ref int total, in int next) => total |= next;
    public static void Apply(in int total, ref Gauge gauge) => gauge.Value += total;
}

[TimelineKind(Combine = KindCombine.Pick, Priority = nameof(Rank.Priority))]
public struct Choice
{
    public static void Combine(ref Rank total, in Rank next) { if (next.Priority >= total.Priority) total = next; }
    public static void Apply(in Rank total, ref Gauge gauge) => gauge.Value += total.Value;
}

[TimelineKind(Combine = KindCombine.Sum)]
public struct Wide
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Gauge gauge) => gauge.Value += total;
}

[TimelineKind(Accepts = KindEntries.Pulses, Combine = KindCombine.Sum)]
public struct Signed
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Gauge gauge) => gauge.Value += total;
}

[TimelineKind(Combine = KindCombine.Sum)]
public struct Tenth
{
    public static void Combine(ref float total, in float next) => total += next;
    public static void Apply(in float total, ref Gauge gauge) => gauge.Rise += total;
}

[TimelineKind(Combine = KindCombine.Sum)]
public struct Hoard
{
    public static void Combine(ref long total, in long next) => total += next;
    public static void Apply(in long total, ref Vault vault) => vault.Value += total;
}

[TimelineKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
public struct Echo
{
    public static void Apply(in int mark, ref Gauge gauge) => gauge.Value = gauge.Value * 3 + mark;
}

[TimelineKind(Accepts = KindEntries.Both, Combine = KindCombine.Sum)]
public struct Both
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Gauge gauge) => gauge.Value += total;
}

[TimelineKind(Combine = KindCombine.Sum)]
public struct MixSum
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Gauge gauge) => gauge.Value += total;
}

[TimelineKind]
public struct MixOrder
{
    public static void Combine(ref int total, in int next) => total = total * 3 + next;
    public static void Apply(in int total, ref Gauge gauge) => gauge.Other = gauge.Other * 5 + total;
}

[TimelineKind(Combine = KindCombine.Max)]
public struct MixPeak
{
    public static void Combine(ref int total, in int next) => total = Math.Max(total, next);
    public static void Apply(in int total, ref Gauge gauge) => gauge.Third += total;
}

[TimelineKind]
public struct Caption
{
    public static void Combine(ref int total, in int next) => total = next;
    public static void Apply(in int line, ref Gauge gauge) { gauge.Value = line; gauge.Other += line; }
    public static void Idle(ref Gauge gauge) { gauge.Value = -1; gauge.Third++; }
}

[TimelineKind(Combine = KindCombine.Sum)]
public struct Reader
{
    public static void Combine(ref float total, in float next) => total += next;
    public static void Apply(in float total, ref Gauge gauge) => gauge.Rise += total;
}

[TimelineKind(Group = "Elements")]
public struct Ember
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Gauge gauge) => gauge.Value += total;
}

[TimelineKind(Combine = KindCombine.Sum)]
public struct Paced
{
    public static void Combine(ref float total, in float next) => total += next;
    public static void Apply(in float total, in Pace pace, ref Gauge gauge) => gauge.Rise += total * pace.Value;
}

[TimelineKind(Accepts = KindEntries.Pulses, Combine = KindCombine.Sum)]
public struct Footfall
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Gauge gauge) => gauge.Value += total;
}

[TimelineSystemMember(typeof(TallySystem))]
public struct TallyFeed : ITrack<TallyTrack, DoseClip>
{
    [Feeds(typeof(Tally))]
    public static int Evaluate(in Frame<TallyTrack, DoseClip> f) => f.Direction * f.Clip.Amount;
}

[TimelineSystemMember(typeof(PeakSystem))]
public struct PeakFeed : ITrack<PeakTrack, DoseClip>
{
    [Feeds(typeof(Peak))]
    public static int Evaluate(in Frame<PeakTrack, DoseClip> f) => f.Clip.Amount;
}

[TimelineSystemMember(typeof(TroughSystem))]
public struct TroughFeed : ITrack<TroughTrack, DoseClip>
{
    [Feeds(typeof(Trough))]
    public static int Evaluate(in Frame<TroughTrack, DoseClip> f) => f.Clip.Amount;
}

[TimelineSystemMember(typeof(BitsSystem))]
public struct BitsFeed : ITrack<BitsTrack, DoseClip>
{
    [Feeds(typeof(Bits))]
    public static int Evaluate(in Frame<BitsTrack, DoseClip> f) => 1 << f.Clip.Amount;
}

[TimelineSystemMember(typeof(RankSystem))]
public struct RankFeed : ITrack<RankTrack, DoseClip>
{
    [Feeds(typeof(Choice))]
    public static Rank Evaluate(in Frame<RankTrack, DoseClip> f) => new Rank { Value = f.Clip.Amount, Priority = (short)(f.Clip.Amount % 4) };
}

[TimelineSystemMember(typeof(WideSystem))]
public struct WideFeed : ITrack<WideTrack, DoseClip>
{
    [Feeds(typeof(Wide))]
    public static int Evaluate(in Frame<WideTrack, DoseClip> f) => f.Direction * f.Clip.Amount * 9001;
}

[TimelineSystemMember(typeof(SignedSystem))]
public struct SignedFeed : ITrack<SignedTrack, DoseClip>
{
    [Pulse(typeof(Signed), On = ClipEvent.Start)]
    public static int Start(in Frame<SignedTrack, DoseClip> f) => f.Direction * (f.Clip.Amount - 3);

    [Pulse(typeof(Signed), On = ClipEvent.End)]
    public static int End(in Frame<SignedTrack, DoseClip> f) => f.Direction * (3 - f.Clip.Amount);
}

[TimelineSystemMember(typeof(TenthSystem))]
public struct TenthFeed : ITrack<TenthTrack, DoseClip>
{
    [Feeds(typeof(Tenth))]
    public static float Evaluate(in Frame<TenthTrack, DoseClip> f) => f.Direction * f.Clip.Tenth;
}

[TimelineSystemMember(typeof(VaultSystem))]
public struct VaultFeed : ITrack<VaultTrack, DoseClip>
{
    [Feeds(typeof(Hoard))]
    public static long Evaluate(in Frame<VaultTrack, DoseClip> f) => f.Direction * f.Clip.Amount * 3_000_000_019L;
}

[TimelineSystemMember(typeof(EchoSystem))]
public struct EchoFeed : ITrack<EchoTrack, DoseClip>
{
    [Pulse(typeof(Echo), On = ClipEvent.Start)]
    public static int Start(in Frame<EchoTrack, DoseClip> f) => f.Clip.Amount;
}

[TimelineSystemMember(typeof(BothSystem))]
public struct BothFeed : ITrack<BothTrack, DoseClip>
{
    [Feeds(typeof(Both))]
    public static int Evaluate(in Frame<BothTrack, DoseClip> f) => f.Direction * f.Clip.Amount;

    [Pulse(typeof(Both), On = ClipEvent.Start)]
    public static int Start(in Frame<BothTrack, DoseClip> f) => f.Direction * f.Clip.Amount * 10;
}

[TimelineSystemMember(typeof(MixSystem))]
public struct MixFeed : ITrack<MixTrack, DoseClip>
{
    [Feeds(typeof(MixSum))]
    public static int Sum(in Frame<MixTrack, DoseClip> f) => f.Direction * f.Clip.Amount;

    [Feeds(typeof(MixOrder))]
    public static int Order(in Frame<MixTrack, DoseClip> f) => f.Clip.Amount;

    [Feeds(typeof(MixPeak))]
    public static int Peak(in Frame<MixTrack, DoseClip> f) => f.Clip.Amount;
}

[TimelineSystemMember(typeof(CaptionSystem))]
public struct CaptionFeed : ITrack<CaptionTrack, DoseClip>
{
    [Feeds(typeof(Caption))]
    public static int Evaluate(in Frame<CaptionTrack, DoseClip> f) => f.Clip.Amount;
}

[TimelineSystemMember(typeof(ReaderSystem))]
public struct ReaderFeed : ITrack<ReaderTrack, DoseClip>
{
    [Feeds(typeof(Reader))]
    public static float Evaluate(in Frame<ReaderTrack, DoseClip> f, in KindPure.WalkStat stat) => f.Direction * f.Clip.Amount * stat.Value;
}

[TimelineSystemMember(typeof(EmberSystem))]
public struct EmberFeed : ITrack<EmberTrack, DoseClip>
{
    [Feeds(typeof(Ember))]
    public static int Evaluate(in Frame<EmberTrack, DoseClip> f) => f.Direction * f.Clip.Amount;
}

[TimelineSystemMember(typeof(PacedSystem))]
public struct PacedFeed : ITrack<PacedTrack, DoseClip>
{
    [Feeds(typeof(Paced))]
    public static float Evaluate(in Frame<PacedTrack, DoseClip> f) => f.Direction * f.Clip.Amount;
}

[TimelineSystemMember(typeof(FootSystem))]
public struct FootFeed : IMarker<FootMarker>
{
    [Pulse(typeof(Footfall), On = ClipEvent.Marker)]
    public static int Step(in MarkerFrame<FootMarker> m) => m.Direction * m.Marker.Amount;
}

[TimelineSystemMember(typeof(NoteSystem))]
public struct NoteFeed : ITrack<NoteTrack, DoseClip>
{
    public static void OnClipStart(in Frame<NoteTrack, DoseClip> f, ref Events<Note> notes) => notes.Raise(new Note { Amount = f.Clip.Amount, Tick = f.Tick });
    public static void OnClipEnd(in Frame<NoteTrack, DoseClip> f, ref Events<Note> notes) => notes.Raise(new Note { Amount = -f.Clip.Amount, Tick = f.Tick });
}

[TimelineSystemMember(typeof(HumSystem))]
public struct HumFeed : ITrack<HumTrack, DoseClip>
{
    public static void ExecuteActive(in Frame<HumTrack, DoseClip> f, ref Events<Hum> hums) => hums.Raise(new Hum { Amount = f.Clip.Amount, Tick = f.Tick });
}

[TimelineSystem] public ref partial struct TallySystem { public Span<Gauge> Gauge; }
[TimelineSystem] public ref partial struct PeakSystem { public Span<Gauge> Gauge; }
[TimelineSystem] public ref partial struct TroughSystem { public Span<Gauge> Gauge; }
[TimelineSystem] public ref partial struct BitsSystem { public Span<Gauge> Gauge; }
[TimelineSystem] public ref partial struct RankSystem { public Span<Gauge> Gauge; }
[TimelineSystem] public ref partial struct WideSystem { public Span<Gauge> Gauge; }
[TimelineSystem] public ref partial struct SignedSystem { public Span<Gauge> Gauge; }
[TimelineSystem] public ref partial struct TenthSystem { public Span<Gauge> Gauge; }
[TimelineSystem] public ref partial struct VaultSystem { public Span<Vault> Vault; }
[TimelineSystem] public ref partial struct EchoSystem { public Span<Gauge> Gauge; }
[TimelineSystem] public ref partial struct BothSystem { public Span<Gauge> Gauge; }
[TimelineSystem] public ref partial struct MixSystem { public Span<Gauge> Gauge; }
[TimelineSystem] public ref partial struct CaptionSystem { public Span<Gauge> Gauge; }
[TimelineSystem] public ref partial struct ReaderSystem { public Span<Gauge> Gauge; public ReadOnlySpan<KindPure.WalkStat> WalkStat; }
[TimelineSystem] public ref partial struct EmberSystem { public Span<Gauge> Gauge; }
[TimelineSystem] public ref partial struct PacedSystem { public Span<Gauge> Gauge; public Pace Pace; }
[TimelineSystem] public ref partial struct FootSystem { public Span<Gauge> Gauge; }
[TimelineSystem] public ref partial struct NoteSystem { public Events<Note> Notes; }
[TimelineSystem] public ref partial struct HumSystem { public Events<Hum> Hums; }

}
