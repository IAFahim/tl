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
from statistics import median

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
RESULTS = HERE / "results"
ENGINE = "src/*.cs"
EXTENSIONS = {"fight-rollback": "Tl.Rewind", "loops-rollback": "Tl.Rewind", "on-demand": "Tl.OnDemand"}
ALONGSIDE = {"fight-parts": "Fight/Fused", "fight-tracks": "Memory"}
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


def version(files):
    changed = text("git", "status", "--porcelain", "--", files)
    if changed:
        sys.exit("The engine has changes that are not committed, so its version has no name:\n" + changed)
    merged = text("git", "rev-list", "-1", "--first-parent", text("git", "merge-base", "HEAD", "origin/main"), "--", files)
    return merged if not text("git", "diff", "--name-only", merged, "HEAD", "--", files) else text("git", "rev-parse", "HEAD")


def versions(name):
    extension = EXTENSIONS.get(name)
    return {"engine": version(ENGINE), **({"extension": extension, "extensionEngine": version(f"extensions/{extension}/*.cs")} if extension else {})}


def machine(name):
    system = platform.freedesktop_os_release()["PRETTY_NAME"] if sys.platform == "linux" else platform.platform()
    return {
        "date": date.today().isoformat(),
        "machine": name or f"{os.cpu_count()}-core {cpu()}",
        "cpu": cpu(),
        "cores": os.cpu_count(),
        "os": system,
        "host": ".NET " + re.findall(r"Microsoft\.NETCore\.App (10\.\S+)", subprocess.run(["dotnet", "--list-runtimes"], cwd=ROOT.parent, check=True, capture_output=True, text=True).stdout)[-1],
    }


def folder(project):
    return ROOT / project if project.startswith("extensions/") else ROOT / "benchmarks" / project


def build(project, *properties):
    subprocess.run(["dotnet", "build", str(folder(project)), *properties, "-c", "Release", "-p:NuGetAudit=false", "-v", "q", "-nologo"], cwd=ROOT.parent, check=True, stdout=subprocess.DEVNULL)


def run(project, assembly, *arguments):
    done = subprocess.run(["dotnet", str(folder(project) / "bin/Release/net10.0" / (assembly + ".dll")), *arguments], cwd=ROOT.parent, check=True, stdout=subprocess.PIPE, text=True)
    print(done.stdout, end="", flush=True)
    return done.stdout


def rows(project, assembly, *arguments):
    with tempfile.TemporaryDirectory() as folder:
        path = Path(folder) / "rows.json"
        run(project, assembly, *arguments, "--json", str(path))
        data = path.read_text(encoding="utf-8")
    return json.loads(data) if data.lstrip().startswith("[") else [json.loads(line) for line in data.splitlines() if line.strip()]


def middle(found, name=""):
    first = found[0]
    if isinstance(first, dict):
        return {key: middle([row[key] for row in found], key) for key in first}
    if isinstance(first, list):
        return [middle(list(cells)) for cells in zip(*found, strict=True)]
    if isinstance(first, (bool, str)):
        return first
    return max(found) if "lloc" in name else median(found)


def turns(rounds, *jobs):
    found = [[] for _ in jobs]
    for _ in range(rounds):
        for at, job in enumerate(jobs):
            found[at].append(job())
    return [row for same in found for row in middle(same)]


def memory(project, mode, shapes, *more):
    return [row for shape in shapes.split(",") for row in rows(project, "Kinds" if project == "Memory" else "Memory.Loops", mode, "--shapes", shape, *more)]


def fight(case, project, shapes, *more):
    return lambda: [{"case": case, **row} for row in rows(project, "Kinds", "measure", "--shapes", shapes, "--steps", "600", "--runs", "1", *more)]


def fights(rounds):
    return turns(
        rounds,
        fight("", "Fight", FIGHTS),
        fight("cold", "Fight", FIGHTS, "--between", "16"),
        fight("cores", "Fight", "arena,horde,raid,battle", "--workers", str(min(4, os.cpu_count()))),
    )


def fight_parts(rounds):
    return turns(
        rounds,
        fight("", "Fight", "horde,battle"),
        fight("no hit-stop", "Fight", "horde,battle", "--without", "hitstop"),
        fight("no other speeds", "Fight", "horde,battle", "--without", "speed"),
        fight("no hits either", "Fight", "horde,battle", "--without", "hitstop,speed,hits"),
        fight("fused", "Fight/Fused", "horde,battle"),
    )


def tracks(rounds):
    shapes = "arena,horde,battle"
    found = [rows("Fight", "Kinds", "tracks", "--shapes", shapes, "--steps", "600", "--runs", "3") for _ in range(rounds)]
    changes = dict.fromkeys((row["kind"], row["change"]) for row in found[0] if row["change"] != "same")
    for kind, change in changes:
        run("Fight", "Kinds", "verify", "--shapes", FIGHTS, "--steps", "1200", "--" + change, kind)
    held = {("none", "same"): memory("Memory", "bytes", shapes), **{(kind, change): memory("Memory", "bytes", shapes, "--" + change, kind) for kind, change in changes}}
    result = []
    for same in zip(*found, strict=True):
        row = middle(list(same))
        gains = [(one["ms"] - one["msBefore"]) * 1e6 / one["fighters"] for one in same]
        before, after = (next(scene for scene in held[case] if scene["scene"] == row["shape"]) for case in (("none", "same"), (row["kind"], row["change"])))
        result.append({**row, "gainNs": median(gains), "gainNsLeast": min(gains), "gainNsMost": max(gains), "each": after["each"], "eachBefore": before["each"], "once": after["once"], "onceBefore": before["once"]})
    return result


def changing(rounds, shapes, shares):
    def job(shape, share):
        return lambda: [{**row, "changing": share} for row in memory("Memory/Loops", "rollback", shape, "--edits", str(share))]

    return turns(rounds, *(job(shape, share) for shape in shapes.split(",") for share in shares))


def loops(rounds, shapes, workers):
    def job(shape, count):
        def once():
            entities, active = shape.split("x")
            out = run("KindShape", "KindShape", "--domain", "pure", "--rows", entities, "--active", active, "--runs", "3", "--workers", str(count))
            cell = dict(re.findall(r"(\w+)=(\S+)", next(line for line in out.splitlines() if line.startswith("cell "))))
            return [{"entities": int(entities), "active": int(active), "workers": count, "ms": float(cell["stepMs"]), "allocated": int(cell["alloc"]), "hash": cell["hash"]}]

        return once

    return turns(rounds, *(job(shape, count) for count in workers for shape in shapes.split(",")))


def features(rounds, shapes):
    wanted = ("Feature", "What", "Mix", "NewMs", "Packed", "Playing", "NewAlloc")

    def once():
        found = rows("KindFeatures", "Kinds", "--quick", "--solo", "--time", "1", "--rounds", "3", "--shapes", shapes, "--features", "all")
        return [{"entities": int(row["Shape"].split("x")[0]), "active": int(row["Shape"].split("x")[1].rstrip("L")), **{name[0].lower() + name[1:]: row[name] for name in wanted}} for row in found]

    return turns(rounds, once)


def lazy(rounds, entities, active, durations):
    with tempfile.TemporaryDirectory() as place:
        def job(duration):
            library = str(Path(place) / f"{duration}.tlib")
            run("Glide", "Tl.Bake.Bench", "--fixture", str(duration), library)

            def once():
                cells = [dict(re.findall(r"(\w+)=(\S+)", run("Glide", "Tl.Bake.Bench", library, str(entities), str(active), "4", limit, "8192", "256", "4", "auto"))) for limit in ("0", "255")]
                if cells[0]["hash"] != cells[1]["hash"]:
                    sys.exit(f"Lazy ticks gave another result at a length of {duration} ticks.")
                return [{"entities": entities, "active": active, "duration": duration, "everySlotMs": float(cells[0]["medianMs"]), "lazyMs": float(cells[1]["medianMs"]), "allocated": int(cells[1]["allocRetained"])}]

            return once

        return turns(rounds, *[job(duration) for duration in durations])


def on_demand(rounds, shapes):
    kept = {
        "today: tick": "tick", "today: tick, 1% edited": "tickChanged", "today: restore and redo 8": "backAndAgain",
        "on demand: tick, nothing read": "demandTick", "on demand: tick, 1% edited": "demandTickChanged",
        "on demand: 1% read health": "readFewHealth", "on demand: all read health": "readAllHealth",
        "on demand: 1% read motion": "readFewMotion", "on demand: all read motion": "readAllMotion",
        "on demand: rewind 8 and redo, unedited": "demandBackAndAgain", "on demand: rewind 8 and redo, 1% edited": "demandBackAndAgainChanged",
    }

    def job(shape):
        def once():
            entities, active = shape.split("x")
            out = run("extensions/Tl.OnDemand.Bench", "Tl.OnDemand.Bench", "--rows", entities, "--active", active, "--runs", "5")
            row = {"entities": int(entities), "active": int(active)}
            for line in out.splitlines():
                timed = re.match(r"(.+?)\s+([\d.]+) us  \[", line)
                if timed and timed[1] in kept:
                    row[kept[timed[1]] + "Ms"] = float(timed[2]) / 1000
                held = re.match(r"(today|on demand) memory (\d+) B per entity", line)
                if held:
                    row["bytes" if held[1] == "today" else "demandBytes"] = int(held[2]) * int(entities)
            return [row]

        return once

    return turns(rounds, *(job(shape) for shape in shapes.split(",")))


def command(project, arguments):
    return f"dotnet run --project {folder(project).relative_to(ROOT).as_posix()} -c Release -- {arguments}"


SECTIONS = {
    "fight": ("Fight", "measure --steps 600 --runs 1", 5, fights),
    "fight-paced": ("Fight", "measure --steps 600 --runs 1 --pace 60", 3, lambda rounds: turns(rounds, fight("", "Fight", FIGHTS, "--pace", "60"))),
    "fight-parts": ("Fight", "measure --shapes horde,battle --steps 600 --runs 1", 9, fight_parts),
    "fight-tracks": ("Fight", "tracks --shapes arena,horde,battle --steps 600 --runs 3", 7, tracks),
    "fight-bytes": ("Memory", "bytes --shapes all", 1, lambda rounds: turns(rounds, lambda: memory("Memory", "bytes", FIGHTS))),
    "fight-rollback": ("Memory", "rollback --shapes all", 5, lambda rounds: turns(rounds, lambda: memory("Memory", "rollback", FIGHTS))),
    "loops-bytes": ("Memory/Loops", "bytes --shapes all", 1, lambda rounds: turns(rounds, lambda: memory("Memory/Loops", "bytes", SHAPES))),
    "loops-rollback": ("Memory/Loops", "rollback --shapes 10000x4,100000x4 --edits 1", 3, lambda rounds: changing(rounds, "10000x4,100000x4", (0.1, 1))),
    "loops": ("KindShape", "--domain pure --rows 10000 --active 40 --runs 3 --workers 1", 5, lambda rounds: loops(rounds, SHAPES, sorted({1, min(4, os.cpu_count())}))),
    "features": ("KindFeatures", "--quick --solo --time 1 --rounds 3 --shapes 10000x8 --features all", 3, lambda rounds: features(rounds, "10000x8")),
    "lazy": ("Glide", "120.tlib 10000 40 4 255 8192 256 4 auto", 3, lambda rounds: lazy(rounds, 10000, 40, (4, 120, 600, 3000))),
    "on-demand": ("extensions/Tl.OnDemand.Bench", "--rows 10000 --active 40 --runs 5", 1, lambda rounds: on_demand(rounds, "10000x40,50000x100,1000000x2")),
}


def main():
    parser = argparse.ArgumentParser(description="Measure what docs/performance.md shows and write one receipt per table. Run render.py afterwards.")
    parser.add_argument("--only", default=",".join(SECTIONS), help="the receipts to write, from " + ", ".join(SECTIONS))
    parser.add_argument("--machine", default="", help="the name of this machine in the report, such as '4-core cloud VM, Intel Xeon 2.1 GHz'")
    options = parser.parse_args()
    head = machine(options.machine)
    names = {name: versions(name) for name in options.only.split(",")}
    for name in names:
        project, arguments, rounds, measure = SECTIONS[name]
        build(project, *(["-p:CoreTfm=net10.0"] if name == "lazy" else []))
        if name in ALONGSIDE:
            build(ALONGSIDE[name])
        RESULTS.mkdir(exist_ok=True)
        (RESULTS / (name + ".json")).write_text(json.dumps({**names[name], **head, "command": command(project, arguments), "runs": rounds, "rows": measure(rounds)}, indent=1) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
