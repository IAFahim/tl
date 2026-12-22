#!/bin/bash
D="$(dirname "$0")/bin/Release/net10.0/SharedPlaybacks.dll"
C="--mode check --cells ${CELLS:-2000x40,3000x2,777x100,1001x4,1500x1} $EXTRA"
rm -f /tmp/shared-check[1-8]
r(){ dotnet $D $C "$@" 2>&1; }
r --starts Random --rough > /tmp/shared-check1 & r --starts Random --rough --churn 0.01 > /tmp/shared-check2 & r --starts Random --rough --once --churn 0.02 >/tmp/shared-check3 & r --starts UnitTypes --rough --share --churn 0.01 > /tmp/shared-check4 & wait
r --starts KindShape --rough --once > /tmp/shared-check5 & r --starts KindShape --share --rough > /tmp/shared-check6 & r --starts KindShape --share --rough --once --churn 0.03 > /tmp/shared-check7 & r --starts Random --rough --churn 0.3 >/tmp/shared-check8 & wait
echo "ok $(cat /tmp/shared-check[1-8] | grep -c 'check ok') failed $(cat /tmp/shared-check[1-8] | grep -vc 'check ok')"; grep -hv "check ok" /tmp/shared-check[1-8] | head -8
