import json
import unittest
from pathlib import Path


PACKAGE = Path(__file__).resolve().parents[1] / "unity/com.tl.unity"


class UnitySampleTests(unittest.TestCase):
    def test_package_imports_select_their_host_at_the_assembly_boundary(self):
        samples = json.loads((PACKAGE / "package.json").read_text())["samples"]
        for sample in samples:
            root = PACKAGE / sample["path"]
            with self.subTest(sample=root.name):
                scripts = list(root.rglob("*.cs"))
                self.assertTrue(scripts)
                assemblies = {path.parent: json.loads(path.read_text(encoding="utf-8-sig"))
                              for path in root.rglob("*.asmdef")}
                for script in scripts:
                    self.assertTrue(any(parent in assemblies for parent in script.parents), script)
                for data in assemblies.values():
                    if root.name == "LiftCube":
                        self.assertFalse(data.get("defineConstraints"))
                        self.assertNotIn("Unity.Entities", data["references"])
                    else:
                        self.assertIn("TL_ENTITIES", data["defineConstraints"])
                        self.assertIn({"name": "com.unity.entities", "expression": "", "define": "TL_ENTITIES"},
                                      data["versionDefines"])
