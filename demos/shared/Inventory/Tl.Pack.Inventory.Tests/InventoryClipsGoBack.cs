using Tl.Testing;

namespace Tl.Pack.Inventory.Tests
{
    static class InventoryClipsGoBack
    {
        [GoesBack(typeof(GiveClip), typeof(Bag))]
        static void Give(Stage stage) => stage.Play(new GiveClip { Item = Item.Wood, Count = 3 });

        [GoesBack(typeof(CraftClip), typeof(Bag))]
        static void Craft(Stage stage) => stage.Play(new CraftClip { Input = Item.Wood, InputCount = 3, Output = Item.Plank, OutputCount = 1 });

        [GoesBack(typeof(PickupMarker), typeof(Bag))]
        static void Pickup(Stage stage) => stage.Mark(new PickupMarker { Item = Item.Gem, Count = 2 });
    }
}
