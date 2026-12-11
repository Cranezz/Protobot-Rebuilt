#!/bin/bash
cd "$(dirname "$0")"; source lib.sh
state; [ "$P" = "True" ] || play
sleep 2
th() { echo "$1" > ../../Temp/theme.txt; u cs/_theme.cs >/dev/null; sleep 1; }
shot() { echo "$1" > ../../Temp/shot.txt; u cs/_shotstep.cs >/dev/null; sleep 2; }
step() { echo $1 > ../../Temp/steps.txt; u cs/t_step.cs >/dev/null; }
d() { echo "$1" > ../../Temp/dlg.txt; u cs/_dlg.cs; }
th home; th nointro
for t in ${1:-default light}; do
  th "use $t"; d save; d "say This screw is too short to reach a nut: try 1\""; step 4; shot "dlg_$t"; d close; step 2
done
th "use default"
