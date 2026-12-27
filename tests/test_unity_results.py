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

    def test_core_needs_the_snapshot_and_recording_with_test_kinds(self):
        snapshot = tree.SubElement(self.report, "test-case", fullname="Tl.Unity.Tracks.Tests.TlTimelineSnapshotTests.KindBearingAndDensePlaybackSnapshotAndRestoreMatchFirstRunBitForBitWithZeroWarmAllocations", result="Passed")
        tree.SubElement(self.report, "test-case", fullname="Tl.Unity.Record.Tests.TlFrameRecorderTests.RecordsTicksAndPositionsDeterministicallyAndWarnsWithoutGraphics", result="Passed")
        check(self.report, "EditMode", "0")
        snapshot.set("result", "Skipped")
        with self.assertRaisesRegex(ValueError, "Snapshot"):
            check(self.report, "EditMode", "0")

    def test_all_pack_run_needs_every_pack_suite(self):
        catalog = tree.SubElement(self.report, "test-case", fullname="Tl.Pack.Motion.Tests.MotionSceneTests.TheTimelineCatalogIncludesEveryInstalledPackKind", result="Skipped")
        cases = (Path(__file__).resolve().parents[1] / "eng/unity/pack-edit-cases.txt").read_text(encoding="utf-8").splitlines()
        self.assertEqual(40, len({name for name in cases if name.startswith(("TlPacks.Tests.PackAdapterTests.", "TlPacks.Motion.Tests.MotionAdapterTests."))}))
        for name in cases:
            tree.SubElement(self.report, "test-case", fullname=name, result="Passed")
        with self.assertRaisesRegex(ValueError, "EveryInstalledPackKind"):
            check(self.report, "EditMode", "1")
        catalog.set("result", "Passed")
        check(self.report, "EditMode", "1")
        anchor = next(case for case in self.report if case.get("fullname").endswith("ReusedActorStartsStepOnTheResetTick(50.0f)"))
        anchor.set("result", "Skipped")
        with self.assertRaisesRegex(ValueError, "ReusedActor"):
            check(self.report, "EditMode", "1")
        anchor.set("result", "Passed")
        for case in self.report:
            if case.get("fullname").startswith("Tl.Pack.Stats."):
                case.set("result", "Skipped")
        with self.assertRaisesRegex(ValueError, "No passing tests for Tl.Pack"):
            check(self.report, "EditMode", "1")
