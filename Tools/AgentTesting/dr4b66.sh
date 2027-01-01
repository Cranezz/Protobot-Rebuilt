# dr4b66.sh [OLD] [CYCLES]: issue #66. Builds cs/t_dr4b66.cs's double reverse four-bar (two 60T gears meshed on its middle bar
# tie the stages), simulates it (tower held), lets it sag 2 s on the braking motor, then drives it up to 50 degrees and down
# to 10 CYCLES times, printing how far the stages are out of step (A2 + B1, degrees) at each end. OLD=1: the old turn count
# (Sandbox.TwistOld). Needs Play mode; pauses the editor (the physics is stepped exactly).
cd "$(dirname "$0")"; . ./lib.sh
st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 >/dev/null || echo "$R"; }; d(){ echo "$1" > ../../Temp/dr4b66.txt; u cs/t_dr4b66.cs; }
echo "TwistOld=${1:-0}" > ../../Temp/flags219.txt; u cs/_setany.cs
state; [ "$S" = True ] && { d stop >/dev/null; st 3; }
UnityEditor_unpause(){ echo 'UnityEditor.EditorApplication.isPaused = false; return "ok";' > cs/_unpause66.cs; u cs/_unpause66.cs >/dev/null; rm -f cs/_unpause66.cs; }
UnityEditor_unpause; u cs/_clear66.cs >/dev/null; st 3; d "build 30" >/dev/null; st 10; d joints >/dev/null; st 10; d sim >/dev/null
a1(){ echo "$R" | head -1 | sed 's/^A1 \([-0-9.]*\).*/\1/'; }
echo "steps 480" > ../../Temp/dr4b66.txt; call cs/t_dr4b66.cs; echo "sag 2 s: $(echo "$R" | head -1 | sed 's/ bodies.*//')"
for c in $(seq 1 ${2:-4}); do
  for w in up down; do
    [ $w = up ] && { d "drive 0.5" >/dev/null; lim=20; } || { d "drive -0.5" >/dev/null; lim=-20; }
    for i in $(seq 1 60); do echo "steps 6" > ../../Temp/dr4b66.txt; call cs/t_dr4b66.cs || fail "$R"; v=$(a1)
      if [ $w = up ]; then python -I -c "import sys; sys.exit(0 if float('$v') >= $lim else 1)" && break; else python -I -c "import sys; sys.exit(0 if float('$v') <= $lim else 1)" && break; fi; done
    d "drive 0" >/dev/null; echo "steps 48" > ../../Temp/dr4b66.txt; call cs/t_dr4b66.cs
    echo "cycle $c $w: $(echo "$R" | head -1 | sed 's/ bodies.*//')"
  done
done
d stop >/dev/null; UnityEditor_unpause; echo "TwistOld=0" > ../../Temp/flags219.txt; u cs/_setany.cs >/dev/null
