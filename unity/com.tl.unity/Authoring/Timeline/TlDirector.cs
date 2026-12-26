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
        TlSequence sequence;
        int generation;

        public int Tick => sequence?.Tick ?? -1;
        public string BindingError { get; private set; }

        PlayableDirector Director => director != null ? director : director = GetComponent<PlayableDirector>();

        public void Bind(params TlBinding[] targets)
        {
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

        public void Pause() => Director.Pause();
        public void Resume() => Director.Resume();

        public void Seek(double seconds)
        {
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
            root = default;
            asset = null;
            BindingError = null;
            old?.Reset();
        }

        internal void Drop(Playable source)
        {
            if (source.Equals(root))
                Release();
        }

        internal void Process(Playable source, FrameData info)
        {
            if (!isActiveAndEnabled || source.Equals(root) && frame == info.frameId)
                return;
            if (!source.Equals(root) || asset != Director.playableAsset)
            {
                Release();
                root = source;
                asset = Director.playableAsset as TimelineAsset;
            }
            frame = info.frameId;
            if (BindingError != null || asset == null)
                return;
            if (sequence == null)
            {
                try
                {
                    sequence = new TlSequence(asset, bindings);
                }
                catch (InvalidOperationException problem)
                {
                    BindingError = problem.Message;
                    Debug.LogError(BindingError, this);
                    return;
                }
            }
            sequence.Evaluate(source.GetTime(), info.timeLooped, this, generation);
        }

        internal bool Active(int token) => generation == token && isActiveAndEnabled;
    }
}
