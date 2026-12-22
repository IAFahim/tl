import random
# kind templates: value type, attr, combine, apply, feeder, extra
T = {
 'setsum': ('int', '', 'total += next;', 'a.X = v; a.N++;', 'f.Clip.I', ''),
 'eachadd': ('int', 'Mode = KindMode.Each', None, 'a.X += v;', 'f.Clip.I * f.Direction', ''),
 'horner': ('int', '', 'total = total * 2 + next;', 'a.X = a.X * 3 + v; a.N++;', 'f.Clip.I', ''),
 'pick': ('Pk', '', 'if (next.P >= total.P) total = next;', 'b.Y = a.X + v.X;', 'new Pk { X = f.Clip.F, P = f.Clip.I }', ''),
 'pickgt': ('Pk', '', 'if (next.P > total.P) total = next;', 'b.Z = b.Y - v.X;', 'new Pk { X = f.Clip.F, P = f.Clip.I }', ''),
 'fsum': ('float', '', 'total += next;', 'a.F = a.F * 0.5f + v * b.Y;', 'f.Clip.F', ''),
 'impure': ('int', '', 'total += next;', 'a.X ^= v; b.Z += a.X;', 'f.Clip.I + H.Now', ''),
 'eachh': ('int', 'Mode = KindMode.Each', None, 'a.X = a.X * 2 + v;', 'f.Clip.I', ''),
 'both': ('int', 'Accepts = KindEntries.Both', 'total += next;', 'b.Y -= v * a.X;', 'f.Clip.I', '[Pulse(typeof(@K), On = ClipEvent.Start)] public static int P(in Frame<@T, @C> f) => f.Clip.I + 1; [Pulse(typeof(@K), On = ClipEvent.End)] public static int Q(in Frame<@T, @C> f) => f.Clip.I + 2;'),
 'bothodd': ('int', 'Accepts = KindEntries.Both', 'total = total * 2 + next;', 'b.Y = b.Y * 0.5f + v;', 'f.Clip.I', '[Pulse(typeof(@K), On = ClipEvent.Start)] public static int P(in Frame<@T, @C> f) => f.Clip.I + 1;'),
 'pulses': ('int', 'Accepts = KindEntries.Pulses', 'total += next;', 'a.X -= v; b.Z = b.Z * 0.5f + a.X;', None, '[Pulse(typeof(@K), On = ClipEvent.Start)] public static int P(in Frame<@T, @C> f) => f.Clip.I + 1;'),
 'pulseach': ('int', 'Accepts = KindEntries.Pulses, Mode = KindMode.Each', None, 'a.X -= v;', None, '[Pulse(typeof(@K), On = ClipEvent.Start)] public static int P(in Frame<@T, @C> f) => f.Clip.I + 1;'),
 'pulseachh': ('int', 'Accepts = KindEntries.Pulses, Mode = KindMode.Each', None, 'a.X = a.X * 3 - v;', None, '[Pulse(typeof(@K), On = ClipEvent.End)] public static int P(in Frame<@T, @C> f) => f.Clip.I + 1;'),
 'idle': ('float', '', 'total = next;', 'a.F = v + a.X;', 'f.Clip.F', '@Ipublic static void Idle(ref Ca a) { a.F *= 0.5f; a.N--; }'),
 'idlesum': ('int', 'Accepts = KindEntries.Both', 'total += next;', 'a.N += v; b.Y = a.F;', 'f.Clip.I', '@Ipublic static void Idle(ref Ca a, ref Cb b) { b.Y += a.X; a.N ^= 5; }'),
 'entity': ('int', '', 'total += next;', 'a.X = a.X - v;', 'f.Clip.I * x.I', '@X'),
 'entityeach': ('float', 'Mode = KindMode.Each', None, 'a.F = a.F * 0.5f + v;', 'f.Clip.F * x.F', '@X'),
 'max': ('int', '', 'total = Math.Max(total, next);', 'a.X = Math.Max(a.X, v);', 'f.Clip.I', ''),
 'orflag': ('byte', '', 'total |= next;', 'a.N |= v; b.Z += v;', '(byte)f.Clip.I', ''),
 'lane': ('float', '', 'total = next;', 'b.Y = v * x.F + b.Z;', 'f.Clip.F', ''),
 'lane2': ('float', '', 'total += next;', 'b.Z = b.Y; b.Y = v; a.F -= b.Z;', 'f.Clip.F', ''),
 'grouped': ('int', 'Accepts = KindEntries.Both, Group = "G"', 'total += next;', 'a.X += v * 7;', 'f.Clip.I', '[Pulse(typeof(@K), On = ClipEvent.Start)] public static int P(in Frame<@T, @C> f) => f.Clip.I + 1;'),
 'groupedp': ('int', 'Accepts = KindEntries.Pulses, Group = "G"', 'total = total * 2 + next;', 'a.X += v * 5;', None, '[Pulse(typeof(@K), On = ClipEvent.Start)] public static int P(in Frame<@T, @C> f) => f.Clip.I + 1;'),
}
def game(name, kinds, share=False, disturb=True):
    o = [f'namespace Rv.{name}\n{{\nusing System; using Tl;', 'public struct Pk { public float X; public int P; } public struct Ca { public int X; public float F; public int N; } public struct Cb { public float Y, Z; } public struct Aux { public float F; public int I; } public static class H { public static int Now; }']
    clips = []
    for i, k in enumerate(kinds):
        v, attr, comb, app, feed, extra = T[k]
        K = f'K{i}{k}'; c = 0 if share else i; Cn, Tn = f'Clip{c}', f'Tr{c}'
        if c == len(clips):
            clips.append(Cn)
            o.append(f'public struct {Cn} {{ public int I; public float F; }} public struct {Tn} : IBlend<{Cn}> {{ public float S; public void Blend(in {Cn} a, in {Cn} b, float t, out {Cn} r) {{ r = a; r.F = a.F + (b.F - a.F) * t; r.I = t < 0.5f ? a.I : b.I; }} }}')
        idle = extra[2:] if extra.startswith('@I') else ''
        x = ', in Aux x' if extra == '@X' else ''
        extra = '' if extra.startswith('@I') or extra == '@X' else extra
        extra = extra.replace('@K', K).replace('@T', Tn).replace('@C', Cn)
        at = f'(Order = {i}' + (', ' + attr if attr else '') + ')'
        cb = f'public static void Combine(ref {v} total, in {v} next) {{ {comb} }}' if comb else ''
        o.append(f'[TimelineKind{at}] public struct {K} {{ {cb} public static void Apply(in {v} v, in Aux x, ref Ca a, ref Cb b) {{ {app} }} {idle} }}')
        fd = f'[Feeds(typeof({K}))] public static {v} E(in Frame<{Tn}, {Cn}> f{x}) => {feed};' if feed else ''
        o.append(f'[TimelineSystemMember(typeof(Sys))] public struct Ex{i} : ITrack<{Tn}, {Cn}> {{ {fd} {extra} }}')
    o.append('[TimelineSystem] public ref partial struct Sys { public Span<Ca> A; public Span<Cb> B; public ReadOnlySpan<Aux> X; }')
    o.append('public struct Both { public Ca A; public Cb B; }')
    o.append('''public sealed class Go() : Game("@N", [@C], typeof(Tr0)) { Ca[] a = []; Cb[] b = []; Aux[] x = [];
 public override void Open(int n, int seed) { a = new Ca[n]; b = new Cb[n]; x = new Aux[n]; H.Now = 0; var r = new Random(seed); for (var i = 0; i < n; i++) { a[i] = new Ca { X = r.Next(9), F = r.Next(9) * 0.3f }; b[i].Y = i * 0.1f; x[i] = new Aux { F = r.Next(5) * 0.7f, I = r.Next(-3, 4) }; } }
 public override void Run(TimelineWorld w, PlaybackTable p, bool forward, TlWorkers? k) { H.Now++; var s = new Sys { A = a, B = b, X = x }; if (k == null) s.Run(w, p, forward); else s.Run(w, p, forward, k); }
 public override byte[] State() => [.. System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()), .. System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan())];
 public override string Show(int e) => Library.Text(a[e]) + " " + Library.Text(b[e]) + " | " + Library.Text(x[e]); }'''.replace('@N', name).replace('@C', ', '.join(f'typeof({c})' for c in clips)))
    o.append('}')
    return '\n'.join(o)
def part(path, seed, count, lo=3, hi=9):
    r = random.Random(seed); src = ['#pragma warning disable']; names = []
    keys = list(T)
    for g in range(count):
        n = r.randint(lo, hi)
        ks = [r.choice(keys) for _ in range(n)]
        name = f'Fused{seed}_{g}'
        src.append(game(name, ks, share=r.random() < 0.3)); names.append((name, ks))
    src.append('namespace Rv { public static partial class Games { public static IEnumerable<Game> All => [' + ', '.join(f'new Rv.{n}.Go()' for n, _ in names) + ']; } }')
    open(path, 'w').write('\n'.join(src) + '\n')
    with open(path.replace('.cs', '.txt'), 'w') as f:
        for n, k in names: f.write(n + ' ' + ' '.join(k) + '\n')
part('src/parts/F1.cs', 1, 16); part('src/parts/F2.cs', 2, 16); part('src/parts/F3.cs', 3, 8, 11, 16)
