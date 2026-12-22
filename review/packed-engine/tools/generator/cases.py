import sys, re
C = []
def case(name, val, combine=None, apply=None, decl='', out=None, feed=None, attr='', aux='public float F; public int I; public uint U;', params='', extra='', kextra='', clip=None, more='', using='', blend=None, track='public float S;', tail=''):
    C.append(dict(name=name, val=val, combine=combine, apply=apply, decl=decl, out=out, feed=feed, attr=attr, aux=aux, params=params, extra=extra, kextra=kextra, clip=clip, more=more, using=using, blend=blend, track=track, tail=tail))

EVT = '[Pulse(typeof(K), On = ClipEvent.Start)] public static {v} P(in Frame<Tr, Clip> f) => f.Clip.W;'

# ---- Combine bodies by value type
ints = {
 'add': 'total += next;', 'addx': 'total = total + next;', 'addr': 'total = next + total;', 'unchecked': 'total = unchecked(total + next);',
 'rsub': 'total = next - total;', 'sub': 'total -= next;', 'setadd': 'total = next; total += next;', 'addmax': 'total += next; total = Math.Max(total, next);',
 'local': 'var t = total; total = t + next;', 'reflocal': 'ref var r = ref total; r += next;', 'early': 'if (next == 0) return; total += next;',
 'clampadd': 'total = Math.Clamp(total + next, -5, 5);', 'minadd': 'total = Math.Min(total + next, 10);', 'or': 'total |= next;', 'orx': 'total = total | next;', 'xor': 'total ^= next;', 'and': 'total &= next;',
 'tmax': 'total = next > total ? next : total;', 'tmaxe': 'total = next >= total ? next : total;', 'tmin': 'total = next < total ? next : total;', 'tmine': 'total = next <= total ? next : total;',
 'tmax2': 'total = total > next ? total : next;', 'tmax2e': 'total = total >= next ? total : next;', 'tmin2': 'total = total < next ? total : next;', 'tmin3': 'total = total > next ? next : total;',
 'notgt': 'total = !(total > next) ? next : total;', 'ifmax': 'if (total < next) total = next;', 'ifmaxe': 'if (total <= next) total = next;', 'ifmin': 'if (total > next) total = next;', 'ifmine': 'if (next <= total) total = next;',
 'ifelse': 'if (next > total) total = next; else total = total;', 'mathmax': 'total = Math.Max(total, next);', 'mathmaxr': 'total = Math.Max(next, total);', 'mathmin': 'total = Math.Min(total, next);',
 'mathmaxnamed': 'total = Math.Max(val2: total, val1: next);', 'last': 'total = next;', 'first': 'total = total;', 'const': 'total = 3;', 'doubleadd': 'total += next; total += next;', 'plus1': 'total += next + 1;', 'absmax': 'if (Math.Abs(next) > Math.Abs(total)) total = next;',
 'eqset': 'if (next == total) total = next;', 'neset': 'if (next != total) total = next;', 'maxabs': 'total = Math.Max(total, Math.Abs(next));', 'plusplus': 'total++;', 'andif': 'if (next > total && next < 10) total = next;',
 'incr': 'total += next > 0 ? next : 0;', 'mul': 'total *= next;', 'shift': 'total = total * 2 + next;', 'and3': 'total = total + (next & 3);', 'castadd': 'total = total + (short)next;', 'selfadd': 'total += total;', 'swapcmp': 'if (total > next) total = next; else total += 0;',
 'nestif': 'if (next > total) { if (next > 0) total = next; }', 'blockmax': '{ { if (next > total) { { total = next; } } } }', 'dual': 'total = Math.Max(total, next); total = Math.Max(total, next);', 'maxmin': 'total = Math.Max(total, next); total = Math.Min(total, next);',
}
for k, b in ints.items(): case('Int_' + k, 'int', b)
for k in ('add', 'mathmax', 'ifmin', 'or', 'last', 'tmax', 'xor', 'minadd'):
    case('Uint_' + k, 'uint', ints[k] if k != 'minadd' else 'total = Math.Min(total + next, 10);')
    case('Long_' + k, 'long', ints[k])
small = {'add': 'total += next;', 'cast': 'total = ({v})(total + next);', 'sat': 'total = ({v})Math.Min({v}.MaxValue, total + next);', 'max': 'total = Math.Max(total, next);', 'castmax': 'total = ({v})Math.Max((int)total, (int)next);', 'or': 'total |= next;', 'ifmax': 'if (next > total) total = next;', 'ifmine': 'if (total >= next) total = next;', 'sub': 'total -= next;'}
for v in ('byte', 'sbyte', 'short', 'ushort'):
    for k, b in small.items():
        if v == 'byte' or k in ('add', 'max', 'ifmine', 'sat'): case(v.capitalize() + '_' + k, v, b.replace('{v}', v))
floats = {'add': 'total += next;', 'addr': 'total = next + total;', 'mathmax': 'total = Math.Max(total, next);', 'mathfmax': 'total = MathF.Max(total, next);', 'ifmax': 'if (next > total) total = next;', 'scaled': 'total += next * 0.5f;', 'one': 'total += 1f * next;', 'neg': 'total -= -next;', 'last': 'total = next;', 'avg': 'total = (total + next) * 0.5f;', 'castint': 'total = (int)total + next;', 'mul': 'total *= next;', 'fma': 'total = MathF.FusedMultiplyAdd(total, 1f, next);'}
for k, b in floats.items(): case('Float_' + k, 'float', b)
for k in ('add', 'last', 'castf'): case('Double_' + k, 'double', floats.get(k, 'total = (float)total + (float)next;'))
case('Half_add', 'Half', 'total += next;'); case('Half_last', 'Half', 'total = next;'); case('Half_ifmax', 'Half', 'if (next > total) total = next;')
case('Decimal_add', 'decimal', 'total += next;', out='public decimal V; public int N;'); case('Decimal_last', 'decimal', 'total = next;')
case('Nint_add', 'nint', 'total += next;'); case('Nint_ifmax', 'nint', 'if (next > total) total = next;'); case('Nint_max', 'nint', 'total = Math.Max(total, next);'); case('Nuint_or', 'nuint', 'total |= next;')
case('Char_add', 'char', 'total += next;'); case('Char_last', 'char', 'total = next;'); case('Char_ifmax', 'char', 'if (next > total) total = next;')
case('I128_add', 'Int128', 'total += next;'); case('I128_last', 'Int128', 'total = next;')
E = 'public enum E { A, B, C, D } public enum E8 : byte { A, B, C, D }'
case('Enum_or', 'E', 'total |= next;', decl=E); case('Enum_ifmax', 'E', 'if (next > total) total = next;', decl=E); case('Enum_last', 'E8', 'total = next;', decl=E)
case('Enum_castmax', 'E8', 'total = (E8)Math.Max((byte)total, (byte)next);', decl=E); case('Enum_ifcast', 'E', 'if ((int)next > (int)total) total = next;', decl=E)
for k, b in {'or': 'total |= next;', 'oror': 'total = total || next;', 'ororr': 'total = next || total;', 'and': 'total &= next;', 'xor': 'total ^= next;', 'last': 'total = next;', 'ifset': 'if (next) total = true;', 'iftrue': 'if (next) total = next;', 'tern': 'total = next ? next : total;'}.items(): case('Bool_' + k, 'bool', b)

# ---- structs
P = 'public struct V { public int A; public int B; }'
pairs = {
 'sum': 'total.A += next.A; total.B += next.B;', 'swap': 'total.A += next.B; total.B += next.A;', 'swapset': 'total.A = next.B; total.B = next.A;', 'maxadd': 'total.A = Math.Max(total.A, next.A); total.B += next.B;', 'twice': 'total.A += next.A; total.A += next.A; total.B += next.B;',
 'partial': 'total.A += next.A;', 'partlast': 'total.B = next.B;', 'pick': 'if (next.A >= total.A) total = next;', 'pickgt': 'if (next.A > total.A) total = next;', 'picklt': 'if (next.A < total.A) total = next;', 'pickle': 'if (next.A <= total.A) total = next;',
 'pickr': 'if (total.A <= next.A) total = next;', 'pickcross': 'if (next.A >= total.B) total = next;', 'pickB': 'if (next.B >= total.B) total = next;', 'picktern': 'total = next.A >= total.A ? next : total;', 'picktern2': 'total = total.A > next.A ? total : next;', 'picktern3': 'total = total.A >= next.A ? total : next;',
 'pickthen': 'if (next.A >= total.A) total = next; total.B = 3;', 'pickpart': 'if (next.A >= total.A) { total.A = next.A; total.B = next.B; }', 'pickpart1': 'if (next.A >= total.A) total.B = next.B;', 'setall': 'total.B = next.B; total.A = next.A;', 'setself': 'total.A = next.A; total.B = total.B;',
 'maxeach': 'if (next.A > total.A) total.A = next.A; if (next.B > total.B) total.B = next.B;', 'maxseq': 'if (next.A > total.A) total.A = next.A; if (next.A > total.A) total.B = next.B;', 'maxmin': 'total.A = Math.Max(total.A, next.A); total.B = Math.Min(total.B, next.B);', 'mineach': 'total.B = Math.Min(next.B, total.B); total.A = Math.Min(total.A, next.A);',
 'tuple': '(total.A, total.B) = (total.A + next.A, total.B + next.B);', 'new': 'total = new V { A = total.A + next.A, B = total.B + next.B };', 'with': 'total = next with { B = total.B };', 'orpair': 'total.A |= next.A; total.B |= next.B;', 'dep': 'total.A += next.A; total.B += total.A;', 'pickcomp': 'if (next.A + next.B >= total.A + total.B) total = next;',
 'picktie': 'if (next.A > total.A || next.A == total.A && next.B > total.B) total = next;', 'pickconst': 'if (next.A >= 0) total = next;', 'pickself': 'if (next.A >= next.A) total = next;', 'pickself2': 'if (total.A >= total.A) total = next;', 'picksum': 'if (next.A >= total.A) total.A += next.A; total.B = next.B;', 'sumdeep': 'total.A = total.A + next.A; total.B = next.B + total.B;',
 'pickelse': 'if (next.A >= total.A) total = next; else total.B = next.B;', 'pickcast': 'if ((byte)next.A >= (byte)total.A) total = next;', 'pickuns': 'if ((uint)next.A >= (uint)total.A) total = next;', 'picklong': 'if ((long)next.A >= total.A) total = next;', 'pickfloat': 'if ((float)next.A >= total.A) total = next;', 'maxcross': 'total.A = Math.Max(total.A, next.B); total.B = Math.Max(total.B, next.A);',
}
for k, b in pairs.items(): case('Pair_' + k, 'V', b, decl=P)
for t in ('byte', 'sbyte', 'short', 'uint', 'long', 'ulong', 'float', 'E8', 'bool', 'char'):
    d = f'public enum E8 : byte {{ A, B, C, D }} public struct V {{ public float X; public {t} P; }}'
    if t != 'bool':
        case(f'Pick_{t}_ge', 'V', 'if (next.P >= total.P) total = next;', decl=d); case(f'Pick_{t}_gt', 'V', 'if (next.P > total.P) total = next;', decl=d)
    else: case('Pick_bool', 'V', 'if (next.P) total = next;', decl=d)
FI = 'public struct V { public float X; public int I; public byte B; public bool F; }'
case('Mix_sum', 'V', 'total.X += next.X; total.I += next.I; total.B += next.B;', decl=FI.replace(' public bool F;', ''))
case('Mix_sumbool', 'V', 'total.X += next.X; total.I += next.I; total.B += next.B; total.F |= next.F;', decl=FI)
case('Mix_last', 'V', 'total = next;', decl=FI)
case('Mix_pick', 'V', 'if (next.B >= total.B) total = next;', decl=FI)
case('Mix_byte3', 'V', 'total.A += next.A; total.B += next.B; total.C += next.C;', decl='public struct V { public byte A, B, C; }')
case('Mix_or', 'V', 'total.A |= next.A; total.B |= next.B; total.C = total.C || next.C;', decl='public struct V { public byte A; public ushort B; public bool C; }')
case('Mix_max', 'V', 'total.A = Math.Max(total.A, next.A); total.B = Math.Max(total.B, next.B); if (next.C > total.C) total.C = next.C;', decl='public struct V { public byte A; public short B; public long C; }')
NEST = 'public struct In { public int A; public float F; } public struct V { public In L; public In R; }'
case('Nest_sum', 'V', 'total.L.A += next.L.A; total.L.F += next.L.F; total.R.A += next.R.A; total.R.F += next.R.F;', decl=NEST)
case('Nest_swap', 'V', 'total.L.A += next.R.A; total.L.F += next.L.F; total.R.A += next.L.A; total.R.F += next.R.F;', decl=NEST)
case('Nest_set', 'V', 'total.L = next.L; total.R = next.R;', decl=NEST)
case('Nest_setswap', 'V', 'total.L = next.R; total.R = next.L;', decl=NEST)
case('Nest_setpart', 'V', 'total.L = next.L; total.R.A = next.R.A;', decl=NEST)
case('Nest_setover', 'V', 'total.L = next.L; total.L.A = next.L.A; total.R = next.R;', decl=NEST)
case('Nest_pick', 'V', 'if (next.L.A >= total.L.A) total = next;', decl=NEST)
case('Nest_pickpart', 'V', 'if (next.L.A >= total.L.A) total.L = next.L; total.R = next.R;', decl=NEST)
case('Prop_sat', 'V', 'total.P += next.P;', decl='public struct V { public int A; public int P { readonly get => A; set => A = Math.Min(value, 6); } }')
case('Prop_max', 'V', 'if (next.P > total.P) total = next;', decl='public struct V { public int A; public readonly int P => A & 3; }')
case('Prop_auto', 'V', 'total.P += next.P;', decl='public struct V { public int P { readonly get; set; } }')
case('Prop_autolast', 'V', 'total = next;', decl='public struct V { public int P { readonly get; set; } public int Q; }')
case('Op_plus', 'V', 'total += next;', decl='public struct V { public int A; public static V operator +(V a, V b) => new V { A = Math.Min(a.A + b.A, 9) }; }')
case('Op_plusx', 'V', 'total = total + next;', decl='public struct V { public int A; public static V operator +(V a, V b) => new V { A = a.A - b.A }; }')
case('Op_cmp', 'V', 'if (next > total) total = next;', decl='public struct V { public int A; public static bool operator >(V a, V b) => (a.A & 3) > (b.A & 3); public static bool operator <(V a, V b) => a.A < b.A; }')
case('Op_implicit', 'V', 'total.A += next.A;', decl='public struct Fx { public int R; public static implicit operator int(Fx v) => v.R / 2; public static explicit operator Fx(int v) => new Fx { R = v * 2 }; } public struct V { public Fx A; }')
case('Op_implicitset', 'V', 'total.A = next.B; total.B = next.B;', decl='public struct Fx { public int R; public static implicit operator Fx(int v) => new Fx { R = v * 2 }; } public struct V { public Fx A; public int B; }')
case('Op_implicitcmp', 'V', 'if (next.A > total.A) total = next;', decl='public struct Fx { public int R; public static implicit operator int(Fx v) => v.R & 7; } public struct V { public Fx A; public int B; }')
case('Op_compound', 'V', 'total += next;', decl='public struct V { public int A; public void operator +=(V b) => A = Math.Max(A, b.A); }')
UN = '[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Explicit)] public struct V { [System.Runtime.InteropServices.FieldOffset(0)] public int A; [System.Runtime.InteropServices.FieldOffset(0)] public int A2; [System.Runtime.InteropServices.FieldOffset(4)] public short B; }'
case('Union_sum', 'V', 'total.A += next.A; total.B += next.B; total.A2 += next.A2;', decl=UN)
case('Union_last', 'V', 'total = next;', decl=UN)
case('Union_pick', 'V', 'if (next.A >= total.A) total = next;', decl=UN)
case('Union_pickB', 'V', 'if (next.B >= total.B) total = next;', decl=UN)
case('Pack_last', 'V', 'total = next;', decl='[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential, Pack = 1)] public struct V { public byte A; public float X; public short S; }')
case('Pack_sum', 'V', 'total.A += next.A; total.X += next.X; total.S += next.S;', decl='[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential, Pack = 1)] public struct V { public byte A; public float X; public short S; }')
case('Pad_last', 'V', 'total = next;', decl='public struct V { public byte A; public float X; public short S; public double D; }')
case('Gen_sum', 'Two<int, float>', 'total.A += next.A; total.B += next.B;', decl='public struct Two<TA, TB> where TA : unmanaged where TB : unmanaged { public TA A; public TB B; }')
case('Gen_last', 'Two<int, bool>', 'total = next;', decl='public struct Two<TA, TB> where TA : unmanaged where TB : unmanaged { public TA A; public TB B; }')
case('Vec3_sum', 'System.Numerics.Vector3', 'total += next;'); case('Vec3_last', 'System.Numerics.Vector3', 'total = next;'); case('Vec3_max', 'System.Numerics.Vector3', 'total = System.Numerics.Vector3.Max(total, next);')
case('Vec3_sumf', 'System.Numerics.Vector3', 'total.X += next.X; total.Y += next.Y; total.Z += next.Z;')
case('Quat_last', 'System.Numerics.Quaternion', 'total = next;')
case('F3_sum', 'Tl.Mathematics.float3', 'total += next;'); case('F3_sub', 'Tl.Mathematics.float3', 'total = total - next;'); case('F3_mix', 'Tl.Mathematics.float3', 'total.x += next.x; total.y += next.y; total.z = next.z;')
case('Alias_sum', 'Val', 'total.A += next.A; total.B += next.B;', using='using Val = @NS@.Real;', decl='public struct Real { public int A; public float B; }')
case('Partial_sum', 'int', None, decl='public partial struct K { public static void Combine(ref int total, in int next) => total = Lim - total + next; const int Lim = 1; }', attr='', kextra='')
case('Hidden_last', 'V', 'total = next;', decl='public struct V { int _x; public byte B; public V(int x) { _x = x; B = 1; } public readonly int X => _x; }', feed='new V(f.Clip.V.B)')
case('Const_last', 'int', 'total = next;', feed='Two * f.Clip.V.GetHashCode()', kextra='', more='const int Two = 2;')
case('Fixed_last', 'V', 'total = next;', decl='public unsafe struct V { public fixed int A[3]; public int B; }')
case('Empty', 'V', 'total = next;', decl='public struct V { }')
case('Big_last', 'V', 'total = next;', decl='public struct V { public long A, B, C, D, E, F, G, H; public int I; public byte J; }')
case('Big_pick', 'V', 'if (next.I >= total.I) total = next;', decl='public struct V { public long A, B, C, D, E, F; public int I; public byte J; }')
case('Many_sum', 'V', ' '.join(f'total.{c} += next.{c};' for c in 'ABCDEFGHIJ'), decl='public struct V { public int A, B, C, D, E, F, G, H, I, J; }')
case('Nine_sum', 'V', ' '.join(f'total.{c} += next.{c};' for c in 'ABCDEFGHI'), decl='public struct V { public int A, B, C, D, E, F, G, H, I; }')
case('Eight_fsum', 'V', ' '.join(f'total.{c} += next.{c};' for c in 'ABCDEFGH'), decl='public struct V { public float A, B, C, D, E, F, G, H; }')

# declared shapes and spans + pulses together, idle
for k, v, b, d in (('sum', 'int', 'total += next;', ''), ('max', 'int', 'total = Math.Max(total, next);', ''), ('last', 'float', 'total = next;', ''), ('fsum', 'float', 'total += next;', ''), ('or', 'byte', 'total |= next;', ''), ('pick', 'V', 'if (next.A >= total.A) total = next;', P), ('pickgt', 'V', 'if (next.A > total.A) total = next;', P), ('odd', 'int', 'total = total * 2 + next;', '')):
    case(f'Both_{k}', v, b, decl=d, attr='(Accepts = KindEntries.Both)', extra=EVT.replace('{v}', v))
    case(f'BothIdle_{k}', v, b, decl=d, attr='(Accepts = KindEntries.Both)', extra=EVT.replace('{v}', v), kextra='public static void Idle(ref Out o) => o.N -= 3;')
    case(f'Idle_{k}', v, b, decl=d, kextra='public static void Idle(ref Out o) => o.N -= 3;')
    case(f'Pulse_{k}', v, b, decl=d, attr='(Accepts = KindEntries.Pulses)', extra=EVT.replace('{v}', v), feed='-')

# ---- derived kinds
for k, d in (('Union', UN), ('Mix', 'public struct V { public float X; public int I; public byte B; }'), ('Bool', 'public struct V { public bool A; public byte B; public int C; }'), ('FlagF', 'public struct V { public bool A; public float X; }')):
    for m in ('Sum', 'Set', 'While'):
        if m == 'Sum' and k in ('Bool', 'FlagF'): continue
        case(f'Derived_{m}_{k}', 'V', None, decl=d, attr=m)

# ---- Each
eachs = {
 'add': 'o.X += v;', 'sub': 'o.X -= v;', 'blk': '{ o.X += v; }', 'addn': 'o.X += v; o.N++;', 'horner': 'o.X = o.X * 2 + v;', 'subneg': 'o.X -= -v;', 'rsub': 'o.X = v - o.X;', 'set': 'o.X = v;', 'addx': 'o.X = o.X + v;', 'short': 'o.S += (short)v;', 'long': 'o.L += v;', 'uint': 'o.U += (uint)v;',
 'max': 'o.X = Math.Max(o.X, v);', 'clamp': 'o.X = Math.Clamp(o.X + v, 0, 50);', 'two': 'o.X += v; o.Y -= v;', 'twodep': 'o.X += v; o.Y += o.X;', 'twodep2': 'o.Y = o.X; o.X = v;', 'nest': 'o.In.X += v;', 'prop': 'o.P += v;', 'refprop': 'o.R += v;', 'cond': 'if (o.X < 20) o.X += v;', 'xor': 'o.X ^= v;', 'mul': 'o.X *= v;', 'aux': 'o.X += v * a.I;', 'auxif': 'if (a.I > 0) o.X += v;', 'fl': 'o.F += v * a.F;', 'fl2': 'o.F -= v;', 'fl3': 'o.F = v; o.F *= 0.1f;', 'checked': '{ o.X = unchecked(o.X + v); }', 'static': 'o.X += v + Zero;', 'shadow': 'int w = v; o.X += w;',
}
OUTE = 'public int X, Y, N; public short S; public long L; public uint U; public float F; public Inner In; public int P { readonly get => X; set => X = value & 1023; } [System.Diagnostics.CodeAnalysis.UnscopedRef] public ref int R => ref Y;'
for k, b in eachs.items(): case('Each_' + k, 'int', None, b, decl='public struct Inner { public int Q, X; }', out=OUTE, attr='Each', kextra='const int Zero = 0;' if k == 'static' else '')
for k in ('add', 'sub', 'horner', 'addn'): case('EachBoth_' + k, 'int', None, eachs[k], decl='public struct Inner { public int Q, X; }', out=OUTE, attr='EachBoth', extra=EVT.replace('{v}', 'int'))
for k in ('add', 'sub', 'horner', 'addn'): case('EachPulse_' + k, 'int', None, eachs[k], decl='public struct Inner { public int Q, X; }', out=OUTE, attr='EachPulse', extra=EVT.replace('{v}', 'int'), feed='-')
for v, k, b in (('float', 'add', 'o.F += v;'), ('uint', 'add', 'o.U += v;'), ('uint', 'sub', 'o.U -= v;'), ('byte', 'add', 'o.X += v;'), ('byte', 'addb', 'o.S += v;'), ('short', 'add', 'o.S += v;'), ('long', 'add', 'o.L += v;')): case(f'Each_{v}_{k}', v, None, b, decl='public struct Inner { public int Q, X; }', out=OUTE, attr='Each')
case('EachIdle_add', 'int', None, 'o.X += v;', decl='public struct Inner { public int Q, X; }', out=OUTE, attr='Each', kextra='public static void Idle(ref Out o) => o.N++;')

# ---- lane bodies: Apply on 4-byte columns, sizes 4, 8, 12, 16, misaligned, unions
applies_f = {
 'addmul': 'o.X += v * a.F;', 'set': 'o.X = v;', 'div': 'o.X = v / a.F;', 'divset': 'o.X /= v;', 'neg': 'o.X = -v;', 'negx': 'o.X = v - -o.X;', 'swap': 'o.X = o.Y; o.Y = v;', 'swap3': 'o.Y = o.X; o.X = v * o.Y;', 'chain': 'o.X += v; o.X *= a.F; o.X -= o.Y;', 'mixint': 'o.X = v * a.I + 0.5f;', 'intdiv': 'o.X = v + a.I / 2;', 'const': 'o.X = v * 3 + 1;', 'constneg': 'o.X = -0f + v;', 'constneg2': 'o.X = v * -1f;', 'big': 'o.X = v * 16777217 + 1e30f;', 'tiny': 'o.X = v * 1e-45f;', 'max': 'o.X = Math.Max(o.X, v);', 'maxf': 'o.X = MathF.Max(o.X, v);', 'int': 'o.X = a.I * a.I + v;', 'assoc': 'o.X = o.X + v + a.F;', 'assoc2': 'o.X = o.X + (v + a.F);', 'cast': 'o.X = (float)(v + a.F);', 'dbl': 'o.X = (float)(v * 0.1);', 'dblc': 'o.X = v * (float)0.1;', 'twoo': 'o.X = v; o.Y = o.X + 1;', 'pct': 'o.X = v % 3f;', 'both': 'o.X = v * o.Y; o.Y = v * o.X;', 'uconv': 'o.X = v + a.U;', 'minint': 'o.X = v + Math.Min(a.I, 7);', 'sqrt': 'o.X = MathF.Sqrt(v);', 'cond': 'o.X = v > 0 ? v : -v;', 'comp': 'o.X = o.Y = v;', 'paren': 'o.X = (v) * ((a.F));', 'plus': 'o.X = +v;', 'local': 'var t = v; o.X = t;', 'constf': 'o.X = v + Half;', 'nanc': 'o.X = v * float.NaN;', 'infc': 'o.X = v * float.PositiveInfinity;', 'maxc': 'o.X = v * float.MaxValue;', 'pi': 'o.X = v * MathF.PI;', 'incr': 'o.X += v; o.Y++;', 'long': 'o.X = v + a.I * 2L;', 'char': "o.X = v + 'a';", 'fdiv0': 'o.X = v / 0f;',
}
outs = {'8': 'public float X, Y;', '12': 'public float Z, X, Y;', '16': 'public int N; public float Y, Q, X;', '20': 'public byte B; public float X; public double D; public float Y;'}
for i, (k, b) in enumerate(applies_f.items()):
    o = list(outs.items())[i % 4]
    case(f'LaneF_{k}_{o[0]}', 'float', 'total = next;', b, out=o[1], kextra='const float Half = 0.5f;')
applies_i = {
 'add': 'o.X += v;', 'mul': 'o.X = v * a.I;', 'mulo': 'o.X *= v;', 'neg': 'o.X = -v;', 'sub': 'o.X = a.I - v;', 'max': 'o.X = Math.Max(o.X, v);', 'min': 'o.X = Math.Min(v, 3);', 'shl': 'o.X = v << a.I;', 'shr': 'o.X = v >> 1;', 'div': 'o.X = v / 3;', 'mod': 'o.X = v % 3;', 'f': 'o.F = v;', 'fmul': 'o.F = v * 0.1f;', 'fadd': 'o.F += v;', 'fint': 'o.F = v + a.I;', 'fint2': 'o.F = v * a.I * 0.5f;', 'fint3': 'o.F = 0.5f * v * a.I;', 'uns': 'o.X = v + (int)a.U;', 'cmp': 'o.X = v > a.U ? 1 : 0;', 'chk': 'o.X = v + a.I * 2 - 1;', 'maxneg': 'o.X = Math.Max(-v, a.I);', 'xor': 'o.X = v ^ a.I;', 'abs': 'o.X = Math.Abs(v);', 'maxm': 'o.X = Math.Max(o.X + v, 0);', 'clampish': 'o.X = Math.Min(Math.Max(o.X + v, 0), 100);', 'u': 'o.U = (uint)v;', 'hex': 'o.X = v + 0x7fffffff;', 'charc': "o.X = v + 'a';", 'bytec': 'o.X = v + B7;', 'short': 'o.X = v + a.I * S3;', 'two': 'o.X = v; o.F = o.X;',
}
outsi = {'8': 'public int X; public float F;', '12': 'public float F; public uint U; public int X;', '16': 'public long L; public int X; public float F; public uint U;'}
for i, (k, b) in enumerate(applies_i.items()):
    for o in (list(outsi.items())[i % 3], ('12', outsi['12'])) if k in ('add', 'max') else (list(outsi.items())[i % 3 if 'o.U' not in b else 1],):
        case(f'LaneI_{k}_{o[0]}', 'int', 'total += next;' if i % 2 else 'total = next;', b, out=o[1], kextra='const byte B7 = 7; const short S3 = 3;')
applies_u = {'add': 'o.U += v;', 'sub': 'o.U = v - a.U;', 'mul': 'o.U = v * 3;', 'max': 'o.U = Math.Max(o.U, v);', 'minc': 'o.U = Math.Min(v, 200);', 'f': 'o.F = v;', 'i': 'o.U = v + 1;', 'cmp': 'o.U = v > a.U ? v : a.U;', 'big': 'o.U = v + 4000000000;', 'max2': 'o.U = Math.Max(v, 1u + a.U);', 'neg': 'o.L = -v;', 'mixed': 'o.L = v + a.I;'}
for k, b in applies_u.items(): case(f'LaneU_{k}', 'uint', 'total = next;', b, out='public float F; public uint U; public long L;')
SV = 'public struct V { public float X; public int I; public byte P; }'
case('LaneS_pick', 'V', 'if (next.P >= total.P) total = next;', 'o.X = v.X * a.F; o.I += v.I;', decl=SV, out='public float X; public int I;')
case('LaneS_last', 'V', 'total = next;', 'o.X = v.X * a.F; o.I = v.I; o.X += v.I;', decl=SV, out='public float X; public int I;')
case('LaneS_sum', 'V', 'total.X += next.X; total.I += next.I;', 'o.X = v.X * a.F; o.I = v.I;', decl=SV.replace(' public byte P;', ''), out='public float X; public int I;')
case('LaneS_byte', 'V', 'total = next;', 'o.X = v.X; o.I = v.P;', decl=SV, out='public float X; public int I;')
case('LaneS_max', 'V', 'total.I = Math.Max(total.I, next.I); total.J = Math.Max(total.J, next.J);', 'o.X = v.I; o.I -= v.J;', decl='public struct V { public int I; public uint U; public int J; }'.replace(' public uint U;', ''), out='public float X; public int I;')
case('LaneS_nest', 'V', 'total = next;', 'o.In.X = v.R.F; o.In.Y = v.L.A; o.Q += v.L.F;', decl=NEST + ' public struct Inner { public float X, Y; }', out='public float Q; public Inner In;')
SL = 'System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.'
FO = 'System.Runtime.InteropServices.FieldOffset'
case('LaneMis_f', 'float', 'total = next;', 'o.X = v;', out='public byte A; public float X; public byte B, C, D;', extra='', attr='', decl='@@PACK@@')
case('LaneMis_f12', 'float', 'total = next;', 'o.X = v + o.Y;', out='public short A; public float X; public float Y; public short B;', decl='@@PACK@@')
case('LaneMis_i', 'int', 'total += next;', 'o.X += v;', out='public byte A; public int X; public byte B, C, D;', decl='@@PACK@@')
case('LaneMis_read', 'float', 'total = next;', 'o.X = v + a.F;', aux='public byte A; public float F; public byte B, C, D;', out='public float X;', decl='@@PACKA@@')
case('LaneMis_val', 'V', 'total = next;', 'o.X = v.X;', decl='[' + SL + 'Sequential, Pack = 1)] public struct V { public byte A; public float X; public byte B; }', out='public float X;')
case('LaneUni_a', 'float', 'total = next;', 'o.X = v; o.I += 1;', out=f'[{FO}(0)] public float X; [{FO}(0)] public int I; [{FO}(4)] public float Y;', decl='@@EXPL@@')
case('LaneUni_b', 'float', 'total = next;', 'o.X = v; o.Y = o.I;', out=f'[{FO}(0)] public float X; [{FO}(0)] public int I; [{FO}(4)] public float Y;', decl='@@EXPL@@')
case('LaneUni_c', 'float', 'total = next;', 'o.X = v; o.Z = o.Z + 1f; ', out=f'[{FO}(0)] public float X; [{FO}(0)] public float Z;', decl='@@EXPL@@')
case('LaneUni_v', 'V', 'total = next;', 'o.X = v.X; o.I = v.I;', decl=f'[{SL}Explicit)] public struct V {{ [{FO}(0)] public float X; [{FO}(0)] public int I; }}', out='public float X; public int I;')
case('LaneOne_f', 'float', 'total = next;', 'o = v * a;', out='@float', aux='@float')
case('LaneOne_i', 'int', 'total += next;', 'o += v;', out='@int', aux='@int')
case('LaneOne_ii', 'int', 'total += next;', 'o = Math.Max(o, v - a);', out='@int', aux='@int')

# ---- feeders
fe = {
 'dir': 'f.Direction * f.Clip.V', 'tick': 'f.Tick * 0.25f + f.Clip.V', 'within': 'f.Clip.V * (f.WithinClip + 1) / (float)f.ClipLength', 'track': 'f.Clip.V * f.Track.S', 'mut': 'f.Clip.V + H.Now', 'mutget': 'f.Clip.V + H.Get()', 'mutprop': 'f.Clip.V + H.P', 'autoprop': 'f.Clip.V + H.Auto', 'ro': 'f.Clip.V + H.Ro', 'roarr': 'f.Clip.V + H.Arr[0]', 'roref': 'f.Clip.V + H.Box.X',
 'dim': 'H.Call(new Src { A = f.Clip.V })', 'dim2': 'f.Clip.V + H.Call(new Loud())', 'bump': 'f.Clip.V + H.Bump()', 'trackidx': 'f.Clip.V + f.TrackIndex', 'inter': 'f.Clip.V + (f.Has(FrameFlags.ClipStart) ? 1 : 0)', 'interr': 'f.Clip.V + (f.Has(FrameFlags.Interrupted) ? 1 : 0)', 'synth': 'f.Clip.V + (f.Has(FrameFlags.Synthetic) ? 1 : 0)', 'flags': 'f.Clip.V + (int)f.Flags', 'back': 'f.IsBackward ? f.Clip.W : f.Clip.V', 'divz': 'f.Clip.V / (f.Clip.W - f.Clip.W)', 'idiv': 'f.Clip.V + 6 / (f.TrackIndex + 1)', 'rng': 'f.Clip.V + (H.Rng() > 2 ? 1 : 0)', 'time': 'f.Clip.V + (Environment.TickCount64 < 0 ? 1 : 0)', 'thread': 'f.Clip.V + (H.T++ >= 0 ? 0 : 1)', 'nullable': 'f.Clip.V + (H.Maybe ?? 0)', 'aux': '@aux',
}
H = '''public interface ISrc { float Get() => 1f; } public struct Src : ISrc { public float A; public float Get() => A * H.Scale; } public struct Loud : ISrc { public float Get() => H.Now++; } public struct Quiet : ISrc { }
public class Cell { public float X = 1; } public static class H { public static float Now; public static float Scale = 2; public static float Get() => Now; public static float P => Now * 2; public static float Auto { get; set; } public static readonly float Ro = 0.5f; public static readonly float[] Arr = { 1f }; public static readonly Cell Box = new(); public static float Call<T>(T s) where T : struct, ISrc => s.Get(); public static float Bump() => Now += 1; static uint _s = 1; public static uint Rng() { _s = _s * 1664525 + 1013904223; return _s >> 29; } [ThreadStatic] public static int T; public static float? Maybe; }'''
for k, b in fe.items():
    for m, body in (('last', 'total = next;'), ('fsum', 'total += next;')):
        if b == '@aux': case(f'Feed_{k}_{m}', 'float', body, feed='f.Clip.V + a.F', params='', extra='@aux', decl=H)
        else: case(f'Feed_{k}_{m}', 'float', body, feed=b, decl=H, tail='H.Now += 0.25f; H.Auto += 0.5f; H.Arr[0] += 1f; H.Box.X += 0.5f; H.Scale += 0.25f; H.Maybe = H.Now;')
    if b != '@aux': case(f'FeedEach_{k}', 'float', None, 'o.V = o.V * 0.5f + v; o.N++;', feed=b, decl=H, attr='Each', tail='H.Now += 0.25f; H.Auto += 0.5f; H.Arr[0] += 1f; H.Box.X += 0.5f; H.Scale += 0.25f; H.Maybe = H.Now;')
case('Blend_mut', 'float', 'total = next;', decl=H, blend='r = a; r.V = a.V + H.Now * t;', tail='H.Now += 0.25f;')
case('Blend_lin', 'float', 'total = next;', blend='r = a; r.V = a.V + (b.V - a.V) * t; r.W = b.W;')
case('Blend_lins', 'float', 'total += next;', blend='r = a; r.V = a.V + (b.V - a.V) * t; r.W = b.W;')
case('Blend_trk', 'float', 'total += next;', blend='r = a; r.V = a.V + (b.V - a.V) * t * S;')
case('Apply_static', 'int', 'total += next;', '{ H.Sum = H.Sum * 3 + v; o.V = H.Sum; o.N++; }', decl='public static class H { public static int Sum; }')
case('Apply_conditional', 'int', 'total += next;', '{ if (a.I > 0) o.V = v; else o.N++; }')

def emit(path):
    out = ['// generated by cases.py', '#pragma warning disable']
    games = []
    for i, c in enumerate(C):
        ns = 'Rv.' + c['name']
        v = c['val']
        W = lambda s: out.append(s)
        W(f'namespace {ns}\n{{')
        W('using System; using Tl;')
        if c['using']: W(c['using'].replace('@NS@', ns))
        decl = c['decl']; olay = alay = ''
        if decl == '@@PACK@@': decl, olay = '', f'[{SL}Sequential, Pack = 1)] '
        if decl == '@@PACKA@@': decl, alay = '', f'[{SL}Sequential, Pack = 1)] '
        if decl == '@@EXPL@@': decl, olay = '', f'[{SL}Explicit)] '
        W(decl)
        TO, TA = 'Out', 'Aux'
        o = c['out'] or f'public {v} V; public int N;'
        if o.startswith('@'): TO = o[1:]; TA = 'Aux'
        else: W(f'{olay}public struct Out {{ {o} }}')
        if c['aux'].startswith('@'):
            W(f'public struct Aux {{ public {c["aux"][1:]} F; }}')
        else: W(f'{alay}public struct Aux {{ {c["aux"]} }}')
        ap = c['apply'] or 'o.V = v; o.N++;'
        if c['aux'].startswith('@'): ap = re.sub(r'\ba\b', 'a.F', ap)
        if not ap.startswith('{') or ap.startswith('{ {'): ap = '{ ' + ap + ' }'
        elif ap.startswith('{ o.X += v; }'): ap = '{ o.X += v; }'
        at = c['attr']
        W(f'public struct Clip {{ public {v} V; public {v} W; }}')
        W(f'public struct Tr : IBlend<Clip> {{ {c["track"]} public void Blend(in Clip a, in Clip b, float t, out Clip r) {{ {c["blend"] or "r = t < 0.5f ? a : b;"} }} }}')
        kind = 'typeof(K)'
        TS = TO
        if at in ('Sum', 'Set', 'While'):
            kind = f'typeof(Tl.{at}<V>)'; TS = 'V'; TO = 'V'
        else:
            att = {'Each': '(Mode = KindMode.Each)', 'EachBoth': '(Mode = KindMode.Each, Accepts = KindEntries.Both)', 'EachPulse': '(Mode = KindMode.Each, Accepts = KindEntries.Pulses)'}.get(at, at)
            comb = '' if at.startswith('Each') or c['combine'] is None else f'public static void Combine(ref {v} total, in {v} next) {{ {c["combine"]} }}'
            W(f'[TimelineKind{att}] public partial struct K {{ {c["kextra"]} {comb}\npublic static void Apply(in {v} v, in Aux a, ref {TO} o) {ap} }}')
        feed = c['feed'] or 'f.IsBackward ? f.Clip.W : f.Clip.V'
        ex = c['extra']
        fa = ''
        if ex == '@aux': ex = ''; fa = ', in Aux a'
        W(f'[TimelineSystemMember(typeof(Sys))] public struct Ex : ITrack<Tr, Clip> {{ {c["more"]}')
        if feed != '-': W(f'[Feeds({kind})] public static {v} E(in Frame<Tr, Clip> f{fa}) => {feed};')
        W(ex + ' }')
        W(f'[TimelineSystem] public ref partial struct Sys {{ public Span<{TO}> O; public ReadOnlySpan<Aux> A; }}')
        W(f'public static class Go {{ public static void Run({TO}[] o, Aux[] a, TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) {{ var s = new Sys {{ O = o, A = a }}; try {{ if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }} finally {{ {c["tail"]} }} }} }}')
        W('}')
        games.append(f'new Game<{ns}.{TO if TO not in ("float", "int") else TO}, {ns}.Aux>("{c["name"]}", [typeof({ns}.Clip)], typeof({ns}.Tr), {ns}.Go.Run),'.replace(ns + '.float', 'float').replace(ns + '.int,', 'int,'))
    out.append('namespace Rv { public static partial class Games { public static IEnumerable<Game> All => Auto; public static readonly Game[] Auto = [\n' + '\n'.join(games) + '\n]; } }')
    open(path, 'w').write('\n'.join(out) + '\n')
import os, glob
def emit_parts(size=48):
    global C
    os.makedirs('src/parts', exist_ok=True)
    for f in glob.glob('src/parts/*.cs'): os.remove(f)
    whole, n = C, 0
    names = [c['name'] for c in whole]
    assert len(set(names)) == len(names), [x for x in names if names.count(x) > 1]
    while n * size < len(whole):
        C = whole[n * size:(n + 1) * size]
        emit(f'src/parts/P{n:02}.cs')
        n += 1
    print(len(whole), 'cases', n, 'parts')
if __name__ == '__main__': emit_parts()
