#!/usr/bin/env python3
"""Prepare/check a disposable TL #929 native declaration-only diagnostic.
No Editor invocation, no Motion Git writes, no pin changes."""
import hashlib,importlib.util,json,os,pathlib,stat,subprocess,sys
HELPER="9c0c3f9f26ccaa9f48880d996d377c79dfd50b40"
HELPER_TREE="ae6aaf9cf50668310f8c0c327cacaed160365234"
BASE="56f248173c3744e9ddf5d6cc2a1c22f2b7ddc3ef"
PRIOR="5fa95f9d8f9dad959ed5e356ad219cc9b5fcc47d"
COMBINED="a2653f2b714abf114db5fe65fa21e8d4ed908b79"
MOTION="3c7293f7e308b0baf9f662c7bc88eb91774e7ee6"
MTREE="ab2c81beb9bee85bf65b64e2f78955505a7fec24"
MOVER="b94a95166a0dcbc4a551d6815ed7544a3f5d3127"
MPATH="Tl.Unity.Pack.Motion.GoesBack.Tests/MotionClipsGoBack.cs"
MOLD="68a7b4dfcaed04bbb6755b5d86c091d4218ae786"
MNEW="6231ae409585a8ecd3ade8f51f2724221bfb4993"
NEW_SHA="d02ea7b0587436cc9877b11a6ea99f1f8b14981d86cf64b75de2e533731f7ce4"
RUNSHA="7e2a82ab4c4b8ccf85ff7f0328f2672740c7753e5100292cc94974c5b3aabcf4"
MANIFEST="29124a3f85b4e783c14d717bf8040b0507991fee456e19572e0869d51f936e4b"
A=b"[GoesBack(typeof(MoveClip), typeof(Pose), typeof(Tint), typeof(LocalTransform))]"
B=b"[GoesBack(typeof(MoveClip), typeof(Pose), typeof(LocalTransform))]"
def need(x,why):
    if not x:raise RuntimeError(why)
def sha(b):return hashlib.sha256(b).hexdigest()
def obj(kind,b):
    return hashlib.sha1(kind.encode()+b" "+str(len(b)).encode()+b"\0"+b).hexdigest()
def git(repo,*args):
    return subprocess.check_output(["git","-c","core.hooksPath=/dev/null","-c","submodule.recurse=false","-C",str(repo),*args])
def owned_directory(p,private=False):
    need(p.is_absolute() and p==p.resolve() and p.is_dir() and not p.is_symlink()
         and p.stat().st_uid==os.geteuid() and (not private or stat.S_IMODE(p.stat().st_mode)==0o700),
         ("noncanonical/not owned fresh directory",str(p)))
def absent(p):
    need(not p.exists() and not p.is_symlink(),("expected absent path",str(p)))
def roots(s):
    owned_directory(s,private=True)
    tl,prior,mr=s/"tl",s/"prior",s/"motion-objects"
    for p in (tl,prior,mr,tl/".git",tl/".git/objects"):owned_directory(p)
    need(gs(tl,"rev-parse","--show-toplevel")==str(tl)
         and gs(prior,"rev-parse","--show-toplevel")==str(prior)
         and gs(tl,"rev-parse","--absolute-git-dir")==str(tl/".git")
         and gs(tl,"rev-parse","--path-format=absolute","--git-common-dir")==str(tl/".git")
         and gs(prior,"rev-parse","--path-format=absolute","--git-common-dir")==str(tl/".git")
         and gs(mr,"rev-parse","--is-bare-repository")=="true"
         and gs(mr,"rev-parse","--absolute-git-dir")==str(mr),"unexpected shared/redirected Git storage")
    return tl,prior,mr
def empty_motion(tl):
    pkg=tl/"packs/Motion"
    need(not pkg.is_symlink() and (not pkg.exists() or (pkg.is_dir() and not any(pkg.iterdir()))),"expected uninitialized empty Motion directory")
    return pkg
def gs(repo,*args):return git(repo,*args).decode().strip()
def catalog(repo,rev):
    out={}
    for line in git(repo,"ls-tree","-r","-z","--full-tree",rev).split(b"\0"):
        if not line:continue
        meta,name=line.split(b"\t",1);mode,kind,oid=meta.decode().split();p=name.decode()
        pp=pathlib.PurePosixPath(p)
        need(pp.as_posix()==p and not pp.is_absolute() and all(x not in ("",".","..",".git") for x in pp.parts)
             and p not in out and ((mode in ("100644","100755") and kind=="blob") or (mode=="160000" and kind=="commit")),"unsafe tree entry")
        out[p]=(mode,kind,oid)
    return out
def tree_id(rows):
    def sub(entries):
        dirs={};leaves=[]
        for name,(mode,kind,oid) in entries.items():
            a,sep,b=name.partition("/")
            if sep:dirs.setdefault(a,{})[b]=(mode,kind,oid)
            else:leaves.append((a,mode,oid))
        leaves += [(name,"40000",sub(v)) for name,v in dirs.items()]
        need(len({name for name,_,_ in leaves})==len(leaves),"tree collision")
        leaves.sort(key=lambda x:(x[0]+("/" if x[1]=="40000" else "")).encode())
        raw=b"".join(mode.encode()+b" "+name.encode()+b"\0"+bytes.fromhex(oid) for name,mode,oid in leaves)
        return obj("tree",raw)
    return sub(rows)
def motion_rows(mrepo):
    need(gs(mrepo,"rev-parse",MOTION+"^{tree}")==MTREE,"Motion original tree")
    old=catalog(mrepo,MOTION)
    need(len(old)==97 and all(v[:2]==("100644","blob") for v in old.values())
         and old[MPATH]==("100644","blob",MOLD) and tree_id(old)==MTREE,"Motion leaf census")
    new=dict(old);new[MPATH]=("100644","blob",MNEW)
    need(tree_id(new)==MOVER,"Motion overlay tree")
    raw=git(mrepo,"cat-file","blob",MOLD)
    need(len(raw)==5315 and obj("blob",raw)==MOLD and raw.count(A)==1,"exact old declaration")
    fixed=raw.replace(A,B)
    need(len(fixed)==5301 and obj("blob",fixed)==MNEW and sha(fixed)==NEW_SHA,"exact accepted declaration")
    return old,new,fixed
def physical(root,rows,excluded=()):
    root=root.resolve();actual={}
    for folder,dirs,files in os.walk(root,followlinks=False):
        q=pathlib.Path(folder)
        for name in list(dirs):
            p=q/name;rel=p.relative_to(root).as_posix()
            if rel in excluded:dirs.remove(name);continue
            need(not p.is_symlink(),"unexpected directory alias: "+rel)
        for name in files:
            p=q/name;rel=p.relative_to(root).as_posix()
            need(rel not in excluded and rel in rows and not p.is_symlink() and p.is_file(),"unexpected file: "+rel)
            raw=p.read_bytes();mode="100755" if p.stat().st_mode & stat.S_IXUSR else "100644"
            actual[rel]=(mode,"blob",obj("blob",raw))
    need(actual==rows,"physical source drift/missing leaf")
    return len(actual)
def verify(s):
    tl,prior,mr=roots(s);pkg=tl/"packs/Motion"
    owned_directory(pkg)
    absent(pkg/".git")
    need(gs(tl,"rev-parse","HEAD")==BASE and gs(tl,"rev-parse","--symbolic-full-name","HEAD")=="HEAD","TL detached base")
    need(gs(prior,"rev-parse","HEAD")==PRIOR and gs(prior,"rev-parse","--symbolic-full-name","HEAD")=="HEAD"
         and not gs(prior,"status","--porcelain","--untracked-files=all"),"prior detached identity/custody")
    need(gs(tl,"ls-files","--stage","packs/Motion")==f"160000 {MOTION} 0\tpacks/Motion","tracked Motion gitlink changed")
    rows=catalog(tl,COMBINED)
    need(len(rows)==2366 and rows.pop("packs/Motion")==("160000","commit",MOTION),"actual full composed tree")
    n=physical(tl,rows,(".git","packs/Motion"))
    _,modified,_=motion_rows(mr)
    k=physical(pkg,modified)
    need(sum(p.stat().st_size for p in pkg.rglob("*") if p.is_file())==326963,"Motion physical bytes")
    return {"base":BASE,"candidateTree":COMBINED,"tlFiles":n,"trackedMotionCommit":MOTION,
            "actualMotionOverlayTree":MOVER,"motionFiles":k,"motionOverlayBlob":MNEW,"sourceOnly":True,"noPinChange":True}
def prepare(s):
    tl,prior,mr=roots(s);work=s/"source-proof"
    expected={"tl","prior","motion-objects","scratch-source.py"}
    present={p.name for p in s.iterdir()}
    need(present in (expected,expected|{"source-before.json"}),"unexpected preexisting scratch paths")
    local=s/"scratch-source.py"
    need(local.is_file() and not local.is_symlink() and local.stat().st_uid==os.geteuid(),"scratch source helper path")
    receipt=s/"source-before.json"
    if receipt.name in present:
        need(receipt.is_file() and not receipt.is_symlink() and receipt.stat().st_uid==os.geteuid()
             and receipt.stat().st_size==0,"source-before output is not fresh")
    for p in (work,s/"probe",s/"reports"):absent(p)
    empty_motion(tl)
    need(gs(tl,"rev-parse","HEAD")==HELPER and gs(tl,"rev-parse","HEAD^{tree}")==HELPER_TREE
         and gs(tl,"rev-parse","--symbolic-full-name","HEAD")=="HEAD"
         and gs(prior,"rev-parse","HEAD")==PRIOR and gs(prior,"rev-parse","--symbolic-full-name","HEAD")=="HEAD"
         and not gs(tl,"status","--porcelain","--untracked-files=all"),"exact fresh public helper and prior")
    rp=tl/"eng/diagnostics/tl929-fixed88/run.py";mp=rp.with_name("manifest.json")
    need(sha(rp.read_bytes())==RUNSHA and sha(mp.read_bytes())==MANIFEST,"public helper bytes")
    spec=importlib.util.spec_from_file_location("tl929_source_only",rp)
    module=importlib.util.module_from_spec(spec);spec.loader.exec_module(module)
    cfg=json.loads(mp.read_text());work.mkdir()
    module.materialize(tl,prior,work,work/"selected-158",cfg) # previous verified source-only projection function
    old,modified,fixed=motion_rows(mr)
    empty_motion(tl)
    git(tl,"checkout","--detach","--no-recurse-submodules",BASE) # only disposable TL checkout
    empty_motion(tl)
    for r in cfg["overlay"]:
        p=tl/r["path"]
        need((not p.exists() and not p.is_symlink() if r["oldGit"] is None else p.is_file() and not p.is_symlink()
              and obj("blob",p.read_bytes())==r["oldGit"]),("TL base bytes",r["path"]))
        b=git(tl,"cat-file","blob",r["newGit"])
        need(len(b)==r["bytes"] and obj("blob",b)==r["newGit"] and sha(b)==r["sha256"],"TL overlay bytes")
        p.write_bytes(b)
    pkg=empty_motion(tl)
    pkg.mkdir(parents=True,exist_ok=True)
    for name,(_,_,oid) in old.items():
        p=pkg/name;p.parent.mkdir(parents=True,exist_ok=True)
        raw=fixed if name==MPATH else git(mr,"cat-file","blob",oid)
        need(obj("blob",raw)==modified[name][2],"Motion copy blob")
        with p.open("xb") as f:f.write(raw)
        p.chmod(0o644)
    return verify(s)
if __name__=="__main__":
    need(len(sys.argv)==3 and sys.argv[1] in ("prepare","verify"),"usage: python3 -I -B <script> prepare|verify <fresh scratch directory>")
    redirected={"GIT_DIR","GIT_WORK_TREE","GIT_INDEX_FILE","GIT_COMMON_DIR","GIT_OBJECT_DIRECTORY",
                "GIT_ALTERNATE_OBJECT_DIRECTORIES","GIT_NAMESPACE","GIT_PREFIX","GIT_CONFIG_COUNT",
                "GIT_CONFIG_PARAMETERS","GIT_CONFIG_SYSTEM","GIT_CONFIG_GLOBAL","GIT_CONFIG"}
    need(not (redirected & os.environ.keys()),"ambient Git redirection/configuration is not admitted")
    os.environ["GIT_OPTIONAL_LOCKS"]="0"
    os.environ["GIT_NO_LAZY_FETCH"]="1"
    s=pathlib.Path(sys.argv[2])
    owned_directory(s,private=True)
    print(json.dumps((prepare if sys.argv[1]=="prepare" else verify)(s),sort_keys=True,indent=2))
