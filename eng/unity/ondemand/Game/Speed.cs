using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using Tl;

namespace OnDemandHost
{
    public static class Speed
    {
        public const string Shapes = "10000x40,100000x4,1000000x2";
        const int Timelines = 500, Block = 64;

        public static void Measure(byte[] library, string shape, IReadOnlyList<(string Name, Host Host)> hosts, Action<string> say)
        {
            var parts = shape.Split('x');
            int entities = int.Parse(parts[0], CultureInfo.InvariantCulture), playing = int.Parse(parts[1], CultureInfo.InvariantCulture);
            var dice = new Dice(0x2545F491);
            using var world = new TimelineWorld(library);
            using var table = new OnDemandTable<FighterRow>(world, entities, playing);
            for (var e = 0; e < entities; e++)
            {
                table.Write(e, new KindPure.WalkStat { Value = 1 });
                table.Write(e, new KindPure.JumpPower { Value = 1 });
                for (var n = 0; n < playing; n++) table[e].Start((ushort)(1 + dice.Next(Timelines)), (ushort)dice.Next(30));
            }
            for (var i = 0; i < 60; i++) table.Tick();
            say("MEMORY shape=" + shape + " bytes=" + table.NativeBytes + " perEntity=" + (table.NativeBytes / (double)entities).ToString("F0", CultureInfo.InvariantCulture));
            var order = new int[entities];
            for (var e = 0; e < entities; e++) order[e] = e;
            var some = new int[Math.Max(1, entities / 100)];
            for (var i = 0; i < some.Length; i++) some[i] = dice.Next(entities);
            var motions = new KindPure.Motion[entities];
            var healths = new KindPure.Health[entities];
            foreach (var (name, host) in hosts)
                foreach (var (share, picked) in new[] { ("all", order), ("1%", some) })
                {
                    Time(shape, name, "health", share, picked.Length, table, () => host.Read(table, picked, picked.Length, healths), () => Sum(healths, picked.Length), say);
                    Time(shape, name, "motion", share, picked.Length, table, () => host.Read(table, picked, picked.Length, motions), () => Sum(motions, picked.Length), say);
                }
        }

        static ulong Sum(KindPure.Health[] values, int count)
        {
            Hash hash = default;
            for (var i = 0; i < count; i++) hash.Add(values[i].Value);
            return hash.Value;
        }

        static ulong Sum(KindPure.Motion[] values, int count)
        {
            Hash hash = default;
            for (var i = 0; i < count; i++) { hash.Add(values[i].X); hash.Add(values[i].Y); }
            return hash.Value;
        }

        static void Time(string shape, string host, string component, string share, int count, OnDemandTable<FighterRow> table, Action read, Func<ulong> state, Action<string> say)
        {
            var clock = Stopwatch.StartNew();
            var warm = 0;
            while (warm < 5 || clock.ElapsedMilliseconds < 1000) { table.Tick(); read(); warm++; }
            var each = clock.Elapsed.TotalMilliseconds / warm;
            var steps = Block * Math.Max(1, (int)(200 / each / Block));
            var samples = new double[steps * each > 1000 ? 3 : 7];
            for (var run = 0; run < samples.Length; run++)
            {
                clock.Restart();
                for (var i = 0; i < steps; i++) { table.Tick(); read(); }
                samples[run] = clock.Elapsed.TotalMilliseconds * 1000 / steps;
            }
            Array.Sort(samples);
            string Text(double number, string format) => number.ToString(format, CultureInfo.InvariantCulture);
            say("SPEED shape=" + shape + " host=" + host + " read=" + component + " share=" + share + " us=" + Text(samples[samples.Length / 2], "F2") + " min=" + Text(samples[0], "F2") + " max=" + Text(samples[^1], "F2") + " nsEach=" + Text(samples[samples.Length / 2] * 1000 / count, "F1") + " ticks=" + steps + " runs=" + samples.Length + (state() == 0 ? " empty" : ""));
        }
    }
}
