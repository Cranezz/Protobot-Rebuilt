#!/bin/bash
# The room page: hosts a private room, shots before/after the sample robot and Ready, then leaves. Args: THEMES.
cd "$(dirname "$0")"; source lib.sh
state; [ "$P" = "True" ] || play
sleep 2
th() { echo "$1" > ../../Temp/theme.txt; u cs/_theme.cs >/dev/null; sleep 1; }
shot() { echo "$1" > ../../Temp/shot.txt; u cs/_shotstep.cs >/dev/null; sleep 2; }
mp() { echo "$1" > ../../Temp/mproom.txt; u cs/_mproom.cs; }
th home
th "page Servers"; sleep 3
u cs/_hostpriv.cs >/dev/null
for i in $(seq 1 30); do sleep 2; r=$(mp state); case "$r" in code*) break;; esac; done
echo "$r" | head -2
th "page Lobby"; sleep 3
for t in ${1:-default light}; do th "use $t"; sleep 2; th "page Lobby"; sleep 3; shot "room_$t"; done
mp sample >/dev/null; sleep 15; mp ready >/dev/null; sleep 4
th "use default"; sleep 2; th "page Lobby"; sleep 4; shot room_ready
mp leave; sleep 3; th closemp
