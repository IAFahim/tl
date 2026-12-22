#!/bin/bash
# usage: run.sh [driver options]; runs on cores 0,1 only
here=$(cd "$(dirname "$0")" && pwd)
export DOTNET_ProcessorCount=${DOTNET_ProcessorCount:-2} DOTNET_TieredCompilation=${DOTNET_TieredCompilation:-1}
exec taskset -c ${CORES:-0,1} dotnet $here/out/driver/DiffDriver.dll "$@"
