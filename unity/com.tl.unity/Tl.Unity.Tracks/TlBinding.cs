using System;
using System.Runtime.InteropServices;
using UnityEngine;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Tl.Unity.Pack.Motion.GameObject")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Tl.Parenting.Clips.GameObject")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Tl.Target.Clips.GameObject")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Tl.Unity.Director.Tests")]

namespace Tl.Unity
{
    public interface ITlPresentationSampler
    {
        void SamplePresentation(in PresentationSample sample, ReadOnlySpan<byte> payload);
    }

    public interface ITlTickEnd
    {
        bool TryBeginTicks(TlDirector director, uint rate);
        void EndTick(TlDirector director, int tick, uint rate);
        void ResetTicks(TlDirector director);
        void ReleaseTicks(TlDirector director);
    }

    public abstract class TlBinding : MonoBehaviour
    {
        public virtual ITlTickEnd TickEnd => null;
        public abstract Type ValueType { get; }
        internal abstract void Sample(byte[] first, byte[] second, float factor, int tick, int within, int length, uint rate);
        public abstract void ResetState();
        internal virtual void LoopState() => ResetState();
        internal virtual void ReleaseState() => ResetState();
        internal virtual void ReplayState() { }
        internal virtual void ReturnTo(int tick) => ResetState();
        internal virtual void ReplayTo(int tick) => ReplayState();
        internal virtual void EndState() { }
    }

    public abstract class TlBinding<T> : TlBinding where T : unmanaged
    {
        readonly IBlend<T> blend = default(T) is IBlend<T> operation ? operation : null;
        protected uint TickRate { get; private set; }
        public sealed override Type ValueType => typeof(T);

        internal sealed override void Sample(byte[] first, byte[] second, float factor, int tick, int within, int length, uint rate)
        {
            var value = MemoryMarshal.Read<T>(first);
            if (second != null && blend != null)
            {
                var next = MemoryMarshal.Read<T>(second);
                blend.Blend(in value, in next, factor, out var mixed);
                value = mixed;
            }
            TickRate = rate;
            Apply(in value, tick, within, length);
        }

        protected abstract void Apply(in T value, int tick, int within, int length);
    }
}
