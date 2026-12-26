#!/usr/bin/env bash
set -euo pipefail
root="$(cd "$(dirname "$0")/../../.." && pwd)"
project="$root/artifacts/fight-check"
fight="$project/Assets/Fight"
rm -rf "$project"
mkdir -p "$project/ProjectSettings" && touch "$project/ProjectSettings/ProjectVersion.txt"
bash "$root/eng/unity/fight/prepare.sh" "$root" "$project" --package "$root/unity"
rm -rf "$fight/Runner" "$fight/Written/Packed.cs"
cp -r "$root/eng/unity/fight/Check" "$fight/Check"
echo '{ "name": "FightCheck", "references": ["FightCommon", "FightWritten", "FightFused", "Tl.Unity", "Unity.Entities"], "allowUnsafeCode": true }' > "$fight/Check/FightCheck.asmdef"
STANDIN_LEAKS=1 STANDIN_EXTRA="$fight" STANDIN_TARGETS=FightCheck FIGHT_FILES="$project/Assets/Resources" bash "$root/eng/unity/standin/run.sh" "$root/unity" Same -v | tee "$project/check.txt"
grep -q "no leaks" "$project/check.txt" || { echo "FAILED: the fight left memory behind" >&2; exit 1; }
