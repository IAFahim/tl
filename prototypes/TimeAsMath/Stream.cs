using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace TimeAsMath;

public sealed unsafe class Stream : IDisposable
{
    public const int Lanes = 16;
    const int LineBytes = 3 * 64;
    readonly Tables _tables;
    readonly Play* _plays;
    readonly ushort* _counts;
    readonly byte* _tiles;
    readonly int* _filled;
    readonly byte* _length;
    readonly float* _x, _y, _walk, _jump;
    readonly int* _stamina, _health;
    readonly int _capacity, _groups, _reach;
    public readonly int Entities;
    public int Now { get; private set; }

    public Stream(Tables tables, int entities, int capacity, int reach)
    {
        if (reach is not (16 or 32 or 64)) throw new ArgumentOutOfRangeException(nameof(reach));
        if (!Vector512.IsHardwareAccelerated || !Avx512BW.IsSupported) throw new PlatformNotSupportedException("The every-tick path of this prototype needs AVX-512.");
        _tables = tables;
        Entities = entities;
        _capacity = capacity;
        _reach = reach;
        _groups = (entities + Lanes - 1) / Lanes;
        _plays = Native.Zeroed<Play>((long)entities * capacity);
        _counts = Native.Zeroed<ushort>(_groups * Lanes);
        _tiles = (byte*)Native.Zeroed((nuint)_groups * (nuint)(reach * LineBytes));
        _filled = Native.Zeroed<int>(_groups);
        _length = Native.Zeroed<byte>(_groups);
        var padded = _groups * Lanes;
        _x = Native.Zeroed<float>(padded);
        _y = Native.Zeroed<float>(padded);
        _walk = Native.Zeroed<float>(padded);
        _jump = Native.Zeroed<float>(padded);
        _stamina = Native.Zeroed<int>(padded);
        _health = Native.Zeroed<int>(padded);
        new Span<float>(_walk, padded).Fill(1f);
        new Span<float>(_jump, padded).Fill(1f);
    }

    public long StateBytes => (long)Entities * (_capacity * sizeof(Play) + 2 + 24) + _groups * 5L;
    public long TileBytes => (long)_groups * _reach * LineBytes;

    public Outputs Read(int entity) => new(_x[entity], _y[entity], _stamina[entity], _health[entity]);

    Play* PlaysOf(int entity) => _plays + (nint)entity * _capacity;

    public bool Start(int entity, ushort timeline, int at)
    {
        var plays = PlaysOf(entity);
        var slot = Slots.Open(_tables, plays, _counts + entity, _capacity, Now);
        if (slot < 0) return false;
        plays[slot] = Slots.Begin(_tables, timeline, ref at, Now);
        var entering = _tables.Locate(_tables.Rows + timeline, (uint)at);
        _stamina[entity] += entering->LateStat;
        _health[entity] -= entering->LateDamage;
        Refresh(entity);
        return true;
    }

    public void Stop(int entity, ushort timeline)
    {
        var plays = PlaysOf(entity);
        for (var i = 0; i < _counts[entity]; i++)
            if (Slots.Is(_tables, in plays[i], timeline, Now)) plays[i] = Slots.Ended(Now);
        Refresh(entity);
    }

    public void SetSpeed(int entity, ushort timeline, int sixteenths)
    {
        var plays = PlaysOf(entity);
        for (var i = 0; i < _counts[entity]; i++)
            if (Slots.Is(_tables, in plays[i], timeline, Now)) plays[i] = Slots.AtSpeed(in plays[i], sixteenths, Now);
        Refresh(entity);
    }

    public void Pause(int entity, ushort timeline, bool pause)
    {
        var plays = PlaysOf(entity);
        for (var i = 0; i < _counts[entity]; i++)
            if (Slots.Is(_tables, in plays[i], timeline, Now)) plays[i] = Slots.Paused(in plays[i], pause, Now);
        Refresh(entity);
    }

    public void Reverse(int entity, ushort timeline, bool on)
    {
        var plays = PlaysOf(entity);
        for (var i = 0; i < _counts[entity]; i++)
            if (Slots.Is(_tables, in plays[i], timeline, Now) && on == (plays[i].Row == timeline)) plays[i] = Slots.Mirrored(_tables, in plays[i], Now);
        Refresh(entity);
    }

    public void Heal(int entity, int amount) => _health[entity] += amount;

    public void SetWalk(int entity, float value) => _walk[entity] = value;

    public void SetJump(int entity, float value) => _jump[entity] = value;

    void Refresh(int entity)
    {
        var group = entity / Lanes;
        var offset = Now - _filled[group];
        if (offset >= _length[group]) return;
        var lines = stackalloc float[3 * 64];
        Evaluate(entity, _reach, lines, lines + 64, (int*)lines + 128);
        var lane = entity % Lanes;
        for (var j = offset; j < _length[group]; j++)
        {
            var line = (float*)(_tiles + (nint)group * (_reach * LineBytes) + j * LineBytes) + lane;
            line[0] = lines[j - offset];
            line[Lanes] = lines[64 + j - offset];
            line[2 * Lanes] = lines[128 + j - offset];
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public void Tick()
    {
        var stride = (nint)_reach * LineBytes;
        for (var g = 0; g < _groups; g++)
        {
            var offset = Now - _filled[g];
            if (offset >= _length[g])
            {
                Fill(g);
                offset = 0;
            }
            var line = (float*)(_tiles + g * stride + offset * LineBytes);
            var at = g * Lanes;
            (Vector512.Load(_y + at) + Vector512.Load(line) * Vector512.Load(_jump + at)).Store(_y + at);
            (Vector512.Load(_x + at) + Vector512.Load(line + Lanes) * Vector512.Load(_walk + at)).Store(_x + at);
            var pulses = Vector512.Load((int*)line + 2 * Lanes);
            (Vector512.Load(_stamina + at) + Vector512.ShiftRightArithmetic(Vector512.ShiftLeft(pulses, 16), 16)).Store(_stamina + at);
            (Vector512.Load(_health + at) - Vector512.ShiftRightArithmetic(pulses, 16)).Store(_health + at);
        }
        Now++;
    }

    void Fill(int group)
    {
        _length[group] = (byte)(_length[group] == 0 ? 1 + group % _reach : _reach);
        _filled[group] = Now;
        var lines = stackalloc float[3 * 64 * Lanes + 16];
        lines = (float*)((nint)lines + 63 & ~63);
        for (var i = 0; i < Lanes; i++)
        {
            var at = lines + i * 3 * 64;
            if (group * Lanes + i < Entities) Evaluate(group * Lanes + i, _reach, at, at + 64, (int*)at + 128);
            else new Span<float>(at, 3 * 64).Clear();
        }
        var tile = (float*)(_tiles + (nint)group * (_reach * LineBytes));
        for (var lane = 0; lane < 3; lane++)
            for (var j = 0; j < _reach; j += 16)
                Transpose(lines + lane * 64 + j, 3 * 64, tile + (j * 3 + lane) * Lanes, 3 * Lanes);
    }

    struct Source
    {
        internal byte* Wide, Narrow;
        internal nint Step;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    void Evaluate(int entity, int reach, float* lift, float* speed, int* pulses)
    {
        var plays = PlaysOf(entity);
        int count = _counts[entity], uneven = 0;
        var rows = _tables.Rows;
        var dense = _tables.Dense;
        var sources = stackalloc Source[count];
        var source = sources;
        for (var i = 0; i < count; i++)
        {
            if (plays[i].Rate != 16)
            {
                uneven |= plays[i].Rate;
                continue;
            }
            var row = rows + plays[i].Row;
            var at = Tables.Wrap(row, (uint)plays[i].At(Now));
            var data = dense + row->Dense;
            source->Wide = data + at * 4;
            source->Narrow = data + (row->Span * 4 + (nint)at * 2);
            source++->Step = row->Span * 2;
        }
        var last = source;
        var low = Vector512.Create((ushort)0xFF);
        for (nint b = 0; b < reach; b += 32)
        {
            var lift0 = Vector512<float>.Zero;
            var lift1 = Vector512<float>.Zero;
            var keys = Vector512<ushort>.Zero;
            var stats = Vector512<short>.Zero;
            var damages = Vector512<short>.Zero;
            for (source = sources; source < last; source++)
            {
                lift0 += Vector512.Load((float*)source->Wide + b);
                lift1 += Vector512.Load((float*)source->Wide + b + 16);
                var narrow = source->Narrow + b * 2;
                var key = Vector512.Load((ushort*)narrow);
                keys = Vector512.ConditionalSelect(Vector512.GreaterThanOrEqual(key | low, keys), key, keys);
                stats += Vector512.Load((short*)(narrow + source->Step));
                damages += Vector512.Load((short*)(narrow + 2 * source->Step));
            }
            lift0.Store(lift + b);
            lift1.Store(lift + b + 16);
            Decode(keys.GetLower(), stats.GetLower(), damages.GetLower(), speed + b, pulses + b);
            Decode(keys.GetUpper(), stats.GetUpper(), damages.GetUpper(), speed + b + 16, pulses + b + 16);
        }
        if (uneven != 0) Uneven(plays, count, reach, lift, speed, pulses);
    }

    void Uneven(Play* plays, int count, int reach, float* lift, float* speed, int* pulses)
    {
        for (var j = 0; j < reach; j++)
        {
            speed[j] = (float)Formula.Travel(_tables, plays, count, Now + j, Now + j + 1);
            for (var i = 0; i < count; i++)
            {
                if (plays[i].Rate is 0 or 16) continue;
                var row = _tables.Rows + plays[i].Row;
                var data = _tables.Dense + row->Dense;
                for (var p = plays[i].At(Now + j); p < plays[i].At(Now + j + 1); p++)
                {
                    var at = Tables.Wrap(row, (uint)p);
                    lift[j] += ((float*)data)[at];
                    var narrow = (short*)(data + row->Span * 6) + at;
                    pulses[j] = (ushort)(pulses[j] + narrow[0]) | (pulses[j] >> 16) + narrow[row->Span] << 16;
                }
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    void Decode(Vector256<ushort> keys, Vector256<short> stats, Vector256<short> damages, float* speed, int* pulses)
    {
        var wide = Avx512F.ConvertToVector512Int32(keys);
        var packed = stackalloc int[16];
        (wide & Vector512.Create(0xFF)).Store(packed);
        for (var j = 0; j < 16; j++) speed[j] = _tables.Speeds[packed[j]];
        Vector512.ConditionalSelect(Vector512.Equals(wide, Vector512<int>.Zero).AsSingle(), Vector512<float>.Zero, Vector512.Load(speed)).Store(speed);
        (Avx512F.ConvertToVector512Int32(stats) & Vector512.Create(0xFFFF) | Vector512.ShiftLeft(Avx512F.ConvertToVector512Int32(damages), 16)).Store(pulses);
    }

    static void Transpose(float* from, nint stride, float* to, nint step)
    {
        var a = stackalloc Vector512<float>[16];
        var b = stackalloc Vector512<float>[16];
        for (var i = 0; i < 16; i += 2)
        {
            var even = Vector512.Load(from + i * stride);
            var odd = Vector512.Load(from + (i + 1) * stride);
            a[i] = Avx512F.UnpackLow(even, odd);
            a[i + 1] = Avx512F.UnpackHigh(even, odd);
        }
        for (var i = 0; i < 16; i += 4)
            for (var j = 0; j < 2; j++)
            {
                b[i + j * 2] = Avx512F.UnpackLow(a[i + j].AsDouble(), a[i + j + 2].AsDouble()).AsSingle();
                b[i + j * 2 + 1] = Avx512F.UnpackHigh(a[i + j].AsDouble(), a[i + j + 2].AsDouble()).AsSingle();
            }
        for (var i = 0; i < 16; i += 8)
            for (var j = 0; j < 4; j++)
            {
                a[i + j] = Avx512F.Shuffle4x128(b[i + j], b[i + j + 4], 0x88);
                a[i + j + 4] = Avx512F.Shuffle4x128(b[i + j], b[i + j + 4], 0xDD);
            }
        for (var j = 0; j < 8; j++)
        {
            Avx512F.Shuffle4x128(a[j], a[j + 8], 0x88).Store(to + j * step);
            Avx512F.Shuffle4x128(a[j], a[j + 8], 0xDD).Store(to + (j + 8) * step);
        }
    }

    public void Dispose()
    {
        NativeMemory.AlignedFree(_plays);
        NativeMemory.AlignedFree(_counts);
        NativeMemory.AlignedFree(_tiles);
        NativeMemory.AlignedFree(_filled);
        NativeMemory.AlignedFree(_length);
        NativeMemory.AlignedFree(_x);
        NativeMemory.AlignedFree(_y);
        NativeMemory.AlignedFree(_walk);
        NativeMemory.AlignedFree(_jump);
        NativeMemory.AlignedFree(_stamina);
        NativeMemory.AlignedFree(_health);
    }
}
