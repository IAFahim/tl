#!/usr/bin/env python3
import base64
import collections
import copy
import hashlib
import json
import os
from pathlib import Path
import re
import shlex
import shutil
import subprocess
import sys
import uuid
import xml.etree.ElementTree as ET
import zipfile

MANIFEST_SHA = "9d1b385af2eba7b0cc66823d444f0c72bb49c65760363f8d0d36e89fe9c2d20b"
SOURCE = "https://api.nuget.org/v3/index.json"
EXECUTOR = "executor://xunit/vstestrunner3/netcore/"
ROLES = ("baseline", "fscheck", "runner", "both")
FUZ = "tests/Tl.Fuzz/Tl.Fuzz.csproj"
PLAIN = "tests/Tl.Gen.Plain.Tests/Tl.Gen.Plain.Tests.csproj"


def need(ok, reason):
    if not ok:
        raise ValueError(reason)


def sha(b):
    return hashlib.sha256(b).hexdigest()


def stable(obj):
    return json.dumps(obj, sort_keys=True, separators=(",", ":"), ensure_ascii=False).encode()


def digest(obj):
    return sha(stable(obj))


def gitblob(b):
    return hashlib.sha1(b"blob " + str(len(b)).encode() + b"\0" + b).hexdigest()


def regular(p):
    need(p.is_file() and not p.is_symlink() and p.resolve() == p, "nonregular/missing " + p.name)
    return p.read_bytes()


def canonical(p):
    p = Path(p)
    need(p.is_absolute() and p.is_dir() and not p.is_symlink() and p.resolve() == p, "noncanonical root")
    return p


def git(root, *args):
    return subprocess.check_output(["git", "--no-optional-locks", "-C", str(root), *args]).decode().strip()


def load_manifest(p):
    b = regular(Path(p))
    need(sha(b) == MANIFEST_SHA, "manifest bytes")
    m = json.loads(b)
    need(m["version"] == 1 and set(m["roles"]) == set(ROLES), "manifest identity")
    need(sum(v[1] for v in m["releaseTests"].values()) == 3089 and sum(m["checkedTests"].values()) == 849, "manifest census")
    return m


def admit(roots):
    for p in roots:
        need(shutil.disk_usage(p).free >= 8 * 1024**3, "disk below 8 GiB admission")
    a = re.search(r"(?m)^MemAvailable:\s+(\d+)\s+kB$", Path("/proc/meminfo").read_text())
    need(a and int(a[1]) >= 4718592, "memory below hosted admission")


def prepare(root, m, role):
    need(git(root, "rev-parse", "HEAD") == m["base"], "source HEAD")
    need(git(root, "rev-parse", "HEAD^{tree}") == m["baseTree"], "source base tree")
    need(git(root, "status", "--porcelain", "--untracked-files=all") == "", "source checkout dirty")
    need(git(root, "clean", "-ndx") == "", "source checkout stale ignored files")
    sub = root / m["submodule"]["path"]
    need(git(sub, "rev-parse", "HEAD") == m["submodule"]["commit"] and git(sub, "status", "--porcelain", "--untracked-files=all") == "", "submodule identity")
    need(not any(root.rglob("project.assets.json")) and not any(root.rglob("*.trx")), "stale assets/tests")
    for rel, h in {**m["pins"], **m["identitySourceLeaves"]}.items():
        need(gitblob(regular(root / rel)) == h, "source identity " + rel)
    for key, row in m["botDeltas"].items():
        p = root / row["path"]
        b = regular(p)
        need(gitblob(b) == row["old"], "original package project " + key)
        if key in m["roles"][role]["changes"]:
            before, after = row["before"].encode(), row["after"].encode()
            need(b.count(before) == 1, "single exact version edit")
            fixed = b.replace(before, after)
            need(gitblob(fixed) == row["new"], "exact bot leaf " + key)
            p.write_bytes(fixed)
            git(root, "add", "--", row["path"])
    source_check(root, m, role)


def source_check(root, m, role, trx_paths=()):
    need(git(root, "rev-parse", "HEAD") == m["base"] and git(root, "write-tree") == m["roles"][role]["tree"], "role tree changed")
    need(len(trx_paths) == len(set(trx_paths)), "duplicate owned result paths")
    allowed_parents = {str(Path(v[0]).parent / "TestResults") for v in m["releaseTests"].values()}
    for rel in trx_paths:
        p = Path(rel)
        need(not p.is_absolute() and ".." not in p.parts and p.suffix == ".trx" and str(p.parent) in allowed_parents, "invalid owned result path")
        regular(root / p)
    want = {b"M  " + m["botDeltas"][key]["path"].encode() for key in m["roles"][role]["changes"]}
    want.update(b"?? " + p.encode() for p in trx_paths)
    status = subprocess.check_output(["git", "--no-optional-locks", "-C", str(root), "status", "--porcelain=v1", "-z", "--untracked-files=all"])
    fields = status.split(b"\0")
    need(fields[-1] == b"" and len(fields) == len(want) + 1 and set(fields[:-1]) == want, "unexpected tracked/untracked file outside exact validated TestResults census")
    sub = root / m["submodule"]["path"]
    need(git(sub, "rev-parse", "HEAD") == m["submodule"]["commit"] and not git(sub, "status", "--porcelain", "--untracked-files=all"), "submodule drift")


def cmd(stage, argv, cwd, out, env, result, zero_build=False):
    admit((out, cwd))
    log = out / "logs" / (stage + ".log")
    result["stage"] = stage
    print("STAGE", stage, flush=True)
    with log.open("xb") as stream:
        proc = subprocess.run(argv, cwd=cwd, env=env, stdout=stream, stderr=subprocess.STDOUT, check=False)
    raw = regular(log)
    result["commands"][stage] = {"exit": proc.returncode, "bytes": len(raw), "sha256": sha(raw)}
    print(f"EXIT {stage} {proc.returncode} sha256={sha(raw)}", flush=True)
    if proc.returncode:
        # Public ordinary compiler/test diagnostics only, no environment dump.
        print("\n".join(raw.decode(errors="replace").splitlines()[-45:]), flush=True)
    need(proc.returncode == 0, "nonzero " + stage)
    if zero_build:
        text = raw.decode()
        for label in ("Warning", "Error"):
            n = re.findall(r"(?m)^\s*(\d+) " + label + r"\(s\)\s*$", text)
            need(n and all(v == "0" for v in n), "nonzero or missing compiler summary " + stage)
    admit((out, cwd))
    return raw


def compiler(raw, sdk, names, checked):
    text = raw.decode()
    csc = str(sdk / "sdk" / "10.0.405" / "Roslyn" / "bincore" / "csc")
    dotnet = str(sdk / "dotnet")
    rows = collections.defaultdict(list)
    for line in text.splitlines():
        if "/out:" not in line or "Roslyn/bincore/csc" not in line:
            continue
        args = shlex.split(line.strip())
        if args[:1] == [csc]:
            call = args[1:]
        elif args[:3] == [dotnet, "exec", csc + ".dll"]:
            call = args[3:]
        else:
            continue
        outs = [a[5:] for a in call if a.startswith("/out:")]
        if len(outs) != 1:
            continue
        name = Path(outs[0]).stem
        if name in names:
            rows[name].append(call)
    result = {}
    for name in names:
        need(len(rows[name]) == 1, "actual unique compiler invocation " + name)
        a = rows[name][0]
        definitions = [x[8:] for x in a if x.startswith("/define:")]
        need(len(definitions) == 1, "compiler define argument")
        flags = set(definitions[0].split(";"))
        need("RELEASE" in flags and "DEBUG" not in flags and ("TL_CHECKED" in flags) == checked and "/optimize+" in a, "Release/checked compiler flags " + name)
        if name == "Tl.Fuzz":
            need(any(x.startswith("/analyzer:") and "netstandard2.0" in x and x.endswith("Tl.Gen.CSharp.dll") for x in a), "Fuzz actual analyzer")
            need(any(x.startswith("/reference:") and "net10.0" in x and x.endswith("Tl.Gen.CSharp.dll") for x in a), "Fuzz actual generator reference")
            need(any(x.startswith("/reference:") and x.endswith("/FsCheck.dll") for x in a), "Fuzz actual FsCheck reference")
        if name == "Tl.Gen.Plain.Tests":
            need(any(x.startswith("/reference:dotnetgen=") and "netstandard2.0" in x and x.endswith("Tl.Gen.CSharp.dll") for x in a), "Plain actual aliased generator")
            for product in ("Tl.Gen.Plain.dll", "Tl.Gen.Unity.dll"):
                need(any(x.startswith("/reference:") and x.endswith(product) for x in a), "Plain actual " + product)
            need(any(x.replace("\\", "/").endswith("unity/com.tl.unity/Tl.Unity/TimelineTicks.cs") and not x.startswith(("/embed:", "/reference:", "/analyzer:")) for x in a), "Plain linked TimelineTicks")
        result[name] = {"defines": sorted(flags), "optimized": True, "checked": checked}
    return result


def normalize(value, replacements):
    if isinstance(value, str):
        for before, after in replacements:
            value = value.replace(before, after)
        return value
    if isinstance(value, list):
        return [normalize(x, replacements) for x in value]
    if isinstance(value, dict):
        out = {}
        for k, v in value.items():
            nk = normalize(k, replacements)
            need(nk not in out, "normalization collision")
            out[nk] = normalize(v, replacements)
        return out
    return value


def package_key(nodes, name, version):
    keys = [k for k in nodes if k.split("/")[0].casefold() == name.casefold()]
    need(len(keys) == 1 and keys[0].split("/")[-1] == version, "package version " + name)
    return keys[0]


def graphs(src, packages, sdk, out, m, role, checked=False):
    records, variations, content = {}, {}, {}
    replacements = sorted([(str(src), "$SOURCE"), (str(packages), "$NUGET"), (str(sdk), "$SDK"), (str(out), "$OUT")], key=lambda x: -len(x[0]))
    for p in sorted(src.rglob("project.assets.json")):
        b = regular(p)
        j = json.loads(b)
        restore = j["project"]["restore"]
        project = Path(restore["projectPath"])
        need(project.is_absolute() and project.resolve() == project and project.is_file(), "graph project source")
        rel = project.relative_to(src).as_posix()
        need(rel not in records and Path(restore["packagesPath"]).resolve() == packages, "duplicate graph or package folder")
        need(set(restore["sources"]) == {SOURCE} and len(j["packageFolders"]) == 1 and Path(next(iter(j["packageFolders"]))).resolve() == packages, "ordinary exact package source/folder")
        need(not j.get("logs"), "unexpected restore diagnostics")
        if rel in (FUZ, PLAIN):
            need(not checked and list(j["targets"]) == ["net10.0"], "selected test TFM")
            if rel == FUZ:
                chosen = {"FsCheck": m["roles"][role]["fscheck"], "FSharp.Core": "5.0.2", "xunit.runner.visualstudio": "4.0.2"}
                bump = "FsCheck"
            else:
                chosen = {"xunit.runner.visualstudio": m["roles"][role]["plainRunner"]}
                bump = "xunit.runner.visualstudio"
            nodes = j["targets"]["net10.0"]
            for name, version in chosen.items():
                k = package_key(nodes, name, version)
                lk = package_key(j["libraries"], name, version)
                need(k == lk and nodes[k]["type"] == "package" and j["libraries"][k]["type"] == "package", "actual package node")
                package = name.lower() + "/" + version
                h = j["libraries"][k]["sha512"]
                need(package not in content or content[package] == h, "same selected library hash")
                content[package] = h
                if name == "FsCheck":
                    need(nodes[k].get("dependencies") == {"FSharp.Core": "5.0.2"}, "FsCheck transitive contract")
                if name == "xunit.runner.visualstudio":
                    need(not nodes[k].get("dependencies") and "build/net8.0/xunit.runner.visualstudio.props" in nodes[k].get("build", {}), "adapter graph contract")
            version = chosen[bump]
            k = package_key(nodes, bump, version)
            dep = j["project"]["frameworks"]["net10.0"]["dependencies"][bump]
            need(dep["version"] == "[" + version + ", )", "exact direct requested dependency")
            direct = j["projectFileDependencyGroups"]["net10.0"]
            old = bump + " >= " + version
            need(direct.count(old) == 1, "exact restore dependency group")
            variations[rel] = {"version": version, "target": digest(nodes[k]), "library": digest(j["libraries"][k]), "direct": digest(dep)}
            del nodes[k]
            del j["libraries"][k]
            dep["version"] = "$BUMP"
            direct[direct.index(old)] = bump + " >= $BUMP"
        # Exact normalized assets including other target/package/project graph nodes.
        records[rel] = digest(normalize(j, replacements))
    required = set(m["requiredGraphs"] if not checked else [m["releaseTests"][n][0] for n in m["checkedTests"]])
    need(required <= set(records), "missing required restore graph")
    if not checked:
        need(set(variations) == {FUZ, PLAIN}, "both selected graphs")
    else:
        need(not variations and not content, "checked graph unexpectedly references bumped test projects")
    return {"normalized": records, "variationNodes": variations, "selectedContentHashes": content}


def package_proofs(src, packages, m, role, graph):
    fs = m["roles"][role]["fscheck"]
    xr = m["roles"][role]["plainRunner"]
    targets = {
        "fscheck/" + fs: ["Tl.Fuzz"],
        "fsharp.core/5.0.2": ["Tl.Fuzz"],
        "xunit.runner.visualstudio/4.0.2": ["Tl.Fuzz"] + (["Tl.Gen.Plain.Tests"] if xr == "4.0.2" else []),
    }
    if xr == "4.0.1":
        targets["xunit.runner.visualstudio/4.0.1"] = ["Tl.Gen.Plain.Tests"]
    result = {}
    for key, assemblies in targets.items():
        n, version = key.split("/")
        pin = m["packagePins"][key]
        d = packages / n / version
        f = d / (n + "." + version + ".nupkg")
        b = regular(f)
        need(len(b) == pin["bytes"] and sha(b) == pin["archive"], "exact package archive " + key)
        need(base64.b64encode(hashlib.sha512(b).digest()).decode() == pin["raw512"], "raw archive SHA512")
        need(regular(d / (f.name + ".sha512")).decode().strip() == pin["raw512"], "raw package hash sidecar")
        meta = json.loads(regular(d / ".nupkg.metadata"))
        ch = meta["contentHash"]
        need(meta["source"] == SOURCE and ch == graph["selectedContentHashes"][key] and (pin["contentHash"] is None or ch == pin["contentHash"]), "actual normalized package graph hash")
        with zipfile.ZipFile(f) as z:
            need(z.testzip() is None, "bad package archive CRC")
            member = z.read(pin["member"])
            need(sha(member) == pin["memberSHA"] and regular(d / pin["member"]) == member, "actual selected package member")
            if n == "xunit.runner.visualstudio":
                props = "build/net8.0/xunit.runner.visualstudio.props"
                need(regular(d / props) == z.read(props), "actual adapter copy props")
        for name in assemblies:
            project = src / m["releaseTests"][name][0]
            output = project.parent / "bin" / "Release" / "net10.0"
            need(regular(output / Path(pin["member"]).name) == member, "exact copied package member " + name)
        result[key] = {"archive": pin["archive"], "raw512": pin["raw512"], "contentHash": ch, "memberSHA": pin["memberSHA"], "copiedInto": assemblies}
    fdeps = json.loads(regular(src / "tests/Tl.Fuzz/bin/Release/net10.0/Tl.Fuzz.deps.json"))
    need("FsCheck/" + fs in fdeps["libraries"] and "FSharp.Core/5.0.2" in fdeps["libraries"], "actual runtime deps identity")
    return result


def uuid_ok(s):
    return isinstance(s, str) and uuid.UUID(s).int != 0


def parse_trx(b, assembly, expected_count, exact, banner=None):
    x = ET.fromstring(b)
    summary = x.find("{*}ResultSummary")
    need(summary is not None and summary.get("outcome") == "Completed", "actual test summary outcome")
    c = summary.find("{*}Counters")
    need(c is not None and all(int(c.get(k, "-1")) == expected_count for k in ("total", "executed", "passed")) and all(int(v) == 0 for k, v in c.attrib.items() if k not in ("total", "executed", "passed")), "actual test counters " + assembly.name)
    need(not x.findall(".//{*}RunInfo") and not summary.findall(".//{*}ErrorInfo"), "unexpected run-level diagnostic")
    rs = x.findall("./{*}Results/{*}UnitTestResult")
    ds = x.findall("./{*}TestDefinitions/{*}UnitTest")
    es = x.findall("./{*}TestEntries/{*}TestEntry")
    dm = {u.get("id"): u for u in ds}
    em = {(e.get("testId"), e.get("executionId")): e for e in es}
    need(len(rs) == len(ds) == len(es) == len(dm) == len(em) == expected_count, "complete TRX identity census")
    expect = {r[1]: (r[0], r[2], r[3]) for r in exact} if exact is not None else None
    ids, execs, names, rows = set(), set(), set(), []
    for r in rs:
        i, e, n = r.get("testId"), r.get("executionId"), r.get("testName")
        need(uuid_ok(i) and uuid_ok(e) and i not in ids and e not in execs and i in dm and (i, e) in em and r.get("outcome") == "Passed" and not r.findall(".//{*}ErrorInfo"), "unique passing execution")
        u, t, z = dm[i], dm[i].find("{*}TestMethod"), dm[i].find("{*}Execution")
        need(t is not None and z is not None and z.get("id") == e and u.get("name") == n and u.get("storage") == str(assembly).lower() and t.get("codeBase") == str(assembly) and t.get("adapterTypeName", "").lower() == EXECUTOR and em[(i, e)].get("testListId") == r.get("testListId"), "actual source/definition/entry/adapter binding")
        cls, method = t.get("className"), t.get("name")
        if expect is not None:
            need(n in expect and n not in names, "exact named test census")
            oldid, oldcls, oldmethod = expect[n]
            need((oldid is None or i == oldid) and (cls, method) == (oldcls, oldmethod), "historical test identity")
        ids.add(i)
        execs.add(e)
        names.add(n)
        rows.append([i, n, cls, method])
    if expect is not None:
        need(names == set(expect), "missing named tests")
    stdout = "\n".join(y.text or "" for y in summary.findall(".//{*}StdOut"))
    banners = re.findall(r"xUnit\.net VSTest Adapter v[^\r\n]+", stdout)
    need(len(banners) == 1 and "(64-bit .NET 10.0.16)" in banners[0], "actual adapter/runtime banner")
    if banner is not None:
        need(banners == [banner], "wrong exact selected adapter banner")
    need(uuid_ok(x.get("id")), "actual run UUID")
    return {"count": expected_count, "identitySHA": digest(sorted(rows)), "runId": x.get("id"), "trxSHA": sha(b), "adapter": banners[0], "assembly": str(assembly)}


def capture_targeted_trx(src, m, out):
    wanted = {"Tl.Fuzz": "fuzz.trx", "Tl.Gen.Plain.Tests": "plain.trx"}
    for path in sorted(src.rglob("*.trx")):
        try:
            b = regular(path)
            x = ET.fromstring(b)
            ds = x.findall("./{*}TestDefinitions/{*}UnitTest/{*}TestMethod")
            if not ds or not ds[0].get("codeBase"):
                continue
            assembly = Path(ds[0].get("codeBase"))
            name = assembly.stem
            if name not in wanted:
                continue
            expected = src / Path(m["releaseTests"][name][0]).parent / "bin/Release/net10.0" / (name + ".dll")
            if assembly != expected or path.parent != (src / m["releaseTests"][name][0]).parent / "TestResults":
                continue
            target = out / "public" / wanted[name]
            with target.open("xb") as f:
                f.write(b)
        except (OSError, ET.ParseError, ValueError):
            print("TARGET_TRX_CAPTURE_HOLD", path.name, flush=True)


def test_results(src, m, role, out, checked=False):
    want = m["checkedTests"] if checked else {k: v[1] for k, v in m["releaseTests"].items()}
    got = {}
    result_paths = []
    for path in sorted(src.rglob("*.trx")):
        b = regular(path)
        x = ET.fromstring(b)
        ds = x.findall("./{*}TestDefinitions/{*}UnitTest/{*}TestMethod")
        need(ds and ds[0].get("codeBase"), "missing test binary")
        name = Path(ds[0].get("codeBase")).stem
        need(name in want and name not in got, "unexpected/duplicate test image " + name)
        project = src / m["releaseTests"][name][0]
        need(path.parent == project.parent / "TestResults", "TRX is not in its own project's default TestResults")
        result_paths.append(path.relative_to(src).as_posix())
        assembly = project.parent / "bin" / "Release" / "net10.0" / (name + ".dll")
        binary = regular(assembly)
        exact = m["exactRows"].get(name)
        banner = None
        artifact = None
        if not checked and name == "Tl.Fuzz":
            banner = m["packagePins"]["xunit.runner.visualstudio/4.0.2"]["banner"]
            artifact = "fuzz.trx"
        if not checked and name == "Tl.Gen.Plain.Tests":
            banner = m["packagePins"]["xunit.runner.visualstudio/" + m["roles"][role]["plainRunner"]]["banner"]
            artifact = "plain.trx"
        if artifact:
            need(regular(out / "public" / artifact) == b, "target TRX custody")
        got[name] = {**parse_trx(b, assembly, want[name], exact, banner), "assemblySHA": sha(binary), "assemblyBytes": len(binary)}
    need(set(got) == set(want) and len(result_paths) == len(want), "full unfiltered test inventory")
    need(len({r["runId"] for r in got.values()}) == len(got), "duplicate actual test runs")
    print("TEST_CENSUS", "checked" if checked else "release", sum(r["count"] for r in got.values()), len(got), flush=True)
    return got, sorted(result_paths)


def carrier_proofs(src, m):
    common = {"Tl.Core.dll": "src/Tl.Core/bin/Release/net10.0/Tl.Core.dll",
              "Tl.Gen.Tlb.dll": "tools/Tl.Gen.Tlb/bin/Release/net10.0/Tl.Gen.Tlb.dll"}
    products = {
        "Tl.Fuzz": {**common, "Tl.Gen.CSharp.dll": "src/Tl.Gen.CSharp/bin/Release/net10.0/Tl.Gen.CSharp.dll"},
        "Tl.Gen.Plain.Tests": {**common, "Tl.Gen.CSharp.dll": "src/Tl.Gen.CSharp/bin/Release/netstandard2.0/Tl.Gen.CSharp.dll",
                              "Tl.Gen.Plain.dll": "unity/com.tl.unity/Tools~/Tl.Gen.Plain/bin/Release/netstandard2.0/Tl.Gen.Plain.dll",
                              "Tl.Gen.Unity.dll": "unity/com.tl.unity/Tools~/Tl.Gen.Unity/bin/Release/netstandard2.0/Tl.Gen.Unity.dll"}
    }
    result = {}
    for name, items in products.items():
        project = src / m["releaseTests"][name][0]
        output = project.parent / "bin/Release/net10.0"
        record = {}
        for dll, rel in items.items():
            source = regular(src / rel)
            copied = output / dll
            need(regular(copied) == source, "actual same built/copy carrier " + name + "/" + dll)
            record[dll] = {"source": rel, "copy": copied.relative_to(src).as_posix(), "sha256": sha(source)}
        for ext in (".dll", ".deps.json", ".runtimeconfig.json"):
            f = output / (name + ext)
            record[name + ext] = {"copy": f.relative_to(src).as_posix(), "sha256": sha(regular(f))}
        result[name] = record
    analyzer = "src/Tl.Gen.CSharp/bin/Release/netstandard2.0/Tl.Gen.CSharp.dll"
    result["FuzzAnalyzer"] = {"source": analyzer, "sha256": sha(regular(src / analyzer))}
    return result


def run(m, role, root, checked_root, out, sdk):
    need(role in ROLES, "role")
    root, checked_root, sdk = map(canonical, (root, checked_root, sdk))
    tmp = canonical(Path(os.environ["RUNNER_TEMP"]))
    out = Path(out)
    runid = os.environ["GITHUB_RUN_ID"]
    helper = os.environ["GITHUB_SHA"]
    need(os.environ.get("GITHUB_RUN_ATTEMPT") == "1" and re.fullmatch(r"[0-9]+", runid) and re.fullmatch(r"[0-9a-f]{40}", helper), "first push runtime identity")
    need(out.parent == tmp and out.name == "tl98485-" + runid + "-" + role and not out.exists() and not out.is_symlink(), "fresh role evidence")
    need(sdk.parent == tmp and sdk.name == "tl98485-sdk-" + role and Path(shutil.which("dotnet")).resolve() == sdk / "dotnet", "isolated SDK")
    out.mkdir(mode=0o700)
    for n in ("public", "logs", "nuget", "cli", "http-cache"):
        (out / n).mkdir(mode=0o700)
    owner = {"role": role, "runId": runid, "attempt": "1", "helper": helper, "tree": m["roles"][role]["tree"]}
    (out / "owner.json").write_bytes(stable(owner))
    result = {**owner, "status": "HOLD", "stage": "source", "commands": {}, "base": m["base"]}
    packages = out / "nuget"
    env = {**os.environ, "DOTNET_CLI_HOME": str(out / "cli"), "NUGET_PACKAGES": str(packages), "NUGET_HTTP_CACHE_PATH": str(out / "http-cache"), "DOTNET_ROOT": str(sdk)}
    dotnet = str(sdk / "dotnet")
    try:
        admit((out, root, checked_root))
        prepare(root, m, role)
        prepare(checked_root, m, role)
        actual_sdk = subprocess.check_output([dotnet, "--version"], cwd=root, env=env).decode().strip()
        sdk_list = subprocess.check_output([dotnet, "--list-sdks"], cwd=root, env=env).decode().splitlines()
        runtimes = subprocess.check_output([dotnet, "--list-runtimes"], cwd=root, env=env).decode().splitlines()
        need(actual_sdk == m["sdk"] and sdk_list == [m["sdk"] + " [" + str(sdk / "sdk") + "]"] and [s for s in runtimes if s.startswith("Microsoft.NETCore.App ")] == ["Microsoft.NETCore.App " + m["runtime"] + " [" + str(sdk / "shared/Microsoft.NETCore.App") + "]"], "actual SDK/runtime")
        result["sdk"] = actual_sdk
        result["runtime"] = m["runtime"]
        compiler_files = ("dotnet", "sdk/10.0.405/Roslyn/bincore/csc", "sdk/10.0.405/Roslyn/bincore/csc.dll", "sdk/10.0.405/Roslyn/bincore/Microsoft.CodeAnalysis.dll", "sdk/10.0.405/Roslyn/bincore/Microsoft.CodeAnalysis.CSharp.dll")
        result["compilerSDK"] = {f: sha(regular(sdk / f)) for f in compiler_files}
        cmd("budget", ["python3", "benchmarks/source_budget.py"], root, out, env, result)
        cmd("collect", ["python3", "-m", "unittest", "discover", "-s", "benchmarks", "-p", "test_collect.py"], root, out, env, result)
        cmd("package-sync", ["bash", "tools/sync-unity.sh", "--check"], root, out, env, result)
        build = cmd("release-build", [dotnet, "build", "tl.slnx", "-c", "Release", "-m:1", "-p:NuGetAudit=false", "--verbosity", "normal"], root, out, env, result, True)
        result["releaseCompiler"] = compiler(build, sdk, ("Tl.Fuzz", "Tl.Gen.Plain.Tests"), False)
        result["releaseGraphs"] = graphs(root, packages, sdk, out, m, role)
        result["packageProofs"] = package_proofs(root, packages, m, role, result["releaseGraphs"])
        result["carriers"] = carrier_proofs(root, m)
        result["stage"] = "release-test"
        try:
            cmd("release-test", [dotnet, "test", "tl.slnx", "-c", "Release", "--no-build", "-p:NuGetAudit=false", "--logger", "trx"], root, out, env, result)
        finally:
            capture_targeted_trx(root, m, out)
        result["releaseTests"], result["releaseResultPaths"] = test_results(root, m, role, out)
        need(graphs(root, packages, sdk, out, m, role) == result["releaseGraphs"] and package_proofs(root, packages, m, role, result["releaseGraphs"]) == result["packageProofs"] and carrier_proofs(root, m) == result["carriers"], "post-test graph/package/carrier custody")
        source_check(root, m, role, result["releaseResultPaths"])
        runner = root / "samples/Runner"
        cmd("runner-library", [dotnet, "run", "--project", "../../tools/Tl.Bake", "-c", "Release", "--no-build", "--", "library", "timelines", "--assembly", "bin/Release/net10.0/Runner.dll", "--out", "game.tlib", "--ids", "Timelines.g.cs", "--namespace", "Runner"], runner, out, env, result)
        cmd("runner-build", [dotnet, "build", "samples/Runner/Runner.csproj", "-c", "Release", "-p:NuGetAudit=false"], root, out, env, result, True)
        cmd("runner-verify", [dotnet, "run", "--project", "samples/Runner", "-c", "Release", "--no-build", "--", "--verify"], root, out, env, result)
        source_check(root, m, role, result["releaseResultPaths"])
        need(graphs(root, packages, sdk, out, m, role) == result["releaseGraphs"], "post-Runner release graph custody")
        checked_compiler = {}
        for name in ("Tl.Core.Tests", "Tl.Params.Tests", "Tl.OnDemand.Tests", "Tl.Rewind.Tests"):
            raw = cmd("checked-" + name, [dotnet, "test", m["releaseTests"][name][0], "-c", "Release", "-p:TlChecked=true", "-p:NuGetAudit=false", "--logger", "trx", "--verbosity", "normal"], checked_root, out, env, result, True)
            checked_compiler.update(compiler(raw, sdk, (name,), True))
        result["checkedCompiler"] = checked_compiler
        result["checkedTests"], result["checkedResultPaths"] = test_results(checked_root, m, role, out, True)
        result["checkedGraphs"] = graphs(checked_root, packages, sdk, out, m, role, True)
        source_check(checked_root, m, role, result["checkedResultPaths"])
        source_check(root, m, role, result["releaseResultPaths"])
        need(test_results(root, m, role, out) == (result["releaseTests"], result["releaseResultPaths"]) and test_results(checked_root, m, role, out, True) == (result["checkedTests"], result["checkedResultPaths"]), "final exact raw TRX/test assembly custody")
        need(graphs(root, packages, sdk, out, m, role) == result["releaseGraphs"] and graphs(checked_root, packages, sdk, out, m, role, True) == result["checkedGraphs"], "final graph custody")
        need(package_proofs(root, packages, m, role, result["releaseGraphs"]) == result["packageProofs"] and carrier_proofs(root, m) == result["carriers"], "final selected package/carrier custody")
        need({f: sha(regular(sdk / f)) for f in compiler_files} == result["compilerSDK"], "actual compiler changed")
        result["status"] = "PASS"
        result["stage"] = "complete"
    except Exception as error:
        result["errorType"] = type(error).__name__
        result["error"] = str(error)[:1000]
        raise
    finally:
        p = out / "public/receipt.json"
        with p.open("xb") as f:
            f.write(stable(result) + b"\n")
        print("ROLE_RECEIPT", role, result["status"], result["stage"], sha(regular(p)), flush=True)


def seal(out, role):
    out = canonical(out)
    tmp = canonical(Path(os.environ["RUNNER_TEMP"]))
    need(out.parent == tmp and out.name == "tl98485-" + os.environ["GITHUB_RUN_ID"] + "-" + role, "owned receipt path")
    owner = json.loads(regular(out / "owner.json"))
    receipt = json.loads(regular(out / "public/receipt.json"))
    need(owner["role"] == role and owner["runId"] == os.environ["GITHUB_RUN_ID"] and owner["helper"] == os.environ["GITHUB_SHA"] and owner["attempt"] == "1" and all(receipt[k] == v for k, v in owner.items()), "receipt owner")
    public = canonical(out / "public")
    allowed = {"receipt.json", "fuzz.trx", "plain.trx"}
    need({p.name for p in public.iterdir()} <= allowed, "unexpected artifact path")
    for p in public.iterdir():
        regular(p)


def aggregate(m, root):
    root = canonical(root)
    runid = os.environ["GITHUB_RUN_ID"]
    helper = os.environ["GITHUB_SHA"]
    receipts = {}
    runs, raw = set(), set()
    for role in ROLES:
        d = root / ("tl98485-" + runid + "-" + role)
        if not d.is_dir():
            print("ROLE", role, "MISSING", flush=True)
            continue
        d = canonical(d)
        r = json.loads(regular(d / "receipt.json"))
        need(r["role"] == role and r["runId"] == runid and r["attempt"] == "1" and r["helper"] == helper and r["tree"] == m["roles"][role]["tree"] and r["base"] == m["base"], "actual role receipt identity")
        print("ROLE", role, r["status"], r["stage"], flush=True)
        receipts[role] = r
    need(set(receipts) == set(ROLES) and all(r["status"] == "PASS" and r["stage"] == "complete" for r in receipts.values()), "one or more roles missing or held")
    for role, r in receipts.items():
        d = canonical(root / ("tl98485-" + runid + "-" + role))
        need(r["sdk"] == m["sdk"] and r["runtime"] == m["runtime"], "matched runtime")
        need(set(r["releaseTests"]) == set(m["releaseTests"]) and set(r["checkedTests"]) == set(m["checkedTests"]), "all role tests")
        for field, names in (("releaseResultPaths", m["releaseTests"]), ("checkedResultPaths", m["checkedTests"])):
            actual_paths = [Path(p) for p in r[field]]
            parents = {str(Path(m["releaseTests"][name][0]).parent / "TestResults") for name in names}
            need(len(actual_paths) == len(parents) and len(set(actual_paths)) == len(parents) and set(str(p.parent) for p in actual_paths) == parents and all(not p.is_absolute() and ".." not in p.parts and p.suffix == ".trx" for p in actual_paths), "exact validated per-project result paths")
        for field, expected in (("releaseTests", {k: v[1] for k,v in m["releaseTests"].items()}), ("checkedTests", m["checkedTests"])):
            for name, item in r[field].items():
                need(item["count"] == expected[name] and uuid_ok(item["runId"]) and item["runId"] not in runs and item["trxSHA"] not in raw, "distinct actual role/test execution")
                runs.add(item["runId"])
                raw.add(item["trxSHA"])
        for name, filename, runner in (("Tl.Fuzz", "fuzz.trx", "4.0.2"), ("Tl.Gen.Plain.Tests", "plain.trx", m["roles"][role]["plainRunner"])):
            item = r["releaseTests"][name]
            assembly = Path(item["assembly"])
            need(assembly.is_absolute() and assembly.as_posix().endswith("/" + str(Path(m["releaseTests"][name][0]).parent / "bin/Release/net10.0" / (name + ".dll"))), "recorded actual assembly path")
            b = regular(d / filename)
            again = parse_trx(b, assembly, m["releaseTests"][name][1], m["exactRows"][name], m["packagePins"]["xunit.runner.visualstudio/" + runner]["banner"])
            need(again == {k: v for k,v in item.items() if k not in ("assemblySHA", "assemblyBytes")} and re.fullmatch(r"[0-9a-f]{64}", item["assemblySHA"]) and item["assemblyBytes"] > 0, "independent actual targeted TRX receipt")
    baseline = receipts["baseline"]
    versions = collections.defaultdict(list)
    packages = collections.defaultdict(list)
    for role, r in receipts.items():
        need(r["releaseGraphs"]["normalized"] == baseline["releaseGraphs"]["normalized"], "unexpected role restore graph drift " + role)
        need(r["checkedGraphs"]["normalized"] == baseline["checkedGraphs"]["normalized"], "unexpected checked restore graph drift " + role)
        need(r["compilerSDK"] == baseline["compilerSDK"] and r["releaseCompiler"] == baseline["releaseCompiler"] and r["checkedCompiler"] == baseline["checkedCompiler"], "compiler/configuration mismatch " + role)
        for field in ("releaseTests", "checkedTests"):
            need({n: t["identitySHA"] for n,t in r[field].items()} == {n: t["identitySHA"] for n,t in baseline[field].items()}, "actual discovery differs " + role)
        for rel, v in r["releaseGraphs"]["variationNodes"].items():
            versions[(rel, v["version"])].append(v)
        fs = m["roles"][role]["fscheck"]
        xr = m["roles"][role]["plainRunner"]
        expected_packages = {"fscheck/" + fs, "fsharp.core/5.0.2", "xunit.runner.visualstudio/4.0.2", "xunit.runner.visualstudio/" + xr}
        need(set(r["packageProofs"]) == expected_packages, "role exact package evidence")
        for key, proof in r["packageProofs"].items():
            pin = m["packagePins"][key]
            need(all(proof[k] == pin[k] for k in ("archive", "raw512", "memberSHA")) and (pin["contentHash"] is None or proof["contentHash"] == pin["contentHash"]), "package identity at aggregate")
            packages[key].append({k: v for k,v in proof.items() if k != "copiedInto"})
    need(set(versions) == {(FUZ, "3.6.0"), (FUZ, "3.6.1"), (PLAIN, "4.0.1"), (PLAIN, "4.0.2")}, "expected four graph variants")
    need(all(len(v) == 2 and all(x == v[0] for x in v) for v in versions.values()), "same-version package graph mismatch")
    need(set(packages) == set(m["packagePins"]) and all(all(x == v[0] for x in v) for v in packages.values()), "same-version package custody mismatch")
    print("PORTABLE_984_985_PASS four independent roles; 3089 ordinary + 849 checked each; exact Fuzz77/Plain54 identities and package/adapters; no native, ancillary AOT or bot ref action")


def main():
    mode = sys.argv[1]
    if mode == "run":
        _, _, manifest, role, root, checked_root, out, sdk = sys.argv
        run(load_manifest(manifest), role, root, checked_root, out, sdk)
    elif mode == "seal":
        _, _, out, role = sys.argv
        seal(out, role)
    elif mode == "aggregate":
        _, _, manifest, root = sys.argv
        aggregate(load_manifest(manifest), root)
    else:
        raise ValueError("unknown mode")


if __name__ == "__main__":
    main()
