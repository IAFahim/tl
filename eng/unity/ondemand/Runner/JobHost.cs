using Tl;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using OnDemandHost;

[assembly: RegisterGenericJobType(typeof(ReadJob<ArenaRow, ArenaRow>))]
[assembly: RegisterGenericJobType(typeof(ReadJob<OreRow, OreRow>))]
[assembly: RegisterGenericJobType(typeof(ReadJob<MixRow, MixRow>))]
[assembly: RegisterGenericJobType(typeof(ReadJob<HarborRow, HarborRow>))]
[assembly: RegisterGenericJobType(typeof(ReadJob<FighterRow, FighterRow>))]
[assembly: RegisterGenericJobType(typeof(ReadJob<FighterRow, KindPure.Motion>))]
[assembly: RegisterGenericJobType(typeof(ReadJob<FighterRow, KindPure.Health>))]

namespace OnDemandHost
{
    [BurstCompile(FloatMode = FloatMode.Strict, FloatPrecision = FloatPrecision.Standard)]
    public unsafe struct ReadJob<TRow, T> : IJobParallelFor where TRow : unmanaged, IOnDemandRow where T : unmanaged
    {
        [NativeDisableUnsafePtrRestriction] public OnDemandReader<TRow, T> Reader;
        [NativeDisableUnsafePtrRestriction] public int* Entities;
        [NativeDisableUnsafePtrRestriction] public T* Values;
        [NativeDisableUnsafePtrRestriction] public int* Managed;

        public void Execute(int i)
        {
            if (i == 0) Note(Managed);
            Values[i] = Reader[Entities == null ? i : Entities[i]];
        }

        [BurstDiscard]
        static void Note(int* managed) => ++*managed;
    }

    public sealed unsafe class JobHost : Host
    {
        readonly bool _workers;
        readonly int* _managed;

        public JobHost(bool workers)
        {
            _workers = workers;
            _managed = (int*)UnsafeUtility.Malloc(sizeof(int), sizeof(int), Allocator.Persistent);
            *_managed = 0;
        }

        public int RanAsManaged => *_managed;

        void Go<T>(T job, int count, int batch) where T : struct, IJobParallelFor
        {
            if (_workers) job.Schedule(count, batch).Complete();
            else job.Run(count);
        }

        public override void Read(OnDemandTable<ArenaRow> table, ArenaRow[] rows)
        {
            fixed (ArenaRow* to = rows) Go(new ReadJob<ArenaRow, ArenaRow> { Reader = table.Reader<ArenaRow>(), Values = to, Managed = _managed }, rows.Length, 16);
        }

        public override void Read(OnDemandTable<OreRow> table, OreRow[] rows)
        {
            fixed (OreRow* to = rows) Go(new ReadJob<OreRow, OreRow> { Reader = table.Reader<OreRow>(), Values = to, Managed = _managed }, rows.Length, 16);
        }

        public override void Read(OnDemandTable<MixRow> table, MixRow[] rows)
        {
            fixed (MixRow* to = rows) Go(new ReadJob<MixRow, MixRow> { Reader = table.Reader<MixRow>(), Values = to, Managed = _managed }, rows.Length, 16);
        }

        public override void Read(OnDemandTable<HarborRow> table, HarborRow[] rows)
        {
            fixed (HarborRow* to = rows) Go(new ReadJob<HarborRow, HarborRow> { Reader = table.Reader<HarborRow>(), Values = to, Managed = _managed }, rows.Length, 16);
        }

        public override void Read(OnDemandTable<FighterRow> table, FighterRow[] rows)
        {
            fixed (FighterRow* to = rows) Go(new ReadJob<FighterRow, FighterRow> { Reader = table.Reader<FighterRow>(), Values = to, Managed = _managed }, rows.Length, 16);
        }

        public override void Read(OnDemandTable<FighterRow> table, int[] entities, int count, KindPure.Motion[] values)
        {
            fixed (int* from = entities)
            fixed (KindPure.Motion* to = values)
                Go(new ReadJob<FighterRow, KindPure.Motion> { Reader = table.Reader<KindPure.Motion>(), Entities = from, Values = to, Managed = _managed }, count, 64);
        }

        public override void Read(OnDemandTable<FighterRow> table, int[] entities, int count, KindPure.Health[] values)
        {
            fixed (int* from = entities)
            fixed (KindPure.Health* to = values)
                Go(new ReadJob<FighterRow, KindPure.Health> { Reader = table.Reader<KindPure.Health>(), Entities = from, Values = to, Managed = _managed }, count, 64);
        }
    }
}
