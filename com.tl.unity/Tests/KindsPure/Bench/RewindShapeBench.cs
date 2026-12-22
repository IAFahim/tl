using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using Tl.Unity;
using Unity.Collections;
using Unity.Entities;

namespace KindPure
{
    public static class RewindShapeBench
    {
        sealed class Shape : IDisposable
        {
            public readonly PureWorld Game;
            public readonly SystemHandle Record;
            public TlRewindBuffer Buffer;
            readonly int _every, _edits;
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
                    var row = (int)((_tick * 7919L + i * 104729L) % (Game.Rows.Length / _every)) * _every;
                    Game.Entities.GetBuffer<TimelineRequest>(Game.Rows[row]).Add(TimelineRequest.Start(0, (ushort)(1 + (_tick + i) % 500), 0));
                }
                _tick++;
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

        static double Time(Action act)
        {
            var start = Stopwatch.GetTimestamp();
            act();
            return Since(start);
        }

        public static string Cell(byte[] library, int rows, int playbacks, int every, int edits, int ticks)
        {
            var off = new List<double>();
            ulong straight;
            using (var plain = new Shape(library, rows, playbacks, every, edits, 0))
            {
                for (var i = 0; i < 100; i++) plain.Tick();
                for (var i = 0; i < 100; i++) off.Add(Time(plain.Tick));
                for (var i = 200; i < ticks; i++) plain.Tick();
                straight = plain.Game.Hash();
            }
            using var shape = new Shape(library, rows, playbacks, every, edits, ticks);
            var buffer = shape.Buffer;
            var entities = shape.Game.Entities;
            var opened = buffer.NativeBytes;
            List<double> on = new List<double>(), step = new List<double>(), record = new List<double>();
            var most = 0.0;
            var allocated = 0L;
            for (var i = 0; i < 100; i++) shape.Tick();
            for (var i = 0; i < 100; i++) on.Add(Time(shape.Tick));
            for (var i = 200; i < ticks; i++)
            {
                if (i < 300)
                {
                    shape.Split(out var alone, out var kept);
                    step.Add(alone);
                    record.Add(kept);
                    continue;
                }
                if (i == 300) allocated = GC.GetAllocatedBytesForCurrentThread();
                most = Math.Max(most, Time(shape.Tick));
            }
            allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
            var bytes = buffer.NativeBytes;
            var now = shape.Game.Hash();
            var line = string.Format(CultureInfo.InvariantCulture, "TlRewind: rows={0} playbacks={1} moving={2} edits={3} window={4} workers={5} off={6:F3} on={7:F3} step={8:F3} record={9:F3} most={10:F3} ms | open={11:F1} full={12:F1} MB perTick={13:F1} KB alloc={14} same={15}",
                rows, playbacks, (rows + every - 1) / every, edits, ticks, Unity.Jobs.LowLevel.Unsafe.JobsUtility.JobWorkerCount, Middle(off), Middle(on), Middle(step), Middle(record), most,
                opened / 1e6, bytes / 1e6, (bytes - opened) / 1e3 / (ticks - 1), allocated, now == straight);
            foreach (var far in new[] { 40, 500, 1000, 2000 })
            {
                if (far > ticks - 1) continue;
                var latest = buffer.Latest;
                List<double> back = new List<double>(), ahead = new List<double>();
                for (var i = 0; i < 5; i++)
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
            for (var i = 0; i < 5; i++)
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
