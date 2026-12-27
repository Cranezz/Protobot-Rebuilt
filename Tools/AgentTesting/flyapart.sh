# flyapart.sh NAME N: how often a lift flies apart in Simulate: opens the build once, starts Simulate N times, drives the lift up
# and down and says each run's fastest part (in/s; a calm lift stays under 60). One run proves nothing: use 20 or more.
cd "$(dirname "$0")"; . ./lib.sh
st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 >/dev/null || echo "$R"; }
g(){ echo "$1" > ../../Temp/gamblift.txt; u cs/_gamblift.cs; }
f=$(ls "../../Sample Builds"/*"$1"*.pbb | head -1); mkdir -p ../../Temp/pt; cp "$f" ../../Temp/pt/fly.pbb
echo "$(cd ../..; pwd -W)/Temp/pt/fly.pbb" > ../../Temp/openfile.txt; u cs/t_closewin.cs >/dev/null; u cs/t_openfile.cs >/dev/null; st 15; st 15
bad=0; for k in $(seq 1 $2); do g sim >/dev/null; st 30; m=0
  for w in 1 -1; do g "drive $w" >/dev/null; for i in 1 2 3; do st 40; v=$(g read | grep -o "fastest [0-9]*" | cut -c9-); [ "${v:-0}" -gt $m ] && m=$v; done; done
  g stop >/dev/null; st 5; [ $m -gt 60 ] && bad=$((bad+1)); printf "%s " $m; done; echo; echo "flew apart $bad of $2"
