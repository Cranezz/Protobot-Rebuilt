#!/bin/bash
# Eight quick lifts of the rigged team cascade (Play running, the test copy open, elements off): each simulates, drives
# the winch up 2.5 s, reports stage 1's height and the ropes, stops. $1 = "off": the drum end's look-ahead off.
cd "$(dirname "$0")" && source lib.sh
flag=false; [ "$1" = "off" ] && flag=true
echo "typeof(Protobot.Motion.Sandbox).GetField(\"SpoolAheadOff\", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, $flag); return \"spool ahead off $flag\";" > cs/_spoolflag.cs; u cs/_spoolflag.cs
run() { echo "$1" > ../../Temp/cascrun.txt; u cs/t_casc_run.cs >/dev/null; }
for k in 1 2 3 4 5 6 7 8; do run sim; sleep 0.5; run "drive 1"; sleep 2.5; echo read > ../../Temp/cascrun.txt; s=$(call cs/t_casc_run.cs; echo "$R" | grep "stage 1" | cut -d, -f1); echo "$s :: $(u cs/t_strflags.cs)"; run "drive 0"; run stop; sleep 1; done
