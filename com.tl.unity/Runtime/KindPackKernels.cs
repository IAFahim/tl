using System.Runtime.CompilerServices;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Mathematics;
using static Unity.Burst.Intrinsics.X86.Avx;
using static Unity.Burst.Intrinsics.X86.Avx2;

namespace Tl.Unity
{
    internal static unsafe class KindPackKernels
    {
        const MethodImplOptions Inline = MethodImplOptions.AggressiveInlining;
        const int Most = 128, Ahead = PackTables.Ahead, Runs = 4;

        interface ITop
        {
            v256 Of(v256 best, v256 next, v256 rank);
            ushort Of(ushort best, ushort next, ushort rank);
        }

        struct TopNone : ITop
        {
            [MethodImpl(Inline)]
            public v256 Of(v256 best, v256 next, v256 rank) => best;

            [MethodImpl(Inline)]
            public ushort Of(ushort best, ushort next, ushort rank) => best;
        }

        struct TopMost : ITop
        {
            [MethodImpl(Inline)]
            public v256 Of(v256 best, v256 next, v256 rank)
            {
                if (IsAvx2Supported) return mm256_max_epu16(best, next);
                else return best;
            }

            [MethodImpl(Inline)]
            public ushort Of(ushort best, ushort next, ushort rank) => next > best ? next : best;
        }

        struct TopAny : ITop
        {
            [MethodImpl(Inline)]
            public v256 Of(v256 best, v256 next, v256 rank)
            {
                if (IsAvx2Supported) return mm256_or_si256(best, next);
                else return best;
            }

            [MethodImpl(Inline)]
            public ushort Of(ushort best, ushort next, ushort rank) => (ushort)(best | next);
        }

        struct TopLast : ITop
        {
            [MethodImpl(Inline)]
            public v256 Of(v256 best, v256 next, v256 rank)
            {
                if (IsAvx2Supported)
                {
                    var key = mm256_and_si256(next, rank);
                    return mm256_blendv_epi8(best, next, mm256_cmpeq_epi16(mm256_max_epu16(key, mm256_and_si256(best, rank)), key));
                }
                else return best;
            }

            [MethodImpl(Inline)]
            public ushort Of(ushort best, ushort next, ushort rank) => (next & rank) >= (best & rank) ? next : best;
        }

        [MethodImpl(Inline)]
        static void Add<T>(v256 x, v256 sums, v256 second, v256 third, v256 rank, bool many, ref v256 a, ref v256 b, ref v256 c, ref v256 best) where T : unmanaged, ITop
        {
            if (IsAvx2Supported)
            {
                best = default(T).Of(best, x, rank);
                x = mm256_and_si256(x, sums);
                a = mm256_add_epi16(a, x);
                if (!many) return;
                b = mm256_add_epi16(b, mm256_mulhi_epu16(x, second));
                c = mm256_add_epi16(c, mm256_mulhi_epu16(x, third));
            }
        }

        [MethodImpl(Inline)]
        static void Close(v256 a, v256 b, v256 c, v256 best, v128 second, v128 between, v128 key, int parts, bool top, ushort* to, int run)
        {
            if (IsAvx2Supported)
            {
                if (parts > 0) mm256_storeu_si256(to, mm256_sub_epi16(a, mm256_sll_epi16(b, second)));
                if (parts > 1) mm256_storeu_si256(to + run, mm256_sub_epi16(b, mm256_sll_epi16(c, between)));
                if (parts > 2) mm256_storeu_si256(to + 2 * run, c);
                if (top) mm256_storeu_si256(to + parts * run, mm256_srl_epi16(best, key));
            }
        }

        [MethodImpl(Inline)]
        static v256 Down(int bits)
        {
            if (IsAvx2Supported) return mm256_set1_epi16((short)(65536 >> bits));
            else return default;
        }

        static void Add<T>([NoAlias] ushort* from, PackWordPlan* word, int count, [NoAlias] ushort* a, [NoAlias] ushort* b, [NoAlias] ushort* c, [NoAlias] ushort* best) where T : unmanaged, ITop
        {
            int second = word->Second, third = word->Third;
            ushort sums = word->Sums, rank = word->Rank;
            for (var i = 0; i < count; i++)
            {
                var x = from[i];
                best[i] = default(T).Of(best[i], x, rank);
                x &= sums;
                a[i] += x;
                b[i] += (ushort)(x >> second);
                c[i] += (ushort)(x >> third);
            }
        }

        static void Add([NoAlias] ushort* from, PackWordPlan* word, int count, [NoAlias] ushort* sums, int run)
        {
            if (!word->HasTop) Add<TopNone>(from, word, count, sums, sums + run, sums + 2 * run, sums + 3 * run);
            else if (word->Top == global::Tl.PackTop.Most) Add<TopMost>(from, word, count, sums, sums + run, sums + 2 * run, sums + 3 * run);
            else if (word->Top == global::Tl.PackTop.Any) Add<TopAny>(from, word, count, sums, sums + run, sums + 2 * run, sums + 3 * run);
            else Add<TopLast>(from, word, count, sums, sums + run, sums + 2 * run, sums + 3 * run);
        }

        static void Close([NoAlias] ushort* a, [NoAlias] ushort* b, [NoAlias] ushort* c, [NoAlias] ushort* best, PackWordPlan* word, int count)
        {
            int second = word->Second, between = word->Third - word->Second, key = word->Key;
            for (var i = 0; i < count; i++)
            {
                a[i] -= (ushort)(b[i] << second);
                b[i] -= (ushort)(c[i] << between);
                best[i] = (ushort)(best[i] >> key);
            }
        }

        [MethodImpl(Inline)]
        static void Clear(ushort* at, int count)
        {
            for (var i = 0; i < count; i++) at[i] = 0;
        }

        static int Starts(PackTables* t, int* now, bool back, global::Tl.Playback* slots, int count, int* to)
        {
            int n = 0, i = 0;
            if (IsAvx2Supported)
            {
                var none = default(v256);
                var one = mm256_set1_epi32(1);
                var low = mm256_set1_epi32(0xFFFF);
                var other = mm256_set1_epi32(t->Timelines);
                var turn = mm256_set1_epi32(back ? -1 : 0);
                int* duration = t->Duration, span = t->Span;
                for (; i + 8 <= count; i += 8)
                {
                    var x = mm256_loadu_si256(slots + i);
                    var y = mm256_loadu_si256(slots + i + 4);
                    var place = mm256_shuffle_ps(x, y, 0x88);
                    var flags = mm256_shuffle_ps(x, y, 0xDD);
                    var id = mm256_and_si256(place, low);
                    var dead = mm256_cmpeq_epi32(id, none);
                    var row = mm256_max_epi32(mm256_sub_epi32(id, one), none);
                    var length = mm256_i32gather_epi32(duration, row, 4);
                    var at = mm256_add_epi32(mm256_srli_epi32(place, 16), mm256_i32gather_epi32(now, row, 4));
                    at = mm256_min_epu32(at, mm256_sub_epi32(at, length));
                    if (back) at = mm256_sub_epi32(mm256_sub_epi32(length, one), at);
                    var half = mm256_xor_si256(mm256_srai_epi32(mm256_slli_epi32(flags, 23), 31), turn);
                    var start = mm256_add_epi32(mm256_i32gather_epi32(span, mm256_add_epi32(row, mm256_and_si256(half, other)), 4), at);
                    mm256_storeu_si256(to + n, mm256_permute4x64_epi64(start, 0xD8));
                    if (mm256_movemask_epi8(dead) == 0)
                    {
                        n += 8;
                        continue;
                    }
                    var from = to + n;
                    for (var j = 0; j < 8; j++)
                    {
                        to[n] = from[j];
                        n += slots[i + j].Timeline != 0 ? 1 : 0;
                    }
                }
            }
            for (; i < count; i++)
                if (slots[i].Timeline != 0) to[n++] = t->StartOf(slots + i, now, back, 0);
            return n;
        }

        internal static void Look(PackTables* t, int* now, bool back, global::Tl.Playback** slots, int* counts, ulong rows0, ulong rows1, int lanes, int skip, byte* window)
        {
            var most = 0;
            for (var e = 0; e < lanes; e++)
                if (((e < 64 ? rows0 : rows1) >> (e & 63) & 1) != 0 && counts[e] > most) most = counts[e];
            if (IsAvx2Supported) LookWide(t, now, back, slots, counts, rows0, rows1, lanes, skip, window, most + 7 & ~7);
            else LookPlain(t, now, back, slots, counts, rows0, rows1, lanes, skip, window, most);
        }

        [global::Unity.Burst.CompilerServices.SkipLocalsInit]
        static void LookWide(PackTables* t, int* now, bool back, global::Tl.Playback** slots, int* counts, ulong rows0, ulong rows1, int lanes, int skip, byte* window, int room)
        {
            if (IsAvx2Supported)
            {
                var starts = stackalloc int[8 * room + 8];
                var held = stackalloc int[8];
                var rows = stackalloc ushort[8 * Runs * Ahead];
                int record = t->Record(lanes), count = Ahead - skip;
                window += (long)skip * record;
                for (var e = 0; e < lanes; e += 8)
                {
                    var mask = (int)((e < 64 ? rows0 : rows1) >> (e & 63)) & 255;
                    if (mask == 0) continue;
                    for (var i = 0; i < 8; i++)
                        if ((mask >> i & 1) != 0) held[i] = Starts(t, now, back, slots[e + i], counts[e + i], starts + i * room);
                    for (var w = 0; w < t->Words; w++)
                    {
                        var word = t->Word + w;
                        var from = t->Rows + (long)w * t->SpanCells;
                        for (var i = 0; i < 8; i++)
                            if ((mask >> i & 1) != 0) Row(starts + i * room, held[i], from, word, rows + i * Runs * Ahead);
                        var runs = word->SumCount + (word->HasTop ? 1 : 0);
                        for (var s = 0; s < runs; s++)
                        {
                            var to = window + 2 * ((word->Slot + s) * lanes + e);
                            if (mask == 255) Turn(rows + s * Ahead, to, record, count, default, true);
                            else Turn(rows + s * Ahead, to, record, count, Lanes(mask), false);
                        }
                    }
                    for (var f = 0; f < t->Floats; f++)
                    {
                        var from = t->Lifts + (long)f * t->SpanCells;
                        for (var i = 0; i < 8; i++)
                            if ((mask >> i & 1) != 0) Row(starts + i * room, held[i], from, (float*)rows + i * Ahead);
                        Turn((float*)rows, window + 2 * t->Slots * lanes + 4 * (f * lanes + e), record, count, mm256_cvtepi16_epi32(Lanes(mask)));
                    }
                }
            }
        }

        static void Row(int* starts, int n, ushort* from, PackWordPlan* word, ushort* to)
        {
            if (!word->HasTop) Row<TopNone>(starts, n, from, word, to);
            else if (word->Top == global::Tl.PackTop.Most) Row<TopMost>(starts, n, from, word, to);
            else if (word->Top == global::Tl.PackTop.Any) Row<TopAny>(starts, n, from, word, to);
            else Row<TopLast>(starts, n, from, word, to);
        }

        static void Row<T>(int* starts, int n, ushort* from, PackWordPlan* word, ushort* to) where T : unmanaged, ITop
        {
            if (IsAvx2Supported)
            {
                var sums = mm256_set1_epi16((short)word->Sums);
                var rank = mm256_set1_epi16((short)word->Rank);
                var second = Down(word->Second);
                var third = Down(word->Third);
                var many = word->SumCount > 1;
                for (var i = 0; i < Ahead; i += 32)
                {
                    v256 a0 = default, b0 = default, c0 = default, k0 = default;
                    v256 a1 = default, b1 = default, c1 = default, k1 = default;
                    for (var k = 0; k < n; k++)
                    {
                        var at = from + starts[k] + i;
                        Add<T>(mm256_loadu_si256(at), sums, second, third, rank, many, ref a0, ref b0, ref c0, ref k0);
                        Add<T>(mm256_loadu_si256(at + 16), sums, second, third, rank, many, ref a1, ref b1, ref c1, ref k1);
                    }
                    v128 up = new v128(word->Second, 0, 0, 0), between = new v128(word->Third - word->Second, 0, 0, 0), key = new v128(word->Key, 0, 0, 0);
                    Close(a0, b0, c0, k0, up, between, key, word->SumCount, word->HasTop, to + i, Ahead);
                    Close(a1, b1, c1, k1, up, between, key, word->SumCount, word->HasTop, to + i + 16, Ahead);
                }
            }
        }

        static void Row(int* starts, int n, float* from, float* to)
        {
            if (IsAvx2Supported)
            {
                for (var i = 0; i < Ahead; i += 32)
                {
                    v256 a = mm256_set1_ps(-0f), b = a, c = a, d = a;
                    for (var k = 0; k < n; k++)
                    {
                        var at = from + starts[k] + i;
                        a = mm256_add_ps(a, mm256_loadu_ps(at));
                        b = mm256_add_ps(b, mm256_loadu_ps(at + 8));
                        c = mm256_add_ps(c, mm256_loadu_ps(at + 16));
                        d = mm256_add_ps(d, mm256_loadu_ps(at + 24));
                    }
                    mm256_storeu_ps(to + i, a);
                    mm256_storeu_ps(to + i + 8, b);
                    mm256_storeu_ps(to + i + 16, c);
                    mm256_storeu_ps(to + i + 24, d);
                }
            }
        }

        [MethodImpl(Inline)]
        static v128 Lanes(int mask)
        {
            if (IsAvx2Supported)
            {
                var bits = new v128((short)1, 2, 4, 8, 16, 32, 64, 128);
                return X86.Sse2.cmpeq_epi16(X86.Sse2.and_si128(X86.Sse2.set1_epi16((short)mask), bits), bits);
            }
            else return default;
        }

        [MethodImpl(Inline)]
        static void Turn(ushort* from, byte* to, int record, int count, v128 mask, bool whole)
        {
            if (IsAvx2Supported)
            {
                const int Next = Runs * Ahead;
                for (; count > 0; count -= 8, from += 8, to += 8 * (long)record)
                {
                    var a = mm256_inserti128_si256(mm256_castsi128_si256(X86.Sse2.loadu_si128(from)), X86.Sse2.loadu_si128(from + 4 * Next), 1);
                    var b = mm256_inserti128_si256(mm256_castsi128_si256(X86.Sse2.loadu_si128(from + Next)), X86.Sse2.loadu_si128(from + 5 * Next), 1);
                    var c = mm256_inserti128_si256(mm256_castsi128_si256(X86.Sse2.loadu_si128(from + 2 * Next)), X86.Sse2.loadu_si128(from + 6 * Next), 1);
                    var d = mm256_inserti128_si256(mm256_castsi128_si256(X86.Sse2.loadu_si128(from + 3 * Next)), X86.Sse2.loadu_si128(from + 7 * Next), 1);
                    var ab = mm256_unpacklo_epi16(a, b);
                    var ba = mm256_unpackhi_epi16(a, b);
                    var cd = mm256_unpacklo_epi16(c, d);
                    var dc = mm256_unpackhi_epi16(c, d);
                    Pair(mm256_unpacklo_epi32(ab, cd), to, record, count, mask, whole);
                    Pair(mm256_unpackhi_epi32(ab, cd), to + 2 * (long)record, record, count - 2, mask, whole);
                    Pair(mm256_unpacklo_epi32(ba, dc), to + 4 * (long)record, record, count - 4, mask, whole);
                    Pair(mm256_unpackhi_epi32(ba, dc), to + 6 * (long)record, record, count - 6, mask, whole);
                }
            }
        }

        [MethodImpl(Inline)]
        static void Pair(v256 x, byte* to, int record, int count, v128 mask, bool whole)
        {
            if (IsAvx2Supported)
            {
                var y = mm256_permute4x64_epi64(x, 0xD8);
                if (count > 0) X86.Sse2.storeu_si128(to, whole ? y.Lo128 : X86.Sse4_1.blendv_epi8(X86.Sse2.loadu_si128(to), y.Lo128, mask));
                to += record;
                if (count > 1) X86.Sse2.storeu_si128(to, whole ? y.Hi128 : X86.Sse4_1.blendv_epi8(X86.Sse2.loadu_si128(to), y.Hi128, mask));
            }
        }

        static void Turn(float* from, byte* to, int record, int count, v256 mask)
        {
            if (IsAvx2Supported)
            {
                for (; count > 0; count -= 8, from += 8, to += 8 * (long)record)
                {
                    v256 a = mm256_loadu_ps(from), b = mm256_loadu_ps(from + Ahead), c = mm256_loadu_ps(from + 2 * Ahead), d = mm256_loadu_ps(from + 3 * Ahead);
                    v256 e = mm256_loadu_ps(from + 4 * Ahead), f = mm256_loadu_ps(from + 5 * Ahead), g = mm256_loadu_ps(from + 6 * Ahead), h = mm256_loadu_ps(from + 7 * Ahead);
                    v256 ab = mm256_unpacklo_ps(a, b), ba = mm256_unpackhi_ps(a, b), cd = mm256_unpacklo_ps(c, d), dc = mm256_unpackhi_ps(c, d);
                    v256 ef = mm256_unpacklo_ps(e, f), fe = mm256_unpackhi_ps(e, f), gh = mm256_unpacklo_ps(g, h), hg = mm256_unpackhi_ps(g, h);
                    Pair(mm256_shuffle_ps(ab, cd, 0x44), mm256_shuffle_ps(ef, gh, 0x44), to, record, count, mask);
                    Pair(mm256_shuffle_ps(ab, cd, 0xEE), mm256_shuffle_ps(ef, gh, 0xEE), to + record, record, count - 1, mask);
                    Pair(mm256_shuffle_ps(ba, dc, 0x44), mm256_shuffle_ps(fe, hg, 0x44), to + 2 * (long)record, record, count - 2, mask);
                    Pair(mm256_shuffle_ps(ba, dc, 0xEE), mm256_shuffle_ps(fe, hg, 0xEE), to + 3 * (long)record, record, count - 3, mask);
                }
            }
        }

        [MethodImpl(Inline)]
        static void Pair(v256 x, v256 y, byte* to, int record, int count, v256 mask)
        {
            if (IsAvx2Supported)
            {
                if (count > 0) mm256_storeu_ps(to, mm256_blendv_ps(mm256_loadu_ps(to), mm256_permute2f128_ps(x, y, 0x20), mask));
                to += 4 * (long)record;
                if (count > 4) mm256_storeu_ps(to, mm256_blendv_ps(mm256_loadu_ps(to), mm256_permute2f128_ps(x, y, 0x31), mask));
            }
        }

        [global::Unity.Burst.CompilerServices.SkipLocalsInit]
        static void LookPlain(PackTables* t, int* now, bool back, global::Tl.Playback** slots, int* counts, ulong rows0, ulong rows1, int lanes, int skip, byte* window, int room)
        {
            var starts = stackalloc int[room + 1];
            var sums = stackalloc ushort[Runs * Ahead];
            var lifts = stackalloc float[Ahead];
            int record = t->Record(lanes), count = Ahead - skip;
            window += (long)skip * record;
            for (var e = 0; e < lanes; e++)
            {
                if (((e < 64 ? rows0 : rows1) >> (e & 63) & 1) == 0) continue;
                var n = Starts(t, now, back, slots[e], counts[e], starts);
                for (var w = 0; w < t->Words; w++)
                {
                    var word = t->Word + w;
                    var from = t->Rows + (long)w * t->SpanCells;
                    Clear(sums, Runs * Ahead);
                    for (var k = 0; k < n; k++) Add(from + starts[k], word, Ahead, sums, Ahead);
                    Close(sums, sums + Ahead, sums + 2 * Ahead, sums + 3 * Ahead, word, Ahead);
                    var to = window + 2 * (word->Slot * lanes + e);
                    for (var s = 0; s < word->SumCount; s++) Drop(sums + s * Ahead, to + 2 * s * lanes, record, count);
                    if (word->HasTop) Drop(sums + 3 * Ahead, to + 2 * word->SumCount * lanes, record, count);
                }
                for (var f = 0; f < t->Floats; f++)
                {
                    var from = t->Lifts + (long)f * t->SpanCells;
                    for (var i = 0; i < Ahead; i++) lifts[i] = -0f;
                    for (var k = 0; k < n; k++) Add(from + starts[k], lifts, Ahead);
                    var to = window + 2 * t->Slots * lanes + 4 * (f * lanes + e);
                    for (var i = 0; i < count; i++) *(float*)(to + (long)i * record) = lifts[i];
                }
            }
        }

        static void Add([NoAlias] float* from, [NoAlias] float* to, int count)
        {
            for (var i = 0; i < count; i++) to[i] += from[i];
        }

        [MethodImpl(Inline)]
        static void Drop([NoAlias] ushort* from, [NoAlias] byte* to, int record, int count)
        {
            for (var i = 0; i < count; i++) *(ushort*)(to + (long)i * record) = from[i];
        }

        [global::Unity.Burst.CompilerServices.SkipLocalsInit]
        internal static void Straight(PackTables* t, int* now, bool back, global::Tl.Playback** slots, int* counts, ulong rows0, ulong rows1, int lanes, byte* record)
        {
            var starts = stackalloc int[256 + 8];
            var lifts = (float*)(record + 2 * t->Slots * lanes);
            for (var e = 0; e < lanes; e++)
            {
                if (((e < 64 ? rows0 : rows1) >> (e & 63) & 1) == 0) continue;
                var n = Starts(t, now, back, slots[e], counts[e], starts);
                for (var w = 0; w < t->Words; w++)
                {
                    var word = t->Word + w;
                    var from = t->Rows + (long)w * t->SpanCells;
                    int a = 0, b = 0, c = 0, top = 0, rank = word->Rank;
                    for (var k = 0; k < n; k++)
                    {
                        int x = from[starts[k]];
                        if (word->Top == global::Tl.PackTop.Most) top = x > top ? x : top;
                        else if (word->Top == global::Tl.PackTop.Any) top |= x;
                        else top = (x & rank) >= (top & rank) ? x : top;
                        x &= word->Sums;
                        a += x;
                        b += x >> word->Second;
                        c += x >> word->Third;
                    }
                    var to = (ushort*)record + word->Slot * lanes + e;
                    if (word->SumCount > 0) to[0] = (ushort)(a - (b << word->Second));
                    if (word->SumCount > 1) to[lanes] = (ushort)(b - (c << word->Third - word->Second));
                    if (word->SumCount > 2) to[2 * lanes] = (ushort)c;
                    if (word->HasTop) to[word->SumCount * lanes] = (ushort)(top >> word->Key);
                }
                for (var f = 0; f < t->Floats; f++)
                {
                    var from = t->Lifts + (long)f * t->SpanCells;
                    var lift = -0f;
                    for (var k = 0; k < n; k++) lift += from[starts[k]];
                    lifts[f * lanes + e] = lift;
                }
            }
        }

        internal static void Gather(PackTables* t, ushort* frame, float* rise, byte* cells, int columns, int lanes, byte* record)
        {
            for (var w = 0; w < t->Words; w++)
            {
                var word = t->Word + w;
                var from = frame + (long)w * t->Cells;
                var to = (ushort*)record + word->Slot * lanes;
                if (IsAvx2Supported)
                {
                    if (!word->HasTop) Gather<TopNone>(cells, t->Wide, columns, lanes, word, from, to);
                    else if (word->Top == global::Tl.PackTop.Most) Gather<TopMost>(cells, t->Wide, columns, lanes, word, from, to);
                    else if (word->Top == global::Tl.PackTop.Any) Gather<TopAny>(cells, t->Wide, columns, lanes, word, from, to);
                    else Gather<TopLast>(cells, t->Wide, columns, lanes, word, from, to);
                }
                else GatherPlain(cells, t->Wide, columns, lanes, word, from, to);
            }
            for (var f = 0; f < t->Floats; f++) Gather(cells, t->Wide, columns, lanes, rise + (long)f * t->Cells, (float*)(record + 2 * t->Slots * lanes) + f * lanes);
        }

        [MethodImpl(Inline)]
        static ulong Four(ushort* frame, byte* cells, bool wide)
        {
            if (wide)
            {
                var far = (int*)cells;
                return frame[far[0]] | (ulong)frame[far[1]] << 16 | (ulong)frame[far[2]] << 32 | (ulong)frame[far[3]] << 48;
            }
            var at = *(ulong*)cells;
            return frame[(ushort)at] | (ulong)frame[(ushort)(at >> 16)] << 16 | (ulong)frame[(ushort)(at >> 32)] << 32 | (ulong)frame[at >> 48] << 48;
        }

        [MethodImpl(Inline)]
        static v256 Words(ushort* frame, byte* cells, bool wide)
        {
            var next = wide ? 16 : 8;
            return new v256(Four(frame, cells, wide), Four(frame, cells + next, wide), Four(frame, cells + 2 * next, wide), Four(frame, cells + 3 * next, wide));
        }

        [MethodImpl(Inline)]
        static ulong Two(byte* table, int size, uint lanes) => *(uint*)(table + (long)(lanes & 0xFFFF) * size) | (ulong)*(uint*)(table + (long)(lanes >> 16) * size) << 32;

        [MethodImpl(Inline)]
        static v256 Eight(byte* table, v128 lanes) => new v256(Two(table, 4, lanes.UInt0), Two(table, 4, lanes.UInt1), Two(table, 4, lanes.UInt2), Two(table, 4, lanes.UInt3));

        static void Gather<T>(byte* cells, bool wide, int columns, int lanes, PackWordPlan* word, ushort* frame, ushort* to) where T : unmanaged, ITop
        {
            if (IsAvx2Supported)
            {
                var sums = mm256_set1_epi16((short)word->Sums);
                var rank = mm256_set1_epi16((short)word->Rank);
                var second = Down(word->Second);
                var third = Down(word->Third);
                v128 up = new v128(word->Second, 0, 0, 0), between = new v128(word->Third - word->Second, 0, 0, 0), key = new v128(word->Key, 0, 0, 0);
                int parts = word->SumCount, size = wide ? 4 : 2, i = 0;
                bool many = parts > 1, top = word->HasTop;
                for (; i + 32 <= lanes; i += 32)
                {
                    v256 a0 = default, b0 = default, c0 = default, k0 = default;
                    v256 a1 = default, b1 = default, c1 = default, k1 = default;
                    var p = cells + i * size;
                    for (var k = 0; k < columns; k++, p += lanes * size)
                    {
                        Add<T>(Words(frame, p, wide), sums, second, third, rank, many, ref a0, ref b0, ref c0, ref k0);
                        Add<T>(Words(frame, p + 16 * size, wide), sums, second, third, rank, many, ref a1, ref b1, ref c1, ref k1);
                    }
                    Close(a0, b0, c0, k0, up, between, key, parts, top, to + i, lanes);
                    Close(a1, b1, c1, k1, up, between, key, parts, top, to + i + 16, lanes);
                }
                for (; i < lanes; i += 16)
                {
                    v256 a = default, b = default, c = default, best = default;
                    var p = cells + i * size;
                    for (var k = 0; k < columns; k++, p += lanes * size) Add<T>(Words(frame, p, wide), sums, second, third, rank, many, ref a, ref b, ref c, ref best);
                    Close(a, b, c, best, up, between, key, parts, top, to + i, lanes);
                }
            }
        }

        [global::Unity.Burst.CompilerServices.SkipLocalsInit]
        static void GatherPlain(byte* cells, bool wide, int columns, int lanes, PackWordPlan* word, ushort* frame, ushort* to)
        {
            var sums = stackalloc ushort[Runs * Most];
            var next = stackalloc ushort[Most];
            Clear(sums, Runs * Most);
            for (var k = 0; k < columns; k++)
            {
                if (wide)
                    for (var i = 0; i < lanes; i++) next[i] = frame[((int*)cells)[k * lanes + i]];
                else
                    for (var i = 0; i < lanes; i++) next[i] = frame[((ushort*)cells)[k * lanes + i]];
                Add(next, word, lanes, sums, Most);
            }
            Close(sums, sums + Most, sums + 2 * Most, sums + 3 * Most, word, lanes);
            for (var s = 0; s < word->SumCount; s++) Drop(sums + s * Most, (byte*)(to + s * lanes), 2, lanes);
            if (word->HasTop) Drop(sums + 3 * Most, (byte*)(to + word->SumCount * lanes), 2, lanes);
        }

        [MethodImpl(Inline)]
        static v256 Far(float* rise, int* cells) => new v256(rise[cells[0]], rise[cells[1]], rise[cells[2]], rise[cells[3]], rise[cells[4]], rise[cells[5]], rise[cells[6]], rise[cells[7]]);

        static void Gather(byte* cells, bool wide, int columns, int lanes, float* rise, float* to)
        {
            if (IsAvx2Supported)
            {
                var size = wide ? 4 : 2;
                for (var i = 0; i < lanes; i += 16)
                {
                    v256 a = mm256_set1_ps(-0f), b = a;
                    var p = cells + i * size;
                    for (var k = 0; k < columns; k++, p += lanes * size)
                    {
                        a = mm256_add_ps(a, wide ? Far(rise, (int*)p) : Eight((byte*)rise, X86.Sse2.loadu_si128(p)));
                        b = mm256_add_ps(b, wide ? Far(rise, (int*)p + 8) : Eight((byte*)rise, X86.Sse2.loadu_si128(p + 16)));
                    }
                    mm256_storeu_ps(to + i, a);
                    mm256_storeu_ps(to + i + 8, b);
                }
            }
            else
            {
                for (var i = 0; i < lanes; i++) to[i] = -0f;
                for (var k = 0; k < columns; k++)
                    if (wide)
                        for (var i = 0; i < lanes; i++) to[i] += rise[((int*)cells)[k * lanes + i]];
                    else
                        for (var i = 0; i < lanes; i++) to[i] += rise[((ushort*)cells)[k * lanes + i]];
            }
        }

        internal static void Spread(PackTables* t, int* now, byte* used, bool back, ushort* frame, float* rise)
        {
            for (var v = 0; v < 2 * t->Timelines; v++)
            {
                var first = t->First[v];
                if (used[v] == 0 || first == 0) continue;
                var line = v < t->Timelines ? v : v - t->Timelines;
                int duration = t->Duration[line], at = now[line], left = duration - at;
                var from = t->Span[v >= t->Timelines != back ? line + t->Timelines : line];
                for (var w = 0; w < t->Words; w++)
                {
                    ushort* x = t->Rows + (long)w * t->SpanCells + from, y = frame + (long)w * t->Cells + first;
                    if (back)
                    {
                        Flip(x, y, left);
                        Flip(x + left, y + left, at);
                    }
                    else
                    {
                        Copy(x + at, y, left);
                        Copy(x, y + left, at);
                    }
                }
                for (var f = 0; f < t->Floats; f++)
                {
                    float* x = t->Lifts + (long)f * t->SpanCells + from, y = rise + (long)f * t->Cells + first;
                    if (back)
                    {
                        Flip(x, y, left);
                        Flip(x + left, y + left, at);
                    }
                    else
                    {
                        Copy((ushort*)(x + at), (ushort*)y, 2 * left);
                        Copy((ushort*)x, (ushort*)(y + left), 2 * at);
                    }
                }
            }
        }

        static void Copy([NoAlias] ushort* from, [NoAlias] ushort* to, int count)
        {
            var i = 0;
            if (IsAvx2Supported)
            {
                for (; i + 16 <= count; i += 16) mm256_storeu_si256(to + i, mm256_loadu_si256(from + i));
                if (i < count && count >= 16)
                {
                    mm256_storeu_si256(to + count - 16, mm256_loadu_si256(from + count - 16));
                    return;
                }
            }
            for (; i < count; i++) to[i] = from[i];
        }

        static void Flip([NoAlias] ushort* from, [NoAlias] ushort* to, int count)
        {
            var i = 0;
            if (IsAvx2Supported)
            {
                for (; i + 16 <= count; i += 16) mm256_storeu_si256(to + i, Flipped(from + count - 16 - i));
                if (i < count && count >= 16)
                {
                    mm256_storeu_si256(to + count - 16, Flipped(from));
                    return;
                }
            }
            for (; i < count; i++) to[i] = from[count - 1 - i];
        }

        [MethodImpl(Inline)]
        static v256 Flipped(ushort* from)
        {
            if (IsAvx2Supported)
            {
                var order = new v256(0x0D0C0F0E, 0x09080B0A, 0x05040706, 0x01000302, 0x0D0C0F0E, 0x09080B0A, 0x05040706, 0x01000302);
                return mm256_permute4x64_epi64(mm256_shuffle_epi8(mm256_loadu_si256(from), order), 0x4E);
            }
            else return default;
        }

        static void Flip([NoAlias] float* from, [NoAlias] float* to, int count)
        {
            for (var i = 0; i < count; i++) to[i] = from[count - 1 - i];
        }

        internal static v128 Marks(PackTables* t, int kind, byte* record, int lanes)
        {
            var k = t->Kind + kind;
            return Hits((ushort*)record, k->Mark, k->Marks, 0xFFFF, lanes);
        }

        internal static v128 Flag(PackTables* t, int bit, byte* record, int lanes)
        {
            if (t->FlagSlot < 0) return default;
            var slot = (byte)t->FlagSlot;
            return Hits((ushort*)record, &slot, 1, (ushort)(1 << bit), lanes);
        }

        [global::Unity.Burst.CompilerServices.SkipLocalsInit]
        static v128 Hits(ushort* words, byte* refs, int count, ushort bits, int lanes)
        {
            ulong low = 0, high = 0;
            if (IsAvx2Supported)
            {
                var only = mm256_set1_epi16((short)bits);
                for (var i = 0; i < lanes; i += 32)
                {
                    var x = Empty(words + i, refs, count, only, lanes);
                    var y = i + 16 < lanes ? Empty(words + i + 16, refs, count, only, lanes) : mm256_set1_epi32(-1);
                    var hits = (ulong)~(uint)mm256_movemask_epi8(mm256_permute4x64_epi64(mm256_packs_epi16(x, y), 0xD8));
                    if (i < 64) low |= hits << i;
                    else high |= hits << (i - 64);
                }
            }
            else
            {
                var any = stackalloc ushort[Most];
                var on = stackalloc byte[Most];
                Clear(any, lanes);
                for (var r = 0; r < count; r++) Join(words + refs[r] * lanes, any, lanes);
                for (var i = 0; i < lanes; i++) on[i] = (byte)((any[i] & bits) != 0 ? 1 : 0);
                for (var i = 0; i < lanes; i += 8)
                {
                    var hits = *(ulong*)(on + i) * 0x0102040810204080ul >> 56;
                    if (i < 64) low |= hits << i;
                    else high |= hits << (i - 64);
                }
            }
            return new v128(low, high);
        }

        [MethodImpl(Inline)]
        static v256 Empty(ushort* words, byte* refs, int count, v256 only, int lanes)
        {
            if (IsAvx2Supported)
            {
                var any = default(v256);
                for (var r = 0; r < count; r++) any = mm256_or_si256(any, mm256_loadu_si256(words + refs[r] * lanes));
                return mm256_cmpeq_epi16(mm256_and_si256(any, only), default);
            }
            else return default;
        }

        static void Join([NoAlias] ushort* from, [NoAlias] ushort* to, int count)
        {
            for (var i = 0; i < count; i++) to[i] |= from[i];
        }

        internal static void Read(PackTables* t, int kind, bool back, byte* record, int lanes, v128 rows, byte* into)
        {
            var k = t->Kind + kind;
            var f = t->Fields + k->First;
            var turned = back && !t->Mixed;
            if (k->Count == 1 && f->Size == k->Bytes)
            {
                if (f->Op != global::Tl.PackOp.Table)
                {
                    if (f->Size == 4)
                    {
                        Lane(t, f, turned, record, lanes, (int*)into);
                        return;
                    }
                }
                else if (f->Size == 4 || f->Size == 8)
                {
                    Pick((ushort*)record + f->Ref[0] * lanes, f->Table + (turned ? f->Back : 0), f->Size, lanes, rows, into);
                    return;
                }
            }
            ReadParts(t, k, turned, record, lanes, rows, into);
        }

        [global::Unity.Burst.CompilerServices.SkipLocalsInit]
        static void ReadParts(PackTables* t, PackKindPlan* k, bool turned, byte* record, int lanes, v128 rows, byte* into)
        {
            var room = stackalloc int[Most];
            var f = t->Fields + k->First;
            var covered = 0;
            for (var i = 0; i < k->Count; i++) covered += f[i].Size;
            if (covered < k->Bytes) UnsafeUtility.MemClear(into, (long)lanes * k->Bytes);
            for (var i = 0; i < k->Count; i++, f++)
            {
                if (f->Op == global::Tl.PackOp.Table)
                {
                    Pick((ushort*)record + f->Ref[0] * lanes, f->Table + (turned ? f->Back : 0), f->Size, rows, into + f->At, k->Bytes);
                    continue;
                }
                var from = room;
                if (f->Op == global::Tl.PackOp.Float) from = (int*)(record + 2 * t->Slots * lanes) + f->Lane * lanes;
                else Lane(t, f, turned, record, lanes, room);
                Put(from, f->Size, lanes, rows, into + f->At, k->Bytes);
            }
        }

        static void Lane(PackTables* t, PackFieldPlan* f, bool turned, byte* record, int lanes, int* to)
        {
            if (f->Op == global::Tl.PackOp.Float)
            {
                Copy((ushort*)((int*)(record + 2 * t->Slots * lanes) + f->Lane * lanes), (ushort*)to, 2 * lanes);
                return;
            }
            var words = (ushort*)record;
            var minus = turned && f->Flip ? ~f->Minus : f->Minus;
            var scaled = f->Op == global::Tl.PackOp.Scaled;
            var scale = f->Scale;
            if (IsAvx2Supported)
            {
                var by = mm256_set1_ps(scale);
                if (f->Count == 1 && f->Up[0] == 0 && (minus & 1) == 0)
                {
                    words += f->Ref[0] * lanes;
                    if (scaled)
                        for (var i = 0; i < lanes; i += 8) mm256_storeu_ps(to + i, mm256_mul_ps(mm256_cvtepi32_ps(mm256_cvtepu16_epi32(X86.Sse2.loadu_si128(words + i))), by));
                    else
                        for (var i = 0; i < lanes; i += 8) mm256_storeu_si256(to + i, mm256_cvtepu16_epi32(X86.Sse2.loadu_si128(words + i)));
                    return;
                }
                for (var i = 0; i < lanes; i += 8)
                {
                    var sum = default(v256);
                    for (var r = 0; r < f->Count; r++)
                    {
                        var x = mm256_sll_epi32(mm256_cvtepu16_epi32(X86.Sse2.loadu_si128(words + f->Ref[r] * lanes + i)), new v128(f->Up[r], 0, 0, 0));
                        sum = (minus >> r & 1) == 0 ? mm256_add_epi32(sum, x) : mm256_sub_epi32(sum, x);
                    }
                    mm256_storeu_si256(to + i, scaled ? mm256_mul_ps(mm256_cvtepi32_ps(sum), by) : sum);
                }
            }
            else
            {
                for (var i = 0; i < lanes; i++) to[i] = 0;
                for (var r = 0; r < f->Count; r++) Add(words + f->Ref[r] * lanes, f->Up[r], (minus >> r & 1) != 0, to, lanes);
                if (scaled)
                    for (var i = 0; i < lanes; i++) ((float*)to)[i] = to[i] * scale;
            }
        }

        static void Add([NoAlias] ushort* from, int up, bool minus, [NoAlias] int* to, int count)
        {
            if (minus)
                for (var i = 0; i < count; i++) to[i] -= from[i] << up;
            else
                for (var i = 0; i < count; i++) to[i] += from[i] << up;
        }

        [MethodImpl(Inline)]
        static void Wide([NoAlias] long* table, ulong lanes, [NoAlias] long* to)
        {
            to[0] = table[(ushort)lanes];
            to[1] = table[(ushort)(lanes >> 16)];
            to[2] = table[(ushort)(lanes >> 32)];
            to[3] = table[lanes >> 48];
        }

        static void Pick(ushort* lane, byte* table, int size, int lanes, v128 rows, byte* to)
        {
            if (IsAvx2Supported)
            {
                for (var i = 0; i < lanes; i += 8)
                {
                    var at = X86.Sse2.and_si128(X86.Sse2.loadu_si128(lane + i), Lanes((int)((i < 64 ? rows.ULong0 : rows.ULong1) >> (i & 63)) & 255));
                    if (size == 4)
                    {
                        mm256_storeu_si256(to + 4 * i, Eight(table, at));
                        continue;
                    }
                    Wide((long*)table, at.ULong0, (long*)to + i);
                    Wide((long*)table, at.ULong1, (long*)to + i + 4);
                }
            }
            else Pick(lane, table, size, rows, to, size);
        }

        static void Pick(ushort* lane, byte* table, int size, v128 rows, byte* to, int stride)
        {
            for (var half = 0; half < 128; half += 64)
                for (var bits = half == 0 ? rows.ULong0 : rows.ULong1; bits != 0; bits &= bits - 1)
                {
                    var i = half + math.tzcnt(bits);
                    byte* from = table + (long)lane[i] * size, at = to + (long)i * stride;
                    if (size == 4) *(int*)at = *(int*)from;
                    else if (size == 8) *(long*)at = *(long*)from;
                    else
                    {
                        var b = 0;
                        for (; b + 4 <= size; b += 4) *(int*)(at + b) = *(int*)(from + b);
                        for (; b < size; b++) at[b] = from[b];
                    }
                }
        }

        static void Put([NoAlias] int* from, int size, int lanes, v128 rows, [NoAlias] byte* to, int stride)
        {
            if (size == 4 && 2 * (math.countbits(rows.ULong0) + math.countbits(rows.ULong1)) > lanes)
            {
                for (var i = 0; i < lanes; i++) *(int*)(to + (long)i * stride) = from[i];
                return;
            }
            for (var half = 0; half < 128; half += 64)
                for (var bits = half == 0 ? rows.ULong0 : rows.ULong1; bits != 0; bits &= bits - 1)
                {
                    var i = half + math.tzcnt(bits);
                    var at = to + (long)i * stride;
                    if (size == 4) *(int*)at = from[i];
                    else if (size == 2) *(short*)at = (short)from[i];
                    else *at = (byte)from[i];
                }
        }

        internal static void Mask(v128 rows, int count, int* on)
        {
            for (var i = 0; i < count; i += 8)
            {
                var bits = (int)((i < 64 ? rows.ULong0 : rows.ULong1) >> (i & 63)) & 255;
                if (IsAvx2Supported) mm256_storeu_si256(on + i, mm256_cvtepi16_epi32(Lanes(bits)));
                else
                    for (var j = 0; j < 8; j++) on[i + j] = -(bits >> j & 1);
            }
        }
    }
}
