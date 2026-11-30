# Beta 2 fix: a joiner whose connection to the host dropped (the host's app gone, its lobby left behind) can join a new
# shared build ("A session for type: build is already registered" before). Editor hosts; the test build (Build/Test,
# build_test.sh) joins. Usage: bash bt_stale.sh [nobuild]
cd "$(dirname "$0")"; source lib.sh
GUESTLOG="C:/Dev/ProtobotRebuiltV2/ProtobotRebuiltV2/Tools/AgentTesting/guest.log"
CMDS="C:/Dev/ProtobotRebuiltV2/ProtobotRebuiltV2/Temp/guestcmd.txt"
bt() { echo "$1" > ../../Temp/btstale.txt; u cs/t_btstale.cs; }
share() {
  bt share >/dev/null
  for i in $(seq 1 30); do sleep 2; R=$(bt state); echo "$R" | grep -q "result 'waiting'" || break; done
  echo "$R" | grep -q "shared ok" || fail "sharing: $R"
  CODE=$(echo "$R" | grep -a "registered build" | tail -1 | awk '{print $NF}')
  echo "code $CODE"
}
if [ "$1" != "nobuild" ]; then compile; bash build_test.sh | tail -2; fi
play; sleep 25; u cs/t_closehome.cs >/dev/null
echo "load 6 Motor Drive (3.25 omni, 360 rpm)" > ../../Temp/smoke.txt; u cs/t_smoke.cs; sleep 8
step "share 1"; share; CODE1=$CODE
step "the joiner joins"
rm -f "$GUESTLOG" "$CMDS"
powershell -NoProfile -Command "\$p = Start-Process -FilePath 'C:\Dev\ProtobotRebuiltV2\Build\Test\ProtobotRebuiltV2.exe' -ArgumentList '-profile p2 -age-test adult -buildjoin $CODE1 -buildcmd $CMDS -logFile $GUESTLOG' -WindowStyle Minimized -PassThru; \$p.Id" > guest.pid
for i in $(seq 1 60); do grep -q "loaded:" "$GUESTLOG" 2>/dev/null && break; sleep 3; done
grep -q "loaded:" "$GUESTLOG" || fail "the joiner didn't load the build"
step "the host's connection drops (lobby left behind)"
bt netdown
sleep 20
grep -a -i "stopped sharing\|letting go\|Leaving an old\|Forgetting\|already registered" "$GUESTLOG" | tail -4
step "share 2, the joiner joins it"
share; CODE2=$CODE
echo "1 rejoin $CODE2" > "$CMDS"
for i in $(seq 1 40); do line=$(grep -a "cmd 1 rejoin" "$GUESTLOG" | tail -1); [ -n "$line" ] && break; sleep 1; done
echo "joiner: $line"
sleep 12
grep -a "loaded:" "$GUESTLOG" | tail -2
taskkill //PID $(cat guest.pid | tr -d '\r') //F >/dev/null 2>&1
echo "$line" | grep -q ": joined" && echo "PASS" || echo "FAIL"
