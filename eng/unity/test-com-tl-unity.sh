#!/usr/bin/env bash
set -uo pipefail
root="$(cd "$(dirname "$0")/../.." && pwd)"
case "$(uname -s)" in MINGW* | MSYS* | CYGWIN*) windows=1 ;; *) windows=0 ;; esac
native() { if [ "$windows" = 1 ]; then cygpath -m "$1"; else printf '%s' "$1"; fi; }
python="${TL_UNITY_PYTHON:-python3}"
unity="${UNITY:-$("$python" "$root/eng/unity/unity_editor.py" editor)}"
[ -x "$unity" ] || { echo "no Unity editor at $unity; set UNITY" >&2; exit 1; }
version="$(basename "$(dirname "$(dirname "$unity")")")"
probe="${TL_UNITY_PROBE:-${XDG_CACHE_HOME:-$HOME/.cache}/tl-unity-probe-$version}"
out="${TL_UNITY_REPORTS:-$root/artifacts/com-tl-unity}"
bash "$root/tools/sync-unity.sh" --check || exit 1
"$python" "$root/eng/unity/check-force-demo-sample.py" >/dev/null || { "$python" "$root/eng/unity/check-force-demo-sample.py"; exit 1; }
if [ "$windows" = 1 ]; then
  open="$(powershell.exe -NoProfile -Command "Get-CimInstance Win32_Process -Filter \"Name='Unity.exe'\" | ForEach-Object { \$_.CommandLine }" | tr -d '\r' | grep -F -i -- "$(native "$probe")" || true)"
else
  open="$(pgrep -af 'Unity' | grep -F -- "-projectPath $probe" || true)"
fi
if [ -n "$open" ]; then echo "an Editor already has $probe open" >&2; exit 1; fi
mkdir -p "$out"
if [ ! -f "$probe/ProjectSettings/ProjectVersion.txt" ]; then
  rm -rf "$probe"
  "$unity" -batchmode -nographics -quit -createProject "$(native "$probe")" -logFile "$(native "$out")/create.log" || { echo "project creation failed: $out/create.log" >&2; exit 1; }
fi
platform=""
packages=""
testables='"com.tl.unity"'
manifests=()
case "${TL_UNITY_PACKS:-0}" in
  0) ;;
  1) [ -f "$root/packs/Motion/package.json" ] || { echo "packs/Motion is empty: run git submodule update --init" >&2; exit 1; }
     manifests+=("$root"/packs/*/package.json "$root"/demos/shared/*/package.json) ;;
  *) echo "TL_UNITY_PACKS must be 0 or 1" >&2; exit 2 ;;
esac
for manifest in "${manifests[@]}"; do
  name="$(sed -n 's/.*"name": *"\([^"]*\)".*/\1/p' "$manifest" | head -1)"
  packages="$packages    \"$name\": \"file:$(native "$(dirname "$manifest")")\","$'\n'
  testables="$testables, \"$name\""
done
if [ "$(uname -s)" = Linux ]; then
  platform=$',\n    "com.unity.sdk.linux-x86_64": "1.1.1",\n    "com.unity.toolchain.linux-x86_64-linux": "1.1.1"'
fi
cat > "$probe/Packages/manifest.json" <<JSON
{
  "dependencies": {
    "com.tl.unity": "file:$(native "$root")/unity/com.tl.unity",
${packages}    "com.unity.burst": "1.8.25",
    "com.unity.collections": "6.7.0",
    "com.unity.entities": "6.7.0",
    "com.unity.entities.graphics": "7.0.0",
    "com.unity.test-framework": "1.6.0",
    "com.unity.test-framework.performance": "6.7.0"$platform
  },
  "testables": [$testables]
}
JSON
[ "$#" -gt 0 ] || set -- EditMode PlayMode
if [ "${TL_UNITY_PACKS:-0}" = 1 ]; then
  rm -f "$out/menu-generated.log" "$out/menu-ready.log" || exit 1
  for mode in "$@"; do rm -f "$out/$mode.xml" "$out/$mode.log" || exit 1; done
  "$python" - "$root/eng/unity/TlMenuProbe.cs" "$probe" <<'PYMENU' || exit 1
from pathlib import Path
import hashlib
import os
import re
import stat
import sys
import tempfile

source, probe = map(Path, sys.argv[1:])

def conflict(path):
    raise SystemExit(f"unexpected menu probe path or contents at {path}")

def mode(path):
    try:
        return path.lstat().st_mode
    except FileNotFoundError:
        return None

def regular(path):
    kind = mode(path)
    if kind is None:
        return False
    if not stat.S_ISREG(kind):
        conflict(path)
    return True

def directory(path, create=False):
    kind = mode(path)
    if kind is None and create:
        path.mkdir()
        kind = mode(path)
    if kind is None or not stat.S_ISDIR(kind):
        conflict(path)

def digest(data):
    return hashlib.sha256(data).hexdigest().encode("ascii")

def atomic_write(path, data):
    # All temporary files stay outside Assets, even if a run is interrupted.
    fd, temporary = tempfile.mkstemp(prefix=".tl-menu-probe-", dir=probe)
    try:
        with os.fdopen(fd, "wb") as stream:
            stream.write(data)
        os.replace(temporary, path)
    finally:
        try:
            os.unlink(temporary)
        except FileNotFoundError:
            pass

def replace_exact(path, before, after):
    actual = path.read_bytes() if regular(path) else None
    if actual != before:
        conflict(path)
    atomic_write(path, after)
    if not regular(path) or path.read_bytes() != after:
        conflict(path)

if not regular(source):
    conflict(source)
directory(probe)
folder = probe
for part in ("Assets", "TlMenuProbe", "Editor"):
    folder = folder / part
    directory(folder, create=True)
helper = folder / "TlMenuProbe.cs"
stamp = probe / ".tl-menu-probe.sha256"
wanted = source.read_bytes()
actual = helper.read_bytes() if regular(helper) else None
recorded = stamp.read_bytes() if regular(stamp) else None
stable = digest(wanted) + b"\n"

# A legacy exact copy can be adopted; an unmarked differing file cannot.
if recorded is None:
    if actual is None:
        replace_exact(helper, None, wanted)
    elif actual != wanted:
        conflict(helper)
else:
    if not re.fullmatch(rb"[0-9a-f]{64}(?: [0-9a-f]{64})?\n", recorded):
        conflict(stamp)
    owned = recorded.split()
    if len(owned) == 2 and owned[0] == owned[1]:
        conflict(stamp)
    if actual is None or digest(actual) not in owned:
        conflict(helper)
    if actual != wanted:
        old, new = digest(actual), digest(wanted)
        if old == new:
            conflict(helper)
        # Record both exact versions before replacing the owned helper. An
        # interrupted run can resume with either version, never a third one.
        pending = old + b" " + new + b"\n"
        if recorded != pending:
            replace_exact(stamp, recorded, pending)
            recorded = pending
        replace_exact(helper, actual, wanted)

if not regular(helper) or helper.read_bytes() != wanted:
    conflict(helper)
if recorded != stable:
    replace_exact(stamp, recorded, stable)
PYMENU
  menu_probe() {
    local method="$1" phase="$2" log="$out/menu-$2.log" code
    rm -f "$log" || return 1
    "$unity" -batchmode -nographics -quit -projectPath "$(native "$probe")" -executeMethod "TlMenuProbe.$method" -logFile "$(native "$log")"
    code=$?
    if [ "$code" -ne 0 ] || [ ! -s "$log" ] || grep -q 'error CS' "$log" || grep -iqE 'error BC[0-9]+' "$log" ||
        ! grep -qE "TL-MENU-PROBE $phase count=[1-9][0-9]*" "$log"; then
      echo "Tl menu $phase preflight failed: $log" >&2
      return 1
    fi
    grep -E "TL-MENU-PROBE $phase count=[1-9][0-9]*" "$log"
  }
  menu_probe Generate generated || exit 1
  menu_probe RequireReady ready || exit 1
fi
rm -rf "$probe/Library/BurstCache"
status=0
for mode in "$@"; do
  xml="$out/$mode.xml"; log="$out/$mode.log"; rm -f "$xml"
  "$unity" -batchmode -nographics -projectPath "$(native "$probe")" -runTests -testPlatform "$mode" -testResults "$(native "$xml")" -logFile "$(native "$log")"
  code=$?
  errors="$(grep -c 'error CS' "$log" 2>/dev/null || true)"
  burst="$(grep -icE 'error BC[0-9]+' "$log" 2>/dev/null || true)"
  run="$(grep -m1 -o '<test-run [^>]*>' "$xml" 2>/dev/null || true)"
  attr() { local value; value="$(printf '%s' "$run" | sed -n "s/.* $1=\"\([0-9]*\)\".*/\1/p")"; echo "${value:-0}"; }
  total="$(attr total)"; passed="$(attr passed)"; failed="$(attr failed)"; skipped="$(attr skipped)"
  echo "$mode exit=$code errorCS=${errors:-0} errorBC=${burst:-0} total=$total passed=$passed failed=$failed skipped=$skipped"
  if [ "$total" -gt 0 ]; then
    "$python" "$root/eng/unity/check_unity_results.py" "$xml" "$mode" "${TL_UNITY_PACKS:-0}" || status=1
  fi
  if [ "$code" -ne 0 ] || [ "${errors:-0}" -ne 0 ] || [ "${burst:-0}" -ne 0 ] || [ "$total" -eq 0 ] || [ "$failed" -ne 0 ]; then
    status=1
    [ "$failed" -eq 0 ] || "$python" -c '
import sys, xml.etree.ElementTree as tree
failed = [case for case in tree.parse(sys.argv[1]).iter("test-case") if case.get("result") == "Failed"]
for case in failed[:40]:
    text = " / ".join(line.strip() for tag in ("message", "stack-trace") for line in (case.findtext("failure/" + tag) or "").splitlines() if line.strip())
    print("failed:", case.get("fullname"), "::", text[:600])
for case in failed[40:]:
    print("failed:", case.get("fullname"))
' "$xml" >&2
    grep -E 'error CS|error BC[0-9]+|Failed|Exception' "$log" | sort -u | head -20 >&2
    if [ "$total" -eq 0 ]; then echo "last lines of $log:" >&2; sed '/^[[:space:]]*$/d' "$log" 2>/dev/null | tail -n 25 >&2; fi
  fi
done
metas="$(cd "$root" && git ls-files --others --modified --exclude-standard -- 'unity/com.tl.unity/*.meta')"
if [ -n "$metas" ]; then
  echo "Unity wrote .meta files that the repository lacks or has in another form; commit them (copies under $out/metas):"
  (cd "$root" && printf '%s\n' "$metas" | while read -r meta; do mkdir -p "$out/metas/$(dirname "$meta")"; cp "$meta" "$out/metas/$meta"; echo "  $meta"; sed 's/^/    /' "$meta"; echo; done)
fi
exit $status
