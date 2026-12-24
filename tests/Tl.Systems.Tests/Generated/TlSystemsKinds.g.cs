using __PF = Tl.PlaybackFlags;
using __FF = Tl.FrameFlags;
using __Store = Tl.KindStore;
using __KEF = Tl.KindEntryFlags;
using __Unsafe = System.Runtime.CompilerServices.Unsafe;
namespace TlSystems
{
internal sealed class TlCompiled_Kinds { }
internal static unsafe class TlSystem_Kinds_global__KindGame_Movement
{
internal static readonly (ulong, ulong, int, int, string, string)[] Shapes = new (ulong, ulong, int, int, string, string)[] { (13549270800185741411UL, 7002029791269941243UL, sizeof(global::KindGame.ChillTrack), sizeof(global::KindGame.ChillClip), "KindGame.ChillTrack", "KindGame.ChillClip"), (13756092712169899253UL, 3903301657UL, 0, 0, "KindGame.StepMarker", ""), (14068976065496153043UL, 14543757462694588411UL, sizeof(global::KindGame.ArcTrack), sizeof(global::KindGame.ArcClip), "KindGame.ArcTrack", "KindGame.ArcClip"), (14738931399888711613UL, 16764552964031967227UL, sizeof(global::KindGame.StatTrack), sizeof(global::KindGame.StatClip), "KindGame.StatTrack", "KindGame.StatClip"), (2290808817844024295UL, 16388435007109656571UL, sizeof(global::KindGame.WalkTrack), sizeof(global::KindGame.WalkClip), "KindGame.WalkTrack", "KindGame.WalkClip"), (9471004114350699255UL, 16715528978954776571UL, sizeof(global::KindGame.FlameTrack), sizeof(global::KindGame.FlameClip), "KindGame.FlameTrack", "KindGame.FlameClip") };
internal static void Frame_0(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindGame.StatTrack track, out global::KindGame.StatClip clip, out Tl.Frame<global::KindGame.StatTrack, global::KindGame.StatClip> frame)
{
track = *(global::KindGame.StatTrack*)trackPtr;
clip = *(global::KindGame.StatClip*)firstPtr;
if (secondPtr != null)
{
global::KindGame.StatClip __second = *(global::KindGame.StatClip*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindGame.StatTrack, global::KindGame.StatClip>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_1(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindGame.FlameTrack track, out global::KindGame.FlameClip clip, out Tl.Frame<global::KindGame.FlameTrack, global::KindGame.FlameClip> frame)
{
track = *(global::KindGame.FlameTrack*)trackPtr;
clip = *(global::KindGame.FlameClip*)firstPtr;
if (secondPtr != null)
{
global::KindGame.FlameClip __second = *(global::KindGame.FlameClip*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindGame.FlameTrack, global::KindGame.FlameClip>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
static Tl.Frame<global::KindGame.FlameTrack, global::KindGame.FlameClip> Cue_1(Tl.KindCue* cue, ushort tick, global::KindGame.FlameClip* room)
{
var first = (global::KindGame.FlameClip*)(cue->Row + sizeof(global::KindGame.FlameTrack)); var within = (ushort)(tick - cue->Start);
if (cue->Blends)
{
var track = *(global::KindGame.FlameTrack*)cue->Row; var clip = *first;
{
global::KindGame.FlameClip __second = *(global::KindGame.FlameClip*)(first + 1);
track.Blend(in clip, in __second, cue->Blend, out clip);
}
*room = clip; first = room;
}
var __flags = (cue->Direction < 0 ? __FF.Reverse : __FF.None) | __FF.None;
if (within == 0) __flags |= __FF.ClipStart;
if (within == (ushort)(cue->Length - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(cue->Duration - 1)) __flags |= __FF.TimelineEnd;
return new Tl.Frame<global::KindGame.FlameTrack, global::KindGame.FlameClip>(in *(global::KindGame.FlameTrack*)cue->Row, in *first, tick, cue->Length, within, cue->Track, __flags);
}
internal static void Frame_2(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindGame.ChillTrack track, out global::KindGame.ChillClip clip, out Tl.Frame<global::KindGame.ChillTrack, global::KindGame.ChillClip> frame)
{
track = *(global::KindGame.ChillTrack*)trackPtr;
clip = *(global::KindGame.ChillClip*)firstPtr;
if (secondPtr != null)
{
global::KindGame.ChillClip __second = *(global::KindGame.ChillClip*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindGame.ChillTrack, global::KindGame.ChillClip>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_3(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindGame.ArcTrack track, out global::KindGame.ArcClip clip, out Tl.Frame<global::KindGame.ArcTrack, global::KindGame.ArcClip> frame)
{
track = *(global::KindGame.ArcTrack*)trackPtr;
clip = *(global::KindGame.ArcClip*)firstPtr;
if (secondPtr != null)
{
global::KindGame.ArcClip __second = *(global::KindGame.ArcClip*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindGame.ArcTrack, global::KindGame.ArcClip>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
static Tl.Frame<global::KindGame.ArcTrack, global::KindGame.ArcClip> Cue_3(Tl.KindCue* cue, ushort tick, global::KindGame.ArcClip* room)
{
var first = (global::KindGame.ArcClip*)(cue->Row + sizeof(global::KindGame.ArcTrack)); var within = (ushort)(tick - cue->Start);
if (cue->Blends)
{
var track = *(global::KindGame.ArcTrack*)cue->Row; var clip = *first;
{
global::KindGame.ArcClip __second = *(global::KindGame.ArcClip*)(first + 1);
track.Blend(in clip, in __second, cue->Blend, out clip);
}
*room = clip; first = room;
}
var __flags = (cue->Direction < 0 ? __FF.Reverse : __FF.None) | __FF.None;
if (within == 0) __flags |= __FF.ClipStart;
if (within == (ushort)(cue->Length - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(cue->Duration - 1)) __flags |= __FF.TimelineEnd;
return new Tl.Frame<global::KindGame.ArcTrack, global::KindGame.ArcClip>(in *(global::KindGame.ArcTrack*)cue->Row, in *first, tick, cue->Length, within, cue->Track, __flags);
}
internal static void Frame_5(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindGame.WalkTrack track, out global::KindGame.WalkClip clip, out Tl.Frame<global::KindGame.WalkTrack, global::KindGame.WalkClip> frame)
{
track = *(global::KindGame.WalkTrack*)trackPtr;
clip = *(global::KindGame.WalkClip*)firstPtr;
if (secondPtr != null)
{
global::KindGame.WalkClip __second = *(global::KindGame.WalkClip*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindGame.WalkTrack, global::KindGame.WalkClip>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
static Tl.Frame<global::KindGame.WalkTrack, global::KindGame.WalkClip> Cue_5(Tl.KindCue* cue, ushort tick, global::KindGame.WalkClip* room)
{
var first = (global::KindGame.WalkClip*)(cue->Row + sizeof(global::KindGame.WalkTrack)); var within = (ushort)(tick - cue->Start);
if (cue->Blends)
{
var track = *(global::KindGame.WalkTrack*)cue->Row; var clip = *first;
{
global::KindGame.WalkClip __second = *(global::KindGame.WalkClip*)(first + 1);
track.Blend(in clip, in __second, cue->Blend, out clip);
}
*room = clip; first = room;
}
var __flags = (cue->Direction < 0 ? __FF.Reverse : __FF.None) | __FF.None;
if (within == 0) __flags |= __FF.ClipStart;
if (within == (ushort)(cue->Length - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(cue->Duration - 1)) __flags |= __FF.TimelineEnd;
return new Tl.Frame<global::KindGame.WalkTrack, global::KindGame.WalkClip>(in *(global::KindGame.WalkTrack*)cue->Row, in *first, tick, cue->Length, within, cue->Track, __flags);
}
internal static void Run(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward, global::KindGame.Motion* __c0, global::KindGame.WalkStat* __c1, global::KindGame.JumpPower* __c2, global::KindGame.Stamina* __c3, global::KindGame.Heat* __c4, int __n)
{
var __ks = players.Kinds;
if (__ks != null)
{
Kinds(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, 0, 2147483647);
__ks.ClearPulseHits(__ks.IndexOf("KindGame.Chill"), __n);
__ks.ClearPulseHits(__ks.IndexOf("KindGame.StatChange"), __n);
}
}
internal static void Kinds(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::KindGame.Motion* __c0, global::KindGame.WalkStat* __c1, global::KindGame.JumpPower* __c2, global::KindGame.Stamina* __c3, global::KindGame.Heat* __c4, int __n, int __firstWord, int __endWord)
{
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindGame.Burn"))) Kind_0_Bound(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord); else Kind_0(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindGame.Chill"))) Kind_1_Bound(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord); else Kind_1(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindGame.Lift"))) Kind_2_Bound(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord); else Kind_2(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindGame.Locomotion"))) Kind_3_Bound(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord); else Kind_3(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindGame.StatChange"))) Kind_4_Bound(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord); else Kind_4(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord);
}
internal static void Kind_0(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::KindGame.Motion* __c0, global::KindGame.WalkStat* __c1, global::KindGame.JumpPower* __c2, global::KindGame.Stamina* __c3, global::KindGame.Heat* __c4, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_0Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord); else Kind_0Walk<byte>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord); }
static void Kind_0Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::KindGame.Motion* __c0, global::KindGame.WalkStat* __c1, global::KindGame.JumpPower* __c2, global::KindGame.Stamina* __c3, global::KindGame.Heat* __c4, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindGame.Burn", sizeof(float), "@Effects\nKindGame.Flame.Evaluate:0", 0, out var __me, true);
var __kid = __ks.IndexOf("KindGame.Burn");
var __kt = __ks.Table(__kid);
if (__kt != null && __routes != null)
{
if (__firstWord < 0) __firstWord = 0;
if (__endWord > __kt->Words) __endWord = __kt->Words;
if (__firstWord > __endWord) __firstWord = __endWord;
var __stride = __kt->Stride;
var __score = __ks.Score;
var __pl = __ks.Playing;
var __whole = __ks.RowsAreEntities(__kid);
var __lst = __ks.ListedOf(__kid);
var __kfill = new KindFill { Store = __ks }; var __kv = __ks.SpanValues(__kid, __me, ref __kfill);
if (__kv != null && __kv->Mixed) { var __lf = default(KindSpans_0); __ks.List<float, KindSpans_0>(__kid, __me, false, ref __lf); }
if (!__ks.HasLanes(__kid)) Lanes_0(__ks, __kid);
var __ls = sizeof(TCrossing) > 1 && __ks.HasLists(__kid); var __hc = false; var __need = __ls || __hc ? __ks.PackLanes(1ul << __kid) : 0; var __room = stackalloc byte[__ls || __hc ? __ks.PackRecord + 64 : 64]; __room += -(long)__room & 63; var __pa = __ks.PackedOf(-1);
for (var __kw = __firstWord; __kw < __endWord; __kw++)
{
var __kb = __kt->Enabled[__kw] & (__whole ? __kt->Active[__kw] | __lst[__kw] | __pl[__kw] : ~0ul);
var __gp = __ls ? __pa[__kw] : 0ul; var __bw = 0ul; ulong __g0 = 0, __g1 = 0, __g2 = 0, __d1 = 0; Tl.KindLists __l0 = default, __l1 = default; var __deepened = false;
if (sizeof(TCrossing) > 1 && (__gp | __bw) != 0)
{
var __totals = __ks.PackTotals(__kw, __need, __room);
if (__gp != 0) { __g0 = __ks.ListRows(__kid, 0, __kw, __totals) & __gp; __g1 = __ks.ListRows(__kid, 1, __kw, __totals) & __gp; __d1 = __ks.PulseRows(__kid, __kw, __gp); __l0 = __ks.ListsOf(__kid, 0, __kw); __l1 = __ks.ListsOf(__kid, 1, __kw); }
var __whose = __gp | __bw;
__kb = __kb & (~__whose | __kt->Active[__kw]) | (__g0 | __g1 | __g2 | __ks.DeepRows(__kw) & __whose) & __kt->Enabled[__kw];
}
while (__kb != 0)
{
var __bit = __Store.TrailingZeros(__kb); var __row = (__kw << 6) + __bit;
__kb &= __kb - 1;
var __e = __kt->Entity[__row];
if (__e >= __n) continue;
var __own = sizeof(TCrossing) > 1 && ((__gp | __bw) >> __bit & 1) != 0;
var __len = (int)__kt->Length[__row];
byte* __data = __kt->Data(__row);
if (!__own && __pview.IsDense(__e)) players.Settle(__e);
var __run = __pview.RunOf(__e); var __cnt = __pview.SlotCountOf(__e);
var __smp = sizeof(TCrossing) > 1 ? __ks.SamplesOf(__e) : 0;
var __copies = __smp == 0 ? null : __ks.CrossingsOf(__e);
var __pulses = 0;
var __listed = __own && ((__g0 | __g2) >> __bit & 1) != 0;
var __sk = __smp == 0 ? 1 : Tl.KindRules.Depth(__copies, __smp);
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
var __sj = __batch.Substep;
float __total = default;
var __has = false;
if (sizeof(TCrossing) > 1 && __own)
{
if (__batch.Substep >= 0)
{
var __level = __batch.Substep;
if (((__level != 0 ? ~0ul : __g0) >> __bit & 1) != 0)
{
if (__level != 0) __l0 = __ks.ListsOf(__kid, 0, __kw, __level); else if (__deepened) __l0 = __ks.ListsOf(__kid, 0, __kw);
for (var __i = 0; __i < __cnt; __i++)
{
var __at = __l0.Of(__bit, __i, out var __c);
for (var __x = (float*)__at; __c > 0; __c--, __x++) { if (__has) global::KindGame.Burn.Combine(ref __total, in __x[0]); else { __total = __x[0]; __has = true; } }
}
}
__deepened |= __level != 0;
}
}
else if (__sj >= 0)
{
var __mix = false;
if (__kv != null)
{
for (var __q = 0; __q < __cnt + __smp; __q++)
{
var __sample = __q < __smp; var __i = __sample ? __copies[__q].Slot : __q - __smp;
var __pb = __sample ? __copies[__q].AsPlayback() : __run[__i];
if (__pb.Timeline == 0 || !Tl.KindScore.Listed(__pb.Flags)) continue;
var __vr = __kv->RowOf(__pb.Timeline, __pb.Tick);
if (__vr == null) continue;
if (!__sample) { __listed = true; if (__sj != 0 || __pb.Rate != 0) continue; }
else if (__copies[__q].Substep != __sj) continue;
if ((__pb.Flags & __PF.Paused) != 0) continue;
var __bk = forward ? (__pb.Flags & __PF.Reverse) != 0 : (__pb.Flags & __PF.Reverse) == 0;
if ((*(uint*)__vr >> __kv->Shift & (__bk ? 4u : 2u)) == 0) continue;
ref readonly var __sv = ref *(float*)(__vr + (__bk ? __kv->Back : __kv->Front));
if (__has && (*(uint*)__vr >> __kv->Shift & 1) == 0) { __mix = true; __has = false; break; }
if (__has) global::KindGame.Burn.Combine(ref __total, in __sv);
else { __total = __sv; __has = true; }
}
}
else __mix = true; if (__mix)
{
for (var __q = 0; __q < __cnt + __smp; __q++)
{
var __sample = __q < __smp; var __i = __sample ? __copies[__q].Slot : __q - __smp;
var __pb = __sample ? __copies[__q].AsPlayback() : __run[__i];
if (__pb.Timeline == 0 || !Tl.KindScore.Listed(__pb.Flags)) continue;
var __cell = __score.CellOf(__pb.Timeline, __pb.Tick, __kid);
if (__cell < 0) continue; var __f = __score.Start[__cell]; var __end = __score.Start[__cell + 1]; if (__f == __end) continue;
if (!__sample) { __listed = true; if (__sj != 0 || __pb.Rate != 0) continue; }
else if (__copies[__q].Substep != __sj) continue;
if ((__pb.Flags & __PF.Paused) != 0) continue;
var __tl = Tl.LibraryViewReader.GetTimeline(in __view, new Tl.TimelineId(__pb.Timeline));
ushort __tick = __pb.Tick;
var __backward = forward ? (__pb.Flags & __PF.Reverse) != 0 : (__pb.Flags & __PF.Reverse) == 0;
for (; __f < __end; __f++)
{
var __sp = __score.Spans + __f;
var __r = __routes[__sp->Ordinal];
if ((__r >> 8) != __me) continue;
var __def = __sp->Step;
if (__def == null) continue;
var __kflags = __FF.None;
if (__backward) __kflags |= __FF.Reverse;
if (Tl.KindScore.Synthetic(__pb.Flags, __tick, __def, __backward)) __kflags |= __FF.Synthetic;
if (__tick == 0) __kflags |= __FF.TimelineStart;
if (__tick == (ushort)(__tl->Duration - 1)) __kflags |= __FF.TimelineEnd;
var __ok = false;
float __v = default;
switch (__r & 0xff)
{
case 0:
{
byte* __row1 = (byte*)__def->FrameRow;
byte* __first1 = __row1 + sizeof(global::KindGame.FlameTrack);
byte* __second1 = __def->FactorSpan == 0 ? null : __first1 + sizeof(global::KindGame.FlameClip);
float __blend1 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len1 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within1 = (ushort)(__tick - __def->WindowStart);
sbyte __dir1 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_1(__row1, __first1, __second1, __blend1, __tick, __len1, __within1, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir1, __kflags, out var __t1, out var __cc1, out var __f1);
__v = global::KindGame.Flame.Evaluate(in __f1);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindGame.Burn.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
}
}
}
for (var __j = 0; __j < __len; __j++)
{
var __en = (Tl.KindEntry*)(__data + (nuint)__j * (nuint)__stride);
if (__kt->KindOf(__en) != __kid) continue;
if ((__deferred | __smp) != 0)
{
if ((__en->Flags & __KEF.Deferred) != 0) { if (!__batch.Includes(__kt->Provenance(__row, __j))) continue; }
else if (__batch.Substep != (__smp != 0 && (__en->Flags & __KEF.HasProvenance) != 0 ? __kt->Provenance(__row, __j).Substep : 0)) continue;
}
float __v = default;
__pulses++;
if (__en->Timeline == 0 || (__en->Flags & __KEF.Ready) != 0)
{
__v = __Unsafe.ReadUnaligned<float>((byte*)__en + 12);
__en->Flags &= ~__KEF.Ready;
}
else
{
var __r = __routes[__en->Feeder];
if ((__r >> 8) != __me) continue;
var __prov = __kt->Provenance(__row, __j);
var __tl = Tl.LibraryViewReader.GetTimeline(in __view, new Tl.TimelineId(__en->Timeline)); var __tick = __prov.Tick;
var __backward = __prov.Direction < 0;
var __kflags = __FF.None;
if (__backward) __kflags |= __FF.Reverse;
if ((__en->Flags & __KEF.Synthetic) != 0) __kflags |= __FF.Synthetic;
if ((__en->Flags & __KEF.Interrupted) != 0) __kflags |= __FF.Interrupted;
if (__tick == 0) __kflags |= __FF.TimelineStart;
if (__tick == (ushort)(__tl->Duration - 1)) __kflags |= __FF.TimelineEnd;
var __ok = false;
if (!__ok) continue;
}
if (__has) global::KindGame.Burn.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindGame.Burn.Apply(in __total, ref __c4[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__smp != 0 || __pulses != 0)
{
var __kept = 0;
for (var __j = 0; __j < __len; __j++)
{
var __q = (Tl.KindEntry*)(__data + (nuint)__j * (nuint)__stride);
if (__kt->KindOf(__q) == __kid) { if ((__q->Flags & __KEF.Deferred) != 0) __kt->Deferred[__row]--; continue; }
if (__kept != __j) __kt->CopyEntry(__row, __j, __kept);
__kept++;
}
__len = __kept;
if (__kept == 0) __kt->Clear(__row); else __kt->Length[__row] = (ushort)__kept;
}
}
}
}
}
}
internal static void Kind_0_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::KindGame.Motion* __c0, global::KindGame.WalkStat* __c1, global::KindGame.JumpPower* __c2, global::KindGame.Stamina* __c3, global::KindGame.Heat* __c4, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_0_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord); else Kind_0_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord); }
static void Kind_0_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::KindGame.Motion* __c0, global::KindGame.WalkStat* __c1, global::KindGame.JumpPower* __c2, global::KindGame.Stamina* __c3, global::KindGame.Heat* __c4, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindGame.Burn", sizeof(float), "@Effects\nKindGame.Flame.Evaluate:0", 0, out var __me, true);
var __kid = __ks.IndexOf("KindGame.Burn");
var __kt = __ks.Table(__kid);
if (__kt != null && __routes != null)
{
if (__firstWord < 0) __firstWord = 0;
if (__endWord > __kt->Words) __endWord = __kt->Words;
if (__firstWord > __endWord) __firstWord = __endWord;
var __stride = __kt->Stride;
var __score = __ks.Score;
var __pl = __ks.Playing;
var __whole = __ks.RowsAreEntities(__kid);
var __lst = __ks.ListedOf(__kid);
var __kfill = new KindFill { Store = __ks }; var __kv = __ks.SpanValues(__kid, __me, ref __kfill);
if (__kv != null && __kv->Mixed) { var __lf = default(KindSpans_0); __ks.List<float, KindSpans_0>(__kid, __me, false, ref __lf); }
if (!__ks.HasLanes(__kid)) Lanes_0(__ks, __kid);
var __ls = sizeof(TCrossing) > 1 && __ks.HasLists(__kid); var __hc = sizeof(TCrossing) > 1 && __ks.HasCues(__kid); var __need = __ls || __hc ? __ks.PackLanes(1ul << __kid) : 0; var __room = stackalloc byte[__ls || __hc ? __ks.PackRecord + 64 : 64]; __room += -(long)__room & 63; var __pa = __ks.PackedOf(-1);
var __ph = players.Params.Header; var __fed = __ks.FedByParams(__kid);
for (var __kw = __firstWord; __kw < __endWord; __kw++)
{
var __kb = __kt->Enabled[__kw] & (__whole ? __kt->Active[__kw] | __lst[__kw] | __pl[__kw] : ~0ul);
var __gp = __ls ? __pa[__kw] : 0ul; var __bw = 0ul; ulong __g0 = 0, __g1 = 0, __g2 = 0, __d1 = 0; Tl.KindLists __l0 = default, __l1 = default, __l2 = default; var __deepened = false;
if (__fed && (uint)__kw < (uint)(__ph->Count + 63 >> 6)) { __gp &= ~__ph->Words[__kw]; if (__hc) __bw = __pa[__kw] & __ph->Words[__kw]; }
if (sizeof(TCrossing) > 1 && (__gp | __bw) != 0)
{
var __totals = __ks.PackTotals(__kw, __need, __room);
if (__gp != 0) { __g0 = __ks.ListRows(__kid, 0, __kw, __totals) & __gp; __g1 = __ks.ListRows(__kid, 1, __kw, __totals) & __gp; __d1 = __ks.PulseRows(__kid, __kw, __gp); __l0 = __ks.ListsOf(__kid, 0, __kw); __l1 = __ks.ListsOf(__kid, 1, __kw); }
if (__bw != 0) { __g2 = __ks.ListRows(__kid, 2, __kw, __totals) & __bw; __l2 = __ks.ListsOf(__kid, 2, __kw); }
var __whose = __gp | __bw;
__kb = __kb & (~__whose | __kt->Active[__kw]) | (__g0 | __g1 | __g2 | __ks.DeepRows(__kw) & __whose) & __kt->Enabled[__kw];
}
while (__kb != 0)
{
var __bit = __Store.TrailingZeros(__kb); var __row = (__kw << 6) + __bit;
__kb &= __kb - 1;
var __e = __kt->Entity[__row];
if (__e >= __n) continue;
var __own = sizeof(TCrossing) > 1 && ((__gp | __bw) >> __bit & 1) != 0;
var __len = (int)__kt->Length[__row];
byte* __data = __kt->Data(__row);
if (!__own && __pview.IsDense(__e)) players.Settle(__e);
var __run = __pview.RunOf(__e); var __cnt = __pview.SlotCountOf(__e);
var __smp = sizeof(TCrossing) > 1 ? __ks.SamplesOf(__e) : 0;
var __copies = __smp == 0 ? null : __ks.CrossingsOf(__e);
var __pulses = 0;
var __listed = __own && ((__g0 | __g2) >> __bit & 1) != 0;
var __sk = __smp == 0 ? 1 : Tl.KindRules.Depth(__copies, __smp);
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
var __sj = __batch.Substep;
float __total = default;
var __has = false;
if (sizeof(TCrossing) > 1 && __own)
{
if (__batch.Substep >= 0)
{
var __level = __batch.Substep;
if ((__bw >> __bit & 1) == 0 && ((__level != 0 ? ~0ul : __g0) >> __bit & 1) != 0)
{
if (__level != 0) __l0 = __ks.ListsOf(__kid, 0, __kw, __level); else if (__deepened) __l0 = __ks.ListsOf(__kid, 0, __kw);
for (var __i = 0; __i < __cnt; __i++)
{
var __at = __l0.Of(__bit, __i, out var __c);
for (var __x = (float*)__at; __c > 0; __c--, __x++) { if (__has) global::KindGame.Burn.Combine(ref __total, in __x[0]); else { __total = __x[0]; __has = true; } }
}
}
if ((__bw >> __bit & 1) != 0 && ((__level != 0 ? ~0ul : __g2) >> __bit & 1) != 0)
{
if (__level != 0) __l2 = __ks.ListsOf(__kid, 2, __kw, __level); else if (__deepened) __l2 = __ks.ListsOf(__kid, 2, __kw);
for (var __i = 0; __i < __cnt; __i++)
{
var __at = __l2.Of(__bit, __i, out var __c);
if (__c == 0) continue; var __tick = __l2.TickOf(__bit, __i);
for (var __cue = (Tl.KindCue*)__at; __c > 0; __c--, __cue++)
{
float __v = default; var __r = (int)__cue->Case; var __ok = false;
switch (__r & 0xff)
{
case 0:
{
global::KindGame.FlameClip __cc1;
global::KindGame.FlameTrack __t1; global::KindGame.FlameClip __pf1, __ps1; Tl.Frame<global::KindGame.FlameTrack, global::KindGame.FlameClip> __f1;
if ((__cue->First | __cue->Second) == 0) __f1 = Cue_1(__cue, __tick, &__cc1);
else
{
var __first = players.Params.Copy(__cue->Row + sizeof(global::KindGame.FlameTrack), (byte*)&__pf1, sizeof(global::KindGame.FlameClip), __cue->Binds, __cue->First, __e); var __second = __cue->Blends ? players.Params.Copy(__cue->Row + sizeof(global::KindGame.FlameTrack) + sizeof(global::KindGame.FlameClip), (byte*)&__ps1, sizeof(global::KindGame.FlameClip), __cue->Binds, __cue->Second, __e) : null;
Frame_1(__cue->Row, __first, __second, __cue->Blend, __tick, __cue->Length, (ushort)(__tick - __cue->Start), __cue->Track, __cue->Duration, __cue->Direction, __FF.None, out __t1, out __cc1, out __f1);
}
__v = global::KindGame.Flame.Evaluate(in __f1);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindGame.Burn.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
}
}
__deepened |= __level != 0;
}
}
else if (__sj >= 0)
{
var __mix = false;
if (__kv != null && (!__fed || (uint)__e >= (uint)__ph->Count || __ph->Layouts[__e] == 0))
{
for (var __q = 0; __q < __cnt + __smp; __q++)
{
var __sample = __q < __smp; var __i = __sample ? __copies[__q].Slot : __q - __smp;
var __pb = __sample ? __copies[__q].AsPlayback() : __run[__i];
if (__pb.Timeline == 0 || !Tl.KindScore.Listed(__pb.Flags)) continue;
var __vr = __kv->RowOf(__pb.Timeline, __pb.Tick);
if (__vr == null) continue;
if (!__sample) { __listed = true; if (__sj != 0 || __pb.Rate != 0) continue; }
else if (__copies[__q].Substep != __sj) continue;
if ((__pb.Flags & __PF.Paused) != 0) continue;
var __bk = forward ? (__pb.Flags & __PF.Reverse) != 0 : (__pb.Flags & __PF.Reverse) == 0;
if ((*(uint*)__vr >> __kv->Shift & (__bk ? 4u : 2u)) == 0) continue;
ref readonly var __sv = ref *(float*)(__vr + (__bk ? __kv->Back : __kv->Front));
if (__has && (*(uint*)__vr >> __kv->Shift & 1) == 0) { __mix = true; __has = false; break; }
if (__has) global::KindGame.Burn.Combine(ref __total, in __sv);
else { __total = __sv; __has = true; }
}
}
else __mix = true; if (__mix)
{
for (var __q = 0; __q < __cnt + __smp; __q++)
{
var __sample = __q < __smp; var __i = __sample ? __copies[__q].Slot : __q - __smp;
var __pb = __sample ? __copies[__q].AsPlayback() : __run[__i];
if (__pb.Timeline == 0 || !Tl.KindScore.Listed(__pb.Flags)) continue;
var __cell = __score.CellOf(__pb.Timeline, __pb.Tick, __kid);
if (__cell < 0) continue; var __f = __score.Start[__cell]; var __end = __score.Start[__cell + 1]; if (__f == __end) continue;
if (!__sample) { __listed = true; if (__sj != 0 || __pb.Rate != 0) continue; }
else if (__copies[__q].Substep != __sj) continue;
if ((__pb.Flags & __PF.Paused) != 0) continue;
var __tl = Tl.LibraryViewReader.GetTimeline(in __view, new Tl.TimelineId(__pb.Timeline));
ushort __tick = __pb.Tick;
var __backward = forward ? (__pb.Flags & __PF.Reverse) != 0 : (__pb.Flags & __PF.Reverse) == 0;
for (; __f < __end; __f++)
{
var __sp = __score.Spans + __f;
var __r = __routes[__sp->Ordinal];
if ((__r >> 8) != __me) continue;
var __def = __sp->Step;
if (__def == null) continue;
var __kflags = __FF.None;
if (__backward) __kflags |= __FF.Reverse;
if (Tl.KindScore.Synthetic(__pb.Flags, __tick, __def, __backward)) __kflags |= __FF.Synthetic;
if (__tick == 0) __kflags |= __FF.TimelineStart;
if (__tick == (ushort)(__tl->Duration - 1)) __kflags |= __FF.TimelineEnd;
var __ok = false;
float __v = default;
switch (__r & 0xff)
{
case 0:
{
byte* __row1 = (byte*)__def->FrameRow;
byte* __first1 = __row1 + sizeof(global::KindGame.FlameTrack);
byte* __second1 = __def->FactorSpan == 0 ? null : __first1 + sizeof(global::KindGame.FlameClip);
float __blend1 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len1 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within1 = (ushort)(__tick - __def->WindowStart);
sbyte __dir1 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindGame.FlameClip __pf1, __ps1;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first1 = players.Params.Copy(__first1, (byte*)&__pf1, sizeof(global::KindGame.FlameClip), __tl->Binds, __def->FirstBind, __e); if (__second1 != null) __second1 = players.Params.Copy(__second1, (byte*)&__ps1, sizeof(global::KindGame.FlameClip), __tl->Binds, __def->SecondBind, __e); }
Frame_1(__row1, __first1, __second1, __blend1, __tick, __len1, __within1, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir1, __kflags, out var __t1, out var __cc1, out var __f1);
__v = global::KindGame.Flame.Evaluate(in __f1);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindGame.Burn.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
}
}
}
for (var __j = 0; __j < __len; __j++)
{
var __en = (Tl.KindEntry*)(__data + (nuint)__j * (nuint)__stride);
if (__kt->KindOf(__en) != __kid) continue;
if ((__deferred | __smp) != 0)
{
if ((__en->Flags & __KEF.Deferred) != 0) { if (!__batch.Includes(__kt->Provenance(__row, __j))) continue; }
else if (__batch.Substep != (__smp != 0 && (__en->Flags & __KEF.HasProvenance) != 0 ? __kt->Provenance(__row, __j).Substep : 0)) continue;
}
float __v = default;
__pulses++;
if (__en->Timeline == 0 || (__en->Flags & __KEF.Ready) != 0)
{
__v = __Unsafe.ReadUnaligned<float>((byte*)__en + 12);
__en->Flags &= ~__KEF.Ready;
}
else
{
var __r = __routes[__en->Feeder];
if ((__r >> 8) != __me) continue;
var __prov = __kt->Provenance(__row, __j);
var __tl = Tl.LibraryViewReader.GetTimeline(in __view, new Tl.TimelineId(__en->Timeline)); var __tick = __prov.Tick;
var __backward = __prov.Direction < 0;
var __kflags = __FF.None;
if (__backward) __kflags |= __FF.Reverse;
if ((__en->Flags & __KEF.Synthetic) != 0) __kflags |= __FF.Synthetic;
if ((__en->Flags & __KEF.Interrupted) != 0) __kflags |= __FF.Interrupted;
if (__tick == 0) __kflags |= __FF.TimelineStart;
if (__tick == (ushort)(__tl->Duration - 1)) __kflags |= __FF.TimelineEnd;
var __ok = false;
if (!__ok) continue;
}
if (__has) global::KindGame.Burn.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindGame.Burn.Apply(in __total, ref __c4[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__smp != 0 || __pulses != 0)
{
var __kept = 0;
for (var __j = 0; __j < __len; __j++)
{
var __q = (Tl.KindEntry*)(__data + (nuint)__j * (nuint)__stride);
if (__kt->KindOf(__q) == __kid) { if ((__q->Flags & __KEF.Deferred) != 0) __kt->Deferred[__row]--; continue; }
if (__kept != __j) __kt->CopyEntry(__row, __j, __kept);
__kept++;
}
__len = __kept;
if (__kept == 0) __kt->Clear(__row); else __kt->Length[__row] = (ushort)__kept;
}
}
}
}
}
}
internal struct KindSpans_0 : Tl.IKindSpanValues<float>
{
public bool Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out float __v)
{
__v = default;
var __kflags = __FF.None;
if (__backward) __kflags |= __FF.Reverse;
if (__tick == 0) __kflags |= __FF.TimelineStart;
if (__tick == (ushort)(__tl->Duration - 1)) __kflags |= __FF.TimelineEnd;
var __ok = false;
switch (__r & 0xff)
{
case 0:
{
byte* __row1 = (byte*)__def->FrameRow;
byte* __first1 = __row1 + sizeof(global::KindGame.FlameTrack);
byte* __second1 = __def->FactorSpan == 0 ? null : __first1 + sizeof(global::KindGame.FlameClip);
float __blend1 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len1 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within1 = (ushort)(__tick - __def->WindowStart);
sbyte __dir1 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_1(__row1, __first1, __second1, __blend1, __tick, __len1, __within1, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir1, __kflags, out var __t1, out var __cc1, out var __f1);
__v = global::KindGame.Flame.Evaluate(in __f1);
__ok = true;
break;
}
}
if (!__ok) return false;
return true;
}
public void Combine(ref float total, in float next) => global::KindGame.Burn.Combine(ref total, in next);
}
static void Lanes_0(__Store __ks, int __kid) { var __l = new Tl.KindLanes(0, false, sizeof(float)) { Lists = 1, Idles = false }; __ks.AddLanes(__kid, __l, false); }
internal static void Kind_1(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::KindGame.Motion* __c0, global::KindGame.WalkStat* __c1, global::KindGame.JumpPower* __c2, global::KindGame.Stamina* __c3, global::KindGame.Heat* __c4, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_1Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord); else Kind_1Walk<byte>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord); }
static void Kind_1Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::KindGame.Motion* __c0, global::KindGame.WalkStat* __c1, global::KindGame.JumpPower* __c2, global::KindGame.Stamina* __c3, global::KindGame.Heat* __c4, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindGame.Chill", sizeof(int), "@Effects\nKindGame.Frost.Start:1", 0, out var __me, true);
var __kid = __ks.IndexOf("KindGame.Chill");
var __kt = __ks.Table(__kid);
if (__kt != null && __routes != null)
{
if (__firstWord < 0) __firstWord = 0;
if (__endWord > __kt->Words) __endWord = __kt->Words;
if (__firstWord > __endWord) __firstWord = __endWord;
var __stride = __kt->Stride;
var __lst = __ks.ListedOf(__kid);
var __lp = new KindPulses_1(); __ks.List<int, KindPulses_1>(__kid, __me, true, ref __lp);
if (!__ks.HasLanes(__kid)) Lanes_1(__ks, __kid);
var __ls = sizeof(TCrossing) > 1 && __ks.HasLists(__kid); var __hc = false; var __need = __ls || __hc ? __ks.PackLanes(1ul << __kid) : 0; var __room = stackalloc byte[__ls || __hc ? __ks.PackRecord + 64 : 64]; __room += -(long)__room & 63; var __pa = __ks.PackedOf(-1);
for (var __kw = __firstWord; __kw < __endWord; __kw++)
{
for (var __d = __kt->Active[__kw] & ~__kt->Enabled[__kw]; __d != 0; __d &= __d - 1)
{
var __row = (__kw << 6) + __Store.TrailingZeros(__d); var __e = __kt->Entity[__row]; if (__e >= __n) continue;
var __len = (int)__kt->Length[__row]; var __data = __kt->Data(__row);
var __kept = 0;
for (var __j = 0; __j < __len; __j++)
{
var __q = (Tl.KindEntry*)(__data + (nuint)__j * (nuint)__stride);
if (__q->Timeline != 0 && (__q->Flags & (__KEF.Pulse | __KEF.Span)) == __KEF.Pulse && __kt->KindOf(__q) == __kid) { if ((__q->Flags & __KEF.Deferred) != 0) __kt->Deferred[__row]--; continue; }
if (__kept != __j) __kt->CopyEntry(__row, __j, __kept);
__kept++;
}
__len = __kept;
if (__kept == 0) __kt->Clear(__row); else __kt->Length[__row] = (ushort)__kept;
}
var __kb = __kt->Enabled[__kw] & __kt->Active[__kw];
var __gp = __ls ? __pa[__kw] : 0ul; var __bw = 0ul; ulong __g0 = 0, __g1 = 0, __g2 = 0, __d1 = 0; Tl.KindLists __l0 = default, __l1 = default; var __deepened = false;
if (sizeof(TCrossing) > 1 && (__gp | __bw) != 0)
{
var __totals = __ks.PackTotals(__kw, __need, __room);
if (__gp != 0) { __g0 = __ks.ListRows(__kid, 0, __kw, __totals) & __gp; __g1 = __ks.ListRows(__kid, 1, __kw, __totals) & __gp; __d1 = __ks.PulseRows(__kid, __kw, __gp); __l0 = __ks.ListsOf(__kid, 0, __kw); __l1 = __ks.ListsOf(__kid, 1, __kw); }
var __whose = __gp | __bw;
__kb = __kb & (~__whose | __kt->Active[__kw]) | (__g0 | __g1 | __g2 | __ks.DeepRows(__kw) & __whose) & __kt->Enabled[__kw];
}
while (__kb != 0)
{
var __bit = __Store.TrailingZeros(__kb); var __row = (__kw << 6) + __bit;
__kb &= __kb - 1;
var __e = __kt->Entity[__row];
if (__e >= __n) continue;
var __own = sizeof(TCrossing) > 1 && ((__gp | __bw) >> __bit & 1) != 0;
var __len = (int)__kt->Length[__row];
byte* __data = __kt->Data(__row);
var __run = __pview.RunOf(__e); var __cnt = __pview.SlotCountOf(__e);
var __smp = sizeof(TCrossing) > 1 ? __ks.SamplesOf(__e) : 0;
var __copies = __smp == 0 ? null : __ks.CrossingsOf(__e);
var __pulses = 0;
var __sk = __smp == 0 ? 1 : Tl.KindRules.Depth(__copies, __smp);
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
int __total = default;
var __has = false;
if (sizeof(TCrossing) > 1 && __own)
{
if (__batch.Substep >= 0)
{
var __level = __batch.Substep;
if (((__level != 0 ? __d1 : __g1) >> __bit & 1) != 0)
{
if (__level != 0) __l1 = __ks.ListsOf(__kid, 1, __kw, __level); else if (__deepened) __l1 = __ks.ListsOf(__kid, 1, __kw);
for (var __i = 0; __i < __cnt; __i++)
{
var __at = __l1.Of(__bit, __i, out var __c);
for (var __x = (int*)__at; __c > 0; __c--, __x++) { if (__has) global::KindGame.Chill.Combine(ref __total, in __x[0]); else { __total = __x[0]; __has = true; } }
}
}
__deepened |= __level != 0;
}
}
for (var __j = 0; __j < __len; __j++)
{
var __en = (Tl.KindEntry*)(__data + (nuint)__j * (nuint)__stride);
if (__kt->KindOf(__en) != __kid) continue;
if ((__deferred | __smp) != 0)
{
if ((__en->Flags & __KEF.Deferred) != 0) { if (!__batch.Includes(__kt->Provenance(__row, __j))) continue; }
else if (__batch.Substep != (__smp != 0 && (__en->Flags & __KEF.HasProvenance) != 0 ? __kt->Provenance(__row, __j).Substep : 0)) continue;
}
int __v = default;
__pulses++;
if (__en->Timeline == 0 || (__en->Flags & __KEF.Ready) != 0)
{
__v = __Unsafe.ReadUnaligned<int>((byte*)__en + 12);
__en->Flags &= ~__KEF.Ready;
}
else
{
var __r = __routes[__en->Feeder];
if ((__r >> 8) != __me) continue;
var __prov = __kt->Provenance(__row, __j);
var __tl = Tl.LibraryViewReader.GetTimeline(in __view, new Tl.TimelineId(__en->Timeline)); var __tick = __prov.Tick;
var __backward = __prov.Direction < 0;
var __kflags = __FF.None;
if (__backward) __kflags |= __FF.Reverse;
if ((__en->Flags & __KEF.Synthetic) != 0) __kflags |= __FF.Synthetic;
if ((__en->Flags & __KEF.Interrupted) != 0) __kflags |= __FF.Interrupted;
if (__tick == 0) __kflags |= __FF.TimelineStart;
if (__tick == (ushort)(__tl->Duration - 1)) __kflags |= __FF.TimelineEnd;
var __ok = false;
switch (__r & 0xff)
{
case 0:
{
var __def = __ks.StepOf(__en->Timeline, __en->Step, __tick);
if (__def == null || __tick < __def->WindowStart || __tick >= __def->WindowEnd) break;
byte* __row2 = (byte*)__def->FrameRow;
byte* __first2 = __row2 + sizeof(global::KindGame.ChillTrack);
byte* __second2 = __def->FactorSpan == 0 ? null : __first2 + sizeof(global::KindGame.ChillClip);
float __blend2 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len2 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within2 = (ushort)(__tick - __def->WindowStart);
sbyte __dir2 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_2(__row2, __first2, __second2, __blend2, __tick, __len2, __within2, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir2, __kflags, out var __t2, out var __cc2, out var __f2);
__v = global::KindGame.Frost.Start(in __f2);
__ok = true;
break;
}
}
if (!__ok) continue;
}
if (__has) global::KindGame.Chill.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindGame.Chill.Apply(in __total, ref __c3[__e]);
}
__lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__smp != 0 || __pulses != 0)
{
var __kept = 0;
for (var __j = 0; __j < __len; __j++)
{
var __q = (Tl.KindEntry*)(__data + (nuint)__j * (nuint)__stride);
if (__kt->KindOf(__q) == __kid) { if ((__q->Flags & __KEF.Deferred) != 0) __kt->Deferred[__row]--; continue; }
if (__kept != __j) __kt->CopyEntry(__row, __j, __kept);
__kept++;
}
__len = __kept;
if (__kept == 0) __kt->Clear(__row); else __kt->Length[__row] = (ushort)__kept;
}
}
}
}
}
}
internal static void Kind_1_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::KindGame.Motion* __c0, global::KindGame.WalkStat* __c1, global::KindGame.JumpPower* __c2, global::KindGame.Stamina* __c3, global::KindGame.Heat* __c4, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_1_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord); else Kind_1_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord); }
static void Kind_1_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::KindGame.Motion* __c0, global::KindGame.WalkStat* __c1, global::KindGame.JumpPower* __c2, global::KindGame.Stamina* __c3, global::KindGame.Heat* __c4, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindGame.Chill", sizeof(int), "@Effects\nKindGame.Frost.Start:1", 0, out var __me, true);
var __kid = __ks.IndexOf("KindGame.Chill");
var __kt = __ks.Table(__kid);
if (__kt != null && __routes != null)
{
if (__firstWord < 0) __firstWord = 0;
if (__endWord > __kt->Words) __endWord = __kt->Words;
if (__firstWord > __endWord) __firstWord = __endWord;
var __stride = __kt->Stride;
var __lst = __ks.ListedOf(__kid);
var __lp = new KindPulses_1(); __ks.List<int, KindPulses_1>(__kid, __me, true, ref __lp);
if (!__ks.HasLanes(__kid)) Lanes_1(__ks, __kid);
var __ls = sizeof(TCrossing) > 1 && __ks.HasLists(__kid); var __hc = false; var __need = __ls || __hc ? __ks.PackLanes(1ul << __kid) : 0; var __room = stackalloc byte[__ls || __hc ? __ks.PackRecord + 64 : 64]; __room += -(long)__room & 63; var __pa = __ks.PackedOf(-1);
var __ph = players.Params.Header; var __fed = __ks.FedByParams(__kid);
for (var __kw = __firstWord; __kw < __endWord; __kw++)
{
for (var __d = __kt->Active[__kw] & ~__kt->Enabled[__kw]; __d != 0; __d &= __d - 1)
{
var __row = (__kw << 6) + __Store.TrailingZeros(__d); var __e = __kt->Entity[__row]; if (__e >= __n) continue;
var __len = (int)__kt->Length[__row]; var __data = __kt->Data(__row);
var __kept = 0;
for (var __j = 0; __j < __len; __j++)
{
var __q = (Tl.KindEntry*)(__data + (nuint)__j * (nuint)__stride);
if (__q->Timeline != 0 && (__q->Flags & (__KEF.Pulse | __KEF.Span)) == __KEF.Pulse && __kt->KindOf(__q) == __kid) { if ((__q->Flags & __KEF.Deferred) != 0) __kt->Deferred[__row]--; continue; }
if (__kept != __j) __kt->CopyEntry(__row, __j, __kept);
__kept++;
}
__len = __kept;
if (__kept == 0) __kt->Clear(__row); else __kt->Length[__row] = (ushort)__kept;
}
var __kb = __kt->Enabled[__kw] & __kt->Active[__kw];
var __gp = __ls ? __pa[__kw] : 0ul; var __bw = 0ul; ulong __g0 = 0, __g1 = 0, __g2 = 0, __d1 = 0; Tl.KindLists __l0 = default, __l1 = default; var __deepened = false;
if (__fed && (uint)__kw < (uint)(__ph->Count + 63 >> 6)) { __gp &= ~__ph->Words[__kw]; if (__hc) __bw = __pa[__kw] & __ph->Words[__kw]; }
if (sizeof(TCrossing) > 1 && (__gp | __bw) != 0)
{
var __totals = __ks.PackTotals(__kw, __need, __room);
if (__gp != 0) { __g0 = __ks.ListRows(__kid, 0, __kw, __totals) & __gp; __g1 = __ks.ListRows(__kid, 1, __kw, __totals) & __gp; __d1 = __ks.PulseRows(__kid, __kw, __gp); __l0 = __ks.ListsOf(__kid, 0, __kw); __l1 = __ks.ListsOf(__kid, 1, __kw); }
var __whose = __gp | __bw;
__kb = __kb & (~__whose | __kt->Active[__kw]) | (__g0 | __g1 | __g2 | __ks.DeepRows(__kw) & __whose) & __kt->Enabled[__kw];
}
while (__kb != 0)
{
var __bit = __Store.TrailingZeros(__kb); var __row = (__kw << 6) + __bit;
__kb &= __kb - 1;
var __e = __kt->Entity[__row];
if (__e >= __n) continue;
var __own = sizeof(TCrossing) > 1 && ((__gp | __bw) >> __bit & 1) != 0;
var __len = (int)__kt->Length[__row];
byte* __data = __kt->Data(__row);
var __run = __pview.RunOf(__e); var __cnt = __pview.SlotCountOf(__e);
var __smp = sizeof(TCrossing) > 1 ? __ks.SamplesOf(__e) : 0;
var __copies = __smp == 0 ? null : __ks.CrossingsOf(__e);
var __pulses = 0;
var __sk = __smp == 0 ? 1 : Tl.KindRules.Depth(__copies, __smp);
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
int __total = default;
var __has = false;
if (sizeof(TCrossing) > 1 && __own)
{
if (__batch.Substep >= 0)
{
var __level = __batch.Substep;
if ((__bw >> __bit & 1) == 0 && ((__level != 0 ? __d1 : __g1) >> __bit & 1) != 0)
{
if (__level != 0) __l1 = __ks.ListsOf(__kid, 1, __kw, __level); else if (__deepened) __l1 = __ks.ListsOf(__kid, 1, __kw);
for (var __i = 0; __i < __cnt; __i++)
{
var __at = __l1.Of(__bit, __i, out var __c);
for (var __x = (int*)__at; __c > 0; __c--, __x++) { if (__has) global::KindGame.Chill.Combine(ref __total, in __x[0]); else { __total = __x[0]; __has = true; } }
}
}
__deepened |= __level != 0;
}
}
for (var __j = 0; __j < __len; __j++)
{
var __en = (Tl.KindEntry*)(__data + (nuint)__j * (nuint)__stride);
if (__kt->KindOf(__en) != __kid) continue;
if ((__deferred | __smp) != 0)
{
if ((__en->Flags & __KEF.Deferred) != 0) { if (!__batch.Includes(__kt->Provenance(__row, __j))) continue; }
else if (__batch.Substep != (__smp != 0 && (__en->Flags & __KEF.HasProvenance) != 0 ? __kt->Provenance(__row, __j).Substep : 0)) continue;
}
int __v = default;
__pulses++;
if (__en->Timeline == 0 || (__en->Flags & __KEF.Ready) != 0)
{
__v = __Unsafe.ReadUnaligned<int>((byte*)__en + 12);
__en->Flags &= ~__KEF.Ready;
}
else
{
var __r = __routes[__en->Feeder];
if ((__r >> 8) != __me) continue;
var __prov = __kt->Provenance(__row, __j);
var __tl = Tl.LibraryViewReader.GetTimeline(in __view, new Tl.TimelineId(__en->Timeline)); var __tick = __prov.Tick;
var __backward = __prov.Direction < 0;
var __kflags = __FF.None;
if (__backward) __kflags |= __FF.Reverse;
if ((__en->Flags & __KEF.Synthetic) != 0) __kflags |= __FF.Synthetic;
if ((__en->Flags & __KEF.Interrupted) != 0) __kflags |= __FF.Interrupted;
if (__tick == 0) __kflags |= __FF.TimelineStart;
if (__tick == (ushort)(__tl->Duration - 1)) __kflags |= __FF.TimelineEnd;
var __ok = false;
switch (__r & 0xff)
{
case 0:
{
var __def = __ks.StepOf(__en->Timeline, __en->Step, __tick);
if (__def == null || __tick < __def->WindowStart || __tick >= __def->WindowEnd) break;
byte* __row2 = (byte*)__def->FrameRow;
byte* __first2 = __row2 + sizeof(global::KindGame.ChillTrack);
byte* __second2 = __def->FactorSpan == 0 ? null : __first2 + sizeof(global::KindGame.ChillClip);
float __blend2 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len2 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within2 = (ushort)(__tick - __def->WindowStart);
sbyte __dir2 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindGame.ChillClip __pf2, __ps2;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first2 = players.Params.Copy(__first2, (byte*)&__pf2, sizeof(global::KindGame.ChillClip), __tl->Binds, __def->FirstBind, __e); if (__second2 != null) __second2 = players.Params.Copy(__second2, (byte*)&__ps2, sizeof(global::KindGame.ChillClip), __tl->Binds, __def->SecondBind, __e); }
Frame_2(__row2, __first2, __second2, __blend2, __tick, __len2, __within2, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir2, __kflags, out var __t2, out var __cc2, out var __f2);
__v = global::KindGame.Frost.Start(in __f2);
__ok = true;
break;
}
}
if (!__ok) continue;
}
if (__has) global::KindGame.Chill.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindGame.Chill.Apply(in __total, ref __c3[__e]);
}
__lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__smp != 0 || __pulses != 0)
{
var __kept = 0;
for (var __j = 0; __j < __len; __j++)
{
var __q = (Tl.KindEntry*)(__data + (nuint)__j * (nuint)__stride);
if (__kt->KindOf(__q) == __kid) { if ((__q->Flags & __KEF.Deferred) != 0) __kt->Deferred[__row]--; continue; }
if (__kept != __j) __kt->CopyEntry(__row, __j, __kept);
__kept++;
}
__len = __kept;
if (__kept == 0) __kt->Clear(__row); else __kt->Length[__row] = (ushort)__kept;
}
}
}
}
}
}
internal struct KindPulses_1 : Tl.IKindSpanValues<int>
{
public bool Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out int __v)
{
__v = default;
if (__tick < __def->WindowStart || __tick >= __def->WindowEnd) return false;
var __kflags = __FF.None;
if (__backward) __kflags |= __FF.Reverse;
if (__tick == 0) __kflags |= __FF.TimelineStart;
if (__tick == (ushort)(__tl->Duration - 1)) __kflags |= __FF.TimelineEnd;
var __ok = false;
switch (__r & 0xff)
{
case 0:
{
byte* __row2 = (byte*)__def->FrameRow;
byte* __first2 = __row2 + sizeof(global::KindGame.ChillTrack);
byte* __second2 = __def->FactorSpan == 0 ? null : __first2 + sizeof(global::KindGame.ChillClip);
float __blend2 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len2 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within2 = (ushort)(__tick - __def->WindowStart);
sbyte __dir2 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_2(__row2, __first2, __second2, __blend2, __tick, __len2, __within2, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir2, __kflags, out var __t2, out var __cc2, out var __f2);
__v = global::KindGame.Frost.Start(in __f2);
__ok = true;
break;
}
}
if (!__ok) return false;
return true;
}
public void Combine(ref int total, in int next) { }
}
static void Lanes_1(__Store __ks, int __kid) { var __l = new Tl.KindLanes(0, true, sizeof(int)) { Lists = 4, Idles = false }; __ks.AddLanes(__kid, __l, false); }
internal static void Kind_2(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::KindGame.Motion* __c0, global::KindGame.WalkStat* __c1, global::KindGame.JumpPower* __c2, global::KindGame.Stamina* __c3, global::KindGame.Heat* __c4, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_2Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord); else Kind_2Walk<byte>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord); }
static void Kind_2Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::KindGame.Motion* __c0, global::KindGame.WalkStat* __c1, global::KindGame.JumpPower* __c2, global::KindGame.Stamina* __c3, global::KindGame.Heat* __c4, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindGame.Lift", sizeof(float), "KindGame.Jump.Evaluate:0", 0, out var __me, true);
var __kid = __ks.IndexOf("KindGame.Lift");
var __kt = __ks.Table(__kid);
if (__kt != null && __routes != null)
{
if (__firstWord < 0) __firstWord = 0;
if (__endWord > __kt->Words) __endWord = __kt->Words;
if (__firstWord > __endWord) __firstWord = __endWord;
var __stride = __kt->Stride;
var __score = __ks.Score;
var __pl = __ks.Playing;
var __whole = __ks.RowsAreEntities(__kid);
var __lst = __ks.ListedOf(__kid);
if (!__ks.HasLanes(__kid)) Lanes_2(__ks, __kid);
var __ls = sizeof(TCrossing) > 1 && __ks.HasLists(__kid); var __hc = false; var __need = __ls || __hc ? __ks.PackLanes(1ul << __kid) : 0; var __room = stackalloc byte[__ls || __hc ? __ks.PackRecord + 64 : 64]; __room += -(long)__room & 63; var __pa = __ks.PackedOf(-1);
for (var __kw = __firstWord; __kw < __endWord; __kw++)
{
var __kb = __kt->Enabled[__kw] & (__whole ? __kt->Active[__kw] | __lst[__kw] | __pl[__kw] : ~0ul);
var __gp = __ls ? __pa[__kw] : 0ul; var __bw = 0ul; ulong __g0 = 0, __g1 = 0, __g2 = 0, __d1 = 0; Tl.KindLists __l0 = default, __l1 = default; var __deepened = false;
if (sizeof(TCrossing) > 1 && (__gp | __bw) != 0)
{
var __totals = __ks.PackTotals(__kw, __need, __room);
if (__gp != 0) { __g0 = __ks.ListRows(__kid, 0, __kw, __totals) & __gp; __g1 = __ks.ListRows(__kid, 1, __kw, __totals) & __gp; __d1 = __ks.PulseRows(__kid, __kw, __gp); __l0 = __ks.ListsOf(__kid, 0, __kw); __l1 = __ks.ListsOf(__kid, 1, __kw); }
var __whose = __gp | __bw;
__kb = __kb & (~__whose | __kt->Active[__kw]) | (__g0 | __g1 | __g2 | __ks.DeepRows(__kw) & __whose) & __kt->Enabled[__kw];
}
while (__kb != 0)
{
var __bit = __Store.TrailingZeros(__kb); var __row = (__kw << 6) + __bit;
__kb &= __kb - 1;
var __e = __kt->Entity[__row];
if (__e >= __n) continue;
var __own = sizeof(TCrossing) > 1 && ((__gp | __bw) >> __bit & 1) != 0;
var __len = (int)__kt->Length[__row];
byte* __data = __kt->Data(__row);
if (!__own && __pview.IsDense(__e)) players.Settle(__e);
var __run = __pview.RunOf(__e); var __cnt = __pview.SlotCountOf(__e);
var __smp = sizeof(TCrossing) > 1 ? __ks.SamplesOf(__e) : 0;
var __copies = __smp == 0 ? null : __ks.CrossingsOf(__e);
var __pulses = 0;
var __listed = __own && ((__g0 | __g2) >> __bit & 1) != 0;
var __sk = __smp == 0 ? 1 : Tl.KindRules.Depth(__copies, __smp);
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
var __sj = __batch.Substep;
float __total = default;
var __has = false;
if (sizeof(TCrossing) > 1 && __own)
{
if (__batch.Substep >= 0)
{
var __level = __batch.Substep;
if (((__level != 0 ? ~0ul : __g0) >> __bit & 1) != 0)
{
if (__level != 0) __l0 = __ks.ListsOf(__kid, 0, __kw, __level); else if (__deepened) __l0 = __ks.ListsOf(__kid, 0, __kw);
for (var __i = 0; __i < __cnt; __i++)
{
var __at = __l0.Of(__bit, __i, out var __c);
if (__c == 0) continue; var __tick = __l0.TickOf(__bit, __i);
for (var __cue = (Tl.KindCue*)__at; __c > 0; __c--, __cue++)
{
float __v = default; var __r = (int)__cue->Case; var __ok = false;
switch (__r & 0xff)
{
case 0:
{
global::KindGame.ArcClip __cc3;
var __f3 = Cue_3(__cue, __tick, &__cc3);
float __fd3_0 = default;
global::KindGame.Jump.Fold(in __f3, out __fd3_0);
__v = global::KindGame.Jump.Evaluate(in __fd3_0, in __c2[__e]);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindGame.Lift.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
}
}
__deepened |= __level != 0;
}
}
else if (__sj >= 0)
{
for (var __q = 0; __q < __cnt + __smp; __q++)
{
var __sample = __q < __smp; var __i = __sample ? __copies[__q].Slot : __q - __smp;
var __pb = __sample ? __copies[__q].AsPlayback() : __run[__i];
if (__pb.Timeline == 0 || !Tl.KindScore.Listed(__pb.Flags)) continue;
var __cell = __score.CellOf(__pb.Timeline, __pb.Tick, __kid);
if (__cell < 0) continue; var __f = __score.Start[__cell]; var __end = __score.Start[__cell + 1]; if (__f == __end) continue;
if (!__sample) { __listed = true; if (__sj != 0 || __pb.Rate != 0) continue; }
else if (__copies[__q].Substep != __sj) continue;
if ((__pb.Flags & __PF.Paused) != 0) continue;
var __tl = Tl.LibraryViewReader.GetTimeline(in __view, new Tl.TimelineId(__pb.Timeline));
ushort __tick = __pb.Tick;
var __backward = forward ? (__pb.Flags & __PF.Reverse) != 0 : (__pb.Flags & __PF.Reverse) == 0;
for (; __f < __end; __f++)
{
var __sp = __score.Spans + __f;
var __r = __routes[__sp->Ordinal];
if ((__r >> 8) != __me) continue;
var __def = __sp->Step;
if (__def == null) continue;
var __kflags = __FF.None;
if (__backward) __kflags |= __FF.Reverse;
if (Tl.KindScore.Synthetic(__pb.Flags, __tick, __def, __backward)) __kflags |= __FF.Synthetic;
if (__tick == 0) __kflags |= __FF.TimelineStart;
if (__tick == (ushort)(__tl->Duration - 1)) __kflags |= __FF.TimelineEnd;
var __ok = false;
float __v = default;
switch (__r & 0xff)
{
case 0:
{
byte* __row3 = (byte*)__def->FrameRow;
byte* __first3 = __row3 + sizeof(global::KindGame.ArcTrack);
byte* __second3 = __def->FactorSpan == 0 ? null : __first3 + sizeof(global::KindGame.ArcClip);
float __blend3 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len3 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within3 = (ushort)(__tick - __def->WindowStart);
sbyte __dir3 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_3(__row3, __first3, __second3, __blend3, __tick, __len3, __within3, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir3, __kflags, out var __t3, out var __cc3, out var __f3);
float __fd3_0 = default;
global::KindGame.Jump.Fold(in __f3, out __fd3_0);
__v = global::KindGame.Jump.Evaluate(in __fd3_0, in __c2[__e]);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindGame.Lift.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
}
}
for (var __j = 0; __j < __len; __j++)
{
var __en = (Tl.KindEntry*)(__data + (nuint)__j * (nuint)__stride);
if ((__deferred | __smp) != 0)
{
if ((__en->Flags & __KEF.Deferred) != 0) { if (!__batch.Includes(__kt->Provenance(__row, __j))) continue; }
else if (__batch.Substep != (__smp != 0 && (__en->Flags & __KEF.HasProvenance) != 0 ? __kt->Provenance(__row, __j).Substep : 0)) continue;
}
float __v = default;
__pulses++;
if (__en->Timeline == 0 || (__en->Flags & __KEF.Ready) != 0)
{
__v = __Unsafe.ReadUnaligned<float>((byte*)__en + 8);
__en->Flags &= ~__KEF.Ready;
}
else
{
var __r = __routes[__en->Feeder];
if ((__r >> 8) != __me) continue;
var __prov = __kt->Provenance(__row, __j);
var __tl = Tl.LibraryViewReader.GetTimeline(in __view, new Tl.TimelineId(__en->Timeline)); var __tick = __prov.Tick;
var __backward = __prov.Direction < 0;
var __kflags = __FF.None;
if (__backward) __kflags |= __FF.Reverse;
if ((__en->Flags & __KEF.Synthetic) != 0) __kflags |= __FF.Synthetic;
if ((__en->Flags & __KEF.Interrupted) != 0) __kflags |= __FF.Interrupted;
if (__tick == 0) __kflags |= __FF.TimelineStart;
if (__tick == (ushort)(__tl->Duration - 1)) __kflags |= __FF.TimelineEnd;
var __ok = false;
if (!__ok) continue;
}
if (__has) global::KindGame.Lift.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindGame.Lift.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_2_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::KindGame.Motion* __c0, global::KindGame.WalkStat* __c1, global::KindGame.JumpPower* __c2, global::KindGame.Stamina* __c3, global::KindGame.Heat* __c4, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_2_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord); else Kind_2_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord); }
static void Kind_2_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::KindGame.Motion* __c0, global::KindGame.WalkStat* __c1, global::KindGame.JumpPower* __c2, global::KindGame.Stamina* __c3, global::KindGame.Heat* __c4, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindGame.Lift", sizeof(float), "KindGame.Jump.Evaluate:0", 0, out var __me, true);
var __kid = __ks.IndexOf("KindGame.Lift");
var __kt = __ks.Table(__kid);
if (__kt != null && __routes != null)
{
if (__firstWord < 0) __firstWord = 0;
if (__endWord > __kt->Words) __endWord = __kt->Words;
if (__firstWord > __endWord) __firstWord = __endWord;
var __stride = __kt->Stride;
var __score = __ks.Score;
var __pl = __ks.Playing;
var __whole = __ks.RowsAreEntities(__kid);
var __lst = __ks.ListedOf(__kid);
if (!__ks.HasLanes(__kid)) Lanes_2(__ks, __kid);
var __ls = sizeof(TCrossing) > 1 && __ks.HasLists(__kid); var __hc = sizeof(TCrossing) > 1 && __ks.HasCues(__kid); var __need = __ls || __hc ? __ks.PackLanes(1ul << __kid) : 0; var __room = stackalloc byte[__ls || __hc ? __ks.PackRecord + 64 : 64]; __room += -(long)__room & 63; var __pa = __ks.PackedOf(-1);
var __ph = players.Params.Header; var __fed = __ks.FedByParams(__kid);
for (var __kw = __firstWord; __kw < __endWord; __kw++)
{
var __kb = __kt->Enabled[__kw] & (__whole ? __kt->Active[__kw] | __lst[__kw] | __pl[__kw] : ~0ul);
var __gp = __ls ? __pa[__kw] : 0ul; var __bw = 0ul; ulong __g0 = 0, __g1 = 0, __g2 = 0, __d1 = 0; Tl.KindLists __l0 = default, __l1 = default, __l2 = default; var __deepened = false;
if (__fed && (uint)__kw < (uint)(__ph->Count + 63 >> 6)) { __gp &= ~__ph->Words[__kw]; if (__hc) __bw = __pa[__kw] & __ph->Words[__kw]; }
if (sizeof(TCrossing) > 1 && (__gp | __bw) != 0)
{
var __totals = __ks.PackTotals(__kw, __need, __room);
if (__gp != 0) { __g0 = __ks.ListRows(__kid, 0, __kw, __totals) & __gp; __g1 = __ks.ListRows(__kid, 1, __kw, __totals) & __gp; __d1 = __ks.PulseRows(__kid, __kw, __gp); __l0 = __ks.ListsOf(__kid, 0, __kw); __l1 = __ks.ListsOf(__kid, 1, __kw); }
if (__bw != 0) { __g2 = __ks.ListRows(__kid, 2, __kw, __totals) & __bw; __l2 = __ks.ListsOf(__kid, 2, __kw); }
var __whose = __gp | __bw;
__kb = __kb & (~__whose | __kt->Active[__kw]) | (__g0 | __g1 | __g2 | __ks.DeepRows(__kw) & __whose) & __kt->Enabled[__kw];
}
while (__kb != 0)
{
var __bit = __Store.TrailingZeros(__kb); var __row = (__kw << 6) + __bit;
__kb &= __kb - 1;
var __e = __kt->Entity[__row];
if (__e >= __n) continue;
var __own = sizeof(TCrossing) > 1 && ((__gp | __bw) >> __bit & 1) != 0;
var __len = (int)__kt->Length[__row];
byte* __data = __kt->Data(__row);
if (!__own && __pview.IsDense(__e)) players.Settle(__e);
var __run = __pview.RunOf(__e); var __cnt = __pview.SlotCountOf(__e);
var __smp = sizeof(TCrossing) > 1 ? __ks.SamplesOf(__e) : 0;
var __copies = __smp == 0 ? null : __ks.CrossingsOf(__e);
var __pulses = 0;
var __listed = __own && ((__g0 | __g2) >> __bit & 1) != 0;
var __sk = __smp == 0 ? 1 : Tl.KindRules.Depth(__copies, __smp);
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
var __sj = __batch.Substep;
float __total = default;
var __has = false;
if (sizeof(TCrossing) > 1 && __own)
{
if (__batch.Substep >= 0)
{
var __level = __batch.Substep;
if ((__bw >> __bit & 1) == 0 && ((__level != 0 ? ~0ul : __g0) >> __bit & 1) != 0)
{
if (__level != 0) __l0 = __ks.ListsOf(__kid, 0, __kw, __level); else if (__deepened) __l0 = __ks.ListsOf(__kid, 0, __kw);
for (var __i = 0; __i < __cnt; __i++)
{
var __at = __l0.Of(__bit, __i, out var __c);
if (__c == 0) continue; var __tick = __l0.TickOf(__bit, __i);
for (var __cue = (Tl.KindCue*)__at; __c > 0; __c--, __cue++)
{
float __v = default; var __r = (int)__cue->Case; var __ok = false;
switch (__r & 0xff)
{
case 0:
{
global::KindGame.ArcClip __cc3;
var __f3 = Cue_3(__cue, __tick, &__cc3);
float __fd3_0 = default;
global::KindGame.Jump.Fold(in __f3, out __fd3_0);
__v = global::KindGame.Jump.Evaluate(in __fd3_0, in __c2[__e]);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindGame.Lift.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
}
}
if ((__bw >> __bit & 1) != 0 && ((__level != 0 ? ~0ul : __g2) >> __bit & 1) != 0)
{
if (__level != 0) __l2 = __ks.ListsOf(__kid, 2, __kw, __level); else if (__deepened) __l2 = __ks.ListsOf(__kid, 2, __kw);
for (var __i = 0; __i < __cnt; __i++)
{
var __at = __l2.Of(__bit, __i, out var __c);
if (__c == 0) continue; var __tick = __l2.TickOf(__bit, __i);
for (var __cue = (Tl.KindCue*)__at; __c > 0; __c--, __cue++)
{
float __v = default; var __r = (int)__cue->Case; var __ok = false;
switch (__r & 0xff)
{
case 0:
{
global::KindGame.ArcClip __cc3;
global::KindGame.ArcTrack __t3; global::KindGame.ArcClip __pf3, __ps3; Tl.Frame<global::KindGame.ArcTrack, global::KindGame.ArcClip> __f3;
if ((__cue->First | __cue->Second) == 0) __f3 = Cue_3(__cue, __tick, &__cc3);
else
{
var __first = players.Params.Copy(__cue->Row + sizeof(global::KindGame.ArcTrack), (byte*)&__pf3, sizeof(global::KindGame.ArcClip), __cue->Binds, __cue->First, __e); var __second = __cue->Blends ? players.Params.Copy(__cue->Row + sizeof(global::KindGame.ArcTrack) + sizeof(global::KindGame.ArcClip), (byte*)&__ps3, sizeof(global::KindGame.ArcClip), __cue->Binds, __cue->Second, __e) : null;
Frame_3(__cue->Row, __first, __second, __cue->Blend, __tick, __cue->Length, (ushort)(__tick - __cue->Start), __cue->Track, __cue->Duration, __cue->Direction, __FF.None, out __t3, out __cc3, out __f3);
}
float __fd3_0 = default;
global::KindGame.Jump.Fold(in __f3, out __fd3_0);
__v = global::KindGame.Jump.Evaluate(in __fd3_0, in __c2[__e]);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindGame.Lift.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
}
}
__deepened |= __level != 0;
}
}
else if (__sj >= 0)
{
for (var __q = 0; __q < __cnt + __smp; __q++)
{
var __sample = __q < __smp; var __i = __sample ? __copies[__q].Slot : __q - __smp;
var __pb = __sample ? __copies[__q].AsPlayback() : __run[__i];
if (__pb.Timeline == 0 || !Tl.KindScore.Listed(__pb.Flags)) continue;
var __cell = __score.CellOf(__pb.Timeline, __pb.Tick, __kid);
if (__cell < 0) continue; var __f = __score.Start[__cell]; var __end = __score.Start[__cell + 1]; if (__f == __end) continue;
if (!__sample) { __listed = true; if (__sj != 0 || __pb.Rate != 0) continue; }
else if (__copies[__q].Substep != __sj) continue;
if ((__pb.Flags & __PF.Paused) != 0) continue;
var __tl = Tl.LibraryViewReader.GetTimeline(in __view, new Tl.TimelineId(__pb.Timeline));
ushort __tick = __pb.Tick;
var __backward = forward ? (__pb.Flags & __PF.Reverse) != 0 : (__pb.Flags & __PF.Reverse) == 0;
for (; __f < __end; __f++)
{
var __sp = __score.Spans + __f;
var __r = __routes[__sp->Ordinal];
if ((__r >> 8) != __me) continue;
var __def = __sp->Step;
if (__def == null) continue;
var __kflags = __FF.None;
if (__backward) __kflags |= __FF.Reverse;
if (Tl.KindScore.Synthetic(__pb.Flags, __tick, __def, __backward)) __kflags |= __FF.Synthetic;
if (__tick == 0) __kflags |= __FF.TimelineStart;
if (__tick == (ushort)(__tl->Duration - 1)) __kflags |= __FF.TimelineEnd;
var __ok = false;
float __v = default;
switch (__r & 0xff)
{
case 0:
{
byte* __row3 = (byte*)__def->FrameRow;
byte* __first3 = __row3 + sizeof(global::KindGame.ArcTrack);
byte* __second3 = __def->FactorSpan == 0 ? null : __first3 + sizeof(global::KindGame.ArcClip);
float __blend3 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len3 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within3 = (ushort)(__tick - __def->WindowStart);
sbyte __dir3 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindGame.ArcClip __pf3, __ps3;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first3 = players.Params.Copy(__first3, (byte*)&__pf3, sizeof(global::KindGame.ArcClip), __tl->Binds, __def->FirstBind, __e); if (__second3 != null) __second3 = players.Params.Copy(__second3, (byte*)&__ps3, sizeof(global::KindGame.ArcClip), __tl->Binds, __def->SecondBind, __e); }
Frame_3(__row3, __first3, __second3, __blend3, __tick, __len3, __within3, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir3, __kflags, out var __t3, out var __cc3, out var __f3);
float __fd3_0 = default;
global::KindGame.Jump.Fold(in __f3, out __fd3_0);
__v = global::KindGame.Jump.Evaluate(in __fd3_0, in __c2[__e]);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindGame.Lift.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
}
}
for (var __j = 0; __j < __len; __j++)
{
var __en = (Tl.KindEntry*)(__data + (nuint)__j * (nuint)__stride);
if ((__deferred | __smp) != 0)
{
if ((__en->Flags & __KEF.Deferred) != 0) { if (!__batch.Includes(__kt->Provenance(__row, __j))) continue; }
else if (__batch.Substep != (__smp != 0 && (__en->Flags & __KEF.HasProvenance) != 0 ? __kt->Provenance(__row, __j).Substep : 0)) continue;
}
float __v = default;
__pulses++;
if (__en->Timeline == 0 || (__en->Flags & __KEF.Ready) != 0)
{
__v = __Unsafe.ReadUnaligned<float>((byte*)__en + 8);
__en->Flags &= ~__KEF.Ready;
}
else
{
var __r = __routes[__en->Feeder];
if ((__r >> 8) != __me) continue;
var __prov = __kt->Provenance(__row, __j);
var __tl = Tl.LibraryViewReader.GetTimeline(in __view, new Tl.TimelineId(__en->Timeline)); var __tick = __prov.Tick;
var __backward = __prov.Direction < 0;
var __kflags = __FF.None;
if (__backward) __kflags |= __FF.Reverse;
if ((__en->Flags & __KEF.Synthetic) != 0) __kflags |= __FF.Synthetic;
if ((__en->Flags & __KEF.Interrupted) != 0) __kflags |= __FF.Interrupted;
if (__tick == 0) __kflags |= __FF.TimelineStart;
if (__tick == (ushort)(__tl->Duration - 1)) __kflags |= __FF.TimelineEnd;
var __ok = false;
if (!__ok) continue;
}
if (__has) global::KindGame.Lift.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindGame.Lift.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
static void Lanes_2(__Store __ks, int __kid) { var __l = new Tl.KindLanes(0, false, sizeof(float)) { Lists = 2, Idles = false }; __ks.AddLanes(__kid, __l, false); }
internal static void Kind_3(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::KindGame.Motion* __c0, global::KindGame.WalkStat* __c1, global::KindGame.JumpPower* __c2, global::KindGame.Stamina* __c3, global::KindGame.Heat* __c4, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_3Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord); else Kind_3Walk<byte>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord); }
static void Kind_3Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::KindGame.Motion* __c0, global::KindGame.WalkStat* __c1, global::KindGame.JumpPower* __c2, global::KindGame.Stamina* __c3, global::KindGame.Heat* __c4, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindGame.Locomotion", sizeof(global::KindGame.Speed), "KindGame.Walk.Evaluate:0", 0, out var __me, true);
var __kid = __ks.IndexOf("KindGame.Locomotion");
var __kt = __ks.Table(__kid);
if (__kt != null && __routes != null)
{
if (__firstWord < 0) __firstWord = 0;
if (__endWord > __kt->Words) __endWord = __kt->Words;
if (__firstWord > __endWord) __firstWord = __endWord;
var __stride = __kt->Stride;
var __score = __ks.Score;
var __pl = __ks.Playing;
var __whole = __ks.RowsAreEntities(__kid);
var __lst = __ks.ListedOf(__kid);
if (!__ks.HasLanes(__kid)) Lanes_3(__ks, __kid);
var __ls = sizeof(TCrossing) > 1 && __ks.HasLists(__kid); var __hc = false; var __need = __ls || __hc ? __ks.PackLanes(1ul << __kid) : 0; var __room = stackalloc byte[__ls || __hc ? __ks.PackRecord + 64 : 64]; __room += -(long)__room & 63; var __pa = __ks.PackedOf(-1);
for (var __kw = __firstWord; __kw < __endWord; __kw++)
{
var __kb = __kt->Enabled[__kw] & (__whole ? __kt->Active[__kw] | __lst[__kw] | __pl[__kw] : ~0ul);
var __gp = __ls ? __pa[__kw] : 0ul; var __bw = 0ul; ulong __g0 = 0, __g1 = 0, __g2 = 0, __d1 = 0; Tl.KindLists __l0 = default, __l1 = default; var __deepened = false;
if (sizeof(TCrossing) > 1 && (__gp | __bw) != 0)
{
var __totals = __ks.PackTotals(__kw, __need, __room);
if (__gp != 0) { __g0 = __ks.ListRows(__kid, 0, __kw, __totals) & __gp; __g1 = __ks.ListRows(__kid, 1, __kw, __totals) & __gp; __d1 = __ks.PulseRows(__kid, __kw, __gp); __l0 = __ks.ListsOf(__kid, 0, __kw); __l1 = __ks.ListsOf(__kid, 1, __kw); }
var __whose = __gp | __bw;
__kb = __kb & (~__whose | __kt->Active[__kw]) | (__g0 | __g1 | __g2 | __ks.DeepRows(__kw) & __whose) & __kt->Enabled[__kw];
}
while (__kb != 0)
{
var __bit = __Store.TrailingZeros(__kb); var __row = (__kw << 6) + __bit;
__kb &= __kb - 1;
var __e = __kt->Entity[__row];
if (__e >= __n) continue;
var __own = sizeof(TCrossing) > 1 && ((__gp | __bw) >> __bit & 1) != 0;
var __len = (int)__kt->Length[__row];
byte* __data = __kt->Data(__row);
if (!__own && __pview.IsDense(__e)) players.Settle(__e);
var __run = __pview.RunOf(__e); var __cnt = __pview.SlotCountOf(__e);
var __smp = sizeof(TCrossing) > 1 ? __ks.SamplesOf(__e) : 0;
var __copies = __smp == 0 ? null : __ks.CrossingsOf(__e);
var __pulses = 0;
var __listed = __own && ((__g0 | __g2) >> __bit & 1) != 0;
var __sk = __smp == 0 ? 1 : Tl.KindRules.Depth(__copies, __smp);
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
var __sj = __batch.Substep;
global::KindGame.Speed __total = default;
var __has = false;
if (sizeof(TCrossing) > 1 && __own)
{
if (__batch.Substep >= 0)
{
var __level = __batch.Substep;
if (((__level != 0 ? ~0ul : __g0) >> __bit & 1) != 0)
{
if (__level != 0) __l0 = __ks.ListsOf(__kid, 0, __kw, __level); else if (__deepened) __l0 = __ks.ListsOf(__kid, 0, __kw);
for (var __i = 0; __i < __cnt; __i++)
{
var __at = __l0.Of(__bit, __i, out var __c);
if (__c == 0) continue; var __tick = __l0.TickOf(__bit, __i);
for (var __cue = (Tl.KindCue*)__at; __c > 0; __c--, __cue++)
{
global::KindGame.Speed __v = default; var __r = (int)__cue->Case; var __ok = false;
switch (__r & 0xff)
{
case 0:
{
global::KindGame.WalkClip __cc5;
var __f5 = Cue_5(__cue, __tick, &__cc5);
__v = global::KindGame.Walk.Evaluate(in __f5, in __c1[__e]);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindGame.Locomotion.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
}
}
__deepened |= __level != 0;
}
}
else if (__sj >= 0)
{
for (var __q = 0; __q < __cnt + __smp; __q++)
{
var __sample = __q < __smp; var __i = __sample ? __copies[__q].Slot : __q - __smp;
var __pb = __sample ? __copies[__q].AsPlayback() : __run[__i];
if (__pb.Timeline == 0 || !Tl.KindScore.Listed(__pb.Flags)) continue;
var __cell = __score.CellOf(__pb.Timeline, __pb.Tick, __kid);
if (__cell < 0) continue; var __f = __score.Start[__cell]; var __end = __score.Start[__cell + 1]; if (__f == __end) continue;
if (!__sample) { __listed = true; if (__sj != 0 || __pb.Rate != 0) continue; }
else if (__copies[__q].Substep != __sj) continue;
if ((__pb.Flags & __PF.Paused) != 0) continue;
var __tl = Tl.LibraryViewReader.GetTimeline(in __view, new Tl.TimelineId(__pb.Timeline));
ushort __tick = __pb.Tick;
var __backward = forward ? (__pb.Flags & __PF.Reverse) != 0 : (__pb.Flags & __PF.Reverse) == 0;
for (; __f < __end; __f++)
{
var __sp = __score.Spans + __f;
var __r = __routes[__sp->Ordinal];
if ((__r >> 8) != __me) continue;
var __def = __sp->Step;
if (__def == null) continue;
var __kflags = __FF.None;
if (__backward) __kflags |= __FF.Reverse;
if (Tl.KindScore.Synthetic(__pb.Flags, __tick, __def, __backward)) __kflags |= __FF.Synthetic;
if (__tick == 0) __kflags |= __FF.TimelineStart;
if (__tick == (ushort)(__tl->Duration - 1)) __kflags |= __FF.TimelineEnd;
var __ok = false;
global::KindGame.Speed __v = default;
switch (__r & 0xff)
{
case 0:
{
byte* __row5 = (byte*)__def->FrameRow;
byte* __first5 = __row5 + sizeof(global::KindGame.WalkTrack);
byte* __second5 = __def->FactorSpan == 0 ? null : __first5 + sizeof(global::KindGame.WalkClip);
float __blend5 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len5 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within5 = (ushort)(__tick - __def->WindowStart);
sbyte __dir5 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_5(__row5, __first5, __second5, __blend5, __tick, __len5, __within5, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir5, __kflags, out var __t5, out var __cc5, out var __f5);
__v = global::KindGame.Walk.Evaluate(in __f5, in __c1[__e]);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindGame.Locomotion.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
}
}
for (var __j = 0; __j < __len; __j++)
{
var __en = (Tl.KindEntry*)(__data + (nuint)__j * (nuint)__stride);
if ((__deferred | __smp) != 0)
{
if ((__en->Flags & __KEF.Deferred) != 0) { if (!__batch.Includes(__kt->Provenance(__row, __j))) continue; }
else if (__batch.Substep != (__smp != 0 && (__en->Flags & __KEF.HasProvenance) != 0 ? __kt->Provenance(__row, __j).Substep : 0)) continue;
}
global::KindGame.Speed __v = default;
__pulses++;
if (__en->Timeline == 0 || (__en->Flags & __KEF.Ready) != 0)
{
__v = __Unsafe.ReadUnaligned<global::KindGame.Speed>((byte*)__en + 8);
__en->Flags &= ~__KEF.Ready;
}
else
{
var __r = __routes[__en->Feeder];
if ((__r >> 8) != __me) continue;
var __prov = __kt->Provenance(__row, __j);
var __tl = Tl.LibraryViewReader.GetTimeline(in __view, new Tl.TimelineId(__en->Timeline)); var __tick = __prov.Tick;
var __backward = __prov.Direction < 0;
var __kflags = __FF.None;
if (__backward) __kflags |= __FF.Reverse;
if ((__en->Flags & __KEF.Synthetic) != 0) __kflags |= __FF.Synthetic;
if ((__en->Flags & __KEF.Interrupted) != 0) __kflags |= __FF.Interrupted;
if (__tick == 0) __kflags |= __FF.TimelineStart;
if (__tick == (ushort)(__tl->Duration - 1)) __kflags |= __FF.TimelineEnd;
var __ok = false;
if (!__ok) continue;
}
if (__has) global::KindGame.Locomotion.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindGame.Locomotion.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_3_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::KindGame.Motion* __c0, global::KindGame.WalkStat* __c1, global::KindGame.JumpPower* __c2, global::KindGame.Stamina* __c3, global::KindGame.Heat* __c4, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_3_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord); else Kind_3_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord); }
static void Kind_3_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::KindGame.Motion* __c0, global::KindGame.WalkStat* __c1, global::KindGame.JumpPower* __c2, global::KindGame.Stamina* __c3, global::KindGame.Heat* __c4, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindGame.Locomotion", sizeof(global::KindGame.Speed), "KindGame.Walk.Evaluate:0", 0, out var __me, true);
var __kid = __ks.IndexOf("KindGame.Locomotion");
var __kt = __ks.Table(__kid);
if (__kt != null && __routes != null)
{
if (__firstWord < 0) __firstWord = 0;
if (__endWord > __kt->Words) __endWord = __kt->Words;
if (__firstWord > __endWord) __firstWord = __endWord;
var __stride = __kt->Stride;
var __score = __ks.Score;
var __pl = __ks.Playing;
var __whole = __ks.RowsAreEntities(__kid);
var __lst = __ks.ListedOf(__kid);
if (!__ks.HasLanes(__kid)) Lanes_3(__ks, __kid);
var __ls = sizeof(TCrossing) > 1 && __ks.HasLists(__kid); var __hc = sizeof(TCrossing) > 1 && __ks.HasCues(__kid); var __need = __ls || __hc ? __ks.PackLanes(1ul << __kid) : 0; var __room = stackalloc byte[__ls || __hc ? __ks.PackRecord + 64 : 64]; __room += -(long)__room & 63; var __pa = __ks.PackedOf(-1);
var __ph = players.Params.Header; var __fed = __ks.FedByParams(__kid);
for (var __kw = __firstWord; __kw < __endWord; __kw++)
{
var __kb = __kt->Enabled[__kw] & (__whole ? __kt->Active[__kw] | __lst[__kw] | __pl[__kw] : ~0ul);
var __gp = __ls ? __pa[__kw] : 0ul; var __bw = 0ul; ulong __g0 = 0, __g1 = 0, __g2 = 0, __d1 = 0; Tl.KindLists __l0 = default, __l1 = default, __l2 = default; var __deepened = false;
if (__fed && (uint)__kw < (uint)(__ph->Count + 63 >> 6)) { __gp &= ~__ph->Words[__kw]; if (__hc) __bw = __pa[__kw] & __ph->Words[__kw]; }
if (sizeof(TCrossing) > 1 && (__gp | __bw) != 0)
{
var __totals = __ks.PackTotals(__kw, __need, __room);
if (__gp != 0) { __g0 = __ks.ListRows(__kid, 0, __kw, __totals) & __gp; __g1 = __ks.ListRows(__kid, 1, __kw, __totals) & __gp; __d1 = __ks.PulseRows(__kid, __kw, __gp); __l0 = __ks.ListsOf(__kid, 0, __kw); __l1 = __ks.ListsOf(__kid, 1, __kw); }
if (__bw != 0) { __g2 = __ks.ListRows(__kid, 2, __kw, __totals) & __bw; __l2 = __ks.ListsOf(__kid, 2, __kw); }
var __whose = __gp | __bw;
__kb = __kb & (~__whose | __kt->Active[__kw]) | (__g0 | __g1 | __g2 | __ks.DeepRows(__kw) & __whose) & __kt->Enabled[__kw];
}
while (__kb != 0)
{
var __bit = __Store.TrailingZeros(__kb); var __row = (__kw << 6) + __bit;
__kb &= __kb - 1;
var __e = __kt->Entity[__row];
if (__e >= __n) continue;
var __own = sizeof(TCrossing) > 1 && ((__gp | __bw) >> __bit & 1) != 0;
var __len = (int)__kt->Length[__row];
byte* __data = __kt->Data(__row);
if (!__own && __pview.IsDense(__e)) players.Settle(__e);
var __run = __pview.RunOf(__e); var __cnt = __pview.SlotCountOf(__e);
var __smp = sizeof(TCrossing) > 1 ? __ks.SamplesOf(__e) : 0;
var __copies = __smp == 0 ? null : __ks.CrossingsOf(__e);
var __pulses = 0;
var __listed = __own && ((__g0 | __g2) >> __bit & 1) != 0;
var __sk = __smp == 0 ? 1 : Tl.KindRules.Depth(__copies, __smp);
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
var __sj = __batch.Substep;
global::KindGame.Speed __total = default;
var __has = false;
if (sizeof(TCrossing) > 1 && __own)
{
if (__batch.Substep >= 0)
{
var __level = __batch.Substep;
if ((__bw >> __bit & 1) == 0 && ((__level != 0 ? ~0ul : __g0) >> __bit & 1) != 0)
{
if (__level != 0) __l0 = __ks.ListsOf(__kid, 0, __kw, __level); else if (__deepened) __l0 = __ks.ListsOf(__kid, 0, __kw);
for (var __i = 0; __i < __cnt; __i++)
{
var __at = __l0.Of(__bit, __i, out var __c);
if (__c == 0) continue; var __tick = __l0.TickOf(__bit, __i);
for (var __cue = (Tl.KindCue*)__at; __c > 0; __c--, __cue++)
{
global::KindGame.Speed __v = default; var __r = (int)__cue->Case; var __ok = false;
switch (__r & 0xff)
{
case 0:
{
global::KindGame.WalkClip __cc5;
var __f5 = Cue_5(__cue, __tick, &__cc5);
__v = global::KindGame.Walk.Evaluate(in __f5, in __c1[__e]);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindGame.Locomotion.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
}
}
if ((__bw >> __bit & 1) != 0 && ((__level != 0 ? ~0ul : __g2) >> __bit & 1) != 0)
{
if (__level != 0) __l2 = __ks.ListsOf(__kid, 2, __kw, __level); else if (__deepened) __l2 = __ks.ListsOf(__kid, 2, __kw);
for (var __i = 0; __i < __cnt; __i++)
{
var __at = __l2.Of(__bit, __i, out var __c);
if (__c == 0) continue; var __tick = __l2.TickOf(__bit, __i);
for (var __cue = (Tl.KindCue*)__at; __c > 0; __c--, __cue++)
{
global::KindGame.Speed __v = default; var __r = (int)__cue->Case; var __ok = false;
switch (__r & 0xff)
{
case 0:
{
global::KindGame.WalkClip __cc5;
global::KindGame.WalkTrack __t5; global::KindGame.WalkClip __pf5, __ps5; Tl.Frame<global::KindGame.WalkTrack, global::KindGame.WalkClip> __f5;
if ((__cue->First | __cue->Second) == 0) __f5 = Cue_5(__cue, __tick, &__cc5);
else
{
var __first = players.Params.Copy(__cue->Row + sizeof(global::KindGame.WalkTrack), (byte*)&__pf5, sizeof(global::KindGame.WalkClip), __cue->Binds, __cue->First, __e); var __second = __cue->Blends ? players.Params.Copy(__cue->Row + sizeof(global::KindGame.WalkTrack) + sizeof(global::KindGame.WalkClip), (byte*)&__ps5, sizeof(global::KindGame.WalkClip), __cue->Binds, __cue->Second, __e) : null;
Frame_5(__cue->Row, __first, __second, __cue->Blend, __tick, __cue->Length, (ushort)(__tick - __cue->Start), __cue->Track, __cue->Duration, __cue->Direction, __FF.None, out __t5, out __cc5, out __f5);
}
__v = global::KindGame.Walk.Evaluate(in __f5, in __c1[__e]);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindGame.Locomotion.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
}
}
__deepened |= __level != 0;
}
}
else if (__sj >= 0)
{
for (var __q = 0; __q < __cnt + __smp; __q++)
{
var __sample = __q < __smp; var __i = __sample ? __copies[__q].Slot : __q - __smp;
var __pb = __sample ? __copies[__q].AsPlayback() : __run[__i];
if (__pb.Timeline == 0 || !Tl.KindScore.Listed(__pb.Flags)) continue;
var __cell = __score.CellOf(__pb.Timeline, __pb.Tick, __kid);
if (__cell < 0) continue; var __f = __score.Start[__cell]; var __end = __score.Start[__cell + 1]; if (__f == __end) continue;
if (!__sample) { __listed = true; if (__sj != 0 || __pb.Rate != 0) continue; }
else if (__copies[__q].Substep != __sj) continue;
if ((__pb.Flags & __PF.Paused) != 0) continue;
var __tl = Tl.LibraryViewReader.GetTimeline(in __view, new Tl.TimelineId(__pb.Timeline));
ushort __tick = __pb.Tick;
var __backward = forward ? (__pb.Flags & __PF.Reverse) != 0 : (__pb.Flags & __PF.Reverse) == 0;
for (; __f < __end; __f++)
{
var __sp = __score.Spans + __f;
var __r = __routes[__sp->Ordinal];
if ((__r >> 8) != __me) continue;
var __def = __sp->Step;
if (__def == null) continue;
var __kflags = __FF.None;
if (__backward) __kflags |= __FF.Reverse;
if (Tl.KindScore.Synthetic(__pb.Flags, __tick, __def, __backward)) __kflags |= __FF.Synthetic;
if (__tick == 0) __kflags |= __FF.TimelineStart;
if (__tick == (ushort)(__tl->Duration - 1)) __kflags |= __FF.TimelineEnd;
var __ok = false;
global::KindGame.Speed __v = default;
switch (__r & 0xff)
{
case 0:
{
byte* __row5 = (byte*)__def->FrameRow;
byte* __first5 = __row5 + sizeof(global::KindGame.WalkTrack);
byte* __second5 = __def->FactorSpan == 0 ? null : __first5 + sizeof(global::KindGame.WalkClip);
float __blend5 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len5 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within5 = (ushort)(__tick - __def->WindowStart);
sbyte __dir5 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindGame.WalkClip __pf5, __ps5;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first5 = players.Params.Copy(__first5, (byte*)&__pf5, sizeof(global::KindGame.WalkClip), __tl->Binds, __def->FirstBind, __e); if (__second5 != null) __second5 = players.Params.Copy(__second5, (byte*)&__ps5, sizeof(global::KindGame.WalkClip), __tl->Binds, __def->SecondBind, __e); }
Frame_5(__row5, __first5, __second5, __blend5, __tick, __len5, __within5, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir5, __kflags, out var __t5, out var __cc5, out var __f5);
__v = global::KindGame.Walk.Evaluate(in __f5, in __c1[__e]);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindGame.Locomotion.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
}
}
for (var __j = 0; __j < __len; __j++)
{
var __en = (Tl.KindEntry*)(__data + (nuint)__j * (nuint)__stride);
if ((__deferred | __smp) != 0)
{
if ((__en->Flags & __KEF.Deferred) != 0) { if (!__batch.Includes(__kt->Provenance(__row, __j))) continue; }
else if (__batch.Substep != (__smp != 0 && (__en->Flags & __KEF.HasProvenance) != 0 ? __kt->Provenance(__row, __j).Substep : 0)) continue;
}
global::KindGame.Speed __v = default;
__pulses++;
if (__en->Timeline == 0 || (__en->Flags & __KEF.Ready) != 0)
{
__v = __Unsafe.ReadUnaligned<global::KindGame.Speed>((byte*)__en + 8);
__en->Flags &= ~__KEF.Ready;
}
else
{
var __r = __routes[__en->Feeder];
if ((__r >> 8) != __me) continue;
var __prov = __kt->Provenance(__row, __j);
var __tl = Tl.LibraryViewReader.GetTimeline(in __view, new Tl.TimelineId(__en->Timeline)); var __tick = __prov.Tick;
var __backward = __prov.Direction < 0;
var __kflags = __FF.None;
if (__backward) __kflags |= __FF.Reverse;
if ((__en->Flags & __KEF.Synthetic) != 0) __kflags |= __FF.Synthetic;
if ((__en->Flags & __KEF.Interrupted) != 0) __kflags |= __FF.Interrupted;
if (__tick == 0) __kflags |= __FF.TimelineStart;
if (__tick == (ushort)(__tl->Duration - 1)) __kflags |= __FF.TimelineEnd;
var __ok = false;
if (!__ok) continue;
}
if (__has) global::KindGame.Locomotion.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindGame.Locomotion.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
static void Lanes_3(__Store __ks, int __kid) { var __l = new Tl.KindLanes(0, false, sizeof(global::KindGame.Speed)) { Lists = 2, Idles = false }; __ks.AddLanes(__kid, __l, false); }
internal static void Kind_4(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::KindGame.Motion* __c0, global::KindGame.WalkStat* __c1, global::KindGame.JumpPower* __c2, global::KindGame.Stamina* __c3, global::KindGame.Heat* __c4, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_4Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord); else Kind_4Walk<byte>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord); }
static void Kind_4Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::KindGame.Motion* __c0, global::KindGame.WalkStat* __c1, global::KindGame.JumpPower* __c2, global::KindGame.Stamina* __c3, global::KindGame.Heat* __c4, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindGame.StatChange", sizeof(int), "KindGame.ChangeStat.Start:1\nKindGame.Steps.OnStep:3", 0, out var __me, true);
var __kid = __ks.IndexOf("KindGame.StatChange");
var __kt = __ks.Table(__kid);
if (__kt != null && __routes != null)
{
if (__firstWord < 0) __firstWord = 0;
if (__endWord > __kt->Words) __endWord = __kt->Words;
if (__firstWord > __endWord) __firstWord = __endWord;
var __stride = __kt->Stride;
var __lst = __ks.ListedOf(__kid);
var __lp = new KindPulses_4 { world = world, __ks = __ks }; __ks.List<int, KindPulses_4>(__kid, __me, true, ref __lp);
if (!__ks.HasLanes(__kid)) Lanes_4(__ks, __kid);
var __ls = sizeof(TCrossing) > 1 && __ks.HasLists(__kid); var __hc = false; var __need = __ls || __hc ? __ks.PackLanes(1ul << __kid) : 0; var __room = stackalloc byte[__ls || __hc ? __ks.PackRecord + 64 : 64]; __room += -(long)__room & 63; var __pa = __ks.PackedOf(-1);
for (var __kw = __firstWord; __kw < __endWord; __kw++)
{
for (var __d = __kt->Active[__kw] & ~__kt->Enabled[__kw]; __d != 0; __d &= __d - 1)
{
var __row = (__kw << 6) + __Store.TrailingZeros(__d); var __e = __kt->Entity[__row]; if (__e >= __n) continue;
var __len = (int)__kt->Length[__row]; var __data = __kt->Data(__row);
var __kept = 0;
for (var __j = 0; __j < __len; __j++)
{
var __q = (Tl.KindEntry*)(__data + (nuint)__j * (nuint)__stride);
if (__q->Timeline != 0 && (__q->Flags & (__KEF.Pulse | __KEF.Span)) == __KEF.Pulse && __kt->KindOf(__q) == __kid) { if ((__q->Flags & __KEF.Deferred) != 0) __kt->Deferred[__row]--; continue; }
if (__kept != __j) __kt->CopyEntry(__row, __j, __kept);
__kept++;
}
__len = __kept;
if (__kept == 0) __kt->Clear(__row); else __kt->Length[__row] = (ushort)__kept;
}
var __kb = __kt->Enabled[__kw] & __kt->Active[__kw];
var __gp = __ls ? __pa[__kw] : 0ul; var __bw = 0ul; ulong __g0 = 0, __g1 = 0, __g2 = 0, __d1 = 0; Tl.KindLists __l0 = default, __l1 = default; var __deepened = false;
if (sizeof(TCrossing) > 1 && (__gp | __bw) != 0)
{
var __totals = __ks.PackTotals(__kw, __need, __room);
if (__gp != 0) { __g0 = __ks.ListRows(__kid, 0, __kw, __totals) & __gp; __g1 = __ks.ListRows(__kid, 1, __kw, __totals) & __gp; __d1 = __ks.PulseRows(__kid, __kw, __gp); __l0 = __ks.ListsOf(__kid, 0, __kw); __l1 = __ks.ListsOf(__kid, 1, __kw); }
var __whose = __gp | __bw;
__kb = __kb & (~__whose | __kt->Active[__kw]) | (__g0 | __g1 | __g2 | __ks.DeepRows(__kw) & __whose) & __kt->Enabled[__kw];
}
while (__kb != 0)
{
var __bit = __Store.TrailingZeros(__kb); var __row = (__kw << 6) + __bit;
__kb &= __kb - 1;
var __e = __kt->Entity[__row];
if (__e >= __n) continue;
var __own = sizeof(TCrossing) > 1 && ((__gp | __bw) >> __bit & 1) != 0;
var __len = (int)__kt->Length[__row];
byte* __data = __kt->Data(__row);
var __run = __pview.RunOf(__e); var __cnt = __pview.SlotCountOf(__e);
var __smp = sizeof(TCrossing) > 1 ? __ks.SamplesOf(__e) : 0;
var __copies = __smp == 0 ? null : __ks.CrossingsOf(__e);
var __pulses = 0;
var __sk = __smp == 0 ? 1 : Tl.KindRules.Depth(__copies, __smp);
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
if (sizeof(TCrossing) > 1 && __own)
{
if (__batch.Substep >= 0)
{
var __level = __batch.Substep;
if (((__level != 0 ? __d1 : __g1) >> __bit & 1) != 0)
{
if (__level != 0) __l1 = __ks.ListsOf(__kid, 1, __kw, __level); else if (__deepened) __l1 = __ks.ListsOf(__kid, 1, __kw);
for (var __i = 0; __i < __cnt; __i++)
{
var __at = __l1.Of(__bit, __i, out var __c);
for (var __x = (int*)__at; __c > 0; __c--, __x++) { global::KindGame.StatChange.Apply(in __x[0], ref __c3[__e]); }
}
}
__deepened |= __level != 0;
}
}
for (var __j = 0; __j < __len; __j++)
{
var __en = (Tl.KindEntry*)(__data + (nuint)__j * (nuint)__stride);
if ((__deferred | __smp) != 0)
{
if ((__en->Flags & __KEF.Deferred) != 0) { if (!__batch.Includes(__kt->Provenance(__row, __j))) continue; }
else if (__batch.Substep != (__smp != 0 && (__en->Flags & __KEF.HasProvenance) != 0 ? __kt->Provenance(__row, __j).Substep : 0)) continue;
}
int __v = default;
__pulses++;
if (__en->Timeline == 0 || (__en->Flags & __KEF.Ready) != 0)
{
__v = __Unsafe.ReadUnaligned<int>((byte*)__en + 8);
__en->Flags &= ~__KEF.Ready;
}
else
{
var __r = __routes[__en->Feeder];
if ((__r >> 8) != __me) continue;
var __prov = __kt->Provenance(__row, __j);
var __tl = Tl.LibraryViewReader.GetTimeline(in __view, new Tl.TimelineId(__en->Timeline)); var __tick = __prov.Tick;
var __backward = __prov.Direction < 0;
var __kflags = __FF.None;
if (__backward) __kflags |= __FF.Reverse;
if ((__en->Flags & __KEF.Synthetic) != 0) __kflags |= __FF.Synthetic;
if ((__en->Flags & __KEF.Interrupted) != 0) __kflags |= __FF.Interrupted;
if (__tick == 0) __kflags |= __FF.TimelineStart;
if (__tick == (ushort)(__tl->Duration - 1)) __kflags |= __FF.TimelineEnd;
var __ok = false;
switch (__r & 0xff)
{
case 0:
{
var __def = __ks.StepOf(__en->Timeline, __en->Step, __tick);
if (__def == null || __tick < __def->WindowStart || __tick >= __def->WindowEnd) break;
byte* __row0 = (byte*)__def->FrameRow;
byte* __first0 = __row0 + sizeof(global::KindGame.StatTrack);
byte* __second0 = __def->FactorSpan == 0 ? null : __first0 + sizeof(global::KindGame.StatClip);
float __blend0 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len0 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within0 = (ushort)(__tick - __def->WindowStart);
sbyte __dir0 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_0(__row0, __first0, __second0, __blend0, __tick, __len0, __within0, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir0, __kflags, out var __t0, out var __cc0, out var __f0);
__v = global::KindGame.ChangeStat.Start(in __f0);
__ok = true;
break;
}
case 1:
{
byte* __mptr4;
if (!Tl.MarkerTableRegistry.TryResolve(world, __tl->Id, __ks.MarkerOf(__en->Timeline, __en->Step), sizeof(global::KindGame.StepMarker), out __mptr4)) throw new System.InvalidOperationException("Tl: marker values are not published for this library.");
global::KindGame.StepMarker __m4 = *(global::KindGame.StepMarker*)__mptr4;
var __mf4 = new Tl.MarkerFrame<global::KindGame.StepMarker>(in __m4, __tick, 0, __kflags);
__v = global::KindGame.Steps.OnStep(in __mf4);
__ok = true;
break;
}
}
if (!__ok) continue;
}
global::KindGame.StatChange.Apply(in __v, ref __c3[__e]);
}
}
__lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_4_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::KindGame.Motion* __c0, global::KindGame.WalkStat* __c1, global::KindGame.JumpPower* __c2, global::KindGame.Stamina* __c3, global::KindGame.Heat* __c4, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_4_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord); else Kind_4_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __n, __firstWord, __endWord); }
static void Kind_4_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::KindGame.Motion* __c0, global::KindGame.WalkStat* __c1, global::KindGame.JumpPower* __c2, global::KindGame.Stamina* __c3, global::KindGame.Heat* __c4, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindGame.StatChange", sizeof(int), "KindGame.ChangeStat.Start:1\nKindGame.Steps.OnStep:3", 0, out var __me, true);
var __kid = __ks.IndexOf("KindGame.StatChange");
var __kt = __ks.Table(__kid);
if (__kt != null && __routes != null)
{
if (__firstWord < 0) __firstWord = 0;
if (__endWord > __kt->Words) __endWord = __kt->Words;
if (__firstWord > __endWord) __firstWord = __endWord;
var __stride = __kt->Stride;
var __lst = __ks.ListedOf(__kid);
var __lp = new KindPulses_4 { world = world, __ks = __ks }; __ks.List<int, KindPulses_4>(__kid, __me, true, ref __lp);
if (!__ks.HasLanes(__kid)) Lanes_4(__ks, __kid);
var __ls = sizeof(TCrossing) > 1 && __ks.HasLists(__kid); var __hc = false; var __need = __ls || __hc ? __ks.PackLanes(1ul << __kid) : 0; var __room = stackalloc byte[__ls || __hc ? __ks.PackRecord + 64 : 64]; __room += -(long)__room & 63; var __pa = __ks.PackedOf(-1);
var __ph = players.Params.Header; var __fed = __ks.FedByParams(__kid);
for (var __kw = __firstWord; __kw < __endWord; __kw++)
{
for (var __d = __kt->Active[__kw] & ~__kt->Enabled[__kw]; __d != 0; __d &= __d - 1)
{
var __row = (__kw << 6) + __Store.TrailingZeros(__d); var __e = __kt->Entity[__row]; if (__e >= __n) continue;
var __len = (int)__kt->Length[__row]; var __data = __kt->Data(__row);
var __kept = 0;
for (var __j = 0; __j < __len; __j++)
{
var __q = (Tl.KindEntry*)(__data + (nuint)__j * (nuint)__stride);
if (__q->Timeline != 0 && (__q->Flags & (__KEF.Pulse | __KEF.Span)) == __KEF.Pulse && __kt->KindOf(__q) == __kid) { if ((__q->Flags & __KEF.Deferred) != 0) __kt->Deferred[__row]--; continue; }
if (__kept != __j) __kt->CopyEntry(__row, __j, __kept);
__kept++;
}
__len = __kept;
if (__kept == 0) __kt->Clear(__row); else __kt->Length[__row] = (ushort)__kept;
}
var __kb = __kt->Enabled[__kw] & __kt->Active[__kw];
var __gp = __ls ? __pa[__kw] : 0ul; var __bw = 0ul; ulong __g0 = 0, __g1 = 0, __g2 = 0, __d1 = 0; Tl.KindLists __l0 = default, __l1 = default; var __deepened = false;
if (__fed && (uint)__kw < (uint)(__ph->Count + 63 >> 6)) { __gp &= ~__ph->Words[__kw]; if (__hc) __bw = __pa[__kw] & __ph->Words[__kw]; }
if (sizeof(TCrossing) > 1 && (__gp | __bw) != 0)
{
var __totals = __ks.PackTotals(__kw, __need, __room);
if (__gp != 0) { __g0 = __ks.ListRows(__kid, 0, __kw, __totals) & __gp; __g1 = __ks.ListRows(__kid, 1, __kw, __totals) & __gp; __d1 = __ks.PulseRows(__kid, __kw, __gp); __l0 = __ks.ListsOf(__kid, 0, __kw); __l1 = __ks.ListsOf(__kid, 1, __kw); }
var __whose = __gp | __bw;
__kb = __kb & (~__whose | __kt->Active[__kw]) | (__g0 | __g1 | __g2 | __ks.DeepRows(__kw) & __whose) & __kt->Enabled[__kw];
}
while (__kb != 0)
{
var __bit = __Store.TrailingZeros(__kb); var __row = (__kw << 6) + __bit;
__kb &= __kb - 1;
var __e = __kt->Entity[__row];
if (__e >= __n) continue;
var __own = sizeof(TCrossing) > 1 && ((__gp | __bw) >> __bit & 1) != 0;
var __len = (int)__kt->Length[__row];
byte* __data = __kt->Data(__row);
var __run = __pview.RunOf(__e); var __cnt = __pview.SlotCountOf(__e);
var __smp = sizeof(TCrossing) > 1 ? __ks.SamplesOf(__e) : 0;
var __copies = __smp == 0 ? null : __ks.CrossingsOf(__e);
var __pulses = 0;
var __sk = __smp == 0 ? 1 : Tl.KindRules.Depth(__copies, __smp);
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
if (sizeof(TCrossing) > 1 && __own)
{
if (__batch.Substep >= 0)
{
var __level = __batch.Substep;
if ((__bw >> __bit & 1) == 0 && ((__level != 0 ? __d1 : __g1) >> __bit & 1) != 0)
{
if (__level != 0) __l1 = __ks.ListsOf(__kid, 1, __kw, __level); else if (__deepened) __l1 = __ks.ListsOf(__kid, 1, __kw);
for (var __i = 0; __i < __cnt; __i++)
{
var __at = __l1.Of(__bit, __i, out var __c);
for (var __x = (int*)__at; __c > 0; __c--, __x++) { global::KindGame.StatChange.Apply(in __x[0], ref __c3[__e]); }
}
}
__deepened |= __level != 0;
}
}
for (var __j = 0; __j < __len; __j++)
{
var __en = (Tl.KindEntry*)(__data + (nuint)__j * (nuint)__stride);
if ((__deferred | __smp) != 0)
{
if ((__en->Flags & __KEF.Deferred) != 0) { if (!__batch.Includes(__kt->Provenance(__row, __j))) continue; }
else if (__batch.Substep != (__smp != 0 && (__en->Flags & __KEF.HasProvenance) != 0 ? __kt->Provenance(__row, __j).Substep : 0)) continue;
}
int __v = default;
__pulses++;
if (__en->Timeline == 0 || (__en->Flags & __KEF.Ready) != 0)
{
__v = __Unsafe.ReadUnaligned<int>((byte*)__en + 8);
__en->Flags &= ~__KEF.Ready;
}
else
{
var __r = __routes[__en->Feeder];
if ((__r >> 8) != __me) continue;
var __prov = __kt->Provenance(__row, __j);
var __tl = Tl.LibraryViewReader.GetTimeline(in __view, new Tl.TimelineId(__en->Timeline)); var __tick = __prov.Tick;
var __backward = __prov.Direction < 0;
var __kflags = __FF.None;
if (__backward) __kflags |= __FF.Reverse;
if ((__en->Flags & __KEF.Synthetic) != 0) __kflags |= __FF.Synthetic;
if ((__en->Flags & __KEF.Interrupted) != 0) __kflags |= __FF.Interrupted;
if (__tick == 0) __kflags |= __FF.TimelineStart;
if (__tick == (ushort)(__tl->Duration - 1)) __kflags |= __FF.TimelineEnd;
var __ok = false;
switch (__r & 0xff)
{
case 0:
{
var __def = __ks.StepOf(__en->Timeline, __en->Step, __tick);
if (__def == null || __tick < __def->WindowStart || __tick >= __def->WindowEnd) break;
byte* __row0 = (byte*)__def->FrameRow;
byte* __first0 = __row0 + sizeof(global::KindGame.StatTrack);
byte* __second0 = __def->FactorSpan == 0 ? null : __first0 + sizeof(global::KindGame.StatClip);
float __blend0 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len0 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within0 = (ushort)(__tick - __def->WindowStart);
sbyte __dir0 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindGame.StatClip __pf0, __ps0;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first0 = players.Params.Copy(__first0, (byte*)&__pf0, sizeof(global::KindGame.StatClip), __tl->Binds, __def->FirstBind, __e); if (__second0 != null) __second0 = players.Params.Copy(__second0, (byte*)&__ps0, sizeof(global::KindGame.StatClip), __tl->Binds, __def->SecondBind, __e); }
Frame_0(__row0, __first0, __second0, __blend0, __tick, __len0, __within0, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir0, __kflags, out var __t0, out var __cc0, out var __f0);
__v = global::KindGame.ChangeStat.Start(in __f0);
__ok = true;
break;
}
case 1:
{
byte* __mptr4;
if (!Tl.MarkerTableRegistry.TryResolve(world, __tl->Id, __ks.MarkerOf(__en->Timeline, __en->Step), sizeof(global::KindGame.StepMarker), out __mptr4)) throw new System.InvalidOperationException("Tl: marker values are not published for this library.");
global::KindGame.StepMarker __m4 = *(global::KindGame.StepMarker*)__mptr4;
var __mf4 = new Tl.MarkerFrame<global::KindGame.StepMarker>(in __m4, __tick, 0, __kflags);
__v = global::KindGame.Steps.OnStep(in __mf4);
__ok = true;
break;
}
}
if (!__ok) continue;
}
global::KindGame.StatChange.Apply(in __v, ref __c3[__e]);
}
}
__lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal struct KindPulses_4 : Tl.IKindSpanValues<int>
{
public Tl.TimelineWorld world; public __Store __ks;
public bool Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out int __v)
{
__v = default;
if ((ulong)__def > 65536 && (__tick < __def->WindowStart || __tick >= __def->WindowEnd)) return false;
var __kflags = __FF.None;
if (__backward) __kflags |= __FF.Reverse;
if (__tick == 0) __kflags |= __FF.TimelineStart;
if (__tick == (ushort)(__tl->Duration - 1)) __kflags |= __FF.TimelineEnd;
var __ok = false;
switch (__r & 0xff)
{
case 0:
{
byte* __row0 = (byte*)__def->FrameRow;
byte* __first0 = __row0 + sizeof(global::KindGame.StatTrack);
byte* __second0 = __def->FactorSpan == 0 ? null : __first0 + sizeof(global::KindGame.StatClip);
float __blend0 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len0 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within0 = (ushort)(__tick - __def->WindowStart);
sbyte __dir0 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_0(__row0, __first0, __second0, __blend0, __tick, __len0, __within0, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir0, __kflags, out var __t0, out var __cc0, out var __f0);
__v = global::KindGame.ChangeStat.Start(in __f0);
__ok = true;
break;
}
case 1:
{
byte* __mptr4;
if (!Tl.MarkerTableRegistry.TryResolve(world, __tl->Id, __ks.MarkerOf(__tl->Id, (int)__def - 1), sizeof(global::KindGame.StepMarker), out __mptr4)) throw new System.InvalidOperationException("Tl: marker values are not published for this library.");
global::KindGame.StepMarker __m4 = *(global::KindGame.StepMarker*)__mptr4;
var __mf4 = new Tl.MarkerFrame<global::KindGame.StepMarker>(in __m4, __tick, 0, __kflags);
__v = global::KindGame.Steps.OnStep(in __mf4);
__ok = true;
break;
}
}
if (!__ok) return false;
return true;
}
public void Combine(ref int total, in int next) { }
}
static void Lanes_4(__Store __ks, int __kid) { var __l = new Tl.KindLanes(0, true, sizeof(int)) { Lists = 4, Idles = false }; __ks.AddLanes(__kid, __l, false); }
internal struct KindFill : Tl.IKindFill
{
public __Store Store;
public void Add(ref Tl.KindBuild __b)
{
{ var __r = Store.Join("KindGame.Burn", sizeof(float), "@Effects\nKindGame.Flame.Evaluate:0", 0, out var __me, true); var __s = default(KindSpans_0); float __id; __id = default; var __at = Store.IndexOf("KindGame.Burn"); __b.Exact = true; try { __b.Add<float, KindSpans_0>(__at, __me, __r, ref __s, __id); } catch when (__b.Drop(__at)) { } }
}
}
}
internal static unsafe class TlSystem_Kinds_global__KindGame_Vitals
{
internal static readonly (ulong, ulong, int, int, string, string)[] Shapes = new (ulong, ulong, int, int, string, string)[] { (12035272218298781967UL, 7002029791269941243UL, sizeof(global::KindGame.HitTrack), sizeof(global::KindGame.HitClip), "KindGame.HitTrack", "KindGame.HitClip") };
internal static void Frame_0(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindGame.HitTrack track, out global::KindGame.HitClip clip, out Tl.Frame<global::KindGame.HitTrack, global::KindGame.HitClip> frame)
{
track = *(global::KindGame.HitTrack*)trackPtr;
clip = *(global::KindGame.HitClip*)firstPtr;
if (secondPtr != null)
{
global::KindGame.HitClip __second = *(global::KindGame.HitClip*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindGame.HitTrack, global::KindGame.HitClip>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Run(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward, global::KindGame.Health* __c0, int __n)
{
var __ks = players.Kinds;
if (__ks != null)
{
Kinds(world, players, __ks, forward, __c0, __n, 0, 2147483647);
__ks.ClearPulseHits(__ks.IndexOf("KindGame.Damage"), __n);
}
}
internal static void Kinds(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::KindGame.Health* __c0, int __n, int __firstWord, int __endWord)
{
var __w0 = Packed_0(world, players, __ks, forward, __c0, __n, __firstWord, __endWord, 0);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindGame.Damage"))) Kind_0_Bound(world, players, __ks, forward, __c0, __n, __firstWord, __endWord); else Kind_0(world, players, __ks, forward, __c0, __n, __firstWord, __endWord);
}
[System.Runtime.CompilerServices.MethodImpl((System.Runtime.CompilerServices.MethodImplOptions)512)]
static bool Packed_0(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::KindGame.Health* __c0, int __n, int __firstWord, int __endWord, int __go)
{
bool __open = true, __any = false;
var __kid0 = __ks.IndexOf("KindGame.Damage"); if (!__ks.HasLanes(__kid0)) Lanes_0(__ks, __kid0); __open &= 0 < __go || __ks.IsPacking(__kid0); __any |= __ks.IsPacking(__kid0); var __pk0 = __ks.PackedOf(0 >= __go && __open ? __kid0 : 64); __open &= 0 < __go || !__ks.Splits(__kid0);
var __size = __ks.PackRecord; if (__size == 0) return !__any; var __need = __ks.PackLanes(1ul << __kid0);
var __view = world.SystemView; var __words = players.PlayingWords; var __ph = players.Params.Bound != 0 ? players.Params.Header : null; var __room = stackalloc byte[2 * __size + 128]; __room += -(long)__room & 63; *(long*)(__room + 2 * __size) = -1; var __deeps = __ks.Deepens;
var __kt0 = __ks.Table(__kid0); var __dt0 = stackalloc int[64];
var __lanes = stackalloc int[64];
for (var __kw = __firstWord < 0 ? 0 : __firstWord; __kw < __endWord && __kw < __words; __kw++)
{
var __lim = __n - (__kw << 6); if (__lim <= 0) break;
var __on = (__pk0[__kw]) & (__lim >= 64 ? ~0ul : (1ul << __lim) - 1); if (__on == 0) continue;
var __totals = __ks.PackTotals(__kw, __need, __room);
if (__kt0 != null)
{
var __rows = __on & __pk0[__kw] & __kt0->Enabled[__kw];
var __hit = __rows == 0 ? 0ul : __ks.PackRows(__kid0, __kw, __totals, __rows); var __act = __kt0->Active[__kw] & __rows; var __calm = __hit & ~__act;
#if NET10_0_OR_GREATER
var __p0 = (int)((byte*)&__c0[0].@Value - (byte*)__c0);
if (__lim >= 64 && System.Numerics.BitOperations.PopCount(__calm) > 7 && (__p0 | sizeof(global::KindGame.Health)) % 4 == 0)
{
var __t1 = (int*)__ks.PackLane(__kid0, __totals, (int)((byte*)&__dt0[0] - (byte*)__dt0), __lanes + 0);
for (int __j = 0, __at = __kw << 6; __j < 64; __j += 8, __at += 8)
{
var __o0 = Tl.KindSimd.Load<int>(__c0 + __at, __p0, sizeof(global::KindGame.Health)); var __v0 = __o0;
var __v1 = System.Runtime.Intrinsics.Vector256.Load(__t1 + __j);
__v0 = (__v0 - __v1); 
Tl.KindSimd.Store(__c0 + __at, __p0, sizeof(global::KindGame.Health), System.Runtime.Intrinsics.Vector256.ConditionalSelect(Tl.KindSimd.Mask<int>(__calm, __j), __v0, __o0));
}
__calm = 0;
}
#endif
if ((__calm | __hit & __act) != 0) __ks.PackRead(__kid0, __totals, __calm | __hit & __act, __dt0);
for (var __b = __calm; __b != 0; __b &= __b - 1)
{
var __bit = __Store.TrailingZeros(__b); var __e = (__kw << 6) + __bit;
global::KindGame.Damage.Apply(in __dt0[__bit], ref __c0[__e]);
}
for (; __act != 0; __act &= __act - 1)
{
var __bit = __Store.TrailingZeros(__act); var __e = (__kw << 6) + __bit; var __row = __e; const int __smp = 0;
var __kt = __kt0; var __routes = __ks.Join("KindGame.Damage", sizeof(int), "KindGame.Hit.Start:1", 0, out var __me, true); var __stride = __kt->Stride; var __len = (int)__kt->Length[__row]; byte* __data = __kt->Data(__row); var __pulses = 0; var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < 1; __batch.Advance())
{
var __own = __batch.Substep >= 0 && (__hit >> __bit & 1) != 0;
var __total = __own ? __dt0[__bit] : default; var __has = __own;
for (var __j = 0; __j < __len; __j++)
{
var __en = (Tl.KindEntry*)(__data + (nuint)__j * (nuint)__stride);
if ((__deferred | __smp) != 0)
{
if ((__en->Flags & __KEF.Deferred) != 0) { if (!__batch.Includes(__kt->Provenance(__row, __j))) continue; }
else if (__batch.Substep != (__smp != 0 && (__en->Flags & __KEF.HasProvenance) != 0 ? __kt->Provenance(__row, __j).Substep : 0)) continue;
}
int __v = default;
__pulses++;
if (__en->Timeline == 0 || (__en->Flags & __KEF.Ready) != 0)
{
__v = __Unsafe.ReadUnaligned<int>((byte*)__en + 8);
__en->Flags &= ~__KEF.Ready;
}
else
{
var __r = __routes[__en->Feeder];
if ((__r >> 8) != __me) continue;
var __prov = __kt->Provenance(__row, __j);
var __tl = Tl.LibraryViewReader.GetTimeline(in __view, new Tl.TimelineId(__en->Timeline)); var __tick = __prov.Tick;
var __backward = __prov.Direction < 0;
var __kflags = __FF.None;
if (__backward) __kflags |= __FF.Reverse;
if ((__en->Flags & __KEF.Synthetic) != 0) __kflags |= __FF.Synthetic;
if ((__en->Flags & __KEF.Interrupted) != 0) __kflags |= __FF.Interrupted;
if (__tick == 0) __kflags |= __FF.TimelineStart;
if (__tick == (ushort)(__tl->Duration - 1)) __kflags |= __FF.TimelineEnd;
var __ok = false;
switch (__r & 0xff)
{
case 0:
{
var __def = __ks.StepOf(__en->Timeline, __en->Step, __tick);
if (__def == null || __tick < __def->WindowStart || __tick >= __def->WindowEnd) break;
byte* __row0 = (byte*)__def->FrameRow;
byte* __first0 = __row0 + sizeof(global::KindGame.HitTrack);
byte* __second0 = __def->FactorSpan == 0 ? null : __first0 + sizeof(global::KindGame.HitClip);
float __blend0 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len0 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within0 = (ushort)(__tick - __def->WindowStart);
sbyte __dir0 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_0(__row0, __first0, __second0, __blend0, __tick, __len0, __within0, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir0, __kflags, out var __t0, out var __cc0, out var __f0);
__v = global::KindGame.Hit.Start(in __f0);
__ok = true;
break;
}
}
if (!__ok) continue;
}
if (__has) global::KindGame.Damage.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindGame.Damage.Apply(in __total, ref __c0[__e]);
}
if (__len != 0) __kt->Clear(__row);
}
for (var __level = 1; __deeps && __ks.PackDeep(__kw, __level, __room) is var __deep && __deep != null; __level++)
{
var __more = __rows == 0 ? 0ul : __ks.PackRows(__kid0, __kw, __deep, __rows); var __side = 0ul;
if (__more != 0) __ks.PackRead(__kid0, __deep, __more, __dt0);
for (var __b = __more | __side; __b != 0; __b &= __b - 1)
{
var __bit = __Store.TrailingZeros(__b); var __e = (__kw << 6) + __bit;
global::KindGame.Damage.Apply(in __dt0[__bit], ref __c0[__e]);
}
}
}
}
return __open || !__any;
}
internal static void Kind_0(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::KindGame.Health* __c0, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_0Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __n, __firstWord, __endWord); else Kind_0Walk<byte>(world, players, __ks, forward, __c0, __n, __firstWord, __endWord); }
static void Kind_0Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::KindGame.Health* __c0, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindGame.Damage", sizeof(int), "KindGame.Hit.Start:1", 0, out var __me, true);
var __kid = __ks.IndexOf("KindGame.Damage");
var __kt = __ks.Table(__kid);
if (__kt != null && __routes != null)
{
if (__firstWord < 0) __firstWord = 0;
if (__endWord > __kt->Words) __endWord = __kt->Words;
if (__firstWord > __endWord) __firstWord = __endWord;
var __stride = __kt->Stride;
var __lst = __ks.ListedOf(__kid);
if (!__ks.HasLanes(__kid)) Lanes_0(__ks, __kid);
var __ls = sizeof(TCrossing) > 1 && __ks.HasLists(__kid); var __hc = false; var __need = __ls || __hc ? __ks.PackLanes(1ul << __kid) : 0; var __room = stackalloc byte[__ls || __hc ? __ks.PackRecord + 64 : 64]; __room += -(long)__room & 63; var __pa = __ks.PackedOf(-1);
var __pk = __ks.PackedOf(__kid);
var __kpe = default(KindPulses_0); var __kpv = __ks.DispatchPulseValues<int, KindPulses_0>(__kid, __me, ref __kpe);
if (__kpv != null)
{
var __hp = __ks.PendingHits(__kid);
var __lo = __firstWord == 0 ? 0 : __hp->LowerBound(__firstWord << 6);
var __hi = __endWord >= __kt->Words ? __hp->Count : __hp->LowerBound(__endWord << 6);
var __hits = __hp->Items; var __ps = __kpv->Start; var __pv = (int*)__kpv->Data; var __ken = __kt->Enabled; var __kac = __kt->Active;
for (var __idx = __lo; __idx < __hi; )
{
var __e = __hits[__idx].Entity;
if (__e >= __n) break;
var __ew = __e >> 6; var __eb = 1ul << (__e & 63);
if ((__ken[__ew] & __eb) == 0) { while (__idx < __hi && __hits[__idx].Entity == __e) __idx++; continue; }
int __total = default; var __has = false;
do
{
var __cell = __hits[__idx++].Cell;
for (var __p = __ps[__cell]; __p < __ps[__cell + 1]; __p++)
if (__has) global::KindGame.Damage.Combine(ref __total, in __pv[__p]); else { __total = __pv[__p]; __has = true; }
} while (__idx < __hi && __hits[__idx].Entity == __e);
if ((__kac[__ew] & __eb) != 0)
{
var __row = __e; var __len = (int)__kt->Length[__row]; byte* __data = __kt->Data(__row); var __smp = 0; var __deferred = __kt->Deferred[__row]; var __batch = new Tl.KindBatch(0); var __pulses = 0;
for (var __j = 0; __j < __len; __j++)
{
var __en = (Tl.KindEntry*)(__data + (nuint)__j * (nuint)__stride);
if ((__deferred | __smp) != 0)
{
if ((__en->Flags & __KEF.Deferred) != 0) { if (!__batch.Includes(__kt->Provenance(__row, __j))) continue; }
else if (__batch.Substep != (__smp != 0 && (__en->Flags & __KEF.HasProvenance) != 0 ? __kt->Provenance(__row, __j).Substep : 0)) continue;
}
int __v = default;
__pulses++;
if (__en->Timeline == 0 || (__en->Flags & __KEF.Ready) != 0)
{
__v = __Unsafe.ReadUnaligned<int>((byte*)__en + 8);
__en->Flags &= ~__KEF.Ready;
}
else
{
var __r = __routes[__en->Feeder];
if ((__r >> 8) != __me) continue;
var __prov = __kt->Provenance(__row, __j);
var __tl = Tl.LibraryViewReader.GetTimeline(in __view, new Tl.TimelineId(__en->Timeline)); var __tick = __prov.Tick;
var __backward = __prov.Direction < 0;
var __kflags = __FF.None;
if (__backward) __kflags |= __FF.Reverse;
if ((__en->Flags & __KEF.Synthetic) != 0) __kflags |= __FF.Synthetic;
if ((__en->Flags & __KEF.Interrupted) != 0) __kflags |= __FF.Interrupted;
if (__tick == 0) __kflags |= __FF.TimelineStart;
if (__tick == (ushort)(__tl->Duration - 1)) __kflags |= __FF.TimelineEnd;
var __ok = false;
switch (__r & 0xff)
{
case 0:
{
var __def = __ks.StepOf(__en->Timeline, __en->Step, __tick);
if (__def == null || __tick < __def->WindowStart || __tick >= __def->WindowEnd) break;
byte* __row0 = (byte*)__def->FrameRow;
byte* __first0 = __row0 + sizeof(global::KindGame.HitTrack);
byte* __second0 = __def->FactorSpan == 0 ? null : __first0 + sizeof(global::KindGame.HitClip);
float __blend0 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len0 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within0 = (ushort)(__tick - __def->WindowStart);
sbyte __dir0 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_0(__row0, __first0, __second0, __blend0, __tick, __len0, __within0, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir0, __kflags, out var __t0, out var __cc0, out var __f0);
__v = global::KindGame.Hit.Start(in __f0);
__ok = true;
break;
}
}
if (!__ok) continue;
}
if (__has) global::KindGame.Damage.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__len != 0) __kt->Clear(__row);
}
if (__has) global::KindGame.Damage.Apply(in __total, ref __c0[__e]);
}
}
for (var __kw = __firstWord; __kw < __endWord; __kw++)
{
for (var __d = __kt->Active[__kw] & ~__kt->Enabled[__kw]; __d != 0; __d &= __d - 1)
{
var __row = (__kw << 6) + __Store.TrailingZeros(__d); var __e = __kt->Entity[__row]; if (__e >= __n) continue;
var __len = (int)__kt->Length[__row]; var __data = __kt->Data(__row);
var __kept = 0;
for (var __j = 0; __j < __len; __j++)
{
var __q = (Tl.KindEntry*)(__data + (nuint)__j * (nuint)__stride);
if (__q->Timeline != 0 && (__q->Flags & (__KEF.Pulse | __KEF.Span)) == __KEF.Pulse && __kt->KindOf(__q) == __kid) { if ((__q->Flags & __KEF.Deferred) != 0) __kt->Deferred[__row]--; continue; }
if (__kept != __j) __kt->CopyEntry(__row, __j, __kept);
__kept++;
}
__len = __kept;
if (__kept == 0) __kt->Clear(__row); else __kt->Length[__row] = (ushort)__kept;
}
var __kb = __kt->Enabled[__kw] & __kt->Active[__kw];
__kb &= ~__pk[__kw];
var __gp = __ls ? __pa[__kw] : 0ul; var __bw = 0ul; ulong __g0 = 0, __g1 = 0, __g2 = 0, __d1 = 0; Tl.KindLists __l0 = default, __l1 = default; var __deepened = false;
if (sizeof(TCrossing) > 1 && (__gp | __bw) != 0)
{
var __totals = __ks.PackTotals(__kw, __need, __room);
if (__gp != 0) { __g0 = __ks.ListRows(__kid, 0, __kw, __totals) & __gp; __g1 = __ks.ListRows(__kid, 1, __kw, __totals) & __gp; __d1 = __ks.PulseRows(__kid, __kw, __gp); __l0 = __ks.ListsOf(__kid, 0, __kw); __l1 = __ks.ListsOf(__kid, 1, __kw); }
var __whose = __gp | __bw;
__kb = __kb & (~__whose | __kt->Active[__kw]) | (__g0 | __g1 | __g2 | __ks.DeepRows(__kw) & __whose) & __kt->Enabled[__kw];
}
while (__kb != 0)
{
var __bit = __Store.TrailingZeros(__kb); var __row = (__kw << 6) + __bit;
__kb &= __kb - 1;
var __e = __kt->Entity[__row];
if (__e >= __n) continue;
var __own = sizeof(TCrossing) > 1 && ((__gp | __bw) >> __bit & 1) != 0;
var __len = (int)__kt->Length[__row];
byte* __data = __kt->Data(__row);
var __run = __pview.RunOf(__e); var __cnt = __pview.SlotCountOf(__e);
var __smp = sizeof(TCrossing) > 1 ? __ks.SamplesOf(__e) : 0;
var __copies = __smp == 0 ? null : __ks.CrossingsOf(__e);
var __pulses = 0;
var __sk = __smp == 0 ? 1 : Tl.KindRules.Depth(__copies, __smp);
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
int __total = default;
var __has = false;
if (sizeof(TCrossing) > 1 && __own)
{
if (__batch.Substep >= 0)
{
var __level = __batch.Substep;
if (((__level != 0 ? __d1 : __g1) >> __bit & 1) != 0)
{
if (__level != 0) __l1 = __ks.ListsOf(__kid, 1, __kw, __level); else if (__deepened) __l1 = __ks.ListsOf(__kid, 1, __kw);
for (var __i = 0; __i < __cnt; __i++)
{
var __at = __l1.Of(__bit, __i, out var __c);
for (var __x = (int*)__at; __c > 0; __c--, __x++) { if (__has) global::KindGame.Damage.Combine(ref __total, in __x[0]); else { __total = __x[0]; __has = true; } }
}
}
__deepened |= __level != 0;
}
}
for (var __j = 0; __j < __len; __j++)
{
var __en = (Tl.KindEntry*)(__data + (nuint)__j * (nuint)__stride);
if ((__deferred | __smp) != 0)
{
if ((__en->Flags & __KEF.Deferred) != 0) { if (!__batch.Includes(__kt->Provenance(__row, __j))) continue; }
else if (__batch.Substep != (__smp != 0 && (__en->Flags & __KEF.HasProvenance) != 0 ? __kt->Provenance(__row, __j).Substep : 0)) continue;
}
int __v = default;
__pulses++;
if (__en->Timeline == 0 || (__en->Flags & __KEF.Ready) != 0)
{
__v = __Unsafe.ReadUnaligned<int>((byte*)__en + 8);
__en->Flags &= ~__KEF.Ready;
}
else
{
var __r = __routes[__en->Feeder];
if ((__r >> 8) != __me) continue;
var __prov = __kt->Provenance(__row, __j);
var __tl = Tl.LibraryViewReader.GetTimeline(in __view, new Tl.TimelineId(__en->Timeline)); var __tick = __prov.Tick;
var __backward = __prov.Direction < 0;
var __kflags = __FF.None;
if (__backward) __kflags |= __FF.Reverse;
if ((__en->Flags & __KEF.Synthetic) != 0) __kflags |= __FF.Synthetic;
if ((__en->Flags & __KEF.Interrupted) != 0) __kflags |= __FF.Interrupted;
if (__tick == 0) __kflags |= __FF.TimelineStart;
if (__tick == (ushort)(__tl->Duration - 1)) __kflags |= __FF.TimelineEnd;
var __ok = false;
switch (__r & 0xff)
{
case 0:
{
var __def = __ks.StepOf(__en->Timeline, __en->Step, __tick);
if (__def == null || __tick < __def->WindowStart || __tick >= __def->WindowEnd) break;
byte* __row0 = (byte*)__def->FrameRow;
byte* __first0 = __row0 + sizeof(global::KindGame.HitTrack);
byte* __second0 = __def->FactorSpan == 0 ? null : __first0 + sizeof(global::KindGame.HitClip);
float __blend0 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len0 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within0 = (ushort)(__tick - __def->WindowStart);
sbyte __dir0 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_0(__row0, __first0, __second0, __blend0, __tick, __len0, __within0, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir0, __kflags, out var __t0, out var __cc0, out var __f0);
__v = global::KindGame.Hit.Start(in __f0);
__ok = true;
break;
}
}
if (!__ok) continue;
}
if (__has) global::KindGame.Damage.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindGame.Damage.Apply(in __total, ref __c0[__e]);
}
__lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_0_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::KindGame.Health* __c0, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_0_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __n, __firstWord, __endWord); else Kind_0_BoundWalk<byte>(world, players, __ks, forward, __c0, __n, __firstWord, __endWord); }
static void Kind_0_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::KindGame.Health* __c0, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindGame.Damage", sizeof(int), "KindGame.Hit.Start:1", 0, out var __me, true);
var __kid = __ks.IndexOf("KindGame.Damage");
var __kt = __ks.Table(__kid);
if (__kt != null && __routes != null)
{
if (__firstWord < 0) __firstWord = 0;
if (__endWord > __kt->Words) __endWord = __kt->Words;
if (__firstWord > __endWord) __firstWord = __endWord;
var __stride = __kt->Stride;
var __lst = __ks.ListedOf(__kid);
if (!__ks.HasLanes(__kid)) Lanes_0(__ks, __kid);
var __ls = sizeof(TCrossing) > 1 && __ks.HasLists(__kid); var __hc = false; var __need = __ls || __hc ? __ks.PackLanes(1ul << __kid) : 0; var __room = stackalloc byte[__ls || __hc ? __ks.PackRecord + 64 : 64]; __room += -(long)__room & 63; var __pa = __ks.PackedOf(-1);
var __pk = __ks.PackedOf(__kid);
var __ph = players.Params.Header; var __fed = __ks.FedByParams(__kid);
var __kpe = default(KindPulses_0); var __kpv = __ks.DispatchPulseValues<int, KindPulses_0>(__kid, __me, ref __kpe);
if (__kpv != null)
{
var __hp = __ks.PendingHits(__kid);
var __lo = __firstWord == 0 ? 0 : __hp->LowerBound(__firstWord << 6);
var __hi = __endWord >= __kt->Words ? __hp->Count : __hp->LowerBound(__endWord << 6);
var __hits = __hp->Items; var __ps = __kpv->Start; var __pv = (int*)__kpv->Data; var __ken = __kt->Enabled; var __kac = __kt->Active;
for (var __idx = __lo; __idx < __hi; )
{
var __e = __hits[__idx].Entity;
if (__e >= __n) break;
var __ew = __e >> 6; var __eb = 1ul << (__e & 63);
if ((__ken[__ew] & __eb) == 0) { while (__idx < __hi && __hits[__idx].Entity == __e) __idx++; continue; }
int __total = default; var __has = false;
do
{
var __cell = __hits[__idx++].Cell;
for (var __p = __ps[__cell]; __p < __ps[__cell + 1]; __p++)
if (__has) global::KindGame.Damage.Combine(ref __total, in __pv[__p]); else { __total = __pv[__p]; __has = true; }
} while (__idx < __hi && __hits[__idx].Entity == __e);
if ((__kac[__ew] & __eb) != 0)
{
var __row = __e; var __len = (int)__kt->Length[__row]; byte* __data = __kt->Data(__row); var __smp = 0; var __deferred = __kt->Deferred[__row]; var __batch = new Tl.KindBatch(0); var __pulses = 0;
for (var __j = 0; __j < __len; __j++)
{
var __en = (Tl.KindEntry*)(__data + (nuint)__j * (nuint)__stride);
if ((__deferred | __smp) != 0)
{
if ((__en->Flags & __KEF.Deferred) != 0) { if (!__batch.Includes(__kt->Provenance(__row, __j))) continue; }
else if (__batch.Substep != (__smp != 0 && (__en->Flags & __KEF.HasProvenance) != 0 ? __kt->Provenance(__row, __j).Substep : 0)) continue;
}
int __v = default;
__pulses++;
if (__en->Timeline == 0 || (__en->Flags & __KEF.Ready) != 0)
{
__v = __Unsafe.ReadUnaligned<int>((byte*)__en + 8);
__en->Flags &= ~__KEF.Ready;
}
else
{
var __r = __routes[__en->Feeder];
if ((__r >> 8) != __me) continue;
var __prov = __kt->Provenance(__row, __j);
var __tl = Tl.LibraryViewReader.GetTimeline(in __view, new Tl.TimelineId(__en->Timeline)); var __tick = __prov.Tick;
var __backward = __prov.Direction < 0;
var __kflags = __FF.None;
if (__backward) __kflags |= __FF.Reverse;
if ((__en->Flags & __KEF.Synthetic) != 0) __kflags |= __FF.Synthetic;
if ((__en->Flags & __KEF.Interrupted) != 0) __kflags |= __FF.Interrupted;
if (__tick == 0) __kflags |= __FF.TimelineStart;
if (__tick == (ushort)(__tl->Duration - 1)) __kflags |= __FF.TimelineEnd;
var __ok = false;
switch (__r & 0xff)
{
case 0:
{
var __def = __ks.StepOf(__en->Timeline, __en->Step, __tick);
if (__def == null || __tick < __def->WindowStart || __tick >= __def->WindowEnd) break;
byte* __row0 = (byte*)__def->FrameRow;
byte* __first0 = __row0 + sizeof(global::KindGame.HitTrack);
byte* __second0 = __def->FactorSpan == 0 ? null : __first0 + sizeof(global::KindGame.HitClip);
float __blend0 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len0 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within0 = (ushort)(__tick - __def->WindowStart);
sbyte __dir0 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindGame.HitClip __pf0, __ps0;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first0 = players.Params.Copy(__first0, (byte*)&__pf0, sizeof(global::KindGame.HitClip), __tl->Binds, __def->FirstBind, __e); if (__second0 != null) __second0 = players.Params.Copy(__second0, (byte*)&__ps0, sizeof(global::KindGame.HitClip), __tl->Binds, __def->SecondBind, __e); }
Frame_0(__row0, __first0, __second0, __blend0, __tick, __len0, __within0, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir0, __kflags, out var __t0, out var __cc0, out var __f0);
__v = global::KindGame.Hit.Start(in __f0);
__ok = true;
break;
}
}
if (!__ok) continue;
}
if (__has) global::KindGame.Damage.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__len != 0) __kt->Clear(__row);
}
if (__has) global::KindGame.Damage.Apply(in __total, ref __c0[__e]);
}
}
for (var __kw = __firstWord; __kw < __endWord; __kw++)
{
for (var __d = __kt->Active[__kw] & ~__kt->Enabled[__kw]; __d != 0; __d &= __d - 1)
{
var __row = (__kw << 6) + __Store.TrailingZeros(__d); var __e = __kt->Entity[__row]; if (__e >= __n) continue;
var __len = (int)__kt->Length[__row]; var __data = __kt->Data(__row);
var __kept = 0;
for (var __j = 0; __j < __len; __j++)
{
var __q = (Tl.KindEntry*)(__data + (nuint)__j * (nuint)__stride);
if (__q->Timeline != 0 && (__q->Flags & (__KEF.Pulse | __KEF.Span)) == __KEF.Pulse && __kt->KindOf(__q) == __kid) { if ((__q->Flags & __KEF.Deferred) != 0) __kt->Deferred[__row]--; continue; }
if (__kept != __j) __kt->CopyEntry(__row, __j, __kept);
__kept++;
}
__len = __kept;
if (__kept == 0) __kt->Clear(__row); else __kt->Length[__row] = (ushort)__kept;
}
var __kb = __kt->Enabled[__kw] & __kt->Active[__kw];
__kb &= ~(__fed && (uint)__kw < (uint)(__ph->Count + 63 >> 6) ? __pk[__kw] & ~__ph->Words[__kw] : __pk[__kw]);
var __gp = __ls ? __pa[__kw] : 0ul; var __bw = 0ul; ulong __g0 = 0, __g1 = 0, __g2 = 0, __d1 = 0; Tl.KindLists __l0 = default, __l1 = default; var __deepened = false;
if (__fed && (uint)__kw < (uint)(__ph->Count + 63 >> 6)) { __gp &= ~__ph->Words[__kw]; if (__hc) __bw = __pa[__kw] & __ph->Words[__kw]; }
if (sizeof(TCrossing) > 1 && (__gp | __bw) != 0)
{
var __totals = __ks.PackTotals(__kw, __need, __room);
if (__gp != 0) { __g0 = __ks.ListRows(__kid, 0, __kw, __totals) & __gp; __g1 = __ks.ListRows(__kid, 1, __kw, __totals) & __gp; __d1 = __ks.PulseRows(__kid, __kw, __gp); __l0 = __ks.ListsOf(__kid, 0, __kw); __l1 = __ks.ListsOf(__kid, 1, __kw); }
var __whose = __gp | __bw;
__kb = __kb & (~__whose | __kt->Active[__kw]) | (__g0 | __g1 | __g2 | __ks.DeepRows(__kw) & __whose) & __kt->Enabled[__kw];
}
while (__kb != 0)
{
var __bit = __Store.TrailingZeros(__kb); var __row = (__kw << 6) + __bit;
__kb &= __kb - 1;
var __e = __kt->Entity[__row];
if (__e >= __n) continue;
var __own = sizeof(TCrossing) > 1 && ((__gp | __bw) >> __bit & 1) != 0;
var __len = (int)__kt->Length[__row];
byte* __data = __kt->Data(__row);
var __run = __pview.RunOf(__e); var __cnt = __pview.SlotCountOf(__e);
var __smp = sizeof(TCrossing) > 1 ? __ks.SamplesOf(__e) : 0;
var __copies = __smp == 0 ? null : __ks.CrossingsOf(__e);
var __pulses = 0;
var __sk = __smp == 0 ? 1 : Tl.KindRules.Depth(__copies, __smp);
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
int __total = default;
var __has = false;
if (sizeof(TCrossing) > 1 && __own)
{
if (__batch.Substep >= 0)
{
var __level = __batch.Substep;
if ((__bw >> __bit & 1) == 0 && ((__level != 0 ? __d1 : __g1) >> __bit & 1) != 0)
{
if (__level != 0) __l1 = __ks.ListsOf(__kid, 1, __kw, __level); else if (__deepened) __l1 = __ks.ListsOf(__kid, 1, __kw);
for (var __i = 0; __i < __cnt; __i++)
{
var __at = __l1.Of(__bit, __i, out var __c);
for (var __x = (int*)__at; __c > 0; __c--, __x++) { if (__has) global::KindGame.Damage.Combine(ref __total, in __x[0]); else { __total = __x[0]; __has = true; } }
}
}
__deepened |= __level != 0;
}
}
for (var __j = 0; __j < __len; __j++)
{
var __en = (Tl.KindEntry*)(__data + (nuint)__j * (nuint)__stride);
if ((__deferred | __smp) != 0)
{
if ((__en->Flags & __KEF.Deferred) != 0) { if (!__batch.Includes(__kt->Provenance(__row, __j))) continue; }
else if (__batch.Substep != (__smp != 0 && (__en->Flags & __KEF.HasProvenance) != 0 ? __kt->Provenance(__row, __j).Substep : 0)) continue;
}
int __v = default;
__pulses++;
if (__en->Timeline == 0 || (__en->Flags & __KEF.Ready) != 0)
{
__v = __Unsafe.ReadUnaligned<int>((byte*)__en + 8);
__en->Flags &= ~__KEF.Ready;
}
else
{
var __r = __routes[__en->Feeder];
if ((__r >> 8) != __me) continue;
var __prov = __kt->Provenance(__row, __j);
var __tl = Tl.LibraryViewReader.GetTimeline(in __view, new Tl.TimelineId(__en->Timeline)); var __tick = __prov.Tick;
var __backward = __prov.Direction < 0;
var __kflags = __FF.None;
if (__backward) __kflags |= __FF.Reverse;
if ((__en->Flags & __KEF.Synthetic) != 0) __kflags |= __FF.Synthetic;
if ((__en->Flags & __KEF.Interrupted) != 0) __kflags |= __FF.Interrupted;
if (__tick == 0) __kflags |= __FF.TimelineStart;
if (__tick == (ushort)(__tl->Duration - 1)) __kflags |= __FF.TimelineEnd;
var __ok = false;
switch (__r & 0xff)
{
case 0:
{
var __def = __ks.StepOf(__en->Timeline, __en->Step, __tick);
if (__def == null || __tick < __def->WindowStart || __tick >= __def->WindowEnd) break;
byte* __row0 = (byte*)__def->FrameRow;
byte* __first0 = __row0 + sizeof(global::KindGame.HitTrack);
byte* __second0 = __def->FactorSpan == 0 ? null : __first0 + sizeof(global::KindGame.HitClip);
float __blend0 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len0 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within0 = (ushort)(__tick - __def->WindowStart);
sbyte __dir0 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindGame.HitClip __pf0, __ps0;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first0 = players.Params.Copy(__first0, (byte*)&__pf0, sizeof(global::KindGame.HitClip), __tl->Binds, __def->FirstBind, __e); if (__second0 != null) __second0 = players.Params.Copy(__second0, (byte*)&__ps0, sizeof(global::KindGame.HitClip), __tl->Binds, __def->SecondBind, __e); }
Frame_0(__row0, __first0, __second0, __blend0, __tick, __len0, __within0, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir0, __kflags, out var __t0, out var __cc0, out var __f0);
__v = global::KindGame.Hit.Start(in __f0);
__ok = true;
break;
}
}
if (!__ok) continue;
}
if (__has) global::KindGame.Damage.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindGame.Damage.Apply(in __total, ref __c0[__e]);
}
__lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal struct KindPulses_0 : Tl.IKindSpanValues<int>
{
int __last; bool __seen;
void __Law(in int __v)
{
int __a, __b;
__a = default; __a = 0; __b = __a; __a += __v; global::KindGame.Damage.Combine(ref __b, in __v); __Same(__a, __b);
__a = __v; __b = __v; __a += __v; global::KindGame.Damage.Combine(ref __b, in __v); __Same(__a, __b);
if (__seen) { __a = __last; __b = __last; __a += __v; global::KindGame.Damage.Combine(ref __b, in __v); __Same(__a, __b); }
__last = __v; __seen = true;
}
static void __Same(int __a, int __b)
{
if (__a != __b) throw new System.InvalidOperationException("Tl: kind 'KindGame.Damage' declares Combine = Sum, but KindGame.Damage.Combine gives a different result on values from the library; fix Combine or the declaration.");
}
public bool Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out int __v)
{
if (!__Evaluate(__r, __def, __tl, __tick, __backward, out __v)) return false;
__Law(in __v);
return true;
}
bool __Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out int __v)
{
__v = default;
if (__tick < __def->WindowStart || __tick >= __def->WindowEnd) return false;
var __kflags = __FF.None;
if (__backward) __kflags |= __FF.Reverse;
if (__tick == 0) __kflags |= __FF.TimelineStart;
if (__tick == (ushort)(__tl->Duration - 1)) __kflags |= __FF.TimelineEnd;
var __ok = false;
switch (__r & 0xff)
{
case 0:
{
byte* __row0 = (byte*)__def->FrameRow;
byte* __first0 = __row0 + sizeof(global::KindGame.HitTrack);
byte* __second0 = __def->FactorSpan == 0 ? null : __first0 + sizeof(global::KindGame.HitClip);
float __blend0 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len0 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within0 = (ushort)(__tick - __def->WindowStart);
sbyte __dir0 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_0(__row0, __first0, __second0, __blend0, __tick, __len0, __within0, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir0, __kflags, out var __t0, out var __cc0, out var __f0);
__v = global::KindGame.Hit.Start(in __f0);
__ok = true;
break;
}
}
if (!__ok) return false;
return true;
}
public void Combine(ref int total, in int next) { var __a = total; __a += next; global::KindGame.Damage.Combine(ref total, in next); __Same(__a, total); }
}
static void Lanes_0(__Store __ks, int __kid) { int __v = default; var __l = new Tl.KindLanes(1, true, sizeof(int)) { Lists = 0, Idles = false }; __l.Add(&__v, &__v, 4); __ks.AddLanes(__kid, __l, true); }
}
}
namespace KindGame
{
partial struct Movement
{
public unsafe void Run(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward = true)
{
if (world is null) throw new System.ArgumentNullException(nameof(world));
if (players is null) throw new System.ArgumentNullException(nameof(players));
world.Expect(TlSystems.TlSystem_Kinds_global__KindGame_Movement.Shapes);
players.Kinds?.Sync(world);
var __bind = players.Kinds; if (__bind != null) { if (this.Motion.IsEmpty) this.Motion = __bind.Column<global::KindGame.Motion>(); if (this.WalkStat.IsEmpty) this.WalkStat = __bind.Column<global::KindGame.WalkStat>(); if (this.JumpPower.IsEmpty) this.JumpPower = __bind.Column<global::KindGame.JumpPower>(); if (this.Stamina.IsEmpty) this.Stamina = __bind.Column<global::KindGame.Stamina>(); if (this.Heat.IsEmpty) this.Heat = __bind.Column<global::KindGame.Heat>(); }
int __len = players.EntityCapacity;
__len = this.Motion.Length;
if (this.WalkStat.Length != __len) throw new System.ArgumentException("global::KindGame.Movement: column WalkStat lengths differ.");
if (this.JumpPower.Length != __len) throw new System.ArgumentException("global::KindGame.Movement: column JumpPower lengths differ.");
if (this.Stamina.Length != __len) throw new System.ArgumentException("global::KindGame.Movement: column Stamina lengths differ.");
if (this.Heat.Length != __len) throw new System.ArgumentException("global::KindGame.Movement: column Heat lengths differ.");
if (__len > players.EntityCapacity) throw new System.ArgumentException("global::KindGame.Movement: column length exceeds table capacity.");
fixed (global::KindGame.Motion* __p0 = this.Motion)
{
fixed (global::KindGame.WalkStat* __p1 = this.WalkStat)
{
fixed (global::KindGame.JumpPower* __p2 = this.JumpPower)
{
fixed (global::KindGame.Stamina* __p3 = this.Stamina)
{
fixed (global::KindGame.Heat* __p4 = this.Heat)
{
TlSystems.TlSystem_Kinds_global__KindGame_Movement.Run(world, players, forward, __p0, __p1, __p2, __p3, __p4, __len);
}
}
}
}
}
}
unsafe struct __PS { public System.IntPtr __w; public System.IntPtr __p;
public global::KindGame.Motion* __c0;
public global::KindGame.WalkStat* __c1;
public global::KindGame.JumpPower* __c2;
public global::KindGame.Stamina* __c3;
public global::KindGame.Heat* __c4;
public int __n; public int __forward;
}
static unsafe void __PChunk(void* __p, int __fw, int __ew, int __chunk) { var __s = (__PS*)__p; var world = (Tl.TimelineWorld)Tl.TlWorkers.Target(__s->__w); var players = (Tl.PlaybackTable)Tl.TlWorkers.Target(__s->__p); var forward = __s->__forward != 0;
var __ks = players.Kinds; if (__ks != null) TlSystems.TlSystem_Kinds_global__KindGame_Movement.Kinds(world, players, __ks, forward, __s->__c0, __s->__c1, __s->__c2, __s->__c3, __s->__c4, __s->__n, __fw, __ew);
}
public unsafe void Run(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward, Tl.TlWorkers workers)
{
if (world is null) throw new System.ArgumentNullException(nameof(world)); if (players is null) throw new System.ArgumentNullException(nameof(players)); if (workers is null) throw new System.ArgumentNullException(nameof(workers));
world.Expect(TlSystems.TlSystem_Kinds_global__KindGame_Movement.Shapes);
players.Kinds?.Sync(world);
var __bind = players.Kinds; if (__bind != null) { if (this.Motion.IsEmpty) this.Motion = __bind.Column<global::KindGame.Motion>(); if (this.WalkStat.IsEmpty) this.WalkStat = __bind.Column<global::KindGame.WalkStat>(); if (this.JumpPower.IsEmpty) this.JumpPower = __bind.Column<global::KindGame.JumpPower>(); if (this.Stamina.IsEmpty) this.Stamina = __bind.Column<global::KindGame.Stamina>(); if (this.Heat.IsEmpty) this.Heat = __bind.Column<global::KindGame.Heat>(); }
int __len = players.EntityCapacity;
__len = this.Motion.Length;
if (this.WalkStat.Length != __len) throw new System.ArgumentException("global::KindGame.Movement: column WalkStat lengths differ.");
if (this.JumpPower.Length != __len) throw new System.ArgumentException("global::KindGame.Movement: column JumpPower lengths differ.");
if (this.Stamina.Length != __len) throw new System.ArgumentException("global::KindGame.Movement: column Stamina lengths differ.");
if (this.Heat.Length != __len) throw new System.ArgumentException("global::KindGame.Movement: column Heat lengths differ.");
if (__len > players.EntityCapacity) throw new System.ArgumentException("global::KindGame.Movement: column length exceeds table capacity.");
fixed (global::KindGame.Motion* __p0 = this.Motion)
{
fixed (global::KindGame.WalkStat* __p1 = this.WalkStat)
{
fixed (global::KindGame.JumpPower* __p2 = this.JumpPower)
{
fixed (global::KindGame.Stamina* __p3 = this.Stamina)
{
fixed (global::KindGame.Heat* __p4 = this.Heat)
{
if (workers.WorkerCount == 1) { TlSystems.TlSystem_Kinds_global__KindGame_Movement.Run(world, players, forward, __p0, __p1, __p2, __p3, __p4, __len); return; }
var __words = players.PlayingWords; var __ch = System.Math.Min(workers.WorkerCount * 8, __words); if (__ch <= 0) return; var __ends = stackalloc int[__ch]; Tl.TlWorkers.Split(players.Kinds != null ? players.Kinds.Playing : players.SystemPlaying, __words, __ends, __ch);
var __st = new __PS { __c0 = __p0, __c1 = __p1, __c2 = __p2, __c3 = __p3, __c4 = __p4, __n = __len, __forward = forward ? 1 : 0 };
var __wh = Tl.TlWorkers.Pin(world); var __ph = Tl.TlWorkers.Pin(players); __st.__w = __wh; __st.__p = __ph; try { workers.Run(&__PChunk, &__st, __ends, __ch); } finally { Tl.TlWorkers.Free(__wh); Tl.TlWorkers.Free(__ph); }
if (players.Kinds != null)
{
players.Kinds.ClearPulseHits(players.Kinds.IndexOf("KindGame.Chill"), __len);
players.Kinds.ClearPulseHits(players.Kinds.IndexOf("KindGame.StatChange"), __len);
}
}
}
}
}
}
}
}
}
namespace KindGame
{
partial struct Vitals
{
public unsafe void Run(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward = true)
{
if (world is null) throw new System.ArgumentNullException(nameof(world));
if (players is null) throw new System.ArgumentNullException(nameof(players));
world.Expect(TlSystems.TlSystem_Kinds_global__KindGame_Vitals.Shapes);
players.Kinds?.Sync(world);
var __bind = players.Kinds; if (__bind != null) { if (this.Health.IsEmpty) this.Health = __bind.Column<global::KindGame.Health>(); }
int __len = players.EntityCapacity;
__len = this.Health.Length;
if (__len > players.EntityCapacity) throw new System.ArgumentException("global::KindGame.Vitals: column length exceeds table capacity.");
fixed (global::KindGame.Health* __p0 = this.Health)
{
TlSystems.TlSystem_Kinds_global__KindGame_Vitals.Run(world, players, forward, __p0, __len);
}
}
unsafe struct __PS { public System.IntPtr __w; public System.IntPtr __p;
public global::KindGame.Health* __c0;
public int __n; public int __forward;
}
static unsafe void __PChunk(void* __p, int __fw, int __ew, int __chunk) { var __s = (__PS*)__p; var world = (Tl.TimelineWorld)Tl.TlWorkers.Target(__s->__w); var players = (Tl.PlaybackTable)Tl.TlWorkers.Target(__s->__p); var forward = __s->__forward != 0;
var __ks = players.Kinds; if (__ks != null) TlSystems.TlSystem_Kinds_global__KindGame_Vitals.Kinds(world, players, __ks, forward, __s->__c0, __s->__n, __fw, __ew);
}
public unsafe void Run(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward, Tl.TlWorkers workers)
{
if (world is null) throw new System.ArgumentNullException(nameof(world)); if (players is null) throw new System.ArgumentNullException(nameof(players)); if (workers is null) throw new System.ArgumentNullException(nameof(workers));
world.Expect(TlSystems.TlSystem_Kinds_global__KindGame_Vitals.Shapes);
players.Kinds?.Sync(world);
var __bind = players.Kinds; if (__bind != null) { if (this.Health.IsEmpty) this.Health = __bind.Column<global::KindGame.Health>(); }
int __len = players.EntityCapacity;
__len = this.Health.Length;
if (__len > players.EntityCapacity) throw new System.ArgumentException("global::KindGame.Vitals: column length exceeds table capacity.");
fixed (global::KindGame.Health* __p0 = this.Health)
{
if (workers.WorkerCount == 1) { TlSystems.TlSystem_Kinds_global__KindGame_Vitals.Run(world, players, forward, __p0, __len); return; }
var __words = players.PlayingWords; var __ch = System.Math.Min(workers.WorkerCount * 8, __words); if (__ch <= 0) return; var __ends = stackalloc int[__ch]; Tl.TlWorkers.Split(players.Kinds != null ? players.Kinds.Playing : players.SystemPlaying, __words, __ends, __ch);
var __st = new __PS { __c0 = __p0, __n = __len, __forward = forward ? 1 : 0 };
var __wh = Tl.TlWorkers.Pin(world); var __ph = Tl.TlWorkers.Pin(players); __st.__w = __wh; __st.__p = __ph; try { workers.Run(&__PChunk, &__st, __ends, __ch); } finally { Tl.TlWorkers.Free(__wh); Tl.TlWorkers.Free(__ph); }
if (players.Kinds != null)
{
players.Kinds.ClearPulseHits(players.Kinds.IndexOf("KindGame.Damage"), __len);
}
}
}
}
}
