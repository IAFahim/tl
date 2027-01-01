#!/bin/bash
set -euo pipefail
if [ $# -ne 1 ]; then echo "usage: test-cli.sh <tl.unity root> (after run.sh --all)"; exit 2; fi
here="$(cd "$(dirname "$0")" && pwd)"
root="$(cd "$1" && pwd)"
out="$here/out/$(echo "$root" | tr '/ ' '__')"
export STANDIN_ROOT="$root" STANDIN_ASSETS="$out/project/Assets"
cd "$out/project"
runner=(dotnet "$here/bin/runner/standin-run.dll" lead "$out" Tl.Unity.Tests)
all="$("${runner[@]}" --list)"
[ -n "$all" ] || { echo "FAIL: no tests discovered"; exit 1; }
subset="$(printf '%s\n' "$all" | grep -F '.PlaybackRulesTests.')"
[ -n "$subset" ] && [ "$subset" != "$all" ] || { echo "FAIL: no distinct filter control"; exit 1; }
failed=0
check() {
    local name="$1" expected="$2" actual
    shift 2
    if actual="$("${runner[@]}" "$@")" && [ "$actual" = "$expected" ]; then
        echo "PASS: $name"
    else
        echo "FAIL: $name"
        failed=1
    fi
}
check short-verbose "$all" -v --list
check long-verbose "$all" --verbose --list
check literal-filter "$subset" PlaybackRulesTests --list
check literal-short-verbose "$subset" PlaybackRulesTests -v --list
check literal-long-verbose "$subset" playbackrulestests --verbose --list
check regex-short-verbose "$subset" '/\.playbackrulestests\./' -v --list
check unmatched-filter '' 'no-such-test-cli-filter' -v --list
check unknown-short-filter '' -no-such-test-cli-filter --list
exit "$failed"
