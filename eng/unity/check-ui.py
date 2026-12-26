import json
import re
import subprocess
from pathlib import Path

root = Path(__file__).resolve().parents[2] / "unity"
rules = root / "com.tl.ui"
host = root / "com.tl.unity.ui"


def manifest(package):
    return json.loads((package / "package.json").read_text(encoding="utf-8"))


version = manifest(rules)["version"]
playback = manifest(root / "com.tl.unity")["version"]
errors = []
if manifest(host)["version"] != version or manifest(host)["dependencies"]["com.tl.ui"] != version:
    errors.append(f"Both UI packages and the host's com.tl.ui dependency must match {version}")

guids = {}
metas = subprocess.check_output(
    ["git", "ls-files", "-z", "--", "unity/com.*/*.meta", "packs/*/*.meta"], cwd=root.parent
).decode().split("\0")
for name in filter(None, metas):
    match = re.search(r"^guid: ([0-9a-f]{32})$", (root.parent / name).read_text(encoding="utf-8-sig"), re.M)
    if not match:
        errors.append(f"{name} has no valid GUID")
        continue
    guid = match[1]
    if guid in guids:
        errors.append(f"{name} shares GUID {guid} with {guids[guid]}")
    guids[guid] = name

assemblies = {
    json.loads(path.read_bytes())["name"]
    for directory in (rules, host, root / "com.tl.unity", root.parent / "packs")
    for path in directory.rglob("*.asmdef")
}
for package in (rules, host):
    for path in package.rglob("*.asmdef"):
        for reference in json.loads(path.read_bytes()).get("references", []):
            if reference.startswith("Tl.") and reference not in assemblies:
                errors.append(f"{path} references missing assembly {reference}")
    if manifest(package)["dependencies"]["com.tl.unity"] != playback:
        errors.append(f"{package.name} must reference com.tl.unity {playback}")
    files = subprocess.check_output(["git", "ls-files", "-z"], cwd=package).decode().split("\0")
    assets = set()
    for name in files:
        if not name or "~/" in name:
            continue
        path = package / name
        if path.suffix == ".meta":
            if not path.with_suffix("").exists():
                errors.append(f"Orphan {path}")
            continue
        if path.suffix == ".cs" and re.search(r"^\s*//|/\*", path.read_text(encoding="utf-8"), re.M):
            errors.append(f"Code comment in {path}")
        assets.add(path)
        assets.update(package / parent for parent in Path(name).parents if parent != Path("."))
    for asset in sorted(assets):
        if not Path(str(asset) + ".meta").is_file():
            errors.append(f"Import in Unity to generate {asset}.meta")

if errors:
    raise SystemExit("\n".join(errors))
print(f"UI packages {version} match playback {playback}. {len(guids)} unique asset GUIDs. Code checks passed.")
