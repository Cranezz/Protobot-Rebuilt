#!/bin/bash
# Theme template check: Play, home menu closed, screenshots of the build screen and Settings > Appearance in each theme.
cd "$(dirname "$0")"; source lib.sh
play
sleep 2
echo nointro > ../../Temp/theme.txt; u cs/_theme.cs >/dev/null
sleep 2
shot() { echo "$1" > ../../Temp/shot.txt; u cs/_shotstep.cs >/dev/null; sleep 3; }
for t in default dark light; do
  step "theme $t"
  echo "use $t" > ../../Temp/theme.txt; u cs/_theme.cs
  sleep 1; shot "build_$t"
  echo "appearance" > ../../Temp/theme.txt; u cs/_theme.cs >/dev/null
  sleep 2; shot "appear_$t"
  echo "close" > ../../Temp/theme.txt; u cs/_theme.cs >/dev/null
done
echo "use default" > ../../Temp/theme.txt; u cs/_theme.cs
ls -la ../../Assets/Screenshots/ | grep -i "build_\|appear_"
