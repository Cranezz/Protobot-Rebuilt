# Phase A rooms with two copies: the editor makes a room by Quick match and takes the sample robot; the test app
# (Build/Test) Quick-matches in with -sample -team blue -autoready. Usage: bash mp_flow.sh (then cs/_mpstart.cs).
cd "$(dirname "$0")"; source lib.sh
play && sleep 25; u cs/t_playunfocused.cs; u cs/_closelaunch.cs; u cs/_mpopen.cs; sleep 6
echo quick > ../../Temp/mproom.txt; u cs/_mproom.cs; sleep 10
echo sample > ../../Temp/mproom.txt; u cs/_mproom.cs; sleep 15
echo ready > ../../Temp/mproom.txt; u cs/_mproom.cs; sleep 3
GUESTLOG="C:\Dev\ProtobotRebuiltV2\ProtobotRebuiltV2\Tools\AgentTesting\guest.log"; rm -f guest.log
powershell -NoProfile -Command "\$p = Start-Process -FilePath 'C:\Dev\ProtobotRebuiltV2\Build\Test\ProtobotRebuiltV2.exe' -ArgumentList '-profile p2 -age-test adult -quickmatch -sample -team blue -autoready -logFile $GUESTLOG' -WindowStyle Minimized -PassThru; \$p.Id" > guest.pid
for i in $(seq 1 24); do sleep 5; if grep -q "connected to the host\|failed\|not connected" guest.log 2>/dev/null; then break; fi; done
grep "\[Online\]" guest.log | tail -5
grep -q "connected to the host" guest.log || fail "the test app didn't get into the room"
sleep 8; echo state > ../../Temp/mproom.txt; u cs/_mproom.cs
