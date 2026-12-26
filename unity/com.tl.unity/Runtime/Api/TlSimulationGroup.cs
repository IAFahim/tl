#if TL_ENTITIES || TL_STANDIN
using Tl.Unity;
using Unity.Entities;

namespace Tl
{
    [UpdateInGroup(typeof(FixedStepSimulationSystemGroup))]
    public partial class TlSimulationGroup : ComponentSystemGroup
    {
        EntityQuery _rewind;
#if UNITY_EDITOR
        EntityQuery _library;
        float _checkedStep;
        bool _warned;
#endif

        protected override void OnCreate()
        {
            base.OnCreate();
            _rewind = GetEntityQuery(ComponentType.ReadOnly<TlRewindBuffer>());
#if UNITY_EDITOR
            _library = GetEntityQuery(ComponentType.ReadOnly<TlLibraryHandle>());
#endif
        }

        protected override void OnUpdate()
        {
#if UNITY_EDITOR
            WarnAboutFixedStep();
#endif
            if (_rewind.IsEmptyIgnoreFilter || !_rewind.GetSingleton<TlRewindBuffer>().Looking) base.OnUpdate();
        }

#if UNITY_EDITOR
        void WarnAboutFixedStep()
        {
            var fixedStep = World.GetExistingSystemManaged<FixedStepSimulationSystemGroup>();
            var step = fixedStep == null ? 0f : fixedStep.Timestep;
            if (_warned || step <= 0f || step == _checkedStep || _library.IsEmptyIgnoreFilter)
                return;
            var ticks = _library.GetSingleton<TlLibraryHandle>().Library.TickRate;
            if (ticks == 0)
                return;
            _checkedStep = step;
            var speed = 1f / (step * ticks);
            if (speed > 0.995f && speed < 1.005f)
                return;
            _warned = true;
            UnityEngine.Debug.LogWarning(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "Tl: the fixed step of world '{0}' is {1:0.####} s ({2:0.#} steps a second), but its timelines are baked at {3} ticks a second, so they play at {4:0.##}x speed. Set FixedStepSimulationSystemGroup.Timestep to 1f / {3}.",
                World.Name, step, 1f / step, ticks, speed));
        }
#endif
    }
}
#endif
