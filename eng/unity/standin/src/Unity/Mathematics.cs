using System;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Unity.Mathematics
{
    public struct bool3 { public bool x, y, z; }
    public struct bool4 { public bool x, y, z, w; }

    public static partial class math
    {
        public const float PI = 3.14159274f;
        public const float EPSILON = 1.1920929E-07f;
        public const float INFINITY = float.PositiveInfinity;
        public static int tzcnt(int x) => tzcnt((uint)x);
        public static int tzcnt(uint x) => x == 0 ? 32 : BitOperations.TrailingZeroCount(x);
        public static int tzcnt(long x) => tzcnt((ulong)x);
        public static int tzcnt(ulong x) => x == 0 ? 64 : BitOperations.TrailingZeroCount(x);
        public static int lzcnt(int x) => BitOperations.LeadingZeroCount((uint)x);
        public static int lzcnt(uint x) => BitOperations.LeadingZeroCount(x);
        public static int lzcnt(long x) => BitOperations.LeadingZeroCount((ulong)x);
        public static int lzcnt(ulong x) => BitOperations.LeadingZeroCount(x);
        public static int countbits(int x) => BitOperations.PopCount((uint)x);
        public static int countbits(uint x) => BitOperations.PopCount(x);
        public static int countbits(long x) => BitOperations.PopCount((ulong)x);
        public static int countbits(ulong x) => BitOperations.PopCount(x);
        public static int ceilpow2(int x) => (int)BitOperations.RoundUpToPowerOf2((uint)x);
        public static uint ceilpow2(uint x) => BitOperations.RoundUpToPowerOf2(x);
        public static bool ispow2(int x) => x > 0 && (x & (x - 1)) == 0;
        public static int ceillog2(int x) => 32 - lzcnt((uint)x - 1);
        public static int floorlog2(int x) => 31 - lzcnt((uint)x);
        public static uint rol(uint x, int n) => BitOperations.RotateLeft(x, n);
        public static ulong rol(ulong x, int n) => BitOperations.RotateLeft(x, n);
        public static uint ror(uint x, int n) => BitOperations.RotateRight(x, n);
        public static uint reversebits(uint x) { uint r = 0; for (var i = 0; i < 32; i++) r |= (x >> i & 1) << (31 - i); return r; }
        public static int asint(float x) => BitConverter.SingleToInt32Bits(x);
        public static int asint(uint x) => (int)x;
        public static uint asuint(float x) => BitConverter.SingleToUInt32Bits(x);
        public static uint asuint(int x) => (uint)x;
        public static float asfloat(int x) => BitConverter.Int32BitsToSingle(x);
        public static float asfloat(uint x) => BitConverter.UInt32BitsToSingle(x);
        public static ulong asulong(double x) => BitConverter.DoubleToUInt64Bits(x);
        public static long aslong(double x) => BitConverter.DoubleToInt64Bits(x);
        public static double asdouble(ulong x) => BitConverter.UInt64BitsToDouble(x);
        public static int min(int a, int b) => Math.Min(a, b);
        public static uint min(uint a, uint b) => Math.Min(a, b);
        public static long min(long a, long b) => Math.Min(a, b);
        public static ulong min(ulong a, ulong b) => Math.Min(a, b);
        public static float min(float a, float b) => float.IsNaN(b) || a < b ? a : b;
        public static double min(double a, double b) => double.IsNaN(b) || a < b ? a : b;
        public static int max(int a, int b) => Math.Max(a, b);
        public static uint max(uint a, uint b) => Math.Max(a, b);
        public static long max(long a, long b) => Math.Max(a, b);
        public static ulong max(ulong a, ulong b) => Math.Max(a, b);
        public static float max(float a, float b) => float.IsNaN(b) || a > b ? a : b;
        public static double max(double a, double b) => double.IsNaN(b) || a > b ? a : b;
        public static int clamp(int x, int a, int b) => max(a, min(b, x));
        public static uint clamp(uint x, uint a, uint b) => max(a, min(b, x));
        public static float clamp(float x, float a, float b) => max(a, min(b, x));
        public static float saturate(float x) => clamp(x, 0f, 1f);
        public static int abs(int x) => Math.Max(-x, x);
        public static float abs(float x) => asfloat(asuint(x) & 0x7FFFFFFF);
        public static double abs(double x) => Math.Abs(x);
        public static float sign(float x) => (x > 0f ? 1f : 0f) - (x < 0f ? 1f : 0f);
        public static float sqrt(float x) => MathF.Sqrt(x);
        public static double sqrt(double x) => Math.Sqrt(x);
        public static float rsqrt(float x) => 1f / sqrt(x);
        public static float sin(float x) => MathF.Sin(x);
        public static float cos(float x) => MathF.Cos(x);
        public static float tan(float x) => MathF.Tan(x);
        public static float atan2(float y, float x) => MathF.Atan2(y, x);
        public static float exp(float x) => MathF.Exp(x);
        public static float log(float x) => MathF.Log(x);
        public static float pow(float x, float y) => MathF.Pow(x, y);
        public static float floor(float x) => MathF.Floor(x);
        public static float ceil(float x) => MathF.Ceiling(x);
        public static float round(float x) => MathF.Round(x);
        public static float trunc(float x) => MathF.Truncate(x);
        public static float frac(float x) => x - floor(x);
        public static float fmod(float x, float y) => x % y;
        public static float lerp(float a, float b, float t) => a + t * (b - a);
        public static float unlerp(float a, float b, float x) => (x - a) / (b - a);
        public static float mad(float a, float b, float c) => a * b + c;
        public static float radians(float x) => x * 0.0174532925f;
        public static float degrees(float x) => x * 57.29577951f;
        public static bool isnan(float x) => float.IsNaN(x);
        public static bool isfinite(float x) => float.IsFinite(x);
        public static int select(int a, int b, bool c) => c ? b : a;
        public static uint select(uint a, uint b, bool c) => c ? b : a;
        public static long select(long a, long b, bool c) => c ? b : a;
        public static ulong select(ulong a, ulong b, bool c) => c ? b : a;
        public static float select(float a, float b, bool c) => c ? b : a;
        // Unity.Mathematics uint4 hash: sum the lane products modulo 2^32.
        // Reference: Unity-Technologies/Unity.Mathematics, src/Unity.Mathematics/uint4.gen.cs (tag 1.2.5).
        public static uint hash(uint4 v) => unchecked(v.x * 0xB492BF15u + v.y * 0xD37220E3u + v.z * 0x7AA2C2BDu + v.w * 0xE16BC89Du + 0x7AA07CD3u);
        public static float dot(float2 a, float2 b) => a.x * b.x + a.y * b.y;
        public static float dot(float3 a, float3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static float dot(float4 a, float4 b) => a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w;
        public static float length(float2 v) => sqrt(dot(v, v));
        public static float length(float3 v) => sqrt(dot(v, v));
        public static float lengthsq(float3 v) => dot(v, v);
        public static float distance(float3 a, float3 b) => length(b - a);
        public static float3 normalize(float3 v) => rsqrt(dot(v, v)) * v;
        public static float3 cross(float3 a, float3 b) => new float3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static float3 lerp(float3 a, float3 b, float t) => a + t * (b - a);
        public static float2 float2(float x, float y) => new float2(x, y);
        public static float3 float3(float x, float y, float z) => new float3(x, y, z);
        public static float4 float4(float x, float y, float z, float w) => new float4(x, y, z, w);
        public static uint4 uint4(uint x, uint y, uint z, uint w) => new uint4(x, y, z, w);
    }

    public struct quaternion : IEquatable<quaternion>
    {
        public float4 value;
        public static readonly quaternion identity = new quaternion(0, 0, 0, 1);
        public quaternion(float x, float y, float z, float w) => value = new float4(x, y, z, w);
        public quaternion(float4 v) => value = v;
        public bool Equals(quaternion other) => value.Equals(other.value);
        public override bool Equals(object obj) => obj is quaternion other && Equals(other);
        public override int GetHashCode() => value.GetHashCode();
    }

    public struct float4x4
    {
        public float4 c0, c1, c2, c3;
        public float4x4(float4 a, float4 b, float4 c, float4 d) { c0 = a; c1 = b; c2 = c; c3 = d; }
        public static readonly float4x4 identity = new float4x4(new float4(1, 0, 0, 0), new float4(0, 1, 0, 0), new float4(0, 0, 1, 0), new float4(0, 0, 0, 1));
    }

    public struct Random
    {
        public uint state;
        public Random(uint seed) { state = seed; NextState(); }
        uint NextState() { var t = state; state ^= state << 13; state ^= state >> 17; state ^= state << 5; return t; }
        public uint NextUInt() => NextState() - 1u;
        public int NextInt() => (int)NextState() ^ -2147483648;
        public int NextInt(int max) => (int)((NextState() * (ulong)max) >> 32);
        public int NextInt(int min, int max) => (int)(NextState() * (ulong)(uint)(max - min) >> 32) + min;
        public uint NextUInt(uint max) => (uint)((NextState() * (ulong)max) >> 32);
        public uint NextUInt(uint min, uint max) => (uint)(NextState() * (ulong)(max - min) >> 32) + min;
        public float NextFloat() => math.asfloat(0x3f800000 | (NextState() >> 9)) - 1f;
        public float NextFloat(float min, float max) => NextFloat() * (max - min) + min;
        public bool NextBool() => (NextState() & 1) == 1;
    }
}
namespace Unity.Mathematics
{
    public struct float2 : IEquatable<float2>
    {
        public float x, y;
        public static readonly float2 zero;
        public float2(float x, float y) { this.x = x; this.y = y; }
        public float2(float v) { x = v; y = v; }
        public unsafe float this[int i] { get { var copy = this; return ((float*)&copy)[i]; } set { fixed (float2* at = &this) ((float*)at)[i] = value; } }
        public static float2 operator +(float2 a, float2 b) => new float2(a.x + b.x, a.y + b.y);
        public static float2 operator +(float2 a, float b) => new float2(a.x + b, a.y + b);
        public static float2 operator +(float a, float2 b) => new float2(a + b.x, a + b.y);
        public static float2 operator -(float2 a, float2 b) => new float2(a.x - b.x, a.y - b.y);
        public static float2 operator -(float2 a, float b) => new float2(a.x - b, a.y - b);
        public static float2 operator -(float a, float2 b) => new float2(a - b.x, a - b.y);
        public static float2 operator *(float2 a, float2 b) => new float2(a.x * b.x, a.y * b.y);
        public static float2 operator *(float2 a, float b) => new float2(a.x * b, a.y * b);
        public static float2 operator *(float a, float2 b) => new float2(a * b.x, a * b.y);
        public static float2 operator /(float2 a, float2 b) => new float2(a.x / b.x, a.y / b.y);
        public static float2 operator /(float2 a, float b) => new float2(a.x / b, a.y / b);
        public static float2 operator /(float a, float2 b) => new float2(a / b.x, a / b.y);
        public static float2 operator -(float2 a) => new float2(-a.x, -a.y);
        public static implicit operator float2(float v) => new float2(v);
        public bool Equals(float2 o) => x == o.x && y == o.y;
        public override bool Equals(object obj) => obj is float2 o && Equals(o);
        public override int GetHashCode() => HashCode.Combine(x, y);
        public override string ToString() => "float2(" + x + ", " + y + ")";
    }
    public struct float3 : IEquatable<float3>
    {
        public float x, y, z;
        public static readonly float3 zero;
        public float3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public float3(float v) { x = v; y = v; z = v; }
        public float3(float2 xy, float z) { x = xy.x; y = xy.y; this.z = z; }
        public float2 xy => new float2(x, y);
        public float2 xz => new float2(x, z);
        public unsafe float this[int i] { get { var copy = this; return ((float*)&copy)[i]; } set { fixed (float3* at = &this) ((float*)at)[i] = value; } }
        public static float3 operator +(float3 a, float3 b) => new float3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static float3 operator +(float3 a, float b) => new float3(a.x + b, a.y + b, a.z + b);
        public static float3 operator +(float a, float3 b) => new float3(a + b.x, a + b.y, a + b.z);
        public static float3 operator -(float3 a, float3 b) => new float3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static float3 operator -(float3 a, float b) => new float3(a.x - b, a.y - b, a.z - b);
        public static float3 operator -(float a, float3 b) => new float3(a - b.x, a - b.y, a - b.z);
        public static float3 operator *(float3 a, float3 b) => new float3(a.x * b.x, a.y * b.y, a.z * b.z);
        public static float3 operator *(float3 a, float b) => new float3(a.x * b, a.y * b, a.z * b);
        public static float3 operator *(float a, float3 b) => new float3(a * b.x, a * b.y, a * b.z);
        public static float3 operator /(float3 a, float3 b) => new float3(a.x / b.x, a.y / b.y, a.z / b.z);
        public static float3 operator /(float3 a, float b) => new float3(a.x / b, a.y / b, a.z / b);
        public static float3 operator /(float a, float3 b) => new float3(a / b.x, a / b.y, a / b.z);
        public static float3 operator -(float3 a) => new float3(-a.x, -a.y, -a.z);
        public static implicit operator float3(float v) => new float3(v);
        public bool Equals(float3 o) => x == o.x && y == o.y && z == o.z;
        public override bool Equals(object obj) => obj is float3 o && Equals(o);
        public override int GetHashCode() => HashCode.Combine(x, y, z);
        public override string ToString() => "float3(" + x + ", " + y + ", " + z + ")";
    }
    public struct float4 : IEquatable<float4>
    {
        public float x, y, z, w;
        public static readonly float4 zero;
        public float4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public float4(float v) { x = v; y = v; z = v; w = v; }
        public float4(float3 xyz, float w) { x = xyz.x; y = xyz.y; z = xyz.z; this.w = w; }
        public float3 xyz { get => new float3(x, y, z); set { x = value.x; y = value.y; z = value.z; } }
        public unsafe float this[int i] { get { var copy = this; return ((float*)&copy)[i]; } set { fixed (float4* at = &this) ((float*)at)[i] = value; } }
        public static float4 operator +(float4 a, float4 b) => new float4(a.x + b.x, a.y + b.y, a.z + b.z, a.w + b.w);
        public static float4 operator +(float4 a, float b) => new float4(a.x + b, a.y + b, a.z + b, a.w + b);
        public static float4 operator +(float a, float4 b) => new float4(a + b.x, a + b.y, a + b.z, a + b.w);
        public static float4 operator -(float4 a, float4 b) => new float4(a.x - b.x, a.y - b.y, a.z - b.z, a.w - b.w);
        public static float4 operator -(float4 a, float b) => new float4(a.x - b, a.y - b, a.z - b, a.w - b);
        public static float4 operator -(float a, float4 b) => new float4(a - b.x, a - b.y, a - b.z, a - b.w);
        public static float4 operator *(float4 a, float4 b) => new float4(a.x * b.x, a.y * b.y, a.z * b.z, a.w * b.w);
        public static float4 operator *(float4 a, float b) => new float4(a.x * b, a.y * b, a.z * b, a.w * b);
        public static float4 operator *(float a, float4 b) => new float4(a * b.x, a * b.y, a * b.z, a * b.w);
        public static float4 operator /(float4 a, float4 b) => new float4(a.x / b.x, a.y / b.y, a.z / b.z, a.w / b.w);
        public static float4 operator /(float4 a, float b) => new float4(a.x / b, a.y / b, a.z / b, a.w / b);
        public static float4 operator /(float a, float4 b) => new float4(a / b.x, a / b.y, a / b.z, a / b.w);
        public static float4 operator -(float4 a) => new float4(-a.x, -a.y, -a.z, -a.w);
        public static implicit operator float4(float v) => new float4(v);
        public bool Equals(float4 o) => x == o.x && y == o.y && z == o.z && w == o.w;
        public override bool Equals(object obj) => obj is float4 o && Equals(o);
        public override int GetHashCode() => HashCode.Combine(x, y, z, w);
        public override string ToString() => "float4(" + x + ", " + y + ", " + z + ", " + w + ")";
    }
    public struct int2 : IEquatable<int2>
    {
        public int x, y;
        public static readonly int2 zero;
        public int2(int x, int y) { this.x = x; this.y = y; }
        public int2(int v) { x = v; y = v; }
        public unsafe int this[int i] { get { var copy = this; return ((int*)&copy)[i]; } set { fixed (int2* at = &this) ((int*)at)[i] = value; } }
        public static int2 operator +(int2 a, int2 b) => new int2(a.x + b.x, a.y + b.y);
        public static int2 operator +(int2 a, int b) => new int2(a.x + b, a.y + b);
        public static int2 operator +(int a, int2 b) => new int2(a + b.x, a + b.y);
        public static int2 operator -(int2 a, int2 b) => new int2(a.x - b.x, a.y - b.y);
        public static int2 operator -(int2 a, int b) => new int2(a.x - b, a.y - b);
        public static int2 operator -(int a, int2 b) => new int2(a - b.x, a - b.y);
        public static int2 operator *(int2 a, int2 b) => new int2(a.x * b.x, a.y * b.y);
        public static int2 operator *(int2 a, int b) => new int2(a.x * b, a.y * b);
        public static int2 operator *(int a, int2 b) => new int2(a * b.x, a * b.y);
        public static int2 operator /(int2 a, int2 b) => new int2(a.x / b.x, a.y / b.y);
        public static int2 operator /(int2 a, int b) => new int2(a.x / b, a.y / b);
        public static int2 operator /(int a, int2 b) => new int2(a / b.x, a / b.y);
        public static int2 operator -(int2 a) => new int2(-a.x, -a.y);
        public static implicit operator int2(int v) => new int2(v);
        public bool Equals(int2 o) => x == o.x && y == o.y;
        public override bool Equals(object obj) => obj is int2 o && Equals(o);
        public override int GetHashCode() => HashCode.Combine(x, y);
        public override string ToString() => "int2(" + x + ", " + y + ")";
    }
    public struct int3 : IEquatable<int3>
    {
        public int x, y, z;
        public static readonly int3 zero;
        public int3(int x, int y, int z) { this.x = x; this.y = y; this.z = z; }
        public int3(int v) { x = v; y = v; z = v; }
        public int3(int2 xy, int z) { x = xy.x; y = xy.y; this.z = z; }
        public int2 xy => new int2(x, y);
        public int2 xz => new int2(x, z);
        public unsafe int this[int i] { get { var copy = this; return ((int*)&copy)[i]; } set { fixed (int3* at = &this) ((int*)at)[i] = value; } }
        public static int3 operator +(int3 a, int3 b) => new int3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static int3 operator +(int3 a, int b) => new int3(a.x + b, a.y + b, a.z + b);
        public static int3 operator +(int a, int3 b) => new int3(a + b.x, a + b.y, a + b.z);
        public static int3 operator -(int3 a, int3 b) => new int3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static int3 operator -(int3 a, int b) => new int3(a.x - b, a.y - b, a.z - b);
        public static int3 operator -(int a, int3 b) => new int3(a - b.x, a - b.y, a - b.z);
        public static int3 operator *(int3 a, int3 b) => new int3(a.x * b.x, a.y * b.y, a.z * b.z);
        public static int3 operator *(int3 a, int b) => new int3(a.x * b, a.y * b, a.z * b);
        public static int3 operator *(int a, int3 b) => new int3(a * b.x, a * b.y, a * b.z);
        public static int3 operator /(int3 a, int3 b) => new int3(a.x / b.x, a.y / b.y, a.z / b.z);
        public static int3 operator /(int3 a, int b) => new int3(a.x / b, a.y / b, a.z / b);
        public static int3 operator /(int a, int3 b) => new int3(a / b.x, a / b.y, a / b.z);
        public static int3 operator -(int3 a) => new int3(-a.x, -a.y, -a.z);
        public static implicit operator int3(int v) => new int3(v);
        public bool Equals(int3 o) => x == o.x && y == o.y && z == o.z;
        public override bool Equals(object obj) => obj is int3 o && Equals(o);
        public override int GetHashCode() => HashCode.Combine(x, y, z);
        public override string ToString() => "int3(" + x + ", " + y + ", " + z + ")";
    }
    public struct int4 : IEquatable<int4>
    {
        public int x, y, z, w;
        public static readonly int4 zero;
        public int4(int x, int y, int z, int w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public int4(int v) { x = v; y = v; z = v; w = v; }
        public int4(int3 xyz, int w) { x = xyz.x; y = xyz.y; z = xyz.z; this.w = w; }
        public int3 xyz { get => new int3(x, y, z); set { x = value.x; y = value.y; z = value.z; } }
        public unsafe int this[int i] { get { var copy = this; return ((int*)&copy)[i]; } set { fixed (int4* at = &this) ((int*)at)[i] = value; } }
        public static int4 operator +(int4 a, int4 b) => new int4(a.x + b.x, a.y + b.y, a.z + b.z, a.w + b.w);
        public static int4 operator +(int4 a, int b) => new int4(a.x + b, a.y + b, a.z + b, a.w + b);
        public static int4 operator +(int a, int4 b) => new int4(a + b.x, a + b.y, a + b.z, a + b.w);
        public static int4 operator -(int4 a, int4 b) => new int4(a.x - b.x, a.y - b.y, a.z - b.z, a.w - b.w);
        public static int4 operator -(int4 a, int b) => new int4(a.x - b, a.y - b, a.z - b, a.w - b);
        public static int4 operator -(int a, int4 b) => new int4(a - b.x, a - b.y, a - b.z, a - b.w);
        public static int4 operator *(int4 a, int4 b) => new int4(a.x * b.x, a.y * b.y, a.z * b.z, a.w * b.w);
        public static int4 operator *(int4 a, int b) => new int4(a.x * b, a.y * b, a.z * b, a.w * b);
        public static int4 operator *(int a, int4 b) => new int4(a * b.x, a * b.y, a * b.z, a * b.w);
        public static int4 operator /(int4 a, int4 b) => new int4(a.x / b.x, a.y / b.y, a.z / b.z, a.w / b.w);
        public static int4 operator /(int4 a, int b) => new int4(a.x / b, a.y / b, a.z / b, a.w / b);
        public static int4 operator /(int a, int4 b) => new int4(a / b.x, a / b.y, a / b.z, a / b.w);
        public static int4 operator -(int4 a) => new int4(-a.x, -a.y, -a.z, -a.w);
        public static implicit operator int4(int v) => new int4(v);
        public bool Equals(int4 o) => x == o.x && y == o.y && z == o.z && w == o.w;
        public override bool Equals(object obj) => obj is int4 o && Equals(o);
        public override int GetHashCode() => HashCode.Combine(x, y, z, w);
        public override string ToString() => "int4(" + x + ", " + y + ", " + z + ", " + w + ")";
    }
    public struct uint2 : IEquatable<uint2>
    {
        public uint x, y;
        public static readonly uint2 zero;
        public uint2(uint x, uint y) { this.x = x; this.y = y; }
        public uint2(uint v) { x = v; y = v; }
        public unsafe uint this[int i] { get { var copy = this; return ((uint*)&copy)[i]; } set { fixed (uint2* at = &this) ((uint*)at)[i] = value; } }
        public static uint2 operator +(uint2 a, uint2 b) => new uint2(a.x + b.x, a.y + b.y);
        public static uint2 operator +(uint2 a, uint b) => new uint2(a.x + b, a.y + b);
        public static uint2 operator +(uint a, uint2 b) => new uint2(a + b.x, a + b.y);
        public static uint2 operator -(uint2 a, uint2 b) => new uint2(a.x - b.x, a.y - b.y);
        public static uint2 operator -(uint2 a, uint b) => new uint2(a.x - b, a.y - b);
        public static uint2 operator -(uint a, uint2 b) => new uint2(a - b.x, a - b.y);
        public static uint2 operator *(uint2 a, uint2 b) => new uint2(a.x * b.x, a.y * b.y);
        public static uint2 operator *(uint2 a, uint b) => new uint2(a.x * b, a.y * b);
        public static uint2 operator *(uint a, uint2 b) => new uint2(a * b.x, a * b.y);
        public static uint2 operator /(uint2 a, uint2 b) => new uint2(a.x / b.x, a.y / b.y);
        public static uint2 operator /(uint2 a, uint b) => new uint2(a.x / b, a.y / b);
        public static uint2 operator /(uint a, uint2 b) => new uint2(a / b.x, a / b.y);
        public static implicit operator uint2(uint v) => new uint2(v);
        public bool Equals(uint2 o) => x == o.x && y == o.y;
        public override bool Equals(object obj) => obj is uint2 o && Equals(o);
        public override int GetHashCode() => HashCode.Combine(x, y);
        public override string ToString() => "uint2(" + x + ", " + y + ")";
    }
    public struct uint3 : IEquatable<uint3>
    {
        public uint x, y, z;
        public static readonly uint3 zero;
        public uint3(uint x, uint y, uint z) { this.x = x; this.y = y; this.z = z; }
        public uint3(uint v) { x = v; y = v; z = v; }
        public uint3(uint2 xy, uint z) { x = xy.x; y = xy.y; this.z = z; }
        public uint2 xy => new uint2(x, y);
        public uint2 xz => new uint2(x, z);
        public unsafe uint this[int i] { get { var copy = this; return ((uint*)&copy)[i]; } set { fixed (uint3* at = &this) ((uint*)at)[i] = value; } }
        public static uint3 operator +(uint3 a, uint3 b) => new uint3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static uint3 operator +(uint3 a, uint b) => new uint3(a.x + b, a.y + b, a.z + b);
        public static uint3 operator +(uint a, uint3 b) => new uint3(a + b.x, a + b.y, a + b.z);
        public static uint3 operator -(uint3 a, uint3 b) => new uint3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static uint3 operator -(uint3 a, uint b) => new uint3(a.x - b, a.y - b, a.z - b);
        public static uint3 operator -(uint a, uint3 b) => new uint3(a - b.x, a - b.y, a - b.z);
        public static uint3 operator *(uint3 a, uint3 b) => new uint3(a.x * b.x, a.y * b.y, a.z * b.z);
        public static uint3 operator *(uint3 a, uint b) => new uint3(a.x * b, a.y * b, a.z * b);
        public static uint3 operator *(uint a, uint3 b) => new uint3(a * b.x, a * b.y, a * b.z);
        public static uint3 operator /(uint3 a, uint3 b) => new uint3(a.x / b.x, a.y / b.y, a.z / b.z);
        public static uint3 operator /(uint3 a, uint b) => new uint3(a.x / b, a.y / b, a.z / b);
        public static uint3 operator /(uint a, uint3 b) => new uint3(a / b.x, a / b.y, a / b.z);
        public static implicit operator uint3(uint v) => new uint3(v);
        public bool Equals(uint3 o) => x == o.x && y == o.y && z == o.z;
        public override bool Equals(object obj) => obj is uint3 o && Equals(o);
        public override int GetHashCode() => HashCode.Combine(x, y, z);
        public override string ToString() => "uint3(" + x + ", " + y + ", " + z + ")";
    }
    public struct uint4 : IEquatable<uint4>
    {
        public uint x, y, z, w;
        public static readonly uint4 zero;
        public uint4(uint x, uint y, uint z, uint w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public uint4(uint v) { x = v; y = v; z = v; w = v; }
        public uint4(uint3 xyz, uint w) { x = xyz.x; y = xyz.y; z = xyz.z; this.w = w; }
        public uint3 xyz { get => new uint3(x, y, z); set { x = value.x; y = value.y; z = value.z; } }
        public unsafe uint this[int i] { get { var copy = this; return ((uint*)&copy)[i]; } set { fixed (uint4* at = &this) ((uint*)at)[i] = value; } }
        public static uint4 operator +(uint4 a, uint4 b) => new uint4(a.x + b.x, a.y + b.y, a.z + b.z, a.w + b.w);
        public static uint4 operator +(uint4 a, uint b) => new uint4(a.x + b, a.y + b, a.z + b, a.w + b);
        public static uint4 operator +(uint a, uint4 b) => new uint4(a + b.x, a + b.y, a + b.z, a + b.w);
        public static uint4 operator -(uint4 a, uint4 b) => new uint4(a.x - b.x, a.y - b.y, a.z - b.z, a.w - b.w);
        public static uint4 operator -(uint4 a, uint b) => new uint4(a.x - b, a.y - b, a.z - b, a.w - b);
        public static uint4 operator -(uint a, uint4 b) => new uint4(a - b.x, a - b.y, a - b.z, a - b.w);
        public static uint4 operator *(uint4 a, uint4 b) => new uint4(a.x * b.x, a.y * b.y, a.z * b.z, a.w * b.w);
        public static uint4 operator *(uint4 a, uint b) => new uint4(a.x * b, a.y * b, a.z * b, a.w * b);
        public static uint4 operator *(uint a, uint4 b) => new uint4(a * b.x, a * b.y, a * b.z, a * b.w);
        public static uint4 operator /(uint4 a, uint4 b) => new uint4(a.x / b.x, a.y / b.y, a.z / b.z, a.w / b.w);
        public static uint4 operator /(uint4 a, uint b) => new uint4(a.x / b, a.y / b, a.z / b, a.w / b);
        public static uint4 operator /(uint a, uint4 b) => new uint4(a / b.x, a / b.y, a / b.z, a / b.w);
        public static implicit operator uint4(uint v) => new uint4(v);
        public bool Equals(uint4 o) => x == o.x && y == o.y && z == o.z && w == o.w;
        public override bool Equals(object obj) => obj is uint4 o && Equals(o);
        public override int GetHashCode() => HashCode.Combine(x, y, z, w);
        public override string ToString() => "uint4(" + x + ", " + y + ", " + z + ", " + w + ")";
    }
}
