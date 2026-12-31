import datetime
import hashlib
import json
import os
import re
import shutil
import subprocess
import sys
import time
import urllib.request
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]/"picked-route-cost"))
import verify as v
import receipt as cap

PRODUCT = "42ce6ecffc23f61229542f9f89cc61e82f81008c"
PRODUCT_TREE = "555a516fd1f8b7a0bdbae0d048439f8705e19331"
PREVIOUS = "b664b60eda0d3a449c8fa0518efb4d5d37c281e9"
PREVIOUS_TREE = "304c87d5ebd87eadcf1fc5ee5da34b13fd2c5283"
PINS = {
    "stock": ("bd5a20faed631d61b3dacaf4958e36b9a51280d2", "c29b3b7c98fd8381306a7cdfb88e906013281da3", v.ARMS["stock"]),
}
BRANCH = "refs/heads/ci/941-native-route-cost-capability"
RESOLVER = "unity/com.tl.unity/Tl.Unity/Library/TlRequestResolveSystem.cs"
EDITOR = Path("/home/i/Unity/Hub/Editor/7000.0.0b2/Editor/Unity")
REPO = Path(__file__).resolve().parents[3]
CACHE = Path("/home/i/.cache")
BENCH = "eng/unity/picked-route-capability/Bench.cs"
ASMDEF = "eng/unity/picked-route-capability/Tl.Unity.PickedRouteCost.asmdef"
VERIFY = "eng/unity/picked-route-cost/verify.py"
PATHS = sorted((".github/workflows/tl942-stock-allocator-capability.yml",
                ".github/workflows/tl942-stock-allocator-capability-phase.yml", BENCH, ASMDEF,
                "eng/unity/picked-route-capability/receipt.py", "eng/unity/picked-route-capability/phase.py"))
PHASES = [("create","stock",0),("import","stock",0),("capability","stock",1)]
ACTIVE_NS = 39 * 60 * 10**9
WALL_NS = 6 * 60 * 60 * 10**9
FINALIZATION_NS = 10**9
DEPS = {
    "com.unity.burst": "1.8.25", "com.unity.collections": "6.7.0", "com.unity.entities": "6.7.0",
    "com.unity.entities.graphics": "7.0.0", "com.unity.test-framework": "1.6.0",
    "com.unity.test-framework.performance": "6.7.0", "com.unity.sdk.linux-x86_64": "1.1.1",
    "com.unity.toolchain.linux-x86_64-linux": "1.1.1",
}

def boot_ns():
    return time.clock_gettime_ns(time.CLOCK_BOOTTIME)

def sha(path):
    return v.digest_file(path, "sha256")

def git(*args):
    return subprocess.check_output(["git", "-C", str(REPO), *args], text=True, timeout=30).strip()

def write_bytes(path, data):
    with path.open("xb") as file:
        file.write(data)

def exact_file_copy(source, target):
    expected = sha(source)
    v.need(not target.exists() and not target.is_symlink(), "unexpected existing owned receipt: " + str(target))
    target.parent.mkdir(parents=True, exist_ok=True)
    v.owned_directory(target.parent)
    shutil.copyfile(source, target)
    v.need(expected == sha(target), "receipt copy mismatch")

def owned_json(path):
    v.owned_directory(path.parent)
    v.need(path.is_file() and not path.is_symlink() and path.resolve(strict=True) == path and
           path.stat().st_uid == os.getuid(), "expected regular owned receipt: " + str(path))
    data = path.read_bytes()
    digest = hashlib.sha256(data).hexdigest()
    return json.loads(data), digest

def guard():
    e = os.environ
    v.need(e.get("GITHUB_EVENT_NAME") == "push" and e.get("GITHUB_REF") == BRANCH and
           e.get("GITHUB_REPOSITORY") == "IAFahim/tl" and e.get("GITHUB_REPOSITORY_ID") == "1359567809" and
           e.get("GITHUB_ACTOR") == e.get("GITHUB_TRIGGERING_ACTOR") == "IAFahim" and e.get("GITHUB_RUN_ATTEMPT") == "1",
           "unexpected stock-only allocator capability push")
    event = json.loads(Path(e["GITHUB_EVENT_PATH"]).read_text(encoding="utf-8"))
    v.need(event.get("created") is True and event.get("forced") is False and event.get("deleted") is False and
           event.get("before") == "0"*40 and event.get("after") == e["GITHUB_SHA"] and event.get("ref") == BRANCH and
           event.get("sender", {}).get("login") == "IAFahim" and event.get("repository", {}).get("id") == 1359567809,
           "wrong exact first nonforce capability push identity")
    v.need(git("rev-parse", "HEAD") == e["GITHUB_SHA"] and git("show", "-s", "--format=%P", "HEAD") == PREVIOUS and
           git("rev-parse", PREVIOUS+"^{tree}") == PREVIOUS_TREE and
           git("rev-parse", PRODUCT+"^{tree}") == PRODUCT_TREE and
           git("ls-remote", "--exit-code", "origin", BRANCH).split() == [e["GITHUB_SHA"], BRANCH],
           "wrong exact capability ancestry or live branch tip")
    for options in ((), ("--diff-filter=A",)):
        v.need(sorted(git("diff", "--no-renames", *options, "--name-only", PREVIOUS, "HEAD").splitlines()) == PATHS,
               "unexpected capability-only source paths")
    v.need(Path(v.__file__).resolve() == REPO/VERIFY and
           Path(cap.__file__).resolve() == REPO/"eng/unity/picked-route-capability/receipt.py" and
           git("hash-object", VERIFY) == "fc96c6d8ae0624bf32bbe9d0864436b9a0fb5799" and
           git("hash-object", ASMDEF) == "322fc2374a65eabe6742c8d6fa62e0e52f164a82",
           "previously reviewed verification or asmdef changed")
    run = e["GITHUB_RUN_ID"]
    v.need(re.fullmatch(r"[0-9]+", run) is not None, "invalid run id")
    sequence = int(e["TL_COST_SEQUENCE"])
    phase = (e["TL_COST_PHASE"], e["TL_COST_ARM"], int(e["TL_COST_REPLICATE"]))
    v.need(1 <= sequence <= len(PHASES) and phase == PHASES[sequence-1], "wrong ordered phase inputs")
    return run, e["GITHUB_SHA"], sequence, phase


def runner_check():
    e = os.environ
    v.need(e.get("TL_COST_RUNNER") == "tl-unity-local-linux" and e.get("RUNNER_OS") == "Linux" and
           e.get("RUNNER_ARCH") == "X64" and e.get("HOME") == "/home/i" and
           os.uname().sysname == "Linux" and os.uname().machine == "x86_64", "wrong licensed host")
    v.need(e.get("ACTIONS_RUNNER_HOOK_JOB_STARTED") == "/home/i/actions-runners/hooks/job-started.sh" and
           e.get("ACTIONS_RUNNER_HOOK_JOB_COMPLETED") == "/home/i/actions-runners/hooks/job-completed.sh" and
           os.access(EDITOR, os.X_OK), "inherited hooks or installed editor unavailable")

def host_identity(scratch):
    runner_check()
    e = os.environ
    v.owned_directory(scratch)
    st = scratch.stat()
    v.need(st.st_mode & 0o777 == 0o700, "run-owned cache permissions changed")
    fields = {}
    for line in Path("/proc/cpuinfo").read_text(encoding="utf-8").splitlines():
        if ":" in line:
            k, value = line.split(":", 1)
            k = k.strip()
            if k in ("vendor_id", "model name", "cpu family", "model", "stepping"):
                fields.setdefault(k, set()).add(value.strip())
    v.need(len(fields) == 5, "CPU identification unavailable")
    return {"runner": e["TL_COST_RUNNER"], "hostname": os.uname().nodename, "arch": os.uname().machine,
            "boot_sha256": hashlib.sha256(Path("/proc/sys/kernel/random/boot_id").read_bytes()).hexdigest(),
            "root": str(scratch), "root_dev": st.st_dev, "root_inode": st.st_ino, "root_uid": st.st_uid,
            "affinity": sorted(os.sched_getaffinity(0)), "cpu": {k: sorted(x) for k, x in fields.items()},
            "editor": str(EDITOR), "editor_sha256": sha(EDITOR),
            "job_started_hook": e["ACTIONS_RUNNER_HOOK_JOB_STARTED"], "job_completed_hook": e["ACTIONS_RUNNER_HOOK_JOB_COMPLETED"]}

def utc_ns(value):
    d = datetime.datetime.fromisoformat(value.replace("Z", "+00:00"))
    v.need(d.tzinfo is not None, "workflow timestamp missing timezone")
    return int(d.timestamp() * 10**9)

class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        return None

def workflow_receipt(run, head, token):
    v.need(bool(token) and re.fullmatch(r"[0-9]+", run) is not None, "missing scoped workflow metadata token or run id")
    req = urllib.request.Request("https://api.github.com/repos/IAFahim/tl/actions/runs/" + run,
                                 headers={"Accept": "application/vnd.github+json", "User-Agent": "TL942-validation",
                                          "Authorization": "Bearer " + token}, method="GET")
    with urllib.request.build_opener(NoRedirect()).open(req, timeout=15) as response:
        data = json.load(response)
    v.need(str(data["id"]) == run and data["head_sha"] == head and data["event"] == "push" and
           data["run_attempt"] == 1 and data["head_branch"] == BRANCH.removeprefix("refs/heads/") and
           data["repository"]["id"] == 1359567809, "workflow start receipt identity mismatch")
    created = utc_ns(data["created_at"])
    started = utc_ns(data["run_started_at"])
    now, anchor = time.time_ns(), boot_ns()
    v.need(created <= started <= now+10**9 and now-created < WALL_NS, "workflow wall budget unavailable or expired")
    return {"created_at": data["created_at"], "run_started_at": data["run_started_at"],
            "created_utc_ns": created, "anchor_boot_ns": anchor, "anchor_age_ns": max(0, now-created)}

class Budget:
    def __init__(self, active_start, previous_active, clock):
        self.active_start = active_start
        self.previous_active = previous_active
        self.clock = clock

    def active(self):
        return boot_ns() - self.active_start

    def wall(self):
        c = self.clock
        return max(time.time_ns() - c["created_utc_ns"], c["anchor_age_ns"] + boot_ns() - c["anchor_boot_ns"])

    def remaining(self):
        rem = min(ACTIVE_NS - self.previous_active - self.active(), WALL_NS - self.wall())
        v.need(rem > 0, "cumulative active or wall qualification deadline")
        return rem / 10**9

    def timeout(self, maximum, reserve):
        remaining = self.remaining()
        v.need(remaining > reserve + 1, "insufficient remaining qualification budget")
        return min(maximum, int(remaining-reserve))

def raw_files(root):
    v.owned_directory(root)
    files = {}
    for base, dirs, entries in os.walk(root, followlinks=False):
        v.owned_directory(Path(base))
        for name in dirs:
            v.owned_directory(Path(base)/name)
        for name in entries:
            p = Path(base)/name
            files[str(p.relative_to(root))] = sha(p)
    return files

def prior_chain(scratch, sequence, identity_sha):
    root = scratch/"receipts"
    v.owned_directory(root); v.owned_directory(scratch/"raw")
    expected = [f"{i:02}.json" for i in range(1, sequence)]
    v.need(sorted(p.name for p in root.iterdir()) == expected, "missing, extra or repeated phase receipt")
    records = []
    known = {}
    previous_hash, active, last_wall = None, 0, 0
    for i, name in enumerate(expected, 1):
        path = root/name
        record, record_hash = owned_json(path)
        phase, arm, rep = PHASES[i-1]
        v.need(record["sequence"] == i and record["phase"] == phase and record["arm"] == arm and
               record["replicate"] == rep and record["status"] == "complete" and record["identity_sha256"] == identity_sha and
               record["previous_sha256"] == previous_hash and record["previous_active_ns"] == active and
               isinstance(record["active_observed_before_finalization_ns"], int) and record["active_observed_before_finalization_ns"] > 0 and
               record["finalization_charge_ns"] == FINALIZATION_NS and
               record["active_ns"] == record["active_observed_before_finalization_ns"] + FINALIZATION_NS,
               "phase receipt chain mismatch")
        active += record["active_ns"]
        v.need(record["cumulative_active_ns"] == active and active < ACTIVE_NS and last_wall <= record["wall_ns"] < WALL_NS,
               "previous phase exceeded qualification budget")
        for path_name, h in record["raw_sha256"].items():
            v.need(path_name not in known and re.fullmatch(r"[0-9a-f]{64}", h) is not None,
                   "duplicate or invalid phase raw identity")
            known[path_name] = h
        records.append(record)
        last_wall = record["wall_ns"]
        previous_hash = record_hash
    v.need(raw_files(scratch/"raw") == known, "prior raw receipts changed or unverified files exist")
    return records, known, previous_hash, active

def init_sources(scratch, budget):
    raw = scratch/"raw"
    subprocess.run(["timeout", "--signal=TERM", "--kill-after=10s", str(budget.timeout(90, 15))+"s",
                    "git", "-C", str(REPO), "-c", "protocol.version=2", "fetch", "--no-tags", "--depth=1", "origin",
                    PINS["stock"][0]], check=True)
    rows = []
    for arm, (commit, tree, blob) in PINS.items():
        v.need(git("rev-parse", commit+"^{tree}") == tree and git("rev-parse", commit+":"+RESOLVER) == blob,
               "wrong exact resolver arm")
        rows.append(commit+" "+tree+" "+blob)
    write_bytes(raw/"arms.txt", ("\n".join(rows)+"\n").encode())
    write_bytes(raw/"tracked-package-tree.txt", (git("ls-tree", "-r", PRODUCT, "--", "unity/com.tl.unity")+"\n").encode())
    write_bytes(raw/"own-source-tree.txt", (git("ls-tree", "-r", "HEAD", "--", "eng/unity/picked-route-capability")+"\n").encode())
    archive = subprocess.check_output(["git", "-C", str(REPO), "archive", PRODUCT, "unity/com.tl.unity"], timeout=30)
    for arm, (commit, _, blob) in PINS.items():
        armroot = scratch/arm
        armroot.mkdir()
        (raw/arm).mkdir()
        subprocess.run(["tar", "-x", "-C", str(armroot)], input=archive, check=True, timeout=30)
        path = armroot/RESOLVER
        v.need(v.digest_file(path, "sha1") == v.ARMS["cached"], "archive resolver mismatch")
        path.write_bytes(subprocess.check_output(["git", "-C", str(REPO), "show", commit+":"+RESOLVER], timeout=30))
        v.tracked(raw/"tracked-package-tree.txt", armroot, RESOLVER, blob, raw/arm/"tracked-baseline.json")
        budget.remaining()

def project_state(probe):
    v.owned_directory(probe)
    for name in ("Library", "ProjectSettings", "Packages", "Assets"):
        v.owned_directory(probe/name)
    version = probe/"ProjectSettings"/"ProjectVersion.txt"
    version_sha = sha(version)
    v.need("m_EditorVersion: 7000.0.0b2" in version.read_text(encoding="utf-8"),
           "prepared Unity project/version missing or relocated")
    return {"path": str(probe), "project_version_sha256": version_sha}

def dlls(probe):
    v.owned_directory(probe/"Library"/"ScriptAssemblies")
    paths = {"product": "Tl.Unity.dll", "bench": "Tl.Unity.PickedRouteCost.dll"}
    return {kind: {"path": str(probe/"Library"/"ScriptAssemblies"/name),
                   "sha256": sha(probe/"Library"/"ScriptAssemblies"/name)} for kind, name in paths.items()}

def compare_source(scratch, arm, prefix):
    raw = scratch/"raw"
    v.owned_directory(raw/arm); v.owned_directory(scratch/arm)
    v.owned_directory(scratch/arm/"unity"/"com.tl.unity")
    path = raw/arm/(prefix+".tracked.json")
    v.tracked(raw/"tracked-package-tree.txt", scratch/arm, RESOLVER, v.ARMS[arm], path)
    v.need(sha(path) == sha(raw/arm/"tracked-baseline.json"), "tracked source bytes changed")

def compare_ready(scratch, arm, prefix):
    raw = scratch/"raw"
    armraw = raw/arm
    probe = scratch/arm/"project"
    v.need(project_state(probe) == owned_json(armraw/"create-state.json")[0], "prepared project identity changed")
    manifest = armraw/(prefix+".manifest.json")
    lock = armraw/(prefix+".lock.json")
    exact_file_copy(probe/"Packages"/"manifest.json", manifest)
    exact_file_copy(probe/"Packages"/"packages-lock.json", lock)
    v.need(sha(manifest) == sha(armraw/"manifest-ready.json"), "prepared package manifest changed")
    v.need(sha(lock) == sha(armraw/"packages-lock.json"), "resolved package lock changed")
    v.need(dlls(probe) == owned_json(armraw/"dll-ready.json")[0], "prepared assembly bytes changed")
    helper = armraw/(prefix+".helper.json")
    packages = armraw/(prefix+".packages.json")
    v.helper(raw/"own-source-tree.txt", probe/"Assets"/"RouteCost"/"Editor", helper)
    v.packages(probe, packages)
    v.need(sha(helper) == sha(armraw/"helper-ready.json") and
           sha(packages) == sha(armraw/"packages-ready.json"), "prepared fixture/registry bytes changed")

def editor_phase(scratch, arm, phase, rep, budget):
    raw = scratch/"raw"
    armraw = raw/arm
    probe = scratch/arm/"project"
    kind = "timed" if phase == "capability" else "setup"
    name = phase + ".log"
    log = armraw/name
    compare_source(scratch, arm, name+".before")
    if phase == "create":
        v.need(not probe.exists() and not probe.is_symlink(), "unexpected existing create project")
        args = ["-createProject", str(probe)]
    elif phase == "import":
        v.need(project_state(probe) == owned_json(armraw/"create-state.json")[0],
               "prepared create project missing or changed")
        v.need(not (probe/"Assets"/"RouteCost").exists() and not (probe/"Assets"/"RouteCost").is_symlink(),
               "unexpected existing fixture directory")
        args = ["-projectPath", str(probe)]
    else:
        compare_ready(scratch, arm, name+".before")
        args = ["-projectPath", str(probe), "-executeMethod", "RouteCostCapability.Bench.Run",
                "-routeCapabilityResolver", v.ARMS[arm], "-routeCapabilityOut", str(armraw/"capability.txt"),
                "-log-memory-performance-stats"]
    budget.remaining()
    v.sample_gate(scratch, REPO, armraw/(name+".preflight.json"), "pre", kind)
    if phase == "import":
        manifest = {"dependencies": {"com.tl.unity": "file:"+str(scratch/arm/"unity"/"com.tl.unity"), **DEPS}}
        sha(probe/"Packages"/"manifest.json")
        (probe/"Packages"/"manifest.json").write_text(json.dumps(manifest, indent=2)+"\n", encoding="utf-8")
        fixture = probe/"Assets"/"RouteCost"/"Editor"
        fixture.mkdir(parents=True)
        for rel in (BENCH, ASMDEF):
            exact_file_copy(REPO/rel, fixture/Path(rel).name)
    limit = budget.timeout(360, 35)
    v.write_json(armraw/(name+".deadline.json"), {"child_timeout_seconds": limit,
                 "active_before_ns": budget.previous_active+budget.active(), "wall_before_ns": budget.wall()})
    v.need(not log.exists() and not log.is_symlink(), "unexpected existing Editor log")
    command = ["timeout", "--signal=TERM", "--kill-after=30s", str(limit)+"s", str(EDITOR),
               "-batchmode", "-nographics", "-quit", *args, "-logFile", str(log)]
    v.write_json(armraw/(name+".command.json"), {"argv": command, "scope": phase, "timed": False})
    process = subprocess.run(command)
    v.write_json(armraw/(name+".exit.json"), {"returncode": process.returncode})
    if phase == "import":
        v.owned_directory(probe/"Packages")
        for source, receipt_name in (("packages-lock.json", "packages-lock.json"), ("manifest.json", "manifest-ready.json")):
            path = probe/"Packages"/source
            if path.is_file() and not path.is_symlink():
                exact_file_copy(path, armraw/receipt_name)
    v.need(process.returncode == 0 and log.is_file() and log.stat().st_size > 0, "Editor execution failed or timed out")
    budget.remaining()
    v.sample_gate(scratch, REPO, armraw/(name+".postflight.json"), "post", kind)
    text = log.read_text(encoding="utf-8", errors="replace")
    v.need(re.search(r"(?:error|warning) (?:CS|BC)[0-9]+", text, re.I) is None, "Compiler diagnostics")
    compare_source(scratch, arm, name+".after")
    if phase == "create":
        v.write_json(armraw/"create-state.json", project_state(probe))
    elif phase == "import":
        v.need(project_state(probe) == owned_json(armraw/"create-state.json")[0], "project changed during import")
        v.need(owned_json(armraw/"manifest-ready.json")[0] == manifest,
               "prepared manifest differs from exact requested dependency graph")
        sha(armraw/"packages-lock.json")
        v.package_lock(armraw/"packages-lock.json", str(scratch), arm)
        v.helper(raw/"own-source-tree.txt", probe/"Assets"/"RouteCost"/"Editor", armraw/"helper-ready.json")
        v.packages(probe, armraw/"packages-ready.json")
        v.write_json(armraw/"dll-ready.json", dlls(probe))
    else:
        v.need("[ScriptCompilation] Requested script compilation because:" not in text, "warm capability requested script compilation")
        compare_ready(scratch, arm, name+".after")
        result = cap.verify_capability(armraw/"capability.txt", log, str(scratch))
        v.need(result["loaded_assemblies"] == owned_json(armraw/"dll-ready.json")[0], "loaded assembly identity changed")
        v.write_json(armraw/"capability.json", result)
        v.need(result["report"]["documented_fields_present"], "documented allocator report unavailable/incomplete; raw capability evidence retained")
    budget.remaining()

def run():
    active_start = boot_ns()
    token = os.environ.pop("TL_COST_RUN_TOKEN", "")
    output = REPO/"artifacts"/"tl942-stock-capability-phase"
    output.mkdir(parents=True, exist_ok=False)
    scratch = None
    known = None
    budget = None
    sequence = None
    try:
        run_id, head, sequence, (phase, arm, rep) = guard()
        v.need(bool(token) == (sequence == 1), "workflow metadata token available only in first phase")
        runner_check()
        v.need(CACHE.is_dir() and not CACHE.is_symlink() and CACHE.resolve(strict=True) == CACHE,
               "established persistent cache directory unavailable")
        scratch = CACHE/("tl942-stock-capability-"+run_id+"-1")
        if sequence == 1:
            v.need(not scratch.exists() and not scratch.is_symlink(), "run-owned cache already exists")
            scratch.mkdir(mode=0o700)
            (scratch/"raw").mkdir()
            (scratch/"receipts").mkdir()
            identity = {"run_id": run_id, "attempt": 1, "head": head, "product": PRODUCT,
                        "host": host_identity(scratch), "clock": workflow_receipt(run_id, head, token)}
            token = ""
            v.write_json(scratch/"identity.json", identity)
        actual_host = host_identity(scratch)
        identity, identity_sha = owned_json(scratch/"identity.json")
        v.need(identity["run_id"] == run_id and identity["attempt"] == 1 and identity["head"] == head and
               identity["product"] == PRODUCT and identity["host"] == actual_host,
               "same-run, same-boot, same-host, same-cache identity failed")
        records, known, previous, active = prior_chain(scratch, sequence, identity_sha)
        budget = Budget(active_start, active, identity["clock"])
        budget.remaining()
        raw = scratch/"raw"
        if sequence == 1:
            v.need(shutil.disk_usage(scratch).free >= 12*1024**3, "initial owned workspace disk prerequisite")
            v.write_json(raw/"host.json", identity)
            init_sources(scratch, budget)
        editor_phase(scratch, arm, phase, rep, budget)
        now = raw_files(raw)
        v.need(all(now.get(k) == h for k, h in known.items()), "earlier immutable raw receipt changed")
        additions = {k: h for k, h in now.items() if k not in known}
        record = {"sequence": sequence, "phase": phase, "arm": arm, "replicate": rep,
                  "status": "complete", "identity_sha256": identity_sha, "previous_sha256": previous,
                  "previous_active_ns": active, "raw_sha256": additions}
        if sequence == len(PHASES):
            result, capability_sha = owned_json(raw/"stock"/"capability.json")
            v.need(result["method"] == "session-memory-capability-v1" and
                   result["performance_qualified"] is False and
                   result["across_process_physical_reproducibility_qualified"] is False and
                   additions.get("stock/capability.json") == capability_sha,
                   "unexpected capability qualification or immutable receipt")
            for phase_name, phase_arm, _ in PHASES:
                phase_kind = "timed" if phase_name == "capability" else "setup"
                for end in ("pre", "post"):
                    v.check_gate(raw/phase_arm/(phase_name+".log."+end+"flight.json"), end, phase_kind)
            result = {"method": result["method"], "capability_receipt_sha256": capability_sha,
                      "phase_count": len(PHASES), "stock_only": True, "timed_processes": 0,
                      "performance_qualified": False, "across_process_physical_reproducibility_qualified": False,
                      "report": result["report"], "within_process_map_reproducibility": result["within_process_map_reproducibility"],
                      "raw_sha256": dict(now)}
            result["charged_prior_and_active_before_artifact_preparation_seconds"] = (active+budget.active())/10**9
            result["wall_before_artifact_preparation_seconds"] = budget.wall()/10**9
            v.write_json(raw/"summary.json", result)
            additions["summary.json"] = sha(raw/"summary.json")
        for relative in additions:
            exact_file_copy(raw/relative, output/"raw"/relative)
        exact_file_copy(scratch/"identity.json", output/"identity.json")
        if sequence == len(PHASES):
            for i in range(1, sequence):
                filename = f"{i:02}.json"
                exact_file_copy(scratch/"receipts"/filename, output/"chain"/filename)
        v.need(budget.remaining() > FINALIZATION_NS/10**9, "insufficient final receipt budget")
        observed = budget.active()
        charged = observed + FINALIZATION_NS
        v.need(active+charged < ACTIVE_NS, "conservative finalization charge exceeds active cap")
        record.update(active_observed_before_finalization_ns=observed, finalization_charge_ns=FINALIZATION_NS,
                      active_ns=charged, cumulative_active_ns=active+charged, wall_ns=budget.wall())
        receipt = scratch/"receipts"/f"{sequence:02}.json"
        v.write_json(receipt, record)
        exact_file_copy(receipt, output/"phase-receipt.json")
        v.need(budget.active() <= charged, "actual receipt finalization exceeded charged reserve")
        budget.remaining()
    except Exception as err:
        copy_error = None
        if scratch is not None and known is not None:
            try:
                raw = scratch/"raw"
                if raw.is_dir():
                    for relative in raw_files(raw):
                        if relative not in known:
                            target = output/"raw"/relative
                            if not target.exists():
                                exact_file_copy(raw/relative, target)
            except Exception as copy_err:
                copy_error = str(copy_err)
        failure = {"sequence": sequence, "error": str(err), "partial_artifact_copy_error": copy_error,
                   "active_ns": boot_ns()-active_start, "performance_qualified": False}
        if budget is not None:
            failure.update(cumulative_active_ns=budget.previous_active+budget.active(), wall_ns=budget.wall())
        v.write_json(output/"failure.json", failure)
        raise

if __name__ == "__main__":
    run()
