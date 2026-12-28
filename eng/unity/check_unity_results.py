import json
import sys
import xml.etree.ElementTree as tree
from pathlib import Path


def check(report, mode, packs):
    for message in report.iter("message"):
        if "more kinds than Tl allows" in "".join(message.itertext()):
            raise ValueError(f"{mode} exceeded the 64-kind limit and omitted test kinds")
    if mode != "EditMode":
        return
    passed = {case.get("fullname", "") for case in report.iter("test-case") if case.get("result") == "Passed"}
    if packs == "1":
        root = Path(__file__).resolve().parents[2]
        for assembly in [*root.glob("packs/*/*Tests/*.asmdef"), *root.glob("demos/shared/*/*Tests/*.asmdef")]:
            data = json.loads(assembly.read_text(encoding="utf-8"))
            if "Editor" not in data.get("includePlatforms", []):
                continue
            if not any(name.startswith(data.get("rootNamespace", assembly.stem) + ".") for name in passed):
                raise ValueError(f"No passing tests for {assembly.stem}")
        required = Path(__file__).with_name("pack-edit-cases.txt").read_text(encoding="utf-8").splitlines()
        required.append("Tl.Pack.Motion.Tests.MotionSceneTests.TheTimelineCatalogIncludesEveryInstalledPackKind")
    else:
        required = (
            "Tl.Unity.Tracks.Tests.TlTimelineSnapshotTests.KindBearingAndDensePlaybackSnapshotAndRestoreMatchFirstRunBitForBitWithZeroWarmAllocations",
            "Tl.Unity.Record.Tests.TlFrameRecorderTests.RecordsTicksAndPositionsDeterministicallyAndWarnsWithoutGraphics",
        )
    for test in required:
        if test not in passed:
            raise ValueError(f"{mode} needs a passing {test}")


if __name__ == "__main__":
    xml, mode, packs = sys.argv[1:]
    try:
        check(tree.parse(xml).getroot(), mode, packs)
    except ValueError as error:
        sys.exit(str(error))
