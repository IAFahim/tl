using System.Collections.Generic;
using Tl.Pack.Motion;
using UnityEngine;

namespace TlPacks.Motion
{
    [ExecuteAlways, DisallowMultipleComponent, AddComponentMenu("Tl/Motion/Tint")]
    public sealed class TlTint : TlMotionBinding<TintClip>
    {
        const string BaseColor = "_BaseColor";

        readonly List<(Renderer Renderer, MaterialPropertyBlock Before)> tinted = new List<(Renderer, MaterialPropertyBlock)>();
        MaterialPropertyBlock shown;
        bool searched;

        protected override void Apply(in TintClip clip, int tick, int within, int length)
        {
            if (!searched)
                FindRenderers();
            var color = TintTrack.Evaluate(FrameOf(in clip, tick, within, length));
            shown ??= new MaterialPropertyBlock();
            foreach (var (renderer, _) in tinted)
            {
                if (renderer == null)
                    continue;
                renderer.GetPropertyBlock(shown);
                shown.SetColor(BaseColor, new Color(color.R, color.G, color.B, color.A));
                renderer.SetPropertyBlock(shown);
            }
        }

        void FindRenderers()
        {
            searched = true;
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.GetComponentInParent<TlTint>(true) != this)
                    continue;
                MaterialPropertyBlock before = null;
                if (renderer.HasPropertyBlock())
                    renderer.GetPropertyBlock(before = new MaterialPropertyBlock());
                tinted.Add((renderer, before));
            }
        }

        public override void ResetState()
        {
            foreach (var (renderer, before) in tinted)
                if (renderer != null)
                    renderer.SetPropertyBlock(before);
            EndState();
        }

        internal override void EndState()
        {
            tinted.Clear();
            searched = false;
        }
    }
}
