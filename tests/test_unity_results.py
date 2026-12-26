import sys
import unittest
import xml.etree.ElementTree as tree
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "eng" / "unity"))
from check_unity_results import check


class UnityResultsTests(unittest.TestCase):
    def setUp(self):
        self.report = tree.Element("test-run")
        tree.SubElement(self.report, "test-case", fullname="Timeline.Play", result="Passed")

    def test_kind_limit_fails_even_when_playback_passes(self):
        case = tree.SubElement(self.report, "test-case", fullname="Timeline.Bake", result="Skipped")
        reason = tree.SubElement(case, "reason")
        message = tree.SubElement(reason, "message")
        message.text = "Requires a real graphics device"
        check(self.report, "PlayMode", "0")
        message.text = "This project has more kinds than Tl allows, so test kinds are left out"
        for mode in ("EditMode", "PlayMode"):
            with self.subTest(mode=mode), self.assertRaisesRegex(ValueError, "64-kind"):
                check(self.report, mode, "0")

    def test_all_pack_run_needs_every_pack_suite(self):
        for assembly in (Path(__file__).resolve().parents[1] / "packs").glob("*/Tests/*.asmdef"):
            tree.SubElement(self.report, "test-case", fullname=f"{assembly.stem}.Library.Run", result="Passed")
        check(self.report, "EditMode", "1")
        self.report[-1].set("result", "Skipped")
        with self.assertRaisesRegex(ValueError, "No passing tests for Tl.Pack"):
            check(self.report, "EditMode", "1")
