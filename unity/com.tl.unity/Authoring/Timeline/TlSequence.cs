using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.Timeline;

namespace Tl.Unity
{
    internal sealed class TlSequence
    {
        readonly struct Window
        {
            public readonly int Start, End;
            public readonly int GroupStart, GroupEnd;
            public readonly byte[] Bytes;
            public readonly TlBinding Target;

            public Window(in Window original, int start, int end)
            {
                this = original;
                GroupStart = start;
                GroupEnd = end;
            }

            public Window(TlClipData data, int start, int end, TlBinding[] targets)
            {
                Start = GroupStart = start;
                End = GroupEnd = end;
                if (data == null)
                    throw new InvalidOperationException("Tl: restore the missing clip or marker data.");
                Target = Array.Find(targets, item => item != null && item.ValueType == data.ClipType);
                if (Target == null)
                    throw new InvalidOperationException($"Tl: bind a TlBinding<{data.ClipType.Name}> on Tl Director. ECS components and bakers require the Entities host.");
                Bytes = new byte[data.ClipSize];
                data.WriteClip(Bytes, 0);
            }
        }

        readonly List<Window[]> tracks = new List<Window[]>();
        readonly List<Window> markers = new List<Window>();
        readonly TlBinding[] targets;
        global::Tl.LibraryTimeline definition;
        global::Tl.Playback playback;
        public int Tick { get; private set; } = -1;

        static int Ticks(double seconds) => (int)Math.Round(Math.Max(0, seconds) * 60);

        public TlSequence(TimelineAsset timeline, TlBinding[] bindings)
        {
            var duration = Math.Max(1, Ticks(timeline.duration));
            if (timeline.markerTrack != null)
                AddMarkers(timeline.markerTrack);
            foreach (var output in timeline.GetOutputTracks())
            {
                if (output.mutedInHierarchy || output == timeline.markerTrack)
                    continue;
                AddMarkers(output);
                if (!(output is TlTrack track))
                    continue;
                var windows = new List<Window>();
                foreach (var clip in track.GetClips().OrderBy(item => item.start))
                {
                    var start = Ticks(clip.start);
                    var end = Math.Max(start + 1, Ticks(clip.end));
                    var data = (clip.asset as TlClip)?.Data;
                    if (track.Template == null || data == null || data.ClipType != track.Template.ClipType)
                        throw new InvalidOperationException($"Tl: restore the clip type on {track.name} at tick {start}.");
                    windows.Add(new Window(data, start, end, bindings));
                    duration = Math.Max(duration, end);
                }
                for (var first = 0; first < windows.Count;)
                {
                    var after = first + 1;
                    var limit = windows[first].End;
                    while (after < windows.Count && windows[after].Start < limit)
                    {
                        limit = Math.Max(limit, windows[after].End);
                        after++;
                    }
                    var origin = windows[first].Start;
                    while (first < after)
                    {
                        windows[first] = new Window(windows[first], origin, limit);
                        first++;
                    }
                }
                tracks.Add(windows.ToArray());
            }
            markers = markers.OrderBy(item => item.Start).ToList();
            if (duration > ushort.MaxValue)
                throw new InvalidOperationException("Tl: split the timeline at 65535 ticks.");
            definition.Duration = (uint)duration;
            definition.Id = 1;
            targets = tracks.SelectMany(track => track).Concat(markers).Select(item => item.Target).Distinct().ToArray();

            void AddMarkers(TrackAsset track)
            {
                foreach (var item in track.GetMarkers())
                {
                    if (item is TlTimelineSettings settings)
                    {
                        definition.Loop = (byte)(settings.End == TlEnd.Loop ? 1 : 0);
                        definition.Hold = (byte)(settings.End == TlEnd.Hold ? 1 : 0);
                    }
                    if (item is TlMarker marker)
                    {
                        var tick = Ticks(marker.time);
                        markers.Add(new Window(marker.Data, tick, tick + 1, bindings));
                        duration = Math.Max(duration, tick + 1);
                    }
                }
            }
        }

        public void Reset()
        {
            Tick = -1;
            foreach (var target in targets)
                if (target != null && target.isActiveAndEnabled)
                    target.ResetState();
        }

        public unsafe void Evaluate(double seconds, bool wrapped, TlDirector owner, int token)
        {
            var goal = (int)Math.Min(definition.Duration - 1, Ticks(seconds));
            if (wrapped || goal < Tick)
                Reset();
            fixed (global::Tl.LibraryTimeline* timeline = &definition)
            {
                while (Tick < goal && owner.Active(token))
                {
                    if (Tick < 0)
                        playback = new global::Tl.Playback { Timeline = 1 };
                    else if (global::Tl.PlaybackRules.Advance(ref playback, timeline, 1, true) != global::Tl.AdvanceResult.Kept)
                        return;
                    Tick = playback.Tick;
                    foreach (var track in tracks)
                    {
                        Sample(track, Tick);
                        if (!owner.Active(token)) return;
                    }
                    foreach (var marker in markers)
                    {
                        if (marker.Start > Tick) break;
                        if (marker.Start == Tick && marker.Target != null && marker.Target.isActiveAndEnabled)
                            marker.Target.Sample(marker.Bytes, null, 0, Tick, 0, 1);
                        if (!owner.Active(token)) return;
                    }
                }
            }
        }

        static void Sample(Window[] track, int tick)
        {
            for (var i = 0; i < track.Length; i++)
            {
                ref readonly var clip = ref track[i];
                if (clip.Start > tick) break;
                if (tick >= clip.End) continue;
                if (clip.Target == null || !clip.Target.isActiveAndEnabled) return;
                byte[] next = null;
                var factor = 0f;
                if (i + 1 < track.Length && track[i + 1].Start <= tick)
                {
                    ref readonly var other = ref track[i + 1];
                    var span = Math.Min(clip.End, other.End) - other.Start;
                    if (tick < other.End)
                    {
                        next = other.Bytes;
                        factor = span <= 1 ? 0.5f : (tick - other.Start) / (float)(span - 1);
                    }
                }
                clip.Target.Sample(clip.Bytes, next, factor, tick, tick - clip.GroupStart, clip.GroupEnd - clip.GroupStart);
                return;
            }
        }
    }
}
