using UnityEngine;

[assembly: Tl.Unity.TlMenuEntries]

namespace Tl.Unity
{
    [TlClip("GameObject/Lift")]
    public struct Lift : IBlend<Lift>
    {
        public float Height;

        public void Blend(in Lift first, in Lift second, float factor, out Lift result)
        {
            result = new Lift { Height = first.Height + (second.Height - first.Height) * factor };
        }
    }

    [ExecuteAlways, AddComponentMenu("Tl/Lift")]
    public sealed class TlLift : TlBinding<Lift>
    {
        Vector3 home;
        bool captured;

        protected override void Apply(in Lift value, int tick, int within, int length)
        {
            if (!captured)
            {
                home = transform.localPosition;
                captured = true;
            }
            transform.localPosition = home + Vector3.up * value.Height;
        }

        public override void ResetState()
        {
            if (captured)
                transform.localPosition = home;
            captured = false;
        }

        void OnDisable() => ResetState();
    }
}
