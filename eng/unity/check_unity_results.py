import sys
import xml.etree.ElementTree as tree
from pathlib import Path


def check(report, mode, packs):
    for message in report.iter("message"):
        if "more kinds than Tl allows" in "".join(message.itertext()):
            raise ValueError(f"{mode} exceeded the 64-kind limit and omitted test kinds")
    if mode == "EditMode" and packs == "1":
        passed = [case.get("fullname", "") for case in report.iter("test-case") if case.get("result") == "Passed"]
        for assembly in (Path(__file__).resolve().parents[2] / "packs").glob("*/Tests/*.asmdef"):
            if not any(name.startswith(assembly.stem + ".") for name in passed):
                raise ValueError(f"No passing tests for {assembly.stem}")


if __name__ == "__main__":
    xml, mode, packs = sys.argv[1:]
    try:
        check(tree.parse(xml).getroot(), mode, packs)
    except ValueError as error:
        sys.exit(str(error))
