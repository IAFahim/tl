import re
import subprocess
from pathlib import Path

root = Path(__file__).resolve().parents[2]
errors = []
guids = {}
metas = subprocess.check_output(
    ["git", "ls-files", "--recurse-submodules", "-z", "--", "unity/com.*/*.meta", "packs/*/*.meta", "demos/shared/*/*.meta"], cwd=root
).decode().split("\0")
for name in filter(None, metas):
    match = re.search(r"^guid: ([0-9a-f]{32})$", (root / name).read_text(encoding="utf-8-sig"), re.M)
    if not match:
        errors.append(f"{name} has no valid GUID")
        continue
    guid = match[1]
    if guid in guids:
        errors.append(f"{name} shares GUID {guid} with {guids[guid]}")
    guids[guid] = name

if errors:
    raise SystemExit("\n".join(errors))
print(f"{len(guids)} unique asset GUIDs.")
