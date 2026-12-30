import hashlib
import base64
import json
import os
import re
import statistics
import subprocess
import shutil
import time
import sys
from pathlib import Path

ARMS = {
    "stock": "67985c9b6cc96f0f3194c1d8e2ace41979c6666a",
    "shared": "9f811cb855584bfdbedf39156e6b96f82f650c05",
    "cached": "3c888a41941a610f76901d22ff93d91fee4b786f",
}
SHAPES = {
    "dense32": (32, 32, 128),
    "dense256": (256, 256, 64),
    "dense1024": (1024, 1024, 32),
    "sparse1": (1024, 1, 32),
    "sparse2-adjacent": (1024, 2, 32),
    "sparse2-far": (1024, 2, 32),
}

def need(ok, message):
    if not ok:
        raise ValueError(message)

def integer(value):
    need(re.fullmatch(r"[0-9]+", value) is not None, "nonnegative integer required")
    return int(value)

def values(fields, keys):
    need(set(fields) == set(keys), "unexpected fields: " + str(fields))
    return {k: integer(v) for k, v in fields.items()}

def row(line):
    words = line.split(" ")
    need(all(words), "empty receipt token")
    fields = {}
    for word in words[1:]:
        key, value = word.split("=", 1)
        need(key and value and key not in fields, "invalid or duplicate field")
        fields[key] = value
    return words[0], fields

def parse(path, arm, rep, scratch):
    records = path.read_text(encoding="utf-8").splitlines()
    need(records and records[-1] == "COMPLETE" and records.count("COMPLETE") == 1,
         "incomplete receipt: " + str(path))
    cursor = iter(records[:-1])

    def next_fields(kind):
        actual, fields = row(next(cursor))
        need(actual == kind, "expected " + kind + ", got " + actual)
        return fields

    env = next_fields("ENV")
    for key, expected in {
        "arm": arm, "rep": str(rep), "resolver": ARMS[arm], "unity": "7000.0.0b2",
        "burst": "True", "safety": "False", "warm": "12", "jobDebugger": "False", "leaks": "Disabled",
    }.items():
        need(env.pop(key) == expected, "wrong environment: " + key)
    need(set(env) == {"workers", "frequency", "runtime64", "cpu64", "processors", "envProcessors", "architecture", "pointerBytes"}, "incomplete environment")
    freq = integer(env["frequency"])
    need(freq > 0 and integer(env["workers"]) >= 0 and integer(env["processors"]) > 0 and
         integer(env["envProcessors"]) > 0 and env["architecture"] == "X64" and env["pointerBytes"] == "8",
         "bad clock/job/CPU runtime environment")
    for name in ("runtime", "cpu"):
        env[name] = base64.b64decode(env.pop(name + "64"), validate=True).decode("utf-8")
        need(bool(env[name]), "runtime or CPU identity unavailable")
    assemblies = {}
    for kind, filename in (("product", "Tl.Unity.dll"), ("bench", "Tl.Unity.PickedRouteCost.dll")):
        fields = next_fields("ASSEMBLY")
        need(set(fields) == {"kind", "path64", "sha256"} and fields["kind"] == kind and
             re.fullmatch(r"[0-9a-f]{64}", fields["sha256"]) is not None, "loaded assembly identity unavailable")
        actual = base64.b64decode(fields["path64"], validate=True).decode("utf-8")
        expected = str(Path(scratch) / arm / "project" / "Library" / "ScriptAssemblies" / filename)
        need(actual == expected, "wrong loaded assembly path: " + kind)
        assemblies[kind] = {"path": actual, "sha256": fields["sha256"]}
    timings = {}
    for shape, (rows, changed, rounds) in SHAPES.items():
        fields = next_fields("TIME")
        need(fields.pop("shape") == shape, "wrong timing shape")
        digest = fields.pop("digest")
        need(re.fullmatch(r"[0-9A-F]{16}", digest) is not None, "bad digest")
        total = values(fields, ("rows", "changed", "rounds", "starts", "cpu_ns", "wall_ticks", "managed_bytes"))
        need((total["rows"], total["changed"], total["rounds"], total["starts"]) ==
             (rows, changed, rounds, changed * rounds), "workload mismatch")
        sums = dict(cpu_ns=0, wall_ticks=0, managed_bytes=0)
        for i in range(rounds):
            fields = next_fields("SAMPLE")
            need(fields.pop("shape") == shape and integer(fields.pop("i")) == i, "timing sample identity")
            sample = values(fields, sums)
            need(sample["cpu_ns"] > 0 and sample["wall_ticks"] > 0 and
                 sample["managed_bytes"] == 0, "invalid timing sample or managed allocation")
            for k in sums:
                sums[k] += sample[k]
        need(all(total[k] == v for k, v in sums.items()), "timing totals mismatch")
        timings[shape] = dict(digest=digest, starts=total["starts"],
                              cpu_ns_per_update=total["cpu_ns"] / rounds,
                              wall_ms_per_update=1000 * total["wall_ticks"] / (freq * rounds),
                              managed_bytes=total["managed_bytes"])

    marker = next_fields("MARKER")
    need(set(marker) == {"name", "unit", "data", "scope", "category", "flags"} and
         marker["name"] == "UnsafeUtility.Malloc" and marker["unit"] == "TimeNanoseconds" and
         marker["scope"] == "main-thread", "unknown allocation marker semantics")
    integer(marker["category"]); integer(marker["flags"])
    cal = values(next_fields("CAL"), ("zero", "one", "four"))
    need(cal["one"] > cal["zero"] and cal["four"] - cal["zero"] == 4 * (cal["one"] - cal["zero"]),
         "ordinary allocation count calibration failed")
    for shape, (_, _, rounds) in SHAPES.items():
        fields = next_fields("ALLOC")
        need(fields.pop("shape") == shape and fields.pop("digest") == timings[shape]["digest"],
             "allocation output differs")
        total = values(fields, ("rounds", "calls", "marker_ns", "pool_used_before",
                                "pool_used_after", "pool_reserved_before", "pool_reserved_after"))
        need(total["rounds"] == rounds, "allocation round mismatch")
        sums = dict(calls=0, marker_ns=0)
        for i in range(rounds):
            fields = next_fields("ASAMPLE")
            need(fields.pop("shape") == shape and integer(fields.pop("i")) == i, "allocation sample identity")
            sample = values(fields, sums)
            for k in sums:
                sums[k] += sample[k]
        need(all(total[k] == v for k, v in sums.items()), "allocation totals mismatch")
        need(all(total[k] > 0 for k in ("pool_used_before", "pool_used_after",
                                       "pool_reserved_before", "pool_reserved_after")),
             "invalid Unity allocator pool counter")
        timings[shape].update(marker_calls_per_update=total["calls"] / rounds,
                              marker_ns_per_update=total["marker_ns"] / rounds,
                              retained_pool_used_delta=total["pool_used_after"] - total["pool_used_before"],
                              retained_pool_reserved_delta=total["pool_reserved_after"] - total["pool_reserved_before"])
    need(next(cursor, None) is None, "excess receipt rows")
    return env, marker, cal, assemblies, timings

def package_lock(path, scratch, arm):
    raw = json.loads(path.read_text(encoding="utf-8"))
    dep = raw["dependencies"]["com.tl.unity"]
    version = dep["version"]
    need(dep["source"] == "local" and version.startswith("file:"), "com.tl.unity is not the pinned local package")
    relative = str(Path(scratch) / arm / "project" / "Packages")
    expected = str(Path(scratch) / arm / "unity" / "com.tl.unity")
    actual = os.path.normpath(os.path.join(relative, version[5:]))
    need(actual == expected, "wrong local package path")
    dep["version"] = "file:LOCAL_EXACT_ARM"
    return raw

def write_json(path, data):
    with path.open("x", encoding="utf-8") as file:
        json.dump(data, file, indent=2, sort_keys=True)
        file.write("\n")

def observe(scratch, checkout):
    floor = 8 * 1024**3
    def cpu():
        line = Path("/proc/stat").read_text(encoding="utf-8").splitlines()[0].split()
        need(line[0] == "cpu" and len(line) >= 9, "host CPU counters unavailable")
        n = [int(x) for x in line[1:9]]
        return sum(n), n[3]
    first = cpu()
    time.sleep(3)
    last = cpu()
    total = last[0] - first[0]
    idle = last[1] - first[1]
    need(total > 0 and 0 <= idle <= total, "host CPU counter delta invalid")
    processes = subprocess.check_output(["ps", "-eo", "stat=,comm="], text=True).splitlines()
    names = re.compile(r"^(Unity$|Unity Main Thre$|UnityAutoQuitte|UnityShaderComp|bee_backend|dotnet$|testhost|VBCSCompiler|MSBuild)", re.I)
    competing = sorted({row.split(None, 1)[1] for row in processes
                        if len(row.split(None, 1)) == 2 and not row.split(None, 1)[0].startswith("Z")
                        and names.match(row.split(None, 1)[1])})
    mem = dict((line.split(":", 1)[0], line.split(":", 1)[1].split()[0])
               for line in Path("/proc/meminfo").read_text(encoding="utf-8").splitlines())
    available = int(mem["MemAvailable"]) * 1024
    disks = {"scratch": shutil.disk_usage(scratch).free, "checkout": shutil.disk_usage(checkout).free}
    return {"sample_seconds": 3, "cpu_used_percent": 100 * (total - idle) / total,
            "memory_available": available, "disk_free": disks, "competing_names": competing,
            "maximum_cpu_used_percent": 5, "minimum_available_bytes": floor}

def resources_ok(sample):
    floor = 8 * 1024**3
    return (sample["memory_available"] >= floor and set(sample["disk_free"]) == {"scratch", "checkout"}
            and all(n >= floor for n in sample["disk_free"].values()))

def strict_quiet(sample):
    return (resources_ok(sample) and not sample["competing_names"] and
            0 <= sample["cpu_used_percent"] <= 5)

def quiet(scratch, checkout, output, phase, kind, window):
    need(phase in ("pre", "post") and kind in ("setup", "timed"), "invalid quiet observation phase")
    setup_post = phase == "post" and kind == "setup"
    need((6 <= window <= 120) if setup_post else window == 3, "invalid quiet observation window")
    required = 2 if setup_post else 1
    consecutive = 0
    start = time.monotonic()
    samples = Path(str(output) + ".samples.jsonl")
    count = 0
    final = None
    reason = "setup quiet observation deadline"
    qualified = False
    with samples.open("x", encoding="utf-8") as file:
        while count == 0 or (setup_post and time.monotonic() - start + 3 <= window):
            sample = observe(scratch, checkout)
            count += 1
            elapsed = time.monotonic() - start
            sample.update(phase=phase, kind=kind, index=count, elapsed_seconds=elapsed)
            file.write(json.dumps(sample, sort_keys=True) + "\n")
            file.flush()
            final = sample
            if not resources_ok(sample):
                reason = "insufficient memory or disk headroom"
                break
            consecutive = consecutive + 1 if strict_quiet(sample) else 0
            if consecutive >= required and (not setup_post or elapsed <= window):
                qualified = True
                reason = "strict quiet established"
                break
            if not setup_post:
                reason = "strict preflight or timed postflight was nonquiet"
                break
    need(final is not None, "missing quiet sample")
    receipt = dict(final, qualified=qualified, reason=reason, sample_count=count, required_consecutive=required,
                   window_seconds=window, samples_sha256=hashlib.sha256(samples.read_bytes()).hexdigest())
    write_json(output, receipt)
    need(qualified, reason + ": " + str(final["competing_names"]) + f", CPU {final['cpu_used_percent']:.2f}%")

def check_quiet_receipt(path, phase, kind):
    receipt = json.loads(path.read_text(encoding="utf-8"))
    samples_path = Path(str(path) + ".samples.jsonl")
    raw = samples_path.read_bytes()
    samples = [json.loads(line) for line in raw.splitlines()]
    setup_post = phase == "post" and kind == "setup"
    required = 2 if setup_post else 1
    window = receipt["window_seconds"]
    need((6 <= window <= 120) if setup_post else window == 3, "invalid recorded quiet observation window")
    need(receipt["qualified"] is True and receipt["reason"] == "strict quiet established" and
         receipt["required_consecutive"] == required and receipt["sample_count"] == len(samples) and
         required <= len(samples) <= (40 if setup_post else 1) and
         receipt["samples_sha256"] == hashlib.sha256(raw).hexdigest(), "host receipt failed")
    consecutive = 0
    last_elapsed = 0
    for i, sample in enumerate(samples, 1):
        elapsed = sample["elapsed_seconds"]
        need(sample["phase"] == phase and sample["kind"] == kind and sample["index"] == i and
             sample["sample_seconds"] == 3 and sample["maximum_cpu_used_percent"] == 5 and
             sample["minimum_available_bytes"] == 8 * 1024**3 and elapsed >= last_elapsed + 3 and
             resources_ok(sample), "host observation history failed")
        last_elapsed = elapsed
        consecutive = consecutive + 1 if strict_quiet(sample) else 0
        need(consecutive < required or i == len(samples), "quiet observation continued after strict barrier")
    need(consecutive == required and (not setup_post or last_elapsed <= window) and
         all(receipt.get(k) == v for k, v in samples[-1].items()), "strict quiet barrier not established")
    return samples_path

def digest_file(path, name):
    need(path.is_file() and not path.is_symlink(), "expected regular file: " + str(path))
    h = hashlib.new(name)
    if name == "sha1":
        h.update(b"blob " + str(path.stat().st_size).encode() + b"\0")
    with path.open("rb") as file:
        for chunk in iter(lambda: file.read(1024 * 1024), b""):
            h.update(chunk)
    return h.hexdigest()

COMPILED = {".cs", ".dll", ".asmdef", ".asmref", ".rsp", ".so", ".dylib", ".a", ".c", ".cpp", ".h", ".hpp", ".m", ".mm", ".shader", ".compute", ".cginc", ".hlsl"}

def reject_extra_compiled(root, directory, expected):
    for base, folders, files in os.walk(directory, followlinks=False):
        for folder in folders:
            need(not (Path(base) / folder).is_symlink(), "unexpected linked source directory")
        for name in files:
            path = Path(base) / name
            relative = str(path.relative_to(root))
            if path.suffix.lower() in COMPILED:
                need(relative in expected, "untracked compiled input: " + relative)

def tracked(tree, directory, resolver, blob, output):
    entries = {}
    for line in tree.read_text(encoding="utf-8").splitlines():
        left, path = line.split("\t", 1)
        mode, kind, expected = left.split(" ")
        need(mode == "100644" and kind == "blob" and path.startswith("unity/com.tl.unity/"), "unexpected tracked package entry")
        expected = blob if path == resolver else expected
        need(digest_file(directory / path, "sha1") == expected, "archived tracked source mismatch: " + path)
        entries[path] = expected
    need(len(entries) == 1041 and resolver in entries, "incomplete tracked package")
    reject_extra_compiled(directory, directory / "unity" / "com.tl.unity", entries)
    write_json(output, entries)

def helper(tree, directory, output):
    files = {"Bench.cs", "Tl.Unity.PickedRouteCost.asmdef"}
    entries = {}
    for line in tree.read_text(encoding="utf-8").splitlines():
        left, path = line.split("\t", 1)
        mode, kind, expected = left.split(" ")
        name = Path(path).name
        if name not in files:
            continue
        need(mode == "100644" and kind == "blob", "unexpected benchmark source entry")
        need(digest_file(directory / name, "sha1") == expected, "benchmark source mismatch: " + name)
        entries[name] = expected
    need(set(entries) == files, "incomplete benchmark source")
    reject_extra_compiled(directory, directory, entries)
    write_json(output, entries)

def packages(probe, output):
    lock = json.loads((probe / "Packages" / "packages-lock.json").read_text(encoding="utf-8"))
    cache = probe / "Library" / "PackageCache"
    needs = {"com.unity.entities", "com.unity.collections", "com.unity.burst", "com.unity.mathematics"}
    recorded = {}
    for name, dep in sorted(lock["dependencies"].items()):
        if dep["source"] != "registry":
            continue
        matching = list(cache.glob(name + "@*"))
        need(len(matching) == 1 and matching[0].is_dir(), "expected exact resolved registry package: " + name)
        package = matching[0]
        info = json.loads((package / "package.json").read_text(encoding="utf-8"))
        need(info["name"] == name and info["version"] == dep["version"], "resolved registry package version mismatch: " + name)
        file_hashes = {}
        for base, folders, files in os.walk(package, followlinks=False):
            for folder in folders:
                need(not (Path(base) / folder).is_symlink(), "unexpected linked package subdirectory")
            for f in files:
                path = Path(base) / f
                file_hashes[str(path.relative_to(package))] = digest_file(path, "sha256")
        need(bool(file_hashes), "empty resolved package: " + name)
        recorded[name] = {"version": dep["version"], "files": file_hashes}
    need(needs <= set(recorded), "missing relevant registry package bytes")
    write_json(output, recorded)

def stats(rows):
    return {"min": min(rows), "median": statistics.median(rows), "max": max(rows)}

def main(out):
    host = dict(line.split("=", 1) for line in
                (out / "host.txt").read_text(encoding="utf-8").splitlines()[:4])
    scratch = host["scratch"]
    receipts = {}
    files = {}
    packages = {}
    profiles = {}
    calibration = {}
    tracked = {}
    helpers = {}
    dep_bytes = {}
    warnings = {}
    loaded = {}
    for arm in ARMS:
        lock = out / arm / "packages-lock.json"
        packages[arm] = package_lock(lock, scratch, arm)
        for label, dest in (("tracked", tracked), ("helper", helpers), ("packages", dep_bytes)):
            before = out / arm / (label + "-before.json")
            after = out / arm / (label + "-after.json")
            need(before.read_bytes() == after.read_bytes(), "source/registry package bytes changed during measurement")
            dest[arm] = json.loads(before.read_text(encoding="utf-8"))
            for p in (before, after):
                files[str(p.relative_to(out))] = hashlib.sha256(p.read_bytes()).hexdigest()
        resolver = "unity/com.tl.unity/Tl.Unity/Library/TlRequestResolveSystem.cs"
        need(tracked[arm].pop(resolver) == ARMS[arm], "wrong resolver in tracked source receipt")
        files[str(lock.relative_to(out))] = hashlib.sha256(lock.read_bytes()).hexdigest()
        launch_logs = ["create.log", "import.log"] + ["run-%d-editor.log" % rep for rep in range(1, 6)]
        for log in launch_logs:
            for suffix, phase in ((".preflight.json", "pre"), (".postflight.json", "post")):
                q = out / arm / (log + suffix)
                kind = "timed" if log.startswith("run-") else "setup"
                samples_path = check_quiet_receipt(q, phase, kind)
                for raw in (q, samples_path):
                    files[str(raw.relative_to(out))] = hashlib.sha256(raw.read_bytes()).hexdigest()
            q = out / arm / (log + ".deadline.txt")
            files[str(q.relative_to(out))] = hashlib.sha256(q.read_bytes()).hexdigest()
        for rep in range(1, 6):
            path = out / arm / ("run-%d.txt" % rep)
            env, marker, cal, assemblies, measurements = parse(path, arm, rep, scratch)
            loaded[arm + "/" + str(rep)] = assemblies
            editor_log = out / arm / ("run-%d-editor.log" % rep)
            raw_log = editor_log.read_text(encoding="utf-8", errors="replace")
            type_count = raw_log.count("creates a type handle during OnUpdate")
            lookup_count = raw_log.count("creates a Lookup object")
            compiler_count = len(re.findall(r"(?:error|warning) (?:CS|BC)[0-9]+", raw_log, re.I))
            need(compiler_count == 0 and (arm != "cached" or type_count + lookup_count == 0), "unexpected final native/compile diagnostic")
            warnings[arm + "/" + str(rep)] = {"type_handle": type_count, "lookup": lookup_count, "compiler": compiler_count}
            files[str(editor_log.relative_to(out))] = hashlib.sha256(editor_log.read_bytes()).hexdigest()
            profiles[arm, rep] = (env, marker)
            receipts[arm, rep] = measurements
            calibration[arm + "/" + str(rep)] = cal
            files[str(path.relative_to(out))] = hashlib.sha256(path.read_bytes()).hexdigest()
    need(all(v == packages["stock"] for v in packages.values()), "resolved package graphs differ")
    for group in (tracked, helpers, dep_bytes):
        need(all(v == group["stock"] for v in group.values()), "one-variable source/package byte contract violated")
    order = (out / "order.txt").read_text(encoding="utf-8").splitlines()
    expected_order = []
    for rep, arms in enumerate(("stock shared cached", "shared cached stock", "cached stock shared",
                                 "stock cached shared", "cached shared stock"), 1):
        expected_order.extend(f"{rep} {arm}" for arm in arms.split())
    need(order == expected_order, "matched process rotation changed")
    need((out / "editor-before.sha256").read_bytes() == (out / "editor-after.sha256").read_bytes(),
         "installed editor bytes changed")
    for path in (out / "order.txt", out / "host.txt", out / "arms.txt", out / "tracked-package-tree.txt",
                 out / "own-source-tree.txt", out / "editor-before.sha256", out / "editor-after.sha256"):
        files[str(path.relative_to(out))] = hashlib.sha256(path.read_bytes()).hexdigest()
    need(all(v == profiles["stock", 1] for v in profiles.values()), "job, clock, runtime, CPU or marker environment differs")
    need(all(v == calibration["stock/1"] for v in calibration.values()), "incomparable native marker calibration")
    for arm in ARMS:
        need(all(loaded[arm + "/" + str(rep)] == loaded[arm + "/1"] for rep in range(1, 6)),
             "loaded assembly bytes differed between matched repetitions")
    need(len({loaded[arm + "/1"]["product"]["sha256"] for arm in ARMS}) == 3,
         "three exact resolver arms did not load distinct product assemblies")
    result = {
        "qualification": "Receipt completeness only; matched performance and actual native allocation scope need review.",
        "scope": "Thread CPU and wall for synchronous Pick plus CompleteAllTrackedJobs; managed current-thread bytes. Separate warmed main-thread UnsafeUtility.Malloc sample counts and marker duration, calibrated by zero/one/four allocations. Process Unity allocator pool before/after deltas are not per-call bytes or peak. Zero marker calls are allowed after successful calibration.",
        "shapes": {}, "calibration": calibration, "raw_sha256": files,
        "environment": dict(profiles["stock", 1][0], unity="7000.0.0b2", burst=True, burst_safety=False, job_debugger=False, leak_detection="Disabled"), "marker": profiles["stock", 1][1], "native_diagnostics": warnings, "loaded_assemblies": loaded,
    }
    metrics = ("cpu_ns_per_update", "wall_ms_per_update", "marker_calls_per_update",
               "marker_ns_per_update", "retained_pool_used_delta", "retained_pool_reserved_delta")
    for shape in SHAPES:
        expected = receipts["stock", 1][shape]["digest"]
        need(all(r[shape]["digest"] == expected and r[shape]["managed_bytes"] == 0
                 for r in receipts.values()), "ordinary output or managed bytes differ")
        group = {"digest": expected, "managed_bytes": 0, "arms": {}, "paired_ratios": {}}
        for arm in ARMS:
            samples = [receipts[arm, rep][shape] for rep in range(1, 6)]
            group["arms"][arm] = {k: stats([r[k] for r in samples]) for k in metrics}
        for against in ("stock", "shared"):
            group["paired_ratios"]["cached/" + against] = {
                k: stats([receipts["cached", rep][shape][k] / receipts[against, rep][shape][k]
                          for rep in range(1, 6)])
                for k in ("cpu_ns_per_update", "wall_ms_per_update")
            }
        result["shapes"][shape] = group
    with (out / "summary.json").open("x", encoding="utf-8") as file:
        json.dump(result, file, indent=2, sort_keys=True)
        file.write("\n")

if __name__ == "__main__":
    args = sys.argv[1:]
    if args[0] == "quiet":
        quiet(Path(args[1]), Path(args[2]), Path(args[3]), args[4], args[5], int(args[6]))
    elif args[0] == "tracked":
        tracked(Path(args[1]), Path(args[2]), args[3], args[4], Path(args[5]))
    elif args[0] == "helper":
        helper(Path(args[1]), Path(args[2]), Path(args[3]))
    elif args[0] == "packages":
        packages(Path(args[1]), Path(args[2]))
    else:
        main(Path(args[0]))
