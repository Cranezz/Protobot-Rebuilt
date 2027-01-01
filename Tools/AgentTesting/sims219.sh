# sims219.sh OUTDIR: every simulation check of build 219, one after another; each part's output in OUTDIR/<part>.txt
cd "$(dirname "$0")"; O=$1; mkdir -p "$O"; S=/c/Users/kille/AppData/Local/Temp/claude/s/908189610563/scratchpad
. ./lib.sh; state; [ "$P" = False ] || true; compile > "$O/compile.txt" 2>&1; play > "$O/play.txt" 2>&1; mkdir -p ../../Temp/pt/each
one(){ n=$1; shift; s=$SECONDS; "$@" > "$O/$n.txt" 2>&1; echo "$n exit $? $((SECONDS-s)) s" >> "$O/_done.txt"; }
rm -f "$O/_done.txt"
one lift_stage bash long219.sh stage; one lift_string2 bash long219.sh string2; one lift_bands bash long219.sh bands
one lift_pulley bash long219.sh pulley 1; one lift_bearing bash long219.sh bearing 1
one loop58 bash loop58.sh $S/all/2026-12-27_1040_app_1.pbb 0 2
one winch61 bash winch61.sh $S/all/2026-12-27_1649_app_1.pbb
one reg29 bash reg195.sh 29; one reg33 bash reg195.sh 33; one casc bash reg195.sh casc; one drive bash drive195.sh
one samples bash samples195.sh
DIR=$S/all one sweep bash samples195.sh
DIR=$S/saved one sweep_saved bash samples195.sh
echo ALL >> "$O/_done.txt"
