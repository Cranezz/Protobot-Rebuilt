#!/bin/bash
# Multiplayer screen screenshots. Args: "PAGES" "THEMES" (defaults: Servers, default light).
cd "$(dirname "$0")"; source lib.sh
state; [ "$P" = "True" ] || play
sleep 2
th() { echo "$1" > ../../Temp/theme.txt; u cs/_theme.cs >/dev/null; sleep 1; }
shot() { echo "$1" > ../../Temp/shot.txt; u cs/_shotstep.cs >/dev/null; sleep 2; }
th home
for t in ${2:-default light}; do
  th "use $t"; sleep 2
  for p in ${1:-Servers}; do th "page $p"; sleep 2; shot "mp_${p}_$t"; done
  th closemp; sleep 2
done
th "use default"
