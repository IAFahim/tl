using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using static System.Runtime.CompilerServices.MethodImplOptions;
using static Tl.PlaybackFlags;

namespace Tl;

internal struct RewindClock
{
    internal int Time, Steps;
}

[StructLayout(LayoutKind.Sequential, Size = 12)]
internal struct RewindBase
{
    internal RewindClock At;
    internal ushort Count;
    internal byte Playing, Sides;
}

[StructLayout(LayoutKind.Sequential, Size = 80)]
internal struct RewindSide
{
    internal MotionHistory History;
    internal uint Key;
}

internal sealed unsafe class RewindSlots : IDisposable
{
    const int Head = 4 + 12, KeyAfter = 4;

    readonly PlaybackTable _players;
    readonly int _ring, _stride, _entities, _words;
    readonly ulong* _marks;
    readonly RewindBase* _bases;
    readonly Playback* _slots;
    readonly ulong* _away;
    readonly ulong* _done;
    readonly ulong* _back;
    readonly ulong* _played;
    readonly ulong* _lit;
    readonly ulong* _rated;
    readonly ulong* _sided;
    SparseRows<RewindSide> _sides;
    RewindLog _log;
    LibraryTimeline* _timelines;
    int _count;
    long _since, _spilled;

    internal RewindSlots(PlaybackTable players, int ring, long limit)
    {
        if (limit != 0) _log.Within(limit);
        _players = players;
        _ring = ring;
        _stride = players.SlotsPerEntity;
        _entities = players.EntityCapacity;
        _words = players.PlayingWords;
        _marks = (ulong*)NativeMemory.AllocZeroed((nuint)ring, 8);
        _bases = KindStore.Zeroed<RewindBase>(_entities);
        _slots = (Playback*)KindStore.Zeroed((nuint)_entities * (nuint)_stride * Playback.Bytes);
        _away = KindStore.Zeroed<ulong>(_words);
        _done = KindStore.Zeroed<ulong>(_words);
        _back = KindStore.Zeroed<ulong>(_words);
        _played = KindStore.Zeroed<ulong>(_words);
        _lit = KindStore.Zeroed<ulong>(_words);
        _rated = KindStore.Zeroed<ulong>(_words);
        _sided = KindStore.Zeroed<ulong>(_words);
    }

    internal long LogBytes => _log.Bytes;

    internal long Bytes => _log.Bytes + _ring * 8L + (long)_entities * (sizeof(RewindBase) + _stride * Playback.Bytes) + _words * 56L + _spilled + (long)_sides.Capacity * sizeof(SparseRows<RewindSide>.Record);

    Playback* Run(int entity)
    {
        var inline = _slots + (nuint)entity * (nuint)_stride;
        return _bases[entity].Count > _stride ? *(Playback**)inline : inline;
    }

    Playback* Resize(int entity, int count)
    {
        var inline = _slots + (nuint)entity * (nuint)_stride;
        ref var at = ref _bases[entity];
        if (at.Count > _stride && at.Count != count)
        {
            _spilled -= at.Count * (long)Playback.Bytes;
            NativeMemory.Free(*(void**)inline);
        }
        if (count > _stride && at.Count != count)
        {
            *(Playback**)inline = (Playback*)NativeMemory.Alloc((nuint)count, Playback.Bytes);
            _spilled += count * (long)Playback.Bytes;
        }
        at.Count = (ushort)count;
        return Run(entity);
    }

    [MethodImpl(AggressiveInlining)]
    ulong Expect(Playback s, RewindClock passed, out long laps)
    {
        laps = 0;
        var flags = s.Flags;
        if (passed.Steps == 0 || (uint)(s.Timeline - 1) >= (uint)_count || (flags & (Stopping | Paused | Ended | StartPending | ReenterPending | Began)) != 0 || (s.Phase & PlaybackRules.Owes) != 0)
            return Word(s);
        var moved = (flags & Reverse) != 0 ? -passed.Time : passed.Time;
        if (s.Rate != 0)
        {
            if (Math.Abs(passed.Time) != Math.Abs(passed.Steps)) return ~Word(s);
            var sum = s.Phase + (long)s.Rate * passed.Steps;
            s.Phase = (byte)(sum & 15);
            moved = (int)Math.Clamp(sum >> 4, -int.MaxValue, int.MaxValue) * (moved < 0 == passed.Steps < 0 ? 1 : -1);
        }
        var timeline = _timelines + (s.Timeline - 1);
        var duration = (int)timeline->Duration;
        if (duration == 0) return ~Word(s);
        var tick = (long)s.Tick + moved;
        if ((ulong)tick >= (ulong)duration)
        {
            if (timeline->Loop == 0) return ~Word(s);
            laps = (tick < 0 ? tick - duration + 1 : tick) / duration;
            tick -= laps * duration;
            if (timeline->Loop > 1) s.Flags |= HasSideState;
        }
        s.Tick = (ushort)tick;
        return Word(s);
    }

    static RewindClock Since(RewindClock at, RewindClock of) => new() { Time = at.Time - of.Time, Steps = at.Steps - of.Steps };

    static bool StandsWhereThePackMoves(Playback s)
        => s.Timeline != 0 && (s.Flags & (Paused | Began)) == Began && KindScore.Listed(s.Flags);

    static ulong Word(Playback s) => *(ulong*)&s;

    internal void Mark(long frame) => _marks[frame % _ring] = _log.End;

    void Learn()
    {
        NativeMemory.Free(_timelines);
        _timelines = null;
        _count = 0;
        if (_players.Library is not { } library || library._view.TimelineCount == 0) return;
        _count = library._view.TimelineCount;
        _timelines = (LibraryTimeline*)NativeMemory.Alloc((nuint)_count, (nuint)sizeof(LibraryTimeline));
        KindStore.Copy(library._view.Timelines, _timelines, _count);
    }

    ulong Calm(int word) => _players.Kinds is { } kinds ? kinds.CalmRows(word) & ~_rated[word] : 0;

    internal void Rebase(RewindClock now)
    {
        _log.Clear();
        _since = 0;
        Learn();
        for (var w = 0; w < _words; w++) _players.Stirred[w] = _away[w] = 0;
        for (var entity = 0; entity < _entities; entity++)
        {
            _players.Settle(entity);
            Take(entity, now);
        }
    }

    [MethodImpl(AggressiveOptimization)]
    internal void Record(RewindClock now, bool keep, bool keys)
    {
        if (_players.Viewed && _players.Settled) _players.Kinds?.Compare();
        var whole = keep && keys && _since > KeyAfter * (long)_entities * (Head + _stride * Playback.Bytes);
        if (whole)
        {
            for (var entity = 0; entity < _entities; entity++)
                if (_bases[entity].Count != 0 || _bases[entity].Playing != 0) Write(entity);
            *(int*)_log.Room(Head) = -1;
            _log.Take(Head);
            _since = 0;
        }
        var playing = _players.PlayingBits;
        for (var w = 0; w < _words; w++)
        {
            var rows = _players.Viewed ? ~0ul : _players.Stirred[w] | playing[w] ^ _played[w] | (playing[w] | _played[w]) & ~Calm(w);
            _players.Stirred[w] = 0;
            for (; rows != 0; rows &= rows - 1)
            {
                var entity = (w << 6) + KindStore.Tz(rows);
                if (entity >= _entities) break;
                _players.Settle(entity);
                if (Matches(entity, now)) continue;
                if (keep && !whole) Write(entity);
                Take(entity, now);
            }
        }
    }

    RewindSide SideOf(int entity, int slot) => new() { History = _players.HistoryOf(entity, slot), Key = _players.InstanceKeyOf(entity, slot) };

    RewindSide After(int entity, int slot, long laps)
    {
        var side = _sides.Get(SparseRows.Key(entity, slot));
        side.History.Wrap(laps);
        return side;
    }

    static bool Same(in RewindSide a, in RewindSide b) => MemoryMarshal.AsBytes(new ReadOnlySpan<RewindSide>(in a)).SequenceEqual(MemoryMarshal.AsBytes(new ReadOnlySpan<RewindSide>(in b)));

    [MethodImpl(AggressiveOptimization)]
    bool Matches(int entity, RewindClock now)
    {
        ref var held = ref _bases[entity];
        var n = _players.SlotCountOf(entity);
        if (n != held.Count || (_players.PlayingBits[entity >> 6] >> entity & 1) != held.Playing) return false;
        var live = _players.SlotsOf(entity);
        var old = Run(entity);
        var passed = Since(now, held.At);
        var calm = passed.Time != 0 && (Calm(entity >> 6) >> entity & 1) != 0;
        for (var i = 0; i < n; i++)
            if (Word(live[i]) != Expect(old[i], passed, out var laps) || calm && StandsWhereThePackMoves(old[i])
                || (live[i].Flags & HasSideState) != 0 && !Same(SideOf(entity, i), After(entity, i, laps))) return false;
        return true;
    }

    [MethodImpl(AggressiveOptimization)]
    void Take(int entity, RewindClock now)
    {
        var n = _players.SlotCountOf(entity);
        var live = _players.SlotsOf(entity);
        if (_bases[entity].Sides != 0)
        {
            var old = Run(entity);
            for (var i = 0; i < _bases[entity].Count; i++)
                if ((old[i].Flags & HasSideState) != 0) _sides.Remove(SparseRows.Key(entity, i));
        }
        var into = Resize(entity, n);
        KindStore.Copy(live, into, n);
        ref var held = ref _bases[entity];
        held.At = now;
        held.Sides = 0;
        for (var i = 0; i < n; i++)
        {
            if ((live[i].Flags & HasSideState) == 0) continue;
            held.Sides = 1;
            _sides.Set(SparseRows.Key(entity, i), SideOf(entity, i));
        }
        Play(entity, _players.PlayingBits[entity >> 6] >> entity & 1);
    }

    void Play(int entity, ulong playing)
    {
        _bases[entity].Playing = (byte)playing;
        KindStore.SetBit(_played, entity, playing != 0);
        var slots = Run(entity);
        bool rated = false, sided = false;
        for (var i = 0; i < _bases[entity].Count; i++)
        {
            rated |= slots[i].Rate != 0;
            sided |= (slots[i].Flags & HasSideState) != 0 || (uint)(slots[i].Timeline - 1) < (uint)_count && _timelines[slots[i].Timeline - 1].Loop > 1;
        }
        KindStore.SetBit(_rated, entity, rated);
        KindStore.SetBit(_sided, entity, sided);
    }

    [MethodImpl(AggressiveOptimization)]
    void Write(int entity)
    {
        ref var held = ref _bases[entity];
        var old = Run(entity);
        var bytes = SizeOf(held, old);
        var at = _log.Room(bytes);
        *(int*)at = entity;
        *(RewindBase*)(at + 4) = held;
        KindStore.Copy(old, (Playback*)(at + Head), held.Count);
        var side = (RewindSide*)(at + Head + held.Count * Playback.Bytes);
        for (var i = 0; held.Sides != 0 && i < held.Count; i++)
            if ((old[i].Flags & HasSideState) != 0) *side++ = _sides.Get(SparseRows.Key(entity, i));
        _log.Take(bytes);
        _since += bytes;
    }

    static int SizeOf(RewindBase held, Playback* slots)
    {
        var bytes = Head + held.Count * Playback.Bytes;
        for (var i = 0; held.Sides != 0 && i < held.Count; i++) if ((slots[i].Flags & HasSideState) != 0) bytes += sizeof(RewindSide);
        return bytes;
    }

    [MethodImpl(AggressiveOptimization)]
    bool IsPresent(int entity, byte* record)
    {
        ref var held = ref _bases[entity];
        var old = *(RewindBase*)(record + 4);
        if (old.At.Time != held.At.Time || old.At.Steps != held.At.Steps || old.Count != held.Count || old.Playing != held.Playing || old.Sides != held.Sides) return false;
        if (!new ReadOnlySpan<byte>(record + Head, held.Count * Playback.Bytes).SequenceEqual(new ReadOnlySpan<byte>(Run(entity), held.Count * Playback.Bytes))) return false;
        var slots = (Playback*)(record + Head);
        var side = (RewindSide*)(slots + held.Count);
        for (var i = 0; held.Sides != 0 && i < held.Count; i++)
            if ((slots[i].Flags & HasSideState) != 0 && !Same(*side++, _sides.Get(SparseRows.Key(entity, i)))) return false;
        return true;
    }

    [MethodImpl(AggressiveOptimization)]
    internal bool Stray(RewindClock now, RewindClock shown)
    {
        if (_players.Viewed && _players.Settled) _players.Kinds?.Compare();
        var all = _players.Viewed || now.Time != shown.Time || now.Steps != shown.Steps;
        var any = all;
        for (var w = 0; w < _words; w++)
        {
            any |= _players.Stirred[w] != 0 || _players.PlayingBits[w] != _lit[w];
            for (var rows = (all ? ~0ul : _players.Stirred[w] | _players.PlayingBits[w] ^ _played[w]) & ~_away[w]; rows != 0; rows &= rows - 1)
            {
                var entity = (w << 6) + KindStore.Tz(rows);
                if (entity >= _entities) break;
                _players.Settle(entity);
                if (!Matches(entity, now)) _away[w] |= rows & 0ul - rows;
                any |= (_away[w] & rows & 0ul - rows) != 0;
            }
        }
        return any;
    }

    [MethodImpl(AggressiveOptimization)]
    internal void Land(RewindClock at, RewindClock shown, long frame, long from, long latest)
    {
        var none = stackalloc byte[Head];
        new Span<byte>(none, Head).Clear();
        var step = frame < from && from < latest;
        var back = Since(at, shown);
        var now = _back;
        for (var w = 0; w < _words; w++) (_done[w], now[w]) = (0, step ? _away[w] : 0);
        if (frame < latest)
        {
            var end = step ? _marks[(from + 1) % _ring] : _log.End;
            for (var cursor = _marks[(frame + 1) % _ring]; _log.Next(ref cursor, end, out var record);)
            {
                var entity = *(int*)record;
                if (entity < 0)
                {
                    for (entity = 0; entity < _entities; entity++)
                        if ((_done[entity >> 6] >> entity & 1) == 0) Put(entity, none);
                    break;
                }
                cursor += (uint)SizeOf(*(RewindBase*)(record + 4), (Playback*)(record + Head));
                if ((_done[entity >> 6] >> entity & 1) != 0) continue;
                Put(entity, record);
            }
        }
        if (step) Step(back);
        for (var w = 0; w < _words; w++)
        {
            for (var rows = _away[w] & ~now[w]; rows != 0; rows &= rows - 1)
            {
                var entity = (w << 6) + KindStore.Tz(rows);
                Show(entity, _bases[entity], Run(entity), null, at);
            }
            for (var rows = _played[w] & ~_away[w] & ~now[w] & ~(Calm(w) & ~_sided[w]); rows != 0; rows &= rows - 1)
            {
                var entity = (w << 6) + KindStore.Tz(rows);
                var held = _bases[entity];
                var old = Run(entity);
                var to = _players.SlotsOf(entity);
                var passed = Since(at, held.At);
                bool calm = (Calm(w) >> entity & 1) != 0, moves = !calm;
                for (var i = 0; calm && i < held.Count; i++)
                {
                    calm = ((Expect(old[i], passed, out var laps) ^ Expect(old[i], Since(shown, held.At), out var then)) & (ulong)HasSideState << 40) == 0;
                    moves |= laps != then || !calm;
                }
                if (!moves) continue;
                if (!calm) _players.Kinds?.Yield(entity);
                for (var i = 0; i < held.Count; i++)
                {
                    var word = Expect(old[i], passed, out var laps);
                    if (!calm) ((ulong*)to)[i] = word;
                    if ((_sided[w] >> entity & 1) != 0) _players.SetHistory(entity, i, (((Playback*)&word)->Flags & HasSideState) != 0 ? After(entity, i, laps).History : default);
                }
            }
            _away[w] = now[w];
            _lit[w] = _players.PlayingBits[w];
            _players.Stirred[w] = 0;
        }

        [MethodImpl(AggressiveOptimization)]
        void Put(int entity, byte* record)
        {
            _done[entity >> 6] |= 1ul << entity;
            now[entity >> 6] &= ~(1ul << entity);
            if (IsPresent(entity, record)) return;
            now[entity >> 6] |= 1ul << entity;
            var held = *(RewindBase*)(record + 4);
            var slots = (Playback*)(record + Head);
            Show(entity, held, slots, (RewindSide*)(slots + held.Count), at);
        }
    }

    [MethodImpl(AggressiveOptimization)]
    void Step(RewindClock back)
    {
        for (var w = 0; w < _words; w++)
            for (var rows = _away[w] & ~_done[w]; rows != 0; rows &= rows - 1)
            {
                var entity = (w << 6) + KindStore.Tz(rows);
                var slots = _players.SlotsOf(entity);
                for (var i = 0; i < _players.Counts[entity]; i++)
                {
                    ((ulong*)slots)[i] = Expect(slots[i], back, out var laps);
                    if (laps == 0 || (slots[i].Flags & HasSideState) == 0) continue;
                    var history = _players.HistoryOf(entity, i);
                    history.Wrap(laps);
                    _players.SetHistory(entity, i, history);
                }
            }
    }

    [MethodImpl(AggressiveOptimization)]
    void Show(int entity, RewindBase held, Playback* slots, RewindSide* sides, RewindClock at)
    {
        _players.Kinds?.Yield(entity);
        var old = _players.SlotsOf(entity);
        for (var i = 0; i < _players.SlotCountOf(entity); i++) if ((old[i].Flags & HasSideState) != 0) _players.ClearSlot(entity, i);
        _players.Counts[entity] = 0;
        var to = _players.Reserve(entity, held.Count);
        new Span<Playback>(to, _players.RunCapacity(entity)).Clear();
        var passed = Since(at, held.At);
        _players.Counts[entity] = held.Count;
        for (var i = 0; i < held.Count; i++)
        {
            ((ulong*)to)[i] = Expect(slots[i], passed, out var laps);
            var side = (slots[i].Flags & HasSideState) == 0 ? default : sides == null ? _sides.Get(SparseRows.Key(entity, i)) : *sides++;
            if ((to[i].Flags & HasSideState) == 0) continue;
            side.History.Wrap(laps);
            _players.SetKey(entity, i, side.Key);
            _players.SetHistory(entity, i, side.History);
        }
        _players.SetPlaying(entity, held.Playing != 0);
    }

    internal void Resume(long frame, long latest)
    {
        for (var w = 0; w < _words; w++) _away[w] = _done[w] = 0;
        if (frame == latest) return;
        var from = _marks[(frame + 1) % _ring];
        var end = _log.End;
        var none = default(RewindBase);
        for (var cursor = from; _log.Next(ref cursor, end, out var record);)
        {
            var entity = *(int*)record;
            if (entity < 0)
            {
                for (entity = 0; entity < _entities; entity++)
                    if ((_done[entity >> 6] >> entity & 1) == 0) Keep(entity, none, null, null);
                break;
            }
            var held = *(RewindBase*)(record + 4);
            var slots = (Playback*)(record + Head);
            cursor += (uint)SizeOf(held, slots);
            if ((_done[entity >> 6] >> entity & 1) != 0) continue;
            _done[entity >> 6] |= 1ul << entity;
            Keep(entity, held, slots, (RewindSide*)(slots + held.Count));
        }
        _log.Cut(from);
    }

    void Keep(int entity, RewindBase held, Playback* slots, RewindSide* sides)
    {
        var old = Run(entity);
        for (var i = 0; _bases[entity].Sides != 0 && i < _bases[entity].Count; i++)
            if ((old[i].Flags & HasSideState) != 0) _sides.Remove(SparseRows.Key(entity, i));
        KindStore.Copy(slots, Resize(entity, held.Count), held.Count);
        _bases[entity] = held;
        for (var i = 0; held.Sides != 0 && i < held.Count; i++)
            if ((slots[i].Flags & HasSideState) != 0) _sides.Set(SparseRows.Key(entity, i), *sides++);
        Play(entity, held.Playing);
    }

    internal void Drop(long oldest, long latest)
    {
        if (oldest == latest) _log.DropCompleteHistory();
        else _log.Drop(_marks[(oldest + 1) % _ring]);
    }

    public void Dispose()
    {
        for (var entity = 0; _spilled != 0 && entity < _entities; entity++) Resize(entity, 0);
        _log.Dispose();
        _sides.Dispose();
        NativeMemory.Free(_marks);
        NativeMemory.Free(_timelines);
        KindStore.Free4(_bases, _slots, _away, _done);
        KindStore.Free4(_back, _played, _rated, _lit);
        NativeMemory.AlignedFree(_sided);
    }
}
