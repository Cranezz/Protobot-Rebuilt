# The imported DR4B's gears in Simulate (FILE= a .pbcad, default the Inventor read): import in the real window, Add,
# hold the motor's stage, drive J then U, and read each gear's turn (meshed gears must keep their ratio).
# "noimport": use what's in the scene.
cd "$(dirname "$0")"; source lib.sh >/dev/null 2>&1
F="${FILE:-C:/Users/kille/AppData/LocalLow/Protobot/ProtobotRebuiltV2/CAD Exports/inv/DR4B_inventor.pbcad}"
if [ "$1" != "noimport" ]; then
  bash cad_e2e.sh "$F" 2>&1 | grep -a "added" | cut -c1-120
  touch ../../Temp/closedialogs.txt; u cs/_dialogs.cs >/dev/null; rm -f ../../Temp/closedialogs.txt
  echo 1 > ../../Temp/unpause.txt; u cs/_paused.cs >/dev/null; python -c "import time; time.sleep(45)"
fi
res(){ python -c "import sys,json; t=sys.stdin.read(); i=t.find('{\"success'); print(json.loads(t[i:]).get('data',{}).get('result','') if i>=0 else t.strip())"; }
r(){ echo "$1" > ../../Temp/cadlift.txt; u cs/_cadlift.cs | res; }
c(){ u cs/_couplings.cs | res; }
g(){ u cs/_simgears.cs | res | grep -a "GEAR\|12T" | sort | sed 's/ body Body.*//'; }
r "begin ${HOLD:-hold}" >/dev/null; python -c "import time; time.sleep(2)"; echo "rest: $(r read)"; c
r "key -${PW:-0.6}" >/dev/null; python -c "import time; time.sleep(4)"; echo "J 4s: $(r read)"; g; c
r "key 0" >/dev/null; python -c "import time; time.sleep(2)"; echo "let go: $(r read)"
r "key ${PW:-0.6}" >/dev/null; python -c "import time; time.sleep(5)"; echo "U 5s: $(r read)"; g; c
r "key 0" >/dev/null; python -c "import time; time.sleep(2)"; echo "let go: $(r read)"; r stop >/dev/null
