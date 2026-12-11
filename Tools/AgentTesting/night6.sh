#!/bin/bash
cd "$(dirname "$0")"; source lib.sh
u cs/_reimp.cs >/dev/null; sleep 3
compile || exit 1
bash hud.sh "default light"
th() { echo "$1" > ../../Temp/theme.txt; u cs/_theme.cs >/dev/null; sleep 1; }
shot() { echo "$1" > ../../Temp/shot.txt; u cs/_shotstep.cs >/dev/null; sleep 2; }
for t in default light; do th "use $t"; th "menu File"; shot "menu_file_$t"; th "menu Robot"; shot "menu_robot_$t"; th "menu close"; done
th "use default"
