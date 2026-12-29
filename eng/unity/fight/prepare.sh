#!/usr/bin/env bash
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
usage() { echo "usage: prepare.sh <clone of tl> <Unity project> [--package <folder that holds com.tl.unity>] [--lean] [--tracks]" >&2; exit 2; }
[ "$#" -ge 2 ] || usage
tl="$(cd "$1" && pwd)"
project="$2"
shift 2
unity="$here/../../../unity"
lean=0
tracks=0
while [ "$#" -gt 0 ]; do
  case "$1" in
    --package) [ "$#" -ge 2 ] || usage; unity="$2"; shift 2 ;;
    --lean) lean=1; shift ;;
    --tracks) tracks=1; shift ;;
    *) usage ;;
  esac
done
package="$(cd "$unity" && pwd)/com.tl.unity"
case "$(uname -s)" in MINGW* | MSYS* | CYGWIN*) native() { cygpath -m "$1"; } ;; *) native() { printf '%s' "$1"; } ;; esac
[ -f "$project/ProjectSettings/ProjectVersion.txt" ] || { echo "no Unity project at $project" >&2; exit 1; }
[ -f "$tl/benchmarks/Fight/Fight.csproj" ] || { echo "no benchmarks/Fight in $tl" >&2; exit 1; }
commit="$(sed -n 's#.*github.com/IAFahim/tl/tree/\([0-9a-f]\{40\}\)/.*#\1#p' "$package/Tl.Core/README.md")"
project="$(cd "$project" && pwd)"
assets="$project/Assets"
rm -rf "$assets/Fight" "$assets/Editor" "$assets/Resources"
mkdir -p "$assets/Fight/Common" "$assets/Fight/Written" "$assets/Fight/Fused" "$assets/Fight/Runner" "$assets/Editor" "$assets/Resources" "$project/Packages"

assembly() {
  local folder="$1" name="$2" references=""
  shift 2
  for reference in "$@"; do references="$references${references:+, }\"$reference\""; done
  printf '{ "name": "%s", "references": [%s], "allowUnsafeCode": true, "autoReferenced": true }\n' "$name" "$references" > "$assets/Fight/$folder/$name.asmdef"
  printf '%s\n' -langversion:latest > "$assets/Fight/$folder/csc.rsp"
}

game_references=(FightCommon Tl.Core Tl.Unity Unity.Burst Unity.Collections Unity.Entities Unity.Mathematics)
assembly Common FightCommon
assembly Written FightWritten "${game_references[@]}"
assembly Fused FightFused "${game_references[@]}"
assembly Runner FightRunner FightCommon FightWritten FightFused Unity.Burst Unity.Collections
echo "-define:FIGHT_FUSED" >> "$assets/Fight/Fused/csc.rsp"
[ "$lean" = 0 ] || echo "-define:FIGHT_LEAN" >> "$assets/Fight/Written/csc.rsp"
cp "$here"/Common/*.cs "$assets/Fight/Common/"
cp "$here"/Runner/*.cs "$assets/Fight/Runner/"
cp "$here"/Editor/*.cs "$assets/Editor/"
for version in Written Fused; do cp "$tl/benchmarks/Fight/Domain.cs" "$tl/benchmarks/Fight/Rules.cs" "$here"/Game/*.cs "$assets/Fight/$version/"; done

engine="$(mktemp -d)"
trap 'rm -rf "$engine" || true' EXIT
if [ -n "$commit" ]; then
  git -C "$tl" cat-file -e "$commit^{commit}" 2>/dev/null || git -C "$tl" fetch -q origin "$commit"
  git -C "$tl" archive "$commit" | tar -x -C "$engine"
else
  source="$(git -C "$package" rev-parse --show-toplevel)"
  commit="$(git -C "$source" rev-parse HEAD)"
  git -C "$source" archive HEAD src benchmarks/Fight tools Directory.Build.props Directory.Build.targets NuGet.Config global.json | tar -x -C "$engine"
fi
rm -rf "$engine/benchmarks/Fight"
mkdir -p "$engine/benchmarks/Fight/Fused"
cp "$tl"/benchmarks/Fight/*.cs "$tl"/benchmarks/Fight/*.csproj "$engine/benchmarks/Fight/"
cp "$tl"/benchmarks/Fight/Fused/*.csproj "$engine/benchmarks/Fight/Fused/"
bake() {
  local source="$1" out="$2"
  shift 2
  (cd "$engine" && dotnet run -c Release --project "benchmarks/Fight/$source" -- export --out "$(native "$out")" "$@")
}

change() {
  local source="$1" version="$2" change="$3" kind="$4"
  bake "$source" "$engine/changed" "--$change" "$kind"
  for file in library.bytes rules.bytes expected.txt; do mv "$engine/changed/$version-$file" "$assets/Resources/$version-$change-$kind-$file"; done
}

bake Fight.csproj "$assets/Resources"
bake Fused/Fight.Fused.csproj "$assets/Resources"
if [ "$tracks" = 1 ]; then
  for kind in animation motion impulse blow window guard harm boon cost cue glow footstep; do
    change Fight.csproj written twice "$kind"
    [ "$kind" = footstep ] || change Fused/Fight.Fused.csproj fused twice "$kind"
  done
  for kind in animation cue glow footstep; do
    change Fight.csproj written without "$kind"
    [ "$kind" = footstep ] || change Fused/Fight.Fused.csproj fused without "$kind"
  done
fi

cat > "$project/Packages/manifest.json" <<JSON
{
  "dependencies": {
    "com.tl.unity": "file:$(native "$package")",
    "com.unity.burst": "1.8.25",
    "com.unity.collections": "6.7.0",
    "com.unity.entities": "6.7.0",
    "com.unity.modules.androidjni": "1.0.0"
  }
}
JSON
rm -f "$project/Packages/packages-lock.json"
line="tl.unity $(git -C "$package" rev-parse --short=8 HEAD), its engine tl ${commit:0:8}, rules tl $(git -C "$tl" rev-parse --short=8 HEAD), player $(git -C "$here" rev-parse --short=8 HEAD), entry buffers $([ "$lean" = 0 ] && echo "as generated" || echo "of 1")"
printf '%s\n' "$line" > "$assets/Resources/build.txt"
echo "prepared $project: $line"
