# flyapart.sh NAME N: how often a lift flies apart in Simulate: opens the build once, starts Simulate N times, drives the lift up
# and down and says each run's fastest part (in/s; a calm lift stays under 60) and its
# first stage's lowest and highest place against the base. One run proves nothing: use 20 or more.
cd "$(dirname "$0")"; . ./lib.sh
st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 >/dev/null || echo "$R"; }
g(){ echo "$1" > ../../Temp/gamblift.txt; u cs/_gamblift.cs; }
f=$(ls "../../Sample Builds"/*"$1"*.pbb | head -1); mkdir -p ../../Temp/pt; cp "$f" ../../Temp/pt/fly.pbb
echo "$(cd ../..; pwd -W)/Temp/pt/fly.pbb" > ../../Temp/openfile.txt; u cs/t_closewin.cs >/dev/null; u cs/t_openfile.cs >/dev/null; st 15; st 15
bad=0; for k in $(seq 1 $2); do u cs/t_closewin.cs >/dev/null; g sim >/dev/null; st 30; m=0; hi=-999; lo=999
  for w in 1 -1; do g "drive $w" >/dev/null; for i in 1 2 3; do st 40; r=$(g read); v=$(echo "$r" | grep -o "fastest [0-9]*" | cut -c9-); y=$(echo "$r" | grep "^stage" | cut -d" " -f2); hi=$(awk "BEGIN{print ($y>$hi)?$y:$hi}"); lo=$(awk "BEGIN{print ($y<$lo)?$y:$lo}"); [ "${v:-0}" -gt $m ] && m=$v; done; done
  g stop >/dev/null; st 5; [ $m -gt 60 ] && bad=$((bad+1)); printf "%s(%s..%s) " $m $lo $hi; done; echo; echo "flew apart $bad of $2"
