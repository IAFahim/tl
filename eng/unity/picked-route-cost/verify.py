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
    "cached": "b89200e165ed048fda4bbd1984510e1ad2397479",
}
DIRECT_RESOLVED = {
    "com.unity.burst": ("2.0.0", "builtin"), "com.unity.collections": ("7.0.0", "builtin"),
    "com.unity.entities": ("7.0.0", "builtin"), "com.unity.entities.graphics": ("7.0.0", "builtin"),
    "com.unity.test-framework": ("1.9.0", "builtin"), "com.unity.test-framework.performance": ("7.0.0", "builtin"),
    "com.unity.sdk.linux-x86_64": ("1.1.1", "registry"),
    "com.unity.toolchain.linux-x86_64-linux": ("1.1.1", "registry"),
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
    digest_file(path, "sha256")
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
    digest_file(path, "sha256")
    raw = json.loads(path.read_text(encoding="utf-8"))
    dep = raw["dependencies"]["com.tl.unity"]
    version = dep["version"]
    need(dep["source"] == "local" and dep["depth"] == 0 and version.startswith("file:"), "com.tl.unity is not the pinned direct local package")
    relative = str(Path(scratch) / arm / "project" / "Packages")
    expected = str(Path(scratch) / arm / "unity" / "com.tl.unity")
    actual = os.path.normpath(os.path.join(relative, version[5:]))
    need(actual == expected, "wrong local package path")
    validate_lock(raw["dependencies"])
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

def sample_gate(scratch, checkout, output, phase, kind):
    need(phase in ("pre", "post") and kind in ("setup", "timed"), "invalid host observation phase")
    sample = observe(scratch, checkout)
    strict = phase == "pre" or kind == "timed"
    sample.update(phase=phase, kind=kind, strict_required=strict, quiet=strict_quiet(sample))
    write_json(output, sample)
    need(resources_ok(sample), "insufficient memory or disk headroom")
    if strict:
        need(sample["quiet"], "strict host gate failed: " + str(sample["competing_names"]) +
             f", CPU {sample['cpu_used_percent']:.2f}%")
    return sample

def check_gate(path, phase, kind):
    sample = json.loads(path.read_text(encoding="utf-8"))
    strict = phase == "pre" or kind == "timed"
    need(sample["phase"] == phase and sample["kind"] == kind and sample["strict_required"] is strict and
         sample["sample_seconds"] == 3 and sample["maximum_cpu_used_percent"] == 5 and
         sample["minimum_available_bytes"] == 8 * 1024**3 and resources_ok(sample) and
         sample["quiet"] == strict_quiet(sample), "host receipt failed")
    need(not strict or sample["quiet"], "strict measured/preflight host gate was not quiet")
    return sample

def owned_directory(path):
    need(path.is_dir() and not path.is_symlink() and path.resolve(strict=True) == path and
         path.stat().st_uid == os.getuid(), "expected canonical owned directory: " + str(path))

def digest_file(path, name):
    need(path.is_file() and not path.is_symlink() and path.resolve(strict=True) == path,
         "expected canonical regular file: " + str(path))
    h = hashlib.new(name)
    if name == "sha1":
        h.update(b"blob " + str(path.stat().st_size).encode() + b"\0")
    with path.open("rb") as file:
        for chunk in iter(lambda: file.read(1024 * 1024), b""):
            h.update(chunk)
    return h.hexdigest()

COMPILED = {".cs", ".dll", ".asmdef", ".asmref", ".rsp", ".so", ".dylib", ".a", ".c", ".cpp", ".h", ".hpp", ".m", ".mm", ".shader", ".compute", ".cginc", ".hlsl"}

def reject_extra_compiled(root, directory, expected):
    owned_directory(root); owned_directory(directory)
    for base, folders, files in os.walk(directory, followlinks=False):
        owned_directory(Path(base))
        for folder in folders:
            owned_directory(Path(base) / folder)
        for name in files:
            path = Path(base) / name
            relative = str(path.relative_to(root))
            if path.suffix.lower() in COMPILED:
                need(relative in expected, "untracked compiled input: " + relative)

def tracked(tree, directory, resolver, blob, output):
    owned_directory(directory); owned_directory(directory / "unity" / "com.tl.unity")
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
    owned_directory(directory)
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

def validate_lock(deps):
    need(isinstance(deps, dict) and "com.tl.unity" in deps, "resolved TL lock is incomplete")
    for name, (version, source) in DIRECT_RESOLVED.items():
        dep = deps[name]
        need(dep["version"] == version and dep["source"] == source and dep["depth"] == 0,
             "unexpected actual b2 direct dependency identity: " + name)
    local = deps["com.tl.unity"]
    need(local["source"] == "local" and local["depth"] == 0, "unexpected actual local TL package identity")
    for name, dep in deps.items():
        need(name == "com.tl.unity" or re.fullmatch(r"com\.unity\.[a-z0-9._-]+", name) is not None,
             "unexpected resolved package name: " + name)
        need(name == "com.tl.unity" or dep["source"] in ("builtin", "registry"), "unexpected resolved package source: " + name)
        need(all(key in deps for key in dep.get("dependencies", {})), "resolved lock omits referenced dependency: " + name)

def packages(probe, output):
    owned_directory(probe)
    owned_directory(probe / "Packages")
    lock_path = probe / "Packages" / "packages-lock.json"
    digest_file(lock_path, "sha256")
    lock = json.loads(lock_path.read_text(encoding="utf-8"))
    validate_lock(lock["dependencies"])
    cache = probe / "Library" / "PackageCache"
    owned_directory(cache)
    recorded = {}
    for name, dep in sorted(lock["dependencies"].items()):
        if name == "com.tl.unity":
            continue
        matches = list(cache.glob(name + "@*"))
        bare = cache / name
        if bare.exists() or bare.is_symlink():
            matches.append(bare)
        need(len(matches) == 1, "expected one actual resolved package: " + name)
        package = matches[0]
        owned_directory(package)
        package_manifest = package / "package.json"
        digest_file(package_manifest, "sha256")
        info = json.loads(package_manifest.read_text(encoding="utf-8"))
        need(info["name"] == name and info["version"] == dep["version"], "resolved package version mismatch: " + name)
        file_hashes = {}
        for base, folders, files in os.walk(package, followlinks=False):
            owned_directory(Path(base))
            for folder in folders:
                owned_directory(Path(base) / folder)
            for f in files:
                path = Path(base) / f
                file_hashes[str(path.relative_to(package))] = digest_file(path, "sha256")
        need(bool(file_hashes), "empty resolved package: " + name)
        recorded[name] = {"version": dep["version"], "source": dep["source"], "files": file_hashes}
    need(set(recorded) == set(lock["dependencies"]) - {"com.tl.unity"}, "missing actual package bytes")
    write_json(output, recorded)

def stats(rows):
    return {"min": min(rows), "median": statistics.median(rows), "max": max(rows)}

def matrix_summary(out, scratch, receipts, phases):
    need(len(receipts) == len(phases) == 21, "incomplete job-boundary chain")
    expected_order = []
    for rep, arms in enumerate(("stock shared cached", "shared cached stock", "cached stock shared",
                                "stock cached shared", "cached shared stock"), 1):
        expected_order.extend(("measure", arm, rep) for arm in arms.split())
    need(phases[6:] == expected_order, "matched process rotation changed")
    files = {}
    for receipt in receipts:
        for relative, expected in receipt["raw_sha256"].items():
            location = Path(relative)
            need(not location.is_absolute() and ".." not in location.parts and relative not in files,
                 "duplicate or invalid phase-owned raw receipt")
            actual = digest_file(out / location, "sha256")
            need(actual == expected, "phase raw receipt bytes changed: " + relative)
            files[relative] = actual
    for index, (receipt, (phase, arm, rep)) in enumerate(zip(receipts, phases), 1):
        need(receipt["sequence"] == index and receipt["phase"] == phase and receipt["arm"] == arm and
             receipt["replicate"] == rep and receipt["status"] == "complete", "phase chain identity incomplete")
        kind = "timed" if phase == "measure" else "setup"
        log = ("run-%d-editor.log" % rep) if phase == "measure" else phase + ".log"
        for end in ("pre", "post"):
            check_gate(out / arm / (log + "." + end + "flight.json"), end, kind)
    measurements = {}
    profiles = {}
    calibrations = {}
    loaded = {}
    packages = {}
    tracked_sources = {}
    helpers = {}
    dep_bytes = {}
    warnings = {}
    for arm in ARMS:
        lock = out / arm / "packages-lock.json"
        packages[arm] = package_lock(lock, scratch, arm)
        for filename, dest in (("tracked-baseline.json", tracked_sources), ("helper-ready.json", helpers),
                               ("packages-ready.json", dep_bytes)):
            path = out / arm / filename
            dest[arm] = json.loads(path.read_text(encoding="utf-8"))
        resolver = "unity/com.tl.unity/Tl.Unity/Library/TlRequestResolveSystem.cs"
        need(tracked_sources[arm].pop(resolver) == ARMS[arm], "wrong tracked resolver")
        ready = json.loads((out / arm / "dll-ready.json").read_text(encoding="utf-8"))
        for rep in range(1, 6):
            path = out / arm / ("run-%d.txt" % rep)
            env, marker, cal, assemblies, parsed = parse(path, arm, rep, scratch)
            need(assemblies == ready, "loaded assembly differs from prepared import bytes")
            profiles[arm, rep] = env, marker
            loaded[arm + "/" + str(rep)] = assemblies
            calibrations[arm + "/" + str(rep)] = cal
            measurements[arm, rep] = parsed
            log = out / arm / ("run-%d-editor.log" % rep)
            text = log.read_text(encoding="utf-8", errors="replace")
            compiler_count = len(re.findall(r"(?:error|warning) (?:CS|BC)[0-9]+", text, re.I))
            type_count = text.count("creates a type handle during OnUpdate")
            lookup_count = text.count("creates a Lookup object")
            need(compiler_count == 0 and "[ScriptCompilation] Requested script compilation because:" not in text and
                 (arm != "cached" or type_count + lookup_count == 0), "unexpected compile/runtime diagnostic")
            warnings[arm + "/" + str(rep)] = dict(compiler=compiler_count, type_handle=type_count, lookup=lookup_count)
    need(all(v == packages["stock"] for v in packages.values()), "resolved package graphs differ")
    for group in (tracked_sources, helpers, dep_bytes):
        need(all(v == group["stock"] for v in group.values()), "one-variable source/package byte contract violated")
    need(all(v == profiles["stock", 1] for v in profiles.values()), "job, clock, runtime, CPU or marker environment differs")
    need(all(v == calibrations["stock/1"] for v in calibrations.values()), "incomparable native marker calibration")
    need(len({loaded[arm + "/1"]["product"]["sha256"] for arm in ARMS}) == 3,
         "three exact resolver arms did not load distinct product assemblies")
    result = {
        "qualification": "Receipt completeness only; matched performance and actual native allocation scope need review.",
        "scope": "Thread CPU and wall for synchronous Pick plus CompleteAllTrackedJobs; managed current-thread bytes. Separate warmed main-thread UnsafeUtility.Malloc sample counts and marker duration, calibrated by zero/one/four allocations. Process Unity allocator pool before/after deltas are not per-call bytes or peak. Zero marker calls are allowed after successful calibration.",
        "shapes": {}, "calibration": calibrations, "raw_sha256": files,
        "environment": dict(profiles["stock", 1][0], unity="7000.0.0b2", burst=True, burst_safety=False,
                            job_debugger=False, leak_detection="Disabled"),
        "marker": profiles["stock", 1][1], "native_diagnostics": warnings, "loaded_assemblies": loaded,
        "phase_count": len(receipts), "timed_processes": 15,
    }
    metrics = ("cpu_ns_per_update", "wall_ms_per_update", "marker_calls_per_update",
               "marker_ns_per_update", "retained_pool_used_delta", "retained_pool_reserved_delta")
    for shape in SHAPES:
        expected = measurements["stock", 1][shape]["digest"]
        need(all(r[shape]["digest"] == expected and r[shape]["managed_bytes"] == 0
                 for r in measurements.values()), "ordinary output or managed bytes differ")
        group = {"digest": expected, "managed_bytes": 0, "arms": {}, "paired_ratios": {}}
        for arm in ARMS:
            records = [measurements[arm, rep][shape] for rep in range(1, 6)]
            group["arms"][arm] = {k: stats([r[k] for r in records]) for k in metrics}
        for against in ("stock", "shared"):
            group["paired_ratios"]["cached/" + against] = {
                k: stats([measurements["cached", rep][shape][k] / measurements[against, rep][shape][k]
                          for rep in range(1, 6)]) for k in ("cpu_ns_per_update", "wall_ms_per_update")
            }
        result["shapes"][shape] = group
    return result
