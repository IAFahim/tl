#!/usr/bin/env python3
import hashlib, json, os, pathlib, re, shlex, subprocess, uuid
import xml.etree.ElementTree as ET
from collections import Counter

BASE="56f248173c3744e9ddf5d6cc2a1c22f2b7ddc3ef"
BASE_TREE="22ce95d8bcfdedf4469b7f0de3d29f7661814464"
PRIOR="5fa95f9d8f9dad959ed5e356ad219cc9b5fcc47d"
PRIOR_TREE="5d8a36575541ef64be05c05e4e39d42f66a04e8e"
COMBINED="a2653f2b714abf114db5fe65fa21e8d4ed908b79"
SELECTED="e8e75ba4f233380c1d58c6bc637680abf2dbdbc9"
BRANCH="refs/heads/ci/929-fixed88-56f"
PREFIX="eng/diagnostics/tl929-fixed88"
WORKFLOW=".github/workflows/tl929-fixed88-diagnostic.yml"
MANIFEST_SHA="29124a3f85b4e783c14d717bf8040b0507991fee456e19572e0869d51f936e4b"
TEST="extensions/Tl.Testing.Tests/Tl.Testing.Tests.csproj"
GEN="src/Tl.Gen.CSharp/Tl.Gen.CSharp.csproj"
TESTBIN="extensions/Tl.Testing.Tests/bin/Release/net10.0"
NS="{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}"

def need(ok, detail):
    if not ok: raise RuntimeError(detail)

def sha_bytes(b):
    return hashlib.sha256(b).hexdigest()

def sha(path):
    return sha_bytes(path.read_bytes())

def blob(b):
    return hashlib.sha1(b"blob "+str(len(b)).encode()+b"\0"+b).hexdigest()

def save(path,value):
    with path.open("x") as f:
        json.dump(value,f,sort_keys=True,indent=2);f.write("\n")

def git(root,*args,index=None,data=None):
    env=os.environ.copy()
    if index is not None: env["GIT_INDEX_FILE"]=str(index)
    return subprocess.check_output(["git","-C",str(root),*args],input=data,env=env)

def gs(root,*args,index=None,data=None):
    return git(root,*args,index=index,data=data).decode().rstrip("\n")

def event_guard(helper):
    e=json.loads(pathlib.Path(os.environ["GITHUB_EVENT_PATH"]).read_text())
    h=os.environ["GITHUB_SHA"]
    need(os.environ.get("GITHUB_REPOSITORY")=="IAFahim/tl" and os.environ.get("GITHUB_EVENT_NAME")=="push"
         and os.environ.get("GITHUB_REF")==BRANCH and os.environ.get("GITHUB_RUN_ATTEMPT")=="1"
         and e.get("ref")==BRANCH and e.get("created") is True and e.get("forced") is False and e.get("deleted") is False
         and e.get("before")=="0"*40 and e.get("after")==h,"not exact first push")
    need(gs(helper,"rev-list","--parents","-n","1","HEAD").split()==[h,BASE] and gs(helper,"rev-parse",BASE+"^{tree}")==BASE_TREE
         and not gs(helper,"status","--porcelain","--untracked-files=all"),"helper parent/checkout")
    paths={WORKFLOW,PREFIX+"/run.py",PREFIX+"/manifest.json"}
    need(set(gs(helper,"diff-tree","-r","--no-commit-id","--name-status",BASE,h).splitlines())=={"A\t"+x for x in paths},
         "helper must add exactly three diagnostic leaves")
    return h

def path_ok(name):
    p=pathlib.PurePosixPath(name)
    return bool(p.parts) and p.as_posix()==name and not p.is_absolute() and all(x not in ("",".","..") for x in p.parts)

def leaf(repo,tree,path):
    s=gs(repo,"ls-tree",tree,"--",path)
    if not s: return None
    meta,name=s.split("\t",1);mode,kind,oid=meta.split()
    need(name==path,"leaf path")
    return mode,kind,oid

def index_tree(repo,index,base,entries):
    need(not index.exists(),"index collides")
    gs(repo,"read-tree",base if base else "--empty",index=index)
    buf="".join(f'{mode} {oid}\t{path}\n' for path,(mode,oid) in sorted(entries.items())).encode()
    gs(repo,"update-index","--index-info",index=index,data=buf)
    return gs(repo,"write-tree",index=index)

def materialize(helper,prior,work,source,cfg):
    need(gs(prior,"rev-parse","HEAD")==PRIOR and gs(prior,"rev-parse","HEAD^{tree}")==PRIOR_TREE
         and not gs(prior,"status","--porcelain","--untracked-files=all"),"public prior checkout")
    need(cfg["base"]==BASE and cfg["baseTree"]==BASE_TREE and cfg["prior"]==PRIOR and cfg["priorTree"]==PRIOR_TREE
         and cfg["combined"]==COMBINED and cfg["selected"]=={"tree":SELECTED,"files":158,"bytes":1263495},
         "manifest identity")
    need(len(cfg["overlay"])==12 and len({r["path"] for r in cfg["overlay"]})==12,"overlay census")
    additions={}
    for r in cfg["overlay"]:
        name=r["path"];need(path_ok(name) and r["mode"]=="100644","overlay path/mode")
        old=leaf(helper,BASE,name)
        need(old == (("100644","blob",r["oldGit"]) if r["oldGit"] else None),("old leaf mismatch",name))
        need(leaf(prior,PRIOR,name)==("100644","blob",r["donorGit"]),("donor leaf mismatch",name))
        data=git(prior,"cat-file","blob",r["donorGit"])
        need(blob(data)==r["donorGit"],"donor bytes")
        if name.endswith("/GoesBack.cs"):
            for a,b in cfg["goesBackReplacements"]:
                a,b=a.encode(),b.encode()
                need(data.count(a)==1,("public #1000 anchor",name))
                data=data.replace(a,b)
        need(len(data)==r["bytes"] and blob(data)==r["newGit"] and sha_bytes(data)==r["sha256"],
             ("materialized overlay drift",name))
        need(gs(helper,"hash-object","-w","--stdin",data=data)==r["newGit"],"stored public-derived overlay")
        additions[name]=(r["mode"],r["newGit"])
    combined=index_tree(helper,work/"combined.index",BASE,additions)
    need(combined==COMBINED and len(gs(helper,"ls-tree","-r",combined).splitlines())==2366,"exact full candidate tree")
    need(leaf(helper,combined,"packs/Motion")==leaf(helper,BASE,"packs/Motion")
         ==("160000","commit","3c7293f7e308b0baf9f662c7bc88eb91774e7ee6"),"Motion pin changed")
    rows=cfg["source"]
    need(len(rows)==158 and sum(r["bytes"] for r in rows.values())==1263495,"selected source census")
    entries={}
    source.mkdir()
    for name,r in sorted(rows.items()):
        need(path_ok(name) and r["mode"]=="100644" and leaf(helper,combined,name)==(r["mode"],"blob",r["git"]),
             ("selected source leaf",name))
        data=git(helper,"cat-file","blob",r["git"])
        need(blob(data)==r["git"] and len(data)==r["bytes"],("selected source bytes",name))
        p=source/name;p.parent.mkdir(parents=True,exist_ok=True)
        with p.open("xb") as f:f.write(data)
        p.chmod(0o644)
        entries[name]=(r["mode"],r["git"])
    need(index_tree(helper,work/"selected.index",None,entries)==SELECTED,"selected 158-file tree")
    source_check(source,rows)

def source_check(source,rows):
    actual=set()
    for p in source.rglob("*"):
        need(not p.is_symlink(),("unexpected source/output symlink",str(p)))
        if p.is_file() and not any(x in ("bin","obj","bin~","obj~") for x in p.relative_to(source).parts):
            actual.add(p.relative_to(source).as_posix())
    need(actual==set(rows),"selected source file census changed")
    for n,r in rows.items():
        p=source/n;b=p.read_bytes()
        need(blob(b)==r["git"] and len(b)==r["bytes"] and p.stat().st_mode&0o777==0o644,("source mutation",n))

def run(argv,cwd,env,log):
    with log.open("xb") as out:
        result=subprocess.run(argv,cwd=cwd,env=env,stdout=out,stderr=subprocess.STDOUT)
    text=log.read_text(errors="replace");print(text,flush=True)
    save(log.with_suffix(".exit.json"),{"argv":argv,"exit":result.returncode})
    need(result.returncode==0,("actual command failed; no rerun",log.name,result.returncode))
    return text

def graphs(source,cache,cfg,receipt,capture):
    files={p.relative_to(source).as_posix() for p in source.rglob("project.assets.json")}
    need(files==set(cfg["packageGraphDigests"]),"exact eight restore graphs")
    out={}
    for index,(name,want) in enumerate(sorted(cfg["packageGraphDigests"].items())):
        p=source/name;raw=p.read_bytes();j=json.loads(raw)
        normalized={"targets":j["targets"],"libraries":{k:[v["type"],v.get("sha512")] for k,v in j["libraries"].items()},
                    "downloadDependencies":{k:v.get("downloadDependencies",[]) for k,v in j["project"]["frameworks"].items()}}
        actual=sha_bytes(json.dumps(normalized,sort_keys=True,ensure_ascii=True,separators=(",",":")).encode())
        r=j["project"]["restore"];project=p.parent.parent
        cs=list(project.glob("*.csproj"))
        need(len(cs)==1 and r["projectPath"]==r["projectUniqueName"]==str(cs[0])
             and r["outputPath"].rstrip("/")==str(p.parent)
             and r["packagesPath"].rstrip("/")==str(cache) and not r.get("fallbackFolders")
             and {x.rstrip("/") for x in j["packageFolders"]}=={str(cache)}
             and {str(pathlib.Path(x).resolve()) for x in r["configFilePaths"]}=={str(source/"NuGet.Config")}
             and set(r["sources"])=={"https://api.nuget.org/v3/index.json"} and actual==want,("project graph drift",name))
        dest=receipt/f"assets-{index}.json"
        if capture:
            with dest.open("xb") as f:f.write(raw)
        else:need(dest.read_bytes()==raw,("actual restore raw asset custody",name))
        out[name]={"normalized":actual,"raw":sha_bytes(raw),"rawReceipt":dest.name}
    return out

def compiler(source,sdk,log):
    csc=sdk/"sdk/10.0.403/Roslyn/bincore/csc"
    need(sha(csc)=="c2dc7d2f86e9745dea6746363aeaa79c73b6674acc252a915672a871a11cdf3a"
         and sha(csc.with_suffix(".dll"))=="d9b7427e6fc1b41c91057aaeabea61e7c629561e9474e803bd552e1c39b477c7","actual pinned csc")
    outputs={}
    for line in log.splitlines():
        if "/out:" not in line or "/noconfig" not in line: continue
        v=shlex.split(line.strip())
        need(v and v[0]==str(csc),"actual pinned native compiler invocation")
        outs=[x.split(":",1)[1] for x in v if x.startswith("/out:")]
        need(len(outs)==1 and pathlib.Path(outs[0]).name not in outputs,"one compiler invocation per target")
        outputs[pathlib.Path(outs[0]).name]=(line,v,outs[0])
    expected={"Tl.Core.dll","Tl.Gen.CSharp.dll","Tl.Gen.Tlb.dll","Tl.Pack.Inventory.dll","Tl.Pack.Stats.dll","Tl.Rewind.dll","Tl.Testing.dll","Tl.Testing.Tests.dll"}
    need(set(outputs)==expected,"exact eight actual compiler outputs")
    req={"Tl.Testing.dll":("GoesBack.cs","GoesBackAttribute.cs","DoesNotGoBackException.cs","Rehearsal.cs","WorldState.cs","Stage.cs","Libraries.cs","Kept.cs"),
         "Tl.Testing.Tests.dll":("GoesBackTests.cs","StandaloneKindTests.cs","ValueAttributionWitness.cs","AmbiguousProofNameTests.cs","PublicApiTests.cs","DemoClips.cs","GlobalHealing.cs","Glow.cs","Summon.cs"),
         "Tl.Core.dll":("KindStore.cs","PlaybackModel.cs","TimelineWorld.Systems.cs","KindBlocks.cs","KindStore.Pack.cs","PlaybackImage.cs")}
    for dll,names in req.items():
        _,v,out=outputs[dll]
        need(out=="obj/Release/net10.0/"+dll and all(v.count(n)==1 for n in names),("compiler canaries",dll))
    v=outputs["Tl.Testing.Tests.dll"][1]
    need("/analyzer:"+str(source/"src/Tl.Gen.CSharp/bin/Release/netstandard2.0/Tl.Gen.CSharp.dll") in v
         and not any("ExternalExistingValuesPublicProofTests.cs" in p or "ExternalGenericComparerProofTests.cs" in p for p in v),
         "actual own analyzer, no other fixture")
    return {n:sha_bytes(v[0].encode()) for n,v in outputs.items()}

def binaries(source):
    own={"Tl.Core.dll":"src/Tl.Core/bin/Release/net10.0","Tl.Gen.CSharp.dll":"src/Tl.Gen.CSharp/bin/Release/netstandard2.0",
         "Tl.Gen.Tlb.dll":"tools/Tl.Gen.Tlb/bin/Release/net10.0","Tl.Pack.Inventory.dll":"demos/shared/Inventory.DotNet/bin~/Release/net10.0",
         "Tl.Pack.Stats.dll":"demos/shared/Stats.DotNet/bin~/Release/net10.0","Tl.Rewind.dll":"extensions/Tl.Rewind/bin/Release/net10.0",
         "Tl.Testing.dll":"extensions/Tl.Testing/bin/Release/net10.0","Tl.Testing.Tests.dll":TESTBIN}
    carriers={n:sha(source/p/n) for n,p in own.items()}
    image=source/TESTBIN
    files={p.relative_to(image).as_posix():sha(p) for p in image.rglob("*") if p.is_file()}
    need(all(files.get(n)==digest for n,digest in carriers.items() if n!="Tl.Gen.CSharp.dll")
         and all(n in files for n in ("testhost.dll","xunit.runner.visualstudio.testadapter.dll","Tl.Testing.Tests.deps.json","Tl.Testing.Tests.runtimeconfig.json")),
         "actual same-source product copies and test host")
    generated={p.relative_to(source).as_posix():sha(p) for p in source.rglob("*.g.cs") if "generated" in p.parts}
    need(any(p.endswith("/Tl.EveryClipGoesBack.g.cs") for p in generated),"actual generated proof dispatch")
    return {"carriers":carriers,"image":files,"generated":generated}

def uid(value):
    parsed=uuid.UUID(value);need(parsed.int!=0,"nonzero GUID")
    return str(parsed)

def single(root,tag):
    a=root.findall(NS+tag);need(len(a)==1,("TRX field",tag));return a[0]

def tags(node,wanted):
    return Counter(c.tag for c in node)==Counter(NS+x for x in wanted)

def parse_trx(path,image,cfg):
    root=ET.parse(path).getroot();need(root.tag==NS+"TestRun","TRX namespace")
    run=uid(root.get("id"))
    summary=single(root,"ResultSummary")
    need(summary.get("outcome")=="Completed" and tags(summary,["Counters","Output"]),"TRX summary")
    count=single(summary,"Counters").attrib
    keys={"total","executed","passed","failed","error","timeout","aborted","inconclusive","passedButRunAborted",
          "notRunnable","notExecuted","disconnected","warning","completed","inProgress","pending"}
    need(set(count)==keys and all(int(count[k])==88 for k in ("total","executed","passed"))
         and all(int(v)==0 for k,v in count.items() if k not in {"total","executed","passed"}),"unfiltered 88/88 counters")
    out=single(summary,"Output");need(tags(out,["StdOut"]),"unexpected xUnit summary output")
    lines=[re.sub(r"^\[xUnit.net \d+:\d+:\d+\.\d+\]\s*","",x.strip()) for x in out.findtext(NS+"StdOut","").splitlines() if x.strip()]
    need(lines==["xUnit.net VSTest Adapter v4.0.2+d799250f0b (64-bit .NET 10.0.14)","Discovering: Tl.Testing.Tests",
                 "Discovered:  Tl.Testing.Tests","Starting:    Tl.Testing.Tests","Finished:    Tl.Testing.Tests"],("xUnit host/discovery",lines))
    rows,defs,entries=[single(root,x) for x in ("Results","TestDefinitions","TestEntries")]
    need(tags(rows,["UnitTestResult"]*88) and tags(defs,["UnitTest"]*88) and tags(entries,["TestEntry"]*88),"TRX census")
    dm={uid(d.get("id")):d for d in defs};pairs={(uid(e.get("testId")),uid(e.get("executionId"))) for e in entries}
    need(len(dm)==len(pairs)==88,"TRX definitions/entries")
    tests={};executions=set();stable=[];new={}
    for row in rows:
        tid,eid=uid(row.get("testId")),uid(row.get("executionId"));name=row.get("testName")
        need(name and name not in tests and tid not in tests.values() and eid not in executions and tid in dm and (tid,eid) in pairs
             and row.get("outcome")=="Passed" and len(row)==0,"unexpected test result")
        d=dm[tid];meth=single(d,"TestMethod");ex=single(d,"Execution")
        cls,method=meth.get("className"),meth.get("name")
        need(tags(d,["Execution","TestMethod"]) and d.get("name")==name and d.get("storage")==str(image).lower()
             and uid(ex.get("id"))==eid and meth.get("codeBase")==str(image)
             and meth.get("adapterTypeName").lower()=="executor://xunit/vstestrunner3/netcore/","test host identity")
        tests[name]=tid;executions.add(eid)
        if name in cfg["newCases"]:
            need([cls,method]==cfg["newCases"][name],"new accepted case identity")
            new[name]=tid
        else:stable.append([name,cls,method,tid])
    digest=sha_bytes(json.dumps(sorted(stable),ensure_ascii=True,separators=(",",":")).encode())
    need(len(stable)==83 and digest==cfg["stablePrior83Digest"] and set(new)==set(cfg["newCases"]),"historic stable83 plus exact accepted five")
    return {"passed":88,"failed":0,"runId":run,"executionIds":sorted(executions),"tests":tests,
            "historic83Digest":digest,"newCases":new,"trxSha256":sha(path)}

def main():
    helper=pathlib.Path(os.environ["GITHUB_WORKSPACE"]).resolve()/"diagnostic"
    head=event_guard(helper)
    temp=pathlib.Path(os.environ["RUNNER_TEMP"]).resolve()
    work=temp/"tl929-fixed88-work";work.mkdir()
    rec=temp/"tl929-fixed88-receipts"
    need(rec.is_dir() and not rec.is_symlink() and not any(rec.iterdir()),"fresh owned receipt")
    try:
        sdk=temp/"tl929-fixed88-sdk";dotnet=str(sdk/"dotnet")
        prior=helper.parent/"prior"
        mp=helper/PREFIX/"manifest.json";need(sha(mp)==MANIFEST_SHA,"exact source manifest")
        cfg=json.loads(mp.read_text());src=work/"source";materialize(helper,prior,work,src,cfg)
        cache=work/"packages";cache.mkdir()
        env=os.environ.copy()
        env.pop("CI",None)
        env.update({"DOTNET_ROOT":str(sdk),"DOTNET_ROOT_X64":str(sdk),"DOTNET_HOST_PATH":dotnet,
                    "DOTNET_CLI_HOME":str(work/"dotnet-home"),"NUGET_PACKAGES":str(cache),
                    "NUGET_HTTP_CACHE_PATH":str(work/"http-cache"),"DOTNET_CLI_USE_MSBUILD_SERVER":"0",
                    "MSBUILDDISABLENODEREUSE":"1","DOTNET_CLI_TELEMETRY_OPTOUT":"1","DOTNET_NOLOGO":"1",
                    "DOTNET_CLI_UI_LANGUAGE":"en-US","LANG":"C.UTF-8","LC_ALL":"C.UTF-8"})
        need(os.uname().sysname=="Linux" and os.uname().machine=="x86_64","Linux x64 only")
        def identity():
            return {p:sha(sdk/p) for p in ("dotnet","host/fxr/10.0.14/libhostfxr.so",
                "shared/Microsoft.NETCore.App/10.0.14/libcoreclr.so","sdk/10.0.403/Roslyn/bincore/csc","sdk/10.0.403/Roslyn/bincore/csc.dll")}
        run([dotnet,"--info"],src,env,rec/"sdk.log")
        sdks=subprocess.check_output([dotnet,"--list-sdks"],cwd=src,env=env,text=True)
        runtimes=subprocess.check_output([dotnet,"--list-runtimes"],cwd=src,env=env,text=True)
        need([x.split()[0] for x in sdks.splitlines()]==["10.0.403"]
             and [x.split()[1] for x in runtimes.splitlines() if x.startswith("Microsoft.NETCore.App ")]==["10.0.14"]
             and subprocess.check_output([dotnet,"--version"],cwd=src,env=env,text=True).strip()=="10.0.403","exact SDK/runtime")
        sdk_hashes=identity()
        save(rec/"START.json",{"helper":head,"helperTree":gs(helper,"rev-parse","HEAD^{tree}"),"manifest":MANIFEST_SHA,
                               "base":BASE,"prior":PRIOR,"combined":COMBINED,"selected":SELECTED,"sdk":sdks,"runtime":runtimes,"sdkHashes":sdk_hashes,"CI":None})
        opts=["--disable-build-servers","-m:1","-nr:false","-p:UseSharedCompilation=false","-warnaserror"]
        for label,project in (("analyzer",GEN),("test",TEST)):
            run([dotnet,"restore",project,"--configfile",str(src/"NuGet.Config"),"--packages",str(cache),"--disable-parallel",
                 "-p:Configuration=Release",*opts],src,env,rec/("restore-"+label+".log"))
        graph=graphs(src,cache,cfg,rec,True);save(rec/"graph.json",graph);source_check(src,cfg["source"])
        build=run([dotnet,"build",TEST,"-c","Release","--no-restore","-p:EmitCompilerGeneratedFiles=true","-v:normal",*opts],src,env,rec/"build.log")
        need("0 Warning(s)" in build and "0 Error(s)" in build and not re.search(r"(?im)^.*\b(?:warning|error)\s+(?:CS|TLGEN|NU)\d+\b",build),"clean official build")
        comp=compiler(src,sdk,build);save(rec/"compiler.json",comp)
        image=binaries(src);save(rec/"image-before.json",image)
        run([dotnet,"test",TEST,"-c","Release","--no-build","--no-restore",*opts,
             "--logger","trx;LogFileName=testing.trx","--results-directory",str(rec),
             "--","RunConfiguration.TreatNoTestsAsError=true"],src,env,rec/"test.log")
        need(list(rec.rglob("*.trx"))==[rec/"testing.trx"],"exact one unfiltered raw TRX")
        v=parse_trx(rec/"testing.trx",src/TESTBIN/"Tl.Testing.Tests.dll",cfg)
        source_check(src,cfg["source"]);need(graphs(src,cache,cfg,rec,False)==graph and binaries(src)==image
              and identity()==sdk_hashes and event_guard(helper)==head,"terminal custody drift")
        save(rec/"image-after.json",image)
        evidence={p.name:sha(p) for p in rec.iterdir() if p.is_file()}
        save(rec/"TERMINAL.json",v|{"sourceCommit":BASE,"prior":PRIOR,"effectiveTree":COMBINED,"selectedTree":SELECTED,
             "receiptHashes":evidence,"rootMustVerifyDisjointHistoricRunAndExecutions":True,
             "noMotionPinChange":True,"noNative":True,"noPerformance":True,"noMergeQualification":True})
        print("Actual current composed portable fixed-only 88/88, historical disjointness root-side pending; Motion/native gate unchanged",flush=True)
    except BaseException as e:
        save(rec/"HOLD.json",{"error":repr(e),"noRetry":True,"noAutomaticRelease":True})
        raise

if __name__=="__main__":
    main()
