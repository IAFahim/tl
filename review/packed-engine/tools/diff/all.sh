#!/bin/bash
here=$(cd "$(dirname "$0")" && pwd); cd $here
./driver.sh; ./build.sh base ${BASE:-/home/user/rv/diff-base} | grep -E "error|warn|Game.dll"; ./build.sh feat ${FEAT:-/home/user/rv/diff-feat} | grep -E "error|Game.dll"
