using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Tl.Gen.Tlb;
using Tl.Unity;
using Unity.Collections;
using Unity.Core;
using Unity.Entities;

namespace Tl.Testing
{
    sealed class Rehearsal : IDisposable
    {
        const string Name = "sample";
        const ushort Sample = 1;

        readonly World world;
        readonly EntityManager manager;
        readonly Cast cast = new Cast();
        readonly Stage stage;
        readonly TlLibrary library;
        readonly SimulationSystemGroup simulation;
        readonly EntityQuery direction;
        readonly float step;
        TlRewindBuffer buffer;
        long recorded;

        public Rehearsal(Action<Stage> sample, uint rate, bool loops, int copies)
        {
            step = 1f / rate;
            world = new World("Tl goes back");
            manager = world.EntityManager;
            try
            {
                direction = manager.CreateEntityQuery(typeof(TimelineStep));
                stage = new Stage(manager);
                sample(stage);
                foreach (var entity in Everything()) cast.Names.Add(entity, manager.GetName(entity));
                stage.Repeat(copies);
                library = Bake(sample, rate, loops ? (uint)End + 2 : ushort.MaxValue / 2, loops);
                library.Publish(manager);
                DefaultWorldInitialization.AddSystemsToRootLevelSystemGroups(world, DefaultWorldInitialization.GetAllSystems(WorldSystemFilterFlags.Default).Where(IsPlayed).ToArray());
                simulation = world.GetExistingSystemManaged<SimulationSystemGroup>();
                world.GetExistingSystemManaged<FixedStepSimulationSystemGroup>().RateManager = null;
                manager.AddComponent(stage.Player, new ComponentTypeSet(typeof(Tl.Unity.Playback), typeof(TimelineRequest), typeof(TimelinePlaying)));
                manager.SetComponentEnabled<TimelinePlaying>(stage.Player, false);
                AddWhatTheTimelineNeeds();
                Step();
                foreach (var entity in Everything())
                    if (!cast.Names.ContainsKey(entity)) cast.Background.Add(entity);
                manager.GetBuffer<TimelineRequest>(stage.Player).Add(TimelineRequest.Start(0, Sample, 0));
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public int End => stage.End;

        public bool Plays(Type clip) => stage.Plays(clip) || clip.IsDefined(typeof(TlKindAttribute));

        public bool PlaysClip(Type type) => stage.Tracks.Any(track => track.Clips.Any(clip => clip.Type == type && clip.Start < clip.End))
            || stage.Markers.Any(marker => marker.Type == type);

        public void Step(bool isForward = true)
        {
            direction.SetSingleton(new TimelineStep { Forward = isForward });
            world.SetTime(new TimeData(world.Time.ElapsedTime + step, step));
            simulation.Update();
            manager.CompleteAllTrackedJobs();
        }

        public void SetSpeed(int sixteenths) => manager.GetBuffer<TimelineRequest>(stage.Player).SetSpeed(Sample, (ushort)sixteenths);

        public WorldState Look() => WorldState.Of(manager, cast);

        public void Record(int ticks)
        {
            buffer = stage.Kept.Aggregate(TlRewindBuffer.Create(manager, ticks), (made, keep) => keep(made));
            recorded = buffer.Now;
        }

        public bool GoTo(int tick) => buffer.GoTo(manager, recorded + tick);

        public void PlayOnFrom(int tick) => buffer.Rewind(manager, recorded + tick);

        public void Dispose()
        {
            world.Dispose();
            library?.Dispose();
        }

        unsafe void AddWhatTheTimelineNeeds()
        {
            var kinds = library.Component.Kinds;
            TlKindReachSystem.Add(manager, in kinds, stage.Player, kinds.Closure[Sample - 1]);
            for (var kind = 0; kind < kinds.KindCount; kind++)
            {
                cast.TlsOwn.Add(kinds.EntryTypes[kind].GetManagedType());
                cast.TlsOwn.Add(kinds.ActiveTypes[kind].GetManagedType());
            }
        }

        Entity[] Everything()
        {
            using var all = manager.GetAllEntities(Allocator.Temp);
            return all.ToArray();
        }

        TlLibrary Bake(Action<Stage> sample, uint rate, uint duration, bool loops)
        {
            var timeline = new TypedTimeline { Name = Name, Duration = duration, Loops = loops };
            timeline.Tracks.AddRange(stage.Tracks);
            timeline.Markers.AddRange(stage.Markers);
            var manifest = LibraryBake.Manifest(new List<string> { Name }, new List<string>(), rate);
            var tlb = LibraryBake.BakeTyped(timeline, manifest);
            var kinds = LibraryBake.Kinds(Libraries.Behind(stage.Types.Select(type => type.Assembly).Append(sample.Method.DeclaringType.Assembly)));
            var part = new LibraryPart { Name = Name, Tlb = tlb, Kinds = LibraryBake.KindPayload(Name, tlb, kinds) };
            return TlLibrary.FromBytes(LibraryAssembler.Assemble(new List<LibraryPart> { part }, rate, LibrarySettings.Default));
        }

        static bool IsPlayed(Type system)
        {
            var name = (system.IsGenericType ? system.GenericTypeArguments[0] : system).Assembly.GetName().Name;
            if (name.StartsWith("Unity.Entities.Graphics", StringComparison.Ordinal) || name.StartsWith("Unity.Scenes", StringComparison.Ordinal)) return false;
            for (var group = system; group != null; group = group.GetCustomAttributes<UpdateInGroupAttribute>().FirstOrDefault()?.GroupType)
                if (group == typeof(PresentationSystemGroup)) return false;
            return true;
        }
    }
}
