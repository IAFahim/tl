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
        int generation;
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
            bindingsChanged = false;
            Release();
            bindings = targets ?? Array.Empty<TlBinding>();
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
#if UNITY_EDITOR
            if (!Application.isPlaying && sequence != null && asset == Director.playableAsset && sequence.GraphChanged(asset))
                Director.RebuildGraph();
#endif
            Director.time = seconds;
            Evaluate();
        }

        public void Stop()
        {
            Director.Stop();
            Release();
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

        void Stopped(PlayableDirector source) => Release();

        void OnDisable()
        {
            if (director != null) director.stopped -= Stopped;
            Release();
        }

        internal void Release()
        {
            generation++;
            var old = sequence;
            sequence = null;
            lastTime = 0;
            root = default;
            asset = null;
            bindingError = null;
            old?.Reset();
        }

        internal void Drop(Playable source)
        {
            if (source.Equals(root))
                Release();
        }

        internal void Process(Playable source, FrameData info)
        {
            if (bindingsChanged)
            {
                bindingsChanged = false;
                Release();
            }
            if (!isActiveAndEnabled)
                return;
            var current = Director.playableAsset as TimelineAsset;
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
            if (sequence != null && !Application.isPlaying && sequence.NeedsRebuild(asset))
            {
                sequence.Reset();
                sequence = null;
            }
#endif
            if (sequence == null)
            {
                try
                {
                    sequence = new TlSequence(asset, bindings, Director);
                }
                catch (InvalidOperationException problem)
                {
                    bindingError = problem.Message;
                    Debug.LogError(bindingError, this);
                    return;
                }
            }
            var time = source.GetTime();
            var wrapped = info.deltaTime > 0 && info.effectiveSpeed > 0 && Director.extrapolationMode == DirectorWrapMode.Loop
                && (info.timeLooped || time < lastTime && lastTime + info.deltaTime * info.effectiveSpeed >= source.GetDuration());
            lastTime = time;
            if (!sequence.HasPresentation)
            {
                sequence.Evaluate(time, wrapped, this, generation);
                return;
            }
            var manual = info.evaluationType == FrameData.EvaluationType.Evaluate;
            var speed = Director.state == PlayState.Playing ? info.effectiveSpeed : 0;
            sequence.Evaluate(time, wrapped, this, generation, manual || info.seekOccurred, speed);
        }

        internal bool Active(int token) => generation == token && isActiveAndEnabled;
    }
}
