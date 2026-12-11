#!/bin/bash
# Game setup + match HUD screenshots per theme (demo robot). Args: THEMES.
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
for i in 1 2 3; do step 20; done
for t in ${1:-default}; do th "use $t"; sleep 2; shot "setup_$t"; done
echo run > ../../Temp/game.txt; u cs/_game.cs
for i in 1 2 3 4 5 6 7 8 9 10; do step 30; done
echo state > ../../Temp/game.txt; u cs/_game.cs
for t in ${1:-default}; do th "use $t"; sleep 2; shot "hud_$t"; done
echo exit > ../../Temp/game.txt; u cs/_game.cs
th "use default"
