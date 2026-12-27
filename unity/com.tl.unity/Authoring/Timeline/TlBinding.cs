using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Tl.Unity
{
    public interface ITlPresentationSampler
    {
        void SamplePresentation(in PresentationSample sample, ReadOnlySpan<byte> payload);
    }

    public abstract class TlBinding : MonoBehaviour
    {
        public abstract Type ValueType { get; }
        internal abstract void Sample(byte[] first, byte[] second, float factor, int tick, int within, int length, uint rate);
        public abstract void ResetState();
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
