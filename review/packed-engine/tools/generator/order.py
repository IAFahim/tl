import subprocess,re,sys
def dump(t,g,step,seed):
    o=subprocess.run(['dotnet',f'out/{t}/20/Rv.dll',f'/tmp/q-{t}.txt',g,str(seed),str(step),'n72'],capture_output=True,text=True).stdout
    return [tuple(map(int,re.match(r'e\d+: \{V=(-?\d+) N=(-?\d+) Q=(-?\d+)\}',l).groups())) for l in o.split('\n') if re.match(r'e\d+:',l)]
for g,f in (('OrderIdle',2),('OrderBothIdle',2),('OrderDeclared',1),('OrderMax',1),('OrderPulse',1)):
    for t in ('base','feat'):
        bad=[]
        for step in (20,60,61,62,120):
            a,b=dump(t,g,step-1,0),dump(t,g,step,0)
            seq=[(b[e][f],e) for e in range(72) if b[e][f]!=a[e][f]]
            asc=all(x[0]<y[0] for x,y in zip(seq,seq[1:]))
            if not asc: bad.append(step)
        print(g,t,'not in entity order at steps',bad)
