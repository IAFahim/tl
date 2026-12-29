using Tl.Pack.Inventory;
#if TL_ENTITIES
using Unity.Entities;
#endif
using UnityEngine;

namespace TlPacks.Inventory
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Tl/Bag")]
    public sealed class TlBagAuthoring : MonoBehaviour
    {
        [Tooltip("Starting items. Read CurrentBag during GameObject playback. Stop releases the items added and restores those taken.")]
        public int Wood;
        public int Stone;
        public int Plank;
        public int Potion;
        public int Sword;
        public int Coin;
        public int Key;
        public int Gem;

        Bag received;

        public Bag CurrentBag => new Bag
        {
            Wood = Wood + received.Wood,
            Stone = Stone + received.Stone,
            Plank = Plank + received.Plank,
            Potion = Potion + received.Potion,
            Sword = Sword + received.Sword,
            Coin = Coin + received.Coin,
            Key = Key + received.Key,
            Gem = Gem + received.Gem,
        };

        internal void Apply(in ItemDelta delta) => InventoryItems.Apply(in delta, ref received);

        internal void Remove(in Bag amounts)
        {
            received.Wood -= amounts.Wood;
            received.Stone -= amounts.Stone;
            received.Plank -= amounts.Plank;
            received.Potion -= amounts.Potion;
            received.Sword -= amounts.Sword;
            received.Coin -= amounts.Coin;
            received.Key -= amounts.Key;
            received.Gem -= amounts.Gem;
        }
    }

#if TL_ENTITIES
    public sealed class TlBagBaker : Baker<TlBagAuthoring>
    {
        public override void Bake(TlBagAuthoring authoring)
        {
            var entity = GetEntity(TransformUsageFlags.None);
            AddComponent(entity, new Bag
            {
                Wood = authoring.Wood,
                Stone = authoring.Stone,
                Plank = authoring.Plank,
                Potion = authoring.Potion,
                Sword = authoring.Sword,
                Coin = authoring.Coin,
                Key = authoring.Key,
                Gem = authoring.Gem,
            });
        }
    }
#endif
}
