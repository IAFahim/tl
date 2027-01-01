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

BASE = "fcfa6a5c941b273eb5f61114e26e8760f12a8e3a"
TREE = "7a4939472f8ba3a59423b0b99a0225b3d3d806f7"
MOTION = "3c7293f7e308b0baf9f662c7bc88eb91774e7ee6"
BRANCH = "refs/heads/ci/942-standin-incoming-04e8646a-r3"
PREFIX = "eng/diagnostics/tl942-incoming"
WORKFLOW = ".github/workflows/942-standin-incoming-04e8646a.yml"
PRODUCT = "unity/com.tl.unity/Tl.Unity/Library/TlRequestResolveSystem.cs"
FIXTURE = "unity/com.tl.unity/Tl.Unity.Tests/KindFreeStepTests.cs"
ANCHOR = b"        [TestCase(1, 1)]\n        [TestCase(1, 2)]\n        [TestCase(2, 1)]\n        [TestCase(2, 2)]\n        public void SingletonSnapshotsKeepSelfForwardingAndStructuralChanges"
PRODUCT_OLD = "5e3d99fc84c9ca707d8aabf1827c425d857585c9410e5c34b78c2bf843aec379"
PRODUCT_NEW = "9ee42760dfca5dab60d32cd3faa56e2e7bbef6d191482c5cf364d3f4f26d31ce"
FIXTURE_OLD = "278b1db242090f54de5b9ab39cf05920fd7699d679895afc696f9c63e279018a"
FIXTURE_NEW = "0086a5aac03978e6ff3a6f61e7ec13e4de468ff88a00a51aed3c57362e68da4e"
INSERTION = "09feb15ac2f14911e5a0a4e2f8817c029c36be6794416cd8f62007cef1931f91"
ARM_TREES = {"stock":"6fee818ea9f4cf28839bf73d50c0bd2d1332eba1",
             "candidate":"49b45603d5d1153bf27fc3bf667c00d4352e690e"}
OLD_NAMES = "3786b5491b92edef275bd6d42d362c35f0267d6658f6b218ef8cae0e8db521ed"
EXPECTED_GRAPH = "35c2dc166668ec1535e2a7c91d4c6bf0913b2725bba230efb81a0f735a4516d9"
GROUPS = {"ChimeGame.ChimeTests":[1,0,0],"CombineLaw.CombineLawTests":[1,0,0],"DirectGame.DirectApplyTests":[2,0,0],"GeneratedGame.GeneratedRegistrationTests":[1,0,0],"GeneratedGame.TwoKindAssembliesTests":[4,0,0],"KindGame.ControlTests":[5,0,0],"KindGame.KindBurstTests":[11,0,1],"KindGame.KindHashTests":[16,0,0],"KindGame.KindHorizonTests":[15,0,2],"KindGame.KindRewindTests":[6,0,0],"KindGame.KindRuleTests":[57,0,0],"KindGame.KindSpeedTests":[6,0,0],"KindGame.KindStepTests":[1,0,0],"KindGame.KindSystemTests":[4,0,1],"KindPure.DenseDeliveryEnableTests":[4,0,0],"KindPure.DenseOracleTests":[321,0,0],"KindPure.PrecombineControlTests":[30,0,0],"KindPure.PureHashTests":[15,0,0],"KindPure.RewindTests":[32,0,0],"KindPure.RewindUseTests":[49,0,1],"KindPure.TurnTests":[524,0,0],"PackedRows.PackedRowsRandomTests":[60,0,0],"PackedRows.PackedRowsTests":[3,0,0],"ParamsGame.ParamsTests":[7,0,1],"ParityTests.HostParityTests":[9,0,0],"PushTests.PushTwoAssemblyTests":[3,0,0],"Tl.Unity.ForceContract.Tests.ForceContractTests":[7,0,0],"Tl.Unity.Library.Tests.FixedStepWarningTests":[6,0,0],"Tl.Unity.Library.Tests.TickZeroPulseTests":[21,0,0],"Tl.Unity.Library.Tests.TlLibraryTests":[101,0,0],"Tl.Unity.Tests.BurstSortTests":[0,0,3],"Tl.Unity.Tests.GlideKernelTests":[0,0,2],"Tl.Unity.Tests.KindFreeStepTests":[6,0,0],"Tl.Unity.Tests.PickedActorIdentityTests":[2,0,0],"Tl.Unity.Tests.PickedActorOwnershipCases":[26,0,0],"Tl.Unity.Tests.PlaybackRulesTests":[19,0,0],"Tl.Unity.Tests.RouteCountReuseTests":[21,0,0],"Tl.Unity.Tests.TimelineEventsTests":[2,0,0],"Tl.Unity.Tests.TimelineSnapshotTests":[24,0,0]}
FULL_ASSEMBLIES = ["Tl.Core","Tl.Unity","Tl.Unity.KindsPure","Tl.Unity.Bake","Tl.Unity.KindsPure.Bench","Tl.Unity.KindsPure.Tests","Tl.Unity.Kinds","Tl.Unity.Kinds.Tests","Tl.Unity.Tests","Tl.Unity.ForceContract","Tl.Unity.Bake.Tests","Tl.Unity.Library.Tests","Tl.Unity.Params.Tests","Tl.Unity.CombineLaw.Tests","Tl.Unity.Generated.Tests","Tl.Unity.Direct","Tl.Unity.Direct.Tests","Tl.Unity.PushPack","Tl.Unity.PushGame","Tl.Unity.PushTests","Tl.Unity.ParityPack","Tl.Unity.ParityGame","Tl.Unity.ParityTests","Tl.Unity.PackedRows.Tests"]
TARGET_GROUP = "Tl.Unity.Tests.RouteCountReuseTests"
TARGET_METHOD = TARGET_GROUP + ".IncomingPreferredCensusPreservesEveryStaleAndNewOwnerAtHashAndCapEdges"
NEW_NAMES = {TARGET_METHOD + f"({n},{hashes},{fallback})" for n,hashes,fallback in
             ((991,True,False),(991,True,True),(16350,False,True),(16351,False,True),(16369,False,True))}
VISIBLE_SKIP = "KindPure.RewindUseTests.AProjectWhoseKindsOutgrowTheBufferOpensItForTheKindsItsLibraryPlays"
ASSETS = {"Unity":"eng/unity/standin/src/Unity/obj/project.assets.json",
          "Driver":"eng/unity/standin/src/Driver/obj/project.assets.json",
          "Runner":"eng/unity/standin/src/Runner/obj/project.assets.json",
          "Generator":"unity/com.tl.unity/Tools~/Tl.Gen.Unity/obj/project.assets.json"}
STOCK_STEPS = ("stock-publish","stock-focused")
CANDIDATE_STEPS = ("candidate-mirror","candidate-fixtures","candidate-publish","candidate-play",
                    "candidate-full","candidate-cli","candidate-cross")
LOG_STEPS = ("sdk-info",) + STOCK_STEPS + CANDIDATE_STEPS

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
    return path_env("RUNNER_TEMP")/"tl942-incoming-04e8646a-r3-receipts"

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
    wanted={f"A\t{p}" for p in (WORKFLOW,PREFIX+"/prepare-and-judge.py",PREFIX+"/resolver.cs.txt",PREFIX+"/fixture-insertion.cs.txt")}
    require(set(git(helper,"diff","--name-status",BASE,"HEAD","--").splitlines())==wanted,"helper path scope")
    require(hashfile(helper/PREFIX/"resolver.cs.txt")==PRODUCT_NEW
            and hashfile(helper/PREFIX/"fixture-insertion.cs.txt")==INSERTION,"helper literal pin")
    return head

def motion(source):
    require(git(source,"ls-tree","HEAD","packs/Motion")==f"160000 commit {MOTION}\tpacks/Motion"
            and git(source/"packs/Motion","rev-parse","HEAD")==MOTION,"Motion pin")
    status=git(source,"submodule","status","--recursive").splitlines()
    require(len(status)==1 and status[0].startswith(f" {MOTION} packs/Motion")
            and not git(source/"packs/Motion","status","--porcelain","--untracked-files=all"),"Motion checkout custody")
def arm_custody(source,arm,initial):
    require(source.is_dir() and not source.is_symlink()
            and git(source,"rev-parse","HEAD")==BASE
            and git(source,"rev-parse","HEAD^{tree}")==TREE,"arm source pin")
    motion(source)
    if initial:
        require(not git(source,"status","--porcelain","--untracked-files=all"),"fresh arm not clean")
        for p in ("eng/unity/standin/bin","eng/unity/standin/out","artifacts"):
            require(not (source/p).exists() and not (source/p).is_symlink(),("stale arm output",p))
        require(hashfile(source/PRODUCT)==PRODUCT_OLD and hashfile(source/FIXTURE)==FIXTURE_OLD,"original arm bytes")
    else:
        require(git(source,"write-tree")==ARM_TREES[arm] and not git(source,"diff","--name-only","--ignore-submodules=untracked"),"staged tree or tracked source drift")
        require(not git(source,"ls-files","--others","--exclude-standard","--","unity/com.tl.unity","src","eng/unity/standin/src"),"unexpected untracked compile inputs")
        require(hashfile(source/PRODUCT)==(PRODUCT_NEW if arm=="candidate" else PRODUCT_OLD)
                and hashfile(source/FIXTURE)==FIXTURE_NEW,"arm literal drift")

def host_identity(source):
    require(os.uname().sysname=="Linux" and os.uname().machine=="x86_64","host architecture")
    require(not any(k.startswith("STANDIN_") for k in os.environ),"foreign StandIn settings")
    cache=path_env("RUNNER_TEMP")/"tl942-incoming-04e8646a-r3-packages"
    require(path_env("NUGET_PACKAGES")==cache and cache.is_dir() and not cache.is_symlink(),"fresh shared package cache binding")
    installed=path_env("RUNNER_TEMP")/"tl942-incoming-04e8646a-r3-sdk"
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

def prepare(work):
    head=guard(work)
    receipt=receipt_path(work)
    require(receipt.is_dir() and not receipt.is_symlink()
            and {p.name for p in receipt.iterdir()}=={"sdk-info.log","sdk-info.exit"},"unexpected pre-guard receipt state")
    pre_guard=step_ok(receipt,"sdk-info")
    literal=work/"helper"/PREFIX
    for arm in ARM_TREES:
        root=work/arm
        arm_custody(root,arm,True)
        old=(root/FIXTURE).read_bytes()
        addition=(literal/"fixture-insertion.cs.txt").read_bytes()
        require(old.count(ANCHOR)==1,"fixture anchor not unique")
        full=old.replace(ANCHOR,addition+ANCHOR)
        require(digest(full)==FIXTURE_NEW,"wrong composed fixture")
        (root/FIXTURE).write_bytes(full)
        changed=[FIXTURE]
        if arm=="candidate":
            (root/PRODUCT).write_bytes((literal/"resolver.cs.txt").read_bytes())
            changed.append(PRODUCT)
        git(root,"add","--",*changed)
        arm_custody(root,arm,False)
    common=host_identity(work/"candidate")
    require(host_identity(work/"stock")==common,"different arm host")
    write_json(receipt/"START.json",{"head":head,"helperTree":git(work/"helper","rev-parse","HEAD^{tree}"),
                                    "runId":os.environ["GITHUB_RUN_ID"],"attempt":"1",
                                    "base":BASE,"staged":ARM_TREES,"host":common,"sdkPreGuard":pre_guard})

def parse_standin(raw,arm):
    lines=raw.decode("utf-8").splitlines()
    groups={}
    passes=[]
    visible_skips=[]
    builds=[]
    summary=[]
    for line in lines:
        m=re.fullmatch(r"  ([^:]+): (\d+) passed, (\d+) failed(?:, (\d+) skipped)?, [\d.]+ s",line)
        if m:
            require(m[1] not in groups,("duplicate group",m[1]))
            groups[m[1]]=[int(m[2]),int(m[3]),int(m[4] or "0")]
        m=re.fullmatch(r"(pass|skip|FAIL)  (.+)  \d+ ms",line)
        if m:
            require(m[1]!="FAIL",("nonpassing row",m[2]))
            (passes if m[1]=="pass" else visible_skips).append(m[2])
        if line.startswith("built "):
            builds.append(line)
        if line.startswith(("PASS: ","FAIL: ","FAILED: ")):
            summary.append(line)
    require(len(passes)==len(set(passes)) and NEW_NAMES.issubset(set(passes)),"duplicate or missing new test names")
    wanted=FULL_ASSEMBLIES if arm=="candidate" else ["Tl.Core","Tl.Unity","Tl.Unity.Tests"]
    require(len(builds)==1,"build census")
    match=re.fullmatch(r"built (\d+) assemblies in [\d.]+ s: (.+)",builds[0])
    require(match and int(match[1])==len(wanted) and len(match[2].split(", "))==len(wanted)
            and set(match[2].split(", "))==set(wanted),("actual compiled closure",builds))
    if arm=="stock":
        expected={TARGET_GROUP:[5,0,0]}
        total,skips=5,0
        require(set(passes)==NEW_NAMES and not visible_skips,"stock focused test census")
    else:
        expected={k:v.copy() for k,v in GROUPS.items()}
        expected[TARGET_GROUP][0]+=5
        total,skips=1427,11
        old=sorted(set(passes)-NEW_NAMES)
        require(len(old)==1422 and digest(("\n".join(old)+"\n").encode("utf-8"))==OLD_NAMES,"old pass name hash drift")
        require(visible_skips==[VISIBLE_SKIP],"visible runtime skip drift")
    require(groups==expected and len(passes)==total,("class or passing census",groups))
    require(len(summary)==1 and re.fullmatch(rf"PASS: {total} passed, 0 failed, {skips} skipped of {total+skips} in [\d.]+ s",summary[0]),("terminal count",summary))
    return {"arm":arm,"passed":total,"failed":0,"skips":skips,"newPasses":sorted(NEW_NAMES),
            "groups":groups,"built":match[2].split(", "),"logSha256":digest(raw)}

def step_ok(receipt,name):
    p=receipt/(name+".exit")
    require(hashfile(p)==digest(b"0\n"),("nonzero or malformed step",name))
    return {name+".exit":hashfile(p),name+".log":hashfile(receipt/(name+".log"))}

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

def image(root,arm):
    target=root/"eng/unity/standin/out"/str(root/"unity").replace("/","_").replace(" ","_")
    require(target.is_dir() and not target.is_symlink(),"output directory absent")
    dlls={p.stem:hashfile(p) for p in target.glob("*.dll")}
    wanted=FULL_ASSEMBLIES if arm=="candidate" else ["Tl.Core","Tl.Unity","Tl.Unity.Tests"]
    require(set(dlls)==set(wanted),"compiled image assembly census")
    generated={}
    for p in (target/"gen").rglob("*.cs"):
        generated[str(p.relative_to(target))]=hashfile(p)
    require(arm!="candidate" or generated,"full generated output absent")
    binroot=root/"eng/unity/standin/bin"
    tool={k:hashfile(binroot/k) for k in ("UnityStandIn.dll","driver/standin-build.dll",
              "driver/Microsoft.CodeAnalysis.dll","driver/Microsoft.CodeAnalysis.CSharp.dll","runner/standin-run.dll")}
    return {"dlls":dlls,"generatorSources":generated,"tools":tool}

def capture(work,arm):
    require(arm in ARM_TREES,"unknown arm")
    receipt=receipt_path(work);root=work/arm
    arm_custody(root,arm,False)
    step="stock-focused" if arm=="stock" else "candidate-full"
    names=STOCK_STEPS if arm=="stock" else CANDIDATE_STEPS[:-2]
    raw={}
    for n in names:raw.update(step_ok(receipt,n))
    info={"raw":raw,"test":parse_standin((receipt/(step+".log")).read_bytes(),arm),
          "assets":graph(root,receipt,arm,True),"image":image(root,arm)}
    if arm=="candidate":
        previous=read_json(receipt/"stock-verdict.json")
        require(normalized_graph(previous["assets"])==normalized_graph(info["assets"]),"restore graph changed across arms")
        for name in ("driver/Microsoft.CodeAnalysis.dll","driver/Microsoft.CodeAnalysis.CSharp.dll"):
            require(previous["image"]["tools"][name]==info["image"]["tools"][name],"Roslyn carrier differs across arms")
    host=read_json(receipt/"START.json")["host"]["files"]
    require(info["image"]["tools"]["driver/Microsoft.CodeAnalysis.dll"]==host["roslyn"][1]
            and info["image"]["tools"]["driver/Microsoft.CodeAnalysis.CSharp.dll"]==host["roslynCSharp"][1],
            "published StandIn compiler differs from pinned SDK")
    write_json(receipt/(arm+"-verdict.json"),info)
    print(f"{arm} exact ordinary StandIn comparator accepted {info['test']['passed']} passes",flush=True)

def pre_cross(work):
    receipt=receipt_path(work);root=work/"candidate"
    previous=read_json(receipt/"candidate-verdict.json")
    require(image(root,"candidate")==previous["image"],"candidate image changed during CLI")
    log=(receipt/"candidate-cli.log").read_text()
    require([x for x in log.splitlines() if x.startswith("PASS: ")]==
            ["PASS: "+s for s in ("short-verbose","long-verbose","literal-filter","literal-short-verbose","literal-long-verbose","regex-short-verbose","unmatched-filter","unknown-short-filter")],"CLI census")
    write_json(receipt/"pre-cross.json",{"candidateImage":previous["image"],"candidateVerdictSha256":hashfile(receipt/"candidate-verdict.json"),
                                         "cli":step_ok(receipt,"candidate-cli")})

def finish(work):
    head=guard(work);receipt=receipt_path(work)
    start=read_json(receipt/"START.json")
    require(start["head"]==head and start["runId"]==os.environ["GITHUB_RUN_ID"]
            and start["attempt"]=="1" and start["staged"]==ARM_TREES
            and host_identity(work/"candidate")==start["host"]==host_identity(work/"stock"),"terminal startup/SDK drift")
    raw={}
    for n in LOG_STEPS:raw.update(step_ok(receipt,n))
    require(start["sdkPreGuard"]=={k:raw[k] for k in ("sdk-info.log","sdk-info.exit")},"pre-guard SDK evidence drift")
    reports={}
    for arm in ARM_TREES:
        root=work/arm;arm_custody(root,arm,False)
        v=read_json(receipt/(arm+"-verdict.json"))
        step="stock-focused" if arm=="stock" else "candidate-full"
        require(parse_standin((receipt/(step+".log")).read_bytes(),arm)==v["test"]
                and graph(root,receipt,arm,False)==v["assets"]
                and all(raw[k]==d for k,d in v["raw"].items()),("raw/restore verdict drift",arm))
        if arm=="stock":require(image(root,arm)==v["image"],"retained stock image drift")
        reports[arm]=v
    pc=read_json(receipt/"pre-cross.json")
    require(pc["candidateImage"]==reports["candidate"]["image"]
            and pc["candidateVerdictSha256"]==hashfile(receipt/"candidate-verdict.json")
            and all(raw[k]==v for k,v in pc["cli"].items()),"pre-cross image/verdict/CLI receipt changed")
    require("every game gave the expected hash" in (receipt/"candidate-play.log").read_text().splitlines()
            and "same results on both hosts" in (receipt/"candidate-cross.log").read_text().splitlines(),"ordinary play/cross terminal marker")
    names=set(raw)|{"START.json","stock-verdict.json","candidate-verdict.json","pre-cross.json"}|{f"{arm}-assets-{n}.json" for arm in ARM_TREES for n in ASSETS}
    require({p.name for p in receipt.iterdir()}==names,"raw receipt census")
    write_json(receipt/"TERMINAL.json",{"head":head,"runId":start["runId"],"attempt":"1","standInOnly":True,
                    "prior1422NameHash":OLD_NAMES,"newPasses":sorted(NEW_NAMES),"stock":reports["stock"]["test"],
                    "candidate":reports["candidate"]["test"],"raw":{n:hashfile(receipt/n) for n in sorted(names)},
                    "note":"candidate full image captured before ordinary cross check rebuilt output; no Unity or timing claim"})
    print("Exact incoming preferred StandIn: stock focused 5/5; candidate 1427/1427 passing, 11 established skips; prior 1422 name set identical",flush=True)

def main():
    work=path_env("GITHUB_WORKSPACE")
    cmd=sys.argv[1:]
    if cmd==["guard"]:
        print(guard(work))
        require(all(not (work/p).exists() and not (work/p).is_symlink() for p in ARM_TREES),"stale checkout root")
    elif cmd==["prepare"]:prepare(work)
    elif len(cmd)==2 and cmd[0]=="capture":capture(work,cmd[1])
    elif cmd==["pre-cross"]:pre_cross(work)
    elif cmd==["finish"]:finish(work)
    else:raise RuntimeError("unknown operation")

if __name__=="__main__":main()
