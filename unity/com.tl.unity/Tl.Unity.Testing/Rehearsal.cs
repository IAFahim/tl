#nullable enable annotations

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
        readonly Assembly[] used;
        readonly Type[] systems;
        readonly ComponentType?[] eventBuffers;
        public int[] Delivered { get; }
        public bool UsesCustomTick => false;
        TlRewindBuffer buffer;
        long recorded;

        public Rehearsal(Action<Stage> sample, uint rate, bool loops, int copies, Type[] events, Func<Type, bool>? keep = null, bool preserveSetup = false)
        {
            step = 1f / rate;
            world = new World("Tl goes back");
            manager = world.EntityManager;
            eventBuffers = new ComponentType?[events.Length];
            Delivered = new int[events.Length];
            try
            {
                direction = manager.CreateEntityQuery(typeof(TimelineStep));
                stage = new Stage(manager);
                sample(stage);
                var initial = Everything();
                foreach (var entity in initial) cast.Names.Add(entity, manager.GetName(entity));
                for (var i = 0; i < stage.SetupSpawns.Count; i++)
                    if (cast.Names.TryGetValue(stage.SetupSpawns[i], out var name))
                        cast.AttributionNames.Add(stage.SetupSpawns[i], $"stage:{i}:{name}");
                var direct = initial.Where(entity => !cast.AttributionNames.ContainsKey(entity))
                    .OrderBy(entity => cast.Names[entity], StringComparer.Ordinal).ThenBy(entity => entity.Index).ThenBy(entity => entity.Version).ToArray();
                for (var i = 0; i < direct.Length; i++) cast.AttributionNames.Add(direct[i], $"direct:{i}:{cast.Names[direct[i]]}");
                stage.Repeat(copies);
                used = Libraries.Behind(stage.Types.Select(type => type.Assembly).Append(sample.Method.DeclaringType.Assembly));
                library = Bake(rate, loops ? (uint)End + 2 : ushort.MaxValue / 2, loops, keep);
                library.Publish(manager);
                systems = DefaultWorldInitialization.GetAllSystems(WorldSystemFilterFlags.Default).Where(IsPlayed).ToArray();
                DefaultWorldInitialization.AddSystemsToRootLevelSystemGroups(world, systems);
                simulation = world.GetExistingSystemManaged<SimulationSystemGroup>();
                world.GetExistingSystemManaged<FixedStepSimulationSystemGroup>().RateManager = null;
                manager.AddComponent(stage.Player, new ComponentTypeSet(typeof(Tl.Unity.Playback), typeof(TimelineRequest), typeof(TimelinePlaying)));
                manager.SetComponentEnabled<TimelinePlaying>(stage.Player, false);
                if (preserveSetup && keep != null)
                {
                    using var full = Bake(rate, loops ? (uint)End + 2 : ushort.MaxValue / 2, loops, null);
                    AddWhatTheTimelineNeeds(full);
                }
                AddWhatTheTimelineNeeds(library);
                AddEventBuffers(events);
                Step();
                Array.Clear(Delivered, 0, Delivered.Length);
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

        public static bool IsEvent(Type type) => type.IsConstructedGenericType && type.GetGenericTypeDefinition() == typeof(TimelineEvent<>);

        public bool Plays(Type clip) => stage.Plays(clip) || clip.IsDefined(typeof(TlKindAttribute)) && GoesBack.Runs(clip, stage, used, systems);

        public bool PlaysClip(Type type) => stage.Tracks.Any(track => track.Clips.Any(clip => clip.Type == type && clip.Start < clip.End))
            || stage.Markers.Any(marker => marker.Type == type);

        public void Step(bool isForward = true)
        {
            direction.SetSingleton(new TimelineStep { Forward = isForward });
            world.SetTime(new TimeData(world.Time.ElapsedTime + step, step));
            simulation.Update();
            manager.CompleteAllTrackedJobs();
            Deliveries();
        }

        public void SetSpeed(int sixteenths) => manager.GetBuffer<TimelineRequest>(stage.Player).SetSpeed(Sample, (ushort)sixteenths);

        public WorldState Look() => WorldState.Of(manager, cast);

        public void Record(int ticks)
        {
            buffer = stage.Kept.Aggregate(TlRewindBuffer.Create(manager, ticks), (made, keep) => keep(made));
            recorded = buffer.Now;
        }

        public bool GoTo(int tick)
        {
            var moved = buffer.GoTo(manager, recorded + tick);
            Deliveries();
            return moved;
        }

        public void PlayOnFrom(int tick)
        {
            buffer.Rewind(manager, recorded + tick);
            Deliveries();
        }

        void AddEventBuffers(Type[] events)
        {
            if (events.Length == 0) return;
            var registered = KindRegistry.Discover().EventBuffers;
            for (var i = 0; i < events.Length; i++)
            {
                if (!registered.Contains(events[i])) continue;
                var type = ComponentType.ReadWrite(events[i]);
                if (!manager.HasComponent(stage.Player, type)) manager.AddComponent(stage.Player, type);
                eventBuffers[i] = type;
            }
        }

        void Deliveries()
        {
            if (eventBuffers.Length == 0) return;
            Array.Clear(Delivered, 0, Delivered.Length);
            if (!manager.Exists(stage.Player)) return;
            var storage = manager.GetStorageInfo(stage.Player);
            for (var i = 0; i < eventBuffers.Length; i++)
            {
                if (!(eventBuffers[i] is ComponentType type) || !manager.HasComponent(stage.Player, type)) continue;
                var handle = manager.GetDynamicComponentTypeHandle(type);
                var buffer = storage.Chunk.GetUntypedBufferAccessor(ref handle);
                Delivered[i] = buffer.GetBufferLength(storage.IndexInChunk);
                if (Delivered[i] != 0) buffer.ResizeUninitialized(storage.IndexInChunk, 0);
            }
        }

        public void Dispose()
        {
            world.Dispose();
            library?.Dispose();
        }

        unsafe void AddWhatTheTimelineNeeds(TlLibrary source)
        {
            var kinds = source.Component.Kinds;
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

        TlLibrary Bake(uint rate, uint duration, bool loops, Func<Type, bool>? keep)
        {
            var timeline = new TypedTimeline { Name = Name, Duration = duration, Loops = loops };
            GoesBack.Fill(timeline, stage, keep);
            var manifest = LibraryBake.Manifest(new List<string> { Name }, new List<string>(), rate);
            var tlb = LibraryBake.BakeTyped(timeline, manifest);
            var kinds = LibraryBake.Kinds(used);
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
