import sys
def load(p):
    d = {}
    for line in open(p):
        if '|' in line:
            head, h = line.rstrip('\n').split('|', 1); parts = head.split(' ')
            k = ' '.join(parts[:4]); d[k] = (' '.join(parts[4:]).strip(), h.split(' '))
        else: d[line.split(' LIBRARY')[0].strip()] = (line.strip(), [])
    return d
for part in sys.argv[1:]:
    a, b = load(f'log/base-{part}.txt'), load(f'log/feat-{part}.txt')
    bad = {}
    if a.keys() != b.keys(): print(part, 'KEYS differ', set(a) ^ set(b))
    for k in a:
        if k not in b: continue
        (ea, ha), (eb, hb) = a[k], b[k]
        first = next((i for i, (x, y) in enumerate(zip(ha, hb)) if x != y), None)
        if first is None and len(ha) != len(hb): first = min(len(ha), len(hb))
        if first is not None or ea != eb: bad.setdefault(k.split(' ')[0], []).append((k, first, ea[:90], eb[:90]))
    print(part, len(a), 'runs', sum(len(v[1]) for v in a.values()), 'steps', len(bad), 'games differ')
    for g, l in bad.items():
        print('  ', g, len(l), 'runs; first:', l[0])
    lib = {k.split(' ')[0]: v[0] for k, v in a.items() if not v[1]}
    for g, l in lib.items(): print('   library:', l[:200])
