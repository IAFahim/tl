using System.Runtime.Intrinsics;
using Tl;
using static KernReview.Program;
namespace KernReview;

static unsafe class Kernels
{
    static Random R;
    static readonly int[] Durations = [1, 2, 3, 7, 8, 9, 15, 16, 17, 31, 32, 33, 63, 64, 65, 100, 1000, 65534, 65535, 65536];
    static readonly float[] Odd = [0f, -0f, 1f, -1f, float.NaN, float.PositiveInfinity, float.NegativeInfinity, float.Epsilon, -float.Epsilon, 1e8f, -1e8f, 0.1f, 1f / 3, 16777216f, float.MaxValue, 1e-38f];

    static bool Bits(float a, float b) => BitConverter.SingleToInt32Bits(a) == BitConverter.SingleToInt32Bits(b) || float.IsNaN(a) && float.IsNaN(b);

    internal static PackWord Word(Random r, PackTop top)
    {
        var w = new PackWord { Top = top };
        int bits = r.Next(4) == 0 ? 0 : r.Next(1, 16), key = bits == 0 ? 15 : 16 - bits;
        w.Key = (byte)key;
        if (bits != 0)
        {
            var free = top == PackTop.Last ? r.Next(0, bits) : 0;
            w.Rank = (ushort)(0xFFFF << 16 - bits + free);
        }
        for (var slots = r.Next(4); slots > 0; slots--)
        {
            var b = r.Next(3) == 0 ? 8 : r.Next(1, 9);
            if (w.Bits + b > w.Key) continue;
            if (w.Slots == 1) w.Second = w.Bits;
            if (w.Slots == 2) w.Third = w.Bits;
            w.Slots++;
            w.Bits += (byte)b;
            if (w.Slots < 2) w.Second = w.Bits;
            if (w.Slots < 3) w.Third = w.Bits;
            w.Sums = (ushort)((1 << w.Bits) - 1);
        }
        return w;
    }

    static ushort Value(Random r, in PackWord w, int style)
    {
        if (style == 0) return 0;
        var sums = style == 1 ? w.Sums : r.Next(1 << w.Bits);
        if (w.Key == 15 && w.Rank == 0) return (ushort)sums;
        var top = style == 2 && r.Next(3) == 0 ? 0 : style == 1 ? 0xFFFF >> w.Key : r.Next(1 << 16 - w.Key);
        var x = (ushort)(top << w.Key);
        if (w.Top == PackTop.Last && (x & w.Rank) == 0) x = 0;
        return (ushort)(x | sums);
    }

    static void Naive(in PackWord w, ReadOnlySpan<ushort> xs, Span<ushort> to)
    {
        long a = 0, b = 0, c = 0;
        int top = 0, rank = -1;
        foreach (var x in xs)
        {
            var s = x & w.Sums;
            a += s & (1 << w.Second) - 1;
            b += s >> w.Second & (1 << w.Third - w.Second) - 1;
            c += s >> w.Third;
            var t = x >> w.Key;
            if (w.Rank == 0) continue;
            if (w.Top == PackTop.Most) top = Math.Max(top, t);
            else if (w.Top == PackTop.Any) top |= t;
            else if ((x & w.Rank) >= rank && (x & w.Rank) != 0) (rank, top) = (x & w.Rank, t);
        }
        if (a > 65535 || b > 65535 || c > 65535) throw new Exception("test word overflows");
        (to[0], to[1], to[2], to[3]) = ((ushort)a, (ushort)b, (ushort)c, (ushort)top);
    }

    public static void Run(int seed, int rounds)
    {
        R = new Random(seed);
        var keep = new List<Guard>();
        for (var round = 0; round < rounds; round++)
        {
            foreach (var end in new[] { true, false })
            {
                Ramps(end, keep);
                Guard.Free(keep);
                Aheads(end, keep);
                Guard.Free(keep);
                Gathers(end, keep);
                Guard.Free(keep);
                Sums(end, keep);
                Guard.Free(keep);
                Small(end, keep);
                Guard.Free(keep);
            }
        }
        Packed();
    }

    static void Ramps(bool end, List<Guard> keep)
    {
        var d = R.Next(3) == 0 ? R.Next(1, 300) : Durations[R.Next(Durations.Length)];
        int now = R.Next(3) switch { 0 => 0, 1 => d - 1, _ => R.Next(d) }, from = R.Next(0, 1 << 20);
        foreach (var back in new[] { false, true })
        {
            var to = Guard.Of<int>(d + KindPack.Pad, end, keep);
            new Span<int>(to, d + KindPack.Pad).Fill(-77);
            PackKernels.Ramp(to, d, now, from, back);
            var ok = true;
            for (var i = 0; ok && i < d; i++) { var x = (i + now) % d; ok = to[i] == from + (back ? d - 1 - x : x); }
            var over = 0;
            for (var i = d; i < d + KindPack.Pad; i++) if (to[i] != -77) over = i - d + 1;
            Check("Ramp", ok && over < 8, () => $"d {d} now {now} back {back} over {over}");
            var src = Guard.Of<ushort>(d, end, keep);
            var dst = Guard.Of<ushort>(d, end, keep);
            var fs = Guard.Of<float>(d, end, keep);
            var fd = Guard.Of<float>(d, end, keep);
            for (var i = 0; i < d; i++) (src[i], fs[i]) = ((ushort)R.Next(65536), i);
            PackKernels.Rotate(src, dst, d, now, back);
            PackKernels.Rotate(fs, fd, d, now, back);
            ok = true;
            for (var i = 0; ok && i < d; i++) { var x = (i + now) % d; if (back) x = d - 1 - x; ok = dst[i] == src[x] && fd[i] == fs[x]; }
            Check("Rotate", ok, () => $"d {d} now {now} back {back}");
        }
    }

    static int Count() => R.Next(6) switch { 0 => 0, 1 => 1, 2 => 256, 3 => R.Next(257), _ => R.Next(1, 20) };

    static void Aheads(bool end, List<Guard> keep)
    {
        foreach (var top in new[] { PackTop.Most, PackTop.Any, PackTop.Last })
        {
            var w = Word(R, top);
            int cells = R.Next(2) == 0 ? 32 : R.Next(33, 500), n = Count(), style = R.Next(1, 4);
            var spans = Guard.Of<ushort>(cells, end, keep);
            var lifts = Guard.Of<float>(cells, end, keep);
            for (var i = 0; i < cells; i++) (spans[i], lifts[i]) = (Value(R, in w, R.Next(4) == 0 ? 0 : style), Odd[R.Next(style == 1 ? 4 : Odd.Length)]);
            var starts = Guard.Of<int>(Math.Max(n, 1), end, keep);
            for (var k = 0; k < n; k++) starts[k] = R.Next(4) == 0 ? cells - 32 : R.Next(cells - 31);
            var row = Guard.Of<ushort>(128, end, keep);
            PackKernels.Ahead(starts, n, in w, spans, row);
            Span<ushort> xs = new ushort[256], want = new ushort[4];
            for (var i = 0; i < 32; i++)
            {
                for (var k = 0; k < n; k++) xs[k] = spans[starts[k] + i];
                Naive(in w, xs[..n], want);
                var (a, b, c, t) = (want[0], want[1], want[2], want[3]);
                int at = i;
                Check("Ahead " + top, row[i] == a && row[32 + i] == b && row[64 + i] == c && row[96 + i] == t, () => $"n {n} tick {at} bits {w.Bits} second {w.Second} third {w.Third} key {w.Key} rank {w.Rank:x}: {row[at]},{row[32 + at]},{row[64 + at]},{row[96 + at]} want {a},{b},{c},{t}");
            }
            var lane = Guard.Of<float>(32, end, keep);
            PackKernels.Ahead(starts, n, lifts, lane);
            for (var i = 0; i < 32; i++)
            {
                var sum = -0f;
                for (var k = 0; k < n; k++) sum += lifts[starts[k] + i];
                var at = i;
                Check("Ahead float", Bits(sum, lane[i]), () => $"n {n} tick {at} {lane[at]:R} want {sum:R}");
            }
        }
        int stride = R.Next(1, 9) * 512 + R.Next(0, 9) * 256, count = R.Next(3) == 0 ? 32 : R.Next(1, 33);
        var rows = Guard.Of<ushort>(64 * 128, end, keep);
        for (var i = 0; i < 64 * 128; i++) rows[i] = (ushort)R.Next(65536);
        var window = Guard.Of<byte>((count - 1) * stride + 512, end, keep);
        new Span<byte>(window, (count - 1) * stride + 512).Fill(0x5A);
        PackKernels.TurnAll(rows, window, stride, count);
        for (var j = 0; j < count; j++)
        {
            var ok = true;
            for (var f = 0; f < 4; f++) for (var e = 0; e < 64; e++) ok &= *(ushort*)(window + j * stride + f * 128 + e * 2) == rows[e * 128 + f * 32 + j];
            for (var b = 512; j < count - 1 && b < stride; b++) ok &= window[j * stride + b] == 0x5A;
            var at = j;
            Check("TurnAll", ok, () => $"record {at} of {count}");
        }
        var one = R.Next(64);
        var two = Guard.Of<byte>((count - 1) * stride + 384 + 2 * one + 2, end, keep);
        PackKernels.Turn(rows + one * 128, two + 2 * one, stride, count);
        for (var j = 0; j < count; j++)
        {
            var ok = true;
            for (var f = 0; f < 4; f++) ok &= *(ushort*)(two + j * stride + f * 128 + one * 2) == rows[one * 128 + f * 32 + j];
            Check("Turn", ok, () => "turn");
        }
    }

    static void Gathers(bool end, List<Guard> keep)
    {
        foreach (var top in new[] { PackTop.Most, PackTop.Any, PackTop.Last })
        {
            var w = Word(R, top);
            int cells = R.Next(3) switch { 0 => 2, 1 => R.Next(3, 3000), _ => 65536 }, n = Count(), style = R.Next(1, 4);
            var wide = R.Next(3) == 0 ? cells + R.Next(70000) : cells;
            Gather<ushort>(end, keep, in w, cells, n, style);
            Gather<int>(end, keep, in w, wide, n, style);
        }
    }

    static int Cell<T>(T* cells, int at) where T : unmanaged => sizeof(T) == 2 ? ((ushort*)cells)[at] : ((int*)cells)[at];

    static void Gather<T>(bool end, List<Guard> keep, in PackWord w, int cells, int n, int style) where T : unmanaged
    {
        var frame = Guard.Of<ushort>(cells, end, keep);
        var rise = Guard.Of<float>(cells, end, keep);
        for (var i = 0; i < cells; i++) (frame[i], rise[i]) = (Value(R, in w, R.Next(4) == 0 ? 0 : style), Odd[R.Next(style == 1 ? 4 : Odd.Length)]);
        var at = Guard.Of<T>(Math.Max(1, n) * 64, end, keep);
        for (var i = 0; i < n * 64; i++)
        {
            var c = R.Next(5) == 0 ? cells - 1 : R.Next(cells);
            if (sizeof(T) == 2) ((ushort*)at)[i] = (ushort)c;
            else ((int*)at)[i] = c;
        }
        var record = Guard.Of<ushort>(256, end, keep);
        var single = Guard.Of<ushort>(256, end, keep);
        PackKernels.Gather(at, n, in w, frame, record);
        for (var e = 0; e < 64; e++) PackKernels.One(at + e, n, in w, frame, single + e);
        var lane = Guard.Of<float>(64, end, keep);
        PackKernels.Gather(at, n, rise, lane);
        Span<ushort> xs = stackalloc ushort[256], want = stackalloc ushort[4];
        for (var e = 0; e < 64; e++)
        {
            var sum = -0f;
            for (var k = 0; k < n; k++) { xs[k] = frame[Cell(at, k * 64 + e)]; sum += rise[Cell(at, k * 64 + e)]; }
            Naive(in w, xs[..n], want);
            bool a = true, b = true;
            for (var f = 0; f < 4; f++) { a &= record[f * 64 + e] == want[f]; b &= single[f * 64 + e] == want[f]; }
            var id = e;
            Check($"Gather {w.Top} {sizeof(T)}", a, () => $"n {n} e {id}");
            Check($"One {sizeof(T)}", b, () => $"n {n} e {id}");
            Check("Gather float", Bits(sum, lane[e]), () => $"n {n} e {id} {lane[id]:R} want {sum:R}");
        }
    }

    static ulong Rows() => R.Next(6) switch { 0 => 0, 1 => ~0ul, 2 => 1ul << R.Next(64), 3 => 0xFFul << R.Next(57), 4 => 0x7Ful << R.Next(58), _ => (ulong)R.NextInt64() ^ (ulong)R.NextInt64() << 1 };

    static void Sums(bool end, List<Guard> keep)
    {
        int words = R.Next(1, 9), size = R.Next(3) switch { 0 => 1, 1 => 2, _ => 4 };
        var record = Guard.Of<ushort>(words * 256, end, keep);
        for (var i = 0; i < words * 256; i++) record[i] = (ushort)(R.Next(3) == 0 ? 65280 : R.Next(65536));
        var field = stackalloc PackField[1];
        field[0] = new PackField { Op = PackOp.Int, Size = size, Count = R.Next(1, 10), Mask = ushort.MaxValue };
        ref var f = ref field[0];
        for (var r = 0; r < f.Count; r++) (f.Ref[r], f.Up[r]) = ((ushort)(R.Next(words * 4) * 64), (byte)(8 * R.Next(4)));
        f.Ref[0] = (ushort)(words * 256 - 64);
        if (R.Next(3) == 0) f.Scale = 1f / (1 << R.Next(16));
        if (f.Count == 1 && R.Next(3) == 0) f.Mask = (uint)((1 << R.Next(1, 9)) - 1);
        var minus = (uint)R.Next() ^ (uint)R.Next() << 16;
        var rows = Rows();
        var to = Guard.Of<int>(64, end, keep);
        PackKernels.Sum(record, field, minus, rows, to);
        int count = f.Count; var scale = f.Scale;
        for (var m = rows; m != 0; m &= m - 1)
        {
            var e = System.Numerics.BitOperations.TrailingZeroCount(m);
            long sum = 0;
            for (var r = 0; r < f.Count; r++) { var x = (long)(record[f.Ref[r] + e] & f.Mask) << f.Up[r]; sum += (minus >> r & 1) == 0 ? x : -x; }
            var want = f.Scale != 0 ? BitConverter.SingleToInt32Bits((int)sum * f.Scale) : (int)sum;
            Check("Sum", to[e] == want, () => $"e {e} count {count} scale {scale} minus {minus:x} got {to[e]} want {want}");
        }
        for (var k = 0; k < 4; k++)
        {
            var stride = R.Next(4) == 0 ? size : size + R.Next(0, 60);
            var from = Guard.Of<int>(64, end, keep);
            for (var i = 0; i < 64; i++) from[i] = R.Next();
            var into = Guard.Of<byte>(63 * stride + size, end, keep);
            new Span<byte>(into, 63 * stride + size).Fill(0x5A);
            PackKernels.Put((byte*)from, size, rows, into, stride);
            var ok = true;
            for (var e = 0; e < 64; e++)
                for (var b = 0; b < size; b++)
                    if ((rows >> e & 1) != 0) ok &= into[e * stride + b] == ((byte*)(from + e))[b];
                    else if (size != 4 || stride != 4) ok &= into[e * stride + b] == 0x5A;
            Check("Put", ok, () => $"size {size} stride {stride}");
            int bytes = R.Next(4) switch { 0 => 4, 1 => 8, 2 => R.Next(1, 65), _ => 64 }, entries = R.Next(1, 40);
            var table = Guard.Of<byte>(entries * bytes, end, keep);
            for (var i = 0; i < entries * bytes; i++) table[i] = (byte)R.Next(256);
            var lane = Guard.Of<ushort>(64, end, keep);
            for (var i = 0; i < 64; i++) lane[i] = (ushort)(R.Next(3) == 0 ? entries - 1 : R.Next(entries));
            var gap = R.Next(2) == 0 ? bytes : bytes + R.Next(0, 9);
            var rowsTo = Guard.Of<byte>(63 * gap + bytes, end, keep);
            PackKernels.Look(lane, table, bytes, rows, rowsTo, gap);
            ok = true;
            for (var m = rows; m != 0; m &= m - 1)
            {
                var e = System.Numerics.BitOperations.TrailingZeroCount(m);
                ok &= new ReadOnlySpan<byte>(rowsTo + e * gap, bytes).SequenceEqual(new ReadOnlySpan<byte>(table + lane[e] * bytes, bytes));
            }
            Check("Look rows", ok, () => $"bytes {bytes} gap {gap}");
            if (bytes < 4) continue;
            var at = R.Next(bytes / 4) * 4;
            PackKernels.Look(lane, table + at, bytes, from);
            ok = true;
            for (var e = 0; e < 64; e++) ok &= from[e] == *(int*)(table + at + lane[e] * bytes);
            Check("Look lane", ok, () => $"bytes {bytes} at {at}");
        }
    }

    static void Small(bool end, List<Guard> keep)
    {
        var lane = Guard.Of<ushort>(64, end, keep);
        var value = (ushort)(R.Next(2) == 0 ? 0 : R.Next(65536));
        ulong want = 0, marks = 0;
        for (var i = 0; i < 64; i++)
        {
            lane[i] = (ushort)(R.Next(3) switch { 0 => value, 1 => 0, _ => R.Next(65536) });
            if (lane[i] == value) want |= 1ul << i;
            if (lane[i] != 0) marks |= 1ul << i;
        }
        Check("Equal", PackKernels.Equal(lane, value) == want, () => "equal");
        #if SIGNED
        Check("Marks", PackKernels.Marks((byte*)lane, 0xFFFF0000u) == marks, () => "marks");
        var bit = R.Next(16);
        ulong one = 0;
        for (var i = 0; i < 64; i++) if ((lane[i] >> bit & 1) != 0) one |= 1ul << i;
        Check("Marks one bit", PackKernels.Marks((byte*)lane, 0x10000u << bit) == one, () => "marks one bit");
#else
        Check("Marks", PackKernels.Marks(lane) == marks, () => "marks");
#endif
        var from = Guard.Of<ulong>(16, end, keep);
        var to = Guard.Of<ulong>(16, end, keep);
        for (var i = 0; i < 16; i++) from[i] = (ulong)R.NextInt64();
        PackKernels.Line(from, to);
        Check("Line", new ReadOnlySpan<ulong>(from, 16).SequenceEqual(new ReadOnlySpan<ulong>(to, 16)), () => "line");
        foreach (var stride in new[] { 4, 8, 12, 16, 20, 64 })
            for (var at = 0; at < stride; at += 4)
            {
                var rows = Guard.Of<byte>(8 * stride, end, keep);
                for (var i = 0; i < 8 * stride; i++) rows[i] = (byte)R.Next(256);
                Strided(rows, at, stride, (byte)R.Next(256), "KindSimd");
            }
    }

    static void Strided(byte* rows, int at, int stride, byte mask, string what)
    {
        var before = new ReadOnlySpan<byte>(rows, 8 * stride).ToArray();
        var x = KindSimd.Load<int>(rows, at, stride);
        var ok = true;
        for (var i = 0; i < 8; i++) ok &= x[i] == BitConverter.ToInt32(before, i * stride + at);
        Check(what + " Load", ok, () => $"stride {stride} at {at}");
        var m = KindSimd.Mask<int>((ulong)mask << 16, 16);
        for (var i = 0; i < 8; i++) ok &= m[i] == ((mask >> i & 1) != 0 ? -1 : 0);
        KindSimd.Store(rows, at, stride, Vector256.ConditionalSelect(m, x + Vector256.Create(0x01010101), x));
        for (var i = 0; i < 8; i++)
            if ((mask >> i & 1) != 0) BitConverter.TryWriteBytes(before.AsSpan(i * stride + at), BitConverter.ToInt32(before, i * stride + at) + 0x01010101);
        Check(what + " Store", new ReadOnlySpan<byte>(rows, 8 * stride).SequenceEqual(before), () => $"stride {stride} at {at}");
    }

    public static void Packed()
    {
        R ??= new Random(1);
        var rows = stackalloc byte[8 * 64];
        foreach (var (at, stride) in new[] { (1, 8), (2, 8), (3, 8), (1, 12), (2, 16), (5, 12) })
        {
            for (var i = 0; i < 512; i++) rows[i] = (byte)R.Next(256);
            Strided(rows, at, stride, 0xFF, "KindSimd unaligned field");
        }
    }
}
