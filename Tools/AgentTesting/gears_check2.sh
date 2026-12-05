cd "$(dirname "$0")"; source lib.sh >/dev/null 2>&1
bash cad_e2e.sh "${FILE}" 2>&1 | grep -a "added" | cut -c1-120
touch ../../Temp/closedialogs.txt; u cs/_dialogs.cs >/dev/null; rm -f ../../Temp/closedialogs.txt
echo 1 > ../../Temp/unpause.txt; u cs/_paused.cs >/dev/null; python -c "import time; time.sleep(45)"
r(){ echo "$1" > ../../Temp/cadlift.txt; u cs/_cadlift.cs | sed 's/.*"result":"\(.*\)","compiler.*/\1/; s/.*"errors":\(.*\)/ERR \1/'; }
r "begin hold" >/dev/null; python -c "import time; time.sleep(2)"; r "key 0.6" >/dev/null
for i in 1 2 3; do python -c "import time; time.sleep(1)"; u cs/_couplings.cs | sed 's/.*"result":"\(.*\)","compiler.*/\1/; s/\n/\n/g'; done
echo "lifted: $(r read)"
u cs/_simgears.cs | sed 's/.*"result":"\(.*\)","compiler.*/\1/; s/\n/\n/g' | grep -a "GEAR\|12T" | sort
r "key 0" >/dev/null; r stop >/dev/null
