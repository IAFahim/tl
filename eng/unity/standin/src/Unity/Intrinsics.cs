using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using N = System.Runtime.Intrinsics.X86;

namespace Unity.Burst.Intrinsics
{
    [StructLayout(LayoutKind.Explicit, Size = 8)]
    public struct v64
    {
        [FieldOffset(0)] public byte Byte0;
        [FieldOffset(1)] public byte Byte1;
        [FieldOffset(2)] public byte Byte2;
        [FieldOffset(3)] public byte Byte3;
        [FieldOffset(4)] public byte Byte4;
        [FieldOffset(5)] public byte Byte5;
        [FieldOffset(6)] public byte Byte6;
        [FieldOffset(7)] public byte Byte7;
        [FieldOffset(0)] public sbyte SByte0;
        [FieldOffset(1)] public sbyte SByte1;
        [FieldOffset(2)] public sbyte SByte2;
        [FieldOffset(3)] public sbyte SByte3;
        [FieldOffset(4)] public sbyte SByte4;
        [FieldOffset(5)] public sbyte SByte5;
        [FieldOffset(6)] public sbyte SByte6;
        [FieldOffset(7)] public sbyte SByte7;
        [FieldOffset(0)] public ushort UShort0;
        [FieldOffset(2)] public ushort UShort1;
        [FieldOffset(4)] public ushort UShort2;
        [FieldOffset(6)] public ushort UShort3;
        [FieldOffset(0)] public short SShort0;
        [FieldOffset(2)] public short SShort1;
        [FieldOffset(4)] public short SShort2;
        [FieldOffset(6)] public short SShort3;
        [FieldOffset(0)] public uint UInt0;
        [FieldOffset(4)] public uint UInt1;
        [FieldOffset(0)] public int SInt0;
        [FieldOffset(4)] public int SInt1;
        [FieldOffset(0)] public ulong ULong0;
        [FieldOffset(0)] public long SLong0;
        [FieldOffset(0)] public float Float0;
        [FieldOffset(4)] public float Float1;
        [FieldOffset(0)] public double Double0;
        public v64(byte value) : this() { Byte0 = value; Byte1 = value; Byte2 = value; Byte3 = value; Byte4 = value; Byte5 = value; Byte6 = value; Byte7 = value; }
        public v64(byte a0, byte a1, byte a2, byte a3, byte a4, byte a5, byte a6, byte a7) : this() { Byte0 = a0; Byte1 = a1; Byte2 = a2; Byte3 = a3; Byte4 = a4; Byte5 = a5; Byte6 = a6; Byte7 = a7; }
        public v64(sbyte value) : this() { SByte0 = value; SByte1 = value; SByte2 = value; SByte3 = value; SByte4 = value; SByte5 = value; SByte6 = value; SByte7 = value; }
        public v64(sbyte a0, sbyte a1, sbyte a2, sbyte a3, sbyte a4, sbyte a5, sbyte a6, sbyte a7) : this() { SByte0 = a0; SByte1 = a1; SByte2 = a2; SByte3 = a3; SByte4 = a4; SByte5 = a5; SByte6 = a6; SByte7 = a7; }
        public v64(ushort value) : this() { UShort0 = value; UShort1 = value; UShort2 = value; UShort3 = value; }
        public v64(ushort a0, ushort a1, ushort a2, ushort a3) : this() { UShort0 = a0; UShort1 = a1; UShort2 = a2; UShort3 = a3; }
        public v64(short value) : this() { SShort0 = value; SShort1 = value; SShort2 = value; SShort3 = value; }
        public v64(short a0, short a1, short a2, short a3) : this() { SShort0 = a0; SShort1 = a1; SShort2 = a2; SShort3 = a3; }
        public v64(uint value) : this() { UInt0 = value; UInt1 = value; }
        public v64(uint a0, uint a1) : this() { UInt0 = a0; UInt1 = a1; }
        public v64(int value) : this() { SInt0 = value; SInt1 = value; }
        public v64(int a0, int a1) : this() { SInt0 = a0; SInt1 = a1; }
        public v64(ulong value) : this() { ULong0 = value; }
        public v64(long value) : this() { SLong0 = value; }
        public v64(float value) : this() { Float0 = value; Float1 = value; }
        public v64(float a0, float a1) : this() { Float0 = a0; Float1 = a1; }
        public v64(double value) : this() { Double0 = value; }
    }
    [StructLayout(LayoutKind.Explicit, Size = 16)]
    public struct v128
    {
        [FieldOffset(0)] public byte Byte0;
        [FieldOffset(1)] public byte Byte1;
        [FieldOffset(2)] public byte Byte2;
        [FieldOffset(3)] public byte Byte3;
        [FieldOffset(4)] public byte Byte4;
        [FieldOffset(5)] public byte Byte5;
        [FieldOffset(6)] public byte Byte6;
        [FieldOffset(7)] public byte Byte7;
        [FieldOffset(8)] public byte Byte8;
        [FieldOffset(9)] public byte Byte9;
        [FieldOffset(10)] public byte Byte10;
        [FieldOffset(11)] public byte Byte11;
        [FieldOffset(12)] public byte Byte12;
        [FieldOffset(13)] public byte Byte13;
        [FieldOffset(14)] public byte Byte14;
        [FieldOffset(15)] public byte Byte15;
        [FieldOffset(0)] public sbyte SByte0;
        [FieldOffset(1)] public sbyte SByte1;
        [FieldOffset(2)] public sbyte SByte2;
        [FieldOffset(3)] public sbyte SByte3;
        [FieldOffset(4)] public sbyte SByte4;
        [FieldOffset(5)] public sbyte SByte5;
        [FieldOffset(6)] public sbyte SByte6;
        [FieldOffset(7)] public sbyte SByte7;
        [FieldOffset(8)] public sbyte SByte8;
        [FieldOffset(9)] public sbyte SByte9;
        [FieldOffset(10)] public sbyte SByte10;
        [FieldOffset(11)] public sbyte SByte11;
        [FieldOffset(12)] public sbyte SByte12;
        [FieldOffset(13)] public sbyte SByte13;
        [FieldOffset(14)] public sbyte SByte14;
        [FieldOffset(15)] public sbyte SByte15;
        [FieldOffset(0)] public ushort UShort0;
        [FieldOffset(2)] public ushort UShort1;
        [FieldOffset(4)] public ushort UShort2;
        [FieldOffset(6)] public ushort UShort3;
        [FieldOffset(8)] public ushort UShort4;
        [FieldOffset(10)] public ushort UShort5;
        [FieldOffset(12)] public ushort UShort6;
        [FieldOffset(14)] public ushort UShort7;
        [FieldOffset(0)] public short SShort0;
        [FieldOffset(2)] public short SShort1;
        [FieldOffset(4)] public short SShort2;
        [FieldOffset(6)] public short SShort3;
        [FieldOffset(8)] public short SShort4;
        [FieldOffset(10)] public short SShort5;
        [FieldOffset(12)] public short SShort6;
        [FieldOffset(14)] public short SShort7;
        [FieldOffset(0)] public uint UInt0;
        [FieldOffset(4)] public uint UInt1;
        [FieldOffset(8)] public uint UInt2;
        [FieldOffset(12)] public uint UInt3;
        [FieldOffset(0)] public int SInt0;
        [FieldOffset(4)] public int SInt1;
        [FieldOffset(8)] public int SInt2;
        [FieldOffset(12)] public int SInt3;
        [FieldOffset(0)] public ulong ULong0;
        [FieldOffset(8)] public ulong ULong1;
        [FieldOffset(0)] public long SLong0;
        [FieldOffset(8)] public long SLong1;
        [FieldOffset(0)] public float Float0;
        [FieldOffset(4)] public float Float1;
        [FieldOffset(8)] public float Float2;
        [FieldOffset(12)] public float Float3;
        [FieldOffset(0)] public double Double0;
        [FieldOffset(8)] public double Double1;
        [FieldOffset(0)] public v64 Lo64;
        [FieldOffset(8)] public v64 Hi64;
        public v128(byte value) : this() { Byte0 = value; Byte1 = value; Byte2 = value; Byte3 = value; Byte4 = value; Byte5 = value; Byte6 = value; Byte7 = value; Byte8 = value; Byte9 = value; Byte10 = value; Byte11 = value; Byte12 = value; Byte13 = value; Byte14 = value; Byte15 = value; }
        public v128(byte a0, byte a1, byte a2, byte a3, byte a4, byte a5, byte a6, byte a7, byte a8, byte a9, byte a10, byte a11, byte a12, byte a13, byte a14, byte a15) : this() { Byte0 = a0; Byte1 = a1; Byte2 = a2; Byte3 = a3; Byte4 = a4; Byte5 = a5; Byte6 = a6; Byte7 = a7; Byte8 = a8; Byte9 = a9; Byte10 = a10; Byte11 = a11; Byte12 = a12; Byte13 = a13; Byte14 = a14; Byte15 = a15; }
        public v128(sbyte value) : this() { SByte0 = value; SByte1 = value; SByte2 = value; SByte3 = value; SByte4 = value; SByte5 = value; SByte6 = value; SByte7 = value; SByte8 = value; SByte9 = value; SByte10 = value; SByte11 = value; SByte12 = value; SByte13 = value; SByte14 = value; SByte15 = value; }
        public v128(sbyte a0, sbyte a1, sbyte a2, sbyte a3, sbyte a4, sbyte a5, sbyte a6, sbyte a7, sbyte a8, sbyte a9, sbyte a10, sbyte a11, sbyte a12, sbyte a13, sbyte a14, sbyte a15) : this() { SByte0 = a0; SByte1 = a1; SByte2 = a2; SByte3 = a3; SByte4 = a4; SByte5 = a5; SByte6 = a6; SByte7 = a7; SByte8 = a8; SByte9 = a9; SByte10 = a10; SByte11 = a11; SByte12 = a12; SByte13 = a13; SByte14 = a14; SByte15 = a15; }
        public v128(ushort value) : this() { UShort0 = value; UShort1 = value; UShort2 = value; UShort3 = value; UShort4 = value; UShort5 = value; UShort6 = value; UShort7 = value; }
        public v128(ushort a0, ushort a1, ushort a2, ushort a3, ushort a4, ushort a5, ushort a6, ushort a7) : this() { UShort0 = a0; UShort1 = a1; UShort2 = a2; UShort3 = a3; UShort4 = a4; UShort5 = a5; UShort6 = a6; UShort7 = a7; }
        public v128(short value) : this() { SShort0 = value; SShort1 = value; SShort2 = value; SShort3 = value; SShort4 = value; SShort5 = value; SShort6 = value; SShort7 = value; }
        public v128(short a0, short a1, short a2, short a3, short a4, short a5, short a6, short a7) : this() { SShort0 = a0; SShort1 = a1; SShort2 = a2; SShort3 = a3; SShort4 = a4; SShort5 = a5; SShort6 = a6; SShort7 = a7; }
        public v128(uint value) : this() { UInt0 = value; UInt1 = value; UInt2 = value; UInt3 = value; }
        public v128(uint a0, uint a1, uint a2, uint a3) : this() { UInt0 = a0; UInt1 = a1; UInt2 = a2; UInt3 = a3; }
        public v128(int value) : this() { SInt0 = value; SInt1 = value; SInt2 = value; SInt3 = value; }
        public v128(int a0, int a1, int a2, int a3) : this() { SInt0 = a0; SInt1 = a1; SInt2 = a2; SInt3 = a3; }
        public v128(ulong value) : this() { ULong0 = value; ULong1 = value; }
        public v128(ulong a0, ulong a1) : this() { ULong0 = a0; ULong1 = a1; }
        public v128(long value) : this() { SLong0 = value; SLong1 = value; }
        public v128(long a0, long a1) : this() { SLong0 = a0; SLong1 = a1; }
        public v128(float value) : this() { Float0 = value; Float1 = value; Float2 = value; Float3 = value; }
        public v128(float a0, float a1, float a2, float a3) : this() { Float0 = a0; Float1 = a1; Float2 = a2; Float3 = a3; }
        public v128(double value) : this() { Double0 = value; Double1 = value; }
        public v128(double a0, double a1) : this() { Double0 = a0; Double1 = a1; }
        public v128(v64 lo, v64 hi) : this() { Lo64 = lo; Hi64 = hi; }
    }
    [StructLayout(LayoutKind.Explicit, Size = 32)]
    public struct v256
    {
        [FieldOffset(0)] public byte Byte0;
        [FieldOffset(1)] public byte Byte1;
        [FieldOffset(2)] public byte Byte2;
        [FieldOffset(3)] public byte Byte3;
        [FieldOffset(4)] public byte Byte4;
        [FieldOffset(5)] public byte Byte5;
        [FieldOffset(6)] public byte Byte6;
        [FieldOffset(7)] public byte Byte7;
        [FieldOffset(8)] public byte Byte8;
        [FieldOffset(9)] public byte Byte9;
        [FieldOffset(10)] public byte Byte10;
        [FieldOffset(11)] public byte Byte11;
        [FieldOffset(12)] public byte Byte12;
        [FieldOffset(13)] public byte Byte13;
        [FieldOffset(14)] public byte Byte14;
        [FieldOffset(15)] public byte Byte15;
        [FieldOffset(16)] public byte Byte16;
        [FieldOffset(17)] public byte Byte17;
        [FieldOffset(18)] public byte Byte18;
        [FieldOffset(19)] public byte Byte19;
        [FieldOffset(20)] public byte Byte20;
        [FieldOffset(21)] public byte Byte21;
        [FieldOffset(22)] public byte Byte22;
        [FieldOffset(23)] public byte Byte23;
        [FieldOffset(24)] public byte Byte24;
        [FieldOffset(25)] public byte Byte25;
        [FieldOffset(26)] public byte Byte26;
        [FieldOffset(27)] public byte Byte27;
        [FieldOffset(28)] public byte Byte28;
        [FieldOffset(29)] public byte Byte29;
        [FieldOffset(30)] public byte Byte30;
        [FieldOffset(31)] public byte Byte31;
        [FieldOffset(0)] public sbyte SByte0;
        [FieldOffset(1)] public sbyte SByte1;
        [FieldOffset(2)] public sbyte SByte2;
        [FieldOffset(3)] public sbyte SByte3;
        [FieldOffset(4)] public sbyte SByte4;
        [FieldOffset(5)] public sbyte SByte5;
        [FieldOffset(6)] public sbyte SByte6;
        [FieldOffset(7)] public sbyte SByte7;
        [FieldOffset(8)] public sbyte SByte8;
        [FieldOffset(9)] public sbyte SByte9;
        [FieldOffset(10)] public sbyte SByte10;
        [FieldOffset(11)] public sbyte SByte11;
        [FieldOffset(12)] public sbyte SByte12;
        [FieldOffset(13)] public sbyte SByte13;
        [FieldOffset(14)] public sbyte SByte14;
        [FieldOffset(15)] public sbyte SByte15;
        [FieldOffset(16)] public sbyte SByte16;
        [FieldOffset(17)] public sbyte SByte17;
        [FieldOffset(18)] public sbyte SByte18;
        [FieldOffset(19)] public sbyte SByte19;
        [FieldOffset(20)] public sbyte SByte20;
        [FieldOffset(21)] public sbyte SByte21;
        [FieldOffset(22)] public sbyte SByte22;
        [FieldOffset(23)] public sbyte SByte23;
        [FieldOffset(24)] public sbyte SByte24;
        [FieldOffset(25)] public sbyte SByte25;
        [FieldOffset(26)] public sbyte SByte26;
        [FieldOffset(27)] public sbyte SByte27;
        [FieldOffset(28)] public sbyte SByte28;
        [FieldOffset(29)] public sbyte SByte29;
        [FieldOffset(30)] public sbyte SByte30;
        [FieldOffset(31)] public sbyte SByte31;
        [FieldOffset(0)] public ushort UShort0;
        [FieldOffset(2)] public ushort UShort1;
        [FieldOffset(4)] public ushort UShort2;
        [FieldOffset(6)] public ushort UShort3;
        [FieldOffset(8)] public ushort UShort4;
        [FieldOffset(10)] public ushort UShort5;
        [FieldOffset(12)] public ushort UShort6;
        [FieldOffset(14)] public ushort UShort7;
        [FieldOffset(16)] public ushort UShort8;
        [FieldOffset(18)] public ushort UShort9;
        [FieldOffset(20)] public ushort UShort10;
        [FieldOffset(22)] public ushort UShort11;
        [FieldOffset(24)] public ushort UShort12;
        [FieldOffset(26)] public ushort UShort13;
        [FieldOffset(28)] public ushort UShort14;
        [FieldOffset(30)] public ushort UShort15;
        [FieldOffset(0)] public short SShort0;
        [FieldOffset(2)] public short SShort1;
        [FieldOffset(4)] public short SShort2;
        [FieldOffset(6)] public short SShort3;
        [FieldOffset(8)] public short SShort4;
        [FieldOffset(10)] public short SShort5;
        [FieldOffset(12)] public short SShort6;
        [FieldOffset(14)] public short SShort7;
        [FieldOffset(16)] public short SShort8;
        [FieldOffset(18)] public short SShort9;
        [FieldOffset(20)] public short SShort10;
        [FieldOffset(22)] public short SShort11;
        [FieldOffset(24)] public short SShort12;
        [FieldOffset(26)] public short SShort13;
        [FieldOffset(28)] public short SShort14;
        [FieldOffset(30)] public short SShort15;
        [FieldOffset(0)] public uint UInt0;
        [FieldOffset(4)] public uint UInt1;
        [FieldOffset(8)] public uint UInt2;
        [FieldOffset(12)] public uint UInt3;
        [FieldOffset(16)] public uint UInt4;
        [FieldOffset(20)] public uint UInt5;
        [FieldOffset(24)] public uint UInt6;
        [FieldOffset(28)] public uint UInt7;
        [FieldOffset(0)] public int SInt0;
        [FieldOffset(4)] public int SInt1;
        [FieldOffset(8)] public int SInt2;
        [FieldOffset(12)] public int SInt3;
        [FieldOffset(16)] public int SInt4;
        [FieldOffset(20)] public int SInt5;
        [FieldOffset(24)] public int SInt6;
        [FieldOffset(28)] public int SInt7;
        [FieldOffset(0)] public ulong ULong0;
        [FieldOffset(8)] public ulong ULong1;
        [FieldOffset(16)] public ulong ULong2;
        [FieldOffset(24)] public ulong ULong3;
        [FieldOffset(0)] public long SLong0;
        [FieldOffset(8)] public long SLong1;
        [FieldOffset(16)] public long SLong2;
        [FieldOffset(24)] public long SLong3;
        [FieldOffset(0)] public float Float0;
        [FieldOffset(4)] public float Float1;
        [FieldOffset(8)] public float Float2;
        [FieldOffset(12)] public float Float3;
        [FieldOffset(16)] public float Float4;
        [FieldOffset(20)] public float Float5;
        [FieldOffset(24)] public float Float6;
        [FieldOffset(28)] public float Float7;
        [FieldOffset(0)] public double Double0;
        [FieldOffset(8)] public double Double1;
        [FieldOffset(16)] public double Double2;
        [FieldOffset(24)] public double Double3;
        [FieldOffset(0)] public v128 Lo128;
        [FieldOffset(16)] public v128 Hi128;
        public v256(byte value) : this() { Byte0 = value; Byte1 = value; Byte2 = value; Byte3 = value; Byte4 = value; Byte5 = value; Byte6 = value; Byte7 = value; Byte8 = value; Byte9 = value; Byte10 = value; Byte11 = value; Byte12 = value; Byte13 = value; Byte14 = value; Byte15 = value; Byte16 = value; Byte17 = value; Byte18 = value; Byte19 = value; Byte20 = value; Byte21 = value; Byte22 = value; Byte23 = value; Byte24 = value; Byte25 = value; Byte26 = value; Byte27 = value; Byte28 = value; Byte29 = value; Byte30 = value; Byte31 = value; }
        public v256(byte a0, byte a1, byte a2, byte a3, byte a4, byte a5, byte a6, byte a7, byte a8, byte a9, byte a10, byte a11, byte a12, byte a13, byte a14, byte a15, byte a16, byte a17, byte a18, byte a19, byte a20, byte a21, byte a22, byte a23, byte a24, byte a25, byte a26, byte a27, byte a28, byte a29, byte a30, byte a31) : this() { Byte0 = a0; Byte1 = a1; Byte2 = a2; Byte3 = a3; Byte4 = a4; Byte5 = a5; Byte6 = a6; Byte7 = a7; Byte8 = a8; Byte9 = a9; Byte10 = a10; Byte11 = a11; Byte12 = a12; Byte13 = a13; Byte14 = a14; Byte15 = a15; Byte16 = a16; Byte17 = a17; Byte18 = a18; Byte19 = a19; Byte20 = a20; Byte21 = a21; Byte22 = a22; Byte23 = a23; Byte24 = a24; Byte25 = a25; Byte26 = a26; Byte27 = a27; Byte28 = a28; Byte29 = a29; Byte30 = a30; Byte31 = a31; }
        public v256(sbyte value) : this() { SByte0 = value; SByte1 = value; SByte2 = value; SByte3 = value; SByte4 = value; SByte5 = value; SByte6 = value; SByte7 = value; SByte8 = value; SByte9 = value; SByte10 = value; SByte11 = value; SByte12 = value; SByte13 = value; SByte14 = value; SByte15 = value; SByte16 = value; SByte17 = value; SByte18 = value; SByte19 = value; SByte20 = value; SByte21 = value; SByte22 = value; SByte23 = value; SByte24 = value; SByte25 = value; SByte26 = value; SByte27 = value; SByte28 = value; SByte29 = value; SByte30 = value; SByte31 = value; }
        public v256(sbyte a0, sbyte a1, sbyte a2, sbyte a3, sbyte a4, sbyte a5, sbyte a6, sbyte a7, sbyte a8, sbyte a9, sbyte a10, sbyte a11, sbyte a12, sbyte a13, sbyte a14, sbyte a15, sbyte a16, sbyte a17, sbyte a18, sbyte a19, sbyte a20, sbyte a21, sbyte a22, sbyte a23, sbyte a24, sbyte a25, sbyte a26, sbyte a27, sbyte a28, sbyte a29, sbyte a30, sbyte a31) : this() { SByte0 = a0; SByte1 = a1; SByte2 = a2; SByte3 = a3; SByte4 = a4; SByte5 = a5; SByte6 = a6; SByte7 = a7; SByte8 = a8; SByte9 = a9; SByte10 = a10; SByte11 = a11; SByte12 = a12; SByte13 = a13; SByte14 = a14; SByte15 = a15; SByte16 = a16; SByte17 = a17; SByte18 = a18; SByte19 = a19; SByte20 = a20; SByte21 = a21; SByte22 = a22; SByte23 = a23; SByte24 = a24; SByte25 = a25; SByte26 = a26; SByte27 = a27; SByte28 = a28; SByte29 = a29; SByte30 = a30; SByte31 = a31; }
        public v256(ushort value) : this() { UShort0 = value; UShort1 = value; UShort2 = value; UShort3 = value; UShort4 = value; UShort5 = value; UShort6 = value; UShort7 = value; UShort8 = value; UShort9 = value; UShort10 = value; UShort11 = value; UShort12 = value; UShort13 = value; UShort14 = value; UShort15 = value; }
        public v256(ushort a0, ushort a1, ushort a2, ushort a3, ushort a4, ushort a5, ushort a6, ushort a7, ushort a8, ushort a9, ushort a10, ushort a11, ushort a12, ushort a13, ushort a14, ushort a15) : this() { UShort0 = a0; UShort1 = a1; UShort2 = a2; UShort3 = a3; UShort4 = a4; UShort5 = a5; UShort6 = a6; UShort7 = a7; UShort8 = a8; UShort9 = a9; UShort10 = a10; UShort11 = a11; UShort12 = a12; UShort13 = a13; UShort14 = a14; UShort15 = a15; }
        public v256(short value) : this() { SShort0 = value; SShort1 = value; SShort2 = value; SShort3 = value; SShort4 = value; SShort5 = value; SShort6 = value; SShort7 = value; SShort8 = value; SShort9 = value; SShort10 = value; SShort11 = value; SShort12 = value; SShort13 = value; SShort14 = value; SShort15 = value; }
        public v256(short a0, short a1, short a2, short a3, short a4, short a5, short a6, short a7, short a8, short a9, short a10, short a11, short a12, short a13, short a14, short a15) : this() { SShort0 = a0; SShort1 = a1; SShort2 = a2; SShort3 = a3; SShort4 = a4; SShort5 = a5; SShort6 = a6; SShort7 = a7; SShort8 = a8; SShort9 = a9; SShort10 = a10; SShort11 = a11; SShort12 = a12; SShort13 = a13; SShort14 = a14; SShort15 = a15; }
        public v256(uint value) : this() { UInt0 = value; UInt1 = value; UInt2 = value; UInt3 = value; UInt4 = value; UInt5 = value; UInt6 = value; UInt7 = value; }
        public v256(uint a0, uint a1, uint a2, uint a3, uint a4, uint a5, uint a6, uint a7) : this() { UInt0 = a0; UInt1 = a1; UInt2 = a2; UInt3 = a3; UInt4 = a4; UInt5 = a5; UInt6 = a6; UInt7 = a7; }
        public v256(int value) : this() { SInt0 = value; SInt1 = value; SInt2 = value; SInt3 = value; SInt4 = value; SInt5 = value; SInt6 = value; SInt7 = value; }
        public v256(int a0, int a1, int a2, int a3, int a4, int a5, int a6, int a7) : this() { SInt0 = a0; SInt1 = a1; SInt2 = a2; SInt3 = a3; SInt4 = a4; SInt5 = a5; SInt6 = a6; SInt7 = a7; }
        public v256(ulong value) : this() { ULong0 = value; ULong1 = value; ULong2 = value; ULong3 = value; }
        public v256(ulong a0, ulong a1, ulong a2, ulong a3) : this() { ULong0 = a0; ULong1 = a1; ULong2 = a2; ULong3 = a3; }
        public v256(long value) : this() { SLong0 = value; SLong1 = value; SLong2 = value; SLong3 = value; }
        public v256(long a0, long a1, long a2, long a3) : this() { SLong0 = a0; SLong1 = a1; SLong2 = a2; SLong3 = a3; }
        public v256(float value) : this() { Float0 = value; Float1 = value; Float2 = value; Float3 = value; Float4 = value; Float5 = value; Float6 = value; Float7 = value; }
        public v256(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7) : this() { Float0 = a0; Float1 = a1; Float2 = a2; Float3 = a3; Float4 = a4; Float5 = a5; Float6 = a6; Float7 = a7; }
        public v256(double value) : this() { Double0 = value; Double1 = value; Double2 = value; Double3 = value; }
        public v256(double a0, double a1, double a2, double a3) : this() { Double0 = a0; Double1 = a1; Double2 = a2; Double3 = a3; }
        public v256(v128 lo, v128 hi) : this() { Lo128 = lo; Hi128 = hi; }
    }

    public static unsafe partial class X86
    {
        static readonly bool Off = Environment.GetEnvironmentVariable("STANDIN_NOSIMD") == "1";
        static Exception No(string name) => new NotSupportedException(name + " is not in the stand-in; add it to gen_intrinsics.py");
        static void Aligned(void* at, int bytes) { if (((ulong)at & (ulong)(bytes - 1)) != 0) throw new AccessViolationException("An aligned load or store of " + bytes + " bytes was given the address " + ((ulong)at).ToString("X")); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static Vector128<T> V<T>(v128 a) => Unsafe.As<v128, Vector128<T>>(ref a);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static Vector256<T> V<T>(v256 a) => Unsafe.As<v256, Vector256<T>>(ref a);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static v128 R<T>(Vector128<T> a) => Unsafe.As<Vector128<T>, v128>(ref a);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static v256 R<T>(Vector256<T> a) => Unsafe.As<Vector256<T>, v256>(ref a);

        public static class Sse
        {
            public static bool IsSseSupported => !Off && N.Sse.IsSupported;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 add_ps(v128 a, v128 b) => R(N.Sse.Add(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 sub_ps(v128 a, v128 b) => R(N.Sse.Subtract(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 mul_ps(v128 a, v128 b) => R(N.Sse.Multiply(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 div_ps(v128 a, v128 b) => R(N.Sse.Divide(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 min_ps(v128 a, v128 b) => R(N.Sse.Min(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 max_ps(v128 a, v128 b) => R(N.Sse.Max(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 and_ps(v128 a, v128 b) => R(N.Sse.And(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 or_ps(v128 a, v128 b) => R(N.Sse.Or(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 xor_ps(v128 a, v128 b) => R(N.Sse.Xor(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 andnot_ps(v128 a, v128 b) => R(N.Sse.AndNot(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 unpacklo_ps(v128 a, v128 b) => R(N.Sse.UnpackLow(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 unpackhi_ps(v128 a, v128 b) => R(N.Sse.UnpackHigh(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cmpeq_ps(v128 a, v128 b) => R(N.Sse.CompareEqual(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cmpgt_ps(v128 a, v128 b) => R(N.Sse.CompareGreaterThan(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cmpge_ps(v128 a, v128 b) => R(N.Sse.CompareGreaterThanOrEqual(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cmplt_ps(v128 a, v128 b) => R(N.Sse.CompareLessThan(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cmple_ps(v128 a, v128 b) => R(N.Sse.CompareLessThanOrEqual(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cmpneq_ps(v128 a, v128 b) => R(N.Sse.CompareNotEqual(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 movelh_ps(v128 a, v128 b) => R(N.Sse.MoveLowToHigh(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 movehl_ps(v128 a, v128 b) => R(N.Sse.MoveHighToLow(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 sqrt_ps(v128 a) => R(N.Sse.Sqrt(V<float>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int movemask_ps(v128 a) => N.Sse.MoveMask(V<float>(a));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 set1_ps(float a) => new v128(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 set_ps(float e3, float e2, float e1, float e0) => new v128(e0, e1, e2, e3);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 setzero_ps() => default;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 loadu_ps(void* at) => *(v128*)at;
            public static v128 load_ps(void* at) { Aligned(at, 16); return *(v128*)at; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static void storeu_ps(void* at, v128 a) => *(v128*)at = a;
            public static void store_ps(void* at, v128 a) { Aligned(at, 16); *(v128*)at = a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 shuffle_ps(v128 a, v128 b, int imm8) => R(N.Sse.Shuffle(V<float>(a), V<float>(b), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int cvtss_si32(v128 a) => N.Sse.ConvertToInt32(V<float>(a));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float cvtss_f32(v128 a) => a.Float0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 add_ss(v128 a, v128 b) => R(N.Sse.AddScalar(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int SHUFFLE(int d, int c, int b, int a) => (a & 3) | ((b & 3) << 2) | ((c & 3) << 4) | ((d & 3) << 6);
        }
        public static class Sse2
        {
            public static bool IsSse2Supported => !Off && N.Sse2.IsSupported;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 add_epi8(v128 a, v128 b) => R(N.Sse2.Add(V<sbyte>(a), V<sbyte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 sub_epi8(v128 a, v128 b) => R(N.Sse2.Subtract(V<sbyte>(a), V<sbyte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 add_epi16(v128 a, v128 b) => R(N.Sse2.Add(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 sub_epi16(v128 a, v128 b) => R(N.Sse2.Subtract(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 add_epi32(v128 a, v128 b) => R(N.Sse2.Add(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 sub_epi32(v128 a, v128 b) => R(N.Sse2.Subtract(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 add_epi64(v128 a, v128 b) => R(N.Sse2.Add(V<long>(a), V<long>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 sub_epi64(v128 a, v128 b) => R(N.Sse2.Subtract(V<long>(a), V<long>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 adds_epi8(v128 a, v128 b) => R(N.Sse2.AddSaturate(V<sbyte>(a), V<sbyte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 subs_epi8(v128 a, v128 b) => R(N.Sse2.SubtractSaturate(V<sbyte>(a), V<sbyte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 adds_epu8(v128 a, v128 b) => R(N.Sse2.AddSaturate(V<byte>(a), V<byte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 subs_epu8(v128 a, v128 b) => R(N.Sse2.SubtractSaturate(V<byte>(a), V<byte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 adds_epi16(v128 a, v128 b) => R(N.Sse2.AddSaturate(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 subs_epi16(v128 a, v128 b) => R(N.Sse2.SubtractSaturate(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 adds_epu16(v128 a, v128 b) => R(N.Sse2.AddSaturate(V<ushort>(a), V<ushort>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 subs_epu16(v128 a, v128 b) => R(N.Sse2.SubtractSaturate(V<ushort>(a), V<ushort>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cmpeq_epi8(v128 a, v128 b) => R(N.Sse2.CompareEqual(V<sbyte>(a), V<sbyte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cmpgt_epi8(v128 a, v128 b) => R(N.Sse2.CompareGreaterThan(V<sbyte>(a), V<sbyte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 unpacklo_epi8(v128 a, v128 b) => R(N.Sse2.UnpackLow(V<sbyte>(a), V<sbyte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 unpackhi_epi8(v128 a, v128 b) => R(N.Sse2.UnpackHigh(V<sbyte>(a), V<sbyte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cmpeq_epi16(v128 a, v128 b) => R(N.Sse2.CompareEqual(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cmpgt_epi16(v128 a, v128 b) => R(N.Sse2.CompareGreaterThan(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 unpacklo_epi16(v128 a, v128 b) => R(N.Sse2.UnpackLow(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 unpackhi_epi16(v128 a, v128 b) => R(N.Sse2.UnpackHigh(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cmpeq_epi32(v128 a, v128 b) => R(N.Sse2.CompareEqual(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cmpgt_epi32(v128 a, v128 b) => R(N.Sse2.CompareGreaterThan(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 unpacklo_epi32(v128 a, v128 b) => R(N.Sse2.UnpackLow(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 unpackhi_epi32(v128 a, v128 b) => R(N.Sse2.UnpackHigh(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 unpacklo_epi64(v128 a, v128 b) => R(N.Sse2.UnpackLow(V<long>(a), V<long>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 unpackhi_epi64(v128 a, v128 b) => R(N.Sse2.UnpackHigh(V<long>(a), V<long>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 mullo_epi16(v128 a, v128 b) => R(N.Sse2.MultiplyLow(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 mulhi_epi16(v128 a, v128 b) => R(N.Sse2.MultiplyHigh(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 mulhi_epu16(v128 a, v128 b) => R(N.Sse2.MultiplyHigh(V<ushort>(a), V<ushort>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 madd_epi16(v128 a, v128 b) => R(N.Sse2.MultiplyAddAdjacent(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 mul_epu32(v128 a, v128 b) => R(N.Sse2.Multiply(V<uint>(a), V<uint>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 avg_epu8(v128 a, v128 b) => R(N.Sse2.Average(V<byte>(a), V<byte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 avg_epu16(v128 a, v128 b) => R(N.Sse2.Average(V<ushort>(a), V<ushort>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 sad_epu8(v128 a, v128 b) => R(N.Sse2.SumAbsoluteDifferences(V<byte>(a), V<byte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 packs_epi16(v128 a, v128 b) => R(N.Sse2.PackSignedSaturate(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 packs_epi32(v128 a, v128 b) => R(N.Sse2.PackSignedSaturate(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 packus_epi16(v128 a, v128 b) => R(N.Sse2.PackUnsignedSaturate(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 min_epu8(v128 a, v128 b) => R(N.Sse2.Min(V<byte>(a), V<byte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 max_epu8(v128 a, v128 b) => R(N.Sse2.Max(V<byte>(a), V<byte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 min_epi16(v128 a, v128 b) => R(N.Sse2.Min(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 max_epi16(v128 a, v128 b) => R(N.Sse2.Max(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 slli_epi16(v128 a, int imm8) => R(N.Sse2.ShiftLeftLogical(V<short>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 srli_epi16(v128 a, int imm8) => R(N.Sse2.ShiftRightLogical(V<short>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 sll_epi16(v128 a, v128 count) => R(N.Sse2.ShiftLeftLogical(V<short>(a), V<short>(count)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 srl_epi16(v128 a, v128 count) => R(N.Sse2.ShiftRightLogical(V<short>(a), V<short>(count)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 slli_epi32(v128 a, int imm8) => R(N.Sse2.ShiftLeftLogical(V<int>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 srli_epi32(v128 a, int imm8) => R(N.Sse2.ShiftRightLogical(V<int>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 sll_epi32(v128 a, v128 count) => R(N.Sse2.ShiftLeftLogical(V<int>(a), V<int>(count)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 srl_epi32(v128 a, v128 count) => R(N.Sse2.ShiftRightLogical(V<int>(a), V<int>(count)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 slli_epi64(v128 a, int imm8) => R(N.Sse2.ShiftLeftLogical(V<long>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 srli_epi64(v128 a, int imm8) => R(N.Sse2.ShiftRightLogical(V<long>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 sll_epi64(v128 a, v128 count) => R(N.Sse2.ShiftLeftLogical(V<long>(a), V<long>(count)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 srl_epi64(v128 a, v128 count) => R(N.Sse2.ShiftRightLogical(V<long>(a), V<long>(count)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 srai_epi16(v128 a, int imm8) => R(N.Sse2.ShiftRightArithmetic(V<short>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 srai_epi32(v128 a, int imm8) => R(N.Sse2.ShiftRightArithmetic(V<int>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 shuffle_epi32(v128 a, int imm8) => R(N.Sse2.Shuffle(V<int>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 shufflelo_epi16(v128 a, int imm8) => R(N.Sse2.ShuffleLow(V<short>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 shufflehi_epi16(v128 a, int imm8) => R(N.Sse2.ShuffleHigh(V<short>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 and_si128(v128 a, v128 b) => R(N.Sse2.And(V<byte>(a), V<byte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 or_si128(v128 a, v128 b) => R(N.Sse2.Or(V<byte>(a), V<byte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 xor_si128(v128 a, v128 b) => R(N.Sse2.Xor(V<byte>(a), V<byte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 andnot_si128(v128 a, v128 b) => R(N.Sse2.AndNot(V<byte>(a), V<byte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int movemask_epi8(v128 a) => N.Sse2.MoveMask(V<byte>(a));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cmplt_epi8(v128 a, v128 b) => R(N.Sse2.CompareLessThan(V<sbyte>(a), V<sbyte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cmplt_epi16(v128 a, v128 b) => R(N.Sse2.CompareLessThan(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cmplt_epi32(v128 a, v128 b) => R(N.Sse2.CompareLessThan(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 add_pd(v128 a, v128 b) => R(N.Sse2.Add(V<double>(a), V<double>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 sub_pd(v128 a, v128 b) => R(N.Sse2.Subtract(V<double>(a), V<double>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 mul_pd(v128 a, v128 b) => R(N.Sse2.Multiply(V<double>(a), V<double>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 div_pd(v128 a, v128 b) => R(N.Sse2.Divide(V<double>(a), V<double>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 min_pd(v128 a, v128 b) => R(N.Sse2.Min(V<double>(a), V<double>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 max_pd(v128 a, v128 b) => R(N.Sse2.Max(V<double>(a), V<double>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 and_pd(v128 a, v128 b) => R(N.Sse2.And(V<double>(a), V<double>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 or_pd(v128 a, v128 b) => R(N.Sse2.Or(V<double>(a), V<double>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 xor_pd(v128 a, v128 b) => R(N.Sse2.Xor(V<double>(a), V<double>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 setzero_si128() => default;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 loadu_si128(void* at) => *(v128*)at;
            public static v128 load_si128(void* at) { Aligned(at, 16); return *(v128*)at; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static void storeu_si128(void* at, v128 a) => *(v128*)at = a;
            public static void store_si128(void* at, v128 a) { Aligned(at, 16); *(v128*)at = a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 loadl_epi64(void* at) => new v128(*(ulong*)at, 0ul);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static void storel_epi64(void* at, v128 a) => *(ulong*)at = a.ULong0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 set1_epi8(sbyte a) => new v128(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 set1_epi16(short a) => new v128(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 set1_epi32(int a) => new v128(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 set1_epi64x(long a) => new v128(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 set_epi32(int e3, int e2, int e1, int e0) => new v128(e0, e1, e2, e3);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 setr_epi32(int e3, int e2, int e1, int e0) => new v128(e3, e2, e1, e0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 set_epi64x(long e1, long e0) => new v128(e0, e1);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 set_epi16(short e7, short e6, short e5, short e4, short e3, short e2, short e1, short e0) => new v128(e0, e1, e2, e3, e4, e5, e6, e7);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 set_epi8(sbyte e15, sbyte e14, sbyte e13, sbyte e12, sbyte e11, sbyte e10, sbyte e9, sbyte e8, sbyte e7, sbyte e6, sbyte e5, sbyte e4, sbyte e3, sbyte e2, sbyte e1, sbyte e0) => new v128(e0, e1, e2, e3, e4, e5, e6, e7, e8, e9, e10, e11, e12, e13, e14, e15);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cvtsi32_si128(int a) => new v128(a, 0, 0, 0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cvtsi64x_si128(long a) => new v128(a, 0L);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cvtsi64_si128(long a) => new v128(a, 0L);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int cvtsi128_si32(v128 a) => a.SInt0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static long cvtsi128_si64(v128 a) => a.SLong0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static long cvtsi128_si64x(v128 a) => a.SLong0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cvtepi32_ps(v128 a) => R(N.Sse2.ConvertToVector128Single(V<int>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cvtps_epi32(v128 a) => R(N.Sse2.ConvertToVector128Int32(V<float>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cvttps_epi32(v128 a) => R(N.Sse2.ConvertToVector128Int32WithTruncation(V<float>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 bslli_si128(v128 a, int imm8) => R(N.Sse2.ShiftLeftLogical128BitLane(V<byte>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 bsrli_si128(v128 a, int imm8) => R(N.Sse2.ShiftRightLogical128BitLane(V<byte>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 slli_si128(v128 a, int imm8) => R(N.Sse2.ShiftLeftLogical128BitLane(V<byte>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 srli_si128(v128 a, int imm8) => R(N.Sse2.ShiftRightLogical128BitLane(V<byte>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int extract_epi16(v128 a, int imm8) => N.Sse2.Extract(V<ushort>(a), (byte)imm8);
        }
        public static class Sse3
        {
            public static bool IsSse3Supported => !Off && N.Sse3.IsSupported;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 hadd_ps(v128 a, v128 b) => R(N.Sse3.HorizontalAdd(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 movehdup_ps(v128 a) => R(N.Sse3.MoveHighAndDuplicate(V<float>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 moveldup_ps(v128 a) => R(N.Sse3.MoveLowAndDuplicate(V<float>(a)));
        }
        public static class Ssse3
        {
            public static bool IsSsse3Supported => !Off && N.Ssse3.IsSupported;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 shuffle_epi8(v128 a, v128 b) => R(N.Ssse3.Shuffle(V<sbyte>(a), V<sbyte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 hadd_epi16(v128 a, v128 b) => R(N.Ssse3.HorizontalAdd(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 hadd_epi32(v128 a, v128 b) => R(N.Ssse3.HorizontalAdd(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 sign_epi16(v128 a, v128 b) => R(N.Ssse3.Sign(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 sign_epi32(v128 a, v128 b) => R(N.Ssse3.Sign(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 maddubs_epi16(v128 a, v128 b) => R(N.Ssse3.MultiplyAddAdjacent(V<byte>(a), V<sbyte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 alignr_epi8(v128 a, v128 b, int count) => R(N.Ssse3.AlignRight(V<byte>(a), V<byte>(b), (byte)count));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 abs_epi8(v128 a) => R(N.Ssse3.Abs(V<sbyte>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 abs_epi16(v128 a) => R(N.Ssse3.Abs(V<short>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 abs_epi32(v128 a) => R(N.Ssse3.Abs(V<int>(a)));
        }
        public static class Sse4_1
        {
            public static bool IsSse4_1Supported => !Off && N.Sse41.IsSupported;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 min_epi8(v128 a, v128 b) => R(N.Sse41.Min(V<sbyte>(a), V<sbyte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 max_epi8(v128 a, v128 b) => R(N.Sse41.Max(V<sbyte>(a), V<sbyte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 min_epu16(v128 a, v128 b) => R(N.Sse41.Min(V<ushort>(a), V<ushort>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 max_epu16(v128 a, v128 b) => R(N.Sse41.Max(V<ushort>(a), V<ushort>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 min_epi32(v128 a, v128 b) => R(N.Sse41.Min(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 max_epi32(v128 a, v128 b) => R(N.Sse41.Max(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 min_epu32(v128 a, v128 b) => R(N.Sse41.Min(V<uint>(a), V<uint>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 max_epu32(v128 a, v128 b) => R(N.Sse41.Max(V<uint>(a), V<uint>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 mullo_epi32(v128 a, v128 b) => R(N.Sse41.MultiplyLow(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 mul_epi32(v128 a, v128 b) => R(N.Sse41.Multiply(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 packus_epi32(v128 a, v128 b) => R(N.Sse41.PackUnsignedSaturate(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cmpeq_epi64(v128 a, v128 b) => R(N.Sse41.CompareEqual(V<long>(a), V<long>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 blend_epi16(v128 a, v128 b, int imm8) => R(N.Sse41.Blend(V<short>(a), V<short>(b), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 blendv_epi8(v128 a, v128 b, v128 mask) => R(N.Sse41.BlendVariable(V<byte>(a), V<byte>(b), V<byte>(mask)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cvtepu8_epi16(v128 a) => R(N.Sse41.ConvertToVector128Int16(V<byte>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cvtepi8_epi16(v128 a) => R(N.Sse41.ConvertToVector128Int16(V<sbyte>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cvtepu8_epi32(v128 a) => R(N.Sse41.ConvertToVector128Int32(V<byte>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cvtepi8_epi32(v128 a) => R(N.Sse41.ConvertToVector128Int32(V<sbyte>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cvtepu16_epi32(v128 a) => R(N.Sse41.ConvertToVector128Int32(V<ushort>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cvtepi16_epi32(v128 a) => R(N.Sse41.ConvertToVector128Int32(V<short>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cvtepu32_epi64(v128 a) => R(N.Sse41.ConvertToVector128Int64(V<uint>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cvtepi32_epi64(v128 a) => R(N.Sse41.ConvertToVector128Int64(V<int>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int testz_si128(v128 a, v128 b) => N.Sse41.TestZ(V<byte>(a), V<byte>(b)) ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int testc_si128(v128 a, v128 b) => N.Sse41.TestC(V<byte>(a), V<byte>(b)) ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 blendv_ps(v128 a, v128 b, v128 mask) => R(N.Sse41.BlendVariable(V<float>(a), V<float>(b), V<float>(mask)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 blend_ps(v128 a, v128 b, int imm8) => R(N.Sse41.Blend(V<float>(a), V<float>(b), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int extract_epi32(v128 a, int imm8) => N.Sse41.Extract(V<int>(a), (byte)imm8);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static long extract_epi64(v128 a, int imm8) => N.Sse41.X64.Extract(V<long>(a), (byte)imm8);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static byte extract_epi8(v128 a, int imm8) => N.Sse41.Extract(V<byte>(a), (byte)imm8);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 insert_epi32(v128 a, int i, int imm8) => R(N.Sse41.Insert(V<int>(a), i, (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 floor_ps(v128 a) => R(N.Sse41.Floor(V<float>(a)));
        }
        public static class Sse4_2
        {
            public static bool IsSse4_2Supported => !Off && N.Sse42.IsSupported;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 cmpgt_epi64(v128 a, v128 b) => R(N.Sse42.CompareGreaterThan(V<long>(a), V<long>(b)));
        }
        public static class Avx
        {
            public static bool IsAvxSupported => !Off && N.Avx.IsSupported;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_add_ps(v256 a, v256 b) => R(N.Avx.Add(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_sub_ps(v256 a, v256 b) => R(N.Avx.Subtract(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_mul_ps(v256 a, v256 b) => R(N.Avx.Multiply(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_div_ps(v256 a, v256 b) => R(N.Avx.Divide(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_min_ps(v256 a, v256 b) => R(N.Avx.Min(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_max_ps(v256 a, v256 b) => R(N.Avx.Max(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_and_ps(v256 a, v256 b) => R(N.Avx.And(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_or_ps(v256 a, v256 b) => R(N.Avx.Or(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_xor_ps(v256 a, v256 b) => R(N.Avx.Xor(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_andnot_ps(v256 a, v256 b) => R(N.Avx.AndNot(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_unpacklo_ps(v256 a, v256 b) => R(N.Avx.UnpackLow(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_unpackhi_ps(v256 a, v256 b) => R(N.Avx.UnpackHigh(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_sqrt_ps(v256 a) => R(N.Avx.Sqrt(V<float>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int mm256_movemask_ps(v256 a) => N.Avx.MoveMask(V<float>(a));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_add_pd(v256 a, v256 b) => R(N.Avx.Add(V<double>(a), V<double>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_sub_pd(v256 a, v256 b) => R(N.Avx.Subtract(V<double>(a), V<double>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_mul_pd(v256 a, v256 b) => R(N.Avx.Multiply(V<double>(a), V<double>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_div_pd(v256 a, v256 b) => R(N.Avx.Divide(V<double>(a), V<double>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_min_pd(v256 a, v256 b) => R(N.Avx.Min(V<double>(a), V<double>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_max_pd(v256 a, v256 b) => R(N.Avx.Max(V<double>(a), V<double>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_and_pd(v256 a, v256 b) => R(N.Avx.And(V<double>(a), V<double>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_or_pd(v256 a, v256 b) => R(N.Avx.Or(V<double>(a), V<double>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_xor_pd(v256 a, v256 b) => R(N.Avx.Xor(V<double>(a), V<double>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_andnot_pd(v256 a, v256 b) => R(N.Avx.AndNot(V<double>(a), V<double>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_unpacklo_pd(v256 a, v256 b) => R(N.Avx.UnpackLow(V<double>(a), V<double>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_unpackhi_pd(v256 a, v256 b) => R(N.Avx.UnpackHigh(V<double>(a), V<double>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_sqrt_pd(v256 a) => R(N.Avx.Sqrt(V<double>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int mm256_movemask_pd(v256 a) => N.Avx.MoveMask(V<double>(a));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_setzero_si256() => default;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_setzero_ps() => default;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_set1_ps(float a) => new v256(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_set1_pd(double a) => new v256(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_set1_epi8(byte a) => new v256(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_set1_epi16(short a) => new v256(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_set1_epi32(int a) => new v256(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_set1_epi64x(long a) => new v256(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_set_epi32(int e7, int e6, int e5, int e4, int e3, int e2, int e1, int e0) => new v256(e0, e1, e2, e3, e4, e5, e6, e7);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_setr_epi32(int e7, int e6, int e5, int e4, int e3, int e2, int e1, int e0) => new v256(e7, e6, e5, e4, e3, e2, e1, e0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_set_ps(float e7, float e6, float e5, float e4, float e3, float e2, float e1, float e0) => new v256(e0, e1, e2, e3, e4, e5, e6, e7);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_setr_ps(float e7, float e6, float e5, float e4, float e3, float e2, float e1, float e0) => new v256(e7, e6, e5, e4, e3, e2, e1, e0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_set_epi64x(long e3, long e2, long e1, long e0) => new v256(e0, e1, e2, e3);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_set_epi16(short e15, short e14, short e13, short e12, short e11, short e10, short e9, short e8, short e7, short e6, short e5, short e4, short e3, short e2, short e1, short e0) => new v256(e0, e1, e2, e3, e4, e5, e6, e7, e8, e9, e10, e11, e12, e13, e14, e15);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_setr_epi16(short e15, short e14, short e13, short e12, short e11, short e10, short e9, short e8, short e7, short e6, short e5, short e4, short e3, short e2, short e1, short e0) => new v256(e15, e14, e13, e12, e11, e10, e9, e8, e7, e6, e5, e4, e3, e2, e1, e0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_set_epi8(byte e31, byte e30, byte e29, byte e28, byte e27, byte e26, byte e25, byte e24, byte e23, byte e22, byte e21, byte e20, byte e19, byte e18, byte e17, byte e16, byte e15, byte e14, byte e13, byte e12, byte e11, byte e10, byte e9, byte e8, byte e7, byte e6, byte e5, byte e4, byte e3, byte e2, byte e1, byte e0) => new v256(e0, e1, e2, e3, e4, e5, e6, e7, e8, e9, e10, e11, e12, e13, e14, e15, e16, e17, e18, e19, e20, e21, e22, e23, e24, e25, e26, e27, e28, e29, e30, e31);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_setr_epi8(byte e31, byte e30, byte e29, byte e28, byte e27, byte e26, byte e25, byte e24, byte e23, byte e22, byte e21, byte e20, byte e19, byte e18, byte e17, byte e16, byte e15, byte e14, byte e13, byte e12, byte e11, byte e10, byte e9, byte e8, byte e7, byte e6, byte e5, byte e4, byte e3, byte e2, byte e1, byte e0) => new v256(e31, e30, e29, e28, e27, e26, e25, e24, e23, e22, e21, e20, e19, e18, e17, e16, e15, e14, e13, e12, e11, e10, e9, e8, e7, e6, e5, e4, e3, e2, e1, e0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_loadu_si256(void* at) => *(v256*)at;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_loadu_ps(void* at) => *(v256*)at;
            public static v256 mm256_load_si256(void* at) { Aligned(at, 32); return *(v256*)at; }
            public static v256 mm256_load_ps(void* at) { Aligned(at, 32); return *(v256*)at; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static void mm256_storeu_si256(void* at, v256 a) => *(v256*)at = a;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static void mm256_storeu_ps(void* at, v256 a) => *(v256*)at = a;
            public static void mm256_store_si256(void* at, v256 a) { Aligned(at, 32); *(v256*)at = a; }
            public static void mm256_store_ps(void* at, v256 a) { Aligned(at, 32); *(v256*)at = a; }
            public static void mm256_stream_si256(void* at, v256 a) { Aligned(at, 32); *(v256*)at = a; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 mm256_castsi256_si128(v256 a) => a.Lo128;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 mm256_castps256_ps128(v256 a) => a.Lo128;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_castsi128_si256(v128 a) => new v256(a, default);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_castps128_ps256(v128 a) => new v256(a, default);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_castps_si256(v256 a) => a;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_castsi256_ps(v256 a) => a;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 mm256_extractf128_si256(v256 a, int imm8) => (imm8 & 1) == 0 ? a.Lo128 : a.Hi128;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 mm256_extractf128_ps(v256 a, int imm8) => (imm8 & 1) == 0 ? a.Lo128 : a.Hi128;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_insertf128_si256(v256 a, v128 b, int imm8) => (imm8 & 1) == 0 ? new v256(b, a.Hi128) : new v256(a.Lo128, b);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_insertf128_ps(v256 a, v128 b, int imm8) => (imm8 & 1) == 0 ? new v256(b, a.Hi128) : new v256(a.Lo128, b);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_set_m128i(v128 hi, v128 lo) => new v256(lo, hi);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_set_m128(v128 hi, v128 lo) => new v256(lo, hi);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_permute2f128_si256(v256 a, v256 b, int imm8) => R(N.Avx.Permute2x128(V<byte>(a), V<byte>(b), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_permute2f128_ps(v256 a, v256 b, int imm8) => R(N.Avx.Permute2x128(V<float>(a), V<float>(b), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_blendv_ps(v256 a, v256 b, v256 mask) => R(N.Avx.BlendVariable(V<float>(a), V<float>(b), V<float>(mask)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_blend_ps(v256 a, v256 b, int imm8) => R(N.Avx.Blend(V<float>(a), V<float>(b), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_shuffle_ps(v256 a, v256 b, int imm8) => R(N.Avx.Shuffle(V<float>(a), V<float>(b), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_permute_ps(v256 a, int imm8) => R(N.Avx.Permute(V<float>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_cmp_ps(v256 a, v256 b, int imm8) => R(N.Avx.Compare(V<float>(a), V<float>(b), (N.FloatComparisonMode)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_hadd_ps(v256 a, v256 b) => R(N.Avx.HorizontalAdd(V<float>(a), V<float>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int mm256_testz_si256(v256 a, v256 b) => N.Avx.TestZ(V<byte>(a), V<byte>(b)) ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int mm256_testc_si256(v256 a, v256 b) => N.Avx.TestC(V<byte>(a), V<byte>(b)) ? 1 : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_cvtepi32_ps(v256 a) => R(N.Avx.ConvertToVector256Single(V<int>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_cvtps_epi32(v256 a) => R(N.Avx.ConvertToVector256Int32(V<float>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_cvttps_epi32(v256 a) => R(N.Avx.ConvertToVector256Int32WithTruncation(V<float>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_broadcast_ss(void* at) => new v256(*(float*)at);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_broadcast_ps(void* at) => new v256(*(v128*)at, *(v128*)at);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_maskload_ps(void* at, v256 mask) => R(N.Avx.MaskLoad((float*)at, V<float>(mask)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static void mm256_maskstore_ps(void* at, v256 mask, v256 a) => N.Avx.MaskStore((float*)at, V<float>(mask), V<float>(a));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static void mm256_zeroupper() => _ = 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int mm256_extract_epi32(v256 a, int index) => ((int*)&a)[index & 7];
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static long mm256_extract_epi64(v256 a, int index) => ((long*)&a)[index & 3];
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float mm256_cvtss_f32(v256 a) => a.Float0;
            public enum CMP { EQ_OQ = 0, LT_OS = 1, LE_OS = 2, UNORD_Q = 3, NEQ_UQ = 4, NLT_US = 5, NLE_US = 6, ORD_Q = 7, EQ_UQ = 8, NGE_US = 9, NGT_US = 10, FALSE_OQ = 11, NEQ_OQ = 12, GE_OS = 13, GT_OS = 14, TRUE_UQ = 15, LT_OQ = 17, LE_OQ = 18, GE_OQ = 29, GT_OQ = 30 }
        }
        public static class Avx2
        {
            public static bool IsAvx2Supported => !Off && N.Avx2.IsSupported;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_add_epi8(v256 a, v256 b) => R(N.Avx2.Add(V<sbyte>(a), V<sbyte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_sub_epi8(v256 a, v256 b) => R(N.Avx2.Subtract(V<sbyte>(a), V<sbyte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_add_epi16(v256 a, v256 b) => R(N.Avx2.Add(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_sub_epi16(v256 a, v256 b) => R(N.Avx2.Subtract(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_add_epi32(v256 a, v256 b) => R(N.Avx2.Add(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_sub_epi32(v256 a, v256 b) => R(N.Avx2.Subtract(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_add_epi64(v256 a, v256 b) => R(N.Avx2.Add(V<long>(a), V<long>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_sub_epi64(v256 a, v256 b) => R(N.Avx2.Subtract(V<long>(a), V<long>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_adds_epi8(v256 a, v256 b) => R(N.Avx2.AddSaturate(V<sbyte>(a), V<sbyte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_subs_epi8(v256 a, v256 b) => R(N.Avx2.SubtractSaturate(V<sbyte>(a), V<sbyte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_adds_epu8(v256 a, v256 b) => R(N.Avx2.AddSaturate(V<byte>(a), V<byte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_subs_epu8(v256 a, v256 b) => R(N.Avx2.SubtractSaturate(V<byte>(a), V<byte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_adds_epi16(v256 a, v256 b) => R(N.Avx2.AddSaturate(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_subs_epi16(v256 a, v256 b) => R(N.Avx2.SubtractSaturate(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_adds_epu16(v256 a, v256 b) => R(N.Avx2.AddSaturate(V<ushort>(a), V<ushort>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_subs_epu16(v256 a, v256 b) => R(N.Avx2.SubtractSaturate(V<ushort>(a), V<ushort>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_cmpeq_epi8(v256 a, v256 b) => R(N.Avx2.CompareEqual(V<sbyte>(a), V<sbyte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_cmpgt_epi8(v256 a, v256 b) => R(N.Avx2.CompareGreaterThan(V<sbyte>(a), V<sbyte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_unpacklo_epi8(v256 a, v256 b) => R(N.Avx2.UnpackLow(V<sbyte>(a), V<sbyte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_unpackhi_epi8(v256 a, v256 b) => R(N.Avx2.UnpackHigh(V<sbyte>(a), V<sbyte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_cmpeq_epi16(v256 a, v256 b) => R(N.Avx2.CompareEqual(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_cmpgt_epi16(v256 a, v256 b) => R(N.Avx2.CompareGreaterThan(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_unpacklo_epi16(v256 a, v256 b) => R(N.Avx2.UnpackLow(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_unpackhi_epi16(v256 a, v256 b) => R(N.Avx2.UnpackHigh(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_cmpeq_epi32(v256 a, v256 b) => R(N.Avx2.CompareEqual(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_cmpgt_epi32(v256 a, v256 b) => R(N.Avx2.CompareGreaterThan(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_unpacklo_epi32(v256 a, v256 b) => R(N.Avx2.UnpackLow(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_unpackhi_epi32(v256 a, v256 b) => R(N.Avx2.UnpackHigh(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_unpacklo_epi64(v256 a, v256 b) => R(N.Avx2.UnpackLow(V<long>(a), V<long>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_unpackhi_epi64(v256 a, v256 b) => R(N.Avx2.UnpackHigh(V<long>(a), V<long>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_mullo_epi16(v256 a, v256 b) => R(N.Avx2.MultiplyLow(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_mulhi_epi16(v256 a, v256 b) => R(N.Avx2.MultiplyHigh(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_mulhi_epu16(v256 a, v256 b) => R(N.Avx2.MultiplyHigh(V<ushort>(a), V<ushort>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_madd_epi16(v256 a, v256 b) => R(N.Avx2.MultiplyAddAdjacent(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_mul_epu32(v256 a, v256 b) => R(N.Avx2.Multiply(V<uint>(a), V<uint>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_avg_epu8(v256 a, v256 b) => R(N.Avx2.Average(V<byte>(a), V<byte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_avg_epu16(v256 a, v256 b) => R(N.Avx2.Average(V<ushort>(a), V<ushort>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_sad_epu8(v256 a, v256 b) => R(N.Avx2.SumAbsoluteDifferences(V<byte>(a), V<byte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_packs_epi16(v256 a, v256 b) => R(N.Avx2.PackSignedSaturate(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_packs_epi32(v256 a, v256 b) => R(N.Avx2.PackSignedSaturate(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_packus_epi16(v256 a, v256 b) => R(N.Avx2.PackUnsignedSaturate(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_min_epu8(v256 a, v256 b) => R(N.Avx2.Min(V<byte>(a), V<byte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_max_epu8(v256 a, v256 b) => R(N.Avx2.Max(V<byte>(a), V<byte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_min_epi16(v256 a, v256 b) => R(N.Avx2.Min(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_max_epi16(v256 a, v256 b) => R(N.Avx2.Max(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_slli_epi16(v256 a, int imm8) => R(N.Avx2.ShiftLeftLogical(V<short>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_srli_epi16(v256 a, int imm8) => R(N.Avx2.ShiftRightLogical(V<short>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_sll_epi16(v256 a, v128 count) => R(N.Avx2.ShiftLeftLogical(V<short>(a), V<short>(count)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_srl_epi16(v256 a, v128 count) => R(N.Avx2.ShiftRightLogical(V<short>(a), V<short>(count)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_slli_epi32(v256 a, int imm8) => R(N.Avx2.ShiftLeftLogical(V<int>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_srli_epi32(v256 a, int imm8) => R(N.Avx2.ShiftRightLogical(V<int>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_sll_epi32(v256 a, v128 count) => R(N.Avx2.ShiftLeftLogical(V<int>(a), V<int>(count)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_srl_epi32(v256 a, v128 count) => R(N.Avx2.ShiftRightLogical(V<int>(a), V<int>(count)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_slli_epi64(v256 a, int imm8) => R(N.Avx2.ShiftLeftLogical(V<long>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_srli_epi64(v256 a, int imm8) => R(N.Avx2.ShiftRightLogical(V<long>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_sll_epi64(v256 a, v128 count) => R(N.Avx2.ShiftLeftLogical(V<long>(a), V<long>(count)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_srl_epi64(v256 a, v128 count) => R(N.Avx2.ShiftRightLogical(V<long>(a), V<long>(count)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_srai_epi16(v256 a, int imm8) => R(N.Avx2.ShiftRightArithmetic(V<short>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_srai_epi32(v256 a, int imm8) => R(N.Avx2.ShiftRightArithmetic(V<int>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_shuffle_epi32(v256 a, int imm8) => R(N.Avx2.Shuffle(V<int>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_shufflelo_epi16(v256 a, int imm8) => R(N.Avx2.ShuffleLow(V<short>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_shufflehi_epi16(v256 a, int imm8) => R(N.Avx2.ShuffleHigh(V<short>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_and_si256(v256 a, v256 b) => R(N.Avx2.And(V<byte>(a), V<byte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_or_si256(v256 a, v256 b) => R(N.Avx2.Or(V<byte>(a), V<byte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_xor_si256(v256 a, v256 b) => R(N.Avx2.Xor(V<byte>(a), V<byte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_andnot_si256(v256 a, v256 b) => R(N.Avx2.AndNot(V<byte>(a), V<byte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int mm256_movemask_epi8(v256 a) => N.Avx2.MoveMask(V<byte>(a));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_min_epi8(v256 a, v256 b) => R(N.Avx2.Min(V<sbyte>(a), V<sbyte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_max_epi8(v256 a, v256 b) => R(N.Avx2.Max(V<sbyte>(a), V<sbyte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_min_epu16(v256 a, v256 b) => R(N.Avx2.Min(V<ushort>(a), V<ushort>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_max_epu16(v256 a, v256 b) => R(N.Avx2.Max(V<ushort>(a), V<ushort>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_min_epi32(v256 a, v256 b) => R(N.Avx2.Min(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_max_epi32(v256 a, v256 b) => R(N.Avx2.Max(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_min_epu32(v256 a, v256 b) => R(N.Avx2.Min(V<uint>(a), V<uint>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_max_epu32(v256 a, v256 b) => R(N.Avx2.Max(V<uint>(a), V<uint>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_mullo_epi32(v256 a, v256 b) => R(N.Avx2.MultiplyLow(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_mul_epi32(v256 a, v256 b) => R(N.Avx2.Multiply(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_packus_epi32(v256 a, v256 b) => R(N.Avx2.PackUnsignedSaturate(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_cmpeq_epi64(v256 a, v256 b) => R(N.Avx2.CompareEqual(V<long>(a), V<long>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_blend_epi16(v256 a, v256 b, int imm8) => R(N.Avx2.Blend(V<short>(a), V<short>(b), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_blendv_epi8(v256 a, v256 b, v256 mask) => R(N.Avx2.BlendVariable(V<byte>(a), V<byte>(b), V<byte>(mask)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_cvtepu8_epi16(v128 a) => R(N.Avx2.ConvertToVector256Int16(V<byte>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_cvtepi8_epi16(v128 a) => R(N.Avx2.ConvertToVector256Int16(V<sbyte>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_cvtepu8_epi32(v128 a) => R(N.Avx2.ConvertToVector256Int32(V<byte>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_cvtepi8_epi32(v128 a) => R(N.Avx2.ConvertToVector256Int32(V<sbyte>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_cvtepu16_epi32(v128 a) => R(N.Avx2.ConvertToVector256Int32(V<ushort>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_cvtepi16_epi32(v128 a) => R(N.Avx2.ConvertToVector256Int32(V<short>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_cvtepu32_epi64(v128 a) => R(N.Avx2.ConvertToVector256Int64(V<uint>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_cvtepi32_epi64(v128 a) => R(N.Avx2.ConvertToVector256Int64(V<int>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_cmpgt_epi64(v256 a, v256 b) => R(N.Avx2.CompareGreaterThan(V<long>(a), V<long>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_shuffle_epi8(v256 a, v256 b) => R(N.Avx2.Shuffle(V<sbyte>(a), V<sbyte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_hadd_epi16(v256 a, v256 b) => R(N.Avx2.HorizontalAdd(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_hadd_epi32(v256 a, v256 b) => R(N.Avx2.HorizontalAdd(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_sign_epi16(v256 a, v256 b) => R(N.Avx2.Sign(V<short>(a), V<short>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_sign_epi32(v256 a, v256 b) => R(N.Avx2.Sign(V<int>(a), V<int>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_maddubs_epi16(v256 a, v256 b) => R(N.Avx2.MultiplyAddAdjacent(V<byte>(a), V<sbyte>(b)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_alignr_epi8(v256 a, v256 b, int count) => R(N.Avx2.AlignRight(V<byte>(a), V<byte>(b), (byte)count));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_abs_epi8(v256 a) => R(N.Avx2.Abs(V<sbyte>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_abs_epi16(v256 a) => R(N.Avx2.Abs(V<short>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_abs_epi32(v256 a) => R(N.Avx2.Abs(V<int>(a)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_permutevar8x32_epi32(v256 a, v256 idx) => R(N.Avx2.PermuteVar8x32(V<int>(a), V<int>(idx)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_permutevar8x32_ps(v256 a, v256 idx) => R(N.Avx2.PermuteVar8x32(V<float>(a), V<int>(idx)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_permute4x64_epi64(v256 a, int imm8) => R(N.Avx2.Permute4x64(V<long>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_permute2x128_si256(v256 a, v256 b, int imm8) => R(N.Avx2.Permute2x128(V<byte>(a), V<byte>(b), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_blend_epi32(v256 a, v256 b, int imm8) => R(N.Avx2.Blend(V<int>(a), V<int>(b), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 mm256_extracti128_si256(v256 a, int imm8) => (imm8 & 1) == 0 ? a.Lo128 : a.Hi128;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_inserti128_si256(v256 a, v128 b, int imm8) => (imm8 & 1) == 0 ? new v256(b, a.Hi128) : new v256(a.Lo128, b);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_broadcastsi128_si256(v128 a) => new v256(a, a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_broadcastd_epi32(v128 a) => new v256(a.SInt0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_broadcastw_epi16(v128 a) => new v256(a.SShort0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_broadcastb_epi8(v128 a) => new v256(a.SByte0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_broadcastq_epi64(v128 a) => new v256(a.SLong0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_broadcastss_ps(v128 a) => new v256(a.Float0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_sllv_epi32(v256 a, v256 count) => R(N.Avx2.ShiftLeftLogicalVariable(V<int>(a), V<uint>(count)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_srlv_epi32(v256 a, v256 count) => R(N.Avx2.ShiftRightLogicalVariable(V<int>(a), V<uint>(count)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_sllv_epi64(v256 a, v256 count) => R(N.Avx2.ShiftLeftLogicalVariable(V<long>(a), V<ulong>(count)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_srlv_epi64(v256 a, v256 count) => R(N.Avx2.ShiftRightLogicalVariable(V<long>(a), V<ulong>(count)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_srav_epi32(v256 a, v256 count) => R(N.Avx2.ShiftRightArithmeticVariable(V<int>(a), V<uint>(count)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 sllv_epi32(v128 a, v128 count) => R(N.Avx2.ShiftLeftLogicalVariable(V<int>(a), V<uint>(count)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 srlv_epi32(v128 a, v128 count) => R(N.Avx2.ShiftRightLogicalVariable(V<int>(a), V<uint>(count)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 sllv_epi64(v128 a, v128 count) => R(N.Avx2.ShiftLeftLogicalVariable(V<long>(a), V<ulong>(count)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 srlv_epi64(v128 a, v128 count) => R(N.Avx2.ShiftRightLogicalVariable(V<long>(a), V<ulong>(count)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 srav_epi32(v128 a, v128 count) => R(N.Avx2.ShiftRightArithmeticVariable(V<int>(a), V<uint>(count)));
            public static v256 mm256_i32gather_epi32(void* at, v256 index, int scale) { switch (scale) { case 1: return R(N.Avx2.GatherVector256((int*)at, V<int>(index), 1)); case 2: return R(N.Avx2.GatherVector256((int*)at, V<int>(index), 2)); case 4: return R(N.Avx2.GatherVector256((int*)at, V<int>(index), 4)); case 8: return R(N.Avx2.GatherVector256((int*)at, V<int>(index), 8)); default: throw new ArgumentException("scale"); } }
            public static v256 mm256_i32gather_ps(void* at, v256 index, int scale) { switch (scale) { case 1: return R(N.Avx2.GatherVector256((float*)at, V<int>(index), 1)); case 2: return R(N.Avx2.GatherVector256((float*)at, V<int>(index), 2)); case 4: return R(N.Avx2.GatherVector256((float*)at, V<int>(index), 4)); case 8: return R(N.Avx2.GatherVector256((float*)at, V<int>(index), 8)); default: throw new ArgumentException("scale"); } }
            public static v256 mm256_i32gather_epi64(void* at, v128 index, int scale) { switch (scale) { case 1: return R(N.Avx2.GatherVector256((long*)at, V<int>(index), 1)); case 2: return R(N.Avx2.GatherVector256((long*)at, V<int>(index), 2)); case 4: return R(N.Avx2.GatherVector256((long*)at, V<int>(index), 4)); case 8: return R(N.Avx2.GatherVector256((long*)at, V<int>(index), 8)); default: throw new ArgumentException("scale"); } }
            public static v128 i32gather_epi32(void* at, v128 index, int scale) { switch (scale) { case 1: return R(N.Avx2.GatherVector128((int*)at, V<int>(index), 1)); case 2: return R(N.Avx2.GatherVector128((int*)at, V<int>(index), 2)); case 4: return R(N.Avx2.GatherVector128((int*)at, V<int>(index), 4)); case 8: return R(N.Avx2.GatherVector128((int*)at, V<int>(index), 8)); default: throw new ArgumentException("scale"); } }
            public static v128 i32gather_ps(void* at, v128 index, int scale) { switch (scale) { case 1: return R(N.Avx2.GatherVector128((float*)at, V<int>(index), 1)); case 2: return R(N.Avx2.GatherVector128((float*)at, V<int>(index), 2)); case 4: return R(N.Avx2.GatherVector128((float*)at, V<int>(index), 4)); case 8: return R(N.Avx2.GatherVector128((float*)at, V<int>(index), 8)); default: throw new ArgumentException("scale"); } }
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_maskload_epi32(void* at, v256 mask) => R(N.Avx2.MaskLoad((int*)at, V<int>(mask)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static void mm256_maskstore_epi32(void* at, v256 mask, v256 a) => N.Avx2.MaskStore((int*)at, V<int>(mask), V<int>(a));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_bslli_epi128(v256 a, int imm8) => R(N.Avx2.ShiftLeftLogical128BitLane(V<byte>(a), (byte)imm8));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_bsrli_epi128(v256 a, int imm8) => R(N.Avx2.ShiftRightLogical128BitLane(V<byte>(a), (byte)imm8));
        }
        public static class Fma
        {
            public static bool IsFmaSupported => !Off && N.Fma.IsSupported;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v256 mm256_fmadd_ps(v256 a, v256 b, v256 c) => R(N.Fma.MultiplyAdd(V<float>(a), V<float>(b), V<float>(c)));
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static v128 fmadd_ps(v128 a, v128 b, v128 c) => R(N.Fma.MultiplyAdd(V<float>(a), V<float>(b), V<float>(c)));
        }
        public static class Popcnt
        {
            public static bool IsPopcntSupported => !Off && N.Popcnt.IsSupported;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int popcnt_u32(uint a) => (int)N.Popcnt.PopCount(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int popcnt_u64(ulong a) => (int)N.Popcnt.X64.PopCount(a);
        }
        public static class Bmi1
        {
            public static bool IsBmi1Supported => !Off && N.Bmi1.IsSupported;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static uint tzcnt_u32(uint a) => N.Bmi1.TrailingZeroCount(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static ulong tzcnt_u64(ulong a) => N.Bmi1.X64.TrailingZeroCount(a);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static ulong andn_u64(ulong a, ulong b) => ~a & b;
        }
        public static class Bmi2
        {
            public static bool IsBmi2Supported => !Off && N.Bmi2.IsSupported;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static ulong pext_u64(ulong a, ulong mask) => N.Bmi2.X64.ParallelBitExtract(a, mask);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static ulong pdep_u64(ulong a, ulong mask) => N.Bmi2.X64.ParallelBitDeposit(a, mask);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static uint pext_u32(uint a, uint mask) => N.Bmi2.ParallelBitExtract(a, mask);
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static uint pdep_u32(uint a, uint mask) => N.Bmi2.ParallelBitDeposit(a, mask);
        }
        public static class F16C
        {
            public static bool IsF16CSupported => !Off && N.Avx2.IsSupported;
        }
    }

    public static class Arm
    {
        public static class Neon { public static bool IsNeonSupported => false; }
    }

    public static unsafe class Common
    {
        public static void Pause() { }
        public static ulong umul128(ulong x, ulong y, out ulong high) { high = Math.BigMul(x, y, out var low); return low; }
        public static int InterlockedAnd(ref int location, int value) => System.Threading.Interlocked.And(ref location, value);
        public static int InterlockedOr(ref int location, int value) => System.Threading.Interlocked.Or(ref location, value);
        public static long InterlockedAnd(ref long location, long value) => System.Threading.Interlocked.And(ref location, value);
        public static long InterlockedOr(ref long location, long value) => System.Threading.Interlocked.Or(ref location, value);
        public static void Prefetch(void* v, ReadWrite rw = ReadWrite.Read, Locality locality = Locality.HighTemporalLocality) { }
        public enum ReadWrite { Read = 0, Write = 1 }
        public enum Locality { NoTemporalLocality = 0, LowTemporalLocality = 1, ModerateTemporalLocality = 2, HighTemporalLocality = 3 }
    }
}
