# lift219.sh NAME [reads per way]: opens a copy of b219/NAME.pbb, Simulate, lift motors one way then the other; prints every stage.
cd "$(dirname "$0")"; . ./lib.sh; mkdir -p ../../Temp/pt; S=/c/Users/kille/AppData/Local/Temp/claude/s/908189610563/scratchpad/b219
st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 >/dev/null || echo "$R"; }; g(){ echo "$1" > ../../Temp/gamblift.txt; u cs/_gamblift.cs; }
if [ "$SKIPOPEN" = "" ]; then n="l$(date +%H%M%S).pbb"; cp "$S/$1.pbb" ../../Temp/pt/$n; echo "$(cd ../..; pwd -W)/Temp/pt/$n" > ../../Temp/openfile.txt; u cs/t_closewin.cs >/dev/null; u cs/t_openfile.cs; st 15; st 15; fi
echo sim > ../../Temp/s58.txt; u cs/_s58.cs; st 20; echo 1 > ../../Temp/lift219full.txt; u cs/_lift219.cs; rm -f ../../Temp/lift219full.txt
for w in ${WAYS:-1 -1}; do g "drive $w"; for i in $(seq 1 ${2:-4}); do st 15; u cs/_lift219.cs; done; done
g stop
