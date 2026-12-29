namespace Tl;

public sealed unsafe partial class KindStore
{
    internal bool IsStale => _generation != _world.PlaybackEpoch;

    internal ulong CalmRows(int word) => _b.Packed == null ? 0 : _b.Packed[word] & ~_b.Sides[word].Fixed;

    internal void Yield(int entity)
    {
        if (_b.Packed == null) return;
        if (_players.IsDense(entity)) _b.Leave(Here, entity);
        _b.Tries[entity >> 6] |= 1ul << entity;
    }

    internal void Turn(int by)
    {
        if (_b.Pack == null) return;
        _b.Pack->Return(_b.Pack->Clock + by, _b.Pack->Backward);
        _b.Turned = _b.Step + 1;
        _packLive = _packLists = _packOwed = 0;
        for (var w = 0; w < _players.PlayingWords; w++)
            for (var rows = _b.Packed[w] & _b.Sides[w].Fixed; rows != 0; rows &= rows - 1) Yield((w << 6) + Tz(rows));
    }

    internal void Rest(PlaybackImage m)
    {
        Pay();
        var install = Unload(m);
        m.Io(ref _slowPulseMask);
        var dropped = m.Of(DroppedPulses);
        if (install) DroppedPulses = dropped;
        if (install && _hasClosed) Flood(_closedEntity, default, _players.PlayingWords);
        var closed = m.Of(_hasClosed);
        if (install) _hasClosed = closed;
        if (closed) m.Io(_closedEntity, _players.PlayingWords * 8L);
        for (var k = 0; k < _kindCount; k++)
        {
            if (_tables[k] != null && _owner[k] == k) _tables[k]->Rest(m);
            ImageQueue(m, _queues + k);
        }
        ImagePending(m);
    }

    bool Unload(PlaybackImage m)
    {
        if (!m.Installing) return false;
        ClearSamples();
        for (var k = 0; k < _kindCount; k++) _pulseHits[k].Count = 0;
        _capturedPulseMask = 0;
        return true;
    }

    static void ImageQueue(PlaybackImage m, PulseQueue* q)
    {
        var n = m.Of(q->Count);
        Reserve(ref q->Items, ref q->Capacity, n, 0, 16, m, q->Stride);
        m.Io(q->Items, (long)n * q->Stride);
        if (m.Installing) q->Count = n;
    }

    void ImagePending(PlaybackImage m)
    {
        ImagePendingPulses(m, m.Saving ? PendingPulseMask() : 0);
        if (m.Installing) _t.FastPulseMask = _tickTablePulses = _tablePulses;
    }
}
