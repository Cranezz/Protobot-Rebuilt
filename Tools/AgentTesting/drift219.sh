# drift219.sh NAME CMD STEPS: opens b219/NAME, sim, motors at CMD, STEPS rounds, prints the strings' walls and the stages
cd "$(dirname "$0")"; . ./lib.sh; S=/c/Users/kille/AppData/Local/Temp/claude/s/908189610563/scratchpad/b219
st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 >/dev/null || echo "$R"; }; g(){ echo "$1" > ../../Temp/gamblift.txt; u cs/_gamblift.cs; }
n="d$(date +%H%M%S).pbb"; cp "$S/$1.pbb" ../../Temp/pt/$n; echo "$(cd ../..; pwd -W)/Temp/pt/$n" > ../../Temp/openfile.txt; u cs/t_closewin.cs >/dev/null; u cs/t_openfile.cs; st 15; st 15
echo sim > ../../Temp/s58.txt; u cs/_s58.cs; st 10; g "drive $2"; st $3; echo read > ../../Temp/s58.txt; u cs/_s58.cs | cut -c1-1900; u cs/_lift219.cs | sed 's/| m0.101 h-1.0 v0 //g'; [ "$4" = "" ] && g stop
