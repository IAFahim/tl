#!/usr/bin/env python3
"""Read-only result judge for the exact public #959 disposable Linux packet.
No builds, test execution, source changes, or publication. A negative is credited
only when its actual test and expected assertion/dispatch failure are identified.
Build/process/root/graph custody is additionally required from the caller.
"""
import collections
import hashlib
import json
import re
import sys
import uuid
import xml.etree.ElementTree as ET
from pathlib import Path

SOURCE = {
  "diagnostics/Tl959/OrderA/CollisionSamples.cs": "3e3ccbe6754fbe3ef040cb70209c14b0eb35dbbdfe26158b3bb07c0eeb84f426",
  "diagnostics/Tl959/OrderA/Tl959.OrderA.csproj": "7c87922f70e4aedb8a9c528f576a7638a4c264a7dba33ff17c7dc3946462c854",
  "diagnostics/Tl959/OrderB/CollisionSamples.cs": "f8e4b574e4357e1decd68f0f3fe5cbeb581654a6ecac02a5db4e35f7c93fb863",
  "diagnostics/Tl959/OrderB/Tl959.OrderB.csproj": "9989ff4a94268ac9e41c6c743d82185a314b2bfc29fd2dd5a72ffe8d813ad333",
  "diagnostics/Tl959/Shared/ConsumerProofs.cs": "1ecc5ab5f2baff795841fe84230e82ef32a452161da6ace40f4f2b53e0a14b26",
  "diagnostics/Tl959/Shared/Glow.cs": "c3683d15e65cd2d08bbd83ad4fb482ba64c57ef4561cc54d9b69d01cbacd53c6",
  "diagnostics/Tl959/Shared/XunitDiagnostic.cs": "4a224a863511808127f53c0b9cb034d58c144ecf922830ddb4df32abf13aacda",
  "extensions/Tl.Testing.Tests/AmbiguousProofNameTests.cs": "9794cb3d4d5ece7e714a4faac205690a069917d3b611f7ac667c3d84d36a48ed"
}
PRODUCT = {"stock":"e0a1ebd2427e365ff8ae410ba494cf86eaf3287228b15a5c306b03cd2412c39d","fixed":"497a20347ff2d337de596854ec76f6cc910a61ba1d24bf2909502c0a3f8d446a"}
DYN = "Tl.Testing.Tests.AmbiguousProofNameTests"
DIRECT = "BothActualSamplesAreDiscoveredButNeitherGetsAmbiguousCredit"
DIRECT_CLASS = "AmbiguousConsumerDispatchTests"
METHOD = "AmbiguousLabelCannotDispatchEitherNamespace"
DYNAMIC_METHODS = ("AmbiguousOverloadsCannotDispatchEitherMethod",
    "RecordedAndDirectionalLabelsRemainDistinct",
    "TheSameUniqueLabelInSeparateAssembliesDispatchesLocally")
LABEL = "GlowClip in Samples.Replays"
UNIQUE = "GlowClip in ConsumerProofs.Shines"
COVER = "every clip has a proof"
KINDS = {"dynamic": ("extensions/Tl.Testing.Tests", "Tl.Testing.Tests"),
    "order-a": ("diagnostics/Tl959/OrderA", "Tl959.OrderA"),
    "order-b": ("diagnostics/Tl959/OrderB", "Tl959.OrderB")}
URI = "executor://xunit/vstestrunner3/netcore/"
BANNER = r"xUnit\.net VSTest Adapter v4\.0\.2\+d799250f0b \(64-bit \.NET (10\.0\.\d+)\)"

def need(ok, message):
    if not ok:
        raise ValueError(message)

def regular(p):
    need(p.is_absolute() and p.resolve(strict=True) == p and p.is_file() and not p.is_symlink(),
         "noncanonical or missing regular input: " + str(p))
    return p

def directory(p):
    need(p.is_absolute() and p.resolve(strict=True) == p and p.is_dir() and not p.is_symlink(),
         "noncanonical or missing root")
    return p

def raw(p, limit=16*1024*1024):
    p = regular(p)
    need(0 < p.stat().st_size <= limit, "empty or oversized raw input: " + str(p))
    data = p.read_bytes()
    need(0 < len(data) <= limit, "unstable raw size")
    return data

def sha(data):
    return hashlib.sha256(data).hexdigest()

def file_sha(p):
    h = hashlib.sha256()
    with regular(p).open("rb") as f:
        for b in iter(lambda: f.read(65536), b""):
            h.update(b)
    return h.hexdigest()

def sdk_info(path):
    text = raw(path).decode("utf-8")
    m = re.search(r"(?m)^\.NET SDK:\s*\n\s*Version:\s+(10\.0\.4\d\d)\s*$", text)
    need(m is not None and int(m[1].split(".")[-1]) >= 401, "selected SDK not 10.0.401 latestPatch")
    need(re.search(r"(?m)^\s*Architecture:\s+x64\s*$", text) is not None, "not actual x64 host")
    need(re.search(r"(?m)^\s*OS Platform:\s+Linux\s*$", text) is not None, "not Linux host")
    installed=set(re.findall(r"(?m)^\s*Microsoft\.NETCore\.App (10\.0\.\d+) \[", text))
    need(bool(installed), "actual installed .NET 10 runtimes absent")
    return m[1], installed

def gid(s):
    need(bool(s) and str(uuid.UUID(s)).lower() == s.lower(), "invalid VSTest GUID")
    return s.lower()

def one(parent, path):
    values = parent.findall(path)
    need(len(values) == 1, "expected one XML node: " + path)
    return values[0]

def whole_text(root, path):
    return "\n".join(x.text or "" for x in root.findall(path))

def number(s):
    need(re.fullmatch(r"0|[1-9][0-9]*", s) is not None, "invalid result count")
    return int(s)

def output_dir(root, kind):
    return root / KINDS[kind][0] / "bin/Release/net10.0"

def clean_build(path):
    text = raw(path).decode("utf-8")
    need(re.search(r"(?m)^Build succeeded\.\s*$", text) is not None
         and re.search(r"(?m)^\s*0 Warning\(s\)\s*$", text) is not None
         and re.search(r"(?m)^\s*0 Error\(s\)\s*$", text) is not None
         and not re.search(r"(?im)^.*\b(?:warning|error)\s+(?:CS|TLGEN|NU|MSB)\d+\b", text),
         "ordinary build success/zero diagnostics absent")
    return sha(text.encode())

def generated(root, evidence, kind):
    asm = KINDS[kind][1]
    ns = "Tl.Generated." + asm.replace(".", "_")
    p = root / KINDS[kind][0] / "obj/generated"
    directory(p)
    paths = list(p.rglob("Tl.EveryClipGoesBack.g.cs"))
    need(len(paths) == 1, "one actual generated proof source required")
    data = raw(paths[0])
    need(data == raw(evidence / ("generated-" + kind + ".cs")), "generated evidence differs")
    text = data.decode("utf-8-sig")
    # Match the actual emitter's whole class rather than substring credit.
    pattern = (r"\s*// <auto-generated/>\s*namespace " + re.escape(ns)
        + r"\s*\{\s*public sealed class EveryClipGoesBack\s*\{\s*"
        + r"public static global::System\.Collections\.Generic\.IEnumerable<object\[\]> Cases\s*=>\s*"
        + r"global::System\.Linq\.Enumerable\.Select\(global::Tl\.Testing\.GoesBack\.Cases\(typeof\(EveryClipGoesBack\)\.Assembly\), static one => new object\[\] \{ one \}\);\s*"
        + r"\[global::Xunit\.Theory, global::Xunit\.MemberData\(nameof\(Cases\)\)\]\s*"
        + r'public void Forward_and_back\(string clip\)\s*=>\s*global::Tl\.Testing\.GoesBack\.Prove\(typeof\(EveryClipGoesBack\)\.Assembly, clip(?:, "[A-Za-z0-9_.]+")*\);\s*\}\s*\}\s*')
    need(re.fullmatch(pattern, text) is not None, "actual generated xUnit Cases/Prove route differs")
    return sha(data)

def carrier_check(root, evidence, arm):
    for name, digest in SOURCE.items():
        need(file_sha(root / name) == digest, "exact public diagnostic input differs: " + name)
    for name in ("extensions/Tl.Testing/GoesBack.cs",
                 "unity/com.tl.unity/Tl.Unity.Testing/Rules/GoesBack.cs"):
        need(file_sha(root / name) == PRODUCT[arm], "product source or mirror differs")
    product = root / "extensions/Tl.Testing/bin/Release/net10.0/Tl.Testing.dll"
    paths = {str(product)}
    for kind, (_, asm) in KINDS.items():
        d = output_dir(root, kind)
        paths.update({str(d / (asm + ".dll")), str(d / "Tl.Testing.dll")})
    def ledger(p):
        rows = {}
        for l in raw(p).decode("utf-8").splitlines():
            m = re.fullmatch(r"([0-9a-f]{64})  (/.+)", l)
            need(m is not None and m[2] not in rows, "invalid or duplicate carrier hash row")
            rows[m[2]] = m[1]
        need(set(rows) == paths and all(file_sha(Path(k)) == v for k,v in rows.items()),
             "exact current seven carrier hashes differ")
        return rows
    before = ledger(evidence / "assembly-sha256.txt")
    after = ledger(evidence / "assembly-sha256-after.txt")
    need(before == after, "carrier changed through test processes")
    need(all(before[str(output_dir(root,k) / "Tl.Testing.dll")] == before[str(product)]
             for k in KINDS), "not same freshly built Testing product in all three hosts")
    return before[str(product)], before

def dynamic_case(cl, method, name):
    need(cl == DYN, "wrong ordinary test class")
    if method == METHOD:
        matches = [s for s in (False, True) if name == DYN + "." + METHOD + "(reverse: " + str(s) + ")"]
        need(len(matches) == 1, "wrong actual theory display name")
        return "namespace-" + str(matches[0]), 29
    need(method in DYNAMIC_METHODS and name == DYN + "." + method, "wrong actual Fact display name")
    return method, 70 if method == DYNAMIC_METHODS[0] else None

def frame(stack, method, leaf, line):
    return any(method in l and re.search(r"/" + re.escape(leaf) + r":line " + str(line) + r"(?:\s|$)", l)
               for l in stack.splitlines())

def direct_case(std, expected_assembly, arm, outcome, err, stack):
    lines = [l.strip() for l in std.splitlines()]
    r = [l for l in lines if l.startswith("PROOF_REFLECTION ")]
    t = [l for l in lines if l.startswith("PROOF_AMBIGUITY ")]
    need(len(r) == len(t) == 1, "actual direct reflection/counter output absent or duplicated")
    m = re.fullmatch(r"PROOF_REFLECTION assembly=" + re.escape(expected_assembly)
          + r" methods=DuplicateProof\.(Good|Bad)\.Samples \| DuplicateProof\.(Good|Bad)\.Samples", r[0])
    need(m is not None and m[1] != m[2], "actual assembly/two reflected samples differ")
    q = re.fullmatch(r"PROOF_AMBIGUITY label=" + re.escape(LABEL)
          + r" cases=(.+) error=(\S+) goodBefore=(\d+) goodAfter=(\d+) badBefore=(\d+) badAfter=(\d+)", t[0])
    need(q is not None, "exact actual labelled dispatch receipt absent")
    cases = q[1].split(" | ")
    need(cases[0] == COVER and collections.Counter(cases) == {COVER:1, UNIQUE:1, LABEL:1 if arm=="fixed" else 2},
         "actual duplicate/coverage/ordinary cases differ")
    error = q[2]
    gb, ga, bb, ba = map(int, q.groups()[2:])
    need(gb>0 and bb>0, "both real direct samples were not exercised")
    if arm == "fixed":
        need(outcome=="Passed" and error=="System.InvalidOperationException" and gb==ga and bb==ba,
             "fixed did not reject before either callback")
    else:
        need(outcome=="Failed" and "Assert.IsType" in err and "System.InvalidOperationException" in err
             and frame(stack, DIRECT, "XunitDiagnostic.cs", 31), "not the actual old direct IsType failure")
        if m[1]=="Good":
            need(error=="none" and ga>gb and bb==ba and re.search(r"(?i)\bnull\b",err) is not None,
                 "stock Good-first not genuine false credit")
        else:
            need(error=="Tl.Testing.DoesNotGoBackException" and ba>bb and gb==ga
                 and "Tl.Testing.DoesNotGoBackException" in err, "stock Bad-first not genuine wrong no-op")
    return dict(first=m[1], error=error, goodBefore=gb, goodAfter=ga, badBefore=bb, badAfter=ba, cases=cases)

def trx_bytes(data, where, kind, arm, rc, allowed_runtimes):
    need(b"<!DOCTYPE" not in data.upper() and b"<!ENTITY" not in data.upper(), "unexpected XML entity declaration")
    x = ET.fromstring(data)
    need(x.tag.endswith("}TestRun") or x.tag=="TestRun", "not a TRX TestRun")
    runid = gid(x.attrib["id"])
    sy = one(x, "{*}ResultSummary")
    c = one(sy, "{*}Counters").attrib
    result_node = one(x, "{*}Results")
    def_node = one(x, "{*}TestDefinitions")
    entry_node = one(x, "{*}TestEntries")
    rr = result_node.findall("{*}UnitTestResult")
    uu = def_node.findall("{*}UnitTest")
    ee = entry_node.findall("{*}TestEntry")
    definitions = {gid(v.attrib["id"]):v for v in uu}
    entries = {(gid(v.attrib["testId"]),gid(v.attrib["executionId"])) for v in ee}
    count = 5 if kind == "dynamic" else 4
    need(len(result_node)==len(def_node)==len(entry_node)==len(rr)==len(uu)==len(definitions)==len(ee)==len(entries)
         ==number(c["total"])==number(c["executed"])==count
         and len({gid(v.attrib["testId"]) for v in rr})==len({gid(v.attrib["executionId"]) for v in rr})==count,
         "not complete unique actual case census")
    runtime = set(re.findall(BANNER, whole_text(x, ".//{*}StdOut")))
    need(len(runtime)==1 and runtime <= allowed_runtimes, "actual adapter/runtime banner differs")
    runtime = next(iter(runtime))
    asm=KINDS[kind][1]
    pth=str(where/(asm+".dll"))
    gencl="Tl.Generated."+asm.replace(".","_")+".EveryClipGoesBack"
    out={};direct=None;bad=None
    for r in rr:
        z=r.attrib; tid=gid(z["testId"]); eid=gid(z["executionId"])
        t=definitions[tid]; m=one(t,"{*}TestMethod"); e=one(t,"{*}Execution")
        name=z["testName"]; cl=m.attrib["className"]; method=m.attrib["name"]; outcome=z["outcome"]
        need(m.attrib["codeBase"]==pth and t.attrib["storage"]==pth.lower()
             and m.attrib["adapterTypeName"].lower()==URI and gid(e.attrib["id"])==eid
             and (tid,eid) in entries and t.attrib["name"]==name, "actual test image/adapter/result IDs differ")
        need(outcome in ("Passed","Failed"), "skipped or unexecuted logical case")
        er=r.findall(".//{*}ErrorInfo/{*}Message"); st=r.findall(".//{*}ErrorInfo/{*}StackTrace")
        need(len(er)==len(st)==(1 if outcome=="Failed" else 0), "actual failure detail count differs")
        err=er[0].text or "" if er else ""; stack=st[0].text or "" if st else ""
        need(outcome=="Passed" or (bool(err) and bool(stack)), "empty expected failure evidence")
        std=whole_text(r, ".//{*}StdOut")
        if kind=="dynamic":
            key,line=dynamic_case(cl,method,name)
            red=arm=="stock" and line is not None
            need((outcome=="Failed")==red, "unexpected dynamic result")
            if red:
                need("Assert.Throws" in err and "System.InvalidOperationException" in err
                     and "System.ApplicationException" in err
                     and frame(stack, method, "AmbiguousProofNameTests.cs", line),
                     "not the exact old wrong-callback assertion at its dispatch line")
        elif cl==gencl:
            need(method=="Forward_and_back", "not actual generated proof method")
            labels=[label for label in (LABEL, UNIQUE, COVER) if name==gencl+'.Forward_and_back(clip: "'+label+'")']
            need(len(labels)==1, "actual generated proof label differs")
            key=labels[0]
            if key==LABEL:
                bad=(outcome,err,stack)
            else:
                need(outcome=="Passed", "ordinary/coverage generated proof failed")
        else:
            need(cl==DIRECT_CLASS and method==DIRECT and name==DIRECT_CLASS+"."+DIRECT,
                 "wrong explicit direct diagnostic")
            key="direct"
            direct=direct_case(std,asm,arm,outcome,err,stack)
        need(key not in out, "duplicate logical case")
        out[key]={"id":tid,"exec":eid,"name":name,"outcome":outcome,"error":err}
    if kind=="dynamic":
        need(set(out)==set(DYNAMIC_METHODS)|{"namespace-False","namespace-True"}, "wrong exact five dynamic rows")
    else:
        need(set(out)=={LABEL,UNIQUE,COVER,"direct"} and direct is not None and bad is not None,
             "wrong exact order project rows")
        outcome,err,stack=bad
        if arm=="fixed":
            need(outcome=="Failed" and "System.InvalidOperationException" in err
                 and "Sequence contains more than one matching element" in err
                 and "Tl.Testing.GoesBack.Prove" in stack and "Forward_and_back" in stack,
                 "not actual fail-clear generated ambiguity")
        elif direct["first"]=="Good":
            need(outcome=="Passed", "stock generated false green absent")
        else:
            need(outcome=="Failed" and "Tl.Testing.DoesNotGoBackException" in err and "Glow never changed" in err
                 and "Tl.Testing.GoesBack.Prove" in stack and "Forward_and_back" in stack,
                 "not actual generated no-op red")
    failed=sum(v["outcome"]=="Failed" for v in out.values())
    need(number(c["passed"])==count-failed and number(c["failed"])==failed
         and all(number(v)==0 for k,v in c.items() if k not in ("total","executed","passed","failed"))
         and sy.attrib["outcome"]==("Failed" if failed else "Completed") and rc==(1 if failed else 0),
         "incoherent raw counters/outcome/actual exit")
    reported=collections.Counter()
    for q in x.findall(".//{*}RunInfo"):
        msg=one(q,"{*}Text").text or ""
        m=re.fullmatch(r"\[xUnit\.net \d{2}:\d{2}:\d{2}\.\d{2}\] {5}(.+) \[FAIL\]",msg)
        need(q.attrib.get("outcome")=="Error" and m is not None, "unexpected run-level diagnostic")
        reported[m[1]]+=1
    need(reported==collections.Counter(v["name"] for v in out.values() if v["outcome"]=="Failed"),
         "run-level failed-row multiset differs")
    return {"runId":runid,"kind":kind,"arm":arm,"runtime":runtime,"passed":count-failed,"failed":failed,
            "actualExit":rc,"rows":out,"direct":direct,"trxSHA256":sha(data)}

def stdout_check(data, root, evidence, kind, verdict):
    text=data.decode("utf-8")
    asm=KINDS[kind][1]
    header="Test run for "+str(output_dir(root,kind)/(asm+".dll"))+" (.NETCoreApp,Version=v10.0)"
    result="Results File: "+str(evidence/(kind+".trx"))
    lines=text.splitlines()
    need(lines.count(header)==1 and lines.count(result)==1
         and lines.count("A total of 1 test files matched the specified pattern.")==1,
         "actual console image/result path or discovered test-file count differs")
    rows=re.findall(r"(?m)^(Passed!|Failed!)\s+- Failed:\s*(\d+), Passed:\s*(\d+), Skipped:\s*(\d+), Total:\s*(\d+), Duration: .+ - "+re.escape(asm)+r"\.dll \(net10\.0\)\s*$",text)
    want=("Failed!" if verdict["failed"] else "Passed!",str(verdict["failed"]),str(verdict["passed"]),"0",str(verdict["passed"]+verdict["failed"]))
    need(rows==[want], "actual console and TRX result tallies differ")

def judge(evidence, stock, fixed):
    for p in (evidence,stock,fixed): directory(p)
    need(len({evidence,stock,fixed})==3 and all(a not in b.parents for a in (evidence,stock,fixed) for b in (evidence,stock,fixed) if a!=b),
         "distinct evidence/source roots required")
    sdk,runtimes=sdk_info(evidence/"sdk.log")
    sdk2,runtimes2=sdk_info(evidence/"fixed-sdk.log")
    need(sdk==sdk2 and runtimes==runtimes2, "different actual selected SDK or available runtimes")
    allrows={};products={};carriers={};ledger={}
    for arm,root in (("stock",stock),("fixed",fixed)):
        e=directory(evidence/arm)
        expected_trx={k+".trx" for k in KINDS}
        need({p.name for p in e.glob("*.trx")}==expected_trx, "exact three TRX files required per arm")
        products[arm],carriers[arm]=carrier_check(root,e,arm)
        for kind in KINDS:
            key=arm+"/"+kind
            build=clean_build(e/("build-"+kind+".log"))
            proof=generated(root,e,kind) if kind!="dynamic" else None
            status=raw(e/(kind+".exit"),128).decode("ascii")
            need(re.fullmatch(r"[01]\n",status) is not None, "actual command status absent or unexpected")
            tr=raw(e/(kind+".trx"),8*1024*1024)
            stdout=raw(e/(kind+".stdout.log"),16*1024*1024)
            tv=trx_bytes(tr,output_dir(root,kind),kind,arm,int(status.strip()),runtimes)
            stdout_check(stdout,root,e,kind,tv)
            allrows[key]=tv
            ledger[key]={"trxSHA256":tv["trxSHA256"],"stdoutSHA256":sha(stdout),
                         "exitSHA256":sha(status.encode()),"buildSHA256":build,"generatedSHA256":proof}
    need(products["stock"]!=products["fixed"], "both arms used identical Testing binary")
    need(len({v["runtime"] for v in allrows.values()})==1 and len({v["runId"] for v in allrows.values()})==6
         and len({r["exec"] for v in allrows.values() for r in v["rows"].values()})==26,
         "not same runtime and six separate actual runs/26 executions")
    need(len({v["trxSHA256"] for v in allrows.values()})==6, "duplicate raw TRX")
    for kind in KINDS:
        a=allrows["stock/"+kind];b=allrows["fixed/"+kind]
        need(set(a["rows"])==set(b["rows"]) and all((v["id"],v["name"])==(b["rows"][k]["id"],b["rows"][k]["name"])
                 and v["exec"]!=b["rows"][k]["exec"] for k,v in a["rows"].items()), "different paired actual case identity")
        if kind!="dynamic":
            need(a["direct"]["first"]==b["direct"]["first"], "paired observed reflection order differs")
    need({allrows["stock/"+k]["direct"]["first"] for k in ("order-a","order-b")}=={"Good","Bad"},
         "no genuine contrasting observed reflection order")
    need(sum(v["passed"] for v in allrows.values())==18 and sum(v["failed"] for v in allrows.values())==8
         and allrows["stock/dynamic"]["passed"]==2 and allrows["fixed/dynamic"]["passed"]==5
         and all(allrows["fixed/"+k]["passed"]==3 for k in ("order-a","order-b"))
         and sorted(allrows["stock/"+k]["passed"] for k in ("order-a","order-b"))==[2,3],
         "complete expected 18 pass / 8 deliberate reds not established")
    # Re-read raw outcomes and carriers after all pair comparisons.
    for arm,root in (("stock",stock),("fixed",fixed)):
        e=evidence/arm
        p,c=carrier_check(root,e,arm)
        need(p==products[arm] and c==carriers[arm], "final carrier drift")
        for kind in KINDS:
            k=arm+"/"+kind; v=ledger[k]
            need(sha(raw(e/(kind+".trx"),8*1024*1024))==v["trxSHA256"]
                 and sha(raw(e/(kind+".stdout.log")))==v["stdoutSHA256"]
                 and sha(raw(e/(kind+".exit"),128))==v["exitSHA256"]
                 and clean_build(e/("build-"+kind+".log"))==v["buildSHA256"]
                 and (kind=="dynamic" or generated(root,e,kind)==v["generatedSHA256"]), "raw proof drift")
    return {"status":"EXACT_26_RESULT_CONTENT_MATCHED","sdk":sdk,"runtime":next(iter({v["runtime"] for v in allrows.values()})),
            "passed":18,"deliberateRed":8,"results":allrows,"products":products,"rawCustody":ledger,
            "requiresSeparateActualProcessSourceGraphCustody":True,"notFullSuiteOrNativeOrReleaseQualification":True}

def main():
    try:
        need(len(sys.argv)==4,"usage: judge.py EVIDENCE STOCK FIXED (absolute canonical paths)")
        result=judge(*map(Path,sys.argv[1:]))
        print(json.dumps(result,sort_keys=True))
        return 0
    except (ValueError, OSError, ET.ParseError, KeyError, TypeError, AttributeError, UnicodeError) as e:
        print(json.dumps({"status":"HOLD_INVALID_OR_UNMATCHED_RESULT","error":str(e)},sort_keys=True))
        return 1

if __name__=="__main__":
    sys.exit(main())
