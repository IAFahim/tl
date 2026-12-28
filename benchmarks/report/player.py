import argparse
import json
import math
import re
import statistics
from collections import Counter
from pathlib import Path

RESULTS = Path(__file__).resolve().parent / "results"
NET = {("written", "packed"): "automatic", ("fused", "packed"): "fused", ("fused", "exact"): "fused-exact"}
ROW = ("route", "shape", "fighters", "workers", "medianMs", "p99Ms")


def run(log):
    records = {}
    for line in log.splitlines():
        name, _, value = line.strip().split("FIGHT ", 1)[-1].partition(" ")
        if name not in {"HOST", "CHECK", "RESULT", "FRAMES", "MEMORY", "REWIND", "TRACK", "FAILED", "DONE"}:
            continue
        if name == "FAILED" or "DONE" in records or (name == "HOST") != (not records):
            raise SystemExit("Expected one fight run starting with HOST and ending without failures.")
        if name in ("CHECK", "DONE"):
            row = value
        else:
            try:
                row = json.loads(value)
            except ValueError as error:
                raise SystemExit(f"Invalid {name}: {error}") from error
            if not isinstance(row, dict):
                raise SystemExit(f"Expected an object in {name}.")
        records.setdefault(name, []).append(row)
    if records.get("DONE") != ["failures=0"]:
        raise SystemExit("The run did not finish successfully.")
    return records


def combined_checks(tracks, checks):
    groups = {}
    for row in tracks:
        groups.setdefault((row["route"], row["shape"], row["workers"]), set()).add(row["change"])
    changes = {change for group in groups.values() for change in group}
    if "same" not in changes or any(group != changes for group in groups.values()):
        raise SystemExit("Expected the control and every change for each track comparison.")
    expected = Counter()
    for route, shape, _ in groups:
        expected[route, None, shape] = 2
        for change in changes - {"same"}:
            expected[route, change, shape] = 1
    if checks != expected:
        raise SystemExit("Repeated checks do not match one check pass and one tracks pass.")


def checked(records):
    host = records["HOST"][0]
    build = host["build"]
    if not isinstance(build, str):
        raise SystemExit("Expected a build name.")
    checks = Counter()
    for text in records.get("CHECK", []):
        match = re.fullmatch(r"(\S+) (?:(\S+) )?(\S+) same as \.NET at 8 steps up to 1200", text)
        if not match:
            raise SystemExit(f"Failed or incomplete check: {text}")
        checks[match.groups()] += 1
    if any(count > 1 for count in checks.values()):
        combined_checks(records.get("TRACK", []), checks)
    seen = set()
    shapes = {"duel": 2, "pack": 24, "arena": 120, "horde": 500, "raid": 2000, "battle": 10000}
    for name in ("RESULT", "FRAMES", "MEMORY", "REWIND", "TRACK"):
        for row in records.get(name, []):
            if any(type(value) not in (int, float) or not math.isfinite(value)
                   for key, value in row.items() if key.endswith(("Ms", "Bytes", "BytesBefore")) or key in ("tlBytesPerFighter", "bytesPerStep")):
                raise SystemExit(f"Invalid measurement in {name}.")
            route, shape = row["route"], row["shape"]
            if route not in NET.values() or not shape or row["fighters"] <= 0:
                raise SystemExit(f"Invalid fight in {name}.")
            if "version" in row and row["version"] != ("written" if route == "automatic" else "fused"):
                raise SystemExit(f"Wrong version for {route}.")
            if name == "MEMORY" and row["steps"] <= 0:
                raise SystemExit("Memory measurements need steps.")
            change = row["change"] if name == "TRACK" else None
            if change == "same":
                change = None
            if (route, None, shape) not in checks or (route, change, shape) not in checks:
                raise SystemExit(f"Missing .NET check for {name} {route} {change or ''} {shape}.")
            if any(row[key] != host[key] for key in host.keys() & row.keys()):
                raise SystemExit(f"{name} comes from a different host.")
            if shapes.setdefault(shape, row["fighters"]) != row["fighters"]:
                raise SystemExit(f"Different fighter counts for {shape}.")
            workers = None if name == "MEMORY" else row["workers"]
            window = row["fromSecond"] if name == "FRAMES" else None
            key = (name, route, change, shape, workers, window)
            if key in seen:
                raise SystemExit(f"Repeated {name} for {route} {shape}.")
            seen.add(key)
            if name == "REWIND" and (row.get("exact") != 1 or row["keptSteps"] <= 0):
                raise SystemExit(f"Rewind differs for {route} {shape}.")
            if name == "REWIND" and any(int(distance) > row["keptSteps"] for key in row
                                        for distance in re.findall(r"^(?:back|return|replay)([0-9]+)Ms$", key)):
                raise SystemExit(f"Rewind exceeds the buffer for {route} {shape}.")
    match = re.fullmatch(r"tl\.unity ([a-f0-9]{8,40}), its engine tl ([a-f0-9]{8,40}), rules tl ([a-f0-9]{8,40}), player ([a-f0-9]{8,40})(?:, (.+))?", build)
    if not match or host["burst"] != 1:
        raise SystemExit("Missing build identity or Burst failed.")
    unity, engine, _, player, _ = match.groups()
    return {
        "engine": engine,
        "unity": unity,
        "player": player,
        "build": build,
        "device": f"{host['device']}, {host['processors']} cores",
        "system": " ".join(host["system"].split(" / ")[0].split(" (")[0].split()),
        "editor": host["unity"],
        "backend": host["backend"],
        "checks": len(checks),
        "parity": records["CHECK"],
    }


def player(log):
    records = run(log)
    receipt = checked(records)
    measured = records.get("RESULT", [])
    rows = [{"mode": "back to back", **{key: row[key] for key in ROW}, "managedBytes": row["managedBytes"]} for row in measured]
    if measured:
        if measured[0]["runs"] < 1 or measured[0]["steps"] < 1:
            raise SystemExit("Timings need at least one run and one step.")
        if len({(row["runs"], row["steps"], row.get("warmSteps")) for row in measured}) != 1:
            raise SystemExit("The timing results cover different runs or step counts.")
        receipt.update(runs=measured[0]["runs"], steps=measured[0]["steps"])
    windows = {}
    for row in records.get("FRAMES", []):
        windows.setdefault((row["route"], row["shape"], row["fighters"], row["workers"]), []).append(row)
    for (route, shape, fighters, workers), found in windows.items():
        if [row["fromSecond"] for row in found] != list(range(0, 10 * len(found), 10)):
            raise SystemExit(f"Incomplete windows for {route} {shape}.")
        rows.append({"mode": "60 steps a second", "route": route, "shape": shape, "fighters": fighters, "workers": workers, "windows": len(found), **{key: statistics.median(row[key] for row in found) for key in ("medianMs", "p99Ms")}})
    for name in ("MEMORY", "REWIND"):
        if name in records:
            receipt[name.lower()] = records[name]
    if not rows and "memory" not in receipt and "rewind" not in receipt:
        raise SystemExit("No fight measurements.")
    return {**receipt, "rows": rows}


def tracks(logs):
    records = [run(log) for log in logs]
    heads = [checked(data) for data in records]
    if any(data["HOST"] != records[0]["HOST"] or set(data["CHECK"]) != set(records[0]["CHECK"]) for data in records):
        raise SystemExit("The logs are from different players, machines or checks.")
    played = [data.get("TRACK", []) for data in records]
    if len({row["route"] for rows in played for row in rows}) > 1:
        raise SystemExit("Track comparisons need one route.")
    if not all(played) or len({json.dumps(rows, sort_keys=True) for rows in played}) != len(logs):
        raise SystemExit("Missing or repeated track runs.")
    if len({len(rows) for rows in played}) != 1:
        raise SystemExit("The logs do not have the same number of track runs.")
    rows = []
    for same in zip(*played, strict=True):
        if len({(row["route"], row["shape"], row["fighters"], row["workers"], row["change"], row["runs"], row["steps"], row["warmSteps"]) for row in same}) != 1:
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
    try:
        found = tracks(logs) if given.name == "tracks" else player(logs[0])
    except (KeyError, TypeError, ValueError) as error:
        raise SystemExit(f"Invalid fight log: {error}") from error
    if not re.fullmatch("[0-9a-f]{40}", given.engine) or not given.engine.startswith(found["engine"]):
        raise SystemExit(f"The log names engine {found['engine']}, not {given.engine}.")
    out = {
        "engine": given.engine,
        "date": given.date,
        "machine": given.machine or found["device"],
        "os": found["system"],
        "host": f"com.tl.unity `{found['unity']}`, Unity {found['editor']} with {given.backend or found['backend']} and Burst",
        "command": f"`eng/unity/fight` of tl at `{found['player']}`",
        **{key: found[key] for key in ("build", "parity", "runs", "steps", "memory", "rewind") if key in found},
        **({"runsInside": found["runsInside"]} if "runsInside" in found else {}),
        "checks": found["checks"],
        "rows": found["rows"],
        **({"net": net(given.net)} if given.net else {}),
    }
    (RESULTS / f"unity-{given.name}.json").write_text(json.dumps(out, indent=1) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
