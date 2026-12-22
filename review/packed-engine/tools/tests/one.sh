#!/bin/bash
# one.sh tree tag core project... : runs suites one after another on one core
t=$1; tag=$2; c=$3; shift 3; cd /home/user/rv/$t; mkdir -p /tmp/tr-$tag
for p in "$@"; do n=$(basename $p)
timeout 900 taskset -c $c dotnet test $p/$n.csproj -c Release --no-build -p:NuGetAudit=false --logger "trx;LogFileName=/tmp/tr-$tag/$n.trx" > /tmp/tr-$tag/$n.log 2>&1
echo "$tag $n exit=$? $(grep -E '^(Passed!|Failed!)' /tmp/tr-$tag/$n.log)" | tee -a /tmp/suite-$tag.txt; done
