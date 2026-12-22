using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using KindPure;
using Tl.Unity;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Entities.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Jobs.LowLevel.Unsafe;
using Playback = Tl.Unity.Playback;

namespace PackProbe
{
    public enum Arm
    {
        Today,
        Floor,
        Gather,
        Insert,
        SideRows,
        SlotRows,
        GatherUser,
        AheadChunk,
        AheadRing,
        AheadPlain,
        AheadUser,
    }

    public unsafe struct Side
    {
        public ushort* Cells;
        public byte* Window;
        public int Columns, Lanes;
        public long Offset;
    }

    [BurstCompile(CompileSynchronously = true, FloatMode = FloatMode.Strict)]
    public unsafe struct TurnJob : IJob
    {
        [NativeDisableUnsafePtrRestriction] public Tables T;
        [NativeDisableUnsafePtrRestriction] public ulong* RowFrame;
        public Arm Arm;

        public void Execute()
        {
            for (var t = 0; t < T.Timelines; t++)
            {
                var duration = T.Duration[t];
                var now = T.Now[t] + 1;
                if (now == duration) now = 0;
                T.Now[t] = now;
                T.Base[t] = T.Start[t] + now;
                if (Arm == Arm.SlotRows) continue;
                if (Arm == Arm.SideRows)
                {
                    UnsafeUtility.MemCpy(RowFrame + T.First[t], T.Rows + T.Start[t] + now, duration * 8L);
                    continue;
                }
                if (Arm == Arm.Gather || Arm == Arm.Insert || Arm == Arm.GatherUser)
                {
                    UnsafeUtility.MemCpy(T.Frame + T.First[t], T.Words + T.Start[t] + now, duration * 2L);
                    continue;
                }
                var where = T.Where + T.First[t];
                var start = T.Start[t];
                for (var i = 0; i < duration; i++)
                {
                    var x = i + now;
                    where[i] = start + (x >= duration ? x - duration : x);
                }
            }
        }
    }

    [BurstCompile(CompileSynchronously = true, FloatMode = FloatMode.Strict)]
    public unsafe struct ProbeJob : IJobChunk
    {
        [NativeDisableUnsafePtrRestriction] public Tables T;
        [NativeDisableUnsafePtrRestriction] public Side* Sides;
        [NativeDisableUnsafePtrRestriction] public ulong* RowFrame;
        [NativeDisableUnsafePtrRestriction] public int* Bases;
        [NativeDisableUnsafePtrRestriction] public int* Managed;
        public long RingBytes;
        [NativeDisableUnsafePtrRestriction] public byte* Ring;
        public Arm Arm;
        public int Step;
        public ushort Clock;
        [ReadOnly] public BufferTypeHandle<Playback> Playbacks;
        public ComponentTypeHandle<Movement_MotionData> Motion;
        [ReadOnly] public ComponentTypeHandle<Movement_WalkStatData> WalkStat;
        [ReadOnly] public ComponentTypeHandle<Movement_JumpPowerData> JumpPower;
        public ComponentTypeHandle<Movement_StaminaData> Stamina;
        public ComponentTypeHandle<Vitals_HealthData> Health;

        [BurstDiscard]
        static void Mark(int* managed) => *managed = 1;

        byte* RecordAt(Side* side, int tick) => Arm == Arm.AheadChunk || Arm == Arm.AheadPlain || Arm == Arm.AheadUser
            ? side->Window + (long)tick * side->Lanes * 8
            : Ring + (long)(tick & 63) * RingBytes + side->Offset;

        [Unity.Burst.CompilerServices.SkipLocalsInit]
        public void Execute(in ArchetypeChunk chunk, int index, bool useEnabledMask, in v128 chunkEnabledMask)
        {
            Mark(Managed);
            var count = chunk.Count;
            var to = new Columns
            {
                Motion = (Motion*)chunk.GetComponentDataPtrRW(ref Motion),
                WalkStat = (WalkStat*)chunk.GetComponentDataPtrRO(ref WalkStat),
                JumpPower = (JumpPower*)chunk.GetComponentDataPtrRO(ref JumpPower),
                Stamina = (Stamina*)chunk.GetComponentDataPtrRW(ref Stamina),
                Health = (Health*)chunk.GetComponentDataPtrRW(ref Health),
            };
            var side = Sides + index;
            var memory = stackalloc byte[1024 + 64];
            var o = (ushort*)(((long)memory + 63) & ~63L);
            switch (Arm)
            {
                case Arm.Floor:
                    for (var i = 0; i < 512; i++) o[i] = 1;
                    break;
                case Arm.Gather:
                case Arm.GatherUser:
                    Kernels.Gather(side->Cells, side->Lanes, side->Columns, in T, o);
                    break;
                case Arm.Insert:
                    Kernels.Insert(side->Cells, side->Lanes, side->Columns, in T, o);
                    break;
                case Arm.SideRows:
                    Kernels.RowsOfCells(side->Cells, side->Lanes, side->Columns, count, in T, RowFrame, o);
                    break;
                case Arm.SlotRows:
                {
                    var buffers = chunk.GetBufferAccessorRO(ref Playbacks);
                    var slots = stackalloc Tl.Playback*[128];
                    var lengths = stackalloc int[128];
                    for (var e = 0; e < count; e++)
                    {
                        var buffer = buffers[e];
                        slots[e] = (Tl.Playback*)buffer.GetUnsafeReadOnlyPtr();
                        lengths[e] = buffer.Length;
                    }
                    var t = T;
                    t.Base = Bases;
                    Kernels.RowsOfSlots(slots, lengths, count, Clock, in t, o);
                    break;
                }
                default:
                {
                    var tick = Step - index & 63;
                    if (tick == 0 || Step == 1) Look(side, tick);
                    var record = (ushort*)RecordAt(side, Arm == Arm.AheadRing ? Step : tick);
                    var lanes = side->Lanes;
                    Finish(record, record + lanes, record + 2 * lanes, record + 3 * lanes, count, in to);
                    return;
                }
            }
            Finish(o, o + 128, o + 256, o + 384, count, in to);
        }

        void Finish(ushort* lift, ushort* damage, ushort* stat, ushort* key, int count, in Columns to)
        {
            if (Arm == Arm.GatherUser || Arm == Arm.AheadUser) Kernels.ApplyUser(lift, damage, stat, key, count, in T, to.Motion, to.WalkStat, to.JumpPower, to.Stamina, to.Health);
            else Kernels.Apply(lift, damage, stat, key, count, in T, in to);
        }

        [Unity.Burst.CompilerServices.SkipLocalsInit]
        void Look(Side* side, int tick)
        {
            var starts = stackalloc int[256];
            var memory = stackalloc byte[8 * 512 + 64];
            var rows = (ushort*)(((long)memory + 63) & ~63L);
            var to = stackalloc ushort*[8];
            var lanes = side->Lanes;
            var first = Arm == Arm.AheadRing ? Step : tick;
            for (var e = 0; e < lanes; e += 8)
            {
                for (var i = 0; i < 8; i++)
                {
                    for (var k = 0; k < side->Columns; k++) starts[k] = T.Where[side->Cells[k * lanes + e + i]];
                    if (Arm == Arm.AheadPlain) Kernels.AheadPlain(starts, side->Columns, in T, rows + i * 256);
                    else if (Arm == Arm.AheadRing) Kernels.AheadTwo(starts, side->Columns, in T, rows + i * 256);
                    else Kernels.Ahead(starts, side->Columns, in T, rows + i * 256);
                }
                for (var j = 0; j < 64 - tick; j += 8)
                    for (var field = 0; field < 4; field++)
                    {
                        for (var i = 0; i < 8; i++) to[i] = (ushort*)RecordAt(side, first + j + i) + field * lanes;
                        Kernels.Turn(rows + field * 64 + j, to, e);
                    }
            }
        }
    }

    public static unsafe class Bench
    {
        static StreamWriter s_log;

        static void Say(string text)
        {
            s_log.WriteLine("PackProbe: " + text);
            s_log.Flush();
        }

        static string Arg(string name, string fallback)
        {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i + 1 < args.Length; i++) if (args[i] == name) return args[i + 1];
            return fallback;
        }

        public static void Run()
        {
            using var log = s_log = new StreamWriter(Arg("-probeLog", "probe.log"), append: true);
            BurstCompiler.Options.EnableBurstCompileSynchronously = true;
            BurstCompiler.Options.EnableBurstSafetyChecks = false;
            JobsUtility.JobDebuggerEnabled = false;
            NativeLeakDetection.Mode = NativeLeakDetectionMode.Disabled;
            var most = JobsUtility.JobWorkerCount;
            Say("env unity=" + UnityEngine.Application.unityVersion + " burst=" + BurstCompiler.IsEnabled + " workers=" + most + " avx2=" + new Probe().HasAvx2());
            var library = PureShapeBench.Library(PureShapeBench.LiveTracks);
            var rounds = int.Parse(Arg("-probeRounds", "3"));
            foreach (var shape in Arg("-probeShapes", "10000x40,50000x100,1000000x2,1000000x4").Split(','))
            {
                var parts = shape.Split('x');
                using var probe = new Probe(library, int.Parse(parts[0]), int.Parse(parts[1]), Say);
                foreach (var workers in Arg("-probeWorkers", "0," + most).Split(',').Select(int.Parse))
                {
                    JobsUtility.JobWorkerCount = workers;
                    probe.Measure(workers, rounds);
                }
                JobsUtility.JobWorkerCount = most;
            }
        }
    }

    [BurstCompile(CompileSynchronously = true)]
    unsafe struct AvxJob : IJob
    {
        [NativeDisableUnsafePtrRestriction] public int* Has;
        public void Execute() => *Has = X86.Avx2.IsAvx2Supported ? 1 : 0;
    }

    public sealed unsafe class Probe : IDisposable
    {
        const int Warm = 72, Timed = 64;

        readonly PureWorld _game;
        readonly int _rows, _active;
        readonly Action<string> _say;
        readonly EntityQuery _query;
        Tables _tables;
        ulong* _rowFrame;
        int* _bases;
        int* _managed;
        Side* _sides;
        byte* _ring;
        long _ringBytes;
        int _chunks;
        ushort _clock;
        byte[] _columns;

        public Probe() { }

        public bool HasAvx2()
        {
            var has = 0;
            new AvxJob { Has = &has }.Run();
            return has != 0;
        }

        public Probe(byte[] library, int rows, int active, Action<string> say)
        {
            _rows = rows;
            _active = active;
            _say = say;
            var setup = Stopwatch.StartNew();
            _game = PureShapeBench.World(library, rows, active);
            _game.Step();
            _game.Entities.CompleteAllTrackedJobs();
            var setupMs = setup.Elapsed.TotalMilliseconds;
            for (var i = 0; i < 80; i++) _game.Step();
            _game.Entities.CompleteAllTrackedJobs();
            _query = _game.Entities.CreateEntityQuery(typeof(Playback), typeof(Movement_MotionData));
            using var published = _game.Entities.CreateEntityQuery(typeof(TimelineLibrary));
            _tables = Tables.Of(published.GetSingleton<TimelineLibrary>().Kinds);
            _rowFrame = (ulong*)UnsafeUtility.Malloc(_tables.Cells * 8L + 64, 64, Allocator.Persistent);
            UnsafeUtility.MemClear(_rowFrame, _tables.Cells * 8L + 64);
            _bases = (int*)UnsafeUtility.Malloc(_tables.Timelines * 4L, 64, Allocator.Persistent);
            _managed = (int*)UnsafeUtility.Malloc(4, 64, Allocator.Persistent);
            _chunks = _query.CalculateChunkCount();
            _sides = (Side*)UnsafeUtility.Malloc((long)_chunks * sizeof(Side), 64, Allocator.Persistent);
            using (var chunks = _query.ToArchetypeChunkArray(Allocator.Temp))
            {
                long offset = 0;
                for (var c = 0; c < _chunks; c++)
                {
                    var lanes = (chunks[c].Count + 15) & ~15;
                    _sides[c] = new Side { Lanes = lanes, Columns = active, Offset = offset, Cells = (ushort*)UnsafeUtility.Malloc(lanes * active * 2L, 64, Allocator.Persistent) };
                    offset += lanes * 8;
                }
                _ringBytes = (offset + 4095) & ~4095L;
                if (active >= 12)
                {
                    _ring = (byte*)UnsafeUtility.Malloc(_ringBytes * 64, 4096, Allocator.Persistent);
                    UnsafeUtility.MemClear(_ring, _ringBytes * 64);
                    for (var c = 0; c < _chunks; c++)
                    {
                        _sides[c].Window = (byte*)UnsafeUtility.Malloc(_sides[c].Lanes * 512L, 64, Allocator.Persistent);
                        UnsafeUtility.MemClear(_sides[c].Window, _sides[c].Lanes * 512L);
                    }
                }
            }
            _say(string.Format(CultureInfo.InvariantCulture, "shape rows={0} active={1} chunks={2} rowsPerChunk={3} dense={4} setupMs={5:F0} cells={6}", rows, active, _chunks, _game.Entities.GetChunk(_game.Rows[0]).Archetype.ChunkCapacity, _game.DenseRows(), setupMs, _tables.Cells));
        }

        void Load()
        {
            _tables.Reset();
            var dense = TimelineTicks.Dense(_game.Entities);
            _clock = dense.Clock;
            var playbacks = _game.Entities.GetBufferTypeHandle<Playback>(true);
            using var chunks = _query.ToArchetypeChunkArray(Allocator.Temp);
            var real = stackalloc Tl.Playback[256];
            for (var c = 0; c < _chunks; c++)
            {
                var rows = chunks[c].GetBufferAccessorRO(ref playbacks);
                var side = _sides + c;
                for (var i = 0; i < side->Lanes * side->Columns; i++) side->Cells[i] = Tables.Empty;
                for (var e = 0; e < rows.Length; e++)
                {
                    var n = rows[e].Length;
                    DenseSlots.Read(dense.Space, dense.Clock, (Tl.Playback*)rows[e].GetUnsafeReadOnlyPtr(), n, real);
                    for (var k = 0; k < n; k++)
                        if (real[k].Timeline != 0) side->Cells[k * side->Lanes + e] = (ushort)(_tables.First[real[k].Timeline - 1] + real[k].Tick);
                }
            }
        }

        ProbeJob Job(Arm arm, int step)
        {
            var e = _game.Entities;
            return new ProbeJob
            {
                T = _tables, Sides = _sides, RowFrame = _rowFrame, Bases = _bases, Managed = _managed, Ring = _ring, RingBytes = _ringBytes, Arm = arm, Step = step, Clock = _clock,
                Playbacks = e.GetBufferTypeHandle<Playback>(true),
                Motion = e.GetComponentTypeHandle<Movement_MotionData>(false),
                WalkStat = e.GetComponentTypeHandle<Movement_WalkStatData>(true),
                JumpPower = e.GetComponentTypeHandle<Movement_JumpPowerData>(true),
                Stamina = e.GetComponentTypeHandle<Movement_StaminaData>(false),
                Health = e.GetComponentTypeHandle<Vitals_HealthData>(false),
            };
        }

        void Copy(bool save)
        {
            var e = _game.Entities;
            e.CompleteAllTrackedJobs();
            _columns ??= new byte[_rows * 16L];
            var motion = e.GetComponentTypeHandle<Movement_MotionData>(false);
            var stamina = e.GetComponentTypeHandle<Movement_StaminaData>(false);
            var health = e.GetComponentTypeHandle<Vitals_HealthData>(false);
            using var chunks = _query.ToArchetypeChunkArray(Allocator.Temp);
            fixed (byte* memory = _columns)
            {
                var at = memory;
                foreach (var chunk in chunks)
                {
                    at = Move(save, at, chunk.GetComponentDataPtrRW(ref motion), chunk.Count * 8L);
                    at = Move(save, at, chunk.GetComponentDataPtrRW(ref stamina), chunk.Count * 4L);
                    at = Move(save, at, chunk.GetComponentDataPtrRW(ref health), chunk.Count * 4L);
                }
            }
        }

        static byte* Move(bool save, byte* at, void* column, long bytes)
        {
            if (save) UnsafeUtility.MemCpy(at, column, bytes);
            else UnsafeUtility.MemCpy(column, at, bytes);
            return at + bytes;
        }

        ulong Hash()
        {
            var e = _game.Entities;
            e.CompleteAllTrackedJobs();
            var motion = e.GetComponentTypeHandle<Movement_MotionData>(true);
            var stamina = e.GetComponentTypeHandle<Movement_StaminaData>(true);
            var health = e.GetComponentTypeHandle<Vitals_HealthData>(true);
            var hash = 0xcbf29ce484222325ul;
            using var chunks = _query.ToArchetypeChunkArray(Allocator.Temp);
            foreach (var chunk in chunks)
            {
                Fold(ref hash, chunk.GetComponentDataPtrRO(ref motion), chunk.Count * 2);
                Fold(ref hash, chunk.GetComponentDataPtrRO(ref stamina), chunk.Count);
                Fold(ref hash, chunk.GetComponentDataPtrRO(ref health), chunk.Count);
            }
            return hash;
        }

        static void Fold(ref ulong hash, void* column, int words)
        {
            for (var i = 0; i < words; i++) hash = (hash ^ ((uint*)column)[i]) * 0x100000001b3ul;
        }

        static double Ms(long ticks) => ticks * 1000.0 / Stopwatch.Frequency;

        void StepArm(Arm arm, int step)
        {
            if (arm == Arm.Today)
            {
                _game.Step();
                _game.Entities.CompleteAllTrackedJobs();
                return;
            }
            var turn = arm == Arm.Floor ? default : new TurnJob { T = _tables, RowFrame = _rowFrame, Arm = arm }.Schedule();
            if (arm == Arm.SlotRows)
            {
                turn.Complete();
                using var published = _game.Entities.CreateEntityQuery(typeof(TimelineLibrary));
                var dense = published.GetSingleton<TimelineLibrary>().Kinds.Dense;
                for (var t = 0; t < _tables.Timelines; t++) _bases[t] = _tables.Base[t] - dense->RowBase[t];
            }
            Job(arm, step).ScheduleParallel(_query, turn).Complete();
        }

        public void Measure(int workers, int rounds)
        {
            var arms = _active >= 12
                ? new[] { Arm.Floor, Arm.AheadChunk, Arm.AheadRing, Arm.AheadPlain, Arm.AheadUser, Arm.Gather, Arm.Today }
                : new[] { Arm.Floor, Arm.Gather, Arm.Insert, Arm.SideRows, Arm.SlotRows, Arm.GatherUser, Arm.Today };
            var medians = arms.ToDictionary(a => a, _ => new List<double>());
            var worst = arms.ToDictionary(a => a, _ => 0.0);
            var equal = true;
            *_managed = 0;
            for (var round = 0; round < rounds; round++)
            {
                Load();
                Copy(true);
                var hashes = new Dictionary<Arm, ulong>();
                foreach (var arm in arms)
                {
                    Copy(false);
                    _tables.Reset();
                    var samples = new double[Timed];
                    for (var s = 1; s <= Warm + Timed; s++)
                    {
                        var start = Stopwatch.GetTimestamp();
                        StepArm(arm, s);
                        if (s > Warm) samples[s - Warm - 1] = Ms(Stopwatch.GetTimestamp() - start);
                    }
                    Array.Sort(samples);
                    medians[arm].Add(samples[Timed / 2]);
                    worst[arm] = Math.Max(worst[arm], samples[Timed - 1]);
                    hashes[arm] = Hash();
                }
                foreach (var arm in arms)
                {
                    if (arm == Arm.Floor || hashes[arm] == hashes[Arm.Today]) continue;
                    equal = false;
                    _say("DIFFERS " + arm + " round=" + round + " " + hashes[arm].ToString("X16") + " against " + hashes[Arm.Today].ToString("X16"));
                }
            }
            foreach (var arm in arms) medians[arm].Sort();
            var today = medians[Arm.Today][rounds / 2];
            foreach (var arm in arms)
            {
                var ms = medians[arm][rounds / 2];
                _say(string.Format(CultureInfo.InvariantCulture, "cell rows={0} active={1} workers={2} arm={3} ms={4:F3} min={5:F3} max={6:F3} worst={7:F3} nsPerActive={8:F3} gain={9:F2} equal={10} managed={11}",
                    _rows, _active, workers, arm, ms, medians[arm][0], medians[arm][rounds - 1], worst[arm], ms * 1e6 / ((double)_rows * _active), today / ms, equal, *_managed));
            }
        }

        public void Dispose() => _game?.Dispose();
    }
}
