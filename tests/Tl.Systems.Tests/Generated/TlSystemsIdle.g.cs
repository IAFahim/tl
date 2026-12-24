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
internal static readonly (ulong, ulong, int, int, string, string)[] Shapes = new (ulong, ulong, int, int, string, string)[] { (15082374269698612321UL, 6115259129299267579UL, sizeof(global::IdleGame.ReelTrack), sizeof(global::IdleGame.ReelClip), "IdleGame.ReelTrack", "IdleGame.ReelClip"), (3224874942470463477UL, 1913141140678832123UL, sizeof(global::IdleGame.LineTrack), sizeof(global::IdleGame.LineClip), "IdleGame.LineTrack", "IdleGame.LineClip") };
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
static Tl.Frame<global::IdleGame.LineTrack, global::IdleGame.LineClip> Cue_0(Tl.KindCue* cue, ushort tick, global::IdleGame.LineClip* room)
{
var first = (global::IdleGame.LineClip*)(cue->Row + sizeof(global::IdleGame.LineTrack)); var within = (ushort)(tick - cue->Start);
if (cue->Blends)
{
var track = *(global::IdleGame.LineTrack*)cue->Row; var clip = *first;
{
global::IdleGame.LineClip __second = *(global::IdleGame.LineClip*)(first + 1);
track.Blend(in clip, in __second, cue->Blend, out clip);
}
*room = clip; first = room;
}
var __flags = (cue->Direction < 0 ? __FF.Reverse : __FF.None) | __FF.None;
if (within == 0) __flags |= __FF.ClipStart;
if (within == (ushort)(cue->Length - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(cue->Duration - 1)) __flags |= __FF.TimelineEnd;
return new Tl.Frame<global::IdleGame.LineTrack, global::IdleGame.LineClip>(in *(global::IdleGame.LineTrack*)cue->Row, in *first, tick, cue->Length, within, cue->Track, __flags);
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
static Tl.Frame<global::IdleGame.ReelTrack, global::IdleGame.ReelClip> Cue_1(Tl.KindCue* cue, ushort tick, global::IdleGame.ReelClip* room)
{
var first = (global::IdleGame.ReelClip*)(cue->Row + sizeof(global::IdleGame.ReelTrack)); var within = (ushort)(tick - cue->Start);
if (cue->Blends)
{
var track = *(global::IdleGame.ReelTrack*)cue->Row; var clip = *first;
{
global::IdleGame.ReelClip __second = *(global::IdleGame.ReelClip*)(first + 1);
track.Blend(in clip, in __second, cue->Blend, out clip);
}
*room = clip; first = room;
}
var __flags = (cue->Direction < 0 ? __FF.Reverse : __FF.None) | __FF.None;
if (within == 0) __flags |= __FF.ClipStart;
if (within == (ushort)(cue->Length - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(cue->Duration - 1)) __flags |= __FF.TimelineEnd;
return new Tl.Frame<global::IdleGame.ReelTrack, global::IdleGame.ReelClip>(in *(global::IdleGame.ReelTrack*)cue->Row, in *first, tick, cue->Length, within, cue->Track, __flags);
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
var __w0 = Packed_0(world, players, __ks, forward, __c0, __n, __firstWord, __endWord, 0);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("IdleGame.Caption"))) Kind_0_Bound(world, players, __ks, forward, __c0, __n, __firstWord, __endWord); else Kind_0(world, players, __ks, forward, __c0, __n, __firstWord, __endWord);
if (!__w0 && __ks.Splits(__ks.IndexOf("IdleGame.Caption"))) Packed_0(world, players, __ks, forward, __c0, __n, __firstWord, __endWord, 1);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("IdleGame.Footage"))) Kind_1_Bound(world, players, __ks, forward, __c0, __n, __firstWord, __endWord); else Kind_1(world, players, __ks, forward, __c0, __n, __firstWord, __endWord);
}
[System.Runtime.CompilerServices.MethodImpl((System.Runtime.CompilerServices.MethodImplOptions)512)]
static bool Packed_0(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::IdleGame.Screen* __c0, int __n, int __firstWord, int __endWord, int __go)
{
bool __open = true, __any = false;
var __kid0 = __ks.IndexOf("IdleGame.Caption"); if (!__ks.HasLanes(__kid0)) Lanes_0(__ks, __kid0); __open &= 0 < __go || __ks.IsPacking(__kid0); __any |= __ks.IsPacking(__kid0); var __pk0 = __ks.PackedOf(0 >= __go && __open ? __kid0 : 64); __open &= 0 < __go || !__ks.Splits(__kid0);
var __kid1 = __ks.IndexOf("IdleGame.Footage"); if (!__ks.HasLanes(__kid1)) Lanes_1(__ks, __kid1); __open &= 1 < __go || __ks.IsPacking(__kid1); __any |= __ks.IsPacking(__kid1); var __pk1 = __ks.PackedOf(1 >= __go && __open ? __kid1 : 64); __open &= 1 < __go || !__ks.Splits(__kid1);
var __size = __ks.PackRecord; if (__size == 0) return !__any; var __need = __ks.PackLanes(1ul << __kid0 | 1ul << __kid1);
var __view = world.SystemView; var __words = players.PlayingWords; var __ph = players.Params.Bound != 0 ? players.Params.Header : null; var __room = stackalloc byte[2 * __size + 128]; __room += -(long)__room & 63; *(long*)(__room + 2 * __size) = -1; var __deeps = __ks.Deepens;
var __kt0 = __ks.Table(__kid0); var __dt0 = stackalloc int[64];
var __kt1 = __ks.Table(__kid1); var __dt1 = stackalloc int[64];
var __lanes = stackalloc int[64];
for (var __kw = __firstWord < 0 ? 0 : __firstWord; __kw < __endWord && __kw < __words; __kw++)
{
var __lim = __n - (__kw << 6); if (__lim <= 0) break;
var __on = (__pk0[__kw] | __pk1[__kw]) & (__lim >= 64 ? ~0ul : (1ul << __lim) - 1); if (__on == 0) continue;
var __totals = __ks.PackTotals(__kw, __need, __room);
if (__kt0 != null)
{
var __rows = __on & __pk0[__kw] & __kt0->Enabled[__kw];
if (__ph != null && (uint)__kw < (uint)(__ph->Count + 63 >> 6) && __ks.FedByParams(__kid0)) __rows &= ~__ph->Words[__kw];
var __hit = __rows == 0 ? 0ul : __ks.PackRows(__kid0, __kw, __totals, __rows); var __act = __kt0->Active[__kw] & __rows; var __calm = __hit & ~__act;
var __none = __rows & ~__hit & ~__act; var __lw = __ks.ListedOf(__kid0) + __kw; *__lw = *__lw & ~__rows | __hit;
#if NET10_0_OR_GREATER
var __p0 = (int)((byte*)&__c0[0].@Caption - (byte*)__c0);
if (__lim >= 64 && System.Numerics.BitOperations.PopCount(__calm) > 7 && (__p0 | sizeof(global::IdleGame.Screen)) % 4 == 0)
{
var __t1 = (int*)__ks.PackLane(__kid0, __totals, (int)((byte*)&__dt0[0] - (byte*)__dt0), __lanes + 0);
for (int __j = 0, __at = __kw << 6; __j < 64; __j += 8, __at += 8)
{
var __o0 = Tl.KindSimd.Load<int>(__c0 + __at, __p0, sizeof(global::IdleGame.Screen)); var __v0 = __o0;
var __v1 = System.Runtime.Intrinsics.Vector256.Load(__t1 + __j);
__v0 = __v1; 
Tl.KindSimd.Store(__c0 + __at, __p0, sizeof(global::IdleGame.Screen), System.Runtime.Intrinsics.Vector256.ConditionalSelect(Tl.KindSimd.Mask<int>(__calm, __j), __v0, __o0));
}
__calm = 0;
}
#endif
if ((__calm | __hit & __act) != 0) __ks.PackRead(__kid0, __totals, __calm | __hit & __act, __dt0);
for (var __b = __calm; __b != 0; __b &= __b - 1)
{
var __bit = __Store.TrailingZeros(__b); var __e = (__kw << 6) + __bit;
global::IdleGame.Caption.Apply(in __dt0[__bit], ref __c0[__e]);
}
for (; __act != 0; __act &= __act - 1)
{
var __bit = __Store.TrailingZeros(__act); var __e = (__kw << 6) + __bit; var __row = __e; const int __smp = 0;
var __kt = __kt0; var __routes = __ks.Join("IdleGame.Caption", sizeof(int), "IdleGame.Lines.Which:0", 0, out var __me, true); var __stride = __kt->Stride; var __len = (int)__kt->Length[__row]; byte* __data = __kt->Data(__row); var __pulses = 0; var __deferred = __kt->Deferred[__row];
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
if (!__ok) continue;
}
if (__has) global::IdleGame.Caption.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::IdleGame.Caption.Apply(in __total, ref __c0[__e]);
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
global::IdleGame.Caption.Apply(in __dt0[__bit], ref __c0[__e]);
}
}
for (; __none != 0; __none &= __none - 1) { var __e = (__kw << 6) + __Store.TrailingZeros(__none); global::IdleGame.Caption.Idle(ref __c0[__e]); }
}
if (__kt1 != null)
{
var __rows = __on & __pk1[__kw] & __kt1->Enabled[__kw];
if (__ph != null && (uint)__kw < (uint)(__ph->Count + 63 >> 6) && __ks.FedByParams(__kid1)) __rows &= ~__ph->Words[__kw];
var __hit = __rows == 0 ? 0ul : __ks.PackRows(__kid1, __kw, __totals, __rows); var __act = __kt1->Active[__kw] & __rows; var __calm = __hit & ~__act;
#if NET10_0_OR_GREATER
var __p0 = (int)((byte*)&__c0[0].@Footage - (byte*)__c0);
if (__lim >= 64 && System.Numerics.BitOperations.PopCount(__calm) > 7 && (__p0 | sizeof(global::IdleGame.Screen)) % 4 == 0)
{
var __t1 = (int*)__ks.PackLane(__kid1, __totals, (int)((byte*)&__dt1[0] - (byte*)__dt1), __lanes + 0);
for (int __j = 0, __at = __kw << 6; __j < 64; __j += 8, __at += 8)
{
var __o0 = Tl.KindSimd.Load<int>(__c0 + __at, __p0, sizeof(global::IdleGame.Screen)); var __v0 = __o0;
var __v1 = System.Runtime.Intrinsics.Vector256.Load(__t1 + __j);
__v0 = __v1; 
Tl.KindSimd.Store(__c0 + __at, __p0, sizeof(global::IdleGame.Screen), System.Runtime.Intrinsics.Vector256.ConditionalSelect(Tl.KindSimd.Mask<int>(__calm, __j), __v0, __o0));
}
__calm = 0;
}
#endif
if ((__calm | __hit & __act) != 0) __ks.PackRead(__kid1, __totals, __calm | __hit & __act, __dt1);
for (var __b = __calm; __b != 0; __b &= __b - 1)
{
var __bit = __Store.TrailingZeros(__b); var __e = (__kw << 6) + __bit;
global::IdleGame.Footage.Apply(in __dt1[__bit], ref __c0[__e]);
}
for (; __act != 0; __act &= __act - 1)
{
var __bit = __Store.TrailingZeros(__act); var __e = (__kw << 6) + __bit; var __row = __e; const int __smp = 0;
var __kt = __kt1; var __routes = __ks.Join("IdleGame.Footage", sizeof(int), "IdleGame.Reels.Which:0", 0, out var __me, true); var __stride = __kt->Stride; var __len = (int)__kt->Length[__row]; byte* __data = __kt->Data(__row); var __pulses = 0; var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < 1; __batch.Advance())
{
var __own = __batch.Substep >= 0 && (__hit >> __bit & 1) != 0;
var __total = __own ? __dt1[__bit] : default; var __has = __own;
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
if (__len != 0) __kt->Clear(__row);
}
for (var __level = 1; __deeps && __ks.PackDeep(__kw, __level, __room) is var __deep && __deep != null; __level++)
{
var __more = __rows == 0 ? 0ul : __ks.PackRows(__kid1, __kw, __deep, __rows); var __side = 0ul;
if (__more != 0) __ks.PackRead(__kid1, __deep, __more, __dt1);
for (var __b = __more | __side; __b != 0; __b &= __b - 1)
{
var __bit = __Store.TrailingZeros(__b); var __e = (__kw << 6) + __bit;
global::IdleGame.Footage.Apply(in __dt1[__bit], ref __c0[__e]);
}
}
}
}
return __open || !__any;
}
internal static void Kind_0(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::IdleGame.Screen* __c0, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_0Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __n, __firstWord, __endWord); else Kind_0Walk<byte>(world, players, __ks, forward, __c0, __n, __firstWord, __endWord); }
static void Kind_0Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::IdleGame.Screen* __c0, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("IdleGame.Caption", sizeof(int), "IdleGame.Lines.Which:0", 0, out var __me, true);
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
if (!__ks.HasLanes(__kid)) Lanes_0(__ks, __kid);
var __ls = sizeof(TCrossing) > 1 && __ks.HasLists(__kid); var __hc = false; var __need = __ls || __hc ? __ks.PackLanes(1ul << __kid) : 0; var __room = stackalloc byte[__ls || __hc ? __ks.PackRecord + 64 : 64]; __room += -(long)__room & 63; var __pa = __ks.PackedOf(-1);
var __pk = __ks.PackedOf(__kid);
for (var __kw = __firstWord; __kw < __endWord; __kw++)
{
var __kb = __kt->Enabled[__kw] & (__whole ? __kt->Active[__kw] | __lst[__kw] | __pl[__kw] : ~0ul);
__kb &= ~__pk[__kw];
var __gp = __ls ? __pa[__kw] : 0ul; var __bw = 0ul; ulong __g0 = 0, __g1 = 0, __g2 = 0, __d1 = 0; Tl.KindLists __l0 = default, __l1 = default; var __deepened = false;
if (sizeof(TCrossing) > 1 && (__gp | __bw) != 0)
{
var __totals = __ks.PackTotals(__kw, __need, __room);
if (__gp != 0) { __g0 = __ks.ListRows(__kid, 0, __kw, __totals) & __gp; __g1 = __ks.ListRows(__kid, 1, __kw, __totals) & __gp; __d1 = __ks.PulseRows(__kid, __kw, __gp); __l0 = __ks.ListsOf(__kid, 0, __kw); __l1 = __ks.ListsOf(__kid, 1, __kw); }
var __whose = __gp | __bw;
var __lim = __n - (__kw << 6); __lst[__kw] &= ~(__whose & __kt->Enabled[__kw] & (__lim >= 64 ? ~0ul : __lim <= 0 ? 0 : (1ul << __lim) - 1));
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
int __total = default;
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
for (var __x = (int*)__at; __c > 0; __c--, __x++) { if (__has) global::IdleGame.Caption.Combine(ref __total, in __x[0]); else { __total = __x[0]; __has = true; } }
}
}
__deepened |= __level != 0;
}
}
else if (__sj >= 0)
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
__kb &= ~__pk[__kw];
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
internal static void Kind_0_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::IdleGame.Screen* __c0, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_0_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __n, __firstWord, __endWord); else Kind_0_BoundWalk<byte>(world, players, __ks, forward, __c0, __n, __firstWord, __endWord); }
static void Kind_0_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::IdleGame.Screen* __c0, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("IdleGame.Caption", sizeof(int), "IdleGame.Lines.Which:0", 0, out var __me, true);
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
if (!__ks.HasLanes(__kid)) Lanes_0(__ks, __kid);
var __ls = sizeof(TCrossing) > 1 && __ks.HasLists(__kid); var __hc = sizeof(TCrossing) > 1 && __ks.HasCues(__kid); var __need = __ls || __hc ? __ks.PackLanes(1ul << __kid) : 0; var __room = stackalloc byte[__ls || __hc ? __ks.PackRecord + 64 : 64]; __room += -(long)__room & 63; var __pa = __ks.PackedOf(-1);
var __pk = __ks.PackedOf(__kid);
var __ph = players.Params.Header; var __fed = __ks.FedByParams(__kid);
for (var __kw = __firstWord; __kw < __endWord; __kw++)
{
var __kb = __kt->Enabled[__kw] & (__whole ? __kt->Active[__kw] | __lst[__kw] | __pl[__kw] : ~0ul);
__kb &= ~(__fed && (uint)__kw < (uint)(__ph->Count + 63 >> 6) ? __pk[__kw] & ~__ph->Words[__kw] : __pk[__kw]);
var __gp = __ls ? __pa[__kw] : 0ul; var __bw = 0ul; ulong __g0 = 0, __g1 = 0, __g2 = 0, __d1 = 0; Tl.KindLists __l0 = default, __l1 = default, __l2 = default; var __deepened = false;
if (__fed && (uint)__kw < (uint)(__ph->Count + 63 >> 6)) { __gp &= ~__ph->Words[__kw]; if (__hc) __bw = __pa[__kw] & __ph->Words[__kw]; }
if (sizeof(TCrossing) > 1 && (__gp | __bw) != 0)
{
var __totals = __ks.PackTotals(__kw, __need, __room);
if (__gp != 0) { __g0 = __ks.ListRows(__kid, 0, __kw, __totals) & __gp; __g1 = __ks.ListRows(__kid, 1, __kw, __totals) & __gp; __d1 = __ks.PulseRows(__kid, __kw, __gp); __l0 = __ks.ListsOf(__kid, 0, __kw); __l1 = __ks.ListsOf(__kid, 1, __kw); }
if (__bw != 0) { __g2 = __ks.ListRows(__kid, 2, __kw, __totals) & __bw; __l2 = __ks.ListsOf(__kid, 2, __kw); }
var __whose = __gp | __bw;
var __lim = __n - (__kw << 6); __lst[__kw] &= ~(__whose & __kt->Enabled[__kw] & (__lim >= 64 ? ~0ul : __lim <= 0 ? 0 : (1ul << __lim) - 1));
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
int __total = default;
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
for (var __x = (int*)__at; __c > 0; __c--, __x++) { if (__has) global::IdleGame.Caption.Combine(ref __total, in __x[0]); else { __total = __x[0]; __has = true; } }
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
int __v = default; var __r = (int)__cue->Case; var __ok = false;
switch (__r & 0xff)
{
case 0:
{
global::IdleGame.LineClip __cc0;
global::IdleGame.LineTrack __t0; global::IdleGame.LineClip __pf0, __ps0; Tl.Frame<global::IdleGame.LineTrack, global::IdleGame.LineClip> __f0;
if ((__cue->First | __cue->Second) == 0) __f0 = Cue_0(__cue, __tick, &__cc0);
else
{
var __first = players.Params.Copy(__cue->Row + sizeof(global::IdleGame.LineTrack), (byte*)&__pf0, sizeof(global::IdleGame.LineClip), __cue->Binds, __cue->First, __e); var __second = __cue->Blends ? players.Params.Copy(__cue->Row + sizeof(global::IdleGame.LineTrack) + sizeof(global::IdleGame.LineClip), (byte*)&__ps0, sizeof(global::IdleGame.LineClip), __cue->Binds, __cue->Second, __e) : null;
Frame_0(__cue->Row, __first, __second, __cue->Blend, __tick, __cue->Length, (ushort)(__tick - __cue->Start), __cue->Track, __cue->Duration, __cue->Direction, __FF.None, out __t0, out __cc0, out __f0);
}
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
__deepened |= __level != 0;
}
}
else if (__sj >= 0)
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
__kb &= ~(__fed && (uint)__kw < (uint)(__ph->Count + 63 >> 6) ? __pk[__kw] & ~__ph->Words[__kw] : __pk[__kw]);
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
static void Lanes_0(__Store __ks, int __kid) { int __v = default; var __l = new Tl.KindLanes(5, false, sizeof(int)) { Lists = 1, Idles = true }; __l.Add(&__v, &__v, 7); __l.Add(&__v, &__v, 4); __ks.AddLanes(__kid, __l, false); }
internal static void Kind_1(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::IdleGame.Screen* __c0, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_1Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __n, __firstWord, __endWord); else Kind_1Walk<byte>(world, players, __ks, forward, __c0, __n, __firstWord, __endWord); }
static void Kind_1Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::IdleGame.Screen* __c0, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("IdleGame.Footage", sizeof(int), "IdleGame.Reels.Which:0", 0, out var __me, true);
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
if (!__ks.HasLanes(__kid)) Lanes_1(__ks, __kid);
var __ls = sizeof(TCrossing) > 1 && __ks.HasLists(__kid); var __hc = false; var __need = __ls || __hc ? __ks.PackLanes(1ul << __kid) : 0; var __room = stackalloc byte[__ls || __hc ? __ks.PackRecord + 64 : 64]; __room += -(long)__room & 63; var __pa = __ks.PackedOf(-1);
var __pk = __ks.PackedOf(__kid);
for (var __kw = __firstWord; __kw < __endWord; __kw++)
{
var __kb = __kt->Enabled[__kw] & (__whole ? __kt->Active[__kw] | __lst[__kw] | __pl[__kw] : ~0ul);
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
int __total = default;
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
for (var __x = (int*)__at; __c > 0; __c--, __x++) { if (__has) global::IdleGame.Footage.Combine(ref __total, in __x[0]); else { __total = __x[0]; __has = true; } }
}
}
__deepened |= __level != 0;
}
}
else if (__sj >= 0)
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
internal static void Kind_1_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::IdleGame.Screen* __c0, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples || __ks.HasListed) Kind_1_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __n, __firstWord, __endWord); else Kind_1_BoundWalk<byte>(world, players, __ks, forward, __c0, __n, __firstWord, __endWord); }
static void Kind_1_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, global::IdleGame.Screen* __c0, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("IdleGame.Footage", sizeof(int), "IdleGame.Reels.Which:0", 0, out var __me, true);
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
if (!__ks.HasLanes(__kid)) Lanes_1(__ks, __kid);
var __ls = sizeof(TCrossing) > 1 && __ks.HasLists(__kid); var __hc = sizeof(TCrossing) > 1 && __ks.HasCues(__kid); var __need = __ls || __hc ? __ks.PackLanes(1ul << __kid) : 0; var __room = stackalloc byte[__ls || __hc ? __ks.PackRecord + 64 : 64]; __room += -(long)__room & 63; var __pa = __ks.PackedOf(-1);
var __pk = __ks.PackedOf(__kid);
var __ph = players.Params.Header; var __fed = __ks.FedByParams(__kid);
for (var __kw = __firstWord; __kw < __endWord; __kw++)
{
var __kb = __kt->Enabled[__kw] & (__whole ? __kt->Active[__kw] | __lst[__kw] | __pl[__kw] : ~0ul);
__kb &= ~(__fed && (uint)__kw < (uint)(__ph->Count + 63 >> 6) ? __pk[__kw] & ~__ph->Words[__kw] : __pk[__kw]);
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
int __total = default;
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
for (var __x = (int*)__at; __c > 0; __c--, __x++) { if (__has) global::IdleGame.Footage.Combine(ref __total, in __x[0]); else { __total = __x[0]; __has = true; } }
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
int __v = default; var __r = (int)__cue->Case; var __ok = false;
switch (__r & 0xff)
{
case 0:
{
global::IdleGame.ReelClip __cc1;
global::IdleGame.ReelTrack __t1; global::IdleGame.ReelClip __pf1, __ps1; Tl.Frame<global::IdleGame.ReelTrack, global::IdleGame.ReelClip> __f1;
if ((__cue->First | __cue->Second) == 0) __f1 = Cue_1(__cue, __tick, &__cc1);
else
{
var __first = players.Params.Copy(__cue->Row + sizeof(global::IdleGame.ReelTrack), (byte*)&__pf1, sizeof(global::IdleGame.ReelClip), __cue->Binds, __cue->First, __e); var __second = __cue->Blends ? players.Params.Copy(__cue->Row + sizeof(global::IdleGame.ReelTrack) + sizeof(global::IdleGame.ReelClip), (byte*)&__ps1, sizeof(global::IdleGame.ReelClip), __cue->Binds, __cue->Second, __e) : null;
Frame_1(__cue->Row, __first, __second, __cue->Blend, __tick, __cue->Length, (ushort)(__tick - __cue->Start), __cue->Track, __cue->Duration, __cue->Direction, __FF.None, out __t1, out __cc1, out __f1);
}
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
__deepened |= __level != 0;
}
}
else if (__sj >= 0)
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
static void Lanes_1(__Store __ks, int __kid) { int __v = default; var __l = new Tl.KindLanes(5, false, sizeof(int)) { Lists = 1, Idles = false }; __l.Add(&__v, &__v, 7); __l.Add(&__v, &__v, 4); __ks.AddLanes(__kid, __l, false); }
internal struct KindFill : Tl.IKindFill
{
public __Store Store;
public void Add(ref Tl.KindBuild __b)
{
{ var __r = Store.Join("IdleGame.Caption", sizeof(int), "IdleGame.Lines.Which:0", 0, out var __me, true); var __s = default(KindSpans_0); int __id; __id = default; var __at = Store.IndexOf("IdleGame.Caption"); try { __b.Add<int, KindSpans_0>(__at, __me, __r, ref __s, __id); } catch when (__b.Drop(__at)) { } }
{ var __r = Store.Join("IdleGame.Footage", sizeof(int), "IdleGame.Reels.Which:0", 0, out var __me, true); var __s = default(KindSpans_1); int __id; __id = default; var __at = Store.IndexOf("IdleGame.Footage"); try { __b.Add<int, KindSpans_1>(__at, __me, __r, ref __s, __id); } catch when (__b.Drop(__at)) { } }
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
world.Expect(TlSystems.TlSystem_Idle_global__IdleGame_Stage.Shapes);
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
world.Expect(TlSystems.TlSystem_Idle_global__IdleGame_Stage.Shapes);
players.Kinds?.Sync(world);
var __bind = players.Kinds; if (__bind != null) { if (this.Screen.IsEmpty) this.Screen = __bind.Column<global::IdleGame.Screen>(); }
int __len = players.EntityCapacity;
__len = this.Screen.Length;
if (__len > players.EntityCapacity) throw new System.ArgumentException("global::IdleGame.Stage: column length exceeds table capacity.");
fixed (global::IdleGame.Screen* __p0 = this.Screen)
{
if (workers.WorkerCount == 1) { TlSystems.TlSystem_Idle_global__IdleGame_Stage.Run(world, players, forward, __p0, __len); return; }
var __words = players.PlayingWords; var __ch = System.Math.Min(workers.WorkerCount * 8, __words); if (__ch <= 0) return; var __ends = stackalloc int[__ch]; Tl.TlWorkers.Split(players.Kinds != null ? players.Kinds.Playing : players.SystemPlaying, __words, __ends, __ch);
var __st = new __PS { __c0 = __p0, __n = __len, __forward = forward ? 1 : 0 };
var __wh = Tl.TlWorkers.Pin(world); var __ph = Tl.TlWorkers.Pin(players); __st.__w = __wh; __st.__p = __ph; try { workers.Run(&__PChunk, &__st, __ends, __ch); } finally { Tl.TlWorkers.Free(__wh); Tl.TlWorkers.Free(__ph); }
}
}
}
}
