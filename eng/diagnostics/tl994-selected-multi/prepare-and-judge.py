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

BASE = "2dd3daa7d5a523af69bc71c9782986cd99122246"
TREE = "7da98c416ae5ff0585c653fea2765f371b5ff204"
MOTION = "3c7293f7e308b0baf9f662c7bc88eb91774e7ee6"
BRANCH = "refs/heads/ci/994-selected-multi-2dd3-global"
PREFIX = "eng/diagnostics/tl994-selected-multi"
WORKFLOW = ".github/workflows/994-selected-multi.yml"
TEST_TREE = "ff4bc257683a25850749a445a307cb800deb2345"
FULL = "unity/com.tl.unity/Tl.Unity.Tests/TimelineSnapshotTests.cs"
TESTS = ["Tl.Unity.Tests.TimelineSnapshotTests.CompanionOwnerSelectionDoesNotCaptureARouteOnlyOwner","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImageRestoresLiveRoutesAndKeepsDirectChild(False)","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImageRestoresLiveRoutesAndKeepsDirectChild(True)","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImagePreservesAbsentCleanupBuffer","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImageRefusesBeforePlaybackMutation(\"added\")","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImageRefusesBeforePlaybackMutation(\"removed\")","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImageRefusesBeforePlaybackMutation(\"role-aba\")","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImageRefusesBeforePlaybackMutation(\"disabled\")","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImageRefusesBeforePlaybackMutation(\"pending-owner\")","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImageRefusesBeforePlaybackMutation(\"pending-actor\")","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImageRefusesBeforePlaybackMutation(\"rebound\")","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImageRefusesBeforePlaybackMutation(\"recycled\")","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImageRefusesBeforePlaybackMutation(\"foreign\")","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImageRefusesBeforePlaybackMutation(\"other-world\")","Tl.Unity.Tests.TimelineSnapshotTests.PrivateRouteOnlyImageRefusesLostBufferCapacityBeforePlaybackMutation","Tl.Unity.Tests.TimelineSnapshotTests.PrivateSelectedRouteImageRestoresTwoOwnersSharingOneActor(False)","Tl.Unity.Tests.TimelineSnapshotTests.PrivateSelectedRouteImageRestoresTwoOwnersSharingOneActor(True)","Tl.Unity.Tests.TimelineSnapshotTests.PrivateSelectedRouteImagePreflightsAllOwnersBeforeAnyRestore(\"capacity\")","Tl.Unity.Tests.TimelineSnapshotTests.PrivateSelectedRouteImagePreflightsAllOwnersBeforeAnyRestore(\"collision\")","Tl.Unity.Tests.TimelineSnapshotTests.PrivateSelectedRouteImagePreflightsAllOwnersBeforeAnyRestore(\"same-raw\")","Tl.Unity.Tests.TimelineSnapshotTests.PrivateSelectedRouteImagePreflightsAllOwnersBeforeAnyRestore(\"pending\")"]
SOURCE_PINS = {
    "eng/unity/standin/src/Unity/Manager.cs": "a20db9d04cfad26f0b0b81dd294daa636edba0abaf35fe9852f7815b65161960",
    "eng/unity/standin/src/Unity/Store.cs": "8baf12bbb1fc617d9555b5954bc897a3670384c10864acba6fa753fc327a0ed2",
    "eng/unity/standin/src/Unity/Mathematics.cs": "6d93b3ca6526cfa770ae09d584081b1988b16f2d61cbf37401b103a0f942ae53",
    "unity/com.tl.unity/Tl.Unity/Library/TlRequestResolveSystem.cs": "96b2d26de3877963b2a2434612f2971f0107f002111faeb6952e377091f908d9",
    "eng/unity/standin/run.sh": "40c0f67e0c0ed91014e405ca5cf0e1fad2da7afa3a8775257c1794c8fb218aee",
    "eng/unity/standin/src/publish.sh": "91e36a6382e1728af7e0bf2009ab68268cab9b64626c55d820bd9bc8392160e8",
    "eng/unity/standin/build.sh": "ecf15de237c101c504e0960c36e493711e2b1cc61b99d6a829249c521256d612"
}
FULL_SHA = "2bf2995bb45a647b65cfebd7205c733b5aeec9d135ceb32c5b1d82b7e585f027"
def require(ok, detail):
    if not ok: raise RuntimeError(detail)

def digest(raw): return hashlib.sha256(raw).hexdigest()
def hashfile(path):
    require(path.resolve()==path and path.is_file() and not path.is_symlink(),("not a regular receipt",str(path)))
    return digest(path.read_bytes())
def write_json(path, data):
    with path.open("x") as fp:
        json.dump(data,fp,sort_keys=True,indent=2)
        fp.write("\n")
        fp.flush()
        os.fsync(fp.fileno())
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
    return path_env("RUNNER_TEMP")/"tl994-selected-multi-2dd3-receipts"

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
    require(hashfile(helper/PREFIX/"image.cs.txt")=="5d92b4be15e53fee32c6f71aa83d9522d5f948d959bb3537645015097d42306b"
            and hashfile(helper/PREFIX/"full.cs.txt")=="d29100f6da7b834ef7c605114bafcf3098f5acfa5697c5422b08745c6db5468a","helper literal pin")
    for path in (WORKFLOW,PREFIX+"/prepare-and-judge.py",PREFIX+"/image.cs.txt",PREFIX+"/full.cs.txt"):
        require(re.fullmatch(r"100644 blob [0-9a-f]{40}\t"+re.escape(path),git(helper,"ls-tree","HEAD","--",path)),"regular helper leaf")
        hashfile(helper/path)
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
    cache=path_env("RUNNER_TEMP")/"tl994-selected-multi-2dd3-packages"
    require(path_env("NUGET_PACKAGES")==cache and cache.is_dir() and not cache.is_symlink(),"fresh shared package cache binding")
    installed=path_env("RUNNER_TEMP")/"tl994-selected-multi-2dd3-sdk"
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


def source_pins(source):
    for path,h in SOURCE_PINS.items():
        require(hashfile(source/path)==h,("pinned exact source file",path))
    return SOURCE_PINS

def check(source):
    require(git(source,"rev-parse","HEAD")==BASE and git(source,"write-tree")==TEST_TREE,"lost base or test tree")
    require(not git(source,"diff","--name-only","--ignore-submodules=untracked"),"unexpected source delta")
    require(not git(source,"ls-files","--others","--exclude-standard","--","unity/com.tl.unity","src","eng/unity/standin/src"),"untracked inputs")
    motion(source)
    require(git(source,"diff","--cached","--name-only",BASE)==FULL and hashfile(source/FULL)==FULL_SHA,"exact staged focused test source")
    source_pins(source)

def prepare(work):
    head=guard(work)
    source=work/"candidate"
    require(git(source,"rev-parse","HEAD")==BASE and git(source,"rev-parse","HEAD^{tree}")==TREE,"unexpected source")
    require(not git(source,"status","--porcelain","--untracked-files=all"),"dirty")
    motion(source)
    for path in ("eng/unity/standin/bin","eng/unity/standin/out","artifacts","eng/unity/standin/bin.old"):
        require(not (source/path).exists() and not (source/path).is_symlink(),path)
    require(not any((source/"eng/unity/standin").glob("bin.*")),"preexisting StandIn staging")
    temp_log=Path("/tmp/standin-publish.log")
    require(not temp_log.exists() and not temp_log.is_symlink(),"preexisting fixed temporary publish log")
    source_pins(source)
    b=source/FULL
    require(hashfile(b)=="f1ea8adb9a611665a743482f8226333015ed8084965cccb37ac536f3dbb1e990","stock fixture drift")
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
              "motion":MOTION,"host":host_identity(source),"tests":TESTS,"full":hashfile(b),"sourcePins":source_pins(source)})

def publish_carriers(source):
    path=source/"eng/unity/standin"
    sdk=path_env("RUNNER_TEMP")/"tl994-selected-multi-2dd3-sdk"/"sdk/10.0.405/Roslyn/bincore"
    pairs=[
        (path/"bin/UnityStandIn.dll",path/"src/Unity/bin/Release/net10.0/UnityStandIn.dll"),
        (path/"bin/driver/standin-build.dll",path/"src/Driver/bin/Release/net10.0/standin-build.dll"),
        (path/"bin/runner/standin-run.dll",path/"src/Runner/bin/Release/net10.0/standin-run.dll"),
        (path/"bin/driver/Microsoft.CodeAnalysis.dll",sdk/"Microsoft.CodeAnalysis.dll"),
        (path/"bin/driver/Microsoft.CodeAnalysis.CSharp.dll",sdk/"Microsoft.CodeAnalysis.CSharp.dll"),
    ]
    result={}
    for carrier,origin in pairs:
        h=hashfile(carrier)
        require(h==hashfile(origin),("actual published carrier differs",carrier.name))
        result[carrier.relative_to(source).as_posix()]=h
    return result

def published(work):
    receipt=receipt_path(work)
    source=work/"candidate"
    start=read_json(receipt/"START.json")
    require(guard(work)==start["head"] and start["run"]==os.environ["GITHUB_RUN_ID"],"changed helper")
    check(source)
    require(hashfile(receipt/"publish.exit") and (receipt/"publish.exit").read_bytes()==b"0\n","publish exit")
    raw=(receipt/"publish.log").read_bytes()
    require(hashfile(receipt/"publish.log")==digest(raw),"publish log custody")
    require(raw.decode().splitlines()[-1:]==["published"],"actual publish completion")
    out=source/"eng/unity/standin/out"
    require(not out.exists() and not out.is_symlink(),"unowned test output before focused run")
    write_json(receipt/"PUBLISHED.json",{"head":start["head"],"publishSHA256":digest(raw),"carriers":publish_carriers(source)})

def judge(raw):
    lines=raw.decode().splitlines()
    expected={"Tl.Core","Tl.Unity","Tl.Unity.Tests"}
    builds=[line for line in lines if line.startswith("built ")]
    require(len(builds)==1,builds)
    m=re.fullmatch(r"built 3 assemblies in [\d.]+ s: (.+)",builds[0])
    require(m and len(m[1].split(", "))==3 and set(m[1].split(", "))==expected,builds)
    rows=[line for line in lines if line.startswith(("pass  ","FAIL  ","skip  "))]
    require(len(TESTS)==21 and len(set(TESTS))==21,"exact expected case census")
    names=[re.fullmatch(r"pass  (.+)  \d+ ms",line) for line in rows]
    require(len(names)==21 and all(names) and collections.Counter(m[1] for m in names)==collections.Counter(TESTS),rows)
    groups=[line for line in lines if re.match(r"  [^:]+: \d+ passed,",line)]
    require(len(groups)==1 and re.fullmatch(r"  Tl\.Unity\.Tests\.TimelineSnapshotTests: 21 passed, 0 failed, [\d.]+ s",groups[0]),groups)
    require(lines.count("no leaks: every Persistent and TempJob block was freed")==1 and not any(line.startswith(("leak:","running only what compiled:")) for line in lines),"leak or partial build")
    summary=[l for l in lines if l.startswith(("PASS:","FAIL:","FAILED:"))]
    require(len(summary)==1 and re.fullmatch(r"PASS: 21 passed, 0 failed, 0 skipped of 21 in [\d.]+ s",summary[0]),summary)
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
        require(hashfile(receipt/(name+".exit")) and (receipt/(name+".exit")).read_bytes()==b"0\n",name)
        logs[name]=hashfile(receipt/(name+".log"))
    require(start["sourcePins"]==source_pins(source) and start["full"]==FULL_SHA,"physical source continuity")
    publication=read_json(receipt/"PUBLISHED.json")
    require(publication=={"head":start["head"],"publishSHA256":logs["publish"],"carriers":publish_carriers(source)},"published image continuity")
    data=judge((receipt/"focused.log").read_bytes())
    require(hashfile(receipt/"focused.log")==logs["focused"],"raw focused receipt continuity")
    output_root=source/"eng/unity/standin/out"/str(source/"unity").replace("/","_").replace(" ","_")
    built={a:hashfile(output_root/(a+".dll")) for a in data["assemblies"]}
    terminal={"start":start,"logs":logs,"focus":data,"publish":publication,"compiled":built,
              "status":"STANDIN_SELECTED_MULTI_IMAGE_EXPERIMENT","priorControls":15,"newCases":6,"cleanupTestsExecuted":False}
    write_json(receipt/"TERMINAL.json",terminal)
    print(json.dumps(terminal,sort_keys=True))

if __name__=="__main__":
    work=path_env("GITHUB_WORKSPACE")
    if sys.argv[1:]==["guard"]: print(guard(work))
    elif sys.argv[1:]==["prepare"]: prepare(work)
    elif sys.argv[1:]==["published"]: published(work)
    elif sys.argv[1:]==["finish"]: finish(work)
    else: raise RuntimeError("unknown command")
