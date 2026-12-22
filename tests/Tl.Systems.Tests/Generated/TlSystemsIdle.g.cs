using __PF = Tl.PlaybackFlags;
using __FF = Tl.FrameFlags;
using __Store = Tl.KindStore;
using __KEF = Tl.KindEntryFlags;
using __Unsafe = System.Runtime.CompilerServices.Unsafe;
namespace TlSystems
{
internal sealed class TlCompiled_Idle { }
internal static unsafe class TlSystem_Idle_global__IdleGame_Stage
{
internal static void Frame_0(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::IdleGame.LineTrack track, out global::IdleGame.LineClip clip, out Tl.Frame<global::IdleGame.LineTrack, global::IdleGame.LineClip> frame)
{
track = *(global::IdleGame.LineTrack*)trackPtr;
clip = *(global::IdleGame.LineClip*)firstPtr;
if (secondPtr != null)
{
global::IdleGame.LineClip __second = *(global::IdleGame.LineClip*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::IdleGame.LineTrack, global::IdleGame.LineClip>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_1(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::IdleGame.ReelTrack track, out global::IdleGame.ReelClip clip, out Tl.Frame<global::IdleGame.ReelTrack, global::IdleGame.ReelClip> frame)
{
track = *(global::IdleGame.ReelTrack*)trackPtr;
clip = *(global::IdleGame.ReelClip*)firstPtr;
if (secondPtr != null)
{
global::IdleGame.ReelClip __second = *(global::IdleGame.ReelClip*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::IdleGame.ReelTrack, global::IdleGame.ReelClip>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Run(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward, global::IdleGame.Screen* __c0, int __n)
{
var __ks = players.Kinds;
if (__ks != null)
{
Kinds(world, players, __ks, forward, __c0, __n, 0, 2147483647);
}
}
internal static void Kinds(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::IdleGame.Screen* __c0, int __n, int __firstWord, int __endWord)
{
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("IdleGame.Caption"))) Kind_0_Bound(world, players, __ks, forward, __c0, __n, __firstWord, __endWord, false); else Kind_0(world, players, __ks, forward, __c0, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("IdleGame.Footage"))) Kind_1_Bound(world, players, __ks, forward, __c0, __n, __firstWord, __endWord, false); else Kind_1(world, players, __ks, forward, __c0, __n, __firstWord, __endWord);
}
internal static void Kind_0(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::IdleGame.Screen* __c0, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_0Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __n, __firstWord, __endWord); else Kind_0Walk<byte>(world, players, __ks, forward, __c0, __n, __firstWord, __endWord); }
static void Kind_0Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::IdleGame.Screen* __c0, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("IdleGame.Caption", sizeof(int), "IdleGame.Lines.Which:0", 0, out var __me);
var __kid = __ks.IndexOf("IdleGame.Caption");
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
for (var __kw = __firstWord; __kw < __endWord; __kw++)
{
var __kb = __kt->Enabled[__kw] & (__whole ? __kt->Active[__kw] | __lst[__kw] | __pl[__kw] : ~0ul);
while (__kb != 0)
{
var __row = (__kw << 6) + __Store.TrailingZeros(__kb);
__kb &= __kb - 1;
var __e = __kt->Entity[__row];
if (__e >= __n) continue;
var __len = (int)__kt->Length[__row];
byte* __data = __kt->Data(__row);
if (__pview.IsDense(__e)) players.Settle(__e);
var __run = __pview.RunOf(__e); var __cnt = __pview.CountOf(__e);
var __smp = sizeof(TCrossing) > 1 ? __ks.SamplesOf(__e) : 0;
var __copies = __smp == 0 ? null : __ks.CrossingsOf(__e);
var __pulses = 0;
var __listed = false;
var __sk = __smp == 0 ? 1 : Tl.KindRules.Depth(__copies, __smp);
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
var __sj = __batch.Substep;
int __total = default;
var __has = false;
if (__sj >= 0)
{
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
ref readonly var __sv = ref *(int*)(__vr + (__bk ? __kv->Back : __kv->Front));
if (__has) global::IdleGame.Caption.Combine(ref __total, in __sv);
else { __total = __sv; __has = true; }
}
}
else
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
int __v = default;
switch (__r & 0xff)
{
case 0:
{
byte* __row0 = (byte*)__def->FrameRow;
byte* __first0 = __row0 + sizeof(global::IdleGame.LineTrack);
byte* __second0 = __def->FactorSpan == 0 ? null : __first0 + sizeof(global::IdleGame.LineClip);
float __blend0 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len0 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within0 = (ushort)(__tick - __def->WindowStart);
sbyte __dir0 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_0(__row0, __first0, __second0, __blend0, __tick, __len0, __within0, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir0, __kflags, out var __t0, out var __cc0, out var __f0);
__v = global::IdleGame.Lines.Which(in __f0);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::IdleGame.Caption.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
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
if (!__ok) continue;
}
if (__has) global::IdleGame.Caption.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::IdleGame.Caption.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
for (var __kw = __firstWord; __kw < __endWord; __kw++)
{
var __kb = ~(__kt->Active[__kw] | __lst[__kw]) & __kt->Enabled[__kw];
while (__kb != 0)
{
var __e = __kt->Entity[(__kw << 6) + __Store.TrailingZeros(__kb)];
__kb &= __kb - 1;
if (__e >= __n) continue;
global::IdleGame.Caption.Idle(ref __c0[__e]);
}
}
}
}
}
internal static void Kind_0_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::IdleGame.Screen* __c0, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_0_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __n, __firstWord, __endWord, __only); else Kind_0_BoundWalk<byte>(world, players, __ks, forward, __c0, __n, __firstWord, __endWord, __only); }
static void Kind_0_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::IdleGame.Screen* __c0, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("IdleGame.Caption", sizeof(int), "IdleGame.Lines.Which:0", 0, out var __me);
var __kid = __ks.IndexOf("IdleGame.Caption");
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
var __ph = players.Params.Header; var __fed = __ks.FedByParams(__kid);
var __kfill = new KindFill { Store = __ks }; var __kv = __ks.SpanValues(__kid, __me, ref __kfill);
for (var __kw = __firstWord; __kw < __endWord; __kw++)
{
var __kb = __kt->Enabled[__kw] & (__whole ? __kt->Active[__kw] | __lst[__kw] | __pl[__kw] : ~0ul);
if (__only) __kb &= (uint)__kw < (uint)(__ph->Count + 63 >> 6) ? __ph->Words[__kw] : 0ul;
while (__kb != 0)
{
var __row = (__kw << 6) + __Store.TrailingZeros(__kb);
__kb &= __kb - 1;
var __e = __kt->Entity[__row];
if (__e >= __n) continue;
if (__only && ((uint)__e >= (uint)__ph->Count || __ph->Layouts[__e] == 0)) continue;
var __len = (int)__kt->Length[__row];
byte* __data = __kt->Data(__row);
if (__pview.IsDense(__e)) players.Settle(__e);
var __run = __pview.RunOf(__e); var __cnt = __pview.CountOf(__e);
var __smp = sizeof(TCrossing) > 1 ? __ks.SamplesOf(__e) : 0;
var __copies = __smp == 0 ? null : __ks.CrossingsOf(__e);
var __pulses = 0;
var __listed = false;
var __sk = __smp == 0 ? 1 : Tl.KindRules.Depth(__copies, __smp);
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
var __sj = __batch.Substep;
int __total = default;
var __has = false;
if (__sj >= 0)
{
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
ref readonly var __sv = ref *(int*)(__vr + (__bk ? __kv->Back : __kv->Front));
if (__has) global::IdleGame.Caption.Combine(ref __total, in __sv);
else { __total = __sv; __has = true; }
}
}
else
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
int __v = default;
switch (__r & 0xff)
{
case 0:
{
byte* __row0 = (byte*)__def->FrameRow;
byte* __first0 = __row0 + sizeof(global::IdleGame.LineTrack);
byte* __second0 = __def->FactorSpan == 0 ? null : __first0 + sizeof(global::IdleGame.LineClip);
float __blend0 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len0 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within0 = (ushort)(__tick - __def->WindowStart);
sbyte __dir0 = __backward ? (sbyte)-1 : (sbyte)1;
global::IdleGame.LineClip __pf0, __ps0;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first0 = players.Params.Copy(__first0, (byte*)&__pf0, sizeof(global::IdleGame.LineClip), __tl->Binds, __def->FirstBind, __e); if (__second0 != null) __second0 = players.Params.Copy(__second0, (byte*)&__ps0, sizeof(global::IdleGame.LineClip), __tl->Binds, __def->SecondBind, __e); }
Frame_0(__row0, __first0, __second0, __blend0, __tick, __len0, __within0, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir0, __kflags, out var __t0, out var __cc0, out var __f0);
__v = global::IdleGame.Lines.Which(in __f0);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::IdleGame.Caption.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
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
if (!__ok) continue;
}
if (__has) global::IdleGame.Caption.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::IdleGame.Caption.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
for (var __kw = __firstWord; __kw < __endWord; __kw++)
{
var __kb = ~(__kt->Active[__kw] | __lst[__kw]) & __kt->Enabled[__kw];
while (__kb != 0)
{
var __e = __kt->Entity[(__kw << 6) + __Store.TrailingZeros(__kb)];
__kb &= __kb - 1;
if (__e >= __n) continue;
global::IdleGame.Caption.Idle(ref __c0[__e]);
}
}
}
}
}
internal struct KindSpans_0 : Tl.IKindSpanValues<int>
{
int __last; bool __seen;
void __Law(in int __v)
{
int __a, __b;
__a = __v; __b = __v; __a = __v; global::IdleGame.Caption.Combine(ref __b, in __v); __Same(__a, __b);
if (__seen) { __a = __last; __b = __last; __a = __v; global::IdleGame.Caption.Combine(ref __b, in __v); __Same(__a, __b); }
__last = __v; __seen = true;
}
static void __Same(int __a, int __b)
{
if (__a != __b) throw new System.InvalidOperationException("Tl: kind 'IdleGame.Caption' declares Combine = Pick, but IdleGame.Caption.Combine gives a different result on values from the library; fix Combine or the declaration.");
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
byte* __first0 = __row0 + sizeof(global::IdleGame.LineTrack);
byte* __second0 = __def->FactorSpan == 0 ? null : __first0 + sizeof(global::IdleGame.LineClip);
float __blend0 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len0 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within0 = (ushort)(__tick - __def->WindowStart);
sbyte __dir0 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_0(__row0, __first0, __second0, __blend0, __tick, __len0, __within0, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir0, __kflags, out var __t0, out var __cc0, out var __f0);
__v = global::IdleGame.Lines.Which(in __f0);
__ok = true;
break;
}
}
if (!__ok) return false;
return true;
}
public void Combine(ref int total, in int next) { var __a = total; __a = next; global::IdleGame.Caption.Combine(ref total, in next); __Same(__a, total); }
}
internal static void Kind_1(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::IdleGame.Screen* __c0, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_1Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __n, __firstWord, __endWord); else Kind_1Walk<byte>(world, players, __ks, forward, __c0, __n, __firstWord, __endWord); }
static void Kind_1Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::IdleGame.Screen* __c0, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("IdleGame.Footage", sizeof(int), "IdleGame.Reels.Which:0", 0, out var __me);
var __kid = __ks.IndexOf("IdleGame.Footage");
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
for (var __kw = __firstWord; __kw < __endWord; __kw++)
{
var __kb = __kt->Enabled[__kw] & (__whole ? __kt->Active[__kw] | __lst[__kw] | __pl[__kw] : ~0ul);
while (__kb != 0)
{
var __row = (__kw << 6) + __Store.TrailingZeros(__kb);
__kb &= __kb - 1;
var __e = __kt->Entity[__row];
if (__e >= __n) continue;
var __len = (int)__kt->Length[__row];
byte* __data = __kt->Data(__row);
if (__pview.IsDense(__e)) players.Settle(__e);
var __run = __pview.RunOf(__e); var __cnt = __pview.CountOf(__e);
var __smp = sizeof(TCrossing) > 1 ? __ks.SamplesOf(__e) : 0;
var __copies = __smp == 0 ? null : __ks.CrossingsOf(__e);
var __pulses = 0;
var __listed = false;
var __sk = __smp == 0 ? 1 : Tl.KindRules.Depth(__copies, __smp);
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
var __sj = __batch.Substep;
int __total = default;
var __has = false;
if (__sj >= 0)
{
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
ref readonly var __sv = ref *(int*)(__vr + (__bk ? __kv->Back : __kv->Front));
if (__has) global::IdleGame.Footage.Combine(ref __total, in __sv);
else { __total = __sv; __has = true; }
}
}
else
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
int __v = default;
switch (__r & 0xff)
{
case 0:
{
byte* __row1 = (byte*)__def->FrameRow;
byte* __first1 = __row1 + sizeof(global::IdleGame.ReelTrack);
byte* __second1 = __def->FactorSpan == 0 ? null : __first1 + sizeof(global::IdleGame.ReelClip);
float __blend1 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len1 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within1 = (ushort)(__tick - __def->WindowStart);
sbyte __dir1 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_1(__row1, __first1, __second1, __blend1, __tick, __len1, __within1, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir1, __kflags, out var __t1, out var __cc1, out var __f1);
__v = global::IdleGame.Reels.Which(in __f1);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::IdleGame.Footage.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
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
if (!__ok) continue;
}
if (__has) global::IdleGame.Footage.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::IdleGame.Footage.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_1_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::IdleGame.Screen* __c0, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_1_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __n, __firstWord, __endWord, __only); else Kind_1_BoundWalk<byte>(world, players, __ks, forward, __c0, __n, __firstWord, __endWord, __only); }
static void Kind_1_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::IdleGame.Screen* __c0, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("IdleGame.Footage", sizeof(int), "IdleGame.Reels.Which:0", 0, out var __me);
var __kid = __ks.IndexOf("IdleGame.Footage");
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
var __ph = players.Params.Header; var __fed = __ks.FedByParams(__kid);
var __kfill = new KindFill { Store = __ks }; var __kv = __ks.SpanValues(__kid, __me, ref __kfill);
for (var __kw = __firstWord; __kw < __endWord; __kw++)
{
var __kb = __kt->Enabled[__kw] & (__whole ? __kt->Active[__kw] | __lst[__kw] | __pl[__kw] : ~0ul);
if (__only) __kb &= (uint)__kw < (uint)(__ph->Count + 63 >> 6) ? __ph->Words[__kw] : 0ul;
while (__kb != 0)
{
var __row = (__kw << 6) + __Store.TrailingZeros(__kb);
__kb &= __kb - 1;
var __e = __kt->Entity[__row];
if (__e >= __n) continue;
if (__only && ((uint)__e >= (uint)__ph->Count || __ph->Layouts[__e] == 0)) continue;
var __len = (int)__kt->Length[__row];
byte* __data = __kt->Data(__row);
if (__pview.IsDense(__e)) players.Settle(__e);
var __run = __pview.RunOf(__e); var __cnt = __pview.CountOf(__e);
var __smp = sizeof(TCrossing) > 1 ? __ks.SamplesOf(__e) : 0;
var __copies = __smp == 0 ? null : __ks.CrossingsOf(__e);
var __pulses = 0;
var __listed = false;
var __sk = __smp == 0 ? 1 : Tl.KindRules.Depth(__copies, __smp);
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
var __sj = __batch.Substep;
int __total = default;
var __has = false;
if (__sj >= 0)
{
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
ref readonly var __sv = ref *(int*)(__vr + (__bk ? __kv->Back : __kv->Front));
if (__has) global::IdleGame.Footage.Combine(ref __total, in __sv);
else { __total = __sv; __has = true; }
}
}
else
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
int __v = default;
switch (__r & 0xff)
{
case 0:
{
byte* __row1 = (byte*)__def->FrameRow;
byte* __first1 = __row1 + sizeof(global::IdleGame.ReelTrack);
byte* __second1 = __def->FactorSpan == 0 ? null : __first1 + sizeof(global::IdleGame.ReelClip);
float __blend1 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len1 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within1 = (ushort)(__tick - __def->WindowStart);
sbyte __dir1 = __backward ? (sbyte)-1 : (sbyte)1;
global::IdleGame.ReelClip __pf1, __ps1;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first1 = players.Params.Copy(__first1, (byte*)&__pf1, sizeof(global::IdleGame.ReelClip), __tl->Binds, __def->FirstBind, __e); if (__second1 != null) __second1 = players.Params.Copy(__second1, (byte*)&__ps1, sizeof(global::IdleGame.ReelClip), __tl->Binds, __def->SecondBind, __e); }
Frame_1(__row1, __first1, __second1, __blend1, __tick, __len1, __within1, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir1, __kflags, out var __t1, out var __cc1, out var __f1);
__v = global::IdleGame.Reels.Which(in __f1);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::IdleGame.Footage.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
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
if (!__ok) continue;
}
if (__has) global::IdleGame.Footage.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::IdleGame.Footage.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal struct KindSpans_1 : Tl.IKindSpanValues<int>
{
int __last; bool __seen;
void __Law(in int __v)
{
int __a, __b;
__a = __v; __b = __v; __a = __v; global::IdleGame.Footage.Combine(ref __b, in __v); __Same(__a, __b);
if (__seen) { __a = __last; __b = __last; __a = __v; global::IdleGame.Footage.Combine(ref __b, in __v); __Same(__a, __b); }
__last = __v; __seen = true;
}
static void __Same(int __a, int __b)
{
if (__a != __b) throw new System.InvalidOperationException("Tl: kind 'IdleGame.Footage' declares Combine = Pick, but IdleGame.Footage.Combine gives a different result on values from the library; fix Combine or the declaration.");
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
byte* __first1 = __row1 + sizeof(global::IdleGame.ReelTrack);
byte* __second1 = __def->FactorSpan == 0 ? null : __first1 + sizeof(global::IdleGame.ReelClip);
float __blend1 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len1 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within1 = (ushort)(__tick - __def->WindowStart);
sbyte __dir1 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_1(__row1, __first1, __second1, __blend1, __tick, __len1, __within1, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir1, __kflags, out var __t1, out var __cc1, out var __f1);
__v = global::IdleGame.Reels.Which(in __f1);
__ok = true;
break;
}
}
if (!__ok) return false;
return true;
}
public void Combine(ref int total, in int next) { var __a = total; __a = next; global::IdleGame.Footage.Combine(ref total, in next); __Same(__a, total); }
}
internal struct KindFill : Tl.IKindFill
{
public __Store Store;
public void Add(ref Tl.KindBuild __b)
{
{ var __r = Store.Join("IdleGame.Caption", sizeof(int), "IdleGame.Lines.Which:0", 0, out var __me); var __s = default(KindSpans_0); int __id; __id = default; __b.Exact = 1; __b.Add<int, KindSpans_0>(Store.IndexOf("IdleGame.Caption"), __me, __r, ref __s, __id); }
{ var __r = Store.Join("IdleGame.Footage", sizeof(int), "IdleGame.Reels.Which:0", 0, out var __me); var __s = default(KindSpans_1); int __id; __id = default; __b.Exact = 1; __b.Add<int, KindSpans_1>(Store.IndexOf("IdleGame.Footage"), __me, __r, ref __s, __id); }
}
}
}
}
namespace IdleGame
{
partial struct Stage
{
public unsafe void Run(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward = true)
{
if (world is null) throw new System.ArgumentNullException(nameof(world));
if (players is null) throw new System.ArgumentNullException(nameof(players));
players.Kinds?.Sync(world);
var __bind = players.Kinds; if (__bind != null) { if (this.Screen.IsEmpty) this.Screen = __bind.Column<global::IdleGame.Screen>(); }
int __len = players.EntityCapacity;
__len = this.Screen.Length;
if (__len > players.EntityCapacity) throw new System.ArgumentException("global::IdleGame.Stage: column length exceeds table capacity.");
fixed (global::IdleGame.Screen* __p0 = this.Screen)
{
TlSystems.TlSystem_Idle_global__IdleGame_Stage.Run(world, players, forward, __p0, __len);
}
}
unsafe struct __PS { public System.IntPtr __w; public System.IntPtr __p;
public global::IdleGame.Screen* __c0;
public int __n; public int __forward;
}
static unsafe void __PChunk(void* __p, int __fw, int __ew, int __chunk) { var __s = (__PS*)__p; var world = (Tl.TimelineWorld)Tl.TlWorkers.Target(__s->__w); var players = (Tl.PlaybackTable)Tl.TlWorkers.Target(__s->__p); var forward = __s->__forward != 0;
var __ks = players.Kinds; if (__ks != null) TlSystems.TlSystem_Idle_global__IdleGame_Stage.Kinds(world, players, __ks, forward, __s->__c0, __s->__n, __fw, __ew);
}
public unsafe void Run(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward, Tl.TlWorkers workers)
{
if (world is null) throw new System.ArgumentNullException(nameof(world)); if (players is null) throw new System.ArgumentNullException(nameof(players)); if (workers is null) throw new System.ArgumentNullException(nameof(workers));
players.Kinds?.Sync(world);
var __bind = players.Kinds; if (__bind != null) { if (this.Screen.IsEmpty) this.Screen = __bind.Column<global::IdleGame.Screen>(); }
int __len = players.EntityCapacity;
__len = this.Screen.Length;
if (__len > players.EntityCapacity) throw new System.ArgumentException("global::IdleGame.Stage: column length exceeds table capacity.");
fixed (global::IdleGame.Screen* __p0 = this.Screen)
{
if (workers.WorkerCount == 1) { TlSystems.TlSystem_Idle_global__IdleGame_Stage.Run(world, players, forward, __p0, __len); return; }
var __words = players.PlayingWords; var __chunks = System.Math.Min(workers.WorkerCount * 8, __words); if (__chunks <= 0) return; var __ends = stackalloc int[__chunks]; Tl.TlWorkers.Split(players.SystemPlaying, __words, __ends, __chunks);
var __st = new __PS { __c0 = __p0, __n = __len, __forward = forward ? 1 : 0 };
var __wh = Tl.TlWorkers.Pin(world); var __ph = Tl.TlWorkers.Pin(players); __st.__w = __wh; __st.__p = __ph; try { workers.Run(&__PChunk, &__st, __ends, __chunks); } finally { Tl.TlWorkers.Free(__wh); Tl.TlWorkers.Free(__ph); }
}
}
}
}
