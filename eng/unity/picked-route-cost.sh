#!/usr/bin/env bash
set -euo pipefail

root="$(cd "$(dirname "$0")/../.." && pwd)"
cd "$root"
stock=bd5a20faed631d61b3dacaf4958e36b9a51280d2
shared=505408fe1ba7af494943203f478194915ee8edf5
cached=ff791fe95c350db196fa48d9dd9890e00f8d8e85
cached_tree=229c9bd1013e15e289782e28a9b019ef378f6bd0
cached_blob=3c888a41941a610f76901d22ff93d91fee4b786f
failed=df12338b4d693abe87ba653547bcf36d25a5f106
failed_tree=0ce2c12ae02984d45aaa6ae3dd435970217c4ac2
source_path=unity/com.tl.unity/Tl.Unity/Library/TlRequestResolveSystem.cs
branch=refs/heads/ci/941-native-route-cost
editor=/home/i/Unity/Hub/Editor/7000.0.0b2/Editor/Unity
verifier="$root/eng/unity/picked-route-cost/verify.py"
[[ "$cached" =~ ^[0-9a-f]{40}$ ]] || { echo "final native correctness pin not qualified" >&2; exit 1; }
deadline=$((SECONDS+39*60))

[ "${GITHUB_EVENT_NAME:-}" = push ] && [ "${GITHUB_REF:-}" = "$branch" ] &&
  [ "${GITHUB_REPOSITORY:-}" = IAFahim/tl ] && [ "${GITHUB_REPOSITORY_ID:-}" = 1359567809 ] &&
  [ "${GITHUB_ACTOR:-}" = IAFahim ] && [ "${GITHUB_TRIGGERING_ACTOR:-}" = IAFahim ] && [ "${GITHUB_RUN_ATTEMPT:-}" = 1 ] || { echo "unexpected qualification event" >&2; exit 1; }
[ "${TL_COST_RUNNER:-}" = tl-unity-local-linux ] && [ "${RUNNER_OS:-}" = Linux ] &&
  [ "${RUNNER_ARCH:-}" = X64 ] && [ "$(uname -s)" = Linux ] && [ "$(uname -m)" = x86_64 ] || { echo "unexpected qualification runner" >&2; exit 1; }
[ -x "$editor" ] && [ "${ACTIONS_RUNNER_HOOK_JOB_STARTED:-}" = /home/i/actions-runners/hooks/job-started.sh ] &&
  [ "${ACTIONS_RUNNER_HOOK_JOB_COMPLETED:-}" = /home/i/actions-runners/hooks/job-completed.sh ] || { echo "exact installed editor or inherited administrator hooks unavailable" >&2; exit 1; }

[ "$(git rev-parse HEAD)" = "${GITHUB_SHA:-}" ] && [ "$(git show -s --format=%P HEAD)" = "$failed" ] &&
  [ "$(git show -s --format=%P "$failed")" = "$cached" ] && [ "$(git rev-parse "$failed^{tree}")" = "$failed_tree" ] ||
  { echo "qualification branch must be one exact child of the failed validation commit and final candidate" >&2; exit 1; }
repair="$(printf '%s\n' .github/workflows/tl942-native-route-cost.yml eng/unity/picked-route-cost.sh eng/unity/picked-route-cost/verify.py | LC_ALL=C sort)"
[ "$(git diff --name-only "$failed" HEAD | LC_ALL=C sort)" = "$repair" ] ||
  { echo "unexpected setup-only repair paths" >&2; exit 1; }
expected="$(printf '%s\n' \
  .github/workflows/tl942-native-route-cost.yml \
  eng/unity/picked-route-cost.sh \
  eng/unity/picked-route-cost/Bench.cs \
  eng/unity/picked-route-cost/Tl.Unity.PickedRouteCost.asmdef \
  eng/unity/picked-route-cost/verify.py | LC_ALL=C sort)"
[ "$(git diff --name-only "$cached" HEAD | LC_ALL=C sort)" = "$expected" ] &&
  [ "$(git diff --diff-filter=A --name-only "$cached" HEAD | LC_ALL=C sort)" = "$expected" ] ||
  { echo "unexpected qualification paths" >&2; exit 1; }
git diff --quiet "$cached" HEAD -- unity/com.tl.unity
python3 - "${GITHUB_EVENT_PATH:?}" "$failed" <<'PY'
import json, os, sys
e=json.load(open(sys.argv[1], encoding="utf-8"))
if not (e.get("created") is False and e.get("forced") is False and e.get("deleted") is False):
    raise SystemExit("not the exact unforced setup-only forward")
if not (e.get("before") == sys.argv[2] and e.get("after") == os.environ["GITHUB_SHA"] and e.get("ref") == os.environ["GITHUB_REF"]):
    raise SystemExit("wrong push identity")
if not (e.get("repository", {}).get("id") == 1359567809 and e.get("sender", {}).get("login") == "IAFahim"):
    raise SystemExit("wrong forward owner")
PY

out="$root/artifacts/tl942-route-cost"
scratch="${RUNNER_TEMP:?}/tl942-route-cost-${GITHUB_RUN_ID:?}-${GITHUB_RUN_ATTEMPT:?}"
for path in "$out" "$scratch"; do
  if [ -e "$path" ] || [ -L "$path" ]; then echo "expected absent path: $path" >&2; exit 1; fi
done
mkdir -p "$out"
mkdir "$scratch"
{
  printf 'runner=%s\ncommit=%s\neditor=%s\nscratch=%s\n' "$TL_COST_RUNNER" "$GITHUB_SHA" "$editor" "$scratch"
  printf 'cumulative_budget_seconds=2340\n'
  lscpu
  free -b
  uptime
  df -B1 "$scratch"
} > "$out/host.txt"
sha256sum "$editor" > "$out/editor-before.sha256"
free_bytes="$(df -B1 --output=avail "$scratch" | tail -1 | tr -d ' ')"
[ "$free_bytes" -ge 12884901888 ] || { echo "less than 12 GiB available for three isolated Unity projects" >&2; exit 1; }

timeout --signal=TERM --kill-after=10s 90s git -c protocol.version=2 fetch --no-tags --depth=1 origin "$stock" "$shared"
verify_arm() {
  local commit="$1" tree="$2" blob="$3"
  [ "$(git rev-parse "$commit^{tree}")" = "$tree" ] &&
    [ "$(git rev-parse "$commit:$source_path")" = "$blob" ] ||
    { echo "wrong exact source for $commit" >&2; exit 1; }
  printf '%s %s %s\n' "$commit" "$tree" "$blob" >> "$out/arms.txt"
}
verify_arm "$stock" c29b3b7c98fd8381306a7cdfb88e906013281da3 67985c9b6cc96f0f3194c1d8e2ace41979c6666a
verify_arm "$shared" 85706ba771f6b4e9ab0e0e92a0d3aaa0a94f0efc 9f811cb855584bfdbedf39156e6b96f82f650c05
verify_arm "$cached" "$cached_tree" "$cached_blob"
git ls-tree -r "$cached" -- unity/com.tl.unity > "$out/tracked-package-tree.txt"
git ls-tree -r HEAD -- eng/unity/picked-route-cost > "$out/own-source-tree.txt"

run_editor() {
  local log="$1"; shift
  local kind=setup argument remaining limit window
  for argument in "$@"; do
    if [ "$argument" = -executeMethod ]; then kind=timed; fi
  done
  remaining=$((deadline-SECONDS))
  [ "$remaining" -gt 65 ] || { echo "cumulative qualification deadline: $log" >&2; exit 1; }
  python3 "$verifier" quiet "$scratch" "$root" "$log.preflight.json" pre "$kind" 3
  remaining=$((deadline-SECONDS))
  [ "$remaining" -gt 60 ] || { echo "cumulative qualification deadline: $log" >&2; exit 1; }
  limit=$((remaining-30))
  if [ "$limit" -gt 360 ]; then limit=360; fi
  printf 'remaining_seconds=%s child_timeout_seconds=%s\n' "$remaining" "$limit" > "$log.deadline.txt"
  timeout --signal=TERM --kill-after=30s "${limit}s" "$editor" -batchmode -nographics -quit "$@" -logFile "$log" ||
    { echo "Unity failed or timed out: $log" >&2; tail -30 "$log" >&2; exit 1; }
  remaining=$((deadline-SECONDS))
  [ "$remaining" -gt 8 ] || { echo "cumulative qualification deadline after Editor: $log" >&2; exit 1; }
  window=3
  if [ "$kind" = setup ]; then
    window=$((remaining-5))
    if [ "$window" -gt 120 ]; then window=120; fi
    [ "$window" -ge 6 ] || { echo "insufficient setup quiet observation window: $log" >&2; exit 1; }
  fi
  python3 "$verifier" quiet "$scratch" "$root" "$log.postflight.json" post "$kind" "$window"
  [ -s "$log" ] && ! grep -qiE '(error|warning) (CS|BC)[0-9]+' "$log" ||
    { echo "missing log or compiler diagnostic: $log" >&2; exit 1; }
}

for arm in stock shared cached; do
  case "$arm" in
    stock) commit="$stock"; blob=67985c9b6cc96f0f3194c1d8e2ace41979c6666a ;;
    shared) commit="$shared"; blob=9f811cb855584bfdbedf39156e6b96f82f650c05 ;;
    cached) commit="$cached"; blob="$cached_blob" ;;
  esac
  armroot="$scratch/$arm"
  mkdir "$armroot" "$out/$arm"
  git archive "$cached" unity/com.tl.unity | tar -x -C "$armroot"
  git show "$commit:$source_path" > "$armroot/$source_path"
  [ "$(git hash-object "$armroot/$source_path")" = "$blob" ] || exit 1
  probe="$armroot/project"
  run_editor "$out/$arm/create.log" -createProject "$probe"
  [ -f "$probe/ProjectSettings/ProjectVersion.txt" ] || exit 1
  cat > "$probe/Packages/manifest.json" <<JSON
{
  "dependencies": {
    "com.tl.unity": "file:$armroot/unity/com.tl.unity",
    "com.unity.burst": "1.8.25",
    "com.unity.collections": "6.7.0",
    "com.unity.entities": "6.7.0",
    "com.unity.entities.graphics": "7.0.0",
    "com.unity.test-framework": "1.6.0",
    "com.unity.test-framework.performance": "6.7.0",
    "com.unity.sdk.linux-x86_64": "1.1.1",
    "com.unity.toolchain.linux-x86_64-linux": "1.1.1"
  }
}
JSON
  mkdir -p "$probe/Assets/RouteCost/Editor"
  cp "$root/eng/unity/picked-route-cost/Bench.cs" "$root/eng/unity/picked-route-cost/Tl.Unity.PickedRouteCost.asmdef" "$probe/Assets/RouteCost/Editor/"
  python3 "$verifier" tracked "$out/tracked-package-tree.txt" "$armroot" "$source_path" "$blob" "$out/$arm/tracked-before.json"
  python3 "$verifier" helper "$out/own-source-tree.txt" "$probe/Assets/RouteCost/Editor" "$out/$arm/helper-before.json"
  run_editor "$out/$arm/import.log" -projectPath "$probe"
  [ -f "$probe/Packages/packages-lock.json" ] || exit 1
  cp "$probe/Packages/packages-lock.json" "$out/$arm/packages-lock.json"
  python3 "$verifier" packages "$probe" "$out/$arm/packages-before.json"
done

orders=("stock shared cached" "shared cached stock" "cached stock shared" "stock cached shared" "cached shared stock")
for ((i=0;i<5;i++)); do
  for arm in ${orders[i]}; do
    case "$arm" in
      stock) blob=67985c9b6cc96f0f3194c1d8e2ace41979c6666a ;;
      shared) blob=9f811cb855584bfdbedf39156e6b96f82f650c05 ;;
      cached) blob="$cached_blob" ;;
    esac
    prefix="$out/$arm/run-$((i+1))"
    printf '%s %s\n' "$((i+1))" "$arm" >> "$out/order.txt"
    [ "$(git hash-object "$scratch/$arm/$source_path")" = "$blob" ] || exit 1
    { date -u; uptime; free -b; } > "$prefix-host.txt"
    run_editor "$prefix-editor.log" -projectPath "$scratch/$arm/project" -executeMethod RouteCost.Bench.Run \
      -routeCostArm "$arm" -routeCostRep "$((i+1))" -routeCostResolver "$blob" -routeCostOut "$prefix.txt"
    cmp "$scratch/$arm/project/Packages/packages-lock.json" "$out/$arm/packages-lock.json"
    [ -s "$prefix.txt" ] && grep -qx 'COMPLETE' "$prefix.txt" ||
      { echo "incomplete benchmark receipt: $prefix.txt" >&2; exit 1; }
  done
done
for arm in stock shared cached; do
  case "$arm" in
    stock) blob=67985c9b6cc96f0f3194c1d8e2ace41979c6666a ;;
    shared) blob=9f811cb855584bfdbedf39156e6b96f82f650c05 ;;
    cached) blob="$cached_blob" ;;
  esac
  armroot="$scratch/$arm"
  probe="$armroot/project"
  python3 "$verifier" tracked "$out/tracked-package-tree.txt" "$armroot" "$source_path" "$blob" "$out/$arm/tracked-after.json"
  python3 "$verifier" helper "$out/own-source-tree.txt" "$probe/Assets/RouteCost/Editor" "$out/$arm/helper-after.json"
  python3 "$verifier" packages "$probe" "$out/$arm/packages-after.json"
  cmp "$out/$arm/tracked-before.json" "$out/$arm/tracked-after.json"
  cmp "$out/$arm/helper-before.json" "$out/$arm/helper-after.json"
  cmp "$out/$arm/packages-before.json" "$out/$arm/packages-after.json"
done
[ "$SECONDS" -lt "$deadline" ] || { echo "cumulative qualification deadline exceeded before summary" >&2; exit 1; }
sha256sum "$editor" > "$out/editor-after.sha256"
cmp "$out/editor-before.sha256" "$out/editor-after.sha256"
python3 "$verifier" "$out"
[ "$SECONDS" -lt "$deadline" ] || { echo "cumulative qualification deadline exceeded after summary" >&2; exit 1; }
cat "$out/summary.json"
