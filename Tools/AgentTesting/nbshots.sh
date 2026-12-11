#!/bin/bash
# Notebook sections per theme (build already loaded). Args: SECTIONS THEMES.
cd "$(dirname "$0")"; source lib.sh
state; [ "$P" = "True" ] || play
th() { echo "$1" > ../../Temp/theme.txt; u cs/_theme.cs >/dev/null; sleep 1; }
shot() { echo "$1" > ../../Temp/shot.txt; u cs/_shotstep.cs >/dev/null; sleep 2; }
step() { echo $1 > ../../Temp/steps.txt; u cs/t_step.cs >/dev/null; }
for n in ${1:-0 3}; do
  echo "open $n" > ../../Temp/nb.txt; u cs/_nb.cs; for i in 1 2; do step 20; done
  for t in ${2:-default light}; do th "use $t"; sleep 2; step 3; shot "nb${n}_$t"; done
done
echo close > ../../Temp/nb.txt; u cs/_nb.cs
th "use default"
