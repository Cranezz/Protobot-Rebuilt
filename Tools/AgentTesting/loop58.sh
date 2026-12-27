# loop58.sh FILE [0|1] [N]: #58, a rope from a lift's tower round two pulleys on its stage and back to the tower. Opens a copy of
# FILE (Play), sets Sandbox.CascadeLoopsOff (1 = the rope as stop walls, as before the fix), then N times: Simulate, lift motors up
# and down (_gamblift.cs), and prints the robot's base, the stage's height along the tower and the rope's pull. Fixed: the base stays
# within ~0.3", nothing flies (fastest under ~60 in/s once moving), the stage stops at the same height each run.
cd "$(dirname "$0")"; . ./lib.sh; mkdir -p ../../Temp/pt
st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 >/dev/null || echo "$R"; }; g(){ echo "$1" > ../../Temp/gamblift.txt; u cs/_gamblift.cs; }
cp "$1" ../../Temp/pt/loop58.pbb; echo "$(cd ../..; pwd -W)/Temp/pt/loop58.pbb" > ../../Temp/openfile.txt
u cs/t_closewin.cs >/dev/null; u cs/t_openfile.cs; st 15; st 15
echo ${2:-0} > ../../Temp/s58flag.txt; u cs/_s58flag.cs
for k in $(seq 1 ${3:-1}); do echo sim > ../../Temp/s58.txt; u cs/_s58.cs >/dev/null; st 20; u cs/_s58pos.cs | cut -d'|' -f1
  for w in 1 -1; do g "drive $w" >/dev/null; for i in 1 2 3 4; do st 15; u cs/_s58pos.cs | sed 's/ranks[^|]*coupled String most [0-9.]*; //' | cut -c1-260; done; done
  g stop >/dev/null; st 3; done
