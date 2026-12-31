import base64
import re
from pathlib import Path

import verify as v

MASK32=(1<<32)-1
MASK64=(1<<64)-1
FNV=14695981039346656037
SHAPES={
    "dense32":(32,32,128), "dense256":(256,256,64), "dense1024":(1024,1024,32),
    "sparse1":(1024,1,32), "sparse2-adjacent":(1024,2,32), "sparse2-far":(1024,2,32),
}

def fold(h, *values):
    for value in values:
        h=((h ^ (value & MASK32))*1099511628211)&MASK64
    return h

def preferred(oi, ov, key):
    return max(1,(oi*0xB492BF15+ov*0xD37220E3+key*0xE16BC89D+0x7AA07CD3)&MASK32)

def selected(shape, rows):
    if shape=="sparse1":
        return [0]
    if shape=="sparse2-adjacent":
        return [0,1]
    if shape=="sparse2-far":
        return [0,rows-1]
    return list(range(rows))

def expected(shape, rows, rounds, maps):
    use=selected(shape,rows)
    raw=canonical=FNV
    keys=[1]*rows
    for i in use:
        keys[i]+=12
    for r in range(rounds):
        canonical=fold(canonical,r)
        for i in use:
            canonical=fold(canonical,1,i,i,0,0)
            keys[i]+=1
        for i in use:
            ai,av,oi,ov=maps[i]
            raw=fold(raw,ai,av,oi,ov,keys[i],preferred(oi,ov,keys[i]))
            canonical=fold(canonical,2,i,i,1,1,0,1,keys[i],0,1,0)
        for i in range(rows):
            raw=fold(raw,1)
            canonical=fold(canonical,3,i,i,1,0,1,keys[i],1,1,1)
    return f"{raw:016X}",f"{canonical:016X}"

def int32(value):
    v.need(re.fullmatch(r"-?[0-9]+",value) is not None,"invalid physical Entity field")
    n=int(value)
    v.need(-(1<<31)<=n<(1<<31),"physical Entity field outside Int32")
    return n

def pool(fields):
    p=v.values(fields,("used","reserved","unused"))
    v.need(p["used"]>0 and p["reserved"]>0,"Unity allocator pool counters unavailable")
    return p

def parse(path,scratch):
    v.digest_file(path,"sha256")
    rows=path.read_text(encoding="utf-8").splitlines()
    v.need(rows and rows[-1]=="COMPLETE_CAPABILITY" and rows.count("COMPLETE_CAPABILITY")==1,
           "incomplete capability receipt")
    cursor=iter(rows[:-1])
    def take(kind):
        line=next(cursor,None)
        v.need(line is not None,"missing "+kind)
        actual,fields=v.row(line)
        v.need(actual==kind,"expected "+kind+", got "+actual)
        return fields
    env=take("ENV")
    for key,value in {"method":"session-memory-capability-v1","arm":"stock","resolver":v.ARMS["stock"],
                      "unity":"7000.0.0b2","burst":"True","safety":"False","jobDebugger":"False",
                      "leaks":"Disabled","warm":"12"}.items():
        v.need(env.pop(key)==value,"wrong capability environment: "+key)
    v.need(set(env)=={"workers","runtime64","cpu64","processors","envProcessors","architecture","pointerBytes"},
           "incomplete capability environment")
    v.need(v.integer(env["workers"])>=0 and v.integer(env["processors"])>0 and
           v.integer(env["envProcessors"])>0 and env["architecture"]=="X64" and env["pointerBytes"]=="8",
           "wrong runtime/worker architecture")
    for key in ("cpu","runtime"):
        env[key]=base64.b64decode(env.pop(key+"64"),validate=True).decode("utf-8")
        v.need(bool(env[key]),"missing actual "+key)
    loaded={}
    for kind,filename in (("product","Tl.Unity.dll"),("bench","Tl.Unity.PickedRouteCost.dll")):
        fields=take("ASSEMBLY")
        v.need(set(fields)=={"kind","path64","sha256"} and fields["kind"]==kind and
               re.fullmatch(r"[0-9a-f]{64}",fields["sha256"]) is not None,"loaded assembly receipt")
        actual=base64.b64decode(fields["path64"],validate=True).decode("utf-8")
        expected_path=str(Path(scratch)/"stock"/"project"/"Library"/"ScriptAssemblies"/filename)
        v.need(actual==expected_path,"unexpected loaded assembly path")
        loaded[kind]={"path":actual,"sha256":fields["sha256"]}
    startup=pool(take("SESSION"))
    passes={}
    for pass_index in (1,2):
        passes[pass_index]={}
        for shape,(count,changed,rounds) in SHAPES.items():
            fields=take("PROBE")
            v.need(v.integer(fields.pop("pass"))==pass_index and fields.pop("shape")==shape,
                   "wrong probe shape/pass")
            raw=fields.pop("raw"); canonical=fields.pop("canonical")
            totals=v.values(fields,("rows","changed","rounds","managed"))
            v.need((totals["rows"],totals["changed"],totals["rounds"],totals["managed"])==
                   (count,changed,rounds,0),"wrong workload or managed allocation")
            maps=[]; seen=set()
            for i in range(count):
                f=take("MAP")
                v.need(v.integer(f.pop("row"))==i and set(f)=={"ai","av","oi","ov","fi","fv","slot","set","timeline"},
                       "incomplete or unordered entity map")
                f={k:int32(val) for k,val in f.items()}
                a=(f["ai"],f["av"]); o=(f["oi"],f["ov"]); found=(f["fi"],f["fv"])
                v.need(a[0]>0 and o[0]>0 and a not in seen and o not in seen and a!=o and
                       found==a and (f["slot"],f["set"],f["timeline"])==(0,0,1),
                       "invalid duplicate or misbound entity map")
                seen.add(a); seen.add(o)
                maps.append((*a,*o))
            prediction=expected(shape,count,rounds,maps)
            v.need((raw,canonical)==prediction,"independent actual raw/canonical prediction mismatch")
            pools=[]
            for position in range(4):
                f=take("POOL")
                v.need(v.integer(f.pop("position"))==position,"unordered allocator pool checkpoint")
                pools.append(pool(f))
            passes[pass_index][shape]={"raw":raw,"canonical":canonical,"map":maps,"pools":pools,
                                       "managed":totals["managed"],"rounds":rounds}
    v.need(next(cursor,None) is None,"excess capability receipt lines")
    reproducibility={}
    for shape in SHAPES:
        a,b=passes[1][shape],passes[2][shape]
        v.need(a["canonical"]==b["canonical"],"actual canonical state changed between passes")
        same=a["map"]==b["map"]
        v.need(not same or a["raw"]==b["raw"],"same physical input changed raw output")
        reproducibility[shape]={"same_physical_map_in_this_process":same,"same_raw":a["raw"]==b["raw"],
                                "same_canonical":True}
    return {"environment":env,"loaded_assemblies":loaded,"startup_pool":startup,"passes":passes,
            "within_process_map_reproducibility":reproducibility}

def documented_report(text):
    lines=text.splitlines()
    headings=[]
    for i,line in enumerate(lines):
        m=re.search(r"\[(ALLOC_[^\]]+)\]",line)
        if m:
            headings.append((i,m.group(1)))
    blocks=[]
    for j,(i,name) in enumerate(headings):
        end=headings[j+1][0] if j+1<len(headings) else len(lines)
        body="\n".join(lines[i:end])
        blocks.append((name,i+1,end,body))
    def values(label,body):
        return re.findall(re.escape(label)+r"\s*:?\s*([0-9]+(?:[.,][0-9]+)?(?:\s*[KMGTP]?B)?)",body,re.I)
    def block(prefix,fields):
        matches=[b for b in blocks if b[0].startswith(prefix)]
        result=[]
        for name,start,end,body in matches:
            observed={f:values(f,body) for f in fields}
            result.append({"heading":name,"line":start,"end_line":end,"observed_value_strings":observed,
                           "complete_documented_fields":all(len(vals)==1 for vals in observed.values())})
        return result
    job=block("ALLOC_TEMP_JOB_4_FRAMES",("Initial Block Size","Used Block Count",
                                         "Overflow Count (too large)","Overflow Count (full)"))
    main=block("ALLOC_TEMP_MAIN",("Initial Block Size","Current Block Size","Peak Allocated Bytes","Overflow Count"))
    workers=block("ALLOC_TEMP_Job.Worker",("Initial Block Size","Current Block Size","Peak Allocated Bytes","Overflow Count"))
    tls=[{"heading":name,"line":start,"end_line":end} for name,start,end,body in blocks if name=="ALLOC_TEMP_TLS"]
    hist=[]
    for name,start,end,body in blocks:
        if name=="ALLOC_TEMP_MAIN" or name.startswith("ALLOC_TEMP_Job.Worker"):
            body_lines=body.splitlines()
            for j,line in enumerate(body_lines):
                if "Peak usage frame count" in line:
                    raw_lines=body_lines[j:j+8]
                    hist.append({"heading":name,"raw_lines":raw_lines,
                                 "displayed_frame_count":bool(re.search(r"[0-9]+\s+frames?", "\n".join(raw_lines),re.I))})
                    break
    complete=(len(job)==1 and len(main)==1 and len(tls)==1 and job[0]["complete_documented_fields"] and
              main[0]["complete_documented_fields"] and any(x["heading"]==main[0]["heading"] and x["displayed_frame_count"] for x in hist) and
              all(x["complete_documented_fields"] for x in workers))
    return {"job_temp":job,"tls_main":main,"tls_worker":workers,"tls":tls,"histogram_headings":hist,
            "documented_fields_present":complete,
            "metric_scope":"Unity Editor whole-session raw displayed values only; no native request-level peak, count or bytes."}

def verify_capability(receipt, log, scratch):
    parsed=parse(receipt,scratch)
    v.digest_file(log,"sha256")
    text=log.read_text(encoding="utf-8",errors="replace")
    v.need("Initialize engine version: 7000.0.0b2" in text and
           "Exiting batchmode successfully now!" in text and "Application will exit with return code 0" in text,
           "missing actual normal Editor exit")
    report=documented_report(text)
    report["worker_scope_complete"]=(int(parsed["environment"]["workers"])==0 or bool(report["tls_worker"]))
    report["documented_fields_present"]=(report["documented_fields_present"] and report["worker_scope_complete"])
    parsed["report"]=report
    parsed["method"]="session-memory-capability-v1"
    parsed["scope"]="One untimed exact stock Editor process, two ordinary fresh-world passes; capability only."
    parsed["performance_qualified"]=False
    parsed["native_request_peak_qualified"]=False
    parsed["across_process_physical_reproducibility_qualified"]=False
    return parsed
