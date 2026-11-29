# Building together, slice 2 (build 105): roles, the delete limit, undoing a person's changes, removing and banning.
# The editor hosts the demo robot; the test build (Build/Test, see build_test.sh) joins with -buildcmd and takes commands.
# Usage: bash bt2_test.sh [nobuild]
cd "$(dirname "$0")"; source lib.sh
GUESTLOG="C:/Dev/ProtobotRebuiltV2/ProtobotRebuiltV2/Tools/AgentTesting/guest.log"
CMDS="C:/Dev/ProtobotRebuiltV2/ProtobotRebuiltV2/Temp/guestcmd.txt"
N=0
host() { (cd ../..; echo "$*" > Temp/bt.txt); u cs/t_bt.cs; }
# a command to the joiner; waits for its answer in the joiner's log
guest() {
  N=$((N + 1)); echo "$N $*" > "$CMDS"
  for i in $(seq 1 40); do
    line=$(grep -a "cmd $N $*:" "$GUESTLOG" 2>/dev/null | tail -1)
    [ -n "$line" ] && { echo "guest: $line"; return; }
    sleep 1
  done
  stall "the joiner didn't answer '$*' in 40s"
}
if [ "$1" != "nobuild" ]; then compile; bash build_test.sh | tail -2; fi
play
step "load the demo robot"
(cd ../..; echo "Override Demo Robot.pbb" > Temp/sample.txt); u cs/t_loadsample.cs; sleep 8
host joinas editor
host limit 10
step "share"
rm -f ../../Temp/bt_code.txt "$CMDS"
host share
for i in $(seq 1 30); do [ -f ../../Temp/bt_code.txt ] && break; sleep 2; done
[ -f ../../Temp/bt_code.txt ] || stall "sharing didn't finish in 60s"
CODE=$(awk '{print $2}' ../../Temp/bt_code.txt); echo "code: $CODE"
step "start the joiner"
rm -f "$GUESTLOG"
powershell -NoProfile -Command "\$p = Start-Process -FilePath 'C:\Dev\ProtobotRebuiltV2\Build\Test\ProtobotRebuiltV2.exe' -ArgumentList '-profile p2 -age-test adult -buildjoin $CODE -buildcmd $CMDS -logFile $GUESTLOG' -WindowStyle Minimized -PassThru; \$p.Id" > guest.pid
for i in $(seq 1 60); do grep -q "loaded:" "$GUESTLOG" 2>/dev/null && break; grep -q "buildjoin.*: [^o]" "$GUESTLOG" 2>/dev/null && break; sleep 3; done
grep -a "\-buildjoin\|loaded:" "$GUESTLOG" | head -3
grep -q "loaded:" "$GUESTLOG" || fail "the joiner didn't load the build"
sleep 5
step "1. an editor's move comes in, named"
guest move
sleep 2
host state | grep -a "^active\|by Player" | head -4
step "2. made a viewer: a move is taken back"
host role 1 viewer
sleep 3
guest count
guest move
grep -a "viewer in this shared build" "$GUESTLOG" | tail -1
host state | grep -a "^active" | head -1
step "3. an editor again: deleting 15 parts asks the owner"
host role 1 editor
sleep 3
guest deletemany 15
sleep 2
host dialogs
host allow
sleep 4
host state | grep -a "^parts"
guest count
step "4. a refused request"
guest deletemany 12
sleep 2
host dialogs
host refuse
sleep 3
guest count
grep -a "didn't allow" "$GUESTLOG" | tail -1
step "5. the owner undoes the joiner's changes"
guest move
sleep 2
host state | grep -a "^active"
host rollback 1
sleep 4
host state | grep -a "^active\|undoing" | head -4
guest count
step "6. banned: removed, and can't come back"
host ban 1
sleep 5
guest count
grep -a "removed you" "$GUESTLOG" | tail -1
guest rejoin $CODE
sleep 4
guest count
host state | grep -a "^active"
step "leave"
host leave
sleep 3
powershell -NoProfile -Command "Stop-Process -Id $(cat guest.pid) -Force -ErrorAction SilentlyContinue"
echo "joiner exceptions: $(grep -a -c Exception "$GUESTLOG")"
echo done
