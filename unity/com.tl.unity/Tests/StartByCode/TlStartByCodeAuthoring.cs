using Tl;
using Unity.Entities;
using UnityEngine;
using UnityEngine.Timeline;

namespace StartByCode
{
    public sealed class TlStartByCodeAuthoring : MonoBehaviour
    {
        public TimelineAsset TimelineCodeStarts;
        public GameObject Prefab;
    }

    public struct TimelineCodeStarts : IComponentData
    {
        public TlTimeline Timeline;
    }

    public sealed class TlStartByCodeBaker : Baker<TlStartByCodeAuthoring>
    {
        public override void Bake(TlStartByCodeAuthoring authoring)
        {
            var entity = GetEntity(TransformUsageFlags.None);
            if (authoring.Prefab != null)
            {
                GetEntity(authoring.Prefab, TransformUsageFlags.Dynamic);
                return;
            }
            AddComponent(entity, new TimelineCodeStarts { Timeline = TlBaking.GetTimeline(this, authoring.TimelineCodeStarts) });
        }
    }
}
