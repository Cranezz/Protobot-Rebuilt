# links219.sh FILE "W W W" [N]: opens, simulates, drives the tower motors at each W for 3 rounds of N frames, prints the gear joints' slip
cd "$(dirname "$0")"; . ./lib.sh; st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 >/dev/null || echo "$R"; }; g(){ echo "$1" > ../../Temp/b35.txt; u cs/_b35.cs | head -1; }
if [ "$1" != "-" ]; then n="s$(date +%H%M%S).pbb"; cp "$1" ../../Temp/pt/$n; echo "$(cd ../..; pwd -W)/Temp/pt/$n" > ../../Temp/openfile.txt; echo stop > ../../Temp/s58.txt; u cs/_s58.cs >/dev/null; u cs/t_closewin.cs >/dev/null; u cs/t_openfile.cs; st 15; st 15; echo sim > ../../Temp/s58.txt; u cs/_s58.cs; st 3; fi
for w in $2; do g "lift $w"; for i in 1 2 3; do st ${3:-15}; echo "  $(u cs/_links219.cs)"; done; done
