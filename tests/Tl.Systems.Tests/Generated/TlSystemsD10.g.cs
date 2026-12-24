using __PF = Tl.PlaybackFlags;
using __FF = Tl.FrameFlags;
using __Store = Tl.KindStore;
using __KEF = Tl.KindEntryFlags;
using __Unsafe = System.Runtime.CompilerServices.Unsafe;
namespace TlSystems
{
internal sealed class TlCompiled_D10 { }
internal static unsafe class TlSystem_D10_global__D10_TwoTrack
{
internal static readonly (ulong, ulong, int, int, string, string)[] Shapes = new (ulong, ulong, int, int, string, string)[] { (16185761523353686663UL, 8053449879958646779UL, sizeof(global::D10.TwoTrackFoldTrack), sizeof(global::D10.TwoTrackFoldClip), "D10.TwoTrackFoldTrack", "D10.TwoTrackFoldClip") };
internal static void Frame_0(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::D10.TwoTrackFoldTrack track, out global::D10.TwoTrackFoldClip clip, out Tl.Frame<global::D10.TwoTrackFoldTrack, global::D10.TwoTrackFoldClip> frame)
{
track = *(global::D10.TwoTrackFoldTrack*)trackPtr;
clip = *(global::D10.TwoTrackFoldClip*)firstPtr;
if (secondPtr != null)
{
global::D10.TwoTrackFoldClip __second = *(global::D10.TwoTrackFoldClip*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::D10.TwoTrackFoldTrack, global::D10.TwoTrackFoldClip>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
static Tl.Frame<global::D10.TwoTrackFoldTrack, global::D10.TwoTrackFoldClip> Cue_0(Tl.KindCue* cue, ushort tick, global::D10.TwoTrackFoldClip* room)
{
var first = (global::D10.TwoTrackFoldClip*)(cue->Row + sizeof(global::D10.TwoTrackFoldTrack)); var within = (ushort)(tick - cue->Start);
if (cue->Blends)
{
var track = *(global::D10.TwoTrackFoldTrack*)cue->Row; var clip = *first;
{
global::D10.TwoTrackFoldClip __second = *(global::D10.TwoTrackFoldClip*)(first + 1);
track.Blend(in clip, in __second, cue->Blend, out clip);
}
*room = clip; first = room;
}
var __flags = (cue->Direction < 0 ? __FF.Reverse : __FF.None) | __FF.None;
if (within == 0) __flags |= __FF.ClipStart;
if (within == (ushort)(cue->Length - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(cue->Duration - 1)) __flags |= __FF.TimelineEnd;
return new Tl.Frame<global::D10.TwoTrackFoldTrack, global::D10.TwoTrackFoldClip>(in *(global::D10.TwoTrackFoldTrack*)cue->Row, in *first, tick, cue->Length, within, cue->Track, __flags);
}
internal static void Run(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward, float* __c0, int* __c1, int __n)
{
var __ks = players.Kinds;
if (__ks != null)
{
Kinds(world, players, __ks, forward, __c0, __c1, __n, 0, 2147483647);
}
}
internal static void Kinds(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord)
{
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("D10.TrackEffect"))) Kind_0_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_0(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
}
internal static void Kind_0(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_0Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_0Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_0Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("D10.TrackEffect", sizeof(float), "D10.TwoTrackFold.Evaluate:0", 0, out var __me, true);
var __kid = __ks.IndexOf("D10.TrackEffect");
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
{ var __lf = default(KindParts_0); __ks.List<float, KindParts_0>(__kid, __me, false, ref __lf); }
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
for (var __x = (float*)__at; __c > 0; __c--, __x++) { global::D10.TrackEffect.Apply(in __x[0], ref __c0[__e], ref __c1[__e]); }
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
byte* __row0 = (byte*)__def->FrameRow;
byte* __first0 = __row0 + sizeof(global::D10.TwoTrackFoldTrack);
byte* __second0 = __def->FactorSpan == 0 ? null : __first0 + sizeof(global::D10.TwoTrackFoldClip);
float __blend0 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len0 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within0 = (ushort)(__tick - __def->WindowStart);
sbyte __dir0 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_0(__row0, __first0, __second0, __blend0, __tick, __len0, __within0, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir0, __kflags, out var __t0, out var __cc0, out var __f0);
float __fd0_0 = default;
global::D10.TwoTrackFold.Fold(in __f0, out __fd0_0);
__v = global::D10.TwoTrackFold.Evaluate(in __fd0_0);
__ok = true;
break;
}
}
if (!__ok) continue;
global::D10.TrackEffect.Apply(in __v, ref __c0[__e], ref __c1[__e]);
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
global::D10.TrackEffect.Apply(in __v, ref __c0[__e], ref __c1[__e]);
}
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_0_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_0_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_0_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_0_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("D10.TrackEffect", sizeof(float), "D10.TwoTrackFold.Evaluate:0", 0, out var __me, true);
var __kid = __ks.IndexOf("D10.TrackEffect");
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
{ var __lf = default(KindParts_0); __ks.List<float, KindParts_0>(__kid, __me, false, ref __lf); }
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
for (var __x = (float*)__at; __c > 0; __c--, __x++) { global::D10.TrackEffect.Apply(in __x[0], ref __c0[__e], ref __c1[__e]); }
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
global::D10.TwoTrackFoldClip __cc0;
global::D10.TwoTrackFoldTrack __t0; global::D10.TwoTrackFoldClip __pf0, __ps0; Tl.Frame<global::D10.TwoTrackFoldTrack, global::D10.TwoTrackFoldClip> __f0;
if ((__cue->First | __cue->Second) == 0) __f0 = Cue_0(__cue, __tick, &__cc0);
else
{
var __first = players.Params.Copy(__cue->Row + sizeof(global::D10.TwoTrackFoldTrack), (byte*)&__pf0, sizeof(global::D10.TwoTrackFoldClip), __cue->Binds, __cue->First, __e); var __second = __cue->Blends ? players.Params.Copy(__cue->Row + sizeof(global::D10.TwoTrackFoldTrack) + sizeof(global::D10.TwoTrackFoldClip), (byte*)&__ps0, sizeof(global::D10.TwoTrackFoldClip), __cue->Binds, __cue->Second, __e) : null;
Frame_0(__cue->Row, __first, __second, __cue->Blend, __tick, __cue->Length, (ushort)(__tick - __cue->Start), __cue->Track, __cue->Duration, __cue->Direction, __FF.None, out __t0, out __cc0, out __f0);
}
float __fd0_0 = default;
global::D10.TwoTrackFold.Fold(in __f0, out __fd0_0);
__v = global::D10.TwoTrackFold.Evaluate(in __fd0_0);
__ok = true;
break;
}
}
if (!__ok) continue;
global::D10.TrackEffect.Apply(in __v, ref __c0[__e], ref __c1[__e]);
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
byte* __row0 = (byte*)__def->FrameRow;
byte* __first0 = __row0 + sizeof(global::D10.TwoTrackFoldTrack);
byte* __second0 = __def->FactorSpan == 0 ? null : __first0 + sizeof(global::D10.TwoTrackFoldClip);
float __blend0 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len0 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within0 = (ushort)(__tick - __def->WindowStart);
sbyte __dir0 = __backward ? (sbyte)-1 : (sbyte)1;
global::D10.TwoTrackFoldClip __pf0, __ps0;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first0 = players.Params.Copy(__first0, (byte*)&__pf0, sizeof(global::D10.TwoTrackFoldClip), __tl->Binds, __def->FirstBind, __e); if (__second0 != null) __second0 = players.Params.Copy(__second0, (byte*)&__ps0, sizeof(global::D10.TwoTrackFoldClip), __tl->Binds, __def->SecondBind, __e); }
Frame_0(__row0, __first0, __second0, __blend0, __tick, __len0, __within0, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir0, __kflags, out var __t0, out var __cc0, out var __f0);
float __fd0_0 = default;
global::D10.TwoTrackFold.Fold(in __f0, out __fd0_0);
__v = global::D10.TwoTrackFold.Evaluate(in __fd0_0);
__ok = true;
break;
}
}
if (!__ok) continue;
global::D10.TrackEffect.Apply(in __v, ref __c0[__e], ref __c1[__e]);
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
global::D10.TrackEffect.Apply(in __v, ref __c0[__e], ref __c1[__e]);
}
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal struct KindParts_0 : Tl.IKindSpanValues<float>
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
byte* __row0 = (byte*)__def->FrameRow;
byte* __first0 = __row0 + sizeof(global::D10.TwoTrackFoldTrack);
byte* __second0 = __def->FactorSpan == 0 ? null : __first0 + sizeof(global::D10.TwoTrackFoldClip);
float __blend0 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len0 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within0 = (ushort)(__tick - __def->WindowStart);
sbyte __dir0 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_0(__row0, __first0, __second0, __blend0, __tick, __len0, __within0, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir0, __kflags, out var __t0, out var __cc0, out var __f0);
float __fd0_0 = default;
global::D10.TwoTrackFold.Fold(in __f0, out __fd0_0);
__v = global::D10.TwoTrackFold.Evaluate(in __fd0_0);
__ok = true;
break;
}
}
if (!__ok) return false;
return true;
}
public void Combine(ref float total, in float next) { }
}
static void Lanes_0(__Store __ks, int __kid) { var __l = new Tl.KindLanes(0, false, sizeof(float)) { Lists = 1, Idles = false }; __ks.AddLanes(__kid, __l, false); }
}
}
namespace D10
{
partial struct TwoTrack
{
public unsafe void Run(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward = true)
{
if (world is null) throw new System.ArgumentNullException(nameof(world));
if (players is null) throw new System.ArgumentNullException(nameof(players));
world.Expect(TlSystems.TlSystem_D10_global__D10_TwoTrack.Shapes);
players.Kinds?.Sync(world);
var __bind = players.Kinds; if (__bind != null) { if (this.Total.IsEmpty) this.Total = __bind.Column<float>(); if (this.Runs.IsEmpty) this.Runs = __bind.Column<int>(); }
int __len = players.EntityCapacity;
__len = this.Total.Length;
if (this.Runs.Length != __len) throw new System.ArgumentException("global::D10.TwoTrack: column Runs lengths differ.");
if (__len > players.EntityCapacity) throw new System.ArgumentException("global::D10.TwoTrack: column length exceeds table capacity.");
fixed (float* __p0 = this.Total)
{
fixed (int* __p1 = this.Runs)
{
TlSystems.TlSystem_D10_global__D10_TwoTrack.Run(world, players, forward, __p0, __p1, __len);
}
}
}
unsafe struct __PS { public System.IntPtr __w; public System.IntPtr __p;
public float* __c0;
public int* __c1;
public int __n; public int __forward;
}
static unsafe void __PChunk(void* __p, int __fw, int __ew, int __chunk) { var __s = (__PS*)__p; var world = (Tl.TimelineWorld)Tl.TlWorkers.Target(__s->__w); var players = (Tl.PlaybackTable)Tl.TlWorkers.Target(__s->__p); var forward = __s->__forward != 0;
var __ks = players.Kinds; if (__ks != null) TlSystems.TlSystem_D10_global__D10_TwoTrack.Kinds(world, players, __ks, forward, __s->__c0, __s->__c1, __s->__n, __fw, __ew);
}
public unsafe void Run(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward, Tl.TlWorkers workers)
{
if (world is null) throw new System.ArgumentNullException(nameof(world)); if (players is null) throw new System.ArgumentNullException(nameof(players)); if (workers is null) throw new System.ArgumentNullException(nameof(workers));
world.Expect(TlSystems.TlSystem_D10_global__D10_TwoTrack.Shapes);
players.Kinds?.Sync(world);
var __bind = players.Kinds; if (__bind != null) { if (this.Total.IsEmpty) this.Total = __bind.Column<float>(); if (this.Runs.IsEmpty) this.Runs = __bind.Column<int>(); }
int __len = players.EntityCapacity;
__len = this.Total.Length;
if (this.Runs.Length != __len) throw new System.ArgumentException("global::D10.TwoTrack: column Runs lengths differ.");
if (__len > players.EntityCapacity) throw new System.ArgumentException("global::D10.TwoTrack: column length exceeds table capacity.");
fixed (float* __p0 = this.Total)
{
fixed (int* __p1 = this.Runs)
{
if (workers.WorkerCount == 1) { TlSystems.TlSystem_D10_global__D10_TwoTrack.Run(world, players, forward, __p0, __p1, __len); return; }
var __words = players.PlayingWords; var __ch = System.Math.Min(workers.WorkerCount * 8, __words); if (__ch <= 0) return; var __ends = stackalloc int[__ch]; Tl.TlWorkers.Split(players.Kinds != null ? players.Kinds.Playing : players.SystemPlaying, __words, __ends, __ch);
var __st = new __PS { __c0 = __p0, __c1 = __p1, __n = __len, __forward = forward ? 1 : 0 };
var __wh = Tl.TlWorkers.Pin(world); var __ph = Tl.TlWorkers.Pin(players); __st.__w = __wh; __st.__p = __ph; try { workers.Run(&__PChunk, &__st, __ends, __ch); } finally { Tl.TlWorkers.Free(__wh); Tl.TlWorkers.Free(__ph); }
}
}
}
}
}
