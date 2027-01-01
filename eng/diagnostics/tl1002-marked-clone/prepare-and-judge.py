#!/usr/bin/env python3
import collections
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys

BASE="2dd3daa7d5a523af69bc71c9782986cd99122246"
TREE="7da98c416ae5ff0585c653fea2765f371b5ff204"
MOTION="3c7293f7e308b0baf9f662c7bc88eb91774e7ee6"
BRANCH="refs/heads/ci/1002-marked-clone-2dd3"
PREFIX="eng/diagnostics/tl1002-marked-clone"
WORKFLOW=".github/workflows/1002-marked-clone-standin.yml"
TEMP="tl1002-marked-clone-2dd3"
PATCH_DIGEST="70f8d10b81a61c23dff1697081ddbd73da80480211acd8554662643d112a56be"
INSERT_DIGEST="050aaaad24dcec8ac6eb3f6647de2cde6fc86ebba182d47f98ce2f5cd1c070f5"
PRODUCT_TREE="c0107bec42141419bee0b142b827897ab45fee9d"
ARM_TREES={"stock":"3dfc27745cb57130c1144d4da355b384de8258af","candidate":"e694342bcb324ed75cbc9b16e2e5347c63fa1257"}
MANAGER="eng/unity/standin/src/Unity/Manager.cs"
STORE="eng/unity/standin/src/Unity/Store.cs"
FIXTURE="unity/com.tl.unity/Tl.Unity.Tests/TimelineSnapshotTests.cs"
BASE_LEAVES={MANAGER:("4f9f8ff917e84d555bb4ac418edce28c356f3e22","a20db9d04cfad26f0b0b81dd294daa636edba0abaf35fe9852f7815b65161960"),
 STORE:("0334b8aba926c970961c9c353949595c7af6c1b5","8baf12bbb1fc617d9555b5954bc897a3670384c10864acba6fa753fc327a0ed2"),
 FIXTURE:("59d2e6b4e8856255bd0518aa06cadd143be10329","f1ea8adb9a611665a743482f8226333015ed8084965cccb37ac536f3dbb1e990")}
NEW_FIXTURE=("86e3e1b1bcee6608294b70d8e58830ce565890b1","3f121253da9b41d997592b9db2125217a7a69d50022952d27149ab927767ccbf")
FIXED_LEAVES={MANAGER:("22968cbdce67d692e5b9bcc030bf9505ef4fe849","fe5fe96d26eb3186385376b4eb47634762a69fce6f6d0d06e8a8bcb246d66076"),
 STORE:("84c9cda52f8c5f4881a1063842ee499175b34660","00c9548b1a06f8798c704b21e82d7c6ff569c61465a4894d65b7a6a787ebe410")}
CLASS="Tl.Unity.Tests.CleanupResidueCloneTests"
RED_CASES={
 CLASS+".MarkedResidueCannotBeInstantiated(False)":("MarkedResidueCannotBeInstantiated(Boolean ordinaryOnly)",1032),
 CLASS+".MarkedResidueCannotBeInstantiated(True)":("MarkedResidueCannotBeInstantiated(Boolean ordinaryOnly)",1032),
 CLASS+".MarkedResidueCannotBeCopiedAcrossWorlds(False)":("MarkedResidueCannotBeCopiedAcrossWorlds(Boolean ordinaryOnly)",1054),
 CLASS+".MarkedResidueCannotBeCopiedAcrossWorlds(True)":("MarkedResidueCannotBeCopiedAcrossWorlds(Boolean ordinaryOnly)",1054),
 CLASS+".LinkedInstantiateRejectsLaterMarkedMemberBeforeCloningEarlierMembers(False)":("LinkedInstantiateRejectsLaterMarkedMemberBeforeCloningEarlierMembers(Boolean callerOutput)",1081),
 CLASS+".LinkedInstantiateRejectsLaterMarkedMemberBeforeCloningEarlierMembers(True)":("LinkedInstantiateRejectsLaterMarkedMemberBeforeCloningEarlierMembers(Boolean callerOutput)",1080),
 CLASS+".MultiSourceCopyRejectsLaterMarkedSourceBeforeCopyingEarlierSources":("MultiSourceCopyRejectsLaterMarkedSourceBeforeCopyingEarlierSources()",1114)}
POSITIVE={CLASS+".LiveCleanupOnlySourceCanStillBeInstantiatedAndCopied",CLASS+".LinkedLiveGroupCanStillInstantiateBesideUnrelatedResidue"}
TESTS=set(RED_CASES)|POSITIVE
ASSEMBLIES={"Tl.Core","Tl.Unity","Tl.Unity.Tests"}
EXPECTED_GRAPH="35c2dc166668ec1535e2a7c91d4c6bf0913b2725bba230efb81a0f735a4516d9"
SDK_CARRIERS={"coreclr":"c748a894a435e6665ede96cec5e25a4d1ab0be845adf74578ce93cf50c3934a3",
 "csc":"0136e1d934fb500b2390b3ebf4aaaf0758fcb69fd9ffacd11cabaa3aa16e46b8",
 "dotnet":"288647045e707e5f1bdb1123049f41bbbe676431ecfbcd42fe9ae7a6ec4e9faf",
 "hostpolicy":"ea202d4c99f5127574abc728ef96c53260cea5a969ebe3dd93e63c7847cfe41e",
 "roslyn":"6f4b791cc1f841c1dab5984db68fbefe21994f45ecb34595e6645ecda835393f",
 "roslynCSharp":"20fffcb0c475a1347ecbf3bcd7bb98e449260699a63ac55d6d2e165bd7e16296"}
ASSETS={"Unity":"eng/unity/standin/src/Unity/obj/project.assets.json",
 "Driver":"eng/unity/standin/src/Driver/obj/project.assets.json",
 "Runner":"eng/unity/standin/src/Runner/obj/project.assets.json",
 "Generator":"unity/com.tl.unity/Tools~/Tl.Gen.Unity/obj/project.assets.json"}

def require(ok, detail):
    if not ok: raise RuntimeError(detail)

def digest(raw): return hashlib.sha256(raw).hexdigest()

def hashfile(path):
    require(path.is_file() and not path.is_symlink(),("not a regular receipt",str(path)))
    return digest(path.read_bytes())

def write_json(path, data):
    with path.open("x") as fp:
        json.dump(data,fp,sort_keys=True,indent=2)
        fp.write("\n")

def read_json(path):
    hashfile(path)
    return json.loads(path.read_text())

def git(root,*args):
    return subprocess.check_output(["git","-C",str(root),*args],text=True).rstrip("\n")

def output(args,root):
    return subprocess.check_output(args,cwd=root,text=True).strip()

def path_env(key):
    return Path(os.environ[key]).resolve()

def guard(work):
    helper = work/"helper"
    event=read_json(Path(os.environ["GITHUB_EVENT_PATH"]))
    head=os.environ["GITHUB_SHA"]
    require(os.environ.get("GITHUB_REPOSITORY")=="IAFahim/tl"
            and os.environ.get("GITHUB_EVENT_NAME")=="push"
            and os.environ.get("GITHUB_RUN_ATTEMPT")=="1"
            and re.fullmatch(r"[1-9][0-9]*",os.environ.get("GITHUB_RUN_ID",""))
            and event.get("ref")==os.environ.get("GITHUB_REF")==BRANCH
            and event.get("created") is True and event.get("deleted") is False and event.get("forced") is False
            and event.get("before")=="0"*40 and event.get("after")==head,"not permitted first-push")
    require(git(helper,"rev-list","--parents","-n","1","HEAD").split()==[head,BASE]
            and git(helper,"rev-parse",BASE+"^{tree}")==TREE
            and not git(helper,"status","--porcelain","--untracked-files=all"),"helper parent/tree/dirty state")
    wanted={f"A\t{p}" for p in (WORKFLOW,PREFIX+"/prepare-and-judge.py",PREFIX+"/clone.patch",PREFIX+"/clone.cs.txt")}
    require(set(git(helper,"diff","--name-status",BASE,"HEAD","--").splitlines())==wanted,"helper path scope")
    require(hashfile(helper/PREFIX/"clone.patch")==PATCH_DIGEST and hashfile(helper/PREFIX/"clone.cs.txt")==INSERT_DIGEST,"overlay literal pin")
    require(re.fullmatch(r"[0-9a-f]{40}",head),"helper head")
    return head

def motion(source):
    require(git(source,"ls-tree","HEAD","packs/Motion")==f"160000 commit {MOTION}\tpacks/Motion"
            and git(source/"packs/Motion","rev-parse","HEAD")==MOTION,"Motion pin")
    status=git(source,"submodule","status","--recursive").splitlines()
    require(len(status)==1 and status[0].startswith(f" {MOTION} packs/Motion")
            and not git(source/"packs/Motion","status","--porcelain","--untracked-files=all"),"Motion checkout custody")

def host_identity(source):
    require(os.uname().sysname=="Linux" and os.uname().machine=="x86_64","host architecture")
    require(not any(k.startswith("STANDIN_") for k in os.environ),"foreign StandIn settings")
    cache=path_env("RUNNER_TEMP")/(TEMP+"-packages")
    require(path_env("NUGET_PACKAGES")==cache and cache.is_dir() and not cache.is_symlink(),"fresh shared package cache binding")
    installed=path_env("RUNNER_TEMP")/(TEMP+"-sdk")
    require(installed.is_dir() and not installed.is_symlink()
            and all(path_env(k)==installed for k in ("DOTNET_INSTALL_DIR","DOTNET_ROOT","DOTNET_ROOT_X64")),
            "isolated .NET root environment drift")
    selected=output(["dotnet","--version"],source)
    sdk=output(["dotnet","--list-sdks"],source).splitlines()
    run=output(["dotnet","--list-runtimes"],source).splitlines()
    dotnet=Path(shutil.which("dotnet")).resolve()
    require(dotnet==installed/"dotnet" and selected=="10.0.405"
            and sdk==[f"10.0.405 [{installed/'sdk'}]"],
            ("different isolated SDK or publish.sh compiler carrier",str(dotnet),selected,sdk))
    sdkroot=installed/"sdk/10.0.405"
    runtime_specs=[re.fullmatch(r"([^ ]+) ([^ ]+) \[(.+)\]",x) for x in run]
    require(runtime_specs and all(x and Path(x[3]).resolve()==installed/"shared"/x[1] for x in runtime_specs),
            ("foreign runtime inventory",run))
    fx=[x for x in runtime_specs if x[1]=="Microsoft.NETCore.App"]
    require(len(fx)==1 and fx[0][2]=="10.0.16",("different isolated .NET10 runtime",run))
    runtime=installed/"shared/Microsoft.NETCore.App/10.0.16"
    files={"dotnet":dotnet,"csc":sdkroot/"Roslyn/bincore/csc.dll",
           "roslyn":sdkroot/"Roslyn/bincore/Microsoft.CodeAnalysis.dll",
           "roslynCSharp":sdkroot/"Roslyn/bincore/Microsoft.CodeAnalysis.CSharp.dll",
           "coreclr":runtime/"libcoreclr.so","hostpolicy":runtime/"libhostpolicy.so"}
    require({k:hashfile(p) for k,p in files.items()}==SDK_CARRIERS,"exact prior .405 SDK carrier drift")
    return {"sdk":sdk,"runtimes":run,"selected":selected,"files":{k:[str(p),hashfile(p)] for k,p in files.items()}}

def graph(root,receipt,arm,capture):
    result={}
    for name,rel in ASSETS.items():
        path=root/rel
        require(path.is_file() and not path.is_symlink() and path.resolve()==path,("noncanonical actual assets",arm,name))
        raw=path.read_bytes()
        saved=receipt/f"{arm}-assets-{name}.json"
        obj=json.loads(raw)
        rest=obj["project"]["restore"]
        expected_name={"Unity":"UnityStandIn","Driver":"standin-build","Runner":"standin-run","Generator":"Tl.Gen.Unity"}[name]
        expected_project=path.parent.parent/(("Tl.Gen.Unity" if name=="Generator" else name)+".csproj")
        require(expected_project.is_file() and not expected_project.is_symlink()
                and expected_project.resolve()==expected_project
                and rest["projectPath"]==rest["projectUniqueName"]==str(expected_project)
                and rest["projectName"]==expected_name
                and Path(rest["outputPath"]).resolve()==path.parent,("restore project identity",arm,name))
        require(not rest.get("fallbackFolders") and set(rest.get("sources",{})) <= {"https://api.nuget.org/v3/index.json"}
                and {Path(p).resolve() for p in obj["packageFolders"]}=={path_env("NUGET_PACKAGES")}
                and Path(rest["packagesPath"]).resolve()==path_env("NUGET_PACKAGES"),("foreign restore inputs",arm,name))
        if capture:
            with saved.open("xb") as f:f.write(raw)
        else:
            require(hashfile(saved)==digest(raw),("assets changed",arm,name))
        result[name]={"rawSha256":digest(raw),"targets":sorted(obj["targets"]),
                      "libraries":{k:[v["type"],v.get("sha512")] for k,v in obj["libraries"].items()}}
    require(digest(json.dumps(normalized_graph(result),sort_keys=True,separators=(",",":")).encode())==EXPECTED_GRAPH,
            "resolved StandIn package graph differs from known exact graph")
    return result

def normalized_graph(g):
    return {k:{n:v for n,v in a.items() if n!="rawSha256"} for k,a in g.items()}


def receipt_path(work):return path_env("RUNNER_TEMP")/(TEMP+"-receipts")

def blob(raw):return hashlib.sha1(b"blob "+str(len(raw)).encode()+b"\0"+raw).hexdigest()

def arm_custody(root,arm,initial):
    require(root.is_dir() and not root.is_symlink() and root.resolve()==root
            and git(root,"rev-parse","HEAD")==BASE and git(root,"rev-parse","HEAD^{tree}")==TREE,"arm source pin")
    motion(root)
    leaves=BASE_LEAVES.copy()
    if not initial:
        leaves[FIXTURE]=NEW_FIXTURE
        if arm=="candidate": leaves.update(FIXED_LEAVES)
    for p,(g,h) in leaves.items():
        path=root/p
        require(path.is_file() and not path.is_symlink() and path.resolve()==path,"source regular leaf")
        raw=path.read_bytes()
        require(blob(raw)==g and digest(raw)==h,("exact source leaf",arm,p))
    if initial:
        require(not git(root,"status","--porcelain","--untracked-files=all"),"fresh arm not clean")
        for p in ("eng/unity/standin/bin","eng/unity/standin/out","artifacts"):
            require(not (root/p).exists() and not (root/p).is_symlink(),("stale arm output",p))
    else:
        require(git(root,"write-tree")==ARM_TREES[arm] and not git(root,"diff","--name-only","--ignore-submodules=untracked"),"staged tree or tracked source drift")
        paths={FIXTURE}|({MANAGER,STORE} if arm=="candidate" else set())
        require(set(git(root,"diff","--cached","--name-only").splitlines())==paths,"staged change paths")
        require(not git(root,"ls-files","--others","--exclude-standard","--","unity/com.tl.unity","src","eng/unity/standin/src"),"unexpected untracked compile inputs")

def step(receipt,name,code):
    p=receipt/(name+".exit")
    require(hashfile(p)==digest((str(code)+"\n").encode()),("unexpected step exit",name,code))
    return {name+".exit":hashfile(p),name+".log":hashfile(receipt/(name+".log"))}

def prepare(work):
    head=guard(work)
    receipt=receipt_path(work)
    require(receipt.is_dir() and not receipt.is_symlink() and receipt.resolve()==receipt
            and {p.name for p in receipt.iterdir()}=={"sdk-info.log","sdk-info.exit"},"unexpected pre-guard receipt state")
    pre=step(receipt,"sdk-info",0)
    literal=work/"helper"/PREFIX
    insert=(literal/"clone.cs.txt").read_bytes()
    require(digest(insert)==INSERT_DIGEST,"fixture literal")
    for arm in ARM_TREES:
        root=work/arm
        arm_custody(root,arm,True)
        if arm=="candidate":
            patch=literal/"clone.patch"
            git(root,"apply","--check","--index","--whitespace=error-all",str(patch))
            git(root,"apply","--index","--whitespace=error-all",str(patch))
            require(git(root,"write-tree")==PRODUCT_TREE,"isolated product tree")
        path=root/FIXTURE
        old=path.read_bytes()
        require(old.endswith(b"\n}\n") and (blob(old),digest(old))==BASE_LEAVES[FIXTURE],"fixture anchor")
        new=old[:-2]+insert+b"}\n"
        require((blob(new),digest(new))==NEW_FIXTURE,"full exact test-only overlay")
        path.write_bytes(new)
        git(root,"add","--",FIXTURE)
        arm_custody(root,arm,False)
    common=host_identity(work/"stock")
    require(host_identity(work/"candidate")==common,"different arm host")
    write_json(receipt/"START.json",{"head":head,"helperTree":git(work/"helper","rev-parse","HEAD^{tree}"),
          "runId":os.environ["GITHUB_RUN_ID"],"attempt":"1","base":BASE,"baseTree":TREE,"staged":ARM_TREES,
          "productTree":PRODUCT_TREE,"fixtureSHA256":NEW_FIXTURE[1],"patchSHA256":PATCH_DIGEST,
          "tests":sorted(TESTS),"host":common,"sdkPreGuard":pre})

def parse_focused(raw,arm):
    require(arm in ARM_TREES,"unknown arm")
    lines=raw.decode("utf-8").splitlines()
    require(not any(l.startswith(("FAILED:","running only what compiled:","leak:","note OneTimeTearDown:")) for l in lines),"build/leak/teardown diagnostic")
    builds=[i for i,l in enumerate(lines) if l.startswith("built ")]
    require(len(builds)==1,("build census",builds))
    b=builds[0]
    m=re.fullmatch(r"built 3 assemblies in [0-9]+(?:\.[0-9]+)? s: (.+)",lines[b])
    require(m and len(m[1].split(", "))==3 and set(m[1].split(", "))==ASSEMBLIES,"compiled closure")
    require(not any(l.startswith(("pass  ","FAIL  ","skip  ","PASS:","FAIL:","no leaks:")) for l in lines[:b]),"unexpected prebuild test output")
    expected_red=set(RED_CASES) if arm=="stock" else set()
    seen={};failures={}
    at=b+1
    while at<len(lines):
        z=re.fullmatch(r"(pass|FAIL|skip)  (.+)  (\d+) ms",lines[at])
        if not z:break
        state,name,ms=z.groups()
        require(name in TESTS and name not in seen and state==("FAIL" if name in expected_red else "pass"),
                ("unexpected row",state,name))
        seen[name]=(state,int(ms))
        at+=1
        if state=="FAIL":
            require(lines[at:at+2]==["        Expected: System.ArgumentException","        But was:  no exception"],
                    ("unexpected stock assertion",name,lines[at:at+2]))
            at+=2
            frames=[]
            helper="          at "+CLASS+".Reject(TestDelegate action) in Tl.Unity.Tests/TimelineSnapshotTests.cs:line 1020"
            if at<len(lines) and lines[at]==helper:
                frames.append(lines[at]);at+=1
            method,line=RED_CASES[name]
            caller="          at "+CLASS+"."+method+" in Tl.Unity.Tests/TimelineSnapshotTests.cs:line "+str(line)
            require(at<len(lines) and lines[at]==caller,("unexpected stock assertion site",name,lines[at:at+1]))
            frames.append(lines[at]);at+=1
            failures[name]={"message":"Expected: System.ArgumentException\nBut was:  no exception","frames":frames,"line":line}
    require(set(seen)==TESTS and set(failures)==expected_red,"focused identity or failure census")
    require(at<len(lines) and lines[at]=="no leaks: every Persistent and TempJob block was freed","missing exact leak terminal")
    at+=1
    require(lines[at:at+1]==[""],"missing group separator")
    at+=1
    passed=9-len(expected_red)
    require(at<len(lines) and re.fullmatch(r"  "+re.escape(CLASS)+rf": {passed} passed, {len(expected_red)} failed, [0-9]+(?:\.[0-9]+)? s",lines[at]),
            ("group summary",lines[at:at+1]))
    group=lines[at];at+=1
    slow={}
    while at<len(lines):
        m=re.fullmatch(r"  slow: (.+) (\d+) ms",lines[at])
        if not m:break
        require(m[1] in seen and m[1] not in slow and int(m[2])==seen[m[1]][1],"slow-row identity")
        slow[m[1]]=int(m[2]);at+=1
    require(len(slow)==8,"verbose slow census")
    require(lines[at:at+len(expected_red)]==["  failed: "+n for n in sorted(expected_red)],"failed-name summary")
    at+=len(expected_red)
    want="FAIL" if expected_red else "PASS"
    require(at+1==len(lines) and re.fullmatch(rf"{want}: {passed} passed, {len(expected_red)} failed, 0 skipped of 9 in [0-9]+(?:\.[0-9]+)? s",lines[at]),
            ("terminal summary",lines[at:]))
    return {"arm":arm,"passed":passed,"failed":len(expected_red),"skipped":0,
            "passNames":sorted(n for n,v in seen.items() if v[0]=="pass"),
            "redDefects":failures,"group":group,"summary":lines[at],
            "built":sorted(ASSEMBLIES),"leaksReported":0,"logSHA256":digest(raw)}

def image(root):
    target=root/"eng/unity/standin/out"/str(root/"unity").replace("/","_").replace(" ","_")
    require(target.is_dir() and not target.is_symlink() and target.resolve()==target,"output directory absent")
    dlls={p.stem:hashfile(p) for p in target.glob("*.dll")}
    require(set(dlls)==ASSEMBLIES,"compiled image assembly census")
    generated={}
    for p in (target/"gen").rglob("*.cs"):generated[str(p.relative_to(target))]=hashfile(p)
    require(not generated,"unexpected generated sources in unchanged three-unit focused closure")
    binroot=root/"eng/unity/standin/bin"
    tools={k:hashfile(binroot/k) for k in ("UnityStandIn.dll","driver/standin-build.dll",
              "driver/Microsoft.CodeAnalysis.dll","driver/Microsoft.CodeAnalysis.CSharp.dll","runner/standin-run.dll")}
    require(tools["driver/Microsoft.CodeAnalysis.dll"]==SDK_CARRIERS["roslyn"]
            and tools["driver/Microsoft.CodeAnalysis.CSharp.dll"]==SDK_CARRIERS["roslynCSharp"],"published compiler carrier")
    return {"dlls":dlls,"generatorSources":generated,"tools":tools}

def arm_report(work,arm,capture):
    receipt=receipt_path(work);root=work/arm
    arm_custody(root,arm,False)
    raw={}
    for suffix,code in (("publish",0),("focused",1 if arm=="stock" else 0)):
        raw.update(step(receipt,arm+"-"+suffix,code))
    require((receipt/(arm+"-publish.log")).read_bytes()==b"published\n","ordinary publish terminal")
    return {"raw":raw,"test":parse_focused((receipt/(arm+"-focused.log")).read_bytes(),arm),
            "assets":graph(root,receipt,arm,capture),"image":image(root)}

def capture(work,arm):
    require(arm in ARM_TREES,"unknown arm")
    receipt=receipt_path(work)
    start=read_json(receipt/"START.json")
    require(guard(work)==start["head"] and host_identity(work/arm)==start["host"],"capture startup/host drift")
    if arm=="candidate":
        stock=read_json(receipt/"stock-verdict.json")
        require(arm_report(work,"stock",False)==stock,"stock red receipt changed")
    report=arm_report(work,arm,True)
    if arm=="candidate":
        require(normalized_graph(stock["assets"])==normalized_graph(report["assets"]),"restore graph drift across arms")
        require(stock["image"]["tools"]["UnityStandIn.dll"]!=report["image"]["tools"]["UnityStandIn.dll"],"unchanged product image")
    write_json(receipt/(arm+"-verdict.json"),report)
    print(f"{arm} focused pass={report['test']['passed']} observedDefectRed={report['test']['failed']} skipped=0",flush=True)

def finish(work):
    head=guard(work);receipt=receipt_path(work)
    start=read_json(receipt/"START.json")
    require(start["head"]==head and start["helperTree"]==git(work/"helper","rev-parse","HEAD^{tree}")
        and start["runId"]==os.environ["GITHUB_RUN_ID"] and start["attempt"]=="1"
        and start["base"]==BASE and start["baseTree"]==TREE and start["staged"]==ARM_TREES
        and start["productTree"]==PRODUCT_TREE and start["fixtureSHA256"]==NEW_FIXTURE[1]
        and start["patchSHA256"]==PATCH_DIGEST and start["tests"]==sorted(TESTS)
        and host_identity(work/"stock")==start["host"]==host_identity(work/"candidate"),"terminal startup/SDK drift")
    raw=step(receipt,"sdk-info",0)
    require(raw==start["sdkPreGuard"],"SDK preguard receipt changed")
    reports={}
    for arm in ARM_TREES:
        previous=read_json(receipt/(arm+"-verdict.json"))
        require(arm_report(work,arm,False)==previous,("retained arm receipt changed",arm))
        raw.update(previous["raw"]);reports[arm]=previous
    require(normalized_graph(reports["stock"]["assets"])==normalized_graph(reports["candidate"]["assets"]),"paired graph changed")
    names=set(raw)|{"START.json","stock-verdict.json","candidate-verdict.json"}|{f"{arm}-assets-{n}.json" for arm in ARM_TREES for n in ASSETS}
    require({p.name for p in receipt.iterdir()}==names,"raw receipt census")
    terminal={"status":"STANDIN_FOCUSED_RED_FIRST_ONLY","head":head,"helperTree":start["helperTree"],"runId":start["runId"],
        "attempt":"1","base":BASE,"baseTree":TREE,"staged":ARM_TREES,"fixtureSHA256":NEW_FIXTURE[1],
        "patchSHA256":PATCH_DIGEST,"stock":reports["stock"]["test"],"candidate":reports["candidate"]["test"],
        "raw":{n:hashfile(receipt/n) for n in sorted(names)},
        "note":"Stock seven actual defects remain red in retained receipts; focused checked StandIn comparison only, no full suite, native, timing or physical allocation proof."}
    print("Exact stock 2 passed/7 defect reds, candidate 9 passed; focused checked StandIn only",flush=True)
    write_json(receipt/"TERMINAL.json",terminal)

if __name__=="__main__":
    work=path_env("GITHUB_WORKSPACE")
    cmd=sys.argv[1:]
    if cmd==["guard"]:
        print(guard(work))
        require(all(not (work/p).exists() and not (work/p).is_symlink() for p in ARM_TREES),"stale checkout root")
    elif cmd==["prepare"]:prepare(work)
    elif len(cmd)==2 and cmd[0]=="capture":capture(work,cmd[1])
    elif cmd==["finish"]:finish(work)
    else:raise RuntimeError("unknown operation")
