# sims219b.sh OUTDIR: the rest of sims219.sh (waits for it): #58, #61, every reported build, the bearing lift the other way
cd "$(dirname "$0")"; O=$1; W=/c/Users/kille/AppData/Local/Temp/claude/s/908189610563/scratchpad
until grep -q ALL "$O/_done.txt" 2>/dev/null; do sleep 4; done
one(){ n=$1; shift; s=$SECONDS; "$@" > "$O/$n.txt" 2>&1; echo "$n exit $? $((SECONDS-s)) s" >> "$O/_done2.txt"; }
rm -f "$O/_done2.txt"
one lift_bearing2 bash long219.sh bearing -1
one loop58 bash loop58.sh $W/all/2026-12-27_1040_app_1.pbb 0 2
one winch61 bash winch61.sh $W/all/2026-12-27_1649_app_1.pbb
one frames58 bash frames58.sh $W/b219/stage.pbb $W/b219/string2.pbb $W/b219/pulley.pbb
export DIR=$W/all; one sweep bash samples195.sh
echo ALL >> "$O/_done2.txt"
