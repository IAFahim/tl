using System;
using System.Collections.Generic;
using KindPure;
using Tl.Unity;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace PackProbe
{
    public unsafe struct Tables
    {
        public const int Ahead = 64, Empty = 1;

        public int Timelines, Cells;
        public int* First;
        public int* Duration;
        public int* Now;
        public int* Start;
        public int* Base;
        public ushort* Words;
        public ulong* Rows;
        public ushort* Frame;
        public int* Where;
        public float* Speeds;
        public int Second, Third, Key;
        public ushort Sums;

        static T* New<T>(long count) where T : unmanaged
        {
            var p = (T*)UnsafeUtility.Malloc(count * sizeof(T) + 128, 64, Allocator.Persistent);
            UnsafeUtility.MemClear(p, count * sizeof(T) + 128);
            return p;
        }

        static int Width(int value)
        {
            var bits = 0;
            while (value != 0) { value >>= 1; bits++; }
            return Math.Max(1, bits);
        }

        public static Tables Of(in KindIndex index)
        {
            var t = default(Tables);
            var n = t.Timelines = index.TimelineCount;
            t.First = New<int>(n);
            t.Duration = New<int>(n);
            t.Now = New<int>(n);
            t.Start = New<int>(n);
            t.Base = New<int>(n);
            t.Speeds = New<float>(8);
            var cells = Empty + 1;
            var rows = 2 * Ahead;
            for (var i = 0; i < n; i++)
            {
                t.Duration[i] = (int)index.Timelines[i].Duration;
                t.First[i] = cells;
                t.Start[i] = rows;
                cells += t.Duration[i];
                rows += 2 * t.Duration[i] + Ahead;
            }
            t.Cells = cells;
            var lift = index.Values[index.KindOf(KindIndex.IdOf("KindPure.Lift"))];
            var walk = index.Values[index.KindOf(KindIndex.IdOf("KindPure.Locomotion"))];
            var damage = index.PulseValuesTable[index.KindOf(KindIndex.IdOf("KindPure.Damage"))];
            var stat = index.PulseValuesTable[index.KindOf(KindIndex.IdOf("KindPure.StatChange"))];
            var lifts = new int[cells];
            var damages = new int[cells];
            var stats = new int[cells];
            var ranks = new int[cells];
            var speeds = new SortedDictionary<int, float>();
            for (var pass = 0; pass < 2; pass++)
                for (var i = 0; i < n; i++)
                    for (var tick = 0; tick < t.Duration[i]; tick++)
                    {
                        var id = (ushort)(i + 1);
                        var cell = t.First[i] + tick;
                        var walkHead = walk.HeadOf(id, (ushort)tick);
                        if ((*walkHead >> (walk.Shift + 1) & 1) != 0)
                        {
                            var speed = *(Speed*)((byte*)walkHead + walk.Front);
                            if (pass == 0) speeds[speed.Priority] = speed.Value;
                            else ranks[cell] = 1 + new List<int>(speeds.Keys).IndexOf(speed.Priority);
                        }
                        if (pass == 0) continue;
                        var liftHead = lift.HeadOf(id, (ushort)tick);
                        if ((*liftHead >> (lift.Shift + 1) & 1) != 0) lifts[cell] = (int)*(float*)((byte*)liftHead + lift.Front);
                        var pulse = index.PulseBase[i];
                        if (pulse < 0 || (index.PulseBits[pulse + tick] & 1) == 0) continue;
                        var at = (pulse + tick) << 1;
                        for (var p = damage.Start[at]; p < damage.Start[at + 1]; p++) damages[cell] += *(int*)(damage.Data + (long)p * damage.Stride);
                        for (var p = stat.Start[at]; p < stat.Start[at + 1]; p++) stats[cell] += *(int*)(stat.Data + (long)p * stat.Stride);
                    }
            int mostLift = 0, mostDamage = 0, mostStat = 0;
            for (var c = 0; c < cells; c++)
            {
                mostLift = Math.Max(mostLift, lifts[c]);
                mostDamage = Math.Max(mostDamage, damages[c]);
                mostStat = Math.Max(mostStat, stats[c]);
            }
            var rankBits = Width(speeds.Count);
            t.Second = Width(mostLift);
            t.Third = t.Second + Width(mostDamage);
            t.Key = 16 - rankBits;
            if (t.Third + Width(mostStat) > t.Key) throw new InvalidOperationException("the shape needs more than 16 bits");
            t.Sums = (ushort)((1 << t.Third + Width(mostStat)) - 1);
            var order = 1;
            foreach (var speed in speeds.Values) t.Speeds[order++] = speed;
            t.Words = New<ushort>(rows);
            t.Rows = New<ulong>(rows);
            for (var i = 0; i < n; i++)
                for (var r = 0; r < 2 * t.Duration[i] + Ahead; r++)
                {
                    var cell = t.First[i] + r % t.Duration[i];
                    t.Words[t.Start[i] + r] = (ushort)(lifts[cell] | damages[cell] << t.Second | stats[cell] << t.Third | ranks[cell] << t.Key);
                    t.Rows[t.Start[i] + r] = (ulong)lifts[cell] | (ulong)damages[cell] << 16 | (ulong)stats[cell] << 32 | (ulong)ranks[cell] << 48;
                }
            t.Frame = New<ushort>(cells + 128) + 32;
            t.Where = New<int>(cells + 32);
            return t;
        }

        public void Reset()
        {
            for (var i = 0; i < Timelines; i++) Now[i] = 0;
        }
    }
}
