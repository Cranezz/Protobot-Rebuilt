# Issue #35: a player's geared lift in Simulate. "lift35.sh open" enters Play and opens Temp/openfile.txt; then any cs/_b35.cs
# commands (LIFT35 = the build to open, a copy is used), "step N" (N x 15 frames) or a cs script's name.
cd "$(dirname "$0")"; . ./lib.sh
st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 || echo "$R"; }
[ "$COMPILE" = 1 ] && compile
for c in "$@"; do case "$c" in
 open) cp "$LIFT35" ../../Temp/pt/max35.pbb; echo "C:/Dev/ProtobotRebuiltV2/ProtobotRebuiltV2/Temp/pt/max35.pbb" > ../../Temp/openfile.txt; state; [ "$P" = "True" ] || { u cs/t_playunfocused.cs >/dev/null; u cs/play.cs; wait_play True 240; sleep 20; }; u cs/t_openfile.cs; for i in $(seq 1 12); do st 30; done;;
 steps*) for i in $(seq 1 ${c#steps }); do st 25; echo read > ../../Temp/b35.txt; u cs/_b35.cs | head -3 | tr "\n" " "; echo; done;;
 step*) for i in $(seq 1 ${c#step }); do st 15; done;;
 watch*) for i in $(seq 1 ${c#watch }); do st 8; echo read > ../../Temp/b35.txt; u cs/_b35.cs; done;;
 *.cs) u "$c";;
 *) echo "$c" > ../../Temp/b35.txt; u cs/_b35.cs;;
esac; done
