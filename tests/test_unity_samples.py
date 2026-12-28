import json
import unittest
from pathlib import Path


PACKAGE = Path(__file__).resolve().parents[1] / "unity/com.tl.unity"
ENTITIES = {"name": "com.unity.entities", "expression": "", "define": "TL_ENTITIES"}
FORCE = "Tl.Demo.ForceDemo"
GAME_TEST = "Tl.Samples.ForceDemo.GameObject.Tests"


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
                for path, data in assemblies.items():
                    if root.name == "LiftCube":
                        self.assertFalse(data.get("defineConstraints"))
                        self.assertNotIn("Unity.Entities", data["references"])
                    elif root.name == "ForceDemo" and path in (root, root / "Tests/GameObject"):
                        expected = FORCE if path == root else GAME_TEST
                        self.assertEqual(expected, data["name"])
                        self.assertEqual([] if path == root else ["UNITY_INCLUDE_TESTS"],
                                         data.get("defineConstraints", []))
                        self.assertFalse(any(ref.startswith(("Unity.Entities", "Unity.Transforms", "Unity.Scenes"))
                                             for ref in data["references"]))
                    else:
                        self.assertIn("TL_ENTITIES", data["defineConstraints"])
                        self.assertIn(ENTITIES, data["versionDefines"])

    def test_force_demo_registration_and_assembly_dependencies(self):
        root = PACKAGE / "Samples~/ForceDemo"
        assemblies = {path.parent: json.loads(path.read_text(encoding="utf-8-sig"))
                      for path in root.rglob("*.asmdef")}
        scripts = {path.name: next(assemblies[parent]["name"] for parent in path.parents if parent in assemblies)
                   for path in root.rglob("*.cs")}
        self.assertEqual({".", "Entities", "Editor", "Tests", "Tests/Editor", "Tests/GameObject"},
                         {path.relative_to(root).as_posix() for path in assemblies})
        self.assertIn(ENTITIES, assemblies[root]["versionDefines"])
        for script in ("TlForce.cs", "ForceClip.cs", "ForceBaking.cs", "ForceKind.cs", "ForceData.cs", "DashWhenFar.cs"):
            self.assertEqual(FORCE, scripts[script], script)
        for script in ("ForceSystem.cs", "DashWhenFarSystem.cs", "FollowCamera.cs", "ForceOverlay.cs"):
            self.assertEqual(FORCE + ".Entities", scripts[script], script)
        self.assertEqual(GAME_TEST, scripts["ForceGameObjectTests.cs"])
        self.assertIn(FORCE, assemblies[root / "Entities"]["references"])
        self.assertIn(FORCE + ".Entities", assemblies[root / "Editor"]["references"])
        constrained = {data["name"] for data in assemblies.values() if "TL_ENTITIES" in data.get("defineConstraints", [])}
        for path in (root, root / "Tests/GameObject"):
            self.assertFalse(set(assemblies[path]["references"]) & constrained)
        self.assertIn(FORCE, assemblies[root / "Tests/GameObject"]["references"])
