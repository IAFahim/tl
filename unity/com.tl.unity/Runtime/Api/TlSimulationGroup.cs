#if TL_ENTITIES || TL_STANDIN
using Tl.Unity;
using Unity.Entities;

namespace Tl
{
    [UpdateInGroup(typeof(FixedStepSimulationSystemGroup))]
    public partial class TlSimulationGroup : ComponentSystemGroup
    {
        EntityQuery _rewind;

        protected override void OnCreate()
        {
            base.OnCreate();
            _rewind = GetEntityQuery(ComponentType.ReadOnly<TlRewindBuffer>());
        }

        protected override void OnUpdate()
        {
            if (_rewind.IsEmptyIgnoreFilter || !_rewind.GetSingleton<TlRewindBuffer>().Looking) base.OnUpdate();
        }
    }
}
#endif
