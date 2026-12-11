#!/bin/bash
# The case opening's result card for a theme and a profile picture (fake, no server). Args: none.
cd "$(dirname "$0")"; source lib.sh
state; [ "$P" = "True" ] || play
sleep 2
th() { echo "$1" > ../../Temp/theme.txt; u cs/_theme.cs >/dev/null; sleep 1; }
shot() { echo "$1" > ../../Temp/shot.txt; u cs/_shotstep.cs >/dev/null; sleep 2; }
step() { echo $1 > ../../Temp/steps.txt; u cs/t_step.cs >/dev/null; }
lk() { echo "$1" > ../../Temp/locker.txt; u cs/_locker.cs; }
th home
th "own all"
lk page
for item in "theme theme.aurora" "profile avatar.gear"; do
  lk "fake $item"
  for i in $(seq 1 24); do step 20; sleep 0.5; done
  shot "open_${item##*.}"
  lk done
  step 10
done
lk close
