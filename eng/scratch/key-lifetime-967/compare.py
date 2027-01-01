"""Compare two guarded lifetime implementations. No pre-guard build, timings or Unity."""
import os,sys,subprocess as sp,hashlib,xml.etree.ElementTree as ET,json,pathlib,collections
P=pathlib.Path
def require(ok,msg):
    if not ok:raise SystemExit(msg)
def sh(*args):
    return sp.check_output(args,text=True).strip()
def digest(f):
    require(f.is_file() and not f.is_symlink(),f.name)
    return hashlib.sha256(f.read_bytes()).hexdigest()
def git(*args):return sh('git',*args)
def names(file,kind):
    raw=file.read_bytes()
    require(0<len(raw)<20_000_000 and b'<!DOCTYPE' not in raw,'bad XML')
    xml=ET.fromstring(raw)
    rows=xml.findall('./{*}Results/{*}UnitTestResult')
    defs=xml.findall('./{*}TestDefinitions/{*}UnitTest')
    c=xml.find('./{*}ResultSummary/{*}Counters')
    require(c is not None and len(rows)==len(defs)>0 and all(int(c.get(x))==len(rows) for x in ['total','executed','passed']), 'unexpected totals')
    require(xml.find('./{*}ResultSummary').get('outcome')=='Completed','bad outcome')
    require(all(q.get('outcome')=='Passed' for q in rows),'not passed')
    ids=sorted(q.get('testId') for q in rows)
    require(len(ids)==len(set(ids)) and ids==sorted(q.get('id') for q in defs),'duplicate or unmatched test')
    ms=[q.find('./{*}TestMethod') for q in defs]
    census=collections.Counter(q.get('name').split('(')[0] for q in ms)
    if kind=='Core':
        require(sum(q.get('className')=='Tl.Core.Tests.DisposedTableTests' for q in ms)==8,'disposal count')
        want={'ADisposedTableWithLiveKeysThrowsForEveryKeyQuery':1,'AKeyedPlayCanBeRetiredBeforeDisposingTheTable':1,'DisposedInstanceKeyQueriesThrowEvenWithoutKeys':5,'ADisposedTableThrows':1}
    else:
        want={'KeyedHistoryFailsFastAfterItsPlaybackTableIsDisposed':2,'DisposingKeyedHistoryBeforeItsPlaybackTableRestoresThePresentAndAllowsNewHistory':1}
    require(all(census[name]==num for name,num in want.items()),'lifetime cases not found '+str(census))
    return sorted((q.get('testId'),q.get('testName')) for q in rows)
root=P.cwd()
helper=root/'helper/eng/scratch/key-lifetime-967'
require(sh('uname','-m')=='x86_64','not X64')
dot=P(os.environ['DOTNET_ROOT'])/'dotnet'
require(dot.is_file() and sh(dot,'--version')=='10.0.405','wrong SDK')
out=root/'receipts'
out.mkdir()
cases={}
products={}
for role,tree in [('guard','c45324227d8933ae4c6e4455e2bfee9d635b6259'),('reset','ca457839da52e103b2d7ddbae4e7081d7c988ba0')]:
    for mode in ['Release','Checked','NS21']:
        src=root/(role+'-'+mode)
        os.chdir(src)
        require(git('rev-parse','HEAD')=='08b5e87634bd0261dc7d33bf26a9b285a526006e' and not git('status','--porcelain','--untracked-files=all'),'dirty or wrong commit')
        require(git('rev-parse','HEAD^{tree}')=='9da367ec1bcc937795d5fe56dd6de6310defcca3','wrong tree')
        require(sh(dot,'--version')=='10.0.405','SDK drift')
        for patch in ['live.patch']+(['reset.patch'] if role=='reset' else []):
            sp.run(['git','apply','--index','--whitespace=error',helper/patch],check=True)
        def verify():
            require(git('write-tree')==tree and not git('diff','--name-only'),'not exact comparison source')
        verify()
        for kind,directory in [('Core','tests'),('Rewind','extensions')]:
            if mode=='NS21' and kind!='Core':continue
            project='Tl.'+kind+'.Tests'
            folder=src/directory/project
            binary=folder/'bin/Release/net10.0'
            label=mode+'-'+kind
            stem=role+'-'+label
            report=out/(stem+'.trx')
            args=[dot,'test',folder/(project+'.csproj'),'-c','Release','-m:1','-p:NuGetAudit=false','--results-directory',out,'--logger','trx;LogFileName='+report.name]
            if mode=='Checked':args+=['-p:TlChecked=true']
            if mode=='NS21':args+=['-p:TlCoreTfm=netstandard2.1']
            filt='FullyQualifiedName~Tl.Core.Tests.DisposedTableTests' if kind=='Core' else 'FullyQualifiedName~Tl.Rewind.Tests.UseTests.KeyedHistoryFailsFastAfterItsPlaybackTableIsDisposed|FullyQualifiedName~Tl.Rewind.Tests.UseTests.DisposingKeyedHistoryBeforeItsPlaybackTableRestoresThePresentAndAllowsNewHistory'
            args+=['--filter',filt]
            sp.run(args,check=True)
            verify()
            tests=names(report,kind)
            require(len(tests)==(8 if kind=='Core' else 3),'wrong count')
            if role=='guard':cases[label]=tests
            else:require(cases[label]==tests,'different discovered cases')
            core=digest(binary/'Tl.Core.dll')
            require(core==digest(src/'src/Tl.Core/bin/Release'/('netstandard2.1' if mode=='NS21' else 'net10.0')/'Tl.Core.dll'),'different copied product')
            if kind=='Core':
                require(digest(binary/'v1.tlib')==digest(folder/'v1.tlib'),'fixture mismatch')
                products[role,mode]=core
            else:require(products[role,mode]==core,'product changed across suites')
            record=dict(role=role,mode=mode,kind=kind,tree=tree,tests=len(tests),core=core,assembly=digest(binary/(project+'.dll')),trx=digest(report),ids=hashlib.sha256(json.dumps(tests).encode()).hexdigest())
            print('KEY_RESULT',json.dumps(record),flush=True)
            (out/(stem+'.json')).write_text(json.dumps(record)+'\n')
require(len(set(products.values()))==6,'checked/release or guard/reset not distinct')
print('KEY_PAIR_PASS',sum(map(len,cases.values()))*2)
