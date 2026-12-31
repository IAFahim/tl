using System;
using Tl;
using Unity.Entities;

namespace PlayedGame
{
    public struct Citizen : IComponentData { public int Age; }
    public struct Voter : IComponentData, IEnableableComponent { public int Votes; }
    public struct Child : IBufferElementData { public int Age; }

    [UpdateInGroup(typeof(TlSimulationGroup), OrderLast = true)]
    public partial struct Census : ISystem
    {
        int _year;

        public void OnCreate(ref SystemState state)
        {
            for (var i = 0; i < 200; i++)
            {
                var citizen = i % 2 == 0 ? state.EntityManager.CreateEntity(typeof(Citizen), typeof(Voter)) : state.EntityManager.CreateEntity(typeof(Citizen), typeof(Child));
                state.EntityManager.SetComponentData(citizen, new Citizen { Age = i });
                if (i % 4 == 0) state.EntityManager.SetComponentEnabled<Voter>(citizen, false);
            }
        }

        public void OnUpdate(ref SystemState state)
        {
            _year++;
            int all = 0, votes = 0, without = 0, changed = 0, silent = 0;
            foreach (var citizen in SystemAPI.Query<RefRO<Citizen>>().WithChangeFilter<Citizen>()) changed += citizen.ValueRO.Age >= 0 ? 1 : 0;
            foreach (var (citizen, entity) in SystemAPI.Query<RefRO<Citizen>>().WithEntityAccess()) all += state.EntityManager.GetComponentData<Citizen>(entity).Age == citizen.ValueRO.Age ? 1 : 0;
            foreach (var (voter, citizen) in SystemAPI.Query<RefRW<Voter>, Citizen>()) votes += ++voter.ValueRW.Votes == _year && citizen.Age % 4 == 2 ? 1 : 0;
            foreach (var (_, enabled) in SystemAPI.Query<RefRO<Citizen>, EnabledRefRW<Voter>>().WithDisabled<Voter>()) silent += enabled.ValueRO ? 0 : 1;
            foreach (var (children, citizen) in SystemAPI.Query<DynamicBuffer<Child>, RefRO<Citizen>>().WithNone<Voter>())
            {
                children.Add(new Child { Age = citizen.ValueRO.Age });
                without += children.Length == _year ? 1 : 0;
            }
            if ((all, votes, silent, without, changed) != (200, 50, 50, 100, _year == 1 ? 200 : 0))
                throw new InvalidOperationException($"year {_year}: {all} citizens, {votes} votes, {silent} silent, {without} families, {changed} changed");
        }
    }
}
