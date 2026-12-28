import importlib.util
import json
import sys
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch


ROOT = Path(__file__).resolve().parents[1]
REPORT = ROOT / "benchmarks" / "report"


def module(name):
    spec = importlib.util.spec_from_file_location(name, REPORT / f"{name}.py")
    loaded = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(loaded)
    return loaded


MEASURE = module("measure")
RENDER = module("render")
RESULTS = RENDER.load()
OWN = {name: receipt for name, receipt in RESULTS.items() if name in MEASURE.SECTIONS}
THREADED = {"fight", "loops"}
AGAINST_ITSELF = {"fight-tracks"}


PLAYER = module("player")
ENGINE = "01234567" * 5
BUILD = "tl.unity aabbccdd, its engine tl 01234567, rules tl 89abcdef, player 12345678, entry buffers as generated"
HOST = {"device": "Test", "processors": 8, "system": "Android", "unity": "7", "backend": "IL2CPP", "burst": 1}
CHECK = "CHECK automatic duel same as .NET at 8 steps up to 1200"
DONE = "DONE failures=0"
FIGHT = {"route": "automatic", "shape": "duel", "fighters": 2}
RESULT = dict(FIGHT, workers=0, runs=5, steps=1200, managedBytes=0, medianMs=1, p99Ms=2)
TRACK = dict(RESULT, change="same", warmSteps=300, ms=1, msBefore=2, packed=1, packedBefore=1, libraryBytes=32, libraryBytesBefore=16)
MEMORY = dict(FIGHT, steps=300, tlBytesPerFighter=82, gameBytesPerFighter=16, managedBytes=-1, processBytesBefore=-1, processBytes=512)
REWIND = dict(FIGHT, workers=0, keptSteps=200, exact=1, stepMs=1, stepKeptMs=2, bytes=5000, bytesPerStep=24, back40Ms=3, replay40Ms=4)


def record(kind, **values):
    return kind + " " + json.dumps(values)


def log(*lines):
    return "\n".join("FIGHT " + line for line in (record("HOST", **HOST, build=BUILD), CHECK, *lines, DONE))


class FightReportTests(unittest.TestCase):
    def read(self, text, name="phone", engine=ENGINE):
        with tempfile.TemporaryDirectory() as folder:
            file = Path(folder) / "fight.log"
            file.write_text(text, encoding="utf-8-sig")
            with patch.object(PLAYER, "RESULTS", file.parent), patch.object(sys, "argv", ["player.py", name, str(file), engine, "2026-12-27"]):
                PLAYER.main()
            receipt = json.loads((file.parent / f"unity-{name}.json").read_text(encoding="utf-8"))
            text = (ROOT / "docs/performance.md").read_text(encoding="utf-8")
            page = RENDER.render(text, {**RESULTS, f"unity-{name}": receipt})
            return receipt, page

    def test_only_one_successful_run_and_matching_check_can_back_a_row(self):
        timing = record("RESULT", **RESULT)
        good = log(timing)
        for bad in (
            good + "\n" + log(record("REWIND", **dict(REWIND, exact=0))).replace(DONE, "DONE failures=1"),
            good + "\n" + good, good + "\nFIGHT DONE failures=1", good.replace(DONE, "DONE failures=01"),
            good.replace(DONE, ""), good.replace(CHECK, CHECK + ", but dropped 1 request"),
            good.replace("8 steps up to 1200", "1 steps up to 1"), log(CHECK, timing),
            log(timing, timing), log("FAILED Burst", timing), log(record("REWIND", **dict(REWIND, exact=0))),
            log(record("RESULT", **dict(RESULT, shape="battle", fighters=10000))),
            log(record("RESULT", **dict(RESULT, fighters=10000))),
            log(record("REWIND", **dict(REWIND, replay500Ms=3))),
            log(record("RESULT", **dict(RESULT, version="fused"))),
            log(record("FRAMES", **dict(RESULT, fromSecond=10))),
            log(record("RESULT", **dict(RESULT, device="Somewhere else"))),
            log(record("MEMORY", **dict(MEMORY, route="fused"))), log(record("REWIND", **dict(REWIND, shape="pack", fighters=24))),
            log(record("FRAMES", **dict(RESULT, route="fused-exact", fromSecond=0))),
            log(record("TRACK", **dict(RESULT, change="without-glow")), timing),
        ):
            with self.subTest(log=bad), self.assertRaises(SystemExit):
                self.read(bad)
        with self.assertRaises(SystemExit):
            self.read(good, engine="f" * 40)

    def test_track_changes_need_their_own_check_on_every_build(self):
        first = record("TRACK", **TRACK)
        second = record("TRACK", **dict(TRACK, change="twice-glow"))
        check = CHECK.replace("automatic ", "automatic twice-glow ")
        full = log(check, first, second)
        self.assertEqual(2, len(PLAYER.tracks([full])["rows"]))
        for other in (log(first, second), full, full.replace("aabbccdd", "12348765"), log(check, first)):
            with self.subTest(other=other), self.assertRaises(SystemExit):
                PLAYER.tracks([full, other])

    def test_check_and_tracks_can_each_check_the_control_once(self):
        first = record("TRACK", **TRACK)
        second = record("TRACK", **dict(TRACK, change="twice-glow"))
        check = CHECK.replace("automatic ", "automatic twice-glow ")
        timing = record("RESULT", **RESULT)
        combined = log(timing, CHECK, check, first, second)
        tracks = PLAYER.tracks([combined])
        self.assertEqual(PLAYER.tracks([log(check, first, second)])["rows"], tracks["rows"])
        self.assertEqual(tracks["rows"], PLAYER.tracks([log(check, first, second, CHECK)])["rows"])
        self.assertEqual(2, tracks["checks"])
        self.assertEqual([CHECK[6:], CHECK[6:], check[6:]], tracks["parity"])
        self.assertEqual(PLAYER.player(log(timing))["rows"], PLAYER.player(combined)["rows"])
        self.assertEqual(1, len(PLAYER.tracks([log(CHECK, first)])["rows"]))
        for bad in (
            log(CHECK, CHECK, first), log(CHECK, check, check, first, second),
            log(CHECK, check, first), log(CHECK, check, second), log(CHECK, first, second),
            log(CHECK, first, first), log(CHECK, check, first, second, record("TRACK", **dict(TRACK, workers=1))),
            log(CHECK, check, first, second, CHECK.replace("automatic", "fused")),
            log(CHECK, check, first, second, check.replace("same as", "DIFFERS from")),
        ):
            with self.subTest(log=bad), self.assertRaises(SystemExit):
                PLAYER.tracks([bad])

    def test_storage_without_timing_keeps_only_the_measured_distances(self):
        for name in ("phone", "pc"):
            receipt, page = self.read(log(record("MEMORY", **MEMORY), record("REWIND", **REWIND)), name)
            self.assertEqual(BUILD, receipt["build"])
            self.assertEqual([], receipt["rows"])
            self.assertNotIn("runs", receipt)
            self.assertEqual([MEMORY], receipt["memory"])
            self.assertEqual([REWIND], receipt["rewind"])
            self.assertIn("| duel | automatic | 2 | 300 | 82 | 16 | — | — | 512 |", page)
            self.assertIn("| duel | automatic | 2 | 0 | 40 | 3.00 | — | 4.00 |", page)
            self.assertIn("| duel | automatic | 2 | 0 | 200 | 5,000 | 24.0 | 1.00 | 2.00 | — | — | — | yes |", page)
            own = page.split(f"<!-- measured: unity-{name}.")[1].split("<!-- /measured -->")[0]
            self.assertNotIn("| duel | automatic | 2 | 0 | 500 |", own)

    def test_checked_subsets_keep_zero_allocations_separate_from_unknown_values(self):
        same = dict(FIGHT, steps=300, managedBytes=0, tlBytesPerFighter=0)
        receipt, page = self.read(log(record("MEMORY", **same)))
        self.assertNotIn("rewind", receipt)
        self.assertIn("| duel | automatic | 2 | 300 | 0 | — | 0 | — | — |", page)
        larger = dict(REWIND, shape="battle", fighters=10000, keptSteps=1000, back1000Ms=5)
        receipt, page = self.read(log(CHECK.replace("duel", "battle"), record("REWIND", **REWIND), record("REWIND", **larger)))
        self.assertNotIn("memory", receipt)
        self.assertIn("| battle | automatic | 10,000 | 0 | 1,000 | 5.00 | — | — |", page)
        self.assertNotIn("| duel | automatic | 2 | 0 | 1,000 |", page)

    def test_raw_and_console_logs_keep_timing_only_and_mixed_receipts(self):
        timing = record("RESULT", **RESULT)
        plain = log(timing).replace("FIGHT ", "")
        receipt, page = self.read(plain)
        self.assertEqual(5, receipt["runs"])
        self.assertIn("| duel | 2 | 1.00 (2.00) |", page)
        self.assertNotIn("memory", receipt)
        frame = record("FRAMES", **dict(RESULT, fromSecond=0))
        mixed, page = self.read(log(timing, frame, record("MEMORY", **MEMORY), record("REWIND", **REWIND)))
        self.assertEqual(2, len(mixed["rows"]))
        self.assertIn("Steps kept", page)
        self.assertEqual(mixed["rows"][1:], self.read(log(frame))[0]["rows"])


class PerformancePageTests(unittest.TestCase):
    def test_every_block_is_what_the_receipts_say(self):
        for page in RENDER.PAGES:
            text = (ROOT / page).read_text(encoding="utf-8")
            self.assertEqual(text, RENDER.render(text, RESULTS), f"{page} is stale: run python3 benchmarks/report/render.py")

    def test_every_block_is_on_a_page(self):
        found = {name for page in RENDER.PAGES for _, name, _ in RENDER.BLOCK.findall((ROOT / page).read_text(encoding="utf-8"))}
        self.assertEqual(set(RENDER.BLOCKS), found)

    def test_every_table_has_a_receipt_from_one_engine_and_one_machine(self):
        self.assertEqual(set(MEASURE.SECTIONS), set(OWN))
        for field in ("machine", "host"):
            self.assertEqual(1, len({receipt[field] for name, receipt in OWN.items() if name not in AGAINST_ITSELF}), f"measure everything again: more than one {field}")
        for tables in (THREADED, set(OWN) - THREADED - AGAINST_ITSELF):
            self.assertEqual(1, len({OWN[name]["engine"] for name in tables}), f"measure everything again: more than one engine in {sorted(tables)}")
        for name in AGAINST_ITSELF:
            self.assertIn(OWN[name]["engine"], {receipt["engine"] for other, receipt in OWN.items() if other not in AGAINST_ITSELF}, f"measure {name} again: no other table has its engine")
        for name, receipt in RESULTS.items():
            self.assertRegex(receipt["engine"], "^[0-9a-f]{40}$", name)
            for field in ("date", "machine", "os", "command", "rows"):
                self.assertTrue(receipt[field], f"{name} has no {field}")

    def test_the_named_blocks_add_up_to_what_the_system_allocated(self):
        for name in ("fight-bytes", "loops-bytes"):
            for row in RESULTS[name]["rows"]:
                self.assertAlmostEqual(1, sum(part["bytes"] for part in row["parts"]) / row["allocated"], delta=0.005, msg=f"{name} {row['scene']}")

    def test_every_kind_of_track_is_measured_against_the_same_fight(self):
        rows = RESULTS["fight-tracks"]["rows"]
        shapes = {row["shape"] for row in rows}
        self.assertEqual({(shape, "same", "none") for shape in shapes} | {(shape, "twice", kind) for shape in shapes for kind in RENDER.TRACKS}, {(row["shape"], row["change"], row["kind"]) for row in rows if row["change"] != "without"})
        for row in rows:
            self.assertGreater(row["runs"], 0)
            self.assertLessEqual(row["gainNsLeast"], row["gainNs"])
            self.assertLessEqual(row["gainNs"], row["gainNsMost"])

    def test_unity_plays_every_kind_of_track_against_the_same_fight(self):
        receipt = RESULTS["unity-tracks"]
        rows = receipt["rows"]
        places = {(row["workers"], row["shape"]) for row in rows}
        left_out = {row["kind"] for row in RESULTS["fight-tracks"]["rows"] if row["change"] == "without"}
        cases = {("same", "none")} | {("twice", kind) for kind in RENDER.TRACKS} | {("without", kind) for kind in left_out}
        self.assertEqual({(*place, *case) for place in places for case in cases}, {(row["workers"], row["shape"], row["change"], row["kind"]) for row in rows})
        self.assertEqual(len(rows), len(places) * len(cases))
        self.assertEqual(receipt["checks"], len({row["shape"] for row in rows}) * len(cases))
        self.assertGreaterEqual(receipt["runs"], 5)
        for row in rows:
            self.assertLessEqual(row["gainNsLeast"], row["gainNs"])
            self.assertLessEqual(row["gainNs"], row["gainNsMost"])

    def test_a_warm_step_allocates_nothing(self):
        for row in RESULTS["loops"]["rows"]:
            self.assertEqual(0, row["allocated"], row)
        for row in RESULTS["fight"]["rows"]:
            for arm in row["arms"]:
                if arm["arm"] == "packed":
                    self.assertEqual(0, arm["allocatedBytes"] // row["steps"], f"{row['shape']} {row['case']}")


if __name__ == "__main__":
    unittest.main()
