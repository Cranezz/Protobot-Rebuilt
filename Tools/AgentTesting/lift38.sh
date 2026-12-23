# Issue #38: a lift whose 60T gears' axle is zip-tied to the pinion shaft (no hole holds it). "lift38.sh open" enters Play and
# opens a copy of $LIFT38 (a build file); then cs/_b38.cs commands ("rotors", "sim", "bodies", "lift P", "read", "stop"),
# "step N" (N x 15 frames) or "watch N" (N x (8 frames + read)).
cd "$(dirname "$0")"; . ./lib.sh
st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 || echo "$R"; }
[ "$COMPILE" = 1 ] && compile
for c in "$@"; do case "$c" in
 open) mkdir -p ../../Temp/pt; cp "$LIFT38" ../../Temp/pt/max38.pbb; echo "C:/Dev/ProtobotRebuiltV2/ProtobotRebuiltV2/Temp/pt/max38.pbb" > ../../Temp/openfile.txt; state; [ "$P" = "True" ] || { u cs/t_playunfocused.cs >/dev/null; u cs/play.cs; wait_play True 240; sleep 20; }; u cs/t_openfile.cs; for i in $(seq 1 12); do st 30; done;;
 step*) for i in $(seq 1 ${c#step }); do st 15; done;;
 watch*) for i in $(seq 1 ${c#watch }); do st 8; echo read > ../../Temp/b38.txt; u cs/_b38.cs; done;;
 *.cs) u "$c";;
 *) echo "$c" > ../../Temp/b38.txt; u cs/_b38.cs;;
esac; done
