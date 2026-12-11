#!/bin/bash
cd "$(dirname "$0")"; source lib.sh
state; [ "$P" = "True" ] || play
sleep 2
th() { echo "$1" > ../../Temp/theme.txt; u cs/_theme.cs >/dev/null; sleep 1; }
shot() { echo "$1" > ../../Temp/shot.txt; u cs/_shotstep.cs >/dev/null; sleep 2; }
th home
th "own all"
for t in ${1:-default}; do
  th "use $t"; sleep 1
  echo open > ../../Temp/sheet.txt; u cs/_sheet.cs; sleep 3
  shot "sheet_$t"
  echo close > ../../Temp/sheet.txt; u cs/_sheet.cs; echo 3 > ../../Temp/steps.txt; u cs/t_step.cs >/dev/null
done
th "use default"
