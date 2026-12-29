import json
import os
import subprocess
import tempfile
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
PACKS = ROOT / "packs"
SHARED = ROOT / "demos" / "shared"
HOST_PACKAGE = "com.tl.unity"
HOST_DEFINE = "TL_PACK_UNITY"
TEST_DEFINE = "UNITY_INCLUDE_TESTS"
HOST_ASSEMBLIES = {
    "Tl.Core",
    "Tl.Unity",
    "Tl.Unity.Bake",
    "Tl.Unity.Tracks",
    "Tl.Unity.Tracks.Editor",
    "Unity.Timeline",
    "Unity.Timeline.Editor",
    "Unity.Mathematics",
    "Unity.Transforms",
    "Unity.Entities.Hybrid",
    "Tl.Unity.Editor",
    "Tl.Unity.Testing",
    "Unity.Burst",
    "Unity.Collections",
    "Unity.Entities",
}
TEST_RUNNER_ASSEMBLIES = {"UnityEngine.TestRunner", "UnityEditor.TestRunner"}
ENTITIES_ASSEMBLIES = {"Unity.Entities", "Unity.Entities.Hybrid"}


def pack_folders():
    return sorted((path.parent for root in (PACKS, SHARED) for path in root.glob("*/package.json")), key=lambda pack: pack.name)


def dotnet_folder(pack):
    return PACKS / "Motion.DotNet" if pack.name == "Motion" else pack


def assemblies(pack):
    return {path: json.loads(path.read_text(encoding="utf-8")) for path in sorted(pack.rglob("*.asmdef")) if not is_adapter(pack, path)}


def is_adapter(pack, path):
    return path.relative_to(pack).parts[0].startswith(("Tl.Unity.", "Samples~"))


def code_folder(pack):
    return pack / f"Tl.Pack.{pack.name}" if pack.name == "Motion" else pack


def test_folder(pack):
    return f"Tl.Pack.{pack.name}.Tests" if pack.name == "Motion" else "Tests"


ASSEMBLIES = {path: data for pack in pack_folders() for path, data in assemblies(pack).items()}
BY_NAME = {data["name"]: data for data in ASSEMBLIES.values()}
PACKAGES = {json.loads((pack / "package.json").read_text(encoding="utf-8"))["name"] for pack in pack_folders()}


def label(path):
    return path.relative_to(ROOT).as_posix()


def is_test(path):
    return any(part == "Tests" or part.endswith(".Tests") for part in path.relative_to(ROOT).parts[:-1])


def needs_host(data):
    return any(
        needs_host(BY_NAME[reference]) if reference in BY_NAME else reference not in TEST_RUNNER_ASSEMBLIES
        for reference in data["references"]
    )


def host_defines(data):
    return [entry for entry in data.get("versionDefines", []) if entry["name"] == HOST_PACKAGE]


def active(packages, tests=True):
    result = {}
    for path, data in ASSEMBLIES.items():
        defines = {entry["define"] for entry in data.get("versionDefines", []) if entry["name"] in packages}
        if tests:
            defines.add(TEST_DEFINE)
        if set(data.get("defineConstraints", [])) <= defines:
            result[path] = data
    return result


def unresolved(compiled, supplied):
    known = {data["name"] for data in compiled.values()} | TEST_RUNNER_ASSEMBLIES | supplied
    return [
        f"{label(path)} references {reference}"
        for path, data in compiled.items()
        for reference in data["references"]
        if reference not in known
    ]


class PackAssemblyTests(unittest.TestCase):
    def test_pack_and_adapter_assembly_layout(self):
        self.assertEqual(["Inventory", "Motion", "Stats"], [pack.name for pack in pack_folders()])
        for pack in pack_folders():
            names = {label(path): data["name"] for path, data in assemblies(pack).items()}
            name = f"Tl.Pack.{pack.name}"
            expected = {
                f"{label(code_folder(pack))}/{name}.asmdef": name,
                f"{label(pack)}/{test_folder(pack)}/{name}.Tests.asmdef": f"{name}.Tests",
            }
            if pack.parent == SHARED:
                authoring = f"Tl.Unity.Pack.{pack.name}"
                gameobject = f"{authoring}.GameObject.Tests"
                expected[f"{label(pack)}/Authoring/{authoring}.asmdef"] = authoring
                expected[f"{label(pack)}/Tests/GameObject/{gameobject}.asmdef"] = gameobject
            self.assertEqual(expected, names)

    def test_an_assembly_that_needs_the_host_compiles_only_with_the_host(self):
        for path, data in ASSEMBLIES.items():
            with self.subTest(assembly=label(path)):
                if needs_host(data):
                    self.assertIn(HOST_DEFINE, data.get("defineConstraints", []))
                    self.assertEqual([{"name": HOST_PACKAGE, "expression": "", "define": HOST_DEFINE}], host_defines(data))
                else:
                    self.assertNotIn(HOST_DEFINE, data.get("defineConstraints", []))
                    self.assertEqual([], host_defines(data))

    def test_every_assembly_needs_the_host(self):
        self.assertEqual([], sorted(data["name"] for data in ASSEMBLIES.values() if not needs_host(data)))

    def test_test_assemblies_compile_only_for_tests(self):
        for path, data in ASSEMBLIES.items():
            with self.subTest(assembly=label(path)):
                self.assertEqual(is_test(path), TEST_DEFINE in data.get("defineConstraints", []))

    def test_without_the_host_nothing_compiles(self):
        self.assertEqual({}, active(set()))
        self.assertEqual({}, active(PACKAGES | {"com.unity.entities"}))

    def test_pack_generator_against_both_imported_hosts(self):
        keys = ("TL_PLAIN_ASSEMBLIES", "TL_ENTITIES_ASSEMBLIES", "TL_ENGINE_REFS")
        if not all(os.environ.get(key) for key in keys):
            self.skipTest("Provide both Unity ScriptAssemblies folders and an engine/framework reference response file")
        plain, full, references = (Path(os.environ[key]) for key in keys)
        sdk = subprocess.check_output(["dotnet", "--version"], text=True).strip()
        compiler = Path(os.environ["DOTNET_ROOT"]) / "sdk" / sdk / "Roslyn/bincore/csc.dll"
        analyzer = ROOT / "unity/com.tl.unity/Runtime/Tl.Gen.Unity.dll"
        for pack in pack_folders():
            path = code_folder(pack) / f"Tl.Pack.{pack.name}.asmdef"
            data = ASSEMBLIES[path]
            for host in (plain, full):
                with self.subTest(pack=data["name"], host=host), tempfile.TemporaryDirectory() as temp:
                    output = Path(temp)
                    command = [
                        "dotnet", str(compiler), "-nologo", "-nostdlib", "-target:library", "-unsafe",
                        "-langversion:latest", "-define:UNITY_7000_0_OR_NEWER,UNITY_5_3_OR_NEWER,TL_PACK_UNITY",
                        f"-analyzer:{analyzer}", f"@{references}", f"-generatedfilesout:{output}",
                        f"-out:{output / data['name']}.dll",
                        *(f"-r:{host / (name + '.dll')}" for name in data["references"]
                          if host == full or name != "Unity.Entities"),
                        *sorted(map(str, path.parent.glob("*.cs"))),
                    ]
                    result = subprocess.run(command, capture_output=True, text=True, timeout=90)
                    self.assertEqual(0, result.returncode, result.stdout + result.stderr)
                    generated = {file.name for file in output.rglob("*.cs")}
                    self.assertIn("TlUnity.Clips.g.cs", generated)
                    self.assertEqual(host == full, "TlUnity.KindTypes.g.cs" in generated)
                    self.assertEqual(host == full, "TlUnity.AutoSystem.g.cs" in generated)
                    if host == full:
                        system = next(output.rglob("TlUnity.AutoSystem.g.cs")).read_text(encoding="utf-8")
                        self.assertIn("Unity.Entities.RegisterGenericSystemType", system)
                    if pack.parent == SHARED:
                        adapter = pack / "Authoring"
                        info = BY_NAME[f"Tl.Unity.Pack.{pack.name}"]
                        flags = "TL_PACK_UNITY,UNITY_7000_0_OR_NEWER,UNITY_5_3_OR_NEWER"
                        if host == full:
                            flags += ",TL_ENTITIES"
                        command = [
                            "dotnet", str(compiler), "-nologo", "-nostdlib", "-target:library",
                            "-langversion:latest", f"-define:{flags}", f"@{references}",
                            f"-out:{output / info['name']}.dll",
                            *(f"-r:{(output if name == data['name'] else host) / (name + '.dll')}"
                              for name in info["references"] if host == full or name not in ENTITIES_ASSEMBLIES),
                            *sorted(map(str, adapter.glob("*.cs"))),
                        ]
                        result = subprocess.run(command, capture_output=True, text=True, timeout=90)
                        self.assertEqual(0, result.returncode, result.stdout + result.stderr)

    def test_director_only_resolves_every_runtime_pack(self):
        compiled = active(PACKAGES | {HOST_PACKAGE}, tests=False)
        expected = {path for path in ASSEMBLIES if not is_test(path)}
        self.assertEqual(expected, set(compiled))
        for path, data in compiled.items():
            expected_refs = ENTITIES_ASSEMBLIES if "Authoring" in path.parts else {"Unity.Entities"}
            self.assertEqual(expected_refs, ENTITIES_ASSEMBLIES.intersection(data["references"]), label(path))
            if "Authoring" in path.parts:
                self.assertIn({"name": "com.unity.entities", "expression": "", "define": "TL_ENTITIES"},
                              data["versionDefines"], label(path))
        director = {
            path: dict(data, references=[name for name in data["references"] if name not in ENTITIES_ASSEMBLIES])
            for path, data in compiled.items()
        }
        self.assertEqual([], unresolved(director, HOST_ASSEMBLIES - ENTITIES_ASSEMBLIES - {"Tl.Unity.Editor"}))

    def test_gameobject_suites_need_only_their_own_pack_and_director(self):
        for pack in (p for p in pack_folders() if p.parent == SHARED):
            package = json.loads((pack / "package.json").read_text(encoding="utf-8"))["name"]
            compiled = active({HOST_PACKAGE, package})
            tests = {data["name"]: data for path, data in compiled.items() if is_test(path)}
            adapter = f"Tl.Unity.Pack.{pack.name}"
            self.assertEqual({f"{adapter}.GameObject.Tests"}, set(tests))
            suite = tests[f"{adapter}.GameObject.Tests"]
            self.assertIn(adapter, suite["references"])
            supplied = {"Tl.Core", "Tl.Unity", "Tl.Unity.Tracks", "Unity.Timeline", "UnityEngine.TestRunner",
                        f"Tl.Pack.{pack.name}", adapter}
            self.assertEqual(set(), set(suite["references"]) - supplied)
        self.assertFalse(any(is_test(path) for path in active({HOST_PACKAGE})))

    def test_with_the_host_every_assembly_compiles_and_every_reference_resolves(self):
        compiled = active(PACKAGES | {HOST_PACKAGE, "com.unity.entities"})
        self.assertEqual(set(ASSEMBLIES), set(compiled))
        self.assertEqual([], unresolved(compiled, HOST_ASSEMBLIES))

    def test_no_pack_references_another_pack(self):
        for pack in pack_folders():
            own = {data["name"] for data in assemblies(pack).values()}
            for path, data in assemblies(pack).items():
                for reference in data["references"]:
                    if reference.startswith(("Tl.Pack.", "Tl.Unity.Pack.")):
                        self.assertIn(reference, own, label(path))

    def test_the_dotnet_side_does_not_know_unity(self):
        for pack in pack_folders():
            folder = dotnet_folder(pack)
            projects = sorted(folder.glob("*.csproj"))
            self.assertEqual([f"Tl.Pack.{pack.name}.csproj"], [project.name for project in projects])
            project = projects[0].read_text(encoding="utf-8")
            self.assertNotIn("Unity", project, label(projects[0]))
            sources = '<Compile Remove="Tests/**" />' if folder == pack else f'<Compile Include="..\\{pack.name}\\Tl.Pack.{pack.name}\\*.cs" />'
            self.assertIn(sources, project, label(projects[0]))
            for source in sorted(code_folder(pack).glob("*.cs")):
                self.assertNotIn("Unity", source.read_text(encoding="utf-8"), label(source))

    def test_a_pack_from_its_own_repository_carries_no_project_file(self):
        projects = (PACKS / "Motion").rglob("*.csproj")
        self.assertEqual([], [label(project) for project in projects if not project.name.endswith(".gen.csproj")])


if __name__ == "__main__":
    unittest.main()
