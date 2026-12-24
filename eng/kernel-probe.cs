using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;

[BurstCompile(CompileSynchronously = true)]
public unsafe struct KernelProbe : IJob
{
    public const int Cases = 41;
    [NativeDisableUnsafePtrRestriction] public int* In;
    [NativeDisableUnsafePtrRestriction] public int* Out;

    static Vector256<int> Two(int* laps, int* ids) => Vector256.Create(Vector128.Load(laps + 4 * ids[0]), Vector128.Load(laps + 4 * ids[4]));

    static Vector256<ushort> Top(Vector256<ushort> best, Vector256<ushort> next, Vector256<ushort> rank)
        => Vector256.ConditionalSelect(Vector256.Equals(Vector256.Max(next & rank, best & rank), next & rank), next, best);

    static void Put(int* to, ref int at, Vector256<int> value) => value.Store(to + 8 * at++);

    public void Execute()
    {
        var at = 0;
        Vector256<int> a = Vector256.Load(In), b = Vector256.Load(In + 8), c = Vector256.Load(In + 16), d = Vector256.Load(In + 24);
        var ids = stackalloc int[8];
        Put(Out, ref at, Avx.Shuffle(a.AsSingle(), b.AsSingle(), 0x88).AsInt32());
        Put(Out, ref at, Avx.Shuffle(a.AsSingle(), b.AsSingle(), 0xDD).AsInt32());
        Put(Out, ref at, Vector256.Equals(c & Vector256.Create(3), default));
        Put(Out, ref at, ~Vector256.Equals(c & Vector256.Create(3), default));
        Put(Out, ref at, a << 23 >> 31 & Vector256.Create(100));
        Put(Out, ref at, a >> 31);
        Put(Out, ref at, Avx2.AndNot(a, b));
        Put(Out, ref at, Avx2.UnpackLow(a, b));
        Put(Out, ref at, Avx2.UnpackHigh(a, b));
        Put(Out, ref at, Avx2.UnpackLow(a.AsInt64(), b.AsInt64()).AsInt32());
        Put(Out, ref at, Avx2.UnpackHigh(a.AsInt64(), b.AsInt64()).AsInt32());
        Put(Out, ref at, Vector256.ShiftRightLogical(a, 16));
        Put(Out, ref at, Vector256.Min(a.AsUInt32(), b.AsUInt32()).AsInt32());
        Put(Out, ref at, Vector256.Min(c.AsUInt32(), (c - d).AsUInt32()).AsInt32());
        Put(Out, ref at, a - b ^ Vector256.Create(-1));
        Put(Out, ref at, Avx2.Permute4x64(a.AsInt64(), 0xD8).AsInt32());
        Put(Out, ref at, Vector256.Create(Vector256.EqualsAll(a, a) ? 1 : 0));
        Put(Out, ref at, Vector256.Create(Vector256.EqualsAll(a, b) ? 1 : 0));
        Put(Out, ref at, Vector256.Create(c - c == default ? 1 : 0));
        Put(Out, ref at, Vector256.Create(a == default ? 1 : 0));
        Put(Out, ref at, Vector256.Create((int)a.ExtractMostSignificantBits()));
        Put(Out, ref at, Vector256.Create((int)a.AsUInt16().ExtractMostSignificantBits()));
        (c & Vector256.Create(7)).Store(ids);
        Put(Out, ref at, Two(In, ids));
        Put(Out, ref at, Two(In, ids + 1));
        Put(Out, ref at, Vector256.Create(Vector128.Load((ushort*)In), Vector128.Load((ushort*)In + 16)).AsInt32());
        Put(Out, ref at, Avx2.UnpackLow(a.AsUInt16(), b.AsUInt16()).AsInt32());
        Put(Out, ref at, Avx2.UnpackHigh(a.AsUInt16(), b.AsUInt16()).AsInt32());
        Put(Out, ref at, Vector256.Create(a.GetLower(), b.GetUpper()));
        var bits = Vector128.Create((ushort)1, 2, 4, 8, 16, 32, 64, 128);
        var masked = (Vector128.Load((ushort*)In) & Vector128.Equals(Vector128.Create((ushort)(0xA5A5 >> (In[16] & 7))) & bits, bits)).AsUInt64();
        Put(Out, ref at, Vector256.Create(masked.GetElement(0), masked.GetElement(1), 0ul, 1ul).AsInt32());
        Put(Out, ref at, (a.AsUInt16() >> (In[16] & 7)).AsInt32());
        Put(Out, ref at, (a.AsUInt16() << (In[16] & 7)).AsInt32());
        Put(Out, ref at, Vector256.Max(a.AsUInt16(), b.AsUInt16()).AsInt32());
        Put(Out, ref at, Top(a.AsUInt16(), b.AsUInt16(), Vector256.Create((ushort)0xF800)).AsInt32());
        Put(Out, ref at, (a.AsUInt16() + b.AsUInt16()).AsInt32());
        Put(Out, ref at, (a.AsUInt16() - b.AsUInt16()).AsInt32());
        Put(Out, ref at, Vector256.WidenLower(Vector128.Load((ushort*)In).ToVector256Unsafe()).AsInt32());
        Put(Out, ref at, (Vector256.ConvertToSingle(c) * 0.25f).AsInt32());
        var minus = Vector256.Create(-0f);
        minus += (c & Vector256.Create(1023)).AsSingle();
        Put(Out, ref at, minus.AsInt32());
        Put(Out, ref at, ((a & Vector256.Create(255)) << (In[16] & 7) ^ Vector256.Create(-1)) - Vector256.Create(-1));
        Put(Out, ref at, c - Avx2.AndNot(Avx2.CompareGreaterThan(d, c), d) ^ Vector256.Create(-1));
        var picks = a;
        for (var i = 0; i < 2; i++) (picks, b) = (Avx2.UnpackLow(picks, b), Avx2.UnpackHigh(picks, b));
        Put(Out, ref at, picks ^ b);
    }

    public static string Text()
    {
        using var source = new NativeArray<int>(64, Allocator.TempJob);
        using var results = new NativeArray<int>(8 * Cases, Allocator.TempJob);
        var x = 2463534242u;
        var to = (int*)NativeArrayUnsafeUtility.GetUnsafePtr(source);
        for (var i = 0; i < 64; i++)
        {
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            to[i] = i is >= 16 and < 32 ? (int)(x >> 24) : (int)x;
        }
        new KernelProbe { In = to, Out = (int*)NativeArrayUnsafeUtility.GetUnsafePtr(results) }.Schedule().Complete();
        var text = "TlKernels:";
        for (var i = 0; i < Cases; i++)
        {
            text += " " + i + "=";
            for (var j = 0; j < 8; j++) text += results[8 * i + j].ToString("x") + (j == 7 ? "" : ",");
        }
        return text;
    }

    public static void Run() => UnityEngine.Debug.Log(Text());
}
