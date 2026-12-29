using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Tl.Unity
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(PlayableDirector))]
    [AddComponentMenu("Tl/Tl Director")]
    public sealed class TlDirector : MonoBehaviour
    {
        [SerializeField] TlBinding[] bindings = Array.Empty<TlBinding>();
        PlayableDirector director;
        Playable root;
        TimelineAsset asset;
        ulong frame;
        double lastTime;
        TlSequence sequence;
        TlSequence releasing;
        TlSequence released;
        TimelineAsset releasedAsset;
#if UNITY_EDITOR
        TlSequence checkedGraph;
#endif
        int generation;
        int bindingRevision;
        internal bool SamplingPresentation;
        internal bool ResettingAtWrap;
        volatile bool bindingsChanged;
        string bindingError;

        public int Tick => sequence?.Tick ?? -1;
        public string BindingError
        {
            get
            {
                if (asset == Director.playableAsset && (sequence != null || bindingError != null))
                    return bindingError;
                if (Director.playableAsset is TimelineAsset timeline)
                {
                    foreach (var output in timeline.GetOutputTracks())
                        if (output is TlTrack && !output.mutedInHierarchy && output.hasClips)
                            return null;
                    return "Tl: add a clip on an unmuted Tl Track to drive GameObject markers.";
                }
                return null;
            }
        }

        PlayableDirector Director => director != null ? director : director = GetComponent<PlayableDirector>();

        public void Bind(params TlBinding[] targets)
        {
            var revision = bindingRevision;
            bindingsChanged = false;
            Release();
            releasing?.ReleaseRemaining(this);
            if (bindingRevision != revision)
                return;
            bindingRevision++;
            bindings = targets ?? Array.Empty<TlBinding>();
            if (!ResettingAtWrap)
                Evaluate();
        }

        public void Play() => Director.Play();
        public void Play(TimelineAsset timeline)
        {
            Stop();
            Director.playableAsset = timeline;
            Director.time = 0;
            Play();
        }

        public void Pause()
        {
            if (Director.state == PlayState.Playing)
                Director.Pause();
        }
        public void Resume() => Director.Resume();

        public void Seek(double seconds)
        {
            if (SamplingPresentation) return;
            var player = Director;
#if UNITY_EDITOR
            if (sequence != null && sequence.Preview && asset == player.playableAsset)
            {
                if (sequence.GraphChanged(asset))
                    player.RebuildGraph();
                else
                    checkedGraph = sequence;
            }
            try
            {
#endif
                player.time = seconds;
                if (isActiveAndEnabled && player.playableAsset != null)
                    player.Evaluate();
#if UNITY_EDITOR
            }
            finally
            {
                checkedGraph = null;
            }
#endif
        }

        public void Stop()
        {
            var revision = bindingRevision;
            Director.Stop();
            if (bindingRevision == revision) End();
        }

        void Evaluate()
        {
            if (isActiveAndEnabled && Director.playableAsset != null)
                Director.Evaluate();
        }

        void OnValidate() => bindingsChanged = true;

        void OnEnable()
        {
            Director.stopped += Stopped;
            if (Director.playableGraph.IsValid())
                Director.RebuildGraph();
        }

        void Stopped(PlayableDirector source) => End();

        void End()
        {
            Release();
            released?.Settle(true);
            released = null;
        }

        void OnDisable()
        {
            if (director != null) director.stopped -= Stopped;
            Release();
        }

        internal void Release()
        {
            generation++;
            var old = sequence;
            if (old != null)
            {
                released = old;
                releasedAsset = asset;
            }
            sequence = null;
            lastTime = 0;
            root = default;
            asset = null;
            bindingError = null;
            if (old != null) ResetSequence(old);
        }

        void ResetSequence(TlSequence outgoing)
        {
            var previous = releasing;
            releasing = outgoing;
            try
            {
                outgoing.Reset(this);
            }
            finally
            {
                releasing = previous;
            }
        }

        internal void Drop(Playable source)
        {
            if (source.Equals(root))
                Release();
        }

        internal void Process(Playable source, FrameData info)
        {
            if (SamplingPresentation) return;
            if (bindingsChanged)
            {
                bindingsChanged = false;
                Release();
            }
            if (!isActiveAndEnabled)
                return;
            var player = Director;
            var current = player.playableAsset as TimelineAsset;
            if (!source.Equals(root) || asset != current)
            {
                Release();
                root = source;
                asset = current;
            }
            else if (frame == info.frameId)
                return;
            frame = info.frameId;
            if (bindingError != null || asset == null)
                return;
#if UNITY_EDITOR
            if (sequence != null && sequence.Preview && sequence.NeedsRebuild(asset, sequence == checkedGraph))
            {
                var token = ++generation;
                var previous = sequence;
                sequence = null;
                ResetSequence(previous);
                if (!Active(token)) return;
            }
#endif
            if (sequence == null)
            {
                var token = generation;
                try
                {
                    var next = new TlSequence(asset, bindings, player);
                    var previous = releasing;
                    releasing = next;
                    try
                    {
                        if (!next.Begin(this, token)) return;
                    }
                    finally
                    {
                        releasing = previous;
                    }
                    sequence = next;
                }
                catch (InvalidOperationException problem)
                {
                    if (Active(token)) bindingError = problem.Message;
                    Debug.LogError(problem.Message, this);
                    return;
                }
            }
            var time = source.GetTime();
            if (released != null)
            {
                released.Settle(releasedAsset != asset || sequence.StartsAt(time), time);
                released = null;
            }
            var wrapped = (info.timeLooped || time < lastTime && lastTime + info.deltaTime * info.effectiveSpeed >= source.GetDuration())
                && info.deltaTime > 0 && info.effectiveSpeed > 0 && player.extrapolationMode == DirectorWrapMode.Loop;
            lastTime = time;
            if (!sequence.HasPresentation)
            {
                sequence.Evaluate(time, wrapped, this, generation);
                return;
            }
            var manual = info.evaluationType == FrameData.EvaluationType.Evaluate;
            var speed = player.state == PlayState.Playing ? info.effectiveSpeed : 0;
            sequence.Evaluate(time, wrapped, this, generation, manual || info.seekOccurred, speed);
        }

        internal bool Active(int token) => generation == token;

        internal TlBinding ReceiverOf(TlTrack track)
        {
            var clip = track.Template?.ClipType;
            var actor = TlTrack.TargetOf(Director, track);
            if (clip == null || actor == null)
                return null;
            var receivers = track.NamesItsActor(Director) ? actor.GetComponents<TlBinding>() : bindings;
            return Array.Find(receivers, receiver => receiver != null && receiver.ValueType == clip);
        }
    }
}
