using Tl;
using Tl.Unity;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace GoesBackSample
{
    public enum Fault : byte
    {
        None = 0,
        KeepsTheHealth = 1,
        KeepsTheHealthOnTheFirstTick = 2,
        KeepsTheHealthOnTheLastTick = 3,
        ChangesAFieldNobodyLooksAt = 4
    }

    [TlClip("Sample/Summon")]
    public struct SummonClip
    {
        public int Heals;
        public int Wolves;
        public Fault Fault;
    }

    public struct SummonTrack : ITlTrack<SummonClip>
    {
        [Pulse(typeof(Summoning), On = ClipEvent.Start)]
        public static Summoned Start(in TlFrame<SummonClip> frame) => new Summoned
        {
            Wolves = frame.Direction * frame.Clip.Wolves,
            Seen = frame.Clip.Fault == Fault.ChangesAFieldNobodyLooksAt ? 1 : 0
        };

        [Feeds(typeof(Summoning))]
        public static Summoned Heal(in TlFrame<SummonClip> frame) => new Summoned { Health = Keeps(frame) ? frame.Clip.Heals : frame.Direction * frame.Clip.Heals };

        static bool Keeps(in TlFrame<SummonClip> frame) => frame.Clip.Fault == Fault.KeepsTheHealth
            || frame.Clip.Fault == Fault.KeepsTheHealthOnTheFirstTick && frame.WithinClip == 0
            || frame.Clip.Fault == Fault.KeepsTheHealthOnTheLastTick && frame.WithinClip == frame.ClipLength - 1;
    }

    public struct Summoned
    {
        public int Health;
        public int Wolves;
        public int Seen;
    }

    [TlKind(Accepts = KindEntries.Both)]
    public struct Summoning
    {
        public static void Combine(ref Summoned total, in Summoned next)
        {
            total.Health += next.Health;
            total.Wolves += next.Wolves;
            total.Seen += next.Seen;
        }

        public static void Apply(in Summoned total, ref Health health, ref Pack pack)
        {
            health.Value += total.Health;
            pack.Wolves += total.Wolves;
            pack.Seen += total.Seen;
        }
    }

    [TlState]
    public partial struct Health
    {
        public int Value;
    }

    [TlState]
    public partial struct Pack
    {
        public int Wolves;
        public int Seen;
    }

    public struct Wolf : IComponentData
    {
        public Entity Leader;
        public int Rank;
    }

    public struct LeavesWolvesBehind : IComponentData
    {
    }

    [InternalBufferCapacity(4)]
    public struct Follower : IBufferElementData
    {
        public Entity Is;
    }

    [BurstCompile]
    [UpdateInGroup(typeof(TlSimulationGroup), OrderLast = true)]
    public partial struct WolfSystem : ISystem
    {
        EntityQuery packs;

        [BurstCompile]
        public void OnCreate(ref SystemState state) => packs = new EntityQueryBuilder(Allocator.Temp).WithAll<Pack, Follower>().Build(ref state);

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var commands = new EntityCommandBuffer(Allocator.Temp);
            foreach (var leader in packs.ToEntityArray(Allocator.Temp))
            {
                var pack = state.EntityManager.GetComponentData<Pack>(leader);
                while (state.EntityManager.GetBuffer<Follower>(leader).Length < pack.Wolves)
                {
                    var wolf = state.EntityManager.CreateEntity();
                    state.EntityManager.AddComponentData(wolf, new Wolf { Leader = leader, Rank = state.EntityManager.GetBuffer<Follower>(leader).Length });
                    state.EntityManager.GetBuffer<Follower>(leader).Add(new Follower { Is = wolf });
                }
                var followers = state.EntityManager.GetBuffer<Follower>(leader);
                for (; followers.Length > math.max(0, pack.Wolves); followers.RemoveAt(followers.Length - 1))
                    if (!state.EntityManager.HasComponent<LeavesWolvesBehind>(leader)) commands.TlDestroy(followers[followers.Length - 1].Is);
            }
            commands.Playback(state.EntityManager);
        }
    }
}
