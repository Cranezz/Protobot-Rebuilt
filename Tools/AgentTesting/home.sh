#!/bin/bash
# Home menu screenshots in each theme (Play, intro off, launch window up). Args: themes (default "default dark light").
cd "$(dirname "$0")"; source lib.sh
state; [ "$P" = "True" ] || play
sleep 2
th() { echo "$1" > ../../Temp/theme.txt; u cs/_theme.cs >/dev/null; sleep 1; }
shot() { echo "$1" > ../../Temp/shot.txt; u cs/_shotstep.cs >/dev/null; sleep 2; }
th home
for t in ${1:-default dark light}; do th "use $t"; shot "home_$t"; done
th "use default"
