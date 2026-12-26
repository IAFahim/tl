import shutil
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path


class UnityMetaTests(unittest.TestCase):
    def test_normal_and_joined_headers(self):
        source = Path(__file__).resolve().parents[1]
        script = Path("eng/unity/standin/metas.py")
        prefix = "2026-12-26T00:00:00.0000000Z "
        for package, separator in (("com.tl.unity", "\n"), ("com.tl.ui", ""), ("com.tl.unity.ui", "")):
            with self.subTest(package=package), tempfile.TemporaryDirectory() as directory:
                root = Path(directory)
                (root / script.parent).mkdir(parents=True)
                shutil.copyfile(source / script, root / script)
                folder = Path("unity") / package
                (root / folder).mkdir(parents=True)
                first = folder / "First.cs.meta"
                second = folder / "Second.cs.meta"
                guid = "guid: " + "a" * 32
                log = root / "run.log"
                log.write_text(
                    f"{prefix}Unity wrote .meta files\n"
                    f"{prefix}  {first.as_posix()}\n"
                    f"{prefix}    fileFormatVersion: 2\n"
                    f"{prefix}    {guid}{separator}"
                    f"{prefix if separator else ''}  {second.as_posix()}\n"
                    f"{prefix}    guid: {'b' * 32}\n"
                    f"{prefix}##[endgroup]\n",
                    encoding="utf-8-sig",
                )
                subprocess.run([sys.executable, root / script, log], cwd=root / "eng", check=True, capture_output=True)
                self.assertEqual(f"fileFormatVersion: 2\n{guid}{separator}".encode(), (root / first).read_bytes())
                self.assertEqual(f"guid: {'b' * 32}\n".encode(), (root / second).read_bytes())
