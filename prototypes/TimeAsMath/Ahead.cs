using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace TimeAsMath;

public enum Tiles { Outputs, Totals }

public sealed unsafe class Ahead : IDisposable
{
    const int Lanes = 8, Lift = 0, Pace = 1, Pulse = 2, TotalLanes = 3, X = 0, Y = 1, Stamina = 2, Health = 3, OutputLanes = 4, All = 0xFF;
    readonly Tables _tables;
    readonly Play* _plays;
    readonly ushort* _counts;
    readonly byte* _dirty;
    readonly int* _dirtyGroups;
    readonly byte* _phase;
    readonly float* _tiles, _state, _walk, _jump, _scratch;
    readonly int _capacity, _groups, _reach;
    readonly nint _tile;
    readonly bool _totals, _stream;
    int _dirtyCount;
    public readonly int Entities;
    public int Now { get; private set; }

    public Ahead(Tables tables, int entities, int capacity, int reach, Tiles tiles)
    {
        if (reach is not (16 or 32 or 64)) throw new ArgumentOutOfRangeException(nameof(reach));
        if (!Avx2.IsSupported) throw new PlatformNotSupportedException("The every-tick path of this prototype needs AVX2.");
        _tables = tables;
        _totals = tiles == Tiles.Totals;
        Entities = entities;
        _capacity = capacity;
        _reach = reach;
        _groups = (entities + Lanes - 1) / Lanes;
        _tile = Lanes * (_totals ? reach * TotalLanes : (reach + 1) * OutputLanes);
        _plays = Native.Zeroed<Play>((long)entities * capacity);
        _counts = Native.Zeroed<ushort>(_groups * Lanes);
        _dirty = Native.Zeroed<byte>(_groups);
        _dirtyGroups = Native.Zeroed<int>(_groups);
        _phase = Native.Zeroed<byte>(_groups);
        for (var phase = 0; phase < reach; phase++) new Span<byte>(_phase + First(phase), First(phase + 1) - First(phase)).Fill((byte)phase);
        _tiles = Native.Zeroed<float>(_groups * _tile);
        _state = _totals ? Native.Zeroed<float>((long)_groups * Lanes * OutputLanes) : null;
        _walk = Native.Zeroed<float>(_groups * Lanes);
        _jump = Native.Zeroed<float>(_groups * Lanes);
        _scratch = Native.Zeroed<float>(2 * TotalLanes * 64 * Lanes);
        _stream = TileBytes > 32 << 20;
        new Span<float>(_walk, _groups * Lanes).Fill(1f);
        new Span<float>(_jump, _groups * Lanes).Fill(1f);
    }

    public long StateBytes => (long)Entities * (_capacity * sizeof(Play) + 2 + 8 + (_totals ? 16 : 0)) + _groups * 6L;
    public long TileBytes => _groups * _tile * sizeof(float);

    int First(int phase) => (int)((long)_groups * phase / _reach);

    int Offset(int group) => (Now - 1 - _phase[group] & _reach - 1) + 1;

    float* StateOf(int group) => _totals ? _state + (nint)group * Lanes * OutputLanes : _tiles + group * _tile + Offset(group) * Lanes * OutputLanes;

    Play* PlaysOf(int entity) => _plays + (nint)entity * _capacity;

    public Outputs Read(int entity)
    {
        var at = StateOf(entity / Lanes) + entity % Lanes;
        return new Outputs(at[X * Lanes], at[Y * Lanes], ((int*)at)[Stamina * Lanes], ((int*)at)[Health * Lanes]);
    }

    Play* Open(int entity)
    {
        var group = entity / Lanes;
        if (_dirty[group] == 0) _dirtyGroups[_dirtyCount++] = group;
        _dirty[group] |= (byte)(1 << entity % Lanes);
        return PlaysOf(entity);
    }

    public bool Start(int entity, ushort timeline, int at)
    {
        var plays = Open(entity);
        var slot = Slots.Open(_tables, plays, _counts + entity, _capacity, Now);
        if (slot < 0) return false;
        plays[slot] = Slots.Begin(_tables, timeline, ref at, Now);
        var entering = _tables.Locate(_tables.Rows + timeline, (uint)at);
        Add(entity, Stamina, entering->LateStat);
        Add(entity, Health, -entering->LateDamage);
        return true;
    }

    void Add(int entity, int lane, int amount) => ((int*)StateOf(entity / Lanes))[lane * Lanes + entity % Lanes] += amount;

    public void Heal(int entity, int amount)
    {
        Open(entity);
        Add(entity, Health, amount);
    }

    public void SetWalk(int entity, float value)
    {
        if (!_totals) Open(entity);
        _walk[entity] = value;
    }

    public void SetJump(int entity, float value)
    {
        if (!_totals) Open(entity);
        _jump[entity] = value;
    }

    public void Stop(int entity, ushort timeline)
    {
        var plays = Open(entity);
        for (var i = 0; i < _counts[entity]; i++)
            if (Slots.Is(_tables, in plays[i], timeline, Now)) plays[i] = Slots.Ended(Now);
    }

    public void SetSpeed(int entity, ushort timeline, int sixteenths)
    {
        var plays = Open(entity);
        for (var i = 0; i < _counts[entity]; i++)
            if (Slots.Is(_tables, in plays[i], timeline, Now)) plays[i] = Slots.AtSpeed(in plays[i], sixteenths, Now);
    }

    public void Pause(int entity, ushort timeline, bool pause)
    {
        var plays = Open(entity);
        for (var i = 0; i < _counts[entity]; i++)
            if (Slots.Is(_tables, in plays[i], timeline, Now)) plays[i] = Slots.Paused(in plays[i], pause, Now);
    }

    public void Reverse(int entity, ushort timeline, bool on)
    {
        var plays = Open(entity);
        for (var i = 0; i < _counts[entity]; i++)
            if (Slots.Is(_tables, in plays[i], timeline, Now) && on == (plays[i].Row == timeline)) plays[i] = Slots.Mirrored(_tables, in plays[i], Now);
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public void Tick()
    {
        for (var i = 0; i < _dirtyCount; i++)
        {
            var group = _dirtyGroups[i];
            var offset = Offset(group);
            if (offset != _reach) Fill(group, offset, _dirty[group]);
            _dirty[group] = 0;
        }
        _dirtyCount = 0;
        var due = Now & _reach - 1;
        for (var group = First(due); group < First(due + 1); group++) Fill(group, 0, All);
        if (_totals) Apply();
        Now++;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    void Apply()
    {
        for (var g = 0; g < _groups; g++)
        {
            var line = _tiles + g * _tile + (Now - _phase[g] & _reach - 1) * TotalLanes * Lanes;
            var state = _state + (nint)g * Lanes * OutputLanes;
            Step(state, state, line, Vector256.Load(_walk + g * Lanes), Vector256.Load(_jump + g * Lanes));
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static void Step(float* from, float* to, float* line, Vector256<float> walk, Vector256<float> jump)
    {
        var pulses = Vector256.Load((int*)line + Pulse * Lanes);
        (Vector256.Load(from + X * Lanes) + Vector256.Load(line + Pace * Lanes) * walk).Store(to + X * Lanes);
        (Vector256.Load(from + Y * Lanes) + Vector256.Load(line + Lift * Lanes) * jump).Store(to + Y * Lanes);
        (Vector256.Load((int*)from + Stamina * Lanes) + Vector256.ShiftRightArithmetic(Vector256.ShiftLeft(pulses, 16), 16)).Store((int*)to + Stamina * Lanes);
        (Vector256.Load((int*)from + Health * Lanes) - Vector256.ShiftRightArithmetic(pulses, 16)).Store((int*)to + Health * Lanes);
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    void Fill(int group, int offset, int mask)
    {
        var left = _reach - offset;
        var tile = _tiles + group * _tile;
        for (var m = mask; m != 0; m &= m - 1)
        {
            var lane = BitOperations.TrailingZeroCount(m);
            var at = _scratch + lane * TotalLanes * 64;
            if (group * Lanes + lane < Entities) Evaluate(group * Lanes + lane, left, at, at + 64, (int*)at + 128);
            if (mask != All) Patch(group, lane, tile, at, offset, left);
        }
        if (mask != All) return;
        var totals = _totals ? tile + offset * TotalLanes * Lanes : _scratch + TotalLanes * 64 * Lanes;
        for (var lane = 0; lane < TotalLanes; lane++)
            for (var j = 0; j < left; j += Lanes)
                Transpose(_scratch + lane * 64 + j, TotalLanes * 64, totals + (j * TotalLanes + lane) * Lanes, TotalLanes * Lanes, Math.Min(Lanes, left - j));
        if (!_totals) Integrate(group, tile, totals, offset, left);
    }

    void Patch(int group, int lane, float* tile, float* lines, int offset, int left)
    {
        if (_totals)
        {
            var line = tile + offset * TotalLanes * Lanes + lane;
            for (var j = 0; j < left; j++)
                for (var k = 0; k < TotalLanes; k++, line += Lanes) *line = lines[k * 64 + j];
            return;
        }
        var from = tile + offset * OutputLanes * Lanes + lane;
        float x = from[X * Lanes], y = from[Y * Lanes], walk = _walk[group * Lanes + lane], jump = _jump[group * Lanes + lane];
        int stamina = ((int*)from)[Stamina * Lanes], health = ((int*)from)[Health * Lanes];
        for (var j = 0; j < left; j++)
        {
            from += OutputLanes * Lanes;
            var pulses = ((int*)lines)[Pulse * 64 + j];
            from[X * Lanes] = x += lines[Pace * 64 + j] * walk;
            from[Y * Lanes] = y += lines[Lift * 64 + j] * jump;
            ((int*)from)[Stamina * Lanes] = stamina += (short)pulses;
            ((int*)from)[Health * Lanes] = health -= pulses >> 16;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    void Integrate(int group, float* tile, float* totals, int offset, int left)
    {
        var from = tile + (offset == 0 ? _reach : offset) * Lanes * OutputLanes;
        var x = Vector256.Load(from + X * Lanes);
        var y = Vector256.Load(from + Y * Lanes);
        var stamina = Vector256.Load((int*)from + Stamina * Lanes);
        var health = Vector256.Load((int*)from + Health * Lanes);
        var walk = Vector256.Load(_walk + group * Lanes);
        var jump = Vector256.Load(_jump + group * Lanes);
        var to = tile + (offset + 1) * Lanes * OutputLanes;
        for (var line = totals; line < totals + left * TotalLanes * Lanes; line += TotalLanes * Lanes, to += OutputLanes * Lanes)
        {
            var pulses = Vector256.Load((int*)line + Pulse * Lanes);
            x += Vector256.Load(line + Pace * Lanes) * walk;
            y += Vector256.Load(line + Lift * Lanes) * jump;
            stamina += Vector256.ShiftRightArithmetic(Vector256.ShiftLeft(pulses, 16), 16);
            health -= Vector256.ShiftRightArithmetic(pulses, 16);
            if (_stream)
            {
                x.StoreAlignedNonTemporal(to + X * Lanes);
                y.StoreAlignedNonTemporal(to + Y * Lanes);
                stamina.AsSingle().StoreAlignedNonTemporal(to + Stamina * Lanes);
                health.AsSingle().StoreAlignedNonTemporal(to + Health * Lanes);
            }
            else
            {
                x.Store(to + X * Lanes);
                y.Store(to + Y * Lanes);
                stamina.AsSingle().Store(to + Stamina * Lanes);
                health.AsSingle().Store(to + Health * Lanes);
            }
        }
    }

    struct Source
    {
        internal byte* Wide, Narrow;
        internal nint Step;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    void Evaluate(int entity, int reach, float* lift, float* pace, int* pulses)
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
        for (nint b = 0; b < reach; b += 32) Sweep(sources, source, b, lift + b, pace + b, pulses + b);
        if (uneven != 0) Uneven(plays, count, reach, lift, pace, pulses);
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    void Sweep(Source* source, Source* last, nint b, float* lift, float* pace, int* pulses)
    {
        var low = Vector256.Create((ushort)0xFF);
        Vector256<float> lift0 = default, lift1 = default, lift2 = default, lift3 = default;
        Vector256<ushort> key0 = default, key1 = default;
        Vector256<short> stat0 = default, stat1 = default, damage0 = default, damage1 = default;
        for (; source < last; source++)
        {
            var wide = (float*)source->Wide + b;
            lift0 += Vector256.Load(wide);
            lift1 += Vector256.Load(wide + 8);
            lift2 += Vector256.Load(wide + 16);
            lift3 += Vector256.Load(wide + 24);
            var narrow = source->Narrow + b * 2;
            var step = source->Step;
            key0 = Pick(key0, Vector256.Load((ushort*)narrow), low);
            key1 = Pick(key1, Vector256.Load((ushort*)narrow + 16), low);
            stat0 += Vector256.Load((short*)(narrow + step));
            stat1 += Vector256.Load((short*)(narrow + step) + 16);
            damage0 += Vector256.Load((short*)(narrow + 2 * step));
            damage1 += Vector256.Load((short*)(narrow + 2 * step) + 16);
        }
        lift0.Store(lift);
        lift1.Store(lift + 8);
        lift2.Store(lift + 16);
        lift3.Store(lift + 24);
        Decode(key0, stat0, damage0, pace, pulses);
        Decode(key1, stat1, damage1, pace + 16, pulses + 16);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static Vector256<ushort> Pick(Vector256<ushort> best, Vector256<ushort> next, Vector256<ushort> low)
        => Vector256.ConditionalSelect(Vector256.Equals(Vector256.Max(next | low, best), next | low), next, best);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    void Decode(Vector256<ushort> keys, Vector256<short> stats, Vector256<short> damages, float* pace, int* pulses)
    {
        var at = keys & Vector256.Create((ushort)0xFF);
        Avx2.GatherVector256(_tables.Speeds, Avx2.ConvertToVector256Int32(at.GetLower()), 4).Store(pace);
        Avx2.GatherVector256(_tables.Speeds, Avx2.ConvertToVector256Int32(at.GetUpper()), 4).Store(pace + 8);
        var low = Avx2.UnpackLow(stats, damages).AsInt32();
        var high = Avx2.UnpackHigh(stats, damages).AsInt32();
        Avx2.Permute2x128(low, high, 0x20).Store(pulses);
        Avx2.Permute2x128(low, high, 0x31).Store(pulses + 8);
    }

    void Uneven(Play* plays, int count, int reach, float* lift, float* pace, int* pulses)
    {
        for (var j = 0; j < reach; j++)
        {
            pace[j] = (float)Formula.Travel(_tables, plays, count, Now + j, Now + j + 1);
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

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    static void Transpose(float* from, nint stride, float* to, nint step, int lines)
    {
        var a = stackalloc Vector256<float>[Lanes];
        var b = stackalloc Vector256<float>[Lanes];
        for (var i = 0; i < Lanes; i += 2)
        {
            var even = Vector256.Load(from + i * stride);
            var odd = Vector256.Load(from + (i + 1) * stride);
            a[i] = Avx.UnpackLow(even, odd);
            a[i + 1] = Avx.UnpackHigh(even, odd);
        }
        for (var i = 0; i < Lanes; i += 4)
            for (var j = 0; j < 2; j++)
            {
                b[i + j * 2] = Avx.UnpackLow(a[i + j].AsDouble(), a[i + j + 2].AsDouble()).AsSingle();
                b[i + j * 2 + 1] = Avx.UnpackHigh(a[i + j].AsDouble(), a[i + j + 2].AsDouble()).AsSingle();
            }
        for (var j = 0; j < lines; j++)
            (j < 4 ? Avx.Permute2x128(b[j], b[j + 4], 0x20) : Avx.Permute2x128(b[j - 4], b[j], 0x31)).Store(to + j * step);
    }

    public void Dispose()
    {
        NativeMemory.AlignedFree(_plays);
        NativeMemory.AlignedFree(_counts);
        NativeMemory.AlignedFree(_dirty);
        NativeMemory.AlignedFree(_dirtyGroups);
        NativeMemory.AlignedFree(_phase);
        NativeMemory.AlignedFree(_tiles);
        NativeMemory.AlignedFree(_state);
        NativeMemory.AlignedFree(_walk);
        NativeMemory.AlignedFree(_jump);
        NativeMemory.AlignedFree(_scratch);
    }
}
