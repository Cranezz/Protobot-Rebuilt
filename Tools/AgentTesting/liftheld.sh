#!/bin/bash
# The imported DR4B (already in the scene, screws connected) in Simulate with its tower held: arm angles at rest, up, down, stopped.
cd "$(dirname "$0")"; source lib.sh >/dev/null 2>&1
r(){ echo "$1" > ../../Temp/cadlift.txt; u cs/_cadlift.cs | sed 's/.*"result":"\(.*\)","compiler.*/\1/; s/.*"errors":\(.*\)/ERR \1/'; }
w(){ python -c "import time; time.sleep($1)"; }
r begin; r hold; w 3; echo "rest: $(r read)"
r "run 0.6" >/dev/null; w 3; echo "up: $(r read)"
r "run -0.6" >/dev/null; w 4; echo "down: $(r read)"
r "run 0" >/dev/null; w 3; echo "stop: $(r read)"; r stop
