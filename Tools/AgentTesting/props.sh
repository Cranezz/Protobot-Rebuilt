#!/bin/bash
# Part properties panel + Notebook shots per theme (demo robot). Args: THEMES.
cd "$(dirname "$0")"; source lib.sh
state; [ "$P" = "True" ] || play
sleep 2
th() { echo "$1" > ../../Temp/theme.txt; u cs/_theme.cs >/dev/null; sleep 1; }
shot() { echo "$1" > ../../Temp/shot.txt; u cs/_shotstep.cs >/dev/null; sleep 2; }
step() { echo $1 > ../../Temp/steps.txt; u cs/t_step.cs >/dev/null; }
th home
echo "Override Demo Robot.pbb" > ../../Temp/sample.txt; u cs/t_loadsample.cs
for i in 1 2 3 4 5 6 7 8; do step 30; done
echo 1 > ../../Temp/closedialogs.txt; u cs/_dialogs.cs
echo CCHL > ../../Temp/selpart.txt; u cs/_selpart.cs
for i in 1 2; do step 20; done
for t in ${1:-default}; do th "use $t"; sleep 2; shot "props_$t"; done
echo none > ../../Temp/selpart.txt; u cs/_selpart.cs
for n in 0 3; do
  echo "open $n" > ../../Temp/nb.txt; u cs/_nb.cs; for i in 1 2; do step 20; done
  for t in ${1:-default}; do th "use $t"; sleep 2; shot "nb${n}_$t"; done
done
echo close > ../../Temp/nb.txt; u cs/_nb.cs
th "use default"
