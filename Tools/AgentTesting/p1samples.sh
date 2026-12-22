#!/bin/bash
# Drives each driving sample (Sample robots > Drive), a picture of each (p1_s1..), forward, the demo robot's intake and arm.
source "$(dirname "$0")/p1.sh"
long() { local k; for k in $(seq 1 $1); do frames 30; done; }
hold() { echo "$1" > $T/hold.txt; u cs/_hold.cs; }
idx=0
for n in "Override Demo Robot" "Odometry Robot" "6 Motor Drive" "Mecanum Drive"; do
  idx=$((idx+1)); step "$n"; echo "$n" > $T/sdrive.txt; u cs/_sdrive.cs >/dev/null
  for k in $(seq 1 14); do frames 30; sleep 0.3; done
  pic p1_s$idx; hold W; long 4; u cs/_where.cs | cut -c1-200
  if [ "$n" = "Override Demo Robot" ]; then hold I; long 4; u cs/_spin.cs; hold U; long 6; u cs/_where.cs; pic p1_s1u; fi
  hold ""; ./errs.sh
done
