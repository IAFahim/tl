using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using KindPure;
using Tl;
using Movement = TlSystems.TlSystem_SimdColumns_global__KindPure_Movement;
using Vitals = TlSystems.TlSystem_SimdColumns_global__KindPure_Vitals;

namespace SimdColumns;

public unsafe struct Lane
{
    public ushort Mask, Up;
    public int At, Bits;

    public static Lane Of(int at, int max)
    {
        var bits = Math.Max(1, 32 - (int)uint.LeadingZeroCount((uint)max));
        return new Lane { At = at, Bits = bits, Mask = (ushort)(((1 << bits) - 1) << at), Up = (ushort)(1 << (16 - at)) };
    }

    public readonly int Of(int word) => (word & Mask) >> At;
}

public sealed unsafe class Tables : IDisposable
{
    public const ushort Empty = 0, Paused = 1, Closing = 2, Reserved = 3, End = 0x8000;
    public const byte PackedClosing = 61, PackedPaused = 62, PackedEmpty = 63;
    public const int PackedRing = 61, Ahead = 64;

    struct Tick
    {
        public float Lift;
        public Speed Walk;
        public int Damage, Stat, BeginDamage, BeginStat;
        public bool HasLift, HasWalk;
    }

    public readonly int Timelines, Cells;
    public readonly bool Floats, Finite;
    public readonly ushort* First, Ring, At, Owner;
    public readonly byte* Uses;
    public readonly ushort* Frame;
    public readonly int* Where;
    public readonly float* Lifts;
    public readonly byte* Planes;
    public readonly float* Speeds;
    public readonly Lane Lift, Damage, Stat;
    public readonly int Key, Flush, PlaneBytes;
    public readonly float LiftScale;
    readonly bool[] _loops;
    readonly ushort* _words;
    readonly ushort* _spans;
    readonly float* _liftSpans;
    readonly int* _spanAt;
    readonly int _spanCells;
    readonly float* _lifts;
    readonly int* _begin;
    readonly int* _signs;
    readonly List<nint> _owned = new();
    int _dir;

    public long Bytes { get; private set; }
    public float SignedLift { get; private set; }
    public int DamageSign => _signs[_dir * 3 + 1];
    public int StatSign => _signs[_dir * 3 + 2];
    public float* SpeedsNow => Speeds + _dir * 8;

    T* New<T>(long count) where T : unmanaged
    {
        var bytes = (nuint)(count * sizeof(T) + 63) & ~(nuint)63;
        var at = NativeMemory.AlignedAlloc(bytes, 64);
        NativeMemory.Clear(at, bytes);
        _owned.Add((nint)at);
        Bytes += (long)bytes;
        return (T*)at;
    }

    public Tables(byte[] library, string[] kindNames, bool forceFloats)
    {
        using var world = new TimelineWorld(library);
        using var probe = new PlaybackTable(1, 1);
        using var store = new KindStore(world, probe, kindNames, new[] { ulong.MaxValue >> (64 - kindNames.Length) });
        world.Tick(probe);
        var view = world.SystemView;
        Timelines = view.TimelineCount;
        First = New<ushort>(Timelines);
        Ring = New<ushort>(Timelines);
        At = New<ushort>(Timelines);
        Uses = New<byte>(Timelines);
        _loops = new bool[Timelines];
        var cells = (int)Reserved;
        for (var t = 0; t < Timelines; t++)
        {
            First[t] = (ushort)cells;
            _loops[t] = view.Timelines[t].Loop != 0;
            Ring[t] = (ushort)(view.Timelines[t].Duration + (_loops[t] ? 0 : 1));
            Finite |= !_loops[t];
            cells += Ring[t];
            if (cells > ushort.MaxValue) throw new NotSupportedException("More than 65,532 timeline ticks need 4-byte cells.");
        }
        Cells = cells;
        Owner = New<ushort>(Cells);
        for (var t = 0; t < Timelines; t++) new Span<ushort>(Owner + First[t], Ring[t]).Fill((ushort)(t + 1));

        var ticks = Read(world, store, view);
        var signs = _signs = New<int>(6);
        var speeds = new List<Speed>[] { new(), new() };
        int maxDamage = 0, maxStat = 0, maxScaled = 0, shift = 0;
        var narrow = !forceFloats;
        for (var d = 0; d < 2; d++)
            for (var c = 0; c < Cells; c++)
            {
                ref var v = ref ticks[d * Cells + c];
                Sign(ref signs[d * 3 + 1], v.Damage, "Damage");
                Sign(ref signs[d * 3 + 1], v.BeginDamage, "Damage");
                Sign(ref signs[d * 3 + 2], v.Stat, "StatChange");
                Sign(ref signs[d * 3 + 2], v.BeginStat, "StatChange");
                maxDamage = Math.Max(maxDamage, Math.Abs(v.Damage));
                maxStat = Math.Max(maxStat, Math.Abs(v.Stat));
                if (v.HasWalk && !speeds[d].Contains(v.Walk)) speeds[d].Add(v.Walk);
                if (!v.HasLift || !narrow) continue;
                while (shift < 12 && v.Lift * (1 << shift) != MathF.Truncate(v.Lift * (1 << shift))) shift++;
                var sign = MathF.Sign(v.Lift);
                if (shift == 12 || sign == 0 || signs[d * 3] == -sign || MathF.Abs(v.Lift) > 255) narrow = false;
                else signs[d * 3] = sign;
            }
        for (var c = 0; c < 2 * Cells && narrow; c++) maxScaled = Math.Max(maxScaled, (int)MathF.Abs(ticks[c].Lift * (1 << shift)));
        Floats = !narrow || maxScaled > 255;
        LiftScale = 1f / (1 << shift);
        Speeds = New<float>(16);
        for (var d = 0; d < 2; d++)
        {
            speeds[d].Sort(static (a, b) => a.Priority.CompareTo(b.Priority));
            if (speeds[d].Count > 7) throw new NotSupportedException("More than 7 distinct speeds need a wider key.");
            for (var i = 0; i < speeds[d].Count; i++)
            {
                if (i > 0 && speeds[d][i].Priority == speeds[d][i - 1].Priority) throw new NotSupportedException("Two speeds share a priority; ties need the slot order.");
                Speeds[d * 8 + 1 + i] = speeds[d][i].Value;
            }
        }
        var maxLift = Floats ? 1 : maxScaled;
        Lift = Lane.Of(0, maxLift);
        Damage = Lane.Of(Lift.Bits, maxDamage);
        Stat = Lane.Of(Damage.At + Damage.Bits, maxStat);
        Key = Math.Max(8, Stat.At + Stat.Bits);
        if (Key + 32 - (int)uint.LeadingZeroCount((uint)Math.Max(speeds[0].Count, speeds[1].Count)) > 15) throw new NotSupportedException("The kinds need a second 16-bit word.");
        Flush = Math.Max(1, 255 / Math.Max(1, Math.Max(maxLift, Math.Max(maxDamage, maxStat))));

        _words = New<ushort>(4L * Cells + 64);
        _begin = New<int>(2L * Cells);
        if (Floats) _lifts = New<float>(4L * Cells + 64);
        for (var d = 0; d < 2; d++)
            for (var t = 0; t < Timelines; t++)
                for (var i = 0; i < 2 * Ring[t]; i++)
                {
                    var tick = i % Ring[t];
                    var c = First[t] + tick;
                    ref var v = ref ticks[d * Cells + c];
                    var at = 2 * (d * Cells + First[t]) + i;
                    if (Floats) _lifts[at] = v.HasLift ? v.Lift : -0f;
                    if (!_loops[t] && tick == Ring[t] - 1)
                    {
                        _words[at] = End;
                        continue;
                    }
                    var lift = !v.HasLift ? 0 : Floats ? 1 : (int)MathF.Abs(v.Lift * (1 << shift));
                    var rank = v.HasWalk ? 1 + speeds[d].IndexOf(v.Walk) : 0;
                    _words[at] = (ushort)(lift << Lift.At | Math.Abs(v.Damage) << Damage.At | Math.Abs(v.Stat) << Stat.At | rank << Key);
                    _begin[d * Cells + c] = Math.Abs(v.BeginDamage) << 16 | Math.Abs(v.BeginStat);
                }
        _spanAt = New<int>(Timelines + 1);
        var room = 2 * Ahead;
        for (var t = 0; t < Timelines; t++)
        {
            _spanAt[t + 1] = room;
            room += Ring[t] + Ahead;
        }
        _spanCells = room;
        _spans = New<ushort>(2L * room);
        if (Floats)
        {
            _liftSpans = New<float>(2L * room);
            new Span<float>(_liftSpans, 2 * room).Fill(-0f);
        }
        _spans[Ahead] = _spans[room + Ahead] = End;
        for (var d = 0; d < 2; d++)
            for (var t = 0; t < Timelines; t++)
                for (var i = 0; i < Ring[t] + Ahead; i++)
                {
                    int ring = Ring[t], last = _loops[t] ? ring - 1 : ring - 2;
                    if (!_loops[t] && i >= ring) break;
                    var from = 2 * (d * Cells + First[t]) + (d == 0 ? i % ring : ((last - i) % ring + ring) % ring);
                    var to = d * room + _spanAt[t + 1] + i;
                    _spans[to] = _words[from];
                    if (Floats) _liftSpans[to] = _lifts[from];
                }
        Frame = New<ushort>(Cells + 128) + 32;
        Where = New<int>(Cells + 16);
        if (Floats)
        {
            Lifts = New<float>(Cells + 64) + 16;
            for (var c = 0; c < Reserved; c++) Lifts[c] = -0f;
        }
        PlaneBytes = Floats ? 512 : 256;
        Planes = New<byte>((long)Timelines * PlaneBytes);
        Turn(true, false);
    }

    static void Sign(ref int sign, int value, string kind)
    {
        if (value == 0) return;
        var next = value > 0 ? 1 : -1;
        if (sign == -next) throw new NotSupportedException(kind + " mixes signs and needs a sign bit.");
        sign = next;
    }

    Tick[] Read(TimelineWorld world, KindStore store, LibraryView view)
    {
        var ticks = new Tick[2 * Cells];
        var fill = new Movement.KindFill { Store = store };
        var hits = default(Vitals.KindPulses_0);
        var stats = default(Movement.KindPulses_2);
        var lift = store.IndexOf("KindPure.Lift");
        var walk = store.IndexOf("KindPure.Locomotion");
        var damage = store.IndexOf("KindPure.Damage");
        var stat = store.IndexOf("KindPure.StatChange");
        store.Join("KindPure.Lift", sizeof(float), "KindPure.Jump.Evaluate:0", 0, out var liftPart);
        store.Join("KindPure.Locomotion", sizeof(Speed), "KindPure.Walk.Evaluate:0", 0, out var walkPart);
        var lifts = store.SpanValues(lift, liftPart, ref fill);
        var walks = store.SpanValues(walk, walkPart, ref fill);
        var kinds = view.Kinds;
        for (var t = 0; t < Timelines; t++)
        {
            var id = (ushort)(t + 1);
            var tl = view.Timelines + t;
            var tk = kinds.Timelines + t;
            var windows = kinds.Windows(tk);
            var events = kinds.Events(tk);
            for (ushort tick = 0; tick < tl->Duration; tick++)
                for (var d = 0; d < 2; d++)
                {
                    ref var v = ref ticks[d * Cells + First[t] + tick];
                    var head = lifts->HeadOf(id, tick);
                    if ((*head >> (lifts->Shift + 1 + d) & 1) != 0)
                    {
                        v.HasLift = true;
                        v.Lift = *(float*)((byte*)head + (d == 0 ? lifts->Front : lifts->Back));
                    }
                    if ((*head >> (walks->Shift + 1 + d) & 1) != 0)
                    {
                        v.HasWalk = true;
                        v.Walk = *(Speed*)((byte*)head + (d == 0 ? walks->Front : walks->Back));
                    }
                    var begun = new SortedSet<uint>();
                    for (var n = 0; n < tk->EventCount; n++)
                    {
                        var feeder = kinds.Feeders + events[n].Feeder;
                        var window = windows[events[n].Window];
                        if (events[n].Op < (byte)KindEventOp.PulseStart || feeder->Trigger != 1 || tick < window.Start || tick >= window.End) continue;
                        if (begun.Add((uint)events[n].Window << 16 | events[n].Feeder)) Add(feeder->Kind, events[n].Window, ref v.BeginDamage, ref v.BeginStat);
                    }
                    for (var n = kinds.EventStart(tk, tick, d); n < kinds.EventEnd(tk, tick, d); n++)
                        if (events[n].Op >= (byte)KindEventOp.PulseStart) Add(kinds.Feeders[events[n].Feeder].Kind, events[n].Window, ref v.Damage, ref v.Stat);

                    void Add(int kind, int window, ref int hit, ref int change)
                    {
                        var step = store.StepOf(id, window, tick);
                        if (kind == damage && hits.Evaluate(0, step, tl, tick, d == 1, out var h)) hit += h;
                        if (kind == stat && stats.Evaluate(0, step, tl, tick, d == 1, out var s)) change += s;
                    }
                }
        }
        return ticks;
    }

    public int BeginOf(int cell)
    {
        var timeline = Owner[cell];
        return _begin[_dir * Cells + First[timeline - 1] + TickOf(timeline, cell - First[timeline - 1])];
    }

    public bool Loops(ushort timeline) => _loops[timeline - 1];

    public int TickOf(ushort timeline, int phase)
    {
        var tick = phase + At[timeline - 1];
        return tick >= Ring[timeline - 1] ? tick - Ring[timeline - 1] : tick;
    }

    public ushort* Spans => _spans + _dir * _spanCells;
    public float* LiftSpans => Floats ? _liftSpans + _dir * _spanCells : null;

    public int PhaseOf(ushort timeline, int tick)
    {
        var phase = tick - At[timeline - 1];
        return phase < 0 ? phase + Ring[timeline - 1] : phase;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public void Turn(bool forward, bool move = true)
    {
        _dir = forward ? 0 : 1;
        SignedLift = LiftScale * (_signs[_dir * 3] < 0 ? -1 : 1);
        var words = _words + 2L * _dir * Cells;
        var lifts = _lifts + 2L * _dir * Cells;
        for (var t = 0; t < Timelines; t++)
        {
            int ring = Ring[t], at = At[t], first = First[t];
            if (move)
            {
                at = forward ? at + 1 == ring ? 0 : at + 1 : at == 0 ? ring - 1 : at - 1;
                At[t] = (ushort)at;
            }
            var from = words + 2 * first + at;
            Kernels.Copy(from, Frame + first, ring);
            if (Floats) Kernels.Copy(lifts + 2 * first + at, Lifts + first, ring);
            Kernels.Ramp(Where + first, ring, at, _loops[t] ? ring - 1 : ring - 2, _spanAt[t + 1], _dir != 0);
            if (Uses[t] != 0) Kernels.Split(this, from, Floats ? lifts + 2 * first + at : null, ring, Planes + (long)t * PlaneBytes);
        }
    }

    public void Dispose()
    {
        foreach (var at in _owned) NativeMemory.AlignedFree((void*)at);
        _owned.Clear();
    }
}
