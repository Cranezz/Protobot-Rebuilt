#!/bin/bash
# Simulate workspace screenshots per theme: demo robot, sandbox running, Devices docked on a motor. Args: THEMES.
cd "$(dirname "$0")"; source lib.sh
state; [ "$P" = "True" ] || play
sleep 2
th() { echo "$1" > ../../Temp/theme.txt; u cs/_theme.cs >/dev/null; sleep 1; }
shot() { echo "$1" > ../../Temp/shot.txt; u cs/_shotstep.cs >/dev/null; sleep 2; }
th home
th "own all"
echo "Override Demo Robot.pbb" > ../../Temp/sample.txt; u cs/t_loadsample.cs
echo 30 > ../../Temp/steps.txt
for i in 1 2 3 4 5 6 7 8; do u cs/t_step.cs >/dev/null; done
echo 1 > ../../Temp/closedialogs.txt; u cs/_dialogs.cs
echo start > ../../Temp/simgo.txt; u cs/_simgo.cs
echo 20 > ../../Temp/steps.txt; u cs/t_step.cs >/dev/null
u cs/_devfocus.cs
sleep 4
for t in ${1:-default}; do
  th "use $t"; sleep 3; shot "sim_$t"
done
echo stop > ../../Temp/simgo.txt; u cs/_simgo.cs
th "use default"
