using Tl;
using Tl.Pack.Inventory;
using Tl.Unity;

namespace TlPacks.Inventory
{
    public abstract class TlBagBinding<T> : TlBinding<T> where T : unmanaged
    {
        TlBagAuthoring target;
        Bag applied;

        protected void Add(in ItemDelta delta)
        {
            if (delta.Count == 0)
                return;
            if (target == null)
            {
                target = GetComponent<TlBagAuthoring>();
                applied = default;
            }
            if (target == null)
                return;
            target.Apply(in delta);
            InventoryItems.Apply(in delta, ref applied);
        }

        public sealed override void ResetState()
        {
            if (target != null)
                target.Remove(in applied);
            target = null;
            applied = default;
        }

        protected void OnDisable() => ResetState();
    }
}
