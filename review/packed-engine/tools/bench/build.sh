#!/bin/bash
# build.sh <arm> <tl tree>
here=$(cd "$(dirname "$0")" && pwd); arm=$1; tree=$(cd "$2" && pwd)
o="-c Release -v q -nologo -clp:ErrorsOnly -nodeReuse:false -p:UseSharedCompilation=false -p:NuGetAudit=false"
[ -f $here/out/host/RvHost.dll -a -z "$HOST" ] || dotnet build $here/host/host.csproj $o -o $here/out/host
mkdir -p $here/arms/$arm; sed "s#\$(ArmSource)#$here/arm#; s#\$(TlRoot)#$tree#g" $here/arm/arm.csproj > $here/arms/$arm/arm.csproj; cp $here/global.json $here/arms/
dotnet build $here/arms/$arm/arm.csproj $o -p:TlRoot=$tree ${NOOPT:+-p:NoOptIn=1} -o $here/out/$arm 2>&1 | grep -v "^$" | sort -u | head -20
ls -la $here/out/$arm/RvArm.dll
