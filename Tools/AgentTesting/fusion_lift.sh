# The Fusion DR4B end to end: compile (-c), import the .pbcad in the real window and Add, then the motor setup, then the
# lift in the simulation driven as its keys would (key P = each motor's forward key, reversed ones flipped).
# FILE=path.pbcad bash fusion_lift.sh runs another export (e.g. the same robot read from Inventor).
cd "$(dirname "$0")"; source lib.sh >/dev/null 2>&1
C=""; [ "$1" = "-c" ] && C="-c"
bash cad_e2e.sh $C "${FILE:-C:/Users/kille/AppData/LocalLow/Protobot/ProtobotRebuiltV2/CAD Exports/DR4B.pbcad}" 2>&1 | grep -a "mechanism motor\|same parts\|motor Motor\|added\|socket\|clicked" | cut -c1-200
u cs/_motortokens.cs | tr ';' '\n'
touch ../../Temp/closedialogs.txt; u cs/_dialogs.cs >/dev/null; rm -f ../../Temp/closedialogs.txt
r(){ echo "$1" > ../../Temp/cadlift.txt; u cs/_cadlift.cs | sed 's/.*"result":"\(.*\)","compiler.*/\1/; s/.*"errors":\(.*\)/ERR \1/'; }
echo 1 > ../../Temp/unpause.txt; u cs/_paused.cs >/dev/null
python -c "import time; time.sleep(45)"
echo "$(r "begin holdbase")"; python -c "import time; time.sleep(5)"; echo "rest: $(r read)"
echo "$(r "key 1")"; python -c "import time; time.sleep(5)"; echo "first key: $(r read)"
r "key -1" >/dev/null; python -c "import time; time.sleep(5)"; echo "second key: $(r read)"
r "key 0" >/dev/null; python -c "import time; time.sleep(3)"; echo "let go: $(r read)"; r stop
