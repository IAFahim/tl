using Tl.Unity;
using UnityEngine;

namespace Tl.Pack.Force.Tests
{
    public sealed class ForcePreview : TlBinding<ForceClip>
    {
        Vector3 home;
        bool captured;

        protected override void Apply(in ForceClip value, int tick, int within, int length)
        {
            if (!captured)
            {
                home = transform.localPosition;
                captured = true;
            }
            transform.localPosition = home + Vector3.right * value.Strength;
        }

        public override void ResetState()
        {
            if (captured)
                transform.localPosition = home;
            captured = false;
        }
    }
}
