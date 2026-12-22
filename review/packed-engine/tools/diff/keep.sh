#!/bin/bash
# copies the harness sources and the shrunk repros to the shared folder
here=$(cd "$(dirname "$0")" && pwd); to=../../review-tools-copy/diff
mkdir -p $to
cd $here && tar --exclude=bin --exclude=obj -cf - contract driver game faults build.sh driver.sh all.sh run.sh keep.sh check.sh patch.py soak2.sh crash.py guard.sh README.md global.json 2>/dev/null | tar -xf - -C $to
