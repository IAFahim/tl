import importlib.util
import unittest
from pathlib import Path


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
