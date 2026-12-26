using System;
using System.Runtime.InteropServices;

namespace Tl
{
    public static unsafe class Cases
    {
        public const int Rounds = 20000;
        public static readonly string[] Names = { "Starts", "Ahead", "Rise", "Turn", "Gather", "One", "Lift", "Line", "Marks", "Equal", "Sum", "Put", "Look", "LookRows" };
        const int Big = 1 << 16;

        struct Dice
        {
            ulong _state;
            public Dice(ulong seed) => _state = seed;

            public ulong Bits()
            {
                var z = _state += 0x9E3779B97F4A7C15ul;
                z = (z ^ z >> 30) * 0xBF58476D1CE4E5B9ul;
                z = (z ^ z >> 27) * 0x94D049BB133111EBul;
                return z ^ z >> 31;
            }

            public int Next(int below) => (int)(Bits() % (uint)below);
            public int Next(int from, int below) => from + Next(below - from);
        }

        static byte* New(int bytes)
        {
            var p = (byte*)Marshal.AllocHGlobal(bytes + 512);
            for (var i = 0; i < bytes + 512; i++) p[i] = 0;
            return p + (64 - ((long)p & 63));
        }

        static void Fill(ref Dice dice, void* to, int bytes)
        {
            for (var i = 0; i < bytes; i += 8) *(ulong*)((byte*)to + i) = dice.Bits();
        }

        static void Mix(ulong[] hashes, int kernel, void* data, int bytes)
        {
            var hash = hashes[kernel];
            for (var i = 0; i < bytes; i += 4) hash = (hash ^ *(uint*)((byte*)data + i)) * 0x100000001B3ul;
            hashes[kernel] = hash;
        }

        static PackWord Word(ref Dice dice)
        {
            int second = dice.Next(3, 8), third = second + dice.Next(3, 15 - second - 1 > 3 ? 15 - second - 1 : 4);
            return new PackWord { Sums = (ushort)dice.Next(65536), Rank = (ushort)dice.Next(65536), Second = (byte)second, Third = (byte)Math.Min(third, 15), Key = (byte)dice.Next(16), Slots = 3, Top = (PackTop)dice.Next(3) };
        }

        static KindPack Pack(ref Dice dice, int timelines)
        {
            var pack = new KindPack { Timelines = timelines, Mixed = true, Duration = (int*)New(4 * timelines), Span = (int*)New(8 * timelines), Laps = (PackLap*)New(16 * (2 * timelines + 1)) };
            for (var i = 0; i < timelines; i++) pack.Duration[i] = 1 + dice.Next(700);
            for (var i = 0; i < 2 * timelines; i++) pack.Span[i] = dice.Next(Big - 800);
            pack.Laps[0].Length = int.MaxValue;
            pack.Return(dice.Next(1000), false);
            return pack;
        }

        static void Slots(ref Dice dice, in KindPack pack, Playback* slots, int count)
        {
            var flags = new[] { PlaybackFlags.Paused, PlaybackFlags.StartPending, PlaybackFlags.Ended, PlaybackFlags.Stopping, PlaybackFlags.ReenterPending, PlaybackFlags.Began, PlaybackFlags.Reverse };
            for (var i = 0; i < count; i++)
            {
                var timeline = dice.Next(pack.Timelines + 1);
                slots[i] = new Playback { Timeline = (ushort)timeline, Tick = (ushort)(timeline == 0 ? 0 : dice.Next(pack.Duration[timeline - 1])), Rate = (byte)(dice.Next(12) == 0 ? 1 + dice.Next(255) : 0) };
                if (dice.Next(3) == 0) slots[i].Flags |= flags[dice.Next(flags.Length)];
                if (dice.Next(6) == 0) slots[i].Flags |= flags[dice.Next(flags.Length)];
            }
        }

        public static ulong[] Run(bool burst, int rounds)
        {
            var dice = new Dice(7);
            var hashes = new ulong[Names.Length];
            for (var i = 0; i < hashes.Length; i++) hashes[i] = 0xCBF29CE484222325ul;
            ushort* spans = (ushort*)New(Big * 2), rows16 = (ushort*)New(Big * 2), row = (ushort*)New(Big * 2);
            float* rises = (float*)New(Big * 4), floats = (float*)New(Big * 4);
            int* starts = (int*)New(4096 * 4), ints = (int*)New(Big * 4);
            var table = New(8 * Big);
            var slots = (Playback*)New(64 * sizeof(Playback));
            var pack = Pack(ref dice, 90);
            for (var n = 0; n < rounds; n++)
            {
                if (n % 50 == 0)
                {
                    Fill(ref dice, spans, Big * 2);
                    Fill(ref dice, table, 8 * Big);
                    for (var i = 0; i < Big; i++)
                    {
                        var kind = dice.Next(45);
                        *(uint*)(rises + i) = kind < 9 ? 0x80000000u : kind < 13 ? (uint)dice.Next(1 << 23) : (uint)dice.Next(110, 134) << 23 | (uint)dice.Next(1 << 23) | (uint)dice.Next(2) << 31;
                    }
                }
                var word = Word(ref dice);
                int count = 1 + dice.Next(60), columns = 1 + dice.Next(40), lanes = 16 * dice.Next(1, 5);

                if (dice.Next(20) == 0) pack.Return(dice.Next(1000000), dice.Next(2) == 0);
                else pack.Clock += dice.Next(3);
                Slots(ref dice, in pack, slots, count);
                var shown = burst ? Probe.Starts((byte*)&pack, (byte*)slots, count, ints) : PackKernels.Starts(&pack, slots, count, ints);
                Mix(hashes, 0, &shown, 4);
                Mix(hashes, 0, ints, shown * 4);

                for (var i = 0; i < 64 * columns; i++) starts[i] = dice.Next(Big - 64);
                if (burst) Probe.Ahead(starts, count, (byte*)&word, spans, row); else PackKernels.Ahead(starts, count, in word, spans, row);
                Mix(hashes, 1, row, 4 * KindPack.Ahead * 2);
                if (burst) Probe.Rise(starts, count, rises, floats); else PackKernels.Ahead(starts, count, rises, floats);
                Mix(hashes, 2, floats, KindPack.Ahead * 4);

                var turned = 1 + dice.Next(KindPack.Ahead);
                var some = dice.Next(2) == 0 ? 255 : dice.Next(1, 256);
                Fill(ref dice, rows16, 8 * 4 * KindPack.Ahead * 2);
                for (var i = 0; i < 4 * KindPack.Ahead; i++) ((long*)row)[i] = 0;
                if (burst) Probe.Turn(rows16, (byte*)row, 32, turned, some); else PackKernels.Turn(rows16, (byte*)row, 32, turned, some);
                Mix(hashes, 3, row, 32 * turned);

                if (burst) Probe.Gather(starts, columns, 64, (byte*)&word, spans, row, lanes); else PackKernels.Gather(starts, columns, 64, in word, spans, row, lanes);
                for (var w = 0; w < 4; w++) Mix(hashes, 4, row + 64 * w, 2 * lanes);
                if (burst) Probe.One(starts, columns, 1, (byte*)&word, spans, row); else PackKernels.One(starts, columns, 1, in word, spans, row);
                for (var w = 0; w < 4; w++) Mix(hashes, 5, row + 64 * w, 4);
                if (burst) Probe.Lift(starts, columns, 64, rises, floats, lanes); else PackKernels.Gather(starts, columns, 64, rises, floats, lanes);
                Mix(hashes, 6, floats, 4 * lanes);
                if (burst) Probe.Line((byte*)rows16, (byte*)row); else PackKernels.Line(rows16, row);
                Mix(hashes, 7, row, 128);

                var at = dice.Next(4) * 64;
                var mark = (uint)(1 << dice.Next(16) | 1 << dice.Next(16)) << 16 | (uint)at;
                var mask = burst ? Probe.Marks((byte*)spans, mark, lanes) : PackKernels.Marks((byte*)spans, mark, lanes);
                mask &= ~0ul >> 64 - lanes;
                Mix(hashes, 8, &mask, 8);
                var value = spans[at + dice.Next(64)];
                mask = burst ? Probe.Equal(spans + at, value) : PackKernels.Equal(spans + at, value);
                Mix(hashes, 9, &mask, 8);

                var field = new PackField { Count = 1 + dice.Next(9), Mask = 0xFFFF, Scale = dice.Next(2) == 0 ? 0 : (1 + dice.Next(1 << 20)) / 1048576f };
                if (field.Count == 1) field.Mask = (uint)dice.Next(65536);
                for (var i = 0; i < 9; i++)
                {
                    field.Ref[i] = (ushort)(dice.Next(20) * 64);
                    field.Up[i] = (byte)dice.Next(16);
                }
                var rows = dice.Next(3) switch { 0 => ~0ul, 1 => dice.Bits(), _ => 1ul << dice.Next(64) | 1ul << dice.Next(64) };
                var minus = (uint)dice.Next(512);
                if (burst) Probe.Sum(spans, (byte*)&field, minus, rows, ints); else PackKernels.Sum(spans, &field, minus, rows, ints);
                for (var i = 0; i < 64; i++)
                    if ((rows >> i & 1) == 0) ints[i] = 0;
                Mix(hashes, 10, ints, 256);

                var size = 1 << dice.Next(3);
                var stride = size == 4 && dice.Next(2) == 0 ? 4 : 12;
                for (var i = 0; i < 256; i++) ints[i] = 0;
                if (burst) Probe.Put(table, size, rows, (byte*)ints, stride); else PackKernels.Put(table, size, rows, (byte*)ints, stride);
                Mix(hashes, 11, ints, 800);

                if (burst) Probe.Look(spans + at, table, 4, ints); else PackKernels.Look(spans + at, table, 4, ints);
                Mix(hashes, 12, ints, 256);
                (size, stride) = dice.Next(3) switch { 0 => (4, 4), 1 => (8, 8), _ => (4, 12) };
                if (burst) Probe.LookRows(spans + at, table, size, rows, (byte*)ints, stride); else PackKernels.Look(spans + at, table, size, rows, (byte*)ints, stride);
                for (var i = 0; i < 64; i++)
                    if ((rows >> i & 1) != 0) Mix(hashes, 13, (byte*)ints + stride * i, size);
            }
            return hashes;
        }
    }
}
