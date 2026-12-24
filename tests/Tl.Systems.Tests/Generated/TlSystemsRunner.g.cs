using __PF = Tl.PlaybackFlags;
using __FF = Tl.FrameFlags;
using __Store = Tl.KindStore;
using __KEF = Tl.KindEntryFlags;
using __Unsafe = System.Runtime.CompilerServices.Unsafe;
namespace TlSystems
{
internal sealed class TlCompiled_Runner { }
internal static unsafe class TlSystem_Runner_global__Game_Movement
{
internal static readonly (ulong, ulong, int, int, string, string)[] Shapes = new (ulong, ulong, int, int, string, string)[] { (15105790595736752995UL, 4797545401284841763UL, sizeof(global::Game.InputTrack), sizeof(global::Game.InputWindowClip), "Game.InputTrack", "Game.InputWindowClip"), (15451458145976081193UL, 4633723786301623303UL, sizeof(global::Game.StatTrack), sizeof(global::Game.StatClip), "Game.StatTrack", "Game.StatClip"), (2188592906716903883UL, 13111710219500215823UL, sizeof(global::Game.MoveTrack), sizeof(global::Game.MoveClip), "Game.MoveTrack", "Game.MoveClip"), (8824137521634061667UL, 3631675141UL, 0, 0, "Game.FootstepMarker", ""), (8947138385693466375UL, 14543757462694588411UL, sizeof(global::Game.ArcTrack), sizeof(global::Game.ArcClip), "Game.ArcTrack", "Game.ArcClip") };
internal static void Frame_0(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::Game.StatTrack track, out global::Game.StatClip clip, out Tl.Frame<global::Game.StatTrack, global::Game.StatClip> frame)
{
track = *(global::Game.StatTrack*)trackPtr;
clip = *(global::Game.StatClip*)firstPtr;
if (secondPtr != null)
{
global::Game.StatClip __second = *(global::Game.StatClip*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::Game.StatTrack, global::Game.StatClip>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_2(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::Game.InputTrack track, out global::Game.InputWindowClip clip, out Tl.Frame<global::Game.InputTrack, global::Game.InputWindowClip> frame)
{
track = *(global::Game.InputTrack*)trackPtr;
clip = *(global::Game.InputWindowClip*)firstPtr;
if (secondPtr != null)
{
global::Game.InputWindowClip __second = *(global::Game.InputWindowClip*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::Game.InputTrack, global::Game.InputWindowClip>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
static Tl.Frame<global::Game.InputTrack, global::Game.InputWindowClip> Cue_2(Tl.KindCue* cue, ushort tick, global::Game.InputWindowClip* room)
{
var first = (global::Game.InputWindowClip*)(cue->Row + sizeof(global::Game.InputTrack)); var within = (ushort)(tick - cue->Start);
if (cue->Blends)
{
var track = *(global::Game.InputTrack*)cue->Row; var clip = *first;
{
global::Game.InputWindowClip __second = *(global::Game.InputWindowClip*)(first + 1);
track.Blend(in clip, in __second, cue->Blend, out clip);
}
*room = clip; first = room;
}
var __flags = (cue->Direction < 0 ? __FF.Reverse : __FF.None) | __FF.None;
if (within == 0) __flags |= __FF.ClipStart;
if (within == (ushort)(cue->Length - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(cue->Duration - 1)) __flags |= __FF.TimelineEnd;
return new Tl.Frame<global::Game.InputTrack, global::Game.InputWindowClip>(in *(global::Game.InputTrack*)cue->Row, in *first, tick, cue->Length, within, cue->Track, __flags);
}
internal static void Frame_3(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::Game.ArcTrack track, out global::Game.ArcClip clip, out Tl.Frame<global::Game.ArcTrack, global::Game.ArcClip> frame)
{
track = *(global::Game.ArcTrack*)trackPtr;
clip = *(global::Game.ArcClip*)firstPtr;
if (secondPtr != null)
{
global::Game.ArcClip __second = *(global::Game.ArcClip*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::Game.ArcTrack, global::Game.ArcClip>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
static Tl.Frame<global::Game.ArcTrack, global::Game.ArcClip> Cue_3(Tl.KindCue* cue, ushort tick, global::Game.ArcClip* room)
{
var first = (global::Game.ArcClip*)(cue->Row + sizeof(global::Game.ArcTrack)); var within = (ushort)(tick - cue->Start);
if (cue->Blends)
{
var track = *(global::Game.ArcTrack*)cue->Row; var clip = *first;
{
global::Game.ArcClip __second = *(global::Game.ArcClip*)(first + 1);
track.Blend(in clip, in __second, cue->Blend, out clip);
}
*room = clip; first = room;
}
var __flags = (cue->Direction < 0 ? __FF.Reverse : __FF.None) | __FF.None;
if (within == 0) __flags |= __FF.ClipStart;
if (within == (ushort)(cue->Length - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(cue->Duration - 1)) __flags |= __FF.TimelineEnd;
return new Tl.Frame<global::Game.ArcTrack, global::Game.ArcClip>(in *(global::Game.ArcTrack*)cue->Row, in *first, tick, cue->Length, within, cue->Track, __flags);
}
internal static void Frame_4(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::Game.MoveTrack track, out global::Game.MoveClip clip, out Tl.Frame<global::Game.MoveTrack, global::Game.MoveClip> frame)
{
track = *(global::Game.MoveTrack*)trackPtr;
clip = *(global::Game.MoveClip*)firstPtr;
if (secondPtr != null)
{
global::Game.MoveClip __second = *(global::Game.MoveClip*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::Game.MoveTrack, global::Game.MoveClip>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
static Tl.Frame<global::Game.MoveTrack, global::Game.MoveClip> Cue_4(Tl.KindCue* cue, ushort tick, global::Game.MoveClip* room)
{
var first = (global::Game.MoveClip*)(cue->Row + sizeof(global::Game.MoveTrack)); var within = (ushort)(tick - cue->Start);
if (cue->Blends)
{
var track = *(global::Game.MoveTrack*)cue->Row; var clip = *first;
{
global::Game.MoveClip __second = *(global::Game.MoveClip*)(first + 1);
track.Blend(in clip, in __second, cue->Blend, out clip);
}
*room = clip; first = room;
}
var __flags = (cue->Direction < 0 ? __FF.Reverse : __FF.None) | __FF.None;
if (within == 0) __flags |= __FF.ClipStart;
if (within == (ushort)(cue->Length - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(cue->Duration - 1)) __flags |= __FF.TimelineEnd;
return new Tl.Frame<global::Game.MoveTrack, global::Game.MoveClip>(in *(global::Game.MoveTrack*)cue->Row, in *first, tick, cue->Length, within, cue->Track, __flags);
}
internal static void Run(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward, global::Game.Motion* __c0, global::Game.JumpPower* __c1, global::Game.Stats* __c2, global::Game.InputState* __c3, global::Game.Trigger* __c4, global::Game.FootstepCue* __c5, int __n)
{
var __ks = players.Kinds;
if (__ks != null)
{
Kinds(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, 0, 2147483647);
__ks.ClearPulseHits(__ks.IndexOf("Game.Footstep"), __n);
__ks.ClearPulseHits(__ks.IndexOf("Game.StatChange"), __n);
}
}
internal static void Kinds(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::Game.Motion* __c0, global::Game.JumpPower* __c1, global::Game.Stats* __c2, global::Game.InputState* __c3, global::Game.Trigger* __c4, global::Game.FootstepCue* __c5, int __n, int __firstWord, int __endWord)
{
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("Game.Footstep"))) Kind_0_Bound(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord); else Kind_0(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("Game.Lift"))) Kind_1_Bound(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord); else Kind_1(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("Game.Starts"))) Kind_2_Bound(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord); else Kind_2(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("Game.StatChange"))) Kind_3_Bound(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord); else Kind_3(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("Game.Stride"))) Kind_4_Bound(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord); else Kind_4(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord);
}
internal static void Kind_0(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::Game.Motion* __c0, global::Game.JumpPower* __c1, global::Game.Stats* __c2, global::Game.InputState* __c3, global::Game.Trigger* __c4, global::Game.FootstepCue* __c5, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_0Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord); else Kind_0Walk<byte>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord); }
static void Kind_0Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::Game.Motion* __c0, global::Game.JumpPower* __c1, global::Game.Stats* __c2, global::Game.InputState* __c3, global::Game.Trigger* __c4, global::Game.FootstepCue* __c5, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("Game.Footstep", sizeof(global::Game.Sound), "Game.Footsteps.Evaluate:3", 0, out var __me, true);
var __kid = __ks.IndexOf("Game.Footstep");
var __kt = __ks.Table(__kid);
if (__kt != null && __routes != null)
{
if (__firstWord < 0) __firstWord = 0;
if (__endWord > __kt->Words) __endWord = __kt->Words;
if (__firstWord > __endWord) __firstWord = __endWord;
var __stride = __kt->Stride;
var __lst = __ks.ListedOf(__kid);
var __lp = new KindPulses_0 { world = world, __ks = __ks }; __ks.List<global::Game.Sound, KindPulses_0>(__kid, __me, true, ref __lp);
if (!__ks.HasLanes(__kid)) Lanes_0(__ks, __kid);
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
var __run = __pview.RunOf(__e); var __cnt = __pview.CountOf(__e);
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
for (var __x = (global::Game.Sound*)__at; __c > 0; __c--, __x++) { global::Game.Footstep.Apply(in __x[0], ref __c5[__e]); }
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
global::Game.Sound __v = default;
__pulses++;
if (__en->Timeline == 0 || (__en->Flags & __KEF.Ready) != 0)
{
__v = __Unsafe.ReadUnaligned<global::Game.Sound>((byte*)__en + 8);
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
byte* __mptr1;
if (!Tl.MarkerTableRegistry.TryResolve(world, __tl->Id, __ks.MarkerOf(__en->Timeline, __en->Step), sizeof(global::Game.FootstepMarker), out __mptr1)) throw new System.InvalidOperationException("Tl: marker values are not published for this library.");
global::Game.FootstepMarker __m1 = *(global::Game.FootstepMarker*)__mptr1;
var __mf1 = new Tl.MarkerFrame<global::Game.FootstepMarker>(in __m1, __tick, 0, __kflags);
__v = global::Game.Footsteps.Evaluate(in __mf1);
__ok = true;
break;
}
}
if (!__ok) continue;
}
global::Game.Footstep.Apply(in __v, ref __c5[__e]);
}
}
__lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_0_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::Game.Motion* __c0, global::Game.JumpPower* __c1, global::Game.Stats* __c2, global::Game.InputState* __c3, global::Game.Trigger* __c4, global::Game.FootstepCue* __c5, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_0_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord); else Kind_0_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord); }
static void Kind_0_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::Game.Motion* __c0, global::Game.JumpPower* __c1, global::Game.Stats* __c2, global::Game.InputState* __c3, global::Game.Trigger* __c4, global::Game.FootstepCue* __c5, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("Game.Footstep", sizeof(global::Game.Sound), "Game.Footsteps.Evaluate:3", 0, out var __me, true);
var __kid = __ks.IndexOf("Game.Footstep");
var __kt = __ks.Table(__kid);
if (__kt != null && __routes != null)
{
if (__firstWord < 0) __firstWord = 0;
if (__endWord > __kt->Words) __endWord = __kt->Words;
if (__firstWord > __endWord) __firstWord = __endWord;
var __stride = __kt->Stride;
var __lst = __ks.ListedOf(__kid);
var __lp = new KindPulses_0 { world = world, __ks = __ks }; __ks.List<global::Game.Sound, KindPulses_0>(__kid, __me, true, ref __lp);
if (!__ks.HasLanes(__kid)) Lanes_0(__ks, __kid);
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
var __run = __pview.RunOf(__e); var __cnt = __pview.CountOf(__e);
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
for (var __x = (global::Game.Sound*)__at; __c > 0; __c--, __x++) { global::Game.Footstep.Apply(in __x[0], ref __c5[__e]); }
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
global::Game.Sound __v = default;
__pulses++;
if (__en->Timeline == 0 || (__en->Flags & __KEF.Ready) != 0)
{
__v = __Unsafe.ReadUnaligned<global::Game.Sound>((byte*)__en + 8);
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
byte* __mptr1;
if (!Tl.MarkerTableRegistry.TryResolve(world, __tl->Id, __ks.MarkerOf(__en->Timeline, __en->Step), sizeof(global::Game.FootstepMarker), out __mptr1)) throw new System.InvalidOperationException("Tl: marker values are not published for this library.");
global::Game.FootstepMarker __m1 = *(global::Game.FootstepMarker*)__mptr1;
var __mf1 = new Tl.MarkerFrame<global::Game.FootstepMarker>(in __m1, __tick, 0, __kflags);
__v = global::Game.Footsteps.Evaluate(in __mf1);
__ok = true;
break;
}
}
if (!__ok) continue;
}
global::Game.Footstep.Apply(in __v, ref __c5[__e]);
}
}
__lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal struct KindPulses_0 : Tl.IKindSpanValues<global::Game.Sound>
{
public Tl.TimelineWorld world; public __Store __ks;
public bool Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out global::Game.Sound __v)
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
byte* __mptr1;
if (!Tl.MarkerTableRegistry.TryResolve(world, __tl->Id, __ks.MarkerOf(__tl->Id, (int)__def - 1), sizeof(global::Game.FootstepMarker), out __mptr1)) throw new System.InvalidOperationException("Tl: marker values are not published for this library.");
global::Game.FootstepMarker __m1 = *(global::Game.FootstepMarker*)__mptr1;
var __mf1 = new Tl.MarkerFrame<global::Game.FootstepMarker>(in __m1, __tick, 0, __kflags);
__v = global::Game.Footsteps.Evaluate(in __mf1);
__ok = true;
break;
}
}
if (!__ok) return false;
return true;
}
public void Combine(ref global::Game.Sound total, in global::Game.Sound next) { }
}
static void Lanes_0(__Store __ks, int __kid) { var __l = new Tl.KindLanes(0, false, sizeof(global::Game.Sound)) { Lists = 4, Idles = false }; __ks.AddLanes(__kid, __l, false); }
internal static void Kind_1(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::Game.Motion* __c0, global::Game.JumpPower* __c1, global::Game.Stats* __c2, global::Game.InputState* __c3, global::Game.Trigger* __c4, global::Game.FootstepCue* __c5, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_1Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord); else Kind_1Walk<byte>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord); }
static void Kind_1Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::Game.Motion* __c0, global::Game.JumpPower* __c1, global::Game.Stats* __c2, global::Game.InputState* __c3, global::Game.Trigger* __c4, global::Game.FootstepCue* __c5, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("Game.Lift", sizeof(float), "Game.Jump.Evaluate:0", 0, out var __me, true);
var __kid = __ks.IndexOf("Game.Lift");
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
if (!__ks.HasLanes(__kid)) Lanes_1(__ks, __kid);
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
var __run = __pview.RunOf(__e); var __cnt = __pview.CountOf(__e);
var __smp = sizeof(TCrossing) > 1 ? __ks.SamplesOf(__e) : 0;
var __copies = __smp == 0 ? null : __ks.CrossingsOf(__e);
var __pulses = 0;
var __listed = __own && ((__g0 | __g2) >> __bit & 1) != 0;
var __sk = __smp == 0 ? 1 : Tl.KindRules.Depth(__copies, __smp);
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
var __sj = __batch.Substep;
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
global::Game.ArcClip __cc3;
var __f3 = Cue_3(__cue, __tick, &__cc3);
__v = global::Game.Jump.Evaluate(in __f3, in __c1[__e]);
__ok = true;
break;
}
}
if (!__ok) continue;
global::Game.Lift.Apply(in __v, ref __c0[__e]);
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
byte* __first3 = __row3 + sizeof(global::Game.ArcTrack);
byte* __second3 = __def->FactorSpan == 0 ? null : __first3 + sizeof(global::Game.ArcClip);
float __blend3 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len3 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within3 = (ushort)(__tick - __def->WindowStart);
sbyte __dir3 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_3(__row3, __first3, __second3, __blend3, __tick, __len3, __within3, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir3, __kflags, out var __t3, out var __cc3, out var __f3);
__v = global::Game.Jump.Evaluate(in __f3, in __c1[__e]);
__ok = true;
break;
}
}
if (!__ok) continue;
global::Game.Lift.Apply(in __v, ref __c0[__e]);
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
global::Game.Lift.Apply(in __v, ref __c0[__e]);
}
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_1_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::Game.Motion* __c0, global::Game.JumpPower* __c1, global::Game.Stats* __c2, global::Game.InputState* __c3, global::Game.Trigger* __c4, global::Game.FootstepCue* __c5, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_1_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord); else Kind_1_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord); }
static void Kind_1_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::Game.Motion* __c0, global::Game.JumpPower* __c1, global::Game.Stats* __c2, global::Game.InputState* __c3, global::Game.Trigger* __c4, global::Game.FootstepCue* __c5, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("Game.Lift", sizeof(float), "Game.Jump.Evaluate:0", 0, out var __me, true);
var __kid = __ks.IndexOf("Game.Lift");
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
if (!__ks.HasLanes(__kid)) Lanes_1(__ks, __kid);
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
var __run = __pview.RunOf(__e); var __cnt = __pview.CountOf(__e);
var __smp = sizeof(TCrossing) > 1 ? __ks.SamplesOf(__e) : 0;
var __copies = __smp == 0 ? null : __ks.CrossingsOf(__e);
var __pulses = 0;
var __listed = __own && ((__g0 | __g2) >> __bit & 1) != 0;
var __sk = __smp == 0 ? 1 : Tl.KindRules.Depth(__copies, __smp);
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
var __sj = __batch.Substep;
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
global::Game.ArcClip __cc3;
var __f3 = Cue_3(__cue, __tick, &__cc3);
__v = global::Game.Jump.Evaluate(in __f3, in __c1[__e]);
__ok = true;
break;
}
}
if (!__ok) continue;
global::Game.Lift.Apply(in __v, ref __c0[__e]);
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
global::Game.ArcClip __cc3;
global::Game.ArcTrack __t3; global::Game.ArcClip __pf3, __ps3; Tl.Frame<global::Game.ArcTrack, global::Game.ArcClip> __f3;
if ((__cue->First | __cue->Second) == 0) __f3 = Cue_3(__cue, __tick, &__cc3);
else
{
var __first = players.Params.Copy(__cue->Row + sizeof(global::Game.ArcTrack), (byte*)&__pf3, sizeof(global::Game.ArcClip), __cue->Binds, __cue->First, __e); var __second = __cue->Blends ? players.Params.Copy(__cue->Row + sizeof(global::Game.ArcTrack) + sizeof(global::Game.ArcClip), (byte*)&__ps3, sizeof(global::Game.ArcClip), __cue->Binds, __cue->Second, __e) : null;
Frame_3(__cue->Row, __first, __second, __cue->Blend, __tick, __cue->Length, (ushort)(__tick - __cue->Start), __cue->Track, __cue->Duration, __cue->Direction, __FF.None, out __t3, out __cc3, out __f3);
}
__v = global::Game.Jump.Evaluate(in __f3, in __c1[__e]);
__ok = true;
break;
}
}
if (!__ok) continue;
global::Game.Lift.Apply(in __v, ref __c0[__e]);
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
byte* __first3 = __row3 + sizeof(global::Game.ArcTrack);
byte* __second3 = __def->FactorSpan == 0 ? null : __first3 + sizeof(global::Game.ArcClip);
float __blend3 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len3 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within3 = (ushort)(__tick - __def->WindowStart);
sbyte __dir3 = __backward ? (sbyte)-1 : (sbyte)1;
global::Game.ArcClip __pf3, __ps3;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first3 = players.Params.Copy(__first3, (byte*)&__pf3, sizeof(global::Game.ArcClip), __tl->Binds, __def->FirstBind, __e); if (__second3 != null) __second3 = players.Params.Copy(__second3, (byte*)&__ps3, sizeof(global::Game.ArcClip), __tl->Binds, __def->SecondBind, __e); }
Frame_3(__row3, __first3, __second3, __blend3, __tick, __len3, __within3, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir3, __kflags, out var __t3, out var __cc3, out var __f3);
__v = global::Game.Jump.Evaluate(in __f3, in __c1[__e]);
__ok = true;
break;
}
}
if (!__ok) continue;
global::Game.Lift.Apply(in __v, ref __c0[__e]);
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
global::Game.Lift.Apply(in __v, ref __c0[__e]);
}
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
static void Lanes_1(__Store __ks, int __kid) { var __l = new Tl.KindLanes(0, false, sizeof(float)) { Lists = 2, Idles = false }; __ks.AddLanes(__kid, __l, false); }
internal static void Kind_2(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::Game.Motion* __c0, global::Game.JumpPower* __c1, global::Game.Stats* __c2, global::Game.InputState* __c3, global::Game.Trigger* __c4, global::Game.FootstepCue* __c5, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_2Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord); else Kind_2Walk<byte>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord); }
static void Kind_2Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::Game.Motion* __c0, global::Game.JumpPower* __c1, global::Game.Stats* __c2, global::Game.InputState* __c3, global::Game.Trigger* __c4, global::Game.FootstepCue* __c5, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("Game.Starts", sizeof(ushort), "Game.InputWindow.Evaluate:0", 0, out var __me, true);
var __kid = __ks.IndexOf("Game.Starts");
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
var __run = __pview.RunOf(__e); var __cnt = __pview.CountOf(__e);
var __smp = sizeof(TCrossing) > 1 ? __ks.SamplesOf(__e) : 0;
var __copies = __smp == 0 ? null : __ks.CrossingsOf(__e);
var __pulses = 0;
var __listed = __own && ((__g0 | __g2) >> __bit & 1) != 0;
var __sk = __smp == 0 ? 1 : Tl.KindRules.Depth(__copies, __smp);
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
var __sj = __batch.Substep;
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
ushort __v = default; var __r = (int)__cue->Case; var __ok = false;
switch (__r & 0xff)
{
case 0:
{
global::Game.InputWindowClip __cc2;
var __f2 = Cue_2(__cue, __tick, &__cc2);
__v = global::Game.InputWindow.Evaluate(in __f2, in __c3[__e]);
__ok = true;
break;
}
}
if (!__ok) continue;
global::Game.Starts.Apply(in __v, ref __c4[__e]);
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
ushort __v = default;
switch (__r & 0xff)
{
case 0:
{
byte* __row2 = (byte*)__def->FrameRow;
byte* __first2 = __row2 + sizeof(global::Game.InputTrack);
byte* __second2 = __def->FactorSpan == 0 ? null : __first2 + sizeof(global::Game.InputWindowClip);
float __blend2 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len2 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within2 = (ushort)(__tick - __def->WindowStart);
sbyte __dir2 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_2(__row2, __first2, __second2, __blend2, __tick, __len2, __within2, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir2, __kflags, out var __t2, out var __cc2, out var __f2);
__v = global::Game.InputWindow.Evaluate(in __f2, in __c3[__e]);
__ok = true;
break;
}
}
if (!__ok) continue;
global::Game.Starts.Apply(in __v, ref __c4[__e]);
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
ushort __v = default;
__pulses++;
if (__en->Timeline == 0 || (__en->Flags & __KEF.Ready) != 0)
{
__v = __Unsafe.ReadUnaligned<ushort>((byte*)__en + 8);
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
global::Game.Starts.Apply(in __v, ref __c4[__e]);
}
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_2_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::Game.Motion* __c0, global::Game.JumpPower* __c1, global::Game.Stats* __c2, global::Game.InputState* __c3, global::Game.Trigger* __c4, global::Game.FootstepCue* __c5, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_2_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord); else Kind_2_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord); }
static void Kind_2_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::Game.Motion* __c0, global::Game.JumpPower* __c1, global::Game.Stats* __c2, global::Game.InputState* __c3, global::Game.Trigger* __c4, global::Game.FootstepCue* __c5, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("Game.Starts", sizeof(ushort), "Game.InputWindow.Evaluate:0", 0, out var __me, true);
var __kid = __ks.IndexOf("Game.Starts");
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
var __run = __pview.RunOf(__e); var __cnt = __pview.CountOf(__e);
var __smp = sizeof(TCrossing) > 1 ? __ks.SamplesOf(__e) : 0;
var __copies = __smp == 0 ? null : __ks.CrossingsOf(__e);
var __pulses = 0;
var __listed = __own && ((__g0 | __g2) >> __bit & 1) != 0;
var __sk = __smp == 0 ? 1 : Tl.KindRules.Depth(__copies, __smp);
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
var __sj = __batch.Substep;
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
ushort __v = default; var __r = (int)__cue->Case; var __ok = false;
switch (__r & 0xff)
{
case 0:
{
global::Game.InputWindowClip __cc2;
var __f2 = Cue_2(__cue, __tick, &__cc2);
__v = global::Game.InputWindow.Evaluate(in __f2, in __c3[__e]);
__ok = true;
break;
}
}
if (!__ok) continue;
global::Game.Starts.Apply(in __v, ref __c4[__e]);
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
ushort __v = default; var __r = (int)__cue->Case; var __ok = false;
switch (__r & 0xff)
{
case 0:
{
global::Game.InputWindowClip __cc2;
global::Game.InputTrack __t2; global::Game.InputWindowClip __pf2, __ps2; Tl.Frame<global::Game.InputTrack, global::Game.InputWindowClip> __f2;
if ((__cue->First | __cue->Second) == 0) __f2 = Cue_2(__cue, __tick, &__cc2);
else
{
var __first = players.Params.Copy(__cue->Row + sizeof(global::Game.InputTrack), (byte*)&__pf2, sizeof(global::Game.InputWindowClip), __cue->Binds, __cue->First, __e); var __second = __cue->Blends ? players.Params.Copy(__cue->Row + sizeof(global::Game.InputTrack) + sizeof(global::Game.InputWindowClip), (byte*)&__ps2, sizeof(global::Game.InputWindowClip), __cue->Binds, __cue->Second, __e) : null;
Frame_2(__cue->Row, __first, __second, __cue->Blend, __tick, __cue->Length, (ushort)(__tick - __cue->Start), __cue->Track, __cue->Duration, __cue->Direction, __FF.None, out __t2, out __cc2, out __f2);
}
__v = global::Game.InputWindow.Evaluate(in __f2, in __c3[__e]);
__ok = true;
break;
}
}
if (!__ok) continue;
global::Game.Starts.Apply(in __v, ref __c4[__e]);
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
ushort __v = default;
switch (__r & 0xff)
{
case 0:
{
byte* __row2 = (byte*)__def->FrameRow;
byte* __first2 = __row2 + sizeof(global::Game.InputTrack);
byte* __second2 = __def->FactorSpan == 0 ? null : __first2 + sizeof(global::Game.InputWindowClip);
float __blend2 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len2 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within2 = (ushort)(__tick - __def->WindowStart);
sbyte __dir2 = __backward ? (sbyte)-1 : (sbyte)1;
global::Game.InputWindowClip __pf2, __ps2;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first2 = players.Params.Copy(__first2, (byte*)&__pf2, sizeof(global::Game.InputWindowClip), __tl->Binds, __def->FirstBind, __e); if (__second2 != null) __second2 = players.Params.Copy(__second2, (byte*)&__ps2, sizeof(global::Game.InputWindowClip), __tl->Binds, __def->SecondBind, __e); }
Frame_2(__row2, __first2, __second2, __blend2, __tick, __len2, __within2, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir2, __kflags, out var __t2, out var __cc2, out var __f2);
__v = global::Game.InputWindow.Evaluate(in __f2, in __c3[__e]);
__ok = true;
break;
}
}
if (!__ok) continue;
global::Game.Starts.Apply(in __v, ref __c4[__e]);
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
ushort __v = default;
__pulses++;
if (__en->Timeline == 0 || (__en->Flags & __KEF.Ready) != 0)
{
__v = __Unsafe.ReadUnaligned<ushort>((byte*)__en + 8);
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
global::Game.Starts.Apply(in __v, ref __c4[__e]);
}
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
static void Lanes_2(__Store __ks, int __kid) { var __l = new Tl.KindLanes(0, false, sizeof(ushort)) { Lists = 2, Idles = false }; __ks.AddLanes(__kid, __l, false); }
internal static void Kind_3(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::Game.Motion* __c0, global::Game.JumpPower* __c1, global::Game.Stats* __c2, global::Game.InputState* __c3, global::Game.Trigger* __c4, global::Game.FootstepCue* __c5, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_3Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord); else Kind_3Walk<byte>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord); }
static void Kind_3Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::Game.Motion* __c0, global::Game.JumpPower* __c1, global::Game.Stats* __c2, global::Game.InputState* __c3, global::Game.Trigger* __c4, global::Game.FootstepCue* __c5, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("Game.StatChange", sizeof(global::Game.StatClip), "Game.ChangeStat.Evaluate:1", 0, out var __me, true);
var __kid = __ks.IndexOf("Game.StatChange");
var __kt = __ks.Table(__kid);
if (__kt != null && __routes != null)
{
if (__firstWord < 0) __firstWord = 0;
if (__endWord > __kt->Words) __endWord = __kt->Words;
if (__firstWord > __endWord) __firstWord = __endWord;
var __stride = __kt->Stride;
var __lst = __ks.ListedOf(__kid);
if (!__ks.HasLanes(__kid)) Lanes_3(__ks, __kid);
var __ls = sizeof(TCrossing) > 1 && __ks.HasLists(__kid); var __hc = false; var __need = __ls || __hc ? __ks.PackLanes(1ul << __kid) : 0; var __room = stackalloc byte[__ls || __hc ? __ks.PackRecord + 64 : 64]; __room += -(long)__room & 63; var __pa = __ks.PackedOf(-1);
var __kpe = default(KindPulses_3); var __kpv = __ks.DispatchPulseValues<global::Game.StatClip, KindPulses_3>(__kid, __me, ref __kpe);
if (__kpv != null)
{
var __hp = __ks.PendingHits(__kid);
var __lo = __firstWord == 0 ? 0 : __hp->LowerBound(__firstWord << 6);
var __hi = __endWord >= __kt->Words ? __hp->Count : __hp->LowerBound(__endWord << 6);
var __hits = __hp->Items; var __ps = __kpv->Start; var __pv = (global::Game.StatClip*)__kpv->Data; var __ken = __kt->Enabled; var __kac = __kt->Active;
for (var __idx = __lo; __idx < __hi; )
{
var __e = __hits[__idx].Entity;
if (__e >= __n) break;
var __ew = __e >> 6; var __eb = 1ul << (__e & 63);
if ((__ken[__ew] & __eb) == 0) { while (__idx < __hi && __hits[__idx].Entity == __e) __idx++; continue; }
do
{
var __cell = __hits[__idx++].Cell;
for (var __p = __ps[__cell]; __p < __ps[__cell + 1]; __p++)
global::Game.StatChange.Apply(in __pv[__p], ref __c2[__e]);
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
global::Game.StatClip __v = default;
__pulses++;
if (__en->Timeline == 0 || (__en->Flags & __KEF.Ready) != 0)
{
__v = __Unsafe.ReadUnaligned<global::Game.StatClip>((byte*)__en + 8);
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
byte* __first0 = __row0 + sizeof(global::Game.StatTrack);
byte* __second0 = __def->FactorSpan == 0 ? null : __first0 + sizeof(global::Game.StatClip);
float __blend0 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len0 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within0 = (ushort)(__tick - __def->WindowStart);
sbyte __dir0 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_0(__row0, __first0, __second0, __blend0, __tick, __len0, __within0, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir0, __kflags, out var __t0, out var __cc0, out var __f0);
__v = global::Game.ChangeStat.Evaluate(in __f0);
__ok = true;
break;
}
}
if (!__ok) continue;
}
global::Game.StatChange.Apply(in __v, ref __c2[__e]);
}
if (__len != 0) __kt->Clear(__row);
}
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
var __run = __pview.RunOf(__e); var __cnt = __pview.CountOf(__e);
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
for (var __x = (global::Game.StatClip*)__at; __c > 0; __c--, __x++) { global::Game.StatChange.Apply(in __x[0], ref __c2[__e]); }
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
global::Game.StatClip __v = default;
__pulses++;
if (__en->Timeline == 0 || (__en->Flags & __KEF.Ready) != 0)
{
__v = __Unsafe.ReadUnaligned<global::Game.StatClip>((byte*)__en + 8);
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
byte* __first0 = __row0 + sizeof(global::Game.StatTrack);
byte* __second0 = __def->FactorSpan == 0 ? null : __first0 + sizeof(global::Game.StatClip);
float __blend0 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len0 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within0 = (ushort)(__tick - __def->WindowStart);
sbyte __dir0 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_0(__row0, __first0, __second0, __blend0, __tick, __len0, __within0, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir0, __kflags, out var __t0, out var __cc0, out var __f0);
__v = global::Game.ChangeStat.Evaluate(in __f0);
__ok = true;
break;
}
}
if (!__ok) continue;
}
global::Game.StatChange.Apply(in __v, ref __c2[__e]);
}
}
__lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_3_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::Game.Motion* __c0, global::Game.JumpPower* __c1, global::Game.Stats* __c2, global::Game.InputState* __c3, global::Game.Trigger* __c4, global::Game.FootstepCue* __c5, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_3_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord); else Kind_3_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord); }
static void Kind_3_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::Game.Motion* __c0, global::Game.JumpPower* __c1, global::Game.Stats* __c2, global::Game.InputState* __c3, global::Game.Trigger* __c4, global::Game.FootstepCue* __c5, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("Game.StatChange", sizeof(global::Game.StatClip), "Game.ChangeStat.Evaluate:1", 0, out var __me, true);
var __kid = __ks.IndexOf("Game.StatChange");
var __kt = __ks.Table(__kid);
if (__kt != null && __routes != null)
{
if (__firstWord < 0) __firstWord = 0;
if (__endWord > __kt->Words) __endWord = __kt->Words;
if (__firstWord > __endWord) __firstWord = __endWord;
var __stride = __kt->Stride;
var __lst = __ks.ListedOf(__kid);
if (!__ks.HasLanes(__kid)) Lanes_3(__ks, __kid);
var __ls = sizeof(TCrossing) > 1 && __ks.HasLists(__kid); var __hc = false; var __need = __ls || __hc ? __ks.PackLanes(1ul << __kid) : 0; var __room = stackalloc byte[__ls || __hc ? __ks.PackRecord + 64 : 64]; __room += -(long)__room & 63; var __pa = __ks.PackedOf(-1);
var __ph = players.Params.Header; var __fed = __ks.FedByParams(__kid);
var __kpe = default(KindPulses_3); var __kpv = __ks.DispatchPulseValues<global::Game.StatClip, KindPulses_3>(__kid, __me, ref __kpe);
if (__kpv != null)
{
var __hp = __ks.PendingHits(__kid);
var __lo = __firstWord == 0 ? 0 : __hp->LowerBound(__firstWord << 6);
var __hi = __endWord >= __kt->Words ? __hp->Count : __hp->LowerBound(__endWord << 6);
var __hits = __hp->Items; var __ps = __kpv->Start; var __pv = (global::Game.StatClip*)__kpv->Data; var __ken = __kt->Enabled; var __kac = __kt->Active;
for (var __idx = __lo; __idx < __hi; )
{
var __e = __hits[__idx].Entity;
if (__e >= __n) break;
var __ew = __e >> 6; var __eb = 1ul << (__e & 63);
if ((__ken[__ew] & __eb) == 0) { while (__idx < __hi && __hits[__idx].Entity == __e) __idx++; continue; }
do
{
var __cell = __hits[__idx++].Cell;
for (var __p = __ps[__cell]; __p < __ps[__cell + 1]; __p++)
global::Game.StatChange.Apply(in __pv[__p], ref __c2[__e]);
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
global::Game.StatClip __v = default;
__pulses++;
if (__en->Timeline == 0 || (__en->Flags & __KEF.Ready) != 0)
{
__v = __Unsafe.ReadUnaligned<global::Game.StatClip>((byte*)__en + 8);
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
byte* __first0 = __row0 + sizeof(global::Game.StatTrack);
byte* __second0 = __def->FactorSpan == 0 ? null : __first0 + sizeof(global::Game.StatClip);
float __blend0 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len0 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within0 = (ushort)(__tick - __def->WindowStart);
sbyte __dir0 = __backward ? (sbyte)-1 : (sbyte)1;
global::Game.StatClip __pf0, __ps0;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first0 = players.Params.Copy(__first0, (byte*)&__pf0, sizeof(global::Game.StatClip), __tl->Binds, __def->FirstBind, __e); if (__second0 != null) __second0 = players.Params.Copy(__second0, (byte*)&__ps0, sizeof(global::Game.StatClip), __tl->Binds, __def->SecondBind, __e); }
Frame_0(__row0, __first0, __second0, __blend0, __tick, __len0, __within0, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir0, __kflags, out var __t0, out var __cc0, out var __f0);
__v = global::Game.ChangeStat.Evaluate(in __f0);
__ok = true;
break;
}
}
if (!__ok) continue;
}
global::Game.StatChange.Apply(in __v, ref __c2[__e]);
}
if (__len != 0) __kt->Clear(__row);
}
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
var __run = __pview.RunOf(__e); var __cnt = __pview.CountOf(__e);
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
for (var __x = (global::Game.StatClip*)__at; __c > 0; __c--, __x++) { global::Game.StatChange.Apply(in __x[0], ref __c2[__e]); }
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
global::Game.StatClip __v = default;
__pulses++;
if (__en->Timeline == 0 || (__en->Flags & __KEF.Ready) != 0)
{
__v = __Unsafe.ReadUnaligned<global::Game.StatClip>((byte*)__en + 8);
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
byte* __first0 = __row0 + sizeof(global::Game.StatTrack);
byte* __second0 = __def->FactorSpan == 0 ? null : __first0 + sizeof(global::Game.StatClip);
float __blend0 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len0 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within0 = (ushort)(__tick - __def->WindowStart);
sbyte __dir0 = __backward ? (sbyte)-1 : (sbyte)1;
global::Game.StatClip __pf0, __ps0;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first0 = players.Params.Copy(__first0, (byte*)&__pf0, sizeof(global::Game.StatClip), __tl->Binds, __def->FirstBind, __e); if (__second0 != null) __second0 = players.Params.Copy(__second0, (byte*)&__ps0, sizeof(global::Game.StatClip), __tl->Binds, __def->SecondBind, __e); }
Frame_0(__row0, __first0, __second0, __blend0, __tick, __len0, __within0, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir0, __kflags, out var __t0, out var __cc0, out var __f0);
__v = global::Game.ChangeStat.Evaluate(in __f0);
__ok = true;
break;
}
}
if (!__ok) continue;
}
global::Game.StatChange.Apply(in __v, ref __c2[__e]);
}
}
__lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal struct KindPulses_3 : Tl.IKindSpanValues<global::Game.StatClip>
{
public bool Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out global::Game.StatClip __v)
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
byte* __first0 = __row0 + sizeof(global::Game.StatTrack);
byte* __second0 = __def->FactorSpan == 0 ? null : __first0 + sizeof(global::Game.StatClip);
float __blend0 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len0 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within0 = (ushort)(__tick - __def->WindowStart);
sbyte __dir0 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_0(__row0, __first0, __second0, __blend0, __tick, __len0, __within0, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir0, __kflags, out var __t0, out var __cc0, out var __f0);
__v = global::Game.ChangeStat.Evaluate(in __f0);
__ok = true;
break;
}
}
if (!__ok) return false;
return true;
}
public void Combine(ref global::Game.StatClip total, in global::Game.StatClip next) { }
}
static void Lanes_3(__Store __ks, int __kid) { var __l = new Tl.KindLanes(0, false, sizeof(global::Game.StatClip)) { Lists = 0, Idles = false }; __ks.AddLanes(__kid, __l, true); }
internal static void Kind_4(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::Game.Motion* __c0, global::Game.JumpPower* __c1, global::Game.Stats* __c2, global::Game.InputState* __c3, global::Game.Trigger* __c4, global::Game.FootstepCue* __c5, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_4Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord); else Kind_4Walk<byte>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord); }
static void Kind_4Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::Game.Motion* __c0, global::Game.JumpPower* __c1, global::Game.Stats* __c2, global::Game.InputState* __c3, global::Game.Trigger* __c4, global::Game.FootstepCue* __c5, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("Game.Stride", sizeof(global::Game.Motion), "Game.Move.Evaluate:0", 0, out var __me, true);
var __kid = __ks.IndexOf("Game.Stride");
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
{ var __lf = default(KindParts_4); __ks.List<global::Game.Motion, KindParts_4>(__kid, __me, false, ref __lf); }
if (!__ks.HasLanes(__kid)) Lanes_4(__ks, __kid);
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
var __run = __pview.RunOf(__e); var __cnt = __pview.CountOf(__e);
var __smp = sizeof(TCrossing) > 1 ? __ks.SamplesOf(__e) : 0;
var __copies = __smp == 0 ? null : __ks.CrossingsOf(__e);
var __pulses = 0;
var __listed = __own && ((__g0 | __g2) >> __bit & 1) != 0;
var __sk = __smp == 0 ? 1 : Tl.KindRules.Depth(__copies, __smp);
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
var __sj = __batch.Substep;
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
for (var __x = (global::Game.Motion*)__at; __c > 0; __c--, __x++) { global::Game.Stride.Apply(in __x[0], ref __c0[__e]); }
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
global::Game.Motion __v = default;
switch (__r & 0xff)
{
case 0:
{
byte* __row4 = (byte*)__def->FrameRow;
byte* __first4 = __row4 + sizeof(global::Game.MoveTrack);
byte* __second4 = __def->FactorSpan == 0 ? null : __first4 + sizeof(global::Game.MoveClip);
float __blend4 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len4 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within4 = (ushort)(__tick - __def->WindowStart);
sbyte __dir4 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_4(__row4, __first4, __second4, __blend4, __tick, __len4, __within4, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir4, __kflags, out var __t4, out var __cc4, out var __f4);
__v = global::Game.Move.Evaluate(in __f4);
__ok = true;
break;
}
}
if (!__ok) continue;
global::Game.Stride.Apply(in __v, ref __c0[__e]);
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
global::Game.Motion __v = default;
__pulses++;
if (__en->Timeline == 0 || (__en->Flags & __KEF.Ready) != 0)
{
__v = __Unsafe.ReadUnaligned<global::Game.Motion>((byte*)__en + 8);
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
global::Game.Stride.Apply(in __v, ref __c0[__e]);
}
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_4_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::Game.Motion* __c0, global::Game.JumpPower* __c1, global::Game.Stats* __c2, global::Game.InputState* __c3, global::Game.Trigger* __c4, global::Game.FootstepCue* __c5, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_4_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord); else Kind_4_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __c2, __c3, __c4, __c5, __n, __firstWord, __endWord); }
static void Kind_4_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::Game.Motion* __c0, global::Game.JumpPower* __c1, global::Game.Stats* __c2, global::Game.InputState* __c3, global::Game.Trigger* __c4, global::Game.FootstepCue* __c5, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("Game.Stride", sizeof(global::Game.Motion), "Game.Move.Evaluate:0", 0, out var __me, true);
var __kid = __ks.IndexOf("Game.Stride");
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
{ var __lf = default(KindParts_4); __ks.List<global::Game.Motion, KindParts_4>(__kid, __me, false, ref __lf); }
if (!__ks.HasLanes(__kid)) Lanes_4(__ks, __kid);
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
var __run = __pview.RunOf(__e); var __cnt = __pview.CountOf(__e);
var __smp = sizeof(TCrossing) > 1 ? __ks.SamplesOf(__e) : 0;
var __copies = __smp == 0 ? null : __ks.CrossingsOf(__e);
var __pulses = 0;
var __listed = __own && ((__g0 | __g2) >> __bit & 1) != 0;
var __sk = __smp == 0 ? 1 : Tl.KindRules.Depth(__copies, __smp);
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
var __sj = __batch.Substep;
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
for (var __x = (global::Game.Motion*)__at; __c > 0; __c--, __x++) { global::Game.Stride.Apply(in __x[0], ref __c0[__e]); }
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
global::Game.Motion __v = default; var __r = (int)__cue->Case; var __ok = false;
switch (__r & 0xff)
{
case 0:
{
global::Game.MoveClip __cc4;
global::Game.MoveTrack __t4; global::Game.MoveClip __pf4, __ps4; Tl.Frame<global::Game.MoveTrack, global::Game.MoveClip> __f4;
if ((__cue->First | __cue->Second) == 0) __f4 = Cue_4(__cue, __tick, &__cc4);
else
{
var __first = players.Params.Copy(__cue->Row + sizeof(global::Game.MoveTrack), (byte*)&__pf4, sizeof(global::Game.MoveClip), __cue->Binds, __cue->First, __e); var __second = __cue->Blends ? players.Params.Copy(__cue->Row + sizeof(global::Game.MoveTrack) + sizeof(global::Game.MoveClip), (byte*)&__ps4, sizeof(global::Game.MoveClip), __cue->Binds, __cue->Second, __e) : null;
Frame_4(__cue->Row, __first, __second, __cue->Blend, __tick, __cue->Length, (ushort)(__tick - __cue->Start), __cue->Track, __cue->Duration, __cue->Direction, __FF.None, out __t4, out __cc4, out __f4);
}
__v = global::Game.Move.Evaluate(in __f4);
__ok = true;
break;
}
}
if (!__ok) continue;
global::Game.Stride.Apply(in __v, ref __c0[__e]);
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
global::Game.Motion __v = default;
switch (__r & 0xff)
{
case 0:
{
byte* __row4 = (byte*)__def->FrameRow;
byte* __first4 = __row4 + sizeof(global::Game.MoveTrack);
byte* __second4 = __def->FactorSpan == 0 ? null : __first4 + sizeof(global::Game.MoveClip);
float __blend4 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len4 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within4 = (ushort)(__tick - __def->WindowStart);
sbyte __dir4 = __backward ? (sbyte)-1 : (sbyte)1;
global::Game.MoveClip __pf4, __ps4;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first4 = players.Params.Copy(__first4, (byte*)&__pf4, sizeof(global::Game.MoveClip), __tl->Binds, __def->FirstBind, __e); if (__second4 != null) __second4 = players.Params.Copy(__second4, (byte*)&__ps4, sizeof(global::Game.MoveClip), __tl->Binds, __def->SecondBind, __e); }
Frame_4(__row4, __first4, __second4, __blend4, __tick, __len4, __within4, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir4, __kflags, out var __t4, out var __cc4, out var __f4);
__v = global::Game.Move.Evaluate(in __f4);
__ok = true;
break;
}
}
if (!__ok) continue;
global::Game.Stride.Apply(in __v, ref __c0[__e]);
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
global::Game.Motion __v = default;
__pulses++;
if (__en->Timeline == 0 || (__en->Flags & __KEF.Ready) != 0)
{
__v = __Unsafe.ReadUnaligned<global::Game.Motion>((byte*)__en + 8);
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
global::Game.Stride.Apply(in __v, ref __c0[__e]);
}
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal struct KindParts_4 : Tl.IKindSpanValues<global::Game.Motion>
{
public bool Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out global::Game.Motion __v)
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
byte* __row4 = (byte*)__def->FrameRow;
byte* __first4 = __row4 + sizeof(global::Game.MoveTrack);
byte* __second4 = __def->FactorSpan == 0 ? null : __first4 + sizeof(global::Game.MoveClip);
float __blend4 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len4 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within4 = (ushort)(__tick - __def->WindowStart);
sbyte __dir4 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_4(__row4, __first4, __second4, __blend4, __tick, __len4, __within4, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir4, __kflags, out var __t4, out var __cc4, out var __f4);
__v = global::Game.Move.Evaluate(in __f4);
__ok = true;
break;
}
}
if (!__ok) return false;
return true;
}
public void Combine(ref global::Game.Motion total, in global::Game.Motion next) { }
}
static void Lanes_4(__Store __ks, int __kid) { var __l = new Tl.KindLanes(0, false, sizeof(global::Game.Motion)) { Lists = 1, Idles = false }; __ks.AddLanes(__kid, __l, false); }
}
internal static unsafe class TlSystem_Runner_global__Game_Signals
{
internal static readonly (ulong, ulong, int, int, string, string)[] Shapes = new (ulong, ulong, int, int, string, string)[] { (1197982930946161443UL, 4690957979584057635UL, sizeof(global::Game.CueTrack), sizeof(global::Game.CueClip), "Game.CueTrack", "Game.CueClip"), (5754863215074304223UL, 5563776706581647651UL, sizeof(global::Game.StompTrack), sizeof(global::Game.StompClip), "Game.StompTrack", "Game.StompClip") };
internal static void Frame_0(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::Game.CueTrack track, out global::Game.CueClip clip, out Tl.Frame<global::Game.CueTrack, global::Game.CueClip> frame)
{
track = *(global::Game.CueTrack*)trackPtr;
clip = *(global::Game.CueClip*)firstPtr;
if (secondPtr != null)
{
global::Game.CueClip __second = *(global::Game.CueClip*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::Game.CueTrack, global::Game.CueClip>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_1(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::Game.StompTrack track, out global::Game.StompClip clip, out Tl.Frame<global::Game.StompTrack, global::Game.StompClip> frame)
{
track = *(global::Game.StompTrack*)trackPtr;
clip = *(global::Game.StompClip*)firstPtr;
if (secondPtr != null)
{
global::Game.StompClip __second = *(global::Game.StompClip*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::Game.StompTrack, global::Game.StompClip>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Run(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward, int __n, Tl.Events<global::Game.Cue> __ev0, Tl.Events<float> __ev1)
{
RunClose(world, players, forward, __n, __ev0, __ev1); RunEventRange(world, players, forward, __n, 0, 2147483647, __ev0, __ev1);
}
internal static void Kinds(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, int __n, int __firstWord, int __endWord)
{
}
internal static void RunClose(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward, int __n, Tl.Events<global::Game.Cue> __ev0, Tl.Events<float> __ev1)
{
if (players.Params.Bound != 0 && (world.Chains(1197982930946161443UL) || world.Chains(5754863215074304223UL))) RunCloseBound(world, players, forward, __n, __ev0, __ev1); else RunClosePlain(world, players, forward, __n, __ev0, __ev1);
}
internal static void RunClosePlain(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward, int __n, Tl.Events<global::Game.Cue> __ev0, Tl.Events<float> __ev1)
{
var __view = world.SystemView;
var __closing = players.Closing;
for (var __ci = 0; __ci < __closing->Count; __ci++)
{
__closing->Get(__ci, out var __e, out var __s, out var __pb);
var __interrupted = __s >= 0;
if (!__interrupted) { if (__e >= __n) continue; __s = ~__s; }
var __tl = Tl.LibraryViewReader.GetTimeline(in __view, new Tl.TimelineId(__pb.Timeline));
ushort __tick = __pb.Tick;
var __backward = forward ? (__pb.Flags & __PF.Reverse) != 0 : (__pb.Flags & __PF.Reverse) == 0;
if (__tl is null || __tl->Duration == 0) continue;
if (__tick >= __tl->Duration) __tick = (ushort)(__tl->Duration - 1);
var __stage = Tl.LibraryViewReader.StageAt(__tl, __tick); if (__stage == null) continue;
var __base = __interrupted ? __FF.Interrupted : ((__pb.Flags & __PF.StartPending) != 0 && __tick > 0) || (__pb.Flags & __PF.ReenterPending) != 0 ? __FF.Synthetic : __FF.None;
var __eb0 = __ev0; __eb0.Bind(__e, __s);
var __eb1 = __ev1; __eb1.Bind(__e, __s);
for (var __i = 0; __i < __stage->StepCount; __i++)
{
var __def = __stage->Steps + __i; if (__tick < __def->WindowStart || __tick >= __def->WindowEnd) continue;
if (!__interrupted && __def->PairKey == 1197982930946161443UL)
{
byte* __row0 = (byte*)__def->FrameRow;
byte* __first0 = __row0 + sizeof(global::Game.CueTrack);
byte* __second0 = __def->FactorSpan == 0 ? null : __first0 + sizeof(global::Game.CueClip);
float __blend0 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len0 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within0 = (ushort)(__tick - __def->WindowStart);
sbyte __dir0 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_0(__row0, __first0, __second0, __blend0, __tick, __len0, __within0, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir0, __base, out var __t0, out var __cc0, out var __f0);
if (!__interrupted && __tick == __def->WindowStart && (__pb.Flags & __PF.ReenterPending) == 0) global::Game.Cues.OnClipStart(in __f0, ref __eb0);
}
if (!__interrupted && __def->PairKey == 5754863215074304223UL)
{
byte* __row1 = (byte*)__def->FrameRow;
byte* __first1 = __row1 + sizeof(global::Game.StompTrack);
byte* __second1 = __def->FactorSpan == 0 ? null : __first1 + sizeof(global::Game.StompClip);
float __blend1 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len1 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within1 = (ushort)(__tick - __def->WindowStart);
sbyte __dir1 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_1(__row1, __first1, __second1, __blend1, __tick, __len1, __within1, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir1, __base, out var __t1, out var __cc1, out var __f1);
if (!__interrupted) global::Game.Stomp.ExecuteActive(in __f1, ref __eb1);
}
}
}
}
internal static void RunCloseBound(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward, int __n, Tl.Events<global::Game.Cue> __ev0, Tl.Events<float> __ev1)
{
var __view = world.SystemView;
var __closing = players.Closing;
for (var __ci = 0; __ci < __closing->Count; __ci++)
{
__closing->Get(__ci, out var __e, out var __s, out var __pb);
var __interrupted = __s >= 0;
if (!__interrupted) { if (__e >= __n) continue; __s = ~__s; }
var __tl = Tl.LibraryViewReader.GetTimeline(in __view, new Tl.TimelineId(__pb.Timeline));
ushort __tick = __pb.Tick;
var __backward = forward ? (__pb.Flags & __PF.Reverse) != 0 : (__pb.Flags & __PF.Reverse) == 0;
if (__tl is null || __tl->Duration == 0) continue;
if (__tick >= __tl->Duration) __tick = (ushort)(__tl->Duration - 1);
var __stage = Tl.LibraryViewReader.StageAt(__tl, __tick); if (__stage == null) continue;
var __base = __interrupted ? __FF.Interrupted : ((__pb.Flags & __PF.StartPending) != 0 && __tick > 0) || (__pb.Flags & __PF.ReenterPending) != 0 ? __FF.Synthetic : __FF.None;
var __eb0 = __ev0; __eb0.Bind(__e, __s);
var __eb1 = __ev1; __eb1.Bind(__e, __s);
for (var __i = 0; __i < __stage->StepCount; __i++)
{
var __def = __stage->Steps + __i; if (__tick < __def->WindowStart || __tick >= __def->WindowEnd) continue;
if (!__interrupted && __def->PairKey == 1197982930946161443UL)
{
byte* __row0 = (byte*)__def->FrameRow;
byte* __first0 = __row0 + sizeof(global::Game.CueTrack);
byte* __second0 = __def->FactorSpan == 0 ? null : __first0 + sizeof(global::Game.CueClip);
float __blend0 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len0 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within0 = (ushort)(__tick - __def->WindowStart);
sbyte __dir0 = __backward ? (sbyte)-1 : (sbyte)1;
global::Game.CueClip __pf0, __ps0;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first0 = players.Params.Copy(__first0, (byte*)&__pf0, sizeof(global::Game.CueClip), __tl->Binds, __def->FirstBind, __e); if (__second0 != null) __second0 = players.Params.Copy(__second0, (byte*)&__ps0, sizeof(global::Game.CueClip), __tl->Binds, __def->SecondBind, __e); }
Frame_0(__row0, __first0, __second0, __blend0, __tick, __len0, __within0, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir0, __base, out var __t0, out var __cc0, out var __f0);
if (!__interrupted && __tick == __def->WindowStart && (__pb.Flags & __PF.ReenterPending) == 0) global::Game.Cues.OnClipStart(in __f0, ref __eb0);
}
if (!__interrupted && __def->PairKey == 5754863215074304223UL)
{
byte* __row1 = (byte*)__def->FrameRow;
byte* __first1 = __row1 + sizeof(global::Game.StompTrack);
byte* __second1 = __def->FactorSpan == 0 ? null : __first1 + sizeof(global::Game.StompClip);
float __blend1 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len1 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within1 = (ushort)(__tick - __def->WindowStart);
sbyte __dir1 = __backward ? (sbyte)-1 : (sbyte)1;
global::Game.StompClip __pf1, __ps1;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first1 = players.Params.Copy(__first1, (byte*)&__pf1, sizeof(global::Game.StompClip), __tl->Binds, __def->FirstBind, __e); if (__second1 != null) __second1 = players.Params.Copy(__second1, (byte*)&__ps1, sizeof(global::Game.StompClip), __tl->Binds, __def->SecondBind, __e); }
Frame_1(__row1, __first1, __second1, __blend1, __tick, __len1, __within1, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir1, __base, out var __t1, out var __cc1, out var __f1);
if (!__interrupted) global::Game.Stomp.ExecuteActive(in __f1, ref __eb1);
}
}
}
}
internal static void RunEventRange(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward, int __n, int __firstWord, int __endWord, Tl.Events<global::Game.Cue> __ev0, Tl.Events<float> __ev1)
{
if (players.Params.Bound != 0 && (world.Chains(1197982930946161443UL) || world.Chains(5754863215074304223UL))) RunEventRangeBound(world, players, forward, __n, __firstWord, __endWord, __ev0, __ev1); else RunEventRangePlain(world, players, forward, __n, __firstWord, __endWord, __ev0, __ev1);
}
internal static void RunEventRangePlain(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward, int __n, int __firstWord, int __endWord, Tl.Events<global::Game.Cue> __ev0, Tl.Events<float> __ev1)
{
var __view = world.SystemView; var __pview = players.SystemView;
var __eks = players.Kinds; var __ehs = __eks != null && __eks.HasSamples;
var __keys = stackalloc ulong[4]; __keys[0] = 1197982930946161443UL; __keys[1] = 1UL; __keys[2] = 5754863215074304223UL; __keys[3] = 4UL; var __ear = __eks == null ? -1 : __eks.Listen(__keys, 2, forward);
var __room = stackalloc byte[(__ear < 0 ? 0 : __eks.EarRoom) + 64]; __room += -(long)__room & 63;
var __pl = __ear < 0 ? players.SystemPlaying : __eks.Playing; var __w1 = __endWord < players.PlayingWords ? __endWord : players.PlayingWords;
for (var __w = __firstWord; __w < __w1; __w++)
{
var __b = __pl[__w]; var __own = 0ul; if (__ear >= 0 && __b != 0) __b = __eks.Heard(__ear, __w, __b, __room, out __own);
for (; __b != 0; __b &= __b - 1)
{
var __e = (__w << 6) + __Store.TrailingZeros(__b);
if (__e >= __n) continue;
#if TL_CHECKED
Tl.Checked.Visited();
#endif
var __mine = (__own >> (__e & 63) & 1) != 0; if (__mine) players.Settle(__e);
var __count = __pview.CountOf(__e); var __prun = __pview.RunOf(__e);
var __smp = __ehs ? __eks.SamplesOf(__e) : 0; var __pcs = __smp == 0 ? null : __eks.CrossingsOf(__e); ushort __pq = 0;
for (var __s = 0; __s < __count; __s++)
{
if (__mine && !__eks.Hears(__ear, __e, __s)) continue;
var __ps = __prun + __s;
var __pb = *__ps; __pb.Tick = __pview.TickOf(__ps);
var __pk = 1; Tl.KindCrossing* __pc = null; var __pw = false;
if (__pq < __smp && __pcs[__pq].Slot == __s)
{
__pc = __pcs + __pq++; while (__pq < __smp && __pcs[__pq].Slot == __s) __pq++; __pk = (int)(__pcs + __pq - __pc);
}
else if (__pb.Rate != 0)
{
__pk = Tl.PlaybackRules.Crossed(in __pb);
if (__pk > 1) { __pw = __eks == null && (__pk = Tl.PlaybackRules.Rewind(ref __pb, __pk, __view.Timelines, __view.TimelineCount, forward)) != 0; if (!__pw) __pk = 1; }
}
for (var __j = 0; __j < __pk; __j++)
{
if (__pc != null) __pb = __pc[__j].AsPlayback(); else if (__pw) Tl.PlaybackRules.Advance(ref __pb, __view.Timelines, __view.TimelineCount, forward);
if (__pb.Timeline == 0 || (__pb.Flags & (__PF.Ended | __PF.Paused | __PF.Stopping)) != 0 && !Tl.PlaybackRules.Resumes(__pb.Flags, forward)) continue;
var __tl = Tl.LibraryViewReader.GetTimeline(in __view, new Tl.TimelineId(__pb.Timeline));
ushort __tick = __pb.Tick;
var __backward = forward ? (__pb.Flags & __PF.Reverse) != 0 : (__pb.Flags & __PF.Reverse) == 0;
if (__tl is null || __tl->Duration == 0) continue;
var __stage = Tl.LibraryViewReader.StageAt(__tl, __tick); if (__stage == null) continue;
var __base = ((__pb.Flags & __PF.StartPending) != 0 && __tick > 0) || (__pb.Flags & __PF.ReenterPending) != 0 ? __FF.Synthetic : __FF.None;
var __eb0 = __ev0; __eb0.Bind(__e, __s);
var __eb1 = __ev1; __eb1.Bind(__e, __s);
for (var __i = 0; __i < __stage->StepCount; __i++)
{
var __def = __stage->Steps + __i; if (__tick < __def->WindowStart || __tick >= __def->WindowEnd) continue;
if (__def->PairKey == 1197982930946161443UL)
{
byte* __row0 = (byte*)__def->FrameRow;
byte* __first0 = __row0 + sizeof(global::Game.CueTrack);
byte* __second0 = __def->FactorSpan == 0 ? null : __first0 + sizeof(global::Game.CueClip);
float __blend0 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len0 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within0 = (ushort)(__tick - __def->WindowStart);
sbyte __dir0 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_0(__row0, __first0, __second0, __blend0, __tick, __len0, __within0, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir0, __base, out var __t0, out var __cc0, out var __f0);
if (__tick == __def->WindowStart && (__pb.Flags & __PF.ReenterPending) == 0) global::Game.Cues.OnClipStart(in __f0, ref __eb0);
}
if (__def->PairKey == 5754863215074304223UL)
{
byte* __row1 = (byte*)__def->FrameRow;
byte* __first1 = __row1 + sizeof(global::Game.StompTrack);
byte* __second1 = __def->FactorSpan == 0 ? null : __first1 + sizeof(global::Game.StompClip);
float __blend1 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len1 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within1 = (ushort)(__tick - __def->WindowStart);
sbyte __dir1 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_1(__row1, __first1, __second1, __blend1, __tick, __len1, __within1, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir1, __base, out var __t1, out var __cc1, out var __f1);
global::Game.Stomp.ExecuteActive(in __f1, ref __eb1);
}
}
}
}
}
}
}
internal static void RunEventRangeBound(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward, int __n, int __firstWord, int __endWord, Tl.Events<global::Game.Cue> __ev0, Tl.Events<float> __ev1)
{
var __view = world.SystemView; var __pview = players.SystemView;
var __eks = players.Kinds; var __ehs = __eks != null && __eks.HasSamples;
var __keys = stackalloc ulong[4]; __keys[0] = 1197982930946161443UL; __keys[1] = 1UL; __keys[2] = 5754863215074304223UL; __keys[3] = 4UL; var __ear = __eks == null ? -1 : __eks.Listen(__keys, 2, forward);
var __room = stackalloc byte[(__ear < 0 ? 0 : __eks.EarRoom) + 64]; __room += -(long)__room & 63;
var __pl = __ear < 0 ? players.SystemPlaying : __eks.Playing; var __w1 = __endWord < players.PlayingWords ? __endWord : players.PlayingWords;
for (var __w = __firstWord; __w < __w1; __w++)
{
var __b = __pl[__w]; var __own = 0ul; if (__ear >= 0 && __b != 0) __b = __eks.Heard(__ear, __w, __b, __room, out __own);
for (; __b != 0; __b &= __b - 1)
{
var __e = (__w << 6) + __Store.TrailingZeros(__b);
if (__e >= __n) continue;
#if TL_CHECKED
Tl.Checked.Visited();
#endif
var __mine = (__own >> (__e & 63) & 1) != 0; if (__mine) players.Settle(__e);
var __count = __pview.CountOf(__e); var __prun = __pview.RunOf(__e);
var __smp = __ehs ? __eks.SamplesOf(__e) : 0; var __pcs = __smp == 0 ? null : __eks.CrossingsOf(__e); ushort __pq = 0;
for (var __s = 0; __s < __count; __s++)
{
if (__mine && !__eks.Hears(__ear, __e, __s)) continue;
var __ps = __prun + __s;
var __pb = *__ps; __pb.Tick = __pview.TickOf(__ps);
var __pk = 1; Tl.KindCrossing* __pc = null; var __pw = false;
if (__pq < __smp && __pcs[__pq].Slot == __s)
{
__pc = __pcs + __pq++; while (__pq < __smp && __pcs[__pq].Slot == __s) __pq++; __pk = (int)(__pcs + __pq - __pc);
}
else if (__pb.Rate != 0)
{
__pk = Tl.PlaybackRules.Crossed(in __pb);
if (__pk > 1) { __pw = __eks == null && (__pk = Tl.PlaybackRules.Rewind(ref __pb, __pk, __view.Timelines, __view.TimelineCount, forward)) != 0; if (!__pw) __pk = 1; }
}
for (var __j = 0; __j < __pk; __j++)
{
if (__pc != null) __pb = __pc[__j].AsPlayback(); else if (__pw) Tl.PlaybackRules.Advance(ref __pb, __view.Timelines, __view.TimelineCount, forward);
if (__pb.Timeline == 0 || (__pb.Flags & (__PF.Ended | __PF.Paused | __PF.Stopping)) != 0 && !Tl.PlaybackRules.Resumes(__pb.Flags, forward)) continue;
var __tl = Tl.LibraryViewReader.GetTimeline(in __view, new Tl.TimelineId(__pb.Timeline));
ushort __tick = __pb.Tick;
var __backward = forward ? (__pb.Flags & __PF.Reverse) != 0 : (__pb.Flags & __PF.Reverse) == 0;
if (__tl is null || __tl->Duration == 0) continue;
var __stage = Tl.LibraryViewReader.StageAt(__tl, __tick); if (__stage == null) continue;
var __base = ((__pb.Flags & __PF.StartPending) != 0 && __tick > 0) || (__pb.Flags & __PF.ReenterPending) != 0 ? __FF.Synthetic : __FF.None;
var __eb0 = __ev0; __eb0.Bind(__e, __s);
var __eb1 = __ev1; __eb1.Bind(__e, __s);
for (var __i = 0; __i < __stage->StepCount; __i++)
{
var __def = __stage->Steps + __i; if (__tick < __def->WindowStart || __tick >= __def->WindowEnd) continue;
if (__def->PairKey == 1197982930946161443UL)
{
byte* __row0 = (byte*)__def->FrameRow;
byte* __first0 = __row0 + sizeof(global::Game.CueTrack);
byte* __second0 = __def->FactorSpan == 0 ? null : __first0 + sizeof(global::Game.CueClip);
float __blend0 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len0 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within0 = (ushort)(__tick - __def->WindowStart);
sbyte __dir0 = __backward ? (sbyte)-1 : (sbyte)1;
global::Game.CueClip __pf0, __ps0;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first0 = players.Params.Copy(__first0, (byte*)&__pf0, sizeof(global::Game.CueClip), __tl->Binds, __def->FirstBind, __e); if (__second0 != null) __second0 = players.Params.Copy(__second0, (byte*)&__ps0, sizeof(global::Game.CueClip), __tl->Binds, __def->SecondBind, __e); }
Frame_0(__row0, __first0, __second0, __blend0, __tick, __len0, __within0, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir0, __base, out var __t0, out var __cc0, out var __f0);
if (__tick == __def->WindowStart && (__pb.Flags & __PF.ReenterPending) == 0) global::Game.Cues.OnClipStart(in __f0, ref __eb0);
}
if (__def->PairKey == 5754863215074304223UL)
{
byte* __row1 = (byte*)__def->FrameRow;
byte* __first1 = __row1 + sizeof(global::Game.StompTrack);
byte* __second1 = __def->FactorSpan == 0 ? null : __first1 + sizeof(global::Game.StompClip);
float __blend1 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len1 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within1 = (ushort)(__tick - __def->WindowStart);
sbyte __dir1 = __backward ? (sbyte)-1 : (sbyte)1;
global::Game.StompClip __pf1, __ps1;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first1 = players.Params.Copy(__first1, (byte*)&__pf1, sizeof(global::Game.StompClip), __tl->Binds, __def->FirstBind, __e); if (__second1 != null) __second1 = players.Params.Copy(__second1, (byte*)&__ps1, sizeof(global::Game.StompClip), __tl->Binds, __def->SecondBind, __e); }
Frame_1(__row1, __first1, __second1, __blend1, __tick, __len1, __within1, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir1, __base, out var __t1, out var __cc1, out var __f1);
global::Game.Stomp.ExecuteActive(in __f1, ref __eb1);
}
}
}
}
}
}
}
}
}
namespace Game
{
partial struct Movement
{
public unsafe void Run(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward = true)
{
if (world is null) throw new System.ArgumentNullException(nameof(world));
if (players is null) throw new System.ArgumentNullException(nameof(players));
world.Expect(TlSystems.TlSystem_Runner_global__Game_Movement.Shapes);
players.Kinds?.Sync(world);
var __bind = players.Kinds; if (__bind != null) { if (this.Motion.IsEmpty) this.Motion = __bind.Column<global::Game.Motion>(); if (this.JumpPower.IsEmpty) this.JumpPower = __bind.Column<global::Game.JumpPower>(); if (this.Stats.IsEmpty) this.Stats = __bind.Column<global::Game.Stats>(); if (this.Input.IsEmpty) this.Input = __bind.Column<global::Game.InputState>(); if (this.Triggers.IsEmpty) this.Triggers = __bind.Column<global::Game.Trigger>(); if (this.Footsteps.IsEmpty) this.Footsteps = __bind.Column<global::Game.FootstepCue>(); }
int __len = players.EntityCapacity;
__len = this.Motion.Length;
if (this.JumpPower.Length != __len) throw new System.ArgumentException("global::Game.Movement: column JumpPower lengths differ.");
if (this.Stats.Length != __len) throw new System.ArgumentException("global::Game.Movement: column Stats lengths differ.");
if (this.Input.Length != __len) throw new System.ArgumentException("global::Game.Movement: column Input lengths differ.");
if (this.Triggers.Length != __len) throw new System.ArgumentException("global::Game.Movement: column Triggers lengths differ.");
if (this.Footsteps.Length != __len) throw new System.ArgumentException("global::Game.Movement: column Footsteps lengths differ.");
if (__len > players.EntityCapacity) throw new System.ArgumentException("global::Game.Movement: column length exceeds table capacity.");
fixed (global::Game.Motion* __p0 = this.Motion)
{
fixed (global::Game.JumpPower* __p1 = this.JumpPower)
{
fixed (global::Game.Stats* __p2 = this.Stats)
{
fixed (global::Game.InputState* __p3 = this.Input)
{
fixed (global::Game.Trigger* __p4 = this.Triggers)
{
fixed (global::Game.FootstepCue* __p5 = this.Footsteps)
{
TlSystems.TlSystem_Runner_global__Game_Movement.Run(world, players, forward, __p0, __p1, __p2, __p3, __p4, __p5, __len);
}
}
}
}
}
}
}
unsafe struct __PS { public System.IntPtr __w; public System.IntPtr __p;
public global::Game.Motion* __c0;
public global::Game.JumpPower* __c1;
public global::Game.Stats* __c2;
public global::Game.InputState* __c3;
public global::Game.Trigger* __c4;
public global::Game.FootstepCue* __c5;
public int __n; public int __forward;
}
static unsafe void __PChunk(void* __p, int __fw, int __ew, int __chunk) { var __s = (__PS*)__p; var world = (Tl.TimelineWorld)Tl.TlWorkers.Target(__s->__w); var players = (Tl.PlaybackTable)Tl.TlWorkers.Target(__s->__p); var forward = __s->__forward != 0;
var __ks = players.Kinds; if (__ks != null) TlSystems.TlSystem_Runner_global__Game_Movement.Kinds(world, players, __ks, forward, __s->__c0, __s->__c1, __s->__c2, __s->__c3, __s->__c4, __s->__c5, __s->__n, __fw, __ew);
}
public unsafe void Run(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward, Tl.TlWorkers workers)
{
if (world is null) throw new System.ArgumentNullException(nameof(world)); if (players is null) throw new System.ArgumentNullException(nameof(players)); if (workers is null) throw new System.ArgumentNullException(nameof(workers));
world.Expect(TlSystems.TlSystem_Runner_global__Game_Movement.Shapes);
players.Kinds?.Sync(world);
var __bind = players.Kinds; if (__bind != null) { if (this.Motion.IsEmpty) this.Motion = __bind.Column<global::Game.Motion>(); if (this.JumpPower.IsEmpty) this.JumpPower = __bind.Column<global::Game.JumpPower>(); if (this.Stats.IsEmpty) this.Stats = __bind.Column<global::Game.Stats>(); if (this.Input.IsEmpty) this.Input = __bind.Column<global::Game.InputState>(); if (this.Triggers.IsEmpty) this.Triggers = __bind.Column<global::Game.Trigger>(); if (this.Footsteps.IsEmpty) this.Footsteps = __bind.Column<global::Game.FootstepCue>(); }
int __len = players.EntityCapacity;
__len = this.Motion.Length;
if (this.JumpPower.Length != __len) throw new System.ArgumentException("global::Game.Movement: column JumpPower lengths differ.");
if (this.Stats.Length != __len) throw new System.ArgumentException("global::Game.Movement: column Stats lengths differ.");
if (this.Input.Length != __len) throw new System.ArgumentException("global::Game.Movement: column Input lengths differ.");
if (this.Triggers.Length != __len) throw new System.ArgumentException("global::Game.Movement: column Triggers lengths differ.");
if (this.Footsteps.Length != __len) throw new System.ArgumentException("global::Game.Movement: column Footsteps lengths differ.");
if (__len > players.EntityCapacity) throw new System.ArgumentException("global::Game.Movement: column length exceeds table capacity.");
fixed (global::Game.Motion* __p0 = this.Motion)
{
fixed (global::Game.JumpPower* __p1 = this.JumpPower)
{
fixed (global::Game.Stats* __p2 = this.Stats)
{
fixed (global::Game.InputState* __p3 = this.Input)
{
fixed (global::Game.Trigger* __p4 = this.Triggers)
{
fixed (global::Game.FootstepCue* __p5 = this.Footsteps)
{
if (workers.WorkerCount == 1) { TlSystems.TlSystem_Runner_global__Game_Movement.Run(world, players, forward, __p0, __p1, __p2, __p3, __p4, __p5, __len); return; }
var __words = players.PlayingWords; var __ch = System.Math.Min(workers.WorkerCount * 8, __words); if (__ch <= 0) return; var __ends = stackalloc int[__ch]; Tl.TlWorkers.Split(players.Kinds != null ? players.Kinds.Playing : players.SystemPlaying, __words, __ends, __ch);
var __st = new __PS { __c0 = __p0, __c1 = __p1, __c2 = __p2, __c3 = __p3, __c4 = __p4, __c5 = __p5, __n = __len, __forward = forward ? 1 : 0 };
var __wh = Tl.TlWorkers.Pin(world); var __ph = Tl.TlWorkers.Pin(players); __st.__w = __wh; __st.__p = __ph; try { workers.Run(&__PChunk, &__st, __ends, __ch); } finally { Tl.TlWorkers.Free(__wh); Tl.TlWorkers.Free(__ph); }
if (players.Kinds != null)
{
players.Kinds.ClearPulseHits(players.Kinds.IndexOf("Game.Footstep"), __len);
players.Kinds.ClearPulseHits(players.Kinds.IndexOf("Game.StatChange"), __len);
}
}
}
}
}
}
}
}
}
}
namespace Game
{
partial struct Signals
{
public unsafe void Run(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward = true)
{
if (world is null) throw new System.ArgumentNullException(nameof(world));
if (players is null) throw new System.ArgumentNullException(nameof(players));
world.Expect(TlSystems.TlSystem_Runner_global__Game_Signals.Shapes);
players.Kinds?.Sync(world);
int __len = players.EntityCapacity;
if (__len > players.EntityCapacity) throw new System.ArgumentException("global::Game.Signals: column length exceeds table capacity.");
TlSystems.TlSystem_Runner_global__Game_Signals.Run(world, players, forward, __len, this.Cues, this.Hits);
}
unsafe struct __PS { public System.IntPtr __w; public System.IntPtr __p;
public int __n; public int __forward;
public Tl.Events<global::Game.Cue>* __ev0;
public Tl.Events<float>* __ev1;
}
static unsafe void __PChunk(void* __p, int __fw, int __ew, int __chunk) { var __s = (__PS*)__p; var world = (Tl.TimelineWorld)Tl.TlWorkers.Target(__s->__w); var players = (Tl.PlaybackTable)Tl.TlWorkers.Target(__s->__p); var forward = __s->__forward != 0;
Tl.Events<global::Game.Cue> __se0 = __s->__ev0[__chunk].Writer;
Tl.Events<float> __se1 = __s->__ev1[__chunk].Writer;
TlSystems.TlSystem_Runner_global__Game_Signals.RunEventRange(world, players, forward, __s->__n, __fw, __ew, __se0, __se1);
}
public unsafe void Run(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward, Tl.TlWorkers workers)
{
if (world is null) throw new System.ArgumentNullException(nameof(world)); if (players is null) throw new System.ArgumentNullException(nameof(players)); if (workers is null) throw new System.ArgumentNullException(nameof(workers));
world.Expect(TlSystems.TlSystem_Runner_global__Game_Signals.Shapes);
players.Kinds?.Sync(world);
int __len = players.EntityCapacity;
if (__len > players.EntityCapacity) throw new System.ArgumentException("global::Game.Signals: column length exceeds table capacity.");
if (workers.WorkerCount == 1) { TlSystems.TlSystem_Runner_global__Game_Signals.Run(world, players, forward, __len, this.Cues, this.Hits); return; }
TlSystems.TlSystem_Runner_global__Game_Signals.RunClose(world, players, forward, __len, this.Cues, this.Hits);
var __words = players.PlayingWords; var __ch = System.Math.Min(workers.WorkerCount * 8, __words); if (__ch <= 0) return; var __ends = stackalloc int[__ch]; Tl.TlWorkers.Split(players.Kinds != null ? players.Kinds.Playing : players.SystemPlaying, __words, __ends, __ch);
var __segs0 = stackalloc Tl.Events<global::Game.Cue>[__ch]; new System.Span<Tl.Events<global::Game.Cue>>(__segs0, __ch).Clear();
var __segs1 = stackalloc Tl.Events<float>[__ch]; new System.Span<Tl.Events<float>>(__segs1, __ch).Clear();
try {
for (var __i = 0; __i < __ch; __i++) __segs0[__i] = new Tl.Events<global::Game.Cue>(128);
for (var __i = 0; __i < __ch; __i++) __segs1[__i] = new Tl.Events<float>(128);
var __st = new __PS { __ev0 = __segs0, __ev1 = __segs1, __n = __len, __forward = forward ? 1 : 0 };
var __wh = Tl.TlWorkers.Pin(world); var __ph = Tl.TlWorkers.Pin(players); __st.__w = __wh; __st.__p = __ph; try { workers.Run(&__PChunk, &__st, __ends, __ch); } finally { Tl.TlWorkers.Free(__wh); Tl.TlWorkers.Free(__ph); }
this.Cues.ConcatSegments(__segs0, __ch);
this.Hits.ConcatSegments(__segs1, __ch);
} finally {
for (var __j = 0; __j < __ch; __j++) __segs0[__j].Dispose();
for (var __j = 0; __j < __ch; __j++) __segs1[__j].Dispose();
}
}
}
}
