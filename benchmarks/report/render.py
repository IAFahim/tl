import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
RESULTS = Path(__file__).resolve().parent / "results"
PAGES = ("docs/performance.md", "README.md")
BLOCK = re.compile(r"(<!-- measured: ([\w-]+)\. Written by benchmarks/report/render\.py, don't edit -->\n).*?(<!-- /measured -->)", re.DOTALL)

GAMES = {
    "duel": "A duel",
    "pack": "A hero against a pack",
    "arena": "Heroes and minions",
    "horde": "Heroes in a horde",
    "raid": "Ten against ten, many buffs",
    "battle": "Many small fights",
}

PARTS = (
    ("Playback slots, used or not", ("slots",), ()),
    ("Positions and due ticks", ("cells",), ()),
    ("Values worked out ahead", ("ahead",), ()),
    ("Room for pulses", ("rows",), ()),
    ("A fixed part per kind", ("entity",), ("kind rows, fixed part",)),
    ("Other fixed parts", ("entity",), ("kinds each entity can reach", "playback counts", "bits per entity", "chunk headers")),
    ("Requests, events and pulses on their way", ("waiting",), ()),
    ("Keys and history", ("rare",), ()),
)

SHARED = (
    ("The library file", ("library",), ("baked file",)),
    ("Clips laid out for playing", ("library",), ("clips laid out for playing",)),
    ("What each clip adds on each tick", ("values",), ()),
    ("The same, packed for many entities at once", ("packed",), ()),
)

FEATURES = {
    "calm": "Loops only",
    "oneshots": "Timelines that end, started again by the game",
    "chains": "Timelines that run into a next one",
    "hold": "Timelines that hold their last tick for 30 steps",
    "channels": "Timelines on a channel, replaced every 64 steps",
    "keys": "An instance key on each playback, started again every 64 steps",
    "churn": "Playbacks stopped and replaced on every step",
    "pause": "Playbacks that pause 16 of every 64 steps",
    "seek": "Playbacks that seek every 64 steps",
    "reverse": "Playbacks that run backward",
    "speed-half": "Playbacks at 0.5x",
    "speed-2": "Playbacks at 2x",
    "rewind": "The whole world runs backward 16 of every 64 steps",
    "events": "Timelines with clip start and end events",
    "active": "Timelines with an event on every tick of a clip",
    "markers": "Timelines with markers",
    "pulses": "Entities that get a pulse from the game on every step",
    "params": "Entities with a clip value of their own",
    "entity": "Every clip reads the entity's own components",
    "kind-sum": "One more kind that adds up",
    "kind-each": "One more kind that applies every pulse by itself",
    "kind-custom": "One more kind with its own `Combine`",
    "reload": "The library is replaced every 64 steps",
    "everything": "1% of all of these together",
}


def number(value, digits=0):
    return f"{value:,.{digits}f}"


def ms(value):
    return number(value, 3 if value < 1 else 2 if value < 10 else 1 if value < 100 else 0)


def size(value):
    if value < 1024 * 1024:
        return number(value / 1024, 1 if value < 10240 else 0) + " KB"
    return number(value / 1048576, 1 if value < 10485760 else 0) + " MB"


def table(head, rows, left=1):
    lines = ["| " + " | ".join(head) + " |", "| " + " | ".join(["---"] * left + ["---:"] * (len(head) - left)) + " |"]
    return "\n".join(lines + ["| " + " | ".join(row) + " |" for row in rows]) + "\n"


def source(*receipts):
    places = {}
    for receipt in receipts:
        place = f"Engine `{receipt['engine'][:8]}`, {receipt['machine']}, {receipt['os']}, {receipt['host']}, {receipt['date']}"
        places.setdefault(place, []).append(f"`{receipt['command']}`")
    return "\n" + "\n\n".join(f"{place}: {' and '.join(commands)}" for place, commands in places.items()) + "\n"


def part(row, wheres, names):
    return sum(p["bytes"] for p in row["parts"] if p["where"] in wheres and (not names or p["name"] in names))


def label(row):
    if row["scene"] in GAMES:
        return row["scene"]
    entities, active = row["scene"].split("x")
    return f"{int(entities):,} x {active}"


def in_short(results):
    sizes = {row["scene"]: row for row in results["fight-bytes"]["rows"]}
    rows = []
    for row in results["fight-rollback"]["rows"]:
        held = sizes[row["scene"]]
        back = next(jump for jump in row["jumps"] if jump["ticks"] == 40)
        rows.append((GAMES[row["scene"]], number(row["entities"]), number(row["playing"], 1), ms(row["step"]["median"]) + " ms", size(held["each"]), ms(row["record"]["median"]) + " ms", size(row["bytes"]), ms(back["replayMs"]) + " ms"))
    head = ("Fight", "Fighters", "Timelines on each", "One step", "tl's memory for them", "Remember one step", "Memory to go back 1,000 steps", "Go back 40 steps and play them again")
    return table(head, rows) + source(results["fight-bytes"], results["fight-rollback"])


def entity_bytes(results):
    fights = [row for row in results["fight-bytes"]["rows"] if row["scene"] in ("horde", "raid", "battle")]
    loops = [row for row in results["loops-bytes"]["rows"]]
    chosen = fights + loops
    head = ["Bytes for one entity"] + [label(row) for row in chosen]
    rows = [["Timelines playing"] + [number(row["playing"], 1) for row in chosen], ["Kinds they reach"] + [str(row["kinds"]) for row in chosen]]
    for name, wheres, names in PARTS:
        cells = [part(row, wheres, names) / row["entities"] for row in chosen]
        if any(cell >= 0.5 for cell in cells):
            rows.append([name] + [number(cell) for cell in cells])
    rows.append(["**All of tl, per entity**"] + [f"**{number(row['each'] / row['entities'])}**" for row in chosen])
    rows.append(["The game's own components, not tl's"] + [number(row["gameColumns"] / row["entities"]) for row in chosen])
    return table(head, rows) + source(results["fight-bytes"], results["loops-bytes"])


def shared_bytes(results):
    fight = results["fight-bytes"]["rows"][-1]
    loops = results["loops-bytes"]["rows"][0]
    rows = [[name] + [size(part(row, wheres, names)) for row in (fight, loops)] for name, wheres, names in SHARED]
    rows.append(["**Once per library**"] + [f"**{size(row['once'])}**" for row in (fight, loops)])
    return table(["", "The fight", "The loops: 500 timelines"], rows) + source(results["fight-bytes"], results["loops-bytes"])


def back(row, ticks, key):
    found = next((jump for jump in row["jumps"] if jump["ticks"] == ticks), None)
    return "" if found is None else ms(found[key])


def per_step(row):
    return (row["bytes"] - row["fixedBytes"]) / row["ticks"]


ROLLBACK = (
    ("One step without the buffer", lambda row: ms(row["step"]["median"]) + " ms"),
    ("One step with it", lambda row: ms(row["stepKept"]["median"]) + " ms"),
    ("`Record` after each step", lambda row: ms(row["record"]["median"]) + " ms"),
    ("`Record`, the slowest of 100", lambda row: ms(row["record"]["p99"]) + " ms"),
    ("Stored for each step", lambda row: size(per_step(row))),
    ("The same per entity", lambda row: number(per_step(row) / row["entities"], 1) + " B"),
    ("Buffer that holds 1,000 steps", lambda row: size(row["bytes"])),
    ("Go back 1 step", lambda row: back(row, 1, "goBackMs") + " ms"),
    ("Go back 40 steps", lambda row: back(row, 40, "goBackMs") + " ms"),
    ("Go back 1,000 steps", lambda row: back(row, 1000, "goBackMs") + " ms"),
    ("`Return` from 40 steps back", lambda row: back(row, 40, "returnMs") + " ms"),
    ("Go back 40 steps and play them again", lambda row: back(row, 40, "replayMs") + " ms"),
)


def going_back(receipt, names):
    return table([""] + names, [[name] + [value(row) for row in receipt["rows"]] for name, value in ROLLBACK]) + source(receipt)


def fight_rollback(results):
    receipt = results["fight-rollback"]
    return going_back(receipt, [f"{row['scene']}, {row['entities']:,}" for row in receipt["rows"]])


def loops_rollback(results):
    receipt = results["loops-rollback"]
    return going_back(receipt, [f"{label(row)}, {row['changing']:g}% change" for row in receipt["rows"]])


def snapshot(results):
    receipt = results["fight-rollback"]
    rows = []
    for row in receipt["rows"]:
        ring = row["snapshotBytes"] * row["ticks"]
        rows.append((f"{row['scene']}, {row['entities']:,}", size(row["bytes"]), size(ring), number(ring / row["bytes"], 1) + "x", ms(row["record"]["median"]), ms(row["snapshotSave"]["median"]), back(row, 40, "replayMs"), ms(row["snapshotReplayMs"])))
    head = ("Fight", "1,000 steps in the buffer", "1,000 snapshots", "Snapshots take", "`Record`, ms", "Save a snapshot, ms", "Back 40 and again, ms", "The same from a snapshot, ms")
    return table(head, rows) + source(receipt)


def unity_rollback(results):
    receipt = results["unity-rollback"]
    rows = []
    for row in receipt["rows"]:
        rows.append((number(row["entities"]), number(row["playing"]), number(row["starts"]), ms(row["tick"]), ms(row["record"]), size(row["bytesPerTick"]), size(row["bytes"]) + f" for {row['ticks']:,}", back(row, 40, "goBackMs"), back(row, 40, "returnMs"), ms(row["replay40Ms"])))
    head = ("Entities", "Play timelines", "Starts per tick", "One tick, ms", "Record it, ms", "Stored for each tick", "Buffer and ticks", "Go back 40, ms", "Return, ms", "Go back 40 and play again, ms")
    return table(head, rows, left=0) + source(receipt)


def loops(results):
    receipt = results["loops"]
    workers = sorted({row["workers"] for row in receipt["rows"]})
    cells = {}
    for row in receipt["rows"]:
        cells.setdefault((row["entities"], row["active"]), {})[row["workers"]] = row
    head = ["Entities x timelines on each"]
    for count in workers:
        head += [f"One step, {count} core{'s' if count > 1 else ''}", "Per entity"]
    rows = []
    for (entities, active), found in cells.items():
        line = [f"{entities:,} x {active}"]
        for count in workers:
            line += [ms(found[count]["ms"]) + " ms", number(found[count]["ms"] * 1e6 / entities, 1) + " ns"]
        rows.append(line)
    return table(head, rows) + source(receipt)


def features(results):
    receipt = results["features"]
    found = {row["feature"]: row for row in receipt["rows"]}
    calm = found["calm"]["newMs"]
    rows = []
    for name, what in FEATURES.items():
        row = found[name]
        rows.append((what, "all" if row["mix"] == 100 else f"{row['mix']:g}%", ms(row["newMs"]), number(row["newMs"] * 1e6 / row["entities"]), number(row["newMs"] / calm, 1) + "x"))
    return table(("What happens", "To how many", "One step, ms", "Per entity, ns", "Against loops only"), rows) + source(receipt)


BLOCKS = {
    "in-short": in_short,
    "entity-bytes": entity_bytes,
    "shared-bytes": shared_bytes,
    "fight-rollback": fight_rollback,
    "loops-rollback": loops_rollback,
    "snapshot": snapshot,
    "unity-rollback": unity_rollback,
    "loops": loops,
    "features": features,
}


def load():
    return {path.stem: json.loads(path.read_text(encoding="utf-8")) for path in sorted(RESULTS.glob("*.json"))}


def render(text, results):
    return BLOCK.sub(lambda found: found[1] + BLOCKS[found[2]](results) + found[3], text)


def main():
    results = load()
    stale = []
    for page in PAGES:
        path = ROOT / page
        text = path.read_text(encoding="utf-8")
        fresh = render(text, results)
        if fresh != text:
            stale.append(page)
            if "--check" not in sys.argv:
                path.write_text(fresh, encoding="utf-8")
    if stale:
        print("\n".join(stale))
    return 1 if stale and "--check" in sys.argv else 0


if __name__ == "__main__":
    sys.exit(main())
