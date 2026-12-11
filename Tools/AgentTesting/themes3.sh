#!/bin/bash
# Every case theme on the build view (demo robot, a C-channel selected) and the Multiplayer shop. Default theme after.
cd "$(dirname "$0")"; source lib.sh
state; [ "$P" = "True" ] || play
sleep 2
th() { echo "$1" > ../../Temp/theme.txt; u cs/_theme.cs >/dev/null; sleep 1; }
shot() { echo "$1" > ../../Temp/shot.txt; u cs/_shotstep.cs >/dev/null; sleep 2; }
step() { echo $1 > ../../Temp/steps.txt; u cs/t_step.cs >/dev/null; }
ALL="theme.slate theme.forest theme.crimson theme.sand theme.ocean theme.grape theme.red theme.blue theme.mint theme.aurora theme.synthwave theme.circuit theme.nebula theme.molten theme.prism"
th home
th "own all"
echo "Override Demo Robot.pbb" > ../../Temp/sample.txt; u cs/t_loadsample.cs
for i in 1 2 3 4 5 6 7 8; do step 30; done
echo 1 > ../../Temp/closedialogs.txt; u cs/_dialogs.cs
echo CCHL > ../../Temp/selpart.txt; u cs/_selpart.cs
for t in $ALL; do
  n=${t#theme.}
  th "use $t"; step 6; shot "t3_${n}_build"
done
echo none > ../../Temp/selpart.txt; u cs/_selpart.cs
for t in $ALL; do
  n=${t#theme.}
  th "use $t"; th "page Servers"; sleep 2; step 6; shot "t3_${n}_mp"; th closemp; step 3
done
th "use default"
