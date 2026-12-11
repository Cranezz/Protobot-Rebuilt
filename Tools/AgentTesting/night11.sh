#!/bin/bash
cd "$(dirname "$0")"; source lib.sh
u cs/_reimp.cs >/dev/null; sleep 3
compile || exit 1
state; [ "$P" = "True" ] || play
sleep 2
th() { echo "$1" > ../../Temp/theme.txt; u cs/_theme.cs >/dev/null; sleep 1; }
shot() { echo "$1" > ../../Temp/shot.txt; u cs/_shotstep.cs >/dev/null; sleep 2; }
th home
th nointro
th "own all"
for t in default light aurora; do
  th "use $t"
  for s in Preferences Graphics Appearance; do th "appearance $s"; shot "set_${s}_$t"; done
  th close
done
th "use default"
