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
        internal int Size, Count;

        internal readonly int Length => Count + RewindWorld.Room - 1 >> 7;

        internal void Open(RewindWorld* world, void* live, int size, int count)
        {
            Live = (byte*)live;
            (Size, Count) = (size, count);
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
            var track = block->Track;
            var live = At(at);
            world->Age(block);
            var changed = RewindBytes.Differ(live, track->Shadow, Size, block->Used, null);
            if (changed.None) return;
            if (keeps)
            {
                var record = changed;
                if (track->Since > RewindWorld.KeyAfter * block->Rows * Size) (record, track->Since) = (block->Used, 0);
                var data = world->Write(block, tick, record.Count * Size);
                track->Since += record.Count * Size + sizeof(RewindMark);
                track->Values.Add(world, new RewindMark { Tick = tick, Rows = record, Data = data });
                for (; record.Next(out var row); data += Size) RewindBytes.Copy(data, track->Shadow + (long)row * Size, Size);
            }
            while (changed.Next(out var row)) RewindBytes.Copy(track->Shadow + (long)row * Size, live + (long)row * Size, Size);
        }

        internal readonly void Land(RewindWorld* world, int at, int from, int to)
        {
            var block = Blocks[at];
            var rows = world->Looking ? block->Used : RewindBytes.Found(in block->Track->Values, math.min(from, to), block->Used);
            if (!rows.None) RewindBytes.Columns(block->Track, to, rows, Size, At(at), null);
        }

        internal readonly void Cut(RewindWorld* world, int tick)
        {
            for (var i = 0; i < Length; i++)
            {
                var block = Blocks[i];
                var rows = RewindBytes.Found(in block->Track->Values, tick, block->Used);
                if (!rows.None) RewindBytes.Columns(block->Track, tick, rows, Size, block->Track->Shadow, null);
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
