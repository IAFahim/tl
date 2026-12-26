#!/bin/bash
set -e
here="$(cd "$(dirname "$0")" && pwd)"
top="$(dirname "$here")"
for project in Unity Driver Runner; do
  [ -f "$here/$project/$project.csproj" ] || continue
  dotnet build "$here/$project" -c Release -v q -nologo > /tmp/standin-publish.log 2>&1 || { grep -E "error" /tmp/standin-publish.log | sort -u | head -40; exit 1; }
done
dotnet restore "$here/../../../../unity/com.tl.unity/Tools~/Tl.Gen.Unity" -v q -nologo || exit 1
next="$top/bin.$$"
rm -rf "$next"
mkdir -p "$next"
cp -r "$here/Driver/bin/Release/net10.0" "$next/driver"
roslyn="$(dotnet --list-sdks | tail -1 | sed 's/^\([^ ]*\) \[\(.*\)\]\r*$/\2\/\1/')/Roslyn/bincore"
[ -f "$roslyn/Microsoft.CodeAnalysis.CSharp.dll" ] && cp "$roslyn/Microsoft.CodeAnalysis.dll" "$roslyn/Microsoft.CodeAnalysis.CSharp.dll" "$next/driver/"
[ -d "$here/Runner/bin/Release/net10.0" ] && cp -r "$here/Runner/bin/Release/net10.0" "$next/runner"
cp "$here/Unity/bin/Release/net10.0/UnityStandIn.dll" "$next/UnityStandIn.dll"
rm -rf "$top/bin.old"
[ -d "$top/bin" ] && mv -T "$top/bin" "$top/bin.old"
mv -T "$next" "$top/bin"
rm -rf "$top/bin.old"
echo published
