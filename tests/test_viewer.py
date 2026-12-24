import copy
import json
import struct
import subprocess
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
VIEWER = ROOT / "tools" / "Tl.Playground" / "Playground" / "wwwroot" / "viewer"
GOLDEN_INSPECT = ROOT / "tools" / "Tl.Bake.Tests" / "golden" / "inspect.json"
GOLDEN_FIXTURES = ROOT / "tools" / "Tl.Bake.Tests" / "golden" / "fixtures"
RENDER = ROOT / "tests" / "viewer" / "render.js"
NOT_AN_INSPECTION = "This is not the output of tl --inspect."


def render(*calls):
    page = (VIEWER / "index.html").read_text(encoding="utf-8")
    files = [{side: json.dumps(document) for side, document in call.items()} for call in calls]
    done = subprocess.run(["node", str(RENDER)], input=json.dumps([page, *files]), capture_output=True, text=True, check=True, timeout=60)
    return json.loads(done.stdout)


def places(value, path=()):
    if isinstance(value, (dict, list)):
        for key, child in value.items() if isinstance(value, dict) else enumerate(value):
            yield from places(child, (*path, key))
    else:
        yield path


def with_value(document, path, value):
    changed = copy.deepcopy(document)
    parent = changed
    for key in path[:-1]:
        parent = parent[key]
    parent[path[-1]] = value
    return changed


class ViewerTests(unittest.TestCase):
    def test_viewer_page_exists_and_is_self_contained(self):
        page = (VIEWER / "index.html").read_text(encoding="utf-8")
        self.assertNotIn("<script src=", page)
        self.assertNotIn("<link ", page)
        for marker in ("schemaVersion", "examples/dance.json", "examples/dance-edited.json", "examples/inspect.json"):
            self.assertIn(marker, page)

    @unittest.skipUnless(
        GOLDEN_FIXTURES.is_dir(),
        "golden .tlb fixtures ship with the tlb1-layout-spec workstream (PR #421); this guard activates once both merge",
    )
    def test_computed_tlb1_layout_matches_golden_fixture_bytes(self):
        for name in ("minimal", "blended"):
            with self.subTest(fixture=name):
                doc = json.loads((GOLDEN_FIXTURES / f"{name}.inspect.json").read_text(encoding="utf-8"))
                blob = (GOLDEN_FIXTURES / f"{name}.tlb").read_bytes()
                magic, version = struct.unpack_from("<II", blob, 0)
                self.assertEqual(magic, 0x31424C54)
                self.assertEqual(version, 5)
                loops, duration, _tracks, stage_count, pair_count = struct.unpack_from("<IIIII", blob, 8)
                pair_off, stage_off, pool_off, frame_off, hot_len, total = struct.unpack_from("<IIIIII", blob, 28)

                self.assertEqual(duration, doc["header"]["duration"])
                self.assertEqual(loops, 1 if doc["header"]["looping"] else 0)
                self.assertEqual(stage_count, len(doc["stages"]))
                self.assertEqual(pair_count, len(doc["pairs"]))

                steps = sum(len(s["steps"]) for s in doc["stages"])
                self.assertEqual(pair_off, 64)
                self.assertEqual(stage_off, 64 + 48 * pair_count)
                steps_end = stage_off + 16 * stage_count + 8 * steps
                self.assertEqual(pool_off, (steps_end + 15) & ~15)

                cursor = pool_off
                for i, pair in enumerate(doc["pairs"]):
                    entry = 64 + 48 * i
                    rel_track = struct.unpack_from("<I", blob, entry + 12)[0]
                    rel_clip = struct.unpack_from("<I", blob, entry + 24)[0]
                    track_start = cursor
                    clip_start = (track_start + pair["pools"]["trackValueBytes"] + 15) & ~15
                    clip_end = clip_start + pair["pools"]["clipValueBytes"]
                    self.assertEqual(entry + rel_track, track_start)
                    self.assertEqual(entry + rel_clip, clip_start)
                    cursor = (clip_end + 15) & ~15
                self.assertEqual(frame_off, cursor)
                self.assertEqual(hot_len, frame_off + 24 * steps)
                self.assertLessEqual(hot_len, total)

                expected_program = stage_off + 16 * stage_count
                expected_slot = frame_off
                for i, stage in enumerate(doc["stages"]):
                    prog_off, prog_count = struct.unpack_from("<II", blob, stage_off + 16 * i + 8)
                    self.assertEqual(prog_off, expected_program)
                    self.assertEqual(prog_count, len(stage["steps"]))
                    for step in stage["steps"]:
                        slot_addr, step_pair = struct.unpack_from("<II", blob, expected_program)
                        self.assertEqual(slot_addr, expected_slot)
                        self.assertEqual(step_pair, step["pair"])
                        expected_program += 8
                        expected_slot += 24

    def test_bundled_static_example_is_the_committed_inspect_golden(self):
        bundled = (VIEWER / "examples" / "inspect.json").read_bytes()
        self.assertEqual(bundled, GOLDEN_INSPECT.read_bytes())

    def test_every_bundled_example_is_used_by_the_page(self):
        page = (VIEWER / "index.html").read_text(encoding="utf-8")
        written = json.loads(GOLDEN_INSPECT.read_text(encoding="utf-8"))["schemaVersion"]
        for example in sorted((VIEWER / "examples").iterdir()):
            with self.subTest(example=example.name):
                self.assertIn(f"examples/{example.name}", page)
                self.assertEqual(json.loads(example.read_text(encoding="utf-8"))["schemaVersion"], written)

    def test_every_example_and_fixture_is_drawn(self):
        files = [*sorted((VIEWER / "examples").iterdir()), *sorted(GOLDEN_FIXTURES.glob("*.inspect.json"))]
        documents = [json.loads(file.read_text(encoding="utf-8")) for file in files]
        for file, document, drawn in zip(files, documents, render(*({"before": d} for d in documents)), strict=True):
            with self.subTest(file=file.name):
                self.assertEqual(drawn["banners"], [])
                self.assertIn("<svg", drawn["html"])
                self.assertIn(f"tick 0/{document['header']['duration'] - 1}", drawn["html"])
                for leak in ("undefined", "NaN", "[object"):
                    self.assertNotIn(leak, drawn["html"])

    def test_no_field_of_a_file_reaches_the_page_as_markup(self):
        document = json.loads(GOLDEN_INSPECT.read_text(encoding="utf-8"))
        document["markers"] = [{"tick": 2, "size": 4, "key": "0x1"}]
        document["texts"] = [{"slot": 0, "text": "hello"}]
        paths = list(places(document))
        hostile = [with_value(document, path, "<img src=x onerror=alert(1)>") for path in paths]
        drawn = render(*({"before": h} for h in hostile), *({"before": document, "after": h} for h in hostile))
        for path, result in zip(paths * 2, drawn, strict=True):
            with self.subTest(path=path):
                self.assertNotIn("<img", result["html"])

    def test_files_that_are_not_an_inspection_get_a_message(self):
        document = json.loads(GOLDEN_INSPECT.read_text(encoding="utf-8"))
        broken = [None, [], {}, {**document, "header": None}, {**document, "pairs": [{}]}, {**document, "stages": [{"start": 0, "end": 1}]},
                  with_value(document, ("header", "duration"), -1), with_value(document, ("header", "duration"), 1.5)]
        for file, drawn in zip(broken, render(*({"before": b} for b in broken)), strict=True):
            with self.subTest(file=json.dumps(file)[:60]):
                self.assertEqual(drawn["banners"], [NOT_AN_INSPECTION])
                self.assertNotIn("<svg", drawn["html"])

    def test_compare_shows_every_kind_of_change_the_output_holds(self):
        document = json.loads(GOLDEN_INSPECT.read_text(encoding="utf-8"))
        marked = {**document, "markers": [{"tick": 2, "size": 4, "key": "0x1"}]}
        header = [with_value(document, ("header", name), value) for name, value in
                  (("duration", 21), ("looping", True), ("nextId", 7), ("channel", 3), ("hold", True))]
        same, *changed = render({"before": document, "after": document}, *({"before": document, "after": a} for a in (*header, marked)))
        self.assertIn("The timing is the same.", same["html"])
        for name, drawn in zip(("duration", "looping", "nextId", "channel", "hold", "markers"), changed, strict=True):
            with self.subTest(change=name):
                self.assertNotIn("The timing is the same.", drawn["html"])
                self.assertIn(name, drawn["html"])


if __name__ == "__main__":
    unittest.main()
