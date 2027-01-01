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

BASE = "cdd4dce71857eed9362b0d32e84a260612e139ce"
TREE = "708e546c35391bc1f61748263f33b37185503b7e"
MOTION = "3c7293f7e308b0baf9f662c7bc88eb91774e7ee6"
BRANCH = "refs/heads/ci/994-selected-image-cdd4"
PREFIX = "eng/diagnostics/tl994-selected-image"
WORKFLOW = ".github/workflows/994-selected-image.yml"
TEST_TREE = "c28e937e8ad5d0ff1f28c53158d6ef637bd3c4c4"
FULL = "unity/com.tl.unity/Tl.Unity.Tests/TimelineSnapshotTests.cs"
TESTS = ["Tl.Unity.Tests.TimelineSnapshotTests.CompanionOwnerSelectionDoesNotCaptureARouteOnlyOwner","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImageRestoresLiveRoutesAndKeepsDirectChild(False)","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImageRestoresLiveRoutesAndKeepsDirectChild(True)","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImagePreservesAbsentCleanupBuffer","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImageRefusesBeforePlaybackMutation(\"added\")","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImageRefusesBeforePlaybackMutation(\"removed\")","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImageRefusesBeforePlaybackMutation(\"role-aba\")","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImageRefusesBeforePlaybackMutation(\"disabled\")","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImageRefusesBeforePlaybackMutation(\"pending-owner\")","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImageRefusesBeforePlaybackMutation(\"pending-actor\")","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImageRefusesBeforePlaybackMutation(\"rebound\")","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImageRefusesBeforePlaybackMutation(\"recycled\")","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImageRefusesBeforePlaybackMutation(\"foreign\")","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImageRefusesBeforePlaybackMutation(\"other-world\")","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImageRefusesLostBufferCapacityBeforePlaybackMutation"]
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
def receipt_path(work):
    return path_env("RUNNER_TEMP")/"tl994-selected-image-cdd4-receipts"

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
    wanted={f"A\t{p}" for p in (WORKFLOW,PREFIX+"/prepare-and-judge.py",PREFIX+"/image.cs.txt",PREFIX+"/full.cs.txt")}
    require(set(git(helper,"diff","--name-status",BASE,"HEAD","--").splitlines())==wanted,"helper path scope")
    require(hashfile(helper/PREFIX/"image.cs.txt")=="43cdf303d480051e998d361b5b4cb7b1a385bb704a2dfe9e0c6357ad910f1d30"
            and hashfile(helper/PREFIX/"full.cs.txt")=="d29100f6da7b834ef7c605114bafcf3098f5acfa5697c5422b08745c6db5468a","helper literal pin")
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
    cache=path_env("RUNNER_TEMP")/"tl994-selected-image-cdd4-packages"
    require(path_env("NUGET_PACKAGES")==cache and cache.is_dir() and not cache.is_symlink(),"fresh shared package cache binding")
    installed=path_env("RUNNER_TEMP")/"tl994-selected-image-cdd4-sdk"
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
    return {"sdk":sdk,"runtimes":run,"selected":selected,"files":{k:[str(p),hashfile(p)] for k,p in files.items()}}


def check(source):
    require(git(source,"rev-parse","HEAD")==BASE and git(source,"write-tree")==TEST_TREE,"lost base or test tree")
    require(not git(source,"diff","--name-only","--ignore-submodules=untracked"),"unexpected source delta")
    require(not git(source,"ls-files","--others","--exclude-standard","--","unity/com.tl.unity","src","eng/unity/standin/src"),"untracked inputs")
    motion(source)

def prepare(work):
    head=guard(work)
    source=work/"candidate"
    require(git(source,"rev-parse","HEAD")==BASE and git(source,"rev-parse","HEAD^{tree}")==TREE,"unexpected source")
    require(not git(source,"status","--porcelain","--untracked-files=all"),"dirty")
    motion(source)
    for path in ("eng/unity/standin/bin","eng/unity/standin/out","artifacts"):
        require(not (source/path).exists() and not (source/path).is_symlink(),path)
    b=source/FULL
    require(hashfile(b)=="18ffef38029774f8c8bfe80bd4e1833a62922bf973d2e0e098201e49e4c29468","stock fixture drift")
    old=b.read_bytes()
    side=b"        [TearDown]\n        public void TearDown()\n"
    require(old.count(side)==1,"image marker")
    old=old.replace(side,(work/"helper"/PREFIX/"image.cs.txt").read_bytes()+side)
    marker=b"        [Test]\n        public void CompanionAuthorityExpiresWithTheWorldAndRejectsOtherManagers()"
    require(old.count(marker)==1,"full fixture anchor")
    b.write_bytes(old.replace(marker,(work/"helper"/PREFIX/"full.cs.txt").read_bytes()+marker))
    git(source,"add","--",FULL)
    check(source)
    write_json(receipt_path(work)/"START.json",{"head":head,"run":os.environ["GITHUB_RUN_ID"],"base":BASE,"testTree":TEST_TREE,
              "motion":MOTION,"host":host_identity(source),"tests":TESTS,"full":hashfile(b)})

def judge(raw):
    lines=raw.decode().splitlines()
    expected={"Tl.Core","Tl.Unity","Tl.Unity.Tests"}
    builds=[line for line in lines if line.startswith("built ")]
    require(len(builds)==1,builds)
    m=re.fullmatch(r"built 3 assemblies in [\d.]+ s: (.+)",builds[0])
    require(m and len(m[1].split(", "))==3 and set(m[1].split(", "))==expected,builds)
    rows=[line for line in lines if line.startswith(("pass  ","FAIL  ","skip  "))]
    require(len(rows)==15 and all(any(re.fullmatch(r"pass  "+re.escape(name)+r"  \d+ ms",line) for line in rows) for name in TESTS),rows)
    groups=[line for line in lines if re.match(r"  [^:]+: \d+ passed,",line)]
    require(len(groups)==1 and all(any(re.fullmatch("  "+re.escape(name.rsplit(".",1)[0])+r": 15 passed, 0 failed, [\d.]+ s",line) for line in groups) for name in TESTS),groups)
    require(lines.count("no leaks: every Persistent and TempJob block was freed")==1 and not any(line.startswith(("leak:","running only what compiled:")) for line in lines),"leak or partial build")
    summary=[l for l in lines if l.startswith(("PASS:","FAIL:","FAILED:"))]
    require(len(summary)==1 and re.fullmatch(r"PASS: 15 passed, 0 failed, 0 skipped of 15 in [\d.]+ s",summary[0]),summary)
    return {"rows":rows,"assemblies":sorted(expected),"summary":summary[0]}

def finish(work):
    receipt=receipt_path(work)
    start=read_json(receipt/"START.json")
    require(guard(work)==start["head"] and start["run"]==os.environ["GITHUB_RUN_ID"],"helper changed")
    source=work/"candidate"
    check(source)
    require(host_identity(source)==start["host"],"changed runtime")
    logs={}
    for name in ("sdk-info","publish","focused"):
        require((receipt/(name+".exit")).read_bytes()==b"0\n",name)
        logs[name]=hashfile(receipt/(name+".log"))
    data=judge((receipt/"focused.log").read_bytes())
    terminal={"start":start,"logs":logs,"focus":data,"status":"STANDIN_SELECTED_IMAGE_EXPERIMENT"}
    write_json(receipt/"TERMINAL.json",terminal)
    print(json.dumps(terminal,sort_keys=True))

if __name__=="__main__":
    work=path_env("GITHUB_WORKSPACE")
    if sys.argv[1:]==["guard"]: print(guard(work))
    elif sys.argv[1:]==["prepare"]: prepare(work)
    elif sys.argv[1:]==["finish"]: finish(work)
    else: raise RuntimeError("unknown command")
