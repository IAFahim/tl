using System;
using Tl;

namespace DiffGame;

// ---------------------------------------------------------------- shared state
public struct Power { public int Value; }

// ---------------------------------------------------------------- system 0: inferred integer folds
public struct Ints
{
    public int Plain, Far, Turned, Low, High, Bound, First, Best, Late, Clip, Minus, Back, Wrap;
    public uint Flags;
    public long Long;
    public ulong Huge;
    public short Half;
    public ushort Mask;
    public byte Tiny;
    public sbyte Side;
    public bool On;
}

public struct NumClip { public int A, B, C; }

[TimelineSystemMember(typeof(IntSystem))]
public struct NumTrack : ITlTrack<NumClip>
{
    [Feeds(typeof(PlainSum))] public static int F0(in TlFrame<NumClip> f) => f.Clip.A * f.Direction;
    [Feeds(typeof(FarSum))] public static int F1(in TlFrame<NumClip> f) => f.Clip.B + f.WithinClip * f.Clip.C;
    [Feeds(typeof(HighInt))] public static int F2(in TlFrame<NumClip> f) => f.Clip.A - f.Tick;
    [Feeds(typeof(LowInt))] public static int F3(in TlFrame<NumClip> f) => f.Clip.B ^ f.WithinClip;
#if SET_A
    [Feeds(typeof(Clamped))] public static int F4(in TlFrame<NumClip> f) => f.Clip.A;
#endif
    [Feeds(typeof(MinusFold))] public static int F5(in TlFrame<NumClip> f) => f.Clip.C;
}

public struct TinyClip { public int A, B, C; }

[TimelineSystemMember(typeof(IntSystem))]
public struct TinyTrack : ITlTrack<TinyClip>
{
#if SET_A
    [Feeds(typeof(SbyteSum))] public static sbyte F0(in TlFrame<TinyClip> f) => (sbyte)(f.Clip.A + f.WithinClip);
#endif
    [Feeds(typeof(ShortMax))] public static short F1(in TlFrame<TinyClip> f) => (short)(f.Clip.B - f.Tick);
    [Feeds(typeof(UshortOr))] public static ushort F2(in TlFrame<TinyClip> f) => (ushort)(f.Clip.C << (f.Tick & 7));
    [Feeds(typeof(ByteMin))] public static byte F3(in TlFrame<TinyClip> f) => (byte)f.Clip.A;
    [Feeds(typeof(BoolOr))] public static bool F4(in TlFrame<TinyClip> f) => ((f.Clip.B + f.Tick) & 3) == 0;
    [Feeds(typeof(LastInt))] public static int F5(in TlFrame<TinyClip> f) => f.Clip.C * 7 + f.WithinClip;
}

public struct LongClip { public int A, B, C; }

[TimelineSystemMember(typeof(IntSystem))]
public struct LongTrack : ITlTrack<LongClip>
{
    [Feeds(typeof(LongAdd))] public static long F0(in TlFrame<LongClip> f) => ((long)f.Clip.A << 31) + f.Clip.B;
    [Feeds(typeof(UlongMax))] public static ulong F1(in TlFrame<LongClip> f) => (ulong)(long)f.Clip.A * 3 + (ulong)f.Tick;
    [Feeds(typeof(UintSum))] public static uint F2(in TlFrame<LongClip> f) => (uint)f.Clip.C * 65537u;
#if SET_B
    [Feeds(typeof(TurnFold))] public static int F3(in TlFrame<LongClip> f) => f.Clip.C;
#endif
}

public struct VoteClip { public int V, P, Q; }
public struct Vote { public int V; public int P; public short S; public byte B; }
public struct LongVote { public long P; public int V; }

[TimelineSystemMember(typeof(IntSystem))]
public struct VoteTrack : ITlTrack<VoteClip>
{
    [Feeds(typeof(BestVote))] public static Vote F0(in TlFrame<VoteClip> f) => new() { V = f.Clip.V + (f.Tick & 1), P = f.Clip.P, S = (short)f.WithinClip, B = (byte)f.Clip.Q };
    [Feeds(typeof(FirstVote))] public static Vote F1(in TlFrame<VoteClip> f) => new() { V = f.Clip.V - f.WithinClip, P = f.Clip.P, S = (short)f.Clip.Q, B = 1 };
#if SET_A
    [Feeds(typeof(BestLong))] public static LongVote F2(in TlFrame<VoteClip> f) => new() { V = f.Clip.V, P = (long)f.Clip.P << 32 };
#endif
#if SET_B
    [Feeds(typeof(LastVote))] public static Vote F3(in TlFrame<VoteClip> f) => new() { V = f.Clip.V * 2, P = f.Tick, S = 5, B = (byte)f.WithinClip };
#endif
}

[TimelineKind(Order = 1)] public struct PlainSum
{
    public static void Combine(ref int total, in int next) => total = total + next;
    public static void Apply(in int total, ref Ints c) => c.Plain = c.Plain * 3 + total;
}
[TimelineKind(Order = 2)] public struct FarSum
{
    public static void Combine(ref int total, in int next) { total = next + total; }
    public static void Apply(in int total, ref Ints c) => c.Far += total;
}
[TimelineKind(Order = 3)] public struct HighInt
{
    public static void Combine(ref int total, in int next) => total = next > total ? next : total;
    public static void Apply(in int total, ref Ints c) => c.High = c.High * 5 + total;
}
[TimelineKind(Order = 4)] public struct LowInt
{
    public static void Combine(ref int total, in int next) { if (next < total) total = next; }
    public static void Apply(in int total, ref Ints c, ref Power p) { c.Low = c.Low * 7 - total; p.Value = (p.Value * 3 + total) & 1023; }
}
#if SET_A
[TimelineKind(Order = 5)] public struct Clamped
{
    public static void Combine(ref int total, in int next) => total = Math.Min(total + next, 100);
    public static void Apply(in int total, ref Ints c) => c.Clip = c.Clip * 3 + total;
}
#endif
[TimelineKind(Order = 6)] public struct MinusFold
{
    public static void Combine(ref int total, in int next) => total -= next;
    public static void Apply(in int total, ref Ints c) => c.Minus = c.Minus * 3 + total;
}
#if SET_B
[TimelineKind(Order = 7)] public struct TurnFold
{
    public static void Combine(ref int total, in int next) => total = next - total;
    public static void Apply(in int total, ref Ints c) => c.Turned = c.Turned * 3 + total;
}
#endif
#if SET_A
[TimelineKind(Order = 8)] public struct SbyteSum
{
    public static void Combine(ref sbyte total, in sbyte next) => total += next;
    public static void Apply(in sbyte total, ref Ints c) => c.Side = (sbyte)(c.Side * 3 + total);
}
#endif
[TimelineKind(Order = 9)] public struct ShortMax
{
    public static void Combine(ref short total, in short next) => total = next >= total ? next : total;
    public static void Apply(in short total, ref Ints c) => c.Half = (short)(c.Half * 3 + total);
}
[TimelineKind(Order = 10)] public struct UshortOr
{
    public static void Combine(ref ushort total, in ushort next) => total |= next;
    public static void Apply(in ushort total, ref Ints c) => c.Mask = (ushort)(c.Mask * 3 + total);
}
[TimelineKind(Order = 11)] public struct ByteMin
{
    public static void Combine(ref byte total, in byte next) => total = total < next ? total : next;
    public static void Apply(in byte total, ref Ints c) => c.Tiny = (byte)(c.Tiny * 3 + total);
}
[TimelineKind(Order = 12)] public struct BoolOr
{
    public static void Combine(ref bool total, in bool next) => total = total || next;
    public static void Apply(in bool total, ref Ints c) { c.On = total; c.Late = c.Late * 3 + (total ? 1 : 2); }
}
[TimelineKind(Order = 13)] public struct LastInt
{
    public static void Combine(ref int total, in int next) => total = next;
    public static void Apply(in int total, ref Ints c) => c.Back = c.Back * 3 + total;
}
[TimelineKind(Order = 14)] public struct LongAdd
{
    public static void Combine(ref long total, in long next) => total += next;
    public static void Apply(in long total, ref Ints c) => c.Long = c.Long * 3 + total;
}
[TimelineKind(Order = 15)] public struct UlongMax
{
    public static void Combine(ref ulong total, in ulong next) => total = Math.Max(total, next);
    public static void Apply(in ulong total, ref Ints c) => c.Huge = c.Huge * 3 + total;
}
[TimelineKind(Order = 16)] public struct UintSum
{
    public static void Combine(ref uint total, in uint next) => total += next;
    public static void Apply(in uint total, ref Ints c) => c.Flags += total;
}
[TimelineKind(Order = 17)] public struct BestVote
{
    public static void Combine(ref Vote total, in Vote next) { if (next.P >= total.P) total = next; }
    public static void Apply(in Vote total, ref Ints c) => c.Best = c.Best * 3 + total.V + total.S * 5 + total.B * 7 + total.P;
}
[TimelineKind(Order = 18)] public struct FirstVote
{
    public static void Combine(ref Vote total, in Vote next) { if (total.P < next.P) total = next; }
    public static void Apply(in Vote total, ref Ints c) => c.First = c.First * 3 + total.V + total.S * 5 + total.B * 7 + total.P;
}
#if SET_A
[TimelineKind(Order = 19)] public struct BestLong
{
    public static void Combine(ref LongVote total, in LongVote next) => total = next.P < total.P ? total : next;
    public static void Apply(in LongVote total, ref Ints c) => c.Wrap = c.Wrap * 3 + total.V + (int)(total.P >> 32);
}
#endif
#if SET_B
[TimelineKind(Order = 20)] public struct LastVote
{
    public static void Combine(ref Vote total, in Vote next) => total = next;
    public static void Apply(in Vote total, ref Ints c) => c.Bound = c.Bound * 3 + total.V + total.S * 5 + total.B * 7 + total.P;
}
#endif

[TimelineSystem] public ref partial struct IntSystem { public Span<Ints> Ints; public Span<Power> Power; }

// ---------------------------------------------------------------- system 1: floats, vectors, mixed structs, vector Apply
public struct Reals
{
    public float Sum, Damp, X, Y, Z, Ratio;
    public int Bits, XBits, Count;
    public uint Uns;
    public float Scaled, Lifted;
}
public struct Pair8 { public float A; public int B; }
public struct Deep64 { public double D; public double E; public long Bits; }

public struct RealClip : IBlend<RealClip>
{
    public float F, G; public int N;
    public void Blend(in RealClip first, in RealClip second, float factor, out RealClip result)
        => result = new RealClip { F = first.F + (second.F - first.F) * factor, G = factor > 0.5f ? second.G : first.G, N = first.N + second.N };
}

[TimelineSystemMember(typeof(RealSystem))]
public struct RealTrack : ITlTrack<RealClip>
{
    [Feeds(typeof(RealSum))] public static float F0(in TlFrame<RealClip> f) => f.Clip.F * f.Direction;
    [Feeds(typeof(RealDamp))] public static float F1(in TlFrame<RealClip> f) => f.Clip.G * f.Progress;
    [Feeds(typeof(Counted))] public static int F2(in TlFrame<RealClip> f) => f.Clip.N;
}

public struct ForceClip { public float X, Y, Z; public int N; }
public struct Trio { public float X, Y, Z; }
public struct Blob { public byte B; public int I; public short S; public float F; }

[TimelineSystemMember(typeof(RealSystem))]
public struct ForceTrack : ITlTrack<ForceClip>
{
    [Feeds(typeof(Force3))] public static Trio F0(in TlFrame<ForceClip> f) => new() { X = f.Clip.X, Y = f.Clip.Y * f.Direction, Z = f.Clip.Z * f.WithinClip };
    [Feeds(typeof(BlobSum))] public static Blob F1(in TlFrame<ForceClip> f) => new() { B = (byte)f.Clip.N, I = f.Clip.N * 1000, S = (short)(f.Clip.N - f.Tick), F = f.Clip.X * 0.25f };
    [Feeds(typeof(PairSum))] public static int F2(in TlFrame<ForceClip> f) => f.Clip.N + (f.Tick & 3);
    [Feeds(typeof(DoubleAdd))] public static double F3(in TlFrame<ForceClip> f) => f.Clip.X / 3.0 + f.Tick;
#if SET_B
    [Feeds(typeof(FloatMax))] public static float F4(in TlFrame<ForceClip> f) => f.Clip.Y - f.WithinClip;
#endif
    [Feeds(typeof(UnsAdd))] public static uint F5(in TlFrame<ForceClip> f) => (uint)f.Clip.N;
}

[TimelineKind(Order = 1)] public struct RealSum
{
    public static void Combine(ref float total, in float next) => total += next;
    public static void Apply(in float total, ref Reals r) { r.Sum += total; r.Bits = r.Bits * 31 + BitConverter.SingleToInt32Bits(total); }
}
[TimelineKind(Order = 2)] public struct RealDamp
{
    public static void Combine(ref float total, in float next) => total = total + next;
    public static void Apply(in float total, ref Reals r) => r.Damp = r.Damp * 0.5f + total;
}
[TimelineKind(Order = 3)] public struct Counted
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Reals r) { r.Count = r.Count * 3 - total; r.Scaled = -r.Scaled * 0.25f + total * 1.5f; r.Lifted = (total - 3) / 7f - r.Lifted; }
}
[TimelineKind(Order = 4)] public struct Force3
{
    public static void Combine(ref Trio total, in Trio next) { total.X += next.X; total.Y += next.Y; total.Z += next.Z; }
    public static void Apply(in Trio total, ref Reals r) { r.X = r.X * 0.5f + total.X; r.Y = total.Y - r.Y; r.Z = total.Z; }
}
[TimelineKind(Order = 5)] public struct BlobSum
{
    public static void Combine(ref Blob total, in Blob next) { total.F = next.F + total.F; total.S += next.S; total.I += next.I; total.B += next.B; }
    public static void Apply(in Blob total, ref Reals r) => r.XBits = r.XBits * 31 + total.B + total.I * 3 + total.S * 5 + BitConverter.SingleToInt32Bits(total.F);
}
[TimelineKind(Order = 6)] public struct PairSum
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Pair8 p) { p.A = p.A * 0.75f + total; p.B = Math.Max(p.B - 1, total * 2); }
}
[TimelineKind(Order = 7)] public struct DoubleAdd
{
    public static void Combine(ref double total, in double next) => total += next;
    public static void Apply(in double total, ref Deep64 d) { d.D += total; d.Bits = d.Bits * 31 + BitConverter.DoubleToInt64Bits(total); }
}
#if SET_B
[TimelineKind(Order = 8)] public struct FloatMax
{
    public static void Combine(ref float total, in float next) => total = Math.Max(total, next);
    public static void Apply(in float total, ref Deep64 d) => d.E = d.E * 0.5 + total;
}
#endif
[TimelineKind(Order = 9)] public struct UnsAdd
{
    public static void Combine(ref uint total, in uint next) => total = next + total;
    public static void Apply(in uint total, ref Reals r) => r.Uns = r.Uns * 5u + total;
}

[TimelineSystem] public ref partial struct RealSystem { public Span<Reals> Reals; public Span<Pair8> Pair; public Span<Deep64> Deep; }

// ---------------------------------------------------------------- system 2: Each kinds, declared monoids, Idle, reads what others wrote
public struct Acts
{
    public int Add, Take, Clamp, Log, Rest, Idle1, Idle2, Seen, Peak;
    public float Rise;
    public uint Un;
    public short Sh;
    public long Lg;
    public int Pushed, Shifted;
}
public struct ActClip { public int A, B; public float R; }

[TimelineSystemMember(typeof(ActSystem))]
public struct ActTrack : ITlTrack<ActClip>
{
    [Feeds(typeof(EachPlus))] public static int F0(in TlFrame<ActClip> f) => f.Clip.A * f.Direction;
    [Feeds(typeof(EachMinus))] public static int F1(in TlFrame<ActClip> f) => f.Clip.B + f.WithinClip;
#if SET_A
    [Feeds(typeof(EachClamp))] public static int F2(in TlFrame<ActClip> f) => f.Clip.A;
#endif
    [Feeds(typeof(EachRise))] public static float F3(in TlFrame<ActClip> f) => f.Clip.R * f.Progress;
    [Feeds(typeof(EachUn))] public static uint F4(in TlFrame<ActClip> f) => (uint)f.Clip.B;
#if SET_B
    [Feeds(typeof(EachShort))] public static short F5(in TlFrame<ActClip> f) => (short)f.Clip.A;
#endif
#if SET_B
    [Feeds(typeof(EachLong))] public static long F6(in TlFrame<ActClip> f) => f.Clip.B;
#endif
}
public struct IdleClip { public int A, B; }

[TimelineSystemMember(typeof(ActSystem))]
public struct IdleTrack : ITlTrack<IdleClip>
{
    [Feeds(typeof(IdleSum))] public static int F0(in TlFrame<IdleClip> f) => f.Clip.A;
    [Feeds(typeof(IdleLast))] public static int F1(in TlFrame<IdleClip> f) => f.Clip.B + f.Tick;
    [Feeds(typeof(SeenMax))] public static int F2(in TlFrame<IdleClip> f) => f.Clip.A + f.WithinClip;
    [Feeds(typeof(PickPeak))] public static Vote F3(in TlFrame<IdleClip> f) => new() { V = f.Clip.B, P = f.Clip.A & 3, S = (short)f.Tick };
}

[TimelineKind(Mode = KindMode.Each, Order = 1)] public struct EachPlus { public static void Apply(in int d, ref Acts a) => a.Add += d; }
[TimelineKind(Mode = KindMode.Each, Order = 2)] public struct EachMinus { public static void Apply(in int d, ref Acts a) => a.Take -= d; }
#if SET_A
[TimelineKind(Mode = KindMode.Each, Order = 3)] public struct EachClamp { public static void Apply(in int d, ref Acts a) => a.Clamp = Math.Min(Math.Max(a.Clamp + d, -50), 50); }
#endif
[TimelineKind(Mode = KindMode.Each, Order = 4)] public struct EachRise { public static void Apply(in float d, ref Acts a) => a.Rise += d; }
[TimelineKind(Mode = KindMode.Each, Order = 5)] public struct EachUn { public static void Apply(in uint d, ref Acts a) => a.Un -= d; }
#if SET_B
[TimelineKind(Mode = KindMode.Each, Order = 6)] public struct EachShort { public static void Apply(in short d, ref Acts a) => a.Sh += d; }
#endif
#if SET_B
[TimelineKind(Mode = KindMode.Each, Order = 7)] public struct EachLong { public static void Apply(in long d, ref Acts a) => a.Lg += d; }
#endif
[TimelineKind(Combine = KindCombine.Sum, Order = 8)] public struct IdleSum
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, in Power p, ref Acts a) => a.Rest = a.Rest * 3 + total * p.Value + a.Add;
    public static void Idle(ref Acts a) => a.Idle1++;
}
[TimelineKind(Order = 9)] public struct IdleLast
{
    public static void Combine(ref int total, in int next) => total = next;
    public static void Apply(in int total, ref Acts a) => a.Idle2 = total;
    public static void Idle(ref Acts a) => a.Idle2 = -a.Idle2 - 1;
}
[TimelineKind(Combine = KindCombine.Max, Order = 10)] public struct SeenMax
{
    public static void Combine(ref int total, in int next) => total = Math.Max(total, next);
    public static void Apply(in int total, ref Acts a) => a.Seen = a.Seen * 3 + total + a.Idle2;
}
[TimelineKind(Combine = KindCombine.Pick, Priority = "P", Order = 11)] public struct PickPeak
{
    public static void Combine(ref Vote total, in Vote next) { if (next.P >= total.P) total = next; }
    public static void Apply(in Vote total, ref Acts a) => a.Peak = a.Peak * 3 + total.V + total.S + total.P;
}
[TimelineSystem] public ref partial struct ActSystem { public Span<Acts> Acts; public ReadOnlySpan<Power> Power; }

// ---------------------------------------------------------------- system 3: pulses
public struct Hits
{
    public int Open, Shut, Add, Take, Trace, Best, Both, Bold, Beat, Pend, Wide;
    public float Glow; public int GlowBits;
    public short Small;
    public long Long;
}
public struct HitClip { public int A, B; public float R; }

[TimelineSystemMember(typeof(HitSystem))]
public struct HitTrack : ITlTrack<HitClip>
{
    [Pulse(typeof(OpenSum), On = ClipEvent.Start)] public static int F0(in TlFrame<HitClip> f) => f.Clip.A * f.Direction;
    [Pulse(typeof(OpenSum), On = ClipEvent.End)] public static int F1(in TlFrame<HitClip> f) => f.Clip.B;
    [Pulse(typeof(ShutOrder), On = ClipEvent.End)] public static int F2(in TlFrame<HitClip> f) => f.Clip.A - f.Tick;
    [Pulse(typeof(PulsePlus), On = ClipEvent.Start)] public static int F3(in TlFrame<HitClip> f) => f.Clip.B;
    [Pulse(typeof(PulseMinus), On = ClipEvent.End)] public static int F4(in TlFrame<HitClip> f) => f.Clip.A + f.Tick;
    [Pulse(typeof(PulseTrace), On = ClipEvent.Start)] public static int F5(in TlFrame<HitClip> f) => f.Clip.A;
    [Pulse(typeof(PulseTrace), On = ClipEvent.End)] public static int F6(in TlFrame<HitClip> f) => -f.Clip.B;
}
public struct SparkClip { public int A, B; public float R; }

[TimelineSystemMember(typeof(HitSystem))]
public struct SparkTrack : ITlTrack<SparkClip>
{
    [Pulse(typeof(PulseGlow), On = ClipEvent.Start)] public static float F0(in TlFrame<SparkClip> f) => f.Clip.R * f.Direction;
    [Pulse(typeof(PulseGlow), On = ClipEvent.End)] public static float F1(in TlFrame<SparkClip> f) => f.Clip.R * 0.1f;
    [Pulse(typeof(PulseBest), On = ClipEvent.Start)] public static Vote F2(in TlFrame<SparkClip> f) => new() { V = f.Clip.A, P = f.Clip.B & 3, S = (short)f.Tick, B = 9 };
#if SET_A
    [Pulse(typeof(PulseShort), On = ClipEvent.End)] public static short F3(in TlFrame<SparkClip> f) => (short)f.Clip.A;
#endif
#if SET_B
    [Pulse(typeof(PulseLong), On = ClipEvent.Start)] public static long F4(in TlFrame<SparkClip> f) => (long)f.Clip.B << 33;
#endif
}
public struct BothClip { public int A, B; }

[TimelineSystemMember(typeof(HitSystem))]
public struct BothTrack : ITlTrack<BothClip>
{
    [Feeds(typeof(BothSum))] public static int F0(in TlFrame<BothClip> f) => f.Clip.A;
    [Pulse(typeof(BothSum), On = ClipEvent.Start)] public static int F1(in TlFrame<BothClip> f) => 100 * f.Clip.B;
    [Pulse(typeof(BothSum), On = ClipEvent.End)] public static int F2(in TlFrame<BothClip> f) => 1000 * f.Clip.B * f.Direction;
#if SET_A
    [Feeds(typeof(BothFold))] public static int F3(in TlFrame<BothClip> f) => f.Clip.B + f.WithinClip;
#endif
#if SET_A
    [Pulse(typeof(BothFold), On = ClipEvent.End)] public static int F4(in TlFrame<BothClip> f) => f.Clip.A;
#endif
    [Feeds(typeof(BothLast))] public static int F5(in TlFrame<BothClip> f) => f.Clip.A * 2;
    [Pulse(typeof(BothLast), On = ClipEvent.Start)] public static int F6(in TlFrame<BothClip> f) => -f.Clip.A;
}
public struct TapMarker { public int Value; }

[TimelineSystemMember(typeof(HitSystem))]
public struct Taps : IMarker<TapMarker>
{
    [Pulse(typeof(PulseTap), On = ClipEvent.Marker)] public static int Tap(in MarkerFrame<TapMarker> m) => m.Direction * m.Marker.Value;
}

[TimelineKind(Accepts = KindEntries.Pulses, Order = 1)] public struct OpenSum
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Hits h) => h.Open = h.Open * 31 + total;
}
[TimelineKind(Accepts = KindEntries.Pulses, Order = 2)] public struct ShutOrder
{
    public static void Combine(ref int total, in int next) => total = total * 7 - next;
    public static void Apply(in int total, ref Hits h) => h.Shut = h.Shut * 13 + total;
}
[TimelineKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each, Order = 3)] public struct PulsePlus { public static void Apply(in int d, ref Hits h) => h.Add += d; }
[TimelineKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each, Order = 4)] public struct PulseMinus { public static void Apply(in int d, ref Hits h) => h.Take -= d; }
[TimelineKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each, Order = 5)] public struct PulseTrace { public static void Apply(in int d, ref Hits h) => h.Trace = h.Trace * 3 + d + h.Add; }
[TimelineKind(Accepts = KindEntries.Pulses, Order = 6)] public struct PulseGlow
{
    public static void Combine(ref float total, in float next) => total += next;
    public static void Apply(in float total, ref Hits h) { h.Glow = h.Glow * 0.5f + total; h.GlowBits = h.GlowBits * 31 + BitConverter.SingleToInt32Bits(total); }
}
[TimelineKind(Accepts = KindEntries.Pulses, Order = 7)] public struct PulseBest
{
    public static void Combine(ref Vote total, in Vote next) { if (next.P >= total.P) total = next; }
    public static void Apply(in Vote total, ref Hits h) => h.Best = h.Best * 3 + total.V + total.S * 5 + total.P;
}
#if SET_A
[TimelineKind(Accepts = KindEntries.Pulses, Combine = KindCombine.Sum, Order = 8)] public struct PulseShort
{
    public static void Combine(ref short total, in short next) => total += next;
    public static void Apply(in short total, ref Hits h) => h.Small = (short)(h.Small * 3 + total);
}
#endif
#if SET_B
[TimelineKind(Accepts = KindEntries.Pulses, Order = 9)] public struct PulseLong
{
    public static void Combine(ref long total, in long next) => total += next;
    public static void Apply(in long total, ref Hits h) => h.Long = h.Long * 3 + total;
}
#endif
[TimelineKind(Accepts = KindEntries.Both, Order = 10)] public struct BothSum
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Hits h) => h.Both = h.Both * 7 + total;
}
#if SET_A
[TimelineKind(Accepts = KindEntries.Both, Order = 11)] public struct BothFold
{
    public static void Combine(ref int total, in int next) => total = total * 5 + next;
    public static void Apply(in int total, ref Hits h) => h.Bold = h.Bold * 7 + total;
}
#endif
[TimelineKind(Accepts = KindEntries.Both, Order = 12)] public struct BothLast
{
    public static void Combine(ref int total, in int next) => total = next;
    public static void Apply(in int total, ref Hits h) => h.Pend = h.Pend * 7 + total;
    public static void Idle(ref Hits h) => h.Pend ^= 0x55;
}
[TimelineKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each, Order = 13)] public struct PulseTap { public static void Apply(in int d, ref Hits h) => h.Beat = h.Beat * 3 + d; }
[TimelineSystem] public ref partial struct HitSystem { public Span<Hits> Hits; }

// ---------------------------------------------------------------- system 4: feeders that read the entity, context, groups
public struct Pulls { public int Gain, Read, Rule, Tail; public float Near; }
public struct Rules { public int Scale, Offset; }
public struct PullClip : IBlend<PullClip>
{
    public int A, B;
    public void Blend(in PullClip first, in PullClip second, float factor, out PullClip result) => result = new PullClip { A = first.A + second.A, B = first.B * 3 + (int)(factor * 128f) };
}

[TimelineSystemMember(typeof(PullSystem))]
public struct PullTrack : ITlTrack<PullClip>
{
    [Feeds(typeof(PullGain))] public static int F0(in TlFrame<PullClip> f) => f.Clip.A * f.Direction;
    [Feeds(typeof(PullRead))] public static int F1(in TlFrame<PullClip> f, in Power p) => f.Clip.B * p.Value + 1;
    [Feeds(typeof(PullRule))] public static int F2(in TlFrame<PullClip> f, in Rules r) => f.Clip.A * r.Scale + r.Offset;
#if SET_B
    [Feeds(typeof(PullTail))] public static int F3(in TlFrame<PullClip> f, in Power p) => f.Clip.A + (p.Value & 7);
#endif
#if SET_A
    [Feeds(typeof(PullNear))] public static float F4(in TlFrame<PullClip> f, in Power p) => f.Clip.A * 0.1f + p.Value * f.Progress;
#endif
}
[TimelineKind(Order = 1)] public struct PullGain
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, in Rules r, ref Pulls p) => p.Gain = p.Gain * 3 + total * r.Scale;
}
[TimelineKind(Order = 2)] public struct PullRead
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Pulls p, ref Power w) { p.Read = p.Read * 5 + total; w.Value = (w.Value * 5 + total) & 511; }
}
[TimelineKind(Order = 3)] public struct PullRule
{
    public static void Combine(ref int total, in int next) => total = total * 3 + next;
    public static void Apply(in int total, ref Pulls p) => p.Rule = p.Rule * 7 + total;
}
#if SET_B
[TimelineKind(Mode = KindMode.Each, Order = 4)] public struct PullTail { public static void Apply(in int d, ref Pulls p) => p.Tail = p.Tail * 3 + d; }
#endif
#if SET_A
[TimelineKind(Order = 5)] public struct PullNear
{
    public static void Combine(ref float total, in float next) => total += next;
    public static void Apply(in float total, ref Pulls p) => p.Near = p.Near * 0.5f + total;
}
#endif
[TimelineSystem] public ref partial struct PullSystem { public Span<Pulls> Pulls; public Span<Power> Power; public Rules Rules; }

// ---------------------------------------------------------------- system 5: groups and a context that is written
public struct Mob { public int Burn, Blaze, Chill, Owed; }
public struct Bank { public int Total, Log; }
public struct FireClip { public int A, B; }

[TimelineSystemMember(typeof(MobSystem))]
public struct FireTrack : ITlTrack<FireClip>
{
    [Feeds(typeof(Burn))] public static int F0(in TlFrame<FireClip> f) => f.Clip.A;
    [Feeds(typeof(Blaze))] public static int F1(in TlFrame<FireClip> f) => f.Clip.A + f.WithinClip;
    [Pulse(typeof(Blaze), On = ClipEvent.Start)] public static int F2(in TlFrame<FireClip> f) => 10 * f.Clip.B;
    [Pulse(typeof(Chill), On = ClipEvent.End)] public static int F3(in TlFrame<FireClip> f) => f.Clip.B;
}
public struct DebtClip { public int A, B; }

[TimelineSystemMember(typeof(MobSystem))]
public struct DebtTrack : ITlTrack<DebtClip>
{
    [Feeds(typeof(Owes))] public static int F0(in TlFrame<DebtClip> f) => f.Clip.A;
}
[TimelineKind(Group = "Fire")] public struct Burn
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Mob m) => m.Burn = m.Burn * 3 + total;
}
[TimelineKind(Group = "Fire", Accepts = KindEntries.Both)] public struct Blaze
{
    public static void Combine(ref int total, in int next) => total = total * 3 + next;
    public static void Apply(in int total, ref Mob m) => m.Blaze = m.Blaze * 5 + total;
}
[TimelineKind(Group = "Fire", Accepts = KindEntries.Pulses)] public struct Chill
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Mob m) => m.Chill = m.Chill * 3 - total;
}
[TimelineKind] public struct Owes
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Bank b, ref Mob m) { b.Total += total; b.Log = b.Log * 31 + total; m.Owed = m.Owed * 3 + total; }
}
[TimelineSystem] public ref partial struct MobSystem { public Span<Mob> Mob; public Bank Bank; }

// ---------------------------------------------------------------- system 6: events
public struct Heard { public int Count; }
public struct Ping { public int Value, Tick, Flags; }
public struct Pong { public int Value, Tick; }
public struct PingClip { public int A, B; }

[TimelineSystemMember(typeof(EarSystem))]
public struct PingTrack : ITlTrack<PingClip>
{
    [Pulse(typeof(HeardAdd), On = ClipEvent.Start)] public static int F0(in TlFrame<PingClip> f) => f.Clip.A;
    public static void OnClipStart(in TlFrame<PingClip> f, ref Events<Ping> e) => e.Raise(new Ping { Value = f.Clip.A, Tick = f.Tick, Flags = (int)f.Flags + 1 });
}
public struct PongClip { public int A, B; }

[TimelineSystemMember(typeof(EarSystem))]
public struct PongTrack : ITlTrack<PongClip>
{
    [Feeds(typeof(HeardSum))] public static int F0(in TlFrame<PongClip> f) => f.Clip.B;
    public static void OnClipEnd(in TlFrame<PongClip> f, ref Events<Ping> e, ref Events<Pong> g) { e.Raise(new Ping { Value = f.Clip.B, Tick = f.WithinClip, Flags = -(int)f.Flags }); g.Raise(new Pong { Value = f.Clip.A, Tick = f.Tick }); }
}
public struct StayClip { public int A, B; }

[TimelineSystemMember(typeof(EarSystem))]
public struct StayTrack : ITlTrack<StayClip>
{
    public static void ExecuteActive(in TlFrame<StayClip> f, ref Events<Pong> e) => e.Raise(new Pong { Value = f.Clip.A * f.Direction, Tick = f.Tick * 1000 + f.WithinClip });
}
[TimelineKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)] public struct HeardAdd { public static void Apply(in int d, ref Heard h) => h.Count += d; }
[TimelineKind] public struct HeardSum
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Heard h) => h.Count = h.Count * 3 + total;
}
[TimelineSystem] public ref partial struct EarSystem { public Span<Heard> Heard; public Events<Ping> Pings; public Events<Pong> Pongs; }

// ---------------------------------------------------------------- system 7: values bound per entity
public struct Bent { public int Sum, Ring, Last; public float Lift; public int LiftBits; }
public struct BentClip { public int Amount; public float Height; public bool Back; }

[TimelineSystemMember(typeof(BentSystem))]
public struct BentTrack : ITlTrack<BentClip>
{
    [Feeds(typeof(BentSum))] public static int F0(in TlFrame<BentClip> f) => f.Clip.Amount * f.Direction;
    [Feeds(typeof(BentLift))] public static float F1(in TlFrame<BentClip> f) => f.Clip.Height * f.Progress;
    [Pulse(typeof(BentRing), On = ClipEvent.Start)] public static int F2(in TlFrame<BentClip> f) => f.Clip.Back ? f.Clip.Amount : -f.Clip.Amount;
    [Feeds(typeof(BentLast))] public static int F3(in TlFrame<BentClip> f) => f.Clip.Amount * 3 + f.WithinClip;
    public static void OnClipStart(in TlFrame<BentClip> f, ref Events<Ping> e) => e.Raise(new Ping { Value = f.Clip.Amount, Tick = BitConverter.SingleToInt32Bits(f.Clip.Height), Flags = f.Clip.Back ? 1 : 0 });
}
[TimelineKind(Order = 1)] public struct BentSum
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Bent b) => b.Sum = b.Sum * 3 + total;
}
[TimelineKind(Order = 2)] public struct BentLift
{
    public static void Combine(ref float total, in float next) => total += next;
    public static void Apply(in float total, ref Bent b) { b.Lift = b.Lift * 0.5f + total; b.LiftBits = b.LiftBits * 31 + BitConverter.SingleToInt32Bits(total) + b.Sum; }
}
[TimelineKind(Accepts = KindEntries.Pulses, Order = 3)] public struct BentRing
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Bent b) => b.Ring = b.Ring * 7 + total;
}
[TimelineKind(Order = 4)] public struct BentLast
{
    public static void Combine(ref int total, in int next) => total = next;
    public static void Apply(in int total, ref Bent b) => b.Last = b.Last * 3 + total + b.Ring;
    public static void Idle(ref Bent b) => b.Last--;
}
[TimelineSystem] public ref partial struct BentSystem { public Span<Bent> Bent; public Events<Ping> Bents; }

// ---------------------------------------------------------------- the assembly's own system: derived kinds
public struct Gold { public int Coins; public float Weight; public long Debt; }
public struct Aim { public float Angle; public int Mode; public byte Kind; }
public struct Lit { public int Level; public bool On; public short Bits; public uint Mask; }
public struct GoldClip { public int A; public float W; }

public struct GoldTrack : ITlTrack<GoldClip>
{
    [Pulse(typeof(Sum<Gold>), On = ClipEvent.Start)] public static Gold F0(in TlFrame<GoldClip> f) => new() { Coins = f.Clip.A, Weight = f.Clip.W, Debt = 1L << 40 };
    [Feeds(typeof(Sum<Gold>))] public static Gold F1(in TlFrame<GoldClip> f) => new() { Coins = 1, Weight = f.Clip.W * f.Direction, Debt = f.Tick };
}
public struct AimClip { public float W; public int A; }

public struct AimTrack : ITlTrack<AimClip>
{
    [Feeds(typeof(Set<Aim>))] public static Aim F0(in TlFrame<AimClip> f) => new() { Angle = f.Clip.W, Mode = f.Clip.A + f.WithinClip, Kind = (byte)f.Tick };
    [Pulse(typeof(Set<Aim>), On = ClipEvent.End)] public static Aim F1(in TlFrame<AimClip> f) => new() { Angle = -f.Clip.W, Mode = -f.Clip.A, Kind = 200 };
    [Feeds(typeof(While<Lit>))] public static Lit F2(in TlFrame<AimClip> f) => new() { On = (f.Tick & 1) != 0, Level = f.Clip.A, Bits = (short)f.Tick, Mask = 1u << (f.WithinClip & 31) };
}
