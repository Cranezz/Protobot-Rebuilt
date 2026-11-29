#!/bin/bash
# The rigged team cascade (fresh test copy, no game elements): three times up 4 s (tops out and stalls) and down 3 s;
# prints the robot's turn and travel after each.
cd "$(dirname "$0")" && source lib.sh
state; [ "$P" = "True" ] || { play; sleep 15; }
cp "/c/Users/kille/Downloads/THE robot (cascade rigged).pbb" "../../Temp/THE robot (test copy).pbb"
echo 'C:\Dev\ProtobotRebuiltV2\ProtobotRebuiltV2\Temp\THE robot (test copy).pbb' > ../../Temp/openfile.txt
u cs/t_openfile.cs >/dev/null; sleep 25
[ "$1" = "elements" ] || { echo noelements > ../../Temp/drift.txt; u cs/t_drift.cs >/dev/null; }
run() { echo "$1" > ../../Temp/cascrun.txt; u cs/t_casc_run.cs >/dev/null; }
run sim; sleep 2; echo start > ../../Temp/drift.txt; u cs/t_drift.cs >/dev/null; echo read > ../../Temp/drift.txt
for k in 1 2 3; do
  run "drive 1"; sleep 4; up=$(echo read > ../../Temp/cascrun.txt; call cs/t_casc_run.cs; echo "$R" | grep "stage 1" | cut -d: -f2 | cut -d'"' -f1)
  run "drive -1"; sleep 3; run "drive 0"; sleep 1
  echo "cycle $k: stage 1 up $up; $(u cs/t_drift.cs | head -1 | sed 's/the main body //')"
done
run stop
