import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
RESULTS = Path(__file__).resolve().parent / "results"
PAGES = ("docs/performance.md", "README.md")
BLOCK = re.compile(r"(<!-- measured: ([\w-]+)\. Written by benchmarks/report/render\.py, don't edit -->\n).*?(<!-- /measured -->)", re.DOTALL)
PACED = "60 steps a second"
BACK_TO_BACK = "back to back"

GAMES = {
    "duel": "`duel`: one against one",
    "pack": "`pack`: a hero against a pack",
    "arena": "`arena`: five brawls of heroes and minions",
    "horde": "`horde`: ten hordes with two heroes each",
    "raid": "`raid`: ten against ten with many buffs, a hundred times",
    "battle": "`battle`: five against five, a thousand times",
}

PARTS = (
    ("Playback slots, used or not", ("slots",), ()),
    ("Positions and due ticks", ("cells",), ()),
    ("Values worked out ahead", ("ahead",), ()),
    ("Values waiting for a system", ("rows",), ()),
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
        extension = f", {receipt['extension']} `{receipt['extensionEngine'][:8]}`" if "extension" in receipt else ""
        place = f"Engine `{receipt['engine'][:8]}`{extension}, {receipt['machine']}, {receipt['os']}, {receipt['host']}, {receipt['date']}"
        runs = receipt.get("runs", 1)
        places.setdefault(place, []).append(f"`{receipt['command']}`" + (f", the middle of {runs} runs" if runs > 1 else ""))
    return "\n" + "\n\n".join(f"{place}: {'; '.join(commands)}" for place, commands in places.items()) + "\n"


def part(row, wheres, names):
    return sum(p["bytes"] for p in row["parts"] if p["where"] in wheres and (not names or p["name"] in names))


def label(row):
    if row["scene"] in GAMES:
        return row["scene"]
    entities, active = row["scene"].split("x")
    return f"{int(entities):,} x {active}"


def fights(results, case, name="fight"):
    return {row["shape"]: row for row in results[name]["rows"] if row.get("case", "") == case}


def arm(row, name="packed"):
    return next(found for found in row["arms"] if found["arm"] == name)


def in_short(results):
    speeds, slow, sizes = fights(results, ""), fights(results, "", "fight-paced"), {row["scene"]: row for row in results["fight-bytes"]["rows"]}
    rows = []
    for row in results["fight-rollback"]["rows"]:
        name = row["scene"]
        rows.append((GAMES[name], number(row["entities"]), number(speeds[name]["timelinesPerFighter"], 1), ms(arm(speeds[name])["medianMs"]) + " ms", ms(arm(slow[name])["medianMs"]) + " ms", size(sizes[name]["each"]), ms(row["record"]["median"]) + " ms", size(row["bytes"]), back(row, 40, "replayMs") + " ms"))
    head = ("Fight", "Fighters", "Timelines on each", "tl in one step", "The same at 60 steps a second", "tl's memory for them", "Remember one step", "Memory to go back 1,000 steps", "Go back 40 steps and play them again")
    return table(head, rows) + source(results["fight"], results["fight-paced"], results["fight-bytes"], results["fight-rollback"])


def readme(results):
    speeds, slow, sizes = fights(results, ""), fights(results, "", "fight-paced"), {row["scene"]: row for row in results["fight-bytes"]["rows"]}
    rows = [(GAMES[row["scene"]], number(row["entities"]), ms(arm(speeds[row["scene"]])["medianMs"]) + " ms", ms(arm(slow[row["scene"]])["medianMs"]) + " ms", size(sizes[row["scene"]]["each"]), size(row["bytes"])) for row in results["fight-rollback"]["rows"]]
    head = ("Fight", "Fighters", "tl in one step", "The same at 60 steps a second", "tl's memory for them", "Memory to go back 1,000 steps")
    receipt = results["fight"]
    used = [results[name]["engine"][:8] for name in ("fight", "fight-paced", "fight-bytes", "fight-rollback")]
    engines = " and ".join(f"`{engine}`" for engine in dict.fromkeys(used))
    return table(head, rows) + f"\n{receipt['machine']}, one core, {receipt['host']}, {'engines' if len(set(used)) > 1 else 'engine'} {engines}, {receipt['date']}.\n"


def fight(results):
    receipt = results["fight"]
    cores = fights(results, "cores")
    count = next(iter(cores.values()))["workers"]
    rows = []
    for name, row in fights(results, "").items():
        own = arm(row)
        rows.append((GAMES[name], number(row["fighters"]), ms(own["medianMs"]), ms(own["p99Ms"]), number(own["nsPerFighter"]), number(own["nsPerTimeline"]), ms(arm(cores[name])["medianMs"]) if name in cores else "", ms(arm(row, "exact")["medianMs"]), ms(own["gameMs"])))
    head = ("Fight", "Fighters", "tl in one step, ms", "The slowest of 100, ms", "Per fighter, ns", "Per playing timeline, ns", f"On {count} cores, ms", "With nothing packed, ms", "The game's own code, ms")
    return table(head, rows) + source(receipt)


def fight_paced(results):
    alone, cold = fights(results, ""), fights(results, "cold")
    rows = []
    for name, row in fights(results, "", "fight-paced").items():
        own = arm(row)
        rows.append((f"{name}, {row['fighters']:,}", ms(arm(alone[name])["medianMs"]), ms(arm(cold[name])["medianMs"]), ms(own["medianMs"]), ms(own["p99Ms"]), ms(arm(row, "exact")["medianMs"])))
    head = ("Fight", "Back to back, ms", "With cold caches, ms", "At 60 steps a second, ms", "The slowest of 100 at that pace, ms", "At that pace with nothing packed, ms")
    return table(head, rows) + source(results["fight"], results["fight-paced"])


def fight_parts(results):
    whole = fights(results, "", "fight-parts")
    cases = (
        ("The whole fight", whole),
        ("Without hit stop", fights(results, "no hit-stop", "fight-parts")),
        ("Without fighters at another speed", fights(results, "no other speeds", "fight-parts")),
        ("Without both, and without hits", fights(results, "no hits either", "fight-parts")),
        ("The whole fight, with kinds that don't use `Idle` or events", fights(results, "fused", "fight-parts")),
    )
    shapes = list(whole)
    rows = [[what] + [text for shape in shapes for text in (ms(arm(found[shape])["medianMs"]), number(found[shape]["packed"] * 100) + "%")] for what, found in cases]
    head = [""] + [text for shape in shapes for text in (f"{shape}, {whole[shape]['fighters']:,}, ms", "Packed")]
    return table(head, rows) + source(results["fight-parts"])


TRACKS = {
    "animation": "Animation: asks for a clip when it starts and when it ends",
    "motion": "Root motion: a curve that adds up on every tick",
    "impulse": "Impulse: one push when it starts",
    "blow": "Blow: the strike that counts on every tick",
    "window": "Input window: an event on every tick",
    "guard": "Guard: flags on every tick",
    "harm": "Damage over time: a number on some ticks",
    "boon": "Buff: a change when it starts and when it ends",
    "cost": "Cost: one payment when it starts",
    "cue": "Sound: one event when it starts",
    "glow": "Glow: a curve that adds up on every tick",
    "footstep": "Footstep: a marker",
}


def signed(value, digits=0):
    text = number(abs(value), digits)
    return text if float(text.replace(",", "")) == 0 else ("+" if value > 0 else "-") + text


def track_noise(receipt):
    return {row["shape"]: max(abs(row["gainNsLeast"]), abs(row["gainNsMost"])) for row in receipt["rows"] if row["change"] == "same"}


def clear(row, noise):
    return row["gainNsLeast"] * row["gainNsMost"] > 0 and abs(row["gainNs"]) > noise


def track_table(results, change, first):
    receipt = results["fight-tracks"]
    noise = track_noise(receipt)
    found = {}
    for row in receipt["rows"]:
        if row["change"] == change:
            found.setdefault(row["kind"], {})[row["shape"]] = row
    shapes, last = list(noise), list(noise)[-1]

    rows = []
    for kind, cells in found.items():
        row = cells[last]
        rows.append([TRACKS[kind], number(row["playing"], 1)] + [signed(cells[shape]["gainNs"], 1) if clear(cells[shape], noise[shape]) else "noise" for shape in shapes] + [
            signed(row["gainNs"] / row["playing"], 1) if clear(row, noise[last]) else "",
            signed((row["libraryBytes"] - row["libraryBytesBefore"]) / 1024, 1),
            signed((row["once"] - row["onceBefore"]) / 1024),
            signed((row["each"] - row["eachBefore"]) / row["fighters"]),
        ])
    head = [first, f"Such tracks playing on a fighter, {last}"] + [f"{shape}, ns per fighter" for shape in shapes] + [f"One such track that plays, {last}, ns", "Library file, KB", "Shared tables, KB", f"Per fighter, {last}, bytes"]
    return table(head, rows)


def fight_tracks(results):
    receipt = results["fight-tracks"]
    noise = track_noise(receipt)
    steps = {row["shape"]: row["msBefore"] * 1e6 / row["fighters"] for row in receipt["rows"] if row["change"] == "same"}
    whole = "; ".join(f"{shape} {number(steps[shape])} ns, noise {number(noise[shape], 1)} ns" for shape in noise)
    return track_table(results, "twice", "One more track of") + "\n" + track_table(results, "without", "Leaving out") + f"\nOne step of the whole fight, per fighter: {whole}.\n" + source(receipt)


def entity_bytes(results):
    fights = [row for row in results["fight-bytes"]["rows"] if row["scene"] in ("horde", "raid", "battle")]
    loops = [row for row in results["loops-bytes"]["rows"]]
    chosen = fights + loops
    head = ["Bytes for one entity"] + [label(row) for row in chosen]
    rows = [["Timelines playing then"] + [number(row["playing"], 1) for row in chosen], ["Kinds they reach"] + [str(row["kinds"]) for row in chosen]]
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
    ("Go back 1 step from the present", lambda row: back(row, 1, "goBackMs") + " ms"),
    ("Each of 100 steps back in a row", lambda row: ms(row["stepBack"]["median"]) + " ms"),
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


def fight_costs(receipt):
    def cell(row, key):
        value = row.get(key)
        if value is None or value == -1:
            return "—"
        if key.endswith("Ms"):
            return ms(value)
        return number(value, 1 if key == "bytesPerStep" else 0)

    text = []
    if "memory" in receipt:
        head = ["Fight", "Route", "Fighters", "Steps", "tl B per fighter", "Game B per fighter", "Managed B", "Process B before", "Process B after"]
        text.append(table(head, [[row["shape"], row["route"], number(row["fighters"]), number(row["steps"]),
            *[cell(row, key) for key in ("tlBytesPerFighter", "gameBytesPerFighter", "managedBytes", "processBytesBefore", "processBytes")]] for row in receipt["memory"]], 2))
    if "rewind" in receipt:
        costs, jumps = [], []
        for row in receipt["rewind"]:
            name = [row["shape"], row["route"], number(row["fighters"]), number(row["workers"])]
            costs.append(name + [number(row["keptSteps"]), cell(row, "bytes"), cell(row, "bytesPerStep"),
                *[cell(row, key) for key in ("stepMs", "stepKeptMs", "recordMs", "recordP99Ms", "eachBackMs")], "yes" if row["exact"] else "no"])
            distances = {int(match[1]) for key in row if (match := re.fullmatch(r"(?:back|return|replay)([0-9]+)Ms", key))}
            for distance in sorted(distances):
                jumps.append(name + [number(distance)] + [cell(row, f"{action}{distance}Ms") for action in ("back", "return", "replay")])
        text.append(table(["Fight", "Route", "Fighters", "Workers", "Steps kept", "Buffer B", "B per step", "Step off, ms", "Step on, ms", "Record, ms", "Record p99, ms", "Single step back, ms", "Exact"], costs, 2))
        if jumps:
            text.append(table(["Fight", "Route", "Fighters", "Workers", "Steps back", "Back, ms", "Return, ms", "Replay, ms"], jumps, 2))
    if not text:
        return ""
    return "\n".join(text) + stamp(receipt, receipt["command"] + ", — means unavailable")


def fight_player(results, name, mode):
    receipt = results[f"unity-{name}"]
    extra = fight_costs(receipt) if mode == BACK_TO_BACK else ""
    found = {(row["shape"], row["route"], row["workers"]): row for row in receipt["rows"] if row["mode"] == mode}
    if not found:
        return extra
    shapes = list(dict.fromkeys(shape for shape, _, _ in found))
    columns = sorted({(route, workers) for _, route, workers in found})
    rows = []
    for shape in shapes:
        fighters = next(row["fighters"] for key, row in found.items() if key[0] == shape)
        cells = [found.get((shape, *column)) for column in columns]
        rows.append([shape, number(fighters)] + [f"{ms(row['medianMs'])} ({ms(row['p99Ms'])})" if row else "—" for row in cells])
    names = {"automatic": "`automatic`", "fused": "`fused`", "fused-exact": "`fused`, nothing packed"}
    head = ["Fight", "Fighters"] + [f"{names[route]}, {'no' if workers == 0 else workers} workers" for route, workers in columns]
    if mode == PACED:
        windows = sorted({row.get("windows", 3) for row in found.values()})
        how = "the middle of three stretches of 10 seconds" if windows == [3] else "10-second stretches, count " + ", ".join(map(str, windows))
    else:
        how = f"{receipt['runs']} runs of {receipt['steps']:,} steps"
    return table(head, rows) + stamp(receipt, f"{receipt['command']}, {how}") + (extra and "\n" + extra)


def stamp(receipt, how):
    return f"\nEngine `{receipt['engine'][:8]}`, {receipt['machine']}, {receipt['os']}, {receipt['host']}, {receipt['date']}: {how}\n"


def unity_tracks(results):
    receipt = results["unity-tracks"]
    columns = list(dict.fromkeys((row["workers"], row["shape"]) for row in receipt["rows"]))
    found = {(row["change"], row["kind"], row["workers"], row["shape"]): row for row in receipt["rows"]}
    noise = {column: max(abs(found[("same", "none", *column)][key]) for key in ("gainNsLeast", "gainNsMost")) for column in columns}
    text = []
    for change, first in (("twice", "One more track of"), ("without", "Leaving out")):
        rows = []
        for kind in dict.fromkeys(row["kind"] for row in receipt["rows"] if row["change"] == change):
            cells = [found[(change, kind, *column)] for column in columns]
            rows.append([TRACKS[kind]] + [signed(cell["gainNs"], 1) if clear(cell, noise[column]) else "noise" for column, cell in zip(columns, cells, strict=True)])
        text.append(table([first] + [f"{shape}, {'no' if workers == 0 else workers} workers" for workers, shape in columns], rows))
    whole = "; ".join(f"{shape} with {'no' if workers == 0 else workers} workers {number(found[('same', 'none', workers, shape)]['msBefore'] * 1e6 / found[('same', 'none', workers, shape)]['fighters'])} ns, noise {number(noise[(workers, shape)], 1)} ns" for workers, shape in columns)
    return "\n".join(text) + f"\nOne step of the whole fight, per fighter: {whole}.\n" + stamp(receipt, f"{receipt['command']}, `modes=tracks`, the middle of {receipt['runs']} runs of the player, each {receipt['runsInside']} times {receipt['steps']:,} steps")


def unity_pc_paced(results):
    return fight_player(results, "pc", PACED)


def unity_pc(results):
    return fight_player(results, "pc", BACK_TO_BACK)


def against_net(results, mode):
    receipt = results["unity-pc"]
    if "net" not in receipt:
        return ""
    net = receipt["net"]
    columns = ((".NET", net["rows"], "automatic", 1), ("Unity `automatic`", receipt["rows"], "automatic", 0), (".NET, no `Idle` or events", net["rows"], "fused", 1), ("Unity `fused`", receipt["rows"], "fused", 0))
    found = [{row["shape"]: row for row in rows if (row["mode"], row["route"], row["workers"]) == (mode, route, workers)} for _, rows, route, workers in columns]
    head = [f"{mode.capitalize() if mode == BACK_TO_BACK else 'At ' + mode}, ms"] + [name for name, *_ in columns]
    rows = [[shape] + [ms(column[shape]["medianMs"]) for column in found] for shape in found[1] if all(shape in column for column in found)]
    if not rows:
        return ""
    return table(head, rows) + stamp(receipt, f"{receipt['command']}. .NET is `benchmarks/Fight` on the same PC with {net['host']}")


def unity_pc_net_paced(results):
    return against_net(results, PACED)


def unity_pc_net(results):
    return against_net(results, BACK_TO_BACK)


def unity_phone_paced(results):
    return fight_player(results, "phone", PACED)


def unity_phone(results):
    return fight_player(results, "phone", BACK_TO_BACK)


def steps(receipt):
    workers = sorted({row["workers"] for row in receipt["rows"]})
    cells = {}
    for row in receipt["rows"]:
        cells.setdefault((row["entities"], row["active"]), {})[row["workers"]] = row
    head = ["Entities x timelines on each"]
    for count in workers:
        head += ["One step, " + ("main thread only" if count == 0 else "1 core" if count == 1 else f"{count} cores" if count < 8 else f"{count} workers"), "Per entity"]
    rows = []
    for (entities, active), found in cells.items():
        line = [f"{entities:,} x {active}"]
        for count in workers:
            line += [ms(found[count]["ms"]) + " ms", number(found[count]["ms"] * 1e6 / entities, 1) + " ns"]
        rows.append(line)
    return table(head, rows) + source(receipt)


def loops(results):
    return steps(results["loops"])


def unity_loops(results):
    return steps(results["unity-loops"])


def lazy(results):
    receipt = results["lazy"]
    rows = [(f"{row['duration']:,} ticks", ms(row["everySlotMs"]), ms(row["lazyMs"])) for row in receipt["rows"]]
    return table(("Length of the timelines", "Without lazy ticks, ms", "With lazy ticks, ms"), rows) + source(receipt)


def share(tick, few, every):
    return f"one in {number(max(1, few * 100 / tick if few > tick else every / tick))}"


ON_DEMAND = (
    ("A tick, `PlaybackTable`", lambda row: ms(row["tickMs"]) + " ms"),
    ("A tick, `OnDemandTable`", lambda row: number(row["demandTickMs"] * 1e6) + " ns"),
    ("A tick where 1% start and stop something, `PlaybackTable`", lambda row: ms(row["tickChangedMs"]) + " ms"),
    ("The same, `OnDemandTable`", lambda row: ms(row["demandTickChangedMs"]) + " ms"),
    ("Read `Health` of 1%, and of all", lambda row: f"{ms(row['readFewHealthMs'])}, {ms(row['readAllHealthMs'])} ms"),
    ("Read `Motion` of 1%, and of all", lambda row: f"{ms(row['readFewMotionMs'])}, {ms(row['readAllMotionMs'])} ms"),
    ("Save, go back 8 ticks and play them again, `PlaybackTable`", lambda row: ms(row["backAndAgainMs"]) + " ms"),
    ("`Rewind` 8 ticks and play them again, `OnDemandTable`", lambda row: number(row["demandBackAndAgainMs"] * 1e6) + " ns"),
    ("The same when 1% change on every tick", lambda row: ms(row["demandBackAndAgainChangedMs"]) + " ms"),
    ("Memory of the process, `PlaybackTable`", lambda row: size(row["bytes"])),
    ("Memory of the process, `OnDemandTable`", lambda row: size(row["demandBytes"])),
    ("**Reading `Health` costs a whole tick from**", lambda row: "**" + share(row["tickMs"], row["readFewHealthMs"], row["readAllHealthMs"]) + "**"),
    ("**Reading `Motion` costs a whole tick from**", lambda row: "**" + share(row["tickMs"], row["readFewMotionMs"], row["readAllMotionMs"]) + "**"),
)


def on_demand(results):
    receipt = results["on-demand"]
    return table([""] + [f"{row['entities']:,} x {row['active']}" for row in receipt["rows"]], [[name] + [value(row) for row in receipt["rows"]] for name, value in ON_DEMAND]) + source(receipt)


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
    "readme": readme,
    "fight": fight,
    "fight-paced": fight_paced,
    "fight-parts": fight_parts,
    "fight-tracks": fight_tracks,
    "entity-bytes": entity_bytes,
    "shared-bytes": shared_bytes,
    "fight-rollback": fight_rollback,
    "loops-rollback": loops_rollback,
    "snapshot": snapshot,
    "unity-pc-paced": unity_pc_paced,
    "unity-pc": unity_pc,
    "unity-pc-net-paced": unity_pc_net_paced,
    "unity-pc-net": unity_pc_net,
    "unity-tracks": unity_tracks,
    "unity-phone-paced": unity_phone_paced,
    "unity-phone": unity_phone,
    "unity-loops": unity_loops,
    "unity-rollback": unity_rollback,
    "loops": loops,
    "features": features,
    "lazy": lazy,
    "on-demand": on_demand,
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
