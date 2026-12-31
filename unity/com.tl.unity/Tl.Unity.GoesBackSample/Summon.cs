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

    public struct HealsFromTheHost : IComponentData
    {
        public int Heals;
    }

    [BurstCompile]
    [UpdateInGroup(typeof(TlSimulationGroup), OrderLast = true)]
    public partial struct HealingSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state) => state.RequireForUpdate<HealsFromTheHost>();

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var direction = SystemAPI.GetSingleton<TimelineStep>().Forward ? 1 : -1;
            foreach (var (host, health, pack) in SystemAPI.Query<RefRO<HealsFromTheHost>, RefRW<Health>, RefRW<Pack>>())
                Summoning.Apply(new Summoned { Health = direction * host.ValueRO.Heals }, ref health.ValueRW, ref pack.ValueRW);
        }
    }

    [TlClip("Sample/Keep Maximum")]
    public struct MaxClip
    {
        public int Value;
    }

    public struct MaxTrack : ITlTrack<MaxClip>
    {
        [Pulse(typeof(MaxKind), On = ClipEvent.Start)]
        public static MaxPulse Start(in TlFrame<MaxClip> frame) => new MaxPulse
        {
            Value = frame.Direction > 0 ? frame.Clip.Value : 0
        };
    }

    public struct MaxPulse
    {
        public int Value;
    }

    [TlKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
    public struct MaxKind
    {
        public static void Apply(in MaxPulse pulse, ref MaxLevel level) => level.Value = math.max(level.Value, pulse.Value);
    }

    [TlState]
    public partial struct MaxLevel
    {
        public int Value;
    }

    public struct MaxWitness : IComponentData
    {
        public int Value;
    }

    [BurstCompile]
    [UpdateInGroup(typeof(TlSimulationGroup), OrderLast = true)]
    public partial struct MaxWitnessSystem : ISystem
    {
        int next;

        [BurstCompile]
        public void OnCreate(ref SystemState state) => state.RequireForUpdate<MaxWitness>();

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            foreach (var level in SystemAPI.Query<RefRO<MaxLevel>>())
                if (level.ValueRO.Value > 2) next++;
            if (next == 0) return;
            foreach (var witness in SystemAPI.Query<RefRW<MaxWitness>>())
                witness.ValueRW.Value = next;
        }
    }

    public enum BeepBehavior : byte
    {
        Forward,
        Silent,
        OtherEvent,
        BothDirections
    }

    public struct Beep
    {
        public int Code;
    }

    public struct OtherBeep
    {
        public int Code;
    }

    [TlClip("Sample/Beep")]
    public struct BeepClip
    {
        public int Code;
        public BeepBehavior Behavior;
    }

    public struct BeepTrack : ITlTrack<BeepClip>
    {
        public static void OnClipStart(in TlFrame<BeepClip> frame, ref Events<Beep> beeps, ref Events<OtherBeep> others)
        {
            var clip = frame.Clip;
            if (clip.Behavior == BeepBehavior.OtherEvent && frame.Direction > 0)
                others.Raise(new OtherBeep { Code = clip.Code });
            if (clip.Behavior == BeepBehavior.BothDirections || clip.Behavior == BeepBehavior.Forward && frame.Direction > 0)
                beeps.Raise(new Beep { Code = clip.Code });
        }
    }

    [TlClip("Sample/Beep with Maximum")]
    public struct BeepWithMaximumClip
    {
        public int Code;
        public bool OnlyOnSecondTrack;
        public bool RequiresCue;
        public int SeededCue;
        public int Maximum;
    }

    public struct BeepWithMaximumTrack : ITlTrack<BeepWithMaximumClip>
    {
        public static void OnClipStart(in TlFrame<BeepWithMaximumClip> frame, ref Events<Beep> beeps, ref Events<OtherBeep> cues)
        {
            var clip = frame.Clip;
            if (frame.Direction <= 0 || clip.OnlyOnSecondTrack && frame.TrackIndex != 1) return;
            if (clip.RequiresCue && clip.SeededCue == 0 && cues.Count == 0) return;
            beeps.Raise(new Beep { Code = clip.Code });
        }

        [Pulse(typeof(MaxKind), On = ClipEvent.Start)]
        public static MaxPulse Maximum(in TlFrame<BeepWithMaximumClip> frame) => new MaxPulse
        {
            Value = frame.Direction > 0 ? frame.Clip.Maximum : 0
        };
    }

    public struct BeepingNeighbor : IComponentData
    {
    }

    [BurstCompile]
    [UpdateInGroup(typeof(TlSimulationGroup), OrderLast = true)]
    public partial struct BeepingNeighborSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state) => state.RequireForUpdate<BeepingNeighbor>();

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            foreach (var beeps in SystemAPI.Query<DynamicBuffer<TimelineEvent<Beep>>>().WithAll<BeepingNeighbor>())
            {
                beeps.Clear();
                beeps.Add(new TimelineEvent<Beep> { Record = new EventRecord<Beep>(default, 0, 0, new Beep { Code = 3 }) });
            }
        }
    }
}
