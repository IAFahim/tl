#!/usr/bin/env bash
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
root="$(cd "$here/../../.." && pwd)"
from="${1:-0}" count="${2:-4}"
groups=("${@:3}")
[ "$count" -ge 1 ] 2>/dev/null || { echo "usage: check.sh [first seed] [games of each kind, at least 1] [kinds of games]" >&2; exit 2; }
[ -f "$root/eng/unity/standin/bin/driver/standin-build.dll" ] && [ -f "$root/eng/unity/standin/bin/runner/standin-run.dll" ] || bash "$root/eng/unity/standin/src/publish.sh"
if [ ${#groups[@]} = 0 ]; then groups=(calm,churn,shots,chains,rated,tight rewinds,events,pulses,alone,gaps again,returns,waits everything,full,long); fi
work="$root/artifacts/cross"
rm -rf "$work"
mkdir -p "$work/project/Assets" "$work/project/Packages" "$work/game"
cp -r "$here/Common" "$here/Plain" "$here/Unity" "$here/Check" "$work/game"
cp "$root"/tests/Tl.Systems.Tests/Pack/{PackShrinker,PackStressLibrary,PackStressScript}.cs "$work/game/Common"
dotnet run --project "$here/Gen" -c Release -p:NuGetAudit=false -- "$root/tests/Tl.Systems.Tests/Pack/PackGame.cs" "$work/game/Plain" "$work/game/Unity" \
  Stat Sums Lanes Floats Pulsed Both Odd Pulled Rules Debt Ledger Tuned Chimed Mixed Purse Heading Armed
STANDIN_EXTRA="$work/game" bash "$root/eng/unity/standin/build.sh" "$root/unity" Tl.Unity.ParityTests > "$work/build.txt" || { grep error "$work/build.txt" >&2; exit 1; }
built="$root/eng/unity/standin/out/$(echo "$root/unity" | tr '/ ' '__')"
ln -s "$root/unity/com.tl.unity" "$work/project/Packages/com.tl.unity"
export STANDIN_ROOT="$root/unity" STANDIN_ASSETS="$work/project/Assets"
cd "$work/project"
jobs=()
for group in "${groups[@]}"; do
  dotnet "$root/eng/unity/standin/bin/runner/standin-run.dll" call "$built" Cross.Main "$group" "$from" "$count" > "$work/${group%%,*}.txt" 2>&1 &
  jobs+=($!)
done
failed=0
for i in "${!jobs[@]}"; do
  wait "${jobs[$i]}" || failed=1
  cat "$work/${groups[$i]%%,*}.txt"
done
[ "$failed" = 0 ] || { echo "FAILED: .NET and Unity give different results" >&2; exit 1; }
echo "same results on both hosts"
