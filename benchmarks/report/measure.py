import argparse
import json
import os
import platform
import re
import subprocess
import sys
import tempfile
from datetime import date
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
RESULTS = HERE / "results"
ENGINE = ("src", "extensions/Tl.Rewind", "extensions/Tl.OnDemand")
SHAPES = "10000x4,10000x40,50000x100,1000000x1,1000000x4"
FIGHTS = "duel,pack,arena,horde,raid,battle"


def text(*command):
    return subprocess.run(command, cwd=ROOT, check=True, capture_output=True, text=True).stdout.strip()


def cpu():
    info = Path("/proc/cpuinfo")
    if info.exists():
        for line in info.read_text(encoding="utf-8").splitlines():
            if line.startswith("model name"):
                return line.split(":", 1)[1].strip()
    return platform.processor() or platform.machine()


def machine(name):
    changed = text("git", "status", "--porcelain", "--", *ENGINE)
    if changed:
        sys.exit("The engine has changes that are not committed, so its version has no name:\n" + changed)
    system = platform.freedesktop_os_release()["PRETTY_NAME"] if sys.platform == "linux" else platform.platform()
    return {
        "engine": text("git", "log", "-1", "--format=%H", "--", *ENGINE),
        "date": date.today().isoformat(),
        "machine": name or f"{os.cpu_count()}-core {cpu()}",
        "cpu": cpu(),
        "cores": os.cpu_count(),
        "os": system,
        "host": ".NET " + re.search(r"Microsoft\.NETCore\.App (10\.\S+)", subprocess.run(["dotnet", "--list-runtimes"], cwd=ROOT.parent, check=True, capture_output=True, text=True).stdout)[1],
    }


def build(project):
    subprocess.run(["dotnet", "build", str(ROOT / "benchmarks" / project), "-c", "Release", "-p:NuGetAudit=false", "-v", "q", "-nologo"], cwd=ROOT.parent, check=True, stdout=subprocess.DEVNULL)


def run(project, assembly, *arguments):
    done = subprocess.run(["dotnet", str(ROOT / "benchmarks" / project / "bin/Release/net10.0" / (assembly + ".dll")), *arguments], cwd=ROOT.parent, check=True, stdout=subprocess.PIPE, text=True)
    print(done.stdout, end="", flush=True)
    return done.stdout


def rows(project, assembly, *arguments):
    with tempfile.TemporaryDirectory() as folder:
        path = Path(folder) / "rows.json"
        run(project, assembly, *arguments, "--json", str(path))
        data = path.read_text(encoding="utf-8")
    return json.loads(data) if data.lstrip().startswith("[") else [json.loads(line) for line in data.splitlines() if line.strip()]


def memory(project, mode, shapes):
    return [row for shape in shapes.split(",") for row in rows(project, "Kinds" if project == "Memory" else "Memory.Loops", mode, "--shapes", shape)]


def changing(shapes, shares):
    found = []
    for shape in shapes.split(","):
        for share in shares:
            for row in rows("Memory/Loops", "Memory.Loops", "rollback", "--shapes", shape, "--edits", str(share)):
                found.append({**row, "changing": share})
    return found


def loops(shapes, workers):
    found = []
    for count in workers:
        for shape in shapes.split(","):
            entities, active = shape.split("x")
            out = run("KindShape", "KindShape", "--domain", "pure", "--rows", entities, "--active", active, "--runs", "7", "--workers", str(count))
            cell = dict(re.findall(r"(\w+)=(\S+)", next(line for line in out.splitlines() if line.startswith("cell "))))
            found.append({"entities": int(entities), "active": int(active), "workers": count, "ms": float(cell["stepMs"]), "least": float(cell["minMs"]), "most": float(cell["maxMs"]), "allocated": int(cell["alloc"]), "hash": cell["hash"]})
    return found


def features(shapes):
    wanted = ("Feature", "What", "Mix", "NewMs", "NewMin", "NewMax", "Packed", "Playing", "NewAlloc")
    found = rows("KindFeatures", "Kinds", "--quick", "--solo", "--time", "1", "--rounds", "5", "--shapes", shapes, "--features", "all")
    return [{"entities": int(row["Shape"].split("x")[0]), "active": int(row["Shape"].split("x")[1].rstrip("L")), **{name[0].lower() + name[1:]: row[name] for name in wanted}} for row in found]


def command(project, arguments):
    return f"dotnet run --project benchmarks/{project} -c Release -- {arguments}"


SECTIONS = {
    "fight-bytes": ("Memory", "bytes --shapes all", lambda: memory("Memory", "bytes", FIGHTS)),
    "fight-rollback": ("Memory", "rollback --shapes all", lambda: memory("Memory", "rollback", FIGHTS)),
    "loops-bytes": ("Memory/Loops", "bytes --shapes all", lambda: memory("Memory/Loops", "bytes", SHAPES)),
    "loops-rollback": ("Memory/Loops", "rollback --shapes 10000x4,100000x4 --edits 1", lambda: changing("10000x4,100000x4", (0.1, 1))),
    "loops": ("KindShape", "--domain pure --rows 10000 --active 40 --runs 7 --workers 1", lambda: loops(SHAPES, sorted({1, min(4, os.cpu_count())}))),
    "features": ("KindFeatures", "--quick --solo --time 1 --rounds 5 --shapes 10000x8 --features all", lambda: features("10000x8")),
}


def main():
    parser = argparse.ArgumentParser(description="Measure what docs/performance.md shows and write one receipt per table. Run render.py afterwards.")
    parser.add_argument("--only", default=",".join(SECTIONS), help="the receipts to write, from " + ", ".join(SECTIONS))
    parser.add_argument("--machine", default="", help="the name of this machine in the report, such as '4-core cloud VM, Intel Xeon 2.1 GHz'")
    options = parser.parse_args()
    head = machine(options.machine)
    for name in options.only.split(","):
        project, arguments, measure = SECTIONS[name]
        build(project)
        RESULTS.mkdir(exist_ok=True)
        (RESULTS / (name + ".json")).write_text(json.dumps({**head, "command": command(project, arguments), "rows": measure()}, indent=1) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
