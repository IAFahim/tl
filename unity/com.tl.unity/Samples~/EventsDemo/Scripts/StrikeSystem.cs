using Tl;
using Tl.Unity;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

[BurstCompile]
[UpdateInGroup(typeof(TlSimulationGroup), OrderLast = true)]
public partial struct StrikeSystem : ISystem
{
    EntityQuery _attackers;

    public void OnCreate(ref SystemState state)
    {
        _attackers = SystemAPI.QueryBuilder().WithAll<Attacker>().WithAllRW<Score, TimelineEvent<Strike>>().Build();
        state.RequireForUpdate(_attackers);
        state.RequireForUpdate<EndFixedStepSimulationEntityCommandBufferSystem.Singleton>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        state.Dependency = new ReactToStrikes
        {
            Requests = SystemAPI.GetBufferLookup<TimelineRequest>(),
            Positions = SystemAPI.GetComponentLookup<LocalTransform>(true),
            Commands = SystemAPI.GetSingleton<EndFixedStepSimulationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged)
        }.Schedule(_attackers, state.Dependency);
    }
}

[BurstCompile]
public partial struct ReactToStrikes : IJobEntity
{
    public BufferLookup<TimelineRequest> Requests;
    [ReadOnly] public ComponentLookup<LocalTransform> Positions;
    public EntityCommandBuffer Commands;

    void Execute(in Attacker attacker, ref Score score, ref DynamicBuffer<TimelineEvent<Strike>> strikes)
    {
        score.Ticks++;
        if (strikes.Length == 0)
            return;
        for (var i = 0; i < strikes.Length; i++)
        {
            score.Strikes++;
            if (Requests.HasBuffer(attacker.Target) && attacker.Hurt.IsValid)
            {
                Requests[attacker.Target].Start(attacker.Hurt);
                score.Hurts++;
            }
            if (attacker.Spark != Entity.Null && Positions.HasComponent(attacker.Target))
            {
                var spark = Commands.Instantiate(attacker.Spark);
                var height = math.clamp(strikes[i].Record.Value.HeightTenths, 0, 20) * 0.1f;
                Commands.SetComponent(spark, LocalTransform.FromPosition(Positions[attacker.Target].Position + new float3(-0.45f, height, 0f)));
                score.Sparks++;
            }
        }
        strikes.Clear();
    }
}