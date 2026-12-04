# Builds the Mac player (cs/build_mac.cs) keeping the build number, waits for build_mac_result.txt while Unity's log
# moves, then switches the target back to Windows (cs/t_towin.cs). Usage: bash mac_build.sh
cd "$(dirname "$0")"; source lib.sh
step "keep the build number"; u cs/t_mackeep.cs
rm -f build_mac_result.txt
step "build the Mac player"
timeout 60 python -I umcp.py cs cs/build_mac.cs >/dev/null 2>&1 &
start=$SECONDS; last_size=-1; quiet_since=$SECONDS
while [ ! -f build_mac_result.txt ]; do
  sleep 10; size=$(stat -c %s "$LOG" 2>/dev/null || echo 0)
  if [ "$size" != "$last_size" ]; then last_size=$size; quiet_since=$SECONDS; note "building, $((SECONDS - start))s"; fi
  [ $((SECONDS - quiet_since)) -ge 240 ] && stall "the Mac build: Unity's log hasn't moved for 240s"
  [ $((SECONDS - start)) -ge 5400 ] && stall "the Mac build ran past 90 minutes"
done
head -3 build_mac_result.txt; echo
grep -q "^Succeeded" build_mac_result.txt || fail "the Mac build didn't succeed"
sleep 20
step "back to Windows"; patient cs/t_towin.cs 900 || fail "t_towin: $R"; echo "$R"
