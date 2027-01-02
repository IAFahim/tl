using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.ExceptionServices;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Tl.Unity
{
    internal sealed class TlSequence
    {
        sealed class Visual
        {
            public readonly PresentationClock Clock;
            public readonly ITlPresentationSampler Sampler;
            public PresentationTime Time;
            public int Epoch;

            public Visual(PresentationClock clock, ITlPresentationSampler sampler)
            {
                Clock = clock;
                Sampler = sampler;
            }
        }

        readonly struct Window
        {
            public readonly int Start, End;
            public readonly byte[] Bytes;
            public readonly TlBinding Target;
            public readonly Visual View;

            public Window(TlClipData data, int start, int end, TlBinding[] targets, PresentationClock clock = PresentationClock.Logical)
            {
                Start = start;
                End = end;
                if (data == null)
                    throw new InvalidOperationException("Tl: restore the missing clip or marker data.");
                var chains = new List<TlClipChain>();
                data.Chains(chains);
                if (chains.Count != 0)
                    throw new InvalidOperationException($"Tl: parameter {chains[0].Param} on {data.ClipType.Name} requires Entities. Use a literal value for GameObject playback.");
                foreach (var field in data.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public))
                    if (field.FieldType == typeof(TimelineAsset) && field.GetValue(data) is TimelineAsset timeline && timeline != null)
                        throw new InvalidOperationException($"Tl: {data.ClipType.Name}.{field.Name} references a baked timeline. Clear the reference or use Entities.");
                Target = Array.Find(targets, item => item != null && item.ValueType == data.ClipType);
                if (Target == null)
                    throw new InvalidOperationException($"Tl: bind a TlBinding<{data.ClipType.Name}> on Tl Director. ECS components and bakers require the Entities host.");
                View = clock != PresentationClock.Logical && Target is ITlPresentationSampler sampler
                    ? new Visual(clock, sampler) : null;
                Bytes = new byte[data.ClipSize];
                data.WriteClip(Bytes, 0);
            }
        }

        sealed class Track
        {
            public readonly Window[] Clips;
            public int Cursor;
            public int First = -1;
            public int Second = -1;

            public Track(Window[] clips)
            {
                Clips = clips;
                var firstEnd = 0;
                var secondEnd = 0;
                var previous = -1;
                foreach (var clip in clips)
                {
                    if (previous == clip.Start || clip.Start < secondEnd)
                        throw new InvalidOperationException($"Tl: use distinct start ticks and at most two overlapping clips at tick {clip.Start}.");
                    previous = clip.Start;
                    secondEnd = Math.Min(firstEnd, clip.End);
                    firstEnd = Math.Max(firstEnd, clip.End);
                }
            }

            public void Reset()
            {
                Cursor = 0;
                First = Second = -1;
            }
        }

        readonly List<Track> tracks = new List<Track>();
        readonly List<(int Tick, int Index)> starts = new List<(int, int)>();
        readonly List<int> active;
        readonly TlVisibility visibility;
        internal readonly bool HasPresentation;
        int epoch;
        int startCursor;
        int markerCursor;
        int releaseCursor = int.MaxValue;
        int rollbackCursor;
        CallbackFailures releaseFailures;
        readonly List<Window> markers = new List<Window>();
        readonly TlBinding[] targets;
        readonly List<TickGroup> tickGroups;

        struct CallbackFailures
        {
            Exception first;
            List<Exception> failures;
            Exception reported;

            internal void Add(Exception failure)
            {
                if (ReferenceEquals(failure, reported)) return;
                if (first == null)
                    first = failure;
                else
                    (failures ??= new List<Exception> { first }).Add(failure);
                reported = null;
            }

            internal Exception Error(Exception original = null)
            {
                if (first == null) return original;
                if (original == null)
                    return reported ??= failures == null ? first : new AggregateException(failures);
                if (failures == null) return new AggregateException(original, first);
                var combined = new List<Exception>(failures.Count + 1) { original };
                combined.AddRange(failures);
                return new AggregateException(combined);
            }
        }

        sealed class TickGroup
        {
            internal readonly List<TlBinding> Inputs = new List<TlBinding>();
            internal ITlTickEnd Host;

            internal bool Alive => Host != null && !(Host is UnityEngine.Object instance && instance == null);

            internal bool Listening()
            {
                if (!Alive || Host is UnityEngine.Behaviour behaviour && !behaviour.isActiveAndEnabled)
                    return false;
                foreach (var input in Inputs)
                    if (input != null && input.isActiveAndEnabled)
                        return true;
                return false;
            }
        }

        global::Tl.LibraryTimeline definition;
        global::Tl.Playback playback;
        public int Tick { get; private set; } = -1;

        internal readonly uint Rate;

#if UNITY_EDITOR
        internal readonly bool Preview;
        readonly TimelineAsset.DurationMode durationMode;
        readonly double fixedDuration;
        readonly double displayRate;
        readonly TrackAsset previewMarkerTrack;
        readonly bool previewMarkerMuted;
        readonly (TrackAsset Track, int Count)[] markerSources;
        readonly (TlMarker Marker, double Time)[] markerTimes;
        readonly (TlTimelineSettings Marker, TlEnd End, int Channel, TimelineAsset Next)[] settingsValues;

        internal bool GraphChanged(TimelineAsset timeline) =>
            durationMode != timeline.durationMode || fixedDuration != timeline.fixedDuration ||
            displayRate != timeline.editorSettings.frameRate;

        internal bool NeedsRebuild(TimelineAsset timeline, bool graphChecked)
        {
            if (Rate != TlPreviewHook.AuthoringRate || !graphChecked && GraphChanged(timeline))
                return true;
            var markerTrack = timeline.markerTrack;
            if (markerTrack != previewMarkerTrack || markerTrack != null && markerTrack.mutedInHierarchy != previewMarkerMuted)
                return true;
            foreach (var source in markerSources)
                if (source.Track == null || source.Track.GetMarkerCount() != source.Count)
                    return true;
            foreach (var item in markerTimes)
                if (item.Marker == null || item.Marker.time != item.Time)
                    return true;
            if (settingsValues != null)
                foreach (var item in settingsValues)
                    if (item.Marker == null || item.Marker.End != item.End ||
                        item.Marker.Channel != item.Channel || item.Marker.Next != item.Next)
                        return true;
            return false;
        }
#endif

        internal static uint StoredRate(TimelineAsset timeline)
        {
            foreach (var output in timeline.GetOutputTracks())
                if (output is TlTrack track)
                    return track.bakedRate;
            if (timeline.markerTrack != null)
                foreach (var item in timeline.markerTrack.GetMarkers())
                    if (item is TlMarker marker)
                        return marker.bakedRate;
            foreach (var output in timeline.GetOutputTracks())
                foreach (var item in output.GetMarkers())
                    if (item is TlMarker marker)
                        return marker.bakedRate;
            return 60;
        }

        int Ticks(double seconds) => (int)Math.Round(Math.Max(0, seconds) * Rate);

        public TlSequence(TimelineAsset timeline, TlBinding[] bindings, PlayableDirector director)
        {
            var markerTrack = timeline.markerTrack;
            var markerMuted = markerTrack != null && markerTrack.mutedInHierarchy;
#if UNITY_EDITOR
            Preview = !UnityEngine.Application.isPlaying;
            Rate = Preview ? TlPreviewHook.AuthoringRate : StoredRate(timeline);
            var sources = new List<(TrackAsset, int)>();
            var times = new List<(TlMarker, double)>();
            List<(TlTimelineSettings, TlEnd, int, TimelineAsset)> settingsSnapshots = null;
            durationMode = timeline.durationMode;
            fixedDuration = timeline.fixedDuration;
            displayRate = timeline.editorSettings.frameRate;
            previewMarkerTrack = markerTrack;
            previewMarkerMuted = markerMuted;
#else
            Rate = StoredRate(timeline);
#endif
            var duration = Math.Max(1, Ticks(timeline.duration));
            var fixedLength = timeline.durationMode == TimelineAsset.DurationMode.FixedLength;
            if (markerTrack != null)
                AddMarkers(markerTrack, bindings, markerMuted);
            foreach (var output in timeline.GetOutputTracks())
            {
                if (output.mutedInHierarchy || output == markerTrack)
                    continue;
                var actor = output is TlTrack bound ? TlTrack.TargetOf(director, bound) : director.gameObject;
                if (actor == null)
                {
                    if (output is TlTrack { Pick: { } }) continue;
                    UnityEngine.Debug.LogWarning($"Tl: assign an active Target on {output.name}. Its clips and markers are skipped.", director);
                    continue;
                }
                var visible = output is TlTrack visibilityTrack && visibilityTrack.Template?.ClipType == typeof(Visible);
                var explicitTarget = output is TlTrack named && named.NamesItsActor(director);
                var receivers = explicitTarget ? actor.GetComponents<TlBinding>() : bindings;
                if (!visible && explicitTarget && output is TlTrack authored && authored.Template != null && authored.hasClips &&
                    !Array.Exists(receivers, receiver => receiver != null && receiver.ValueType == authored.Template.ClipType))
                {
                    UnityEngine.Debug.LogWarning($"Tl: {output.name} needs a TlBinding<{authored.Template.ClipType.Name}> on {actor.name}. This track is skipped.", director);
                    continue;
                }
                AddMarkers(output, receivers);
                if (!(output is TlTrack track))
                    continue;
                var windows = new List<Window>();
                foreach (var clip in track.GetClips().OrderBy(item => item.start))
                {
                    var start = Ticks(clip.start);
                    if (fixedLength && start >= duration)
                        continue;
                    var end = Math.Max(start + 1, Ticks(clip.end));
                    var data = (clip.asset as TlClip)?.Data;
                    if (track.Template == null || data == null || data.ClipType != track.Template.ClipType)
                        throw new InvalidOperationException($"Tl: restore the clip type on {track.name} at tick {start}.");
                    if (data is global::Tl.Generated.Tl_Unity_Visible_TlData show)
                    {
                        visibility ??= new TlVisibility();
                        visibility.Add(actor, show.TargetOnly, start, end);
                    }
                    else
                    {
                        var window = new Window(data, start, end, receivers, ((TlClip)clip.asset).Clock);
                        windows.Add(window);
                        HasPresentation |= window.View != null;
                    }
                    if (!fixedLength)
                        duration = Math.Max(duration, end);
                }
                if (windows.Count != 0)
                {
                    var index = tracks.Count;
                    tracks.Add(new Track(windows.ToArray()));
                    foreach (var window in windows)
                        starts.Add((window.Start, index));
                }
            }
#if UNITY_EDITOR
            markerSources = sources.ToArray();
            markerTimes = times.ToArray();
            settingsValues = settingsSnapshots?.ToArray();
#endif
            starts.Sort();
            active = new List<int>(tracks.Count);
            markers = markers.OrderBy(item => item.Start).ToList();
            if (duration > ushort.MaxValue)
                throw new InvalidOperationException("Tl: split the timeline at 65535 ticks.");
            definition.Duration = (uint)duration;
            definition.Id = 1;
            targets = tracks.SelectMany(track => track.Clips).Concat(markers).Select(item => item.Target).Distinct().ToArray();
            foreach (var target in targets)
            {
                var host = target.TickEnd;
                if (host == null) continue;
                tickGroups ??= new List<TickGroup>();
                var group = tickGroups.Find(item => ReferenceEquals(item.Host, host));
                if (group == null)
                {
                    group = new TickGroup { Host = host };
                    tickGroups.Add(group);
                }
                group.Inputs.Add(target);
            }

            void AddMarkers(TrackAsset track, TlBinding[] receivers, bool muted = false)
            {
#if UNITY_EDITOR
                if (Preview) sources.Add((track, track.GetMarkerCount()));
#endif
                foreach (var item in track.GetMarkers())
                {
                    if (item is TlTimelineSettings settings)
                    {
#if UNITY_EDITOR
                        if (Preview)
                            (settingsSnapshots ??= new List<(TlTimelineSettings, TlEnd, int, TimelineAsset)>())
                                .Add((settings, settings.End, settings.Channel, settings.Next));
#endif
                        if (settings.Channel != 0 || settings.End != TlEnd.Stop || settings.Next != null)
                            throw new InvalidOperationException($"Tl: End={settings.End}, Channel={settings.Channel}. Use Stop and channel 0, clear Next and set Playable Director wrap mode. Tl transitions and channels require Entities.");
                    }
                    if (!muted && item is TlMarker marker)
                    {
#if UNITY_EDITOR
                        if (Preview) times.Add((marker, marker.time));
#endif
                        var tick = Ticks(marker.time);
                        if (fixedLength && tick >= duration)
                            continue;
                        markers.Add(new Window(marker.Data, tick, tick + 1, receivers));
                        duration = Math.Max(duration, tick + 1);
                    }
                }
            }
        }

        public bool Begin(TlDirector owner, int token)
        {
            if (tickGroups == null) return true;
            var acquired = 0;
            Exception original = null;
            try
            {
                foreach (var group in tickGroups)
                {
                    if (!group.Alive || !group.Host.TryBeginTicks(owner, Rate))
                        throw new InvalidOperationException("Tl: tick receiver unavailable. Restore its host and release its previous director before binding.");
                    acquired++;
                    if (!owner.Active(token)) break;
                }
                if (acquired == tickGroups.Count && owner.Active(token)) return true;
            }
            catch (Exception failure)
            {
                original = failure;
            }

            rollbackCursor = acquired;
            try
            {
                DrainRelease(owner);
                var error = releaseFailures.Error(original);
                if (original is InvalidOperationException && !ReferenceEquals(error, original))
                    throw new InvalidOperationException(error.Message, error);
                if (error != null) ExceptionDispatchInfo.Capture(error).Throw();
                return false;
            }
            finally
            {
                releaseFailures = default;
            }
        }

        public void Reset(TlDirector owner)
        {
            try
            {
                visibility?.Restore();
                Restart();
                releaseCursor = 0;
                ReleaseRemaining(owner);
            }
            finally
            {
                releaseFailures = default;
            }
        }

        internal void ReleaseRemaining(TlDirector owner)
        {
            DrainRelease(owner);
            var error = releaseFailures.Error();
            if (error != null) ExceptionDispatchInfo.Capture(error).Throw();
        }

        void DrainRelease(TlDirector owner)
        {
            var releaseCount = targets.Length + (tickGroups?.Count ?? 0);
            while (rollbackCursor > 0 || releaseCursor < releaseCount)
            {
                var index = rollbackCursor > 0 ? targets.Length + --rollbackCursor : releaseCursor++;
                try
                {
                    if (index < targets.Length)
                    {
                        var target = targets[index];
                        if (target != null) target.ReleaseState();
                    }
                    else
                    {
                        var group = tickGroups[index - targets.Length];
                        if (group.Alive) group.Host.ReleaseTicks(owner);
                    }
                }
                catch (Exception failure)
                {
                    releaseFailures.Add(failure);
                }
            }
        }

        public void Settle(bool ended, double seconds = 0)
        {
            foreach (var target in targets)
                if (target == null)
                    continue;
                else if (ended)
                    target.EndState();
                else
                    target.ReplayTo(Goal(seconds));
        }

        public bool StartsAt(double seconds) => Ticks(seconds) == 0;

        int Goal(double seconds) => (int)Math.Min(definition.Duration - 1, Ticks(seconds));

        void Restart()
        {
            epoch++;
            Tick = -1;
            markerCursor = startCursor = 0;
            active.Clear();
            foreach (var track in tracks)
                track.Reset();
        }

        bool ResetReceivers(int goal, bool wrapped, TlDirector owner, int token)
        {
            var wasResettingAtWrap = owner.ResettingAtWrap;
            owner.ResettingAtWrap |= wrapped;
            try
            {
                foreach (var target in targets)
                {
                    if (target == null)
                        continue;
                    if (wrapped)
                        target.LoopState();
                    else
                        target.ReturnTo(goal);
                    if (!owner.Active(token)) return false;
                }
                if (tickGroups != null)
                    foreach (var group in tickGroups)
                    {
                        if (!owner.Active(token)) return false;
                        if (group.Alive)
                            group.Host.ResetTicks(owner);
                    }
                return owner.Active(token);
            }
            finally
            {
                owner.ResettingAtWrap = wasResettingAtWrap;
            }
        }

        public void Evaluate(double seconds, bool wrapped, TlDirector owner, int token, bool rebase = false, double speed = 1, bool liveForward = false)
        {
            var goal = Goal(seconds);
            var liveBatch = liveForward && !wrapped && goal > Tick;
            if (wrapped && Tick >= 0)
            {
                AdvanceTo((int)definition.Duration - 1, owner, token);
                if (!owner.Active(token)) return;
            }
            if (wrapped || goal < Tick)
            {
                Restart();
                if (!ResetReceivers(goal, wrapped, owner, token)) return;
            }
            owner.BeginLogicalBatch(liveBatch);
            try
            {
                AdvanceTo(goal, owner, token);
            }
            finally
            {
                owner.LiveForwardPlayback = false;
            }
            if (!owner.Active(token)) return;
            visibility?.Sample(Tick);
            if (!HasPresentation) return;
            if (rebase || wrapped) epoch++;
            var phase = Math.Max(0, seconds * Rate);
            foreach (var index in active)
            {
                var track = tracks[index];
                if (track.First < 0) continue;
                var factor = BlendFactor(track, Tick);
                Present(owner, track, index, track.First, 1 - factor, phase, speed);
                if (!owner.Active(token)) return;
                if (track.Second < 0) continue;
                Present(owner, track, index, track.Second, factor, phase, speed);
                if (!owner.Active(token)) return;
            }
        }

        void Present(TlDirector owner, Track track, int index, int slot, float weight, double phase, double speed)
        {
            ref readonly var clip = ref track.Clips[slot];
            var view = clip.View;
            if (view == null) return;
            if (clip.Target == null || !clip.Target.isActiveAndEnabled)
            {
                view.Time = default;
                return;
            }
            var offset = Math.Max(0, phase - clip.Start);
            var ticks = view.Time.Sample(view.Clock, offset, Rate, UnityEngine.Time.deltaTime * speed,
                UnityEngine.Time.unscaledDeltaTime * speed, view.Epoch != epoch);
            view.Epoch = epoch;
            if (weight <= 0) return;
            var sample = new PresentationSample(view.Clock, ticks, Rate, clip.Start, clip.End - clip.Start, index, slot, weight);
            owner.SamplingPresentation = true;
            try
            {
                view.Sampler.SamplePresentation(in sample, clip.Bytes);
            }
            finally
            {
                owner.SamplingPresentation = false;
            }
        }

        static float BlendFactor(Track track, int tick)
        {
            if (track.Second < 0) return 0;
            ref readonly var first = ref track.Clips[track.First];
            ref readonly var second = ref track.Clips[track.Second];
            var span = Math.Min(first.End, second.End) - second.Start;
            return span <= 1 ? 0.5f : (tick - second.Start) / (float)(span - 1);
        }

        unsafe void AdvanceTo(int goal, TlDirector owner, int token)
        {
            fixed (global::Tl.LibraryTimeline* timeline = &definition)
            {
                while (Tick < goal && owner.Active(token))
                {
                    if (Tick < 0)
                        playback = new global::Tl.Playback { Timeline = 1 };
                    else if (global::Tl.PlaybackRules.Advance(ref playback, timeline, 1, true) != global::Tl.AdvanceResult.Kept)
                        return;
                    Tick = playback.Tick;
                    while (startCursor < starts.Count && starts[startCursor].Tick == Tick)
                    {
                        var index = starts[startCursor++].Index;
                        var position = active.BinarySearch(index);
                        if (position < 0)
                            active.Insert(~position, index);
                    }
                    for (var i = 0; i < active.Count; i++)
                    {
                        var track = tracks[active[i]];
                        Sample(track, Tick);
                        if (!owner.Active(token)) return;
                        if (track.First < 0)
                            active.RemoveAt(i--);
                    }
                    while (markerCursor < markers.Count && markers[markerCursor].Start == Tick)
                    {
                        var marker = markers[markerCursor++];
                        if (marker.Target != null && marker.Target.isActiveAndEnabled)
                            marker.Target.Sample(marker.Bytes, null, 0, Tick, 0, 1, Rate);
                        if (!owner.Active(token)) return;
                    }
                    if (tickGroups != null)
                        FinishTick(owner, token);
                }
            }
        }

        void FinishTick(TlDirector owner, int token)
        {
            foreach (var group in tickGroups)
            {
                if (group.Listening())
                    group.Host.EndTick(owner, Tick, Rate);
                if (!owner.Active(token)) return;
            }
        }

        void Sample(Track track, int tick)
        {
            var clips = track.Clips;
            if (track.Second >= 0 && clips[track.Second].End <= tick)
                track.Second = -1;
            if (track.First >= 0 && clips[track.First].End <= tick)
            {
                track.First = track.Second;
                track.Second = -1;
            }
            if (track.Cursor < clips.Length && clips[track.Cursor].Start == tick)
            {
                if (track.First < 0)
                    track.First = track.Cursor++;
                else
                    track.Second = track.Cursor++;
            }
            if (track.First < 0) return;
            ref readonly var clip = ref clips[track.First];
            if (clip.Target == null || !clip.Target.isActiveAndEnabled) return;
            var end = clip.End;
            byte[] next = null;
            var factor = 0f;
            if (track.Second >= 0)
            {
                ref readonly var other = ref clips[track.Second];
                next = other.Bytes;
                factor = BlendFactor(track, tick);
                end = Math.Max(end, other.End);
            }
            clip.Target.Sample(clip.Bytes, next, factor, tick, tick - clip.Start, end - clip.Start, Rate);
        }
    }
}
