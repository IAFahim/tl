using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace SimdColumns;

public static unsafe class Plain
{
    const MethodImplOptions Hot = MethodImplOptions.AggressiveOptimization;

    [MethodImpl(Hot)]
    static void MoveFloats(float* position, float* velocity, long count, float dt)
    {
        if (Vector512.IsHardwareAccelerated)
        {
            var d = Vector512.Create(dt);
            for (long i = 0; i < count; i += 16) (Vector512.Load(position + i) + Vector512.Load(velocity + i) * d).Store(position + i);
            return;
        }
        var e = Vector256.Create(dt);
        for (long i = 0; i < count; i += 8) (Vector256.Load(position + i) + Vector256.Load(velocity + i) * e).Store(position + i);
    }

    [MethodImpl(Hot)]
    static void MoveShorts(short* position, short* velocity, long count)
    {
        for (long i = 0; i < count; i += 32) (Vector512.Load(position + i) + Vector512.Load(velocity + i)).Store(position + i);
    }

    [MethodImpl(Hot)]
    static void MoveBytes(byte* position, byte* velocity, long count)
    {
        for (long i = 0; i < count; i += 64) (Vector512.Load(position + i) + Vector512.Load(velocity + i)).Store(position + i);
    }

    [MethodImpl(Hot)]
    static void Bump(byte* tick, long count)
    {
        for (long i = 0; i < count; i += 64) (Vector512.Load(tick + i) + Vector512<byte>.One).Store(tick + i);
    }

    [MethodImpl(Hot)]
    public static void Columns(in Bodies b, int rows, float lift, float speed, int damage, int stat)
    {
        var l = Vector256.Create(lift);
        var s = Vector256.Create(speed);
        var d = Vector256.Create(damage);
        var c = Vector256.Create(stat);
        var motion = (float*)b.Motion;
        for (var i = 0; i < rows; i += 8)
        {
            var dx = s * Vector256.Load((float*)b.WalkStat + i);
            var dy = l * Vector256.Load((float*)b.JumpPower + i);
            var low = Vector256.Shuffle(dx, Vector256.Create(0, 0, 1, 1, 2, 2, 3, 3));
            var lowY = Vector256.Shuffle(dy, Vector256.Create(0, 0, 1, 1, 2, 2, 3, 3));
            var high = Vector256.Shuffle(dx, Vector256.Create(4, 4, 5, 5, 6, 6, 7, 7));
            var highY = Vector256.Shuffle(dy, Vector256.Create(4, 4, 5, 5, 6, 6, 7, 7));
            var odd = Vector256.Create(0, -1, 0, -1, 0, -1, 0, -1).AsSingle();
            (Vector256.Load(motion + 2L * i) + Vector256.ConditionalSelect(odd, lowY, low)).Store(motion + 2L * i);
            (Vector256.Load(motion + 2L * i + 8) + Vector256.ConditionalSelect(odd, highY, high)).Store(motion + 2L * i + 8);
            (Vector256.Load((int*)b.Health + i) - d).Store((int*)b.Health + i);
            (Vector256.Load((int*)b.Stamina + i) + c).Store((int*)b.Stamina + i);
        }
    }

    public static int Run(int[] sizes)
    {
        foreach (var n in sizes)
        {
            var room = (nuint)((long)n * 16 + 256);
            var a = (byte*)NativeMemory.AlignedAlloc(room, 64);
            var b = (byte*)NativeMemory.AlignedAlloc(room, 64);
            NativeMemory.Clear(a, room);
            NativeMemory.Clear(b, room);
            using var data = new Data(n);
            Row("1 byte: tick += 1", 1, () => Bump(a, n));
            Row("1 byte: position += velocity", 2, () => MoveBytes(a, b, n));
            Row("2 bytes: position += velocity", 4, () => MoveShorts((short*)a, (short*)b, n));
            Row("4 bytes: float position += velocity * dt", 8, () => MoveFloats((float*)a, (float*)b, n, 0.016f));
            Row("12 bytes: float3 position += velocity * dt", 24, () => MoveFloats((float*)a, (float*)b, 3L * n, 0.016f));
            Row("tl's five columns, constant totals", 24, () => Columns(in data.Bodies, n, 1f, 2f, 1, 1));
            NativeMemory.AlignedFree(a);
            NativeMemory.AlignedFree(b);

            void Row(string name, int bytes, Action body)
            {
                var ns = Bench.Median(41, Math.Max(1, 400_000 / n), body) * 1e6 / n;
                Console.WriteLine($"plain rows={n} bytesTouched={bytes} nsPerRow={ns:F3} ms={ns * n / 1e6:F4} {name}");
            }
        }
        return 0;
    }
}
