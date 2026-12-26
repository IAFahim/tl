using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using Tl.Unity;
using Unity.Collections;
using Unity.Entities;

namespace KindPure
{
    public static unsafe class RewindShapeBench
    {
        sealed class Shape : IDisposable
        {
            public readonly PureWorld Game;
            public readonly SystemHandle Record;
            public TlRewindBuffer Buffer;
            readonly int _every, _edits;
            const int Lasts = 30;
            int _tick;

            public Shape(byte[] library, int rows, int playbacks, int every, int edits, int ticks)
            {
                Game = PureShapeBench.World(library, rows, 0);
                (_every, _edits) = (every, edits);
                Record = Game.World.CreateSystem<TlRewindRecordSystem>();
                for (var row = 0; row < rows; row += every)
                    for (var slot = 0; slot < playbacks; slot++)
                        Game.Entities.GetBuffer<TimelineRequest>(Game.Rows[row]).Add(TimelineRequest.Start((byte)slot, (ushort)(1 + (row / every + slot * 37) % 500), 0));
                Game.Step();
                Game.Entities.CompleteAllTrackedJobs();
                if (ticks != 0) Buffer = TlRewindBuffer.Create(Game.Entities, ticks);
            }

            public void Ask()
            {
                for (var i = 0; i < _edits; i++)
                {
                    Requests(_tick, i, out var timeline).Add(TimelineRequest.Start(0, timeline, 0));
                    if (_tick >= Lasts) Requests(_tick - Lasts, i, out timeline).Add(TimelineRequest.Stop(0, timeline));
                }
                _tick++;
            }

            DynamicBuffer<TimelineRequest> Requests(int tick, int edit, out ushort timeline)
            {
                timeline = (ushort)(1 + (tick + edit) % 500);
                return Game.Entities.GetBuffer<TimelineRequest>(Game.Rows[(int)((tick * 7919L + edit * 104729L) % (Game.Rows.Length / _every)) * _every]);
            }

            public double Playing()
            {
                var plays = 0L;
                for (var row = 0; row < Game.Rows.Length; row += _every)
                    foreach (var slot in Game.Entities.GetBuffer<Playback>(Game.Rows[row], true))
                        if (slot.Timeline != 0) plays++;
                return plays / Math.Ceiling(Game.Rows.Length / (double)_every);
            }

            public string Chunk()
            {
                var archetype = Game.Entities.GetChunk(Game.Rows[0]).Archetype;
                var size = 0;
                using var types = archetype.GetComponentTypes(Allocator.Temp);
                foreach (var type in types) size += TypeManager.GetTypeInfo(type.TypeIndex).SizeInChunk;
                return archetype.ChunkCapacity + " rows of " + size + " bytes and " + types.Length + " components";
            }

            public string Kept()
            {
                var text = "";
                for (var i = 0; i < Buffer.World->Types.Length; i++)
                {
                    var type = Buffer.World->Types[i].Type;
                    text += (i == 0 ? "" : ",") + type.GetManagedType().Name + ":" + TypeManager.GetTypeInfo(type.TypeIndex).SizeInChunk;
                }
                return text;
            }

            public void Tick()
            {
                Ask();
                Game.Step();
                if (Buffer.IsCreated) Record.Update(Game.World.Unmanaged);
                Game.Entities.CompleteAllTrackedJobs();
            }

            public void Split(out double tick, out double record)
            {
                Ask();
                var start = Stopwatch.GetTimestamp();
                Game.Step();
                Game.Entities.CompleteAllTrackedJobs();
                tick = Since(start);
                start = Stopwatch.GetTimestamp();
                Record.Update(Game.World.Unmanaged);
                Game.Entities.CompleteAllTrackedJobs();
                record = Since(start);
            }

            public void Back(int ticks) => _tick -= ticks;

            public void Dispose()
            {
                if (Buffer.IsCreated) Buffer.Dispose(Game.Entities);
                Game.Dispose();
            }
        }

        static double Since(long start) => (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;

        static double Middle(List<double> samples)
        {
            samples.Sort();
            return samples[samples.Count / 2];
        }

        static string Spread(List<double> samples)
        {
            samples.Sort();
            return string.Format(CultureInfo.InvariantCulture, "{0:F3}/{1:F3}/{2:F3}", samples[samples.Count / 2], samples[(int)(samples.Count * 0.99)], samples[samples.Count - 1]);
        }

        static double Time(Action act)
        {
            var start = Stopwatch.GetTimestamp();
            act();
            return Since(start);
        }

        const int Warm = 100;

        public static string Cell(byte[] library, int rows, int playbacks, int every, int edits, int ticks)
        {
            var off = new List<double>(ticks);
            ulong straight;
            string chunk;
            using (var plain = new Shape(library, rows, playbacks, every, edits, 0))
            {
                for (var i = 0; i < Warm; i++) plain.Tick();
                for (var i = Warm; i < ticks; i++)
                {
                    plain.Ask();
                    var start = Stopwatch.GetTimestamp();
                    plain.Game.Step();
                    plain.Game.Entities.CompleteAllTrackedJobs();
                    off.Add(Since(start));
                }
                straight = plain.Game.Hash();
                chunk = plain.Chunk();
            }
            using var shape = new Shape(library, rows, playbacks, every, edits, ticks);
            var buffer = shape.Buffer;
            var entities = shape.Game.Entities;
            var opened = buffer.NativeBytes;
            List<double> step = new List<double>(ticks), record = new List<double>(ticks);
            for (var i = 0; i < Warm; i++) shape.Tick();
            var warmed = buffer.NativeBytes;
            var allocated = GC.GetAllocatedBytesForCurrentThread();
            for (var i = Warm; i < ticks; i++)
            {
                shape.Split(out var alone, out var kept);
                step.Add(alone);
                record.Add(kept);
            }
            allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
            var bytes = buffer.NativeBytes;
            var now = shape.Game.Hash();
            var line = string.Format(CultureInfo.InvariantCulture, "TlRewind: rows={0} playbacks={1} moving={2} starts={3} stops={3} window={4} workers={5} samples={6} median/p99/max off={7} on={8} record={9} ms | open={10:F2} warm={11:F2} full={12:F2} MB ticks={13} perTick={14:F1} KB alloc={15} same={16} playing={17:F2} | chunk off={18} on={19} | kept={20}",
                rows, playbacks, (rows + every - 1) / every, edits, ticks, Unity.Jobs.LowLevel.Unsafe.JobsUtility.JobWorkerCount, record.Count, Spread(off), Spread(step), Spread(record),
                opened / 1e6, warmed / 1e6, bytes / 1e6, buffer.Latest - buffer.Oldest, (bytes - warmed) / 1e3 / (ticks - Warm), allocated, now == straight, shape.Playing(), chunk, shape.Chunk(), shape.Kept());
            foreach (var far in new[] { 1, 40, 500, 1000, 2000 })
            {
                if (far > ticks - 1) continue;
                var latest = buffer.Latest;
                List<double> back = new List<double>(), ahead = new List<double>();
                for (var i = 0; i < 21; i++)
                {
                    back.Add(Time(() => buffer.GoTo(entities, latest - far)));
                    ahead.Add(Time(() => buffer.Return(entities)));
                }
                line += string.Format(CultureInfo.InvariantCulture, " | {0}: back={1:F3} return={2:F3} ms", far, Middle(back), Middle(ahead));
            }
            var same = shape.Game.Hash() == now;
            var one = new List<double>();
            for (var i = 0; i < 100; i++) one.Add(Time(() => buffer.Back(entities)));
            buffer.Return(entities);
            same &= shape.Game.Hash() == now;
            List<double> again = new List<double>(), first = new List<double>(), land = new List<double>();
            for (var i = 0; i < 11; i++)
            {
                var start = Stopwatch.GetTimestamp();
                buffer.Rewind(entities, buffer.Latest - 40);
                shape.Back(40);
                land.Add(Since(start));
                first.Add(Time(shape.Tick));
                for (var t = 1; t < 40; t++) shape.Tick();
                again.Add(Since(start));
                same &= shape.Game.Hash() == now;
            }
            foreach (var far in new[] { 500, 1000, 2000 })
            {
                if (far > ticks - 1) continue;
                buffer.Rewind(entities, buffer.Latest - far);
                shape.Back(far);
                var forward = Time(() => { for (var t = 0; t < far; t++) shape.Tick(); });
                line += string.Format(CultureInfo.InvariantCulture, " | again{0}={1:F1} ms", far, forward);
                same &= shape.Game.Hash() == now;
            }
            return line + string.Format(CultureInfo.InvariantCulture, " | oneBack={0:F3} land40={1:F3} first={2:F3} rollback40={3:F3} ms exact={4}", Middle(one), Middle(land), Middle(first), Middle(again), same);
        }
    }
}
