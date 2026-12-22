#!/usr/bin/env python3
"""crash.py <profile> <seed> <text the stack must hold> [arms]: shrinks a script that kills the process under guard.sh, saves faults/crash-<profile>-<seed>.json"""
import json, os, subprocess, sys, time
here = os.path.dirname(os.path.abspath(__file__))
profile, seed, key = sys.argv[1:4]
arms = sys.argv[4] if len(sys.argv) > 4 else 'base,feat'
os.makedirs(here + '/faults', exist_ok=True)
out = f'{here}/faults/crash-{profile}-{seed}.json'
work = f'/tmp/crash-{os.getpid()}.json'
runs = 0
def bad(script, keep=False):
    global runs
    runs += 1
    json.dump(script, open(work, 'w'))
    r = subprocess.run([here + '/guard.sh', '--arms', arms, '--replay', work], capture_output=True, text=True, timeout=120)
    return key in r.stdout + r.stderr and r.returncode not in (0, 1)
subprocess.run([here + '/run.sh', '--arms', arms, '--profiles', profile, '--seeds', seed, '--save', out], check=True)
s = json.load(open(out))
assert bad(s), 'does not crash'
limit = time.time() + float(os.environ.get('SECONDS_MAX', '240'))
def attempt(t):
    global s
    if time.time() < limit and bad(t):
        s = t
        return True
    return False
def acts(a): return dict(s, Acts=a)
for e in (1, 2, 3, 9, 33, 64, 65, 128):
    t = json.loads(json.dumps(s))
    for x in t['Spec']['Tables']: x['Entities'] = min(x['Entities'], e)
    if attempt(t): break
size = max(1, len(s['Acts']) // 2)
while size:
    at = len(s['Acts']) - size
    while at >= 0:
        attempt(acts(s['Acts'][:at] + s['Acts'][at + size:]))
        at = min(at, len(s['Acts'])) - size
    if size == 1: break
    size //= 2
t = json.loads(json.dumps(s)); t['Spec']['Workers'] = 0; attempt(t)
json.dump(s, open(out, 'w'), indent=1)
print(f'{runs} runs, {len(s["Acts"])} acts, tables {s["Spec"]["Tables"]}, workers {s["Spec"]["Workers"]}')
print('\n'.join(s['Acts'][:60]))
used = {int(a.split(',')[3]) for a in s['Acts'] if a.startswith('Start')}
for u in sorted(used)[:6]:
    t = s['Spec']['Libraries'][0]['Timelines'][u - 1]
    print(u, t['Duration'], 'loops' if t['Loops'] else 'hold' if t['Hold'] else t['Next'], t['Channel'], [(k['Type'], [(c['Start'], c['End'], c['Raw']) for c in k['Clips']]) for k in t['Tracks']], t['Markers'])
