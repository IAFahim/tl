#!/usr/bin/env bash
set -euo pipefail
export LC_ALL=C
root="$(cd "$(dirname "$0")/.." && pwd)"
package="$root/unity/com.tl.unity"
tools="$package/Tools~"
check=0
case "${1:-}" in '') ;; --check) check=1 ;; *) echo "usage: tools/sync-unity.sh [--check]" >&2; exit 2 ;; esac
case "$(uname -s)" in MINGW* | MSYS* | CYGWIN*) native() { cygpath -m "$1"; } ;; *) native() { printf '%s' "$1"; } ;; esac
stage="$(mktemp -d)"
trap 'rm -rf "$stage"' EXIT
status=0

stale() { echo "${1#"$root/"} is stale: run tools/sync-unity.sh" >&2; status=1; }

mirror() {
  local from="$1" to="$2" file name
  if [ "$check" = 1 ]; then
    diff -r -q --strip-trailing-cr -x '*.meta' -x '*.gen.csproj' "$from" "$to" >&2 || stale "$to"
    return
  fi
  for file in "$to"/*; do
    name="$(basename "$file")"
    case "$name" in *.meta | *.gen.csproj) continue ;; esac
    [ -e "$from/$name" ] || rm -f "$file" "$file.meta"
  done
  cp "$from"/* "$to"/
}

place() {
  if [ "$check" = 0 ]; then cp "$1" "$2"
  elif ! diff -q --strip-trailing-cr "$1" "$2" >/dev/null 2>&1; then stale "$2"
  fi
}

shared() {
  local from="$1" to="$2" skip="$3" file name
  mkdir -p "$to"
  for file in "$root/$from"/*.cs; do
    name="$(basename "$file")"
    case " $skip " in *" $name "*) continue ;; esac
    tr -d '\r' <"$file" >"$to/$name"
  done
  printf 'global using global::%s;\n' System System.Collections.Generic System.IO System.Linq System.Threading System.Threading.Tasks >"$to/GlobalUsings.cs"
  cat >"$to/README.md" <<MD
# $(basename "$from") (generated)

Copied from \`$from\` by \`tools/sync-unity.sh\`${skip:+, without $skip}.
Do not edit here: change \`$from\` and run the script again.
MD
}

core="$stage/core"
shared src/Tl.Core "$core" ""
cat >"$core/Tl.Core.asmdef" <<'JSON'
{
  "name": "Tl.Core",
  "rootNamespace": "Tl",
  "allowUnsafeCode": true,
  "autoReferenced": true,
  "noEngineReferences": true
}
JSON
printf '%s\n' '-langversion:latest' '-nullable:enable' '-define:TL_SIMD' '-nowarn:UAL0010,UAL0013,UAC0005' >"$core/csc.rsp"
mirror "$core" "$package/Tl.Core"

shared tools/Tl.Gen.Tlb "$stage/bake" "BakeCacheKey.cs TlbInspection.cs TlbReport.cs"
mirror "$stage/bake" "$package/Tl.Unity.Bake/Tlb"

for name in DoesNotGoBackException GoesBack GoesBackAttribute; do place "$root/extensions/Tl.Testing/$name.cs" "$package/Tl.Unity.Testing/Rules/$name.cs"; done

fixtures="$root/tests/Tl.Systems.Tests"
place "$fixtures/Parity/ParityPack.cs" "$package/Tl.Unity.ParityPack/ParityPack.cs"
place "$fixtures/Parity/ParityGame.cs" "$package/Tl.Unity.ParityGame/ParityGame.cs"
place "$fixtures/PureControls/PureControls.cs" "$package/Tl.Unity.KindsPure.Bench/PureControls.cs"
place "$fixtures/TwoAssembly/PushPack.cs" "$package/Tl.Unity.PushPack/PushPack.cs"
place "$fixtures/TwoAssembly/PushGame.cs" "$package/Tl.Unity.PushGame/PushGame.cs"

lines() { tr -d '\r' <"$1" | sed ':a;N;$!ba;s/\n/\\n/g'; }
encoded() { base64 <"$1" | tr -d '\r\n'; }
cat >"$stage/ParityFixtureData.cs" <<CS
namespace ParityTests
{
    public static class ParityFixtureData
    {
        public static byte[] Library() => System.Convert.FromBase64String("$(encoded "$fixtures/Parity/parity.tlib")");
        public static string Script() => "$(lines "$fixtures/Parity/parity.script")";
        public static string Expected() => "$(lines "$fixtures/Parity/parity.expected")";
    }
}
CS
place "$stage/ParityFixtureData.cs" "$package/Tl.Unity.ParityTests/ParityFixtureData.cs"
cat >"$stage/PushLibraryBytes.cs" <<CS
namespace PushTests
{
    public static class PushLibraryBytes
    {
        public static byte[] Bytes()
        {
            return System.Convert.FromBase64String("$(encoded "$fixtures/TwoAssembly/push.tlib")");
        }
    }
}
CS
place "$stage/PushLibraryBytes.cs" "$package/Tl.Unity.PushTests/PushLibraryBytes.cs"

generators=("Tl.Gen.Unity:Tl.Unity" "Tl.Gen.Plain:Tl.Unity.Generate.Plain")
library() { printf '%s/%s/%s.dll' "$package" "${1##*:}" "${1%%:*}"; }
stamp() {
  printf 'sources=%s\n' "$(cd "$root" && {
    find src/Tl.Gen.CSharp -type f -name '*.cs' -not -path '*/obj/*' -not -path '*/bin/*'
    for pair in "${generators[@]}"; do
      find "unity/com.tl.unity/Tools~/${pair%%:*}" -type f \( -name '*.cs' -o -name '*.csproj' \) -not -path '*/obj/*' -not -path '*/bin/*'
    done
  } | sort | while IFS= read -r file; do
    printf 'file %s\n' "$file"
    tr -d '\r' <"$file"
  done | git hash-object --stdin)"
  for pair in "${generators[@]}"; do printf '%s.dll=%s\n' "${pair%%:*}" "$(git hash-object --no-filters "$(library "$pair")")"; done
}
if [ "$(tr -d '\r' <"$tools/generators.stamp")" != "$(stamp)" ]; then
  if [ "$check" = 1 ]; then
    stale "$tools/generators.stamp"
  else
    for pair in "${generators[@]}"; do
      name="${pair%%:*}"
      (cd "$root" && dotnet build "$(native "$tools/$name/$name.csproj")" -c Release --nologo -v q --no-incremental -warnaserror \
        -p:Deterministic=true -p:ContinuousIntegrationBuild=true -p:DebugType=none -p:DebugSymbols=false -p:EmbedAllSources=false \
        -p:GenerateDocumentationFile=false -p:PathMap="$(native "$root")=/_/" -p:OutDir="$(native "$stage/$name/")") >"$stage/$name.log" 2>&1 \
        || { cat "$stage/$name.log" >&2; exit 1; }
      cp "$stage/$name/$name.dll" "$(library "$pair")"
      echo "$name.dll built"
    done
    stamp >"$tools/generators.stamp"
  fi
fi

if [ "$check" = 1 ]; then
  [ "$status" = 1 ] || echo "unity/com.tl.unity matches src, tools and tests"
  exit "$status"
fi
(cd "$root" && dotnet run --project tools/Tl.Unity.Fixtures -c Release -- "$(native "$root/unity")")
echo "unity/com.tl.unity synced"
