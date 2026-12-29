using Tl.Pack.Inventory;
using Tl.Pack.Stats;
using HitPoints = Tl.Pack.Stats.Health;

namespace Tl.Testing.Tests;

static class DemoClips
{
    [GoesBack(typeof(HitClip), typeof(HitPoints))]
    static void Hit(Stage stage) => stage.Play(new HitClip { Amount = 3 });

    [GoesBack(typeof(HealClip), typeof(HitPoints))]
    static void Heal(Stage stage) => stage.Play(new HealClip { Amount = 3 });

    [GoesBack(typeof(PoisonClip), typeof(HitPoints))]
    static void Poison(Stage stage) => stage.Play(new PoisonClip { Amount = 3, Every = 3 });

    [GoesBack(typeof(BuffClip), typeof(Attack))]
    static void Buff(Stage stage) => stage.Play(new BuffClip { AttackBonus = 3 });

    [GoesBack(typeof(GiveClip), typeof(Bag))]
    static void Give(Stage stage) => stage.Play(new GiveClip { Item = Item.Wood, Count = 3 });

    [GoesBack(typeof(CraftClip), typeof(Bag))]
    static void Craft(Stage stage) => stage.Play(new CraftClip { Input = Item.Wood, InputCount = 3, Output = Item.Plank, OutputCount = 1 });

    [GoesBack(typeof(PickupMarker), typeof(Bag))]
    static void Pickup(Stage stage) => stage.Mark(new PickupMarker { Item = Item.Gem, Count = 2 });
}
