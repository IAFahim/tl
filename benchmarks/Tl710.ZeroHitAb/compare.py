import argparse
import hashlib
import json
import math
import os
from pathlib import Path
import platform
import statistics
import subprocess
import sys
import tempfile

SDK = "10.0.403"
RUNTIME = "10.0.14"
FIXTURE = "tests/Tl.Systems.Tests/KindLibrary/game.tlib"
FIXTURE_BLOB = "6e595fa7aebc29c2974860699b99551be6e421aa"
FIXTURE_SHA256 = "dae99d5a4989994b3f937bc32b88c60f29c8e17260224721f32dd19e75d43c28"
PROPS_BLOB = "99af052cb95635dbe4278dff3ff31b8320199f21"
ARMS = {
    "baseline": ("1bff04d9c63e3a0c1bb08c796cfdb17d0945ee05", "23184049c0842cf5114c0a5a29a5307f35e49a74", "a0fcb23fe46b6d59ebf3e68f41b25763ce32d4e4"),
    "candidate": ("ef69eb727bfe2dcbda1ae1cb7b89559b9cf06780", "d715bd6da58ff38fa09850408da9474ebf57380a", "c08aaec1914eab8a65595b3fcb29680d020605d1"),
}
NEGATIVES = ["restore-no-op", "save-no-op", "digest-mismatch"]


def require(ok, message):
    if not ok:
        raise SystemExit(message)


def out(args, **kwargs):
    return subprocess.check_output(args, text=True, **kwargs).strip()


def sha256(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def source_receipt(root, expected):
    def git(*args):
        return out(["git", "-C", str(root), *args])

    rev, tree, core = (git("rev-parse", name) for name in ("HEAD", "HEAD^{tree}", "HEAD:src/Tl.Core"))
    require((rev, tree, core) == expected, f"Unexpected revision or source tree at {root}.")
    require(git("rev-parse", f"HEAD:{FIXTURE}") == FIXTURE_BLOB and sha256(root / FIXTURE) == FIXTURE_SHA256,
            f"Unexpected benchmark fixture at {root}.")
    require(git("rev-parse", "HEAD:Directory.Build.props") == PROPS_BLOB,
            f"Unexpected build properties at {root}.")
    require(not git("status", "--porcelain", "--untracked-files=all", "--",
                    "src/Tl.Core", "Directory.Build.props", "global.json", FIXTURE),
            f"Benchmark source checkout is dirty: {root}.")
    return {"revision": rev, "tree": tree, "coreTree": core}


def build(project, root, fixture, artifacts, cwd, env):
    subprocess.run(["dotnet", "build", str(project), "-c", "Release", "-m:1",
                    "-p:UseSharedCompilation=false", "-p:NuGetAudit=false", "--disable-build-servers",
                    f"-p:TlSourceRoot={root}", f"-p:FixturePath={fixture}",
                    "--artifacts-path", str(artifacts)], check=True, cwd=cwd, env=env, stdout=sys.stderr)
    built = artifacts / "bin" / project.stem / "release"
    require(sha256(built / "game.tlib") == FIXTURE_SHA256, "Built fixture mismatched.")
    return built / f"{project.stem}.dll"


def qualify(run, mode, smoke):
    n, warmups, repeats = (4096, 1, 2) if smoke else (1_000_000, 7, 13)
    require((run["mode"], run["entities"], run["warmups"], run["repeats"]) == (mode, n, warmups, repeats),
            "Workload did not match the requested mode or size.")
    require(run["runtime"] == f".NET {RUNTIME}" and run["arch"] == "X64",
            "Unexpected .NET runtime or architecture.")
    require(run["negatives"] == NEGATIVES and run["imageBytes"] > 0, "Missing failure controls or image.")
    require(len(run["milliseconds"]) == repeats and all(math.isfinite(x) and x > 0 for x in run["milliseconds"]),
            "Missing or nonphysical timing samples.")
    require(len(run["managedBytes"]) == repeats and all(type(x) is int and x >= 0 for x in run["managedBytes"]),
            "Missing or invalid managed-allocation counters.")
    require(len(run["frameHash"]) == 16 and int(run["frameHash"], 16) >= 0, "Invalid playback hash.")
    return run


def main():
    p = argparse.ArgumentParser()
    p.add_argument("baseline", type=Path)
    p.add_argument("candidate", type=Path)
    p.add_argument("--smoke", action="store_true")
    args = p.parse_args()
    require(platform.system() == "Linux" and platform.machine() == "x86_64", "Use one Linux x64 host.")
    allowed = sorted(os.sched_getaffinity(0))
    os.sched_setaffinity(0, {allowed[0]})
    roots = {arm: getattr(args, arm).resolve() for arm in ARMS}
    source = {arm: source_receipt(root, ARMS[arm]) for arm, root in roots.items()}
    harness = Path(__file__).resolve().parent
    project = harness / "Tl710.ZeroHitAb.csproj"
    env = {**os.environ, "DOTNET_TieredCompilation": "0", "DOTNET_ReadyToRun": "0"}
    results = {arm: {mode: [] for mode in ("restore", "save")} for arm in roots}
    order = []
    with tempfile.TemporaryDirectory(prefix="tl710-ab-") as scratch:
        scratch = Path(scratch)
        (scratch / "global.json").write_text(json.dumps({"sdk": {"version": SDK, "rollForward": "disable"}}))
        require(out(["dotnet", "--version"], cwd=scratch, env=env) == SDK, "Pinned SDK was not selected.")
        executables = {arm: build(project, root, roots["candidate"] / FIXTURE, scratch / arm, scratch, env)
                       for arm, root in roots.items()}
        for i in range(1 if args.smoke else 5):
            arms = ("baseline", "candidate") if i % 2 == 0 else ("candidate", "baseline")
            modes = ("restore", "save") if i % 2 == 0 else ("save", "restore")
            for mode in modes:
                for arm in arms:
                    command = ["dotnet", "exec", "--fx-version", RUNTIME, str(executables[arm]), mode]
                    if args.smoke:
                        command.append("--smoke")
                    sample = qualify(json.loads(out(command, cwd=scratch, env=env)), mode, args.smoke)
                    results[arm][mode].append(sample)
                    order.append([i + 1, mode, arm])

    runs = [sample for modes in results.values() for samples in modes.values() for sample in samples]
    require(len({x["frameHash"] for x in runs}) == 1, "Playback digests disagree across modes or revisions.")
    image_bytes = {}
    for arm, modes in results.items():
        lengths = {x["imageBytes"] for samples in modes.values() for x in samples}
        require(len(lengths) == 1, f"{arm}: image length varied across modes or processes.")
        image_bytes[arm] = next(iter(lengths))
    medians = {arm: {mode: statistics.median(statistics.median(x["milliseconds"]) for x in samples)
                     for mode, samples in modes.items()} for arm, modes in results.items()}
    cpu = next((line.split(":", 1)[1].strip() for line in Path("/proc/cpuinfo").read_text().splitlines()
                if line.startswith("model name")), "unknown")
    runner = {key: os.environ.get(key, "local") for key in
              ("RUNNER_NAME", "RUNNER_OS", "RUNNER_ARCH", "ImageOS", "ImageVersion", "GITHUB_RUN_ID", "GITHUB_RUN_ATTEMPT", "GITHUB_SHA")}
    print(json.dumps({"scope": "smoke" if args.smoke else "full", "sdk": SDK, "runtime": RUNTIME,
                      "cpu": cpu, "os": platform.platform(), "pinnedLogicalCpu": allowed[0],
                      "runner": runner, "source": source,
                      "settings": {key: env[key] for key in ("DOTNET_TieredCompilation", "DOTNET_ReadyToRun")},
                      "fixture": {"blob": FIXTURE_BLOB, "sha256": FIXTURE_SHA256},
                      "harness": {name: sha256(harness / name) for name in ("Program.cs", "compare.py", project.name)},
                      "imageBytesByRevision": image_bytes,
                      "launchOrder": order, "medianOfProcessMediansMs": medians, "results": results}, indent=2))


if __name__ == "__main__":
    main()
