namespace Tl;

public sealed unsafe partial class KindStore
{
    internal bool IsStale => _generation != _world.PlaybackEpoch;

    internal ulong CalmRows(int word) => _packed == null ? 0 : _packed[word] & ~_sides[word].Fixed;

    internal void Yield(int entity)
    {
        if (_packed == null) return;
        if (_players.IsDense(entity)) Leave(entity);
        _tries[entity >> 6] |= 1ul << entity;
    }

    internal void Turn(int by)
    {
        if (_pack == null) return;
        _pack->Return(_pack->Clock + by, _pack->Backward);
        _packTurned = _packStep + 1;
        _packLive = _packLists = _packOwed = 0;
        for (var w = 0; w < _players.PlayingWords; w++)
        {
            _chunks[w].Live = false;
            for (var rows = _packed[w] & _sides[w].Fixed; rows != 0; rows &= rows - 1) Yield((w << 6) + Tz(rows));
        }
    }

    internal void Rest(PlaybackImage m)
    {
        Pay();
        var install = m.Installing;
        if (install)
        {
            ClearSamples();
            for (var k = 0; k < _kindCount; k++) _pulseHits[k].Count = 0;
            _capturedPulseMask = 0;
        }
        m.Io(ref _slowPulseMask);
        var dropped = m.Of(DroppedPulses);
        if (install) DroppedPulses = dropped;
        if (install && _hasClosed) new Span<ulong>(_closedEntity, _players.PlayingWords).Clear();
        var closed = m.Of(_hasClosed);
        if (install) _hasClosed = closed;
        if (closed) m.Io(_closedEntity, _players.PlayingWords * 8L);
        for (var k = 0; k < _kindCount; k++)
        {
            if (_tables[k] != null && _owner[k] == k) _tables[k]->Rest(m);
            var q = _queues + k;
            var n = m.Of(q->Count);
            Reserve(ref q->Items, ref q->Capacity, n, 0, 16, m, q->Stride);
            m.Io(q->Items, (long)n * q->Stride);
            if (install) q->Count = n;
        }
        ImagePendingPulses(m, m.Saving ? PendingPulseMask() : 0);
        if (install) _t.FastPulseMask = _tickTablePulses = _tablePulses;
    }
}
