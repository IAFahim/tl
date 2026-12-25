import argparse
import json
import statistics
from pathlib import Path

RESULTS = Path(__file__).resolve().parent / "results"
NET = {("written", "packed"): "automatic", ("fused", "packed"): "fused", ("fused", "exact"): "fused-exact"}
ROW = ("route", "shape", "fighters", "workers", "medianMs", "p99Ms")


def lines(log, kind):
    found = (line.removeprefix("FIGHT ") for line in log.splitlines())
    return [line.split(" ", 1)[1] for line in found if line.startswith(kind + " ")]


def entries(log, kind):
    return [json.loads(line) for line in lines(log, kind)]


def checked(log):
    checks = lines(log, "CHECK")
    if "DONE failures=0" not in log or not checks or not all("same as .NET" in line for line in checks):
        raise SystemExit("The run did not finish, or a check differs from .NET.")
    host = entries(log, "HOST")[0]
    build = host["build"]
    return {
        "engine": build.split("its engine tl ")[1].split(",")[0],
        "unity": build.split(",")[0].removeprefix("tl.unity "),
        "player": build.split("player ")[1].split(",")[0],
        "device": f"{host['device']}, {host['processors']} cores",
        "system": " ".join(host["system"].split(" / ")[0].split(" (")[0].split()),
        "editor": host["unity"],
        "backend": host["backend"],
        "checks": len(checks),
    }


def player(log):
    measured = entries(log, "RESULT")
    rows = [{"mode": "back to back", **{key: row[key] for key in ROW}, "managedBytes": row["managedBytes"]} for row in measured]
    windows = {}
    for row in entries(log, "FRAMES"):
        windows.setdefault((row["route"], row["shape"], row["fighters"], row["workers"]), []).append(row)
    for (route, shape, fighters, workers), found in windows.items():
        rows.append({"mode": "60 steps a second", "route": route, "shape": shape, "fighters": fighters, "workers": workers, **{key: statistics.median(row[key] for row in found) for key in ("medianMs", "p99Ms")}})
    return {**checked(log), "runs": measured[0]["runs"], "steps": measured[0]["steps"], "rows": rows}


def tracks(logs):
    heads = [checked(log) for log in logs]
    if any(head != heads[0] for head in heads) or any(entries(log, "HOST") != entries(logs[0], "HOST") for log in logs):
        raise SystemExit("The logs are from different players or machines.")
    if len({tuple(lines(log, "TRACK")) for log in logs}) != len(logs):
        raise SystemExit("Two of the logs are the same run.")
    played = [entries(log, "TRACK") for log in logs]
    rows = []
    for same in zip(*played, strict=True):
        if len({(row["route"], row["shape"], row["workers"], row["change"], row["runs"], row["steps"], row["warmSteps"]) for row in same}) != 1:
            raise SystemExit("The logs do not hold the same runs in the same order.")
        first = same[0]
        change, _, kind = first["change"].partition("-")
        gains = [(row["ms"] - row["msBefore"]) * 1e6 / row["fighters"] for row in same]
        rows.append({
            **{key: first[key] for key in ("route", "shape", "fighters", "workers")}, "change": change, "kind": kind or "none",
            **{key: statistics.median(row[key] for row in same) for key in ("ms", "msBefore", "packed", "packedBefore", "libraryBytes", "libraryBytesBefore")},
            "gainNs": statistics.median(gains), "gainNsLeast": min(gains), "gainNsMost": max(gains),
        })
    return {**heads[0], "runs": len(logs), "runsInside": played[0][0]["runs"], "steps": played[0][0]["steps"], "rows": rows}


def net(files):
    rows, runtimes = [], set()
    for file in files:
        for line in Path(file).read_text(encoding="utf-8-sig").splitlines():
            run = json.loads(line)
            if run["workers"] != 1:
                continue
            runtimes.add(run["runtime"])
            mode = "60 steps a second" if run["stepsPerSecond"] else "back to back"
            for arm in run["arms"]:
                route = NET.get((run["version"], arm["arm"]))
                if route:
                    rows.append({"mode": mode, "route": route, "shape": run["shape"], "fighters": run["fighters"], "workers": 1, "medianMs": arm["medianMs"], "p99Ms": arm["p99Ms"]})
    return {"host": " and ".join(sorted(runtimes)), "rows": rows}


def main():
    arguments = argparse.ArgumentParser(description="Writes the receipt of a Unity fight player from its log.")
    arguments.add_argument("name", choices=("pc", "phone", "tracks"))
    arguments.add_argument("log", nargs="+", help="tracks takes the logs of all its runs, pc and phone take one")
    arguments.add_argument("engine", help="the full tl commit the player was built with")
    arguments.add_argument("date")
    arguments.add_argument("--machine", help="default: the device the log names")
    arguments.add_argument("--backend", help="default: the backend the log names")
    arguments.add_argument("--net", nargs="+", help="JSON lines of the same fight in .NET on the same machine")
    given = arguments.parse_args()
    logs = [Path(log).read_text(encoding="utf-8-sig", errors="replace") for log in given.log]
    if given.name != "tracks" and len(logs) != 1:
        raise SystemExit(f"{given.name} takes one log.")
    found = tracks(logs) if given.name == "tracks" else player(logs[0])
    if not given.engine.startswith(found["engine"]):
        raise SystemExit(f"The log names engine {found['engine']}, not {given.engine}.")
    out = {
        "engine": given.engine,
        "date": given.date,
        "machine": given.machine or found["device"],
        "os": found["system"],
        "host": f"tl.unity `{found['unity']}`, Unity {found['editor']} with {given.backend or found['backend']} and Burst",
        "command": f"`eng/fight` of tl.unity at `{found['player']}`",
        "runs": found["runs"],
        **({"runsInside": found["runsInside"]} if "runsInside" in found else {}),
        "steps": found["steps"],
        "checks": found["checks"],
        "rows": found["rows"],
        **({"net": net(given.net)} if given.net else {}),
    }
    (RESULTS / f"unity-{given.name}.json").write_text(json.dumps(out, indent=1) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
