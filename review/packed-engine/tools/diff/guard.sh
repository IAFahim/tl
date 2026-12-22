#!/bin/bash
# guard.sh [driver options]: same as run.sh with every native block of tl behind guard pages
here=$(cd "$(dirname "$0")" && pwd)
export DOTNET_ProcessorCount=${DOTNET_ProcessorCount:-2}
exec taskset -c ${CORES:-0,1} env LD_PRELOAD=$here/guard/guard.so ${GUARD_ENV:-} dotnet $here/out/driver/DiffDriver.dll "$@"
