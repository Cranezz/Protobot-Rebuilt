# Issue #39: a chain first stage + continuous rope (five posts, its first span level) shook in place. "lift39.sh open"
# enters Play and opens a copy of $LIFT39 (a build file); then: "sim", "stop", "hold K" / "hold J" / "free" (keys held as
# the player would), "read" (fastest bodies, stage heights, ropes), "ropes" (each rope's posts and bodies, the cascade
# couplings), "watch N" (N x (8 frames + read)), "old" / "new" (Sandbox.CascadeManyOff: only three-post ropes coupled).
cd "$(dirname "$0")"; . ./lib.sh
st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 || echo "$R"; }
b(){ echo "$1" > ../../Temp/b39.txt; u cs/_b39.cs; }
[ "$COMPILE" = 1 ] && compile
for c in "$@"; do case "$c" in
 open) mkdir -p ../../Temp/pt; cp "$LIFT39" ../../Temp/pt/lift39.pbb; echo "C:/Dev/ProtobotRebuiltV2/ProtobotRebuiltV2/Temp/pt/lift39.pbb" > ../../Temp/openfile.txt; state; [ "$P" = "True" ] || { u cs/t_playunfocused.cs >/dev/null; u cs/play.cs; wait_play True 240; sleep 20; }; u cs/t_openfile.cs; for i in $(seq 1 12); do st 30; done;;
 sim) echo sim > ../../Temp/gamblift.txt; u cs/_gamblift.cs; st 30;;
 stop) b free >/dev/null; echo stop > ../../Temp/gamblift.txt; u cs/_gamblift.cs;;
 ropes) u cs/_b39rope.cs;;
 old|new) b "$c";;
 step*) for i in $(seq 1 ${c#step }); do st 15; done;;
 watch*) for i in $(seq 1 ${c#watch }); do st 8; b read; done;;
 *) b "$c";;
esac; done
