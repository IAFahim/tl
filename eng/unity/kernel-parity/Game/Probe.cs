using Unity.Burst;

namespace Tl
{
    [BurstCompile(FloatMode = FloatMode.Strict, FloatPrecision = FloatPrecision.Standard)]
    public static unsafe class Probe
    {
        [BurstCompile] public static int Starts(byte* pack, byte* slots, int count, int* to) => PackKernels.Starts((KindPack*)pack, (Playback*)slots, count, to);
        [BurstCompile] public static void Ahead(int* starts, int count, byte* word, ushort* spans, ushort* row) => PackKernels.Ahead(starts, count, in *(PackWord*)word, spans, row);
        [BurstCompile] public static void Rise(int* starts, int count, float* spans, float* row) => PackKernels.Ahead(starts, count, spans, row);
        [BurstCompile] public static void Turn(ushort* from, byte* to, int record, int count, int mask) => PackKernels.Turn(from, to, record, count, mask);
        [BurstCompile] public static void Gather(int* starts, int columns, int stride, byte* word, ushort* values, ushort* record, int lanes) => PackKernels.Gather(starts, columns, stride, in *(PackWord*)word, values, record, lanes);
        [BurstCompile] public static void One(int* starts, int columns, int stride, byte* word, ushort* values, ushort* record) => PackKernels.One(starts, columns, stride, in *(PackWord*)word, values, record);
        [BurstCompile] public static void Lift(int* starts, int columns, int stride, float* values, float* record, int lanes) => PackKernels.Gather(starts, columns, stride, values, record, lanes);
        [BurstCompile] public static void Line(byte* from, byte* to) => PackKernels.Line(from, to);
        [BurstCompile] public static ulong Marks(byte* record, uint mark, int lanes) => PackKernels.Marks(record, mark, lanes);
        [BurstCompile] public static ulong Equal(ushort* lane, int value) => PackKernels.Equal(lane, (ushort)value);
        [BurstCompile] public static void Sum(ushort* words, byte* field, uint minus, ulong rows, int* to) => PackKernels.Sum(words, (PackField*)field, minus, rows, to);
        [BurstCompile] public static void Put(byte* from, int size, ulong rows, byte* to, int stride) => PackKernels.Put(from, size, rows, to, stride);
        [BurstCompile] public static void Look(ushort* lane, byte* table, int size, int* to) => PackKernels.Look(lane, table, size, to);
        [BurstCompile] public static void LookRows(ushort* lane, byte* table, int size, ulong rows, byte* to, int stride) => PackKernels.Look(lane, table, size, rows, to, stride);
        [BurstCompile] public static int Compiled() { var burst = 1; Managed(ref burst); return burst; }
        [BurstDiscard] static void Managed(ref int burst) => burst = 0;
    }
}
