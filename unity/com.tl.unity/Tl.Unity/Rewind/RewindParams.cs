#if TL_ENTITIES || TL_STANDIN
using Unity.Burst;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

namespace Tl.Unity
{
    internal unsafe struct RewindSpan
    {
        [NativeDisableUnsafePtrRestriction] internal byte* Live;
        [NativeDisableUnsafePtrRestriction] internal RewindBlock** Blocks;
        internal RewindUnits Units;
        internal int Count;

        internal readonly int Size => Units.Size;

        internal readonly int Length => Count + RewindWorld.Room - 1 >> 7;

        internal void Open(RewindWorld* world, void* live, int size, int count)
        {
            Live = (byte*)live;
            (Units, Count) = (new RewindUnits(size), count);
            Blocks = (RewindBlock**)world->Take((long)Length * sizeof(RewindBlock*));
            for (var i = 0; i < Length; i++)
            {
                var block = Blocks[i] = (RewindBlock*)world->Take(sizeof(RewindBlock));
                var rows = math.min(RewindWorld.Room, count - (i << 7));
                (block->Rows, block->Used, block->Tracks, block->TrackRoom) = (rows, RewindRows.First(rows), 1, 1);
                block->Track = (RewindTrack*)world->Take(sizeof(RewindTrack));
                block->Track->Shadow = (byte*)world->Take((long)rows * size);
                UnsafeUtility.MemCpy(block->Track->Shadow, At(i), (long)rows * size);
            }
        }

        internal readonly byte* At(int block) => Live + (long)(block << 7) * Size;

        internal void Close(RewindWorld* world)
        {
            for (var i = 0; Blocks != null && i < Length; i++)
            {
                world->Give(Blocks[i]->Track->Shadow, (long)Blocks[i]->Rows * Size);
                world->Free(Blocks[i]);
            }
            world->Give(Blocks, (long)Length * sizeof(RewindBlock*));
            this = default;
        }

        internal readonly void Record(RewindWorld* world, int at, int tick, bool keeps)
        {
            var block = Blocks[at];
            world->Age(block);
            var differs = stackalloc ulong[RewindWorld.Room];
            RewindBytes.Record(world, block, block->Track, in Units, At(at), null, block->Used, default, tick, keeps, true, differs);
        }

        internal readonly void Land(RewindWorld* world, int at, int from, int to)
        {
            var block = Blocks[at];
            var done = stackalloc ulong[RewindWorld.Room];
            RewindBytes.Columns(block, block->Track, block->PageAfter(math.min(from, to)), in Units, from, to, block->Used, world->Looking ? block->Used : default, At(at), null, done);
        }

        internal readonly void Cut(RewindWorld* world, int tick)
        {
            var done = stackalloc ulong[RewindWorld.Room];
            for (var i = 0; i < Length; i++)
            {
                var block = Blocks[i];
                RewindBytes.Columns(block, block->Track, block->PageAfter(tick), in Units, world->Latest, tick, block->Used, default, block->Track->Shadow, null, done);
                world->Cut(block, tick);
            }
        }
    }

    [BurstCompile]
    internal unsafe struct RewindParamJob : IJobParallelFor
    {
        [NativeDisableUnsafePtrRestriction] internal RewindWorld* World;
        internal int From, To;
        internal bool Keeps, Lands;

        internal static JobHandle Record(RewindWorld* world, int tick, bool keeps, JobHandle dependency)
        {
            var blocks = world->Values.Length + world->Layouts.Length;
            return blocks == 0 ? dependency : new RewindParamJob { World = world, To = tick, Keeps = keeps }.Schedule(blocks, 8, dependency);
        }

        internal static void Land(RewindWorld* world, int from, int to)
        {
            var blocks = world->Values.Length + world->Layouts.Length;
            if (blocks == 0) return;
            var landed = new RewindParamJob { World = world, From = from, To = to, Lands = true }.Schedule(blocks, 8);
            new RewindBoundJob { Header = world->Params.GetSingleton<TimelineParams>().Rows.Header }.Schedule(landed).Complete();
        }

        public void Execute(int at)
        {
            var values = World->Values.Length;
            ref var span = ref at < values ? ref World->Values : ref World->Layouts;
            if (at >= values) at -= values;
            if (Lands) span.Land(World, at, From, To);
            else span.Record(World, at, To, Keeps);
        }

        [BurstCompile]
        struct RewindBoundJob : IJob
        {
            [NativeDisableUnsafePtrRestriction] internal global::Tl.ParamHeader* Header;

            public void Execute()
            {
                var bound = 0;
                for (var from = 0; from < Header->Count; from += 64)
                {
                    var word = 0ul;
                    for (var i = math.min(64, Header->Count - from) - 1; i >= 0; i--) word = word << 1 | (Header->Layouts[from + i] != 0 ? 1ul : 0ul);
                    Header->Words[from >> 6] = word;
                    bound += math.countbits(word);
                }
                Header->Bound = bound;
            }
        }
    }
}
#endif
