using System.ComponentModel;
using static Tl.KindStore;

namespace Tl;

public sealed unsafe partial class KindStore
{
    internal const int Ears = 16, EarKeys = 32;
    const int EarSize = 2 * EarKeys + 1;
    ulong* _ears;
    int _earCount;

    [EditorBrowsable(EditorBrowsableState.Never)]
    public int EarRoom => _pack == null ? 64 : 2 * _pack->Record + 64;

    [EditorBrowsable(EditorBrowsableState.Never)]
    public int Listen(ulong* keys, int count, bool forward)
    {
        if (count > EarKeys || !DenseEnabled) return -1;
        var ear = Find(keys, count, Volatile.Read(ref _earCount));
        if (ear < 0)
            lock (_joinGate)
            {
                if (_earCount == Ears || Find(keys, count, _earCount) >= 0) return -1;
                if (_ears == null) _ears = Zeroed<ulong>(Ears * EarSize);
                var to = _ears + _earCount * EarSize;
                to[0] = (ulong)count;
                for (var i = 0; i < 2 * count; i++) to[i + 1] = keys[i];
                Volatile.Write(ref _earCount, _earCount + 1);
                _valuesEpoch++;
                return -1;
            }
        return _pack == null || _packed == null || _pack->Backward == forward || ear >= _pack->Hears || _pack->Ear[ear] == 0 ? -1 : ear;
    }

    int Find(ulong* keys, int count, int known)
    {
        for (var e = 0; e < known; e++)
        {
            var at = _ears + e * EarSize;
            var same = at[0] == (ulong)count;
            for (var i = 0; same && i < 2 * count; i++) same = at[i + 1] == keys[i];
            if (same) return e;
        }
        return -1;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public ulong Heard(int ear, int word, ulong playing, byte* scratch, out ulong own)
    {
        var packed = _packed[word];
        own = 0;
        if (packed == 0) return playing;
        var c = _chunks + word;
        var at = _pack->Ear[ear] - 1;
        own = packed & ~c->Fixed;
        var totals = PackTotals(word, Share(1ul << at / 64), scratch);
        return playing & (~own | PackKernels.Marks((ushort*)totals + at));
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool Hears(int ear, int entity, int slot)
    {
        var at = _pack->Ear[ear] - 1;
        return (_pack->Spans[(nint)(at >> 8) * _pack->SpanCells + _pack->Where[CellOf(entity, slot)]] & _pack->EarBit[ear]) != 0;
    }

    ulong Share(ulong lanes)
    {
        lock (_joinGate)
        {
            if (_packFirst == 0) _packFirst = lanes;
            else if (_packFirst != lanes) _packLater |= lanes;
        }
        return lanes;
    }
}

internal sealed unsafe partial class KindPackBuild
{
    internal ulong* Ears;
    internal int EarCount;

    void Ear(int ear)
    {
        var keys = Ears + ear * (2 * EarKeys + 1);
        var mark = new int[2 * _half];
        for (var t = 0; t < tables.TimelineCount; t++)
        {
            if (!_fits[t]) continue;
            var tl = tables.Timelines + t;
            var duration = (int)tl->Duration;
            for (var tick = 0; tick < duration; tick++)
            {
                var stage = LibraryViewReader.StageAt(tl, (ushort)tick);
                var heard = false;
                for (var i = 0; stage != null && !heard && i < stage->StepCount; i++)
                {
                    var step = stage->Steps + i;
                    if (tick < step->WindowStart || tick >= step->WindowEnd) continue;
                    var when = 4 | (tick == step->WindowStart ? 1 : 0) | (tick == step->WindowEnd - 1 ? 2 : 0);
                    for (var k = 0; !heard && k < (int)keys[0]; k++) heard = step->PairKey == keys[2 * k + 1] && ((int)keys[2 * k + 2] & when) != 0;
                }
                if (heard) for (var d = 0; d < 2; d++) mark[Row(_half, _at[t], duration, tick, d)] = 1;
            }
        }
        _plans.Add(new Plan(-1, mark, 1, null, 0) { Side = ear });
    }

    void BindEars(KindPack* p)
    {
        p->Ear = Zeroed<ushort>(Ears == null ? 1 : KindStore.Ears);
        p->EarBit = Zeroed<ushort>(Ears == null ? 1 : KindStore.Ears);
        p->Hears = EarCount;
        foreach (var plan in _plans)
            if (plan.Kind < 0) (p->Ear[plan.Side], p->EarBit[plan.Side]) = ((ushort)(plan.Ref + 1), (ushort)(1 << plan.At));
    }
}
