#!/bin/bash
cd "$(dirname "$0")"; source lib.sh


state; [ "$P" = "True" ] || play
sleep 2
th() { echo "$1" > ../../Temp/theme.txt; u cs/_theme.cs >/dev/null; sleep 1; }
step() { echo $1 > ../../Temp/steps.txt; u cs/t_step.cs >/dev/null; }
th home
th "own all"
echo "Override Demo Robot.pbb" > ../../Temp/sample.txt; u cs/t_loadsample.cs
for i in 1 2 3 4 5 6 7 8; do step 30; done
echo 1 > ../../Temp/closedialogs.txt; u cs/_dialogs.cs
bash nbshots.sh 3 "default light synthwave"
