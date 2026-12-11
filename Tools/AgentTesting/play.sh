#!/bin/bash
# Play page shots per theme. Args: THEMES.
cd "$(dirname "$0")"; source lib.sh
state; [ "$P" = "True" ] || play
sleep 2
th() { echo "$1" > ../../Temp/theme.txt; u cs/_theme.cs >/dev/null; sleep 1; }
pl() { echo "$1" > ../../Temp/play.txt; u cs/_play.cs >/dev/null; sleep 3; }
shot() { echo "$1" > ../../Temp/shot.txt; u cs/_shotstep.cs >/dev/null; sleep 2; }
th home
th "own all"
for t in ${1:-default}; do
  th "use $t"; sleep 1
  pl "open 2"; shot "play_match_$t"
  pl "open 0"; shot "play_skills_$t"
  pl "open 3"; shot "play_replays_$t"
  pl close
done
th "use default"
