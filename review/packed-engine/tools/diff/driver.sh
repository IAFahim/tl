#!/bin/bash
here=$(cd "$(dirname "$0")" && pwd); cd $here
dotnet build driver/driver.csproj -c Release -v q -nologo -nodeReuse:false -p:UseSharedCompilation=false -o out/driver 2>&1 | grep -E "error|Warn|Elapsed" | sort -u
