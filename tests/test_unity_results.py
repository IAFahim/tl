import sys
import unittest
import xml.etree.ElementTree as tree
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "eng" / "unity"))
from check_unity_results import check


class UnityResultsTests(unittest.TestCase):
    def setUp(self):
        self.report = tree.Element("test-run")
        tree.SubElement(self.report, "test-case", fullname="TlUiPackage.Tests.Panel.Show", result="Passed")

    def test_kind_limit_fails_even_when_ui_passes(self):
        case = tree.SubElement(self.report, "test-case", fullname="Timeline.Bake", result="Skipped")
        reason = tree.SubElement(case, "reason")
        message = tree.SubElement(reason, "message")
        message.text = "Requires a real graphics device"
        check(self.report, "PlayMode", True, "0")
        message.text = "This project has more kinds than Tl allows, so test kinds are left out"
        for mode in ("EditMode", "PlayMode"):
            for ui in (True, "0"):
                with self.subTest(mode=mode, ui=ui), self.assertRaisesRegex(ValueError, "64-kind"):
                    check(self.report, mode, ui, "0")

    def test_pack_and_regular_ui_require_separate_passes(self):
        with self.assertRaisesRegex(ValueError, "UI pack tests"):
            check(self.report, "PlayMode", True, "ui")
        tree.SubElement(self.report, "test-case", fullname="TlUiPackage.Tests.Packs.Views.Bag", result="Passed")
        check(self.report, "PlayMode", True, "ui")
        self.report[0].set("result", "Skipped")
        with self.assertRaisesRegex(ValueError, "Skipped"):
            check(self.report, "PlayMode", True, "ui")
        self.report.remove(self.report[0])
        with self.assertRaisesRegex(ValueError, "TlUiPackage.Tests"):
            check(self.report, "PlayMode", True, "ui")

    def test_all_pack_run_needs_every_pack_suite(self):
        for assembly in (Path(__file__).resolve().parents[1] / "packs").glob("*/Tests/*.asmdef"):
            tree.SubElement(self.report, "test-case", fullname=f"{assembly.stem}.Library.Run", result="Passed")
        check(self.report, "EditMode", False, "1")
        self.report[-1].set("result", "Skipped")
        with self.assertRaisesRegex(ValueError, "No passing tests for Tl.Pack"):
            check(self.report, "EditMode", False, "1")

    def test_editor_requires_editor_tests(self):
        with self.assertRaisesRegex(ValueError, "EditorTests"):
            check(self.report, "EditMode", True, "0")
        tree.SubElement(self.report, "test-case", fullname="TlUiPackage.EditorTests.Menu.Add", result="Passed")
        check(self.report, "EditMode", True, "0")
