#!/usr/bin/env python3
"""Private exact seven-case TL #996 stock red result judge. No test launch."""
import argparse
import hashlib
import json
import pathlib
import re
import stat
import sys
import uuid
import xml.etree.ElementTree as ET

NS = "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"
CLASS = "Tl.Systems.Tests.Edges.ClockHistoryPackExitTests"
METHOD = "AViewEditAfterLeavingThePackDoesNotCountAnUncrossedLap"
FQN = CLASS + "." + METHOD
REL_FIXTURE = "tests/Tl.Systems.Tests/Pack/ClockHistoryPackExitTests.cs"
REL_ASSEMBLY = "tests/Tl.Systems.Tests/bin/Release/net10.0/Tl.Systems.Tests.dll"
FIXTURE_SHA = "64f5f591a7a62288fa970fe90080d255eaed2b21375cd426afd253bf0155eb9d"
FIXTURE_GIT = "0aabbce6d24e1e1f122d2fcce3fb617ab673cac0"
STOCK = "60b75cd0a83d6e25302e01eef9f157c8e9bb1edd"
OVERLAY = "0bfeaebb01313c4ef930f7ff0d9ed77cfc3b98ad"
ADAPTER = "executor://xunit/VsTestRunner3/netcore/"
BANNER = "xUnit.net VSTest Adapter v4.0.2+d799250f0b"
TYPE = "13cdc9d9-ddb5-4fa4-a97d-d965ccfc6d4b"
CASES = ((0,True),(1,False),(1,True),(2,False),(2,True),(3,False),(3,True))
RED = (3,True)
COUNTERS = dict.fromkeys(("error","timeout","aborted","inconclusive",
    "passedButRunAborted","notRunnable","notExecuted","disconnected","warning",
    "completed","inProgress","pending"), "0")
COUNTERS.update(total="7",executed="7",passed="6",failed="1")

class Hold(ValueError):
    pass

def need(ok, why):
    if not ok:
        raise Hold(why)

def tag(name):
    return "{" + NS + "}" + name

def get_one(node, name):
    items = node.findall(tag(name))
    need(len(items) == 1, "expected one " + name)
    return items[0]

def all_direct(root, parent, child, count):
    box = get_one(root, parent)
    need(len(root.findall(".//" + tag(parent))) == 1, "duplicate " + parent)
    items = box.findall(tag(child))
    need(len(items) == count and len(box) == count and
         len(root.findall(".//" + tag(child))) == count,
         "wrong/foreign " + child + " census")
    return items

def value(node):
    need(len(node) == 0, "unexpected markup in scalar")
    return node.text or ""

def guid(s):
    need(isinstance(s,str) and re.fullmatch(
        r"[0-9a-fA-F]{8}(?:-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}",s) is not None,
        "invalid GUID")
    v = str(uuid.UUID(s))
    need(v != "00000000-0000-0000-0000-000000000000", "empty GUID")
    return v

def label(case):
    e,p = case
    return FQN + "(exit: %d, poke: %s)" % (e,p)

def pair_key(node, test="testId", execution="executionId"):
    return guid(node.get(test)),guid(node.get(execution))

def unique_map(items, key):
    result = {}
    for item in items:
        k = key(item)
        need(k not in result,"duplicate identity")
        result[k] = item
    return result

RECEIPT = (r"Receipt \{ Slot = ([0-9]+), Key = ([0-9]+), History = ([0-9]+), "
    r"Tick = (-?[0-9]+), One = (-?[0-9]+), Two = (-?[0-9]+), Lift = 2, "
    r"RunningAtPoke = (True|False), RunningAfter = (True|False) \}")
FIELDS = ("slot","key","history","tick","one","two","runningAtPoke","runningAfter")

def receipt(m, offset):
    parts = m.groups()[offset:offset+8]
    nums = tuple(int(v) for v in parts[:6])
    need(0 < nums[0] < 2**64 and 0 <= nums[2] < 2**64,"invalid UInt64 receipt")
    return dict(zip(FIELDS,nums + tuple(v=="True" for v in parts[6:])))

def parse_clock(line, case):
    e,p = case
    m = re.fullmatch(r"TL995_CLOCK exit=%d poke=%s loose="%(e,p) +
        RECEIPT + r" packed=" + RECEIPT,line)
    need(m is not None,"missing/foreign/malformed exact TL995_CLOCK")
    lo,pa = receipt(m,0),receipt(m,8)
    for name in ("slot","key","tick"):
        need(lo[name] == pa[name],"packed/loose " + name + " differs")
    need(lo["key"] == 17 and lo["tick"] == (7 if p else 0),
         "wrong key/tick")
    need((lo["one"],lo["two"]) == ((0,1) if p else (1,0)),
         "wrong loose predecessor counts")
    if case != RED:
        need((lo["history"],lo["one"],lo["two"]) ==
             (pa["history"],pa["one"],pa["two"]),"passing control history/counts differ")
    else:
        need((pa["one"],pa["two"]) == (1,0),"missing specific false-lap evidence")
        need(pa["runningAtPoke"] and pa["runningAfter"],"missing stale running flag")
    return lo,pa

def parse(raw, assembly, runtime, pdb_fixture):
    need(len(raw) <= 4_194_304 and b"\0" not in raw and not re.search(br"<!\s*(DOCTYPE|ENTITY)",raw,re.I),
         "oversize/unsafe XML")
    raw.decode("utf-8-sig")
    need(re.fullmatch(r"10\.0\.[0-9]+",runtime) is not None,"not explicit .NET10 runtime")
    root = ET.fromstring(raw)
    need(root.tag == tag("TestRun"),"wrong TRX root")
    descriptions = {label(c):c for c in CASES}
    definitions = all_direct(root,"TestDefinitions","UnitTest",7)
    results = all_direct(root,"Results","UnitTestResult",7)
    entries = all_direct(root,"TestEntries","TestEntry",7)
    need(len(root.findall(".//" + tag("TestMethod"))) == 7 and
         len(root.findall(".//" + tag("Execution"))) == 7,"foreign definitions")
    dm = {}
    for d in definitions:
        x,t = get_one(d,"Execution"),get_one(d,"TestMethod")
        need(len(d) == 2,"extra definition content")
        k = (guid(d.get("id")),guid(x.get("id")))
        need(k not in dm,"duplicate test definition")
        need(d.get("name") in descriptions,"unexpected display definition")
        need(d.get("storage") == assembly.lower(),"wrong definition storage")
        need(t.get("codeBase") == assembly and t.get("adapterTypeName") == ADAPTER and
             t.get("className") == CLASS and t.get("name") == METHOD,"wrong method/adapter/codeBase")
        dm[k] = d
    rm,em = unique_map(results,pair_key),unique_map(entries,pair_key)
    need(set(dm) == set(rm) == set(em),"definition/result/entry join mismatch")
    tids,eids = {k[0] for k in dm},{k[1] for k in dm}
    need(len(tids) == len(eids) == 7 and not (tids & eids),"reused/cross-role IDs")
    need({d.get("name") for d in dm.values()} == set(descriptions),"duplicate/missing display definition")

    summary = get_one(root,"ResultSummary")
    need(len(root.findall(".//" + tag("ResultSummary"))) == 1 and
         summary.get("outcome") == "Failed","wrong/duplicate run summary")
    counters = get_one(summary,"Counters")
    need(len(root.findall(".//" + tag("Counters"))) == 1 and counters.attrib == COUNTERS,
         "wrong/duplicate result counters")
    summary_out = value(get_one(get_one(summary,"Output"),"StdOut"))
    banners = [line.strip() for line in summary_out.splitlines() if "xUnit.net VSTest Adapter" in line]
    need(len(banners) == 1 and re.fullmatch(r"\[xUnit\.net [^\]\r\n]+\]\s+"+
         re.escape(BANNER + " (64-bit .NET " + runtime + ")"),banners[0]) is not None,
         "wrong/missing actual adapter/runtime")
    # VSTest logs an Error event for the expected red test itself. Require exactly it.
    ri = get_one(get_one(summary,"RunInfos"),"RunInfo")
    need(len(root.findall(".//" + tag("RunInfos"))) == 1 and
         len(root.findall(".//" + tag("RunInfo"))) == 1 and ri.get("outcome") == "Error",
         "missing/foreign run-level failure event")
    ri_text = value(get_one(ri,"Text"))
    need(len(ri)==1 and re.fullmatch(r"\[xUnit\.net \d{2}:\d{2}:\d{2}\.\d{2}\] {5}"+
         re.escape(label(RED))+r" \[FAIL\]",ri_text) is not None,
         "wrong structured expected-red event")
    need(len(root.findall(".//" + tag("ErrorInfo"))) == 1,"unexpected ErrorInfo count")
    seen = {}
    for k,r in rm.items():
        name = r.get("testName")
        need(name in descriptions and name == dm[k].get("name"),"wrong result display join")
        c = descriptions[name]
        need(c not in seen,"duplicate case")
        red = c == RED
        need(r.get("outcome") == ("Failed" if red else "Passed"),"wrong outcome " + name)
        need(r.get("testType") == TYPE and guid(r.get("relativeResultsDirectory")) == k[1] and
             guid(r.get("testListId")) == guid(em[k].get("testListId")),"wrong result/entry metadata")
        o = get_one(r,"Output")
        lines = [s.strip() for s in value(get_one(o,"StdOut")).splitlines() if s.strip()]
        need(len(lines) == 1,"missing/extra per-case output " + name)
        line = lines[0]
        lo,pa = parse_clock(line,c)
        errs = o.findall(tag("ErrorInfo"))
        need(len(errs) == int(red),"wrong per-case ErrorInfo")
        err = None
        if red:
            expected = line.replace("TL995_CLOCK ","TL995_UNCROSSED_LAP ",1)
            er = errs[0]
            msg = value(get_one(er,"Message")).replace("\r\n","\n").strip()
            need(msg == expected,"wrong exact failed assertion message")
            stack = value(get_one(er,"StackTrace")).splitlines()
            user = [s.strip() for s in stack if ".cs:line " in s or CLASS in s]
            frame = (r"at "+re.escape(FQN)+r"\((?:System\.)?Int32 exit, "
                r"(?:System\.)?Boolean poke\) in "+re.escape(pdb_fixture)+r":line (40|41)")
            need(len(user)==1 and re.fullmatch(frame,user[0]) is not None,
                 "wrong source assertion frame")
            err = expected
        for stderr in o.findall(tag("StdErr")):
            need(not value(stderr).strip(),"unexpected per-case stderr")
        seen[c] = dict(exit=c[0],poke=c[1],testName=name,testId=k[0],executionId=k[1],
            outcome=r.get("outcome"),duration=r.get("duration"),clock=line,loose=lo,
            packed=pa,error=err)
    need(set(seen) == set(CASES),"wrong exact cases")
    return dict(status="STOCK_RED_MATCHED",stock=STOCK,overlay=OVERLAY,passed=6,failed=1,
        total=7,red=label(RED),cases=[seen[c] for c in CASES],runtime=runtime,
        adapter=BANNER,scope="semantic stock red only; no cost or candidate rerun credit")

def identity(p):
    need(p.is_absolute() and p.resolve(strict=True) == p,"noncanonical/symlink input")
    s = p.stat()
    need(stat.S_ISREG(s.st_mode),"nonregular input")
    return (s.st_dev,s.st_ino,s.st_size,s.st_mtime_ns,s.st_ctime_ns)

def stable_read(p,limit,keep=True):
    before = identity(p)
    need(before[2] <= limit,"oversize input")
    h = hashlib.sha256()
    data = bytearray() if keep else None
    with p.open("rb") as f:
        for block in iter(lambda:f.read(131072),b""):
            h.update(block)
            if data is not None: data.extend(block)
    need(identity(p)==before,"input changed while read")
    if data is not None:
        need(len(data)==before[2],"read size differs")
    return bytes(data) if data is not None else None,h.hexdigest(),before

def synthetic():
    """In-memory normal parser positives and adverse mutations; no real receipts."""
    assembly="/private/stock-red/"+REL_ASSEMBLY
    fixture="/_/"+REL_FIXTURE
    runtime="10.0.16"
    rl=ET.Element(tag("TestRun"))
    rr=ET.SubElement(rl,tag("Results"))
    dd=ET.SubElement(rl,tag("TestDefinitions"))
    ee=ET.SubElement(rl,tag("TestEntries"))
    su=ET.SubElement(rl,tag("ResultSummary"),outcome="Failed")
    ET.SubElement(su,tag("Counters"),COUNTERS)
    ET.SubElement(ET.SubElement(su,tag("Output")),tag("StdOut")).text=(
        "[xUnit.net 00:00:00.00] "+BANNER+" (64-bit .NET "+runtime+")\n")
    ri=ET.SubElement(ET.SubElement(su,tag("RunInfos")),tag("RunInfo"),outcome="Error")
    ET.SubElement(ri,tag("Text")).text="[xUnit.net 00:00:01.38]     "+label(RED)+" [FAIL]"
    for i,c in enumerate(CASES):
        e,p=c
        tid=str(uuid.UUID(int=i+1)); xid=str(uuid.UUID(int=i+101)); lid=str(uuid.UUID(int=500))
        n=label(c)
        d=ET.SubElement(dd,tag("UnitTest"),name=n,storage=assembly.lower(),id=tid)
        ET.SubElement(d,tag("Execution"),id=xid)
        ET.SubElement(d,tag("TestMethod"),codeBase=assembly,adapterTypeName=ADAPTER,
            className=CLASS,name=METHOD)
        ET.SubElement(ee,tag("TestEntry"),testId=tid,executionId=xid,testListId=lid)
        r=ET.SubElement(rr,tag("UnitTestResult"),testName=n,testId=tid,executionId=xid,
            testListId=lid,relativeResultsDirectory=xid,testType=TYPE,
            outcome="Failed" if c==RED else "Passed",duration="00:00:00.0100000")
        o=ET.SubElement(r,tag("Output"))
        tick=7 if p else 0; one,two=(0,1) if p else (1,0)
        def rec(history, a,b,run):
            return ("Receipt { Slot = 123, Key = 17, History = %d, Tick = %d, One = %d, "
                 "Two = %d, Lift = 2, RunningAtPoke = %s, RunningAfter = %s }"
                 %(history,tick,a,b,run,run))
        clock=("TL995_CLOCK exit=%d poke=%s loose="%c +rec(100,one,two,False)+
             " packed="+(rec(101,1,0,True) if c==RED else rec(100,one,two,False)))
        ET.SubElement(o,tag("StdOut")).text=clock
        if c==RED:
            err=ET.SubElement(o,tag("ErrorInfo"))
            ET.SubElement(err,tag("Message")).text=clock.replace("TL995_CLOCK ","TL995_UNCROSSED_LAP ",1)
            ET.SubElement(err,tag("StackTrace")).text="   at "+FQN+"(Int32 exit, Boolean poke) in "+fixture+":line 40"
    raw=ET.tostring(rl)
    def run(x): return parse(x,assembly,runtime,fixture)
    need(run(raw)["status"]=="STOCK_RED_MATCHED","synthetic positive rejected")
    # Reverse discovery and execution order; semantic result must still be the ordered original census.
    alt=ET.fromstring(raw); box=get_one(alt,"Results"); box[:]=list(reversed(list(box)))
    need([x["testName"] for x in run(ET.tostring(alt))["cases"]]==[label(c) for c in CASES],
         "order normalization failed")
    rejects=0
    def bad(why,mut):
        nonlocal rejects
        a=ET.fromstring(raw); mut(a)
        try: run(ET.tostring(a))
        except (Hold,ET.ParseError,ValueError): rejects+=1
        else: raise Hold("synthetic false credit: "+why)
    def result(a,i): return get_one(a,"Results")[i]
    def output(a,i): return get_one(result(a,i),"Output")
    def error(a): return get_one(output(a,6),"ErrorInfo")
    def stdout(a,i): return get_one(output(a,i),"StdOut")
    def defn(a,i): return get_one(a,"TestDefinitions")[i]
    def method(a,i): return get_one(defn(a,i),"TestMethod")
    def count(a): return get_one(get_one(a,"ResultSummary"),"Counters")
    bad("missing row",lambda a:get_one(a,"Results").remove(result(a,0)))
    bad("duplicate row",lambda a:result(a,1).set("testId",result(a,0).get("testId")))
    bad("foreign execution",lambda a:result(a,1).set("executionId",str(uuid.UUID(int=999))))
    bad("wrong display",lambda a:result(a,1).set("testName",label(CASES[0])))
    bad("method spoof",lambda a:method(a,0).set("name","Wrong"))
    bad("class spoof",lambda a:method(a,0).set("className","Wrong"))
    bad("adapter spoof",lambda a:method(a,0).set("adapterTypeName","executor://other/"))
    bad("old codeBase",lambda a:method(a,0).set("codeBase","/old/"+REL_ASSEMBLY))
    bad("storage spoof",lambda a:defn(a,0).set("storage","/old/a.dll"))
    bad("missing entry",lambda a:get_one(a,"TestEntries").remove(get_one(a,"TestEntries")[0]))
    bad("foreign entry",lambda a:get_one(a,"TestEntries")[0].set("testListId",str(uuid.UUID(int=999))))
    bad("false skip",lambda a:count(a).set("notExecuted","1"))
    bad("run warning",lambda a:count(a).set("warning","1"))
    bad("extra summary",lambda a:ET.SubElement(a,tag("ResultSummary"),outcome="Failed"))
    bad("foreign Runtime",lambda a:setattr(get_one(get_one(get_one(a,"ResultSummary"),"Output"),"StdOut"),
        "text","[xUnit.net 00:00:00.00] "+BANNER+" (64-bit .NET 10.0.15)"))
    bad("wrong control outcome",lambda a:result(a,5).set("outcome","Failed"))
    bad("red unexpectedly passed",lambda a:result(a,6).set("outcome","Passed"))
    bad("missing clock",lambda a:setattr(stdout(a,6),"text",""))
    bad("duplicate clock",lambda a:setattr(stdout(a,6),"text",stdout(a,6).text+"\n"+stdout(a,6).text))
    bad("wrong parameter clock",lambda a:setattr(stdout(a,6),"text",stdout(a,6).text.replace("poke=True","poke=False")))
    bad("control actual false lap",lambda a:setattr(stdout(a,0),"text",stdout(a,0).text.replace("packed=Receipt { Slot = 123, Key = 17, History = 100, Tick = 7, One = 0, Two = 1","packed=Receipt { Slot = 123, Key = 17, History = 100, Tick = 7, One = 1, Two = 0")))
    bad("wrong red slot",lambda a:setattr(stdout(a,6),"text",stdout(a,6).text.replace("packed=Receipt { Slot = 123","packed=Receipt { Slot = 124")))
    bad("wrong red actual counts",lambda a:setattr(stdout(a,6),"text",stdout(a,6).text.replace("One = 1, Two = 0","One = 0, Two = 1")))
    bad("red lost stale run",lambda a:setattr(stdout(a,6),"text",stdout(a,6).text.replace("RunningAtPoke = True","RunningAtPoke = False")))
    bad("marker coincidence extra exception",lambda a:setattr(get_one(error(a),"Message"),"text","System.InvalidOperationException: "+get_one(error(a),"Message").text))
    bad("error receipt mismatch",lambda a:setattr(get_one(error(a),"Message"),"text",get_one(error(a),"Message").text.replace("History = 101","History = 102")))
    bad("wrong stack frame",lambda a:setattr(get_one(error(a),"StackTrace"),"text",get_one(error(a),"StackTrace").text.replace(":line 40",":line 36")))
    bad("other ErrorInfo",lambda a:ET.SubElement(output(a,0),tag("ErrorInfo")))
    bad("run-level error",lambda a:ET.SubElement(get_one(a,"ResultSummary"),tag("RunInfo"),outcome="Error"))
    def ri_box(a): return get_one(get_one(a,"ResultSummary"),"RunInfos")
    def ri(a): return get_one(ri_box(a),"RunInfo")
    bad("missing expected structured fail",lambda a:ri_box(a).remove(ri(a)))
    bad("duplicated structured fail",lambda a:ri_box(a).append(ET.fromstring(ET.tostring(ri(a)))))
    bad("foreign structured fail",lambda a:setattr(get_one(ri(a),"Text"),"text",get_one(ri(a),"Text").text.replace(label(RED),label(CASES[5]))))
    bad("wrong structured severity",lambda a:ri(a).set("outcome","Warning"))
    bad("structured marker coincidence",lambda a:setattr(get_one(ri(a),"Text"),"text","foreign failure: "+get_one(ri(a),"Text").text))
    return dict(status="SYNTHETIC_ONLY",positives=2,rejections=rejects)

def main():
    p=argparse.ArgumentParser()
    p.add_argument("--self-test",action="store_true")
    for key in ("trx","exit-file","assembly","assembly-sha256","runtime","fixture","pdb-fixture"):
        p.add_argument("--"+key)
    a=p.parse_args()
    if a.self_test:
        need(all(getattr(a,key.replace("-","_")) is None for key in
            ("trx","exit-file","assembly","assembly-sha256","runtime","fixture","pdb-fixture")),
            "self-test must be separate")
        print(json.dumps(synthetic(),sort_keys=True))
        return
    need(all(getattr(a,key) for key in ("trx","exit_file","assembly","assembly_sha256",
        "runtime","fixture","pdb_fixture")),"missing explicit inputs")
    f,asm,trx,exitfile=map(pathlib.Path,(a.fixture,a.assembly,a.trx,a.exit_file))
    need(str(f).endswith("/"+REL_FIXTURE) and str(asm)==str(f.parents[3]/REL_ASSEMBLY),
         "wrong exact stock fixture/test-host relationship")
    need(a.pdb_fixture in (str(f),"/_/"+REL_FIXTURE),"unexpected PDB fixture path")
    need(trx.name=="clock-stock.trx" and exitfile.name=="exit.txt" and trx.parent==exitfile.parent,
         "wrong new result pair")
    raw,th,ti=stable_read(trx,4_194_304)
    exitbytes,eh,ei=stable_read(exitfile,16)
    fixture,fh,fi=stable_read(f,5009)
    _,ah,ai=stable_read(asm,128*1024*1024,False)
    need(exitbytes in (b"1\n",b"1"),"expected real child exit1")
    need(len(fixture)==5009 and fh==FIXTURE_SHA and hashlib.sha1(
        b"blob "+str(len(fixture)).encode()+b"\0"+fixture).hexdigest()==FIXTURE_GIT,
        "wrong exact fixture bytes")
    need(ah==a.assembly_sha256,"fresh actual test assembly SHA mismatch")
    ids=(ti,ei,fi,ai)
    need(len({i[:2] for i in ids})==4,"input inode alias")
    result=parse(raw,str(asm),a.runtime,a.pdb_fixture)
    for path,cap,keep,old,ident in ((trx,4_194_304,True,th,ti),(exitfile,16,True,eh,ei),
         (f,5009,True,fh,fi),(asm,128*1024*1024,False,ah,ai)):
        _,after,now=stable_read(path,cap,keep)
        need(after==old and now==ident,"input changed after judgment")
    result.update(trxSHA256=th,exitFileSHA256=eh,fixtureSHA256=fh,fixtureGit=FIXTURE_GIT,
        assemblySHA256=ah,actualExit=1)
    print(json.dumps(result,sort_keys=True))

if __name__=="__main__":
    try: main()
    except (Hold, OSError, ET.ParseError, ValueError) as e:
        print(json.dumps({"status":"HOLD","reason":str(e)},sort_keys=True),file=sys.stderr)
        sys.exit(1)
