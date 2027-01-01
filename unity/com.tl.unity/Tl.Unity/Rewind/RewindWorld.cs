#if TL_ENTITIES || TL_STANDIN
using System.Runtime.CompilerServices;
using System.Threading;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

namespace Tl.Unity
{
    internal enum RewindShape : byte { Column, Buffer, Event }

    internal struct RewindType
    {
        internal ComponentType Type;
        internal RewindUnits Units;
        internal RewindShape Shape;
        internal bool Switches, Grows;

        internal readonly int Size => Units.Size;
    }

    internal readonly struct RewindUnits
    {
        internal readonly int Size, Shift, ItemShift, Count, MaskBytes;
        internal readonly ulong All;

        internal RewindUnits(int size)
        {
            this = default;
            if (size == 0) return;
            Size = size;
            Shift = ItemShift = math.min(2, math.tzcnt(size));
            while ((Count = (size - 1 >> Shift) + 1) > 64 || Shift < 3 && Count << Shift != size) Shift++;
            All = ~0ul >> 64 - Count;
            MaskBytes = Count == 1 ? 0 : Count <= 8 ? 1 : Count <= 16 ? 2 : Count <= 32 ? 4 : 8;
        }

        internal readonly int MasksOf(int rows) => rows * MaskBytes + 3 & ~3;
    }

    internal struct RewindRows
    {
        internal ulong A, B;

        internal RewindRows(ulong a, ulong b) => (A, B) = (a, b);

        internal static RewindRows First(int count) => new RewindRows(count >= 64 ? ~0ul : (1ul << count) - 1ul, count >= 128 ? ~0ul : count <= 64 ? 0ul : (1ul << count - 64) - 1ul);
        internal static RewindRows One(int row) => row < 64 ? new RewindRows(1ul << row, 0ul) : new RewindRows(0ul, 1ul << row - 64);

        internal readonly bool None => (A | B) == 0;
        internal readonly int Count => math.countbits(A) + math.countbits(B);
        internal readonly int Lowest => A != 0 ? math.tzcnt(A) : 64 + math.tzcnt(B);
        internal readonly int Length => B != 0 ? 128 - math.lzcnt(B) : 64 - math.lzcnt(A);
        internal readonly bool Has(int row) => ((row < 64 ? A >> row : B >> row - 64) & 1ul) != 0;
        internal static int BytesOf(int rows) => (rows + 31 >> 5) * sizeof(uint);

        internal readonly unsafe void Save(byte* to, int rows)
        {
            var words = (uint*)to;
            for (var i = 0; i << 5 < rows; i++) words[i] = (uint)((i < 2 ? A : B) >> ((i & 1) << 5));
        }

        internal static unsafe RewindRows Load(byte* from, int rows)
        {
            var words = (uint*)from;
            var a = words[0] | (rows > 32 ? (ulong)words[1] << 32 : 0ul);
            return rows <= 64 ? new RewindRows(a, 0ul) : new RewindRows(a, words[2] | (rows > 96 ? (ulong)words[3] << 32 : 0ul));
        }

        internal readonly RewindRows Without(RewindRows other) => new RewindRows(A & ~other.A, B & ~other.B);
        internal readonly RewindRows With(RewindRows rows, bool value) => value ? this | rows : Without(rows);

        internal bool Next(out int row)
        {
            if (A != 0)
            {
                row = math.tzcnt(A);
                A &= A - 1;
                return true;
            }
            row = 64 + math.tzcnt(B);
            if (B == 0) return false;
            B &= B - 1;
            return true;
        }

        public static RewindRows operator |(RewindRows x, RewindRows y) => new RewindRows(x.A | y.A, x.B | y.B);
        public static RewindRows operator &(RewindRows x, RewindRows y) => new RewindRows(x.A & y.A, x.B & y.B);
        public static bool operator ==(RewindRows x, RewindRows y) => x.A == y.A && x.B == y.B;
        public static bool operator !=(RewindRows x, RewindRows y) => !(x == y);
        public override readonly bool Equals(object other) => false;
        public override readonly int GetHashCode() => 0;
    }

    internal interface IRewindMark
    {
        int When { get; }
    }

    internal struct RewindOldRows : IRewindMark
    {
        internal int Tick;
        internal RewindRows Rows;

        public readonly int When => Tick;
    }

    internal struct RewindOldValues : IRewindMark
    {
        internal int Tick;
        internal uint Place;

        public readonly int When => Tick;
    }

    internal unsafe struct RewindMarks<T> where T : unmanaged, IRewindMark
    {
        T* _items;
        int _first, _room;
        internal int Count;

        internal readonly T* At(int index) => _items + (_first + index & _room - 1);

        internal readonly int After(int tick)
        {
            int low = 0, high = Count;
            while (low < high)
            {
                var middle = low + high >> 1;
                if (At(middle)->When > tick) high = middle;
                else low = middle + 1;
            }
            return low;
        }

        internal void Add(RewindWorld* world, T mark)
        {
            if (Count == _room)
            {
                var room = math.max(4, _room * 2);
                var items = (T*)world->Take((long)room * sizeof(T));
                for (var i = 0; i < Count; i++) items[i] = *At(i);
                Free(world);
                _items = items;
                (_first, _room) = (0, room);
            }
            *At(Count++) = mark;
        }

        internal void Drop(int oldest)
        {
            while (Count != 0 && At(0)->When <= oldest)
            {
                _first = _first + 1 & _room - 1;
                Count--;
            }
        }

        internal void Cut(int tick) => Count = After(tick);

        internal void Free(RewindWorld* world)
        {
            world->Give(_items, (long)_room * sizeof(T));
            _items = null;
            (_first, _room) = (0, 0);
        }
    }

    internal unsafe struct RewindPage
    {
        internal RewindPage* Next, Before;
        internal int First, Last, Used, Size;
        internal uint Start;

        internal byte* Data => (byte*)UnsafeUtility.AddressOf(ref this) + sizeof(RewindPage);

        internal static byte* Find(ref RewindPage* page, uint place)
        {
            while (place - page->Start >= (uint)page->Size >> 2) page = page->Next;
            return page->Data + ((long)(place - page->Start) << 2);
        }
    }

    internal unsafe struct RewindTrack
    {
        internal int Type, Room, Since;
        internal byte* Shadow;
        internal int* Lengths;
        internal RewindRows Has, On;
        internal RewindMarks<RewindOldValues> Values;
        internal RewindMarks<RewindOldRows> Owned, Switched;
    }

    internal unsafe struct RewindBlock
    {
        internal int Rows, Tracks, TrackRoom, PageBytes;
        internal Entity* Entities;
        internal int* Born, Ended;
        internal RewindTrack* Track;
        internal RewindRows Used, Live, New, Is, Off;
        internal RewindMarks<RewindOldRows> Lived, Hidden;
        internal RewindPage* First, Last;
        internal ArchetypeChunk Chunk;
        internal uint Order, Checked, Seen;
        internal bool Straight, Alone;

        internal readonly RewindPage* PageAfter(int tick)
        {
            var page = Last;
            while (page != null && page->Before != null && page->Before->Last > tick) page = page->Before;
            return page;
        }
    }

    internal unsafe struct RewindFrame
    {
        internal long Clock;
        internal uint Sequence;
        internal int GlideStepDir, GlideLimit, Bytes;
        internal ushort Now;
        internal sbyte Direction;
        internal bool Forward;
        [NativeDisableUnsafePtrRestriction] internal byte* Kinds;
        internal fixed int Counters[KindCounter.Count];
    }

    internal struct RewindGrave
    {
        internal int Tick;
        internal Entity Entity;
    }

    internal unsafe struct RewindWorld
    {
        internal const int Room = 128, KeyAfter = 3, Scan = 4, IdShift = 13;
        internal const int IdPages = 1 << 27 - IdShift;

        internal int Ticks, Frames;
        internal long MaxBytes;
        internal int Latest, Now, Oldest;
        internal bool Looking, Repeating, Fresh, Stale;
        internal uint Generation, Surveyed, Landed;
        internal int Missing;
        internal JobHandle Job;
        internal EntityQuery Library, Step, Dense, Clock, Closed, Ticker, Params;
        internal UnsafeList<RewindType> Types, Kept;
        internal UnsafeList<ComponentType> Left;
        internal UnsafeList<EntityQuery> Sets;
        internal UnsafeList<RewindGrave> Graves;
        internal RewindBlock** Blocks;
        internal int BlockCount, BlockRoom, Loose, Holes;
        internal int** Ids;
        internal RewindFrame* Frame;
        internal long Bytes;
        internal Entity Switch;
        internal SystemHandle Access;
        internal bool Handovers;
        internal RewindSpan Values, Layouts;
        internal UnsafeList<KindPulseSender> Sent;

        internal static RewindWorld* Create(int ticks, long maxBytes)
        {
            var world = (RewindWorld*)UnsafeUtility.Malloc(sizeof(RewindWorld), 64, Allocator.Persistent);
            *world = default;
            (world->Ticks, world->Frames, world->MaxBytes, world->Loose, world->Fresh) = (ticks, ticks + 2, maxBytes, -1, true);
            world->Types = new UnsafeList<RewindType>(16, Allocator.Persistent);
            world->Kept = new UnsafeList<RewindType>(4, Allocator.Persistent);
            world->Left = new UnsafeList<ComponentType>(4, Allocator.Persistent);
            world->Sets = new UnsafeList<EntityQuery>(1, Allocator.Persistent);
            world->Graves = new UnsafeList<RewindGrave>(16, Allocator.Persistent);
            world->Sent = new UnsafeList<KindPulseSender>(4, Allocator.Persistent);
            world->Ids = (int**)world->Take((long)IdPages * sizeof(int*));
            world->Frame = (RewindFrame*)world->Take((long)world->Frames * sizeof(RewindFrame));
            return world;
        }

        internal static void Release(RewindWorld* world)
        {
            world->Job.Complete();
            world->Clear();
            world->Forget();
            for (var i = 0; i < IdPages; i++) world->Give(world->Ids[i], (1L << IdShift) * sizeof(int));
            world->Give(world->Ids, (long)IdPages * sizeof(int*));
            world->Give(world->Frame, (long)world->Frames * sizeof(RewindFrame));
            world->Give(world->Blocks, (long)world->BlockRoom * sizeof(RewindBlock*));
            world->Types.Dispose();
            world->Kept.Dispose();
            world->Left.Dispose();
            world->Sets.Dispose();
            world->Graves.Dispose();
            world->Sent.Dispose();
            UnsafeUtility.Free(world, Allocator.Persistent);
        }

        internal void Clear()
        {
            for (var i = 0; i < BlockCount; i++)
                if (Blocks[i] != null) Release(i);
            (BlockCount, Loose, Holes) = (0, -1, 0);
            for (var i = 0; i < Frames; i++) Drop(Frame + i);
            var world = (RewindWorld*)UnsafeUtility.AddressOf(ref this);
            Values.Close(world);
            Layouts.Close(world);
            Graves.Clear();
            Surveyed = 0;
        }

        internal void Forget()
        {
            for (var i = 0; i < Sent.Length; i++) Sent[i].Dispose();
            Sent.Clear();
        }

        internal void* Take(long bytes)
        {
            var data = UnsafeUtility.Malloc(bytes, 16, Allocator.Persistent);
            UnsafeUtility.MemClear(data, bytes);
            Interlocked.Add(ref Bytes, bytes);
            return data;
        }

        internal void Give(void* data, long bytes)
        {
            if (data == null) return;
            UnsafeUtility.Free(data, Allocator.Persistent);
            Interlocked.Add(ref Bytes, -bytes);
        }

        internal void Drop(RewindFrame* frame)
        {
            Give(frame->Kinds, frame->Bytes);
            *frame = default;
        }

        internal readonly RewindFrame* FrameOf(int tick) => Frame + tick % Frames;

        internal readonly int IdOf(Entity entity)
        {
            var page = Ids[entity.Index >> IdShift];
            if (page == null) return -1;
            var id = page[entity.Index & (1 << IdShift) - 1] - 1;
            return id >= 0 && Blocks[id >> 7]->Entities[id & 127] == entity ? id : -1;
        }

        internal void SetId(Entity entity, int id)
        {
            var page = Ids + (entity.Index >> IdShift);
            if (*page == null) *page = (int*)Take((1L << IdShift) * sizeof(int));
            (*page)[entity.Index & (1 << IdShift) - 1] = id + 1;
        }

        internal int Open(int rows)
        {
            var at = BlockCount;
            if (Holes != 0)
                for (var i = 0; i < BlockCount; i++)
                    if (Blocks[i] == null)
                    {
                        at = i;
                        Holes--;
                        break;
                    }
            if (at == BlockCount)
            {
                if (BlockCount == BlockRoom)
                {
                    var room = math.max(16, BlockRoom * 2);
                    var blocks = (RewindBlock**)Take((long)room * sizeof(RewindBlock*));
                    if (BlockCount != 0) UnsafeUtility.MemCpy(blocks, Blocks, (long)BlockCount * sizeof(RewindBlock*));
                    Give(Blocks, (long)BlockRoom * sizeof(RewindBlock*));
                    Blocks = blocks;
                    BlockRoom = room;
                }
                BlockCount++;
            }
            var block = (RewindBlock*)Take(sizeof(RewindBlock));
            block->Rows = rows;
            block->Entities = (Entity*)Take((long)rows * sizeof(Entity));
            block->Born = (int*)Take((long)rows * sizeof(int));
            block->Ended = (int*)Take((long)rows * sizeof(int));
            Blocks[at] = block;
            return at;
        }

        internal void Release(int at)
        {
            var block = Blocks[at];
            var used = block->Used;
            while (used.Next(out var row)) if (IdOf(block->Entities[row]) == (at << 7 | row)) SetId(block->Entities[row], -1);
            for (var i = 0; i < block->Tracks; i++)
            {
                var track = block->Track + i;
                ref var type = ref Types.ElementAt(track->Type);
                Give(track->Shadow, (long)(type.Shape == RewindShape.Buffer ? track->Room : 1) * block->Rows * type.Size);
            }
            Free(block);
            Blocks[at] = null;
            Holes++;
            if (Loose == at) Loose = -1;
        }

        internal void Free(RewindBlock* block)
        {
            var world = (RewindWorld*)UnsafeUtility.AddressOf(ref this);
            for (var i = 0; i < block->Tracks; i++)
            {
                var track = block->Track + i;
                Give(track->Lengths, (long)block->Rows * sizeof(int));
                track->Values.Free(world);
                track->Owned.Free(world);
                track->Switched.Free(world);
            }
            block->Lived.Free(world);
            block->Hidden.Free(world);
            for (var page = block->First; page != null;)
            {
                var next = page->Next;
                Give(page, sizeof(RewindPage) + page->Size);
                page = next;
            }
            Give(block->Track, (long)block->TrackRoom * sizeof(RewindTrack));
            Give(block->Entities, (long)block->Rows * sizeof(Entity));
            Give(block->Born, (long)block->Rows * sizeof(int));
            Give(block->Ended, (long)block->Rows * sizeof(int));
            Give(block, sizeof(RewindBlock));
        }

        internal byte* Write(RewindBlock* block, RewindTrack* track, int tick, int bytes)
        {
            bytes = bytes + 3 & ~3;
            var page = block->Last;
            if (page == null || page->Used + bytes > page->Size)
            {
                block->PageBytes = math.clamp(block->PageBytes * 2, 1024, 16384);
                var size = math.max(block->PageBytes, bytes);
                page = (RewindPage*)Take(sizeof(RewindPage) + size);
                (page->Size, page->First) = (size, tick);
                page->Before = block->Last;
                if (block->Last != null)
                {
                    block->Last->Next = page;
                    page->Start = block->Last->Start + ((uint)block->Last->Size >> 2);
                }
                else block->First = page;
                block->Last = page;
            }
            if (page->Used == 0) page->First = tick;
            page->Last = tick;
            track->Values.Add((RewindWorld*)UnsafeUtility.AddressOf(ref this), new RewindOldValues { Tick = tick, Place = page->Start + ((uint)page->Used >> 2) });
            track->Since += bytes + sizeof(RewindOldValues);
            var data = page->Data + page->Used;
            page->Used += bytes;
            return data;
        }

        internal RewindTrack* TrackOf(RewindBlock* block, int type)
        {
            for (var i = 0; i < block->Tracks; i++)
                if (block->Track[i].Type == type) return block->Track + i;
            if (block->Tracks == block->TrackRoom)
            {
                var room = math.max(8, block->TrackRoom * 2);
                var tracks = (RewindTrack*)Take((long)room * sizeof(RewindTrack));
                if (block->Tracks != 0) UnsafeUtility.MemCpy(tracks, block->Track, (long)block->Tracks * sizeof(RewindTrack));
                Give(block->Track, (long)block->TrackRoom * sizeof(RewindTrack));
                block->Track = tracks;
                block->TrackRoom = room;
            }
            var track = block->Track + block->Tracks++;
            track->Type = type;
            if (Types[type].Shape == RewindShape.Column && Types[type].Size != 0) track->Shadow = (byte*)Take((long)block->Rows * Types[type].Size);
            return track;
        }

        internal void Age(RewindBlock* block)
        {
            block->Lived.Drop(Oldest);
            block->Hidden.Drop(Oldest);
            for (var i = 0; i < block->Tracks; i++)
            {
                block->Track[i].Values.Drop(Oldest);
                block->Track[i].Owned.Drop(Oldest);
                block->Track[i].Switched.Drop(Oldest);
            }
            while (block->First != null && block->First->Last <= Oldest)
            {
                var page = block->First;
                if (page->Next == null)
                {
                    page->Used = 0;
                    break;
                }
                block->First = page->Next;
                block->First->Before = null;
                Give(page, sizeof(RewindPage) + page->Size);
            }
        }

        internal void Cut(RewindBlock* block, int tick)
        {
            while (block->Last != null && block->Last->First > tick && block->Last->Before != null)
            {
                var page = block->Last;
                block->Last = page->Before;
                block->Last->Next = null;
                Give(page, sizeof(RewindPage) + page->Size);
            }
            var last = block->Last;
            if (last != null && last->First > tick) last->Used = 0;
            block->Lived.Cut(tick);
            block->Hidden.Cut(tick);
            for (var i = 0; i < block->Tracks; i++)
            {
                ref var values = ref block->Track[i].Values;
                var kept = values.After(tick);
                if (kept < values.Count)
                {
                    var used = (long)(values.At(kept)->Place - last->Start) << 2;
                    if (used < last->Used) last->Used = (int)used;
                }
                values.Cut(tick);
                block->Track[i].Owned.Cut(tick);
                block->Track[i].Switched.Cut(tick);
            }
            if (last != null && last->Last > tick) last->Last = tick;
        }
    }
}
#endif
