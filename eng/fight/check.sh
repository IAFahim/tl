#!/usr/bin/env bash
set -euo pipefail
root="$(cd "$(dirname "$0")/../.." && pwd)"
project="$root/artifacts/fight-check"
fight="$project/Assets/Fight"
rm -rf "$project"
mkdir -p "$project/ProjectSettings" && touch "$project/ProjectSettings/ProjectVersion.txt"
bash "$root/eng/fight/prepare.sh" "$root/external/tl-kinds" "$project" --package "$root"
rm -rf "$fight/Runner" "$fight/Written/Packed.cs"
cp -r "$root/eng/fight/Check" "$fight/Check"
echo '{ "name": "FightCheck", "references": ["FightCommon", "FightWritten", "FightFused", "Tl.Unity", "Unity.Entities"], "allowUnsafeCode": true }' > "$fight/Check/FightCheck.asmdef"
STANDIN_EXTRA="$fight" STANDIN_TARGETS=FightCheck FIGHT_FILES="$project/Assets/Resources" bash "$root/eng/standin/run.sh" "$root" Same -v
