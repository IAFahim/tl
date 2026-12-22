#!/bin/bash
# build.sh feat|base PART
cd /home/user/rv/gen/$1 && Part=$2 nice dotnet build -c Release -v q -clp:ErrorsOnly -m:1 -nodeReuse:false 2>&1 | grep -E "error|warn|Elapsed" | sort -u | head -${3:-25}
