#!/usr/bin/env python3
"""patch.py <tree>: puts the reviewer's trial fixes for the known faults into a scratch tree; a fix whose place is gone is reported and skipped"""
import sys
root=sys.argv[1]
def put(path, *pairs):
    p=root+'/'+path; s=open(p).read()
    for name,a,b in pairs:
        if s.count(a)==0: print('skipped',name,path); continue
        s=s.replace(a,b); print('applied',name)
    open(p,'w').write(s)
put('src/Tl.Core/KindStore.Pack.cs',
 ('B1','(_packLive | _packLists) == 0 ? 0 : _pack->Record;','(_packLive | _packLists) == 0 ? 0 : Math.Max(64, _pack->Record);\n\n    [EditorBrowsable(EditorBrowsableState.Never)]\n    public bool PulseRow(int kind, int entity) => PulseRows(kind, entity >> 6, 1ul << entity) != 0;'),
 ('K1 rows','        for (var w = 0; w < p->Words; w++)\n        {\n            var into = c->Window + (nint)tick * record + w * 512;','        NativeMemory.Clear(lines, 64 * 8 * KindPack.Ahead);\n        for (var w = 0; w < p->Words; w++)\n        {\n            var into = c->Window + (nint)tick * record + w * 512;'),
 ('K1 window','                    c->Window = (byte*)NativeMemory.AlignedAlloc((nuint)(KindPack.Ahead * p->Record), 64);','                    c->Window = Zeroed<byte>(KindPack.Ahead * p->Record);'))
put('src/Tl.Core/KindAdopt.cs',
 ('B4 seats','            if (!KindScore.Listed(copy.Flags)) continue;\n            PackEdge edge = 0;','            if (copy.Timeline == 0 || !KindScore.Listed(copy.Flags)) continue;\n            PackEdge edge = 0;'),
 ('B4 deepen','if (copy.Substep == 0 || !KindScore.Listed(copy.Flags)','if (copy.Substep == 0 || copy.Timeline == 0 || !KindScore.Listed(copy.Flags)'),
 ('B4 crossed','if (copies[at].Substep == j && KindScore.Listed','if (copies[at].Substep == j && copies[at].Timeline != 0 && KindScore.Listed'))
put('src/Tl.Core/KindPackBuild.cs',
 ('K2','whole = Whole(l, values, at, codes, out shift);\n                if (whole)','whole = !many && (l.Pulses || !spans[kind].Mixed) && Whole(l, values, at, codes, out shift);\n                if (whole)'))
put('src/Tl.Gen.CSharp/SystemEmitter.cs',
 ('B3','(__level != 0 || (__g{side} >> __bit & 1) != 0))");','(__level != 0{(side == 1 ? " ? __ks.PulseRow(__kid, __e) :" : " ||")} (__g{side} >> __bit & 1) != 0))");'),
 ('B2 call','EmitIdle(shape, kind);','EmitIdle(shape, kind, bound);'),
 ('B2 head','void EmitIdle(KernelShape shape, KindDecl kind)','void EmitIdle(KernelShape shape, KindDecl kind, bool bound)'),
 ('B2','W("__kb &= ~__pk[__kw];");','W(bound ? "__kb &= ~(__fed && (uint)__kw < (uint)(__ph->Count + 63 >> 6) ? __pk[__kw] & ~__ph->Words[__kw] : __pk[__kw]);" : "__kb &= ~__pk[__kw];");'))
