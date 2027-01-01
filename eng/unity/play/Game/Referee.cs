using Tl;
using Tl.Unity;
using Unity.Entities;

namespace PlayedGame
{
    [UpdateInGroup(typeof(TlSimulationGroup), OrderLast = true)]
    public partial struct Referee : ISystem
    {
        public void OnUpdate(ref SystemState state)
        {
            foreach (var (fighter, requests) in SystemAPI.Query<RefRO<Fighter>, DynamicBuffer<TimelineRequest>>().WithAll<TimelinePlaying>())
                if (fighter.ValueRO.Health <= 40 && fighter.ValueRO.Health > 0) requests.StopAll();
        }
    }
}
