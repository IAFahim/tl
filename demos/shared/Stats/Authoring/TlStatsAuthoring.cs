using Tl.Pack.Stats;
#if TL_ENTITIES
using Unity.Entities;
#endif
using UnityEngine;

namespace TlPacks.Stats
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Tl/Stats")]
    public sealed class TlStatsAuthoring : MonoBehaviour
    {
        [Tooltip("Starting health. Read CurrentHealth during GameObject playback. Stop returns this actor to its starting values.")]
        public int Health = 100;
        [Tooltip("Largest health for the meter. Stats clips leave the raw value unclamped.")]
        public int MaxHealth = 100;
        [Tooltip("Unbuffed attack. Read CurrentAttack on the GameObject. To refresh a buff on a channel, use the Entities host.")]
        public int Attack = 10;

        Health damage;
        Attack buffs;

        public int CurrentHealth => Health + damage.Value;
        public int CurrentAttack => Attack + buffs.Bonus;

        internal void Damage(int amount) => StatsDamage.Apply(in amount, ref damage);
        internal void Buff(int amount) => StatsAttackBonus.Apply(in amount, ref buffs);
    }

#if TL_ENTITIES
    public sealed class TlStatsBaker : Baker<TlStatsAuthoring>
    {
        public override void Bake(TlStatsAuthoring authoring)
        {
            var entity = GetEntity(TransformUsageFlags.None);
            AddComponent(entity, new Health { Value = authoring.Health, Max = authoring.MaxHealth });
            AddComponent(entity, new Attack { Base = authoring.Attack });
        }
    }
#endif
}
