#if TL_ENTITIES || TL_STANDIN
using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Jobs;

namespace Tl.Unity
{
    internal static unsafe class RewindRun
    {
        internal static TlRewindBuffer Open(EntityManager manager, Entity entity, bool created = false)
        {
            var asked = manager.GetComponentData<TlRewind>(entity);
            var world = RewindWorld.Create(Math.Max(1, asked.Ticks), Math.Max(0, asked.MaxBytes));
            (world->Switch, world->Access) = (entity, manager.World.GetOrCreateSystem<RewindAccessSystem>());
            world->Handovers = !manager.HasComponent<TlKeepHandovers>(entity);
            if (world->Handovers) manager.AddComponent<TlKeepHandovers>(entity);
            var addsRequests = !manager.HasBuffer<TlRewindRequest>(entity);
            if (addsRequests) manager.AddBuffer<TlRewindRequest>(entity);
            const EntityQueryOptions systems = EntityQueryOptions.IncludeSystems;
            world->Library = new EntityQueryBuilder(Allocator.Temp).WithAll<TimelineLibrary>().Build(manager);
            world->Step = new EntityQueryBuilder(Allocator.Temp).WithAllRW<TimelineStep>().Build(manager);
            world->Dense = new EntityQueryBuilder(Allocator.Temp).WithAllRW<TimelineDense>().WithOptions(systems).Build(manager);
            world->Clock = new EntityQueryBuilder(Allocator.Temp).WithAllRW<TimelineKindClock>().WithOptions(systems).Build(manager);
            world->Ticker = new EntityQueryBuilder(Allocator.Temp).WithAll<TimelineKindTick>().WithOptions(systems).Build(manager);
            world->Params = new EntityQueryBuilder(Allocator.Temp).WithAll<TimelineParams>().Build(manager);
            world->Closed = new EntityQueryBuilder(Allocator.Temp).WithAllRW<ClosedPlayback>().Build(manager);
            var buffer = new TlRewindBuffer { World = world };
            manager.AddComponentData(entity, buffer);
            try
            {
                Prepare(manager, world);
            }
            catch
            {
                Close(manager, world);
                if (created) manager.DestroyEntity(entity);
                else if (addsRequests) manager.RemoveComponent<TlRewindRequest>(entity);
                throw;
            }
            Begin(manager, world);
            return buffer;
        }

        static EntityStorageInfoLookup Storage(EntityManager manager, RewindWorld* world) => manager.WorldUnmanaged.ResolveSystemStateRef(world->Access).GetEntityStorageInfoLookup();

        internal static void Close(EntityManager manager, RewindWorld* world)
        {
            if (world == null) return;
            manager.CompleteAllTrackedJobs();
            world->Job.Complete();
            if (world->Looking) GoTo(manager, world, world->Latest);
            Dig(manager, world, int.MaxValue);
            var (entity, handovers) = (world->Switch, world->Handovers);
            Forget(world);
            foreach (var query in new[] { world->Library, world->Step, world->Dense, world->Clock, world->Closed, world->Ticker, world->Params }) query.Dispose();
            RewindWorld.Release(world);
            if (!manager.Exists(entity)) return;
            manager.RemoveComponent<TlRewindBuffer>(entity);
            if (handovers && manager.HasComponent<TlKeepHandovers>(entity)) manager.RemoveComponent<TlKeepHandovers>(entity);
        }

        internal static void Keep(RewindWorld* world, ComponentType type, bool keep)
        {
            if (world->Looking) throw new InvalidOperationException("The world is showing the past. Call Return to come back to the present, or Resume to play on from here.");
            world->Job.Complete();
            for (var i = world->Kept.Length - 1; i >= 0; i--) if (world->Kept[i].Type.TypeIndex == type.TypeIndex) world->Kept.RemoveAt(i);
            for (var i = world->Left.Length - 1; i >= 0; i--) if (world->Left[i].TypeIndex == type.TypeIndex) world->Left.RemoveAt(i);
            if (keep) world->Kept.Add(Describe(type, false));
            else world->Left.Add(type);
            world->Stale = true;
        }

        static RewindType Describe(ComponentType type, bool grows)
        {
            var info = TypeManager.GetTypeInfo(type.TypeIndex);
            var buffer = type.IsBuffer;
            return new RewindType
            {
                Type = type,
                Units = new RewindUnits(info.IsZeroSized ? 0 : buffer ? info.ElementSize : info.TypeSize),
                Shape = buffer ? RewindShape.Buffer : RewindShape.Column,
                Switches = type.IsEnableable,
                Grows = grows,
            };
        }

        static void Learn(EntityManager manager, RewindWorld* world)
        {
            world->Types.Clear();
            var registry = KindRegistry.Discover();
            var types = new List<RewindType>();

            void Add(Type type, bool grows = false)
            {
                if (type == null) return;
                var component = ComponentType.ReadWrite(type);
                for (var i = 0; i < world->Left.Length; i++) if (world->Left[i].TypeIndex == component.TypeIndex) return;
                for (var i = 0; i < types.Count; i++) if (types[i].Type.TypeIndex == component.TypeIndex) return;
                types.Add(Describe(component, grows || component.IsBuffer));
            }

            Add(typeof(Playback));
            Add(typeof(TimelineRequest));
            Add(typeof(TimelinePlaying), true);
            Add(typeof(TimelineHorizon), true);
            Add(typeof(TimelineClock), true);
            Add(typeof(PlaybackDue));
            Add(typeof(PlaybackSideState));
            Add(typeof(PlaybackCrossing));
            Add(typeof(DeferredKindPulse));
            Add(typeof(KindEntryProvenance));
            var kinds = world->Library.IsEmptyIgnoreFilter ? default : world->Library.GetSingleton<TimelineLibrary>().Kinds;
            for (var k = 0; k < kinds.KindCount; k++)
            {
                if ((kinds.Bound & (1ul << k)) == 0) continue;
                var r = registry.IndexOf(kinds.Sec.NameOf(k));
                if (r < 0) continue;
                var kind = registry[r];
                Add(kind.Entry);
                Add(kind.Active, true);
                Add(kind.Enabled);
                foreach (var column in kind.Columns) Add(column);
            }
            for (var i = 0; i < world->Kept.Length; i++)
            {
                var kept = world->Kept[i];
                if (!types.Exists(type => type.Type.TypeIndex == kept.Type.TypeIndex)) types.Add(kept);
            }
            foreach (var events in registry.EventBuffers)
            {
                var type = Describe(ComponentType.ReadWrite(events), true);
                type.Shape = RewindShape.Event;
                types.Add(type);
            }
            var plain = types.FindAll(type => type.Shape != RewindShape.Event && !type.Switches);
            var switched = types.FindAll(type => type.Switches && IsKept(world, type));
            foreach (var pair in registry.RewindCompanions)
            {
                var column = ComponentType.ReadWrite(pair.Column);
                if (types.Exists(type => type.Type.TypeIndex == column.TypeIndex)) Add(pair.Companion);
            }
            if (types.Count > RewindHandles.Capacity) throw new InvalidOperationException($"The rewind buffer keeps at most {RewindHandles.Capacity} component types, and this world has {types.Count}. Leave some out with Leave.");
            var picked = ComponentType.ReadWrite<TlPickedRun>();
            var hasPicked = false;
            foreach (var type in types)
            {
                if (type.Type.TypeIndex != picked.TypeIndex) continue;
                if (hasPicked || type.Shape != RewindShape.Buffer || type.Grows || type.Switches)
                    throw new InvalidOperationException("TlPickedRun must be kept as an ordinary buffer with its historical presence.");
                hasPicked = true;
            }
            var leftPicked = false;
            for (var i = 0; i < world->Left.Length; i++) if (world->Left[i].TypeIndex == picked.TypeIndex) leftPicked = true;
            if (!hasPicked && !leftPicked)
            {
                var route = Describe(picked, false);
                types.Add(route);
                plain.Add(route);
            }
            foreach (var type in types) world->Types.Add(type);
            Forget(world);
            for (var from = 0; from == 0 || from < switched.Count; from += 8)
            {
                var asked = plain.ConvertAll(type => type.Type);
                for (var i = from; i < switched.Count && i < from + 8; i++) asked.Add(switched[i].Type);
                world->Sets.Add(manager.CreateEntityQuery(new EntityQueryDesc
                {
                    Any = asked.ToArray(),
                    None = new[] { ComponentType.ReadOnly<TlRewind>() },
                    Options = EntityQueryOptions.IncludeDisabledEntities | EntityQueryOptions.IgnoreComponentEnabledState,
                }));
            }
        }

        static bool IsKept(RewindWorld* world, RewindType type)
        {
            for (var i = 0; i < world->Kept.Length; i++) if (world->Kept[i].Type.TypeIndex == type.Type.TypeIndex) return true;
            return false;
        }

        static void Forget(RewindWorld* world)
        {
            for (var i = 0; i < world->Sets.Length; i++) world->Sets[i].Dispose();
            world->Sets.Clear();
        }

        internal static bool IsStale(RewindWorld* world) => world->Stale || world->Generation != GenerationOf(world);

        static uint GenerationOf(RewindWorld* world) => world->Library.IsEmptyIgnoreFilter ? 0 : world->Library.GetSingleton<TimelineLibrary>().Generation;

        internal static void Restart(EntityManager manager, RewindWorld* world)
        {
            Prepare(manager, world);
            Begin(manager, world);
        }

        static void Prepare(EntityManager manager, RewindWorld* world)
        {
            manager.CompleteAllTrackedJobs();
            world->Job.Complete();
            Dig(manager, world, int.MaxValue);
            world->Clear();
            Learn(manager, world);
        }

        static void Begin(EntityManager manager, RewindWorld* world)
        {
            (world->Stale, world->Generation) = (false, GenerationOf(world));
            (world->Oldest, world->Now, world->Looking) = (world->Latest, world->Latest, false);
            Bind(world);
            Compare(manager, world, false);
        }

        static bool Fits(RewindWorld* world)
        {
            var header = world->Params.IsEmptyIgnoreFilter ? null : world->Params.GetSingleton<TimelineParams>().Rows.Header;
            return header == null ? world->Layouts.Count == 0 : header->Count == world->Layouts.Count && header->Stride * sizeof(int) == world->Values.Size;
        }

        internal static void Bind(RewindWorld* world)
        {
            var header = world->Params.IsEmptyIgnoreFilter ? null : world->Params.GetSingleton<TimelineParams>().Rows.Header;
            int count = header == null ? 0 : header->Count, size = header == null ? 0 : header->Stride * sizeof(int);
            if (count != world->Layouts.Count || count != 0 && size != world->Values.Size)
            {
                world->Job.Complete();
                world->Oldest = world->Latest;
                world->Values.Close(world);
                world->Layouts.Close(world);
                if (count == 0) return;
                world->Values.Open(world, header->Values, size, count);
                world->Layouts.Open(world, header->Layouts, sizeof(int), count);
            }
            if (count == 0) return;
            world->Values.Live = (byte*)header->Values;
            world->Layouts.Live = (byte*)header->Layouts;
        }

        internal static void Record(EntityManager manager, RewindWorld* world)
        {
            if (world->Looking) throw new InvalidOperationException("The world is showing the past. Call Return to come back to the present, or Resume to play on from here.");
            manager.CompleteAllTrackedJobs();
            world->Job.Complete();
            if (IsStale(world))
            {
                world->Latest++;
                Restart(manager, world);
                return;
            }
            Advance(world);
            Compare(manager, world, true);
            Dig(manager, world, world->Oldest);
        }

        internal static void Advance(RewindWorld* world)
        {
            Bind(world);
            world->Now = ++world->Latest;
            if (world->Latest - world->Oldest > world->Ticks) world->Oldest = world->Latest - world->Ticks;
            if (world->MaxBytes != 0 && world->Bytes > world->MaxBytes && world->Oldest < world->Latest) world->Oldest += Math.Max(1, (world->Latest - world->Oldest) / 16);
        }

        static void Compare(EntityManager manager, RewindWorld* world, bool keeps)
        {
            var handles = default(RewindHandles);
            for (var i = 0; i < world->Types.Length; i++) *RewindHandles.At(&handles, i) = manager.GetDynamicComponentTypeHandle(ComponentType.ReadOnly(world->Types[i].Type.TypeIndex));
            Schedule(world, ref handles, manager.GetEntityTypeHandle(), Storage(manager, world), manager.GetComponentTypeHandle<TlDestroyed>(true), manager.GetComponentTypeHandle<Disabled>(true), manager.GlobalSystemVersion, keeps, default).Complete();
        }

        internal static JobHandle Schedule(RewindWorld* world, ref RewindHandles handles, EntityTypeHandle entities, EntityStorageInfoLookup storage, ComponentTypeHandle<TlDestroyed> destroyed, ComponentTypeHandle<Disabled> disabled, uint version, bool keeps, JobHandle dependency)
        {
            var tick = world->Latest;
            var frame = new RewindFrameJob { World = world, Tick = tick };
            if (!world->Step.IsEmptyIgnoreFilter) frame.Frame.Forward = world->Step.GetSingleton<TimelineStep>().Forward;
            if (!world->Dense.IsEmptyIgnoreFilter)
            {
                var dense = world->Dense.GetSingleton<TimelineDense>();
                (frame.Frame.Clock, frame.Frame.Direction, frame.Frame.Sequence) = (dense.Clock, dense.Direction, dense.Sequence);
            }
            if (!world->Clock.IsEmptyIgnoreFilter)
            {
                var clock = world->Clock.GetSingleton<TimelineKindClock>();
                (frame.Frame.Now, frame.Frame.GlideStepDir, frame.Frame.GlideLimit) = (clock.Now, clock.GlideStepDir, clock.GlideLimit);
            }
            if (!world->Ticker.IsEmptyIgnoreFilter) frame.Counters = world->Ticker.GetSingleton<TimelineKindTick>().Counters;
            if (!world->Library.IsEmptyIgnoreFilter) frame.Index = world->Library.GetSingleton<TimelineLibrary>().Kinds;
            if (frame.Index.Dense != null) (frame.Walked, frame.Walk) = (frame.Index.Dense->WalkedLanes, frame.Index.Dense->WalkSequence);
            var job = dependency;
            for (var i = 0; i < world->Sets.Length; i++) job = new RewindSurveyJob { World = world, EntityHandle = entities, Tick = tick }.Schedule(world->Sets[i], job);
            job = new RewindRecordJob { World = world, Handles = handles, Storage = storage, DestroyedHandle = destroyed, DisabledHandle = disabled, Tick = tick, Version = version, Keeps = keeps }.Schedule(&world->BlockCount, 4, job);
            job = new RewindTidyJob { World = world, Version = version }.Schedule(job);
            job = RewindParamJob.Record(world, tick, keeps, job);
            return world->Job = frame.Schedule(job);
        }

        internal static void ComeBack(EntityManager manager)
        {
            using var open = manager.CreateEntityQuery(ComponentType.ReadOnly<TlRewindBuffer>());
            if (open.IsEmptyIgnoreFilter) return;
            var world = open.GetSingleton<TlRewindBuffer>().World;
            if (!world->Looking) return;
            if (Fits(world)) GoTo(manager, world, world->Latest);
            else Resume(manager, world);
        }

        internal static bool GoTo(EntityManager manager, RewindWorld* world, long asked)
        {
            manager.CompleteAllTrackedJobs();
            world->Job.Complete();
            if (asked < world->Oldest || asked > world->Latest) return false;
            var tick = (int)asked;
            if (IsStale(world)) return tick == world->Latest && !world->Looking;
            if (world->Looking)
            {
                if (!Fits(world))
                {
                    if (tick != world->Latest) return false;
                    throw new InvalidOperationException("The parameter table was replaced by one of another size while the world showed the past, so the present can't be brought back. Call Resume to play on from the tick you look at.");
                }
                Bind(world);
            }
            if (!world->Looking)
            {
                Bind(world);
                if (tick < world->Oldest) return false;
                Compare(manager, world, world->Latest != world->Oldest);
                Hold(world, false);
            }
            var from = world->Now;
            if (tick == from && !world->Looking)
            {
                Hold(world, true);
                return true;
            }
            Live(manager, world, from, tick);
            Land(manager, world, from, tick);
            Rest(world, tick);
            world->Now = tick;
            world->Looking = tick != world->Latest;
            if (!world->Looking) Hold(world, true);
            return true;
        }

        static void Hold(RewindWorld* world, bool back)
        {
            if (world->Ticker.IsEmptyIgnoreFilter) return;
            var tick = world->Ticker.GetSingleton<TimelineKindTick>();
            if (!tick.IsCreated) return;
            for (var i = 0; i < tick.Writers->Length; i++) tick.Writers->ElementAt(i).Complete();
            tick.Writers->Clear();
            if (!back)
            {
                world->Sent.AddRange(*tick.Senders);
                tick.Senders->Clear();
                return;
            }
            for (var i = 0; i < tick.Senders->Length; i++) tick.Senders->ElementAt(i).Dispose();
            tick.Senders->Clear();
            tick.Senders->AddRange(world->Sent);
            world->Sent.Clear();
        }

        static void Live(EntityManager manager, RewindWorld* world, int from, int to)
        {
            using var lives = new NativeList<Entity>(Allocator.TempJob);
            using var dies = new NativeList<Entity>(Allocator.TempJob);
            using var hides = new NativeList<Entity>(Allocator.TempJob);
            using var shows = new NativeList<Entity>(Allocator.TempJob);
            using var parts = new NativeList<RewindPart>(Allocator.TempJob);
            new RewindLifeJob { World = world, From = from, To = to, Lives = lives, Dies = dies, Hides = hides, Shows = shows, Parts = parts }.Run();
            world->Missing = 0;
            foreach (var entity in dies) if (manager.Exists(entity)) Hide(manager, entity);
            foreach (var entity in lives)
            {
                if (manager.Exists(entity)) Show(manager, entity);
                else world->Missing++;
            }
            foreach (var entity in hides) if (manager.Exists(entity)) manager.AddComponent<Disabled>(entity);
            foreach (var entity in shows) if (manager.Exists(entity)) manager.RemoveComponent<Disabled>(entity);
            foreach (var part in parts)
            {
                if (!manager.Exists(part.Entity)) continue;
                var type = world->Types[part.Type].Type;
                if (part.Add) manager.AddComponent(part.Entity, type);
                else manager.RemoveComponent(part.Entity, type);
            }
        }

        static void Hide(EntityManager manager, Entity entity)
        {
            manager.AddComponent<TlDestroyed>(entity);
            Switch(manager, entity, false);
        }

        static void Show(EntityManager manager, Entity entity)
        {
            manager.RemoveComponent<TlDestroyed>(entity);
            Switch(manager, entity, true);
        }

        static void Switch(EntityManager manager, Entity entity, bool on)
        {
            if (!manager.HasBuffer<LinkedEntityGroup>(entity))
            {
                if (on) manager.RemoveComponent<Disabled>(entity);
                else manager.AddComponent<Disabled>(entity);
                return;
            }
            using var group = manager.GetBuffer<LinkedEntityGroup>(entity, true).ToNativeArray(Allocator.Temp);
            foreach (var member in group)
            {
                if (!manager.Exists(member.Value)) continue;
                if (on) manager.RemoveComponent<Disabled>(member.Value);
                else manager.AddComponent<Disabled>(member.Value);
            }
        }

        static void Land(EntityManager manager, RewindWorld* world, int from, int to)
        {
            var handles = default(RewindHandles);
            for (var i = 0; i < world->Types.Length; i++) *RewindHandles.At(&handles, i) = manager.GetDynamicComponentTypeHandle(world->Types[i].Type);
            var version = manager.GlobalSystemVersion;
            var job = new RewindLandJob { World = world, Handles = handles, Storage = Storage(manager, world), From = from, To = to, Version = version };
            job.Schedule(world->BlockCount, 4).Complete();
            job.Last = true;
            job.Run(world->BlockCount);
            RewindParamJob.Land(world, from, to);
            world->Landed = version;
            world->Access.Update(manager.WorldUnmanaged);
        }

        static void Rest(RewindWorld* world, int tick)
        {
            var frame = world->FrameOf(tick);
            if (!world->Step.IsEmptyIgnoreFilter) world->Step.SetSingleton(new TimelineStep { Forward = frame->Forward });
            if (!world->Clock.IsEmptyIgnoreFilter) world->Clock.SetSingleton(new TimelineKindClock { Now = frame->Now, GlideStepDir = frame->GlideStepDir, GlideLimit = frame->GlideLimit });
            var index = world->Library.IsEmptyIgnoreFilter ? default : world->Library.GetSingleton<TimelineLibrary>().Kinds;
            if (frame->Kinds != null) RewindKinds.Load(in index, frame->Kinds);
            if (!world->Dense.IsEmptyIgnoreFilter)
            {
                var dense = world->Dense.GetSingleton<TimelineDense>();
                (dense.Clock, dense.Direction, dense.Sequence) = (frame->Clock, frame->Direction, frame->Sequence);
                if (dense.World != null) dense.World->Rebase(in index, in dense);
                world->Dense.SetSingleton(dense);
            }
            if (!world->Ticker.IsEmptyIgnoreFilter)
            {
                var counters = world->Ticker.GetSingleton<TimelineKindTick>().Counters;
                for (var i = 0; counters != null && i < KindCounter.Count; i++) counters[i] = frame->Counters[i];
            }
            if (!world->Closed.IsEmptyIgnoreFilter) world->Closed.GetSingletonBuffer<ClosedPlayback>().Clear();
        }

        internal static void Resume(EntityManager manager, RewindWorld* world)
        {
            if (!world->Looking) return;
            manager.CompleteAllTrackedJobs();
            Bind(world);
            var tick = world->Now;
            new RewindCutJob { World = world, Tick = tick }.Schedule(world->BlockCount, 4).Complete();
            for (var later = tick + 1; later <= world->Latest; later++) world->Drop(world->FrameOf(later));
            for (var i = world->Graves.Length - 1; i >= 0; i--) if (world->Graves[i].Tick > tick) world->Graves.RemoveAt(i);
            world->Values.Cut(world, tick);
            world->Layouts.Cut(world, tick);
            world->Forget();
            (world->Latest, world->Oldest, world->Looking) = (tick, Math.Min(world->Oldest, tick), false);
            for (var i = 0; i < world->BlockCount; i++)
            {
                var block = world->Blocks[i];
                if (block == null) continue;
                var rows = block->Used.Without(block->Is);
                while (rows.Next(out var row))
                    if (block->Born[row] > tick && manager.Exists(block->Entities[row])) manager.DestroyEntity(block->Entities[row]);
            }
            Compare(manager, world, world->Latest != world->Oldest);
        }

        internal static void Bury(EntityManager manager, TlRewindBuffer buffer, Entity entity)
        {
            if (!manager.Exists(entity) || manager.HasComponent<TlDestroyed>(entity) && manager.HasComponent<Disabled>(entity)) return;
            Hide(manager, entity);
            buffer.World->Graves.Add(new RewindGrave { Tick = buffer.World->Latest + 1, Entity = entity });
        }

        internal static void Dig(EntityManager manager, RewindWorld* world, int oldest)
        {
            var done = 0;
            while (done < world->Graves.Length && world->Graves[done].Tick <= oldest) done++;
            for (var i = 0; i < done; i++) if (manager.Exists(world->Graves[i].Entity)) manager.DestroyEntity(world->Graves[i].Entity);
            if (done != 0) world->Graves.RemoveRange(0, done);
        }

        internal static bool Read(RewindWorld* world, Entity entity, ComponentType type, long tick, void* into)
        {
            world->Job.Complete();
            if (tick < world->Oldest || tick > world->Latest) return false;
            var id = world->IdOf(entity);
            if (id < 0) return false;
            var block = world->Blocks[id >> 7];
            var row = RewindRows.One(id & 127);
            if ((RewindBytes.Then(in block->Lived, (int)tick, block->Is) & row).None) return false;
            for (var i = 0; i < block->Tracks; i++)
            {
                var track = block->Track + i;
                if (world->Types[track->Type].Type.TypeIndex != type.TypeIndex) continue;
                if ((RewindBytes.Then(in track->Owned, (int)tick, track->Has) & row).None) return false;
                var index = stackalloc int[RewindWorld.Room];
                var done = stackalloc ulong[RewindWorld.Room];
                index[id & 127] = 0;
                if (world->Types[track->Type].Size != 0) RewindBytes.Columns(block, track, block->PageAfter((int)tick), in world->Types.ElementAt(track->Type).Units, world->Latest, (int)tick, row, row, (byte*)into, index, done);
                return true;
            }
            return false;
        }
    }
}
#endif
