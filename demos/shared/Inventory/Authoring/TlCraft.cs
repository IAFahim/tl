using Tl;
using Tl.Pack.Inventory;
using UnityEngine;

namespace TlPacks.Inventory
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(TlBagAuthoring))]
    [AddComponentMenu("Tl/Inventory/Craft")]
    public sealed class TlCraft : TlBagBinding<CraftClip>
    {
        protected override void Apply(in CraftClip clip, int tick, int within, int length)
        {
            var flags = within == 0 ? FrameFlags.ClipStart : FrameFlags.None;
            if (within + 1 == length)
                flags |= FrameFlags.ClipEnd;
            if (flags == FrameFlags.None)
                return;
            var frame = new TlFrame<CraftClip>(new Frame<TlNoSettings<CraftClip>, CraftClip>(
                default, in clip, (ushort)tick, (ushort)length, (ushort)within, 0, flags));
            if (frame.Has(FrameFlags.ClipStart))
                Add(CraftTrack.Consume(in frame));
            if (frame.Has(FrameFlags.ClipEnd))
                Add(CraftTrack.Produce(in frame));
        }
    }
}
