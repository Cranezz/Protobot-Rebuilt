#!/bin/bash
# CAD import mates test: [-c compile] recognize the DR4B (y-up glb), place it with screws, list pivots, then simulate:
# the channels' height range and motor levels at rest, driving up and down.  usage: cadlift.sh [-c] [GLB]
cd "$(dirname "$0")"; source lib.sh >/dev/null 2>&1
C=""; [ "$1" = "-c" ] && { C="-c"; shift; }
GLB=${1:-"C:/Users/kille/AppData/Local/Temp/claude/5b0c4ec0a185a9e3/8d21650f-8a3d-4b32-911f-851c0b975844/scratchpad/cadin/dr4b.glb"}
LINES=2 ./cadrun.sh $C "recognize $GLB Y" 2>/dev/null | grep -a "pieces\|FAILED\|STALLED" | head -3
u cs/_clearall.cs | sed 's/.*"result":"\([^"]*\)".*/\1/'
m=$(wc -l < "$LOG")
echo place > ../../Temp/cad.txt; u cs/t_cad.cs | sed 's/.*"result":"\([^"]*\)".*/\1/'
tail -n +$m "$LOG" | grep -a -E "gap line|pivot|mechanism|t screw" | cut -c1-300
u cs/_cadpiv.cs | python -c "import sys,json; d=json.load(sys.stdin); print(d.get('data',{}).get('result') or d)" | grep JOINT
r(){ echo "$1" > ../../Temp/cadlift.txt; u cs/_cadlift.cs | sed 's/.*"result":"\(.*\)","compiler.*/\1/; s/.*"errors":\(.*\)/ERR \1/'; }
echo 1 > ../../Temp/unpause.txt; u cs/_paused.cs >/dev/null
python -c "import time; time.sleep(45)"   # screws connect
r begin; python -c "import time; time.sleep(5)"; echo "rest: $(r read)"; r "run 0.6" >/dev/null; python -c "import time; time.sleep(5)"; echo "up: $(r read)"
r "run -0.6" >/dev/null; python -c "import time; time.sleep(5)"; echo "down: $(r read)"; r "run 0" >/dev/null; python -c "import time; time.sleep(3)"; echo "stop: $(r read)"; r stop
