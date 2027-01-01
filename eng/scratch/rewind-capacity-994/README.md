# TL #1006: full 264-type rewind capacity check

**Focused, one-time checked Unity Editor diagnostic.** Use a licensed and idle Linux x86-64 Unity **7000.0.0b2** Editor with normal collection and Burst safety checks enabled. Do not use a player, StandIn, unchecked mode, or disable safety. This is not the normal test suite: the supplied diff registers extra event types. Keep it as a plain text patch. Never commit its applied source, import it into an existing project, or use it for the full suite.

Inputs:

- TL commit `7d5832288436f2d7f87776b5a8324f3cae17f638`, tree `7923dff58250cfd0b3963abd825dd126aca8ef27`; use this commit, not a moving branch.
- Supplied `capacity-264.patch`, 66,444 bytes, SHA256 `34676452850737656d2c2ade7077b6bc9b07dd86eca33d5313a6421e2e906e02`.
- Patch changes only `unity/com.tl.unity/Tl.Unity.KindsPure.Tests/RewindUseTests.cs` from Git object `946d8ed2b5dfec2ecf15092c25bdc617f275eb53` to `59bb3057285ab784b2bf4547fd0c924e304bca57`. Temporary tree `dc6e7b362f53e9938db659278b4b1c37f3c8cd8d`.

Run once in a fresh scratch directory. Set `UNITY` to the Editor executable and `PATCH` to the supplied patch.

```bash
set -euo pipefail
: "${UNITY:?Set the Linux Unity 7000.0.0b2 Editor executable}"
: "${PATCH:?Set the capacity-264.patch path}"
UNITY="$(realpath "$UNITY")"; PATCH="$(realpath "$PATCH")"
test "$(uname -s)" = Linux
test "$(uname -m)" = x86_64
test -x "$UNITY"
test "$(sha256sum "$PATCH" | cut -d' ' -f1)" = 34676452850737656d2c2ade7077b6bc9b07dd86eca33d5313a6421e2e906e02
base=7d5832288436f2d7f87776b5a8324f3cae17f638
tree=dc6e7b362f53e9938db659278b4b1c37f3c8cd8d
file=unity/com.tl.unity/Tl.Unity.KindsPure.Tests/RewindUseTests.cs
run="$(realpath "$(mktemp -d "${TMPDIR:-/tmp}/tl1006-capacity.XXXXXX")")"
src="$run/source"; project="$run/project"; out="$run/evidence"
mkdir "$out"
printf 'Evidence directory: %s\n' "$out"
git init -q "$src"
git -C "$src" -c credential.helper= fetch --depth=1 --no-tags https://github.com/IAFahim/tl.git "$base"
git -C "$src" -c core.autocrlf=false -c submodule.recurse=false checkout --detach FETCH_HEAD
test "$(git -C "$src" rev-parse HEAD)" = "$base"
test "$(git -C "$src" rev-parse HEAD^{tree})" = 7923dff58250cfd0b3963abd825dd126aca8ef27
test -z "$(git -C "$src" status --porcelain=v1 --untracked-files=all)"
test "$(git -C "$src" hash-object --no-filters "$src/$file")" = 946d8ed2b5dfec2ecf15092c25bdc617f275eb53
git -C "$src" apply --check --index "$PATCH"
git -C "$src" apply --index "$PATCH"
test "$(git -C "$src" diff --cached --name-only)" = "$file"
test "$(git -C "$src" write-tree)" = "$tree"
test "$(sha256sum "$src/$file" | cut -d' ' -f1)" = cea0362ade62dc9895548332479b3a10301f7d7f6d6cc97cbd33d0319cb4ae08
git -C "$src" status --porcelain=v1 --untracked-files=all > "$out/source-before.txt"
bash "$src/tools/sync-unity.sh" --check
python3 -I -B "$src/eng/unity/check-force-demo-sample.py" > "$out/sample-check.txt"
test ! -e "$project"
"$UNITY" -batchmode -nographics -quit -createProject "$project" -logFile "$out/create.log"
grep -q '^m_EditorVersion: 7000\.0\.0b2$' "$project/ProjectSettings/ProjectVersion.txt"
cp "$project/ProjectSettings/ProjectVersion.txt" "$out/ProjectVersion.txt"
cat > "$project/Packages/manifest.json" <<JSON
{
  "dependencies": {
    "com.tl.unity": "file:$src/unity/com.tl.unity",
    "com.unity.burst": "1.8.25",
    "com.unity.collections": "6.7.0",
    "com.unity.entities": "6.7.0",
    "com.unity.entities.graphics": "7.0.0",
    "com.unity.test-framework": "1.6.0",
    "com.unity.test-framework.performance": "6.7.0",
    "com.unity.sdk.linux-x86_64": "1.1.1",
    "com.unity.toolchain.linux-x86_64-linux": "1.1.1"
  },
  "testables": ["com.tl.unity"]
}
JSON
cp "$project/Packages/manifest.json" "$out/manifest-before.json"
fqn=KindPure.RewindCapacity.PickedFullHandleScheduleTests.TheFullOrdinarySchemaSchedulesAndRestoresThePickedRoute
test ! -e "$out/focused.xml"
rc=0
"$UNITY" -batchmode -nographics -projectPath "$project" -runTests -testPlatform EditMode -testFilter "$fqn" -testResults "$out/focused.xml" -logFile "$out/focused.log" || rc=$?
printf '%s\n' "$rc" > "$out/editor-exit.txt"
test -s "$out/focused.xml"
cp "$project/Packages/manifest.json" "$out/manifest-after.json"
cp "$project/Packages/packages-lock.json" "$out/packages-lock.json"
cmp "$out/manifest-before.json" "$out/manifest-after.json"
git -C "$src" status --porcelain=v1 --untracked-files=all > "$out/source-after.txt"
cmp "$out/source-before.txt" "$out/source-after.txt"
test "$(git -C "$src" rev-parse HEAD)" = "$base"
test "$(git -C "$src" write-tree)" = "$tree"
git -C "$src" diff --exit-code
test "$(sha256sum "$src/$file" | cut -d' ' -f1)" = cea0362ade62dc9895548332479b3a10301f7d7f6d6cc97cbd33d0319cb4ae08
sha256sum "$project/Library/ScriptAssemblies/Tl.Unity.KindsPure.Tests.dll" "$project/Library/ScriptAssemblies/Tl.Unity.dll" "$project/Library/ScriptAssemblies/Tl.Core.dll" > "$out/loaded-assemblies.sha256"
test -s "$out/focused.log"
if grep -qiE 'error CS[0-9]+|error BC[0-9]+' "$out/focused.log"; then exit 1; fi
test "$rc" -eq 0
printf 'Retained evidence: %s\n' "$out"
```

The direct package pins are those of the repository's normal non-packs Linux manifest. Keep the actual resolved lock file; verify it matches the required Editor/package versions. Do not change or bypass compilation, package resolution, or collection safety on failure.

## Required result

Inspect the terminal Editor log and focused XML, including the exact test name. Require **1 passed, 0 failed, 0 skipped**, exit 0, no compile, Burst, collection-safety, allocator or teardown errors. Confirm checked Editor mode and the actual pinned package versions. The one test must emit each marker once:

- `TL994_FULL_SCHEDULE ordinary=264 physical=265 last=264 rows=<n> room=<k> routeLengths=<4*n> routeShadow=<24*n*k> handleBytes=<positive multiple of 265> nativeBytes=<positive>` — `1 ≤ n ≤ 128`, `k ≥ 1`. The 264 ordinary handles and one route track actually schedule, record and capture the exact raw route.
- `TL994_FULL_SCHEDULE_COMPLETE child=False direct=True nativeBytes=<positive>` — actual child-only stop, rewind restore, resume and repeat preserve the independent direct playback and all route fields.
- `TL994_FULL_SCHEDULE_REFUSED ordinary=265 noOrphan=True` — exact 265-ordinary-type refusal, with no leftover rewind owner/request/cleanup state.

Retain the focused result, package lock, source/tree checks and assembly hashes. Do not publish license details or personal environment logs. If any gate fails, retain the failure receipts and stop; do not rerun on the same project or remove assertions. This is a focused checked-Editor capacity and restore proof, not a benchmark, normal full-suite run, or production package.
