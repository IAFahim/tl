using __PF = Tl.PlaybackFlags;
using __FF = Tl.FrameFlags;
using __Store = Tl.KindStore;
using __KEF = Tl.KindEntryFlags;
using __Unsafe = System.Runtime.CompilerServices.Unsafe;
namespace TlSystems
{
internal sealed class TlCompiled_KindBench { }
internal static unsafe class TlSystem_KindBench_global__KindBench_KSys
{
internal static void Frame_0(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T0 track, out global::KindBench.V0 clip, out Tl.Frame<global::KindBench.T0, global::KindBench.V0> frame)
{
track = *(global::KindBench.T0*)trackPtr;
clip = *(global::KindBench.V0*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V0 __second = *(global::KindBench.V0*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T0, global::KindBench.V0>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_1(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T1 track, out global::KindBench.V1 clip, out Tl.Frame<global::KindBench.T1, global::KindBench.V1> frame)
{
track = *(global::KindBench.T1*)trackPtr;
clip = *(global::KindBench.V1*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V1 __second = *(global::KindBench.V1*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T1, global::KindBench.V1>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_2(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T10 track, out global::KindBench.V10 clip, out Tl.Frame<global::KindBench.T10, global::KindBench.V10> frame)
{
track = *(global::KindBench.T10*)trackPtr;
clip = *(global::KindBench.V10*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V10 __second = *(global::KindBench.V10*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T10, global::KindBench.V10>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_3(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T11 track, out global::KindBench.V11 clip, out Tl.Frame<global::KindBench.T11, global::KindBench.V11> frame)
{
track = *(global::KindBench.T11*)trackPtr;
clip = *(global::KindBench.V11*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V11 __second = *(global::KindBench.V11*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T11, global::KindBench.V11>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_4(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T12 track, out global::KindBench.V12 clip, out Tl.Frame<global::KindBench.T12, global::KindBench.V12> frame)
{
track = *(global::KindBench.T12*)trackPtr;
clip = *(global::KindBench.V12*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V12 __second = *(global::KindBench.V12*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T12, global::KindBench.V12>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_5(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T13 track, out global::KindBench.V13 clip, out Tl.Frame<global::KindBench.T13, global::KindBench.V13> frame)
{
track = *(global::KindBench.T13*)trackPtr;
clip = *(global::KindBench.V13*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V13 __second = *(global::KindBench.V13*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T13, global::KindBench.V13>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_6(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T14 track, out global::KindBench.V14 clip, out Tl.Frame<global::KindBench.T14, global::KindBench.V14> frame)
{
track = *(global::KindBench.T14*)trackPtr;
clip = *(global::KindBench.V14*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V14 __second = *(global::KindBench.V14*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T14, global::KindBench.V14>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_7(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T15 track, out global::KindBench.V15 clip, out Tl.Frame<global::KindBench.T15, global::KindBench.V15> frame)
{
track = *(global::KindBench.T15*)trackPtr;
clip = *(global::KindBench.V15*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V15 __second = *(global::KindBench.V15*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T15, global::KindBench.V15>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_8(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T16 track, out global::KindBench.V16 clip, out Tl.Frame<global::KindBench.T16, global::KindBench.V16> frame)
{
track = *(global::KindBench.T16*)trackPtr;
clip = *(global::KindBench.V16*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V16 __second = *(global::KindBench.V16*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T16, global::KindBench.V16>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_9(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T17 track, out global::KindBench.V17 clip, out Tl.Frame<global::KindBench.T17, global::KindBench.V17> frame)
{
track = *(global::KindBench.T17*)trackPtr;
clip = *(global::KindBench.V17*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V17 __second = *(global::KindBench.V17*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T17, global::KindBench.V17>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_10(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T18 track, out global::KindBench.V18 clip, out Tl.Frame<global::KindBench.T18, global::KindBench.V18> frame)
{
track = *(global::KindBench.T18*)trackPtr;
clip = *(global::KindBench.V18*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V18 __second = *(global::KindBench.V18*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T18, global::KindBench.V18>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_11(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T19 track, out global::KindBench.V19 clip, out Tl.Frame<global::KindBench.T19, global::KindBench.V19> frame)
{
track = *(global::KindBench.T19*)trackPtr;
clip = *(global::KindBench.V19*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V19 __second = *(global::KindBench.V19*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T19, global::KindBench.V19>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_12(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T2 track, out global::KindBench.V2 clip, out Tl.Frame<global::KindBench.T2, global::KindBench.V2> frame)
{
track = *(global::KindBench.T2*)trackPtr;
clip = *(global::KindBench.V2*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V2 __second = *(global::KindBench.V2*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T2, global::KindBench.V2>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_13(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T20 track, out global::KindBench.V20 clip, out Tl.Frame<global::KindBench.T20, global::KindBench.V20> frame)
{
track = *(global::KindBench.T20*)trackPtr;
clip = *(global::KindBench.V20*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V20 __second = *(global::KindBench.V20*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T20, global::KindBench.V20>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_14(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T21 track, out global::KindBench.V21 clip, out Tl.Frame<global::KindBench.T21, global::KindBench.V21> frame)
{
track = *(global::KindBench.T21*)trackPtr;
clip = *(global::KindBench.V21*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V21 __second = *(global::KindBench.V21*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T21, global::KindBench.V21>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_15(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T22 track, out global::KindBench.V22 clip, out Tl.Frame<global::KindBench.T22, global::KindBench.V22> frame)
{
track = *(global::KindBench.T22*)trackPtr;
clip = *(global::KindBench.V22*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V22 __second = *(global::KindBench.V22*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T22, global::KindBench.V22>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_16(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T23 track, out global::KindBench.V23 clip, out Tl.Frame<global::KindBench.T23, global::KindBench.V23> frame)
{
track = *(global::KindBench.T23*)trackPtr;
clip = *(global::KindBench.V23*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V23 __second = *(global::KindBench.V23*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T23, global::KindBench.V23>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_17(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T24 track, out global::KindBench.V24 clip, out Tl.Frame<global::KindBench.T24, global::KindBench.V24> frame)
{
track = *(global::KindBench.T24*)trackPtr;
clip = *(global::KindBench.V24*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V24 __second = *(global::KindBench.V24*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T24, global::KindBench.V24>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_18(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T25 track, out global::KindBench.V25 clip, out Tl.Frame<global::KindBench.T25, global::KindBench.V25> frame)
{
track = *(global::KindBench.T25*)trackPtr;
clip = *(global::KindBench.V25*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V25 __second = *(global::KindBench.V25*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T25, global::KindBench.V25>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_19(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T26 track, out global::KindBench.V26 clip, out Tl.Frame<global::KindBench.T26, global::KindBench.V26> frame)
{
track = *(global::KindBench.T26*)trackPtr;
clip = *(global::KindBench.V26*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V26 __second = *(global::KindBench.V26*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T26, global::KindBench.V26>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_20(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T27 track, out global::KindBench.V27 clip, out Tl.Frame<global::KindBench.T27, global::KindBench.V27> frame)
{
track = *(global::KindBench.T27*)trackPtr;
clip = *(global::KindBench.V27*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V27 __second = *(global::KindBench.V27*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T27, global::KindBench.V27>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_21(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T28 track, out global::KindBench.V28 clip, out Tl.Frame<global::KindBench.T28, global::KindBench.V28> frame)
{
track = *(global::KindBench.T28*)trackPtr;
clip = *(global::KindBench.V28*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V28 __second = *(global::KindBench.V28*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T28, global::KindBench.V28>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_22(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T29 track, out global::KindBench.V29 clip, out Tl.Frame<global::KindBench.T29, global::KindBench.V29> frame)
{
track = *(global::KindBench.T29*)trackPtr;
clip = *(global::KindBench.V29*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V29 __second = *(global::KindBench.V29*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T29, global::KindBench.V29>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_23(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T3 track, out global::KindBench.V3 clip, out Tl.Frame<global::KindBench.T3, global::KindBench.V3> frame)
{
track = *(global::KindBench.T3*)trackPtr;
clip = *(global::KindBench.V3*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V3 __second = *(global::KindBench.V3*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T3, global::KindBench.V3>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_24(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T30 track, out global::KindBench.V30 clip, out Tl.Frame<global::KindBench.T30, global::KindBench.V30> frame)
{
track = *(global::KindBench.T30*)trackPtr;
clip = *(global::KindBench.V30*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V30 __second = *(global::KindBench.V30*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T30, global::KindBench.V30>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_25(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T31 track, out global::KindBench.V31 clip, out Tl.Frame<global::KindBench.T31, global::KindBench.V31> frame)
{
track = *(global::KindBench.T31*)trackPtr;
clip = *(global::KindBench.V31*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V31 __second = *(global::KindBench.V31*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T31, global::KindBench.V31>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_26(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T32 track, out global::KindBench.V32 clip, out Tl.Frame<global::KindBench.T32, global::KindBench.V32> frame)
{
track = *(global::KindBench.T32*)trackPtr;
clip = *(global::KindBench.V32*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V32 __second = *(global::KindBench.V32*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T32, global::KindBench.V32>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_27(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T33 track, out global::KindBench.V33 clip, out Tl.Frame<global::KindBench.T33, global::KindBench.V33> frame)
{
track = *(global::KindBench.T33*)trackPtr;
clip = *(global::KindBench.V33*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V33 __second = *(global::KindBench.V33*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T33, global::KindBench.V33>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_28(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T34 track, out global::KindBench.V34 clip, out Tl.Frame<global::KindBench.T34, global::KindBench.V34> frame)
{
track = *(global::KindBench.T34*)trackPtr;
clip = *(global::KindBench.V34*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V34 __second = *(global::KindBench.V34*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T34, global::KindBench.V34>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_29(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T35 track, out global::KindBench.V35 clip, out Tl.Frame<global::KindBench.T35, global::KindBench.V35> frame)
{
track = *(global::KindBench.T35*)trackPtr;
clip = *(global::KindBench.V35*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V35 __second = *(global::KindBench.V35*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T35, global::KindBench.V35>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_30(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T36 track, out global::KindBench.V36 clip, out Tl.Frame<global::KindBench.T36, global::KindBench.V36> frame)
{
track = *(global::KindBench.T36*)trackPtr;
clip = *(global::KindBench.V36*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V36 __second = *(global::KindBench.V36*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T36, global::KindBench.V36>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_31(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T37 track, out global::KindBench.V37 clip, out Tl.Frame<global::KindBench.T37, global::KindBench.V37> frame)
{
track = *(global::KindBench.T37*)trackPtr;
clip = *(global::KindBench.V37*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V37 __second = *(global::KindBench.V37*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T37, global::KindBench.V37>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_32(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T38 track, out global::KindBench.V38 clip, out Tl.Frame<global::KindBench.T38, global::KindBench.V38> frame)
{
track = *(global::KindBench.T38*)trackPtr;
clip = *(global::KindBench.V38*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V38 __second = *(global::KindBench.V38*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T38, global::KindBench.V38>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_33(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T39 track, out global::KindBench.V39 clip, out Tl.Frame<global::KindBench.T39, global::KindBench.V39> frame)
{
track = *(global::KindBench.T39*)trackPtr;
clip = *(global::KindBench.V39*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V39 __second = *(global::KindBench.V39*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T39, global::KindBench.V39>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_34(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T4 track, out global::KindBench.V4 clip, out Tl.Frame<global::KindBench.T4, global::KindBench.V4> frame)
{
track = *(global::KindBench.T4*)trackPtr;
clip = *(global::KindBench.V4*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V4 __second = *(global::KindBench.V4*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T4, global::KindBench.V4>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_35(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T40 track, out global::KindBench.V40 clip, out Tl.Frame<global::KindBench.T40, global::KindBench.V40> frame)
{
track = *(global::KindBench.T40*)trackPtr;
clip = *(global::KindBench.V40*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V40 __second = *(global::KindBench.V40*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T40, global::KindBench.V40>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_36(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T41 track, out global::KindBench.V41 clip, out Tl.Frame<global::KindBench.T41, global::KindBench.V41> frame)
{
track = *(global::KindBench.T41*)trackPtr;
clip = *(global::KindBench.V41*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V41 __second = *(global::KindBench.V41*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T41, global::KindBench.V41>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_37(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T42 track, out global::KindBench.V42 clip, out Tl.Frame<global::KindBench.T42, global::KindBench.V42> frame)
{
track = *(global::KindBench.T42*)trackPtr;
clip = *(global::KindBench.V42*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V42 __second = *(global::KindBench.V42*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T42, global::KindBench.V42>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_38(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T43 track, out global::KindBench.V43 clip, out Tl.Frame<global::KindBench.T43, global::KindBench.V43> frame)
{
track = *(global::KindBench.T43*)trackPtr;
clip = *(global::KindBench.V43*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V43 __second = *(global::KindBench.V43*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T43, global::KindBench.V43>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_39(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T44 track, out global::KindBench.V44 clip, out Tl.Frame<global::KindBench.T44, global::KindBench.V44> frame)
{
track = *(global::KindBench.T44*)trackPtr;
clip = *(global::KindBench.V44*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V44 __second = *(global::KindBench.V44*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T44, global::KindBench.V44>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_40(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T45 track, out global::KindBench.V45 clip, out Tl.Frame<global::KindBench.T45, global::KindBench.V45> frame)
{
track = *(global::KindBench.T45*)trackPtr;
clip = *(global::KindBench.V45*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V45 __second = *(global::KindBench.V45*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T45, global::KindBench.V45>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_41(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T46 track, out global::KindBench.V46 clip, out Tl.Frame<global::KindBench.T46, global::KindBench.V46> frame)
{
track = *(global::KindBench.T46*)trackPtr;
clip = *(global::KindBench.V46*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V46 __second = *(global::KindBench.V46*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T46, global::KindBench.V46>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_42(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T47 track, out global::KindBench.V47 clip, out Tl.Frame<global::KindBench.T47, global::KindBench.V47> frame)
{
track = *(global::KindBench.T47*)trackPtr;
clip = *(global::KindBench.V47*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V47 __second = *(global::KindBench.V47*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T47, global::KindBench.V47>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_43(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T48 track, out global::KindBench.V48 clip, out Tl.Frame<global::KindBench.T48, global::KindBench.V48> frame)
{
track = *(global::KindBench.T48*)trackPtr;
clip = *(global::KindBench.V48*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V48 __second = *(global::KindBench.V48*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T48, global::KindBench.V48>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_44(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T49 track, out global::KindBench.V49 clip, out Tl.Frame<global::KindBench.T49, global::KindBench.V49> frame)
{
track = *(global::KindBench.T49*)trackPtr;
clip = *(global::KindBench.V49*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V49 __second = *(global::KindBench.V49*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T49, global::KindBench.V49>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_45(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T5 track, out global::KindBench.V5 clip, out Tl.Frame<global::KindBench.T5, global::KindBench.V5> frame)
{
track = *(global::KindBench.T5*)trackPtr;
clip = *(global::KindBench.V5*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V5 __second = *(global::KindBench.V5*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T5, global::KindBench.V5>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_46(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T50 track, out global::KindBench.V50 clip, out Tl.Frame<global::KindBench.T50, global::KindBench.V50> frame)
{
track = *(global::KindBench.T50*)trackPtr;
clip = *(global::KindBench.V50*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V50 __second = *(global::KindBench.V50*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T50, global::KindBench.V50>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_47(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T51 track, out global::KindBench.V51 clip, out Tl.Frame<global::KindBench.T51, global::KindBench.V51> frame)
{
track = *(global::KindBench.T51*)trackPtr;
clip = *(global::KindBench.V51*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V51 __second = *(global::KindBench.V51*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T51, global::KindBench.V51>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_48(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T52 track, out global::KindBench.V52 clip, out Tl.Frame<global::KindBench.T52, global::KindBench.V52> frame)
{
track = *(global::KindBench.T52*)trackPtr;
clip = *(global::KindBench.V52*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V52 __second = *(global::KindBench.V52*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T52, global::KindBench.V52>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_49(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T53 track, out global::KindBench.V53 clip, out Tl.Frame<global::KindBench.T53, global::KindBench.V53> frame)
{
track = *(global::KindBench.T53*)trackPtr;
clip = *(global::KindBench.V53*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V53 __second = *(global::KindBench.V53*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T53, global::KindBench.V53>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_50(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T54 track, out global::KindBench.V54 clip, out Tl.Frame<global::KindBench.T54, global::KindBench.V54> frame)
{
track = *(global::KindBench.T54*)trackPtr;
clip = *(global::KindBench.V54*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V54 __second = *(global::KindBench.V54*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T54, global::KindBench.V54>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_51(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T55 track, out global::KindBench.V55 clip, out Tl.Frame<global::KindBench.T55, global::KindBench.V55> frame)
{
track = *(global::KindBench.T55*)trackPtr;
clip = *(global::KindBench.V55*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V55 __second = *(global::KindBench.V55*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T55, global::KindBench.V55>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_52(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T56 track, out global::KindBench.V56 clip, out Tl.Frame<global::KindBench.T56, global::KindBench.V56> frame)
{
track = *(global::KindBench.T56*)trackPtr;
clip = *(global::KindBench.V56*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V56 __second = *(global::KindBench.V56*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T56, global::KindBench.V56>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_53(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T57 track, out global::KindBench.V57 clip, out Tl.Frame<global::KindBench.T57, global::KindBench.V57> frame)
{
track = *(global::KindBench.T57*)trackPtr;
clip = *(global::KindBench.V57*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V57 __second = *(global::KindBench.V57*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T57, global::KindBench.V57>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_54(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T58 track, out global::KindBench.V58 clip, out Tl.Frame<global::KindBench.T58, global::KindBench.V58> frame)
{
track = *(global::KindBench.T58*)trackPtr;
clip = *(global::KindBench.V58*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V58 __second = *(global::KindBench.V58*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T58, global::KindBench.V58>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_55(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T59 track, out global::KindBench.V59 clip, out Tl.Frame<global::KindBench.T59, global::KindBench.V59> frame)
{
track = *(global::KindBench.T59*)trackPtr;
clip = *(global::KindBench.V59*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V59 __second = *(global::KindBench.V59*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T59, global::KindBench.V59>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_56(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T6 track, out global::KindBench.V6 clip, out Tl.Frame<global::KindBench.T6, global::KindBench.V6> frame)
{
track = *(global::KindBench.T6*)trackPtr;
clip = *(global::KindBench.V6*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V6 __second = *(global::KindBench.V6*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T6, global::KindBench.V6>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_57(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T60 track, out global::KindBench.V60 clip, out Tl.Frame<global::KindBench.T60, global::KindBench.V60> frame)
{
track = *(global::KindBench.T60*)trackPtr;
clip = *(global::KindBench.V60*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V60 __second = *(global::KindBench.V60*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T60, global::KindBench.V60>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_58(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T61 track, out global::KindBench.V61 clip, out Tl.Frame<global::KindBench.T61, global::KindBench.V61> frame)
{
track = *(global::KindBench.T61*)trackPtr;
clip = *(global::KindBench.V61*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V61 __second = *(global::KindBench.V61*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T61, global::KindBench.V61>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_59(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T7 track, out global::KindBench.V7 clip, out Tl.Frame<global::KindBench.T7, global::KindBench.V7> frame)
{
track = *(global::KindBench.T7*)trackPtr;
clip = *(global::KindBench.V7*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V7 __second = *(global::KindBench.V7*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T7, global::KindBench.V7>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_60(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T8 track, out global::KindBench.V8 clip, out Tl.Frame<global::KindBench.T8, global::KindBench.V8> frame)
{
track = *(global::KindBench.T8*)trackPtr;
clip = *(global::KindBench.V8*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V8 __second = *(global::KindBench.V8*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T8, global::KindBench.V8>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_61(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.T9 track, out global::KindBench.V9 clip, out Tl.Frame<global::KindBench.T9, global::KindBench.V9> frame)
{
track = *(global::KindBench.T9*)trackPtr;
clip = *(global::KindBench.V9*)firstPtr;
if (secondPtr != null)
{
global::KindBench.V9 __second = *(global::KindBench.V9*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.T9, global::KindBench.V9>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Frame_62(byte* trackPtr, byte* firstPtr, byte* secondPtr, float blend, ushort tick, ushort windowLength, ushort withinClip, ushort trackIndex, ushort duration, sbyte direction, Tl.FrameFlags extra, out global::KindBench.HitTrack track, out global::KindBench.HitClip clip, out Tl.Frame<global::KindBench.HitTrack, global::KindBench.HitClip> frame)
{
track = *(global::KindBench.HitTrack*)trackPtr;
clip = *(global::KindBench.HitClip*)firstPtr;
if (secondPtr != null)
{
global::KindBench.HitClip __second = *(global::KindBench.HitClip*)secondPtr;
track.Blend(in clip, in __second, blend, out clip);
}
var __flags = (direction < 0 ? __FF.Reverse : __FF.None) | extra;
if (withinClip == 0) __flags |= __FF.ClipStart;
if (withinClip == (ushort)(windowLength - 1)) __flags |= __FF.ClipEnd;
if (tick == 0) __flags |= __FF.TimelineStart;
if (tick == (ushort)(duration - 1)) __flags |= __FF.TimelineEnd;
frame = new Tl.Frame<global::KindBench.HitTrack, global::KindBench.HitClip>(in track, in clip, tick, windowLength, withinClip, trackIndex, __flags);
}
internal static void Run(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward, float* __c0, int* __c1, int __n)
{
var __ks = players.Kinds;
if (__ks != null)
{
Kinds(world, players, __ks, forward, __c0, __c1, __n, 0, 2147483647);
__ks.ClearPulseHits(__ks.IndexOf("KindBench.Dmg"), __n);
}
}
internal static void Kinds(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord)
{
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.Dmg"))) Kind_0_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_0(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (!Fused(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord))
{
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K0"))) Kind_1_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_1(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K1"))) Kind_2_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_2(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K10"))) Kind_3_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_3(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K11"))) Kind_4_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_4(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K12"))) Kind_5_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_5(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K13"))) Kind_6_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_6(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K14"))) Kind_7_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_7(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K15"))) Kind_8_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_8(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K16"))) Kind_9_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_9(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K17"))) Kind_10_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_10(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
}
else if (players.Params.Bound != 0 && (__ks.FedByParams(__ks.IndexOf("KindBench.K0")) || __ks.FedByParams(__ks.IndexOf("KindBench.K1")) || __ks.FedByParams(__ks.IndexOf("KindBench.K10")) || __ks.FedByParams(__ks.IndexOf("KindBench.K11")) || __ks.FedByParams(__ks.IndexOf("KindBench.K12")) || __ks.FedByParams(__ks.IndexOf("KindBench.K13")) || __ks.FedByParams(__ks.IndexOf("KindBench.K14")) || __ks.FedByParams(__ks.IndexOf("KindBench.K15")) || __ks.FedByParams(__ks.IndexOf("KindBench.K16")) || __ks.FedByParams(__ks.IndexOf("KindBench.K17"))))
{
Kind_1_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, true);
Kind_2_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, true);
Kind_3_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, true);
Kind_4_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, true);
Kind_5_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, true);
Kind_6_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, true);
Kind_7_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, true);
Kind_8_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, true);
Kind_9_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, true);
Kind_10_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, true);
}
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K18"))) Kind_11_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_11(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K19"))) Kind_12_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_12(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K2"))) Kind_13_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_13(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K20"))) Kind_14_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_14(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K21"))) Kind_15_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_15(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K22"))) Kind_16_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_16(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K23"))) Kind_17_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_17(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K24"))) Kind_18_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_18(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K25"))) Kind_19_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_19(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K26"))) Kind_20_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_20(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K27"))) Kind_21_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_21(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K28"))) Kind_22_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_22(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K29"))) Kind_23_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_23(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K3"))) Kind_24_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_24(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K30"))) Kind_25_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_25(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K31"))) Kind_26_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_26(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K32"))) Kind_27_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_27(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K33"))) Kind_28_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_28(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K34"))) Kind_29_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_29(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K35"))) Kind_30_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_30(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K36"))) Kind_31_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_31(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K37"))) Kind_32_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_32(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K38"))) Kind_33_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_33(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K39"))) Kind_34_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_34(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K4"))) Kind_35_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_35(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K40"))) Kind_36_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_36(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K41"))) Kind_37_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_37(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K42"))) Kind_38_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_38(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K43"))) Kind_39_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_39(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K44"))) Kind_40_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_40(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K45"))) Kind_41_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_41(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K46"))) Kind_42_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_42(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K47"))) Kind_43_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_43(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K48"))) Kind_44_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_44(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K49"))) Kind_45_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_45(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K5"))) Kind_46_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_46(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K50"))) Kind_47_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_47(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K51"))) Kind_48_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_48(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K52"))) Kind_49_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_49(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K53"))) Kind_50_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_50(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K54"))) Kind_51_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_51(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K55"))) Kind_52_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_52(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K56"))) Kind_53_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_53(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K57"))) Kind_54_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_54(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K58"))) Kind_55_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_55(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K59"))) Kind_56_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_56(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K6"))) Kind_57_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_57(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K60"))) Kind_58_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_58(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K61"))) Kind_59_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_59(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K7"))) Kind_60_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_60(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K8"))) Kind_61_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_61(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
if (players.Params.Bound != 0 && __ks.FedByParams(__ks.IndexOf("KindBench.K9"))) Kind_62_Bound(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, false); else Kind_62(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord);
}
internal static void Kind_0(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_0Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_0Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_0Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.Dmg", sizeof(int), "KindBench.Hit.Start:1", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.Dmg");
var __kt = __ks.Table(__kid);
if (__kt != null && __routes != null)
{
if (__firstWord < 0) __firstWord = 0;
if (__endWord > __kt->Words) __endWord = __kt->Words;
if (__firstWord > __endWord) __firstWord = __endWord;
var __stride = __kt->Stride;
var __lst = __ks.ListedOf(__kid);
var __kpe = default(KindPulses_0); var __kpv = __ks.DispatchPulseValues<int, KindPulses_0>(__kid, __me, ref __kpe);
if (__kpv != null)
{
var __hp = __ks.PulseHitsOf(__kid);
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
if (__has) global::KindBench.Dmg.Combine(ref __total, in __pv[__p]); else { __total = __pv[__p]; __has = true; }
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
byte* __row62 = (byte*)__def->FrameRow;
byte* __first62 = __row62 + sizeof(global::KindBench.HitTrack);
byte* __second62 = __def->FactorSpan == 0 ? null : __first62 + sizeof(global::KindBench.HitClip);
float __blend62 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len62 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within62 = (ushort)(__tick - __def->WindowStart);
sbyte __dir62 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_62(__row62, __first62, __second62, __blend62, __tick, __len62, __within62, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir62, __kflags, out var __t62, out var __cc62, out var __f62);
__v = global::KindBench.Hit.Start(in __f62);
__ok = true;
break;
}
}
if (!__ok) continue;
}
if (__has) global::KindBench.Dmg.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__len != 0) __kt->Clear(__row);
}
if (__has) global::KindBench.Dmg.Apply(in __total, ref __c1[__e]);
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
while (__kb != 0)
{
var __row = (__kw << 6) + __Store.TrailingZeros(__kb);
__kb &= __kb - 1;
var __e = __kt->Entity[__row];
if (__e >= __n) continue;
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
int __total = default;
var __has = false;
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
byte* __row62 = (byte*)__def->FrameRow;
byte* __first62 = __row62 + sizeof(global::KindBench.HitTrack);
byte* __second62 = __def->FactorSpan == 0 ? null : __first62 + sizeof(global::KindBench.HitClip);
float __blend62 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len62 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within62 = (ushort)(__tick - __def->WindowStart);
sbyte __dir62 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_62(__row62, __first62, __second62, __blend62, __tick, __len62, __within62, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir62, __kflags, out var __t62, out var __cc62, out var __f62);
__v = global::KindBench.Hit.Start(in __f62);
__ok = true;
break;
}
}
if (!__ok) continue;
}
if (__has) global::KindBench.Dmg.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.Dmg.Apply(in __total, ref __c1[__e]);
}
__lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_0_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_0_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_0_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_0_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.Dmg", sizeof(int), "KindBench.Hit.Start:1", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.Dmg");
var __kt = __ks.Table(__kid);
if (__kt != null && __routes != null)
{
if (__firstWord < 0) __firstWord = 0;
if (__endWord > __kt->Words) __endWord = __kt->Words;
if (__firstWord > __endWord) __firstWord = __endWord;
var __stride = __kt->Stride;
var __lst = __ks.ListedOf(__kid);
var __ph = players.Params.Header; var __fed = __ks.FedByParams(__kid);
var __kpe = default(KindPulses_0); var __kpv = __ks.DispatchPulseValues<int, KindPulses_0>(__kid, __me, ref __kpe);
if (__kpv != null)
{
var __hp = __ks.PulseHitsOf(__kid);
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
if (__has) global::KindBench.Dmg.Combine(ref __total, in __pv[__p]); else { __total = __pv[__p]; __has = true; }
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
byte* __row62 = (byte*)__def->FrameRow;
byte* __first62 = __row62 + sizeof(global::KindBench.HitTrack);
byte* __second62 = __def->FactorSpan == 0 ? null : __first62 + sizeof(global::KindBench.HitClip);
float __blend62 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len62 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within62 = (ushort)(__tick - __def->WindowStart);
sbyte __dir62 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.HitClip __pf62, __ps62;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first62 = players.Params.Copy(__first62, (byte*)&__pf62, sizeof(global::KindBench.HitClip), __tl->Binds, __def->FirstBind, __e); if (__second62 != null) __second62 = players.Params.Copy(__second62, (byte*)&__ps62, sizeof(global::KindBench.HitClip), __tl->Binds, __def->SecondBind, __e); }
Frame_62(__row62, __first62, __second62, __blend62, __tick, __len62, __within62, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir62, __kflags, out var __t62, out var __cc62, out var __f62);
__v = global::KindBench.Hit.Start(in __f62);
__ok = true;
break;
}
}
if (!__ok) continue;
}
if (__has) global::KindBench.Dmg.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__len != 0) __kt->Clear(__row);
}
if (__has) global::KindBench.Dmg.Apply(in __total, ref __c1[__e]);
}
}
for (var __kw = __firstWord; __kw < __endWord; __kw++)
{
for (var __d = __kt->Active[__kw] & ~__kt->Enabled[__kw]; __d != 0; __d &= __d - 1)
{
var __row = (__kw << 6) + __Store.TrailingZeros(__d); var __e = __kt->Entity[__row]; if (__e >= __n) continue;
if (__only && ((uint)__kw >= (uint)(__ph->Count + 63 >> 6) || (__ph->Words[__kw] & (1ul << __row)) == 0 || (uint)__e >= (uint)__ph->Count || __ph->Layouts[__e] == 0)) continue;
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
var __run = __pview.RunOf(__e); var __cnt = __pview.CountOf(__e);
var __smp = sizeof(TCrossing) > 1 ? __ks.SamplesOf(__e) : 0;
var __copies = __smp == 0 ? null : __ks.CrossingsOf(__e);
var __pulses = 0;
var __sk = __smp == 0 ? 1 : Tl.KindRules.Depth(__copies, __smp);
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
int __total = default;
var __has = false;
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
byte* __row62 = (byte*)__def->FrameRow;
byte* __first62 = __row62 + sizeof(global::KindBench.HitTrack);
byte* __second62 = __def->FactorSpan == 0 ? null : __first62 + sizeof(global::KindBench.HitClip);
float __blend62 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len62 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within62 = (ushort)(__tick - __def->WindowStart);
sbyte __dir62 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.HitClip __pf62, __ps62;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first62 = players.Params.Copy(__first62, (byte*)&__pf62, sizeof(global::KindBench.HitClip), __tl->Binds, __def->FirstBind, __e); if (__second62 != null) __second62 = players.Params.Copy(__second62, (byte*)&__ps62, sizeof(global::KindBench.HitClip), __tl->Binds, __def->SecondBind, __e); }
Frame_62(__row62, __first62, __second62, __blend62, __tick, __len62, __within62, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir62, __kflags, out var __t62, out var __cc62, out var __f62);
__v = global::KindBench.Hit.Start(in __f62);
__ok = true;
break;
}
}
if (!__ok) continue;
}
if (__has) global::KindBench.Dmg.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.Dmg.Apply(in __total, ref __c1[__e]);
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
__a = default; __a = 0; __b = __a; __a += __v; global::KindBench.Dmg.Combine(ref __b, in __v); __Same(__a, __b);
__a = __v; __b = __v; __a += __v; global::KindBench.Dmg.Combine(ref __b, in __v); __Same(__a, __b);
if (__seen) { __a = __last; __b = __last; __a += __v; global::KindBench.Dmg.Combine(ref __b, in __v); __Same(__a, __b); }
__last = __v; __seen = true;
}
static void __Same(int __a, int __b)
{
if (__a != __b) throw new System.InvalidOperationException("Tl: kind 'KindBench.Dmg' declares Combine = Sum, but KindBench.Dmg.Combine gives a different result on values from the library; fix Combine or the declaration.");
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
byte* __row62 = (byte*)__def->FrameRow;
byte* __first62 = __row62 + sizeof(global::KindBench.HitTrack);
byte* __second62 = __def->FactorSpan == 0 ? null : __first62 + sizeof(global::KindBench.HitClip);
float __blend62 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len62 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within62 = (ushort)(__tick - __def->WindowStart);
sbyte __dir62 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_62(__row62, __first62, __second62, __blend62, __tick, __len62, __within62, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir62, __kflags, out var __t62, out var __cc62, out var __f62);
__v = global::KindBench.Hit.Start(in __f62);
__ok = true;
break;
}
}
if (!__ok) return false;
return true;
}
public void Combine(ref int total, in int next) { var __a = total; __a += next; global::KindBench.Dmg.Combine(ref total, in next); __Same(__a, total); }
}
internal static void Kind_1(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_1Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_1Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_1Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K0", sizeof(float), "KindBench.C0.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K0");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
if (__has) global::KindBench.K0.Combine(ref __total, in __sv);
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
byte* __row0 = (byte*)__def->FrameRow;
byte* __first0 = __row0 + sizeof(global::KindBench.T0);
byte* __second0 = __def->FactorSpan == 0 ? null : __first0 + sizeof(global::KindBench.V0);
float __blend0 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len0 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within0 = (ushort)(__tick - __def->WindowStart);
sbyte __dir0 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_0(__row0, __first0, __second0, __blend0, __tick, __len0, __within0, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir0, __kflags, out var __t0, out var __cc0, out var __f0);
__v = global::KindBench.C0.Evaluate(in __f0);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K0.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K0.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K0.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_1_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_1_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_1_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_1_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K0", sizeof(float), "KindBench.C0.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K0");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
if (__has) global::KindBench.K0.Combine(ref __total, in __sv);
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
byte* __row0 = (byte*)__def->FrameRow;
byte* __first0 = __row0 + sizeof(global::KindBench.T0);
byte* __second0 = __def->FactorSpan == 0 ? null : __first0 + sizeof(global::KindBench.V0);
float __blend0 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len0 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within0 = (ushort)(__tick - __def->WindowStart);
sbyte __dir0 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V0 __pf0, __ps0;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first0 = players.Params.Copy(__first0, (byte*)&__pf0, sizeof(global::KindBench.V0), __tl->Binds, __def->FirstBind, __e); if (__second0 != null) __second0 = players.Params.Copy(__second0, (byte*)&__ps0, sizeof(global::KindBench.V0), __tl->Binds, __def->SecondBind, __e); }
Frame_0(__row0, __first0, __second0, __blend0, __tick, __len0, __within0, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir0, __kflags, out var __t0, out var __cc0, out var __f0);
__v = global::KindBench.C0.Evaluate(in __f0);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K0.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K0.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K0.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal struct KindSpans_1 : Tl.IKindSpanValues<float>
{
float __last; bool __seen;
void __Law(in float __v)
{
float __a, __b;
__a = default; __a = -0f; __b = __a; __a += __v; global::KindBench.K0.Combine(ref __b, in __v); __Same(__a, __b);
__a = __v; __b = __v; __a += __v; global::KindBench.K0.Combine(ref __b, in __v); __Same(__a, __b);
if (__seen) { __a = __last; __b = __last; __a += __v; global::KindBench.K0.Combine(ref __b, in __v); __Same(__a, __b); }
__last = __v; __seen = true;
}
static void __Same(float __a, float __b)
{
if (System.BitConverter.SingleToInt32Bits(__a) != System.BitConverter.SingleToInt32Bits(__b)) throw new System.InvalidOperationException("Tl: kind 'KindBench.K0' declares Combine = Sum, but KindBench.K0.Combine gives a different result on values from the library; fix Combine or the declaration.");
}
public bool Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out float __v)
{
if (!__Evaluate(__r, __def, __tl, __tick, __backward, out __v)) return false;
__Law(in __v);
return true;
}
bool __Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out float __v)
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
byte* __first0 = __row0 + sizeof(global::KindBench.T0);
byte* __second0 = __def->FactorSpan == 0 ? null : __first0 + sizeof(global::KindBench.V0);
float __blend0 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len0 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within0 = (ushort)(__tick - __def->WindowStart);
sbyte __dir0 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_0(__row0, __first0, __second0, __blend0, __tick, __len0, __within0, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir0, __kflags, out var __t0, out var __cc0, out var __f0);
__v = global::KindBench.C0.Evaluate(in __f0);
__ok = true;
break;
}
}
if (!__ok) return false;
return true;
}
public void Combine(ref float total, in float next) { var __a = total; __a += next; global::KindBench.K0.Combine(ref total, in next); __Same(__a, total); }
}
internal static void Kind_2(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_2Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_2Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_2Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K1", sizeof(float), "KindBench.C1.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K1");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
if (__has) global::KindBench.K1.Combine(ref __total, in __sv);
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
byte* __first1 = __row1 + sizeof(global::KindBench.T1);
byte* __second1 = __def->FactorSpan == 0 ? null : __first1 + sizeof(global::KindBench.V1);
float __blend1 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len1 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within1 = (ushort)(__tick - __def->WindowStart);
sbyte __dir1 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_1(__row1, __first1, __second1, __blend1, __tick, __len1, __within1, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir1, __kflags, out var __t1, out var __cc1, out var __f1);
__v = global::KindBench.C1.Evaluate(in __f1);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K1.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K1.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K1.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_2_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_2_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_2_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_2_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K1", sizeof(float), "KindBench.C1.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K1");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
if (__has) global::KindBench.K1.Combine(ref __total, in __sv);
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
byte* __first1 = __row1 + sizeof(global::KindBench.T1);
byte* __second1 = __def->FactorSpan == 0 ? null : __first1 + sizeof(global::KindBench.V1);
float __blend1 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len1 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within1 = (ushort)(__tick - __def->WindowStart);
sbyte __dir1 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V1 __pf1, __ps1;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first1 = players.Params.Copy(__first1, (byte*)&__pf1, sizeof(global::KindBench.V1), __tl->Binds, __def->FirstBind, __e); if (__second1 != null) __second1 = players.Params.Copy(__second1, (byte*)&__ps1, sizeof(global::KindBench.V1), __tl->Binds, __def->SecondBind, __e); }
Frame_1(__row1, __first1, __second1, __blend1, __tick, __len1, __within1, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir1, __kflags, out var __t1, out var __cc1, out var __f1);
__v = global::KindBench.C1.Evaluate(in __f1);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K1.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K1.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K1.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal struct KindSpans_2 : Tl.IKindSpanValues<float>
{
float __last; bool __seen;
void __Law(in float __v)
{
float __a, __b;
__a = default; __a = -0f; __b = __a; __a += __v; global::KindBench.K1.Combine(ref __b, in __v); __Same(__a, __b);
__a = __v; __b = __v; __a += __v; global::KindBench.K1.Combine(ref __b, in __v); __Same(__a, __b);
if (__seen) { __a = __last; __b = __last; __a += __v; global::KindBench.K1.Combine(ref __b, in __v); __Same(__a, __b); }
__last = __v; __seen = true;
}
static void __Same(float __a, float __b)
{
if (System.BitConverter.SingleToInt32Bits(__a) != System.BitConverter.SingleToInt32Bits(__b)) throw new System.InvalidOperationException("Tl: kind 'KindBench.K1' declares Combine = Sum, but KindBench.K1.Combine gives a different result on values from the library; fix Combine or the declaration.");
}
public bool Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out float __v)
{
if (!__Evaluate(__r, __def, __tl, __tick, __backward, out __v)) return false;
__Law(in __v);
return true;
}
bool __Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out float __v)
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
byte* __first1 = __row1 + sizeof(global::KindBench.T1);
byte* __second1 = __def->FactorSpan == 0 ? null : __first1 + sizeof(global::KindBench.V1);
float __blend1 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len1 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within1 = (ushort)(__tick - __def->WindowStart);
sbyte __dir1 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_1(__row1, __first1, __second1, __blend1, __tick, __len1, __within1, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir1, __kflags, out var __t1, out var __cc1, out var __f1);
__v = global::KindBench.C1.Evaluate(in __f1);
__ok = true;
break;
}
}
if (!__ok) return false;
return true;
}
public void Combine(ref float total, in float next) { var __a = total; __a += next; global::KindBench.K1.Combine(ref total, in next); __Same(__a, total); }
}
internal static void Kind_3(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_3Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_3Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_3Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K10", sizeof(float), "KindBench.C10.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K10");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
if (__has) global::KindBench.K10.Combine(ref __total, in __sv);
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
byte* __row2 = (byte*)__def->FrameRow;
byte* __first2 = __row2 + sizeof(global::KindBench.T10);
byte* __second2 = __def->FactorSpan == 0 ? null : __first2 + sizeof(global::KindBench.V10);
float __blend2 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len2 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within2 = (ushort)(__tick - __def->WindowStart);
sbyte __dir2 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_2(__row2, __first2, __second2, __blend2, __tick, __len2, __within2, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir2, __kflags, out var __t2, out var __cc2, out var __f2);
__v = global::KindBench.C10.Evaluate(in __f2);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K10.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K10.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K10.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_3_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_3_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_3_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_3_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K10", sizeof(float), "KindBench.C10.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K10");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
if (__has) global::KindBench.K10.Combine(ref __total, in __sv);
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
byte* __row2 = (byte*)__def->FrameRow;
byte* __first2 = __row2 + sizeof(global::KindBench.T10);
byte* __second2 = __def->FactorSpan == 0 ? null : __first2 + sizeof(global::KindBench.V10);
float __blend2 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len2 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within2 = (ushort)(__tick - __def->WindowStart);
sbyte __dir2 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V10 __pf2, __ps2;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first2 = players.Params.Copy(__first2, (byte*)&__pf2, sizeof(global::KindBench.V10), __tl->Binds, __def->FirstBind, __e); if (__second2 != null) __second2 = players.Params.Copy(__second2, (byte*)&__ps2, sizeof(global::KindBench.V10), __tl->Binds, __def->SecondBind, __e); }
Frame_2(__row2, __first2, __second2, __blend2, __tick, __len2, __within2, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir2, __kflags, out var __t2, out var __cc2, out var __f2);
__v = global::KindBench.C10.Evaluate(in __f2);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K10.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K10.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K10.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal struct KindSpans_3 : Tl.IKindSpanValues<float>
{
float __last; bool __seen;
void __Law(in float __v)
{
float __a, __b;
__a = default; __a = -0f; __b = __a; __a += __v; global::KindBench.K10.Combine(ref __b, in __v); __Same(__a, __b);
__a = __v; __b = __v; __a += __v; global::KindBench.K10.Combine(ref __b, in __v); __Same(__a, __b);
if (__seen) { __a = __last; __b = __last; __a += __v; global::KindBench.K10.Combine(ref __b, in __v); __Same(__a, __b); }
__last = __v; __seen = true;
}
static void __Same(float __a, float __b)
{
if (System.BitConverter.SingleToInt32Bits(__a) != System.BitConverter.SingleToInt32Bits(__b)) throw new System.InvalidOperationException("Tl: kind 'KindBench.K10' declares Combine = Sum, but KindBench.K10.Combine gives a different result on values from the library; fix Combine or the declaration.");
}
public bool Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out float __v)
{
if (!__Evaluate(__r, __def, __tl, __tick, __backward, out __v)) return false;
__Law(in __v);
return true;
}
bool __Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out float __v)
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
byte* __row2 = (byte*)__def->FrameRow;
byte* __first2 = __row2 + sizeof(global::KindBench.T10);
byte* __second2 = __def->FactorSpan == 0 ? null : __first2 + sizeof(global::KindBench.V10);
float __blend2 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len2 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within2 = (ushort)(__tick - __def->WindowStart);
sbyte __dir2 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_2(__row2, __first2, __second2, __blend2, __tick, __len2, __within2, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir2, __kflags, out var __t2, out var __cc2, out var __f2);
__v = global::KindBench.C10.Evaluate(in __f2);
__ok = true;
break;
}
}
if (!__ok) return false;
return true;
}
public void Combine(ref float total, in float next) { var __a = total; __a += next; global::KindBench.K10.Combine(ref total, in next); __Same(__a, total); }
}
internal static void Kind_4(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_4Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_4Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_4Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K11", sizeof(float), "KindBench.C11.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K11");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
if (__has) global::KindBench.K11.Combine(ref __total, in __sv);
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
byte* __row3 = (byte*)__def->FrameRow;
byte* __first3 = __row3 + sizeof(global::KindBench.T11);
byte* __second3 = __def->FactorSpan == 0 ? null : __first3 + sizeof(global::KindBench.V11);
float __blend3 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len3 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within3 = (ushort)(__tick - __def->WindowStart);
sbyte __dir3 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_3(__row3, __first3, __second3, __blend3, __tick, __len3, __within3, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir3, __kflags, out var __t3, out var __cc3, out var __f3);
__v = global::KindBench.C11.Evaluate(in __f3);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K11.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K11.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K11.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_4_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_4_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_4_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_4_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K11", sizeof(float), "KindBench.C11.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K11");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
if (__has) global::KindBench.K11.Combine(ref __total, in __sv);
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
byte* __row3 = (byte*)__def->FrameRow;
byte* __first3 = __row3 + sizeof(global::KindBench.T11);
byte* __second3 = __def->FactorSpan == 0 ? null : __first3 + sizeof(global::KindBench.V11);
float __blend3 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len3 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within3 = (ushort)(__tick - __def->WindowStart);
sbyte __dir3 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V11 __pf3, __ps3;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first3 = players.Params.Copy(__first3, (byte*)&__pf3, sizeof(global::KindBench.V11), __tl->Binds, __def->FirstBind, __e); if (__second3 != null) __second3 = players.Params.Copy(__second3, (byte*)&__ps3, sizeof(global::KindBench.V11), __tl->Binds, __def->SecondBind, __e); }
Frame_3(__row3, __first3, __second3, __blend3, __tick, __len3, __within3, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir3, __kflags, out var __t3, out var __cc3, out var __f3);
__v = global::KindBench.C11.Evaluate(in __f3);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K11.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K11.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K11.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal struct KindSpans_4 : Tl.IKindSpanValues<float>
{
float __last; bool __seen;
void __Law(in float __v)
{
float __a, __b;
__a = default; __a = -0f; __b = __a; __a += __v; global::KindBench.K11.Combine(ref __b, in __v); __Same(__a, __b);
__a = __v; __b = __v; __a += __v; global::KindBench.K11.Combine(ref __b, in __v); __Same(__a, __b);
if (__seen) { __a = __last; __b = __last; __a += __v; global::KindBench.K11.Combine(ref __b, in __v); __Same(__a, __b); }
__last = __v; __seen = true;
}
static void __Same(float __a, float __b)
{
if (System.BitConverter.SingleToInt32Bits(__a) != System.BitConverter.SingleToInt32Bits(__b)) throw new System.InvalidOperationException("Tl: kind 'KindBench.K11' declares Combine = Sum, but KindBench.K11.Combine gives a different result on values from the library; fix Combine or the declaration.");
}
public bool Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out float __v)
{
if (!__Evaluate(__r, __def, __tl, __tick, __backward, out __v)) return false;
__Law(in __v);
return true;
}
bool __Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out float __v)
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
byte* __row3 = (byte*)__def->FrameRow;
byte* __first3 = __row3 + sizeof(global::KindBench.T11);
byte* __second3 = __def->FactorSpan == 0 ? null : __first3 + sizeof(global::KindBench.V11);
float __blend3 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len3 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within3 = (ushort)(__tick - __def->WindowStart);
sbyte __dir3 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_3(__row3, __first3, __second3, __blend3, __tick, __len3, __within3, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir3, __kflags, out var __t3, out var __cc3, out var __f3);
__v = global::KindBench.C11.Evaluate(in __f3);
__ok = true;
break;
}
}
if (!__ok) return false;
return true;
}
public void Combine(ref float total, in float next) { var __a = total; __a += next; global::KindBench.K11.Combine(ref total, in next); __Same(__a, total); }
}
internal static void Kind_5(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_5Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_5Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_5Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K12", sizeof(float), "KindBench.C12.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K12");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
if (__has) global::KindBench.K12.Combine(ref __total, in __sv);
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
byte* __row4 = (byte*)__def->FrameRow;
byte* __first4 = __row4 + sizeof(global::KindBench.T12);
byte* __second4 = __def->FactorSpan == 0 ? null : __first4 + sizeof(global::KindBench.V12);
float __blend4 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len4 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within4 = (ushort)(__tick - __def->WindowStart);
sbyte __dir4 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_4(__row4, __first4, __second4, __blend4, __tick, __len4, __within4, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir4, __kflags, out var __t4, out var __cc4, out var __f4);
__v = global::KindBench.C12.Evaluate(in __f4);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K12.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K12.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K12.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_5_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_5_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_5_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_5_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K12", sizeof(float), "KindBench.C12.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K12");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
if (__has) global::KindBench.K12.Combine(ref __total, in __sv);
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
byte* __row4 = (byte*)__def->FrameRow;
byte* __first4 = __row4 + sizeof(global::KindBench.T12);
byte* __second4 = __def->FactorSpan == 0 ? null : __first4 + sizeof(global::KindBench.V12);
float __blend4 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len4 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within4 = (ushort)(__tick - __def->WindowStart);
sbyte __dir4 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V12 __pf4, __ps4;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first4 = players.Params.Copy(__first4, (byte*)&__pf4, sizeof(global::KindBench.V12), __tl->Binds, __def->FirstBind, __e); if (__second4 != null) __second4 = players.Params.Copy(__second4, (byte*)&__ps4, sizeof(global::KindBench.V12), __tl->Binds, __def->SecondBind, __e); }
Frame_4(__row4, __first4, __second4, __blend4, __tick, __len4, __within4, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir4, __kflags, out var __t4, out var __cc4, out var __f4);
__v = global::KindBench.C12.Evaluate(in __f4);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K12.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K12.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K12.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal struct KindSpans_5 : Tl.IKindSpanValues<float>
{
float __last; bool __seen;
void __Law(in float __v)
{
float __a, __b;
__a = default; __a = -0f; __b = __a; __a += __v; global::KindBench.K12.Combine(ref __b, in __v); __Same(__a, __b);
__a = __v; __b = __v; __a += __v; global::KindBench.K12.Combine(ref __b, in __v); __Same(__a, __b);
if (__seen) { __a = __last; __b = __last; __a += __v; global::KindBench.K12.Combine(ref __b, in __v); __Same(__a, __b); }
__last = __v; __seen = true;
}
static void __Same(float __a, float __b)
{
if (System.BitConverter.SingleToInt32Bits(__a) != System.BitConverter.SingleToInt32Bits(__b)) throw new System.InvalidOperationException("Tl: kind 'KindBench.K12' declares Combine = Sum, but KindBench.K12.Combine gives a different result on values from the library; fix Combine or the declaration.");
}
public bool Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out float __v)
{
if (!__Evaluate(__r, __def, __tl, __tick, __backward, out __v)) return false;
__Law(in __v);
return true;
}
bool __Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out float __v)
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
byte* __first4 = __row4 + sizeof(global::KindBench.T12);
byte* __second4 = __def->FactorSpan == 0 ? null : __first4 + sizeof(global::KindBench.V12);
float __blend4 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len4 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within4 = (ushort)(__tick - __def->WindowStart);
sbyte __dir4 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_4(__row4, __first4, __second4, __blend4, __tick, __len4, __within4, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir4, __kflags, out var __t4, out var __cc4, out var __f4);
__v = global::KindBench.C12.Evaluate(in __f4);
__ok = true;
break;
}
}
if (!__ok) return false;
return true;
}
public void Combine(ref float total, in float next) { var __a = total; __a += next; global::KindBench.K12.Combine(ref total, in next); __Same(__a, total); }
}
internal static void Kind_6(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_6Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_6Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_6Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K13", sizeof(float), "KindBench.C13.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K13");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
if (__has) global::KindBench.K13.Combine(ref __total, in __sv);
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
byte* __row5 = (byte*)__def->FrameRow;
byte* __first5 = __row5 + sizeof(global::KindBench.T13);
byte* __second5 = __def->FactorSpan == 0 ? null : __first5 + sizeof(global::KindBench.V13);
float __blend5 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len5 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within5 = (ushort)(__tick - __def->WindowStart);
sbyte __dir5 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_5(__row5, __first5, __second5, __blend5, __tick, __len5, __within5, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir5, __kflags, out var __t5, out var __cc5, out var __f5);
__v = global::KindBench.C13.Evaluate(in __f5);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K13.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K13.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K13.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_6_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_6_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_6_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_6_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K13", sizeof(float), "KindBench.C13.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K13");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
if (__has) global::KindBench.K13.Combine(ref __total, in __sv);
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
byte* __row5 = (byte*)__def->FrameRow;
byte* __first5 = __row5 + sizeof(global::KindBench.T13);
byte* __second5 = __def->FactorSpan == 0 ? null : __first5 + sizeof(global::KindBench.V13);
float __blend5 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len5 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within5 = (ushort)(__tick - __def->WindowStart);
sbyte __dir5 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V13 __pf5, __ps5;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first5 = players.Params.Copy(__first5, (byte*)&__pf5, sizeof(global::KindBench.V13), __tl->Binds, __def->FirstBind, __e); if (__second5 != null) __second5 = players.Params.Copy(__second5, (byte*)&__ps5, sizeof(global::KindBench.V13), __tl->Binds, __def->SecondBind, __e); }
Frame_5(__row5, __first5, __second5, __blend5, __tick, __len5, __within5, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir5, __kflags, out var __t5, out var __cc5, out var __f5);
__v = global::KindBench.C13.Evaluate(in __f5);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K13.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K13.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K13.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal struct KindSpans_6 : Tl.IKindSpanValues<float>
{
float __last; bool __seen;
void __Law(in float __v)
{
float __a, __b;
__a = default; __a = -0f; __b = __a; __a += __v; global::KindBench.K13.Combine(ref __b, in __v); __Same(__a, __b);
__a = __v; __b = __v; __a += __v; global::KindBench.K13.Combine(ref __b, in __v); __Same(__a, __b);
if (__seen) { __a = __last; __b = __last; __a += __v; global::KindBench.K13.Combine(ref __b, in __v); __Same(__a, __b); }
__last = __v; __seen = true;
}
static void __Same(float __a, float __b)
{
if (System.BitConverter.SingleToInt32Bits(__a) != System.BitConverter.SingleToInt32Bits(__b)) throw new System.InvalidOperationException("Tl: kind 'KindBench.K13' declares Combine = Sum, but KindBench.K13.Combine gives a different result on values from the library; fix Combine or the declaration.");
}
public bool Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out float __v)
{
if (!__Evaluate(__r, __def, __tl, __tick, __backward, out __v)) return false;
__Law(in __v);
return true;
}
bool __Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out float __v)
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
byte* __row5 = (byte*)__def->FrameRow;
byte* __first5 = __row5 + sizeof(global::KindBench.T13);
byte* __second5 = __def->FactorSpan == 0 ? null : __first5 + sizeof(global::KindBench.V13);
float __blend5 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len5 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within5 = (ushort)(__tick - __def->WindowStart);
sbyte __dir5 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_5(__row5, __first5, __second5, __blend5, __tick, __len5, __within5, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir5, __kflags, out var __t5, out var __cc5, out var __f5);
__v = global::KindBench.C13.Evaluate(in __f5);
__ok = true;
break;
}
}
if (!__ok) return false;
return true;
}
public void Combine(ref float total, in float next) { var __a = total; __a += next; global::KindBench.K13.Combine(ref total, in next); __Same(__a, total); }
}
internal static void Kind_7(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_7Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_7Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_7Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K14", sizeof(float), "KindBench.C14.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K14");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
if (__has) global::KindBench.K14.Combine(ref __total, in __sv);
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
byte* __row6 = (byte*)__def->FrameRow;
byte* __first6 = __row6 + sizeof(global::KindBench.T14);
byte* __second6 = __def->FactorSpan == 0 ? null : __first6 + sizeof(global::KindBench.V14);
float __blend6 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len6 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within6 = (ushort)(__tick - __def->WindowStart);
sbyte __dir6 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_6(__row6, __first6, __second6, __blend6, __tick, __len6, __within6, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir6, __kflags, out var __t6, out var __cc6, out var __f6);
__v = global::KindBench.C14.Evaluate(in __f6);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K14.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K14.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K14.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_7_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_7_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_7_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_7_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K14", sizeof(float), "KindBench.C14.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K14");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
if (__has) global::KindBench.K14.Combine(ref __total, in __sv);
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
byte* __row6 = (byte*)__def->FrameRow;
byte* __first6 = __row6 + sizeof(global::KindBench.T14);
byte* __second6 = __def->FactorSpan == 0 ? null : __first6 + sizeof(global::KindBench.V14);
float __blend6 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len6 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within6 = (ushort)(__tick - __def->WindowStart);
sbyte __dir6 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V14 __pf6, __ps6;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first6 = players.Params.Copy(__first6, (byte*)&__pf6, sizeof(global::KindBench.V14), __tl->Binds, __def->FirstBind, __e); if (__second6 != null) __second6 = players.Params.Copy(__second6, (byte*)&__ps6, sizeof(global::KindBench.V14), __tl->Binds, __def->SecondBind, __e); }
Frame_6(__row6, __first6, __second6, __blend6, __tick, __len6, __within6, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir6, __kflags, out var __t6, out var __cc6, out var __f6);
__v = global::KindBench.C14.Evaluate(in __f6);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K14.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K14.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K14.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal struct KindSpans_7 : Tl.IKindSpanValues<float>
{
float __last; bool __seen;
void __Law(in float __v)
{
float __a, __b;
__a = default; __a = -0f; __b = __a; __a += __v; global::KindBench.K14.Combine(ref __b, in __v); __Same(__a, __b);
__a = __v; __b = __v; __a += __v; global::KindBench.K14.Combine(ref __b, in __v); __Same(__a, __b);
if (__seen) { __a = __last; __b = __last; __a += __v; global::KindBench.K14.Combine(ref __b, in __v); __Same(__a, __b); }
__last = __v; __seen = true;
}
static void __Same(float __a, float __b)
{
if (System.BitConverter.SingleToInt32Bits(__a) != System.BitConverter.SingleToInt32Bits(__b)) throw new System.InvalidOperationException("Tl: kind 'KindBench.K14' declares Combine = Sum, but KindBench.K14.Combine gives a different result on values from the library; fix Combine or the declaration.");
}
public bool Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out float __v)
{
if (!__Evaluate(__r, __def, __tl, __tick, __backward, out __v)) return false;
__Law(in __v);
return true;
}
bool __Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out float __v)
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
byte* __row6 = (byte*)__def->FrameRow;
byte* __first6 = __row6 + sizeof(global::KindBench.T14);
byte* __second6 = __def->FactorSpan == 0 ? null : __first6 + sizeof(global::KindBench.V14);
float __blend6 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len6 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within6 = (ushort)(__tick - __def->WindowStart);
sbyte __dir6 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_6(__row6, __first6, __second6, __blend6, __tick, __len6, __within6, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir6, __kflags, out var __t6, out var __cc6, out var __f6);
__v = global::KindBench.C14.Evaluate(in __f6);
__ok = true;
break;
}
}
if (!__ok) return false;
return true;
}
public void Combine(ref float total, in float next) { var __a = total; __a += next; global::KindBench.K14.Combine(ref total, in next); __Same(__a, total); }
}
internal static void Kind_8(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_8Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_8Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_8Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K15", sizeof(float), "KindBench.C15.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K15");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
if (__has) global::KindBench.K15.Combine(ref __total, in __sv);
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
byte* __row7 = (byte*)__def->FrameRow;
byte* __first7 = __row7 + sizeof(global::KindBench.T15);
byte* __second7 = __def->FactorSpan == 0 ? null : __first7 + sizeof(global::KindBench.V15);
float __blend7 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len7 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within7 = (ushort)(__tick - __def->WindowStart);
sbyte __dir7 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_7(__row7, __first7, __second7, __blend7, __tick, __len7, __within7, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir7, __kflags, out var __t7, out var __cc7, out var __f7);
__v = global::KindBench.C15.Evaluate(in __f7);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K15.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K15.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K15.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_8_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_8_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_8_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_8_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K15", sizeof(float), "KindBench.C15.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K15");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
if (__has) global::KindBench.K15.Combine(ref __total, in __sv);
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
byte* __row7 = (byte*)__def->FrameRow;
byte* __first7 = __row7 + sizeof(global::KindBench.T15);
byte* __second7 = __def->FactorSpan == 0 ? null : __first7 + sizeof(global::KindBench.V15);
float __blend7 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len7 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within7 = (ushort)(__tick - __def->WindowStart);
sbyte __dir7 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V15 __pf7, __ps7;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first7 = players.Params.Copy(__first7, (byte*)&__pf7, sizeof(global::KindBench.V15), __tl->Binds, __def->FirstBind, __e); if (__second7 != null) __second7 = players.Params.Copy(__second7, (byte*)&__ps7, sizeof(global::KindBench.V15), __tl->Binds, __def->SecondBind, __e); }
Frame_7(__row7, __first7, __second7, __blend7, __tick, __len7, __within7, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir7, __kflags, out var __t7, out var __cc7, out var __f7);
__v = global::KindBench.C15.Evaluate(in __f7);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K15.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K15.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K15.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal struct KindSpans_8 : Tl.IKindSpanValues<float>
{
float __last; bool __seen;
void __Law(in float __v)
{
float __a, __b;
__a = default; __a = -0f; __b = __a; __a += __v; global::KindBench.K15.Combine(ref __b, in __v); __Same(__a, __b);
__a = __v; __b = __v; __a += __v; global::KindBench.K15.Combine(ref __b, in __v); __Same(__a, __b);
if (__seen) { __a = __last; __b = __last; __a += __v; global::KindBench.K15.Combine(ref __b, in __v); __Same(__a, __b); }
__last = __v; __seen = true;
}
static void __Same(float __a, float __b)
{
if (System.BitConverter.SingleToInt32Bits(__a) != System.BitConverter.SingleToInt32Bits(__b)) throw new System.InvalidOperationException("Tl: kind 'KindBench.K15' declares Combine = Sum, but KindBench.K15.Combine gives a different result on values from the library; fix Combine or the declaration.");
}
public bool Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out float __v)
{
if (!__Evaluate(__r, __def, __tl, __tick, __backward, out __v)) return false;
__Law(in __v);
return true;
}
bool __Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out float __v)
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
byte* __row7 = (byte*)__def->FrameRow;
byte* __first7 = __row7 + sizeof(global::KindBench.T15);
byte* __second7 = __def->FactorSpan == 0 ? null : __first7 + sizeof(global::KindBench.V15);
float __blend7 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len7 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within7 = (ushort)(__tick - __def->WindowStart);
sbyte __dir7 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_7(__row7, __first7, __second7, __blend7, __tick, __len7, __within7, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir7, __kflags, out var __t7, out var __cc7, out var __f7);
__v = global::KindBench.C15.Evaluate(in __f7);
__ok = true;
break;
}
}
if (!__ok) return false;
return true;
}
public void Combine(ref float total, in float next) { var __a = total; __a += next; global::KindBench.K15.Combine(ref total, in next); __Same(__a, total); }
}
internal static void Kind_9(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_9Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_9Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_9Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K16", sizeof(float), "KindBench.C16.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K16");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
if (__has) global::KindBench.K16.Combine(ref __total, in __sv);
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
byte* __row8 = (byte*)__def->FrameRow;
byte* __first8 = __row8 + sizeof(global::KindBench.T16);
byte* __second8 = __def->FactorSpan == 0 ? null : __first8 + sizeof(global::KindBench.V16);
float __blend8 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len8 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within8 = (ushort)(__tick - __def->WindowStart);
sbyte __dir8 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_8(__row8, __first8, __second8, __blend8, __tick, __len8, __within8, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir8, __kflags, out var __t8, out var __cc8, out var __f8);
__v = global::KindBench.C16.Evaluate(in __f8);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K16.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K16.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K16.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_9_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_9_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_9_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_9_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K16", sizeof(float), "KindBench.C16.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K16");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
if (__has) global::KindBench.K16.Combine(ref __total, in __sv);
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
byte* __row8 = (byte*)__def->FrameRow;
byte* __first8 = __row8 + sizeof(global::KindBench.T16);
byte* __second8 = __def->FactorSpan == 0 ? null : __first8 + sizeof(global::KindBench.V16);
float __blend8 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len8 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within8 = (ushort)(__tick - __def->WindowStart);
sbyte __dir8 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V16 __pf8, __ps8;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first8 = players.Params.Copy(__first8, (byte*)&__pf8, sizeof(global::KindBench.V16), __tl->Binds, __def->FirstBind, __e); if (__second8 != null) __second8 = players.Params.Copy(__second8, (byte*)&__ps8, sizeof(global::KindBench.V16), __tl->Binds, __def->SecondBind, __e); }
Frame_8(__row8, __first8, __second8, __blend8, __tick, __len8, __within8, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir8, __kflags, out var __t8, out var __cc8, out var __f8);
__v = global::KindBench.C16.Evaluate(in __f8);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K16.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K16.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K16.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal struct KindSpans_9 : Tl.IKindSpanValues<float>
{
float __last; bool __seen;
void __Law(in float __v)
{
float __a, __b;
__a = default; __a = -0f; __b = __a; __a += __v; global::KindBench.K16.Combine(ref __b, in __v); __Same(__a, __b);
__a = __v; __b = __v; __a += __v; global::KindBench.K16.Combine(ref __b, in __v); __Same(__a, __b);
if (__seen) { __a = __last; __b = __last; __a += __v; global::KindBench.K16.Combine(ref __b, in __v); __Same(__a, __b); }
__last = __v; __seen = true;
}
static void __Same(float __a, float __b)
{
if (System.BitConverter.SingleToInt32Bits(__a) != System.BitConverter.SingleToInt32Bits(__b)) throw new System.InvalidOperationException("Tl: kind 'KindBench.K16' declares Combine = Sum, but KindBench.K16.Combine gives a different result on values from the library; fix Combine or the declaration.");
}
public bool Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out float __v)
{
if (!__Evaluate(__r, __def, __tl, __tick, __backward, out __v)) return false;
__Law(in __v);
return true;
}
bool __Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out float __v)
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
byte* __row8 = (byte*)__def->FrameRow;
byte* __first8 = __row8 + sizeof(global::KindBench.T16);
byte* __second8 = __def->FactorSpan == 0 ? null : __first8 + sizeof(global::KindBench.V16);
float __blend8 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len8 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within8 = (ushort)(__tick - __def->WindowStart);
sbyte __dir8 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_8(__row8, __first8, __second8, __blend8, __tick, __len8, __within8, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir8, __kflags, out var __t8, out var __cc8, out var __f8);
__v = global::KindBench.C16.Evaluate(in __f8);
__ok = true;
break;
}
}
if (!__ok) return false;
return true;
}
public void Combine(ref float total, in float next) { var __a = total; __a += next; global::KindBench.K16.Combine(ref total, in next); __Same(__a, total); }
}
internal static void Kind_10(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_10Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_10Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_10Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K17", sizeof(float), "KindBench.C17.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K17");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
if (__has) global::KindBench.K17.Combine(ref __total, in __sv);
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
byte* __row9 = (byte*)__def->FrameRow;
byte* __first9 = __row9 + sizeof(global::KindBench.T17);
byte* __second9 = __def->FactorSpan == 0 ? null : __first9 + sizeof(global::KindBench.V17);
float __blend9 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len9 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within9 = (ushort)(__tick - __def->WindowStart);
sbyte __dir9 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_9(__row9, __first9, __second9, __blend9, __tick, __len9, __within9, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir9, __kflags, out var __t9, out var __cc9, out var __f9);
__v = global::KindBench.C17.Evaluate(in __f9);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K17.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K17.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K17.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_10_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_10_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_10_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_10_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K17", sizeof(float), "KindBench.C17.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K17");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
if (__has) global::KindBench.K17.Combine(ref __total, in __sv);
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
byte* __row9 = (byte*)__def->FrameRow;
byte* __first9 = __row9 + sizeof(global::KindBench.T17);
byte* __second9 = __def->FactorSpan == 0 ? null : __first9 + sizeof(global::KindBench.V17);
float __blend9 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len9 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within9 = (ushort)(__tick - __def->WindowStart);
sbyte __dir9 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V17 __pf9, __ps9;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first9 = players.Params.Copy(__first9, (byte*)&__pf9, sizeof(global::KindBench.V17), __tl->Binds, __def->FirstBind, __e); if (__second9 != null) __second9 = players.Params.Copy(__second9, (byte*)&__ps9, sizeof(global::KindBench.V17), __tl->Binds, __def->SecondBind, __e); }
Frame_9(__row9, __first9, __second9, __blend9, __tick, __len9, __within9, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir9, __kflags, out var __t9, out var __cc9, out var __f9);
__v = global::KindBench.C17.Evaluate(in __f9);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K17.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K17.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K17.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal struct KindSpans_10 : Tl.IKindSpanValues<float>
{
float __last; bool __seen;
void __Law(in float __v)
{
float __a, __b;
__a = default; __a = -0f; __b = __a; __a += __v; global::KindBench.K17.Combine(ref __b, in __v); __Same(__a, __b);
__a = __v; __b = __v; __a += __v; global::KindBench.K17.Combine(ref __b, in __v); __Same(__a, __b);
if (__seen) { __a = __last; __b = __last; __a += __v; global::KindBench.K17.Combine(ref __b, in __v); __Same(__a, __b); }
__last = __v; __seen = true;
}
static void __Same(float __a, float __b)
{
if (System.BitConverter.SingleToInt32Bits(__a) != System.BitConverter.SingleToInt32Bits(__b)) throw new System.InvalidOperationException("Tl: kind 'KindBench.K17' declares Combine = Sum, but KindBench.K17.Combine gives a different result on values from the library; fix Combine or the declaration.");
}
public bool Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out float __v)
{
if (!__Evaluate(__r, __def, __tl, __tick, __backward, out __v)) return false;
__Law(in __v);
return true;
}
bool __Evaluate(int __r, Tl.LibraryStep* __def, Tl.LibraryTimeline* __tl, ushort __tick, bool __backward, out float __v)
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
byte* __row9 = (byte*)__def->FrameRow;
byte* __first9 = __row9 + sizeof(global::KindBench.T17);
byte* __second9 = __def->FactorSpan == 0 ? null : __first9 + sizeof(global::KindBench.V17);
float __blend9 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len9 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within9 = (ushort)(__tick - __def->WindowStart);
sbyte __dir9 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_9(__row9, __first9, __second9, __blend9, __tick, __len9, __within9, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir9, __kflags, out var __t9, out var __cc9, out var __f9);
__v = global::KindBench.C17.Evaluate(in __f9);
__ok = true;
break;
}
}
if (!__ok) return false;
return true;
}
public void Combine(ref float total, in float next) { var __a = total; __a += next; global::KindBench.K17.Combine(ref total, in next); __Same(__a, total); }
}
internal static void Kind_11(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_11Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_11Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_11Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K18", sizeof(float), "KindBench.C18.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K18");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row10 = (byte*)__def->FrameRow;
byte* __first10 = __row10 + sizeof(global::KindBench.T18);
byte* __second10 = __def->FactorSpan == 0 ? null : __first10 + sizeof(global::KindBench.V18);
float __blend10 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len10 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within10 = (ushort)(__tick - __def->WindowStart);
sbyte __dir10 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_10(__row10, __first10, __second10, __blend10, __tick, __len10, __within10, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir10, __kflags, out var __t10, out var __cc10, out var __f10);
__v = global::KindBench.C18.Evaluate(in __f10);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K18.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K18.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K18.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_11_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_11_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_11_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_11_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K18", sizeof(float), "KindBench.C18.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K18");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row10 = (byte*)__def->FrameRow;
byte* __first10 = __row10 + sizeof(global::KindBench.T18);
byte* __second10 = __def->FactorSpan == 0 ? null : __first10 + sizeof(global::KindBench.V18);
float __blend10 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len10 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within10 = (ushort)(__tick - __def->WindowStart);
sbyte __dir10 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V18 __pf10, __ps10;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first10 = players.Params.Copy(__first10, (byte*)&__pf10, sizeof(global::KindBench.V18), __tl->Binds, __def->FirstBind, __e); if (__second10 != null) __second10 = players.Params.Copy(__second10, (byte*)&__ps10, sizeof(global::KindBench.V18), __tl->Binds, __def->SecondBind, __e); }
Frame_10(__row10, __first10, __second10, __blend10, __tick, __len10, __within10, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir10, __kflags, out var __t10, out var __cc10, out var __f10);
__v = global::KindBench.C18.Evaluate(in __f10);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K18.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K18.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K18.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_12(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_12Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_12Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_12Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K19", sizeof(float), "KindBench.C19.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K19");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row11 = (byte*)__def->FrameRow;
byte* __first11 = __row11 + sizeof(global::KindBench.T19);
byte* __second11 = __def->FactorSpan == 0 ? null : __first11 + sizeof(global::KindBench.V19);
float __blend11 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len11 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within11 = (ushort)(__tick - __def->WindowStart);
sbyte __dir11 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_11(__row11, __first11, __second11, __blend11, __tick, __len11, __within11, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir11, __kflags, out var __t11, out var __cc11, out var __f11);
__v = global::KindBench.C19.Evaluate(in __f11);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K19.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K19.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K19.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_12_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_12_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_12_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_12_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K19", sizeof(float), "KindBench.C19.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K19");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row11 = (byte*)__def->FrameRow;
byte* __first11 = __row11 + sizeof(global::KindBench.T19);
byte* __second11 = __def->FactorSpan == 0 ? null : __first11 + sizeof(global::KindBench.V19);
float __blend11 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len11 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within11 = (ushort)(__tick - __def->WindowStart);
sbyte __dir11 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V19 __pf11, __ps11;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first11 = players.Params.Copy(__first11, (byte*)&__pf11, sizeof(global::KindBench.V19), __tl->Binds, __def->FirstBind, __e); if (__second11 != null) __second11 = players.Params.Copy(__second11, (byte*)&__ps11, sizeof(global::KindBench.V19), __tl->Binds, __def->SecondBind, __e); }
Frame_11(__row11, __first11, __second11, __blend11, __tick, __len11, __within11, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir11, __kflags, out var __t11, out var __cc11, out var __f11);
__v = global::KindBench.C19.Evaluate(in __f11);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K19.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K19.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K19.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_13(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_13Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_13Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_13Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K2", sizeof(float), "KindBench.C2.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K2");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row12 = (byte*)__def->FrameRow;
byte* __first12 = __row12 + sizeof(global::KindBench.T2);
byte* __second12 = __def->FactorSpan == 0 ? null : __first12 + sizeof(global::KindBench.V2);
float __blend12 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len12 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within12 = (ushort)(__tick - __def->WindowStart);
sbyte __dir12 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_12(__row12, __first12, __second12, __blend12, __tick, __len12, __within12, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir12, __kflags, out var __t12, out var __cc12, out var __f12);
__v = global::KindBench.C2.Evaluate(in __f12);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K2.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K2.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K2.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_13_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_13_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_13_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_13_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K2", sizeof(float), "KindBench.C2.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K2");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row12 = (byte*)__def->FrameRow;
byte* __first12 = __row12 + sizeof(global::KindBench.T2);
byte* __second12 = __def->FactorSpan == 0 ? null : __first12 + sizeof(global::KindBench.V2);
float __blend12 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len12 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within12 = (ushort)(__tick - __def->WindowStart);
sbyte __dir12 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V2 __pf12, __ps12;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first12 = players.Params.Copy(__first12, (byte*)&__pf12, sizeof(global::KindBench.V2), __tl->Binds, __def->FirstBind, __e); if (__second12 != null) __second12 = players.Params.Copy(__second12, (byte*)&__ps12, sizeof(global::KindBench.V2), __tl->Binds, __def->SecondBind, __e); }
Frame_12(__row12, __first12, __second12, __blend12, __tick, __len12, __within12, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir12, __kflags, out var __t12, out var __cc12, out var __f12);
__v = global::KindBench.C2.Evaluate(in __f12);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K2.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K2.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K2.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_14(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_14Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_14Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_14Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K20", sizeof(float), "KindBench.C20.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K20");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row13 = (byte*)__def->FrameRow;
byte* __first13 = __row13 + sizeof(global::KindBench.T20);
byte* __second13 = __def->FactorSpan == 0 ? null : __first13 + sizeof(global::KindBench.V20);
float __blend13 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len13 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within13 = (ushort)(__tick - __def->WindowStart);
sbyte __dir13 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_13(__row13, __first13, __second13, __blend13, __tick, __len13, __within13, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir13, __kflags, out var __t13, out var __cc13, out var __f13);
__v = global::KindBench.C20.Evaluate(in __f13);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K20.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K20.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K20.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_14_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_14_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_14_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_14_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K20", sizeof(float), "KindBench.C20.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K20");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row13 = (byte*)__def->FrameRow;
byte* __first13 = __row13 + sizeof(global::KindBench.T20);
byte* __second13 = __def->FactorSpan == 0 ? null : __first13 + sizeof(global::KindBench.V20);
float __blend13 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len13 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within13 = (ushort)(__tick - __def->WindowStart);
sbyte __dir13 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V20 __pf13, __ps13;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first13 = players.Params.Copy(__first13, (byte*)&__pf13, sizeof(global::KindBench.V20), __tl->Binds, __def->FirstBind, __e); if (__second13 != null) __second13 = players.Params.Copy(__second13, (byte*)&__ps13, sizeof(global::KindBench.V20), __tl->Binds, __def->SecondBind, __e); }
Frame_13(__row13, __first13, __second13, __blend13, __tick, __len13, __within13, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir13, __kflags, out var __t13, out var __cc13, out var __f13);
__v = global::KindBench.C20.Evaluate(in __f13);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K20.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K20.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K20.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_15(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_15Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_15Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_15Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K21", sizeof(float), "KindBench.C21.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K21");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row14 = (byte*)__def->FrameRow;
byte* __first14 = __row14 + sizeof(global::KindBench.T21);
byte* __second14 = __def->FactorSpan == 0 ? null : __first14 + sizeof(global::KindBench.V21);
float __blend14 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len14 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within14 = (ushort)(__tick - __def->WindowStart);
sbyte __dir14 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_14(__row14, __first14, __second14, __blend14, __tick, __len14, __within14, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir14, __kflags, out var __t14, out var __cc14, out var __f14);
__v = global::KindBench.C21.Evaluate(in __f14);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K21.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K21.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K21.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_15_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_15_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_15_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_15_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K21", sizeof(float), "KindBench.C21.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K21");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row14 = (byte*)__def->FrameRow;
byte* __first14 = __row14 + sizeof(global::KindBench.T21);
byte* __second14 = __def->FactorSpan == 0 ? null : __first14 + sizeof(global::KindBench.V21);
float __blend14 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len14 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within14 = (ushort)(__tick - __def->WindowStart);
sbyte __dir14 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V21 __pf14, __ps14;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first14 = players.Params.Copy(__first14, (byte*)&__pf14, sizeof(global::KindBench.V21), __tl->Binds, __def->FirstBind, __e); if (__second14 != null) __second14 = players.Params.Copy(__second14, (byte*)&__ps14, sizeof(global::KindBench.V21), __tl->Binds, __def->SecondBind, __e); }
Frame_14(__row14, __first14, __second14, __blend14, __tick, __len14, __within14, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir14, __kflags, out var __t14, out var __cc14, out var __f14);
__v = global::KindBench.C21.Evaluate(in __f14);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K21.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K21.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K21.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_16(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_16Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_16Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_16Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K22", sizeof(float), "KindBench.C22.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K22");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row15 = (byte*)__def->FrameRow;
byte* __first15 = __row15 + sizeof(global::KindBench.T22);
byte* __second15 = __def->FactorSpan == 0 ? null : __first15 + sizeof(global::KindBench.V22);
float __blend15 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len15 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within15 = (ushort)(__tick - __def->WindowStart);
sbyte __dir15 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_15(__row15, __first15, __second15, __blend15, __tick, __len15, __within15, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir15, __kflags, out var __t15, out var __cc15, out var __f15);
__v = global::KindBench.C22.Evaluate(in __f15);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K22.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K22.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K22.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_16_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_16_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_16_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_16_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K22", sizeof(float), "KindBench.C22.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K22");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row15 = (byte*)__def->FrameRow;
byte* __first15 = __row15 + sizeof(global::KindBench.T22);
byte* __second15 = __def->FactorSpan == 0 ? null : __first15 + sizeof(global::KindBench.V22);
float __blend15 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len15 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within15 = (ushort)(__tick - __def->WindowStart);
sbyte __dir15 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V22 __pf15, __ps15;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first15 = players.Params.Copy(__first15, (byte*)&__pf15, sizeof(global::KindBench.V22), __tl->Binds, __def->FirstBind, __e); if (__second15 != null) __second15 = players.Params.Copy(__second15, (byte*)&__ps15, sizeof(global::KindBench.V22), __tl->Binds, __def->SecondBind, __e); }
Frame_15(__row15, __first15, __second15, __blend15, __tick, __len15, __within15, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir15, __kflags, out var __t15, out var __cc15, out var __f15);
__v = global::KindBench.C22.Evaluate(in __f15);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K22.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K22.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K22.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_17(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_17Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_17Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_17Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K23", sizeof(float), "KindBench.C23.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K23");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row16 = (byte*)__def->FrameRow;
byte* __first16 = __row16 + sizeof(global::KindBench.T23);
byte* __second16 = __def->FactorSpan == 0 ? null : __first16 + sizeof(global::KindBench.V23);
float __blend16 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len16 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within16 = (ushort)(__tick - __def->WindowStart);
sbyte __dir16 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_16(__row16, __first16, __second16, __blend16, __tick, __len16, __within16, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir16, __kflags, out var __t16, out var __cc16, out var __f16);
__v = global::KindBench.C23.Evaluate(in __f16);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K23.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K23.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K23.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_17_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_17_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_17_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_17_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K23", sizeof(float), "KindBench.C23.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K23");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row16 = (byte*)__def->FrameRow;
byte* __first16 = __row16 + sizeof(global::KindBench.T23);
byte* __second16 = __def->FactorSpan == 0 ? null : __first16 + sizeof(global::KindBench.V23);
float __blend16 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len16 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within16 = (ushort)(__tick - __def->WindowStart);
sbyte __dir16 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V23 __pf16, __ps16;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first16 = players.Params.Copy(__first16, (byte*)&__pf16, sizeof(global::KindBench.V23), __tl->Binds, __def->FirstBind, __e); if (__second16 != null) __second16 = players.Params.Copy(__second16, (byte*)&__ps16, sizeof(global::KindBench.V23), __tl->Binds, __def->SecondBind, __e); }
Frame_16(__row16, __first16, __second16, __blend16, __tick, __len16, __within16, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir16, __kflags, out var __t16, out var __cc16, out var __f16);
__v = global::KindBench.C23.Evaluate(in __f16);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K23.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K23.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K23.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_18(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_18Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_18Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_18Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K24", sizeof(float), "KindBench.C24.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K24");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row17 = (byte*)__def->FrameRow;
byte* __first17 = __row17 + sizeof(global::KindBench.T24);
byte* __second17 = __def->FactorSpan == 0 ? null : __first17 + sizeof(global::KindBench.V24);
float __blend17 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len17 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within17 = (ushort)(__tick - __def->WindowStart);
sbyte __dir17 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_17(__row17, __first17, __second17, __blend17, __tick, __len17, __within17, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir17, __kflags, out var __t17, out var __cc17, out var __f17);
__v = global::KindBench.C24.Evaluate(in __f17);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K24.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K24.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K24.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_18_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_18_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_18_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_18_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K24", sizeof(float), "KindBench.C24.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K24");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row17 = (byte*)__def->FrameRow;
byte* __first17 = __row17 + sizeof(global::KindBench.T24);
byte* __second17 = __def->FactorSpan == 0 ? null : __first17 + sizeof(global::KindBench.V24);
float __blend17 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len17 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within17 = (ushort)(__tick - __def->WindowStart);
sbyte __dir17 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V24 __pf17, __ps17;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first17 = players.Params.Copy(__first17, (byte*)&__pf17, sizeof(global::KindBench.V24), __tl->Binds, __def->FirstBind, __e); if (__second17 != null) __second17 = players.Params.Copy(__second17, (byte*)&__ps17, sizeof(global::KindBench.V24), __tl->Binds, __def->SecondBind, __e); }
Frame_17(__row17, __first17, __second17, __blend17, __tick, __len17, __within17, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir17, __kflags, out var __t17, out var __cc17, out var __f17);
__v = global::KindBench.C24.Evaluate(in __f17);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K24.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K24.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K24.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_19(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_19Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_19Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_19Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K25", sizeof(float), "KindBench.C25.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K25");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row18 = (byte*)__def->FrameRow;
byte* __first18 = __row18 + sizeof(global::KindBench.T25);
byte* __second18 = __def->FactorSpan == 0 ? null : __first18 + sizeof(global::KindBench.V25);
float __blend18 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len18 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within18 = (ushort)(__tick - __def->WindowStart);
sbyte __dir18 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_18(__row18, __first18, __second18, __blend18, __tick, __len18, __within18, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir18, __kflags, out var __t18, out var __cc18, out var __f18);
__v = global::KindBench.C25.Evaluate(in __f18);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K25.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K25.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K25.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_19_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_19_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_19_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_19_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K25", sizeof(float), "KindBench.C25.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K25");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row18 = (byte*)__def->FrameRow;
byte* __first18 = __row18 + sizeof(global::KindBench.T25);
byte* __second18 = __def->FactorSpan == 0 ? null : __first18 + sizeof(global::KindBench.V25);
float __blend18 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len18 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within18 = (ushort)(__tick - __def->WindowStart);
sbyte __dir18 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V25 __pf18, __ps18;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first18 = players.Params.Copy(__first18, (byte*)&__pf18, sizeof(global::KindBench.V25), __tl->Binds, __def->FirstBind, __e); if (__second18 != null) __second18 = players.Params.Copy(__second18, (byte*)&__ps18, sizeof(global::KindBench.V25), __tl->Binds, __def->SecondBind, __e); }
Frame_18(__row18, __first18, __second18, __blend18, __tick, __len18, __within18, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir18, __kflags, out var __t18, out var __cc18, out var __f18);
__v = global::KindBench.C25.Evaluate(in __f18);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K25.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K25.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K25.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_20(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_20Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_20Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_20Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K26", sizeof(float), "KindBench.C26.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K26");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row19 = (byte*)__def->FrameRow;
byte* __first19 = __row19 + sizeof(global::KindBench.T26);
byte* __second19 = __def->FactorSpan == 0 ? null : __first19 + sizeof(global::KindBench.V26);
float __blend19 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len19 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within19 = (ushort)(__tick - __def->WindowStart);
sbyte __dir19 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_19(__row19, __first19, __second19, __blend19, __tick, __len19, __within19, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir19, __kflags, out var __t19, out var __cc19, out var __f19);
__v = global::KindBench.C26.Evaluate(in __f19);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K26.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K26.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K26.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_20_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_20_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_20_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_20_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K26", sizeof(float), "KindBench.C26.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K26");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row19 = (byte*)__def->FrameRow;
byte* __first19 = __row19 + sizeof(global::KindBench.T26);
byte* __second19 = __def->FactorSpan == 0 ? null : __first19 + sizeof(global::KindBench.V26);
float __blend19 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len19 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within19 = (ushort)(__tick - __def->WindowStart);
sbyte __dir19 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V26 __pf19, __ps19;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first19 = players.Params.Copy(__first19, (byte*)&__pf19, sizeof(global::KindBench.V26), __tl->Binds, __def->FirstBind, __e); if (__second19 != null) __second19 = players.Params.Copy(__second19, (byte*)&__ps19, sizeof(global::KindBench.V26), __tl->Binds, __def->SecondBind, __e); }
Frame_19(__row19, __first19, __second19, __blend19, __tick, __len19, __within19, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir19, __kflags, out var __t19, out var __cc19, out var __f19);
__v = global::KindBench.C26.Evaluate(in __f19);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K26.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K26.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K26.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_21(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_21Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_21Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_21Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K27", sizeof(float), "KindBench.C27.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K27");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row20 = (byte*)__def->FrameRow;
byte* __first20 = __row20 + sizeof(global::KindBench.T27);
byte* __second20 = __def->FactorSpan == 0 ? null : __first20 + sizeof(global::KindBench.V27);
float __blend20 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len20 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within20 = (ushort)(__tick - __def->WindowStart);
sbyte __dir20 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_20(__row20, __first20, __second20, __blend20, __tick, __len20, __within20, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir20, __kflags, out var __t20, out var __cc20, out var __f20);
__v = global::KindBench.C27.Evaluate(in __f20);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K27.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K27.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K27.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_21_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_21_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_21_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_21_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K27", sizeof(float), "KindBench.C27.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K27");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row20 = (byte*)__def->FrameRow;
byte* __first20 = __row20 + sizeof(global::KindBench.T27);
byte* __second20 = __def->FactorSpan == 0 ? null : __first20 + sizeof(global::KindBench.V27);
float __blend20 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len20 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within20 = (ushort)(__tick - __def->WindowStart);
sbyte __dir20 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V27 __pf20, __ps20;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first20 = players.Params.Copy(__first20, (byte*)&__pf20, sizeof(global::KindBench.V27), __tl->Binds, __def->FirstBind, __e); if (__second20 != null) __second20 = players.Params.Copy(__second20, (byte*)&__ps20, sizeof(global::KindBench.V27), __tl->Binds, __def->SecondBind, __e); }
Frame_20(__row20, __first20, __second20, __blend20, __tick, __len20, __within20, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir20, __kflags, out var __t20, out var __cc20, out var __f20);
__v = global::KindBench.C27.Evaluate(in __f20);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K27.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K27.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K27.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_22(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_22Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_22Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_22Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K28", sizeof(float), "KindBench.C28.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K28");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row21 = (byte*)__def->FrameRow;
byte* __first21 = __row21 + sizeof(global::KindBench.T28);
byte* __second21 = __def->FactorSpan == 0 ? null : __first21 + sizeof(global::KindBench.V28);
float __blend21 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len21 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within21 = (ushort)(__tick - __def->WindowStart);
sbyte __dir21 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_21(__row21, __first21, __second21, __blend21, __tick, __len21, __within21, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir21, __kflags, out var __t21, out var __cc21, out var __f21);
__v = global::KindBench.C28.Evaluate(in __f21);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K28.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K28.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K28.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_22_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_22_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_22_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_22_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K28", sizeof(float), "KindBench.C28.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K28");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row21 = (byte*)__def->FrameRow;
byte* __first21 = __row21 + sizeof(global::KindBench.T28);
byte* __second21 = __def->FactorSpan == 0 ? null : __first21 + sizeof(global::KindBench.V28);
float __blend21 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len21 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within21 = (ushort)(__tick - __def->WindowStart);
sbyte __dir21 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V28 __pf21, __ps21;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first21 = players.Params.Copy(__first21, (byte*)&__pf21, sizeof(global::KindBench.V28), __tl->Binds, __def->FirstBind, __e); if (__second21 != null) __second21 = players.Params.Copy(__second21, (byte*)&__ps21, sizeof(global::KindBench.V28), __tl->Binds, __def->SecondBind, __e); }
Frame_21(__row21, __first21, __second21, __blend21, __tick, __len21, __within21, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir21, __kflags, out var __t21, out var __cc21, out var __f21);
__v = global::KindBench.C28.Evaluate(in __f21);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K28.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K28.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K28.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_23(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_23Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_23Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_23Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K29", sizeof(float), "KindBench.C29.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K29");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row22 = (byte*)__def->FrameRow;
byte* __first22 = __row22 + sizeof(global::KindBench.T29);
byte* __second22 = __def->FactorSpan == 0 ? null : __first22 + sizeof(global::KindBench.V29);
float __blend22 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len22 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within22 = (ushort)(__tick - __def->WindowStart);
sbyte __dir22 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_22(__row22, __first22, __second22, __blend22, __tick, __len22, __within22, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir22, __kflags, out var __t22, out var __cc22, out var __f22);
__v = global::KindBench.C29.Evaluate(in __f22);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K29.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K29.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K29.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_23_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_23_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_23_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_23_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K29", sizeof(float), "KindBench.C29.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K29");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row22 = (byte*)__def->FrameRow;
byte* __first22 = __row22 + sizeof(global::KindBench.T29);
byte* __second22 = __def->FactorSpan == 0 ? null : __first22 + sizeof(global::KindBench.V29);
float __blend22 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len22 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within22 = (ushort)(__tick - __def->WindowStart);
sbyte __dir22 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V29 __pf22, __ps22;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first22 = players.Params.Copy(__first22, (byte*)&__pf22, sizeof(global::KindBench.V29), __tl->Binds, __def->FirstBind, __e); if (__second22 != null) __second22 = players.Params.Copy(__second22, (byte*)&__ps22, sizeof(global::KindBench.V29), __tl->Binds, __def->SecondBind, __e); }
Frame_22(__row22, __first22, __second22, __blend22, __tick, __len22, __within22, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir22, __kflags, out var __t22, out var __cc22, out var __f22);
__v = global::KindBench.C29.Evaluate(in __f22);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K29.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K29.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K29.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_24(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_24Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_24Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_24Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K3", sizeof(float), "KindBench.C3.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K3");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row23 = (byte*)__def->FrameRow;
byte* __first23 = __row23 + sizeof(global::KindBench.T3);
byte* __second23 = __def->FactorSpan == 0 ? null : __first23 + sizeof(global::KindBench.V3);
float __blend23 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len23 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within23 = (ushort)(__tick - __def->WindowStart);
sbyte __dir23 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_23(__row23, __first23, __second23, __blend23, __tick, __len23, __within23, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir23, __kflags, out var __t23, out var __cc23, out var __f23);
__v = global::KindBench.C3.Evaluate(in __f23);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K3.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K3.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K3.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_24_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_24_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_24_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_24_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K3", sizeof(float), "KindBench.C3.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K3");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row23 = (byte*)__def->FrameRow;
byte* __first23 = __row23 + sizeof(global::KindBench.T3);
byte* __second23 = __def->FactorSpan == 0 ? null : __first23 + sizeof(global::KindBench.V3);
float __blend23 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len23 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within23 = (ushort)(__tick - __def->WindowStart);
sbyte __dir23 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V3 __pf23, __ps23;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first23 = players.Params.Copy(__first23, (byte*)&__pf23, sizeof(global::KindBench.V3), __tl->Binds, __def->FirstBind, __e); if (__second23 != null) __second23 = players.Params.Copy(__second23, (byte*)&__ps23, sizeof(global::KindBench.V3), __tl->Binds, __def->SecondBind, __e); }
Frame_23(__row23, __first23, __second23, __blend23, __tick, __len23, __within23, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir23, __kflags, out var __t23, out var __cc23, out var __f23);
__v = global::KindBench.C3.Evaluate(in __f23);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K3.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K3.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K3.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_25(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_25Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_25Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_25Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K30", sizeof(float), "KindBench.C30.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K30");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row24 = (byte*)__def->FrameRow;
byte* __first24 = __row24 + sizeof(global::KindBench.T30);
byte* __second24 = __def->FactorSpan == 0 ? null : __first24 + sizeof(global::KindBench.V30);
float __blend24 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len24 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within24 = (ushort)(__tick - __def->WindowStart);
sbyte __dir24 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_24(__row24, __first24, __second24, __blend24, __tick, __len24, __within24, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir24, __kflags, out var __t24, out var __cc24, out var __f24);
__v = global::KindBench.C30.Evaluate(in __f24);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K30.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K30.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K30.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_25_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_25_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_25_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_25_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K30", sizeof(float), "KindBench.C30.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K30");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row24 = (byte*)__def->FrameRow;
byte* __first24 = __row24 + sizeof(global::KindBench.T30);
byte* __second24 = __def->FactorSpan == 0 ? null : __first24 + sizeof(global::KindBench.V30);
float __blend24 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len24 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within24 = (ushort)(__tick - __def->WindowStart);
sbyte __dir24 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V30 __pf24, __ps24;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first24 = players.Params.Copy(__first24, (byte*)&__pf24, sizeof(global::KindBench.V30), __tl->Binds, __def->FirstBind, __e); if (__second24 != null) __second24 = players.Params.Copy(__second24, (byte*)&__ps24, sizeof(global::KindBench.V30), __tl->Binds, __def->SecondBind, __e); }
Frame_24(__row24, __first24, __second24, __blend24, __tick, __len24, __within24, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir24, __kflags, out var __t24, out var __cc24, out var __f24);
__v = global::KindBench.C30.Evaluate(in __f24);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K30.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K30.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K30.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_26(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_26Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_26Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_26Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K31", sizeof(float), "KindBench.C31.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K31");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row25 = (byte*)__def->FrameRow;
byte* __first25 = __row25 + sizeof(global::KindBench.T31);
byte* __second25 = __def->FactorSpan == 0 ? null : __first25 + sizeof(global::KindBench.V31);
float __blend25 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len25 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within25 = (ushort)(__tick - __def->WindowStart);
sbyte __dir25 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_25(__row25, __first25, __second25, __blend25, __tick, __len25, __within25, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir25, __kflags, out var __t25, out var __cc25, out var __f25);
__v = global::KindBench.C31.Evaluate(in __f25);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K31.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K31.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K31.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_26_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_26_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_26_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_26_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K31", sizeof(float), "KindBench.C31.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K31");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row25 = (byte*)__def->FrameRow;
byte* __first25 = __row25 + sizeof(global::KindBench.T31);
byte* __second25 = __def->FactorSpan == 0 ? null : __first25 + sizeof(global::KindBench.V31);
float __blend25 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len25 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within25 = (ushort)(__tick - __def->WindowStart);
sbyte __dir25 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V31 __pf25, __ps25;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first25 = players.Params.Copy(__first25, (byte*)&__pf25, sizeof(global::KindBench.V31), __tl->Binds, __def->FirstBind, __e); if (__second25 != null) __second25 = players.Params.Copy(__second25, (byte*)&__ps25, sizeof(global::KindBench.V31), __tl->Binds, __def->SecondBind, __e); }
Frame_25(__row25, __first25, __second25, __blend25, __tick, __len25, __within25, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir25, __kflags, out var __t25, out var __cc25, out var __f25);
__v = global::KindBench.C31.Evaluate(in __f25);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K31.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K31.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K31.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_27(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_27Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_27Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_27Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K32", sizeof(float), "KindBench.C32.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K32");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row26 = (byte*)__def->FrameRow;
byte* __first26 = __row26 + sizeof(global::KindBench.T32);
byte* __second26 = __def->FactorSpan == 0 ? null : __first26 + sizeof(global::KindBench.V32);
float __blend26 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len26 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within26 = (ushort)(__tick - __def->WindowStart);
sbyte __dir26 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_26(__row26, __first26, __second26, __blend26, __tick, __len26, __within26, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir26, __kflags, out var __t26, out var __cc26, out var __f26);
__v = global::KindBench.C32.Evaluate(in __f26);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K32.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K32.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K32.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_27_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_27_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_27_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_27_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K32", sizeof(float), "KindBench.C32.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K32");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row26 = (byte*)__def->FrameRow;
byte* __first26 = __row26 + sizeof(global::KindBench.T32);
byte* __second26 = __def->FactorSpan == 0 ? null : __first26 + sizeof(global::KindBench.V32);
float __blend26 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len26 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within26 = (ushort)(__tick - __def->WindowStart);
sbyte __dir26 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V32 __pf26, __ps26;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first26 = players.Params.Copy(__first26, (byte*)&__pf26, sizeof(global::KindBench.V32), __tl->Binds, __def->FirstBind, __e); if (__second26 != null) __second26 = players.Params.Copy(__second26, (byte*)&__ps26, sizeof(global::KindBench.V32), __tl->Binds, __def->SecondBind, __e); }
Frame_26(__row26, __first26, __second26, __blend26, __tick, __len26, __within26, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir26, __kflags, out var __t26, out var __cc26, out var __f26);
__v = global::KindBench.C32.Evaluate(in __f26);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K32.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K32.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K32.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_28(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_28Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_28Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_28Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K33", sizeof(float), "KindBench.C33.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K33");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row27 = (byte*)__def->FrameRow;
byte* __first27 = __row27 + sizeof(global::KindBench.T33);
byte* __second27 = __def->FactorSpan == 0 ? null : __first27 + sizeof(global::KindBench.V33);
float __blend27 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len27 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within27 = (ushort)(__tick - __def->WindowStart);
sbyte __dir27 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_27(__row27, __first27, __second27, __blend27, __tick, __len27, __within27, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir27, __kflags, out var __t27, out var __cc27, out var __f27);
__v = global::KindBench.C33.Evaluate(in __f27);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K33.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K33.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K33.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_28_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_28_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_28_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_28_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K33", sizeof(float), "KindBench.C33.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K33");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row27 = (byte*)__def->FrameRow;
byte* __first27 = __row27 + sizeof(global::KindBench.T33);
byte* __second27 = __def->FactorSpan == 0 ? null : __first27 + sizeof(global::KindBench.V33);
float __blend27 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len27 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within27 = (ushort)(__tick - __def->WindowStart);
sbyte __dir27 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V33 __pf27, __ps27;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first27 = players.Params.Copy(__first27, (byte*)&__pf27, sizeof(global::KindBench.V33), __tl->Binds, __def->FirstBind, __e); if (__second27 != null) __second27 = players.Params.Copy(__second27, (byte*)&__ps27, sizeof(global::KindBench.V33), __tl->Binds, __def->SecondBind, __e); }
Frame_27(__row27, __first27, __second27, __blend27, __tick, __len27, __within27, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir27, __kflags, out var __t27, out var __cc27, out var __f27);
__v = global::KindBench.C33.Evaluate(in __f27);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K33.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K33.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K33.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_29(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_29Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_29Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_29Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K34", sizeof(float), "KindBench.C34.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K34");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row28 = (byte*)__def->FrameRow;
byte* __first28 = __row28 + sizeof(global::KindBench.T34);
byte* __second28 = __def->FactorSpan == 0 ? null : __first28 + sizeof(global::KindBench.V34);
float __blend28 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len28 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within28 = (ushort)(__tick - __def->WindowStart);
sbyte __dir28 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_28(__row28, __first28, __second28, __blend28, __tick, __len28, __within28, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir28, __kflags, out var __t28, out var __cc28, out var __f28);
__v = global::KindBench.C34.Evaluate(in __f28);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K34.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K34.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K34.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_29_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_29_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_29_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_29_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K34", sizeof(float), "KindBench.C34.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K34");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row28 = (byte*)__def->FrameRow;
byte* __first28 = __row28 + sizeof(global::KindBench.T34);
byte* __second28 = __def->FactorSpan == 0 ? null : __first28 + sizeof(global::KindBench.V34);
float __blend28 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len28 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within28 = (ushort)(__tick - __def->WindowStart);
sbyte __dir28 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V34 __pf28, __ps28;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first28 = players.Params.Copy(__first28, (byte*)&__pf28, sizeof(global::KindBench.V34), __tl->Binds, __def->FirstBind, __e); if (__second28 != null) __second28 = players.Params.Copy(__second28, (byte*)&__ps28, sizeof(global::KindBench.V34), __tl->Binds, __def->SecondBind, __e); }
Frame_28(__row28, __first28, __second28, __blend28, __tick, __len28, __within28, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir28, __kflags, out var __t28, out var __cc28, out var __f28);
__v = global::KindBench.C34.Evaluate(in __f28);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K34.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K34.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K34.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_30(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_30Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_30Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_30Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K35", sizeof(float), "KindBench.C35.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K35");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row29 = (byte*)__def->FrameRow;
byte* __first29 = __row29 + sizeof(global::KindBench.T35);
byte* __second29 = __def->FactorSpan == 0 ? null : __first29 + sizeof(global::KindBench.V35);
float __blend29 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len29 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within29 = (ushort)(__tick - __def->WindowStart);
sbyte __dir29 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_29(__row29, __first29, __second29, __blend29, __tick, __len29, __within29, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir29, __kflags, out var __t29, out var __cc29, out var __f29);
__v = global::KindBench.C35.Evaluate(in __f29);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K35.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K35.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K35.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_30_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_30_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_30_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_30_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K35", sizeof(float), "KindBench.C35.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K35");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row29 = (byte*)__def->FrameRow;
byte* __first29 = __row29 + sizeof(global::KindBench.T35);
byte* __second29 = __def->FactorSpan == 0 ? null : __first29 + sizeof(global::KindBench.V35);
float __blend29 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len29 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within29 = (ushort)(__tick - __def->WindowStart);
sbyte __dir29 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V35 __pf29, __ps29;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first29 = players.Params.Copy(__first29, (byte*)&__pf29, sizeof(global::KindBench.V35), __tl->Binds, __def->FirstBind, __e); if (__second29 != null) __second29 = players.Params.Copy(__second29, (byte*)&__ps29, sizeof(global::KindBench.V35), __tl->Binds, __def->SecondBind, __e); }
Frame_29(__row29, __first29, __second29, __blend29, __tick, __len29, __within29, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir29, __kflags, out var __t29, out var __cc29, out var __f29);
__v = global::KindBench.C35.Evaluate(in __f29);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K35.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K35.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K35.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_31(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_31Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_31Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_31Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K36", sizeof(float), "KindBench.C36.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K36");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row30 = (byte*)__def->FrameRow;
byte* __first30 = __row30 + sizeof(global::KindBench.T36);
byte* __second30 = __def->FactorSpan == 0 ? null : __first30 + sizeof(global::KindBench.V36);
float __blend30 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len30 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within30 = (ushort)(__tick - __def->WindowStart);
sbyte __dir30 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_30(__row30, __first30, __second30, __blend30, __tick, __len30, __within30, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir30, __kflags, out var __t30, out var __cc30, out var __f30);
__v = global::KindBench.C36.Evaluate(in __f30);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K36.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K36.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K36.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_31_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_31_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_31_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_31_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K36", sizeof(float), "KindBench.C36.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K36");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row30 = (byte*)__def->FrameRow;
byte* __first30 = __row30 + sizeof(global::KindBench.T36);
byte* __second30 = __def->FactorSpan == 0 ? null : __first30 + sizeof(global::KindBench.V36);
float __blend30 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len30 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within30 = (ushort)(__tick - __def->WindowStart);
sbyte __dir30 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V36 __pf30, __ps30;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first30 = players.Params.Copy(__first30, (byte*)&__pf30, sizeof(global::KindBench.V36), __tl->Binds, __def->FirstBind, __e); if (__second30 != null) __second30 = players.Params.Copy(__second30, (byte*)&__ps30, sizeof(global::KindBench.V36), __tl->Binds, __def->SecondBind, __e); }
Frame_30(__row30, __first30, __second30, __blend30, __tick, __len30, __within30, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir30, __kflags, out var __t30, out var __cc30, out var __f30);
__v = global::KindBench.C36.Evaluate(in __f30);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K36.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K36.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K36.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_32(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_32Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_32Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_32Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K37", sizeof(float), "KindBench.C37.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K37");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row31 = (byte*)__def->FrameRow;
byte* __first31 = __row31 + sizeof(global::KindBench.T37);
byte* __second31 = __def->FactorSpan == 0 ? null : __first31 + sizeof(global::KindBench.V37);
float __blend31 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len31 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within31 = (ushort)(__tick - __def->WindowStart);
sbyte __dir31 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_31(__row31, __first31, __second31, __blend31, __tick, __len31, __within31, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir31, __kflags, out var __t31, out var __cc31, out var __f31);
__v = global::KindBench.C37.Evaluate(in __f31);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K37.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K37.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K37.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_32_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_32_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_32_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_32_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K37", sizeof(float), "KindBench.C37.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K37");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row31 = (byte*)__def->FrameRow;
byte* __first31 = __row31 + sizeof(global::KindBench.T37);
byte* __second31 = __def->FactorSpan == 0 ? null : __first31 + sizeof(global::KindBench.V37);
float __blend31 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len31 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within31 = (ushort)(__tick - __def->WindowStart);
sbyte __dir31 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V37 __pf31, __ps31;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first31 = players.Params.Copy(__first31, (byte*)&__pf31, sizeof(global::KindBench.V37), __tl->Binds, __def->FirstBind, __e); if (__second31 != null) __second31 = players.Params.Copy(__second31, (byte*)&__ps31, sizeof(global::KindBench.V37), __tl->Binds, __def->SecondBind, __e); }
Frame_31(__row31, __first31, __second31, __blend31, __tick, __len31, __within31, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir31, __kflags, out var __t31, out var __cc31, out var __f31);
__v = global::KindBench.C37.Evaluate(in __f31);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K37.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K37.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K37.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_33(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_33Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_33Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_33Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K38", sizeof(float), "KindBench.C38.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K38");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row32 = (byte*)__def->FrameRow;
byte* __first32 = __row32 + sizeof(global::KindBench.T38);
byte* __second32 = __def->FactorSpan == 0 ? null : __first32 + sizeof(global::KindBench.V38);
float __blend32 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len32 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within32 = (ushort)(__tick - __def->WindowStart);
sbyte __dir32 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_32(__row32, __first32, __second32, __blend32, __tick, __len32, __within32, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir32, __kflags, out var __t32, out var __cc32, out var __f32);
__v = global::KindBench.C38.Evaluate(in __f32);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K38.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K38.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K38.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_33_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_33_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_33_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_33_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K38", sizeof(float), "KindBench.C38.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K38");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row32 = (byte*)__def->FrameRow;
byte* __first32 = __row32 + sizeof(global::KindBench.T38);
byte* __second32 = __def->FactorSpan == 0 ? null : __first32 + sizeof(global::KindBench.V38);
float __blend32 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len32 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within32 = (ushort)(__tick - __def->WindowStart);
sbyte __dir32 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V38 __pf32, __ps32;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first32 = players.Params.Copy(__first32, (byte*)&__pf32, sizeof(global::KindBench.V38), __tl->Binds, __def->FirstBind, __e); if (__second32 != null) __second32 = players.Params.Copy(__second32, (byte*)&__ps32, sizeof(global::KindBench.V38), __tl->Binds, __def->SecondBind, __e); }
Frame_32(__row32, __first32, __second32, __blend32, __tick, __len32, __within32, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir32, __kflags, out var __t32, out var __cc32, out var __f32);
__v = global::KindBench.C38.Evaluate(in __f32);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K38.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K38.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K38.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_34(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_34Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_34Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_34Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K39", sizeof(float), "KindBench.C39.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K39");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row33 = (byte*)__def->FrameRow;
byte* __first33 = __row33 + sizeof(global::KindBench.T39);
byte* __second33 = __def->FactorSpan == 0 ? null : __first33 + sizeof(global::KindBench.V39);
float __blend33 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len33 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within33 = (ushort)(__tick - __def->WindowStart);
sbyte __dir33 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_33(__row33, __first33, __second33, __blend33, __tick, __len33, __within33, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir33, __kflags, out var __t33, out var __cc33, out var __f33);
__v = global::KindBench.C39.Evaluate(in __f33);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K39.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K39.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K39.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_34_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_34_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_34_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_34_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K39", sizeof(float), "KindBench.C39.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K39");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row33 = (byte*)__def->FrameRow;
byte* __first33 = __row33 + sizeof(global::KindBench.T39);
byte* __second33 = __def->FactorSpan == 0 ? null : __first33 + sizeof(global::KindBench.V39);
float __blend33 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len33 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within33 = (ushort)(__tick - __def->WindowStart);
sbyte __dir33 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V39 __pf33, __ps33;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first33 = players.Params.Copy(__first33, (byte*)&__pf33, sizeof(global::KindBench.V39), __tl->Binds, __def->FirstBind, __e); if (__second33 != null) __second33 = players.Params.Copy(__second33, (byte*)&__ps33, sizeof(global::KindBench.V39), __tl->Binds, __def->SecondBind, __e); }
Frame_33(__row33, __first33, __second33, __blend33, __tick, __len33, __within33, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir33, __kflags, out var __t33, out var __cc33, out var __f33);
__v = global::KindBench.C39.Evaluate(in __f33);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K39.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K39.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K39.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_35(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_35Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_35Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_35Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K4", sizeof(float), "KindBench.C4.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K4");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row34 = (byte*)__def->FrameRow;
byte* __first34 = __row34 + sizeof(global::KindBench.T4);
byte* __second34 = __def->FactorSpan == 0 ? null : __first34 + sizeof(global::KindBench.V4);
float __blend34 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len34 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within34 = (ushort)(__tick - __def->WindowStart);
sbyte __dir34 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_34(__row34, __first34, __second34, __blend34, __tick, __len34, __within34, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir34, __kflags, out var __t34, out var __cc34, out var __f34);
__v = global::KindBench.C4.Evaluate(in __f34);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K4.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K4.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K4.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_35_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_35_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_35_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_35_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K4", sizeof(float), "KindBench.C4.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K4");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row34 = (byte*)__def->FrameRow;
byte* __first34 = __row34 + sizeof(global::KindBench.T4);
byte* __second34 = __def->FactorSpan == 0 ? null : __first34 + sizeof(global::KindBench.V4);
float __blend34 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len34 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within34 = (ushort)(__tick - __def->WindowStart);
sbyte __dir34 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V4 __pf34, __ps34;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first34 = players.Params.Copy(__first34, (byte*)&__pf34, sizeof(global::KindBench.V4), __tl->Binds, __def->FirstBind, __e); if (__second34 != null) __second34 = players.Params.Copy(__second34, (byte*)&__ps34, sizeof(global::KindBench.V4), __tl->Binds, __def->SecondBind, __e); }
Frame_34(__row34, __first34, __second34, __blend34, __tick, __len34, __within34, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir34, __kflags, out var __t34, out var __cc34, out var __f34);
__v = global::KindBench.C4.Evaluate(in __f34);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K4.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K4.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K4.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_36(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_36Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_36Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_36Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K40", sizeof(float), "KindBench.C40.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K40");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row35 = (byte*)__def->FrameRow;
byte* __first35 = __row35 + sizeof(global::KindBench.T40);
byte* __second35 = __def->FactorSpan == 0 ? null : __first35 + sizeof(global::KindBench.V40);
float __blend35 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len35 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within35 = (ushort)(__tick - __def->WindowStart);
sbyte __dir35 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_35(__row35, __first35, __second35, __blend35, __tick, __len35, __within35, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir35, __kflags, out var __t35, out var __cc35, out var __f35);
__v = global::KindBench.C40.Evaluate(in __f35);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K40.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K40.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K40.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_36_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_36_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_36_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_36_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K40", sizeof(float), "KindBench.C40.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K40");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row35 = (byte*)__def->FrameRow;
byte* __first35 = __row35 + sizeof(global::KindBench.T40);
byte* __second35 = __def->FactorSpan == 0 ? null : __first35 + sizeof(global::KindBench.V40);
float __blend35 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len35 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within35 = (ushort)(__tick - __def->WindowStart);
sbyte __dir35 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V40 __pf35, __ps35;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first35 = players.Params.Copy(__first35, (byte*)&__pf35, sizeof(global::KindBench.V40), __tl->Binds, __def->FirstBind, __e); if (__second35 != null) __second35 = players.Params.Copy(__second35, (byte*)&__ps35, sizeof(global::KindBench.V40), __tl->Binds, __def->SecondBind, __e); }
Frame_35(__row35, __first35, __second35, __blend35, __tick, __len35, __within35, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir35, __kflags, out var __t35, out var __cc35, out var __f35);
__v = global::KindBench.C40.Evaluate(in __f35);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K40.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K40.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K40.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_37(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_37Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_37Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_37Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K41", sizeof(float), "KindBench.C41.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K41");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row36 = (byte*)__def->FrameRow;
byte* __first36 = __row36 + sizeof(global::KindBench.T41);
byte* __second36 = __def->FactorSpan == 0 ? null : __first36 + sizeof(global::KindBench.V41);
float __blend36 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len36 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within36 = (ushort)(__tick - __def->WindowStart);
sbyte __dir36 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_36(__row36, __first36, __second36, __blend36, __tick, __len36, __within36, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir36, __kflags, out var __t36, out var __cc36, out var __f36);
__v = global::KindBench.C41.Evaluate(in __f36);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K41.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K41.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K41.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_37_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_37_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_37_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_37_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K41", sizeof(float), "KindBench.C41.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K41");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row36 = (byte*)__def->FrameRow;
byte* __first36 = __row36 + sizeof(global::KindBench.T41);
byte* __second36 = __def->FactorSpan == 0 ? null : __first36 + sizeof(global::KindBench.V41);
float __blend36 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len36 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within36 = (ushort)(__tick - __def->WindowStart);
sbyte __dir36 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V41 __pf36, __ps36;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first36 = players.Params.Copy(__first36, (byte*)&__pf36, sizeof(global::KindBench.V41), __tl->Binds, __def->FirstBind, __e); if (__second36 != null) __second36 = players.Params.Copy(__second36, (byte*)&__ps36, sizeof(global::KindBench.V41), __tl->Binds, __def->SecondBind, __e); }
Frame_36(__row36, __first36, __second36, __blend36, __tick, __len36, __within36, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir36, __kflags, out var __t36, out var __cc36, out var __f36);
__v = global::KindBench.C41.Evaluate(in __f36);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K41.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K41.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K41.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_38(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_38Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_38Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_38Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K42", sizeof(float), "KindBench.C42.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K42");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row37 = (byte*)__def->FrameRow;
byte* __first37 = __row37 + sizeof(global::KindBench.T42);
byte* __second37 = __def->FactorSpan == 0 ? null : __first37 + sizeof(global::KindBench.V42);
float __blend37 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len37 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within37 = (ushort)(__tick - __def->WindowStart);
sbyte __dir37 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_37(__row37, __first37, __second37, __blend37, __tick, __len37, __within37, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir37, __kflags, out var __t37, out var __cc37, out var __f37);
__v = global::KindBench.C42.Evaluate(in __f37);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K42.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K42.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K42.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_38_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_38_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_38_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_38_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K42", sizeof(float), "KindBench.C42.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K42");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row37 = (byte*)__def->FrameRow;
byte* __first37 = __row37 + sizeof(global::KindBench.T42);
byte* __second37 = __def->FactorSpan == 0 ? null : __first37 + sizeof(global::KindBench.V42);
float __blend37 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len37 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within37 = (ushort)(__tick - __def->WindowStart);
sbyte __dir37 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V42 __pf37, __ps37;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first37 = players.Params.Copy(__first37, (byte*)&__pf37, sizeof(global::KindBench.V42), __tl->Binds, __def->FirstBind, __e); if (__second37 != null) __second37 = players.Params.Copy(__second37, (byte*)&__ps37, sizeof(global::KindBench.V42), __tl->Binds, __def->SecondBind, __e); }
Frame_37(__row37, __first37, __second37, __blend37, __tick, __len37, __within37, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir37, __kflags, out var __t37, out var __cc37, out var __f37);
__v = global::KindBench.C42.Evaluate(in __f37);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K42.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K42.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K42.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_39(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_39Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_39Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_39Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K43", sizeof(float), "KindBench.C43.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K43");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row38 = (byte*)__def->FrameRow;
byte* __first38 = __row38 + sizeof(global::KindBench.T43);
byte* __second38 = __def->FactorSpan == 0 ? null : __first38 + sizeof(global::KindBench.V43);
float __blend38 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len38 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within38 = (ushort)(__tick - __def->WindowStart);
sbyte __dir38 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_38(__row38, __first38, __second38, __blend38, __tick, __len38, __within38, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir38, __kflags, out var __t38, out var __cc38, out var __f38);
__v = global::KindBench.C43.Evaluate(in __f38);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K43.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K43.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K43.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_39_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_39_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_39_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_39_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K43", sizeof(float), "KindBench.C43.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K43");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row38 = (byte*)__def->FrameRow;
byte* __first38 = __row38 + sizeof(global::KindBench.T43);
byte* __second38 = __def->FactorSpan == 0 ? null : __first38 + sizeof(global::KindBench.V43);
float __blend38 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len38 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within38 = (ushort)(__tick - __def->WindowStart);
sbyte __dir38 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V43 __pf38, __ps38;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first38 = players.Params.Copy(__first38, (byte*)&__pf38, sizeof(global::KindBench.V43), __tl->Binds, __def->FirstBind, __e); if (__second38 != null) __second38 = players.Params.Copy(__second38, (byte*)&__ps38, sizeof(global::KindBench.V43), __tl->Binds, __def->SecondBind, __e); }
Frame_38(__row38, __first38, __second38, __blend38, __tick, __len38, __within38, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir38, __kflags, out var __t38, out var __cc38, out var __f38);
__v = global::KindBench.C43.Evaluate(in __f38);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K43.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K43.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K43.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_40(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_40Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_40Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_40Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K44", sizeof(float), "KindBench.C44.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K44");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row39 = (byte*)__def->FrameRow;
byte* __first39 = __row39 + sizeof(global::KindBench.T44);
byte* __second39 = __def->FactorSpan == 0 ? null : __first39 + sizeof(global::KindBench.V44);
float __blend39 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len39 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within39 = (ushort)(__tick - __def->WindowStart);
sbyte __dir39 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_39(__row39, __first39, __second39, __blend39, __tick, __len39, __within39, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir39, __kflags, out var __t39, out var __cc39, out var __f39);
__v = global::KindBench.C44.Evaluate(in __f39);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K44.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K44.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K44.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_40_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_40_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_40_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_40_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K44", sizeof(float), "KindBench.C44.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K44");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row39 = (byte*)__def->FrameRow;
byte* __first39 = __row39 + sizeof(global::KindBench.T44);
byte* __second39 = __def->FactorSpan == 0 ? null : __first39 + sizeof(global::KindBench.V44);
float __blend39 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len39 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within39 = (ushort)(__tick - __def->WindowStart);
sbyte __dir39 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V44 __pf39, __ps39;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first39 = players.Params.Copy(__first39, (byte*)&__pf39, sizeof(global::KindBench.V44), __tl->Binds, __def->FirstBind, __e); if (__second39 != null) __second39 = players.Params.Copy(__second39, (byte*)&__ps39, sizeof(global::KindBench.V44), __tl->Binds, __def->SecondBind, __e); }
Frame_39(__row39, __first39, __second39, __blend39, __tick, __len39, __within39, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir39, __kflags, out var __t39, out var __cc39, out var __f39);
__v = global::KindBench.C44.Evaluate(in __f39);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K44.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K44.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K44.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_41(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_41Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_41Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_41Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K45", sizeof(float), "KindBench.C45.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K45");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row40 = (byte*)__def->FrameRow;
byte* __first40 = __row40 + sizeof(global::KindBench.T45);
byte* __second40 = __def->FactorSpan == 0 ? null : __first40 + sizeof(global::KindBench.V45);
float __blend40 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len40 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within40 = (ushort)(__tick - __def->WindowStart);
sbyte __dir40 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_40(__row40, __first40, __second40, __blend40, __tick, __len40, __within40, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir40, __kflags, out var __t40, out var __cc40, out var __f40);
__v = global::KindBench.C45.Evaluate(in __f40);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K45.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K45.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K45.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_41_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_41_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_41_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_41_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K45", sizeof(float), "KindBench.C45.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K45");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row40 = (byte*)__def->FrameRow;
byte* __first40 = __row40 + sizeof(global::KindBench.T45);
byte* __second40 = __def->FactorSpan == 0 ? null : __first40 + sizeof(global::KindBench.V45);
float __blend40 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len40 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within40 = (ushort)(__tick - __def->WindowStart);
sbyte __dir40 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V45 __pf40, __ps40;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first40 = players.Params.Copy(__first40, (byte*)&__pf40, sizeof(global::KindBench.V45), __tl->Binds, __def->FirstBind, __e); if (__second40 != null) __second40 = players.Params.Copy(__second40, (byte*)&__ps40, sizeof(global::KindBench.V45), __tl->Binds, __def->SecondBind, __e); }
Frame_40(__row40, __first40, __second40, __blend40, __tick, __len40, __within40, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir40, __kflags, out var __t40, out var __cc40, out var __f40);
__v = global::KindBench.C45.Evaluate(in __f40);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K45.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K45.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K45.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_42(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_42Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_42Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_42Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K46", sizeof(float), "KindBench.C46.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K46");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row41 = (byte*)__def->FrameRow;
byte* __first41 = __row41 + sizeof(global::KindBench.T46);
byte* __second41 = __def->FactorSpan == 0 ? null : __first41 + sizeof(global::KindBench.V46);
float __blend41 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len41 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within41 = (ushort)(__tick - __def->WindowStart);
sbyte __dir41 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_41(__row41, __first41, __second41, __blend41, __tick, __len41, __within41, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir41, __kflags, out var __t41, out var __cc41, out var __f41);
__v = global::KindBench.C46.Evaluate(in __f41);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K46.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K46.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K46.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_42_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_42_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_42_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_42_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K46", sizeof(float), "KindBench.C46.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K46");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row41 = (byte*)__def->FrameRow;
byte* __first41 = __row41 + sizeof(global::KindBench.T46);
byte* __second41 = __def->FactorSpan == 0 ? null : __first41 + sizeof(global::KindBench.V46);
float __blend41 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len41 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within41 = (ushort)(__tick - __def->WindowStart);
sbyte __dir41 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V46 __pf41, __ps41;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first41 = players.Params.Copy(__first41, (byte*)&__pf41, sizeof(global::KindBench.V46), __tl->Binds, __def->FirstBind, __e); if (__second41 != null) __second41 = players.Params.Copy(__second41, (byte*)&__ps41, sizeof(global::KindBench.V46), __tl->Binds, __def->SecondBind, __e); }
Frame_41(__row41, __first41, __second41, __blend41, __tick, __len41, __within41, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir41, __kflags, out var __t41, out var __cc41, out var __f41);
__v = global::KindBench.C46.Evaluate(in __f41);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K46.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K46.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K46.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_43(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_43Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_43Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_43Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K47", sizeof(float), "KindBench.C47.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K47");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row42 = (byte*)__def->FrameRow;
byte* __first42 = __row42 + sizeof(global::KindBench.T47);
byte* __second42 = __def->FactorSpan == 0 ? null : __first42 + sizeof(global::KindBench.V47);
float __blend42 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len42 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within42 = (ushort)(__tick - __def->WindowStart);
sbyte __dir42 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_42(__row42, __first42, __second42, __blend42, __tick, __len42, __within42, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir42, __kflags, out var __t42, out var __cc42, out var __f42);
__v = global::KindBench.C47.Evaluate(in __f42);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K47.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K47.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K47.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_43_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_43_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_43_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_43_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K47", sizeof(float), "KindBench.C47.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K47");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row42 = (byte*)__def->FrameRow;
byte* __first42 = __row42 + sizeof(global::KindBench.T47);
byte* __second42 = __def->FactorSpan == 0 ? null : __first42 + sizeof(global::KindBench.V47);
float __blend42 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len42 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within42 = (ushort)(__tick - __def->WindowStart);
sbyte __dir42 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V47 __pf42, __ps42;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first42 = players.Params.Copy(__first42, (byte*)&__pf42, sizeof(global::KindBench.V47), __tl->Binds, __def->FirstBind, __e); if (__second42 != null) __second42 = players.Params.Copy(__second42, (byte*)&__ps42, sizeof(global::KindBench.V47), __tl->Binds, __def->SecondBind, __e); }
Frame_42(__row42, __first42, __second42, __blend42, __tick, __len42, __within42, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir42, __kflags, out var __t42, out var __cc42, out var __f42);
__v = global::KindBench.C47.Evaluate(in __f42);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K47.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K47.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K47.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_44(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_44Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_44Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_44Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K48", sizeof(float), "KindBench.C48.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K48");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row43 = (byte*)__def->FrameRow;
byte* __first43 = __row43 + sizeof(global::KindBench.T48);
byte* __second43 = __def->FactorSpan == 0 ? null : __first43 + sizeof(global::KindBench.V48);
float __blend43 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len43 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within43 = (ushort)(__tick - __def->WindowStart);
sbyte __dir43 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_43(__row43, __first43, __second43, __blend43, __tick, __len43, __within43, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir43, __kflags, out var __t43, out var __cc43, out var __f43);
__v = global::KindBench.C48.Evaluate(in __f43);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K48.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K48.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K48.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_44_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_44_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_44_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_44_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K48", sizeof(float), "KindBench.C48.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K48");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row43 = (byte*)__def->FrameRow;
byte* __first43 = __row43 + sizeof(global::KindBench.T48);
byte* __second43 = __def->FactorSpan == 0 ? null : __first43 + sizeof(global::KindBench.V48);
float __blend43 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len43 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within43 = (ushort)(__tick - __def->WindowStart);
sbyte __dir43 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V48 __pf43, __ps43;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first43 = players.Params.Copy(__first43, (byte*)&__pf43, sizeof(global::KindBench.V48), __tl->Binds, __def->FirstBind, __e); if (__second43 != null) __second43 = players.Params.Copy(__second43, (byte*)&__ps43, sizeof(global::KindBench.V48), __tl->Binds, __def->SecondBind, __e); }
Frame_43(__row43, __first43, __second43, __blend43, __tick, __len43, __within43, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir43, __kflags, out var __t43, out var __cc43, out var __f43);
__v = global::KindBench.C48.Evaluate(in __f43);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K48.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K48.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K48.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_45(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_45Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_45Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_45Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K49", sizeof(float), "KindBench.C49.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K49");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row44 = (byte*)__def->FrameRow;
byte* __first44 = __row44 + sizeof(global::KindBench.T49);
byte* __second44 = __def->FactorSpan == 0 ? null : __first44 + sizeof(global::KindBench.V49);
float __blend44 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len44 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within44 = (ushort)(__tick - __def->WindowStart);
sbyte __dir44 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_44(__row44, __first44, __second44, __blend44, __tick, __len44, __within44, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir44, __kflags, out var __t44, out var __cc44, out var __f44);
__v = global::KindBench.C49.Evaluate(in __f44);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K49.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K49.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K49.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_45_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_45_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_45_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_45_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K49", sizeof(float), "KindBench.C49.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K49");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row44 = (byte*)__def->FrameRow;
byte* __first44 = __row44 + sizeof(global::KindBench.T49);
byte* __second44 = __def->FactorSpan == 0 ? null : __first44 + sizeof(global::KindBench.V49);
float __blend44 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len44 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within44 = (ushort)(__tick - __def->WindowStart);
sbyte __dir44 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V49 __pf44, __ps44;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first44 = players.Params.Copy(__first44, (byte*)&__pf44, sizeof(global::KindBench.V49), __tl->Binds, __def->FirstBind, __e); if (__second44 != null) __second44 = players.Params.Copy(__second44, (byte*)&__ps44, sizeof(global::KindBench.V49), __tl->Binds, __def->SecondBind, __e); }
Frame_44(__row44, __first44, __second44, __blend44, __tick, __len44, __within44, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir44, __kflags, out var __t44, out var __cc44, out var __f44);
__v = global::KindBench.C49.Evaluate(in __f44);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K49.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K49.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K49.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_46(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_46Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_46Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_46Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K5", sizeof(float), "KindBench.C5.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K5");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row45 = (byte*)__def->FrameRow;
byte* __first45 = __row45 + sizeof(global::KindBench.T5);
byte* __second45 = __def->FactorSpan == 0 ? null : __first45 + sizeof(global::KindBench.V5);
float __blend45 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len45 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within45 = (ushort)(__tick - __def->WindowStart);
sbyte __dir45 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_45(__row45, __first45, __second45, __blend45, __tick, __len45, __within45, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir45, __kflags, out var __t45, out var __cc45, out var __f45);
__v = global::KindBench.C5.Evaluate(in __f45);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K5.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K5.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K5.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_46_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_46_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_46_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_46_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K5", sizeof(float), "KindBench.C5.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K5");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row45 = (byte*)__def->FrameRow;
byte* __first45 = __row45 + sizeof(global::KindBench.T5);
byte* __second45 = __def->FactorSpan == 0 ? null : __first45 + sizeof(global::KindBench.V5);
float __blend45 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len45 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within45 = (ushort)(__tick - __def->WindowStart);
sbyte __dir45 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V5 __pf45, __ps45;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first45 = players.Params.Copy(__first45, (byte*)&__pf45, sizeof(global::KindBench.V5), __tl->Binds, __def->FirstBind, __e); if (__second45 != null) __second45 = players.Params.Copy(__second45, (byte*)&__ps45, sizeof(global::KindBench.V5), __tl->Binds, __def->SecondBind, __e); }
Frame_45(__row45, __first45, __second45, __blend45, __tick, __len45, __within45, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir45, __kflags, out var __t45, out var __cc45, out var __f45);
__v = global::KindBench.C5.Evaluate(in __f45);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K5.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K5.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K5.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_47(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_47Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_47Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_47Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K50", sizeof(float), "KindBench.C50.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K50");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row46 = (byte*)__def->FrameRow;
byte* __first46 = __row46 + sizeof(global::KindBench.T50);
byte* __second46 = __def->FactorSpan == 0 ? null : __first46 + sizeof(global::KindBench.V50);
float __blend46 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len46 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within46 = (ushort)(__tick - __def->WindowStart);
sbyte __dir46 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_46(__row46, __first46, __second46, __blend46, __tick, __len46, __within46, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir46, __kflags, out var __t46, out var __cc46, out var __f46);
__v = global::KindBench.C50.Evaluate(in __f46);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K50.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K50.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K50.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_47_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_47_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_47_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_47_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K50", sizeof(float), "KindBench.C50.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K50");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row46 = (byte*)__def->FrameRow;
byte* __first46 = __row46 + sizeof(global::KindBench.T50);
byte* __second46 = __def->FactorSpan == 0 ? null : __first46 + sizeof(global::KindBench.V50);
float __blend46 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len46 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within46 = (ushort)(__tick - __def->WindowStart);
sbyte __dir46 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V50 __pf46, __ps46;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first46 = players.Params.Copy(__first46, (byte*)&__pf46, sizeof(global::KindBench.V50), __tl->Binds, __def->FirstBind, __e); if (__second46 != null) __second46 = players.Params.Copy(__second46, (byte*)&__ps46, sizeof(global::KindBench.V50), __tl->Binds, __def->SecondBind, __e); }
Frame_46(__row46, __first46, __second46, __blend46, __tick, __len46, __within46, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir46, __kflags, out var __t46, out var __cc46, out var __f46);
__v = global::KindBench.C50.Evaluate(in __f46);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K50.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K50.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K50.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_48(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_48Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_48Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_48Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K51", sizeof(float), "KindBench.C51.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K51");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row47 = (byte*)__def->FrameRow;
byte* __first47 = __row47 + sizeof(global::KindBench.T51);
byte* __second47 = __def->FactorSpan == 0 ? null : __first47 + sizeof(global::KindBench.V51);
float __blend47 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len47 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within47 = (ushort)(__tick - __def->WindowStart);
sbyte __dir47 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_47(__row47, __first47, __second47, __blend47, __tick, __len47, __within47, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir47, __kflags, out var __t47, out var __cc47, out var __f47);
__v = global::KindBench.C51.Evaluate(in __f47);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K51.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K51.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K51.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_48_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_48_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_48_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_48_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K51", sizeof(float), "KindBench.C51.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K51");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row47 = (byte*)__def->FrameRow;
byte* __first47 = __row47 + sizeof(global::KindBench.T51);
byte* __second47 = __def->FactorSpan == 0 ? null : __first47 + sizeof(global::KindBench.V51);
float __blend47 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len47 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within47 = (ushort)(__tick - __def->WindowStart);
sbyte __dir47 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V51 __pf47, __ps47;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first47 = players.Params.Copy(__first47, (byte*)&__pf47, sizeof(global::KindBench.V51), __tl->Binds, __def->FirstBind, __e); if (__second47 != null) __second47 = players.Params.Copy(__second47, (byte*)&__ps47, sizeof(global::KindBench.V51), __tl->Binds, __def->SecondBind, __e); }
Frame_47(__row47, __first47, __second47, __blend47, __tick, __len47, __within47, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir47, __kflags, out var __t47, out var __cc47, out var __f47);
__v = global::KindBench.C51.Evaluate(in __f47);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K51.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K51.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K51.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_49(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_49Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_49Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_49Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K52", sizeof(float), "KindBench.C52.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K52");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row48 = (byte*)__def->FrameRow;
byte* __first48 = __row48 + sizeof(global::KindBench.T52);
byte* __second48 = __def->FactorSpan == 0 ? null : __first48 + sizeof(global::KindBench.V52);
float __blend48 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len48 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within48 = (ushort)(__tick - __def->WindowStart);
sbyte __dir48 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_48(__row48, __first48, __second48, __blend48, __tick, __len48, __within48, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir48, __kflags, out var __t48, out var __cc48, out var __f48);
__v = global::KindBench.C52.Evaluate(in __f48);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K52.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K52.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K52.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_49_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_49_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_49_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_49_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K52", sizeof(float), "KindBench.C52.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K52");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row48 = (byte*)__def->FrameRow;
byte* __first48 = __row48 + sizeof(global::KindBench.T52);
byte* __second48 = __def->FactorSpan == 0 ? null : __first48 + sizeof(global::KindBench.V52);
float __blend48 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len48 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within48 = (ushort)(__tick - __def->WindowStart);
sbyte __dir48 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V52 __pf48, __ps48;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first48 = players.Params.Copy(__first48, (byte*)&__pf48, sizeof(global::KindBench.V52), __tl->Binds, __def->FirstBind, __e); if (__second48 != null) __second48 = players.Params.Copy(__second48, (byte*)&__ps48, sizeof(global::KindBench.V52), __tl->Binds, __def->SecondBind, __e); }
Frame_48(__row48, __first48, __second48, __blend48, __tick, __len48, __within48, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir48, __kflags, out var __t48, out var __cc48, out var __f48);
__v = global::KindBench.C52.Evaluate(in __f48);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K52.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K52.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K52.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_50(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_50Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_50Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_50Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K53", sizeof(float), "KindBench.C53.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K53");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row49 = (byte*)__def->FrameRow;
byte* __first49 = __row49 + sizeof(global::KindBench.T53);
byte* __second49 = __def->FactorSpan == 0 ? null : __first49 + sizeof(global::KindBench.V53);
float __blend49 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len49 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within49 = (ushort)(__tick - __def->WindowStart);
sbyte __dir49 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_49(__row49, __first49, __second49, __blend49, __tick, __len49, __within49, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir49, __kflags, out var __t49, out var __cc49, out var __f49);
__v = global::KindBench.C53.Evaluate(in __f49);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K53.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K53.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K53.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_50_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_50_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_50_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_50_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K53", sizeof(float), "KindBench.C53.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K53");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row49 = (byte*)__def->FrameRow;
byte* __first49 = __row49 + sizeof(global::KindBench.T53);
byte* __second49 = __def->FactorSpan == 0 ? null : __first49 + sizeof(global::KindBench.V53);
float __blend49 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len49 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within49 = (ushort)(__tick - __def->WindowStart);
sbyte __dir49 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V53 __pf49, __ps49;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first49 = players.Params.Copy(__first49, (byte*)&__pf49, sizeof(global::KindBench.V53), __tl->Binds, __def->FirstBind, __e); if (__second49 != null) __second49 = players.Params.Copy(__second49, (byte*)&__ps49, sizeof(global::KindBench.V53), __tl->Binds, __def->SecondBind, __e); }
Frame_49(__row49, __first49, __second49, __blend49, __tick, __len49, __within49, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir49, __kflags, out var __t49, out var __cc49, out var __f49);
__v = global::KindBench.C53.Evaluate(in __f49);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K53.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K53.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K53.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_51(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_51Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_51Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_51Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K54", sizeof(float), "KindBench.C54.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K54");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row50 = (byte*)__def->FrameRow;
byte* __first50 = __row50 + sizeof(global::KindBench.T54);
byte* __second50 = __def->FactorSpan == 0 ? null : __first50 + sizeof(global::KindBench.V54);
float __blend50 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len50 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within50 = (ushort)(__tick - __def->WindowStart);
sbyte __dir50 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_50(__row50, __first50, __second50, __blend50, __tick, __len50, __within50, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir50, __kflags, out var __t50, out var __cc50, out var __f50);
__v = global::KindBench.C54.Evaluate(in __f50);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K54.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K54.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K54.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_51_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_51_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_51_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_51_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K54", sizeof(float), "KindBench.C54.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K54");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row50 = (byte*)__def->FrameRow;
byte* __first50 = __row50 + sizeof(global::KindBench.T54);
byte* __second50 = __def->FactorSpan == 0 ? null : __first50 + sizeof(global::KindBench.V54);
float __blend50 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len50 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within50 = (ushort)(__tick - __def->WindowStart);
sbyte __dir50 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V54 __pf50, __ps50;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first50 = players.Params.Copy(__first50, (byte*)&__pf50, sizeof(global::KindBench.V54), __tl->Binds, __def->FirstBind, __e); if (__second50 != null) __second50 = players.Params.Copy(__second50, (byte*)&__ps50, sizeof(global::KindBench.V54), __tl->Binds, __def->SecondBind, __e); }
Frame_50(__row50, __first50, __second50, __blend50, __tick, __len50, __within50, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir50, __kflags, out var __t50, out var __cc50, out var __f50);
__v = global::KindBench.C54.Evaluate(in __f50);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K54.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K54.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K54.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_52(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_52Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_52Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_52Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K55", sizeof(float), "KindBench.C55.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K55");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row51 = (byte*)__def->FrameRow;
byte* __first51 = __row51 + sizeof(global::KindBench.T55);
byte* __second51 = __def->FactorSpan == 0 ? null : __first51 + sizeof(global::KindBench.V55);
float __blend51 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len51 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within51 = (ushort)(__tick - __def->WindowStart);
sbyte __dir51 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_51(__row51, __first51, __second51, __blend51, __tick, __len51, __within51, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir51, __kflags, out var __t51, out var __cc51, out var __f51);
__v = global::KindBench.C55.Evaluate(in __f51);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K55.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K55.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K55.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_52_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_52_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_52_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_52_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K55", sizeof(float), "KindBench.C55.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K55");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row51 = (byte*)__def->FrameRow;
byte* __first51 = __row51 + sizeof(global::KindBench.T55);
byte* __second51 = __def->FactorSpan == 0 ? null : __first51 + sizeof(global::KindBench.V55);
float __blend51 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len51 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within51 = (ushort)(__tick - __def->WindowStart);
sbyte __dir51 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V55 __pf51, __ps51;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first51 = players.Params.Copy(__first51, (byte*)&__pf51, sizeof(global::KindBench.V55), __tl->Binds, __def->FirstBind, __e); if (__second51 != null) __second51 = players.Params.Copy(__second51, (byte*)&__ps51, sizeof(global::KindBench.V55), __tl->Binds, __def->SecondBind, __e); }
Frame_51(__row51, __first51, __second51, __blend51, __tick, __len51, __within51, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir51, __kflags, out var __t51, out var __cc51, out var __f51);
__v = global::KindBench.C55.Evaluate(in __f51);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K55.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K55.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K55.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_53(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_53Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_53Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_53Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K56", sizeof(float), "KindBench.C56.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K56");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row52 = (byte*)__def->FrameRow;
byte* __first52 = __row52 + sizeof(global::KindBench.T56);
byte* __second52 = __def->FactorSpan == 0 ? null : __first52 + sizeof(global::KindBench.V56);
float __blend52 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len52 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within52 = (ushort)(__tick - __def->WindowStart);
sbyte __dir52 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_52(__row52, __first52, __second52, __blend52, __tick, __len52, __within52, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir52, __kflags, out var __t52, out var __cc52, out var __f52);
__v = global::KindBench.C56.Evaluate(in __f52);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K56.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K56.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K56.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_53_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_53_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_53_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_53_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K56", sizeof(float), "KindBench.C56.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K56");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row52 = (byte*)__def->FrameRow;
byte* __first52 = __row52 + sizeof(global::KindBench.T56);
byte* __second52 = __def->FactorSpan == 0 ? null : __first52 + sizeof(global::KindBench.V56);
float __blend52 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len52 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within52 = (ushort)(__tick - __def->WindowStart);
sbyte __dir52 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V56 __pf52, __ps52;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first52 = players.Params.Copy(__first52, (byte*)&__pf52, sizeof(global::KindBench.V56), __tl->Binds, __def->FirstBind, __e); if (__second52 != null) __second52 = players.Params.Copy(__second52, (byte*)&__ps52, sizeof(global::KindBench.V56), __tl->Binds, __def->SecondBind, __e); }
Frame_52(__row52, __first52, __second52, __blend52, __tick, __len52, __within52, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir52, __kflags, out var __t52, out var __cc52, out var __f52);
__v = global::KindBench.C56.Evaluate(in __f52);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K56.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K56.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K56.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_54(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_54Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_54Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_54Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K57", sizeof(float), "KindBench.C57.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K57");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row53 = (byte*)__def->FrameRow;
byte* __first53 = __row53 + sizeof(global::KindBench.T57);
byte* __second53 = __def->FactorSpan == 0 ? null : __first53 + sizeof(global::KindBench.V57);
float __blend53 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len53 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within53 = (ushort)(__tick - __def->WindowStart);
sbyte __dir53 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_53(__row53, __first53, __second53, __blend53, __tick, __len53, __within53, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir53, __kflags, out var __t53, out var __cc53, out var __f53);
__v = global::KindBench.C57.Evaluate(in __f53);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K57.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K57.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K57.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_54_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_54_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_54_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_54_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K57", sizeof(float), "KindBench.C57.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K57");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row53 = (byte*)__def->FrameRow;
byte* __first53 = __row53 + sizeof(global::KindBench.T57);
byte* __second53 = __def->FactorSpan == 0 ? null : __first53 + sizeof(global::KindBench.V57);
float __blend53 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len53 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within53 = (ushort)(__tick - __def->WindowStart);
sbyte __dir53 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V57 __pf53, __ps53;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first53 = players.Params.Copy(__first53, (byte*)&__pf53, sizeof(global::KindBench.V57), __tl->Binds, __def->FirstBind, __e); if (__second53 != null) __second53 = players.Params.Copy(__second53, (byte*)&__ps53, sizeof(global::KindBench.V57), __tl->Binds, __def->SecondBind, __e); }
Frame_53(__row53, __first53, __second53, __blend53, __tick, __len53, __within53, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir53, __kflags, out var __t53, out var __cc53, out var __f53);
__v = global::KindBench.C57.Evaluate(in __f53);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K57.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K57.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K57.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_55(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_55Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_55Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_55Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K58", sizeof(float), "KindBench.C58.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K58");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row54 = (byte*)__def->FrameRow;
byte* __first54 = __row54 + sizeof(global::KindBench.T58);
byte* __second54 = __def->FactorSpan == 0 ? null : __first54 + sizeof(global::KindBench.V58);
float __blend54 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len54 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within54 = (ushort)(__tick - __def->WindowStart);
sbyte __dir54 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_54(__row54, __first54, __second54, __blend54, __tick, __len54, __within54, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir54, __kflags, out var __t54, out var __cc54, out var __f54);
__v = global::KindBench.C58.Evaluate(in __f54);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K58.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K58.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K58.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_55_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_55_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_55_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_55_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K58", sizeof(float), "KindBench.C58.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K58");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row54 = (byte*)__def->FrameRow;
byte* __first54 = __row54 + sizeof(global::KindBench.T58);
byte* __second54 = __def->FactorSpan == 0 ? null : __first54 + sizeof(global::KindBench.V58);
float __blend54 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len54 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within54 = (ushort)(__tick - __def->WindowStart);
sbyte __dir54 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V58 __pf54, __ps54;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first54 = players.Params.Copy(__first54, (byte*)&__pf54, sizeof(global::KindBench.V58), __tl->Binds, __def->FirstBind, __e); if (__second54 != null) __second54 = players.Params.Copy(__second54, (byte*)&__ps54, sizeof(global::KindBench.V58), __tl->Binds, __def->SecondBind, __e); }
Frame_54(__row54, __first54, __second54, __blend54, __tick, __len54, __within54, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir54, __kflags, out var __t54, out var __cc54, out var __f54);
__v = global::KindBench.C58.Evaluate(in __f54);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K58.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K58.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K58.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_56(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_56Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_56Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_56Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K59", sizeof(float), "KindBench.C59.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K59");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row55 = (byte*)__def->FrameRow;
byte* __first55 = __row55 + sizeof(global::KindBench.T59);
byte* __second55 = __def->FactorSpan == 0 ? null : __first55 + sizeof(global::KindBench.V59);
float __blend55 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len55 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within55 = (ushort)(__tick - __def->WindowStart);
sbyte __dir55 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_55(__row55, __first55, __second55, __blend55, __tick, __len55, __within55, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir55, __kflags, out var __t55, out var __cc55, out var __f55);
__v = global::KindBench.C59.Evaluate(in __f55);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K59.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K59.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K59.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_56_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_56_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_56_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_56_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K59", sizeof(float), "KindBench.C59.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K59");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row55 = (byte*)__def->FrameRow;
byte* __first55 = __row55 + sizeof(global::KindBench.T59);
byte* __second55 = __def->FactorSpan == 0 ? null : __first55 + sizeof(global::KindBench.V59);
float __blend55 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len55 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within55 = (ushort)(__tick - __def->WindowStart);
sbyte __dir55 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V59 __pf55, __ps55;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first55 = players.Params.Copy(__first55, (byte*)&__pf55, sizeof(global::KindBench.V59), __tl->Binds, __def->FirstBind, __e); if (__second55 != null) __second55 = players.Params.Copy(__second55, (byte*)&__ps55, sizeof(global::KindBench.V59), __tl->Binds, __def->SecondBind, __e); }
Frame_55(__row55, __first55, __second55, __blend55, __tick, __len55, __within55, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir55, __kflags, out var __t55, out var __cc55, out var __f55);
__v = global::KindBench.C59.Evaluate(in __f55);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K59.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K59.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K59.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_57(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_57Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_57Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_57Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K6", sizeof(float), "KindBench.C6.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K6");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row56 = (byte*)__def->FrameRow;
byte* __first56 = __row56 + sizeof(global::KindBench.T6);
byte* __second56 = __def->FactorSpan == 0 ? null : __first56 + sizeof(global::KindBench.V6);
float __blend56 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len56 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within56 = (ushort)(__tick - __def->WindowStart);
sbyte __dir56 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_56(__row56, __first56, __second56, __blend56, __tick, __len56, __within56, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir56, __kflags, out var __t56, out var __cc56, out var __f56);
__v = global::KindBench.C6.Evaluate(in __f56);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K6.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K6.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K6.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_57_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_57_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_57_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_57_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K6", sizeof(float), "KindBench.C6.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K6");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row56 = (byte*)__def->FrameRow;
byte* __first56 = __row56 + sizeof(global::KindBench.T6);
byte* __second56 = __def->FactorSpan == 0 ? null : __first56 + sizeof(global::KindBench.V6);
float __blend56 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len56 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within56 = (ushort)(__tick - __def->WindowStart);
sbyte __dir56 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V6 __pf56, __ps56;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first56 = players.Params.Copy(__first56, (byte*)&__pf56, sizeof(global::KindBench.V6), __tl->Binds, __def->FirstBind, __e); if (__second56 != null) __second56 = players.Params.Copy(__second56, (byte*)&__ps56, sizeof(global::KindBench.V6), __tl->Binds, __def->SecondBind, __e); }
Frame_56(__row56, __first56, __second56, __blend56, __tick, __len56, __within56, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir56, __kflags, out var __t56, out var __cc56, out var __f56);
__v = global::KindBench.C6.Evaluate(in __f56);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K6.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K6.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K6.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_58(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_58Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_58Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_58Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K60", sizeof(float), "KindBench.C60.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K60");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row57 = (byte*)__def->FrameRow;
byte* __first57 = __row57 + sizeof(global::KindBench.T60);
byte* __second57 = __def->FactorSpan == 0 ? null : __first57 + sizeof(global::KindBench.V60);
float __blend57 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len57 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within57 = (ushort)(__tick - __def->WindowStart);
sbyte __dir57 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_57(__row57, __first57, __second57, __blend57, __tick, __len57, __within57, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir57, __kflags, out var __t57, out var __cc57, out var __f57);
__v = global::KindBench.C60.Evaluate(in __f57);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K60.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K60.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K60.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_58_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_58_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_58_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_58_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K60", sizeof(float), "KindBench.C60.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K60");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row57 = (byte*)__def->FrameRow;
byte* __first57 = __row57 + sizeof(global::KindBench.T60);
byte* __second57 = __def->FactorSpan == 0 ? null : __first57 + sizeof(global::KindBench.V60);
float __blend57 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len57 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within57 = (ushort)(__tick - __def->WindowStart);
sbyte __dir57 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V60 __pf57, __ps57;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first57 = players.Params.Copy(__first57, (byte*)&__pf57, sizeof(global::KindBench.V60), __tl->Binds, __def->FirstBind, __e); if (__second57 != null) __second57 = players.Params.Copy(__second57, (byte*)&__ps57, sizeof(global::KindBench.V60), __tl->Binds, __def->SecondBind, __e); }
Frame_57(__row57, __first57, __second57, __blend57, __tick, __len57, __within57, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir57, __kflags, out var __t57, out var __cc57, out var __f57);
__v = global::KindBench.C60.Evaluate(in __f57);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K60.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K60.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K60.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_59(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_59Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_59Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_59Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K61", sizeof(float), "KindBench.C61.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K61");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row58 = (byte*)__def->FrameRow;
byte* __first58 = __row58 + sizeof(global::KindBench.T61);
byte* __second58 = __def->FactorSpan == 0 ? null : __first58 + sizeof(global::KindBench.V61);
float __blend58 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len58 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within58 = (ushort)(__tick - __def->WindowStart);
sbyte __dir58 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_58(__row58, __first58, __second58, __blend58, __tick, __len58, __within58, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir58, __kflags, out var __t58, out var __cc58, out var __f58);
__v = global::KindBench.C61.Evaluate(in __f58);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K61.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K61.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K61.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_59_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_59_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_59_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_59_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K61", sizeof(float), "KindBench.C61.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K61");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row58 = (byte*)__def->FrameRow;
byte* __first58 = __row58 + sizeof(global::KindBench.T61);
byte* __second58 = __def->FactorSpan == 0 ? null : __first58 + sizeof(global::KindBench.V61);
float __blend58 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len58 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within58 = (ushort)(__tick - __def->WindowStart);
sbyte __dir58 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V61 __pf58, __ps58;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first58 = players.Params.Copy(__first58, (byte*)&__pf58, sizeof(global::KindBench.V61), __tl->Binds, __def->FirstBind, __e); if (__second58 != null) __second58 = players.Params.Copy(__second58, (byte*)&__ps58, sizeof(global::KindBench.V61), __tl->Binds, __def->SecondBind, __e); }
Frame_58(__row58, __first58, __second58, __blend58, __tick, __len58, __within58, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir58, __kflags, out var __t58, out var __cc58, out var __f58);
__v = global::KindBench.C61.Evaluate(in __f58);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K61.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K61.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K61.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_60(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_60Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_60Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_60Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K7", sizeof(float), "KindBench.C7.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K7");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row59 = (byte*)__def->FrameRow;
byte* __first59 = __row59 + sizeof(global::KindBench.T7);
byte* __second59 = __def->FactorSpan == 0 ? null : __first59 + sizeof(global::KindBench.V7);
float __blend59 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len59 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within59 = (ushort)(__tick - __def->WindowStart);
sbyte __dir59 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_59(__row59, __first59, __second59, __blend59, __tick, __len59, __within59, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir59, __kflags, out var __t59, out var __cc59, out var __f59);
__v = global::KindBench.C7.Evaluate(in __f59);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K7.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K7.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K7.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_60_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_60_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_60_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_60_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K7", sizeof(float), "KindBench.C7.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K7");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row59 = (byte*)__def->FrameRow;
byte* __first59 = __row59 + sizeof(global::KindBench.T7);
byte* __second59 = __def->FactorSpan == 0 ? null : __first59 + sizeof(global::KindBench.V7);
float __blend59 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len59 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within59 = (ushort)(__tick - __def->WindowStart);
sbyte __dir59 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V7 __pf59, __ps59;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first59 = players.Params.Copy(__first59, (byte*)&__pf59, sizeof(global::KindBench.V7), __tl->Binds, __def->FirstBind, __e); if (__second59 != null) __second59 = players.Params.Copy(__second59, (byte*)&__ps59, sizeof(global::KindBench.V7), __tl->Binds, __def->SecondBind, __e); }
Frame_59(__row59, __first59, __second59, __blend59, __tick, __len59, __within59, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir59, __kflags, out var __t59, out var __cc59, out var __f59);
__v = global::KindBench.C7.Evaluate(in __f59);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K7.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K7.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K7.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_61(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_61Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_61Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_61Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K8", sizeof(float), "KindBench.C8.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K8");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row60 = (byte*)__def->FrameRow;
byte* __first60 = __row60 + sizeof(global::KindBench.T8);
byte* __second60 = __def->FactorSpan == 0 ? null : __first60 + sizeof(global::KindBench.V8);
float __blend60 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len60 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within60 = (ushort)(__tick - __def->WindowStart);
sbyte __dir60 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_60(__row60, __first60, __second60, __blend60, __tick, __len60, __within60, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir60, __kflags, out var __t60, out var __cc60, out var __f60);
__v = global::KindBench.C8.Evaluate(in __f60);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K8.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K8.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K8.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_61_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_61_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_61_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_61_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K8", sizeof(float), "KindBench.C8.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K8");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row60 = (byte*)__def->FrameRow;
byte* __first60 = __row60 + sizeof(global::KindBench.T8);
byte* __second60 = __def->FactorSpan == 0 ? null : __first60 + sizeof(global::KindBench.V8);
float __blend60 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len60 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within60 = (ushort)(__tick - __def->WindowStart);
sbyte __dir60 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V8 __pf60, __ps60;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first60 = players.Params.Copy(__first60, (byte*)&__pf60, sizeof(global::KindBench.V8), __tl->Binds, __def->FirstBind, __e); if (__second60 != null) __second60 = players.Params.Copy(__second60, (byte*)&__ps60, sizeof(global::KindBench.V8), __tl->Binds, __def->SecondBind, __e); }
Frame_60(__row60, __first60, __second60, __blend60, __tick, __len60, __within60, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir60, __kflags, out var __t60, out var __cc60, out var __f60);
__v = global::KindBench.C8.Evaluate(in __f60);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K8.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K8.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K8.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_62(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) { if (__ks.HasSamples) Kind_62Walk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); else Kind_62Walk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord); }
static void Kind_62Walk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K9", sizeof(float), "KindBench.C9.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K9");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row61 = (byte*)__def->FrameRow;
byte* __first61 = __row61 + sizeof(global::KindBench.T9);
byte* __second61 = __def->FactorSpan == 0 ? null : __first61 + sizeof(global::KindBench.V9);
float __blend61 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len61 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within61 = (ushort)(__tick - __def->WindowStart);
sbyte __dir61 = __backward ? (sbyte)-1 : (sbyte)1;
Frame_61(__row61, __first61, __second61, __blend61, __tick, __len61, __within61, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir61, __kflags, out var __t61, out var __cc61, out var __f61);
__v = global::KindBench.C9.Evaluate(in __f61);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K9.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K9.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K9.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal static void Kind_62_Bound(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) { if (__ks.HasSamples) Kind_62_BoundWalk<Tl.KindCrossing>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); else Kind_62_BoundWalk<byte>(world, players, __ks, forward, __c0, __c1, __n, __firstWord, __endWord, __only); }
static void Kind_62_BoundWalk<TCrossing>(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord, bool __only) where TCrossing : unmanaged
{
var __view = world.SystemView;
var __pview = players.SystemView;
{
var __routes = __ks.Join("KindBench.K9", sizeof(float), "KindBench.C9.Evaluate:0", 0, out var __me);
var __kid = __ks.IndexOf("KindBench.K9");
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
float __total = default;
var __has = false;
if (__sj >= 0)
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
byte* __row61 = (byte*)__def->FrameRow;
byte* __first61 = __row61 + sizeof(global::KindBench.T9);
byte* __second61 = __def->FactorSpan == 0 ? null : __first61 + sizeof(global::KindBench.V9);
float __blend61 = __def->FactorSpan == 0 ? 0f : (__def->FactorSpan <= 1 ? 0.5f : (__tick - __def->FactorStart) / (float)(__def->FactorSpan - 1));
ushort __len61 = (ushort)(__def->WindowEnd - __def->WindowStart);
ushort __within61 = (ushort)(__tick - __def->WindowStart);
sbyte __dir61 = __backward ? (sbyte)-1 : (sbyte)1;
global::KindBench.V9 __pf61, __ps61;
if ((__def->FirstBind | __def->SecondBind) != 0) { __first61 = players.Params.Copy(__first61, (byte*)&__pf61, sizeof(global::KindBench.V9), __tl->Binds, __def->FirstBind, __e); if (__second61 != null) __second61 = players.Params.Copy(__second61, (byte*)&__ps61, sizeof(global::KindBench.V9), __tl->Binds, __def->SecondBind, __e); }
Frame_61(__row61, __first61, __second61, __blend61, __tick, __len61, __within61, (ushort)__def->TrackIndex, (ushort)__tl->Duration, __dir61, __kflags, out var __t61, out var __cc61, out var __f61);
__v = global::KindBench.C9.Evaluate(in __f61);
__ok = true;
break;
}
}
if (!__ok) continue;
if (__has) global::KindBench.K9.Combine(ref __total, in __v);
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
if (__has) global::KindBench.K9.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K9.Apply(in __total, ref __c0[__e]);
}
if (__listed) __lst[__row >> 6] |= 1ul << (__row & 63); else __lst[__row >> 6] &= ~(1ul << (__row & 63));
if (__len != 0) __kt->Clear(__row);
}
}
}
}
}
internal struct KindFill : Tl.IKindFill
{
public __Store Store;
public void Add(ref Tl.KindBuild __b)
{
{ var __r = Store.Join("KindBench.K0", sizeof(float), "KindBench.C0.Evaluate:0", 0, out var __me); var __s = default(KindSpans_1); float __id; __id = default; __id = -0f; __b.Exact = 2; __b.Add<float, KindSpans_1>(Store.IndexOf("KindBench.K0"), __me, __r, ref __s, __id); }
{ var __r = Store.Join("KindBench.K1", sizeof(float), "KindBench.C1.Evaluate:0", 0, out var __me); var __s = default(KindSpans_2); float __id; __id = default; __id = -0f; __b.Exact = 2; __b.Add<float, KindSpans_2>(Store.IndexOf("KindBench.K1"), __me, __r, ref __s, __id); }
{ var __r = Store.Join("KindBench.K10", sizeof(float), "KindBench.C10.Evaluate:0", 0, out var __me); var __s = default(KindSpans_3); float __id; __id = default; __id = -0f; __b.Exact = 2; __b.Add<float, KindSpans_3>(Store.IndexOf("KindBench.K10"), __me, __r, ref __s, __id); }
{ var __r = Store.Join("KindBench.K11", sizeof(float), "KindBench.C11.Evaluate:0", 0, out var __me); var __s = default(KindSpans_4); float __id; __id = default; __id = -0f; __b.Exact = 2; __b.Add<float, KindSpans_4>(Store.IndexOf("KindBench.K11"), __me, __r, ref __s, __id); }
{ var __r = Store.Join("KindBench.K12", sizeof(float), "KindBench.C12.Evaluate:0", 0, out var __me); var __s = default(KindSpans_5); float __id; __id = default; __id = -0f; __b.Exact = 2; __b.Add<float, KindSpans_5>(Store.IndexOf("KindBench.K12"), __me, __r, ref __s, __id); }
{ var __r = Store.Join("KindBench.K13", sizeof(float), "KindBench.C13.Evaluate:0", 0, out var __me); var __s = default(KindSpans_6); float __id; __id = default; __id = -0f; __b.Exact = 2; __b.Add<float, KindSpans_6>(Store.IndexOf("KindBench.K13"), __me, __r, ref __s, __id); }
{ var __r = Store.Join("KindBench.K14", sizeof(float), "KindBench.C14.Evaluate:0", 0, out var __me); var __s = default(KindSpans_7); float __id; __id = default; __id = -0f; __b.Exact = 2; __b.Add<float, KindSpans_7>(Store.IndexOf("KindBench.K14"), __me, __r, ref __s, __id); }
{ var __r = Store.Join("KindBench.K15", sizeof(float), "KindBench.C15.Evaluate:0", 0, out var __me); var __s = default(KindSpans_8); float __id; __id = default; __id = -0f; __b.Exact = 2; __b.Add<float, KindSpans_8>(Store.IndexOf("KindBench.K15"), __me, __r, ref __s, __id); }
{ var __r = Store.Join("KindBench.K16", sizeof(float), "KindBench.C16.Evaluate:0", 0, out var __me); var __s = default(KindSpans_9); float __id; __id = default; __id = -0f; __b.Exact = 2; __b.Add<float, KindSpans_9>(Store.IndexOf("KindBench.K16"), __me, __r, ref __s, __id); }
{ var __r = Store.Join("KindBench.K17", sizeof(float), "KindBench.C17.Evaluate:0", 0, out var __me); var __s = default(KindSpans_10); float __id; __id = default; __id = -0f; __b.Exact = 2; __b.Add<float, KindSpans_10>(Store.IndexOf("KindBench.K17"), __me, __r, ref __s, __id); }
}
}
internal static bool Fused(Tl.TimelineWorld world, Tl.PlaybackTable players, __Store __ks, bool forward, float* __c0, int* __c1, int __n, int __firstWord, int __endWord)
{
var __view = world.SystemView; var __pview = players.SystemView; var __kfill = new KindFill { Store = __ks }; var __pl = __ks.Playing; var __ph = players.Params.Bound != 0 ? players.Params.Header : null;
var __routes1 = __ks.Join("KindBench.K0", sizeof(float), "KindBench.C0.Evaluate:0", 0, out var __me1); var __kid1 = __ks.IndexOf("KindBench.K0"); var __kt1 = __ks.Table(__kid1);
if (__kt1 == null || __routes1 == null || !__ks.RowsAreEntities(__kid1)) return false; var __fd1 = __ph != null && __ks.FedByParams(__kid1);
var __kv1 = __ks.SpanValues(__kid1, __me1, ref __kfill); if (__kv1 == null || __kv1->Mixed || __kv1->Data != __kv1->Data) return false;
var __routes2 = __ks.Join("KindBench.K1", sizeof(float), "KindBench.C1.Evaluate:0", 0, out var __me2); var __kid2 = __ks.IndexOf("KindBench.K1"); var __kt2 = __ks.Table(__kid2);
if (__kt2 == null || __routes2 == null || !__ks.RowsAreEntities(__kid2)) return false; var __fd2 = __ph != null && __ks.FedByParams(__kid2);
var __kv2 = __ks.SpanValues(__kid2, __me2, ref __kfill); if (__kv2 == null || __kv2->Mixed || __kv2->Data != __kv1->Data) return false;
var __routes3 = __ks.Join("KindBench.K10", sizeof(float), "KindBench.C10.Evaluate:0", 0, out var __me3); var __kid3 = __ks.IndexOf("KindBench.K10"); var __kt3 = __ks.Table(__kid3);
if (__kt3 == null || __routes3 == null || !__ks.RowsAreEntities(__kid3)) return false; var __fd3 = __ph != null && __ks.FedByParams(__kid3);
var __kv3 = __ks.SpanValues(__kid3, __me3, ref __kfill); if (__kv3 == null || __kv3->Mixed || __kv3->Data != __kv1->Data) return false;
var __routes4 = __ks.Join("KindBench.K11", sizeof(float), "KindBench.C11.Evaluate:0", 0, out var __me4); var __kid4 = __ks.IndexOf("KindBench.K11"); var __kt4 = __ks.Table(__kid4);
if (__kt4 == null || __routes4 == null || !__ks.RowsAreEntities(__kid4)) return false; var __fd4 = __ph != null && __ks.FedByParams(__kid4);
var __kv4 = __ks.SpanValues(__kid4, __me4, ref __kfill); if (__kv4 == null || __kv4->Mixed || __kv4->Data != __kv1->Data) return false;
var __routes5 = __ks.Join("KindBench.K12", sizeof(float), "KindBench.C12.Evaluate:0", 0, out var __me5); var __kid5 = __ks.IndexOf("KindBench.K12"); var __kt5 = __ks.Table(__kid5);
if (__kt5 == null || __routes5 == null || !__ks.RowsAreEntities(__kid5)) return false; var __fd5 = __ph != null && __ks.FedByParams(__kid5);
var __kv5 = __ks.SpanValues(__kid5, __me5, ref __kfill); if (__kv5 == null || __kv5->Mixed || __kv5->Data != __kv1->Data) return false;
var __routes6 = __ks.Join("KindBench.K13", sizeof(float), "KindBench.C13.Evaluate:0", 0, out var __me6); var __kid6 = __ks.IndexOf("KindBench.K13"); var __kt6 = __ks.Table(__kid6);
if (__kt6 == null || __routes6 == null || !__ks.RowsAreEntities(__kid6)) return false; var __fd6 = __ph != null && __ks.FedByParams(__kid6);
var __kv6 = __ks.SpanValues(__kid6, __me6, ref __kfill); if (__kv6 == null || __kv6->Mixed || __kv6->Data != __kv1->Data) return false;
var __routes7 = __ks.Join("KindBench.K14", sizeof(float), "KindBench.C14.Evaluate:0", 0, out var __me7); var __kid7 = __ks.IndexOf("KindBench.K14"); var __kt7 = __ks.Table(__kid7);
if (__kt7 == null || __routes7 == null || !__ks.RowsAreEntities(__kid7)) return false; var __fd7 = __ph != null && __ks.FedByParams(__kid7);
var __kv7 = __ks.SpanValues(__kid7, __me7, ref __kfill); if (__kv7 == null || __kv7->Mixed || __kv7->Data != __kv1->Data) return false;
var __routes8 = __ks.Join("KindBench.K15", sizeof(float), "KindBench.C15.Evaluate:0", 0, out var __me8); var __kid8 = __ks.IndexOf("KindBench.K15"); var __kt8 = __ks.Table(__kid8);
if (__kt8 == null || __routes8 == null || !__ks.RowsAreEntities(__kid8)) return false; var __fd8 = __ph != null && __ks.FedByParams(__kid8);
var __kv8 = __ks.SpanValues(__kid8, __me8, ref __kfill); if (__kv8 == null || __kv8->Mixed || __kv8->Data != __kv1->Data) return false;
var __routes9 = __ks.Join("KindBench.K16", sizeof(float), "KindBench.C16.Evaluate:0", 0, out var __me9); var __kid9 = __ks.IndexOf("KindBench.K16"); var __kt9 = __ks.Table(__kid9);
if (__kt9 == null || __routes9 == null || !__ks.RowsAreEntities(__kid9)) return false; var __fd9 = __ph != null && __ks.FedByParams(__kid9);
var __kv9 = __ks.SpanValues(__kid9, __me9, ref __kfill); if (__kv9 == null || __kv9->Mixed || __kv9->Data != __kv1->Data) return false;
var __routes10 = __ks.Join("KindBench.K17", sizeof(float), "KindBench.C17.Evaluate:0", 0, out var __me10); var __kid10 = __ks.IndexOf("KindBench.K17"); var __kt10 = __ks.Table(__kid10);
if (__kt10 == null || __routes10 == null || !__ks.RowsAreEntities(__kid10)) return false; var __fd10 = __ph != null && __ks.FedByParams(__kid10);
var __kv10 = __ks.SpanValues(__kid10, __me10, ref __kfill); if (__kv10 == null || __kv10->Mixed || __kv10->Data != __kv1->Data) return false;
if (!(__fd1 || __fd2 || __fd3 || __fd4 || __fd5 || __fd6 || __fd7 || __fd8 || __fd9 || __fd10)) __ph = null;
var __vrow = __kv1->Row; var __vdata = __kv1->Data; var __vstride = (nuint)__kv1->Stride; var __vtc = (uint)__kv1->TimelineCount; var __vhead = __vdata + (forward ? 0 : __kv1->Back - __kv1->Front);
var __pslots = __pview.Slots; var __pcounts = __pview.Counts; var __pspilled = __pview.Spilled; var __pblocks = __pview.Blocks; var __pspe = (nuint)__pview.SlotsPerEntity; var __hasSamples = __ks.HasSamples;
var __pdn = __pview.Dense; var __porg = __pview.Origins; var __clk = __pview.Clock; var __dh = stackalloc ulong[10];
var __dt1 = stackalloc float[64];
var __dt2 = stackalloc float[64];
var __dt3 = stackalloc float[64];
var __dt4 = stackalloc float[64];
var __dt5 = stackalloc float[64];
var __dt6 = stackalloc float[64];
var __dt7 = stackalloc float[64];
var __dt8 = stackalloc float[64];
var __dt9 = stackalloc float[64];
var __dt10 = stackalloc float[64];
var __vsh1 = __kv1->Shift; var __vfr1 = __kv1->Front; var __vbk1 = __kv1->Back; var __vf1 = forward ? __vfr1 : __vbk1; var __vb1 = __vsh1 + (forward ? 1 : 2); var __vm1 = 1u << __vb1;
var __vsh2 = __kv2->Shift; var __vfr2 = __kv2->Front; var __vbk2 = __kv2->Back; var __vf2 = forward ? __vfr2 : __vbk2; var __vb2 = __vsh2 + (forward ? 1 : 2); var __vm2 = 1u << __vb2;
var __vsh3 = __kv3->Shift; var __vfr3 = __kv3->Front; var __vbk3 = __kv3->Back; var __vf3 = forward ? __vfr3 : __vbk3; var __vb3 = __vsh3 + (forward ? 1 : 2); var __vm3 = 1u << __vb3;
var __vsh4 = __kv4->Shift; var __vfr4 = __kv4->Front; var __vbk4 = __kv4->Back; var __vf4 = forward ? __vfr4 : __vbk4; var __vb4 = __vsh4 + (forward ? 1 : 2); var __vm4 = 1u << __vb4;
var __vsh5 = __kv5->Shift; var __vfr5 = __kv5->Front; var __vbk5 = __kv5->Back; var __vf5 = forward ? __vfr5 : __vbk5; var __vb5 = __vsh5 + (forward ? 1 : 2); var __vm5 = 1u << __vb5;
var __vsh6 = __kv6->Shift; var __vfr6 = __kv6->Front; var __vbk6 = __kv6->Back; var __vf6 = forward ? __vfr6 : __vbk6; var __vb6 = __vsh6 + (forward ? 1 : 2); var __vm6 = 1u << __vb6;
var __vsh7 = __kv7->Shift; var __vfr7 = __kv7->Front; var __vbk7 = __kv7->Back; var __vf7 = forward ? __vfr7 : __vbk7; var __vb7 = __vsh7 + (forward ? 1 : 2); var __vm7 = 1u << __vb7;
var __vsh8 = __kv8->Shift; var __vfr8 = __kv8->Front; var __vbk8 = __kv8->Back; var __vf8 = forward ? __vfr8 : __vbk8; var __vb8 = __vsh8 + (forward ? 1 : 2); var __vm8 = 1u << __vb8;
var __vsh9 = __kv9->Shift; var __vfr9 = __kv9->Front; var __vbk9 = __kv9->Back; var __vf9 = forward ? __vfr9 : __vbk9; var __vb9 = __vsh9 + (forward ? 1 : 2); var __vm9 = 1u << __vb9;
var __vsh10 = __kv10->Shift; var __vfr10 = __kv10->Front; var __vbk10 = __kv10->Back; var __vf10 = forward ? __vfr10 : __vbk10; var __vb10 = __vsh10 + (forward ? 1 : 2); var __vm10 = 1u << __vb10;
for (var __kw = __firstWord < 0 ? 0 : __firstWord; __kw < __endWord && __kw < __kt1->Words; __kw++)
{
var __plw = __pl[__kw];
var __ka1 = __kt1->Active[__kw]; var __kb1 = __kt1->Enabled[__kw] & (__ka1 | __plw);
var __ka2 = __kt2->Active[__kw]; var __kb2 = __kt2->Enabled[__kw] & (__ka2 | __plw);
var __ka3 = __kt3->Active[__kw]; var __kb3 = __kt3->Enabled[__kw] & (__ka3 | __plw);
var __ka4 = __kt4->Active[__kw]; var __kb4 = __kt4->Enabled[__kw] & (__ka4 | __plw);
var __ka5 = __kt5->Active[__kw]; var __kb5 = __kt5->Enabled[__kw] & (__ka5 | __plw);
var __ka6 = __kt6->Active[__kw]; var __kb6 = __kt6->Enabled[__kw] & (__ka6 | __plw);
var __ka7 = __kt7->Active[__kw]; var __kb7 = __kt7->Enabled[__kw] & (__ka7 | __plw);
var __ka8 = __kt8->Active[__kw]; var __kb8 = __kt8->Enabled[__kw] & (__ka8 | __plw);
var __ka9 = __kt9->Active[__kw]; var __kb9 = __kt9->Enabled[__kw] & (__ka9 | __plw);
var __ka10 = __kt10->Active[__kw]; var __kb10 = __kt10->Enabled[__kw] & (__ka10 | __plw);
var __bw = 0ul; if (__ph != null)
{
__bw = (uint)__kw < (uint)(__ph->Count + 63 >> 6) ? __ph->Words[__kw] : 0ul;
__kb1 &= ~__bw;
__kb2 &= ~__bw;
__kb3 &= ~__bw;
__kb4 &= ~__bw;
__kb5 &= ~__bw;
__kb6 &= ~__bw;
__kb7 &= ~__bw;
__kb8 &= ~__bw;
__kb9 &= ~__bw;
__kb10 &= ~__bw;
}
var __kba = __kb1 | __kb2 | __kb3 | __kb4 | __kb5 | __kb6 | __kb7 | __kb8 | __kb9 | __kb10;
if (__kba == 0) continue;
var __spw = __pspilled[__kw]; var __dnw = __pdn == null ? 0ul : __pdn[__kw] & __kba; var __lim = __n - (__kw << 6);
var __dna = __dnw & ~(__ka1 | __ka2 | __ka3 | __ka4 | __ka5 | __ka6 | __ka7 | __ka8 | __ka9 | __ka10) & (__lim >= 64 ? ~0ul : __lim <= 0 ? 0ul : (1ul << __lim) - 1);
if (__dnw != 0) { __Unsafe.InitBlock(__dh, 0, 80); var __left = __pspe > 4 ? __dnw : (__dnw & __spw) | FusedSmall(__dnw & ~__spw, __dna, __kw << 6, __porg, __pcounts, __pspe, __clk, __vdata, __vhead, __vstride, __kb1, __vb1, __vf1, __dt1, __kb2, __vb2, __vf2, __dt2, __kb3, __vb3, __vf3, __dt3, __kb4, __vb4, __vf4, __dt4, __kb5, __vb5, __vf5, __dt5, __kb6, __vb6, __vf6, __dt6, __kb7, __vb7, __vf7, __dt7, __kb8, __vb8, __vf8, __dt8, __kb9, __vb9, __vf9, __dt9, __kb10, __vb10, __vf10, __dt10, __dh, __c0, __c1); if (__left != 0) FusedDense(__pview.BlockOrigins, __pslots, __spw, __left, __dna, __kw << 6, __porg, __pcounts, __pspe, __clk, __vdata, __vhead, __vstride, __kb1, __vb1, __vf1, __dt1, __kb2, __vb2, __vf2, __dt2, __kb3, __vb3, __vf3, __dt3, __kb4, __vb4, __vf4, __dt4, __kb5, __vb5, __vf5, __dt5, __kb6, __vb6, __vf6, __dt6, __kb7, __vb7, __vf7, __dt7, __kb8, __vb8, __vf8, __dt8, __kb9, __vb9, __vf9, __dt9, __kb10, __vb10, __vf10, __dt10, __dh, __c0, __c1); }
for (var __kb = __kba & ~__dna; __kb != 0; __kb &= __kb - 1)
{
var __bit = __Store.TrailingZeros(__kb); var __row = (__kw << 6) + __bit; var __e = __row;
if (__e >= __n) break;
var __inline = __pslots + (nuint)__e * __pspe; var __run = (__spw >> __bit & 1) == 0 ? __inline : __pblocks + *(int*)__inline; var __cnt = __pcounts[__e]; var __smp = __hasSamples ? __ks.SamplesOf(__e) : 0; var __sampled = __smp != 0; var __copies = __sampled ? __ks.CrossingsOf(__e) : null; var __sk = __smp == 0 ? 1 : Tl.KindRules.Depth(__copies, __smp);
float __ft1 = default; var __fh1 = false;
float __ft2 = default; var __fh2 = false;
float __ft3 = default; var __fh3 = false;
float __ft4 = default; var __fh4 = false;
float __ft5 = default; var __fh5 = false;
float __ft6 = default; var __fh6 = false;
float __ft7 = default; var __fh7 = false;
float __ft8 = default; var __fh8 = false;
float __ft9 = default; var __fh9 = false;
float __ft10 = default; var __fh10 = false;
if ((__dnw >> __bit & 1) != 0)
{
__ft1 = __dt1[__bit]; __fh1 = (__dh[0] >> __bit & 1) != 0;
__ft2 = __dt2[__bit]; __fh2 = (__dh[1] >> __bit & 1) != 0;
__ft3 = __dt3[__bit]; __fh3 = (__dh[2] >> __bit & 1) != 0;
__ft4 = __dt4[__bit]; __fh4 = (__dh[3] >> __bit & 1) != 0;
__ft5 = __dt5[__bit]; __fh5 = (__dh[4] >> __bit & 1) != 0;
__ft6 = __dt6[__bit]; __fh6 = (__dh[5] >> __bit & 1) != 0;
__ft7 = __dt7[__bit]; __fh7 = (__dh[6] >> __bit & 1) != 0;
__ft8 = __dt8[__bit]; __fh8 = (__dh[7] >> __bit & 1) != 0;
__ft9 = __dt9[__bit]; __fh9 = (__dh[8] >> __bit & 1) != 0;
__ft10 = __dt10[__bit]; __fh10 = (__dh[9] >> __bit & 1) != 0;
}
else if (!__sampled)
{
for (var __i = 0; __i < __cnt; __i++)
{
var __pb = __run + __i; var __tid = __pb->Timeline; if (__tid == 0) continue;
if (((byte)__pb->Flags | __pb->Rate) == 0)
{
var __t0 = (uint)(__tid - 1); if (__t0 >= __vtc) continue; var __vr0 = __vrow[__t0]; if (__vr0 < 0) continue;
var __at = __vdata + (nuint)(__vr0 + __pb->Tick) * __vstride; var __m = *(uint*)__at;
if ((__m & __vm1) != 0) { ref readonly var __sv = ref *(float*)(__at + __vf1); if (__fh1) global::KindBench.K0.Combine(ref __ft1, in __sv); else { __ft1 = __sv; __fh1 = true; } }
if ((__m & __vm2) != 0) { ref readonly var __sv = ref *(float*)(__at + __vf2); if (__fh2) global::KindBench.K1.Combine(ref __ft2, in __sv); else { __ft2 = __sv; __fh2 = true; } }
if ((__m & __vm3) != 0) { ref readonly var __sv = ref *(float*)(__at + __vf3); if (__fh3) global::KindBench.K10.Combine(ref __ft3, in __sv); else { __ft3 = __sv; __fh3 = true; } }
if ((__m & __vm4) != 0) { ref readonly var __sv = ref *(float*)(__at + __vf4); if (__fh4) global::KindBench.K11.Combine(ref __ft4, in __sv); else { __ft4 = __sv; __fh4 = true; } }
if ((__m & __vm5) != 0) { ref readonly var __sv = ref *(float*)(__at + __vf5); if (__fh5) global::KindBench.K12.Combine(ref __ft5, in __sv); else { __ft5 = __sv; __fh5 = true; } }
if ((__m & __vm6) != 0) { ref readonly var __sv = ref *(float*)(__at + __vf6); if (__fh6) global::KindBench.K13.Combine(ref __ft6, in __sv); else { __ft6 = __sv; __fh6 = true; } }
if ((__m & __vm7) != 0) { ref readonly var __sv = ref *(float*)(__at + __vf7); if (__fh7) global::KindBench.K14.Combine(ref __ft7, in __sv); else { __ft7 = __sv; __fh7 = true; } }
if ((__m & __vm8) != 0) { ref readonly var __sv = ref *(float*)(__at + __vf8); if (__fh8) global::KindBench.K15.Combine(ref __ft8, in __sv); else { __ft8 = __sv; __fh8 = true; } }
if ((__m & __vm9) != 0) { ref readonly var __sv = ref *(float*)(__at + __vf9); if (__fh9) global::KindBench.K16.Combine(ref __ft9, in __sv); else { __ft9 = __sv; __fh9 = true; } }
if ((__m & __vm10) != 0) { ref readonly var __sv = ref *(float*)(__at + __vf10); if (__fh10) global::KindBench.K17.Combine(ref __ft10, in __sv); else { __ft10 = __sv; __fh10 = true; } }
}
else if (__pb->Rate == 0 && Tl.KindScore.Listed(__pb->Flags) && (__pb->Flags & __PF.Paused) == 0)
{
var __hd = __kv1->HeadOf(__tid, __pb->Tick); if (__hd == null) continue; var __m = *__hd; var __bk = forward ? (__pb->Flags & __PF.Reverse) != 0 : (__pb->Flags & __PF.Reverse) == 0; var __d = __bk ? 2 : 1;
if ((__m >> (__vsh1 + __d) & 1) != 0) { ref readonly var __sv = ref *(float*)((byte*)__hd + (__bk ? __vbk1 : __vfr1)); if (__fh1) global::KindBench.K0.Combine(ref __ft1, in __sv); else { __ft1 = __sv; __fh1 = true; } }
if ((__m >> (__vsh2 + __d) & 1) != 0) { ref readonly var __sv = ref *(float*)((byte*)__hd + (__bk ? __vbk2 : __vfr2)); if (__fh2) global::KindBench.K1.Combine(ref __ft2, in __sv); else { __ft2 = __sv; __fh2 = true; } }
if ((__m >> (__vsh3 + __d) & 1) != 0) { ref readonly var __sv = ref *(float*)((byte*)__hd + (__bk ? __vbk3 : __vfr3)); if (__fh3) global::KindBench.K10.Combine(ref __ft3, in __sv); else { __ft3 = __sv; __fh3 = true; } }
if ((__m >> (__vsh4 + __d) & 1) != 0) { ref readonly var __sv = ref *(float*)((byte*)__hd + (__bk ? __vbk4 : __vfr4)); if (__fh4) global::KindBench.K11.Combine(ref __ft4, in __sv); else { __ft4 = __sv; __fh4 = true; } }
if ((__m >> (__vsh5 + __d) & 1) != 0) { ref readonly var __sv = ref *(float*)((byte*)__hd + (__bk ? __vbk5 : __vfr5)); if (__fh5) global::KindBench.K12.Combine(ref __ft5, in __sv); else { __ft5 = __sv; __fh5 = true; } }
if ((__m >> (__vsh6 + __d) & 1) != 0) { ref readonly var __sv = ref *(float*)((byte*)__hd + (__bk ? __vbk6 : __vfr6)); if (__fh6) global::KindBench.K13.Combine(ref __ft6, in __sv); else { __ft6 = __sv; __fh6 = true; } }
if ((__m >> (__vsh7 + __d) & 1) != 0) { ref readonly var __sv = ref *(float*)((byte*)__hd + (__bk ? __vbk7 : __vfr7)); if (__fh7) global::KindBench.K14.Combine(ref __ft7, in __sv); else { __ft7 = __sv; __fh7 = true; } }
if ((__m >> (__vsh8 + __d) & 1) != 0) { ref readonly var __sv = ref *(float*)((byte*)__hd + (__bk ? __vbk8 : __vfr8)); if (__fh8) global::KindBench.K15.Combine(ref __ft8, in __sv); else { __ft8 = __sv; __fh8 = true; } }
if ((__m >> (__vsh9 + __d) & 1) != 0) { ref readonly var __sv = ref *(float*)((byte*)__hd + (__bk ? __vbk9 : __vfr9)); if (__fh9) global::KindBench.K16.Combine(ref __ft9, in __sv); else { __ft9 = __sv; __fh9 = true; } }
if ((__m >> (__vsh10 + __d) & 1) != 0) { ref readonly var __sv = ref *(float*)((byte*)__hd + (__bk ? __vbk10 : __vfr10)); if (__fh10) global::KindBench.K17.Combine(ref __ft10, in __sv); else { __ft10 = __sv; __fh10 = true; } }
}
}
}
if ((__kb1 >> __bit & 1) != 0)
{
if (!__sampled && (__ka1 >> __bit & 1) == 0) { if (__fh1) global::KindBench.K0.Apply(in __ft1, ref __c0[__e]); }
else
{
if ((__dnw >> __bit & 1) != 0) players.Settle(__e);
var __kt = __kt1; var __kv = __kv1; var __routes = __routes1; var __me = __me1; var __stride = __kt->Stride; var __len = (int)__kt->Length[__row]; byte* __data = __kt->Data(__row); var __pulses = 0;
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
var __sj = __batch.Substep; var __total = __sj < 0 ? default : __ft1; var __has = __sj >= 0 && __fh1;
if (__sj >= 0 && __sampled)
{
for (var __q = 0; __q < __cnt + __smp; __q++)
{
var __sample = __q < __smp; var __i = __sample ? __copies[__q].Slot : __q - __smp;
var __pb = __sample ? __copies[__q].AsPlayback() : __run[__i];
if (__pb.Timeline == 0 || !Tl.KindScore.Listed(__pb.Flags)) continue;
var __vr = __kv->RowOf(__pb.Timeline, __pb.Tick);
if (__vr == null) continue;
if (!__sample) { if (__sj != 0 || __pb.Rate != 0) continue; }
else if (__copies[__q].Substep != __sj) continue;
if ((__pb.Flags & __PF.Paused) != 0) continue;
var __bk = forward ? (__pb.Flags & __PF.Reverse) != 0 : (__pb.Flags & __PF.Reverse) == 0;
if ((*(uint*)__vr >> __kv->Shift & (__bk ? 4u : 2u)) == 0) continue;
ref readonly var __sv = ref *(float*)(__vr + (__bk ? __kv->Back : __kv->Front));
if (__has) global::KindBench.K0.Combine(ref __total, in __sv);
else { __total = __sv; __has = true; }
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
if (__has) global::KindBench.K0.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K0.Apply(in __total, ref __c0[__e]);
}
if (__len != 0) __kt->Clear(__row);
}
}
if ((__kb2 >> __bit & 1) != 0)
{
if (!__sampled && (__ka2 >> __bit & 1) == 0) { if (__fh2) global::KindBench.K1.Apply(in __ft2, ref __c0[__e]); }
else
{
if ((__dnw >> __bit & 1) != 0) players.Settle(__e);
var __kt = __kt2; var __kv = __kv2; var __routes = __routes2; var __me = __me2; var __stride = __kt->Stride; var __len = (int)__kt->Length[__row]; byte* __data = __kt->Data(__row); var __pulses = 0;
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
var __sj = __batch.Substep; var __total = __sj < 0 ? default : __ft2; var __has = __sj >= 0 && __fh2;
if (__sj >= 0 && __sampled)
{
for (var __q = 0; __q < __cnt + __smp; __q++)
{
var __sample = __q < __smp; var __i = __sample ? __copies[__q].Slot : __q - __smp;
var __pb = __sample ? __copies[__q].AsPlayback() : __run[__i];
if (__pb.Timeline == 0 || !Tl.KindScore.Listed(__pb.Flags)) continue;
var __vr = __kv->RowOf(__pb.Timeline, __pb.Tick);
if (__vr == null) continue;
if (!__sample) { if (__sj != 0 || __pb.Rate != 0) continue; }
else if (__copies[__q].Substep != __sj) continue;
if ((__pb.Flags & __PF.Paused) != 0) continue;
var __bk = forward ? (__pb.Flags & __PF.Reverse) != 0 : (__pb.Flags & __PF.Reverse) == 0;
if ((*(uint*)__vr >> __kv->Shift & (__bk ? 4u : 2u)) == 0) continue;
ref readonly var __sv = ref *(float*)(__vr + (__bk ? __kv->Back : __kv->Front));
if (__has) global::KindBench.K1.Combine(ref __total, in __sv);
else { __total = __sv; __has = true; }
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
if (__has) global::KindBench.K1.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K1.Apply(in __total, ref __c0[__e]);
}
if (__len != 0) __kt->Clear(__row);
}
}
if ((__kb3 >> __bit & 1) != 0)
{
if (!__sampled && (__ka3 >> __bit & 1) == 0) { if (__fh3) global::KindBench.K10.Apply(in __ft3, ref __c0[__e]); }
else
{
if ((__dnw >> __bit & 1) != 0) players.Settle(__e);
var __kt = __kt3; var __kv = __kv3; var __routes = __routes3; var __me = __me3; var __stride = __kt->Stride; var __len = (int)__kt->Length[__row]; byte* __data = __kt->Data(__row); var __pulses = 0;
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
var __sj = __batch.Substep; var __total = __sj < 0 ? default : __ft3; var __has = __sj >= 0 && __fh3;
if (__sj >= 0 && __sampled)
{
for (var __q = 0; __q < __cnt + __smp; __q++)
{
var __sample = __q < __smp; var __i = __sample ? __copies[__q].Slot : __q - __smp;
var __pb = __sample ? __copies[__q].AsPlayback() : __run[__i];
if (__pb.Timeline == 0 || !Tl.KindScore.Listed(__pb.Flags)) continue;
var __vr = __kv->RowOf(__pb.Timeline, __pb.Tick);
if (__vr == null) continue;
if (!__sample) { if (__sj != 0 || __pb.Rate != 0) continue; }
else if (__copies[__q].Substep != __sj) continue;
if ((__pb.Flags & __PF.Paused) != 0) continue;
var __bk = forward ? (__pb.Flags & __PF.Reverse) != 0 : (__pb.Flags & __PF.Reverse) == 0;
if ((*(uint*)__vr >> __kv->Shift & (__bk ? 4u : 2u)) == 0) continue;
ref readonly var __sv = ref *(float*)(__vr + (__bk ? __kv->Back : __kv->Front));
if (__has) global::KindBench.K10.Combine(ref __total, in __sv);
else { __total = __sv; __has = true; }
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
if (__has) global::KindBench.K10.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K10.Apply(in __total, ref __c0[__e]);
}
if (__len != 0) __kt->Clear(__row);
}
}
if ((__kb4 >> __bit & 1) != 0)
{
if (!__sampled && (__ka4 >> __bit & 1) == 0) { if (__fh4) global::KindBench.K11.Apply(in __ft4, ref __c0[__e]); }
else
{
if ((__dnw >> __bit & 1) != 0) players.Settle(__e);
var __kt = __kt4; var __kv = __kv4; var __routes = __routes4; var __me = __me4; var __stride = __kt->Stride; var __len = (int)__kt->Length[__row]; byte* __data = __kt->Data(__row); var __pulses = 0;
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
var __sj = __batch.Substep; var __total = __sj < 0 ? default : __ft4; var __has = __sj >= 0 && __fh4;
if (__sj >= 0 && __sampled)
{
for (var __q = 0; __q < __cnt + __smp; __q++)
{
var __sample = __q < __smp; var __i = __sample ? __copies[__q].Slot : __q - __smp;
var __pb = __sample ? __copies[__q].AsPlayback() : __run[__i];
if (__pb.Timeline == 0 || !Tl.KindScore.Listed(__pb.Flags)) continue;
var __vr = __kv->RowOf(__pb.Timeline, __pb.Tick);
if (__vr == null) continue;
if (!__sample) { if (__sj != 0 || __pb.Rate != 0) continue; }
else if (__copies[__q].Substep != __sj) continue;
if ((__pb.Flags & __PF.Paused) != 0) continue;
var __bk = forward ? (__pb.Flags & __PF.Reverse) != 0 : (__pb.Flags & __PF.Reverse) == 0;
if ((*(uint*)__vr >> __kv->Shift & (__bk ? 4u : 2u)) == 0) continue;
ref readonly var __sv = ref *(float*)(__vr + (__bk ? __kv->Back : __kv->Front));
if (__has) global::KindBench.K11.Combine(ref __total, in __sv);
else { __total = __sv; __has = true; }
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
if (__has) global::KindBench.K11.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K11.Apply(in __total, ref __c0[__e]);
}
if (__len != 0) __kt->Clear(__row);
}
}
if ((__kb5 >> __bit & 1) != 0)
{
if (!__sampled && (__ka5 >> __bit & 1) == 0) { if (__fh5) global::KindBench.K12.Apply(in __ft5, ref __c0[__e]); }
else
{
if ((__dnw >> __bit & 1) != 0) players.Settle(__e);
var __kt = __kt5; var __kv = __kv5; var __routes = __routes5; var __me = __me5; var __stride = __kt->Stride; var __len = (int)__kt->Length[__row]; byte* __data = __kt->Data(__row); var __pulses = 0;
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
var __sj = __batch.Substep; var __total = __sj < 0 ? default : __ft5; var __has = __sj >= 0 && __fh5;
if (__sj >= 0 && __sampled)
{
for (var __q = 0; __q < __cnt + __smp; __q++)
{
var __sample = __q < __smp; var __i = __sample ? __copies[__q].Slot : __q - __smp;
var __pb = __sample ? __copies[__q].AsPlayback() : __run[__i];
if (__pb.Timeline == 0 || !Tl.KindScore.Listed(__pb.Flags)) continue;
var __vr = __kv->RowOf(__pb.Timeline, __pb.Tick);
if (__vr == null) continue;
if (!__sample) { if (__sj != 0 || __pb.Rate != 0) continue; }
else if (__copies[__q].Substep != __sj) continue;
if ((__pb.Flags & __PF.Paused) != 0) continue;
var __bk = forward ? (__pb.Flags & __PF.Reverse) != 0 : (__pb.Flags & __PF.Reverse) == 0;
if ((*(uint*)__vr >> __kv->Shift & (__bk ? 4u : 2u)) == 0) continue;
ref readonly var __sv = ref *(float*)(__vr + (__bk ? __kv->Back : __kv->Front));
if (__has) global::KindBench.K12.Combine(ref __total, in __sv);
else { __total = __sv; __has = true; }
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
if (__has) global::KindBench.K12.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K12.Apply(in __total, ref __c0[__e]);
}
if (__len != 0) __kt->Clear(__row);
}
}
if ((__kb6 >> __bit & 1) != 0)
{
if (!__sampled && (__ka6 >> __bit & 1) == 0) { if (__fh6) global::KindBench.K13.Apply(in __ft6, ref __c0[__e]); }
else
{
if ((__dnw >> __bit & 1) != 0) players.Settle(__e);
var __kt = __kt6; var __kv = __kv6; var __routes = __routes6; var __me = __me6; var __stride = __kt->Stride; var __len = (int)__kt->Length[__row]; byte* __data = __kt->Data(__row); var __pulses = 0;
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
var __sj = __batch.Substep; var __total = __sj < 0 ? default : __ft6; var __has = __sj >= 0 && __fh6;
if (__sj >= 0 && __sampled)
{
for (var __q = 0; __q < __cnt + __smp; __q++)
{
var __sample = __q < __smp; var __i = __sample ? __copies[__q].Slot : __q - __smp;
var __pb = __sample ? __copies[__q].AsPlayback() : __run[__i];
if (__pb.Timeline == 0 || !Tl.KindScore.Listed(__pb.Flags)) continue;
var __vr = __kv->RowOf(__pb.Timeline, __pb.Tick);
if (__vr == null) continue;
if (!__sample) { if (__sj != 0 || __pb.Rate != 0) continue; }
else if (__copies[__q].Substep != __sj) continue;
if ((__pb.Flags & __PF.Paused) != 0) continue;
var __bk = forward ? (__pb.Flags & __PF.Reverse) != 0 : (__pb.Flags & __PF.Reverse) == 0;
if ((*(uint*)__vr >> __kv->Shift & (__bk ? 4u : 2u)) == 0) continue;
ref readonly var __sv = ref *(float*)(__vr + (__bk ? __kv->Back : __kv->Front));
if (__has) global::KindBench.K13.Combine(ref __total, in __sv);
else { __total = __sv; __has = true; }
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
if (__has) global::KindBench.K13.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K13.Apply(in __total, ref __c0[__e]);
}
if (__len != 0) __kt->Clear(__row);
}
}
if ((__kb7 >> __bit & 1) != 0)
{
if (!__sampled && (__ka7 >> __bit & 1) == 0) { if (__fh7) global::KindBench.K14.Apply(in __ft7, ref __c0[__e]); }
else
{
if ((__dnw >> __bit & 1) != 0) players.Settle(__e);
var __kt = __kt7; var __kv = __kv7; var __routes = __routes7; var __me = __me7; var __stride = __kt->Stride; var __len = (int)__kt->Length[__row]; byte* __data = __kt->Data(__row); var __pulses = 0;
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
var __sj = __batch.Substep; var __total = __sj < 0 ? default : __ft7; var __has = __sj >= 0 && __fh7;
if (__sj >= 0 && __sampled)
{
for (var __q = 0; __q < __cnt + __smp; __q++)
{
var __sample = __q < __smp; var __i = __sample ? __copies[__q].Slot : __q - __smp;
var __pb = __sample ? __copies[__q].AsPlayback() : __run[__i];
if (__pb.Timeline == 0 || !Tl.KindScore.Listed(__pb.Flags)) continue;
var __vr = __kv->RowOf(__pb.Timeline, __pb.Tick);
if (__vr == null) continue;
if (!__sample) { if (__sj != 0 || __pb.Rate != 0) continue; }
else if (__copies[__q].Substep != __sj) continue;
if ((__pb.Flags & __PF.Paused) != 0) continue;
var __bk = forward ? (__pb.Flags & __PF.Reverse) != 0 : (__pb.Flags & __PF.Reverse) == 0;
if ((*(uint*)__vr >> __kv->Shift & (__bk ? 4u : 2u)) == 0) continue;
ref readonly var __sv = ref *(float*)(__vr + (__bk ? __kv->Back : __kv->Front));
if (__has) global::KindBench.K14.Combine(ref __total, in __sv);
else { __total = __sv; __has = true; }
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
if (__has) global::KindBench.K14.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K14.Apply(in __total, ref __c0[__e]);
}
if (__len != 0) __kt->Clear(__row);
}
}
if ((__kb8 >> __bit & 1) != 0)
{
if (!__sampled && (__ka8 >> __bit & 1) == 0) { if (__fh8) global::KindBench.K15.Apply(in __ft8, ref __c0[__e]); }
else
{
if ((__dnw >> __bit & 1) != 0) players.Settle(__e);
var __kt = __kt8; var __kv = __kv8; var __routes = __routes8; var __me = __me8; var __stride = __kt->Stride; var __len = (int)__kt->Length[__row]; byte* __data = __kt->Data(__row); var __pulses = 0;
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
var __sj = __batch.Substep; var __total = __sj < 0 ? default : __ft8; var __has = __sj >= 0 && __fh8;
if (__sj >= 0 && __sampled)
{
for (var __q = 0; __q < __cnt + __smp; __q++)
{
var __sample = __q < __smp; var __i = __sample ? __copies[__q].Slot : __q - __smp;
var __pb = __sample ? __copies[__q].AsPlayback() : __run[__i];
if (__pb.Timeline == 0 || !Tl.KindScore.Listed(__pb.Flags)) continue;
var __vr = __kv->RowOf(__pb.Timeline, __pb.Tick);
if (__vr == null) continue;
if (!__sample) { if (__sj != 0 || __pb.Rate != 0) continue; }
else if (__copies[__q].Substep != __sj) continue;
if ((__pb.Flags & __PF.Paused) != 0) continue;
var __bk = forward ? (__pb.Flags & __PF.Reverse) != 0 : (__pb.Flags & __PF.Reverse) == 0;
if ((*(uint*)__vr >> __kv->Shift & (__bk ? 4u : 2u)) == 0) continue;
ref readonly var __sv = ref *(float*)(__vr + (__bk ? __kv->Back : __kv->Front));
if (__has) global::KindBench.K15.Combine(ref __total, in __sv);
else { __total = __sv; __has = true; }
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
if (__has) global::KindBench.K15.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K15.Apply(in __total, ref __c0[__e]);
}
if (__len != 0) __kt->Clear(__row);
}
}
if ((__kb9 >> __bit & 1) != 0)
{
if (!__sampled && (__ka9 >> __bit & 1) == 0) { if (__fh9) global::KindBench.K16.Apply(in __ft9, ref __c0[__e]); }
else
{
if ((__dnw >> __bit & 1) != 0) players.Settle(__e);
var __kt = __kt9; var __kv = __kv9; var __routes = __routes9; var __me = __me9; var __stride = __kt->Stride; var __len = (int)__kt->Length[__row]; byte* __data = __kt->Data(__row); var __pulses = 0;
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
var __sj = __batch.Substep; var __total = __sj < 0 ? default : __ft9; var __has = __sj >= 0 && __fh9;
if (__sj >= 0 && __sampled)
{
for (var __q = 0; __q < __cnt + __smp; __q++)
{
var __sample = __q < __smp; var __i = __sample ? __copies[__q].Slot : __q - __smp;
var __pb = __sample ? __copies[__q].AsPlayback() : __run[__i];
if (__pb.Timeline == 0 || !Tl.KindScore.Listed(__pb.Flags)) continue;
var __vr = __kv->RowOf(__pb.Timeline, __pb.Tick);
if (__vr == null) continue;
if (!__sample) { if (__sj != 0 || __pb.Rate != 0) continue; }
else if (__copies[__q].Substep != __sj) continue;
if ((__pb.Flags & __PF.Paused) != 0) continue;
var __bk = forward ? (__pb.Flags & __PF.Reverse) != 0 : (__pb.Flags & __PF.Reverse) == 0;
if ((*(uint*)__vr >> __kv->Shift & (__bk ? 4u : 2u)) == 0) continue;
ref readonly var __sv = ref *(float*)(__vr + (__bk ? __kv->Back : __kv->Front));
if (__has) global::KindBench.K16.Combine(ref __total, in __sv);
else { __total = __sv; __has = true; }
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
if (__has) global::KindBench.K16.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K16.Apply(in __total, ref __c0[__e]);
}
if (__len != 0) __kt->Clear(__row);
}
}
if ((__kb10 >> __bit & 1) != 0)
{
if (!__sampled && (__ka10 >> __bit & 1) == 0) { if (__fh10) global::KindBench.K17.Apply(in __ft10, ref __c0[__e]); }
else
{
if ((__dnw >> __bit & 1) != 0) players.Settle(__e);
var __kt = __kt10; var __kv = __kv10; var __routes = __routes10; var __me = __me10; var __stride = __kt->Stride; var __len = (int)__kt->Length[__row]; byte* __data = __kt->Data(__row); var __pulses = 0;
var __deferred = __kt->Deferred[__row];
for (var __batch = new Tl.KindBatch(__deferred); __batch.Substep < __sk; __batch.Advance())
{
var __sj = __batch.Substep; var __total = __sj < 0 ? default : __ft10; var __has = __sj >= 0 && __fh10;
if (__sj >= 0 && __sampled)
{
for (var __q = 0; __q < __cnt + __smp; __q++)
{
var __sample = __q < __smp; var __i = __sample ? __copies[__q].Slot : __q - __smp;
var __pb = __sample ? __copies[__q].AsPlayback() : __run[__i];
if (__pb.Timeline == 0 || !Tl.KindScore.Listed(__pb.Flags)) continue;
var __vr = __kv->RowOf(__pb.Timeline, __pb.Tick);
if (__vr == null) continue;
if (!__sample) { if (__sj != 0 || __pb.Rate != 0) continue; }
else if (__copies[__q].Substep != __sj) continue;
if ((__pb.Flags & __PF.Paused) != 0) continue;
var __bk = forward ? (__pb.Flags & __PF.Reverse) != 0 : (__pb.Flags & __PF.Reverse) == 0;
if ((*(uint*)__vr >> __kv->Shift & (__bk ? 4u : 2u)) == 0) continue;
ref readonly var __sv = ref *(float*)(__vr + (__bk ? __kv->Back : __kv->Front));
if (__has) global::KindBench.K17.Combine(ref __total, in __sv);
else { __total = __sv; __has = true; }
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
if (__has) global::KindBench.K17.Combine(ref __total, in __v);
else { __total = __v; __has = true; }
}
if (__has) global::KindBench.K17.Apply(in __total, ref __c0[__e]);
}
if (__len != 0) __kt->Clear(__row);
}
}
}
}
return true;
}
[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
static ulong FusedSmall(ulong __bits, ulong __apply, int __base, ushort* __porg, int* __pcounts, nuint __pspe, ushort __clk, byte* __vdata, byte* __vhead, nuint __vstride, ulong __kb1, int __vb1, int __vf1, float* __dt1, ulong __kb2, int __vb2, int __vf2, float* __dt2, ulong __kb3, int __vb3, int __vf3, float* __dt3, ulong __kb4, int __vb4, int __vf4, float* __dt4, ulong __kb5, int __vb5, int __vf5, float* __dt5, ulong __kb6, int __vb6, int __vf6, float* __dt6, ulong __kb7, int __vb7, int __vf7, float* __dt7, ulong __kb8, int __vb8, int __vf8, float* __dt8, ulong __kb9, int __vb9, int __vf9, float* __dt9, ulong __kb10, int __vb10, int __vf10, float* __dt10, ulong* __dh, float* __c0, int* __c1)
{
var __vm1 = 1u << __vb1; var __vd1 = __vdata + __vf1;
var __vm2 = 1u << __vb2; var __vd2 = __vdata + __vf2;
var __vm3 = 1u << __vb3; var __vd3 = __vdata + __vf3;
var __vm4 = 1u << __vb4; var __vd4 = __vdata + __vf4;
var __vm5 = 1u << __vb5; var __vd5 = __vdata + __vf5;
var __vm6 = 1u << __vb6; var __vd6 = __vdata + __vf6;
var __vm7 = 1u << __vb7; var __vd7 = __vdata + __vf7;
var __vm8 = 1u << __vb8; var __vd8 = __vdata + __vf8;
var __vm9 = 1u << __vb9; var __vd9 = __vdata + __vf9;
var __vm10 = 1u << __vb10; var __vd10 = __vdata + __vf10;
var __hot = __bits & __apply & __kb1 & __kb2 & __kb3 & __kb4 & __kb5 & __kb6 & __kb7 & __kb8 & __kb9 & __kb10; __bits &= ~__hot;
for (; __hot != 0; __hot &= __hot - 1)
{
var __bit = __Store.TrailingZeros(__hot); var __e = __base + __bit; var __org = __porg + (nuint)__e * __pspe;
float __ft1; __ft1 = default; __ft1 = -0f; 
float __ft2; __ft2 = default; __ft2 = -0f; 
float __ft3; __ft3 = default; __ft3 = -0f; 
float __ft4; __ft4 = default; __ft4 = -0f; 
float __ft5; __ft5 = default; __ft5 = -0f; 
float __ft6; __ft6 = default; __ft6 = -0f; 
float __ft7; __ft7 = default; __ft7 = -0f; 
float __ft8; __ft8 = default; __ft8 = -0f; 
float __ft9; __ft9 = default; __ft9 = -0f; 
float __ft10; __ft10 = default; __ft10 = -0f; 
var __any = 0u;
switch (__pcounts[__e])
{
case 1:
{
var __ro = (nuint)(ushort)(__org[0] + __clk) * __vstride; var __m = *(uint*)(__vhead + __ro); __any |= __m;
{ var __rv1 = (float*)(__vd1 + __ro); __ft1 += (*__rv1); }
{ var __rv2 = (float*)(__vd2 + __ro); __ft2 += (*__rv2); }
{ var __rv3 = (float*)(__vd3 + __ro); __ft3 += (*__rv3); }
{ var __rv4 = (float*)(__vd4 + __ro); __ft4 += (*__rv4); }
{ var __rv5 = (float*)(__vd5 + __ro); __ft5 += (*__rv5); }
{ var __rv6 = (float*)(__vd6 + __ro); __ft6 += (*__rv6); }
{ var __rv7 = (float*)(__vd7 + __ro); __ft7 += (*__rv7); }
{ var __rv8 = (float*)(__vd8 + __ro); __ft8 += (*__rv8); }
{ var __rv9 = (float*)(__vd9 + __ro); __ft9 += (*__rv9); }
{ var __rv10 = (float*)(__vd10 + __ro); __ft10 += (*__rv10); }
}
break;
case 2:
{
var __ro = (nuint)(ushort)(__org[0] + __clk) * __vstride; var __m = *(uint*)(__vhead + __ro); __any |= __m;
{ var __rv1 = (float*)(__vd1 + __ro); __ft1 += (*__rv1); }
{ var __rv2 = (float*)(__vd2 + __ro); __ft2 += (*__rv2); }
{ var __rv3 = (float*)(__vd3 + __ro); __ft3 += (*__rv3); }
{ var __rv4 = (float*)(__vd4 + __ro); __ft4 += (*__rv4); }
{ var __rv5 = (float*)(__vd5 + __ro); __ft5 += (*__rv5); }
{ var __rv6 = (float*)(__vd6 + __ro); __ft6 += (*__rv6); }
{ var __rv7 = (float*)(__vd7 + __ro); __ft7 += (*__rv7); }
{ var __rv8 = (float*)(__vd8 + __ro); __ft8 += (*__rv8); }
{ var __rv9 = (float*)(__vd9 + __ro); __ft9 += (*__rv9); }
{ var __rv10 = (float*)(__vd10 + __ro); __ft10 += (*__rv10); }
}
{
var __ro = (nuint)(ushort)(__org[1] + __clk) * __vstride; var __m = *(uint*)(__vhead + __ro); __any |= __m;
{ var __rv1 = (float*)(__vd1 + __ro); __ft1 += (*__rv1); }
{ var __rv2 = (float*)(__vd2 + __ro); __ft2 += (*__rv2); }
{ var __rv3 = (float*)(__vd3 + __ro); __ft3 += (*__rv3); }
{ var __rv4 = (float*)(__vd4 + __ro); __ft4 += (*__rv4); }
{ var __rv5 = (float*)(__vd5 + __ro); __ft5 += (*__rv5); }
{ var __rv6 = (float*)(__vd6 + __ro); __ft6 += (*__rv6); }
{ var __rv7 = (float*)(__vd7 + __ro); __ft7 += (*__rv7); }
{ var __rv8 = (float*)(__vd8 + __ro); __ft8 += (*__rv8); }
{ var __rv9 = (float*)(__vd9 + __ro); __ft9 += (*__rv9); }
{ var __rv10 = (float*)(__vd10 + __ro); __ft10 += (*__rv10); }
}
break;
case 3:
{
var __ro = (nuint)(ushort)(__org[0] + __clk) * __vstride; var __m = *(uint*)(__vhead + __ro); __any |= __m;
{ var __rv1 = (float*)(__vd1 + __ro); __ft1 += (*__rv1); }
{ var __rv2 = (float*)(__vd2 + __ro); __ft2 += (*__rv2); }
{ var __rv3 = (float*)(__vd3 + __ro); __ft3 += (*__rv3); }
{ var __rv4 = (float*)(__vd4 + __ro); __ft4 += (*__rv4); }
{ var __rv5 = (float*)(__vd5 + __ro); __ft5 += (*__rv5); }
{ var __rv6 = (float*)(__vd6 + __ro); __ft6 += (*__rv6); }
{ var __rv7 = (float*)(__vd7 + __ro); __ft7 += (*__rv7); }
{ var __rv8 = (float*)(__vd8 + __ro); __ft8 += (*__rv8); }
{ var __rv9 = (float*)(__vd9 + __ro); __ft9 += (*__rv9); }
{ var __rv10 = (float*)(__vd10 + __ro); __ft10 += (*__rv10); }
}
{
var __ro = (nuint)(ushort)(__org[1] + __clk) * __vstride; var __m = *(uint*)(__vhead + __ro); __any |= __m;
{ var __rv1 = (float*)(__vd1 + __ro); __ft1 += (*__rv1); }
{ var __rv2 = (float*)(__vd2 + __ro); __ft2 += (*__rv2); }
{ var __rv3 = (float*)(__vd3 + __ro); __ft3 += (*__rv3); }
{ var __rv4 = (float*)(__vd4 + __ro); __ft4 += (*__rv4); }
{ var __rv5 = (float*)(__vd5 + __ro); __ft5 += (*__rv5); }
{ var __rv6 = (float*)(__vd6 + __ro); __ft6 += (*__rv6); }
{ var __rv7 = (float*)(__vd7 + __ro); __ft7 += (*__rv7); }
{ var __rv8 = (float*)(__vd8 + __ro); __ft8 += (*__rv8); }
{ var __rv9 = (float*)(__vd9 + __ro); __ft9 += (*__rv9); }
{ var __rv10 = (float*)(__vd10 + __ro); __ft10 += (*__rv10); }
}
{
var __ro = (nuint)(ushort)(__org[2] + __clk) * __vstride; var __m = *(uint*)(__vhead + __ro); __any |= __m;
{ var __rv1 = (float*)(__vd1 + __ro); __ft1 += (*__rv1); }
{ var __rv2 = (float*)(__vd2 + __ro); __ft2 += (*__rv2); }
{ var __rv3 = (float*)(__vd3 + __ro); __ft3 += (*__rv3); }
{ var __rv4 = (float*)(__vd4 + __ro); __ft4 += (*__rv4); }
{ var __rv5 = (float*)(__vd5 + __ro); __ft5 += (*__rv5); }
{ var __rv6 = (float*)(__vd6 + __ro); __ft6 += (*__rv6); }
{ var __rv7 = (float*)(__vd7 + __ro); __ft7 += (*__rv7); }
{ var __rv8 = (float*)(__vd8 + __ro); __ft8 += (*__rv8); }
{ var __rv9 = (float*)(__vd9 + __ro); __ft9 += (*__rv9); }
{ var __rv10 = (float*)(__vd10 + __ro); __ft10 += (*__rv10); }
}
break;
case 4:
{
var __ro = (nuint)(ushort)(__org[0] + __clk) * __vstride; var __m = *(uint*)(__vhead + __ro); __any |= __m;
{ var __rv1 = (float*)(__vd1 + __ro); __ft1 += (*__rv1); }
{ var __rv2 = (float*)(__vd2 + __ro); __ft2 += (*__rv2); }
{ var __rv3 = (float*)(__vd3 + __ro); __ft3 += (*__rv3); }
{ var __rv4 = (float*)(__vd4 + __ro); __ft4 += (*__rv4); }
{ var __rv5 = (float*)(__vd5 + __ro); __ft5 += (*__rv5); }
{ var __rv6 = (float*)(__vd6 + __ro); __ft6 += (*__rv6); }
{ var __rv7 = (float*)(__vd7 + __ro); __ft7 += (*__rv7); }
{ var __rv8 = (float*)(__vd8 + __ro); __ft8 += (*__rv8); }
{ var __rv9 = (float*)(__vd9 + __ro); __ft9 += (*__rv9); }
{ var __rv10 = (float*)(__vd10 + __ro); __ft10 += (*__rv10); }
}
{
var __ro = (nuint)(ushort)(__org[1] + __clk) * __vstride; var __m = *(uint*)(__vhead + __ro); __any |= __m;
{ var __rv1 = (float*)(__vd1 + __ro); __ft1 += (*__rv1); }
{ var __rv2 = (float*)(__vd2 + __ro); __ft2 += (*__rv2); }
{ var __rv3 = (float*)(__vd3 + __ro); __ft3 += (*__rv3); }
{ var __rv4 = (float*)(__vd4 + __ro); __ft4 += (*__rv4); }
{ var __rv5 = (float*)(__vd5 + __ro); __ft5 += (*__rv5); }
{ var __rv6 = (float*)(__vd6 + __ro); __ft6 += (*__rv6); }
{ var __rv7 = (float*)(__vd7 + __ro); __ft7 += (*__rv7); }
{ var __rv8 = (float*)(__vd8 + __ro); __ft8 += (*__rv8); }
{ var __rv9 = (float*)(__vd9 + __ro); __ft9 += (*__rv9); }
{ var __rv10 = (float*)(__vd10 + __ro); __ft10 += (*__rv10); }
}
{
var __ro = (nuint)(ushort)(__org[2] + __clk) * __vstride; var __m = *(uint*)(__vhead + __ro); __any |= __m;
{ var __rv1 = (float*)(__vd1 + __ro); __ft1 += (*__rv1); }
{ var __rv2 = (float*)(__vd2 + __ro); __ft2 += (*__rv2); }
{ var __rv3 = (float*)(__vd3 + __ro); __ft3 += (*__rv3); }
{ var __rv4 = (float*)(__vd4 + __ro); __ft4 += (*__rv4); }
{ var __rv5 = (float*)(__vd5 + __ro); __ft5 += (*__rv5); }
{ var __rv6 = (float*)(__vd6 + __ro); __ft6 += (*__rv6); }
{ var __rv7 = (float*)(__vd7 + __ro); __ft7 += (*__rv7); }
{ var __rv8 = (float*)(__vd8 + __ro); __ft8 += (*__rv8); }
{ var __rv9 = (float*)(__vd9 + __ro); __ft9 += (*__rv9); }
{ var __rv10 = (float*)(__vd10 + __ro); __ft10 += (*__rv10); }
}
{
var __ro = (nuint)(ushort)(__org[3] + __clk) * __vstride; var __m = *(uint*)(__vhead + __ro); __any |= __m;
{ var __rv1 = (float*)(__vd1 + __ro); __ft1 += (*__rv1); }
{ var __rv2 = (float*)(__vd2 + __ro); __ft2 += (*__rv2); }
{ var __rv3 = (float*)(__vd3 + __ro); __ft3 += (*__rv3); }
{ var __rv4 = (float*)(__vd4 + __ro); __ft4 += (*__rv4); }
{ var __rv5 = (float*)(__vd5 + __ro); __ft5 += (*__rv5); }
{ var __rv6 = (float*)(__vd6 + __ro); __ft6 += (*__rv6); }
{ var __rv7 = (float*)(__vd7 + __ro); __ft7 += (*__rv7); }
{ var __rv8 = (float*)(__vd8 + __ro); __ft8 += (*__rv8); }
{ var __rv9 = (float*)(__vd9 + __ro); __ft9 += (*__rv9); }
{ var __rv10 = (float*)(__vd10 + __ro); __ft10 += (*__rv10); }
}
break;
default:
__bits |= 1ul << __bit;
continue;
}
var __fh1 = (__any & __vm1) != 0;
var __fh2 = (__any & __vm2) != 0;
var __fh3 = (__any & __vm3) != 0;
var __fh4 = (__any & __vm4) != 0;
var __fh5 = (__any & __vm5) != 0;
var __fh6 = (__any & __vm6) != 0;
var __fh7 = (__any & __vm7) != 0;
var __fh8 = (__any & __vm8) != 0;
var __fh9 = (__any & __vm9) != 0;
var __fh10 = (__any & __vm10) != 0;
if (__fh1) global::KindBench.K0.Apply(in __ft1, ref __c0[__e]);
if (__fh2) global::KindBench.K1.Apply(in __ft2, ref __c0[__e]);
if (__fh3) global::KindBench.K10.Apply(in __ft3, ref __c0[__e]);
if (__fh4) global::KindBench.K11.Apply(in __ft4, ref __c0[__e]);
if (__fh5) global::KindBench.K12.Apply(in __ft5, ref __c0[__e]);
if (__fh6) global::KindBench.K13.Apply(in __ft6, ref __c0[__e]);
if (__fh7) global::KindBench.K14.Apply(in __ft7, ref __c0[__e]);
if (__fh8) global::KindBench.K15.Apply(in __ft8, ref __c0[__e]);
if (__fh9) global::KindBench.K16.Apply(in __ft9, ref __c0[__e]);
if (__fh10) global::KindBench.K17.Apply(in __ft10, ref __c0[__e]);
}
return __bits;
}
[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
static void FusedDense(ushort* __pborg, Tl.Playback* __pslots, ulong __spw, ulong __bits, ulong __apply, int __base, ushort* __porg, int* __pcounts, nuint __pspe, ushort __clk, byte* __vdata, byte* __vhead, nuint __vstride, ulong __kb1, int __vb1, int __vf1, float* __dt1, ulong __kb2, int __vb2, int __vf2, float* __dt2, ulong __kb3, int __vb3, int __vf3, float* __dt3, ulong __kb4, int __vb4, int __vf4, float* __dt4, ulong __kb5, int __vb5, int __vf5, float* __dt5, ulong __kb6, int __vb6, int __vf6, float* __dt6, ulong __kb7, int __vb7, int __vf7, float* __dt7, ulong __kb8, int __vb8, int __vf8, float* __dt8, ulong __kb9, int __vb9, int __vf9, float* __dt9, ulong __kb10, int __vb10, int __vf10, float* __dt10, ulong* __dh, float* __c0, int* __c1)
{
var __vm1 = 1u << __vb1; var __vd1 = __vdata + __vf1;
var __vm2 = 1u << __vb2; var __vd2 = __vdata + __vf2;
var __vm3 = 1u << __vb3; var __vd3 = __vdata + __vf3;
var __vm4 = 1u << __vb4; var __vd4 = __vdata + __vf4;
var __vm5 = 1u << __vb5; var __vd5 = __vdata + __vf5;
var __vm6 = 1u << __vb6; var __vd6 = __vdata + __vf6;
var __vm7 = 1u << __vb7; var __vd7 = __vdata + __vf7;
var __vm8 = 1u << __vb8; var __vd8 = __vdata + __vf8;
var __vm9 = 1u << __vb9; var __vd9 = __vdata + __vf9;
var __vm10 = 1u << __vb10; var __vd10 = __vdata + __vf10;
for (; __bits != 0; __bits &= __bits - 1)
{
var __bit = __Store.TrailingZeros(__bits); var __e = __base + __bit;
var __org = (__spw >> __bit & 1) == 0 ? __porg + (nuint)__e * __pspe : __pborg + *(int*)(__pslots + (nuint)__e * __pspe);
float __ft1; __ft1 = default; __ft1 = -0f; 
float __ft2; __ft2 = default; __ft2 = -0f; 
float __ft3; __ft3 = default; __ft3 = -0f; 
float __ft4; __ft4 = default; __ft4 = -0f; 
float __ft5; __ft5 = default; __ft5 = -0f; 
float __ft6; __ft6 = default; __ft6 = -0f; 
float __ft7; __ft7 = default; __ft7 = -0f; 
float __ft8; __ft8 = default; __ft8 = -0f; 
float __ft9; __ft9 = default; __ft9 = -0f; 
float __ft10; __ft10 = default; __ft10 = -0f; 
var __any = 0u;
for (nint __i = 0, __cnt = __pcounts[__e]; __i < __cnt; __i++)
{
var __ro = (nuint)(ushort)(__org[__i] + __clk) * __vstride; var __m = *(uint*)(__vhead + __ro); __any |= __m;
{ var __rv1 = (float*)(__vd1 + __ro); __ft1 += (*__rv1); }
{ var __rv2 = (float*)(__vd2 + __ro); __ft2 += (*__rv2); }
{ var __rv3 = (float*)(__vd3 + __ro); __ft3 += (*__rv3); }
{ var __rv4 = (float*)(__vd4 + __ro); __ft4 += (*__rv4); }
{ var __rv5 = (float*)(__vd5 + __ro); __ft5 += (*__rv5); }
{ var __rv6 = (float*)(__vd6 + __ro); __ft6 += (*__rv6); }
{ var __rv7 = (float*)(__vd7 + __ro); __ft7 += (*__rv7); }
{ var __rv8 = (float*)(__vd8 + __ro); __ft8 += (*__rv8); }
{ var __rv9 = (float*)(__vd9 + __ro); __ft9 += (*__rv9); }
{ var __rv10 = (float*)(__vd10 + __ro); __ft10 += (*__rv10); }
}
var __fh1 = (__any & __vm1) != 0;
var __fh2 = (__any & __vm2) != 0;
var __fh3 = (__any & __vm3) != 0;
var __fh4 = (__any & __vm4) != 0;
var __fh5 = (__any & __vm5) != 0;
var __fh6 = (__any & __vm6) != 0;
var __fh7 = (__any & __vm7) != 0;
var __fh8 = (__any & __vm8) != 0;
var __fh9 = (__any & __vm9) != 0;
var __fh10 = (__any & __vm10) != 0;
if ((__apply >> __bit & 1) != 0)
{
if ((__kb1 >> __bit & 1) != 0 && __fh1) global::KindBench.K0.Apply(in __ft1, ref __c0[__e]);
if ((__kb2 >> __bit & 1) != 0 && __fh2) global::KindBench.K1.Apply(in __ft2, ref __c0[__e]);
if ((__kb3 >> __bit & 1) != 0 && __fh3) global::KindBench.K10.Apply(in __ft3, ref __c0[__e]);
if ((__kb4 >> __bit & 1) != 0 && __fh4) global::KindBench.K11.Apply(in __ft4, ref __c0[__e]);
if ((__kb5 >> __bit & 1) != 0 && __fh5) global::KindBench.K12.Apply(in __ft5, ref __c0[__e]);
if ((__kb6 >> __bit & 1) != 0 && __fh6) global::KindBench.K13.Apply(in __ft6, ref __c0[__e]);
if ((__kb7 >> __bit & 1) != 0 && __fh7) global::KindBench.K14.Apply(in __ft7, ref __c0[__e]);
if ((__kb8 >> __bit & 1) != 0 && __fh8) global::KindBench.K15.Apply(in __ft8, ref __c0[__e]);
if ((__kb9 >> __bit & 1) != 0 && __fh9) global::KindBench.K16.Apply(in __ft9, ref __c0[__e]);
if ((__kb10 >> __bit & 1) != 0 && __fh10) global::KindBench.K17.Apply(in __ft10, ref __c0[__e]);
continue;
}
__dt1[__bit] = __ft1; if (__fh1) __dh[0] |= 1ul << __bit;
__dt2[__bit] = __ft2; if (__fh2) __dh[1] |= 1ul << __bit;
__dt3[__bit] = __ft3; if (__fh3) __dh[2] |= 1ul << __bit;
__dt4[__bit] = __ft4; if (__fh4) __dh[3] |= 1ul << __bit;
__dt5[__bit] = __ft5; if (__fh5) __dh[4] |= 1ul << __bit;
__dt6[__bit] = __ft6; if (__fh6) __dh[5] |= 1ul << __bit;
__dt7[__bit] = __ft7; if (__fh7) __dh[6] |= 1ul << __bit;
__dt8[__bit] = __ft8; if (__fh8) __dh[7] |= 1ul << __bit;
__dt9[__bit] = __ft9; if (__fh9) __dh[8] |= 1ul << __bit;
__dt10[__bit] = __ft10; if (__fh10) __dh[9] |= 1ul << __bit;
}
}
}
}
namespace KindBench
{
partial struct KSys
{
public unsafe void Run(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward = true)
{
if (world is null) throw new System.ArgumentNullException(nameof(world));
if (players is null) throw new System.ArgumentNullException(nameof(players));
players.Kinds?.Sync(world);
var __bind = players.Kinds; if (__bind != null) { if (this.Fx.IsEmpty) this.Fx = __bind.Column<float>(); if (this.Hp.IsEmpty) this.Hp = __bind.Column<int>(); }
int __len = players.EntityCapacity;
__len = this.Fx.Length;
if (this.Hp.Length != __len) throw new System.ArgumentException("global::KindBench.KSys: column Hp lengths differ.");
if (__len > players.EntityCapacity) throw new System.ArgumentException("global::KindBench.KSys: column length exceeds table capacity.");
fixed (float* __p0 = this.Fx)
{
fixed (int* __p1 = this.Hp)
{
TlSystems.TlSystem_KindBench_global__KindBench_KSys.Run(world, players, forward, __p0, __p1, __len);
}
}
}
unsafe struct __PS { public System.IntPtr __w; public System.IntPtr __p;
public float* __c0;
public int* __c1;
public int __n; public int __forward;
}
static unsafe void __PChunk(void* __p, int __fw, int __ew, int __chunk) { var __s = (__PS*)__p; var world = (Tl.TimelineWorld)Tl.TlWorkers.Target(__s->__w); var players = (Tl.PlaybackTable)Tl.TlWorkers.Target(__s->__p); var forward = __s->__forward != 0;
var __ks = players.Kinds; if (__ks != null) TlSystems.TlSystem_KindBench_global__KindBench_KSys.Kinds(world, players, __ks, forward, __s->__c0, __s->__c1, __s->__n, __fw, __ew);
}
public unsafe void Run(Tl.TimelineWorld world, Tl.PlaybackTable players, bool forward, Tl.TlWorkers workers)
{
if (world is null) throw new System.ArgumentNullException(nameof(world)); if (players is null) throw new System.ArgumentNullException(nameof(players)); if (workers is null) throw new System.ArgumentNullException(nameof(workers));
players.Kinds?.Sync(world);
var __bind = players.Kinds; if (__bind != null) { if (this.Fx.IsEmpty) this.Fx = __bind.Column<float>(); if (this.Hp.IsEmpty) this.Hp = __bind.Column<int>(); }
int __len = players.EntityCapacity;
__len = this.Fx.Length;
if (this.Hp.Length != __len) throw new System.ArgumentException("global::KindBench.KSys: column Hp lengths differ.");
if (__len > players.EntityCapacity) throw new System.ArgumentException("global::KindBench.KSys: column length exceeds table capacity.");
fixed (float* __p0 = this.Fx)
{
fixed (int* __p1 = this.Hp)
{
if (workers.WorkerCount == 1) { TlSystems.TlSystem_KindBench_global__KindBench_KSys.Run(world, players, forward, __p0, __p1, __len); return; }
var __words = players.PlayingWords; var __chunks = System.Math.Min(workers.WorkerCount * 8, __words); if (__chunks <= 0) return; var __ends = stackalloc int[__chunks]; Tl.TlWorkers.Split(players.SystemPlaying, __words, __ends, __chunks);
var __st = new __PS { __c0 = __p0, __c1 = __p1, __n = __len, __forward = forward ? 1 : 0 };
var __wh = Tl.TlWorkers.Pin(world); var __ph = Tl.TlWorkers.Pin(players); __st.__w = __wh; __st.__p = __ph; try { workers.Run(&__PChunk, &__st, __ends, __chunks); } finally { Tl.TlWorkers.Free(__wh); Tl.TlWorkers.Free(__ph); }
if (players.Kinds != null)
{
players.Kinds.ClearPulseHits(players.Kinds.IndexOf("KindBench.Dmg"), __len);
}
}
}
}
}
}
