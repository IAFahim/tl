using Tl.Testing;

namespace Tl.Pack.Stats.Tests
{
    static class StatsClipsGoBack
    {
        [GoesBack(typeof(HitClip), typeof(Health))]
        static void Hit(Stage stage) => stage.Play(new HitClip { Amount = 3 });

        [GoesBack(typeof(HealClip), typeof(Health))]
        static void Heal(Stage stage) => stage.Play(new HealClip { Amount = 3 });

        [GoesBack(typeof(PoisonClip), typeof(Health))]
        static void Poison(Stage stage) => stage.Play(new PoisonClip { Amount = 3, Every = 3 });

        [GoesBack(typeof(BuffClip), typeof(Attack))]
        static void Buff(Stage stage) => stage.Play(new BuffClip { AttackBonus = 3 });
    }
}
