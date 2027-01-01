using System.Runtime.InteropServices;
using Tl.Gen.Tlb;
using Tl.Systems.Tests.Edges;
using Xunit;
using static Tl.PlaybackFlags;

namespace Tl.Systems.Tests;

public sealed unsafe class BlockHostTests
{
    const int Rows = 260, Each = 24, Size = 100, Mark = 0x80;

    sealed class Chunks : IDisposable
    {
        readonly Playback* _slots = (Playback*)NativeMemory.AllocZeroed(Rows * Each, (nuint)sizeof(Playback));
        readonly ulong* _bits;
        readonly LibraryTimeline* _timelines;
        readonly KindCrossing[][] _copies = new KindCrossing[Room][];
        readonly GCHandle[] _pins = new GCHandle[Room];
        readonly int[] _copied = new int[Room];
        public const int Room = 3 * 128, Words = 6;
        public readonly int[] Of = new int[Room], At = new int[Rows], Counts = new int[Rows];
        public readonly bool[] Changed = new bool[3];
        public readonly MotionHistory[] Histories = new MotionHistory[Rows * Each];
        public KindBlocks Blocks = new() { FewRows = 2, CrowdRows = 4 };
        public KindTables Moves;
        KindPack* _pack;
        long _serial, _clock;
        public bool Back, Places;

        public Chunks(LibraryTimeline* timelines)
        {
            _timelines = timelines;
            _bits = (ulong*)NativeMemory.AllocZeroed(3 * Words, 8);
            Blocks.Playing = _bits + Words;
            Blocks.Stirred = _bits + 2 * Words;
            Array.Fill(Of, -1);
            for (var e = 0; e < Rows; e++) Put(e, e / Size * 128 + e % Size);
        }

        public void Put(int entity, int row) => (Of[row], At[entity]) = (entity, row);

        public Playback* SlotsOf(int entity) => _slots + entity * Each;

        public bool Holds(int row) => (Blocks.Packed != null) && (Blocks.Packed[row >> 6] >> row & 1) != 0;

        bool Loose(int row) => (Blocks.Sides[row >> 6].Fixed >> row & 1) != 0;

        public void Play(int entity, bool on)
        {
            var row = At[entity];
            if (on) Blocks.Playing[row >> 6] |= 1ul << row;
            else Blocks.Playing[row >> 6] &= ~(1ul << row);
        }

        public bool Plays(int entity) => (Blocks.Playing[At[entity] >> 6] >> At[entity] & 1) != 0;

        public void Bind(KindPack* source)
        {
            if (_serial == source->Serial) return;
            for (var e = 0; e < Rows; e++) Settle(e);
            Free();
            _pack = (KindPack*)NativeMemory.AllocZeroed(1, (nuint)sizeof(KindPack));
            *_pack = *source;
            _pack->Start(NativeMemory.AlignedAlloc((nuint)_pack->Room, 64));
            _pack->Return(_clock, Back);
            _serial = source->Serial;
            Blocks.Open(new Host(this), _pack, _bits, Words);
            for (var w = 0; w < Words; w++) Blocks.Chunks[w].Lanes = (ushort)(w % 2 == 0 ? 64 : (Size - 64 + 7) & ~7);
        }

        void Free()
        {
            if (_pack == null) return;
            NativeMemory.AlignedFree(_pack->Laps);
            NativeMemory.AlignedFree(_pack->Where);
            NativeMemory.Free(_pack);
            Blocks.Release(new Host(this));
            Blocks.Playing = _bits + Words;
            Blocks.Stirred = _bits + 2 * Words;
            new Span<ulong>(_bits, Words).Clear();
        }

        int Phase(Playback* s) => (s->Flags & Reverse) != 0 ? (int)_timelines[s->Timeline - 1].Duration - 1 - s->Tick : s->Tick;

        public Playback Read(int entity, int slot)
        {
            var s = SlotsOf(entity)[slot];
            if (s.Rate != 0 || s.Phase != Mark) return s;
            var duration = _timelines[s.Timeline - 1].Duration;
            var phase = (int)(((s.Tick + _clock) % duration + duration) % duration);
            (s.Tick, s.Phase) = ((ushort)((s.Flags & Reverse) != 0 ? duration - 1 - phase : phase), 0);
            return s;
        }

        public void Settle(int entity)
        {
            for (var i = 0; i < Counts[entity]; i++) SlotsOf(entity)[i] = Read(entity, i);
        }

        public void Loosen(int entity)
        {
            Settle(entity);
            if (Holds(At[entity])) Blocks.Leave(new Host(this), At[entity]);
            if (Blocks.Tries != null) Blocks.Tries[At[entity] >> 6] |= 1ul << At[entity];
        }

        void Turn(int entity)
        {
            for (var i = 0; i < Counts[entity]; i++) PlaybackRules.Turn(ref SlotsOf(entity)[i], true);
        }

        public void Step(int step, bool later)
        {
            var host = new Host(this);
            var turns = Back != step < 0;
            Back = step < 0;
            var by = turns ? 0 : step;
            Array.Clear(_copied);
            var rows = 0;
            for (var w = 0; w < Words; w++) rows += System.Numerics.BitOperations.PopCount(Blocks.Playing[w]);
            Blocks.Fill(rows);
            (Blocks.Clock, Blocks.Settled, Blocks.Still) = ((ushort)_clock, false, Moves);
            Blocks.Tls = _timelines;
            Blocks.Begin(host, step, by);
            Blocks.Where = Places ? _pack->Place() : null;
            for (var c = 0; c < 3; c++) Tick(host, later ? 2 - c : c, step, by, turns);
            for (var c = 0; c < 3; c++) Blocks.Refill(host, 2 * c, 2 * c + 2);
            Blocks.Lead = 0;
            Blocks.Where = null;
            _clock += by;
        }

        void Tick(Host host, int chunk, int step, int by, bool turns)
        {
            int first = 128 * chunk, w = 2 * chunk;
            for (var row = first; Changed[chunk] && row < first + 128; row++)
                if (Of[row] >= 0) Settle(Of[row]);
            if (Changed[chunk])
            {
                Blocks.Forget(w);
                Blocks.Forget(w + 1);
                Changed[chunk] = false;
            }
            var had = stackalloc ulong[] { Blocks.Packed[w], Blocks.Packed[w + 1] };
            for (var row = first; turns && row < first + 128; row++)
                if (Of[row] >= 0 && (!Holds(row) || Loose(row))) Turn(Of[row]);
            Blocks.Stirred[w] = Blocks.Stirred[w + 1] = 0;
            Blocks.Repack(host, step, w, w + 2);
            var none = default(NoPulseSink);
            for (var row = first; row < first + 128; row++)
            {
                var e = Of[row];
                if (e < 0) continue;
                var stirred = turns || (Blocks.Stirred[row >> 6] >> row & 1) != 0;
                if (Holds(row))
                {
                    Assert.True(Plays(e));
                    if (stirred) Store(row, e, by);
                    continue;
                }
                if ((had[row >> 6 & 1] >> row & 1) != 0)
                    for (var i = 0; i < Counts[e]; i++)
                        if (SlotsOf(e)[i].Rate == 0) SlotsOf(e)[i].Phase = 0;
                Blocks.Tries[row >> 6] |= 1ul << row;
                if (Plays(e) && !KindRules.TickEntity(in Moves, SlotsOf(e), Counts[e], ref host, row, step, ref none)) Play(e, false);
            }
            Blocks.Tells[w] = Blocks.Tells[w + 1] = 0;
        }

        void Store(int row, int entity, int by)
        {
            for (var i = 0; i < Counts[entity]; i++)
            {
                var s = SlotsOf(entity) + i;
                if (s->Rate == 0) s->Phase = 0;
                if (Loose(row) || !KindBlocks.Shows(s)) continue;
                var duration = (int)_timelines[s->Timeline - 1].Duration;
                var tick = (int)((Phase(s) - _clock - by) % duration);
                (s->Tick, s->Phase) = ((ushort)(tick < 0 ? tick + duration : tick), Mark);
                var reverse = (s->Flags & Reverse) != 0;
                Assert.Equal(Blocks.CellOf(row, i), _pack->First[reverse ? s->Timeline - 1 + _pack->Timelines : s->Timeline - 1] + s->Tick);
            }
        }

        public void Dispose()
        {
            Free();
            foreach (var pin in _pins) if (pin.IsAllocated) pin.Free();
            NativeMemory.Free(_slots);
            NativeMemory.Free(_bits);
        }

        public readonly struct Host(Chunks on) : IPackHost, IKindRows
        {
            public Playback* SlotsOf(int row, out int count)
            {
                count = on.Counts[on.Of[row]];
                return on.SlotsOf(on.Of[row]);
            }
            public bool Speaks(int row, ulong kinds) => false;
            public bool Bounds(int row) => false;
            public MotionHistory HistoryOf(int row, int slot) => on.Histories[on.Of[row] * Each + slot];

            public void SetHistory(int row, int slot, in MotionHistory history)
            {
                on.Histories[on.Of[row] * Each + slot] = history;
                ref var flags = ref SlotsOf(row, out _)[slot].Flags;
                flags = history.Empty ? flags & ~HasSideState : flags | HasSideState;
            }

            public bool Runs(int row, int slot, int by) => false;
            public void Count(int row) { }
            public void ClearSlot(int row, int slot) => on.Histories[on.Of[row] * Each + slot] = default;
            public bool Phases => true;
            public void Turn(int row) => on.Turn(on.Of[row]);

            public KindCrossing* Copies(int row, out int samples)
            {
                samples = on._copied[row];
                return samples == 0 ? null : (KindCrossing*)on._pins[row].AddrOfPinnedObject();
            }

            public KindCrossing* ReserveCrossings(int row, ushort length)
            {
                if (on._copies[row] == null || on._copies[row].Length < length)
                {
                    if (on._pins[row].IsAllocated) on._pins[row].Free();
                    on._pins[row] = GCHandle.Alloc(on._copies[row] = new KindCrossing[length], GCHandleType.Pinned);
                }
                return (KindCrossing*)on._pins[row].AddrOfPinnedObject();
            }

            public void Sampled(int row, ushort samples) => on._copied[row] = samples;
            public KindEntry* Append(int row, LibraryFeeder* feeder, KindProvenance provenance) => null;
            public void Purge(int row, byte slot) { }
            public void* Take(nuint bytes) => NativeMemory.AlignedAlloc(bytes, 64);
            public void Give(void* block) => NativeMemory.AlignedFree(block);
        }
    }

    sealed class Seen
    {
        public readonly ulong[] Has = new ulong[Rows];
        public readonly byte[] Values = new byte[Rows * 64 * 64];
        public readonly bool[] Packed = new bool[Rows];
    }

    static Seen Read(ref KindBlocks blocks, int words, Func<int, int> entityOf)
    {
        var seen = new Seen();
        var pack = blocks.Pack;
        var memory = (byte*)NativeMemory.AlignedAlloc((nuint)(2 * pack->Record + 128), 64);
        var values = stackalloc byte[64 * 64];
        for (var w = 0; w < words; w++)
        {
            var rows = blocks.Packed[w];
            if (rows == 0) continue;
            var totals = blocks.Totals(w, ~0ul, memory);
            for (var kinds = pack->Kinds & ~pack->Listed; kinds != 0; kinds &= kinds - 1)
            {
                var kind = System.Numerics.BitOperations.TrailingZeroCount(kinds);
                var hits = pack->Has(kind, totals, rows);
                if (hits != 0) pack->Read(kind, totals, hits, values);
                for (var bits = rows; bits != 0; bits &= bits - 1)
                {
                    var row = System.Numerics.BitOperations.TrailingZeroCount(bits);
                    var e = entityOf(w * 64 + row);
                    seen.Packed[e] = true;
                    if ((hits >> row & 1) == 0) continue;
                    seen.Has[e] |= 1ul << kind;
                    new Span<byte>(values + row * pack->Kind[kind].Bytes, pack->Kind[kind].Bytes).CopyTo(seen.Values.AsSpan((e * 64 + kind) * 64));
                }
            }
        }
        NativeMemory.AlignedFree(memory);
        return seen;
    }

    static TypedTimeline Timeline(uint duration, bool loops, params TypedTrack[] tracks)
    {
        var timeline = new TypedTimeline { Duration = duration, Loops = loops };
        timeline.Tracks.AddRange(tracks);
        return timeline;
    }

    static TypedTrack Rise(int from, int to, float height) => PackEdgeTests.Track((from, to, new RiseClip { Height = height }));

    static TypedTrack Grain(int from, int to, int amount) => PackEdgeTests.Track((from, to, new GrainClip { Amount = amount }));

    static byte[] Library() => PackEdgeTests.Bake(
        Timeline(20, true, Rise(0, 20, 1.5f), Grain(3, 9, 4)),
        Timeline(31, true, Rise(2, 30, 0.3f), Rise(10, 20, -0.2f), Grain(0, 31, -7)),
        Timeline(7, true, Grain(1, 3, 100)),
        Timeline(40, false, Rise(0, 40, 0.7f), Grain(12, 40, 1)),
        Timeline(12, false, Grain(0, 12, 9)),
        Timeline(90, true, Rise(5, 88, 2f)));

    [Theory]
    [InlineData(1, false, 1, false)]
    [InlineData(2, false, 1, false)]
    [InlineData(3, false, 1, false)]
    [InlineData(4, true, 16, false)]
    [InlineData(5, true, 16, false)]
    [InlineData(6, true, 16, false)]
    [InlineData(7, true, 16, false)]
    [InlineData(8, true, 16, false)]
    [InlineData(9, false, 1, true)]
    [InlineData(10, true, 16, true)]
    [InlineData(11, true, 1, true)]
    [InlineData(12, true, 1, true)]
    [InlineData(13, true, 1, false)]
    public void AHostThatKeepsItsSlotsInChunksPlaysTheSame(int seed, bool calm, int starts, bool places)
    {
        var random = new Random(seed);
        using var world = new TimelineWorld(Library());
        using var players = new PlaybackTable(Rows, Each);
        using var store = new KindStore(world, players);
        (store.Blocks.FewRows, store.Blocks.CrowdRows) = (1, 1);
        var view = world.SystemView;
        using var chunks = new Chunks(view.Timelines) { Places = places };
        Span<Rises> rises = new Rises[Rows];
        Span<Tight> tight = new Tight[Rows];
        Span<Shared> shared = new Shared[Rows];
        int both = 0, hits = 0, ahead = 0, dropped = 0;
        var forward = true;
        var step = 0;
        var edited = new List<int>();
        for (; step < 400; step++)
        {
            var rests = calm && step % 100 > 6;
            for (var n = step == 0 ? starts * Rows : rests ? 0 : random.Next(9); n > 0; n--) Edit(step == 0 ? (n - 1) % Rows : random.Next(Rows));
            world.ApplyRequests(players, forward);
            foreach (var e in edited) Take(e);
            edited.Clear();
            if (!rests && random.Next(5) == 0) Swap(random.Next(Rows), random.Next(Rows));
            if (random.Next(rests ? 400 : 12) == 0) forward = !forward;
            world.Tick(players, forward);
            new RiseSystem { Rises = rises }.Run(world, players, forward);
            new GrainSystem { Tight = tight, Shared = shared }.Run(world, players, forward);
            if (store.Blocks.Pack == null)
            {
                for (var e = 0; e < Rows; e++) Take(e);
                continue;
            }
            chunks.Moves = store.Blocks.Still;
            if (step < 2) for (var e = 0; e < Rows; e++) Take(e);
            if (step < 2) chunks.Back = !forward;
            chunks.Bind(store.Blocks.Pack);
            if (step >= 2) chunks.Step(forward ? 1 : -1, random.Next(2) == 0);
            Compare();
            for (var w = 0; w < Chunks.Words; w++)
            {
                if (chunks.Blocks.Packed[w] == 0) continue;
                if (chunks.Blocks.Leads(w)) ahead++;
                if (chunks.Blocks.Chunks[w].Cells == null) dropped++;
            }
        }
        Assert.True(both > 30000 && hits > 30000, $"{both} rows were packed in both, {hits} values were read");
        Assert.True(!calm || (starts == 1 || ahead > 100) && dropped > 100, $"{ahead} blocks read ahead, {dropped} of them kept no cells");

        void Edit(int e)
        {
            var timeline = (ushort)(1 + random.Next(view.TimelineCount));
            var tick = (ushort)random.Next((int)view.Timelines[timeline - 1].Duration);
            switch (step == 0 ? 0 : random.Next(9))
            {
                case 0: case 1: players.Start(e, timeline, tick); break;
                case 2: players.Stop(e, timeline); break;
                case 3: players.Pause(e, timeline); break;
                case 4: players.Resume(e, timeline); break;
                case 5: players.Reverse(e, timeline, random.Next(2) == 0); break;
                case 6: players.SetSpeed(e, timeline, (ushort)(random.Next(3) == 0 ? 16 : random.Next(1, 70))); break;
                case 7: players.Seek(e, timeline, tick); break;
                case 8: if (random.Next(4) == 0) players.StopAll(e); break;
            }
            if (store.Blocks.Pack == null) return;
            if (random.Next(2) == 0) chunks.Loosen(e);
            else chunks.Changed[chunks.At[e] >> 7] = true;
            edited.Add(e);
        }

        void Take(int e)
        {
            players.Settle(e);
            chunks.Counts[e] = players.SlotCountOf(e);
            for (var i = 0; i < chunks.Counts[e]; i++)
            {
                chunks.SlotsOf(e)[i] = players.SlotsOf(e)[i];
                chunks.Histories[e * Each + i] = players.HistoryOf(e, i);
            }
            chunks.Play(e, (players.PlayingBits[e >> 6] >> e & 1) != 0);
        }

        void Swap(int a, int b)
        {
            var (at, to) = (chunks.At[a], chunks.At[b]);
            bool playsA = chunks.Plays(a), playsB = chunks.Plays(b);
            chunks.Changed[at >> 7] = chunks.Changed[to >> 7] = true;
            chunks.Put(a, to);
            chunks.Put(b, at);
            chunks.Play(a, playsA);
            chunks.Play(b, playsB);
        }

        void Compare()
        {
            for (var e = 0; e < Rows; e++)
            {
                players.Settle(e);
                Assert.Equal(players.SlotCountOf(e), chunks.Counts[e]);
                for (var i = 0; i < chunks.Counts[e]; i++)
                {
                    Playback old = players.SlotsOf(e)[i], now = chunks.Read(e, i);
                    Assert.True(*(ulong*)&old == *(ulong*)&now, $"seed {seed} step {step} entity {e} slot {i}: timeline {old.Timeline} tick {old.Tick} {old.Flags} rate {old.Rate} phase {old.Phase}, chunks: timeline {now.Timeline} tick {now.Tick} {now.Flags} rate {now.Rate} phase {now.Phase}, packed {chunks.Holds(chunks.At[e])}");
                }
            }
            var here = Read(ref store.Blocks, Rows + 63 >> 6, static e => e);
            var there = Read(ref chunks.Blocks, Chunks.Words, row => chunks.Of[row]);
            for (var e = 0; e < Rows; e++)
            {
                if (!here.Packed[e] || !there.Packed[e]) continue;
                both++;
                Assert.True(here.Has[e] == there.Has[e], $"seed {seed} step {step} entity {e}: kinds {here.Has[e]:X}, chunks {there.Has[e]:X}");
                hits += System.Numerics.BitOperations.PopCount(here.Has[e]);
                Assert.True(here.Values.AsSpan(e * 4096, 4096).SequenceEqual(there.Values.AsSpan(e * 4096, 4096)), $"seed {seed} step {step} entity {e}: another value");
            }
        }
    }
}
