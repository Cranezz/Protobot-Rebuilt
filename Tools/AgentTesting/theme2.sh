#!/bin/bash
# Theme check, part 2: a top-bar menu and the Settings pages, in Default and Light. Play must already be running.
cd "$(dirname "$0")"; source lib.sh
shot() { echo "$1" > ../../Temp/shot.txt; u cs/_shotstep.cs >/dev/null; sleep 3; }
th() { echo "$1" > ../../Temp/theme.txt; u cs/_theme.cs >/dev/null; sleep 1; }
for t in default light; do
  step "theme $t"
  th "use $t"
  th "menu File"; shot "menu_$t"; th "menu File"
  for s in Preferences Graphics Keys Controller; do th "appearance $s"; sleep 3; shot "set${s}_$t"; th close; done
done
th "use default"
