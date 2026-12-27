# slowdown.sh on|off N: the chain lift sample with the chain cap on or off, N runs: driven down onto its stop, up to the top, then down again; the stage's height
# every 40 frames of each part (bottom 3.97, top 8.6; a stuck one stays up), and * when a part passed 60 in/s.
cd "$(dirname "$0")"; . ./lib.sh; echo $1 > ../../Temp/capswitch.txt; u cs/_capswitch.cs
st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 >/dev/null || echo "$R"; }
g(){ echo "$1" > ../../Temp/gamblift.txt; u cs/_gamblift.cs; }
cp "../../Sample Builds/Cascade Lift (chain).pbb" ../../Temp/pt/fly.pbb; echo "$(cd ../..; pwd -W)/Temp/pt/fly.pbb" > ../../Temp/openfile.txt; u cs/t_closewin.cs >/dev/null; u cs/t_openfile.cs >/dev/null; st 30
N=$2; for k in $(seq 1 $N); do u cs/t_closewin.cs >/dev/null; g sim >/dev/null; st 30; o=""; for w in "1 3" "-1 4" "1 5"; do set -- $w; g "drive $1" >/dev/null; o="$o | $1:"; for i in $(seq 1 $2); do st 40; r=$(g read); o="$o $(echo "$r" | grep ^stage | cut -d' ' -f2)$(echo "$r" | grep -o "fastest [0-9]*" | awk '$2>60{print "*"}')"; done; done; g stop >/dev/null; st 5; echo "$o"; done
echo on > ../../Temp/capswitch.txt; u cs/_capswitch.cs >/dev/null
