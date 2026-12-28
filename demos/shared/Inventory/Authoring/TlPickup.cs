using Tl;
using Tl.Pack.Inventory;
using UnityEngine;

namespace TlPacks.Inventory
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(TlBagAuthoring))]
    [AddComponentMenu("Tl/Inventory/Pickup")]
    public sealed class TlPickup : TlBagBinding<PickupMarker>
    {
        protected override void Apply(in PickupMarker clip, int tick, int within, int length)
        {
            var frame = new MarkerFrame<PickupMarker>(in clip, (ushort)tick, 0, FrameFlags.None);
            Add(Pickup.OnPickup(in frame));
        }
    }
}
