#!/bin/bash
# run.sh <cores> shape... : old against new, alternating in one process
here=$(cd "$(dirname "$0")" && pwd); c=$1; shift
exec taskset -c $c dotnet $here/out/host/RvHost.dll ${ARMS:-old,new} "$@"
