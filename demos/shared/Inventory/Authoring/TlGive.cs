using Tl;
using Tl.Pack.Inventory;
using UnityEngine;

namespace TlPacks.Inventory
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(TlBagAuthoring))]
    [AddComponentMenu("Tl/Inventory/Give")]
    public sealed class TlGive : TlBagBinding<GiveClip>
    {
        protected override void Apply(in GiveClip clip, int tick, int within, int length)
        {
            if (within != 0)
                return;
            var frame = new TlFrame<GiveClip>(new Frame<TlNoSettings<GiveClip>, GiveClip>(
                default, in clip, (ushort)tick, (ushort)length, 0, 0, FrameFlags.ClipStart));
            Add(GiveTrack.Give(in frame));
        }
    }
}
