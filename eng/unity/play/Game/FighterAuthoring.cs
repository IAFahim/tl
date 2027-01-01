using Unity.Entities;
using UnityEngine;

namespace PlayedGame
{
    public sealed class FighterAuthoring : MonoBehaviour
    {
        public int Health = 100;
        [SerializeField] Renderer _body;

        public sealed class FighterBaker : Baker<FighterAuthoring>
        {
            public override void Bake(FighterAuthoring authoring) => AddComponent(GetEntity(TransformUsageFlags.Dynamic), new Fighter { Health = authoring.Health });
        }
    }
}
