#!/usr/bin/env bash
set -euo pipefail
usage() { echo "usage: arms.sh prepare|measure <folder> [commit to compare with]" >&2; exit 2; }
[ "$#" -ge 2 ] || usage
root="$(cd "$(dirname "$0")/../.." && pwd)"
files="$2"
base="${3:-}"
arms="head"
work="$root/artifacts/fight-arms"
mkdir -p "$files" "$work"
files="$(cd "$files" && pwd)"
if [ -n "$base" ]; then
  arms="base head"
  rm -rf "$work/base-src"; git -C "$root" worktree prune
  git -C "$root" worktree add --detach "$work/base-src" "$base" >/dev/null
fi
package() { [ "$1" = base ] && echo "$work/base-src" || echo "$root"; }

prepare() {
  for arm in $arms; do
    mkdir -p "$files/$arm/ProjectSettings" && touch "$files/$arm/ProjectSettings/ProjectVersion.txt"
    bash "$root/eng/fight/prepare.sh" "$root/external/tl-kinds" "$files/$arm" --package "$(package "$arm")"
    sed -i "s#file:$(package "$arm")/#file:@PACKAGE@/#" "$files/$arm/Packages/manifest.json"
    grep -q @PACKAGE@ "$files/$arm/Packages/manifest.json"
  done
  dotnet publish "$root/external/tl-kinds/benchmarks/Fight/Fight.csproj" -c Release -r linux-x64 --self-contained -o "$files/net/automatic"
  dotnet publish "$root/external/tl-kinds/benchmarks/Fight/Fused/Fight.Fused.csproj" -c Release -r linux-x64 --self-contained -o "$files/net/fused"
}

build() {
  local arm="$1" project="$work/$1"
  if [ ! -f "$project/ProjectSettings/ProjectVersion.txt" ]; then
    rm -rf "$project"
    "$unity" -batchmode -nographics -quit -createProject "$project" -logFile "$work/$arm.create.log"
  fi
  rm -rf "$project/Assets" "$project/Packages" "$project/Builds"
  cp -r "$files/$arm/Assets" "$files/$arm/Packages" "$project/"
  sed -i -e "s#@PACKAGE@#$(package "$arm")#" -e 's#"com.unity.burst"#"com.unity.sdk.linux-x86_64": "1.1.1",\n    "com.unity.toolchain.linux-x86_64-linux": "1.1.1",\n    &#' "$project/Packages/manifest.json"
  "$unity" -batchmode -nographics -quit -projectPath "$project" -buildTarget Linux64 -executeMethod BuildFight.Linux -logFile "$work/$arm.build.log" \
    || { grep -aE 'error CS|error:|Burst error|BuildFailed|Exception' "$work/$arm.build.log" | sort -u | head -40 >&2; tail -40 "$work/$arm.build.log" >&2; return 1; }
  grep -a '^FIGHT BUILD' "$work/$arm.build.log"
}

measure() {
  unity="${UNITY:-$(python3 "$root/eng/unity_editor.py" editor)}"
  echo "editor $unity"
  for arm in $arms; do build "$arm"; done
  for run in $(seq 1 "${RUNS:-2}"); do
    for arm in $arms; do
      echo "ARM $arm run=$run"
      local log="$work/$arm-$run.log"
      timeout 1800 "$work/$arm/Builds/Linux/Fight.x86_64" -batchmode -nographics -logFile "$log" -fight "${OPTIONS:-modes=check,measure}" || { grep -a '^FIGHT' "$log" >&2; tail -40 "$log" >&2; exit 1; }
      grep -a '^FIGHT' "$log"
    done
  done
  chmod +x "$files"/net/*/Kinds
  for version in automatic fused; do
    echo "ARM net $version"
    "$files/net/$version/Kinds" measure --workers 1
  done
}

"$1"
