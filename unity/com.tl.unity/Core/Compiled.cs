using System.ComponentModel;

namespace Tl;

public interface ITrack<TTrack, TClip>
    where TTrack : unmanaged
    where TClip : unmanaged;


public interface IHostedConsumer;

[method: EditorBrowsable(EditorBrowsableState.Never)]
public readonly struct Frame<TTrack, TClip>(in TTrack track, in TClip clip, ushort timelineTick, ushort clipLength, ushort withinClip, ushort trackIndex, FrameFlags flags)
    where TTrack : unmanaged
    where TClip : unmanaged
{
    public readonly TTrack Track = track;
    public readonly TClip Clip = clip;
    public ushort TimelineTick { get; } = timelineTick;
    public ushort Tick => TimelineTick;
    public ushort ClipLength { get; } = clipLength;
    public ushort WithinClip { get; } = withinClip;
    public ushort TrackIndex { get; } = trackIndex;
    public FrameFlags Flags { get; } = flags;
    public int Direction => Has(FrameFlags.Reverse) ? -1 : 1;
    public bool IsBackward => Has(FrameFlags.Reverse);
    public bool Has(FrameFlags flags) => (Flags & flags) == flags;
}
