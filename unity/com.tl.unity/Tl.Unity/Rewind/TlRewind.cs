#if TL_ENTITIES || TL_STANDIN
using System;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Jobs;

namespace Tl.Unity
{
    public struct TlRewind : IComponentData
    {
        public int Ticks;
        public long MaxBytes;
    }

    public enum TlRewindOp : byte { GoTo, Back, Forward, Return, Resume, Rewind }

    [InternalBufferCapacity(0)]
    public struct TlRewindRequest : IBufferElementData
    {
        public TlRewindOp Op;
        public long Tick;

        public static TlRewindRequest GoTo(long tick) => new TlRewindRequest { Op = TlRewindOp.GoTo, Tick = tick };
        public static TlRewindRequest Back(long ticks = 1) => new TlRewindRequest { Op = TlRewindOp.Back, Tick = ticks };
        public static TlRewindRequest Forward(long ticks = 1) => new TlRewindRequest { Op = TlRewindOp.Forward, Tick = ticks };
        public static TlRewindRequest Return() => new TlRewindRequest { Op = TlRewindOp.Return };
        public static TlRewindRequest Resume() => new TlRewindRequest { Op = TlRewindOp.Resume };
        public static TlRewindRequest Rewind(long tick) => new TlRewindRequest { Op = TlRewindOp.Rewind, Tick = tick };
    }

    public struct TlDestroyed : IComponentData
    {
    }

    public unsafe struct TlRewindBuffer : ICleanupComponentData
    {
        [NativeDisableUnsafePtrRestriction] internal RewindWorld* World;

        public bool IsCreated => World != null;
        public int RewindTicks => World->Ticks;
        public long Now => World->Now;
        public long Latest => World->Latest;
        public long Oldest => World->Oldest;
        public bool Looking => World->Looking;
        public bool Repeating => World->Repeating;
        public int Missing => World->Missing;

        public long NativeBytes
        {
            get
            {
                World->Job.Complete();
                return World->Bytes;
            }
        }

        public static TlRewindBuffer Create(EntityManager manager, int rewindTicks, long maxBytes = 0)
        {
            if (rewindTicks < 1) throw new ArgumentOutOfRangeException(nameof(rewindTicks), "Keep at least one tick.");
            if (maxBytes < 0) throw new ArgumentOutOfRangeException(nameof(maxBytes));
            var entity = manager.CreateEntity();
            manager.AddComponentData(entity, new TlRewind { Ticks = rewindTicks, MaxBytes = maxBytes });
            return RewindRun.Open(manager, entity, true);
        }

        public TlRewindBuffer Keep<T>() where T : unmanaged
        {
            RewindRun.Keep(World, ComponentType.ReadWrite<T>(), true);
            return this;
        }

        public TlRewindBuffer Leave<T>() where T : unmanaged
        {
            RewindRun.Keep(World, ComponentType.ReadWrite<T>(), false);
            return this;
        }

        public void Record(EntityManager manager) => RewindRun.Record(manager, World);

        public bool GoTo(EntityManager manager, long tick) => RewindRun.GoTo(manager, World, tick);

        public bool Back(EntityManager manager, long ticks = 1) => GoTo(manager, Now - ticks);

        public bool Forward(EntityManager manager, long ticks = 1) => Looking && GoTo(manager, Now + Math.Min(ticks, Latest - Now));

        public void Return(EntityManager manager) => GoTo(manager, Latest);

        public void Resume(EntityManager manager) => RewindRun.Resume(manager, World);

        public void Rewind(EntityManager manager, long tick)
        {
            if (!GoTo(manager, tick)) throw new ArgumentOutOfRangeException(nameof(tick), $"Tick {tick} can't be reached from tick {Latest}: this buffer can go back {Latest - Oldest} ticks now and keeps up to {RewindTicks}. Pass a larger rewindTicks to keep more.");
            Resume(manager);
        }

        public bool Again(EntityManager manager, long tick, Action step)
        {
            if (step == null) throw new ArgumentNullException(nameof(step));
            var latest = Latest;
            if (!GoTo(manager, tick)) return false;
            Resume(manager);
            var wasRepeating = Repeating;
            World->Repeating = true;
            try
            {
                while (Latest < latest)
                {
                    var before = Latest;
                    step();
                    if (Latest != before + 1 || Looking) throw new InvalidOperationException("The step must record once: update TlRewindRecordSystem or call Record.");
                }
            }
            finally { World->Repeating = wasRepeating; }
            return true;
        }

        public bool TryRead<T>(Entity entity, long tick, out T value) where T : unmanaged, IComponentData
        {
            value = default;
            return RewindRun.Read(World, entity, ComponentType.ReadOnly<T>(), tick, UnsafeUtility.AddressOf(ref value));
        }

        public void Dispose(EntityManager manager) => RewindRun.Close(manager, World);
    }

    public static class TlRewindEntities
    {
        public static void TlDestroy(this EntityManager manager, Entity entity)
        {
            using var switches = manager.CreateEntityQuery(ComponentType.ReadOnly<TlRewindBuffer>());
            if (switches.IsEmptyIgnoreFilter) manager.DestroyEntity(entity);
            else RewindRun.Bury(manager, switches.GetSingleton<TlRewindBuffer>(), entity);
        }

        public static void TlDestroy(this EntityCommandBuffer commands, Entity entity) => commands.AddComponent<TlDestroyed>(entity);

        public static void TlDestroy(this EntityCommandBuffer.ParallelWriter commands, int sortKey, Entity entity) => commands.AddComponent<TlDestroyed>(sortKey, entity);
    }
}
#endif
