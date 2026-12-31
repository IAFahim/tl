#!/usr/bin/env bash
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
root="$(cd "$here/../../.." && pwd)"
play() { bash "$here/play.sh" "$@"; }
hash() { sed -n 's/^hash=\([0-9]*\) .*/\1/p' "$root/artifacts/play/$1.txt"; }
fail() { echo "FAILED: $1" >&2; exit 1; }

play "$root/demos/stats/stats.scene.json" --game "$root/demos/shared/Stats"
for scene in "$root"/demos/inventory/*.scene.json; do play "$scene" --game "$root/demos/shared/Inventory"; done
play "$here/Game/Timelines/fight-written.scene.json" --game "$here/Game" --steps 300
written="$(hash net)"
if play "$here/Game/Timelines/fight.scene.json" --game "$here/Game" --steps 300; then fail "the .NET host cannot know what the game's own system decides"; fi
[ "$(hash unity)" = "$written" ] || fail "the game's own system did not stop the fighters when the written scene does"
broken="$root/artifacts/play-broken"
rm -rf "$broken"
cp -r "$here/Game" "$broken"
sed -i.bak 's/requests.StopAll();/if (UnityEngine.Input.GetKey("s")) requests.StopAll();/' "$broken/Referee.cs"
if play "$broken/Timelines/fight.scene.json" --game "$broken" --steps 10 --unity-only 2> "$broken/said.txt"; then fail "a system that cannot run here was left out without an error"; fi
grep -q "cannot run without Unity: Referee" "$broken/said.txt" || fail "the message does not name the system"
echo "every game gave the expected hash"
