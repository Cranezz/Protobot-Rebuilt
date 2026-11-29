#!/bin/bash
# The team's rigged railless cascade in the sandbox (a fresh test copy of Downloads/THE robot (cascade rigged).pbb):
# opens it, lets the screws connect, simulates, reports how far the robot wanders while nothing drives it, every omni
# wheel's spin, then drives the lift up (motor at $1, default 1) and reports the stages.
cd "$(dirname "$0")" && source lib.sh
POWER=${1:-1}
state; [ "$P" = "True" ] || play
step "open a test copy"
cp "/c/Users/kille/Downloads/THE robot (cascade rigged).pbb" "../../Temp/THE robot (test copy).pbb"
echo 'C:\Dev\ProtobotRebuiltV2\ProtobotRebuiltV2\Temp\THE robot (test copy).pbb' > ../../Temp/openfile.txt
u cs/t_openfile.cs
sleep 30
step "simulate, nothing driven"
echo sim > ../../Temp/cascrun.txt; u cs/t_casc_run.cs
sleep 1; echo start > ../../Temp/drift.txt; u cs/t_drift.cs
sleep 5; echo read > ../../Temp/drift.txt; u cs/t_drift.cs
u cs/t_omniwheels.cs; u cs/t_looseparts.cs
echo 30 > ../../Temp/simbodies.txt; u cs/t_simbodies.cs | head -14
step "lift up at $POWER"
echo "drive $POWER" > ../../Temp/cascrun.txt; u cs/t_casc_run.cs
sleep 4; echo read > ../../Temp/cascrun.txt; u cs/t_casc_run.cs; echo read > ../../Temp/drift.txt; u cs/t_drift.cs
echo "drive 0" > ../../Temp/cascrun.txt; u cs/t_casc_run.cs
sleep 3; echo read > ../../Temp/cascrun.txt; u cs/t_casc_run.cs; echo read > ../../Temp/drift.txt; u cs/t_drift.cs
echo stop > ../../Temp/cascrun.txt; u cs/t_casc_run.cs
