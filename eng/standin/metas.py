import re,sys,os
root=os.path.abspath(os.path.join(os.path.dirname(__file__),'..','..'))+'/'
lines=[l.rstrip('\n')[29:] for l in open(sys.argv[1],encoding='utf-8-sig')]
i=next(k for k,l in enumerate(lines) if l.startswith('Unity wrote .meta'))
name=None; body=[]; made=[]
def flush(newline):
    global name,body
    if name:
        p=root+name
        if not os.path.exists(p):
            open(p,'w',newline='').write('\n'.join(body)+('\n' if newline else '')); made.append(name)
    name,body=None,[]
for l in lines[i+1:]:
    if l.startswith('##['): break
    m=re.match(r'^  (com\.tl\.unity/.*\.meta)$',l)
    if m: flush(True); name=m.group(1); continue
    if not l.startswith('    '): break
    t=l[4:]
    m=re.match(r'^(guid: [0-9a-f]{32})  (com\.tl\.unity/.*\.meta)$',t)
    if m: body.append(m.group(1)); flush(False); name=m.group(2); continue
    body.append(t)
flush(True)
print(made)
