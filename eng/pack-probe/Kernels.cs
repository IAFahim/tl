using System.Runtime.CompilerServices;
using KindPure;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections.LowLevel.Unsafe;
using static Unity.Burst.Intrinsics.X86.Avx;
using static Unity.Burst.Intrinsics.X86.Avx2;

namespace PackProbe
{
    public unsafe struct Columns
    {
        public Motion* Motion;
        public WalkStat* WalkStat;
        public JumpPower* JumpPower;
        public Stamina* Stamina;
        public Health* Health;
    }

    public static unsafe class Kernels
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static v256 Max(v256 a, v256 b) => mm256_max_epu16(a, b);

        public static void Gather(ushort* cells, int lanes, int columns, in Tables t, ushort* o)
        {
            if (!IsAvx2Supported) return;
            var frame = (int*)t.Frame;
            var before = (int*)(t.Frame - 1);
            var even = mm256_set1_epi32(0xFFFF);
            var sums = mm256_set1_epi16((short)t.Sums);
            var second = new v128(t.Second, 0, 0, 0);
            var third = new v128(t.Third, 0, 0, 0);
            var between = new v128(t.Third - t.Second, 0, 0, 0);
            var key = new v128(t.Key, 0, 0, 0);
            for (var i = 0; i < lanes; i += 16)
            {
                v256 a = default, b = default, c = default, best = default;
                var p = cells + i;
                for (var k = 0; k < columns; k++, p += lanes)
                {
                    var at = mm256_loadu_si256(p);
                    var x = mm256_blend_epi16(mm256_i32gather_epi32(frame, mm256_and_si256(at, even), 2), mm256_i32gather_epi32(before, mm256_srli_epi32(at, 16), 2), 0xAA);
                    best = Max(best, x);
                    x = mm256_and_si256(x, sums);
                    a = mm256_add_epi16(a, x);
                    b = mm256_add_epi16(b, mm256_srl_epi16(x, second));
                    c = mm256_add_epi16(c, mm256_srl_epi16(x, third));
                }
                mm256_storeu_si256(o + i, mm256_sub_epi16(a, mm256_sll_epi16(b, second)));
                mm256_storeu_si256(o + 128 + i, mm256_sub_epi16(b, mm256_sll_epi16(c, between)));
                mm256_storeu_si256(o + 256 + i, c);
                mm256_storeu_si256(o + 384 + i, mm256_srl_epi16(best, key));
            }
        }

        public static void Insert(ushort* cells, int lanes, int columns, in Tables t, ushort* o)
        {
            if (!IsAvx2Supported) return;
            var f = t.Frame;
            var sums = mm256_set1_epi16((short)t.Sums);
            var second = new v128(t.Second, 0, 0, 0);
            var third = new v128(t.Third, 0, 0, 0);
            var between = new v128(t.Third - t.Second, 0, 0, 0);
            var key = new v128(t.Key, 0, 0, 0);
            for (var i = 0; i < lanes; i += 16)
            {
                v256 a = default, b = default, c = default, best = default;
                var p = cells + i;
                for (var k = 0; k < columns; k++, p += lanes)
                {
                    var x = new v256(f[p[0]], f[p[1]], f[p[2]], f[p[3]], f[p[4]], f[p[5]], f[p[6]], f[p[7]], f[p[8]], f[p[9]], f[p[10]], f[p[11]], f[p[12]], f[p[13]], f[p[14]], f[p[15]]);
                    best = Max(best, x);
                    x = mm256_and_si256(x, sums);
                    a = mm256_add_epi16(a, x);
                    b = mm256_add_epi16(b, mm256_srl_epi16(x, second));
                    c = mm256_add_epi16(c, mm256_srl_epi16(x, third));
                }
                mm256_storeu_si256(o + i, mm256_sub_epi16(a, mm256_sll_epi16(b, second)));
                mm256_storeu_si256(o + 128 + i, mm256_sub_epi16(b, mm256_sll_epi16(c, between)));
                mm256_storeu_si256(o + 256 + i, c);
                mm256_storeu_si256(o + 384 + i, mm256_srl_epi16(best, key));
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static void Spread(ulong* totals, int count, ushort* o)
        {
            for (var e = 0; e < count; e++)
            {
                var x = totals[e];
                o[e] = (ushort)x;
                o[128 + e] = (ushort)(x >> 16);
                o[256 + e] = (ushort)(x >> 32);
                o[384 + e] = (ushort)(x >> 48);
            }
        }

        [Unity.Burst.CompilerServices.SkipLocalsInit]
        public static void RowsOfCells(ushort* cells, int lanes, int columns, int count, in Tables t, ulong* frame, ushort* o)
        {
            if (!X86.Sse4_1.IsSse41Supported) return;
            var totals = stackalloc ulong[128];
            for (var e = 0; e < count; e++)
            {
                v128 sum = default, best = default;
                for (var k = 0; k < columns; k++)
                {
                    var x = X86.Sse2.cvtsi64x_si128((long)frame[cells[k * lanes + e]]);
                    sum = X86.Sse2.add_epi16(sum, x);
                    best = X86.Sse4_1.max_epu16(best, x);
                }
                totals[e] = X86.Sse4_1.blend_epi16(sum, best, 0x08).ULong0;
            }
            Spread(totals, count, o);
        }

        [Unity.Burst.CompilerServices.SkipLocalsInit]
        public static void RowsOfSlots(Tl.Playback** slots, int* lengths, int count, ushort clock, in Tables t, ushort* o)
        {
            if (!X86.Sse4_1.IsSse41Supported) return;
            var totals = stackalloc ulong[128];
            for (var e = 0; e < count; e++)
            {
                v128 sum = default, best = default;
                var s = slots[e];
                for (var k = 0; k < lengths[e]; k++)
                {
                    if (s[k].Timeline == 0) continue;
                    var x = X86.Sse2.cvtsi64x_si128((long)t.Rows[t.Base[s[k].Timeline - 1] + (ushort)(s[k].Tick + clock)]);
                    sum = X86.Sse2.add_epi16(sum, x);
                    best = X86.Sse4_1.max_epu16(best, x);
                }
                totals[e] = X86.Sse4_1.blend_epi16(sum, best, 0x08).ULong0;
            }
            Spread(totals, count, o);
        }

        public static void Ahead(int* starts, int columns, in Tables t, ushort* row)
        {
            if (!IsAvx2Supported) return;
            var words = t.Words;
            var sums = mm256_set1_epi16((short)t.Sums);
            var second = new v128(t.Second, 0, 0, 0);
            var third = new v128(t.Third, 0, 0, 0);
            var between = new v128(t.Third - t.Second, 0, 0, 0);
            var key = new v128(t.Key, 0, 0, 0);
            for (var i = 0; i < 64; i += 16)
            {
                v256 a = default, b = default, c = default, best = default;
                for (var k = 0; k < columns; k++)
                {
                    var x = mm256_loadu_si256(words + starts[k] + i);
                    best = Max(best, x);
                    x = mm256_and_si256(x, sums);
                    a = mm256_add_epi16(a, x);
                    b = mm256_add_epi16(b, mm256_srl_epi16(x, second));
                    c = mm256_add_epi16(c, mm256_srl_epi16(x, third));
                }
                mm256_storeu_si256(row + i, mm256_sub_epi16(a, mm256_sll_epi16(b, second)));
                mm256_storeu_si256(row + 64 + i, mm256_sub_epi16(b, mm256_sll_epi16(c, between)));
                mm256_storeu_si256(row + 128 + i, c);
                mm256_storeu_si256(row + 192 + i, mm256_srl_epi16(best, key));
            }
        }

        public static void AheadTwo(int* starts, int columns, in Tables t, ushort* row)
        {
            if (!IsAvx2Supported) return;
            var words = t.Words;
            var sums = mm256_set1_epi16((short)t.Sums);
            var second = new v128(t.Second, 0, 0, 0);
            var third = new v128(t.Third, 0, 0, 0);
            var between = new v128(t.Third - t.Second, 0, 0, 0);
            var key = new v128(t.Key, 0, 0, 0);
            for (var i = 0; i < 64; i += 32)
            {
                v256 a = default, b = default, c = default, best = default;
                v256 a1 = default, b1 = default, c1 = default, best1 = default;
                for (var k = 0; k < columns; k++)
                {
                    var x = mm256_loadu_si256(words + starts[k] + i);
                    var y = mm256_loadu_si256(words + starts[k] + i + 16);
                    best = Max(best, x);
                    best1 = Max(best1, y);
                    x = mm256_and_si256(x, sums);
                    y = mm256_and_si256(y, sums);
                    a = mm256_add_epi16(a, x);
                    a1 = mm256_add_epi16(a1, y);
                    b = mm256_add_epi16(b, mm256_srl_epi16(x, second));
                    b1 = mm256_add_epi16(b1, mm256_srl_epi16(y, second));
                    c = mm256_add_epi16(c, mm256_srl_epi16(x, third));
                    c1 = mm256_add_epi16(c1, mm256_srl_epi16(y, third));
                }
                mm256_storeu_si256(row + i, mm256_sub_epi16(a, mm256_sll_epi16(b, second)));
                mm256_storeu_si256(row + i + 16, mm256_sub_epi16(a1, mm256_sll_epi16(b1, second)));
                mm256_storeu_si256(row + 64 + i, mm256_sub_epi16(b, mm256_sll_epi16(c, between)));
                mm256_storeu_si256(row + 64 + i + 16, mm256_sub_epi16(b1, mm256_sll_epi16(c1, between)));
                mm256_storeu_si256(row + 128 + i, c);
                mm256_storeu_si256(row + 128 + i + 16, c1);
                mm256_storeu_si256(row + 192 + i, mm256_srl_epi16(best, key));
                mm256_storeu_si256(row + 192 + i + 16, mm256_srl_epi16(best1, key));
            }
        }

        [Unity.Burst.CompilerServices.SkipLocalsInit]
        public static void AheadPlain(int* starts, int columns, in Tables t, [NoAlias] ushort* row)
        {
            var a = stackalloc ushort[64];
            var b = stackalloc ushort[64];
            var c = stackalloc ushort[64];
            var best = stackalloc ushort[64];
            UnsafeUtility.MemClear(a, 128);
            UnsafeUtility.MemClear(b, 128);
            UnsafeUtility.MemClear(c, 128);
            UnsafeUtility.MemClear(best, 128);
            int second = t.Second, third = t.Third, key = t.Key;
            var sums = t.Sums;
            for (var k = 0; k < columns; k++)
            {
                var from = t.Words + starts[k];
                for (var i = 0; i < 64; i++)
                {
                    var x = from[i];
                    best[i] = best[i] > x ? best[i] : x;
                    x &= sums;
                    a[i] += x;
                    b[i] += (ushort)(x >> second);
                    c[i] += (ushort)(x >> third);
                }
            }
            for (var i = 0; i < 64; i++)
            {
                row[i] = (ushort)(a[i] - (b[i] << second));
                row[64 + i] = (ushort)(b[i] - (c[i] << third - second));
                row[128 + i] = c[i];
                row[192 + i] = (ushort)(best[i] >> key);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Turn(ushort* from, ushort** to, int lane)
        {
            if (!IsAvx2Supported) return;
            const int Row = 256;
            var a = mm256_inserti128_si256(mm256_castsi128_si256(X86.Sse2.loadu_si128(from)), X86.Sse2.loadu_si128(from + 4 * Row), 1);
            var b = mm256_inserti128_si256(mm256_castsi128_si256(X86.Sse2.loadu_si128(from + Row)), X86.Sse2.loadu_si128(from + 5 * Row), 1);
            var c = mm256_inserti128_si256(mm256_castsi128_si256(X86.Sse2.loadu_si128(from + 2 * Row)), X86.Sse2.loadu_si128(from + 6 * Row), 1);
            var d = mm256_inserti128_si256(mm256_castsi128_si256(X86.Sse2.loadu_si128(from + 3 * Row)), X86.Sse2.loadu_si128(from + 7 * Row), 1);
            var ab = mm256_unpacklo_epi16(a, b);
            var ba = mm256_unpackhi_epi16(a, b);
            var cd = mm256_unpacklo_epi16(c, d);
            var dc = mm256_unpackhi_epi16(c, d);
            Pair(mm256_unpacklo_epi32(ab, cd), to[0] + lane, to[1] + lane);
            Pair(mm256_unpackhi_epi32(ab, cd), to[2] + lane, to[3] + lane);
            Pair(mm256_unpacklo_epi32(ba, dc), to[4] + lane, to[5] + lane);
            Pair(mm256_unpackhi_epi32(ba, dc), to[6] + lane, to[7] + lane);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static void Pair(v256 x, ushort* first, ushort* second)
        {
            if (!IsAvx2Supported) return;
            var y = mm256_permute4x64_epi64(x, 0xD8);
            X86.Sse2.storeu_si128(first, y.Lo128);
            X86.Sse2.storeu_si128(second, y.Hi128);
        }

        public static void Apply(ushort* lift, ushort* damage, ushort* stat, ushort* key, int count, in Tables t, in Columns to)
        {
            if (!IsAvx2Supported) return;
            var idle = mm256_set1_ps(-0f);
            var speeds = mm256_loadu_ps(t.Speeds);
            var none = default(v256);
            var motion = (float*)to.Motion;
            var i = 0;
            for (; i + 8 <= count; i += 8)
            {
                var has = mm256_cvtepu16_epi32(X86.Sse2.loadu_si128(lift + i));
                var dy = mm256_blendv_ps(mm256_mul_ps(mm256_cvtepi32_ps(has), mm256_loadu_ps((float*)to.JumpPower + i)), idle, mm256_cmpeq_epi32(has, none));
                var rank = mm256_cvtepu16_epi32(X86.Sse2.loadu_si128(key + i));
                var dx = mm256_blendv_ps(mm256_mul_ps(mm256_permutevar8x32_ps(speeds, rank), mm256_loadu_ps((float*)to.WalkStat + i)), idle, mm256_cmpeq_epi32(rank, none));
                var low = mm256_unpacklo_ps(dx, dy);
                var high = mm256_unpackhi_ps(dx, dy);
                mm256_storeu_ps(motion + 2 * i, mm256_add_ps(mm256_loadu_ps(motion + 2 * i), mm256_permute2f128_ps(low, high, 0x20)));
                mm256_storeu_ps(motion + 2 * i + 8, mm256_add_ps(mm256_loadu_ps(motion + 2 * i + 8), mm256_permute2f128_ps(low, high, 0x31)));
                mm256_storeu_si256((int*)to.Health + i, mm256_sub_epi32(mm256_loadu_si256((int*)to.Health + i), mm256_cvtepu16_epi32(X86.Sse2.loadu_si128(damage + i))));
                mm256_storeu_si256((int*)to.Stamina + i, mm256_add_epi32(mm256_loadu_si256((int*)to.Stamina + i), mm256_cvtepu16_epi32(X86.Sse2.loadu_si128(stat + i))));
            }
            for (; i < count; i++)
            {
                if (lift[i] != 0) KindPure.Lift.Apply(lift[i], in to.JumpPower[i], ref to.Motion[i]);
                if (key[i] != 0) Locomotion.Apply(new Speed { Value = t.Speeds[key[i]] }, in to.WalkStat[i], ref to.Motion[i]);
                if (damage[i] != 0) KindPure.Damage.Apply(damage[i], ref to.Health[i]);
                if (stat[i] != 0) StatChange.Apply(stat[i], ref to.Stamina[i]);
            }
        }

        public static void ApplyUser([NoAlias] ushort* lift, [NoAlias] ushort* damage, [NoAlias] ushort* stat, [NoAlias] ushort* key, int count, in Tables t, [NoAlias] Motion* motion, [NoAlias] WalkStat* walk, [NoAlias] JumpPower* power, [NoAlias] Stamina* stamina, [NoAlias] Health* health)
        {
            for (var i = 0; i < count; i++)
            {
                var total = (float)lift[i];
                var next = motion[i];
                KindPure.Lift.Apply(in total, in power[i], ref next);
                motion[i] = lift[i] != 0 ? next : motion[i];
            }
            var speeds = stackalloc Speed[128];
            for (var i = 0; i < count; i++) speeds[i] = new Speed { Value = t.Speeds[key[i]], Priority = (byte)key[i] };
            for (var i = 0; i < count; i++)
            {
                var next = motion[i];
                Locomotion.Apply(in speeds[i], in walk[i], ref next);
                motion[i] = key[i] != 0 ? next : motion[i];
            }
            for (var i = 0; i < count; i++)
            {
                var total = (int)damage[i];
                var next = health[i];
                KindPure.Damage.Apply(in total, ref next);
                health[i] = damage[i] != 0 ? next : health[i];
            }
            for (var i = 0; i < count; i++)
            {
                var total = (int)stat[i];
                var next = stamina[i];
                StatChange.Apply(in total, ref next);
                stamina[i] = stat[i] != 0 ? next : stamina[i];
            }
        }
    }
}
