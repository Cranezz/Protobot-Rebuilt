# sync219.sh FILE [ROUNDS]: opens a copy, simulates, drives the lift both ways ROUNDS times, prints each lift train's slip (NOOPEN=1: goes on)
cd "$(dirname "$0")"; . ./lib.sh; st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 >/dev/null || echo "$R"; }; g(){ echo "${1/drive/lift}" > ../../Temp/b35.txt; u cs/_b35.cs | head -1; }
if [ "$NOOPEN" = "" ]; then n="s$(date +%H%M%S).pbb"; cp "$1" ../../Temp/pt/$n; echo "$(cd ../..; pwd -W)/Temp/pt/$n" > ../../Temp/openfile.txt; echo stop > ../../Temp/s58.txt; u cs/_s58.cs >/dev/null; u cs/t_closewin.cs >/dev/null; u cs/t_openfile.cs; st 15; st 15
echo sim > ../../Temp/s58.txt; u cs/_s58.cs; fi; st 3; F=1
for r in $(seq 1 ${2:-2}); do for w in 1 -1; do g "drive $w"; st 1; echo "${STEPS:-250} $F" > ../../Temp/sync219.txt; F=0; echo "drive $w: $(u cs/_sync219.cs | grep "byJoint True")"; done; done; g "drive 0"
