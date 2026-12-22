using Tl;
using Tl.Mathematics;

namespace Siege;

[TlState] public partial struct Vital { public int Hp; public short Shield; public byte Marks; }
[TlState] public partial struct Purse { public long Gold; public float Dust; public double Fine; }
[TlState] public partial struct Aim { public float3 At; public int Kind; public bool Locked; }
[TlState] public partial struct Gear { public int Power; public float Scale; }
[TlState] public partial struct Combo { public int Best; public ushort Count; public int Last; }
[TlState] public partial struct Mix { public long Odd; public int Even; }
[TlState] public partial struct Meter { public int Level; public int Low; public int Shown; }
[TlState] public partial struct Aura { public int Rank; public float Glow; }
[TlState] public partial struct Badge { public int A; public float B; }
[TlState] public partial struct Tally { public int N; public float F; }

public struct Wound { public int Raw; public int Burn; }
public struct Loot { public long Gold; public float Dust; public double Fine; }
public struct Look { public float3 At; public float Weight; public int Kind; }
public struct Chain { public int Hits; public byte Rank; }

public struct WoundClip { public int Raw, Burn; }
public struct GuardClip { public int Strength; }
public struct LootClip { public int Gold; public float Dust; public double Fine; }
public struct LookClip : IBlend<LookClip>
{
    public float3 At; public float Weight; public int Kind;
    public void Blend(in LookClip first, in LookClip second, float factor, out LookClip result) => result = new LookClip { At = first.At * (1 - factor) + second.At * factor, Weight = first.Weight + second.Weight, Kind = factor < 0.5f ? first.Kind : second.Kind };
}
public struct ChainClip { public int Hits; public byte Rank; }
public struct MixClip { public int By; }
public struct ClearClip { public int Low; }
public struct FillClip { public int By; }
public struct ShowClip { public int What; }
public struct EachClip { public int By; }
public struct AuraClip { public int Rank; public float Glow; }
public struct BadgeClip { public int A; public float B; }
public struct TallyClip { public int N; public float F; }

[TlKind(Accepts = KindEntries.Both, Order = 3)]
public struct Hurt
{
    public static void Combine(ref Wound total, in Wound next) { total.Raw += next.Raw; total.Burn += next.Burn; }
    public static void Apply(in Wound total, in Gear gear, ref Vital vital) { vital.Hp -= total.Raw * gear.Power + total.Burn; vital.Marks |= 1; }
}

[TlKind(Order = 1)]
public struct Guard
{
    public static void Combine(ref int total, in int next) => total = Math.Max(total, next);
    public static void Apply(in int total, ref Vital vital) { vital.Shield = (short)(total * 3); vital.Marks |= 2; }
}

[TlKind(Accepts = KindEntries.Both)]
public struct Earn
{
    public static void Combine(ref Loot total, in Loot next) { total.Gold += next.Gold; total.Dust += next.Dust; total.Fine += next.Fine; }
    public static void Apply(in Loot total, ref Purse purse) { purse.Gold += total.Gold; purse.Dust += total.Dust; purse.Fine += total.Fine; }
}

[TlKind]
public struct Watch
{
    public static void Combine(ref Look total, in Look next)
    {
        var w = total.Weight + next.Weight;
        if (w > 0) total.At = (total.At * total.Weight + next.At * next.Weight) / w;
        total.Weight = w;
        total.Kind = total.Kind * 2 + next.Kind;
    }
    public static void Apply(in Look total, in Gear gear, ref Aim aim)
    {
        aim.At = total.At * gear.Scale;
        if (total.Weight > 1) { aim.Kind = total.Kind; aim.Locked = true; } else { aim.Kind = -1; aim.Locked = false; }
    }
    public static void Idle(ref Aim aim) { aim.At = default; aim.Kind = 0; aim.Locked = false; }
}

[TlKind(Accepts = KindEntries.Both, Order = 2)]
public struct Streak
{
    public static void Combine(ref Chain total, in Chain next) { if (next.Rank >= total.Rank) total = next; }
    public static void Apply(in Chain total, ref Combo combo)
    {
        combo.Best += Math.Min(total.Hits, 5);
        if (total.Hits > 3) combo.Count++;
        combo.Last = 7;
    }
}

[TlKind(Accepts = KindEntries.Both)]
public struct Blur
{
    public static void Combine(ref int total, in int next) => total = (total * 3 + next) / 2;
    public static void Apply(in int total, ref Mix mix) { switch (total & 3) { case 0: mix.Even += total; break; case 1: mix.Odd += total * 2; break; default: mix.Odd--; break; } }
}

[TlKind(Order = 0)]
public struct Clear
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Meter meter) { meter.Level = 0; meter.Low = total; }
}

[TlKind(Accepts = KindEntries.Both, Order = 1)]
public struct Fill
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Meter meter) => meter.Level += total;
}

[TlKind(Order = 2)]
public struct Spike
{
    public static void Combine(ref int total, in int next) => total = Math.Max(total, next);
    public static void Apply(in int total, ref Meter meter) => meter.Level += total * total;
}

[TlKind(Order = 3)]
public struct Show
{
    public static void Combine(ref int total, in int next) => total = next;
    public static void Apply(in int total, ref Meter meter) => meter.Shown = total;
    public static void Idle(ref Meter meter) => meter.Shown = -5;
}

[TlKind(Accepts = KindEntries.Both, Mode = KindMode.Each, Order = 5)]
public struct Ping
{
    public static void Apply(in int one, ref Mix mix) { mix.Even += one > 2 ? 2 : 1; }
}

public struct WoundTrack : ITlTrack<WoundClip>
{
    [Feeds(typeof(Hurt))] public static Wound Tick(in TlFrame<WoundClip> frame) => new() { Raw = frame.Direction * frame.Clip.Raw, Burn = frame.WithinClip % 4 };
    [Pulse(typeof(Hurt), On = ClipEvent.Start)] public static Wound Open(in TlFrame<WoundClip> frame) => new() { Raw = 0, Burn = (frame.Flags & FrameFlags.Synthetic) != 0 ? 50 : 20 };
    [Pulse(typeof(Hurt), On = ClipEvent.End)] public static Wound Close(in TlFrame<WoundClip> frame) => new() { Raw = (frame.Flags & FrameFlags.Interrupted) != 0 ? 11 : 3, Burn = 0 };
}
public struct GuardTrack : ITlTrack<GuardClip> { [Feeds(typeof(Guard))] public static int Hold(in TlFrame<GuardClip> frame) => frame.Clip.Strength + frame.WithinClip / 3; }
public struct LootTrack : ITlTrack<LootClip>
{
    [Feeds(typeof(Earn))] public static Loot Drip(in TlFrame<LootClip> frame) => new() { Gold = frame.Clip.Gold * 1_000_003L, Dust = frame.Clip.Dust, Fine = frame.Clip.Fine * (1 + frame.WithinClip % 2) };
    [Pulse(typeof(Earn), On = ClipEvent.End)] public static Loot Bonus(in TlFrame<LootClip> frame) => new() { Gold = frame.IsBackward ? -7 : 7 };
}
public struct LookTrack : ITlTrack<LookClip> { [Feeds(typeof(Watch))] public static Look At(in TlFrame<LookClip> frame) => new() { At = frame.Clip.At * (1 + frame.WithinClip), Weight = frame.Clip.Weight, Kind = frame.Clip.Kind }; }
public struct ChainTrack : ITlTrack<ChainClip>
{
    [Feeds(typeof(Streak))] public static Chain Hit(in TlFrame<ChainClip> frame) => new() { Hits = frame.Clip.Hits + frame.WithinClip % 2, Rank = frame.Clip.Rank };
    [Pulse(typeof(Streak), On = ClipEvent.Start)] public static Chain First(in TlFrame<ChainClip> frame) => new() { Hits = 9, Rank = frame.Clip.Rank };
}
public struct MixTrack : ITlTrack<MixClip>
{
    [Feeds(typeof(Blur))] public static int A(in TlFrame<MixClip> frame) => frame.Clip.By * (1 + frame.Tick % 3);
    [Pulse(typeof(Blur), On = ClipEvent.End)] public static int B(in TlFrame<MixClip> frame) => frame.Clip.By + 5;
}
public struct ClearTrack : ITlTrack<ClearClip> { [Feeds(typeof(Clear))] public static int A(in TlFrame<ClearClip> frame) => frame.Clip.Low; }
public struct FillTrack : ITlTrack<FillClip>
{
    [Feeds(typeof(Fill))] public static int A(in TlFrame<FillClip> frame) => frame.Clip.By;
    [Pulse(typeof(Fill), On = ClipEvent.Start)] public static int B(in TlFrame<FillClip> frame) => 100 * frame.Clip.By;
    [Feeds(typeof(Spike))] public static int C(in TlFrame<FillClip> frame) => frame.WithinClip % 5;
}
public struct ShowTrack : ITlTrack<ShowClip> { [Feeds(typeof(Show))] public static int A(in TlFrame<ShowClip> frame) => frame.Clip.What * 10 + frame.WithinClip; }
public struct EachTrack : ITlTrack<EachClip>
{
    [Feeds(typeof(Ping))] public static int A(in TlFrame<EachClip> frame) => frame.Clip.By;
    [Pulse(typeof(Ping), On = ClipEvent.Start)] public static int B(in TlFrame<EachClip> frame) => 5;
    [Pulse(typeof(Ping), On = ClipEvent.End)] public static int C(in TlFrame<EachClip> frame) => 1;
}
public struct AuraTrack : ITlTrack<AuraClip> { [Feeds(typeof(While<Aura>))] public static Aura A(in TlFrame<AuraClip> frame) => new() { Rank = frame.Clip.Rank, Glow = frame.Clip.Glow * frame.Progress }; }
public struct BadgeTrack : ITlTrack<BadgeClip> { [Pulse(typeof(Set<Badge>), On = ClipEvent.Start)] public static Badge A(in TlFrame<BadgeClip> frame) => new() { A = frame.Clip.A, B = frame.Clip.B }; [Pulse(typeof(Set<Badge>), On = ClipEvent.End)] public static Badge B(in TlFrame<BadgeClip> frame) => new() { A = -frame.Clip.A, B = frame.Tick }; }
public struct TallyTrack : ITlTrack<TallyClip> { [Feeds(typeof(Sum<Tally>))] public static Tally A(in TlFrame<TallyClip> frame) => new() { N = frame.Clip.N, F = frame.Clip.F * frame.Direction }; }

[OnDemand("Tl.Pack.Motion.MotionPosition", "Tl.Pack.Motion.MotionStep", "Tl.Pack.Motion.MotionYaw", "Tl.Pack.Motion.MotionScale", "Tl.Pack.Motion.MotionTint", "Tl.Pack.Stats.StatsDamage", "Tl.Pack.Stats.StatsAttackBonus")]
public partial struct Unit
{
    public Vital Vital; public Purse Purse; public Aim Aim; public Gear Gear; public Combo Combo; public Mix Mix; public Meter Meter; public Aura Aura; public Badge Badge; public Tally Tally;
}
