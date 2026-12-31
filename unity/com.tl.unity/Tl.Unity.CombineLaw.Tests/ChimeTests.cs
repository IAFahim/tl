using System;
using System.Collections.Generic;
using NUnit.Framework;
using Tl;
using Tl.Gen.Tlb;
using Tl.Unity;
using Unity.Burst;
using Unity.Entities;

namespace ChimeGame
{
    public struct Chime { public int Sign, Number; }

    public struct BellClip { public int Number; }
    public struct BellTrack : IBlend<BellClip>
    {
        public void Blend(in BellClip first, in BellClip second, float factor, out BellClip result) => result = first;
    }

    [TimelineSystemMember(typeof(Chimes))]
    public struct Bell : ITrack<BellTrack, BellClip>
    {
        public static void OnClipStart(in Frame<BellTrack, BellClip> f, ref Events<Chime> chimes) => chimes.Raise(new Chime { Sign = f.Direction, Number = f.Clip.Number });
        public static void OnClipEnd(in Frame<BellTrack, BellClip> f, ref Events<Chime> chimes) => chimes.Raise(new Chime { Sign = f.Direction, Number = -f.Clip.Number });
    }

    [TimelineSystem]
    public ref partial struct Chimes
    {
        public Events<Chime> Raised;
    }

    [BurstCompile]
    [DisableAutoCreation]
    public partial struct ChimesSystem : ISystem
    {
        TimelineJobs.Chimes _jobs;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<TimelineLibrary>();
            state.RequireForUpdate<TimelineStep>();
            _jobs = TimelineJobs.Chimes.Create(ref state);
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var library = SystemAPI.GetSingleton<TimelineLibrary>();
            var step = SystemAPI.GetSingleton<TimelineStep>();
            state.Dependency = _jobs.Schedule(ref state, library.View, library.Kinds, step.Forward, state.Dependency);
        }
    }

    public class ChimeTests
    {
        static unsafe byte[] Raw<T>(T value) where T : unmanaged
        {
            var bytes = new byte[sizeof(T)];
            fixed (byte* at = bytes) *(T*)at = value;
            return bytes;
        }

        static byte[] Library()
        {
            var bells = new TypedTrack { Name = "bells", Type = typeof(BellTrack), Data = Raw(new BellTrack()) };
            bells.Clips.Add(new TypedClip { Name = "low", Type = typeof(BellClip), Start = 1, End = 3, Data = Raw(new BellClip { Number = 1 }) });
            bells.Clips.Add(new TypedClip { Name = "high", Type = typeof(BellClip), Start = 5, End = 6, Data = Raw(new BellClip { Number = 2 }) });
            bells.Clips.Add(new TypedClip { Name = "last", Type = typeof(BellClip), Start = 7, End = 8, Data = Raw(new BellClip { Number = 3 }) });
            var timeline = new TypedTimeline { Name = "bells", Duration = 8, Loops = true };
            timeline.Tracks.Add(bells);
            var sum = new TypedTrack { Name = "sum", Type = typeof(CombineLaw.WrongTrack), Data = Raw(new CombineLaw.WrongTrack()) };
            sum.Clips.Add(new TypedClip { Name = "sum", Type = typeof(CombineLaw.WrongClip), Start = 0, End = 4, Data = Raw(new CombineLaw.WrongClip()) });
            var kinded = new TypedTimeline { Name = "sum", Duration = 4, Loops = true };
            kinded.Tracks.Add(sum);
            var manifest = LibraryBake.Manifest(new List<string> { "bells", "sum" }, new List<string>(), 60);
            var kinds = LibraryBake.Kinds(new[] { typeof(Chimes).Assembly });
            var parts = new List<LibraryPart>();
            foreach (var one in new[] { timeline, kinded })
            {
                var tlb = LibraryBake.BakeTyped(one, manifest);
                parts.Add(new LibraryPart { Name = one.Name, Tlb = tlb, Kinds = LibraryBake.KindPayload(one.Name, tlb, kinds) });
            }
            return LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default);
        }

        [Test]
        public void ADeclaredSystemWithoutKindsRunsItsEventMethods()
        {
            using var world = new World("Chimes");
            var entities = world.EntityManager;
            using var library = TlLibrary.FromBytes(Library());
            library.Publish(entities);
            var reach = world.CreateSystem<TlKindReachSystem>();
            var tick = world.CreateSystem<TimelineKindTickSystem>();
            var chimes = world.CreateSystem<ChimesSystem>();
            using var direction = entities.CreateEntityQuery(typeof(TimelineStep));
            var row = entities.CreateEntity(typeof(global::Tl.Unity.Playback), typeof(TimelineRequest), typeof(TimelinePlaying), typeof(TimelineEvent<Chime>));
            entities.GetBuffer<TimelineRequest>(row).Add(TimelineRequest.Start(0, 1, 0));
            var heard = new List<string>();
            for (var step = 0; step < 24; step++)
            {
                direction.SetSingleton(new TimelineStep { Forward = step < 12 });
                reach.Update(world.Unmanaged);
                tick.Update(world.Unmanaged);
                chimes.Update(world.Unmanaged);
                entities.CompleteAllTrackedJobs();
                foreach (var chime in entities.GetBuffer<TimelineEvent<Chime>>(row))
                    heard.Add($"{step}: {chime.Record.Value.Number}" + (chime.Record.Value.Sign < 0 ? " back" : ""));
            }
            Assert.AreEqual("1: 1, 2: -1, 5: 2, 5: -2, 7: 3, 7: -3, 9: 1, 10: -1, 13: -1 back, 14: 1 back, 16: 3 back, 16: -3 back, 18: 2 back, 18: -2 back, 21: -1 back, 22: 1 back", string.Join(", ", heard));
        }
    }
}
