#!/bin/bash
# Score reveal screenshots per theme: demo robot, a match finished at once, the breakdown. Args: THEMES.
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
echo "open match" > ../../Temp/game.txt; u cs/_game.cs
for i in 1 2; do step 20; done
echo run > ../../Temp/game.txt; u cs/_game.cs
for i in 1 2 3; do step 30; done
echo finish > ../../Temp/game.txt; u cs/_game.cs
for i in 1 2 3 4 5 6; do step 30; done
echo reveal > ../../Temp/game.txt; u cs/_game.cs
for i in 1 2 3 4; do step 30; done
for t in ${1:-default}; do th "use $t"; sleep 2; shot "reveal_$t"; done
echo exit > ../../Temp/game.txt; u cs/_game.cs
th "use default"
