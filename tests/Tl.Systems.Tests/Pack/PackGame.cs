using System;
using Tl;

namespace PackGame
{

public struct Stat { public int Value; }

public struct Sums
{
    public int Small;
    public int Drain;
    public int Wide;
    public int Varied;
    public int Tiny;
    public int Half;
    public int PairA;
    public int PairB;
    public int PairC;
}

public struct CoinClip { public int Small; public int Drain; }

[TimelineSystemMember(typeof(SumSystem))]
public struct CoinTrack : ITlTrack<CoinClip>
{
    [Feeds(typeof(Small))]
    public static int Earn(in TlFrame<CoinClip> f) => f.Clip.Small;

    [Feeds(typeof(Drain))]
    public static int Spend(in TlFrame<CoinClip> f) => f.Direction * f.Clip.Drain;
}

public struct CargoClip : IBlend<CargoClip>
{
    public int Wide;
    public int Varied;
    public void Blend(in CargoClip first, in CargoClip second, float factor, out CargoClip result)
        => result = new CargoClip { Wide = factor < 0.5f ? first.Wide : second.Wide, Varied = first.Varied + second.Varied };
}

[TimelineSystemMember(typeof(SumSystem))]
public struct CargoTrack : ITlTrack<CargoClip>
{
    [Feeds(typeof(Wide))]
    public static int Haul(in TlFrame<CargoClip> f) => f.Direction * f.Clip.Wide;

    [Feeds(typeof(Varied))]
    public static int Shift(in TlFrame<CargoClip> f) => f.Direction * (f.Clip.Varied + (f.Tick & 3)) + f.WithinClip % 3;
}

public struct CrateClip { public int A; public int B; public int C; }

[TimelineSystemMember(typeof(SumSystem))]
public struct CrateTrack : ITlTrack<CrateClip>
{
    [Feeds(typeof(Tiny))]
    public static byte Dust(in TlFrame<CrateClip> f) => (byte)(f.Clip.A + (f.WithinClip & 1));

    [Feeds(typeof(Half))]
    public static short Load(in TlFrame<CrateClip> f) => (short)(f.Direction * f.Clip.B);

    [Feeds(typeof(Pair))]
    public static Triple Split(in TlFrame<CrateClip> f) => new Triple { A = f.Direction * f.Clip.A, B = (short)f.Clip.B, C = (byte)f.Clip.C };
}

public struct Triple { public int A; public short B; public byte C; }

[TimelineKind(Combine = KindCombine.Sum)]
public struct Small
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Sums sums) => sums.Small += total;
}

[TimelineKind(Combine = KindCombine.Sum)]
public struct Drain
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Sums sums) => sums.Drain -= total;
}

[TimelineKind(Combine = KindCombine.Sum)]
public struct Wide
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Sums sums) => sums.Wide = sums.Wide * 31 + total;
}

[TimelineKind(Combine = KindCombine.Sum)]
public struct Varied
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Sums sums, ref Stat stat)
    {
        sums.Varied = sums.Varied * 7 + total;
        stat.Value = stat.Value * 3 + total & 15;
    }
}

[TimelineKind(Combine = KindCombine.Sum)]
public struct Tiny
{
    public static void Combine(ref byte total, in byte next) => total += next;
    public static void Apply(in byte total, ref Sums sums) => sums.Tiny = sums.Tiny * 5 + total;
}

[TimelineKind(Combine = KindCombine.Sum)]
public struct Half
{
    public static void Combine(ref short total, in short next) => total += next;
    public static void Apply(in short total, ref Sums sums) => sums.Half = sums.Half * 5 + total;
}

[TimelineKind(Combine = KindCombine.Sum)]
public struct Pair
{
    public static void Combine(ref Triple total, in Triple next)
    {
        total.A += next.A;
        total.B += next.B;
        total.C += next.C;
    }

    public static void Apply(in Triple total, ref Sums sums)
    {
        sums.PairA = sums.PairA * 3 + total.A;
        sums.PairB = sums.PairB * 3 + total.B;
        sums.PairC = sums.PairC * 3 + total.C;
    }
}

[TimelineSystem]
public ref partial struct SumSystem
{
    public Span<Sums> Sums;
    public Span<Stat> Stat;
}

public struct Lanes
{
    public int Top;
    public int Low;
    public int BothA;
    public int BothB;
    public int Deep;
    public uint Mask;
    public int On;
    public int Bits;
    public int Flag;
    public int Chosen;
    public int ChosenPriority;
    public float Rank;
    public int RankValue;
}

public struct PeakClip { public int Top; public int Low; }

[TimelineSystemMember(typeof(LaneSystem))]
public struct PeakTrack : ITlTrack<PeakClip>
{
    [Feeds(typeof(Top))]
    public static int Reach(in TlFrame<PeakClip> f) => f.Clip.Top - (f.Tick & 7);

    [Feeds(typeof(Low))]
    public static int Sink(in TlFrame<PeakClip> f) => f.Clip.Low + f.Direction;
}

public struct RidgeClip { public int Top; public int Low; }

[TimelineSystemMember(typeof(LaneSystem))]
public struct RidgeTrack : ITlTrack<RidgeClip>
{
    [Feeds(typeof(TopPair))]
    public static Edge Reach(in TlFrame<RidgeClip> f) => new Edge { A = (short)f.Clip.Top, B = (byte)f.Clip.Low };

    [Feeds(typeof(LowLong))]
    public static long Sink(in TlFrame<RidgeClip> f) => (long)f.Clip.Low << 24;
}

public struct FlagClip { public int Mask; public int On; }

[TimelineSystemMember(typeof(LaneSystem))]
public struct FlagTrack : ITlTrack<FlagClip>
{
    [Feeds(typeof(Mask))]
    public static uint Raise(in TlFrame<FlagClip> f) => (uint)f.Clip.Mask << (f.WithinClip & 3);

    [Feeds(typeof(On))]
    public static bool Light(in TlFrame<FlagClip> f) => ((f.Clip.On + f.WithinClip) & 1) != 0;

    [Feeds(typeof(Marks))]
    public static Badge Pin(in TlFrame<FlagClip> f) => new Badge { Bits = (ushort)f.Clip.Mask, On = f.Clip.On > 1 };
}

public struct ChoiceClip { public int Value; public int Priority; public float Weight; }

[TimelineSystemMember(typeof(LaneSystem))]
public struct ChoiceTrack : ITlTrack<ChoiceClip>
{
    [Feeds(typeof(Choose))]
    public static Choice Vote(in TlFrame<ChoiceClip> f) => new Choice { Value = f.Clip.Value + (f.Tick & 1), Priority = (short)f.Clip.Priority };

    [Feeds(typeof(Rank))]
    public static Ranked Order(in TlFrame<ChoiceClip> f) => new Ranked { Weight = f.Clip.Weight, Value = f.Direction * f.Clip.Value, Priority = f.Clip.Priority * 64 + (f.Clip.Value & 63) };
}

public struct Edge { public short A; public byte B; }
public struct Badge { public ushort Bits; public bool On; }
public struct Choice { public int Value; public short Priority; }
public struct Ranked { public float Weight; public int Value; public int Priority; }

[TimelineKind(Combine = KindCombine.Max)]
public struct Top
{
    public static void Combine(ref int total, in int next) => total = Math.Max(total, next);
    public static void Apply(in int total, in Stat stat, ref Lanes lanes) => lanes.Top = lanes.Top * 3 + total + stat.Value;
}

[TimelineKind(Combine = KindCombine.Min)]
public struct Low
{
    public static void Combine(ref int total, in int next) => total = Math.Min(total, next);
    public static void Apply(in int total, ref Lanes lanes) => lanes.Low = lanes.Low * 5 + total;
}

[TimelineKind(Combine = KindCombine.Max)]
public struct TopPair
{
    public static void Combine(ref Edge total, in Edge next)
    {
        total.A = Math.Max(total.A, next.A);
        total.B = Math.Max(total.B, next.B);
    }

    public static void Apply(in Edge total, ref Lanes lanes)
    {
        lanes.BothA = lanes.BothA * 3 + total.A;
        lanes.BothB = lanes.BothB * 3 + total.B;
    }
}

[TimelineKind(Combine = KindCombine.Min)]
public struct LowLong
{
    public static void Combine(ref long total, in long next) => total = Math.Min(total, next);
    public static void Apply(in long total, ref Lanes lanes) => lanes.Deep = lanes.Deep * 3 + (int)(total >> 20);
}

[TimelineKind(Combine = KindCombine.Or)]
public struct Mask
{
    public static void Combine(ref uint total, in uint next) => total |= next;
    public static void Apply(in uint total, ref Lanes lanes) => lanes.Mask = lanes.Mask * 33 + total;
}

[TimelineKind(Combine = KindCombine.Or)]
public struct On
{
    public static void Combine(ref bool total, in bool next) => total |= next;
    public static void Apply(in bool total, ref Lanes lanes) => lanes.On = lanes.On * 3 + (total ? 2 : 1);
}

[TimelineKind(Combine = KindCombine.Or)]
public struct Marks
{
    public static void Combine(ref Badge total, in Badge next)
    {
        total.Bits |= next.Bits;
        total.On |= next.On;
    }

    public static void Apply(in Badge total, ref Lanes lanes)
    {
        lanes.Bits = lanes.Bits * 3 + total.Bits;
        lanes.Flag = lanes.Flag * 3 + (total.On ? 2 : 1);
    }
}

[TimelineKind(Combine = KindCombine.Pick, Priority = nameof(Choice.Priority))]
public struct Choose
{
    public static void Combine(ref Choice total, in Choice next) { if (next.Priority >= total.Priority) total = next; }
    public static void Apply(in Choice total, ref Lanes lanes)
    {
        lanes.Chosen = lanes.Chosen * 9 + total.Value;
        lanes.ChosenPriority = total.Priority;
    }
}

[TimelineKind(Combine = KindCombine.Pick, Priority = nameof(Ranked.Priority))]
public struct Rank
{
    public static void Combine(ref Ranked total, in Ranked next) { if (next.Priority >= total.Priority) total = next; }
    public static void Apply(in Ranked total, ref Lanes lanes)
    {
        lanes.Rank = lanes.Rank * 0.5f + total.Weight;
        lanes.RankValue = lanes.RankValue * 3 + total.Value;
    }
}

[TimelineSystem]
public ref partial struct LaneSystem
{
    public Span<Lanes> Lanes;
    public ReadOnlySpan<Stat> Stat;
}

public struct Floats
{
    public float Exact;
    public int ExactBits;
    public float Rough;
    public float X;
    public float Y;
    public int XBits;
    public int YBits;
    public int W;
}

public struct WindClip : IBlend<WindClip>
{
    public float Exact;
    public float Rough;
    public void Blend(in WindClip first, in WindClip second, float factor, out WindClip result)
        => result = new WindClip { Exact = first.Exact + second.Exact, Rough = first.Rough + (second.Rough - first.Rough) * factor };
}

[TimelineSystemMember(typeof(FloatSystem))]
public struct WindTrack : ITlTrack<WindClip>
{
    [Feeds(typeof(Exact))]
    public static float Blow(in TlFrame<WindClip> f) => f.Direction * f.Clip.Exact;
}

public struct GustClip : IBlend<GustClip>
{
    public float Rough;
    public void Blend(in GustClip first, in GustClip second, float factor, out GustClip result)
        => result = factor < 0.5f ? first : second;
}

[TimelineSystemMember(typeof(FloatSystem))]
public struct GustTrack : ITlTrack<GustClip>
{
    [Feeds(typeof(Rough))]
    public static float Blow(in TlFrame<GustClip> f) => f.Direction * f.Clip.Rough;

    [Feeds(typeof(Rough))]
    public static float Ebb(in TlFrame<GustClip> f) => f.Clip.Rough > 9 ? -f.Direction * f.Clip.Rough : f.Clip.Rough * 0.5f;
}

public struct DriftClip { public float X; public float Y; public int W; }
public struct DriftTrack : IBlend<DriftClip>
{
    public float Scale;
    public void Blend(in DriftClip first, in DriftClip second, float factor, out DriftClip result) => result = factor < 0.5f ? first : second;
}

[TimelineSystemMember(typeof(FloatSystem))]
public struct Drifter : ITrack<DriftTrack, DriftClip>
{
    public static void Fold(in Frame<DriftTrack, DriftClip> f, out float x, out float y)
    {
        x = f.Direction * f.Clip.X * f.Track.Scale;
        y = f.Clip.Y * (f.WithinClip & 3);
    }

    [Feeds(typeof(Push))]
    public static Vector Move(in Frame<DriftTrack, DriftClip> f, in float x, in float y) => new Vector { X = x, Y = y, W = f.Clip.W };
}

public struct Vector { public float X; public float Y; public int W; }

[TimelineKind(Combine = KindCombine.Sum)]
public struct Exact
{
    public static void Combine(ref float total, in float next) => total += next;
    public static void Apply(in float total, ref Floats floats)
    {
        floats.Exact += total;
        floats.ExactBits = floats.ExactBits * 31 + BitConverter.SingleToInt32Bits(total);
    }
}

[TimelineKind]
public struct Rough
{
    public static void Combine(ref float total, in float next) => total += next;
    public static void Apply(in float total, ref Floats floats)
    {
        floats.Rough = floats.Rough * 0.5f + total;
    }
}

[TimelineKind(Combine = KindCombine.Sum)]
public struct Push
{
    public static void Combine(ref Vector total, in Vector next)
    {
        total.X += next.X;
        total.Y += next.Y;
        total.W += next.W;
    }

    public static void Apply(in Vector total, ref Floats floats)
    {
        floats.X = total.X;
        floats.Y = total.Y;
        floats.XBits = floats.XBits * 31 + BitConverter.SingleToInt32Bits(total.X);
        floats.YBits = floats.YBits * 31 + BitConverter.SingleToInt32Bits(total.Y);
        floats.W = floats.W * 3 + total.W;
    }
}

[TimelineSystem]
public ref partial struct FloatSystem
{
    public Span<Floats> Floats;
}

public struct Pulsed
{
    public int Sum;
    public int Add;
    public int Take;
    public int Ordered;
    public float Glow;
    public int GlowBits;
    public float Heat;
    public int Trace;
    public int Best;
    public int Prize;
    public int PrizePriority;
    public int Beats;
}

public struct HitClip { public int Amount; public int Bonus; }

[TimelineSystemMember(typeof(PulseSystem))]
public struct HitTrack : ITlTrack<HitClip>
{
    [Pulse(typeof(PulseSum), On = ClipEvent.Start)]
    public static int Strike(in TlFrame<HitClip> f) => f.Direction * f.Clip.Amount;

    [Pulse(typeof(PulseSum), On = ClipEvent.End)]
    public static int Settle(in TlFrame<HitClip> f) => f.Clip.Bonus + (f.Tick & 1);

    [Pulse(typeof(PulseAdd), On = ClipEvent.Start)]
    public static int Gain(in TlFrame<HitClip> f) => f.Direction * f.Clip.Bonus;

    [Pulse(typeof(PulseTake), On = ClipEvent.End)]
    public static int Lose(in TlFrame<HitClip> f) => f.Clip.Amount;
}

public struct ComboClip { public int Amount; public int Mark; }

[TimelineSystemMember(typeof(PulseSystem))]
public struct ComboTrack : ITlTrack<ComboClip>
{
    [Pulse(typeof(PulseOrder), On = ClipEvent.Start)]
    public static int Open(in TlFrame<ComboClip> f) => f.Clip.Amount + 3 * f.Tick;

    [Pulse(typeof(PulseOrder), On = ClipEvent.End)]
    public static int Shut(in TlFrame<ComboClip> f) => f.Direction * f.Clip.Amount - f.Tick;

    [Pulse(typeof(PulseTrace), On = ClipEvent.Start)]
    public static int Log(in TlFrame<ComboClip> f) => f.Clip.Mark;
}

public struct GlowClip { public float Heat; public float Cool; }

[TimelineSystemMember(typeof(PulseSystem))]
public struct GlowTrack : ITlTrack<GlowClip>
{
    [Pulse(typeof(PulseGlow), On = ClipEvent.Start)]
    public static float Flash(in TlFrame<GlowClip> f) => f.Direction * f.Clip.Heat;

    [Pulse(typeof(PulseHeat), On = ClipEvent.Start)]
    public static float Warm(in TlFrame<GlowClip> f) => f.Clip.Heat;

    [Pulse(typeof(PulseHeat), On = ClipEvent.End)]
    public static float Chill(in TlFrame<GlowClip> f) => -f.Clip.Cool;
}

public struct PrizeClip { public int Value; public int Priority; }

[TimelineSystemMember(typeof(PulseSystem))]
public struct PrizeTrack : ITlTrack<PrizeClip>
{
    [Pulse(typeof(PulseBest), On = ClipEvent.Start)]
    public static int Offer(in TlFrame<PrizeClip> f) => f.Clip.Value;

    [Pulse(typeof(PulsePick), On = ClipEvent.End)]
    public static Choice Award(in TlFrame<PrizeClip> f) => new Choice { Value = f.Direction * f.Clip.Value, Priority = (short)f.Clip.Priority };
}

public struct BeatMarker { public int Delta; }

[TimelineSystemMember(typeof(PulseSystem))]
public struct Beats : IMarker<BeatMarker>
{
    [Pulse(typeof(PulseBeat), On = ClipEvent.Marker)]
    public static int Beat(in MarkerFrame<BeatMarker> m) => m.Direction * m.Marker.Delta;
}

public struct AddInts : IPulseFold<int>
{
    public void Fold(ref int total, in int next) => total += next;
}

[TimelineKind(Accepts = KindEntries.Pulses, Combine = KindCombine.Sum, FoldsPulses = true)]
public struct PulseSum
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Pulsed pulsed) => pulsed.Sum = pulsed.Sum * 31 + total;
}

[TimelineKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
public struct PulseAdd
{
    public static void Apply(in int delta, ref Pulsed pulsed) => pulsed.Add += delta;
}

[TimelineKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
public struct PulseTake
{
    public static void Apply(in int delta, ref Pulsed pulsed) => pulsed.Take -= delta;
}

[TimelineKind(Accepts = KindEntries.Pulses)]
public struct PulseOrder
{
    public static void Combine(ref int total, in int next) => total = total * 7 + next;
    public static void Apply(in int total, ref Pulsed pulsed) => pulsed.Ordered = pulsed.Ordered * 13 + total;
}

[TimelineKind(Accepts = KindEntries.Pulses, Combine = KindCombine.Sum)]
public struct PulseGlow
{
    public static void Combine(ref float total, in float next) => total += next;
    public static void Apply(in float total, ref Pulsed pulsed)
    {
        pulsed.Glow = pulsed.Glow * 0.5f + total;
        pulsed.GlowBits = pulsed.GlowBits * 31 + BitConverter.SingleToInt32Bits(total);
    }
}

[TimelineKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
public struct PulseHeat
{
    public static void Apply(in float delta, ref Pulsed pulsed) => pulsed.Heat += delta;
}

[TimelineKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
public struct PulseTrace
{
    public static void Apply(in int mark, ref Pulsed pulsed) => pulsed.Trace = pulsed.Trace * 3 + mark;
}

[TimelineKind(Accepts = KindEntries.Pulses, Combine = KindCombine.Max)]
public struct PulseBest
{
    public static void Combine(ref int total, in int next) => total = Math.Max(total, next);
    public static void Apply(in int total, ref Pulsed pulsed) => pulsed.Best = pulsed.Best * 3 + total;
}

[TimelineKind(Accepts = KindEntries.Pulses, Combine = KindCombine.Pick, Priority = nameof(Choice.Priority))]
public struct PulsePick
{
    public static void Combine(ref Choice total, in Choice next) { if (next.Priority >= total.Priority) total = next; }
    public static void Apply(in Choice total, ref Pulsed pulsed)
    {
        pulsed.Prize = pulsed.Prize * 5 + total.Value;
        pulsed.PrizePriority = total.Priority;
    }
}

[TimelineKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
public struct PulseBeat
{
    public static void Apply(in int delta, ref Pulsed pulsed) => pulsed.Beats = pulsed.Beats * 3 + delta;
}

[TimelineSystem]
public ref partial struct PulseSystem
{
    public Span<Pulsed> Pulsed;
}

[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential, Pack = 1)]
public struct Both
{
    public byte Before;
    public int Sum;
    public int Best;
    public int Mixed;
    public int Shown;
    public byte A;
    public short B;
}

public struct BlendClip { public int Count; public int Bonus; }

[TimelineSystemMember(typeof(BothSystem))]
public struct BlendTrack : ITlTrack<BlendClip>
{
    [Feeds(typeof(BothSum))]
    public static int Count(in TlFrame<BlendClip> f) => f.Direction * f.Clip.Count;

    [Pulse(typeof(BothSum), On = ClipEvent.Start)]
    public static int Bonus(in TlFrame<BlendClip> f) => 100 * f.Clip.Bonus;

    [Feeds(typeof(BothBest))]
    public static int Height(in TlFrame<BlendClip> f) => f.Clip.Count - (f.Tick & 3);

    [Pulse(typeof(BothBest), On = ClipEvent.End)]
    public static int Peak(in TlFrame<BlendClip> f) => f.Clip.Bonus * 4;
}

public struct SwellClip { public int Count; public int Bonus; }

[TimelineSystemMember(typeof(BothSystem))]
public struct SwellTrack : ITlTrack<SwellClip>
{
    [Feeds(typeof(BothBest))]
    public static int Height(in TlFrame<SwellClip> f) => f.Clip.Count + (f.Tick & 1);

    [Pulse(typeof(BothBest), On = ClipEvent.Start)]
    public static int Rise(in TlFrame<SwellClip> f) => f.Direction * f.Clip.Bonus * 2;
}

public struct StirClip { public int Count; public int Bonus; }

[TimelineSystemMember(typeof(BothSystem))]
public struct StirTrack : ITlTrack<StirClip>
{
    [Feeds(typeof(BothMixed))]
    public static int Count(in TlFrame<StirClip> f) => f.Clip.Count + f.WithinClip;

    [Pulse(typeof(BothMixed), On = ClipEvent.End)]
    public static int Bonus(in TlFrame<StirClip> f) => f.Direction * f.Clip.Bonus;

    [Feeds(typeof(BothShown))]
    public static int Show(in TlFrame<StirClip> f) => f.Clip.Count;

    [Pulse(typeof(BothShown), On = ClipEvent.Start)]
    public static int Flash(in TlFrame<StirClip> f) => 1000 + f.Clip.Bonus;
}

[TimelineKind(Accepts = KindEntries.Both, Combine = KindCombine.Sum)]
public struct BothSum
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Both both) => both.Sum = both.Sum * 7 + total;
}

[TimelineKind(Accepts = KindEntries.Both, Combine = KindCombine.Max)]
public struct BothBest
{
    public static void Combine(ref int total, in int next) => total = Math.Max(total, next);
    public static void Apply(in int total, ref Both both) => both.Best = both.Best * 3 + total;
    public static void Idle(ref Both both) => both.Best = both.Best * 5 - 1;
}

[TimelineKind(Accepts = KindEntries.Both, Associative = true)]
public struct BothMixed
{
    public static void Combine(ref int total, in int next) => total = total * 3 + next;
    public static void Apply(in int total, ref Both both) => both.Mixed = both.Mixed * 11 + total;
}

[TimelineKind(Accepts = KindEntries.Both)]
public struct BothShown
{
    public static void Combine(ref int total, in int next) => total = total * 5 + next;
    public static void Apply(in int total, ref Both both) => both.Shown = both.Shown * 3 + total;
    public static void Idle(ref Both both) => both.Shown = both.Shown * 3 - 1;
}

[TimelineSystem]
public ref partial struct BothSystem
{
    public Span<Both> Both;
}

public struct Odd
{
    public int Last;
    public int Shown;
    public int Ordered;
    public int Chained;
    public int EachAdd;
    public float EachRise;
    public int EachLog;
    public int Synthetic;
    public long Long;
    public double Double;
    public int Burn;
    public int Blaze;
    public int Chill;
}

public struct LineClip { public int Line; public int Mark; }

[TimelineSystemMember(typeof(OddSystem))]
public struct LineTrack : ITlTrack<LineClip>
{
    [Feeds(typeof(Last))]
    public static int Say(in TlFrame<LineClip> f) => f.Clip.Line;

    [Feeds(typeof(Shown))]
    public static int Show(in TlFrame<LineClip> f) => f.Direction * f.Clip.Mark;

    [Feeds(typeof(Chained))]
    public static int Chain(in TlFrame<LineClip> f) => f.Clip.Line - f.Tick;
}

public struct BentClip { public int Amount; public float Height; public bool Back; }

[TimelineSystemMember(typeof(OddSystem))]
public struct BentTrack : ITlTrack<BentClip>
{
    [Feeds(typeof(Last))]
    public static int Say(in TlFrame<BentClip> f) => f.Clip.Back ? -f.Clip.Amount : f.Clip.Amount;

    [Feeds(typeof(Shown))]
    public static int Show(in TlFrame<BentClip> f) => f.Direction * f.Clip.Amount + f.WithinClip;

    [Feeds(typeof(EachAdd))]
    public static int Add(in TlFrame<BentClip> f) => f.Clip.Amount;
}

public struct EachClip { public int Value; public float Rise; }

[TimelineSystemMember(typeof(OddSystem))]
public struct EachTrack : ITlTrack<EachClip>
{
    [Feeds(typeof(EachAdd))]
    public static int Add(in TlFrame<EachClip> f) => f.Direction * f.Clip.Value;

    [Feeds(typeof(EachRise))]
    public static float Rise(in TlFrame<EachClip> f) => f.Clip.Rise * f.Progress;

    [Feeds(typeof(EachLog))]
    public static int Log(in TlFrame<EachClip> f) => f.Clip.Value + f.WithinClip;

    [Feeds(typeof(Ordered))]
    public static int Mix(in TlFrame<EachClip> f) => f.Clip.Value - f.Tick;
}

public struct BigClip { public int Value; public float Rise; }

[TimelineSystemMember(typeof(OddSystem))]
public struct BigTrack : ITlTrack<BigClip>
{
    [Feeds(typeof(LongSum))]
    public static long Weigh(in TlFrame<BigClip> f) => (long)f.Clip.Value << 33;

    [Feeds(typeof(DoubleSum))]
    public static double Lift(in TlFrame<BigClip> f) => f.Direction * (double)f.Clip.Rise / 3;

    [Feeds(typeof(Synthetic))]
    public static int Spot(in TlFrame<BigClip> f) => f.Has(FrameFlags.Synthetic) ? 7 : 1;
}

public struct FireClip { public int Heat; public int Cold; }

[TimelineSystemMember(typeof(OddSystem))]
public struct FireTrack : ITlTrack<FireClip>
{
    [Feeds(typeof(Burn))]
    public static int Light(in TlFrame<FireClip> f) => f.Direction * f.Clip.Heat;

    [Feeds(typeof(Blaze))]
    public static int Spread(in TlFrame<FireClip> f) => f.Clip.Heat + f.WithinClip;

    [Pulse(typeof(Blaze), On = ClipEvent.Start)]
    public static int Spark(in TlFrame<FireClip> f) => 10 * f.Clip.Heat;

    [Pulse(typeof(Chill), On = ClipEvent.End)]
    public static int Douse(in TlFrame<FireClip> f) => f.Clip.Cold;
}

[TimelineKind(Associative = true)]
public struct Last
{
    public static void Combine(ref int total, in int next) => total = next;
    public static void Apply(in int total, ref Odd odd) => odd.Last = odd.Last * 3 + total;
}

[TimelineKind(Associative = true)]
public struct Shown
{
    public static void Combine(ref int total, in int next) => total = next;
    public static void Apply(in int total, ref Odd odd) => odd.Shown = total;
    public static void Idle(ref Odd odd) => odd.Shown = -1;
}

[TimelineKind]
public struct Ordered
{
    public static void Combine(ref int total, in int next) => total = total * 5 + next;
    public static void Apply(in int total, ref Odd odd) => odd.Ordered = odd.Ordered * 7 + total;
}

[TimelineKind(Associative = true)]
public struct Chained
{
    public static void Combine(ref int total, in int next) => total = total * 3 + next;
    public static void Apply(in int total, ref Odd odd) => odd.Chained = odd.Chained * 11 + total;
}

[TimelineKind(Mode = KindMode.Each)]
public struct EachAdd
{
    public static void Apply(in int delta, ref Odd odd) => odd.EachAdd += delta;
}

[TimelineKind(Mode = KindMode.Each)]
public struct EachRise
{
    public static void Apply(in float delta, ref Odd odd) => odd.EachRise += delta;
}

[TimelineKind(Mode = KindMode.Each)]
public struct EachLog
{
    public static void Apply(in int mark, ref Odd odd) => odd.EachLog = odd.EachLog * 3 + mark;
}

[TimelineKind(Mode = KindMode.Each)]
public struct Synthetic
{
    public static void Apply(in int mark, ref Odd odd) => odd.Synthetic = odd.Synthetic * 3 + mark;
}

[TimelineKind(Combine = KindCombine.Sum)]
public struct LongSum
{
    public static void Combine(ref long total, in long next) => total += next;
    public static void Apply(in long total, ref Odd odd) => odd.Long = odd.Long * 3 + total;
}

[TimelineKind(Combine = KindCombine.Sum)]
public struct DoubleSum
{
    public static void Combine(ref double total, in double next) => total += next;
    public static void Apply(in double total, ref Odd odd) => odd.Double = odd.Double * 0.5 + total;
}

[TimelineKind(Group = "Fire", Associative = true)]
public struct Burn
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Odd odd) => odd.Burn = odd.Burn * 3 + total;
}

[TimelineKind(Group = "Fire", Accepts = KindEntries.Both)]
public struct Blaze
{
    public static void Combine(ref int total, in int next) => total = total * 3 + next;
    public static void Apply(in int total, ref Odd odd) => odd.Blaze = odd.Blaze * 5 + total;
}

[TimelineKind(Group = "Fire", Accepts = KindEntries.Pulses)]
public struct Chill
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Odd odd) => odd.Chill = odd.Chill * 3 - total;
}

[TimelineSystem]
public ref partial struct OddSystem
{
    public Span<Odd> Odd;
}

public struct Pulled { public int Gain; public int Read; public int Rule; }

public struct Rules { public int Scale; public int Offset; }

public struct PullClip : IBlend<PullClip>
{
    public int Pull;
    public int Tilt;
    public void Blend(in PullClip first, in PullClip second, float factor, out PullClip result)
        => result = new PullClip { Pull = first.Pull + second.Pull, Tilt = first.Tilt * 3 + second.Tilt + (int)(factor * 64f) };
}

[TimelineSystemMember(typeof(PullSystem))]
public struct PullTrack : ITlTrack<PullClip>
{
    [Feeds(typeof(PullGain))]
    public static int Tug(in TlFrame<PullClip> f) => f.Direction * f.Clip.Pull;

    [Feeds(typeof(PullRead))]
    public static int Weigh(in TlFrame<PullClip> f, in Stat stat) => f.Clip.Tilt * stat.Value + 1;

    [Feeds(typeof(PullRule))]
    public static int Judge(in TlFrame<PullClip> f, in Rules rules) => f.Clip.Tilt * rules.Scale + rules.Offset;
}

[TimelineKind(Combine = KindCombine.Sum)]
public struct PullGain
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, in Rules rules, ref Pulled pulled) => pulled.Gain = pulled.Gain * 3 + total * rules.Scale;
}

[TimelineKind]
public struct PullRead
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Pulled pulled) => pulled.Read = pulled.Read * 5 + total;
}

[TimelineKind]
public struct PullRule
{
    public static void Combine(ref int total, in int next) => total = total * 3 + next;
    public static void Apply(in int total, ref Pulled pulled) => pulled.Rule = pulled.Rule * 7 + total;
}

[TimelineSystem]
public ref partial struct PullSystem
{
    public Span<Pulled> Pulled;
    public ReadOnlySpan<Stat> Stat;
    public Rules Rules;
}

public struct Debt { public int Owed; }

public struct Ledger { public int Total; public int Log; }

public struct DebtClip { public int Amount; }

[TimelineSystemMember(typeof(DebtSystem))]
public struct DebtTrack : ITlTrack<DebtClip>
{
    [Feeds(typeof(Owe))]
    public static int Charge(in TlFrame<DebtClip> f) => f.Clip.Amount;
}

[TimelineKind(Combine = KindCombine.Sum)]
public struct Owe
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Ledger ledger, ref Debt debt)
    {
        ledger.Total += total;
        ledger.Log = ledger.Log * 31 + total;
        debt.Owed = debt.Owed * 3 + total;
    }
}

[TimelineSystem]
public ref partial struct DebtSystem
{
    public Span<Debt> Debt;
    public Ledger Ledger;
}

public struct Tuned
{
    public int Sum;
    public float Lift;
    public int LiftBits;
    public float Hop;
    public int Ring;
    public int Rest;
}

public struct TunedClip : IBlend<TunedClip>
{
    public int Amount;
    public float Height;
    public bool Back;
    public void Blend(in TunedClip first, in TunedClip second, float factor, out TunedClip result)
        => result = new TunedClip { Amount = first.Amount + second.Amount, Height = first.Height + (second.Height - first.Height) * factor, Back = second.Back };
}

public struct Tune { public int Amount; public float Height; }

[TimelineSystemMember(typeof(TunedSystem))]
public struct TunedTrack : ITlTrack<TunedClip>
{
    [Feeds(typeof(TunedSum))]
    public static int Add(in TlFrame<TunedClip> f) => f.Direction * f.Clip.Amount;

    [Feeds(typeof(TunedLift))]
    public static float Lift(in TlFrame<TunedClip> f) => f.Clip.Height * f.Progress;

    [Pulse(typeof(TunedHop), On = ClipEvent.Start)]
    public static float Jump(in TlFrame<TunedClip> f) => f.Direction * f.Clip.Height;

    [Pulse(typeof(TunedHop), On = ClipEvent.End)]
    public static float Return(in TlFrame<TunedClip> f) => f.Clip.Back ? -f.Clip.Height : 0f;

    [Pulse(typeof(TunedRing), On = ClipEvent.Start)]
    public static int Ring(in TlFrame<TunedClip> f) => f.Clip.Amount;

    public static void ExecuteActive(in TlFrame<TunedClip> f, ref Events<Tune> tunes) => tunes.Raise(new Tune { Amount = f.Clip.Amount, Height = f.Clip.Height });
}

[TimelineKind(Combine = KindCombine.Sum)]
public struct TunedSum
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Tuned tuned) => tuned.Sum = tuned.Sum * 3 + total;
    public static void Idle(ref Tuned tuned) => tuned.Rest++;
}

[TimelineKind(Combine = KindCombine.Sum)]
public struct TunedLift
{
    public static void Combine(ref float total, in float next) => total += next;
    public static void Apply(in float total, ref Tuned tuned)
    {
        tuned.Lift = tuned.Lift * 0.5f + total;
        tuned.LiftBits = tuned.LiftBits * 31 + BitConverter.SingleToInt32Bits(total);
    }
}

[TimelineKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
public struct TunedHop
{
    public static void Apply(in float delta, ref Tuned tuned) => tuned.Hop += delta;
}

[TimelineKind(Accepts = KindEntries.Pulses)]
public struct TunedRing
{
    public static void Combine(ref int total, in int next) => total = total * 3 + next;
    public static void Apply(in int total, ref Tuned tuned) => tuned.Ring = tuned.Ring * 7 + total;
}

[TimelineSystem]
public ref partial struct TunedSystem
{
    public Span<Tuned> Tuned;
    public Events<Tune> Tunes;
}

public struct Chimed { public int Rings; }

public struct Hum { public int Rings; public int Tick; public int Direction; }
public struct Ding { public int Rings; public int Ends; }

public struct ChimeClip { public int Rings; }

[TimelineSystemMember(typeof(ChimeSystem))]
public struct ChimeTrack : ITlTrack<ChimeClip>
{
    [Pulse(typeof(ChimeAdd), On = ClipEvent.Start)]
    public static int Ring(in TlFrame<ChimeClip> f) => f.Direction * f.Clip.Rings;

    public static void ExecuteActive(in TlFrame<ChimeClip> f, ref Events<Hum> hums)
        => hums.Raise(new Hum { Rings = f.Clip.Rings, Tick = f.Tick * 1024 + f.WithinClip, Direction = f.Direction * (1 + (int)f.Flags) });

    public static void OnClipStart(in TlFrame<ChimeClip> f, ref Events<Ding> dings) => dings.Raise(new Ding { Rings = f.Clip.Rings });

    public static void OnClipEnd(in TlFrame<ChimeClip> f, ref Events<Ding> dings) => dings.Raise(new Ding { Rings = f.Clip.Rings, Ends = 1 + (int)f.Flags });
}

public struct GongClip { public int Rings; }

[TimelineSystemMember(typeof(ChimeSystem))]
public struct GongTrack : ITlTrack<GongClip>
{
    public static void OnClipStart(in TlFrame<GongClip> f, ref Events<Ding> dings) => dings.Raise(new Ding { Rings = f.Clip.Rings * f.Direction });
}

public struct BellClip { public int Rings; }

[TimelineSystemMember(typeof(ChimeSystem))]
public struct BellTrack : ITlTrack<BellClip>
{
    public static void OnClipEnd(in TlFrame<BellClip> f, ref Events<Ding> dings) => dings.Raise(new Ding { Rings = f.Clip.Rings, Ends = 32 + f.Tick });
}

[TimelineKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
public struct ChimeAdd
{
    public static void Apply(in int rings, ref Chimed chimed) => chimed.Rings += rings;
}

[TimelineSystem]
public ref partial struct ChimeSystem
{
    public Span<Chimed> Chimed;
    public Events<Hum> Hums;
    public Events<Ding> Dings;
}

public struct Mixed { public int Log; public int Hits; }

public struct MixClip { public int Value; public int Hit; }

[TimelineSystemMember(typeof(MixSystem))]
public struct MixTrack : ITlTrack<MixClip>
{
    [Feeds(typeof(MixA))]
    public static int A(in TlFrame<MixClip> f) => f.Direction * f.Clip.Value;

    [Feeds(typeof(MixC))]
    public static int C(in TlFrame<MixClip> f) => f.Clip.Value + (f.Tick & 1);

    [Pulse(typeof(MixD), On = ClipEvent.Start)]
    public static int D(in TlFrame<MixClip> f) => f.Clip.Hit;

    [Feeds(typeof(MixE))]
    public static int E(in TlFrame<MixClip> f) => f.Clip.Hit;
}

public struct StrayClip { public int Value; }

[TimelineSystemMember(typeof(MixSystem))]
public struct StrayTrack : ITlTrack<StrayClip>
{
    [Feeds(typeof(MixB))]
    public static int B(in TlFrame<StrayClip> f) => f.Clip.Value + f.WithinClip;

    [Feeds(typeof(MixF))]
    public static int F(in TlFrame<StrayClip> f) => f.Direction * f.Clip.Value;

    [Feeds(typeof(MixA))]
    public static int A(in TlFrame<StrayClip> f) => 2 * f.Clip.Value;
}

[TimelineKind(Combine = KindCombine.Sum, Order = 1)]
public struct MixA
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Mixed mixed) => mixed.Log = mixed.Log * 31 + total;
}

[TimelineKind(Mode = KindMode.Each, Order = 2)]
public struct MixB
{
    public static void Apply(in int total, ref Mixed mixed) => mixed.Log = mixed.Log * 29 + total;
}

[TimelineKind(Combine = KindCombine.Max, Order = 3)]
public struct MixC
{
    public static void Combine(ref int total, in int next) => total = Math.Max(total, next);
    public static void Apply(in int total, ref Mixed mixed) => mixed.Log = mixed.Log * 27 + total;
}

[TimelineKind(Accepts = KindEntries.Pulses, Combine = KindCombine.Sum, Order = 4)]
public struct MixD
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Mixed mixed)
    {
        mixed.Log = mixed.Log * 25 + total;
        mixed.Hits++;
    }
}

[TimelineKind(Combine = KindCombine.Sum, Order = 5)]
public struct MixE
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Mixed mixed) => mixed.Log = mixed.Log * 23 + total;
}

[TimelineKind(Associative = true, Order = 6)]
public struct MixF
{
    public static void Combine(ref int total, in int next) => total = total * 3 + next;
    public static void Apply(in int total, ref Mixed mixed) => mixed.Log = mixed.Log * 21 + total;
}

[TimelineSystem]
public ref partial struct MixSystem
{
    public Span<Mixed> Mixed;
}

public struct Purse { public int Gold; public float Weight; }
public struct Heading { public float Angle; public int Mode; }
public struct Armed { public int Level; public bool On; public bool Off; public short Bits; }

public struct PurseClip { public int Gold; public float Weight; }

public struct PurseTrack : ITlTrack<PurseClip>
{
    [Pulse(typeof(Sum<Purse>), On = ClipEvent.Start)]
    public static Purse Fill(in TlFrame<PurseClip> f) => new Purse { Gold = f.Direction * f.Clip.Gold, Weight = f.Clip.Weight };

    [Feeds(typeof(Sum<Purse>))]
    public static Purse Drip(in TlFrame<PurseClip> f) => new Purse { Gold = 1, Weight = f.Direction * f.Clip.Weight };
}

public struct TurnClip { public float Angle; public int Mode; }

public struct TurnTrack : ITlTrack<TurnClip>
{
    [Feeds(typeof(Set<Heading>))]
    public static Heading Hold(in TlFrame<TurnClip> f) => new Heading { Angle = f.Clip.Angle, Mode = f.Clip.Mode + f.WithinClip };

    [Pulse(typeof(Set<Heading>), On = ClipEvent.Start)]
    public static Heading Snap(in TlFrame<TurnClip> f) => new Heading { Angle = f.Clip.Angle * 2f, Mode = -f.Clip.Mode };

    [Feeds(typeof(While<Armed>))]
    public static Armed Window(in TlFrame<TurnClip> f) => new Armed { On = true, Level = f.Clip.Mode, Bits = (short)f.Tick, Off = f.Clip.Mode > 4 };
}

}
