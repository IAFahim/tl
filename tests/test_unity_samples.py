import json
import re
import unittest
from pathlib import Path


PACKAGE = Path(__file__).resolve().parents[1] / "unity/com.tl.unity"
ENTITIES = {"name": "com.unity.entities", "expression": "", "define": "TL_ENTITIES"}
FORCE = "Tl.Demo.ForceDemo"
GAME_HOST = FORCE + ".GameObject"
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
                    elif root.name == "ForceDemo" and path == root:
                        self.assertEqual(FORCE, data["name"])
                        self.assertFalse(data.get("defineConstraints"))
                        self.assertIn(ENTITIES, data["versionDefines"])
                        self.assertIn("Unity.Entities", data["references"])
                        self.assertFalse(set(data["references"]) & {"Unity.Transforms", "Unity.Scenes", "Unity.Entities.Hybrid"})
                    elif root.name == "ForceDemo" and path in (root / "GameObject", root / "Tests/GameObject"):
                        expected = GAME_HOST if path == root / "GameObject" else GAME_TEST
                        self.assertEqual(expected, data["name"])
                        self.assertEqual([] if expected == GAME_HOST else ["UNITY_INCLUDE_TESTS"],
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
        self.assertEqual({".", "GameObject", "Entities", "Editor", "Tests", "Tests/Editor", "Tests/GameObject"},
                         {path.relative_to(root).as_posix() for path in assemblies})
        self.assertIn(ENTITIES, assemblies[root]["versionDefines"])
        for script in root.rglob("*.cs"):
            if scripts[script.name] in (FORCE, GAME_HOST, GAME_TEST):
                source = script.read_text(encoding="utf-8-sig")
                if scripts[script.name] == FORCE:
                    source = re.sub(r"(?ms)^#if TL_ENTITIES$.*?^#endif$", "", source)
                source = re.sub(r'"[^"]*"', "", source)
                self.assertNotRegex(source, r"\bUnity\.(?:Entities|Transforms|Scenes)\b|\bIComponentData\b|\bIBufferElementData\b", script)
        self.assertEqual(GAME_HOST, scripts["TlForce.cs"])
        for script in ("ForceClip.cs", "ForceBaking.cs", "ForceKind.cs", "ForceData.cs", "DashWhenFar.cs"):
            self.assertEqual(FORCE, scripts[script], script)
        for script in ("ForceSystem.cs", "DashWhenFarSystem.cs", "FollowCamera.cs", "ForceOverlay.cs"):
            self.assertEqual(FORCE + ".Entities", scripts[script], script)
        self.assertEqual(GAME_TEST, scripts["ForceGameObjectTests.cs"])
        self.assertIn(FORCE, assemblies[root / "Entities"]["references"])
        self.assertIn(FORCE + ".Entities", assemblies[root / "Editor"]["references"])
        constrained = {data["name"] for data in assemblies.values() if "TL_ENTITIES" in data.get("defineConstraints", [])}
        for path in (root, root / "GameObject", root / "Tests/GameObject"):
            self.assertFalse(set(assemblies[path]["references"]) & constrained)
        self.assertIn(FORCE, assemblies[root / "GameObject"]["references"])
        self.assertIn(GAME_HOST, assemblies[root / "Tests/GameObject"]["references"])
        self.assertIn(FORCE, assemblies[root / "Tests/GameObject"]["references"])
