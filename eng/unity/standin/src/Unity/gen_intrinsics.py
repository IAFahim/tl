import sys
out=[]
w=out.append
w('''using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using N = System.Runtime.Intrinsics.X86;

namespace Unity.Burst.Intrinsics
{''')
elems=[('byte','Byte',1),('sbyte','SByte',1),('ushort','UShort',2),('short','SShort',2),('uint','UInt',4),('int','SInt',4),('ulong','ULong',8),('long','SLong',8),('float','Float',4),('double','Double',8)]
for name,size in (('v64',8),('v128',16),('v256',32)):
    w(f'    [StructLayout(LayoutKind.Explicit, Size = {size})]')
    w(f'    public struct {name}\n    {{')
    for t,f,s in elems:
        for i in range(size//s):
            w(f'        [FieldOffset({i*s})] public {t} {f}{i};')
    if size>=16:
        half={16:'v64',32:'v128'}[size]
        w(f'        [FieldOffset(0)] public {half} Lo{size*4};')
        w(f'        [FieldOffset({size//2})] public {half} Hi{size*4};')
    for t,f,s in elems:
        n=size//s
        w(f'        public {name}({t} value) : this() {{ '+' '.join(f'{f}{i} = value;' for i in range(n))+' }')
        if n>1:
            w(f'        public {name}('+', '.join(f'{t} a{i}' for i in range(n))+') : this() { '+' '.join(f'{f}{i} = a{i};' for i in range(n))+' }')
    if size>=16:
        w(f'        public {name}({half} lo, {half} hi) : this() {{ Lo{size*4} = lo; Hi{size*4} = hi; }}')
    w('    }')
w('''
    public static unsafe partial class X86
    {
        static readonly bool Off = Environment.GetEnvironmentVariable("STANDIN_NOSIMD") == "1";
        static Exception No(string name) => new NotSupportedException(name + " is not in the stand-in; add it to gen_intrinsics.py");
        static void Aligned(void* at, int bytes) { if (((ulong)at & (ulong)(bytes - 1)) != 0) throw new AccessViolationException("An aligned load or store of " + bytes + " bytes was given the address " + ((ulong)at).ToString("X")); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static Vector128<T> V<T>(v128 a) => Unsafe.As<v128, Vector128<T>>(ref a);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static Vector256<T> V<T>(v256 a) => Unsafe.As<v256, Vector256<T>>(ref a);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static v128 R<T>(Vector128<T> a) => Unsafe.As<Vector128<T>, v128>(ref a);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static v256 R<T>(Vector256<T> a) => Unsafe.As<Vector256<T>, v256>(ref a);
''')
T={'epi8':'sbyte','epu8':'byte','epi16':'short','epu16':'ushort','epi32':'int','epu32':'uint','epi64':'long','epu64':'ulong','ps':'float','pd':'double','si128':'byte','si256':'byte'}
def cls(name,flag):
    w(f'        public static class {name}\n        {{\n            public static bool Is{name}Supported => !Off && {flag};')
def end(): w('        }')
def fn(sig,body): w(f'            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static {sig} => {body};')
def bin2(v,pre,op,ty,net,t=None):
    t=t or T[ty]; fn(f'{v} {pre}{op}_{ty}({v} a, {v} b)',f'R({net}(V<{t}>(a), V<{t}>(b)))')
def un(v,pre,op,ty,net,t=None):
    t=t or T[ty]; fn(f'{v} {pre}{op}_{ty}({v} a)',f'R({net}(V<{t}>(a)))')
def common(v,pre,n2,full):
    # integer ops on class n2
    for ty in ('epi8','epi16','epi32','epi64'):
        bin2(v,pre,'add',ty,n2+'.Add'); bin2(v,pre,'sub',ty,n2+'.Subtract')
    for ty in ('epi8','epu8','epi16','epu16'):
        bin2(v,pre,'adds',ty,n2+'.AddSaturate'); bin2(v,pre,'subs',ty,n2+'.SubtractSaturate')
    for ty in ('epi8','epi16','epi32'):
        bin2(v,pre,'cmpeq',ty,n2+'.CompareEqual'); bin2(v,pre,'cmpgt',ty,n2+'.CompareGreaterThan')
        bin2(v,pre,'unpacklo',ty,n2+'.UnpackLow'); bin2(v,pre,'unpackhi',ty,n2+'.UnpackHigh')
    bin2(v,pre,'unpacklo','epi64',n2+'.UnpackLow'); bin2(v,pre,'unpackhi','epi64',n2+'.UnpackHigh')
    bin2(v,pre,'mullo','epi16',n2+'.MultiplyLow'); bin2(v,pre,'mulhi','epi16',n2+'.MultiplyHigh'); bin2(v,pre,'mulhi','epu16',n2+'.MultiplyHigh')
    bin2(v,pre,'madd','epi16',n2+'.MultiplyAddAdjacent')
    bin2(v,pre,'mul','epu32',n2+'.Multiply')
    bin2(v,pre,'avg','epu8',n2+'.Average'); bin2(v,pre,'avg','epu16',n2+'.Average')
    bin2(v,pre,'sad','epu8',n2+'.SumAbsoluteDifferences')
    bin2(v,pre,'packs','epi16',n2+'.PackSignedSaturate'); bin2(v,pre,'packs','epi32',n2+'.PackSignedSaturate'); bin2(v,pre,'packus','epi16',n2+'.PackUnsignedSaturate')
    bin2(v,pre,'min','epu8',n2+'.Min'); bin2(v,pre,'max','epu8',n2+'.Max'); bin2(v,pre,'min','epi16',n2+'.Min'); bin2(v,pre,'max','epi16',n2+'.Max')
    for ty in ('epi16','epi32','epi64'):
        fn(f'{v} {pre}slli_{ty}({v} a, int imm8)',f'R({n2}.ShiftLeftLogical(V<{T[ty]}>(a), (byte)imm8))')
        fn(f'{v} {pre}srli_{ty}({v} a, int imm8)',f'R({n2}.ShiftRightLogical(V<{T[ty]}>(a), (byte)imm8))')
        fn(f'{v} {pre}sll_{ty}({v} a, v128 count)',f'R({n2}.ShiftLeftLogical(V<{T[ty]}>(a), V<{T[ty]}>(count)))')
        fn(f'{v} {pre}srl_{ty}({v} a, v128 count)',f'R({n2}.ShiftRightLogical(V<{T[ty]}>(a), V<{T[ty]}>(count)))')
    for ty in ('epi16','epi32'):
        fn(f'{v} {pre}srai_{ty}({v} a, int imm8)',f'R({n2}.ShiftRightArithmetic(V<{T[ty]}>(a), (byte)imm8))')
    fn(f'{v} {pre}shuffle_epi32({v} a, int imm8)',f'R({n2}.Shuffle(V<int>(a), (byte)imm8))')
    fn(f'{v} {pre}shufflelo_epi16({v} a, int imm8)',f'R({n2}.ShuffleLow(V<short>(a), (byte)imm8))')
    fn(f'{v} {pre}shufflehi_epi16({v} a, int imm8)',f'R({n2}.ShuffleHigh(V<short>(a), (byte)imm8))')
    s='si128' if v=='v128' else 'si256'
    bin2(v,pre,'and',s,n2+'.And'); bin2(v,pre,'or',s,n2+'.Or'); bin2(v,pre,'xor',s,n2+'.Xor'); bin2(v,pre,'andnot',s,n2+'.AndNot')
    fn(f'int {pre}movemask_epi8({v} a)',f'{n2}.MoveMask(V<byte>(a))')
def fl(v,pre,cls_ps,cls_pd,bitps,bitpd):
    for ty,c,b in (('ps',cls_ps,bitps),('pd',cls_pd,bitpd)):
        for op,net in (('add','Add'),('sub','Subtract'),('mul','Multiply'),('div','Divide'),('min','Min'),('max','Max')):
            bin2(v,pre,op,ty,f'{c}.{net}')
        for op,net in (('and','And'),('or','Or'),('xor','Xor'),('andnot','AndNot')):
            bin2(v,pre,op,ty,f'{b}.{net}')
        bin2(v,pre,'unpacklo',ty,c+'.UnpackLow'); bin2(v,pre,'unpackhi',ty,c+'.UnpackHigh')
        un(v,pre,'sqrt',ty,c+'.Sqrt')
        fn(f'int {pre}movemask_{ty}({v} a)',f'{c}.MoveMask(V<{T[ty]}>(a))')
cls('Sse','N.Sse.IsSupported')
for op,net in (('add','Add'),('sub','Subtract'),('mul','Multiply'),('div','Divide'),('min','Min'),('max','Max'),('and','And'),('or','Or'),('xor','Xor'),('andnot','AndNot'),('unpacklo','UnpackLow'),('unpackhi','UnpackHigh'),('cmpeq','CompareEqual'),('cmpgt','CompareGreaterThan'),('cmpge','CompareGreaterThanOrEqual'),('cmplt','CompareLessThan'),('cmple','CompareLessThanOrEqual'),('cmpneq','CompareNotEqual'),('movelh','MoveLowToHigh'),('movehl','MoveHighToLow')):
    bin2('v128','',op,'ps','N.Sse.'+net)
un('v128','','sqrt','ps','N.Sse.Sqrt')
fn('int movemask_ps(v128 a)','N.Sse.MoveMask(V<float>(a))')
fn('v128 set1_ps(float a)','new v128(a)')
fn('v128 set_ps(float e3, float e2, float e1, float e0)','new v128(e0, e1, e2, e3)')
fn('v128 setzero_ps()','default')
fn('v128 loadu_ps(void* at)','*(v128*)at')
w('            public static v128 load_ps(void* at) { Aligned(at, 16); return *(v128*)at; }')
fn('void storeu_ps(void* at, v128 a)','*(v128*)at = a')
w('            public static void store_ps(void* at, v128 a) { Aligned(at, 16); *(v128*)at = a; }')
fn('v128 shuffle_ps(v128 a, v128 b, int imm8)','R(N.Sse.Shuffle(V<float>(a), V<float>(b), (byte)imm8))')
fn('int cvtss_si32(v128 a)','N.Sse.ConvertToInt32(V<float>(a))')
fn('float cvtss_f32(v128 a)','a.Float0')
fn('v128 add_ss(v128 a, v128 b)','R(N.Sse.AddScalar(V<float>(a), V<float>(b)))')
fn('int SHUFFLE(int d, int c, int b, int a)','(a & 3) | ((b & 3) << 2) | ((c & 3) << 4) | ((d & 3) << 6)')
end()
cls('Sse2','N.Sse2.IsSupported')
common('v128','','N.Sse2',False)
for ty in ('epi8','epi16','epi32'): bin2('v128','','cmplt',ty,'N.Sse2.CompareLessThan')
for op,net in (('add','Add'),('sub','Subtract'),('mul','Multiply'),('div','Divide'),('min','Min'),('max','Max'),('and','And'),('or','Or'),('xor','Xor')): bin2('v128','',op,'pd','N.Sse2.'+net)
fn('v128 setzero_si128()','default')
fn('v128 loadu_si128(void* at)','*(v128*)at')
w('            public static v128 load_si128(void* at) { Aligned(at, 16); return *(v128*)at; }')
fn('void storeu_si128(void* at, v128 a)','*(v128*)at = a')
w('            public static void store_si128(void* at, v128 a) { Aligned(at, 16); *(v128*)at = a; }')
fn('v128 loadl_epi64(void* at)','new v128(*(ulong*)at, 0ul)')
fn('void storel_epi64(void* at, v128 a)','*(ulong*)at = a.ULong0')
for t,ty in (('sbyte','epi8'),('short','epi16'),('int','epi32'),('long','epi64x')): fn(f'v128 set1_{ty}({t} a)','new v128(a)')
fn('v128 set_epi32(int e3, int e2, int e1, int e0)','new v128(e0, e1, e2, e3)')
fn('v128 setr_epi32(int e3, int e2, int e1, int e0)','new v128(e3, e2, e1, e0)')
fn('v128 set_epi64x(long e1, long e0)','new v128(e0, e1)')
fn('v128 set_epi16(short e7, short e6, short e5, short e4, short e3, short e2, short e1, short e0)','new v128(e0, e1, e2, e3, e4, e5, e6, e7)')
fn('v128 set_epi8(sbyte e15, sbyte e14, sbyte e13, sbyte e12, sbyte e11, sbyte e10, sbyte e9, sbyte e8, sbyte e7, sbyte e6, sbyte e5, sbyte e4, sbyte e3, sbyte e2, sbyte e1, sbyte e0)','new v128(e0, e1, e2, e3, e4, e5, e6, e7, e8, e9, e10, e11, e12, e13, e14, e15)')
fn('v128 cvtsi32_si128(int a)','new v128(a, 0, 0, 0)')
fn('v128 cvtsi64x_si128(long a)','new v128(a, 0L)')
fn('v128 cvtsi64_si128(long a)','new v128(a, 0L)')
fn('int cvtsi128_si32(v128 a)','a.SInt0')
fn('long cvtsi128_si64(v128 a)','a.SLong0')
fn('long cvtsi128_si64x(v128 a)','a.SLong0')
fn('v128 cvtepi32_ps(v128 a)','R(N.Sse2.ConvertToVector128Single(V<int>(a)))')
fn('v128 cvtps_epi32(v128 a)','R(N.Sse2.ConvertToVector128Int32(V<float>(a)))')
fn('v128 cvttps_epi32(v128 a)','R(N.Sse2.ConvertToVector128Int32WithTruncation(V<float>(a)))')
fn('v128 bslli_si128(v128 a, int imm8)','R(N.Sse2.ShiftLeftLogical128BitLane(V<byte>(a), (byte)imm8))')
fn('v128 bsrli_si128(v128 a, int imm8)','R(N.Sse2.ShiftRightLogical128BitLane(V<byte>(a), (byte)imm8))')
fn('v128 slli_si128(v128 a, int imm8)','R(N.Sse2.ShiftLeftLogical128BitLane(V<byte>(a), (byte)imm8))')
fn('v128 srli_si128(v128 a, int imm8)','R(N.Sse2.ShiftRightLogical128BitLane(V<byte>(a), (byte)imm8))')
fn('int extract_epi16(v128 a, int imm8)','N.Sse2.Extract(V<ushort>(a), (byte)imm8)')
end()
cls('Sse3','N.Sse3.IsSupported'); bin2('v128','','hadd','ps','N.Sse3.HorizontalAdd'); un('v128','','movehdup','ps','N.Sse3.MoveHighAndDuplicate'); un('v128','','moveldup','ps','N.Sse3.MoveLowAndDuplicate'); end()
cls('Ssse3','N.Ssse3.IsSupported')
bin2('v128','','shuffle','epi8','N.Ssse3.Shuffle')
bin2('v128','','hadd','epi16','N.Ssse3.HorizontalAdd'); bin2('v128','','hadd','epi32','N.Ssse3.HorizontalAdd')
bin2('v128','','sign','epi16','N.Ssse3.Sign'); bin2('v128','','sign','epi32','N.Ssse3.Sign')
fn('v128 maddubs_epi16(v128 a, v128 b)','R(N.Ssse3.MultiplyAddAdjacent(V<byte>(a), V<sbyte>(b)))')
fn('v128 alignr_epi8(v128 a, v128 b, int count)','R(N.Ssse3.AlignRight(V<byte>(a), V<byte>(b), (byte)count))')
for ty in ('epi8','epi16','epi32'): fn(f'v128 abs_{ty}(v128 a)',f'R(N.Ssse3.Abs(V<{T[ty]}>(a)))')
end()
def sse41(v,pre,n):
    for ty in ('epi8','epu16','epi32','epu32'):
        bin2(v,pre,'min',ty,n+'.Min'); bin2(v,pre,'max',ty,n+'.Max')
    bin2(v,pre,'mullo','epi32',n+'.MultiplyLow'); bin2(v,pre,'mul','epi32',n+'.Multiply')
    bin2(v,pre,'packus','epi32',n+'.PackUnsignedSaturate'); bin2(v,pre,'cmpeq','epi64',n+'.CompareEqual')
    fn(f'{v} {pre}blend_epi16({v} a, {v} b, int imm8)',f'R({n}.Blend(V<short>(a), V<short>(b), (byte)imm8))')
    fn(f'{v} {pre}blendv_epi8({v} a, {v} b, {v} mask)',f'R({n}.BlendVariable(V<byte>(a), V<byte>(b), V<byte>(mask)))')
    src='128' if v=='v128' else '256'
    for f,t,to in (('epu8','byte','epi16'),('epi8','sbyte','epi16'),('epu8','byte','epi32'),('epi8','sbyte','epi32'),('epu16','ushort','epi32'),('epi16','short','epi32'),('epu32','uint','epi64'),('epi32','int','epi64')):
        dst={'epi16':'Int16','epi32':'Int32','epi64':'Int64'}[to]
        fn(f'{v} {pre}cvt{f}_{to}(v128 a)',f'R({n}.ConvertToVector{src}{dst}(V<{t}>(a)))')
cls('Sse4_1','N.Sse41.IsSupported')
sse41('v128','','N.Sse41')
fn('int testz_si128(v128 a, v128 b)','N.Sse41.TestZ(V<byte>(a), V<byte>(b)) ? 1 : 0')
fn('int testc_si128(v128 a, v128 b)','N.Sse41.TestC(V<byte>(a), V<byte>(b)) ? 1 : 0')
fn('v128 blendv_ps(v128 a, v128 b, v128 mask)','R(N.Sse41.BlendVariable(V<float>(a), V<float>(b), V<float>(mask)))')
fn('v128 blend_ps(v128 a, v128 b, int imm8)','R(N.Sse41.Blend(V<float>(a), V<float>(b), (byte)imm8))')
fn('int extract_epi32(v128 a, int imm8)','N.Sse41.Extract(V<int>(a), (byte)imm8)')
fn('long extract_epi64(v128 a, int imm8)','N.Sse41.X64.Extract(V<long>(a), (byte)imm8)')
fn('byte extract_epi8(v128 a, int imm8)','N.Sse41.Extract(V<byte>(a), (byte)imm8)')
fn('v128 insert_epi32(v128 a, int i, int imm8)','R(N.Sse41.Insert(V<int>(a), i, (byte)imm8))')
fn('v128 floor_ps(v128 a)','R(N.Sse41.Floor(V<float>(a)))')
end()
cls('Sse4_2','N.Sse42.IsSupported'); bin2('v128','','cmpgt','epi64','N.Sse42.CompareGreaterThan'); end()
cls('Avx','N.Avx.IsSupported')
fl('v256','mm256_','N.Avx','N.Avx','N.Avx','N.Avx')
fn('v256 mm256_setzero_si256()','default'); fn('v256 mm256_setzero_ps()','default')
fn('v256 mm256_set1_ps(float a)','new v256(a)'); fn('v256 mm256_set1_pd(double a)','new v256(a)')
for t,ty in (('byte','epi8'),('short','epi16'),('int','epi32'),('long','epi64x')): fn(f'v256 mm256_set1_{ty}({t} a)','new v256(a)')
fn('v256 mm256_set_epi32('+', '.join(f'int e{i}' for i in range(7,-1,-1))+')','new v256('+', '.join(f'e{i}' for i in range(8))+')')
fn('v256 mm256_setr_epi32('+', '.join(f'int e{i}' for i in range(7,-1,-1))+')','new v256('+', '.join(f'e{i}' for i in range(7,-1,-1))+')')
fn('v256 mm256_set_ps('+', '.join(f'float e{i}' for i in range(7,-1,-1))+')','new v256('+', '.join(f'e{i}' for i in range(8))+')')
fn('v256 mm256_setr_ps('+', '.join(f'float e{i}' for i in range(7,-1,-1))+')','new v256('+', '.join(f'e{i}' for i in range(7,-1,-1))+')')
fn('v256 mm256_set_epi64x(long e3, long e2, long e1, long e0)','new v256(e0, e1, e2, e3)')
fn('v256 mm256_set_epi16('+', '.join(f'short e{i}' for i in range(15,-1,-1))+')','new v256('+', '.join(f'e{i}' for i in range(16))+')')
fn('v256 mm256_setr_epi16('+', '.join(f'short e{i}' for i in range(15,-1,-1))+')','new v256('+', '.join(f'e{i}' for i in range(15,-1,-1))+')')
fn('v256 mm256_set_epi8('+', '.join(f'byte e{i}' for i in range(31,-1,-1))+')','new v256('+', '.join(f'e{i}' for i in range(32))+')')
fn('v256 mm256_setr_epi8('+', '.join(f'byte e{i}' for i in range(31,-1,-1))+')','new v256('+', '.join(f'e{i}' for i in range(31,-1,-1))+')')
fn('v256 mm256_loadu_si256(void* at)','*(v256*)at'); fn('v256 mm256_loadu_ps(void* at)','*(v256*)at')
w('            public static v256 mm256_load_si256(void* at) { Aligned(at, 32); return *(v256*)at; }')
w('            public static v256 mm256_load_ps(void* at) { Aligned(at, 32); return *(v256*)at; }')
fn('void mm256_storeu_si256(void* at, v256 a)','*(v256*)at = a'); fn('void mm256_storeu_ps(void* at, v256 a)','*(v256*)at = a')
w('            public static void mm256_store_si256(void* at, v256 a) { Aligned(at, 32); *(v256*)at = a; }')
w('            public static void mm256_store_ps(void* at, v256 a) { Aligned(at, 32); *(v256*)at = a; }')
w('            public static void mm256_stream_si256(void* at, v256 a) { Aligned(at, 32); *(v256*)at = a; }')
fn('v128 mm256_castsi256_si128(v256 a)','a.Lo128'); fn('v128 mm256_castps256_ps128(v256 a)','a.Lo128')
fn('v256 mm256_castsi128_si256(v128 a)','new v256(a, default)'); fn('v256 mm256_castps128_ps256(v128 a)','new v256(a, default)')
fn('v256 mm256_castps_si256(v256 a)','a'); fn('v256 mm256_castsi256_ps(v256 a)','a')
fn('v128 mm256_extractf128_si256(v256 a, int imm8)','(imm8 & 1) == 0 ? a.Lo128 : a.Hi128'); fn('v128 mm256_extractf128_ps(v256 a, int imm8)','(imm8 & 1) == 0 ? a.Lo128 : a.Hi128')
fn('v256 mm256_insertf128_si256(v256 a, v128 b, int imm8)','(imm8 & 1) == 0 ? new v256(b, a.Hi128) : new v256(a.Lo128, b)')
fn('v256 mm256_insertf128_ps(v256 a, v128 b, int imm8)','(imm8 & 1) == 0 ? new v256(b, a.Hi128) : new v256(a.Lo128, b)')
fn('v256 mm256_set_m128i(v128 hi, v128 lo)','new v256(lo, hi)'); fn('v256 mm256_set_m128(v128 hi, v128 lo)','new v256(lo, hi)')
fn('v256 mm256_permute2f128_si256(v256 a, v256 b, int imm8)','R(N.Avx.Permute2x128(V<byte>(a), V<byte>(b), (byte)imm8))')
fn('v256 mm256_permute2f128_ps(v256 a, v256 b, int imm8)','R(N.Avx.Permute2x128(V<float>(a), V<float>(b), (byte)imm8))')
fn('v256 mm256_blendv_ps(v256 a, v256 b, v256 mask)','R(N.Avx.BlendVariable(V<float>(a), V<float>(b), V<float>(mask)))')
fn('v256 mm256_blend_ps(v256 a, v256 b, int imm8)','R(N.Avx.Blend(V<float>(a), V<float>(b), (byte)imm8))')
fn('v256 mm256_shuffle_ps(v256 a, v256 b, int imm8)','R(N.Avx.Shuffle(V<float>(a), V<float>(b), (byte)imm8))')
fn('v256 mm256_permute_ps(v256 a, int imm8)','R(N.Avx.Permute(V<float>(a), (byte)imm8))')
fn('v256 mm256_cmp_ps(v256 a, v256 b, int imm8)','R(N.Avx.Compare(V<float>(a), V<float>(b), (N.FloatComparisonMode)imm8))')
fn('v256 mm256_hadd_ps(v256 a, v256 b)','R(N.Avx.HorizontalAdd(V<float>(a), V<float>(b)))')
fn('int mm256_testz_si256(v256 a, v256 b)','N.Avx.TestZ(V<byte>(a), V<byte>(b)) ? 1 : 0'); fn('int mm256_testc_si256(v256 a, v256 b)','N.Avx.TestC(V<byte>(a), V<byte>(b)) ? 1 : 0')
fn('v256 mm256_cvtepi32_ps(v256 a)','R(N.Avx.ConvertToVector256Single(V<int>(a)))'); fn('v256 mm256_cvtps_epi32(v256 a)','R(N.Avx.ConvertToVector256Int32(V<float>(a)))'); fn('v256 mm256_cvttps_epi32(v256 a)','R(N.Avx.ConvertToVector256Int32WithTruncation(V<float>(a)))')
fn('v256 mm256_broadcast_ss(void* at)','new v256(*(float*)at)'); fn('v256 mm256_broadcast_ps(void* at)','new v256(*(v128*)at, *(v128*)at)')
fn('v256 mm256_maskload_ps(void* at, v256 mask)','R(N.Avx.MaskLoad((float*)at, V<float>(mask)))'); fn('void mm256_maskstore_ps(void* at, v256 mask, v256 a)','N.Avx.MaskStore((float*)at, V<float>(mask), V<float>(a))')
fn('void mm256_zeroupper()','_ = 0')
fn('int mm256_extract_epi32(v256 a, int index)','((int*)&a)[index & 7]'); fn('long mm256_extract_epi64(v256 a, int index)','((long*)&a)[index & 3]'); fn('float mm256_cvtss_f32(v256 a)','a.Float0')
w('            public enum CMP { EQ_OQ = 0, LT_OS = 1, LE_OS = 2, UNORD_Q = 3, NEQ_UQ = 4, NLT_US = 5, NLE_US = 6, ORD_Q = 7, EQ_UQ = 8, NGE_US = 9, NGT_US = 10, FALSE_OQ = 11, NEQ_OQ = 12, GE_OS = 13, GT_OS = 14, TRUE_UQ = 15, LT_OQ = 17, LE_OQ = 18, GE_OQ = 29, GT_OQ = 30 }')
end()
cls('Avx2','N.Avx2.IsSupported')
common('v256','mm256_','N.Avx2',True)
sse41('v256','mm256_','N.Avx2')
bin2('v256','mm256_','cmpgt','epi64','N.Avx2.CompareGreaterThan')
bin2('v256','mm256_','shuffle','epi8','N.Avx2.Shuffle'); bin2('v256','mm256_','hadd','epi16','N.Avx2.HorizontalAdd'); bin2('v256','mm256_','hadd','epi32','N.Avx2.HorizontalAdd')
bin2('v256','mm256_','sign','epi16','N.Avx2.Sign'); bin2('v256','mm256_','sign','epi32','N.Avx2.Sign')
fn('v256 mm256_maddubs_epi16(v256 a, v256 b)','R(N.Avx2.MultiplyAddAdjacent(V<byte>(a), V<sbyte>(b)))')
fn('v256 mm256_alignr_epi8(v256 a, v256 b, int count)','R(N.Avx2.AlignRight(V<byte>(a), V<byte>(b), (byte)count))')
for ty in ('epi8','epi16','epi32'): fn(f'v256 mm256_abs_{ty}(v256 a)',f'R(N.Avx2.Abs(V<{T[ty]}>(a)))')
fn('v256 mm256_permutevar8x32_epi32(v256 a, v256 idx)','R(N.Avx2.PermuteVar8x32(V<int>(a), V<int>(idx)))'); fn('v256 mm256_permutevar8x32_ps(v256 a, v256 idx)','R(N.Avx2.PermuteVar8x32(V<float>(a), V<int>(idx)))')
fn('v256 mm256_permute4x64_epi64(v256 a, int imm8)','R(N.Avx2.Permute4x64(V<long>(a), (byte)imm8))'); fn('v256 mm256_permute2x128_si256(v256 a, v256 b, int imm8)','R(N.Avx2.Permute2x128(V<byte>(a), V<byte>(b), (byte)imm8))')
fn('v256 mm256_blend_epi32(v256 a, v256 b, int imm8)','R(N.Avx2.Blend(V<int>(a), V<int>(b), (byte)imm8))')
fn('v128 mm256_extracti128_si256(v256 a, int imm8)','(imm8 & 1) == 0 ? a.Lo128 : a.Hi128'); fn('v256 mm256_inserti128_si256(v256 a, v128 b, int imm8)','(imm8 & 1) == 0 ? new v256(b, a.Hi128) : new v256(a.Lo128, b)')
fn('v256 mm256_broadcastsi128_si256(v128 a)','new v256(a, a)'); fn('v256 mm256_broadcastd_epi32(v128 a)','new v256(a.SInt0)'); fn('v256 mm256_broadcastw_epi16(v128 a)','new v256(a.SShort0)'); fn('v256 mm256_broadcastb_epi8(v128 a)','new v256(a.SByte0)'); fn('v256 mm256_broadcastq_epi64(v128 a)','new v256(a.SLong0)'); fn('v256 mm256_broadcastss_ps(v128 a)','new v256(a.Float0)')
for v,pre in (('v256','mm256_'),('v128','')):
    for ty in ('epi32','epi64'):
        ct='uint' if ty=='epi32' else 'ulong'
        fn(f'{v} {pre}sllv_{ty}({v} a, {v} count)',f'R(N.Avx2.ShiftLeftLogicalVariable(V<{T[ty]}>(a), V<{ct}>(count)))'); fn(f'{v} {pre}srlv_{ty}({v} a, {v} count)',f'R(N.Avx2.ShiftRightLogicalVariable(V<{T[ty]}>(a), V<{ct}>(count)))')
    fn(f'{v} {pre}srav_epi32({v} a, {v} count)','R(N.Avx2.ShiftRightArithmeticVariable(V<int>(a), V<uint>(count)))')
def gather(v,pre,ty,idx,ivt,it,mem):
    big='256' if v=='v256' else '128'
    cs=' '.join(f'case {s}: return R(N.Avx2.GatherVector{big}(({mem}*)at, V<{it}>(index), {s}));' for s in (1,2,4,8))
    w(f'            public static {v} {pre}i{idx}gather_{ty}(void* at, {ivt} index, int scale) {{ switch (scale) {{ {cs} default: throw new ArgumentException("scale"); }} }}')
gather('v256','mm256_','epi32',32,'v256','int','int'); gather('v256','mm256_','ps',32,'v256','int','float'); gather('v256','mm256_','epi64',32,'v128','int','long')
gather('v128','','epi32',32,'v128','int','int'); gather('v128','','ps',32,'v128','int','float')
fn('v256 mm256_maskload_epi32(void* at, v256 mask)','R(N.Avx2.MaskLoad((int*)at, V<int>(mask)))'); fn('void mm256_maskstore_epi32(void* at, v256 mask, v256 a)','N.Avx2.MaskStore((int*)at, V<int>(mask), V<int>(a))')
fn('v256 mm256_bslli_epi128(v256 a, int imm8)','R(N.Avx2.ShiftLeftLogical128BitLane(V<byte>(a), (byte)imm8))'); fn('v256 mm256_bsrli_epi128(v256 a, int imm8)','R(N.Avx2.ShiftRightLogical128BitLane(V<byte>(a), (byte)imm8))')
end()
cls('Fma','N.Fma.IsSupported')
fn('v256 mm256_fmadd_ps(v256 a, v256 b, v256 c)','R(N.Fma.MultiplyAdd(V<float>(a), V<float>(b), V<float>(c)))'); fn('v128 fmadd_ps(v128 a, v128 b, v128 c)','R(N.Fma.MultiplyAdd(V<float>(a), V<float>(b), V<float>(c)))')
end()
cls('Popcnt','N.Popcnt.IsSupported'); fn('int popcnt_u32(uint a)','(int)N.Popcnt.PopCount(a)'); fn('int popcnt_u64(ulong a)','(int)N.Popcnt.X64.PopCount(a)'); end()
cls('Bmi1','N.Bmi1.IsSupported'); fn('uint tzcnt_u32(uint a)','N.Bmi1.TrailingZeroCount(a)'); fn('ulong tzcnt_u64(ulong a)','N.Bmi1.X64.TrailingZeroCount(a)'); fn('ulong andn_u64(ulong a, ulong b)','~a & b'); end()
cls('Bmi2','N.Bmi2.IsSupported'); fn('ulong pext_u64(ulong a, ulong mask)','N.Bmi2.X64.ParallelBitExtract(a, mask)'); fn('ulong pdep_u64(ulong a, ulong mask)','N.Bmi2.X64.ParallelBitDeposit(a, mask)'); fn('uint pext_u32(uint a, uint mask)','N.Bmi2.ParallelBitExtract(a, mask)'); fn('uint pdep_u32(uint a, uint mask)','N.Bmi2.ParallelBitDeposit(a, mask)'); end()
cls('F16C','N.Avx2.IsSupported'); end()
w('''    }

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
}''')
print('\n'.join(out))
