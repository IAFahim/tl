using System;
using Tl;
using Tl.Mathematics;

#if FIGHT_FUSED
namespace FightFused
#else
namespace Fight
#endif
{

public struct AnimationLayer
{
    public int Clip;
    public float Weight;
    public float BlendSeconds;
    public float Speed;
    public ushort Track;
    public byte Loop;
    public byte Stopped;
    public uint Requests;
}

[TlState]
public partial struct Animated
{
    public AnimationLayer Base;
    public AnimationLayer Action;
    public AnimationLayer Overlay;
}

[TlState]
public partial struct Body
{
    public float3 Drive;
    public float3 Impulse;
}

public struct Blow
{
    public byte Priority;
    public byte Id;
    public byte Reaction;
    public byte Targets;
    public byte HitStop;
    public byte Inflicts;
    public short Damage;
    public float Reach;
}

[TlState]
public partial struct Weapon
{
    public Blow Blow;
}

public struct Openings
{
    public ushort OnLight;
    public ushort OnHeavy;
    public ushort OnDodge;
}

[TlState]
public partial struct Combo
{
    public Openings Open;
}

[TlState]
public partial struct Guarded
{
    public int Flags;
}

[TlState]
public partial struct Health
{
    public int Value;
    public int Max;
}

public struct Boon
{
    public int Attack;
    public int LifeSteal;
    public int Haste;
    public int Armor;
}

[TlState]
public partial struct Boons
{
    public Boon Now;
}

[TlState]
public partial struct Purse
{
    public int Stamina;
    public int Mana;
}

[TlState]
public partial struct Glow
{
    public float Value;
}

public struct Cue
{
    public ushort Sound;
    public ushort Effect;
    public byte Shake;
    public byte Socket;
}

[TlState]
public partial struct Heard
{
    public int Count;
    public int Sum;
    public int Shake;
}

public static class Flags
{
    public const int Acting = 1, Invulnerable = 2, Armored = 4, Shielded = 8, SkillLocked = 16, BlessLocked = 32, UltimateLocked = 64;
}

public static class Exact
{
    public static float Of(float value) => (int)(value * 256f) * (1f / 256f);
    public static float3 Of(float3 value) => new float3(Of(value.x), Of(value.y), Of(value.z));
}

[TlClip("Fight/Play Layer")]
public struct AnimationClip
{
    public int Clip;
    public byte Layer;
    public byte Loop;
    public float Weight;
    public float BlendSeconds;
    public float Speed;
}

[TlClip("Fight/Root Motion")]
public struct RootMotionClip
{
    public float3 MetresPerSecond;
    public TlCurve Strength;
}

[TlClip("Fight/Impulse")]
public struct ImpulseClip
{
    public float3 NewtonSeconds;
}

[TlClip("Fight/Blow")]
public struct BlowClip
{
    public Blow Blow;
}

[TlClip("Fight/Input Window")]
public struct InputWindowClip
{
    public Openings Open;
}

[TlClip("Fight/Guard")]
public struct GuardClip
{
    public int Flags;
}

[TlClip("Fight/Harm")]
public struct HarmClip
{
    public int Amount;
}

[TlClip("Fight/Harm Over Time")]
public struct HarmOverTimeClip
{
    public int Amount;
    public int Every;
}

[TlClip("Fight/Boon")]
public struct BoonClip
{
    public Boon Boon;
}

[TlClip("Fight/Cost")]
public struct CostClip
{
    public int Stamina;
    public int Mana;
}

[TlClip("Fight/Cue")]
public struct CueClip
{
    public Cue Cue;
}

[TlClip("Fight/Glow")]
public struct GlowClip
{
    public float Value;
    public TlCurve Strength;
}

public struct FootMarker
{
    public ushort Sound;
}

public struct LayerRequest
{
    public int Clip;
    public float Weight;
    public float BlendSeconds;
    public float Speed;
    public ushort Track;
    public byte Layer;
    public byte Loop;
    public byte Stop;
}

#if FIGHT_FUSED
[TimelineSystemMember(typeof(Presentation))]
#endif
public struct AnimationTrack : ITlTrack<AnimationClip>
{
    [Pulse(typeof(PlayLayer), On = ClipEvent.Start)]
    public static LayerRequest Play(in TlFrame<AnimationClip> frame) => new LayerRequest
    {
        Clip = frame.Clip.Clip,
        Weight = frame.Clip.Weight,
        BlendSeconds = frame.Clip.BlendSeconds,
        Speed = frame.Clip.Speed,
        Track = frame.TrackIndex,
        Layer = frame.Clip.Layer,
        Loop = frame.Clip.Loop,
    };

    [Pulse(typeof(PlayLayer), On = ClipEvent.End)]
    public static LayerRequest Stop(in TlFrame<AnimationClip> frame) => new LayerRequest
    {
        Clip = frame.Clip.Clip,
        BlendSeconds = frame.Clip.BlendSeconds,
        Track = frame.TrackIndex,
        Layer = frame.Clip.Layer,
        Stop = 1,
    };
}

#if FIGHT_FUSED
[TimelineSystemMember(typeof(Movement))]
#endif
public struct RootMotionTrack : ITlTrack<RootMotionClip>
{
    [Feeds(typeof(Drive))]
    public static float3 Evaluate(in TlFrame<RootMotionClip> frame) => Exact.Of(frame.Clip.MetresPerSecond * frame.Clip.Strength.Evaluate(frame.Progress));
}

#if FIGHT_FUSED
[TimelineSystemMember(typeof(Movement))]
#endif
public struct ImpulseTrack : ITlTrack<ImpulseClip>
{
    [Pulse(typeof(Kick), On = ClipEvent.Start)]
    public static float3 Fire(in TlFrame<ImpulseClip> frame) => frame.Clip.NewtonSeconds * frame.Direction;
}

#if FIGHT_FUSED
[TimelineSystemMember(typeof(Combat))]
#endif
public struct BlowTrack : ITlTrack<BlowClip>
{
    [Feeds(typeof(Strike))]
    public static Blow Evaluate(in TlFrame<BlowClip> frame) => frame.Clip.Blow;
}

#if FIGHT_FUSED
[TimelineSystemMember(typeof(Combat))]
#endif
public struct GuardTrack : ITlTrack<GuardClip>
{
    [Feeds(typeof(Guard))]
    public static int Evaluate(in TlFrame<GuardClip> frame) => frame.Clip.Flags;
}

#if FIGHT_FUSED
[TimelineSystemMember(typeof(Vitals))]
#endif
public struct HarmTrack : ITlTrack<HarmClip>
{
    [Pulse(typeof(Harm), On = ClipEvent.Start)]
    public static int Hit(in TlFrame<HarmClip> frame) => frame.Direction * frame.Clip.Amount;
}

#if FIGHT_FUSED
[TimelineSystemMember(typeof(Vitals))]
#endif
public struct BoonTrack : ITlTrack<BoonClip>
{
    [Pulse(typeof(Bless), On = ClipEvent.Start)]
    public static Boon Gain(in TlFrame<BoonClip> frame) => Times(frame.Clip.Boon, frame.Direction);

    [Pulse(typeof(Bless), On = ClipEvent.End)]
    public static Boon Lose(in TlFrame<BoonClip> frame) => Times(frame.Clip.Boon, -frame.Direction);

    static Boon Times(in Boon boon, int sign) => new Boon { Attack = boon.Attack * sign, LifeSteal = boon.LifeSteal * sign, Haste = boon.Haste * sign, Armor = boon.Armor * sign };
}

#if FIGHT_FUSED
[TimelineSystemMember(typeof(Vitals))]
#endif
public struct CostTrack : ITlTrack<CostClip>
{
    [Pulse(typeof(Spend), On = ClipEvent.Start)]
    public static CostClip Pay(in TlFrame<CostClip> frame) => new CostClip { Stamina = frame.Direction * frame.Clip.Stamina, Mana = frame.Direction * frame.Clip.Mana };
}

#if FIGHT_FUSED
[TimelineSystemMember(typeof(Presentation))]
#endif
public struct GlowTrack : ITlTrack<GlowClip>
{
    [Feeds(typeof(Shine))]
    public static float Evaluate(in TlFrame<GlowClip> frame) => Exact.Of(frame.Clip.Value * frame.Clip.Strength.Evaluate(frame.Progress));
}

[TlKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
public struct PlayLayer
{
    public static void Apply(in LayerRequest request, ref Animated state)
    {
        ref var layer = ref state.Base;
        if (request.Layer == 1) layer = ref state.Action;
        if (request.Layer == 2) layer = ref state.Overlay;
        if (request.Stop != 0 && (layer.Track != request.Track || layer.Clip != request.Clip)) return;
        layer.Clip = request.Clip;
        layer.Weight = request.Weight;
        layer.BlendSeconds = request.BlendSeconds;
        layer.Speed = request.Speed;
        layer.Track = request.Track;
        layer.Loop = request.Loop;
        layer.Stopped = request.Stop;
        layer.Requests++;
    }
}

[TlKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
public struct Kick
{
    public static void Apply(in float3 impulse, ref Body body) => body.Impulse += impulse;
}

[TlKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
public struct Bless
{
    public static void Apply(in Boon change, ref Boons boons)
    {
        boons.Now.Attack += change.Attack;
        boons.Now.LifeSteal += change.LifeSteal;
        boons.Now.Haste += change.Haste;
        boons.Now.Armor += change.Armor;
    }
}

[TlKind(Accepts = KindEntries.Pulses)]
public struct Spend
{
    public static void Combine(ref CostClip total, in CostClip next)
    {
        total.Stamina += next.Stamina;
        total.Mana += next.Mana;
    }

    public static void Apply(in CostClip total, ref Purse purse)
    {
        purse.Stamina -= total.Stamina;
        purse.Mana -= total.Mana;
    }
}

#if FIGHT_FUSED

[TlKind(Combine = KindCombine.Sum)]
public struct Drive
{
    public static void Combine(ref float3 total, in float3 next) => total += next;
    public static void Apply(in float3 total, ref Body body) => body.Drive = total;
}

[TlKind(Combine = KindCombine.Pick, Priority = nameof(Blow.Priority))]
public struct Strike
{
    public static void Combine(ref Blow total, in Blow next) { if (next.Priority >= total.Priority) total = next; }
    public static void Apply(in Blow blow, ref Weapon weapon) => weapon.Blow = blow;
}

[TlKind(Combine = KindCombine.Or)]
public struct Guard
{
    public static void Combine(ref int total, in int next) => total |= next;
    public static void Apply(in int total, ref Guarded state) => state.Flags = total;
}

[TlKind(Combine = KindCombine.Sum)]
public struct Shine
{
    public static void Combine(ref float total, in float next) => total += next;
    public static void Apply(in float total, ref Glow glow) => glow.Value = total;
}

public struct Offer
{
    public byte Priority;
    public Openings Open;
}

[TlKind(Combine = KindCombine.Pick, Priority = nameof(Offer.Priority))]
public struct Chain
{
    public static void Combine(ref Offer total, in Offer next) { if (next.Priority >= total.Priority) total = next; }
    public static void Apply(in Offer offer, ref Combo combo) => combo.Open = offer.Open;
}

[TimelineSystemMember(typeof(Combat))]
public struct InputWindowTrack : ITlTrack<InputWindowClip>
{
    [Feeds(typeof(Chain))]
    public static Offer Evaluate(in TlFrame<InputWindowClip> frame) => new Offer { Priority = 1, Open = frame.Clip.Open };
}

[TlKind(Accepts = KindEntries.Pulses)]
public struct Harm
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Health health) => health.Value -= total;
}

[TlKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
public struct Sound
{
    public static void Apply(in Cue cue, ref Heard heard)
    {
        heard.Count++;
        heard.Sum += cue.Sound * 31 + cue.Effect * 7 + cue.Socket;
        heard.Shake += cue.Shake;
    }
}

[TimelineSystemMember(typeof(Presentation))]
public struct CueTrack : ITlTrack<CueClip>
{
    [Pulse(typeof(Sound), On = ClipEvent.Start)]
    public static Cue Raise(in TlFrame<CueClip> frame) => frame.Clip.Cue;
}

[TimelineSystem]
public ref partial struct Movement
{
    public Span<Body> Body;
}

[TimelineSystem]
public ref partial struct Combat
{
    public Span<Weapon> Weapon;
    public Span<Guarded> Guarded;
    public Span<Combo> Combo;
}

[TimelineSystem]
public ref partial struct Vitals
{
    public Span<Health> Health;
    public Span<Boons> Boons;
    public Span<Purse> Purse;
}

[TimelineSystem]
public ref partial struct Presentation
{
    public Span<Animated> Animated;
    public Span<Glow> Glow;
    public Span<Heard> Heard;
}

#else

[TlKind]
public struct Drive
{
    public static void Combine(ref float3 total, in float3 next) => total += next;
    public static void Apply(in float3 total, ref Body body) => body.Drive = total;
    public static void Idle(ref Body body) => body.Drive = default;
}

[TlKind]
public struct Strike
{
    public static void Combine(ref Blow total, in Blow next) { if (next.Priority >= total.Priority) total = next; }
    public static void Apply(in Blow blow, ref Weapon weapon) => weapon.Blow = blow;
    public static void Idle(ref Weapon weapon) => weapon.Blow = default;
}

[TlKind]
public struct Guard
{
    public static void Combine(ref int total, in int next) => total |= next;
    public static void Apply(in int total, ref Guarded state) => state.Flags = total;
    public static void Idle(ref Guarded state) => state.Flags = 0;
}

[TlKind]
public struct Shine
{
    public static void Combine(ref float total, in float next) => total += next;
    public static void Apply(in float total, ref Glow glow) => glow.Value = total;
    public static void Idle(ref Glow glow) => glow.Value = 0f;
}

[TlKind(Accepts = KindEntries.Both, GamePulses = 8)]
public struct Harm
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Health health) => health.Value -= total;
}

public struct HarmOverTimeTrack : ITlTrack<HarmOverTimeClip>
{
    [Feeds(typeof(Harm))]
    public static int Tick(in TlFrame<HarmOverTimeClip> frame) => frame.Clip.Every > 0 && frame.WithinClip % frame.Clip.Every == 0 ? frame.Direction * frame.Clip.Amount : 0;
}

[TlKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
public struct Footstep
{
    public static void Apply(in ushort sound, ref Heard heard)
    {
        heard.Count++;
        heard.Sum += sound * 31;
    }
}

public struct FootMarkers : IMarker<FootMarker>
{
    [Pulse(typeof(Footstep), On = ClipEvent.Marker)]
    public static ushort Step(in MarkerFrame<FootMarker> marker) => marker.Marker.Sound;
}

public struct CueTrack : ITlTrack<CueClip>
{
    public static void OnClipStart(in TlFrame<CueClip> frame, ref Events<Cue> cues)
    {
        if (frame.Direction > 0) cues.Raise(frame.Clip.Cue);
    }
}

public struct InputWindowTrack : ITlTrack<InputWindowClip>
{
    public static void ExecuteActive(in TlFrame<InputWindowClip> frame, ref Events<Openings> windows)
    {
        if (frame.Direction > 0 && !frame.Has(FrameFlags.Synthetic) && !frame.Has(FrameFlags.Interrupted)) windows.Raise(frame.Clip.Open);
    }
}

#endif

}
