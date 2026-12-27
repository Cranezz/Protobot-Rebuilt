# Building together with two copies: the editor (host) shares the demo robot; the test build (Build/Test, see
# build_test.sh) joins with -buildjoin CODE -buildpoke (moves a part, places a copy); the host then deletes a part.
# Usage: bash bt_test.sh [nobuild]
cd "$(dirname "$0")"; source lib.sh
GUESTLOG="C:/Dev/ProtobotRebuiltV2/ProtobotRebuiltV2/Tools/AgentTesting/guest.log"
if [ "$1" != "nobuild" ]; then compile; bash build_test.sh | tail -2; fi
play
step "load the demo robot"
cd ../..; echo "Override Demo Robot.pbb" > Temp/sample.txt; cd Tools/AgentTesting; u cs/t_loadsample.cs; sleep 8
step "share"
rm -f ../../Temp/bt_code.txt
cd ../..; echo "joinas editor" > Temp/bt.txt; cd Tools/AgentTesting; u cs/t_bt.cs   # (a saved "viewer" would undo the joiner's changes)
cd ../..; echo share > Temp/bt.txt; cd Tools/AgentTesting; u cs/t_bt.cs
for i in $(seq 1 30); do [ -f ../../Temp/bt_code.txt ] && break; sleep 2; done
[ -f ../../Temp/bt_code.txt ] || stall "sharing didn't finish in 60s"
CODE=$(cat ../../Temp/bt_code.txt | awk '{print $2}'); echo "code: $(cat ../../Temp/bt_code.txt)"
[ -n "$CODE" ] || fail "no code"
step "start the joiner"
rm -f "$GUESTLOG"
powershell -NoProfile -Command "\$p = Start-Process -FilePath 'C:\Dev\ProtobotRebuiltV2\Build\Test\ProtobotRebuiltV2.exe' -ArgumentList '-profile p2 -age-test adult -buildjoin $CODE -buildpoke -logFile $GUESTLOG' -WindowStyle Minimized -PassThru; \$p.Id" > guest.pid
echo "joiner pid $(cat guest.pid)"
for i in $(seq 1 60); do grep -q "\-buildpoke placed" "$GUESTLOG" 2>/dev/null && break; grep -q "buildjoin.*: [^o]" "$GUESTLOG" 2>/dev/null && break; sleep 3; done
grep -a "Build together" "$GUESTLOG" | head -8
sleep 4
step "host sees"
cd ../..; echo state > Temp/bt.txt; cd Tools/AgentTesting; u cs/t_bt.cs
step "host selects part 5"
cd ../..; echo "select 5" > Temp/bt.txt; cd Tools/AgentTesting; u cs/t_bt.cs
sleep 7
grep -a "status" "$GUESTLOG" | tail -1
step "screenshots"
cd ../..; echo "shot bt_bar" > Temp/layout.txt; cd Tools/AgentTesting; u cs/t_layout.cs
printf 'Protobot.Interface.BuildTogetherUi.Open();
return "open";
' > cs/_btopen.cs; u cs/_btopen.cs; rm cs/_btopen.cs; sleep 1
cd ../..; echo "shot bt_dialog" > Temp/layout.txt; cd Tools/AgentTesting; u cs/t_layout.cs
printf 'foreach (var d in UnityEngine.Object.FindObjectsByType<Protobot.Interface.Dialog>(UnityEngine.FindObjectsSortMode.None)) d.Close();
return "closed";
' > cs/_btclose.cs; u cs/_btclose.cs; rm cs/_btclose.cs
step "host deletes a part"
UID1=$(cd ../..; echo state > Temp/bt.txt; cd Tools/AgentTesting; call cs/t_bt.cs >/dev/null; echo "$R" | grep -a "^Place\|^Move" | head -1 | awk '{print $2}')
cd ../..; echo "delete 10" > Temp/bt.txt; cd Tools/AgentTesting; u cs/t_bt.cs
sleep 12
grep -a "status" "$GUESTLOG" | tail -3
step "leave"
cd ../..; echo leave > Temp/bt.txt; cd Tools/AgentTesting; u cs/t_bt.cs
sleep 6
grep -a "Build together\|stopped sharing" "$GUESTLOG" | tail -3
powershell -NoProfile -Command "Stop-Process -Id $(cat guest.pid) -Force -ErrorAction SilentlyContinue"
echo done
