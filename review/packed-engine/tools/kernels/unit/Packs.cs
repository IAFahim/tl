using System.Runtime.InteropServices;
using Tl;
using static KernReview.Program;
namespace KernReview;

unsafe sealed class Lib : IDisposable
{
    public sealed class Kind
    {
        public int Combine, Bytes, Style;
        public bool Linear, Pulses, Many, Declared;
        public List<(int At, int Type)> Fields = new();
        public Dictionary<(int T, int Tick, int D), List<byte[]>> Values = new();
        public bool Floats => Fields.Any(f => f.Type == 8);
    }

    public int[] Duration; public bool[] Loops; public bool Mixed;
    public List<Kind> Kinds = new();
    readonly List<nint> _all = new();
    public KindPack* Pack;
    public KindPackBuild Builder, Fresh;
    public ulong*[] EarKeys = [];
    public LibraryTimeline* Tls; public ulong* Ears; public int EarCount;
    public List<(ulong Key, int From, int To)>[] Steps;

    T* New<T>(long n) where T : unmanaged { var p = NativeMemory.AllocZeroed((nuint)Math.Max(1, n) * (nuint)sizeof(T)); _all.Add((nint)p); return (T*)p; }

    public static int SizeOf(int type) => type switch { 0 or 1 or 10 => 1, 2 or 3 => 2, 6 or 7 or 9 => 8, _ => 4 };

    static void Num(Random r, int type, int style, byte* at)
    {
        long v = style switch
        {
            0 => r.Next(-3, 4), 1 => r.Next(-40, 61), 2 => r.Next(-300000, 300001), 3 => r.Next(5) switch { 0 => long.MaxValue, 1 => long.MinValue, 2 => int.MinValue, 3 => int.MaxValue, _ => r.NextInt64() },
            4 => 255, 5 => r.Next(2) == 0 ? 255 : -255, 6 => 0, _ => r.Next(0, 6),
        };
        if (style == 3 && type is 4 && r.Next(2) == 0) v = r.Next(2) == 0 ? int.MinValue : int.MaxValue;
        if (type == 10) v = v & 1;
        if (type == 8)
        {
            var f = style switch { 0 => r.Next(-40, 41) * .125f, 1 => r.Next(-65535, 65536) / 256f, 2 => r.NextSingle() * 10 - 5, 3 => new[] { 0f, -0f, 1e8f, -1e8f, .1f, float.NaN, float.PositiveInfinity, 1e-40f, .3f }[r.Next(9)], 4 => 65535f, 5 => r.Next(2) == 0 ? 65535f / 32768 : -65535f / 32768, 6 => 0f, _ => r.Next(0, 256) * .25f };
            *(float*)at = f;
            return;
        }
        Buffer.MemoryCopy(&v, at, 8, SizeOf(type));
    }

    public static void Join(Kind k, byte[] total, byte[] next, bool first)
    {
        if (first) { next.CopyTo(total, 0); return; }
        fixed (byte* a = total, b = next)
        {
            if (k.Combine == 5)
            {
                if (KindLanes.Read(b + k.Fields[0].At, k.Fields[0].Type) >= KindLanes.Read(a + k.Fields[0].At, k.Fields[0].Type)) next.CopyTo(total, 0);
                return;
            }
            foreach (var (at, type) in k.Fields)
            {
                switch (type)
                {
                    case 8: *(float*)(a + at) += *(float*)(b + at); continue;
                    case 7: *(ulong*)(a + at) += *(ulong*)(b + at); continue;
                    case 9: *(double*)(a + at) += *(double*)(b + at); continue;
                }
                long x = KindLanes.Read(a + at, type), y = KindLanes.Read(b + at, type);
                var z = k.Combine switch { 1 => x + y, 2 => Math.Max(x, y), 3 => Math.Min(x, y), _ => x | y };
                Buffer.MemoryCopy(&z, a + at, 8, SizeOf(type));
            }
        }
    }

    public static Kind MakeKind(Random r, bool fades)
    {
        var k = new Kind { Combine = r.Next(1, 6), Style = r.Next(8), Pulses = r.Next(3) == 0, Many = r.Next(3) == 0 };
        if (r.Next(3) == 0) k.Combine = 1;
        if (fades) (k.Combine, k.Many, k.Style) = (1, true, 8);
        int[] types = k.Combine switch { 1 => [0, 1, 2, 3, 4, 5, 8, 4, 8], 4 => [0, 1, 2, 3, 4, 5, 10], 5 => [0, 1, 2, 3, 4, 5, 6, 8, 8, 8], _ => [0, 1, 2, 3, 4, 5, 6] };
        var n = r.Next(4) == 0 ? r.Next(1, 9) : r.Next(1, 4);
        int at = 0, align = 1;
        var fields = new List<(int, int)>();
        if (k.Combine == 5) n = r.Next(2) == 0 ? 2 : Math.Max(2, n);
        for (var i = 0; i < n; i++)
        {
            var type = types[r.Next(types.Length)];
            if (k.Combine == 5 && i == 0) type = types[r.Next(6)];
            if (fades) type = 8;
            var size = SizeOf(type);
            at = (at + size - 1) / size * size;
            fields.Add((at, type));
            at += size;
            align = Math.Max(align, size);
        }
        k.Bytes = (at + align - 1) / align * align;
        if (k.Combine == 5) k.Fields.Add(fields[0]);
        k.Fields.AddRange(fields);
        if (k.Fields.Count > 9) k.Fields.RemoveRange(9, k.Fields.Count - 9);
        k.Linear = k.Combine == 1 && fields.Count == 1 && fields[0].Item2 is 4 or 5 && r.Next(2) == 0;
        return k;
    }

    public static byte[] Row(Random r, Kind k)
    {
        var v = new byte[k.Bytes];
        fixed (byte* p = v) foreach (var (at, type) in k.Fields) Num(r, type, k.Style, p + at);
        if (k.Combine == 5) fixed (byte* p = v) Num(r, k.Fields[0].Type, k.Style is 3 or 4 or 5 ? k.Style : 7, p + k.Fields[0].At);
        return v;
    }

    public Lib(Random r, int[] durations, int kinds, int limit, bool fades = false, List<Kind> given = null)
    {
        Duration = durations;
        Mixed = r.Next(3) == 0;
        var T = durations.Length;
        Loops = durations.Select(_ => r.Next(3) != 0).ToArray();
        for (var k = 0; k < kinds; k++) Kinds.Add(given != null ? given[k] : MakeKind(r, fades));
        Tls = New<LibraryTimeline>(T);
        var meta = New<uint>(T);
        var pulseBase = New<int>(T);
        var pulseTicks = 0;
        for (var t = 0; t < T; t++)
        {
            Tls[t].Duration = (uint)durations[t];
            Tls[t].Loop = Loops[t] ? (byte)1 : (byte)0;
            meta[t] = durations[t] is > 0 and <= 65536 ? (uint)durations[t] | (Loops[t] ? 0x8000_0000u : 0) : 0;
            pulseBase[t] = r.Next(5) == 0 ? pulseTicks | int.MinValue : pulseTicks;
            if (pulseBase[t] >= 0) pulseTicks += durations[t];
        }
        var bits = New<byte>(pulseTicks);
        var masks = New<ulong>(2L * pulseTicks);
        var lanes = New<KindLanes>(64);
        var spans = New<KindValues>(64);
        var table = New<KindPulseValues>(64);
        var sides = New<KindPulseValues>(128);
        var feeds = new ulong[T];
        for (var k = 0; k < kinds; k++)
        {
            var kind = Kinds[k];
            var density = r.Next(4) switch { 0 => 1000, 1 => 300, 2 => 30, _ => 700 };
            if (given != null) goto Known;
            for (var t = 0; t < T; t++)
            {
                if (r.Next(4) == 0) continue;
                if (kind.Pulses && pulseBase[t] < 0) continue;
                int left = 0; List<byte[]> f = null, b = null;
                for (var tick = 0; tick < durations[t]; tick++)
                {
                    if (left-- <= 0 || kind.Style == 3 && r.Next(4) == 0)
                    {
                        left = durations[t] > 2000 ? r.Next(1, 900) : r.Next(1, 40);
                        f = b = null;
                        if (r.Next(1000) < density)
                        {
                            f = []; b = [];
                            var n = kind.Many ? r.Next(1, 4) : 1;
                            if (kind.Style == 8)
                            {
                                for (var i = 0; i < 3; i++) { f.Add(new byte[kind.Bytes]); b.Add(new byte[kind.Bytes]); }
                                foreach (var (at, _) in kind.Fields)
                                {
                                    float x, y, z;
                                    do
                                    {
                                        (x, y) = (r.Next(-30, 30) * .1f, r.Next(-30, 30) * .1f);
                                        z = r.Next(-24, 24) * .125f - (x + y);
                                    }
                                    while ((x + y + z) * 8 != MathF.Truncate((x + y + z) * 8) || x + y + z == 0);
                                    float[] parts = [x, y, z];
                                    for (var i = 0; i < 3; i++) { BitConverter.TryWriteBytes(f[i].AsSpan(at), parts[i]); BitConverter.TryWriteBytes(b[i].AsSpan(at), parts[i]); }
                                }
                            }
                            else for (var i = 0; i < n; i++)
                            {
                                f.Add(Row(r, kind));
                                b.Add(r.Next(3) == 0 ? Row(r, kind) : f[^1]);
                            }
                        }
                    }
                    if (f == null) continue;
                    if (kind.Pulses && r.Next(durations[t] < 40 ? 2 : 6) != 0) continue;
                    if (!kind.Pulses || r.Next(3) != 0) kind.Values[(t, tick, 0)] = f;
                    if (!kind.Pulses || r.Next(3) != 0) kind.Values[(t, tick, 1)] = b;
                }
            }
            Known:
            lanes[k] = new KindLanes(kind.Combine, kind.Linear, kind.Bytes) { Pulses = kind.Pulses };
            var zero = stackalloc byte[64];
            foreach (var (at, type) in kind.Fields) lanes[k].Add(zero, zero + at, type);
            foreach (var key in kind.Values.Keys) if (!kind.Pulses) feeds[key.T] |= 1ul << k;
            if (kind.Pulses)
            {
                var start = New<int>(2L * pulseTicks + 1);
                var data = New<byte>((long)kind.Values.Values.Sum(v => v.Count) * kind.Bytes);
                var at = 0;
                for (var t = 0; t < T; t++)
                    for (var tick = 0; pulseBase[t] >= 0 && tick < durations[t]; tick++)
                        for (var d = 0; d < 2; d++)
                        {
                            var cell = (pulseBase[t] + tick << 1) + d;
                            start[cell] = at;
                            if (!kind.Values.TryGetValue((t, tick, d), out var vs)) continue;
                            bits[pulseBase[t] + tick] |= (byte)(1 << d);
                            masks[cell] |= 1ul << k;
                            foreach (var v in vs) v.CopyTo(new Span<byte>(data + (long)at++ * kind.Bytes, kind.Bytes));
                        }
                start[2 * pulseTicks] = at;
                table[k] = new KindPulseValues { Start = start, Data = data, Stride = kind.Bytes, Cells = 2 * pulseTicks };
            }
            else
            {
                var stride = (4 + 2 * kind.Bytes + 7) & ~7;
                var row = New<int>(T);
                var rows = 0;
                for (var t = 0; t < T; t++) { row[t] = (feeds[t] >> k & 1) == 0 ? -1 : rows; if (row[t] >= 0) rows += durations[t]; }
                var data = New<byte>((long)rows * stride);
                foreach (var (key, vs) in kind.Values)
                {
                    var head = data + (long)(row[key.T] + key.Tick) * stride;
                    *(uint*)head |= 1u | 2u << key.D;
                    var total = new byte[kind.Bytes];
                    for (var i = 0; i < vs.Count; i++) Join(kind, total, vs[i], i == 0);
                    total.CopyTo(new Span<byte>(head + 4 + key.D * kind.Bytes, kind.Bytes));
                    if (vs.Count > 1 && kind.Combine == 1 && kind.Floats && !kind.Declared) spans[k].Mixed = true;
                }
                spans[k].Row = row; spans[k].Data = data; spans[k].Stride = stride; spans[k].Front = 4; spans[k].Back = 4 + kind.Bytes; spans[k].TimelineCount = T;
            }
        }
        var score = new KindScore { CellBase = New<int>(T + 1), TimelineCount = T, Masks = New<LibraryKindTimeline>(T) };
        for (var t = 0; t < T; t++)
        {
            score.Masks[t].KindMask = feeds[t];
            score.CellBase[t] = score.Cells;
            score.Cells += durations[t] * System.Numerics.BitOperations.PopCount(feeds[t]);
        }
        score.Start = New<int>(score.Cells + 1);
        for (var k = 0; k < kinds; k++)
            if (!Kinds[k].Pulses)
                foreach (var key in Kinds[k].Values.Keys) score.Start[score.CellOf((ushort)(key.T + 1), key.Tick, k) + 1] = 1;
        for (var c = 0; c < score.Cells; c++) score.Start[c + 1] += score.Start[c];
        for (var k = 0; k < kinds; k++)
        {
            var kind = Kinds[k];
            if (kind.Pulses) continue;
            var start = New<int>(2L * score.Cells + 1);
            var data = New<byte>((long)kind.Values.Values.Sum(v => v.Count) * kind.Bytes);
            var at = 0;
            for (var t = 0; t < T; t++)
                for (var tick = 0; tick < durations[t]; tick++)
                    for (var d = 0; d < 2; d++)
                    {
                        var cell = score.CellOf((ushort)(t + 1), tick, k);
                        if (cell < 0) break;
                        if (kind.Values.TryGetValue((t, tick, d), out var vs)) foreach (var v in vs) v.CopyTo(new Span<byte>(data + (long)at++ * kind.Bytes, kind.Bytes));
                        start[2 * cell + d + 1] = at;
                    }
            for (var n = 1; n <= 2 * score.Cells; n++) start[n] = Math.Max(start[n], start[n - 1]);
            sides[2 * k] = new KindPulseValues { Start = start, Data = data, Stride = kind.Bytes, Cells = 2 * score.Cells };
        }
        Steps = new List<(ulong, int, int)>[T];
        EarCount = r.Next(3);
        Ears = EarCount == 0 ? null : New<ulong>(16 * 65);
        for (var e = 0; e < EarCount; e++)
        {
            var to = Ears + e * 65;
            to[0] = (ulong)r.Next(1, 4);
            for (var i = 0; i < (int)to[0]; i++) (to[2 * i + 1], to[2 * i + 2]) = ((ulong)r.Next(1, 6), (ulong)r.Next(1, 8));
        }
        for (var t = 0; t < T; t++)
        {
            Steps[t] = new();
            for (var n = r.Next(5); n > 0; n--) { var a = r.Next(durations[t]); Steps[t].Add(((ulong)r.Next(1, 6), a, r.Next(a + 1, durations[t] + 1))); }
            Tls[t].StageCount = 1;
            Tls[t].Stages = New<LibraryStage>(1);
            Tls[t].Stages->End = uint.MaxValue;
            Tls[t].Stages->StepCount = Steps[t].Count;
            var steps = Tls[t].Stages->Steps = New<LibraryStep>(Steps[t].Count);
            for (var i = 0; i < Steps[t].Count; i++) (steps[i].PairKey, steps[i].WindowStart, steps[i].WindowEnd) = (Steps[t][i].Key, (uint)Steps[t][i].From, (uint)Steps[t][i].To);
        }
        var tables = new KindTables { Timelines = Tls, TimelineCount = T, PulseBase = pulseBase, PulseBits = bits, PulseMasks = masks };
        Builder = new KindPackBuild(tables, score, lanes, spans, table, sides, meta, Mixed) { Ears = Ears, EarCount = EarCount };
        Fresh = Builder;
        Pack = Builder.Build(kinds == 64 ? ~0ul : (1ul << kinds) - 1, limit);
        EarCount = Builder.EarCount;
    }

    public void Dispose()
    {
        KindPack.Free(Pack);
        foreach (var p in _all) NativeMemory.Free((void*)p);
    }
}

static unsafe class Packs
{
    static readonly int[] Edge = [1, 2, 3, 31, 32, 33, 63, 64, 65, 96, 128];

    static string Hex(byte* p, int n) => Convert.ToHexString(new ReadOnlySpan<byte>(p, n));

    static bool Same(Lib.Kind k, byte* a, byte[] want)
    {
        fixed (byte* b = want)
            foreach (var (at, type) in k.Fields)
            {
                if (type == 8 && float.IsNaN(*(float*)(a + at)) && float.IsNaN(*(float*)(b + at))) continue;
                for (var i = 0; i < Lib.SizeOf(type); i++) if (a[at + i] != b[at + i]) return false;
            }
        return true;
    }

    static bool Zero(Lib.Kind k, byte[] want) { fixed (byte* b = want) foreach (var (at, type) in k.Fields) for (var i = 0; i < Lib.SizeOf(type); i++) if (b[at + i] != 0) return false; return true; }

    public static void Run(int seed, int rounds, string only)
    {
        long packed = 0, listed = 0, dropped = 0, wide = 0, long_ = 0, states = 0, floats = 0;
        for (var round = 0; round < rounds; round++)
        {
            var r = new Random(seed * 100003 + round);
            var big = only == "big" || only == "" && round % 40 == 39;
            var T = big ? r.Next(1, 4) : r.Next(1, 12);
            var ds = new int[T];
            for (var t = 0; t < T; t++) ds[t] = big && t == 0 ? r.Next(3) switch { 0 => 65534, 1 => 65535, _ => r.Next(20000, 65534) } : r.Next(3) == 0 ? r.Next(1, 400) : Edge[r.Next(Edge.Length)];
            var limit = r.Next(3) == 0 ? r.Next(2, 60) : 65536;
            using var lib = new Lib(r, ds, big ? r.Next(1, 4) : r.Next(4) == 0 ? r.Next(8, 25) : r.Next(1, 8), limit, only == "fades");
            var p = lib.Pack;
            if (big) long_++;
            if (p == null) { dropped += lib.Kinds.Count; continue; }
            if (p->Wide) wide++;
            floats += p->Floats;
            packed += System.Numerics.BitOperations.PopCount(p->Kinds & ~p->Listed);
            listed += System.Numerics.BitOperations.PopCount(p->Listed);
            dropped += lib.Kinds.Count - System.Numerics.BitOperations.PopCount(p->Kinds);
            for (var s = 0; s < 6; s++) { State(r, lib, p, round, s); states++; }
        }
        Console.WriteLine($"  kinds packed {packed}, listed {listed}, left out {dropped}; wide packs {wide}, long timelines {long_}, float lanes {floats}, states {states}");
    }

    static void State(Random r, Lib lib, KindPack* p, int round, int state)
    {
        var fit = Enumerable.Range(0, lib.Duration.Length).Where(t => p->Duration[t] != 0).ToArray();
        for (var t = 0; t < lib.Duration.Length; t++) Check("Duration fits", (p->Duration[t] != 0) == (lib.Duration[t] is > 0 and < 65535), () => "duration");
        if (fit.Length == 0) return;
        var back = r.Next(2) == 0;
        long clock = r.Next(5) switch { 0 => 0, 1 => r.NextInt64(), 2 => -r.NextInt64(), 3 => long.MinValue + 200, _ => long.MaxValue - 200 };
#if RETURN
        p->Return(clock, back);
#else
        p->Clock = clock - (back ? -1 : 1);
        for (var t = 0; t < 3 * p->Timelines; t++) p->Used[t] = 0;
        p->Turn(back ? -1 : 1);
        p->Gathers = true;
#endif
        int columns = r.Next(5) switch { 0 => 1, 1 => 256, 2 => r.Next(1, 257), _ => r.Next(1, 24) }, size = p->Wide ? 4 : 2;
        var keep = new List<Guard>();
        var end = r.Next(2) == 0;
        var cells = Guard.Of<byte>(columns * 64 * size, end, keep);
        var plays = new (int T, bool Rev, int Tick)[columns * 64];
        for (var i = 0; i < plays.Length; i++)
        {
            var cell = KindPack.Empty;
            plays[i].T = -1;
            if (r.Next(8) != 0)
            {
                var t = fit[r.Next(fit.Length)];
                var rev = lib.Mixed && r.Next(3) == 0;
                var tick = r.Next(3) switch { 0 => 0, 1 => p->Duration[t] - 1, _ => r.Next(p->Duration[t]) };
                plays[i] = (t, rev, tick);
                if (p->Used[t] == 0) p->Set(t);
                cell = p->CellOf(t, rev, tick, 0);
                p->Mark(rev ? t + p->Timelines : t, cell);
                Check("CellOf in range", cell >= p->First[rev ? t + p->Timelines : t] && cell < p->First[rev ? t + p->Timelines : t] + p->Duration[t] && cell < p->Cells, () => "cell");
                Check("TickOf", p->TickOf(t, rev, cell, 0) == tick, () => $"tick {tick}");
                Check("CellOf lead", Math.Abs(clock) > 1 && p->CellOf(t, rev, tick, 1) >= p->First[rev ? t + p->Timelines : t] && p->CellOf(t, rev, tick, -1) < p->First[rev ? t + p->Timelines : t] + p->Duration[t] || Math.Abs(clock) <= 1, () => "lead");
            }
            if (size == 4) ((int*)cells)[i] = cell;
            else ((ushort*)cells)[i] = (ushort)cell;
        }
        p->Spread();
        var record = Guard.Of<byte>(Math.Max(1, p->Record), end, keep);
        Gather(p, cells, columns, record);
        Compare(lib, p, record, plays, columns, back, 0, "now", round, state);
        Listed(lib, p, cells, plays, columns, back, round);
        Hears(lib, p, cells, record, plays, columns);
        var lead = r.Next(32);
        var window = Guard.Of<byte>(Math.Max(1, 32L * p->Record), end, keep);
        Look(p, cells, columns, window, lead);
        foreach (var j in new[] { 0, 1, r.Next(32 - lead), 31 - lead }) if (j < 32 - lead) Compare(lib, p, window + (long)(lead + j) * p->Record, plays, columns, back, j, "ahead", round, state);
        for (var n = 0; n < 5; n++)
        {
            var step = r.Next(8) == 0 ? back ? 1 : -1 : back ? -1 : 1;
            back = step < 0;
            p->Turn(step);
            for (var i = 0; i < plays.Length; i++)
            {
                if (plays[i].T < 0) continue;
                var (t, rev, tick) = plays[i];
                var next = tick + (rev != back ? -1 : 1);
                var d = p->Duration[t];
                next = next < 0 ? d - 1 : next == d ? 0 : next;
                plays[i].Tick = next;
                var c = size == 4 ? ((int*)cells)[i] : ((ushort*)cells)[i];
                if (i % 7 == 0) Check("TickOf after Turn", p->TickOf(t, rev, c, 0) == next && p->TickOf(t, rev, c, step) == tick && p->CellOf(t, rev, next, 0) == c, () => $"d {d} next {next} got {p->TickOf(t, rev, c, 0)} before {tick} got {p->TickOf(t, rev, c, step)}");
            }
        }
        p->Spread();
        Gather(p, cells, columns, record);
        Compare(lib, p, record, plays, columns, back, 0, "turned", round, state);
        Guard.Free(keep);
    }

    static void Gather(KindPack* p, byte* cells, int columns, byte* record)
    {
        for (var w = 0; w < p->Words; w++)
            if (p->Wide) PackKernels.Gather((int*)cells, columns, in p->Word[w], p->Frame + (nint)w * p->Cells, (ushort*)record + w * 256);
            else PackKernels.Gather((ushort*)cells, columns, in p->Word[w], p->Frame + (nint)w * p->Cells, (ushort*)record + w * 256);
        for (var f = 0; f < p->Floats; f++)
            if (p->Wide) PackKernels.Gather((int*)cells, columns, p->Rise + (nint)f * p->Cells, (float*)(record + p->Words * 512) + f * 64);
            else PackKernels.Gather((ushort*)cells, columns, p->Rise + (nint)f * p->Cells, (float*)(record + p->Words * 512) + f * 64);
    }

    static void Look(KindPack* p, byte* cells, int columns, byte* window, int tick)
    {
        var starts = new int[64 * 256];
        var lines = NativeMemory.AlignedAlloc(64 * 8 * 32, 64);
        fixed (int* at = starts)
        {
            for (var e = 0; e < 64; e++)
                for (var i = 0; i < columns; i++) at[e * 256 + i] = p->Where[p->Wide ? ((int*)cells)[i * 64 + e] : ((ushort*)cells)[i * 64 + e]];
            for (var w = 0; w < p->Words; w++)
            {
                for (var e = 0; e < 64; e++) PackKernels.Ahead(at + e * 256, columns, in p->Word[w], p->Spans + (nint)w * p->SpanCells, (ushort*)lines + e * 128);
                PackKernels.TurnAll((ushort*)lines, window + (nint)tick * p->Record + w * 512, p->Record, 32 - tick);
            }
            for (var f = 0; f < p->Floats; f++)
                for (var e = 0; e < 64; e++)
                {
                    PackKernels.Ahead(at + e * 256, columns, p->Lifts + (nint)f * p->SpanCells, (float*)lines);
                    for (var j = 0; j < 32 - tick; j++) *(float*)(window + (nint)(tick + j) * p->Record + p->Words * 512 + f * 256 + e * 4) = ((float*)lines)[j];
                }
        }
        NativeMemory.AlignedFree(lines);
    }

    static List<byte[]> At(Lib lib, KindPack* p, Lib.Kind kind, (int T, bool Rev, int Tick) play, bool back, int ahead)
    {
        if (play.T < 0) return null;
        var d = play.Rev != back ? 1 : 0;
        var tick = play.Tick + (d == 0 ? ahead : -ahead);
        var n = p->Duration[play.T];
        if (tick < 0 || tick >= n)
        {
            if (!lib.Loops[play.T]) return null;
            tick = (tick % n + n) % n;
        }
        return kind.Values.GetValueOrDefault((play.T, tick, d));
    }

    static bool Naive(Lib lib, KindPack* p, Lib.Kind kind, (int T, bool Rev, int Tick)[] plays, int columns, int e, bool back, int ahead, byte[] total)
    {
        var has = false;
        for (var i = 0; i < columns; i++)
            if (At(lib, p, kind, plays[i * 64 + e], back, ahead) is { } vs)
                foreach (var v in vs) { Lib.Join(kind, total, v, !has); has = true; }
        return has;
    }

    static string Name(Lib.Kind k) => new[] { "", "Sum", "Max", "Min", "Or", "Pick" }[k.Combine] + (k.Combine == 1 && k.Floats ? k.Many ? " float many" : " float" : k.Pulses ? " pulses" : "");

    static void Compare(Lib lib, KindPack* p, byte* record, (int T, bool Rev, int Tick)[] plays, int columns, bool back, int ahead, string when, int round, int state)
    {
        for (var k = 0; k < lib.Kinds.Count; k++)
        {
            if (((p->Kinds & ~p->Listed) >> k & 1) == 0) continue;
            var kind = lib.Kinds[k];
            var has = p->Has(k, record, ~0ul);
            var room = new int[64];
            var all = new byte[64 * kind.Bytes];
            fixed (byte* into = all)
            fixed (int* lane = room)
            {
                p->Read(k, record, has, into);
                var totals = new byte[64][];
                for (var e = 0; e < 64; e++)
                {
                    var total = totals[e] = new byte[kind.Bytes];
                    var want = Naive(lib, p, kind, plays, columns, e, back, ahead, total);
                    var got = (has >> e & 1) != 0;
                    var id = e;
                    var kk = k;
                    if (got != want) { Check($"{when} {Name(kind)} has", kind.Linear && want && !got && Zero(kind, total), () => $"round {round} state {state} kind {kk} e {id} has {got} want {want} total {Convert.ToHexString(total)}"); continue; }
                    if (!got) continue;
                    var at = into + e * kind.Bytes;
                    Check($"{when} {Name(kind)}", Same(kind, at, total), () => $"round {round} state {state} kind {kk} e {id} slots {columns} style {kind.Style} many {kind.Many} fields {string.Join(",", kind.Fields)} got {Show(kind, into2(all, id, kind.Bytes))} want {Show(kind, total)}");
                }
                foreach (var (at, type) in kind.Fields)
                {
                    if (Lib.SizeOf(type) != 4 || has == 0) continue;
                    var x = p->Lane(k, record, at, lane);
                    for (var e = 0; e < 64; e++)
                    {
                        if ((has >> e & 1) == 0) continue;
                        var bits = BitConverter.ToInt32(totals[e], at);
                        var id = e;
                        var gotBits = x[e];
                        Check($"{when} lane {Name(kind)}", bits == gotBits || type == 8 && float.IsNaN(BitConverter.Int32BitsToSingle(bits)) && float.IsNaN(BitConverter.Int32BitsToSingle(gotBits)), () => $"round {round} state {state} e {id} at {at} got {gotBits:x} want {bits:x}");
                    }
                }
            }
        }
    }

    static byte[] into2(byte[] all, int e, int bytes) => all.AsSpan(e * bytes, bytes).ToArray();

    static string Show(Lib.Kind k, byte[] v) => string.Join(" ", k.Fields.Select(f => f.Type == 8 ? BitConverter.ToSingle(v, f.At).ToString("R") : f.Type >= 6 && f.Type != 10 ? BitConverter.ToInt64(v, f.At).ToString() : Convert.ToHexString(v, f.At, Lib.SizeOf(f.Type))));

    static void Listed(Lib lib, KindPack* p, byte* cells, (int T, bool Rev, int Tick)[] plays, int columns, bool back, int round)
    {
        for (var k = 0; k < lib.Kinds.Count; k++)
        {
            if ((p->Kinds >> k & 1) == 0) continue;
            for (var side = 0; side < 2; side++)
            {
                if (p->Kind[k].Side[side] == 0) continue;
                var kind = lib.Kinds[k];
                var list = p->Lists[KindStore.Listing(k, side)];
                list.Cells = cells; list.Where = p->Where; list.Wide = p->Wide;
                for (var e = 0; e < 64; e++)
                    for (var i = 0; i < columns; i++)
                    {
                        var vs = At(lib, p, kind, plays[i * 64 + e], back, 0);
                        var at = list.Of(e, i, out var count);
                        var ok = count == (vs?.Count ?? 0);
                        for (var n = 0; ok && n < count; n++) ok = new ReadOnlySpan<byte>(at + n * kind.Bytes, kind.Bytes).SequenceEqual(vs[n]);
                        Check($"list {side}", ok, () => $"round {round} kind {k} e {e} slot {i} count {count}");
                    }
            }
        }
    }

    static void Hears(Lib lib, KindPack* p, byte* cells, byte* record, (int T, bool Rev, int Tick)[] plays, int columns)
    {
        for (var ear = 0; ear < p->Hears; ear++)
        {
#if SIGNED
            if (p->Ear[ear] == 0) continue;
            int at = (ushort)p->Ear[ear];
            var marks = PackKernels.Marks(record, p->Ear[ear]);
#else
            var at = p->Ear[ear] - 1;
            if (at < 0) continue;
            var marks = PackKernels.Marks((ushort*)record + at);
#endif
            for (var e = 0; e < 64; e++)
            {
                var any = false;
                for (var i = 0; i < columns; i++)
                {
                    var play = plays[i * 64 + e];
                    var want = false;
                    if (play.T >= 0)
                        foreach (var (key, from, to) in lib.Steps[play.T])
                        {
                            if (play.Tick < from || play.Tick >= to) continue;
                            var when = 4 | (play.Tick == from ? 1 : 0) | (play.Tick == to - 1 ? 2 : 0);
                            for (var n = 0; n < (int)lib.Ears[ear * 65]; n++) want |= lib.Ears[ear * 65 + 2 * n + 1] == key && ((int)lib.Ears[ear * 65 + 2 * n + 2] & when) != 0;
                        }
                    any |= want;
                    var cell = p->Wide ? ((int*)cells)[i * 64 + e] : ((ushort*)cells)[i * 64 + e];
                    var got = (p->Spans[(nint)(at >> 8) * p->SpanCells + p->Where[cell]] & p->EarBit[ear]) != 0;
                    Check("Hears", got == want, () => "hears");
                }
                Check("Heard marks", (marks >> e & 1) != 0 == any, () => "heard");
            }
        }
    }
}
