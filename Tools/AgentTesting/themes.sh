#!/bin/bash
# Every case theme on the home menu, Settings > Appearance and the Multiplayer screen (owned in memory only).
# Args: "THEMES" (default: all case themes). Puts the default theme back after.
cd "$(dirname "$0")"; source lib.sh
state; [ "$P" = "True" ] || play
sleep 2
th() { echo "$1" > ../../Temp/theme.txt; u cs/_theme.cs >/dev/null; sleep 1; }
shot() { echo "$1" > ../../Temp/shot.txt; u cs/_shotstep.cs >/dev/null; sleep 2; }
ALL="theme.slate theme.forest theme.crimson theme.sand theme.ocean theme.grape theme.red theme.blue theme.mint theme.aurora theme.synthwave theme.circuit theme.nebula theme.molten theme.prism"
th home
th "own $ALL"
for t in ${1:-$ALL}; do
  n=${t#theme.}
  th "use $t"; sleep 2
  th "appearance"; sleep 3; shot "th_${n}_app"; th close; sleep 1
  th "page Servers"; sleep 3; shot "th_${n}_mp"; th closemp; sleep 2
done
th "use default"
