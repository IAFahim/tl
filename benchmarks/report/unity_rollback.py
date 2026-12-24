import argparse
import json
import re
from pathlib import Path
from statistics import median

RESULTS = Path(__file__).resolve().parent / "results"
LINE = re.compile(r"^TlRewind: rows=(\d+) playbacks=(\d+) moving=(\d+) starts=(\d+) .*? workers=(\d+)")


def value(line, pattern):
    return float(re.search(pattern, line)[1])


def read(text):
    runs = {}
    for line in text.splitlines():
        found = LINE.match(line)
        if found is None:
            continue
        if "exact=True" not in line or "same=True" not in line:
            raise SystemExit("A run did not end in the state it should have: " + line[:120])
        entities, active, playing, starts, workers = map(int, found.groups())
        ticks = int(value(line, r" ticks=(\d+)"))
        run = {"tick": value(line, r" off=([\d.]+)/"), "tickKept": value(line, r" on=([\d.]+)/"), "record": value(line, r" record=([\d.]+)/"), "recordP99": value(line, r" record=[\d.]+/([\d.]+)/"), "fixedBytes": value(line, r" open=([\d.]+)") * 1e6, "bytes": value(line, r" full=([\d.]+) MB") * 1e6, "chunkBytes": value(line, r"chunk off=\d+ rows of (\d+) bytes"), "replay40Ms": value(line, r" rollback40=([\d.]+)")}
        run["bytesPerTick"] = value(line, r" perTick=([\d.]+) KB") * 1e3
        jumps = {int(at): (float(go), float(home)) for at, go, home in re.findall(r"\| (\d+): back=([\d.]+) return=([\d.]+) ms", line)}
        runs.setdefault((entities, active, playing, starts, workers, ticks), []).append((run, jumps))
    rows = []
    for (entities, active, playing, starts, workers, ticks), found in sorted(runs.items()):
        row = {"entities": entities, "active": active, "playing": playing, "starts": starts, "workers": workers, "ticks": ticks, "runs": len(found)}
        row.update({name: median(run[name] for run, _ in found) for name in found[0][0]})
        row["jumps"] = [{"ticks": at, "goBackMs": median(jumps[at][0] for _, jumps in found), "returnMs": median(jumps[at][1] for _, jumps in found)} for at in found[0][1]]
        rows.append(row)
    return rows


def main():
    parser = argparse.ArgumentParser(description="Turn the log of tl.unity's RewindBench into the receipt that render.py reads.")
    parser.add_argument("log", type=Path)
    parser.add_argument("--engine", required=True, help="the tl commit whose engine tl.unity held")
    parser.add_argument("--unity", required=True, help="the tl.unity commit")
    parser.add_argument("--editor", required=True)
    parser.add_argument("--machine", required=True)
    parser.add_argument("--os", required=True)
    parser.add_argument("--date", required=True)
    options = parser.parse_args()
    rows = read(options.log.read_text(encoding="utf-8"))
    host = f"tl.unity `{options.unity[:8]}`, Unity {options.editor} with Burst, {rows[0]['workers']} workers"
    receipt = {"engine": options.engine, "date": options.date, "machine": options.machine, "os": options.os, "host": host, "command": "Unity -batchmode -nographics -quit -executeMethod RewindBench.Bench.Run -rewindWorkers 11", "rows": rows}
    (RESULTS / "unity-rollback.json").write_text(json.dumps(receipt, indent=1) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
