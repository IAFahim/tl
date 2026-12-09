import argparse
import json
import os
from pathlib import Path
import statistics
import subprocess
import sys
import tempfile


def build(project, source, artifacts):
    subprocess.run(
        [
            "dotnet", "build", str(project), "-c", "Release", "-m:1",
            f"-p:TlSourceRoot={source}", "-p:NuGetAudit=false",
            "--artifacts-path", str(artifacts),
        ],
        check=True,
        stdout=sys.stderr,
    )
    return artifacts / "bin" / project.stem / "release" / f"{project.stem}.dll"


def main():
    parser = argparse.ArgumentParser(description="Compare the same zero-hit restore workload on two tl revisions.")
    parser.add_argument("baseline", type=Path, help="Path to a checkout of the baseline revision")
    args = parser.parse_args()
    project = Path(__file__).resolve().with_name("ZeroHitRestore.csproj")
    sources = {"baseline": args.baseline.resolve(), "candidate": project.parents[2]}
    revisions = {
        arm: subprocess.check_output(["git", "-C", str(source), "rev-parse", "HEAD"], text=True).strip()
        for arm, source in sources.items()
    }
    env = {**os.environ, "DOTNET_TieredCompilation": "0"}
    results = {arm: [] for arm in sources}
    with tempfile.TemporaryDirectory(prefix="tl-zero-hit-restore-") as temp:
        executables = {arm: build(project, source, Path(temp) / arm) for arm, source in sources.items()}
        for repeat in range(5):
            order = list(sources)
            if repeat % 2:
                order.reverse()
            for arm in order:
                run = subprocess.check_output(["dotnet", str(executables[arm])], env=env, text=True)
                results[arm].append(json.loads(run))
    hashes = {run["hash"] for runs in results.values() for run in runs}
    if len(hashes) != 1:
        raise SystemExit(f"Playback hash mismatch: {results}")
    report = {
        arm: {
            "revision": revisions[arm],
            "medianMs": statistics.median(value for run in runs for value in run["milliseconds"]),
            "runs": runs,
        }
        for arm, runs in results.items()
    }
    print(json.dumps(report, indent=2))


if __name__ == "__main__":
    main()
