#!/usr/bin/env python3
"""Standalone TL972 ARM64 V3 attribution diagnostic, never original qualification."""
import argparse
import hashlib
import json
import pathlib
import re
import shlex
import sys
import uuid
import xml.etree.ElementTree as ET

NS="{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}"
TEST="Tl.Core.Tests.PlaybackImageTests"
METHOD="ReservingAnyNumberOfBlocksKeepsTheirOrderAndAllocatesNoManagedMemory"
BASE=f"{TEST}.{METHOD}"
BLOCKS=(1,4,5,300)
STAGES=("reserve-begin","reserve-acquire","install-begin","install-acquire",
        "zero-check","poison-fill","free-block","release-reservations")
LABELS={f"{BASE}(blocks: {n})":n for n in BLOCKS}
COUNTERS={"total","executed","passed","failed","error","timeout","aborted","inconclusive",
          "passedButRunAborted","notRunnable","notExecuted","disconnected","warning","completed","inProgress","pending"}
class Hold(ValueError): pass
def need(ok,reason):
    if not ok: raise Hold(reason)
def read(p,limit=64*1024*1024):
    need(p.is_file() and not p.is_symlink(),"EVIDENCE_MISSING")
    need(p.stat().st_size<=limit,"EVIDENCE_SIZE")
    return p.read_bytes()
def sha(data): return hashlib.sha256(data).hexdigest()
def singleton(root,name):
    a=root.findall(NS+name); need(len(a)==1,"TRX_SHAPE"); return a[0]
def number(s):
    need(isinstance(s,str) and re.fullmatch(r"-?[0-9]{1,19}",s) is not None,"NUMERIC_SHAPE")
    return int(s)
def guid(s):
    try: return str(uuid.UUID(s))
    except (ValueError,TypeError,AttributeError): raise Hold("TRX_ID")
def actual_assembly(root):
    b=root/"tests/Tl.Core.Tests/bin/Release/net10.0"
    path=b/"Tl.Core.Tests.dll"
    need(path.is_file() and path.resolve()==path,"TEST_IMAGE")
    return path

def checked_ordinary_release(command,core):
    args=shlex.split(command)
    defines=[a.split(":",1)[1] for a in args if a.lower().startswith(("/define:","-define:","/d:","-d:"))]
    optimize=[a for a in args if re.fullmatch(r"[/-](?:optimize|o)(?:[+-]|:.*)?",a,re.IGNORECASE)]
    checked=[a for a in args if re.fullmatch(r"[/-]checked(?:[+-]|:.*)?",a,re.IGNORECASE)]
    need(len(defines)==1 and optimize==["/optimize+"] and checked in ([],["/checked-"]),"CSC_RELEASE_PROFILE")
    symbols=set(re.split("[;,]",defines[0]))
    need({"RELEASE","NET10_0"}<=symbols and not {"DEBUG","TL_CHECKED","TLCORE21"}.intersection(symbols),"CSC_RELEASE_PROFILE")
    if core: need({"TL_SIMD","TL_JIT"}<=symbols,"CSC_RELEASE_PROFILE")

def core_runtime_dependency(deps):
    target=deps.get("runtimeTarget",{}).get("name")
    need(target==".NETCoreApp,Version=v10.0","TEST_TFM")
    targets=deps.get("targets",{}).get(target,{})
    libraries=deps.get("libraries",{})
    wanted={"Tl.Runtime/5.0.0":"project","Tl.Core/5.0.0.0":"reference"}
    carrier={"runtime":{"Tl.Core.dll":{"assemblyVersion":"5.0.0.0","fileVersion":"5.0.0.0"}}}
    seen={k for k,v in targets.items() if any(
        name.replace("\\","/").rsplit("/",1)[-1].casefold()=="tl.core.dll"
        for section in ("runtime","runtimeTargets","native") for name in v.get(section,{}))}
    need(seen==set(wanted) and all(targets[k]==carrier and
         libraries.get(k)=={"type":kind,"serviceable":False,"sha512":""}
         for k,kind in wanted.items()),"CORE_RUNTIME_DEPENDENCY")

def snapshot(root,ev,packages):
    b=actual_assembly(root).parent
    build=read(ev/"build.log").decode("utf-8")
    for k in ("Warning","Error"):
        need(re.findall(r"(?m)^\s*(\d+) "+k+r"\(s\)\s*$",build)==["0"],"BUILD_DIAGNOSTICS")
    commands=[l for l in build.splitlines() if "/out:" in l and "/noconfig" in l]
    host=[l for l in commands if re.search(r'/out:(?:"?[^"\s]*[/\\])?Tl\.Core\.Tests\.dll(?:"|\s|$)',l)]
    need(len(host)==1 and "PlaybackImageTests.cs" in host[0] and "/optimize+" in host[0]
         and "NET10_0" in host[0] and "RELEASE" in host[0] and "/pathmap:" in host[0],
         "CSC_TEST_IMAGE")
    core_csc=[l for l in commands if re.search(r'/out:(?:"?[^"\s]*[/\\])?Tl\.Core\.dll(?:"|\s|$)',l) and "NET10_0" in l]
    need(len(core_csc)==1 and "PlaybackImage.cs" in core_csc[0] and "/optimize+" in core_csc[0]
         and "RELEASE" in core_csc[0] and "/pathmap:" in core_csc[0],"CSC_CORE_IMAGE")
    checked_ordinary_release(host[0],False)
    checked_ordinary_release(core_csc[0],True)
    graph={}
    for p in (root/"src/Tl.Core/obj/project.assets.json",root/"tests/Tl.Core.Tests/obj/project.assets.json"):
        raw=read(p); g=json.loads(raw)
        src=g.get("project",{}).get("restore",{}).get("sources")
        need(isinstance(src,dict) and set(src)=={"https://api.nuget.org/v3/index.json"},"RESTORE_SOURCE")
        graph[str(p.relative_to(root))]=sha(raw)
    need(read(ev/"restore.exit",16)==b"0\n" and read(ev/"build.exit",16)==b"0\n","BUILD_EXIT")
    images={n:sha(read(b/n)) for n in ("Tl.Core.dll","Tl.Core.pdb","Tl.Core.Tests.dll","Tl.Core.Tests.pdb",
                                        "Tl.Core.Tests.deps.json","Tl.Core.Tests.runtimeconfig.json")}
    for n in ("Tl.Core.dll","Tl.Core.pdb"):
        need(images[n]==sha(read(root/"src/Tl.Core/bin/Release/net10.0"/n)),"CORE_COPY")
    deps=json.loads(read(b/"Tl.Core.Tests.deps.json"))
    core_runtime_dependency(deps)
    ars={str(p.relative_to(packages)):sha(read(p,128*1024*1024))
         for p in sorted(packages.rglob("*.nupkg")) if p.is_file()}
    need(bool(ars),"PACKAGE_ARCHIVES")
    return dict(images=images,assets=graph,packageArchiveCount=len(ars),
        packageArchivesSHA256=sha(json.dumps(ars,sort_keys=True).encode()),
        sdkSHA256=sha(read(ev/"sdk.txt")),restoreSHA256=sha(read(ev/"restore.log")),
        buildSHA256=sha(read(ev/"build.log")),testCscSHA256=sha(host[0].encode()),coreCscSHA256=sha(core_csc[0].encode()))

def phase(message,blocks):
    lines=message.splitlines()
    need(len(lines)==9,"PHASE_SHAPE")
    m=re.fullmatch(r"RESERVATION_ALLOCATION blocks=(\d+) allocated=(-?\d+) attributed=(-?\d+) trailing=(-?\d+) calibrated=(True|False) idle=(-?\d+) positive=(-?\d+) controlTotal=(-?\d+)",lines[0])
    need(m is not None and number(m[1])==blocks,"PHASE_HEADER")
    allocated,attributed,trailing=map(number,m.groups()[1:4])
    calibrated=m[5]=="True"
    idle,positive,total=map(number,m.groups()[5:])
    rows=[]
    for i,(stage,line) in enumerate(zip(STAGES,lines[1:])):
        v=re.fullmatch(re.escape(stage)+r" bytes=(-?\d+) samples=(\d+) negative=(\d+) firstPass=(-?\d+) firstIndex=(-?\d+)",line)
        need(v is not None,"PHASE_STAGE")
        amount,samples,negative,fp,fi=map(number,v.groups())
        limit=2 if i in (0,2,7) else 2*blocks if i==1 else 2*blocks-1
        need(0<=negative<=samples<=limit,"PHASE_SAMPLE_COUNT")
        if samples==0: need(amount==0 and negative==0 and fp==0 and fi==0,"PHASE_ZERO")
        else:
            need(fp in (0,1),"PHASE_FIRST_PASS")
            need(fi==-1 if i in (0,2,7) else 0<=fi<(blocks if i==1 else blocks-fp),"PHASE_FIRST_INDEX")
            if negative==0: need(amount>=samples,"PHASE_POSITIVE_COUNT")
        rows.append(dict(stage=stage,bytes=amount,nonzeroSamples=samples,negativeSamples=negative,
                         firstPass=fp,firstIndex=fi))
    need(attributed==trailing+sum(r["bytes"] for r in rows),"PHASE_ACCOUNTING")
    good=allocated>0 and attributed==allocated and trailing>=0 and all(r["bytes"]>=0 and r["negativeSamples"]==0 for r in rows)
    cal=calibrated and idle==0 and positive>=257 and total==positive
    # This records an interval credit only, not allocation source or actual object size.
    return dict(blocks=blocks,allocated=allocated,attributed=attributed,trailing=trailing,
                calibrated=calibrated,idle=idle,positive=positive,controlTotal=total,stages=rows,
                intervalCredit=good and cal)

def trx(path,code,actual_exit):
    raw=read(path)
    x=ET.fromstring(raw); need(x.tag==NS+"TestRun","TRX_NAMESPACE"); guid(x.get("id"))
    results=singleton(x,"Results").findall(NS+"UnitTestResult")
    definitions=singleton(x,"TestDefinitions").findall(NS+"UnitTest")
    entries=singleton(x,"TestEntries").findall(NS+"TestEntry")
    summary=singleton(x,"ResultSummary"); c=singleton(summary,"Counters")
    need(set(c.attrib)==COUNTERS,"TRX_COUNTERS")
    v={k:number(c.attrib[k]) for k in COUNTERS}
    need(v["total"]==v["executed"]==422 and v["passed"]+v["failed"]==422
         and all(v[k]==0 for k in COUNTERS-{"total","executed","passed","failed"}),"TRX_CENSUS")
    want_exit=int(v["failed"]>0)
    need(actual_exit==want_exit and summary.get("outcome")==("Failed" if want_exit else "Completed"),"TEST_EXIT")
    need(len(results)==len(definitions)==len(entries)==422,"TRX_JOIN_CENSUS")
    found={}; defs={}; ents={}
    failures=[]; rows={}; unexpected=0
    for a in definitions:
        t=guid(a.get("id")); e=guid(singleton(a,"Execution").get("id")); m=singleton(a,"TestMethod")
        need(t not in defs and m.get("codeBase")==str(code) and a.get("storage")==str(code).lower()
             and m.get("adapterTypeName")=="executor://xunit/VsTestRunner3/netcore/","TRX_DEFINITION")
        defs[t]=(e,a.get("name"),m.get("className"),m.get("name"))
    for a in entries:
        t=guid(a.get("testId")); e=guid(a.get("executionId")); l=guid(a.get("testListId"))
        need(t not in ents,"TRX_ENTRY")
        ents[t]=(e,l)
    execution=set()
    for a in results:
        t=guid(a.get("testId")); e=guid(a.get("executionId")); l=guid(a.get("testListId"))
        n=a.get("testName")
        need(t not in found and e not in execution and t in defs and t in ents
             and defs[t][:2]==(e,n) and ents[t]==(e,l),"TRX_JOIN")
        execution.add(e); found[t]=a.get("outcome")
        need(found[t] in ("Passed","Failed"),"TRX_OUTCOME")
        if found[t]=="Failed": failures.append(n)
        if n not in LABELS:
            need(not isinstance(n,str) or not n.startswith(BASE+"("),"UNEXPECTED_TARGET_ROW")
            if found[t]=="Failed": unexpected+=1
            continue
        b=LABELS[n]
        need(b not in rows and defs[t][2:]==(TEST,METHOD),"TARGET_DEFINITION")
        if found[t]=="Passed":
            rows[b]=dict(blocks=b,outcome="Passed",intervalCredit=False); continue
        err=singleton(singleton(a,"Output"),"ErrorInfo")
        msg=singleton(err,"Message").text or ""
        stack=singleton(err,"StackTrace").text or ""
        if not msg.startswith("RESERVATION_ALLOCATION "):
            rows[b]=dict(blocks=b,outcome="Failed",intervalCredit=False,otherFailure=True)
            continue
        # Exact source is CI-path-mapped, and the V3 report is emitted from this method.
        need(re.search(r"(?m)^\s+at "+re.escape(BASE)+r"\(Int32 blocks\) in /_/tests/Tl\.Core\.Tests/PlaybackImageTests\.cs:line (?:349|350)\s*$",stack) is not None,"PHASE_STACK")
        rows[b]=dict(outcome="Failed",**phase(msg,b))
    need(set(found)==set(defs)==set(ents) and set(rows)==set(BLOCKS)
         and len(failures)==v["failed"] and sum(k=="Passed" for k in found.values())==v["passed"],"TRX_RESULT_CENSUS")
    outs=singleton(summary,"Output").findall(NS+"StdOut")
    need(len(outs)==1 and "xUnit.net VSTest Adapter v4.0.2+d799250f0b (64-bit .NET 10.0.16)" in (outs[0].text or ""),"RUNTIME_ADAPTER")
    runErrors=[]
    for node in x.iter(NS+"RunInfo"):
        if node.get("outcome")=="Error":
            m=re.fullmatch(r"\[xUnit\.net \d{2}:\d{2}:\d{2}\.\d{2}\] {5}(.+) \[FAIL\]",singleton(node,"Text").text or "")
            need(m is not None,"TRX_RUN_ERROR")
            runErrors.append(m[1])
        else: need(node.get("outcome")=="Information","TRX_RUN_INFO")
    need(sorted(runErrors)==sorted(failures),"TRX_RUN_ERROR_CENSUS")
    red300=rows[300].get("intervalCredit") is True
    anycredit=any(r.get("intervalCredit") for r in rows.values())
    status=("UNRELATED_FAILURE_HOLD" if unexpected else
            "V3_300_INTERVAL_CREDIT_OBSERVED_ORIGINAL_HOLD" if red300 else
            "V3_OTHER_INTERVAL_CREDIT_ORIGINAL_HOLD" if anycredit else
            "V3_CLEAN_ORIGINAL_HOLD" if not v["failed"] else "V3_DIAGNOSTIC_RED_UNATTRIBUTED_HOLD")
    return dict(status=status,originalGateStillHold=True,actualExit=actual_exit,passed=v["passed"],
        failed=v["failed"],unexpectedFailureCount=unexpected,targetRows=[rows[b] for b in BLOCKS],
        trxSHA256=sha(raw),diagnosticDoesNotIdentifyAllocationObjectOrBGC=True)

def self_test():
    a="RESERVATION_ALLOCATION blocks=300 allocated=776 attributed=776 trailing=0 calibrated=True idle=0 positive=288 controlTotal=288"
    rows=[f"{s} bytes={776 if i==1 else 0} samples={1 if i==1 else 0} negative=0 firstPass=0 firstIndex={7 if i==1 else 0}" for i,s in enumerate(STAGES)]
    raw="\n".join([a,*rows])+"\n"
    need(phase(raw,300)["intervalCredit"],"SELF_TEST")
    need(not phase(raw.replace("calibrated=True","calibrated=False"),300)["intervalCredit"],"SELF_TEST")
    need(not phase(raw.replace("allocated=776","allocated=775"),300)["intervalCredit"],"SELF_TEST")
    bad=[raw.replace("blocks=300","blocks=301"),raw.replace("attributed=776","attributed=775"),
         raw.replace("firstIndex=7","firstIndex=300"),raw.replace("samples=1","samples=601"),
         raw.replace("zero-check","free-block"),raw+"unexpected\n",
         raw.replace("poison-fill bytes=0","poison-fill bytes=1")]
    for item in bad:
        try: phase(item,300)
        except Hold: pass
        else: raise Hold("SELF_TEST")
    core_dependency={"runtimeTarget":{"name":".NETCoreApp,Version=v10.0"},"targets":{".NETCoreApp,Version=v10.0":{
        k:{"runtime":{"Tl.Core.dll":{"assemblyVersion":"5.0.0.0","fileVersion":"5.0.0.0"}}}
        for k in ("Tl.Runtime/5.0.0","Tl.Core/5.0.0.0")}},"libraries":{
        "Tl.Runtime/5.0.0":{"type":"project","serviceable":False,"sha512":""},
        "Tl.Core/5.0.0.0":{"type":"reference","serviceable":False,"sha512":""}}}
    core_runtime_dependency(core_dependency)
    target_key=".NETCoreApp,Version=v10.0"
    invalid_dependencies=[]
    for mode in range(6):
        x=json.loads(json.dumps(core_dependency))
        targets=x["targets"][target_key]
        if mode==0: targets.pop("Tl.Core/5.0.0.0")
        if mode==1: targets["Tl.Foreign/5.0.0"]=targets["Tl.Core/5.0.0.0"]
        if mode==2: x["libraries"]["Tl.Core/5.0.0.0"]["type"]="project"
        if mode==3: targets["Tl.Runtime/5.0.0"]["runtime"]["Tl.Core.dll"]["fileVersion"]="5.0.0.1"
        if mode==4: targets["Tl.Other/5.0.0"]={"runtimeTargets":{"runtimes/arm64/Tl.Core.dll":{}}}
        if mode==5: targets["Tl.Core/5.0.0.0"]["runtime"]["Another.dll"]={}
        invalid_dependencies.append(x)
    for x in invalid_dependencies:
        try: core_runtime_dependency(x)
        except Hold: pass
        else: raise Hold("SELF_TEST")
    cmd="csc /noconfig /optimize+ /checked- /define:TRACE;RELEASE;NET10_0;TL_SIMD;TL_JIT"
    checked_ordinary_release(cmd,True)
    checked_ordinary_release(cmd.replace(";TL_SIMD;TL_JIT",""),False)
    bad_profiles=[cmd+" /optimize-",cmd.replace("/checked-","/checked+"),
        cmd+" /define:DEBUG",cmd.replace("RELEASE","DEBUG"),cmd+" /checked-",
        cmd.replace(";TL_SIMD;TL_JIT",""),cmd.replace("RELEASE","RELEASE;TL_CHECKED"),
        cmd.replace("NET10_0","NET10_0;TLCORE21")]
    for x in bad_profiles:
        try: checked_ordinary_release(x,True)
        except Hold: pass
        else: raise Hold("SELF_TEST")
    return dict(status="SYNTHETIC_ONLY",positive=1,noCredit=2,rejected=len(bad),carrierPositive=1,carrierRejected=len(invalid_dependencies),profilePositive=2,profileRejected=len(bad_profiles))

def main():
    ap=argparse.ArgumentParser()
    ap.add_argument("--self-test",action="store_true")
    ap.add_argument("--root"); ap.add_argument("--evidence"); ap.add_argument("--packages")
    ap.add_argument("--pre",action="store_true"); ap.add_argument("--result",action="store_true")
    a=ap.parse_args()
    if a.self_test: print(json.dumps(self_test(),sort_keys=True)); return 0
    need(a.root and a.evidence and a.packages and a.pre!=a.result,"ARGS")
    root=pathlib.Path(a.root); ev=pathlib.Path(a.evidence); packages=pathlib.Path(a.packages)
    need(all(p.is_absolute() and p.resolve()==p for p in (root,ev,packages)),"ARGS")
    pre=snapshot(root,ev,packages)
    if a.pre: print(json.dumps(pre,sort_keys=True)); return 0
    need(json.loads(read(ev/"pre.json"))==pre,"POST_CUSTODY")
    rc=number(read(ev/"test.exit",16).decode().strip())
    result=trx(ev/"v3.trx",actual_assembly(root),rc)
    result.update(pre); result["rawTestLogSHA256"]=sha(read(ev/"test.log"))
    print(json.dumps(result,sort_keys=True))
    return rc
if __name__=="__main__":
    try: sys.exit(main())
    except (Hold,OSError,ValueError,KeyError,ET.ParseError,TypeError) as e:
        reason=str(e) if isinstance(e,Hold) else "UNEXPECTED"
        # All Hold messages are finite literals above; never echo external exception text.
        print(json.dumps(dict(status="HOLD",originalGateStillHold=True,reasonCode=reason),sort_keys=True))
        sys.exit(2)
